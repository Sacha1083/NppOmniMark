import 'katex/dist/katex.min.css';
import './styles/main.css';

import {
    postHostMessage,
    type HostToWebViewMessage,
    type RenderMarkdownPayload,
    type SyncScrollPayload
} from './types/ipc';
import { MarkdownEngine } from './parser/markdownEngine';
import { getKatexCacheStats } from './parser/katexPlugin';
import {
    getMermaidCacheStats,
    hydratePendingMermaidDiagrams
} from './parser/mermaidManager';
import { reconcilePreviewDom } from './dom/reconciler';
import { ScrollSyncController } from './dom/scrollSync';
import { buildStandaloneHtmlDocument, extractFileName } from './export/standaloneHtmlExporter';
import { getUiStrings, setUiLanguage } from './i18n/strings';
import { ThemeManager } from './theme/themeManager';

/**
 * Main application coordinator inside the WebView2 runtime.
 */
class PreviewApplication {
    private readonly markdownEngine = new MarkdownEngine();
    private readonly scrollSync: ScrollSyncController;
    private readonly themeManager: ThemeManager;
    private readonly copyResetTimers = new WeakMap<HTMLButtonElement, number>();

    private readonly hudBar: HTMLElement;
    private readonly hudFile: HTMLElement;
    private readonly hudLabelLines: HTMLElement | null;
    private readonly hudLabelLn: HTMLElement | null;
    private readonly hudLabelRender: HTMLElement | null;
    private readonly hudLabelTheme: HTMLElement | null;
    private readonly hudLines: HTMLElement;
    private readonly hudCaret: HTMLElement;
    private readonly hudRenderMs: HTMLElement;
    private readonly hudKatexCache: HTMLElement;
    private readonly hudMermaidCache: HTMLElement;
    private readonly hudTheme: HTMLElement;
    private readonly hudExportPdfBtn: HTMLButtonElement;
    private readonly hudExportHtmlBtn: HTMLButtonElement;
    private readonly hudToggleBtn: HTMLButtonElement;
    private readonly truncationAlert: HTMLElement;
    private readonly viewportContainer: HTMLElement;
    private readonly previewContent: HTMLElement;

    private lastRenderPayload: RenderMarkdownPayload | null = null;
    private pendingScrollPayload: SyncScrollPayload | null = null;
    private scrollSyncRafId: number | null = null;

    public constructor() {
        this.hudBar = this.requireElement<HTMLElement>('diagnostic-hud');
        this.hudFile = this.requireElement<HTMLElement>('hud-file');
        this.hudLabelLines = document.getElementById('hud-label-lines');
        this.hudLabelLn = document.getElementById('hud-label-ln');
        this.hudLabelRender = document.getElementById('hud-label-render');
        this.hudLabelTheme = document.getElementById('hud-label-theme');
        this.hudLines = this.requireElement<HTMLElement>('hud-lines');
        this.hudCaret = this.requireElement<HTMLElement>('hud-caret');
        this.hudRenderMs = this.requireElement<HTMLElement>('hud-render-ms');
        this.hudKatexCache = this.requireElement<HTMLElement>('hud-katex-cache');
        this.hudMermaidCache = this.requireElement<HTMLElement>('hud-mermaid-cache');
        this.hudTheme = this.requireElement<HTMLElement>('hud-theme');
        this.hudExportPdfBtn = this.requireElement<HTMLButtonElement>('hud-export-pdf-btn');
        this.hudExportHtmlBtn = this.requireElement<HTMLButtonElement>('hud-export-html-btn');
        this.hudToggleBtn = this.requireElement<HTMLButtonElement>('hud-toggle-btn');
        this.truncationAlert = this.requireElement<HTMLElement>('truncation-alert');
        this.viewportContainer = this.requireElement<HTMLElement>('viewport-container');
        this.previewContent = this.requireElement<HTMLElement>('preview-content');

        this.scrollSync = new ScrollSyncController(
            this.viewportContainer,
            this.previewContent,
            (logicalLine: number) => {
                postHostMessage({
                    type: 'PREVIEW_SCROLLED',
                    line: logicalLine
                });
            }
        );

        this.themeManager = new ThemeManager(() => {
            if (this.lastRenderPayload !== null) {
                this.handleRenderMarkdown(this.lastRenderPayload);
            }
        });

        this.applyLanguage(typeof navigator !== 'undefined' ? navigator.language : 'en');
        this.bindUiEvents();
        this.bindHostIpcListener();

        postHostMessage({ type: 'WEBVIEW_READY' });
    }

