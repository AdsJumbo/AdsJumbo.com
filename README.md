<img src="https://avatars1.githubusercontent.com/u/61216441?s=460&v=4" width="100" alt="AdsJumbo.com"> <img src="https://adsjumbo.com/windows-store.png" width="100" alt="AdsJumbo.com - Windows advertising SDK">

# AdsJumbo SDK: ads for Windows apps, desktop apps and HTML apps

AdsJumbo shows banner and interstitial ads in Windows apps and games and pays you for every impression. It works on **Windows 10 and Windows 11**, in Microsoft Store apps and in apps you distribute yourself.

- Sign up and get your App ID: https://adsjumbo.com/account/register.php
- Integration guide on the website: https://adsjumbo.com/sdk
- Support: live chat on adsjumbo.com, or info@adsjumbo.com (send a screenshot of the problem)

## Which SDK do I use?

| Your app is built with | Use | Section |
|---|---|---|
| Electron, Tauri, NW.js, WinJS, Java JCEF, CefSharp, Flutter (webview), any HTML/JavaScript app, a website | **Web SDK** (one script tag, no package) | [Web SDK](#web-sdk-html--javascript) |
| WPF or WinForms on **.NET 6 / 7 / 8 / 9**, **WinUI 3**, .NET MAUI (Windows), Java Swing / JavaFX | **WebView2 + Web SDK** | [.NET 8, WinUI 3 and other modern apps](#net-8-winui-3-and-other-modern-apps-webview2) |
| UWP (C# / XAML) | NuGet [`AdsJumbo`](https://www.nuget.org/packages/AdsJumbo/) | [UWP](#uwp-c--xaml-nuget-adsjumbo) |
| Native **Win32 C++** desktop app (no UWP), MFC, ATL, wxWidgets, Qt | **WebView2** (no .NET, no helper process) | [Win32 C++](#win32-c-native-desktop-webview2) |
| UWP C++ / DirectX, Unity IL2CPP | NuGet [`AdsJumbo.Native`](https://www.nuget.org/packages/AdsJumbo.Native/) | [C++ / IL2CPP](#c--directx--il2cpp-nuget-adsjumbonative) |
| WinForms / WPF on **.NET Framework 4.6.2 – 4.8** | NuGet [`AdsJumbo.WinForm.WPF`](https://www.nuget.org/packages/AdsJumbo.WinForm.WPF/) | [WinForms / WPF (.NET Framework)](#winforms--wpf-on-net-framework-nuget-adsjumbowinformwpf) |

If you are starting a new app, use the **Web SDK** or **WebView2**. The NuGet packages are kept for existing apps.

## Package status

| Package | Platforms | Latest | Status |
|---|---|---|---|
| Web SDK `https://adsjumbo.com/adsjumbo-ads.js` | Electron, Tauri, NW.js, WinJS, JCEF, CefSharp, Flutter webviews, websites | 1.0.0 (Dec 2026) | **Current**, recommended |
| WebView2 (no package, see below) | WPF / WinForms on .NET 6–9, WinUI 3, .NET MAUI on Windows, native Win32 C++ | — | **Current**, recommended |
| NuGet [`AdsJumbo`](https://www.nuget.org/packages/AdsJumbo/) | UWP C# / XAML, Unity (UWP) | 5.9.1 | Legacy: still serves ads, no new versions |
| NuGet [`AdsJumbo.Native`](https://www.nuget.org/packages/AdsJumbo.Native/) | UWP C++ / DirectX, Unity IL2CPP | 1.2.0 | Legacy: still serves ads, no new versions (x86, x64, ARM, ARM64) |
| NuGet [`AdsJumbo.WinForm.WPF`](https://www.nuget.org/packages/AdsJumbo.WinForm.WPF/) | WinForms / WPF on .NET Framework 4.6.2–4.8 | 1.5.0 | Legacy: still serves ads, uses the Internet Explorer engine (clicks may fail on PCs without IE). Move to WebView2 |
| Old WinJS SDK `https://adsjumbo.com/sdk.js` (`sdk.showBanner`) | UWP JavaScript apps built before 2026 | — | Legacy: still serves ads. New apps: use the Web SDK |

Apps built with any older version keep working: the ad addresses they use are still served.

Not available as a package yet: Java (Swing / JavaFX) and Flutter. Use the [web view approach](#java-jcef-javafx-webview-flutter-other-frameworks).

## Ad formats and sizes

- **Banner ads:** 728x90, 468x60, 320x50, 300x50, 300x250, 336x280, 160x600, 300x600, 160x1000. Banners refresh every 60 seconds while the window is visible.
- **Interstitial ads:** full screen, with a close button. Show them at a natural break (after a level or a finished task), not at startup.
- **Rewarded ads:** full screen, chosen by the player, with a 15-second countdown and a signed callback to your server. See [Rewarded ads](#rewarded-ads-verified-server-callback).

You can use as many ad units in one app as you like.

---

## Web SDK (HTML / JavaScript)

For Electron, Tauri, NW.js, WinJS, Java JCEF, CefSharp, Flutter webviews, PWAs and websites. Nothing to download.

### Banner

Put this where the banner should appear. Replace `YOUR_APP_ID` with the App ID from your dashboard.

```html
<div class="adsjumbo-ad" data-app="YOUR_APP_ID" data-size="728x90"></div>
<script src="https://adsjumbo.com/adsjumbo-ads.js" async></script>
```

- `data-size`: one of the sizes above.
- `data-refresh`: refresh interval in milliseconds (minimum `30000`), or `"0"` for no refresh.
- Load the script once per page; it picks up every `.adsjumbo-ad` element, also ones you add later.

### Interstitial

```js
AdsJumbo.showInterstitial({
  app: 'YOUR_APP_ID',
  closeAfter: 5,            // seconds before the close button works
  onClose: function () {
    // continue in your app
  }
});
```

### Rewarded

Give the player a reward (coins, lives, hints) for watching a full-screen ad. Only show it when the player asks for it (for example a "Watch an ad for 10 coins" button). The player can close the ad at any time; the reward is for watching, never for clicking.

```js
AdsJumbo.showRewarded({
  app: 'YOUR_APP_ID',
  userId: player.id,               // your player ID, sent back in the server callback
  onReward: function (r) {         // the ad was on screen for 15 s: r.txn, r.reward, r.amount
    showMessage('+' + r.amount + ' ' + r.reward);
  },
  onNoAd: function () { showMessage('No ad right now, try again later'); },
  onClose: function (rewarded) { resumeGame(); }
});
```

`onReward` is for your game's screen. Grant the reward from the **server callback** (see [Rewarded ads](#rewarded-ads-verified-server-callback)), which a cheater cannot fake.

### Events

The banner element fires `adsjumbo:loaded` when an ad is shown and `adsjumbo:noad` when there is none:

```js
document.querySelector('.adsjumbo-ad').addEventListener('adsjumbo:noad', function (e) {
  e.currentTarget.style.display = 'none'; // hide an empty slot
});
```

### Electron

Open ad clicks in the user's browser instead of a new Electron window (main process):

```js
const { shell } = require('electron');
mainWindow.webContents.setWindowOpenHandler(({ url }) => {
  shell.openExternal(url);
  return { action: 'deny' };
});
```

A complete example is in [`AdsJumbo_Electron_Example`](AdsJumbo_Electron_Example).

### Content-Security-Policy

If your app sets a CSP, allow AdsJumbo:

```
script-src 'self' https://adsjumbo.com; frame-src https://adsjumbo.com;
```

### WinJS / UWP JavaScript apps

Add `https://adsjumbo.com` to **Content URIs** in `Package.appxmanifest`, then use the banner code above. See [`AdsJumbo_WinJS_Example`](AdsJumbo_WinJS_Example).

### Java (JCEF, JavaFX WebView), Flutter, other frameworks

Any component that can show a web page can show AdsJumbo ads. Either load your own HTML page that contains the banner code, or load the ad page directly, sized to the banner:

```
https://adsjumbo.com/ad.php?size=728x90&app=YOUR_APP_ID
```

Open clicked links in the system browser (for JCEF: `CefLifeSpanHandler.onBeforePopup`; for Flutter: the webview's navigation delegate).

---

## .NET 8, WinUI 3 and other modern apps (WebView2)

The NuGet packages were built for UWP and .NET Framework. For WPF or WinForms on .NET 6/7/8/9, WinUI 3 (Windows App SDK) and .NET MAUI on Windows, show the ad in a **WebView2** control. WebView2 comes with Windows 10 and 11 (Microsoft Edge runtime).

1. Add the NuGet package `Microsoft.Web.WebView2` (WinUI 3 already includes it).
2. Place a WebView2 with the banner's exact size and point it at the ad page.
3. Open ad clicks in the browser.

**WPF (.NET 8):**

```xml
<Window ... xmlns:wv2="clr-namespace:Microsoft.Web.WebView2.Wpf;assembly=Microsoft.Web.WebView2.Wpf">
  <wv2:WebView2 x:Name="AdBanner" Width="728" Height="90"
                Source="https://adsjumbo.com/ad.php?size=728x90&amp;app=YOUR_APP_ID"/>
</Window>
```

```csharp
await AdBanner.EnsureCoreWebView2Async();
AdBanner.CoreWebView2.NewWindowRequested += (s, e) =>
{
    e.Handled = true;
    Process.Start(new ProcessStartInfo(e.Uri) { UseShellExecute = true });
};
// The ad page reports "loaded" or "noad" for this slot:
AdBanner.CoreWebView2.WebMessageReceived += (s, e) =>
{
    if (e.TryGetWebMessageAsString()?.Contains("\"noad\"") == true)
        AdBanner.Visibility = Visibility.Collapsed;
};
```

**WinUI 3:** the same, with `<WebView2 x:Name="AdBanner" Width="728" Height="90" Source="..."/>` (namespace `Microsoft.UI.Xaml.Controls`) and `await Windows.System.Launcher.LaunchUriAsync(new Uri(e.Uri))` to open clicks.

**WinForms (.NET 8):** add a `Microsoft.Web.WebView2.WinForms.WebView2` control sized 728x90 and set `Source` to the same URL.

**Interstitial with WebView2:** show a full-window WebView2 (or a dialog) with `https://adsjumbo.com/ad.php?size=fullscreen&app=YOUR_APP_ID` and your own close button.

A complete WPF .NET 8 example is in [`AdsJumbo_WebView2_Example`](AdsJumbo_WebView2_Example).

---

## Win32 C++ (native desktop, WebView2)

For plain Win32 C++ apps (no XAML, no UWP, no .NET). `AdsJumbo.Native` is for UWP only and does not work in a Win32 app, and you do not need a WinForms companion process: host a WebView2 control for each ad slot, sized exactly to the banner, and navigate it to

```
https://adsjumbo.com/ad.php?size=728x90&app=YOUR_APP_ID
```

1. Install the NuGet package `Microsoft.Web.WebView2` (or let CMake download it, as in the example).
2. `CreateCoreWebView2EnvironmentWithOptions` → `CreateCoreWebView2Controller` for your window → `put_Bounds` with the banner size → `Navigate(url)`.
3. In `add_NewWindowRequested`, set `Handled` and open the URI with `ShellExecuteW` so ad clicks go to the user's browser.
4. `add_WebMessageReceived` gets `{"adsjumbo":1,"event":"loaded"|"noad"}`: hide the slot on `noad`.
5. Refresh banners every 60 seconds or more, only while the window is visible.

Full working example with banners, DPI scaling and an interstitial: [`AdsJumbo_Win32_Example`](AdsJumbo_Win32_Example) (`cmake -S . -B build -A x64 && cmake --build build --config Release`). The same approach works in MFC, ATL, wxWidgets and Qt (`QWebEngineView`).

## UWP (C# / XAML), NuGet `AdsJumbo`

### Step 1: install the package

In Visual Studio: **Manage NuGet Packages** → search `AdsJumbo` → **Install**. Or:

```
Install-Package AdsJumbo
```

Add `https://adsjumbo.com/` to **Content URIs** in `Package.appxmanifest`.

<p><img src="https://adsjumbo.com/info/adsjumbo-nuget.png" width="550" alt="NuGet"></p>
<p><img src="https://adsjumbo.com/info/adsjumbo-contenturi.png" width="550" alt="Content URI"></p>

### Step 2: add the ad units in XAML

```xml
xmlns:adsjumbo="using:AdsJumbo"

<adsjumbo:BannerAd x:Name="bannerAd" ApplicationId="YOUR_APP_ID" WidthAd="728" HeightAd="90"
                   VerticalAlignment="Bottom" HorizontalAlignment="Center"/>
<adsjumbo:InterstitialAd x:Name="interstitialAd" ApplicationId="YOUR_APP_ID"/>
```

<p><img src="https://adsjumbo.com/info/adsjumbo-xaml.png" width="550" alt="XAML"></p>

Unity3D (UWP build): if the build fails, remove the `<Import Project="...AdsJumbo..." />` block that NuGet adds to the `.csproj`.

### Or add them in code

```csharp
var bannerAd = new BannerAd
{
    WidthAd = 728,
    HeightAd = 90,
    ApplicationId = "YOUR_APP_ID",
    VerticalAlignment = VerticalAlignment.Bottom,
    HorizontalAlignment = HorizontalAlignment.Center
};
LayoutRoot.Children.Add(bannerAd);

var interstitialAd = new InterstitialAd { ApplicationId = "YOUR_APP_ID" };
LayoutRoot.Children.Add(interstitialAd);
```

Show the interstitial on the **instance** (it is not a static method):

```csharp
interstitialAd.ShowInterstitialAd();
```

### Events

```csharp
bannerAd.OnAdError       += BannerAd_OnAdError;        // an error occurred
bannerAd.OnAdErrorNoAds  += BannerAd_OnAdErrorNoAds;   // no ad available

interstitialAd.OnAdClosed     += InterstitialAd_OnAdClosed;
interstitialAd.OnAdError      += InterstitialAd_OnAdError;
interstitialAd.OnAdErrorNoAds += InterstitialAd_OnAdErrorNoAds;
```

Example: [`AdsJumbo_Example`](AdsJumbo_Example), Unity: [`AdsJumbo_Example_Unity3D`](AdsJumbo_Example_Unity3D).

---

## C++ / DirectX / IL2CPP, NuGet `AdsJumbo.Native`

For UWP C++ apps and Unity IL2CPP games.

1. **Manage NuGet Packages** → `AdsJumbo.Native` → **Install**. Add `https://adsjumbo.com/` to **Content URIs**.
2. In XAML:

```xml
xmlns:adsjumbo="using:AdsJumbo"

<adsjumbo:BannerAd x:Name="bannerLeft" VerticalAlignment="Center" HorizontalAlignment="Left"/>
<adsjumbo:InterstitialAd x:Name="bannerInterstitial"/>
```

3. In C++:

```cpp
bannerLeft->showBanner("YOUR_APP_ID", 160, 600);        // App ID, width, height
bannerInterstitial->showInterstitial("YOUR_APP_ID");    // at a natural break
```

Example: [`AdsJumbo_Native_Example`](AdsJumbo_Native_Example). IL2CPP Unity example: [download](https://drive.google.com/file/d/1RTzn6THfepLevmw6JRo1dopcIJ4foCjq/).

---

## WinForms / WPF on .NET Framework, NuGet `AdsJumbo.WinForm.WPF`

For apps on .NET Framework 4.6.2 to 4.8. On .NET 6 or later use [WebView2](#net-8-winui-3-and-other-modern-apps-webview2).

1. **Manage NuGet Packages** → `AdsJumbo.WinForm.WPF` → **Install**.
2. **WinForms:** drag **BannerAds** or **InterstitialAds** from the Toolbox (section *AdsJumboWinForm*) onto your form, then:

```csharp
bannerAds.ShowAd(728, 90, "YOUR_APP_ID");          // width, height, App ID
interstitialAd.ShowInterstitialAd("YOUR_APP_ID");  // at a natural break
```

3. **WPF (.NET Framework):**

```xml
xmlns:ads="clr-namespace:AdsJumboWinForm;assembly=AdsJumboWinForm"

<WindowsFormsHost Name="MainFormHost">
  <ads:BannerAds Name="MainBanner"/>
</WindowsFormsHost>
```

```csharp
((BannerAds)MainFormHost.Child).ShowAd(728, 90, "YOUR_APP_ID");
```

Example: [`AdsJumbo_WinForm_Example`](AdsJumbo_WinForm_Example).

---

## Rewarded ads (verified server callback)

Works with every SDK that shows the ad page in a web view: the Web SDK (`AdsJumbo.showRewarded`, above), WebView2 (.NET 8, WinUI 3, Win32 C++), UWP and Unity.

**1. Set up the reward.** Dashboard → Developer → **Rewarded Ads**: pick the app, set the reward name and amount and your server's callback URL. You get a secret key; keep it on your server only.

**2. Show the ad.** Native apps open this URL full screen in their web view:

```
https://adsjumbo.com/ad.php?size=fullscreen&rewarded=1&app=YOUR_APP_ID&uid=PLAYER_ID
```

The page posts JSON messages to the host (WebView2 `WebMessageReceived`, UWP `ScriptNotify`, or `window.postMessage` in an iframe):

| Message | Meaning |
|---|---|
| `{"adsjumbo":1,"event":"loaded","rewarded":1}` | an ad is showing; a 15-second countdown starts |
| `{"adsjumbo":1,"event":"noad"}` | no ad right now: close the view and tell the player |
| `{"adsjumbo":1,"event":"rewarded","txn":"…","reward":"coins","amount":10,"user_id":"…"}` | the ad was on screen for 15 s and the view was verified |
| `{"adsjumbo":1,"event":"reward_failed","error":"…"}` | no reward (for example `daily_limit` or `already_used`) |

Always let the player close the view; give the reward only after `rewarded`.

**3. Grant the reward on your server.** After a verified view AdsJumbo calls your URL:

```
GET https://your-server/adsjumbo-reward?app=APP_ID&user_id=PLAYER_ID&txn_id=UNIQUE_ID&reward=coins&amount=10&ts=UNIX_TIME&sig=SIGNATURE
```

`sig` is the hex HMAC-SHA256 of `txn_id|user_id|app|amount|ts` with your secret key. Answer HTTP 200 when done. If your server does not answer with 2xx, AdsJumbo retries 5 more times over about an hour, so store `txn_id` and ignore repeats. Test callbacks from the dashboard carry `test=1`.

```php
<?php
$secret = 'YOUR_SECRET_KEY';
$q = $_GET;
$sig = hash_hmac('sha256', $q['txn_id'].'|'.$q['user_id'].'|'.$q['app'].'|'.(int)$q['amount'].'|'.(int)$q['ts'], $secret);
if (!hash_equals($sig, (string)$q['sig'])) { http_response_code(403); exit('bad signature'); }
if (!empty($q['test'])) exit('ok');               // test from the dashboard
if (already_granted($q['txn_id'])) exit('ok');    // repeat
grant_reward($q['user_id'], (int)$q['amount'], $q['txn_id']);
echo 'ok';
```

Each view can be rewarded once, by the same visitor that saw it, and bots are refused. A player can earn up to 100 rewards per app per day.

---

## Activation, testing and payments

- **Activation:** add the ads to your app, then click **Request activation** on the app's page in your dashboard. Ads go live straight away.
- **No test mode:** every ad shown is a real impression and appears in your dashboard within a few minutes. **Don't click your own ads**: invalid clicks and impressions are not paid.
- **Payments:** request payouts from your dashboard.

## Privacy and consent

- The SDK sets no cookies. Some ads come from partner networks that may use their own.
- Mention the ads in your app's privacy policy, and ask for consent where your users' local rules require it (for example the EU and UK).
- **Apps made for children:** write to info@adsjumbo.com before adding ads to an app that is directed at children.

## Network and firewall

Ads load over HTTPS from these addresses (older SDK versions use the last three). Allow them if your app or your users' network filters traffic:

```
adsjumbo.com
games.gamessumo.com
game.playjolt.com
games.gameyop.com
```

## Troubleshooting

- **Blank banner:** the App ID is wrong, the app isn't activated yet, or there is no ad for this size right now (listen for `adsjumbo:noad` / `OnAdErrorNoAds` and hide the slot). Check that the device has internet access and that your CSP allows `https://adsjumbo.com`.
- **Cloudflare error page (5xx) inside the banner:** a temporary problem on our side. Write to info@adsjumbo.com with your App ID and the time it happened.
- **Clicks do nothing (WinForms package):** the old package uses the Internet Explorer engine. Move to [WebView2](#net-8-winui-3-and-other-modern-apps-webview2).
- **Package doesn't install on .NET 8 / .NET 9 / MAUI:** the NuGet packages target UWP and .NET Framework. Use [WebView2](#net-8-winui-3-and-other-modern-apps-webview2).

## Examples in this repository

| Folder | Platform |
|---|---|
| [`AdsJumbo_Electron_Example`](AdsJumbo_Electron_Example) | Electron (Web SDK) |
| [`AdsJumbo_WebView2_Example`](AdsJumbo_WebView2_Example) | WPF .NET 8 with WebView2 |
| [`AdsJumbo_WinJS_Example`](AdsJumbo_WinJS_Example) | UWP JavaScript (Web SDK) |
| [`AdsJumbo_Example`](AdsJumbo_Example) | UWP C# / XAML |
| [`AdsJumbo_Example_Unity3D`](AdsJumbo_Example_Unity3D) | Unity3D UWP |
| [`AdsJumbo_Win32_Example`](AdsJumbo_Win32_Example) | Win32 C++ desktop with WebView2 (CMake) |
| [`AdsJumbo_Native_Example`](AdsJumbo_Native_Example) | UWP C++ |
| [`AdsJumbo_WinForm_Example`](AdsJumbo_WinForm_Example) | WinForms (.NET Framework) |

Questions or feedback: live chat on https://adsjumbo.com or info@adsjumbo.com.
