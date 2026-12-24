using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;

namespace AdsJumbo
{
    /// <summary>Shared settings and helpers for AdsJumbo ad controls.</summary>
    public static class AdsJumboCore
    {
        public const string Host = "https://adsjumbo.com";
        public const string Version = "1.0.0";

        /// <summary>Banner sizes AdsJumbo serves.</summary>
        public static readonly string[] Sizes =
            { "728x90", "468x60", "320x50", "300x50", "300x250", "336x280", "160x600", "300x600", "160x1000" };

        private static Task<CoreWebView2Environment> _environment;
        private static readonly object Gate = new object();

        /// <summary>
        /// Folder for WebView2 data. Defaults to %LOCALAPPDATA%\AdsJumbo\WebView2\&lt;app name&gt;
        /// (the app's own folder is often read-only, for example under Program Files or in MSIX packages).
        /// Set it before the first ad loads to share your app's own WebView2 folder.
        /// </summary>
        public static string UserDataFolder { get; set; }

        /// <summary>Opens ad clicks. Defaults to the user's default browser.</summary>
        public static Action<string> OpenLink { get; set; } = OpenInBrowser;

        public static string AdUrl(string appId, string size)
        {
            return Host + "/ad.php?size=" + Uri.EscapeDataString(size ?? "728x90") +
                   "&app=" + Uri.EscapeDataString(appId ?? "") +
                   "&sdk=webview2-" + Version +
                   "&v=" + DateTime.UtcNow.Ticks;
        }

        public static string NormalizeSize(int width, int height)
        {
            var s = width + "x" + height;
            return Array.IndexOf(Sizes, s) >= 0 ? s : "728x90";
        }

        internal static Task<CoreWebView2Environment> GetEnvironmentAsync()
        {
            lock (Gate)
            {
                if (_environment == null || _environment.IsFaulted)
                {
                    var folder = UserDataFolder;
                    if (string.IsNullOrEmpty(folder))
                    {
                        var app = "app";
                        try { app = Path.GetFileNameWithoutExtension(Process.GetCurrentProcess().MainModule.FileName); } catch { }
                        folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AdsJumbo", "WebView2", app);
                    }
                    _environment = CoreWebView2Environment.CreateAsync(null, folder);
                }
                return _environment;
            }
        }

        /// <summary>True if the Microsoft Edge WebView2 runtime is installed (it is on current Windows 10 and 11).</summary>
        public static bool IsRuntimeAvailable()
        {
            try { return !string.IsNullOrEmpty(CoreWebView2Environment.GetAvailableBrowserVersionString()); }
            catch { return false; }
        }

        internal static void Configure(CoreWebView2 core, Action<string> onEvent)
        {
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.IsZoomControlEnabled = false;
            core.Settings.AreBrowserAcceleratorKeysEnabled = false;

            // Ad clicks that open a new window go to the user's browser.
            core.NewWindowRequested += (s, e) =>
            {
                e.Handled = true;
                SafeOpen(e.Uri);
            };

            // A click that navigates the ad view itself away from AdsJumbo also goes to the browser.
            core.NavigationStarting += (s, e) =>
            {
                if (e.IsUserInitiated && !e.Uri.StartsWith(Host, StringComparison.OrdinalIgnoreCase) &&
                    !e.Uri.StartsWith("about:", StringComparison.OrdinalIgnoreCase))
                {
                    e.Cancel = true;
                    SafeOpen(e.Uri);
                }
            };

            // ad.php posts {"adsjumbo":1,"event":"loaded"|"noad","size":"..."}.
            core.WebMessageReceived += (s, e) =>
            {
                string msg = null;
                try { msg = e.TryGetWebMessageAsString(); } catch { }
                if (msg == null) { try { msg = e.WebMessageAsJson; } catch { } }
                if (msg == null || msg.IndexOf("adsjumbo", StringComparison.OrdinalIgnoreCase) < 0) return;
                if (msg.IndexOf("\"noad\"", StringComparison.OrdinalIgnoreCase) >= 0) onEvent("noad");
                else if (msg.IndexOf("\"loaded\"", StringComparison.OrdinalIgnoreCase) >= 0) onEvent("loaded");
            };
        }

        /// <summary>Adds the interstitial close button inside the ad page (a WPF button would sit under the WebView2).</summary>
        internal static void AddCloseButton(CoreWebView2 core, int seconds, Action onClose)
        {
            var js = "(function(){if(document.getElementById('aj-close'))return;var b=document.createElement('button');b.id='aj-close';b.type='button';"
                + "b.setAttribute('aria-label','Close ad');b.textContent='\u2715';b.disabled=true;"
                + "b.style.cssText='position:fixed;top:24px;right:12px;z-index:2147483647;width:40px;height:40px;border-radius:20px;border:0;background:#fff;color:#000;font:20px/40px Arial,sans-serif;cursor:pointer;opacity:.45;box-shadow:0 1px 4px rgba(0,0,0,.4)';"
                + "function go(){if(!b.disabled)window.chrome.webview.postMessage('adsjumbo-close');}"
                + "b.onclick=go;document.addEventListener('keydown',function(e){if(e.key==='Escape')go();});"
                + "setTimeout(function(){b.disabled=false;b.style.opacity='1';}," + Math.Max(0, seconds) * 1000 + ");"
                + "document.body.appendChild(b);})();";
            core.NavigationCompleted += async (s, e) => { try { await core.ExecuteScriptAsync(js); } catch { } };
            core.WebMessageReceived += (s, e) =>
            {
                string m = null;
                try { m = e.TryGetWebMessageAsString(); } catch { }
                if (m == "adsjumbo-close") onClose();
            };
        }

        private static void SafeOpen(string url)
        {
            if (string.IsNullOrEmpty(url)) return;
            if (!url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) &&
                !url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) return;
            try { (OpenLink ?? OpenInBrowser)(url); } catch { }
        }

        private static void OpenInBrowser(string url)
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
    }

    /// <summary>Event data for an ad error.</summary>
    public class AdErrorEventArgs : EventArgs
    {
        public AdErrorEventArgs(Exception error) { Error = error; }
        public Exception Error { get; }
    }
}
