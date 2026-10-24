import type MarkdownIt from 'markdown-it';

/**
 * Default virtual host base URL mapped by PreviewDockingForm.cs to the active document's directory.
 */
export const DEFAULT_WORKSPACE_BASE_URL = 'https://npp-workspace.local/';

/**
 * Runtime state passed via MarkdownIt `env` during each render pass so asset URLs
 * resolve against the active Notepad++ buffer's directory.
 */
export interface MarkdownRenderEnv {
  workspaceBaseUrl?: string;
  baseDirectory?: string;
}

/**
 * Returns true if the URL already specifies an external, virtual, or inline scheme
 * that should not be rewritten to the workspace virtual host.
 */
function hasExplicitExternalOrDataScheme(url: string): boolean {
  const trimmed = url.trim();
  if (!trimmed || trimmed.startsWith('#') || trimmed.startsWith('//')) {
    return true;
  }
  return /^(?:https?:|data:|blob:|mailto:|tel:|javascript:|about:)/i.test(trimmed);
}

/**
 * Normalizes a relative path or local filesystem reference into a safe URL rooted at
 * `https://npp-workspace.local/` so local images load natively without CORS or `file://` errors.
 */
export function resolveWorkspaceAssetUrl(
  rawUrl: string,
  workspaceBaseUrl: string = DEFAULT_WORKSPACE_BASE_URL,
  baseDirectory = ''
): string {
  if (!rawUrl) {
    return rawUrl;
  }

  const trimmed = rawUrl.trim();
  if (hasExplicitExternalOrDataScheme(trimmed)) {
    return trimmed;
  }

  const effectiveBase = (workspaceBaseUrl || DEFAULT_WORKSPACE_BASE_URL).endsWith('/')
    ? workspaceBaseUrl || DEFAULT_WORKSPACE_BASE_URL
    : `${workspaceBaseUrl}/`;

  let candidate = trimmed;

  // Handle file:/// URIs or rooted Windows paths if they reside inside the current workspace directory
  if (/^file:\/\//i.test(candidate)) {
    try {
      const parsed = new URL(candidate);
      candidate = decodeURIComponent(parsed.pathname).replace(/^\/([a-zA-Z]:)/, '$1');
    } catch {
      return trimmed;
    }
  }

  // Convert backslashes to forward slashes
  const normalizedCandidate = candidate.replace(/\\/g, '/');
  const normalizedBaseDir = baseDirectory ? baseDirectory.replace(/\\/g, '/').replace(/\/+$/, '') : '';

  let relativePath = normalizedCandidate;

  if (
    normalizedBaseDir &&
    normalizedCandidate.toLowerCase().startsWith(normalizedBaseDir.toLowerCase() + '/')
  ) {
    relativePath = normalizedCandidate.slice(normalizedBaseDir.length + 1);
  } else if (/^[a-zA-Z]:\//.test(normalizedCandidate)) {
    // Absolute path outside the current workspace directory cannot be served by the folder mapping
    return trimmed;
  }

  // Strip leading "./" or "/" segments
  relativePath = relativePath.replace(/^(?:\.\/|\/)+/, '');

  try {
    return new URL(relativePath, effectiveBase).href;
  } catch {
    return `${effectiveBase}${relativePath}`;
  }
}

/**
 * Rewrites relative `<img ... src="...">` attributes inside raw HTML blocks or inline HTML tokens.
 */
function rewriteHtmlImageSources(
  html: string,
  workspaceBaseUrl: string,
  baseDirectory: string
): string {
  if (!html.includes('<img') && !html.includes('<IMG')) {
    return html;
  }

  return html.replace(
    /(<img\b[^>]*?\bsrc\s*=\s*)(["'])([^"']+)\2/gi,
    (_fullMatch, prefix: string, quote: string, srcValue: string) => {
      const resolved = resolveWorkspaceAssetUrl(srcValue, workspaceBaseUrl, baseDirectory);
      return `${prefix}${quote}${resolved}${quote}`;
    }
  );
}

/**
 * Markdown-it plugin that intercepts standard Markdown images (`![alt](src)`) as well as raw
 * HTML `<img>` tags, rewriting relative paths to `https://npp-workspace.local/`.
 */
export function workspaceAssetPlugin(md: MarkdownIt): void {
  const defaultImageRule =
    md.renderer.rules.image ||
    function (tokens, idx, options, _env, self) {
      return self.renderToken(tokens, idx, options);
    };

  md.renderer.rules.image = (tokens, idx, options, env: MarkdownRenderEnv | undefined, self) => {
    const token = tokens[idx];
    const srcRaw = token.attrGet('src');

    let resolvedSrc = srcRaw || '';
    const workspaceUrl = env?.workspaceBaseUrl || DEFAULT_WORKSPACE_BASE_URL;
    if (srcRaw) {
      const baseDir = env?.baseDirectory || '';
      resolvedSrc = resolveWorkspaceAssetUrl(srcRaw, workspaceUrl, baseDir);
      token.attrSet('src', resolvedSrc);
    }

    // Local virtual-host images are served from disk with near-zero latency; loading them
    // eagerly prevents 0px -> full-height layout shifts (stutter) while scrolling down.
    if (!resolvedSrc.startsWith(workspaceUrl)) {
      token.attrSet('loading', 'lazy');
    }
    token.attrSet('decoding', 'async');

    return defaultImageRule(tokens, idx, options, env, self);
  };

  const defaultHtmlBlockRule = md.renderer.rules.html_block;
  md.renderer.rules.html_block = (tokens, idx, options, env: MarkdownRenderEnv | undefined, self) => {
    const rawHtml = defaultHtmlBlockRule
      ? defaultHtmlBlockRule(tokens, idx, options, env, self)
      : tokens[idx].content;
    const workspaceUrl = env?.workspaceBaseUrl || DEFAULT_WORKSPACE_BASE_URL;
    const baseDir = env?.baseDirectory || '';
    return rewriteHtmlImageSources(rawHtml, workspaceUrl, baseDir);
  };

  const defaultHtmlInlineRule = md.renderer.rules.html_inline;
  md.renderer.rules.html_inline = (tokens, idx, options, env: MarkdownRenderEnv | undefined, self) => {
    const rawHtml = defaultHtmlInlineRule
      ? defaultHtmlInlineRule(tokens, idx, options, env, self)
      : tokens[idx].content;
    const workspaceUrl = env?.workspaceBaseUrl || DEFAULT_WORKSPACE_BASE_URL;
    const baseDir = env?.baseDirectory || '';
    return rewriteHtmlImageSources(rawHtml, workspaceUrl, baseDir);
  };
}
