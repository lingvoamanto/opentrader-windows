using System;
using System.Collections.Generic;
using System.Drawing;

namespace OpenTrader
{
    /// <summary>
    /// The bare bones of a strategy script: bars, parameters, positions, the buy/sell helpers
    /// and the cross-over tests. No panes, no drawing, no TraderBook and no UI, so a script
    /// that inherits from it can be run on any thread, one instance per worker.
    ///
    /// The plotting and annotation calls are virtual and do nothing here, so the same
    /// Execute() source compiles and runs quietly when optimising. TraderScript overrides
    /// them with the real drawing versions.
    /// </summary>
    public class BaseScript
    {


        public StrategyParameters StrategyParameters = new StrategyParameters();
        public List<Position> Positions;

        // TraderScript overrides this to go through the TraderBook (day or week bars).
        public virtual Bars Bars { get; set; }

        protected DataSeries Open { get { return Bars.Open; } }
        protected DataSeries High { get { return Bars.High; } }
        protected DataSeries Low { get { return Bars.Low; } }
        protected DataSeries Close { get { return Bars.Close; } }

        public StrategyParameter CreateParameter(string name, double value, double start, double stop, double step)
        {
            StrategyParameter parameter = new StrategyParameter(StrategyParameters)
            {
                Name = name,
                Value = value,
                Start = start,
                Stop = stop,
                Step = step
            };

            StrategyParameters.Add(parameter);
            return parameter;
        }


        virtual public double GetFitness()
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Give a worker its bars. The price data can be shared between workers; the indicator
        /// cache must not be (see the note on Bars).
        /// </summary>
        public void SetBars(Bars bars)
        {
            Bars = bars;
        }

        /// <summary>
        /// One quiet run of the strategy: no panes, no drawing, no annotations, no UI.
        /// Deliberately NOT called Run, because TraderBook looks TraderScript.Run up by name
        /// with reflection and a second method of that name would make the lookup ambiguous.
        /// Exceptions are left for the caller to handle.
        /// </summary>
        public void Evaluate()
        {
            if (Bars == null)
                return;

            Bars.ClearCache();
            Positions = new List<Position>();
            Execute();
        }

        // ---- hooks that TraderScript overrides ------------------------------------------------

        // Record a position against a bar (TraderScript puts it in Annotations[bar]).
        protected virtual void Annotate(int bar, Position position)
        {
        }

        // Tell the world a position has changed (TraderScript calls traderbook.OnSignalChanged).
        protected virtual void SignalChanged(Position position)
        {
        }

        // ---- positions ------------------------------------------------------------------------

        protected Position LastActivePosition
        {
            get
            {
                for (int i = Positions.Count - 1; i >= 0; i--)
                {
                    if (Positions[i].Status == PositionStatus.Active)
                        return Positions[i];
                }
                return null;
            }
        }

        public List<Position> AllPositions
        {
            get { return Positions; }
        }

        protected Position BuyAtMarket(int bar)
        {
            Position position = new Position(bar, Bars.Open[bar], PositionType.LongPosition);
            Positions.Add(position);
            Annotate(bar, position);
            SignalChanged(position);
            return position;
        }

        protected Position BuyAtMarket(int bar, string Signal)
        {
            Position position = new Position(bar, Bars.Open[bar], PositionType.LongPosition);
            position.OpenSignal = Signal;
            Positions.Add(position);
            Annotate(bar, position);
            SignalChanged(position);
            return position;
        }

        protected void SellAtMarket(int bar, Position position)
        {
            if (position != null)
            {
                position.Close(bar, Bars.Open[bar]);
                Annotate(bar, position);
            }
        }

        protected void SellAtMarket(int bar, Position position, string Signal)
        {
            if (position != null)
            {
                position.Close(bar, Bars.Open[bar]);
                position.CloseSignal = Signal;
                Annotate(bar, position);
            }
        }

        protected void SellAtMarket(int bar, List<Position> positions)
        {
            foreach (Position position in positions)
            {
                if (position.Status == PositionStatus.Active)
                {
                    SellAtMarket(bar, position);
                }
            }
        }

        protected void SellAtMarket(int bar, List<Position> positions, string Signal)
        {
            foreach (Position position in positions)
            {
                if (position.Status == PositionStatus.Active)
                {
                    SellAtMarket(bar, position);
                    position.CloseSignal = Signal;
                    Annotate(bar, position);
                }
            }
        }

        protected Position BuyAtClose(int bar)
        {
            Position position = new Position(bar, Bars.Close[bar], PositionType.LongPosition);
            Positions.Add(position);
            Annotate(bar, position);
            SignalChanged(position);
            return position;
        }

        protected Position BuyAtClose(int bar, string signal)
        {
            Position position = new Position(bar, Bars.Close[bar], PositionType.LongPosition);
            position.OpenSignal = signal;
            Positions.Add(position);
            Annotate(bar, position);
            SignalChanged(position);
            return position;
        }

        protected void SellAtClose(int bar, Position position)
        {
            position.Close(bar, Bars.Close[bar]);
            Annotate(bar, position);
            SignalChanged(position);
        }

