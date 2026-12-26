// AdsJumbo banner and interstitial ads in a native Win32 C++ app (no XAML, no UWP, no .NET).
// Each ad slot is a WebView2 control pointed at https://adsjumbo.com/ad.php?size=...&app=YOUR_APP_ID
// Build: see README.md (CMake downloads the WebView2 SDK by itself).

#include <windows.h>
#include <shellapi.h>
#include <shlobj.h>
#include <wrl.h>
#include <string>
#include "WebView2.h"

using Microsoft::WRL::Callback;
using Microsoft::WRL::ComPtr;

// Replace with the App ID from your AdsJumbo dashboard.
static const wchar_t* kAppId = L"YOUR_APP_ID";

static HWND g_hwnd = nullptr;
static HWND g_btnShow = nullptr;
static HWND g_btnClose = nullptr;
static ComPtr<ICoreWebView2Environment> g_env;

struct Slot {
    const wchar_t* size;            // "728x90", "300x250" or "fullscreen"
    int x, y, w, h;                 // position in 96-DPI pixels (fullscreen: filled in on resize)
    ComPtr<ICoreWebView2Controller> controller;
    ComPtr<ICoreWebView2> view;
    bool hasAd = true;              // false after the ad page reports "noad"
};

static Slot g_top    = { L"728x90",     16,  56, 728,  90 };
static Slot g_rect   = { L"300x250",    16, 162, 300, 250 };
static Slot g_inter  = { L"fullscreen",  0,  48,   0,   0 };
static bool g_interOpen = false;

enum { ID_SHOW = 101, ID_CLOSE = 102, TIMER_REFRESH = 1, TIMER_CLOSE = 2 };

static std::wstring AdUrl(const wchar_t* size) {
    return std::wstring(L"https://adsjumbo.com/ad.php?size=") + size + L"&app=" + kAppId;
}

static int Scale(int v) { return MulDiv(v, GetDpiForWindow(g_hwnd), 96); }

static void Place(Slot& s) {
    if (!s.controller) return;
    RECT r = { Scale(s.x), Scale(s.y), Scale(s.x + s.w), Scale(s.y + s.h) };
    if (&s == &g_inter) {           // interstitial covers the window below the button bar
        GetClientRect(g_hwnd, &r);
        r.top = Scale(48);
    }
    s.controller->put_Bounds(r);
}

static void OpenInBrowser(LPCWSTR url) {
    if (_wcsnicmp(url, L"https://", 8) == 0 || _wcsnicmp(url, L"http://", 7) == 0)
        ShellExecuteW(nullptr, L"open", url, nullptr, nullptr, SW_SHOWNORMAL);
}

