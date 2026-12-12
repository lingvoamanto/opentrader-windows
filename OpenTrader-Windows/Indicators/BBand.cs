using System;
namespace OpenTrader.Indicators
{
    public class BBandLower : DataSeries
    {
        private DataSeries ds;

        public BBandLower(DataSeries ds, int period, double stdDevs, string description)
            : base(ds, description)
        {
            this.ds = ds;

            double[] sma = SMA.Series(ds, period).ToArray();
            double[] sdev = StdDev.Series(ds, period, StdDevCalculation.Population).ToArray();

            for (int bar = period - 1; bar < sma.Length; bar++)
                this[bar] = sma[bar] - stdDevs * sdev[bar];
        }

        public static BBandLower Series(DataSeries ds, int Period, double stdDevs)
        {
            //Build description
            string description = "BBandLower(" + ds.bars.Name + "," + ds.Description + "," + Period.ToString() + "," + stdDevs.ToString() + ")";

            //See if it exists in the cache, and is still alive
            if (ds.Cache.TryGetValue(description, out WeakReference reference) && reference.Target is BBandLower cached)
                return cached;

            //Create Band, cache it, return it
            BBandLower lower = new BBandLower(ds, Period, stdDevs, description);
            ds.Cache[description] = new WeakReference(lower, false);
            return lower;
        }
    }

    public class BBandUpper : DataSeries
    {
        private DataSeries ds;

        public BBandUpper(DataSeries ds, int period, double stdDevs, string description)
            : base(ds, description)
        {
            this.ds = ds;

            double[] sma = SMA.Series(ds, period).ToArray();
            double[] sdev = StdDev.Series(ds, period, StdDevCalculation.Population).ToArray();

            for (int bar = period - 1; bar < sma.Length; bar++)
                this[bar] = sma[bar] + stdDevs * sdev[bar];
        }

        public static BBandUpper Series(DataSeries ds, int Period, double stdDevs)
        {
            //Build description
            string description = "BBandUpper(" + ds.bars.Name + "," + ds.Description + "," + Period.ToString() + "," + stdDevs.ToString() + ")";

            //See if it exists in the cache, and is still alive
            if (ds.Cache.TryGetValue(description, out WeakReference reference) && reference.Target is BBandUpper cached)
                return cached;

            //Create Band, cache it, return it
            BBandUpper upper = new BBandUpper(ds, Period, stdDevs, description);
            ds.Cache[description] = new WeakReference(upper, false);
            return upper;
        }
    }
}