        protected void SellAtClose(int bar, Position position, string signal)
        {
            position.Close(bar, Bars.Close[bar]);
            position.CloseSignal = signal;
            Annotate(bar, position);
        }

        protected void SellAtClose(int bar, List<Position> positions)
        {
            foreach (Position position in positions)
            {
                if (position.Status == PositionStatus.Active)
                    SellAtClose(bar, position);
            }
        }

        protected Position ShortAtMarket(int bar)
        {
            Position position = new Position(bar, Bars.Open[bar], PositionType.ShortPosition);
            Positions.Add(position);
            Annotate(bar, position);
            SignalChanged(position);
            return position;
        }

        protected void CoverAtMarket(int bar, Position position)
        {
            position.Close(bar, Bars.Open[bar]);
            Annotate(bar, position);
        }

        protected void CoverAtMarket(int bar, List<Position> positions)
        {
            foreach (Position position in positions)
            {
                if (position.Status == PositionStatus.Active)
                    CoverAtMarket(bar, position);
            }
        }

        protected Position ShortAtClose(int bar)
        {
            Position position = new Position(bar, Bars.Close[bar], PositionType.ShortPosition);
            Positions.Add(position);
            Annotate(bar, position);
            SignalChanged(position);
            return position;
        }

        protected Position ShortAtClose(int bar, string signal)
        {
            Position position = new Position(bar, Bars.Close[bar], PositionType.ShortPosition);
            position.OpenSignal = signal;
            Positions.Add(position);
            Annotate(bar, position);
            SignalChanged(position);
            return position;
        }

        protected void CoverAtClose(int bar, Position position, string signal)
        {
            position.Close(bar, Bars.Close[bar]);
            position.CloseSignal = signal;
            Annotate(bar, position);
        }

        protected void CoverAtClose(int bar, Position position)
        {
            position.Close(bar, Bars.Close[bar]);
            Annotate(bar, position);
        }

        protected void CoverAtClose(int bar, List<Position> positions)
        {
            foreach (Position position in positions)
            {
                if (position.Status == PositionStatus.Active)
                    CoverAtClose(bar, position);
            }
        }

        // ---- crossings ------------------------------------------------------------------------

        protected bool CrossOver(int bar, DataSeries dataseries, double threshold)
        {
            if (bar > 0 && bar < dataseries.Count)
                return dataseries[bar - 1] < threshold && dataseries[bar] > threshold;
            else
                return false;
        }

        protected bool CrossUnder(int bar, DataSeries dataseries, double threshold)
        {
            if (bar > 0 && bar < dataseries.Count)
                return dataseries[bar - 1] > threshold && dataseries[bar] < threshold;
            else
                return false;
        }

        protected bool CrossOver(int bar, DataSeries dataseries, DataSeries threshold)
        {
            if (bar > 0 && bar < dataseries.Count)
                return dataseries[bar - 1] < threshold[bar - 1] && dataseries[bar] > threshold[bar];
            else
                return false;
        }

        protected bool CrossUnder(int bar, DataSeries dataseries, DataSeries threshold)
        {
            if (bar > 0 && bar < dataseries.Count)
                return dataseries[bar - 1] > threshold[bar - 1] && dataseries[bar] < threshold[bar];
            else
                return false;
        }

        // ---- drawing: quiet versions, overridden by TraderScript -------------------------------

        // A real Pane (cheap data holder, I have assumed) so scripts that keep or pass the
        // result around still work. TraderScript overrides this to add it to its Panes list.
        public virtual Pane CreatePane(int size)
        {
            return new Pane(size);
        }

        public virtual void PlotSeries(Pane _pane, DataSeries dataseries, System.Drawing.Color color, LineStyle linestyle, int thickness)
        {
        }

        public virtual void PlotSeriesFillBand(Pane _pane, DataSeries dataseries1, DataSeries dataseries2, System.Drawing.Color linecolor, System.Drawing.Color bandcolor, LineStyle linestyle, int thickness)
        {
        }

        public virtual void PlotSeriesOscillator(Pane _pane, DataSeries source, double overbought, double oversold, System.Drawing.Color overboughtColor, System.Drawing.Color oversoldColor, System.Drawing.Color color, LineStyle style, int width)
        {
        }

        public virtual void PlotPattern(int[] source, System.Drawing.Color color, LineStyle style, int width)
        {
        }

        public virtual void DrawLine(Pane _pane, int bar1, double value1, int bar2, double value2, Color color, LineStyle style, int width)
        {
        }

        public virtual void DrawHorzLine(Pane _pane, double val, System.Drawing.Color color, LineStyle linestyle, int thickness)
        {
        }

        public virtual void DrawPolygon(Pane _pane, Color color, Color fillColor, LineStyle style, int width, bool behindBars, params double[] coords)
        {
        }

        public virtual void SetBackgroundColor(int bar, System.Drawing.Color color)
        {
        }

        public virtual void DrawCircle(int bar, double price, System.Drawing.Color color)
        {
        }

        public virtual void DrawLabel(Pane pane, string label, System.Drawing.Color color)
        {
        }

        public virtual void AnnotateBar(string text, int bar, bool above, System.Drawing.Color fontcolor, System.Drawing.Color background, Font? font = null)
        {
        }

        virtual public void Execute()
        {
        }

    }
}