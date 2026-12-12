using OpenTrader.Data;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace OpenTrader.Windows
{


    /// <summary>
    /// Interaction logic for BarsWindow.xaml
    /// </summary>
    public partial class BarsWindow : Window
    {
        Data.DataFile? dataFile;
        List<Data.Trade>? trades;
        List<Data.Trade>? deletedTrades;
        List<Bar>? bars;

        public Data.DataFile? DataFile
        {
            get => dataFile;
            set
            {
                dataFile = value;
                UpdateDataGrid();
            }
        }

        public BarsWindow()
        {
            InitializeComponent();
        }

        private void UpdateDataGrid()
        {
            if (dataFile == null)
                return;

            trades = Data.Trade.GetYahooCode(dataFile.YahooCode);
            trades.Sort((x, y) => x.Date.CompareTo(y.Date));
            deletedTrades = new List<Data.Trade>();

            bars = Bar.GetEquals("YahooCode", dataFile.YahooCode);

            BarsGrid.ItemsSource = new ObservableCollection<Bar>(bars);
        }

        private void BarsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }


        private void BarsGrid_PreviewKeyUp(object sender, KeyEventArgs e)
        {
            // Don't delete rows while a cell is being edited
            if (e.Key != Key.Delete || e.OriginalSource is TextBox)
                return;

            DeleteSelected();
            e.Handled = true;
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            DeleteSelected();
        }

        private void DeleteSelected()
        {
            if (dataFile == null)
                return;

            var selected = BarsGrid.SelectedItems.OfType<Bar>().ToList();
            if (selected.Count == 0)
                return;

            var answer = MessageBox.Show(this,
                $"Delete {selected.Count} bar(s) from {dataFile.YahooCode}? This cannot be undone.",
                "Delete bars", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (answer != MessageBoxResult.Yes)
                return;

            var firstDate = selected.Min(b => b.Date);
            dataFile.DeleteBars(selected.Select(b => b.Date));

            if (BarsGrid.ItemsSource is ObservableCollection<Bar> collection)
            {
                foreach (var bar in selected)
                {
                    collection.Remove(bar);
                    bars?.Remove(bar);
                }
            }

            if (dataFile.Bars.Count > 0)
                dataFile.UpdateWeeks(firstDate);
            dataFile.OnChanged(null);
        }
    }
}