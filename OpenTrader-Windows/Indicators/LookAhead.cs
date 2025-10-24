using System;
namespace OpenTrader.Indicators
{
    public class LookAhead : DataSeries
    {
        private DataSeries ds;

        public LookAhead(DataSeries ds, int period, string description)
            : base(ds, description)
        {
            this.ds = ds;

            int _period = Math.Min(period, ds.Count);

            for (int bar = 0; bar < ds.Count-period; bar++)
            {
                this[bar] = ds[bar+period];
            }
        }

        public static LookAhead Series(DataSeries ds, int period, bool shouldCache = true)
        {
            //Build description
            string description = "LookAhead(" + ds.bars.Name + "," + ds.Description + "," + period.ToString() + ")";

            //See if it exists in the cache
            if (ds.Cache.ContainsKey(description))
                return ((WeakReference)ds.Cache[description]).Target as LookAhead;

            //Create SMA, cache it, return it
            if (shouldCache)
            {
                LookAhead lookAhead = new LookAhead(ds, period, description);
                ds.Cache.Add(description, new WeakReference(lookAhead, false));
                return lookAhead;
            }
            else
                return new LookAhead(ds, period, description);
        }
    }
}