    private requireElement<T extends HTMLElement>(id: string): T {
        const el = document.getElementById(id);
        if (!el) {
            throw new Error(`Required DOM element #${id} was not found in index.html.`);
        }
        return el as T;
    }

    private bindUiEvents(): void {
        this.hudExportPdfBtn.addEventListener('click', () => {
            postHostMessage({ type: 'EXPORT_PDF_REQUESTED' });
        });

        // Route HUD HTML export through the host so it always captures the active buffer path.
        this.hudExportHtmlBtn.addEventListener('click', () => {
            postHostMessage({ type: 'EXPORT_HTML_REQUESTED' });
        });

        this.hudToggleBtn.addEventListener('click', () => {
            const collapsed = this.hudBar.classList.toggle('hud-collapsed');
            const t = getUiStrings();
            this.hudToggleBtn.textContent = collapsed ? t.showHud : t.hideHud;
            postHostMessage({
                type: 'HUD_VISIBILITY_CHANGED',
                visible: !collapsed
            });
        });

        this.previewContent.addEventListener('click', (event: MouseEvent) => {
            const target = event.target as HTMLElement | null;
            if (!target) {
                return;
            }

            const copyButton = target.closest<HTMLButtonElement>('.code-copy-btn');
            if (copyButton) {
                event.preventDefault();
                void this.handleCopyCodeBlock(copyButton);
                return;
            }

            const anchor = target.closest<HTMLAnchorElement>('a[href]');
            if (anchor) {
                this.handleAnchorClick(event, anchor);
            }
        });
    }

    private async handleCopyCodeBlock(button: HTMLButtonElement): Promise<void> {
        const wrapper = button.closest('.code-block-wrapper');
        const codeElement = wrapper?.querySelector('pre code');
        const codeText = codeElement?.textContent ?? '';

        let copied = false;
        try {
            if (navigator.clipboard && navigator.clipboard.writeText) {
                await navigator.clipboard.writeText(codeText);
                copied = true;
            } else {
                copied = this.fallbackCopyText(codeText);
            }
        } catch {
            copied = this.fallbackCopyText(codeText);
        }

        if (!copied) {
            return;
        }

        const existingTimer = this.copyResetTimers.get(button);
        if (existingTimer !== undefined) {
            window.clearTimeout(existingTimer);
        }

        button.textContent = getUiStrings().copiedCode;
        button.classList.add('copied');
        const timerId = window.setTimeout(() => {
            this.copyResetTimers.delete(button);
            button.textContent = getUiStrings().copyCode;
            button.classList.remove('copied');
        }, 1500);
        this.copyResetTimers.set(button, timerId);
    }

    private fallbackCopyText(text: string): boolean {
        const textArea = document.createElement('textarea');
        textArea.value = text;
        textArea.style.position = 'fixed';
        textArea.style.opacity = '0';
        document.body.appendChild(textArea);
        textArea.focus();
        textArea.select();
        try {
            return document.execCommand('copy');
        } catch {
            return false;
        } finally {
            document.body.removeChild(textArea);
        }
    }

