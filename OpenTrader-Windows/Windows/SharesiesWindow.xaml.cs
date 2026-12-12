using System;
using System.Net;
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
    }
}