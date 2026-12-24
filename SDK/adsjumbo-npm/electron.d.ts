import type { BrowserWindow, WebContents, HandlerDetails, WindowOpenHandlerResponse } from 'electron';

export interface SetupOptions {
  /** How to open ad clicks. Default: shell.openExternal. */
  openExternal?: (url: string) => void;
  /** window.open / target=_blank links that are not ads. Default 'external'. */
  otherLinks?: 'allow' | 'deny' | 'external' | ((details: HandlerDetails) => WindowOpenHandlerResponse);
}

export declare const HOST: string;
/** Opens AdsJumbo ad clicks in the user's browser. Call once per window in the main process. */
export declare function setupAdsJumbo(target: BrowserWindow | WebContents, options?: SetupOptions): WebContents;
