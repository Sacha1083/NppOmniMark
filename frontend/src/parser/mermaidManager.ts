import type MermaidApi from 'mermaid';
import { getUiStrings } from '../i18n/strings';
import { cyrb53 } from '../utils/hash';
import { escapeHtml } from '../utils/html';
import { LruCache, type CacheStats } from '../utils/lruCache';

export type MermaidThemeName = 'dark' | 'default';
export type MermaidRuntime = Pick<typeof MermaidApi, 'initialize' | 'render'>;
export type MermaidLoader = () => Promise<MermaidRuntime>;

const mermaidSvgCache = new LruCache<string, string>(150);

let currentMermaidTheme: MermaidThemeName = 'dark';
let isThemeConfigured = false;
let initializedRuntimeTheme: MermaidThemeName | null = null;
let mermaidRuntimePromise: Promise<MermaidRuntime> | null = null;
let hydrationGeneration = 0;
let renderIdCounter = 0;

const defaultMermaidLoader: MermaidLoader = async () => {
  const mod = await import('mermaid');
  return mod.default;
};

let activeLoader: MermaidLoader = defaultMermaidLoader;

/**
 * Overrides the lazy Mermaid loader in unit tests.
 */
export function setMermaidLoaderForTests(loader: MermaidLoader | null): void {
  activeLoader = loader ?? defaultMermaidLoader;
  mermaidRuntimePromise = null;
  initializedRuntimeTheme = null;
}

/**
 * Clears the Mermaid SVG cache and resets test/runtime state.
 */
export function resetMermaidState(resetTelemetry = true): void {
  mermaidSvgCache.clear(resetTelemetry);
  currentMermaidTheme = 'dark';
  isThemeConfigured = false;
  initializedRuntimeTheme = null;
  mermaidRuntimePromise = null;
  hydrationGeneration++;
}

async function getInitializedMermaid(): Promise<MermaidRuntime> {
  if (!mermaidRuntimePromise) {
    mermaidRuntimePromise = activeLoader();
  }

  const runtime = await mermaidRuntimePromise;
  if (initializedRuntimeTheme !== currentMermaidTheme) {
    runtime.initialize({
      startOnLoad: false,
      theme: currentMermaidTheme,
      securityLevel: 'strict',
      suppressErrorRendering: true,
      fontFamily: '-apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, Helvetica, Arial, sans-serif',
      flowchart: { htmlLabels: true, curve: 'basis' }
    });
    initializedRuntimeTheme = currentMermaidTheme;
  }

  return runtime;
}

/**
 * Records the desired Mermaid theme polarity without eagerly loading the Mermaid bundle.
 * Returns true if the polarity changed and cached SVGs were invalidated.
 */
export function configureMermaid(isDark: boolean): boolean {
  const targetTheme: MermaidThemeName = isDark ? 'dark' : 'default';
  const themeChanged = isThemeConfigured && currentMermaidTheme !== targetTheme;

  if (!isThemeConfigured || themeChanged) {
    currentMermaidTheme = targetTheme;
    isThemeConfigured = true;

    if (themeChanged) {
      mermaidSvgCache.clear(false);
    }
  }

  return themeChanged;
}

export function getCurrentMermaidTheme(): MermaidThemeName {
  return currentMermaidTheme;
}

export function getMermaidCacheStats(): CacheStats {
  return mermaidSvgCache.getStats();
}

export function renderMermaidFence(
  code: string,
  lineMap?: [number, number] | null
): string {
  if (!isThemeConfigured) {
    configureMermaid(true);
  }

  const trimmedCode = code.trim();
  const hash = cyrb53(`${currentMermaidTheme}:${trimmedCode}`);
  const lineStart = lineMap ? lineMap[0] : 0;
  const lineEnd = lineMap ? Math.max(lineStart + 1, lineMap[1]) : 1;
  const lineAttrs = `data-line-start="${lineStart}" data-line-end="${lineEnd}"`;

  const cachedSvg = mermaidSvgCache.get(hash);
  if (cachedSvg !== undefined) {
    return (
      `<div class="mermaid-container mermaid-rendered" ` +
      `data-render-hash="${hash}" data-mermaid-hash="${hash}" ${lineAttrs}>` +
      `<div class="mermaid-svg-host">${cachedSvg}</div>` +
      `<pre class="mermaid-source" hidden>${escapeHtml(trimmedCode)}</pre>` +
      `</div>`
    );
  }

  return (
    `<div class="mermaid-container mermaid-pending" ` +
    `data-mermaid-hash="${hash}" ${lineAttrs}>` +
    `<pre class="mermaid-source">${escapeHtml(trimmedCode)}</pre>` +
    `</div>`
  );
}

