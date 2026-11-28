import { getCurrentUiLanguage, getUiStrings } from '../i18n/strings';
import { DEFAULT_WORKSPACE_BASE_URL } from '../parser/workspaceAssetPlugin';
import { escapeHtml, escapeHtmlAttr } from '../utils/html';

const MAX_INLINE_ASSET_BYTES = 5 * 1024 * 1024;
const ASSETS_HOST_PREFIX = 'https://npp-markdown.local/';

export interface StandaloneExportOptions {
  previewElement: HTMLElement;
  filePath?: string;
  isDark: boolean;
  language?: string;
  rootInlineStyle?: string;
  workspaceBaseUrl?: string;
  assetFetcher?: (url: string) => Promise<string | null>;
}

/**
 * Extracts a short display filename from a Windows or POSIX file path.
 */
export function extractFileName(filePath?: string): string {
  if (!filePath) {
    return getUiStrings().untitled;
  }
  const normalized = filePath.replace(/\\/g, '/');
  const lastSlash = normalized.lastIndexOf('/');
  return lastSlash >= 0 ? normalized.slice(lastSlash + 1) : normalized;
}

async function fetchAsDataUrl(url: string): Promise<string | null> {
  if (typeof fetch !== 'function' || typeof FileReader === 'undefined') {
    return null;
  }

  try {
    const response = await fetch(url);
    if (!response.ok) {
      return null;
    }

    const blob = await response.blob();
    if (blob.size > MAX_INLINE_ASSET_BYTES) {
      return null;
    }

    return await new Promise<string | null>((resolve) => {
      const reader = new FileReader();
      reader.onloadend = () => {
        resolve(typeof reader.result === 'string' ? reader.result : null);
      };
      reader.onerror = () => resolve(null);
      reader.readAsDataURL(blob);
    });
  } catch {
    return null;
  }
}

async function inlineFontFaceRule(
  ruleText: string,
  fetcher: (url: string) => Promise<string | null>
): Promise<string | null> {
  if (ruleText.includes('data:font/') || ruleText.includes('data:application/')) {
    return ruleText;
  }

  const urlMatch = /url\(\s*["']?([^"')]+?\.woff2)["']?\s*\)/i.exec(ruleText);
  if (!urlMatch) {
    return null;
  }

  const rawUrl = urlMatch[1];
  let resolvedUrl = rawUrl;
  try {
    const base = typeof window !== 'undefined' && window.location?.href ? window.location.href : ASSETS_HOST_PREFIX;
    resolvedUrl = new URL(rawUrl, base).href;
  } catch {
    return null;
  }

  const dataUrl = await fetcher(resolvedUrl);
  if (!dataUrl) {
    return null;
  }

  return ruleText.replace(urlMatch[0], `url("${dataUrl}")`);
}

async function collectStandaloneCss(fetcher: (url: string) => Promise<string | null>): Promise<string> {
  const cssChunks: string[] = [];
  const pendingFonts: Array<{ index: number; rule: string }> = [];

  for (let i = 0; i < document.styleSheets.length; i++) {
    const sheet = document.styleSheets[i];
    try {
      const rules = sheet.cssRules;
      for (let j = 0; j < rules.length; j++) {
        const ruleText = rules[j].cssText;
        if (ruleText.startsWith('@font-face')) {
          pendingFonts.push({ index: cssChunks.length, rule: ruleText });
          cssChunks.push('');
        } else {
          cssChunks.push(ruleText);
        }
      }
    } catch {
      // Ignore inaccessible stylesheets.
    }
  }

  if (pendingFonts.length > 0) {
    const resolvedFonts = await Promise.all(
      pendingFonts.map((entry) => inlineFontFaceRule(entry.rule, fetcher))
    );
    for (let i = 0; i < pendingFonts.length; i++) {
      cssChunks[pendingFonts[i].index] = resolvedFonts[i] ?? '';
    }
  }

  return cssChunks
    .filter((chunk) => chunk.length > 0)
    .join('\n')
    .replace(/<\/style/gi, '<\\/style');
}

async function inlineWorkspaceImages(
  root: HTMLElement,
  workspaceBaseUrl: string,
  fetcher: (url: string) => Promise<string | null>
): Promise<void> {
  const prefix = workspaceBaseUrl || DEFAULT_WORKSPACE_BASE_URL;
  const images = Array.from(root.querySelectorAll<HTMLImageElement>('img[src]'));
  const cache = new Map<string, Promise<string | null>>();

  await Promise.all(
    images.map(async (img) => {
      const src = img.getAttribute('src') || '';
      if (!src.startsWith(prefix)) {
        return;
      }

      let pending = cache.get(src);
      if (!pending) {
        pending = fetcher(src);
        cache.set(src, pending);
      }

      const dataUrl = await pending;
      if (dataUrl) {
        img.setAttribute('src', dataUrl);
      }
    })
  );
}

/**
 * Builds a self-contained single-file HTML document with inlined styles, workspace images,
 * and local KaTeX fonts when available.
 */
export async function buildStandaloneHtmlDocument(options: StandaloneExportOptions): Promise<string> {
  const fetcher = options.assetFetcher ?? fetchAsDataUrl;
  const title = extractFileName(options.filePath);
  const lang = options.language || getCurrentUiLanguage() || 'en';
  const themeName = options.isDark ? 'dark' : 'light';
  const rootInlineStyle = options.rootInlineStyle ?? document.documentElement.getAttribute('style') ?? '';

  const clone = options.previewElement.cloneNode(true) as HTMLElement;
  clone.querySelectorAll('.code-copy-btn').forEach((btn) => btn.remove());
  clone.querySelectorAll('.active-cursor-block').forEach((el) => el.classList.remove('active-cursor-block'));

  const [inlinedCss] = await Promise.all([
    collectStandaloneCss(fetcher),
    inlineWorkspaceImages(clone, options.workspaceBaseUrl || DEFAULT_WORKSPACE_BASE_URL, fetcher)
  ]);

  const styleAttr = rootInlineStyle ? ` style="${escapeHtmlAttr(rootInlineStyle)}"` : '';

  return [
    '<!DOCTYPE html>',
    `<html lang="${escapeHtmlAttr(lang)}" data-theme="${themeName}" class="theme-${themeName}"${styleAttr}>`,
    '<head>',
    '    <meta charset="UTF-8" />',
    '    <meta name="viewport" content="width=device-width, initial-scale=1.0" />',
    `    <title>${escapeHtml(title)}</title>`,
    '    <style>',
    inlinedCss,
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
