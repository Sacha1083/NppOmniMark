import MarkdownIt from 'markdown-it';
import type Token from 'markdown-it/lib/token.mjs';
import hljs from 'highlight.js/lib/core';

// Curated subset of high-usage languages to keep bundle size lean while covering 99% of workflows
import c from 'highlight.js/lib/languages/c';
import cpp from 'highlight.js/lib/languages/cpp';
import csharp from 'highlight.js/lib/languages/csharp';
import java from 'highlight.js/lib/languages/java';
import python from 'highlight.js/lib/languages/python';
import javascript from 'highlight.js/lib/languages/javascript';
import typescript from 'highlight.js/lib/languages/typescript';
import rust from 'highlight.js/lib/languages/rust';
import go from 'highlight.js/lib/languages/go';
import json from 'highlight.js/lib/languages/json';
import yaml from 'highlight.js/lib/languages/yaml';
import xml from 'highlight.js/lib/languages/xml';
import css from 'highlight.js/lib/languages/css';
import bash from 'highlight.js/lib/languages/bash';
import powershell from 'highlight.js/lib/languages/powershell';
import sql from 'highlight.js/lib/languages/sql';
import markdown from 'highlight.js/lib/languages/markdown';
import diff from 'highlight.js/lib/languages/diff';
import ini from 'highlight.js/lib/languages/ini';
import plaintext from 'highlight.js/lib/languages/plaintext';

import { cyrb53 } from '../utils/hash';
import { getUiStrings } from '../i18n/strings';
import { lineMapPlugin } from './lineMapPlugin';
import { workspaceAssetPlugin, type MarkdownRenderEnv } from './workspaceAssetPlugin';
import { katexPlugin, renderKatexExpression } from './katexPlugin';
import { renderMermaidFence } from './mermaidManager';

let languagesRegistered = false;

function registerHighlightLanguages(): void {
  if (languagesRegistered) {
    return;
  }
  languagesRegistered = true;

  hljs.registerLanguage('c', c);
  hljs.registerLanguage('cpp', cpp);
  hljs.registerLanguage('csharp', csharp);
  hljs.registerLanguage('java', java);
  hljs.registerLanguage('python', python);
  hljs.registerLanguage('javascript', javascript);
  hljs.registerLanguage('typescript', typescript);
  hljs.registerLanguage('rust', rust);
  hljs.registerLanguage('go', go);
  hljs.registerLanguage('json', json);
  hljs.registerLanguage('yaml', yaml);
  hljs.registerLanguage('xml', xml);
  hljs.registerLanguage('css', css);
  hljs.registerLanguage('bash', bash);
  hljs.registerLanguage('powershell', powershell);
  hljs.registerLanguage('sql', sql);
  hljs.registerLanguage('markdown', markdown);
  hljs.registerLanguage('diff', diff);
  hljs.registerLanguage('ini', ini);
  hljs.registerLanguage('plaintext', plaintext);

  hljs.registerAliases(['h'], { languageName: 'c' });
  hljs.registerAliases(['c++', 'cc', 'cxx', 'hpp', 'hxx'], { languageName: 'cpp' });
  hljs.registerAliases(['cs', 'dotnet'], { languageName: 'csharp' });
  hljs.registerAliases(['py'], { languageName: 'python' });
  hljs.registerAliases(['js', 'jsx', 'mjs', 'cjs'], { languageName: 'javascript' });
  hljs.registerAliases(['ts', 'tsx'], { languageName: 'typescript' });
  hljs.registerAliases(['rs'], { languageName: 'rust' });
  hljs.registerAliases(['golang'], { languageName: 'go' });
  hljs.registerAliases(['json5', 'jsonc'], { languageName: 'json' });
  hljs.registerAliases(['yml'], { languageName: 'yaml' });
  hljs.registerAliases(['html', 'xhtml', 'svg', 'csproj', 'props', 'targets'], { languageName: 'xml' });
  hljs.registerAliases(['sh', 'zsh', 'shell'], { languageName: 'bash' });
  hljs.registerAliases(['ps', 'ps1', 'pwsh'], { languageName: 'powershell' });
  hljs.registerAliases(['md', 'gfm'], { languageName: 'markdown' });
  hljs.registerAliases(['patch'], { languageName: 'diff' });
  hljs.registerAliases(['toml', 'cfg', 'conf'], { languageName: 'ini' });
  hljs.registerAliases(['text', 'txt'], { languageName: 'plaintext' });
}

