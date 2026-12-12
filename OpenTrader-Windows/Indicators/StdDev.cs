using System;
namespace OpenTrader.Indicators
{
    public enum StdDevCalculation { Population = 0, Sample = 1 }

    public class StdDev : DataSeries
    {
        private DataSeries ds;

        public StdDev(DataSeries ds, int period, OpenTrader.Indicators.StdDevCalculation calcType, string description)
            : base(ds, description)
        {
            this.ds = ds;

            DataSeries mean = SMA.Series(ds, period);
            double[] source = ds.ToArray();
            double[] means = mean.ToArray();
            double divisor = period - (int)calcType;

            for (int bar = period - 1; bar < source.Length; bar++)
            {
                double sumsquares = 0;
                for (int i = 0; i < period; i++)
                {
                    double distance = source[bar - i] - means[bar];
                    sumsquares += distance * distance;
                }

                this[bar] = Math.Sqrt(sumsquares / divisor);
            }
        }

        public static StdDev Series(DataSeries ds, int Period, StdDevCalculation calcType = StdDevCalculation.Sample)
        {
            //Build description
            string description = "StdDev(" + ds.bars.Name + "," + ds.Description + "," + Period.ToString() + "," + calcType.ToString() + ")";

            //See if it exists in the cache, and is still alive
            if (ds.Cache.TryGetValue(description, out WeakReference reference) && reference.Target is StdDev cached)
                return cached;

            //Create it, cache it, return it
            StdDev stdDev = new StdDev(ds, Period, calcType, description);
            ds.Cache[description] = new WeakReference(stdDev, false);
            return stdDev;
        }
    }
}