using System;
using System.Windows;

namespace OpenTrader.Windows
{
    /// <summary>
    /// Interaction logic for DateRangeWindow.xaml
    /// </summary>
    public partial class DateRangeWindow : Window
    {
        public DateTime FromDate { get; private set; }
        public DateTime ToDate { get; private set; }

        public DateRangeWindow(DateTime? from = null, DateTime? to = null)
        {
            InitializeComponent();
            FromPicker.SelectedDate = from ?? DateTime.Today.AddYears(-1);
            ToPicker.SelectedDate = to ?? DateTime.Today;
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            if (FromPicker.SelectedDate is not DateTime from || ToPicker.SelectedDate is not DateTime to)
            {
                MessageBox.Show(this, "Please choose both a From and a To date.", "Date range");
                return;
            }

            if (from > to)
            {
                MessageBox.Show(this, "The From date must be on or before the To date.", "Date range");
                return;
            }

            FromDate = from;
            ToDate = to;
            DialogResult = true;
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}