using System;
namespace OpenTrader.Indicators
{
    public class SMA : DataSeries
    {
        public SMA(DataSeries ds, int period, string description)
            : base(ds, description)
        {
            Calculate(ds.ToArray(), period);
        }

        public SMA(Bars bars, double[] data, int period, string description)
            : base(bars, data, description)
        {
            Calculate(data, period);
        }

        private void Calculate(double[] source, int period)
        {
            base.FirstValidValue = period - 1;
            if (period < 1 || source.Length < period)
                return;

            double sum = 0;
            for (int i = 0; i < period; i++)
                sum += source[i];
            this[period - 1] = sum / period;

            // Slide the window along: add the new bar, drop the one that left
            for (int bar = period; bar < source.Length; bar++)
            {
                sum += source[bar] - source[bar - period];
                this[bar] = sum / period;
            }
        }

        public static double Value(int bar, DataSeries ds, int period)
        {
            double result = 0;
            for (int i = 0; i < period; i++)
            {
                result += ds[bar - i];
            }
            return result / period;
        }

        public static SMA Series(Bars bars, double[] data, int period, string description, bool shouldCache = true)
        {
            //Build description
            description = "SMA(" + description + "," + period.ToString() + ")";

            //See if it exists in the cache, and is still alive
            if (bars.Cache.TryGetValue(description, out WeakReference reference) && reference.Target is SMA cached)
                return cached;

            //Create SMA, cache it, return it
            if (shouldCache)
            {
                SMA sma = new SMA(bars, data, period, description);
                bars.Cache[description] = new WeakReference(sma, false);
                return sma;
            }
            else
                return new SMA(bars, data, period, description);
        }

        public static SMA Series(DataSeries ds, int period, bool shouldCache = true)
        {
            //Build description
            string description = "SMA(" + ds.bars.Name + "," + ds.Description + "," + period.ToString() + ")";

            //See if it exists in the cache, and is still alive
            if (ds.Cache.TryGetValue(description, out WeakReference reference) && reference.Target is SMA cached)
                return cached;

            //Create SMA, cache it, return it
            if (shouldCache)
            {
                SMA sma = new SMA(ds, period, description);
                ds.Cache[description] = new WeakReference(sma, false);
                return sma;
            }
            else
                return new SMA(ds, period, description);
        }
    }
}