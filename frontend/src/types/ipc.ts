/**
 * TypeScript IPC contracts strictly aligned with C# FastJsonSerializer in Core/Models/IpcPayloads.cs.
 * All line numbers exchanged over IPC are 0-based logical document lines matching Scintilla.
 */

export type OutgoingFromHostType =
  | 'RENDER_MD'
  | 'SYNC_SCROLL'
  | 'APPLY_THEME'
  | 'REQUEST_HTML_EXPORT'
  | 'SET_HUD_VISIBLE'
  | 'SET_LANGUAGE';

export type IncomingToHostType =
  | 'WEBVIEW_READY'
  | 'PREVIEW_SCROLLED'
  | 'OPEN_EXTERNAL_LINK'
  | 'HTML_EXPORT_READY'
  | 'EXPORT_PDF_REQUESTED'
  | 'EXPORT_HTML_REQUESTED'
  | 'HUD_VISIBILITY_CHANGED';

/**
 * Standard envelope emitted by FastJsonSerializer on the C# host.
 */
export interface HostIpcEnvelope<TPayload = unknown> {
  type: OutgoingFromHostType;
  seq: number;
  sentAt: number;
  payload: TPayload;
}

/**
 * Payload of RENDER_MD messages (Core/Models/IpcPayloads.cs -> RenderMarkdownPayload).
 */
export interface RenderMarkdownPayload {
  markdown: string;
  isTruncated: boolean;
  filePath: string;
  baseDirectory: string;
  workspaceBaseUrl: string;
  totalLines: number;
  caretLine: number;
  firstVisibleLine: number;
  reason: string;
}

/**
 * Payload of SYNC_SCROLL messages (Core/Models/IpcPayloads.cs -> SyncScrollPayload).
 */
export interface SyncScrollPayload {
  firstVisibleLine: number;
  caretLine: number;
  totalLines: number;
  linesOnScreen: number;
}

/**
 * Payload of APPLY_THEME messages (Core/Models/IpcPayloads.cs -> ApplyThemePayload).
 */
export interface ApplyThemePayload {
  isDark: boolean;
  background: string;
  foreground: string;
  panelBackground: string;
  accent: string;
  border: string;
  mutedText: string;
}

/**
 * Payload of SET_HUD_VISIBLE messages.
 */
export interface SetHudVisiblePayload {
  visible: boolean;
}

/**
 * Payload of SET_LANGUAGE messages.
 */
export interface SetLanguagePayload {
  language: string;
}

/**
 * Discriminated union of all messages sent from C# host to WebView2.
 */
export type HostToWebViewMessage =
  | (HostIpcEnvelope<RenderMarkdownPayload> & { type: 'RENDER_MD' })
  | (HostIpcEnvelope<SyncScrollPayload> & { type: 'SYNC_SCROLL' })
  | (HostIpcEnvelope<ApplyThemePayload> & { type: 'APPLY_THEME' })
  | (HostIpcEnvelope<Record<string, never>> & { type: 'REQUEST_HTML_EXPORT' })
  | (HostIpcEnvelope<SetHudVisiblePayload> & { type: 'SET_HUD_VISIBLE' })
  | (HostIpcEnvelope<SetLanguagePayload> & { type: 'SET_LANGUAGE' });

/**
 * Messages sent from WebView2 back to the C# host (parsed by FastJsonSerializer.TryDeserialize).
 */
export type WebViewToHostMessage =
  | { type: 'WEBVIEW_READY' }
  | { type: 'PREVIEW_SCROLLED'; line: number }
  | { type: 'OPEN_EXTERNAL_LINK'; url: string }
  | { type: 'HTML_EXPORT_READY'; html: string }
  | { type: 'EXPORT_PDF_REQUESTED' }
  | { type: 'EXPORT_HTML_REQUESTED' }
  | { type: 'HUD_VISIBILITY_CHANGED'; visible: boolean };

/**
 * Microsoft Edge WebView2 injected window bridge typing.
 */
export interface WebView2Bridge {
  postMessage(message: WebViewToHostMessage): void;
  addEventListener(
    type: 'message',
    listener: (event: MessageEvent<HostToWebViewMessage | string>) => void
  ): void;
  removeEventListener(
    type: 'message',
    listener: (event: MessageEvent<HostToWebViewMessage | string>) => void
  ): void;
}

declare global {
  interface Window {
    chrome?: {
      webview?: WebView2Bridge;
    };
  }
}

/**
 * Posts a strongly-typed message to the C# host via WebView2 IPC if running inside the host.
 */
export function postHostMessage(message: WebViewToHostMessage): void {
  if (window.chrome?.webview) {
    window.chrome.webview.postMessage(message);
  }
}
