import morphdom from 'morphdom';

/**
 * Transfers updated 0-based Scintilla line mapping attributes from `toEl` to `fromEl`
 * without mutating the element's inner DOM subtree.
 */
function syncLineMapAttributes(fromEl: HTMLElement, toEl: HTMLElement): void {
  const newStart = toEl.getAttribute('data-line-start');
  const newEnd = toEl.getAttribute('data-line-end');

  if (newStart !== null) {
    fromEl.setAttribute('data-line-start', newStart);
  } else {
    fromEl.removeAttribute('data-line-start');
  }

  if (newEnd !== null) {
    fromEl.setAttribute('data-line-end', newEnd);
  } else {
    fromEl.removeAttribute('data-line-end');
  }
}

/**
 * Reconciles the `#preview-content` container against newly rendered HTML using `morphdom`.
 *
 * Key optimizations:
 * 1. O(1) Subtree Short-Circuit (`data-render-hash`): When a KaTeX block, Mermaid SVG, or
 *    syntax-highlighted code block has the same hash, only `data-line-start` and `data-line-end`
 *    are updated and `false` is returned so `morphdom` skips the entire subtree.
 * 2. Zero Layout-Shift Mermaid Editing: When a previously rendered Mermaid container transitions
 *    to `.mermaid-pending` (while the user edits the diagram), the previous `<svg>` and element
 *    `minHeight` are preserved in-place until async hydration completes.
 * 3. Stateful UI Preservation: Preserves `scrollLeft` on wide tables/code blocks and `open` state
 *    on `<details>` disclosures.
 *
 * @param container The live `#preview-content` DOM element.
 * @param nextHtml Complete HTML string produced by `MarkdownEngine.render()`.
 */
/**
 * Assigns occurrence-disambiguated morphdom keys (`data-morph-key`) to elements carrying
 * `data-render-hash` so that inserting or deleting lines/paragraphs above a memoized block
 * preserves the exact DOM element instance instead of recreating it.
 */
function assignRenderHashKeys(root: HTMLElement): void {
  const counts = new Map<string, number>();
  const hashedNodes = root.querySelectorAll<HTMLElement>('[data-render-hash]');

  for (let i = 0; i < hashedNodes.length; i++) {
    const el = hashedNodes[i];
    const hash = el.getAttribute('data-render-hash');
    if (!hash) {
      continue;
    }
    const idx = counts.get(hash) ?? 0;
    counts.set(hash, idx + 1);
    el.setAttribute('data-morph-key', `${el.tagName}:${hash}:${idx}`);
  }
}

export function reconcilePreviewDom(container: HTMLElement, nextHtml: string): void {
  const templateWrapper = document.createElement('div');
  templateWrapper.id = container.id;
  templateWrapper.className = container.className;
  templateWrapper.innerHTML = nextHtml;

  assignRenderHashKeys(container);
  assignRenderHashKeys(templateWrapper);

  morphdom(container, templateWrapper, {
    childrenOnly: true,
    getNodeKey(node: Node): string | undefined {
      if (node.nodeType === 1) {
        const el = node as HTMLElement;
        const morphKey = el.getAttribute('data-morph-key');
        if (morphKey) {
          return morphKey;
        }
        if (el.id) {
          return el.id;
        }
      }
      return undefined;
    },
    onBeforeElUpdated(fromEl: HTMLElement, toEl: HTMLElement): boolean {
      // 1. Fast O(1) hash check for memoized blocks (KaTeX, Mermaid, Highlight.js code blocks)
      const fromHash = fromEl.getAttribute('data-render-hash');
      const toHash = toEl.getAttribute('data-render-hash');

      if (fromHash && toHash && fromHash === toHash) {
        syncLineMapAttributes(fromEl, toEl);
        return false;
      }

      // 2. Prevent vertical layout shift while editing an already-rendered Mermaid diagram
      if (
        fromEl.classList.contains('mermaid-container') &&
        toEl.classList.contains('mermaid-pending')
      ) {
        const existingSvgHost = fromEl.querySelector<HTMLElement>('.mermaid-svg-host');
        const newSourceEl = toEl.querySelector<HTMLElement>('.mermaid-source');

        if (existingSvgHost && newSourceEl) {
          const currentHeight = fromEl.offsetHeight;
          if (currentHeight > 0) {
            fromEl.style.minHeight = `${currentHeight}px`;
          }

          syncLineMapAttributes(fromEl, toEl);

          const nextMermaidHash = toEl.getAttribute('data-mermaid-hash') || '';
          fromEl.setAttribute('data-mermaid-hash', nextMermaidHash);
          fromEl.removeAttribute('data-render-hash');
          fromEl.classList.add('mermaid-pending');

          let fromSourceEl = fromEl.querySelector<HTMLElement>('.mermaid-source');
          if (!fromSourceEl) {
            fromSourceEl = document.createElement('pre');
            fromSourceEl.className = 'mermaid-source';
            fromSourceEl.hidden = true;
            fromEl.appendChild(fromSourceEl);
          }
          fromSourceEl.textContent = newSourceEl.textContent;
          return false;
        }
      }

      // 3. Preserve <details open> state toggled interactively by the user
      if (fromEl.tagName === 'DETAILS' && toEl.tagName === 'DETAILS') {
        if (fromEl.hasAttribute('open')) {
          toEl.setAttribute('open', '');
        } else {
          toEl.removeAttribute('open');
        }
      }

      // 4. Preserve horizontal scroll offset on wide tables and code blocks
      const prevScrollLeft = fromEl.scrollLeft;
      if (prevScrollLeft > 0) {
        requestAnimationFrame(() => {
          fromEl.scrollLeft = prevScrollLeft;
        });
      }

      return true;
    }
  });
}
