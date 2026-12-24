# AdsJumbo SDK sources

| Folder | Package | Platforms |
|---|---|---|
| [`AdsJumbo.WebView2`](AdsJumbo.WebView2) | NuGet `AdsJumbo.WebView2` | WPF and WinForms on .NET 6, 7, 8, 9 and .NET Framework 4.6.2+ |
| [`adsjumbo-npm`](adsjumbo-npm) | npm `adsjumbo` | Electron, Tauri, NW.js, web views, websites |

Build:

```
dotnet pack AdsJumbo.WebView2 -c Release -o dist
cd adsjumbo-npm && npm pack --pack-destination ../dist
```

Both packages load ads from `https://adsjumbo.com/ad.php` and report `loaded` / `noad` from the ad page.
