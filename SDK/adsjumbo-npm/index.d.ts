export type AdSize = '728x90' | '468x60' | '320x50' | '300x50' | '300x250' | '336x280' | '160x600' | '300x600' | '160x1000';

export interface AdEventData { adsjumbo: 1; event: 'loaded' | 'noad'; size: string; }

export interface BannerOptions {
  /** Your App ID from the AdsJumbo dashboard. */
  app: string;
  /** Banner size. Default 728x90. */
  size?: AdSize;
  /** Refresh interval in ms while the page is visible (minimum 30000, 0 = never). Default 60000. */
  refresh?: number;
  /** Hide the element when there is no ad. */
  hideWhenNoAd?: boolean;
  onLoad?: (data: AdEventData) => void;
  onNoAd?: (data: AdEventData) => void;
}

export interface BannerSlot {
  element: HTMLElement;
  refresh(): void;
  destroy(): void;
}

export interface InterstitialOptions {
  app: string;
  /** Seconds before the close button works. Default 5. */
  closeAfter?: number;
  onClose?: () => void;
  onLoad?: (data: AdEventData) => void;
  onNoAd?: (data: AdEventData) => void;
}

export declare const version: string;
export declare const host: string;
export declare const sizes: AdSize[];
/** Minimal Content-Security-Policy directives AdsJumbo needs. */
export declare const csp: string;
export declare function banner(target: HTMLElement | string, options: BannerOptions): BannerSlot;
export declare function showInterstitial(options: InterstitialOptions): Promise<void>;
/** Mount every .adsjumbo-ad element on the page (runs automatically). */
export declare function scan(): void;
/** Load new ads in every banner. */
export declare function refresh(): void;
export declare function adUrl(app: string, size: AdSize | 'fullscreen'): string;
