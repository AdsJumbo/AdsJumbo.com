# AdsJumbo WebView2 example (WPF, .NET 8)

Banner and interstitial ads in a WPF app on .NET 8 with the WebView2 control. The same approach works in WinForms on .NET 6+, WinUI 3 and .NET MAUI on Windows.

```
dotnet run
```

Requirements: .NET 8 SDK, Windows 10 or 11 (the WebView2 runtime is part of Windows; on older PCs install it from https://developer.microsoft.com/microsoft-edge/webview2/).

1. Replace `YOUR_APP_ID` in `MainWindow.xaml.cs` with your App ID.
2. Each banner is a WebView2 with the banner's exact size, pointed at `https://adsjumbo.com/ad.php?size=728x90&app=YOUR_APP_ID`.
3. `NewWindowRequested` opens ad clicks in the user's browser.
4. `WebMessageReceived` tells you whether the slot got an ad (`loaded`) or not (`noad`), so you can hide empty slots.

## WinUI 3

Use `<WebView2 x:Name="TopBanner" Width="728" Height="90"/>` (WinUI 3 includes WebView2), call `await TopBanner.EnsureCoreWebView2Async()` and `TopBanner.CoreWebView2.Navigate(url)` the same way, and open clicks with:

```csharp
TopBanner.CoreWebView2.NewWindowRequested += async (s, e) =>
{
    e.Handled = true;
    await Windows.System.Launcher.LaunchUriAsync(new Uri(e.Uri));
};
```
