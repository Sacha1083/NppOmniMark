import katex from 'katex';
import type MarkdownIt from 'markdown-it';
import type StateBlock from 'markdown-it/lib/rules_block/state_block.mjs';
import type StateInline from 'markdown-it/lib/rules_inline/state_inline.mjs';
import type Token from 'markdown-it/lib/token.mjs';
import { cyrb53 } from '../utils/hash';
import { LruCache, type CacheStats } from '../utils/lruCache';

/**
 * LRU cache storing rendered KaTeX HTML fragments (capacity: 500 equations).
 */
const katexHtmlCache = new LruCache<string, string>(500);

/**
 * Returns current KaTeX cache telemetry for the diagnostic HUD.
 */
export function getKatexCacheStats(): CacheStats {
  return katexHtmlCache.getStats();
}

/**
 * Clears the KaTeX HTML cache and resets hit/miss counters.
 */
export function clearKatexCache(): void {
  katexHtmlCache.clear(true);
}

/**
 * Renders a LaTeX expression to HTML using memoization via `cyrb53`.
 *
 * @param tex Raw LaTeX expression.
 * @param displayMode True for block display equations, false for inline equations.
 * @param lineMap Optional 0-based [lineStart, lineEnd] tuple for block elements.
 */
export function renderKatexExpression(
  tex: string,
  displayMode: boolean,
  lineMap?: [number, number] | null
): string {
  const normalizedTex = tex.trim();
  const hash = cyrb53(`${normalizedTex}${displayMode ? ':block' : ':inline'}`);

  let innerHtml = katexHtmlCache.get(hash);
  if (innerHtml === undefined) {
    try {
      if (typeof document !== 'undefined' && document.compatMode !== 'CSS1Compat') {
        try {
          Object.defineProperty(document, 'compatMode', {
            value: 'CSS1Compat',
            configurable: true
          });
        } catch {
          // Ignore if read-only in browser environment
        }
      }
      innerHtml = katex.renderToString(normalizedTex, {
        displayMode,
        throwOnError: false,
        strict: 'ignore',
        output: 'htmlAndMathml',
        trust: false
      });
    } catch (err) {
      const msg = err instanceof Error ? err.message : String(err);
      innerHtml = `<span class="katex-error" title="${escapeHtmlAttr(msg)}">${escapeHtml(normalizedTex)}</span>`;
    }
    katexHtmlCache.set(hash, innerHtml);
  }

  if (displayMode) {
    const lineAttrs = lineMap
      ? ` data-line-start="${lineMap[0]}" data-line-end="${Math.max(lineMap[0] + 1, lineMap[1])}"`
      : '';
    return `<div class="math-block katex-block-container" data-render-hash="${hash}"${lineAttrs}>${innerHtml}</div>`;
  }

  return `<span class="math-inline katex-inline" data-render-hash="${hash}">${innerHtml}</span>`;
}

function escapeHtml(str: string): string {
  return str
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;');
}

