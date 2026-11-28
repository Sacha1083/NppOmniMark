import DOMPurify, { type Config } from 'dompurify';

const SANITIZE_CONFIG: Config = {
  USE_PROFILES: {
    html: true,
    svg: true,
    svgFilters: true,
    mathMl: true
  },
  ADD_TAGS: ['input', 'foreignObject'],
  ADD_ATTR: [
    'data-line-start',
    'data-line-end',
    'data-render-hash',
    'data-mermaid-hash',
    'hidden',
    'disabled',
    'checked',
    'type',
    'aria-label',
    'aria-hidden',
    'loading',
    'decoding',
    'xmlns',
    'encoding',
    'mathvariant',
    'stretchy',
    'fence',
    'separator',
    'lspace',
    'rspace',
    'columnalign',
    'rowspacing',
    'columnspacing',
    'target',
    'rel'
  ],
  FORBID_TAGS: [
    'script',
    'iframe',
    'object',
    'embed',
    'meta',
    'base',
    'form',
    'textarea',
    'select',
    'style'
  ],
  ALLOW_DATA_ATTR: true
};

let hooksInstalled = false;

function ensureSanitizerHooks(): void {
  if (hooksInstalled) {
    return;
  }
  hooksInstalled = true;

  // Restrict <input> elements strictly to read-only GFM task list checkboxes.
  DOMPurify.addHook('uponSanitizeElement', (node) => {
    if (node.nodeType !== 1) {
      return;
    }
    const el = node as Element;
    if (el.tagName.toLowerCase() === 'input') {
      const inputType = (el.getAttribute('type') || '').toLowerCase();
      if (inputType !== 'checkbox' || !el.classList.contains('task-list-item-checkbox')) {
        el.parentNode?.removeChild(el);
      } else {
        el.setAttribute('disabled', '');
      }
    }
  });
}

/**
 * Sanitizes rendered Markdown HTML to strip active XSS payloads while preserving
 * GFM, KaTeX (HTML + MathML), and Mermaid SVG output.
 */
export function sanitizePreviewHtml(rawHtml: string): string {
  if (!rawHtml) {
    return '';
  }
  ensureSanitizerHooks();
  return DOMPurify.sanitize(rawHtml, SANITIZE_CONFIG) as string;
}
