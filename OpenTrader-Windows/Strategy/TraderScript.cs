using System;
using System.Collections.Generic;
using System.Drawing;
using OpenTrader.Data;
#if __MACOS__
using AppKit;
#endif
namespace OpenTrader
{

    public class TraderScript : BaseScript
    {


        public List<Pane> Panes = new(); // This is set in run anyway

        public Annotations Annotations = new(0); // This is set in run anyway

        public TraderBook TraderBook { get; set; }

        protected ChartType chartType;
        public ChartType ChartType
        {
            get { return chartType; }
        }

        public DataSet DataSet { get => TraderBook.mDataFile.DataSet; }

        override public Bars Bars
        {
            get
            {
                if (TraderBook == null)
                    return null;
                if (TraderBook.mDataFile == null)
                    return null;
                return chartType == ChartType.Week ? TraderBook.mDataFile.weekBars : TraderBook.mDataFile.Bars;
            }
        }

        public double CandleWidth
        {
            get => chartType == ChartType.Week ? (TraderBook.WeekChart == null ? 5 : TraderBook.WeekChart.CandleWidth) : TraderBook.DayChart.CandleWidth;
        }

        public List<DrawingItem> DrawingItems = new();

        public Pane VolumePane;
        public Pane PricePane;


        private ProfitPage profitpage
        {
            get
            {
                if (TraderBook == null)
                    return null;
                else
                {
                    return TraderBook.ProfitPage;
                }
            }
        }


        private EditorPage Editorpage
        {
            get
            {
                if (TraderBook == null)
                    return null;
                else
                {
                    return TraderBook.EditorPage;
                }
            }
        }

        public List<DataSet> DataSets
        {
            get 
            {
#if __MACOS__
                return (NSApplication.SharedApplication.Delegate as AppDelegate).DataSets; 
#endif
#if __WINDOWS__
                return MainWindow.DataSets;
#endif
            }
        }

        virtual public bool Alert(DataFile dataFile)
        {
            // var patterns = Indicators.Patterns.Pennant3(dataFile.bars.Close.ToArray());
            var patterns = Indicators.Patterns.HeadShouldersTop(dataFile.Bars.Close.ToArray());
            foreach (var pattern in patterns)
            {
                return true;
                try
                {
                    if (pattern.bars[^1] == dataFile.Bars.Close.Count - 1)
                    {
                        
                        return true;
                    }
                }
                catch(Exception e)
                {
                    System.Diagnostics.Debug.WriteLine("found " + dataFile.Description);
                }
            }

            return false;
            // throw new NotImplementedException();
        }

        void PlotPrices(Pane _pane, Bars bars)
        {
            DrawingItem item = new DrawingItem()
            {
                drawingmethod = DrawingMethod.PlotPrices,
                pane = _pane,
                parameters = new object[] { (object)bars }
            };
            DrawingItems.Add(item);
            _pane.DataSeriess.Add(bars.Open);
            _pane.DataSeriess.Add(bars.High);
            _pane.DataSeriess.Add(bars.Low);
            _pane.DataSeriess.Add(bars.Close);
        }


        public override Pane CreatePane(int size)
        {
            Pane pane = new Pane(size);
            Panes.Add(pane);
            return pane;
        }


        public TraderScript()
        {
        }

        protected override void Annotate(int bar, Position position)
        {
            Annotations[bar].position.Add(position);
        }

        protected override void SignalChanged(Position position)
        {
            TraderBook.OnSignalChanged(position);
        }

        // ---- drawing ---------------------------------------------------------------------------

        public override void PlotSeries(Pane _pane, DataSeries dataseries, System.Drawing.Color color, LineStyle linestyle, int thickness)
        {
            DrawingItem item = new DrawingItem()
            {
                drawingmethod = DrawingMethod.PlotSeries,
                pane = _pane,
                parameters = new object[] { (object)dataseries, (object)color, (object)linestyle, (object)thickness }
            };
            DrawingItems.Add(item);
            _pane.DataSeriess.Add(dataseries);
        }

        public override void PlotSeriesFillBand(Pane _pane, DataSeries dataseries1, DataSeries dataseries2, System.Drawing.Color linecolor, System.Drawing.Color bandcolor, LineStyle linestyle, int thickness)
        {
            DrawingItem item = new DrawingItem()
            {
                drawingmethod = DrawingMethod.PlotSeriesFillBand,
                pane = _pane,
                parameters = new object[] { (object)dataseries1, (object)dataseries2, (object)linecolor, (object)bandcolor, (object)linestyle, (object)thickness }
            };
            DrawingItems.Add(item);
            _pane.DataSeriess.Add(dataseries1);
            _pane.DataSeriess.Add(dataseries2);
        }

