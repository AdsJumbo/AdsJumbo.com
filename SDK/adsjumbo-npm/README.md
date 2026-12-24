# adsjumbo

Banner and interstitial ads from [AdsJumbo](https://adsjumbo.com) for **Electron**, **Tauri**, **NW.js**, web views and websites. Windows 10 and 11 apps, any framework (React, Vue, Svelte, plain HTML).

```
npm install adsjumbo
```

Get your App ID: sign up at https://adsjumbo.com/account/register.php and add your app.

## Banner

```js
import { banner } from 'adsjumbo';

banner('#ad-top', { app: 'YOUR_APP_ID', size: '728x90', hideWhenNoAd: true });
```

Or with no code: `import 'adsjumbo';` once, then put this anywhere in the page:

```html
<div class="adsjumbo-ad" data-app="YOUR_APP_ID" data-size="300x250"></div>
```

Sizes: `728x90`, `468x60`, `320x50`, `300x50`, `300x250`, `336x280`, `160x600`, `300x600`, `160x1000`.
Banners refresh every 60 s while the window is visible (`refresh` in ms, minimum 30000, `0` = never).

## Interstitial

Show it at a natural break (after a level or a finished task), not at startup:

```js
import { showInterstitial } from 'adsjumbo';

await showInterstitial({ app: 'YOUR_APP_ID', closeAfter: 5 });
// continue
```

## Events

```js
banner('#ad', {
  app: 'YOUR_APP_ID',
  onLoad: () => console.log('ad shown'),
  onNoAd: () => console.log('no ad right now'),
});
```

The element also fires DOM events `adsjumbo:loaded` and `adsjumbo:noad`.

## Electron

In the **main process**, open ad clicks in the user's browser:

```js
const { setupAdsJumbo } = require('adsjumbo/electron');

const win = new BrowserWindow({ webPreferences: { contextIsolation: true } });
setupAdsJumbo(win); // ad clicks -> default browser
```

`setupAdsJumbo(win, { otherLinks: 'allow' })` keeps your own `window.open` links working as before (default: they open in the browser too).

Content-Security-Policy: allow `frame-src https://adsjumbo.com`.

## Tauri

Add `https://adsjumbo.com` to `frame-src` in the CSP of `tauri.conf.json`, then use `banner()` / `showInterstitial()` as above.

## Notes

- No test mode: every ad shown is a real impression. Don't click your own ads.
- After adding the ads, click **Request activation** on your app's page in the AdsJumbo dashboard.
- The SDK sets no cookies. Mention the ads in your privacy policy.

Docs and more platforms (WPF, WinForms, .NET 8, WinUI 3, UWP): https://github.com/AdsJumbo/AdsJumbo.com · Support: info@adsjumbo.com
