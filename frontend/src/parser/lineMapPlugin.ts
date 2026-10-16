import type MarkdownIt from 'markdown-it';
import type Token from 'markdown-it/lib/token.mjs';

/**
 * Block-level token types that represent structural elements in the rendered DOM
 * and should carry `data-line-start` and `data-line-end` attributes for mathematical
 * scroll synchronization with Scintilla.
 *
 * Line indices in `token.map` are 0-based [startLine, endLine), matching Scintilla's
 * SCI_DOCLINEFROMVISIBLE and SCI_LINEFROMPOSITION 0-based logical line numbering.
 */
const MAPPABLE_BLOCK_TOKENS = new Set<string>([
  'paragraph_open',
  'heading_open',
  'blockquote_open',
  'bullet_list_open',
  'ordered_list_open',
  'list_item_open',
  'table_open',
  'thead_open',
  'tbody_open',
  'tr_open',
  'dl_open',
  'dt_open',
  'dd_open',
  'fence',
  'code_block',
  'hr',
  'math_block',
  'html_block'
]);

/**
 * Markdown-it core ruler plugin that injects 0-based `data-line-start` and `data-line-end`
 * attributes onto block-level tokens. Also synthesizes per-row line maps for GFM table rows
 * (`tr_open`) when markdown-it only attaches `map` to the outer table or section.
 */
export function lineMapPlugin(md: MarkdownIt): void {
  md.core.ruler.push('source_line_map', (state) => {
    const tokens: Token[] = state.tokens;
    let inTable = false;
    let tableStartLine = 0;
    let tableEndLine = 0;
    let currentRowOffset = 0;

    for (let i = 0; i < tokens.length; i++) {
      const token = tokens[i];

      if (token.type === 'table_open') {
        inTable = true;
        if (token.map) {
          tableStartLine = token.map[0];
          tableEndLine = token.map[1];
        }
        currentRowOffset = 0;
      } else if (token.type === 'table_close') {
        inTable = false;
      }

      if (token.map && token.nesting >= 0 && MAPPABLE_BLOCK_TOKENS.has(token.type)) {
        const lineStart = token.map[0];
        const lineEnd = Math.max(lineStart + 1, token.map[1]);
        token.attrSet('data-line-start', String(lineStart));
        token.attrSet('data-line-end', String(lineEnd));
      } else if (inTable && token.type === 'tr_open') {
        // Synthesize accurate row line coordinates for GFM tables if markdown-it omitted tr_open.map
        const estimatedLine = Math.min(
          Math.max(tableStartLine, tableEndLine - 1),
          tableStartLine + currentRowOffset
        );
        token.attrSet('data-line-start', String(estimatedLine));
        token.attrSet('data-line-end', String(estimatedLine + 1));
        // Skip the separator line after the header row (row 0 -> header, row 1 -> separator in source)
        currentRowOffset += currentRowOffset === 0 ? 2 : 1;
      }
    }
  });
}