    private handleAnchorClick(event: MouseEvent, anchor: HTMLAnchorElement): void {
        const rawHref = anchor.getAttribute('href');
        if (!rawHref) {
            return;
        }

        if (rawHref.startsWith('#')) {
            event.preventDefault();
            const targetId = decodeURIComponent(rawHref.slice(1));
            if (!targetId) {
                return;
            }
            const targetEl = document.getElementById(targetId);
            if (targetEl) {
                targetEl.scrollIntoView({ behavior: 'smooth', block: 'start' });
            }
            return;
        }

        if (/^(?:https?:|mailto:)/i.test(rawHref)) {
            event.preventDefault();
            postHostMessage({
                type: 'OPEN_EXTERNAL_LINK',
                url: rawHref
            });
            return;
        }

        event.preventDefault();
    }

    private bindHostIpcListener(): void {
        const webview = window.chrome?.webview;
        if (!webview) {
            return;
        }

        webview.addEventListener('message', (event: MessageEvent<HostToWebViewMessage | string>) => {
            const rawData = event.data;
            let message: HostToWebViewMessage | null = null;

            if (typeof rawData === 'string') {
                try {
                    message = JSON.parse(rawData) as HostToWebViewMessage;
                } catch {
                    return;
                }
            } else if (rawData !== null && typeof rawData === 'object') {
                message = rawData;
            }

            if (!message || !message.type) {
                return;
            }

            switch (message.type) {
                case 'RENDER_MD':
                    if (message.payload) {
                        this.handleRenderMarkdown(message.payload);
                    }
                    break;

                case 'SYNC_SCROLL':
                    if (message.payload) {
                        this.scheduleSyncScroll(message.payload);
                    }
                    break;

                case 'APPLY_THEME':
                    if (message.payload) {
                        this.themeManager.applyTheme(message.payload);
                        const t = getUiStrings();
                        this.hudTheme.textContent = message.payload.isDark ? t.themeDark : t.themeLight;
                    }
                    break;

                case 'REQUEST_HTML_EXPORT':
                    void this.emitStandaloneHtmlExport();
                    break;

                case 'SET_HUD_VISIBLE':
                    if (message.payload) {
                        const visible = Boolean(message.payload.visible);
                        this.hudBar.classList.toggle('hud-collapsed', !visible);
                        const t = getUiStrings();
                        this.hudToggleBtn.textContent = visible ? t.hideHud : t.showHud;
                    }
                    break;

                case 'SET_LANGUAGE':
                    if (message.payload && message.payload.language) {
                        this.applyLanguage(message.payload.language);
                    }
                    break;
            }
        });
    }

    private applyLanguage(rawLanguage: string): void {
        const t = setUiLanguage(rawLanguage);
        document.documentElement.setAttribute('lang', t.language);

        if (this.hudLabelLines) this.hudLabelLines.textContent = t.linesLabel;
        if (this.hudLabelLn) this.hudLabelLn.textContent = t.lnLabel;
        if (this.hudLabelRender) this.hudLabelRender.textContent = t.renderLabel;
        if (this.hudLabelTheme) this.hudLabelTheme.textContent = t.themeLabel;

        this.hudTheme.textContent = this.themeManager.isDark ? t.themeDark : t.themeLight;
        const collapsed = this.hudBar.classList.contains('hud-collapsed');
        this.hudToggleBtn.textContent = collapsed ? t.showHud : t.hideHud;
        this.hudToggleBtn.title = t.toggleHudTitle;
        this.hudExportPdfBtn.title = t.exportPdfTitle;
        this.hudExportHtmlBtn.title = t.exportHtmlTitle;
        this.truncationAlert.textContent = t.truncationBanner;

        if (this.lastRenderPayload === null) {
            this.hudFile.textContent = t.ready;
        } else if (!this.lastRenderPayload.filePath) {
            this.hudFile.textContent = t.untitled;
            this.hudFile.title = t.untitled;
        }

        const copyButtons = this.previewContent.querySelectorAll<HTMLButtonElement>('.code-copy-btn');
        for (let i = 0; i < copyButtons.length; i++) {
            const btn = copyButtons[i];
            if (!btn.classList.contains('copied')) {
                btn.textContent = t.copyCode;
            }
            btn.title = t.copyCodeTitle;
        }
    }