static void CreateSlot(Slot& s, bool visible) {
    g_env->CreateCoreWebView2Controller(g_hwnd,
        Callback<ICoreWebView2CreateCoreWebView2ControllerCompletedHandler>(
            [&s, visible](HRESULT hr, ICoreWebView2Controller* controller) -> HRESULT {
                if (FAILED(hr) || !controller) return S_OK;
                s.controller = controller;
                s.controller->get_CoreWebView2(&s.view);
                s.controller->put_IsVisible(visible ? TRUE : FALSE);

                ComPtr<ICoreWebView2Settings> settings;
                s.view->get_Settings(&settings);
                settings->put_AreDefaultContextMenusEnabled(FALSE);
                settings->put_AreDevToolsEnabled(FALSE);
                settings->put_IsStatusBarEnabled(FALSE);
                settings->put_IsZoomControlEnabled(FALSE);

                // Open ad clicks in the user's default browser, never inside the app.
                s.view->add_NewWindowRequested(
                    Callback<ICoreWebView2NewWindowRequestedEventHandler>(
                        [](ICoreWebView2*, ICoreWebView2NewWindowRequestedEventArgs* args) -> HRESULT {
                            LPWSTR uri = nullptr;
                            args->put_Handled(TRUE);
                            if (SUCCEEDED(args->get_Uri(&uri)) && uri) {
                                OpenInBrowser(uri);
                                CoTaskMemFree(uri);
                            }
                            return S_OK;
                        }).Get(), nullptr);

                // The ad page posts {"adsjumbo":1,"event":"loaded"|"noad","size":"..."}:
                // hide a banner slot when there is no ad for it.
                if (&s != &g_inter) {
                    s.view->add_WebMessageReceived(
                        Callback<ICoreWebView2WebMessageReceivedEventHandler>(
                            [&s](ICoreWebView2*, ICoreWebView2WebMessageReceivedEventArgs* args) -> HRESULT {
                                LPWSTR msg = nullptr;
                                if (SUCCEEDED(args->TryGetWebMessageAsString(&msg)) && msg) {
                                    std::wstring m(msg);
                                    CoTaskMemFree(msg);
                                    if (m.find(L"\"noad\"") != std::wstring::npos) s.hasAd = false;
                                    else if (m.find(L"\"loaded\"") != std::wstring::npos) s.hasAd = true;
                                    else return S_OK;
                                    s.controller->put_IsVisible(s.hasAd && !g_interOpen ? TRUE : FALSE);
                                }
                                return S_OK;
                            }).Get(), nullptr);
                }

                Place(s);
                if (&s == &g_inter) {
                    if (g_interOpen) s.view->Navigate(AdUrl(s.size).c_str());
                    SetWindowPos(g_btnClose, HWND_TOP, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE);
                } else {
                    s.view->Navigate(AdUrl(s.size).c_str());
                }
                return S_OK;
            }).Get());
}

static void ShowBanners(bool show) {
    for (Slot* s : { &g_top, &g_rect })
        if (s->controller) s->controller->put_IsVisible(show && s->hasAd ? TRUE : FALSE);
}

static void ShowInterstitial() {
    g_interOpen = true;
    ShowBanners(false);                      // banners stay hidden while the interstitial covers the window
    ShowWindow(g_btnClose, SW_SHOW);
    EnableWindow(g_btnClose, FALSE);         // the close button works after 5 seconds
    SetTimer(g_hwnd, TIMER_CLOSE, 5000, nullptr);
    if (!g_inter.controller) { CreateSlot(g_inter, true); return; }
    Place(g_inter);
    g_inter.controller->put_IsVisible(TRUE);
    g_inter.view->Navigate(AdUrl(g_inter.size).c_str());
}

static void CloseInterstitial() {
    g_interOpen = false;
    ShowWindow(g_btnClose, SW_HIDE);
    ShowBanners(true);
    if (g_inter.controller) {
        g_inter.controller->put_IsVisible(FALSE);
        g_inter.view->Navigate(L"about:blank");
    }
}

static void StartWebView2() {
    wchar_t* local = nullptr;
    std::wstring dataDir;
    if (SUCCEEDED(SHGetKnownFolderPath(FOLDERID_LocalAppData, 0, nullptr, &local))) {
        dataDir = std::wstring(local) + L"\\AdsJumboWin32Example";
        CoTaskMemFree(local);
    }
    HRESULT hr = CreateCoreWebView2EnvironmentWithOptions(nullptr, dataDir.empty() ? nullptr : dataDir.c_str(), nullptr,
        Callback<ICoreWebView2CreateCoreWebView2EnvironmentCompletedHandler>(
            [](HRESULT hr, ICoreWebView2Environment* env) -> HRESULT {
                if (FAILED(hr) || !env) {
                    // No WebView2 runtime on this PC (it ships with Windows 10/11; older PCs can install it).
                    SetWindowTextW(g_hwnd, L"AdsJumbo example - WebView2 runtime not found, ads disabled");
                    return S_OK;
                }
                g_env = env;
                CreateSlot(g_top, true);
                CreateSlot(g_rect, true);
                return S_OK;
            }).Get());
    if (FAILED(hr))
        SetWindowTextW(g_hwnd, L"AdsJumbo example - WebView2 runtime not found, ads disabled");
}

