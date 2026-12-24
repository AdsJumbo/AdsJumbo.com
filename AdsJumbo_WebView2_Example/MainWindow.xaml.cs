using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace AdsJumboWebView2Example
{
    public partial class MainWindow : Window
    {
        // Replace with the App ID from your AdsJumbo dashboard.
        private const string AppId = "YOUR_APP_ID";

        private static string AdUrl(string size) =>
            $"https://adsjumbo.com/ad.php?size={size}&app={Uri.EscapeDataString(AppId)}";

        private readonly DispatcherTimer _refresh = new() { Interval = TimeSpan.FromSeconds(60) };

        public MainWindow()
        {
            InitializeComponent();
            Loaded += async (_, _) =>
            {
                await LoadBanner(TopBanner, "728x90");
                await LoadBanner(BottomBanner, "300x250");

                // Refresh banners every 60 seconds while the window is active.
                _refresh.Tick += (_, _) =>
                {
                    if (!IsActive) return;
                    TopBanner.CoreWebView2?.Navigate(AdUrl("728x90"));
                    BottomBanner.CoreWebView2?.Navigate(AdUrl("300x250"));
                };
                _refresh.Start();
            };
        }

        private async Task LoadBanner(WebView2 view, string size)
        {
            try
            {
                await view.EnsureCoreWebView2Async();
            }
            catch (WebView2RuntimeNotFoundException)
            {
                view.Visibility = Visibility.Collapsed; // no Edge WebView2 runtime on this PC
                return;
            }

            Prepare(view.CoreWebView2);

            // The ad page posts {"adsjumbo":1,"event":"loaded"|"noad","size":"..."}.
            view.CoreWebView2.WebMessageReceived += (_, e) =>
            {
                var msg = e.TryGetWebMessageAsString() ?? "";
                if (msg.Contains("\"noad\""))
                    view.Visibility = Visibility.Collapsed;
                else if (msg.Contains("\"loaded\""))
                    view.Visibility = Visibility.Visible;
            };

            view.CoreWebView2.Navigate(AdUrl(size));
        }

        private static void Prepare(CoreWebView2 core)
        {
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.IsStatusBarEnabled = false;

            // Open ad clicks in the user's default browser.
            core.NewWindowRequested += (_, e) =>
            {
                e.Handled = true;
                OpenInBrowser(e.Uri);
            };
        }

        private static void OpenInBrowser(string url)
        {
            if (url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                url.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
        }

        // Show the interstitial at a natural break (here: a button click).
        private async void ShowInterstitialButton_Click(object sender, RoutedEventArgs e)
        {
            await InterstitialView.EnsureCoreWebView2Async();
            if (InterstitialView.Tag == null)
            {
                Prepare(InterstitialView.CoreWebView2);
                InterstitialView.Tag = "ready";
            }

            InterstitialLayer.Visibility = Visibility.Visible;
            InterstitialView.CoreWebView2.Navigate(AdUrl("fullscreen"));

            // The close button works after 5 seconds.
            CloseInterstitialButton.IsEnabled = false;
            await Task.Delay(TimeSpan.FromSeconds(5));
            CloseInterstitialButton.IsEnabled = true;
        }

        private void CloseInterstitialButton_Click(object sender, RoutedEventArgs e)
        {
            InterstitialLayer.Visibility = Visibility.Collapsed;
            InterstitialView.CoreWebView2?.Navigate("about:blank");
            StatusText.Text = "Interstitial closed";
        }
    }
}