function cleanupStrayMermaidNode(tempId: string): void {
  const stray = document.getElementById(tempId) || document.getElementById(`d${tempId}`);
  if (stray && stray.parentNode) {
    stray.parentNode.removeChild(stray);
  }
}

/**
 * Lazily loads Mermaid on demand and hydrates all `.mermaid-pending` containers.
 */
export async function hydratePendingMermaidDiagrams(
  rootContainer: HTMLElement,
  onDiagramHydrated?: () => void
): Promise<void> {
  const pendingNodes = Array.from(
    rootContainer.querySelectorAll<HTMLElement>('.mermaid-container.mermaid-pending')
  );

  if (pendingNodes.length === 0) {
    return;
  }

  const currentGen = ++hydrationGeneration;
  let anyRendered = false;
  let mermaid: MermaidRuntime | null = null;

  for (const container of pendingNodes) {
    if (currentGen !== hydrationGeneration || !container.isConnected) {
      return;
    }

    const hash = container.getAttribute('data-mermaid-hash') || '';
    const sourceEl = container.querySelector<HTMLElement>('.mermaid-source');
    const code = (sourceEl?.textContent || '').trim();

    if (!code) {
      container.classList.remove('mermaid-pending');
      continue;
    }

    const cached = mermaidSvgCache.peek(hash);
    if (cached !== undefined) {
      applyValidSvgToContainer(container, hash, code, cached);
      anyRendered = true;
      continue;
    }

    if (mermaid === null) {
      try {
        mermaid = await getInitializedMermaid();
      } catch (err) {
        const msg = err instanceof Error ? err.message : String(err);
        applySyntaxErrorToContainer(container, hash, code, msg);
        anyRendered = true;
        continue;
      }

      if (currentGen !== hydrationGeneration || !container.isConnected) {
        return;
      }
    }

    const uniqueId = `npp-mermaid-${++renderIdCounter}-${Date.now()}`;
    try {
      const { svg } = await mermaid.render(uniqueId, code);
      cleanupStrayMermaidNode(uniqueId);

      if (currentGen !== hydrationGeneration || !container.isConnected) {
        return;
      }

      mermaidSvgCache.set(hash, svg);
      applyValidSvgToContainer(container, hash, code, svg);
      anyRendered = true;
    } catch (err) {
      cleanupStrayMermaidNode(uniqueId);

      if (currentGen !== hydrationGeneration || !container.isConnected) {
        return;
      }

      const rawErrorMsg = err instanceof Error ? err.message : String(err);
      const compactError = rawErrorMsg.split('\n').slice(0, 3).join(' ').trim() || getUiStrings().mermaidSyntaxError;
      applySyntaxErrorToContainer(container, hash, code, compactError);
      anyRendered = true;
    }
  }

  if (anyRendered && currentGen === hydrationGeneration && onDiagramHydrated) {
    onDiagramHydrated();
  }
}

function applyValidSvgToContainer(
  container: HTMLElement,
  hash: string,
  code: string,
  svg: string
): void {
  container.classList.remove('mermaid-pending', 'mermaid-has-error');
  container.classList.add('mermaid-rendered');
  container.setAttribute('data-render-hash', hash);
  container.style.minHeight = '';

  container.innerHTML =
    `<div class="mermaid-svg-host">${svg}</div>` +
    `<pre class="mermaid-source" hidden>${escapeHtml(code)}</pre>`;
}

function applySyntaxErrorToContainer(
  container: HTMLElement,
  hash: string,
  code: string,
  errorMessage: string
): void {
  container.classList.remove('mermaid-pending');
  container.classList.add('mermaid-has-error');
  container.setAttribute('data-render-hash', `${hash}:err`);

  const t = getUiStrings();
  const existingSvgHost = container.querySelector<HTMLElement>('.mermaid-svg-host');
  const preservedSvgHtml = existingSvgHost ? existingSvgHost.innerHTML : '';

  if (preservedSvgHtml) {
    container.innerHTML =
      `<div class="mermaid-error-banner" title="${escapeHtml(errorMessage)}">` +
      `<span class="mermaid-error-badge">${escapeHtml(t.mermaidSyntaxIncomplete)}</span>` +
      `<span class="mermaid-error-detail">${escapeHtml(errorMessage)}</span>` +
      `</div>` +
      `<div class="mermaid-svg-host mermaid-stale-svg">${preservedSvgHtml}</div>` +
      `<pre class="mermaid-source" hidden>${escapeHtml(code)}</pre>`;
  } else {
    container.innerHTML =
      `<div class="mermaid-error-banner">` +
      `<span class="mermaid-error-badge">${escapeHtml(t.mermaidSyntaxError)}</span>` +
      `<span class="mermaid-error-detail">${escapeHtml(errorMessage)}</span>` +
      `</div>` +
      `<pre class="mermaid-source mermaid-source-fallback">${escapeHtml(code)}</pre>`;
  }
}
