import mermaid from 'mermaid';
import { cyrb53 } from '../utils/hash';
import { LruCache, type CacheStats } from '../utils/lruCache';

export type MermaidThemeName = 'dark' | 'default';

/**
 * LRU cache storing rendered Mermaid SVG strings (capacity: 150 diagrams).
 */
const mermaidSvgCache = new LruCache<string, string>(150);

let currentMermaidTheme: MermaidThemeName = 'dark';
let isMermaidConfigured = false;
let hydrationGeneration = 0;
let renderIdCounter = 0;

/**
 * Initializes or reconfigures the Mermaid runtime with strict security and suppressed global error popups.
 */
export function configureMermaid(isDark: boolean): boolean {
  const targetTheme: MermaidThemeName = isDark ? 'dark' : 'default';
  const themeChanged = isMermaidConfigured && currentMermaidTheme !== targetTheme;

  if (!isMermaidConfigured || themeChanged) {
    currentMermaidTheme = targetTheme;
    isMermaidConfigured = true;

    if (themeChanged) {
      // Invalidate cached SVGs because they have theme colors baked into their inline styles
      mermaidSvgCache.clear(false);
    }

    mermaid.initialize({
      startOnLoad: false,
      theme: currentMermaidTheme,
      securityLevel: 'strict',
      suppressErrorRendering: true,
      fontFamily: '-apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, Helvetica, Arial, sans-serif',
      flowchart: { htmlLabels: true, curve: 'basis' }
    });
  }

  return themeChanged;
}

/**
 * Returns the active Mermaid theme identifier ('dark' or 'default').
 */
export function getCurrentMermaidTheme(): MermaidThemeName {
  return currentMermaidTheme;
}

/**
 * Returns Mermaid SVG cache telemetry for the diagnostic HUD.
 */
export function getMermaidCacheStats(): CacheStats {
  return mermaidSvgCache.getStats();
}

function escapeHtml(raw: string): string {
  return raw
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;');
}

/**
 * Synchronous fence renderer invoked during `md.render()`.
 * - Fast path (cache hit): returns the complete `<svg>` immediately with `data-render-hash`
 *   so `morphdom` skips touching the diagram completely (zero flicker when typing elsewhere).
 * - Slow path (cache miss): emits a `.mermaid-pending` placeholder containing the raw diagram
 *   source to be hydrated asynchronously after DOM reconciliation.
 */
export function renderMermaidFence(
  code: string,
  lineMap?: [number, number] | null
): string {
  if (!isMermaidConfigured) {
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

/**
 * Removes any stray temporary DOM nodes Mermaid might leave behind in the document body.
 */
function cleanupStrayMermaidNode(tempId: string): void {
  const stray = document.getElementById(tempId) || document.getElementById(`d${tempId}`);
  if (stray && stray.parentNode) {
    stray.parentNode.removeChild(stray);
  }
}

/**
 * Asynchronously hydrates all `.mermaid-pending` containers in the DOM after `morphdom` completes.
 * Preserves previous valid SVGs in semi-transparent state if the user is mid-typing a syntax error,
 * preventing jarring vertical layout shifts.
 *
 * @param rootContainer Root preview element (`#preview-content`).
 * @param onDiagramHydrated Callback invoked when at least one diagram finishes rendering so the
 *                          scroll sync spatial index can be updated.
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

  for (const container of pendingNodes) {
    // Abort if a newer render pass has superseded this hydration pass or node was detached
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

    // Check if an identical diagram earlier in the same document already populated the cache
    const cached = mermaidSvgCache.peek(hash);
    if (cached !== undefined) {
      applyValidSvgToContainer(container, hash, code, cached);
      anyRendered = true;
      continue;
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
      const compactError = rawErrorMsg.split('\n').slice(0, 3).join(' ').trim() || 'Mermaid syntax error';
      applySyntaxErrorToContainer(container, hash, code, compactError);
      anyRendered = true;
    }
  }

  if (anyRendered && currentGen === hydrationGeneration && onDiagramHydrated) {
    onDiagramHydrated();
  }
}

/**
 * Injects a valid rendered SVG into a Mermaid container and marks its `data-render-hash`
 * so subsequent edits elsewhere in the document skip it in O(1).
 */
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

/**
 * Displays a compact, non-intrusive syntax warning inside the diagram block when the user is
 * mid-typing an incomplete Mermaid diagram. If a previous valid SVG was preserved by the
 * reconciler, keeps it visible in semi-transparency to prevent vertical layout collapse.
 */
function applySyntaxErrorToContainer(
  container: HTMLElement,
  hash: string,
  code: string,
  errorMessage: string
): void {
  container.classList.remove('mermaid-pending');
  container.classList.add('mermaid-has-error');
  container.setAttribute('data-render-hash', `${hash}:err`);

  const existingSvgHost = container.querySelector<HTMLElement>('.mermaid-svg-host');
  const preservedSvgHtml = existingSvgHost ? existingSvgHost.innerHTML : '';

  if (preservedSvgHtml) {
    container.innerHTML =
      `<div class="mermaid-error-banner" title="${escapeHtml(errorMessage)}">` +
      `<span class="mermaid-error-badge">Mermaid Syntax Incomplete</span>` +
      `<span class="mermaid-error-detail">${escapeHtml(errorMessage)}</span>` +
      `</div>` +
      `<div class="mermaid-svg-host mermaid-stale-svg">${preservedSvgHtml}</div>` +
      `<pre class="mermaid-source" hidden>${escapeHtml(code)}</pre>`;
  } else {
    container.innerHTML =
      `<div class="mermaid-error-banner">` +
      `<span class="mermaid-error-badge">Mermaid Syntax Error</span>` +
      `<span class="mermaid-error-detail">${escapeHtml(errorMessage)}</span>` +
      `</div>` +
      `<pre class="mermaid-source mermaid-source-fallback">${escapeHtml(code)}</pre>`;
  }
}