    private async emitStandaloneHtmlExport(): Promise<void> {
        const html = await buildStandaloneHtmlDocument({
            previewElement: this.previewContent,
            filePath: this.lastRenderPayload?.filePath,
            isDark: this.themeManager.isDark,
            workspaceBaseUrl: this.lastRenderPayload?.workspaceBaseUrl
        });
        postHostMessage({
            type: 'HTML_EXPORT_READY',
            html
        });
    }

    private scheduleSyncScroll(payload: SyncScrollPayload): void {
        this.pendingScrollPayload = payload;
        if (this.scrollSyncRafId !== null) {
            return;
        }

        this.scrollSyncRafId = window.requestAnimationFrame(() => {
            this.scrollSyncRafId = null;
            const latest = this.pendingScrollPayload;
            this.pendingScrollPayload = null;
            if (!latest) {
                return;
            }

            // Read layout and scroll before mutating caret classes or HUD counters.
            this.scrollSync.scrollToLogicalLine(latest.firstVisibleLine, latest.totalLines);
            this.scrollSync.highlightCaretLine(latest.caretLine);

            const nextLines = String(latest.totalLines);
            if (this.hudLines.textContent !== nextLines) {
                this.hudLines.textContent = nextLines;
            }

            const nextCaret = String(latest.caretLine + 1);
            if (this.hudCaret.textContent !== nextCaret) {
                this.hudCaret.textContent = nextCaret;
            }
        });
    }

    private handleRenderMarkdown(payload: RenderMarkdownPayload): void {
        this.lastRenderPayload = payload;

        if (this.scrollSyncRafId !== null) {
            window.cancelAnimationFrame(this.scrollSyncRafId);
            this.scrollSyncRafId = null;
            this.pendingScrollPayload = null;
        }

        const startTime = performance.now();
        const workspaceUrl = payload.workspaceBaseUrl || 'https://npp-workspace.local/';
        const renderedHtml = this.markdownEngine.render(payload.markdown ?? '', {
            workspaceBaseUrl: workspaceUrl,
            baseDirectory: payload.baseDirectory
        });

        reconcilePreviewDom(this.previewContent, renderedHtml);
        const elapsedMs = performance.now() - startTime;

        this.truncationAlert.classList.toggle('visible', Boolean(payload.isTruncated));

        this.scrollSync.invalidateLineMap();
        this.scrollSync.scrollToLogicalLine(payload.firstVisibleLine, payload.totalLines);
        this.scrollSync.highlightCaretLine(payload.caretLine);

        const fileName = extractFileName(payload.filePath);
        this.hudFile.textContent = fileName;
        this.hudFile.title = payload.filePath || getUiStrings().untitled;
        this.hudLines.textContent = String(payload.totalLines);
        this.hudCaret.textContent = String(payload.caretLine + 1);
        this.hudRenderMs.textContent = `${elapsedMs.toFixed(1)} ms`;
        this.updateCacheTelemetry();

        void hydratePendingMermaidDiagrams(this.previewContent, () => {
            this.scrollSync.refreshGeometry(true);
            this.updateCacheTelemetry();
        });
    }

    private updateCacheTelemetry(): void {
        const katexStats = getKatexCacheStats();
        this.hudKatexCache.textContent = `${Math.round(katexStats.hitRate)}% (${katexStats.size})`;

        const mermaidStats = getMermaidCacheStats();
        this.hudMermaidCache.textContent = `${Math.round(mermaidStats.hitRate)}% (${mermaidStats.size})`;
    }
}

if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', () => {
        new PreviewApplication();
    });
} else {
    new PreviewApplication();
}
