using OpenTrader;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OpenTrader
{
    public enum MarketType { All, Bear, Bull}
}

namespace OpenTrader
{
    public class Calibration
    {
        Data.DataSet dataSet;
        List<Data.CandleData> profits;
        public string[] names;
        Data.DataFile? indexFile = null;

        double[]? smaSlow;
        double[]? smaFast;

#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider declaring as nullable.
// The compiler is wrong
        public Calibration(OpenTrader.Data.DataSet dataSet)

        {
#pragma warning restore CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider declaring as nullable.
            this.dataSet = dataSet;
            profits = Data.CandleData.GetDataSet(dataSet.Guid);
            foreach(var profit in profits)
            {
                profit.N = 0;
                profit.Sum = 0;
                profit.SumSquared = 0;
                profit.PositiveN = 0;
                profit.PositiveSum = 0;
                profit.PositiveSumSquared = 0;
                profit.NegativeN = 0;
                profit.NegativeSum = 0;
                profit.NegativeSumSquared = 0;
            }

            var yahooIndex = dataSet.YahooIndex;

            foreach (var dataFile in dataSet.DataFiles)
            {
                if (dataFile.YahooCode == yahooIndex)
                {
                    indexFile = dataFile;
                    break;
                }
            }

            if (indexFile == null)
            {
                return;
            }

            var indexClose = indexFile.Bars.Close.ToArray();

            smaFast = indexClose.SmaSeries(41);
            smaSlow = indexClose.SmaSeries(399);
        }

        void AddProfit(MarketType marketType, string name, double x)
        {
            var profit = profits.Find(p => p.Name == name && p.MarketType == marketType);

            if (profit == null)
            {
                profit = new Data.CandleData()
                {
                    Name = name,
                    MarketType = marketType,
                    N = 0,
                    Sum = 0,
                    SumSquared = 0,
                    PositiveN = 0,
                    PositiveSum = 0,
                    PositiveSumSquared = 0,
                    NegativeN = 0,
                    NegativeSum = 0,
                    NegativeSumSquared = 0
                };
                profits.Add(profit);
            }

            var xSquared = x * x;

            profit.N++;
            profit.Sum += x;
            profit.SumSquared += xSquared;

            if (x > 0)
            {
                profit.PositiveN++;
                profit.PositiveSum += x;
                profit.PositiveSumSquared += xSquared;
            }
            else if (x < 0)
            {
                profit.NegativeN++;
                profit.NegativeSum -= x;
                profit.NegativeSumSquared += xSquared;
            }
        }

        public double GetProfit(Bars bars, int bar)
        {
            return (bars.Close[bar + 10] - bars.Close[bar]) / bars.Close[bar];
        }

        // Extra: settings, so they are easy to find and change
        const double MinPrice = 0.20;       // ignore hits on stocks priced below this
        const int MinSpanDays = 12;         // 10 bars should span at least this many calendar days
        const int MaxSpanDays = 30;         // ...and at most this many (skips holes in the data)
        const double MaxDayMove = 0.4;      // a 40% one-day move near a hit means the hit is skipped
        const double FlipRatio = 5.0;       // a one-day move of 5x up or down means two series are mixed
        const bool SkipSuspectFiles = true; // leave files with flips or duplicate dates out of the statistics

        class FileQuality
        {
            public int Flips, BigMoves, DuplicateDates, LongGaps;
            public DateTime FirstFlip;
            public double FlipFrom, FlipTo;
            public bool Suspect { get { return Flips > 0 || DuplicateDates > 0; } }
        }

        // Extra: looks at the whole file, ignoring price, and counts the signs of contamination
        FileQuality ScanFile(Bars bars)
        {
            var q = new FileQuality();
            var seen = new HashSet<DateTime>();
            for (int k = 0; k < bars.Count; k++)
            {
                if (!seen.Add(bars.Date[k].Date))
                    q.DuplicateDates++;

                if (k == 0) continue;
                double a = bars.Close[k - 1], b = bars.Close[k];
                if (a <= 0 || b <= 0) continue;

                double ratio = b / a;
                if (ratio >= FlipRatio || ratio <= 1.0 / FlipRatio)
                {
                    if (q.Flips == 0)
                    {
                        q.FirstFlip = bars.Date[k].Date;
                        q.FlipFrom = a;
                        q.FlipTo = b;
                    }
                    q.Flips++;
                }
                else if (Math.Abs(ratio - 1.0) > MaxDayMove && a >= MinPrice && b >= MinPrice)
                {
                    q.BigMoves++;
                }

                if ((bars.Date[k].Date - bars.Date[k - 1].Date).Days > MaxSpanDays)
                    q.LongGaps++;
            }
            return q;
        }

