using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using Microsoft.Web.WebView2.Wpf;

namespace AdsJumbo.Wpf
{
    /// <summary>
    /// Full-screen AdsJumbo ad over your window. Show it at a natural break, not at startup.
    /// <code>var ad = new InterstitialAd { ApplicationId = "YOUR_APP_ID" }; await ad.ShowAsync(this);</code>
    /// </summary>
    public class InterstitialAd
    {
        /// <summary>Your App ID from the AdsJumbo dashboard.</summary>
        public string ApplicationId { get; set; }
        /// <summary>Seconds before the close button works. Default 5.</summary>
        public int CloseAfterSeconds { get; set; } = 5;

        public event EventHandler AdLoaded;
        public event EventHandler OnAdClosed;
        public event EventHandler OnAdErrorNoAds;
        public event EventHandler<AdErrorEventArgs> OnAdError;

        public bool IsShowing { get; private set; }

        /// <summary>Same call as the old AdsJumbo.WinForm.WPF package.</summary>
        public void ShowInterstitialAd(string applicationId = null)
        {
            if (!string.IsNullOrEmpty(applicationId)) ApplicationId = applicationId;
            _ = ShowAsync(Application.Current?.MainWindow);
        }

        /// <summary>Shows the ad over <paramref name="owner"/> and completes when the user closes it.</summary>
        public async Task ShowAsync(Window owner)
        {
            if (IsShowing) return;
            IsShowing = true;
            Window win = null;
            try
            {
                if (!AdsJumboCore.IsRuntimeAvailable())
                    throw new InvalidOperationException("Microsoft Edge WebView2 runtime is not installed.");

                var view = new WebView2();
                win = new Window
                {
                    Content = view, WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize,
                    ShowInTaskbar = false, Background = new SolidColorBrush(Color.FromRgb(0x11, 0x11, 0x11)), Title = "Ad"
                };
                if (owner != null && owner.IsVisible)
                {
                    win.Owner = owner;
                    win.WindowStartupLocation = WindowStartupLocation.Manual;
                    if (owner.WindowState == WindowState.Maximized) win.WindowState = WindowState.Maximized;
                    else { win.Left = owner.Left; win.Top = owner.Top; win.Width = owner.ActualWidth; win.Height = owner.ActualHeight; }
                }
                else win.WindowState = WindowState.Maximized;

                var closed = new TaskCompletionSource<bool>();
                win.Closed += (s, e) => closed.TrySetResult(true);
                win.Show();

                var env = await AdsJumboCore.GetEnvironmentAsync();
                await view.EnsureCoreWebView2Async(env);
                AdsJumboCore.Configure(view.CoreWebView2, ev =>
                {
                    if (ev == "noad") OnAdErrorNoAds?.Invoke(this, EventArgs.Empty); // the house ad still shows
                    else AdLoaded?.Invoke(this, EventArgs.Empty);
                });
                AdsJumboCore.AddCloseButton(view.CoreWebView2, CloseAfterSeconds, () => win.Close());
                view.CoreWebView2.Navigate(AdsJumboCore.AdUrl(ApplicationId, "fullscreen"));
                view.Focus();

                await closed.Task;
                OnAdClosed?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                try { win?.Close(); } catch { }
                OnAdError?.Invoke(this, new AdErrorEventArgs(ex));
            }
            finally { IsShowing = false; }
        }

        /// <summary>Closes the ad if it is showing.</summary>
        public void Close()
        {
            foreach (Window w in Application.Current.Windows)
                if (w.Title == "Ad" && w.Content is WebView2) { w.Close(); break; }
        }
    }
}
