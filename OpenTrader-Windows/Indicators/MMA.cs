using Accord.Statistics.Moving;
using ILGPU.Algorithms;
using Svg.ExCSS;
using System;
using static Accord.Math.FourierTransform;
using System.Runtime.Intrinsics.X86;
using System.Windows.Forms;
using System.Windows;
namespace OpenTrader.Indicators
{
    // Wilder’s moving average(WMA) is a smoothed moving average.It assigns greater importance to recent data points
    // while still incorporating older prices. Therefore, the indicator is adept at identifying trends while avoiding
    // the impact of short-term price changes.It can be used with other indicators to confirm the direction of each
    // trend. A specific period of the WMA can yield almost the same values as a shorter EMA, highlighting their similarity.


    public class MMA : DataSeries
    {
        private DataSeries source;
        private int period;

        public MMA(DataSeries source, int period, EMACalculation calcType, string description) : base(source, description)
        {
            this.source = source;
            this.period = period;
            base.FirstValidValue = (period - 1) + source.FirstValidValue;

            if (period < base.Count)
            {

                base[0] = source[0];
                for (int i = 1; i < period; i++)
                {
                    base[i] = (source[i - 1] * (i - 1) + source[i]) / i;
                }

                double mma = base[period - 1];
                for (int i = period; i < source.Count; i++)
                {
                    mma = ((mma * (period - 1)) + source[i]) / period;
                    base[i] = mma;
                }
            }
        }

        public static MMA Series(DataSeries source, int period, bool shouldCache = true)
        {
            string key = $"MMA({source.bars.Name},{source.Description},{period})";

            if (source.Cache.ContainsKey(key))
                return ((WeakReference)source.Cache[key]).Target as MMA;

            MMA mma = new MMA(source, period, key);

            if (shouldCache)
                source.Cache.Add(key, new WeakReference(mma, false));

            return mma;
        }
    }
}




