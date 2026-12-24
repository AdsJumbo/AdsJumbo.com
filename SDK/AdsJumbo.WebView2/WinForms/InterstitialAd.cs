using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AdsJumbo.WinForms
{
    /// <summary>Full-screen AdsJumbo ad over your form. Show it at a natural break, not at startup.</summary>
    public class InterstitialAd
    {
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
            _ = ShowAsync(Form.ActiveForm);
        }

        public async Task ShowAsync(Form owner)
        {
            if (IsShowing) return;
            IsShowing = true;
            Form win = null;
            try
            {
                if (!AdsJumboCore.IsRuntimeAvailable())
                    throw new InvalidOperationException("Microsoft Edge WebView2 runtime is not installed.");

                var view = new Microsoft.Web.WebView2.WinForms.WebView2 { Dock = DockStyle.Fill };
                win = new Form
                {
                    FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, BackColor = Color.FromArgb(0x11, 0x11, 0x11),
                    StartPosition = FormStartPosition.Manual, Text = "Ad"
                };
                if (owner != null && owner.Visible && owner.WindowState != FormWindowState.Maximized)
                    win.Bounds = owner.Bounds;
                else
                    win.WindowState = FormWindowState.Maximized;
                win.Controls.Add(view);

                var closed = new TaskCompletionSource<bool>();
                win.FormClosed += (s, e) => closed.TrySetResult(true);
                if (owner != null) win.Show(owner); else win.Show();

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
    }
}
