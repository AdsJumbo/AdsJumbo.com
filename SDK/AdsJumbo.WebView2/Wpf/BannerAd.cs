using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Wpf;

namespace AdsJumbo.Wpf
{
    /// <summary>
    /// AdsJumbo banner for WPF.
    /// XAML: &lt;ads:BannerAd ApplicationId="YOUR_APP_ID" WidthAd="728" HeightAd="90"/&gt;
    /// with xmlns:ads="clr-namespace:AdsJumbo.Wpf;assembly=AdsJumbo.WebView2".
    /// </summary>
    public class BannerAd : ContentControl
    {
        private WebView2 _view;
        private readonly DispatcherTimer _timer = new DispatcherTimer();
        private bool _ready;
        private bool _loading;

        public static readonly DependencyProperty ApplicationIdProperty =
            DependencyProperty.Register(nameof(ApplicationId), typeof(string), typeof(BannerAd),
                new PropertyMetadata("", (d, e) => ((BannerAd)d).Reload()));

        public static readonly DependencyProperty WidthAdProperty =
            DependencyProperty.Register(nameof(WidthAd), typeof(int), typeof(BannerAd),
                new PropertyMetadata(728, (d, e) => ((BannerAd)d).ApplySize()));

        public static readonly DependencyProperty HeightAdProperty =
            DependencyProperty.Register(nameof(HeightAd), typeof(int), typeof(BannerAd),
                new PropertyMetadata(90, (d, e) => ((BannerAd)d).ApplySize()));

        public static readonly DependencyProperty RefreshSecondsProperty =
            DependencyProperty.Register(nameof(RefreshSeconds), typeof(int), typeof(BannerAd),
                new PropertyMetadata(60, (d, e) => ((BannerAd)d).ApplyTimer()));

        public static readonly DependencyProperty HideWhenNoAdProperty =
            DependencyProperty.Register(nameof(HideWhenNoAd), typeof(bool), typeof(BannerAd), new PropertyMetadata(false));

        /// <summary>Your App ID from the AdsJumbo dashboard.</summary>
        public string ApplicationId { get => (string)GetValue(ApplicationIdProperty); set => SetValue(ApplicationIdProperty, value); }
        /// <summary>Banner width: 728, 468, 320, 300, 336 or 160.</summary>
        public int WidthAd { get => (int)GetValue(WidthAdProperty); set => SetValue(WidthAdProperty, value); }
        /// <summary>Banner height: 90, 60, 50, 250, 280, 600 or 1000.</summary>
        public int HeightAd { get => (int)GetValue(HeightAdProperty); set => SetValue(HeightAdProperty, value); }
        /// <summary>Seconds between refreshes while visible (minimum 30, 0 = never). Default 60.</summary>
        public int RefreshSeconds { get => (int)GetValue(RefreshSecondsProperty); set => SetValue(RefreshSecondsProperty, value); }
        /// <summary>Collapse the control when there is no ad. Default false.</summary>
        public bool HideWhenNoAd { get => (bool)GetValue(HideWhenNoAdProperty); set => SetValue(HideWhenNoAdProperty, value); }

        /// <summary>An ad is shown.</summary>
        public event EventHandler AdLoaded;
        /// <summary>No ad is available right now.</summary>
        public event EventHandler OnAdErrorNoAds;
        /// <summary>The ad could not load (no WebView2 runtime, no internet, ...).</summary>
        public event EventHandler<AdErrorEventArgs> OnAdError;

        public BannerAd()
        {
            HorizontalAlignment = HorizontalAlignment.Center;
            VerticalAlignment = VerticalAlignment.Center;
            ApplySize();
            _timer.Tick += (s, e) => { if (IsVisible) RefreshAd(); };
            Loaded += async (s, e) => { await InitAsync(); ApplyTimer(); };
            Unloaded += (s, e) => _timer.Stop();
        }

        /// <summary>Same call as the old AdsJumbo.WinForm.WPF package.</summary>
        public void ShowAd(int width, int height, string applicationId)
        {
            WidthAd = width;
            HeightAd = height;
            ApplicationId = applicationId;
            Reload();
        }

        /// <summary>Loads a new ad now.</summary>
        public void RefreshAd() => Reload();

        private void ApplySize()
        {
            Width = WidthAd;
            Height = HeightAd;
            if (_ready) Reload();
        }

        private void ApplyTimer()
        {
            _timer.Stop();
            var s = RefreshSeconds;
            if (s <= 0) return;
            _timer.Interval = TimeSpan.FromSeconds(Math.Max(30, s));
            if (IsLoaded) _timer.Start();
        }

        private async Task InitAsync()
        {
            if (_ready || _loading) return;
            _loading = true;
            try
            {
                if (!AdsJumboCore.IsRuntimeAvailable())
                    throw new InvalidOperationException("Microsoft Edge WebView2 runtime is not installed.");
                _view = new WebView2 { DefaultBackgroundColor = System.Drawing.Color.Transparent };
                Content = _view;
                var env = await AdsJumboCore.GetEnvironmentAsync();
                await _view.EnsureCoreWebView2Async(env);
                AdsJumboCore.Configure(_view.CoreWebView2, OnAdEvent);
                _view.CoreWebView2.NavigationCompleted += (s, e) =>
                {
                    if (!e.IsSuccess) OnAdError?.Invoke(this, new AdErrorEventArgs(new Exception("Ad page failed: " + e.WebErrorStatus)));
                };
                _ready = true;
                Reload();
            }
            catch (Exception ex)
            {
                Content = null;
                if (HideWhenNoAd) Visibility = Visibility.Collapsed;
                OnAdError?.Invoke(this, new AdErrorEventArgs(ex));
            }
            finally { _loading = false; }
        }

        private void Reload()
        {
            if (!_ready || _view?.CoreWebView2 == null || string.IsNullOrEmpty(ApplicationId)) return;
            _view.CoreWebView2.Navigate(AdsJumboCore.AdUrl(ApplicationId, AdsJumboCore.NormalizeSize(WidthAd, HeightAd)));
        }

        private void OnAdEvent(string ev)
        {
            if (ev == "noad")
            {
                if (HideWhenNoAd) Visibility = Visibility.Collapsed;
                OnAdErrorNoAds?.Invoke(this, EventArgs.Empty);
            }
            else
            {
                if (HideWhenNoAd) Visibility = Visibility.Visible;
                AdLoaded?.Invoke(this, EventArgs.Empty);
            }
        }
    }
}
