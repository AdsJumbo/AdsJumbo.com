// AdsJumbo Electron example: page script.
const APP_ID = 'YOUR_APP_ID';
const status = document.getElementById('status');

// Hide a banner slot when there is no ad for it.
document.addEventListener('adsjumbo:noad', (e) => {
  e.target.style.display = 'none';
});
document.addEventListener('adsjumbo:loaded', (e) => {
  status.textContent = 'Ad loaded (' + (e.detail && e.detail.size) + ')';
});

// Interstitial at a natural break (here: a button click).
document.getElementById('showInterstitial').addEventListener('click', () => {
  if (!window.AdsJumbo) return; // script not loaded yet (offline?)
  window.AdsJumbo.showInterstitial({
    app: APP_ID,
    closeAfter: 5,
    onClose: () => { status.textContent = 'Interstitial closed'; }
  });
});