static LRESULT CALLBACK WndProc(HWND hwnd, UINT msg, WPARAM wp, LPARAM lp) {
    switch (msg) {
    case WM_CREATE:
        g_hwnd = hwnd;
        g_btnShow = CreateWindowW(L"BUTTON", L"Show interstitial", WS_CHILD | WS_VISIBLE | BS_PUSHBUTTON,
            Scale(16), Scale(10), Scale(150), Scale(30), hwnd, (HMENU)ID_SHOW, nullptr, nullptr);
        g_btnClose = CreateWindowW(L"BUTTON", L"Close ad", WS_CHILD | BS_PUSHBUTTON,
            Scale(180), Scale(10), Scale(110), Scale(30), hwnd, (HMENU)ID_CLOSE, nullptr, nullptr);
        StartWebView2();
        // Refresh banners every 60 seconds, only while the window is in front and not minimized.
        SetTimer(hwnd, TIMER_REFRESH, 60 * 1000, nullptr);
        return 0;
    case WM_COMMAND:
        if (LOWORD(wp) == ID_SHOW) ShowInterstitial();
        if (LOWORD(wp) == ID_CLOSE) CloseInterstitial();
        return 0;
    case WM_TIMER:
        if (wp == TIMER_CLOSE) { KillTimer(hwnd, TIMER_CLOSE); EnableWindow(g_btnClose, TRUE); }
        if (wp == TIMER_REFRESH && GetForegroundWindow() == hwnd && !IsIconic(hwnd) && !g_interOpen) {
            if (g_top.view) g_top.view->Navigate(AdUrl(g_top.size).c_str());
            if (g_rect.view) g_rect.view->Navigate(AdUrl(g_rect.size).c_str());
        }
        return 0;
    case WM_SIZE:
        Place(g_inter);
        return 0;
    case WM_DPICHANGED: {
        RECT* r = (RECT*)lp;
        SetWindowPos(hwnd, nullptr, r->left, r->top, r->right - r->left, r->bottom - r->top, SWP_NOZORDER | SWP_NOACTIVATE);
        Place(g_top); Place(g_rect); Place(g_inter);
        return 0;
    }
    case WM_DESTROY:
        KillTimer(hwnd, TIMER_REFRESH);
        for (Slot* s : { &g_top, &g_rect, &g_inter })
            if (s->controller) { s->controller->Close(); s->controller.Reset(); s->view.Reset(); }
        g_env.Reset();
        PostQuitMessage(0);
        return 0;
    }
    return DefWindowProcW(hwnd, msg, wp, lp);
}

int WINAPI wWinMain(HINSTANCE inst, HINSTANCE, PWSTR, int show) {
    SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
    if (FAILED(CoInitializeEx(nullptr, COINIT_APARTMENTTHREADED))) return 1;

    WNDCLASSW wc = {};
    wc.lpfnWndProc = WndProc;
    wc.hInstance = inst;
    wc.hCursor = LoadCursor(nullptr, IDC_ARROW);
    wc.hbrBackground = (HBRUSH)(COLOR_WINDOW + 1);
    wc.lpszClassName = L"AdsJumboWin32Example";
    RegisterClassW(&wc);

    HWND hwnd = CreateWindowW(wc.lpszClassName, L"AdsJumbo Win32 C++ example", WS_OVERLAPPEDWINDOW,
        CW_USEDEFAULT, CW_USEDEFAULT, 800, 480, nullptr, nullptr, inst, nullptr);
    if (!hwnd) return 1;
    // Size the window for the 728x90 banner at the current DPI.
    SetWindowPos(hwnd, nullptr, 0, 0, Scale(800), Scale(480), SWP_NOMOVE | SWP_NOZORDER);
    ShowWindow(hwnd, show);
    UpdateWindow(hwnd);

    MSG msg;
    while (GetMessageW(&msg, nullptr, 0, 0)) {
        TranslateMessage(&msg);
        DispatchMessageW(&msg);
    }
    CoUninitialize();
    return 0;
}
