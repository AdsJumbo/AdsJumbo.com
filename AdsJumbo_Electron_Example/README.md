# AdsJumbo Electron example

Banner and interstitial ads in an Electron app with the AdsJumbo Web SDK.

```
npm install
npm start
```

1. Replace `YOUR_APP_ID` in `index.html` and `renderer.js` with your App ID.
2. `main.js` opens ad clicks in the user's browser (`setWindowOpenHandler`).
3. `index.html` allows `https://adsjumbo.com` in its Content-Security-Policy.

Works the same in apps packaged as EXE, MSIX or APPX (Microsoft Store). The app needs internet access.
