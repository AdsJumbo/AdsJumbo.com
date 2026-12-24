using System;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AdsJumbo.WinForms
{
    /// <summary>AdsJumbo banner for WinForms. Drop it on a form, set ApplicationId, or call ShowAd(728, 90, "YOUR_APP_ID").</summary>
    [ToolboxItem(true)]
    public class BannerAd : UserControl
    {
        private Microsoft.Web.WebView2.WinForms.WebView2 _view;
        private readonly Timer _timer = new Timer();
        private bool _ready, _loading;
        private string _appId = "";
        private int _w = 728, _h = 90, _refresh = 60;

        [Category("AdsJumbo")] public string ApplicationId { get => _appId; set { _appId = value ?? ""; Reload(); } }
        [Category("AdsJumbo")] public int WidthAd { get => _w; set { _w = value; ApplySize(); } }
        [Category("AdsJumbo")] public int HeightAd { get => _h; set { _h = value; ApplySize(); } }
        [Category("AdsJumbo"), Description("Seconds between refreshes while visible (minimum 30, 0 = never).")]
        public int RefreshSeconds { get => _refresh; set { _refresh = value; ApplyTimer(); } }
        [Category("AdsJumbo")] public bool HideWhenNoAd { get; set; }

        public event EventHandler AdLoaded;
        public event EventHandler OnAdErrorNoAds;
        public event EventHandler<AdErrorEventArgs> OnAdError;

        public BannerAd()
        {
            Size = new System.Drawing.Size(_w, _h);
            _timer.Tick += (s, e) => { if (Visible && !IsDisposed) Reload(); };
        }

        protected override async void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplySize();
            if (DesignMode || LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;
            await InitAsync();
            ApplyTimer();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { _timer.Dispose(); _view?.Dispose(); }
            base.Dispose(disposing);
        }

        /// <summary>Same call as the old AdsJumbo.WinForm.WPF package.</summary>
        public void ShowAd(int width, int height, string applicationId)
        {
            _w = width; _h = height; _appId = applicationId ?? "";
            ApplySize();
            Reload();
        }

        /// <summary>Loads a new ad now.</summary>
        public void RefreshAd() => Reload();

        private float DpiScale()
        {
            try { using (var g = CreateGraphics()) return g.DpiX / 96f; } catch { return 1f; }
        }

        // WebView2 draws the page at the screen scale (150% = 1092x135 pixels for 728x90), so the control grows with it.
        private void ApplySize()
        {
            var s = IsHandleCreated ? DpiScale() : 1f;
            Size = new System.Drawing.Size((int)Math.Round(_w * s), (int)Math.Round(_h * s));
            if (_ready) Reload();
        }

#if NET6_0_OR_GREATER
        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            ApplySize();
        }
#endif

        private void ApplyTimer()
        {
            _timer.Stop();
            if (_refresh <= 0 || !_ready) return;
            _timer.Interval = Math.Max(30, _refresh) * 1000;
            _timer.Start();
        }

        private async Task InitAsync()
        {
            if (_ready || _loading) return;
            _loading = true;
            try
            {
                if (!AdsJumboCore.IsRuntimeAvailable())
                    throw new InvalidOperationException("Microsoft Edge WebView2 runtime is not installed.");
                _view = new Microsoft.Web.WebView2.WinForms.WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = System.Drawing.Color.Transparent };
                Controls.Add(_view);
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
                if (HideWhenNoAd) Visible = false;
                OnAdError?.Invoke(this, new AdErrorEventArgs(ex));
            }
            finally { _loading = false; }
        }

        private void Reload()
        {
            if (!_ready || _view?.CoreWebView2 == null || string.IsNullOrEmpty(_appId)) return;
            _view.CoreWebView2.Navigate(AdsJumboCore.AdUrl(_appId, AdsJumboCore.NormalizeSize(_w, _h)));
        }

        private void OnAdEvent(string ev)
        {
            if (ev == "noad") { if (HideWhenNoAd) Visible = false; OnAdErrorNoAds?.Invoke(this, EventArgs.Empty); }
            else { if (HideWhenNoAd) Visible = true; AdLoaded?.Invoke(this, EventArgs.Empty); }
        }
    }
}