function escapeHtml(raw: string): string {
  return raw
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;');
}

function slugifyHeading(text: string): string {
  return text
    .toLowerCase()
    .trim()
    .replace(/[^\p{L}\p{N}\s-]/gu, '')
    .replace(/\s+/g, '-')
    .replace(/-+/g, '-');
}

/**
 * Clean, zero-dependency GFM Task List plugin (`- [ ] task` and `- [x] task`).
 */
function gfmTaskListPlugin(md: MarkdownIt): void {
  md.core.ruler.after('inline', 'gfm_task_lists', (state) => {
    const tokens = state.tokens;
    for (let i = 2; i < tokens.length; i++) {
      const inlineToken = tokens[i];
      const paraOpen = tokens[i - 1];
      const listItemOpen = tokens[i - 2];

      if (
        inlineToken.type !== 'inline' ||
        paraOpen.type !== 'paragraph_open' ||
        listItemOpen.type !== 'list_item_open' ||
        !inlineToken.children ||
        inlineToken.children.length === 0
      ) {
        continue;
      }

      const firstChild = inlineToken.children[0];
      if (firstChild.type !== 'text') {
        continue;
      }

      const match = /^\[([ xX])\](\s+|$)/.exec(firstChild.content);
      if (!match) {
        continue;
      }

      const isChecked = match[1].toLowerCase() === 'x';
      firstChild.content = firstChild.content.slice(match[0].length);

      const checkboxToken = new state.Token('html_inline', '', 0);
      checkboxToken.content = `<input type="checkbox" class="task-list-item-checkbox" disabled${
        isChecked ? ' checked="checked"' : ''
      } aria-label="Task item"> `;
      inlineToken.children.unshift(checkboxToken);

      const existingClass = listItemOpen.attrGet('class');
      listItemOpen.attrSet(
        'class',
        existingClass ? `${existingClass} task-list-item` : 'task-list-item'
      );

      // Mark enclosing bullet_list_open or ordered_list_open with `contains-task-list`
      for (let j = i - 3; j >= 0; j--) {
        if (tokens[j].level < listItemOpen.level) {
          if (tokens[j].type === 'bullet_list_open' || tokens[j].type === 'ordered_list_open') {
            const parentClass = tokens[j].attrGet('class');
            if (!parentClass || !parentClass.includes('contains-task-list')) {
              tokens[j].attrSet(
                'class',
                parentClass ? `${parentClass} contains-task-list` : 'contains-task-list'
              );
            }
          }
          break;
        }
      }
    }
  });
}

/**
 * Heading ID plugin so table-of-contents links (`#section-name`) resolve cleanly.
 */
function headingAnchorPlugin(md: MarkdownIt): void {
  md.core.ruler.after('inline', 'heading_anchors', (state) => {
    const slugCounts = new Map<string, number>();
    const tokens = state.tokens;

    for (let i = 0; i < tokens.length - 1; i++) {
      if (tokens[i].type === 'heading_open' && tokens[i + 1].type === 'inline') {
        const inlineToken = tokens[i + 1];
        const baseSlug = slugifyHeading(inlineToken.content);
        if (!baseSlug) {
          continue;
        }
        const seen = slugCounts.get(baseSlug) ?? 0;
        slugCounts.set(baseSlug, seen + 1);
        const uniqueSlug = seen === 0 ? baseSlug : `${baseSlug}-${seen}`;
        tokens[i].attrSet('id', uniqueSlug);
      }
    }
  });
}

/**
 * Renders a syntax-highlighted code block with a header bar, language badge, functional Copy button,
 * `data-render-hash`, and 0-based Scintilla line mapping attributes.
 */
