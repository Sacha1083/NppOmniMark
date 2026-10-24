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
import { getUiStrings, setUiLanguage } from './i18n/strings';
import { ThemeManager } from './theme/themeManager';

/**
 * Extracts the filename portion from a Windows or POSIX path for compact HUD display.
 */
function extractFileName(filePath: string): string {
    if (!filePath) {
        return getUiStrings().untitled;
    }
    const normalized = filePath.replace(/\\/g, '/');
    const lastSlash = normalized.lastIndexOf('/');
    return lastSlash >= 0 ? normalized.slice(lastSlash + 1) : normalized;
}

/**
 * Main application coordinator inside the WebView2 runtime.
 */
class PreviewApplication {
    private readonly markdownEngine = new MarkdownEngine();
    private readonly scrollSync: ScrollSyncController;
    private readonly themeManager: ThemeManager;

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

        // Notify C# PreviewDockingForm that the DOM and IPC bridge are ready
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

        this.hudExportHtmlBtn.addEventListener('click', () => {
            this.emitStandaloneHtmlExport();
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

            // 1. Delegated handler for code block "Copy" buttons
            const copyButton = target.closest<HTMLButtonElement>('.code-copy-btn');
            if (copyButton) {
                event.preventDefault();
                void this.handleCopyCodeBlock(copyButton);
                return;
            }

            // 2. Delegated handler for links (internal anchors vs external URLs)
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

        try {
            if (navigator.clipboard && navigator.clipboard.writeText) {
                await navigator.clipboard.writeText(codeText);
            } else {
                this.fallbackCopyText(codeText);
            }

            button.textContent = getUiStrings().copiedCode;
            button.classList.add('copied');
            window.setTimeout(() => {
                button.textContent = getUiStrings().copyCode;
                button.classList.remove('copied');
            }, 1500);
        } catch {
            this.fallbackCopyText(codeText);
        }
    }

    private fallbackCopyText(text: string): void {
        const textArea = document.createElement('textarea');
        textArea.value = text;
        textArea.style.position = 'fixed';
        textArea.style.opacity = '0';
        document.body.appendChild(textArea);
        textArea.focus();
        textArea.select();
        try {
            document.execCommand('copy');
        } finally {
            document.body.removeChild(textArea);
        }
    }

    private handleAnchorClick(event: MouseEvent, anchor: HTMLAnchorElement): void {
        const rawHref = anchor.getAttribute('href');
        if (!rawHref) {
            return;
        }

        // Internal heading anchor navigation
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

        // External HTTP/HTTPS/mailto links are delegated to the C# host for safe OS browser launch
        if (/^(?:https?:|mailto:)/i.test(rawHref)) {
            event.preventDefault();
            postHostMessage({
                type: 'OPEN_EXTERNAL_LINK',
                url: rawHref
            });
            return;
        }

        // Prevent arbitrary navigation away from the virtual preview host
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
                    this.emitStandaloneHtmlExport();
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

        if (this.hudLabelLines) {
            this.hudLabelLines.textContent = t.linesLabel;
        }
        if (this.hudLabelLn) {
            this.hudLabelLn.textContent = t.lnLabel;
        }
        if (this.hudLabelRender) {
            this.hudLabelRender.textContent = t.renderLabel;
        }
        if (this.hudLabelTheme) {
            this.hudLabelTheme.textContent = t.themeLabel;
        }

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

    private emitStandaloneHtmlExport(): void {
        const html = this.buildStandaloneHtmlDocument();
        postHostMessage({
            type: 'HTML_EXPORT_READY',
            html
        });
    }

    private buildStandaloneHtmlDocument(): string {
        const title = extractFileName(this.lastRenderPayload?.filePath ?? 'Document');
        const isDark = this.themeManager.isDark;
        const rootInlineStyle = document.documentElement.getAttribute('style') ?? '';

        const cssChunks: string[] = [];
        for (let i = 0; i < document.styleSheets.length; i++) {
            const sheet = document.styleSheets[i];
            try {
                const rules = sheet.cssRules;
                for (let j = 0; j < rules.length; j++) {
                    const ruleText = rules[j].cssText;
                    // Strip local relative font @font-face declarations that would 404 in standalone files
                    if (!ruleText.startsWith('@font-face') || ruleText.includes('data:font/')) {
                        cssChunks.push(ruleText);
                    }
                }
            } catch {
                // Ignore cross-origin stylesheet access errors if any
            }
        }

        // Clone preview content and strip interactive/editor-only UI artifacts
        const clone = this.previewContent.cloneNode(true) as HTMLElement;
        const copyButtons = clone.querySelectorAll('.code-copy-btn');
        for (let i = 0; i < copyButtons.length; i++) {
            copyButtons[i].remove();
        }
        const activeBlocks = clone.querySelectorAll('.active-cursor-block');
        for (let i = 0; i < activeBlocks.length; i++) {
            activeBlocks[i].classList.remove('active-cursor-block');
        }

        return [
            '<!DOCTYPE html>',
            `<html lang="en" data-theme="${isDark ? 'dark' : 'light'}" class="theme-${isDark ? 'dark' : 'light'}"${rootInlineStyle ? ` style="${rootInlineStyle.replace(/"/g, '&quot;')}"` : ''}>`,
            '<head>',
            '    <meta charset="UTF-8" />',
            '    <meta name="viewport" content="width=device-width, initial-scale=1.0" />',
            `    <title>${title.replace(/</g, '&lt;').replace(/>/g, '&gt;')}</title>`,
            '    <style>',
            cssChunks.join('\n'),
            '        html, body { height: auto !important; overflow: auto !important; }',
            '        .standalone-container { max-width: 920px; margin: 0 auto; padding: 32px 24px 64px; }',
            '    </style>',
            '</head>',
            '<body>',
            '    <main class="standalone-container">',
            `        <article class="markdown-body">${clone.innerHTML}</article>`,
            '    </main>',
            '</body>',
            '</html>'
        ].join('\n');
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

            // 1. Perform DOM geometry reads and scroll first while layout is clean (avoids forced reflow)
            this.scrollSync.scrollToLogicalLine(latest.firstVisibleLine, latest.totalLines);

            // 2. Apply DOM mutations (caret class & HUD counters) after layout reads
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
        // Perform layout reads and scroll BEFORE mutating caret classes or HUD text
        this.scrollSync.scrollToLogicalLine(payload.firstVisibleLine, payload.totalLines);
        this.scrollSync.highlightCaretLine(payload.caretLine);

        // Update HUD telemetry
        const fileName = extractFileName(payload.filePath);
        this.hudFile.textContent = fileName;
        this.hudFile.title = payload.filePath || getUiStrings().untitled;
        this.hudLines.textContent = String(payload.totalLines);
        this.hudCaret.textContent = String(payload.caretLine + 1);
        this.hudRenderMs.textContent = `${elapsedMs.toFixed(1)} ms`;
        this.updateCacheTelemetry();

        // Hydrate any uncached Mermaid diagrams asynchronously without blocking the UI thread
        void hydratePendingMermaidDiagrams(this.previewContent, () => {
            this.scrollSync.refreshGeometry(true);
            this.updateCacheTelemetry();
        });
    }

    private updateCacheTelemetry(): void {
        const katexStats = getKatexCacheStats();
        const katexHitPct = Math.round(katexStats.hitRate);
        this.hudKatexCache.textContent = `${katexHitPct}% (${katexStats.size})`;

        const mermaidStats = getMermaidCacheStats();
        const mermaidHitPct = Math.round(mermaidStats.hitRate);
        this.hudMermaidCache.textContent = `${mermaidHitPct}% (${mermaidStats.size})`;
    }
}

// Bootstrap the application when the DOM is ready
if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', () => {
        new PreviewApplication();
    });
} else {
    new PreviewApplication();
}
