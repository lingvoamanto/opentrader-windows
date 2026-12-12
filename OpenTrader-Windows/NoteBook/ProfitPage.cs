using System;
#if __MACOS__
using AppKit;
using CoreGraphics;
#endif
#if __WINDOWS__
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
#endif
using System.Collections.Generic;

namespace OpenTrader
{
#if __MACOS__
    public class ProfitPage : NSTabViewItem, ITraderPage
#endif
#if __WINDOWS__
    public class ProfitPage : TraderPage
#endif
    {
        TraderBook mTraderBook;
#if __MACOS__
        ProfitView mProfitView;
#endif
#if __WINDOWS__
        Canvas canvas;
        ParameterBar parameterBar;
#endif
        Bars mBars;
        List<Position> mPositions;
        public ParameterBar ParameterBar;

        public List<Position> Positions
        {
            set { mPositions = value; }
        }

        public Bars Bars
        {
            set { mBars = value; }
        }

        public PageType PageType
        {
            get { return PageType.Profit; }
        }

        public TraderBook TraderBook
        {
            get { return mTraderBook; }
            set { mTraderBook = value; }
        }

#if __MACOS__
        public void Show()
        {
            nint index = mTraderBook.IndexOf(this);
            if (index == nint.MaxValue)
            {
                mTraderBook.Add(this);
            }
        }

        public void Hide()
        {
            nint index = mTraderBook.IndexOf(this);
            if (index != nint.MaxValue)
            {
                mTraderBook.Remove(this);
            }
        }

        public void QueueDraw()
        {
            mProfitView.Display();
        }
#endif

#if __WINDOWS__
        override public void Show()
        {
            this.Visibility = System.Windows.Visibility.Visible;
        }

        public void Hide()
        {
            this.Visibility = System.Windows.Visibility.Hidden;
        }

        public void QueueDraw()
        {
            this.Show();
            this.UpdateLayout();
            ProfitPage_ExposeEvent(this, EventArgs.Empty);
        }
#endif

        public void ParameterChanged(object sender, EventArgs e)
        {
            QueueDraw();
        }

#if __MACOS__
        public void Display()
        {
            throw new NotImplementedException();
        }

        public ProfitPage(TraderBook traderBook, CGRect frameRect) : base()
        {
            mTraderBook = traderBook;
            mProfitView = new ProfitView(traderBook,frameRect);
            // mDrawingArea.ExposeEvent += ProfitPage_ExposeEvent;
            // ParameterBar = new ParameterBar(parent);
            this.View = mProfitView;
        }
#endif

#if __WINDOWS__
        public ProfitPage(TraderBook parent) : base(parent, PageType.Profit)
        {
            TraderBook = parent;
            this.parent = parent;

            StackPanel sp = new StackPanel() { Margin = new Thickness(0) };
            canvas = new Canvas();
            canvas.Height = 700;
            parameterBar = new ParameterBar(parent);
            sp.Children.Add(canvas);
            sp.Children.Add(parameterBar);
            base.Children.Add(sp);
            parent.OnParameterChanged += ParameterChanged;
            canvas.SizeChanged += (s, e) => ProfitPage_ExposeEvent(s, e);
        }

        void ProfitPage_ExposeEvent(object sender, EventArgs args)
        {
            // Don't draw while the optimiser is running
            if (mTraderBook != null && mTraderBook.DrawingPaused)
                return;

            double width = canvas.ActualWidth;
            double height = canvas.Height;

            // A white background to start
            canvas.Children.Clear();
            canvas.Background = new SolidColorBrush(Colors.White);

            if (width <= 0 || mBars == null || mPositions == null)
                return;

            try
            {
                // First and last bars touched by a closed position
                int first = mBars.Count;
                int last = 0;
                foreach (Position position in mPositions)
                {
                    if (position.Status == PositionStatus.Closed)
                    {
                        if (position.OpenBar < first) first = position.OpenBar;
                        if (position.CloseBar < first) first = position.CloseBar;
                        if (position.CloseBar > last) last = position.CloseBar;
                        if (position.OpenBar > last) last = position.OpenBar;
                    }
                }
                if (last <= first)
                    return;

                // Accumulated profit at each bar (Profit is already net of commission).
                // Profit is added from the bar the position CLOSED, so this is a true
                // equity curve: it only moves on the day profit is actually banked.
                // (The Cocoa version uses OpenBar, which shows each trade's outcome
                // at its entry bar. Useful for judging entries, but not an equity curve.)
                double[] worth = new double[last - first + 1];
                foreach (Position position in mPositions)
                {
                    if (position.Status == PositionStatus.Closed)
                    {
                        for (int bar = position.CloseBar; bar <= last; bar++)
                            worth[bar - first] += position.Profit;
                    }
                }

                double max = 0;
                double min = 0;
                for (int bar = first; bar <= last; bar++)
                {
                    if (worth[bar - first] < min) min = worth[bar - first];
                    if (worth[bar - first] > max) max = worth[bar - first];
                }
                double range = max - min;
                if (range <= 0)
                    return;

                // Profit bars: red below zero, green above
                var red = new SolidColorBrush(Color.FromRgb(255, 0, 0));
                var green = new SolidColorBrush(Color.FromRgb(0, 200, 0));
                double thickness = Math.Max(1.0, width / (last - first + 1));
                double zeroY = height - (0.0 - min) * height / range;

                for (int bar = first; bar <= last; bar++)
                {
                    double x = (bar - first) * width / (last - first);
                    var line = new Line();
                    line.Stroke = worth[bar - first] < 0 ? red : green;
                    line.StrokeThickness = thickness;
                    line.X1 = x;
                    line.X2 = x;
                    line.Y1 = height - (worth[bar - first] - min) * height / range;
                    line.Y2 = zeroY;
                    canvas.Children.Add(line);
                }

                // Closing price, on its own scale
                double pmax = mBars.Close[first];
                double pmin = mBars.Close[first];
                for (int bar = first + 1; bar <= last; bar++)
                {
                    double close = mBars.Close[bar];
                    if (close < pmin) pmin = close;
                    if (close > pmax) pmax = close;
                }
                double prange = pmax - pmin;
                if (prange > 0)
                {
                    var price = new Polyline();
                    price.Stroke = new SolidColorBrush(Colors.Black);
                    price.StrokeThickness = 1;
                    for (int bar = first; bar <= last; bar++)
                    {
                        price.Points.Add(new Point(
                            (bar - first) * width / (last - first),
                            height - (mBars.Close[bar] - pmin) * height / prange));
                    }
                    canvas.Children.Add(price);
                }
            }
            catch (Exception exception)
            {
                #region debug message
                System.Diagnostics.StackTrace stack = new System.Diagnostics.StackTrace(exception, true);
                string stringLineNumber = stack.GetFrame(0).GetFileLineNumber().ToString();
                string message = "(" + stringLineNumber + ") " + exception.Message;
                MessageBox.Show(message);
                #endregion
            }
        }
#endif
    }
}