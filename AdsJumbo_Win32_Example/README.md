# AdsJumbo Win32 C++ example (native desktop, no UWP)

Banner and interstitial ads in a plain Win32 C++ app: no XAML, no UWP, no .NET and no companion process. Each ad slot is a [WebView2](https://learn.microsoft.com/microsoft-edge/webview2/) control pointed at the AdsJumbo ad URL:

```
https://adsjumbo.com/ad.php?size=728x90&app=YOUR_APP_ID
```

The same approach works in MFC, ATL, wxWidgets, Qt (`QWebEngineView`) and any other native framework that can host a web view.

## Build

Requirements: Visual Studio 2019 or 2022 with "Desktop development with C++", CMake 3.20+, Windows 10 or 11 (the WebView2 runtime is part of Windows; on older PCs install it from https://developer.microsoft.com/microsoft-edge/webview2/).

```
cmake -S . -B build -A x64
cmake --build build --config Release
build\Release\AdsJumboWin32Example.exe
```

CMake downloads the WebView2 SDK (NuGet package `Microsoft.Web.WebView2`) by itself and links the static loader, so the `.exe` needs no extra DLL. In an existing Visual Studio project, install the `Microsoft.Web.WebView2` NuGet package instead and copy the code from `main.cpp`.

## How it works

1. Replace `YOUR_APP_ID` in `main.cpp` with the App ID from your dashboard (add the app with type **WinForm & WPF (desktop)**).
2. `CreateSlot` creates one WebView2 controller per ad slot, sized exactly to the banner (728x90 and 300x250 here; all sizes: https://adsjumbo.com/sizes).
3. `NewWindowRequested` opens ad clicks in the user's default browser.
4. `WebMessageReceived` gets `{"adsjumbo":1,"event":"loaded"|"noad"}` from the ad page, so an empty slot is hidden.
5. Banners refresh every 60 seconds, only while the window is in front and not minimized.
6. **Show interstitial** opens a full-window ad (`size=fullscreen`); its close button works after 5 seconds. Show it at a natural break, never while the user is working.

The ad runs in its own web view and has no access to your app's data. Banners scale with the monitor's DPI.