        public override void PlotSeriesOscillator(Pane _pane, DataSeries source, double overbought, double oversold, System.Drawing.Color overboughtColor, System.Drawing.Color oversoldColor, System.Drawing.Color color, LineStyle style, int width)
        {
            DrawingItem item = new DrawingItem()
            {
                drawingmethod = DrawingMethod.PlotSeriesOscillator,
                pane = _pane,
                parameters = new object[] { (object)source, (object)overbought, (object)oversold, (object)overboughtColor, (object)oversoldColor, (object)color, (object)style, (object)width }
            };
            DrawingItems.Add(item);
            _pane.DataSeriess.Add(source);
            _pane.SetRange(overbought, oversold);
        }

        public override void PlotPattern(int[] source, System.Drawing.Color color, LineStyle style, int width)
        {
            DrawingItem item = new DrawingItem()
            {
                drawingmethod = DrawingMethod.PlotPattern,
                pane = PricePane,
                parameters = new object[] { source, color, style, width }
            };
            DrawingItems.Add(item);
        }

        public override void DrawLine(Pane _pane, int bar1, double value1, int bar2, double value2, Color color, LineStyle style, int width)
        {
            DrawingItem item = new DrawingItem()
            {
                drawingmethod = DrawingMethod.DrawLine,
                pane = _pane,
                parameters = new object[] { (object)bar1, (object)value1, (object)bar2, (object)value2, (object)color, (object)style, (object)width }
            };
            DrawingItems.Add(item);
        }

        public override void DrawHorzLine(Pane _pane, double val, System.Drawing.Color color, LineStyle linestyle, int thickness)
        {
            DrawingItem item = new DrawingItem()
            {
                drawingmethod = DrawingMethod.DrawHorzLine,
                pane = _pane,
                parameters = new object[] { (object)val, (object)color, (object)linestyle, (object)thickness }
            };
            DrawingItems.Add(item);
        }

        public override void DrawPolygon(Pane _pane, Color color, Color fillColor, LineStyle style, int width, bool behindBars, params double[] coords)
        {
            DrawingItem item = new DrawingItem()
            {
                drawingmethod = DrawingMethod.DrawPolygon,
                pane = _pane,
                parameters = new object[] { (object)color, (object)fillColor, (object)style, (object)width, (object)behindBars, (object)coords },
                behind = behindBars
            };
            DrawingItems.Add(item);
        }

        public override void SetBackgroundColor(int bar, System.Drawing.Color color)
        {
            Annotations[bar].backgroundcolor = color;
        }

        public override void DrawCircle(int bar, double price, System.Drawing.Color color)
        {
            Annotations[bar].shapes.Add(new ShapeDetail(Shape.Circle, price, color));
        }

        public override void DrawLabel(Pane pane, string label, System.Drawing.Color color)
        {
            ColorString panelabel = new ColorString()
            {
                Text = label,
                Color = color
            };
            pane.PaneLabels.Add(panelabel);
        }

        public override void AnnotateBar(string text, int bar, bool above, System.Drawing.Color fontcolor, System.Drawing.Color background, Font? font = null)
        {
            ColorString colorstring = new ColorString()
            {
                Text = text,
                Above = above,
                Font = font,
                Color = fontcolor,
                Background = background
            };
            Annotations[bar].colorstring.Add(colorstring);
        }

        public void Run(ChartType chartType=ChartType.Day)
        {
            this.chartType = chartType;
            if (Bars == null)
                return;

            Bars.ClearCache();

            DrawingItems = new List<DrawingItem>();
            Panes = new List<Pane>();
            Positions = new List<Position>();
            Annotations = new Annotations(Bars.Count);

            VolumePane = CreatePane(10);
            PricePane = CreatePane(90);
            PlotSeries(VolumePane, Bars.Volume, System.Drawing.Color.Black, LineStyle.Histogram, 0);
            PlotPrices(PricePane, Bars);

            try
            {
                Execute();
            }
            catch (Exception debugException)
            {
                var stack = new System.Diagnostics.StackTrace(debugException, true);
                string message = debugException.Message; 
                if (stack != null)
                {
                    var frame = stack.GetFrame(2);
                    if (frame != null)
                    {
                        message = $"{frame.GetFileLineNumber()} {frame.GetFileName()} {message}";
                    }
                } 

                this.TraderBook.EditorPage.WriteLine(message + " when trying to execute");
            }

            // Only the day chart feeds the Positions and Profit pages. The week script
            // runs on week bars, so its bar numbers mean something different.
            if (!TraderBook.DrawingPaused && chartType == ChartType.Day)
            {
                if (Positions.Count > 0)
                {
                    TraderBook.PositionPage.Positions = Positions;
                    TraderBook.ProfitPage.Bars = TraderBook.mDataFile.Bars;
                    TraderBook.ProfitPage.Positions = Positions;
                    TraderBook.PositionPage.Show();
                    TraderBook.ProfitPage.Show();
                }
                else
                {
                    TraderBook.PositionPage.Positions = null;
                    TraderBook.ProfitPage.Positions = null;
                    TraderBook.PositionPage.Hide();
                    TraderBook.ProfitPage.Hide();
                }

                profitpage.QueueDraw();
            }

        }

        public void LogWriteLine(string text) => TraderBook.LogWriteLine(text);
    }
}

