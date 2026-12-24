/*!
 * adsjumbo/electron — main-process helper: opens AdsJumbo ad clicks in the user's browser.
 *
 *   const { setupAdsJumbo } = require('adsjumbo/electron');
 *   setupAdsJumbo(mainWindow);
 */
'use strict';

var HOST = 'https://adsjumbo.com';

function isAdFrame(details) {
  try {
    var frameUrl = (details.frame && details.frame.url) || (details.referrer && details.referrer.url) || '';
    return frameUrl.indexOf(HOST) === 0;
  } catch (e) { return false; }
}

function isWebUrl(url) { return /^https?:\/\//i.test(url || ''); }

/**
 * @param {Electron.BrowserWindow|Electron.WebContents} target
 * @param {{ openExternal?: (url: string) => void, otherLinks?: 'allow'|'deny'|'external'|((details:any)=>any) }} [options]
 *   otherLinks: what to do with window.open / target=_blank links that are not ads. Default 'external'.
 */
function setupAdsJumbo(target, options) {
  options = options || {};
  var electron = require('electron');
  var contents = target && target.webContents ? target.webContents : target;
  if (!contents || typeof contents.setWindowOpenHandler !== 'function') {
    throw new Error('adsjumbo/electron: pass a BrowserWindow or its webContents');
  }
  var open = options.openExternal || function (url) { electron.shell.openExternal(url); };
  var other = options.otherLinks == null ? 'external' : options.otherLinks;

  contents.setWindowOpenHandler(function (details) {
    if (isAdFrame(details)) {
      if (isWebUrl(details.url)) open(details.url);
      return { action: 'deny' };
    }
    if (typeof other === 'function') return other(details);
    if (other === 'allow') return { action: 'allow' };
    if (other === 'external' && isWebUrl(details.url)) open(details.url);
    return { action: 'deny' };
  });

  // An ad frame that navigates itself to the advertiser (user click) goes to the browser instead.
  contents.on('will-frame-navigate', function (e) {
    try {
      if (!e.frame || e.isMainFrame || !e.isUserGesture) return;
      var from = e.frame.url || '';
      if (from.indexOf(HOST) === 0 && e.url.indexOf(HOST) !== 0 && isWebUrl(e.url)) {
        e.preventDefault();
        open(e.url);
      }
    } catch (x) {}
  });
  return contents;
}

module.exports = { setupAdsJumbo: setupAdsJumbo, HOST: HOST };
