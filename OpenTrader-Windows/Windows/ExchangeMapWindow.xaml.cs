using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;

namespace OpenTrader.Windows
{
    public partial class ExchangeMapWindow : Window
    {
        public ExchangeMapWindow(List<ExchangeChoice> choices)
        {
            InitializeComponent();
            Rows.ItemsSource = choices;
        }

        private void Ok_Click(object sender, RoutedEventArgs e) => DialogResult = true;
    }

    // One row in the popup: a Sharesies exchange and where its stocks should go
    public class ExchangeChoice : INotifyPropertyChanged
    {
        public string Exchange { get; }
        public int Count { get; }
        public List<Data.DataSet> DataSets { get; }

        Data.DataSet? selectedDataSet;
        string suffix = "";
        bool include;

        public ExchangeChoice(string exchange, int count, List<Data.DataSet> dataSets)
        {
            Exchange = exchange;
            Count = count;
            DataSets = dataSets;

            // Suggest the dataset whose Exchange matches, if there is one
            SelectedDataSet = dataSets.FirstOrDefault(d =>
                string.Equals(d.Exchange?.Trim(), exchange, StringComparison.OrdinalIgnoreCase));
        }

        public Data.DataSet? SelectedDataSet
        {
            get => selectedDataSet;
            set
            {
                selectedDataSet = value;
                Suffix = GuessSuffix(value);
                Include = value != null;
                Changed(nameof(SelectedDataSet));
            }
        }

        public string Suffix
        {
            get => suffix;
            set { suffix = value ?? ""; Changed(nameof(Suffix)); }
        }

        public bool Include
        {
            get => include;
            set { include = value; Changed(nameof(Include)); }
        }

        // Existing datafiles carry the suffix in their YahooCode (ATM.NZ), so copy the commonest one
        // Existing datafiles carry the suffix in their YahooCode (ATM.NZ), so copy it,
        // but only when at least half the codes in the dataset have the same one
        static string GuessSuffix(Data.DataSet? dataSet)
        {
            if (dataSet == null)
                return "";

            var codes = dataSet.DataFiles?
                .Cast<Data.DataFile>()
                .Select(f => f.YahooCode)
                .Where(c => !string.IsNullOrEmpty(c) && !c.StartsWith("^"))
                .ToList();

            if (codes != null && codes.Count > 0)
            {
                var common = codes
                    .Where(c => c.LastIndexOf('.') > 0)
                    .GroupBy(c => c.Substring(c.LastIndexOf('.')))
                    .OrderByDescending(g => g.Count())
                    .FirstOrDefault();

                if (common != null && common.Count() * 2 >= codes.Count)
                    return common.Key;

                return "";
            }

            return dataSet.YahooSuffix ?? "";
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        void Changed(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}