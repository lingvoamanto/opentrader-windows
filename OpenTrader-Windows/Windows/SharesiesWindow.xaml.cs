using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace OpenTrader.Windows
{
    /// <summary>
    /// Interaction logic for SharesiesWindow.xaml
    /// </summary>
    public partial class SharesiesWindow : Window
    {
        const string Host = "https://app.sharesies.nz";
        const string DefaultDomain = "app.sharesies.nz";

        Data.DataFile? dataFile;
        Sharesies sharesies;
        bool ready;
        CancellationTokenSource? importCancel;

        // Set this from wherever the window is opened, to the app's own datasets
        public Data.DataSets? DataSets { get; set; } = MainWindow.DataSets;

        public Data.DataFile? DataFile
        {
            get => dataFile;

            set
            {
                dataFile = value;
                Navigate();
            }
        }

        public SharesiesWindow(Data.DataFile? dataFile)
        {
            InitializeComponent();
            this.dataFile = dataFile;
            Loaded += async (s, e) => await InitializeAsync();
        }

        // Order matters: browser engine ready -> log in -> copy cookies in -> navigate.
        private async System.Threading.Tasks.Task InitializeAsync()
        {
            try
            {
                await WebView.EnsureCoreWebView2Async();

                sharesies = new Sharesies();
                await sharesies.Authenticate(MainWindow.SharesiesUser.Value, MainWindow.SharesiesPassword.Value);
                await sharesies.Check();

                CopyCookiesToBrowser();
                ready = true;
                ImportButton.IsEnabled = true;
                CleanupButton.IsEnabled = true;
                Navigate();
            }
            catch (Exception ex)
            {
                DebugHelper.WriteLine(ex);
                MessageBox.Show(this, "Could not sign in to Sharesies: " + ex.Message, "Sharesies");
            }
        }

        private void CopyCookiesToBrowser()
        {
            var manager = WebView.CoreWebView2.CookieManager;
            foreach (Cookie c in sharesies.Cookies)
            {
                string domain = string.IsNullOrWhiteSpace(c.Domain) ? DefaultDomain : c.Domain.Trim();
                string path = string.IsNullOrWhiteSpace(c.Path) ? "/" : c.Path.Trim();

                var cookie = manager.CreateCookie(c.Name.Trim(), c.Value, domain, path);
                cookie.IsSecure = c.Secure;
                cookie.IsHttpOnly = c.HttpOnly;
                if (c.Expires != DateTime.MinValue)
                    cookie.Expires = c.Expires;

                manager.AddOrUpdateCookie(cookie);
            }
        }

        private void Navigate()
        {
            if (!ready)
                return;     // InitializeAsync will navigate once cookies are in place

            string source = dataFile != null
                ? Host + "/invest/" + dataFile.Name.ToLower()
                : Host + "/portfolio";

            WebView.CoreWebView2.Navigate(source);
        }

        #region Import stocks

        private async void ImportButton_Click(object sender, RoutedEventArgs e)
        {
            if (DataSets == null)
            {
                MessageBox.Show(this, "This window has not been given the datasets.", "Sharesies");
                return;
            }

            ImportButton.IsEnabled = false;
            CancelButton.Visibility = Visibility.Visible;
            importCancel = new CancellationTokenSource();
            try
            {
                await ImportStocksAsync(importCancel.Token);
            }
            catch (Exception ex)
            {
                DebugHelper.WriteLine(ex);
                StatusText.Text = "Import failed: " + ex.Message;
            }
            finally
            {
                CancelButton.Visibility = Visibility.Collapsed;
                ImportButton.IsEnabled = true;
                importCancel?.Dispose();
                importCancel = null;
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e) => importCancel?.Cancel();

        private class ImportStats
        {
            public string DataSetName = "";
            public List<string> Created = new List<string>();
            public int Existing, NotStocks, CouldNotCheck;
        }

        private async Task ImportStocksAsync(CancellationToken token)
        {
            StatusText.Text = "Getting the instrument list from Sharesies...";
            var instruments = await sharesies.InstrumentList();

            var byExchange = instruments
                .Where(i => !string.IsNullOrWhiteSpace(i.Symbol) && !string.IsNullOrWhiteSpace(i.Exchange)
                            && string.Equals(i.InstrumentType, "equity", StringComparison.OrdinalIgnoreCase))
                .GroupBy(i => i.Exchange.Trim())
                .OrderBy(g => g.Key)
                .ToDictionary(g => g.Key, g => g.ToList());

            var allDataSets = DataSets!.Cast<Data.DataSet>().ToList();
            var choices = byExchange
                .Select(pair => new ExchangeChoice(pair.Key, pair.Value.Count, allDataSets))
                .ToList();

            var dialog = new ExchangeMapWindow(choices) { Owner = this };
            if (dialog.ShowDialog() != true)
            {
                StatusText.Text = "Cancelled.";
                return;
            }

            var stats = new Dictionary<string, ImportStats>();
            bool cancelled = false, rateLimited = false;

            try
            {
                foreach (var choice in choices.Where(c => c.Include && c.SelectedDataSet != null))
                {
                    var dataSet = choice.SelectedDataSet!;
                    var stat = new ImportStats { DataSetName = dataSet.Name };
                    stats[choice.Exchange] = stat;

                    var have = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var file in dataSet.DataFiles.Cast<Data.DataFile>())
                    {
                        if (!string.IsNullOrEmpty(file.YahooCode))
                            have.Add(file.YahooCode);
                    }

                    foreach (var instrument in byExchange[choice.Exchange])
                    {
                        token.ThrowIfCancellationRequested();

                        string symbol = instrument.Symbol.Trim();
                        string code = symbol + choice.Suffix.Trim();
                        if (have.Contains(code))
                        {
                            stat.Existing++;
                            continue;
                        }

                        StatusText.Text = choice.Exchange + ": checking " + code + " (" + stat.Created.Count + " created here)";
                        var (outcome, type) = await GetYahooInstrumentTypeAsync(code);

                        if (outcome == YahooCheck.RateLimited)
                        {
                            rateLimited = true;
                            break;
                        }
                        if (outcome == YahooCheck.Failed)
                        {
                            stat.CouldNotCheck++;
                            continue;
                        }
                        if (outcome == YahooCheck.NotFound || type != "EQUITY")
                        {
                            stat.NotStocks++;
                            continue;
                        }

                        // Same constructor as the "Add data file" menu item
                        var newFile = new Data.DataFile(dataSet.DataFiles, "", "")
                        {
                            Name = symbol,
                            Description = instrument.Name ?? instrument.Description ?? "",
                            YahooCode = code,
                            YahooStart = new DateTime(1900, 1, 1),
                            DatasetGuid = dataSet.Guid,
                            TradingPrompt = "",
                            TradingNotes = ""
                        };
                        if (newFile.Guid == Guid.Empty)
                            newFile.Guid = Guid.NewGuid();
                        newFile.Initialise();

                        // MainWindow's ObjectSaved handler adds it to the tree and to the dataset
                        if (newFile.Save())
                        {
                            Data.DataFile.Hash.Add(newFile, newFile.Id);
                            have.Add(code);
                            stat.Created.Add(code);
                        }

                        await Task.Delay(150, token);   // go gently on Yahoo
                    }

                    if (rateLimited)
                        break;
                }
            }
            catch (OperationCanceledException)
            {
                cancelled = true;
            }

            // One line on the status bar...
            int created = stats.Values.Sum(s => s.Created.Count);
            int existing = stats.Values.Sum(s => s.Existing);
            int notStocks = stats.Values.Sum(s => s.NotStocks);
            int couldNotCheck = stats.Values.Sum(s => s.CouldNotCheck);
            StatusText.Text = (cancelled ? "Cancelled. " : "") + (rateLimited ? "Stopped: Yahoo is limiting requests. " : "") +
                              "Created " + created + "; already there " + existing +
                              "; not a stock or not on Yahoo " + notStocks + "; could not check " + couldNotCheck + ".";

            // ...and the detail, exchange by exchange
            var sb = new StringBuilder();
            if (cancelled)
                sb.AppendLine("The import was cancelled part-way.");
            if (rateLimited)
                sb.AppendLine("Yahoo started limiting requests, so the import stopped part-way. Try again later.");
            if (cancelled || rateLimited)
                sb.AppendLine();

            foreach (var pair in stats)
            {
                var s = pair.Value;
                sb.AppendLine(pair.Key + " -> " + s.DataSetName + ": " + s.Created.Count + " created, " +
                              s.Existing + " already there, " + s.NotStocks + " not a stock or not on Yahoo, " +
                              s.CouldNotCheck + " could not check");
                if (s.Created.Count > 0)
                {
                    sb.Append("    New: " + string.Join(", ", s.Created.Take(20)));
                    if (s.Created.Count > 20)
                        sb.Append(" ... and " + (s.Created.Count - 20) + " more");
                    sb.AppendLine();
                }
            }

            var skipped = choices.Where(c => !stats.ContainsKey(c.Exchange)).Select(c => c.Exchange).ToList();
            if (skipped.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("Not imported: " + string.Join(", ", skipped));
            }

            MessageBox.Show(this, sb.ToString(), "Sharesies import");
        }

        List<Sharesies.Instrument>? instrumentCache;

        // The list is slow to fetch, so keep it for the life of the window
        private async Task<List<Sharesies.Instrument>> GetInstrumentsAsync()
        {
            instrumentCache ??= await sharesies.InstrumentList();
            return instrumentCache;
        }

        private async void CleanupButton_Click(object sender, RoutedEventArgs e)
        {
            if (DataSets == null)
            {
                MessageBox.Show(this, "This window has not been given the datasets.", "Sharesies");
                return;
            }

            ImportButton.IsEnabled = false;
            CleanupButton.IsEnabled = false;
            try
            {
                await RemoveNonStocksAsync();
            }
            catch (Exception ex)
            {
                DebugHelper.WriteLine(ex);
                StatusText.Text = "Clean-up failed: " + ex.Message;
            }
            finally
            {
                ImportButton.IsEnabled = true;
                CleanupButton.IsEnabled = true;
            }
        }

        private async Task RemoveNonStocksAsync()
        {
            StatusText.Text = "Getting the instrument list from Sharesies...";
            var instruments = await GetInstrumentsAsync();
            var allDataSets = DataSets!.Cast<Data.DataSet>().ToList();

            var candidates = new List<(Data.DataFile file, Data.DataSet dataSet)>();
            var inTrading = new List<string>();

            // Instruments that are not stocks, by exchange. The dataset and suffix are
            // worked out the same way as the import popup suggests them.
            var nonStocks = instruments
                .Where(i => !string.IsNullOrWhiteSpace(i.Symbol) && !string.IsNullOrWhiteSpace(i.Exchange)
                            && !string.Equals(i.InstrumentType, "equity", StringComparison.OrdinalIgnoreCase))
                .GroupBy(i => i.Exchange.Trim());

            foreach (var group in nonStocks)
            {
                var choice = new ExchangeChoice(group.Key, group.Count(), allDataSets);
                if (choice.SelectedDataSet == null)
                    continue;

                var dataSet = choice.SelectedDataSet;
                var wanted = new HashSet<string>(
                    group.Select(i => i.Symbol.Trim() + choice.Suffix.Trim()),
                    StringComparer.OrdinalIgnoreCase);

                foreach (var f in dataSet.DataFiles.Cast<Data.DataFile>().Where(f => wanted.Contains(f.YahooCode ?? "")))
                {
                    if (f.IsTrading)
                        inTrading.Add(f.YahooCode);
                    else
                        candidates.Add((f, dataSet));
                }
            }

            if (candidates.Count == 0)
            {
                StatusText.Text = "Nothing to remove.";
                MessageBox.Show(this, "No data files were found that Sharesies says are not stocks.", "Remove non-stocks");
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine("Sharesies says these data files are not stocks:");
            foreach (var g in candidates.GroupBy(c => c.dataSet.Name))
            {
                sb.AppendLine();
                sb.AppendLine(g.Key + " (" + g.Count() + "):");
                sb.AppendLine("    " + string.Join(", ", g.Select(c => c.file.YahooCode).Take(40)) +
                              (g.Count() > 40 ? " ... and " + (g.Count() - 40) + " more" : ""));
            }
            if (inTrading.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("Left alone because you are trading them: " + string.Join(", ", inTrading));
            }
            sb.AppendLine();
            sb.AppendLine("Remove them?");

            if (MessageBox.Show(this, sb.ToString(), "Remove non-stocks",
                                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            {
                StatusText.Text = "Nothing removed.";
                return;
            }

            int removed = 0;
            foreach (var (file, _) in candidates)
            {
                file.Remove();   // MainWindow's ObjectRemoved takes it out of the dataset and the tree
                removed++;
            }
            StatusText.Text = "Removed " + removed + " data files.";
        }

        enum YahooCheck { Ok, NotFound, Failed, RateLimited }

        // Asks Yahoo what kind of instrument the code is, e.g. "EQUITY" or "ETF"
        private static async Task<(YahooCheck result, string? type)> GetYahooInstrumentTypeAsync(string code)
        {
            string url = "https://query1.finance.yahoo.com/v8/finance/chart/" + Uri.EscapeDataString(code) + "?range=1d&interval=1d";
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.Timeout = 30000;
            request.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            request.CookieContainer = new CookieContainer();
            foreach (var cookie in Data.YahooReader.Cookies)
                request.CookieContainer.Add(cookie);
            request.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/137.0.0.0 Safari/537.36 Edg/137.0.0.0";

            try
            {
                using (var response = (HttpWebResponse)await request.GetResponseAsync())
                using (var reader = new StreamReader(response.GetResponseStream()))
                {
                    string json = await reader.ReadToEndAsync();
                    var results = JObject.Parse(json)["chart"]?["result"] as JArray;
                    var meta = results != null && results.Count > 0 ? results[0]["meta"] : null;
                    return (YahooCheck.Ok, (string?)meta?["instrumentType"]);
                }
            }
            catch (WebException ex) when (ex.Response is HttpWebResponse r)
            {
                if (r.StatusCode == HttpStatusCode.NotFound)
                    return (YahooCheck.NotFound, null);
                if ((int)r.StatusCode == 429)
                    return (YahooCheck.RateLimited, null);
                return (YahooCheck.Failed, null);
            }
            catch (Exception ex)
            {
                DebugHelper.WriteLine(ex);
                return (YahooCheck.Failed, null);
            }
        }

        #endregion
    }
}