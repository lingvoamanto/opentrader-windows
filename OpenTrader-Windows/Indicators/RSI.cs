using Microsoft.CodeAnalysis;
using System;
namespace OpenTrader.Indicators
{
    public enum RSICalculation
    {
        Modern = 0, Canonical = 1
    }

    public class RSI : DataSeries
    {
        private void Canonical(DataSeries source, int period)
        {
            double gain = 0.0, loss = 0.0;

            for (int i = 1; i <= period; i++)
            {
                double change = source[i] - source[i - 1];
                if (change > 0) gain += change;
                else loss -= change;
            }

            gain /= period;
            loss /= period;

            double rs = gain / (loss == 0 ? 1e-10 : loss);
            base[period] = 100 - (100 / (1 + rs));

            for (int i = period + 1; i < source.Count; i++)
            {
                double change = source[i] - source[i - 1];
                double currentGain = change > 0 ? change : 0;
                double currentLoss = change < 0 ? -change : 0;

                gain = ((gain * (period - 1)) + currentGain) / period;
                loss = ((loss * (period - 1)) + currentLoss) / period;

                rs = gain / (loss == 0 ? 1e-10 : loss);
                base[i] = 100 - (100 / (1 + rs));
            }
        }

        private void Modern(DataSeries source, int period)
        {
            var mma = MMA.Series(source, period);

            double gain = 0.0, loss = 0.0;

            for (int i = 1; i <= period; i++)
            {
                double change = mma[i] - mma[i - 1];
                if (change > 0) gain += change;
                else loss -= change;
            }

            gain /= period;
            loss /= period;

            double rs = gain / (loss == 0 ? 1e-10 : loss);
            base[period] = 100 - (100 / (1 + rs));

            for (int i = period + 1; i < mma.Count; i++)
            {
                double change = mma[i] - mma[i - 1];
                double currentGain = change > 0 ? change : 0;
                double currentLoss = change < 0 ? -change : 0;

                gain = ((gain * (period - 1)) + currentGain) / period;
                loss = ((loss * (period - 1)) + currentLoss) / period;

                rs = gain / (loss == 0 ? 1e-10 : loss);
                base[i] = 100 - (100 / (1 + rs));
            }
        }

        public RSI(DataSeries source, int period, RSICalculation calcType, string description) : base(source, description)
        {
            base.FirstValidValue = period + source.FirstValidValue;
             
            switch(calcType)
            {
                case RSICalculation.Canonical:
                    Canonical(source, period);
                    break;
                case RSICalculation.Modern:
                    Modern(source, period);
                    break;
            }
        }

    public static RSI Series(DataSeries source, int period, RSICalculation calcType = RSICalculation.Modern, bool shouldCache = true)
        {
            string key = $"RSI({source.bars.Name},{source.Description},{period},{calcType})";

            if (source.Cache.ContainsKey(key))
                return ((WeakReference)source.Cache[key]).Target as RSI;

            RSI rsi = new RSI(source, period, calcType, key);

            if (shouldCache)
                source.Cache.Add(key, new WeakReference(rsi, false));

            return rsi;
        }
    }
}