        // Extra: true when a one-day jump sits anywhere from 5 bars before the hit to 10 bars after
        bool HasBigJump(Bars bars, int bar)
        {
            int from = Math.Max(1, bar - 5);
            int to = Math.Min(bars.Count - 1, bar + 10);
            for (int k = from; k <= to; k++)
            {
                double a = bars.Close[k - 1];
                if (a > 0 && Math.Abs(bars.Close[k] / a - 1.0) > MaxDayMove)
                    return true;
            }
            return false;
        }

        public void Calibrate()
        {
            Indicators.Candles candles;

            int nCalibrated = 0, nSuspectFiles = 0;
            int skipPrice = 0, skipShort = 0, skipLong = 0, skipJump = 0, kept = 0;
            var suspects = new List<string>();

            foreach (var dataFile in dataSet.DataFiles)
            {
                var bars = dataFile.Bars;
                var count = bars.Count;
                if (count == 0 || dataFile == indexFile)
                {
                    continue;
                }

                // Look at the file first, and report anything odd as we go
                var quality = ScanFile(bars);
                if (quality.Suspect)
                {
                    nSuspectFiles++;
                    var line = $"{dataFile.YahooCode}: {count} bars, {quality.Flips} price flips, {quality.DuplicateDates} duplicate dates, {quality.BigMoves} big moves, {quality.LongGaps} long gaps";
                    if (quality.Flips > 0)
                        line += $" (first flip {quality.FirstFlip:yyyy-MM-dd}: {quality.FlipFrom} -> {quality.FlipTo})";
                    System.Diagnostics.Debug.WriteLine("Suspect data: " + line);
                    suspects.Add(line);

                    if (SkipSuspectFiles)
                        continue;
                }
                nCalibrated++;

                candles = new Indicators.Candles(bars);
                names = candles.GetNames();
                var list = candles.FindNames(names);
                foreach (var item in list)
                {
                    int bar = item.bar;
                    if (bar + 10 >= bars.Close.Count || bars.Close[bar] <= 0)
                        continue;

                    if (bars.Close[bar] < MinPrice) { skipPrice++; continue; }

                    int span = (bars.Date[bar + 10].Date - bars.Date[bar].Date).Days;
                    if (span < MinSpanDays) { skipShort++; continue; }
                    if (span > MaxSpanDays) { skipLong++; continue; }

                    if (HasBigJump(bars, bar)) { skipJump++; continue; }

                    kept++;
                    var x = GetProfit(bars, bar);
                    AddProfit(MarketType.All, item.name, x);

                    if (indexFile != null && smaSlow != null && smaFast != null)
                    {
                        var indexBar = indexFile.Bars.Date.FindIndex(d => d.Date == bars.Date[bar].Date);
                        if (indexBar >= 0)
                        {
#pragma warning disable CS8602 // smaFast is not null here.
                            if (smaFast[indexBar] < smaSlow[indexBar])
#pragma warning restore CS8602
                                AddProfit(MarketType.Bear, item.name, x);
                            if (smaFast[indexBar] > smaSlow[indexBar])
                                AddProfit(MarketType.Bull, item.name, x);
#pragma warning disable CS8602
#pragma warning restore CS8602
                        }
                    }
                }
            }

            // Extra: the summary, so the repair list is in one place
            System.Diagnostics.Debug.WriteLine($"Calibrated {nCalibrated} files, {nSuspectFiles} suspect.");
            System.Diagnostics.Debug.WriteLine($"Hits kept {kept}; skipped: price {skipPrice}, span too short {skipShort}, span too long {skipLong}, jump {skipJump}.");
            foreach (var s in suspects)
                System.Diagnostics.Debug.WriteLine("  To repair: " + s);

            // Now save the data
            foreach (var profit in profits)
            {
                profit.DataSetGuid = dataSet.Guid;
                profit.Save();
            }
        }
    }
}
