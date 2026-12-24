# AdsJumbo.WebView2

Banner and interstitial ads from [AdsJumbo](https://adsjumbo.com) for Windows desktop apps:

- **WPF** and **WinForms**
- **.NET 6, 7, 8, 9** and **.NET Framework 4.6.2 – 4.8**
- Windows 10 and 11, built on Microsoft Edge WebView2

It replaces `AdsJumbo.WinForm.WPF` and keeps its calls (`ShowAd`, `ShowInterstitialAd`).

## Get an App ID

Sign up at https://adsjumbo.com/account/register.php, add your app, copy its App ID.

## WPF

```xml
<Window ...
        xmlns:ads="clr-namespace:AdsJumbo.Wpf;assembly=AdsJumbo.WebView2">
    <ads:BannerAd ApplicationId="YOUR_APP_ID" WidthAd="728" HeightAd="90" HideWhenNoAd="True"/>
</Window>
```

Interstitial at a natural break:

```csharp
var interstitial = new AdsJumbo.Wpf.InterstitialAd { ApplicationId = "YOUR_APP_ID" };
interstitial.OnAdClosed += (s, e) => { /* continue */ };
await interstitial.ShowAsync(this);
```

## WinForms

```csharp
var banner = new AdsJumbo.WinForms.BannerAd { Dock = DockStyle.Bottom };
Controls.Add(banner);
banner.ShowAd(728, 90, "YOUR_APP_ID");

var interstitial = new AdsJumbo.WinForms.InterstitialAd { ApplicationId = "YOUR_APP_ID" };
await interstitial.ShowAsync(this);
```

## Options and events

| Member | Meaning |
|---|---|
| `ApplicationId` | Your App ID |
| `WidthAd`, `HeightAd` | 728x90, 468x60, 320x50, 300x50, 300x250, 336x280, 160x600, 300x600, 160x1000 |
| `RefreshSeconds` | Refresh interval while visible (default 60, minimum 30, 0 = never) |
| `HideWhenNoAd` | Collapse the banner when there is no ad |
| `RefreshAd()` | Load a new ad now |
| `AdLoaded` | An ad is shown |
| `OnAdErrorNoAds` | No ad available |
| `OnAdError` | The ad could not load (no WebView2 runtime, offline...) |
| `OnAdClosed` | (interstitial) the user closed it |
| `InterstitialAd.CloseAfterSeconds` | Seconds before the close button works (default 5) |

Ad clicks open in the user's default browser. Change that with `AdsJumboCore.OpenLink`.
WebView2 data goes to `%LOCALAPPDATA%\AdsJumbo\WebView2\<app>`; set `AdsJumboCore.UserDataFolder` before the first ad to use another folder.

## Notes

- There is no test mode: every ad shown is a real impression. Don't click your own ads.
- Click **Request activation** on your app's page in the AdsJumbo dashboard.
- Allow `https://adsjumbo.com` if your network filters traffic.

Docs and examples: https://github.com/AdsJumbo/AdsJumbo.com · Support: info@adsjumbo.com