function renderCodeFenceBlock(
  code: string,
  rawInfo: string,
  lineMap?: [number, number] | null
): string {
  const langToken = rawInfo.trim().split(/\s+/)[0] || '';
  const lowerLang = langToken.toLowerCase();

  // 1. Intercept Mermaid diagrams
  if (lowerLang === 'mermaid') {
    return renderMermaidFence(code, lineMap);
  }

  // 2. Intercept fenced LaTeX / Math blocks
  if (lowerLang === 'math' || lowerLang === 'latex' || lowerLang === 'katex') {
    return renderKatexExpression(code, true, lineMap);
  }

  // 3. Standard syntax-highlighted code block
  const validLang = lowerLang && hljs.getLanguage(lowerLang) ? lowerLang : '';
  const displayLang = langToken || 'text';
  const hash = cyrb53(`code:${validLang || displayLang}:${code}`);

  let highlightedHtml: string;
  if (validLang) {
    try {
      highlightedHtml = hljs.highlight(code, { language: validLang, ignoreIllegals: true }).value;
    } catch {
      highlightedHtml = escapeHtml(code);
    }
  } else {
    highlightedHtml = escapeHtml(code);
  }

  const lineStart = lineMap ? lineMap[0] : 0;
  const lineEnd = lineMap ? Math.max(lineStart + 1, lineMap[1]) : 1;
  const t = getUiStrings();

  return (
    `<div class="code-block-wrapper" data-render-hash="${hash}" ` +
    `data-line-start="${lineStart}" data-line-end="${lineEnd}">` +
    `<div class="code-block-header">` +
    `<span class="code-lang-label">${escapeHtml(displayLang)}</span>` +
    `<button type="button" class="code-copy-btn copy-code-btn" title="${escapeHtml(t.copyCodeTitle)}">${escapeHtml(t.copyCode)}</button>` +
    `</div>` +
    `<pre class="hljs"><code class="language-${escapeHtml(validLang || 'plaintext')}">${highlightedHtml}</code></pre>` +
    `</div>`
  );
}

/**
 * Encapsulates the configured GFM Markdown-it pipeline with KaTeX, Mermaid, Highlight.js,
 * relative workspace asset resolution, and 0-based line mapping.
 */
export class MarkdownEngine {
  private readonly md: MarkdownIt;

  constructor() {
    registerHighlightLanguages();

    this.md = new MarkdownIt({
      html: true,
      linkify: true,
      typographer: false
    });

    // Register AST & renderer plugins
    this.md.use(katexPlugin);
    this.md.use(gfmTaskListPlugin);
    this.md.use(headingAnchorPlugin);
    this.md.use(lineMapPlugin);
    this.md.use(workspaceAssetPlugin);

    // Override fence & code_block rules
    this.md.renderer.rules.fence = (tokens: Token[], idx: number) => {
      const token = tokens[idx];
      const info = token.info ? this.md.utils.unescapeAll(token.info.trim()) : '';
      return renderCodeFenceBlock(token.content, info, token.map);
    };

    this.md.renderer.rules.code_block = (tokens: Token[], idx: number) => {
      const token = tokens[idx];
      return renderCodeFenceBlock(token.content, 'text', token.map);
    };

    // Wrap tables in a horizontal scroll container so wide tables preserve their scrollLeft
    const defaultTableOpen =
      this.md.renderer.rules.table_open ||
      function (tokens, idx, options, _env, self) {
        return self.renderToken(tokens, idx, options);
      };

    this.md.renderer.rules.table_open = (tokens, idx, options, env, self) => {
      const token = tokens[idx];
      const lineStart = token.attrGet('data-line-start');
      const lineEnd = token.attrGet('data-line-end');
      const lineAttrs =
        lineStart !== null && lineEnd !== null
          ? ` data-line-start="${lineStart}" data-line-end="${lineEnd}"`
          : '';
      return `<div class="table-scroll-wrapper"${lineAttrs}>${defaultTableOpen(
        tokens,
        idx,
        options,
        env,
        self
      )}`;
    };

    const defaultTableClose =
      this.md.renderer.rules.table_close ||
      function (tokens, idx, options, _env, self) {
        return self.renderToken(tokens, idx, options);
      };

    this.md.renderer.rules.table_close = (tokens, idx, options, env, self) => {
      return `${defaultTableClose(tokens, idx, options, env, self)}</div>`;
    };
  }

  /**
   * Renders a full Markdown document into an HTML string with line maps, memoized KaTeX,
   * synchronous/asynchronous Mermaid containers, and workspace-mapped local image URLs.
   */
  public render(markdownSource: string, env?: MarkdownRenderEnv): string {
    return this.md.render(markdownSource, env || {});
  }
}
