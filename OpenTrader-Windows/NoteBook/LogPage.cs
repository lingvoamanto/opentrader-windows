using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace OpenTrader
{

    public class LogPage : TraderPage
    {

        TextBox textBox;

        public PageType PageType
        {
            get { return OpenTrader.PageType.Log; }
        }


        public TraderBook TraderBook { get; set; }


        public void WriteLine(string text)
        {
            // AppendText is much cheaper than Text = Text + ... on a long log
            textBox.AppendText(text + "\r\n");
            textBox.ScrollToEnd();
            Repaint();
        }

        public void Write(string text)
        {
            textBox.AppendText(text);
            textBox.ScrollToEnd();
            Repaint();
        }

        // Optimise() runs on the UI thread, so let WPF paint what we just added.
        // Render priority handles drawing only; it does not process clicks or keys.
        void Repaint()
        {
            Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.Render, new Action(() => { }));
        }

        public LogPage(TraderBook traderBook) : base(traderBook, PageType.Log)
        {
            TraderBook = traderBook;

            textBox = new TextBox
            {
                IsReadOnly = true,
                AcceptsReturn = true,
                TextWrapping = TextWrapping.NoWrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                FontFamily = new FontFamily("Consolas")
            };

            // The missing step: put the text box on the page
            this.Children.Add(textBox);
        }

    }
}