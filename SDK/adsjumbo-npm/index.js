/*!
 * adsjumbo 1.0.0 — AdsJumbo ads for Electron, Tauri, NW.js, web views and websites.
 * https://github.com/AdsJumbo/AdsJumbo.com · MIT
 * Ads load in an iframe from https://adsjumbo.com/ad.php; nothing else is contacted.
 */
(function (root, factory) {
  if (typeof module === 'object' && module.exports) module.exports = factory(root);
  else root.AdsJumbo = factory(root);
})(typeof window !== 'undefined' ? window : this, function (w) {
  'use strict';

  var HOST = 'https://adsjumbo.com';
  var VERSION = '1.0.0';
  var SIZES = ['728x90', '468x60', '320x50', '300x50', '300x250', '336x280', '160x600', '300x600', '160x1000'];
  var CSP = "script-src 'self'; frame-src https://adsjumbo.com";
  var api = { version: VERSION, host: HOST, sizes: SIZES.slice(), csp: CSP };

  function noDom() { throw new Error('adsjumbo: call this in the page (renderer), not in the Electron main process. For the main process use require("adsjumbo/electron").'); }
  if (!w || !w.document) {
    api.banner = api.showInterstitial = api.scan = noDom;
    api.adUrl = adUrl;
    return api;
  }
  if (w.AdsJumbo && w.AdsJumbo.version && w.AdsJumbo.banner) return w.AdsJumbo;

  var d = w.document;
  var slots = [];

  function adUrl(app, size) {
    return HOST + '/ad.php?size=' + encodeURIComponent(size) + '&app=' + encodeURIComponent(app || '') +
      '&sdk=npm-' + VERSION + '&v=' + Date.now();
  }

  function makeFrame(app, size, width, height) {
    var f = d.createElement('iframe');
    f.src = adUrl(app, size);
    f.title = 'Advertisement';
    f.setAttribute('frameborder', '0');
    f.setAttribute('scrolling', 'no');
    f.setAttribute('allow', 'autoplay');
    f.setAttribute('referrerpolicy', 'no-referrer-when-downgrade');
    f.style.cssText = 'border:0;overflow:hidden;display:block;width:' + width + ';height:' + height + ';background:transparent';
    return f;
  }

  /**
   * Show a banner in an element.
   * @param {Element|string} target element or CSS selector
   * @param {{app:string,size?:string,refresh?:number,hideWhenNoAd?:boolean,onLoad?:Function,onNoAd?:Function}} opts
   * @returns {{refresh:Function,destroy:Function,element:Element}}
   */
  function banner(target, opts) {
    var el = typeof target === 'string' ? d.querySelector(target) : target;
    if (!el) throw new Error('adsjumbo: banner target not found: ' + target);
    opts = opts || {};
    var app = opts.app || el.getAttribute('data-app') || '';
    var size = String(opts.size || el.getAttribute('data-size') || '728x90').toLowerCase();
    if (SIZES.indexOf(size) < 0) size = '728x90';
    var wh = size.split('x');
    el.style.width = wh[0] + 'px';
    el.style.height = wh[1] + 'px';
    el.style.overflow = 'hidden';
    el.setAttribute('data-adsjumbo-mounted', '1');
    el.setAttribute('data-size', size);
    var f = makeFrame(app, size, wh[0] + 'px', wh[1] + 'px');
    el.innerHTML = '';
    el.appendChild(f);

    var refreshAttr = opts.refresh != null ? opts.refresh : el.getAttribute('data-refresh');
    var every = refreshAttr == null ? 60000 : parseInt(refreshAttr, 10);
    var timer = null;
    if (every !== 0 && !isNaN(every)) {
      timer = setInterval(function () { if (!d.hidden) f.src = adUrl(app, size); }, Math.max(30000, every));
    }
    var slot = {
      element: el, frame: f, opts: opts,
      refresh: function () { f.src = adUrl(app, size); },
      destroy: function () {
        if (timer) clearInterval(timer);
        if (f.parentNode) f.parentNode.removeChild(f);
        el.removeAttribute('data-adsjumbo-mounted');
        slots = slots.filter(function (s) { return s !== slot; });
      }
    };
    slots.push(slot);
    return slot;
  }

  /** Mount every .adsjumbo-ad element that isn't mounted yet. */
  function scan() {
    var list = d.querySelectorAll('.adsjumbo-ad:not([data-adsjumbo-mounted])');
    for (var i = 0; i < list.length; i++) banner(list[i], {});
  }

  // ad.php posts {adsjumbo:1, event:'loaded'|'noad', size} to its parent.
  w.addEventListener('message', function (e) {
    if (e.origin !== HOST || !e.data || !e.data.adsjumbo) return;
    for (var i = 0; i < slots.length; i++) {
      var s = slots[i];
      if (s.frame.contentWindow !== e.source) continue;
      var ev = e.data.event === 'noad' ? 'noad' : 'loaded';
      if (s.opts.hideWhenNoAd) s.element.style.display = ev === 'noad' ? 'none' : '';
      var cb = ev === 'noad' ? s.opts.onNoAd : s.opts.onLoad;
      if (typeof cb === 'function') { try { cb(e.data); } catch (x) {} }
      try { s.element.dispatchEvent(new CustomEvent('adsjumbo:' + ev, { detail: e.data, bubbles: true })); } catch (x) {}
    }
    var inter = d.getElementById('adsjumbo-interstitial');
    if (inter && inter.__aj && inter.__aj.frame.contentWindow === e.source) inter.__aj.onEvent(e.data);
  });

  /**
   * Full-screen ad. Show it at a natural break, not at startup.
   * @param {{app:string,closeAfter?:number,onClose?:Function,onLoad?:Function,onNoAd?:Function}} opts
   * @returns {Promise<void>} resolves when the user closes the ad
   */
  function showInterstitial(opts) {
    opts = opts || {};
    return new Promise(function (resolve) {
      if (d.getElementById('adsjumbo-interstitial')) return resolve();
      var box = d.createElement('div');
      box.id = 'adsjumbo-interstitial';
      box.setAttribute('role', 'dialog');
      box.setAttribute('aria-label', 'Advertisement');
      box.style.cssText = 'position:fixed;top:0;left:0;right:0;bottom:0;z-index:2147483646;background:rgba(0,0,0,.88)';
      var f = makeFrame(opts.app, 'fullscreen', '100%', '100%');
      f.style.position = 'absolute'; f.style.top = '0'; f.style.left = '0';
      var btn = d.createElement('button');
      btn.type = 'button';
      btn.setAttribute('aria-label', 'Close ad');
      btn.textContent = '\u2715';
      btn.disabled = true;
      btn.style.cssText = 'position:absolute;top:12px;right:12px;z-index:2147483647;width:36px;height:36px;border-radius:18px;border:0;' +
        'background:#fff;color:#000;font:18px/36px Arial,sans-serif;cursor:pointer;opacity:.45';
      var wait = Math.max(0, opts.closeAfter == null ? 5 : opts.closeAfter);
      function enable() { btn.disabled = false; btn.style.opacity = '1'; }
      if (wait) setTimeout(enable, wait * 1000); else enable();
      function close() {
        d.documentElement.style.overflow = prevOverflow;
        if (box.parentNode) box.parentNode.removeChild(box);
        d.removeEventListener('keydown', onKey);
        if (typeof opts.onClose === 'function') { try { opts.onClose(); } catch (x) {} }
        resolve();
      }
      function onKey(e) { if (e.key === 'Escape' && !btn.disabled) close(); }
      btn.onclick = function () { if (!btn.disabled) close(); };
      d.addEventListener('keydown', onKey);
      box.__aj = {
        frame: f,
        onEvent: function (data) {
          var cb = data.event === 'noad' ? opts.onNoAd : opts.onLoad;
          if (typeof cb === 'function') { try { cb(data); } catch (x) {} }
        }
      };
      box.appendChild(f);
      box.appendChild(btn);
      var prevOverflow = d.documentElement.style.overflow;
      d.documentElement.style.overflow = 'hidden';
      d.body.appendChild(box);
    });
  }

  api.banner = banner;
  api.scan = scan;
  api.refresh = function () { for (var i = 0; i < slots.length; i++) slots[i].refresh(); };
  api.showInterstitial = showInterstitial;
  api.adUrl = adUrl;

  if (d.readyState === 'loading') d.addEventListener('DOMContentLoaded', scan); else scan();
  if (w.MutationObserver) {
    var start = function () { new w.MutationObserver(scan).observe(d.documentElement, { childList: true, subtree: true }); };
    if (d.documentElement) start(); else d.addEventListener('DOMContentLoaded', start);
  }
  w.AdsJumbo = api;
  return api;
});