function escapeHtmlAttr(str: string): string {
  return escapeHtml(str).replace(/'/g, '&#39;');
}

/**
 * Checks Pandoc/GitHub flanking rules for `$...$` inline math delimiters so currency
 * values like `$100 and $200` are never misparsed as LaTeX.
 */
function isValidInlineDollarDelim(
  src: string,
  pos: number,
  max: number
): { canOpen: boolean; canClose: boolean } {
  const prevChar = pos > 0 ? src.charCodeAt(pos - 1) : -1;
  const nextChar = pos + 1 < max ? src.charCodeAt(pos + 1) : -1;

  const isNextWhitespace = nextChar === 0x20 || nextChar === 0x09 || nextChar === 0x0a || nextChar === 0x0d;
  const isPrevWhitespace = prevChar === 0x20 || prevChar === 0x09 || prevChar === 0x0a || prevChar === 0x0d;
  const isNextDigit = nextChar >= 0x30 && nextChar <= 0x39;
  const isPrevDigit = prevChar >= 0x30 && prevChar <= 0x39;

  // Opening `$` cannot be followed by whitespace or preceded by a digit (e.g. 5$10)
  const canOpen = !isNextWhitespace && nextChar !== -1 && !isPrevDigit;
  // Closing `$` cannot be preceded by whitespace or followed by a digit (e.g. $100 and $200)
  const canClose = !isPrevWhitespace && prevChar !== -1 && !isNextDigit;

  return { canOpen, canClose };
}

/**
 * Inline rule parsing `$...$`, `$$...$$`, `\(...\)`, and `\[...\]`.
 */
function mathInlineRule(state: StateInline, silent: boolean): boolean {
  const src = state.src;
  const pos = state.pos;
  const max = state.posMax;

  // 1. Handle LaTeX `\(...\)` and `\[...\]` delimiters
  if (src.charCodeAt(pos) === 0x5c /* \ */ && pos + 1 < max) {
    const second = src.charCodeAt(pos + 1);
    if (second === 0x28 /* ( */ || second === 0x5b /* [ */) {
      const isDisplay = second === 0x5b;
      const closeMarker = isDisplay ? '\\]' : '\\)';
      const start = pos + 2;
      let searchPos = start;
      let foundEnd = -1;

      while (searchPos < max) {
        const idx = src.indexOf(closeMarker, searchPos);
        if (idx === -1 || idx >= max) {
          break;
        }
        // Verify the backslash of closeMarker is not itself escaped
        let backslashes = 0;
        let k = idx - 1;
        while (k >= start && src.charCodeAt(k) === 0x5c) {
          backslashes++;
          k--;
        }
        if (backslashes % 2 === 0) {
          foundEnd = idx;
          break;
        }
        searchPos = idx + 2;
      }

      if (foundEnd === -1) {
        return false;
      }

      if (!silent) {
        const content = src.slice(start, foundEnd);
        const token = state.push(isDisplay ? 'math_inline_display' : 'math_inline', 'math', 0);
        token.markup = isDisplay ? '\\[' : '\\(';
        token.content = content;
      }

      state.pos = foundEnd + 2;
      return true;
    }
  }

  // 2. Handle `$` and `$$` delimiters
  if (src.charCodeAt(pos) !== 0x24 /* $ */) {
    return false;
  }

  // Check if this is `$$...$$` on a single inline span
  if (pos + 1 < max && src.charCodeAt(pos + 1) === 0x24 /* $ */) {
    const start = pos + 2;
    let searchPos = start;
    let foundEnd = -1;

    while (searchPos < max - 1) {
      const idx = src.indexOf('$$', searchPos);
      if (idx === -1 || idx >= max - 1) {
        break;
      }
      let backslashes = 0;
      let k = idx - 1;
      while (k >= start && src.charCodeAt(k) === 0x5c) {
        backslashes++;
        k--;
      }
      if (backslashes % 2 === 0) {
        foundEnd = idx;
        break;
      }
      searchPos = idx + 2;
    }

    if (foundEnd !== -1 && foundEnd > start) {
      if (!silent) {
        const token = state.push('math_inline_display', 'math', 0);
        token.markup = '$$';
        token.content = src.slice(start, foundEnd);
      }
      state.pos = foundEnd + 2;
      return true;
    }
    return false;
  }

  // Single `$` inline math
  const openCheck = isValidInlineDollarDelim(src, pos, max);
  if (!openCheck.canOpen) {
    return false;
  }

  const start = pos + 1;
  let match = start;
  while ((match = src.indexOf('$', match)) !== -1 && match < max) {
    // Ignore escaped `\$`
    let backslashes = 0;
    let k = match - 1;
    while (k >= start && src.charCodeAt(k) === 0x5c) {
      backslashes++;
      k--;
    }
    if (backslashes % 2 === 0) {
      const closeCheck = isValidInlineDollarDelim(src, match, max);
      if (closeCheck.canClose) {
        const content = src.slice(start, match);
        if (content.trim().length > 0) {
          if (!silent) {
            const token = state.push('math_inline', 'math', 0);
            token.markup = '$';
            token.content = content;
          }
          state.pos = match + 1;
          return true;
        }
      }
    }
    match++;
  }

  return false;
}

/**
 * Block rule parsing `$$...$$` and `\[...\]` display math blocks (single-line and multi-line).
 */
function mathBlockRule(
  state: StateBlock,
  startLine: number,
  endLine: number,
  silent: boolean
): boolean {
  let pos = state.bMarks[startLine] + state.tShift[startLine];
  let max = state.eMarks[startLine];

  if (pos + 2 > max) {
    return false;
  }

  const marker = state.src.slice(pos, pos + 2);
  if (marker !== '$$' && marker !== '\\[') {
    return false;
  }

  const closeMarker = marker === '$$' ? '$$' : '\\]';
  pos += 2;
  let firstLine = state.src.slice(pos, max);

  if (silent) {
    return true;
  }

  let nextLine = startLine;
  let foundClosing = false;
  let lastLine = '';

  // Single-line block equation: `$$ E = mc^2 $$`
  const trimmedFirst = firstLine.trim();
  if (trimmedFirst.endsWith(closeMarker) && trimmedFirst.length >= closeMarker.length) {
    const candidate = firstLine.slice(0, firstLine.lastIndexOf(closeMarker));
    if (!candidate.endsWith('\\')) {
      firstLine = candidate;
      foundClosing = true;
    }
  }

  while (!foundClosing) {
    nextLine++;
    if (nextLine >= endLine) {
      break;
    }

    pos = state.bMarks[nextLine] + state.tShift[nextLine];
    max = state.eMarks[nextLine];

    if (pos < max && state.tShift[nextLine] < state.blkIndent) {
      break;
    }

    const lineText = state.src.slice(pos, max);
    const closeIdx = lineText.lastIndexOf(closeMarker);
    if (closeIdx !== -1 && lineText.slice(closeIdx + closeMarker.length).trim() === '') {
      lastLine = lineText.slice(0, closeIdx);
      foundClosing = true;
      break;
    }
  }

  if (!foundClosing) {
    return false;
  }

  state.line = nextLine + 1;

  let content: string;
  if (nextLine === startLine) {
    content = firstLine;
  } else {
    const middleLines = state.getLines(startLine + 1, nextLine, state.tShift[startLine], true);
    content =
      (firstLine.trim() ? firstLine + '\n' : '') +
      middleLines +
      (lastLine.trim() ? lastLine : '');
  }

  const token: Token = state.push('math_block', 'math', 0);
  token.block = true;
  token.content = content.trim();
  token.map = [startLine, state.line];
  token.markup = marker;
  return true;
}

/**
 * Registers KaTeX inline and block rules on a MarkdownIt instance.
 */
export function katexPlugin(md: MarkdownIt): void {
  md.inline.ruler.after('escape', 'math_inline', mathInlineRule);
  md.block.ruler.after('blockquote', 'math_block', mathBlockRule, {
    alt: ['paragraph', 'reference', 'blockquote', 'list']
  });

  md.renderer.rules.math_inline = (tokens, idx) => {
    return renderKatexExpression(tokens[idx].content, false);
  };

  md.renderer.rules.math_inline_display = (tokens, idx) => {
    return renderKatexExpression(tokens[idx].content, true);
  };

  md.renderer.rules.math_block = (tokens, idx) => {
    const token = tokens[idx];
    return renderKatexExpression(token.content, true, token.map);
  };
}
