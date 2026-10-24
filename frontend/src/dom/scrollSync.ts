/**
 * Represents a DOM element mapped to a 0-based logical line span in Scintilla,
 * along with its cached vertical geometry relative to the scroll viewport.
 */
export interface MappedBlockEntry {
    readonly element: HTMLElement;
    readonly lineStart: number;
    readonly lineEnd: number;
    offsetTop: number;
    height: number;
}

/**
 * Callback signature invoked when user-initiated scrolling in the WebView2 viewport
 * crosses onto a new 0-based logical document line.
 */
export type PreviewScrolledCallback = (logicalLine: number) => void;

/**
 * Duration in milliseconds during which programmatic scroll updates suppress
 * outgoing `PREVIEW_SCROLLED` notifications to prevent feedback loops.
 */
const PROGRAMMATIC_SCROLL_LOCK_MS = 150;

/**
 * Minimum interval in milliseconds between consecutive outgoing `PREVIEW_SCROLLED`
 * IPC messages during continuous high-frequency wheel/trackpad scrolling.
 * Prevents flooding the main Notepad++ UI thread with synchronous Scintilla redraws.
 */
const OUTGOING_SCROLL_THROTTLE_MS = 32;

/**
 * High-precision mathematical scroll synchronization controller between Scintilla
 * logical document lines and the variable-height WebView2 DOM viewport.
 *
 * Uses O(log N) binary search, top-level spatial coarsening, and piecewise linear
 * interpolation in both directions.
 */
export class ScrollSyncController {
    private readonly viewport: HTMLElement;
    private readonly contentRoot: HTMLElement;
    private readonly onPreviewScrolled: PreviewScrolledCallback;

    private blocks: MappedBlockEntry[] = [];
    private scrollBlocks: MappedBlockEntry[] = [];
    private geometryDirty = true;
    private programmaticLockUntil = 0;
    private rafPending = false;
    private lastReportedLine = -1;
    private lastOutgoingEmitTime = -1000;
    private trailingEmitTimer: number | null = null;
    private pendingOutgoingLine = -1;
    private lastTargetLine = 0;
    private lastTotalLines = 1;
    private activeCursorElement: HTMLElement | null = null;
    private readonly resizeObserver: ResizeObserver;

    public constructor(
        viewport: HTMLElement,
        contentRoot: HTMLElement,
        onPreviewScrolled: PreviewScrolledCallback
    ) {
        this.viewport = viewport;
        this.contentRoot = contentRoot;
        this.onPreviewScrolled = onPreviewScrolled;

        this.viewport.addEventListener('scroll', this.handleViewportScroll, { passive: true });

        this.resizeObserver = new ResizeObserver(() => {
            this.geometryDirty = true;
        });
        this.resizeObserver.observe(this.contentRoot);
    }

    /**
     * Scans the preview DOM for all `[data-line-start]` blocks and rebuilds
     * the sorted index used for O(log N) binary search.
     *
     * Separates the full element list (`this.blocks`, used for fine-grained caret highlighting
     * without pixel measurements) from top-level non-overlapping layout blocks (`this.scrollBlocks`,
     * used for fast vertical geometry measurement and scroll interpolation).
     */
    public invalidateLineMap(): void {
        const nodeList = this.contentRoot.querySelectorAll<HTMLElement>('[data-line-start]');
        const collected: MappedBlockEntry[] = [];
        const topLevelCollected: MappedBlockEntry[] = [];

        for (let i = 0; i < nodeList.length; i++) {
            const el = nodeList[i];
            const rawStart = el.getAttribute('data-line-start');
            const rawEnd = el.getAttribute('data-line-end');
            if (rawStart === null) {
                continue;
            }

            const lineStart = Number.parseInt(rawStart, 10);
            const lineEnd = rawEnd !== null ? Number.parseInt(rawEnd, 10) : lineStart + 1;

            if (Number.isNaN(lineStart) || lineStart < 0) {
                continue;
            }

            const entry: MappedBlockEntry = {
                element: el,
                lineStart,
                lineEnd: Math.max(lineStart + 1, Number.isNaN(lineEnd) ? lineStart + 1 : lineEnd),
                offsetTop: 0,
                height: 0
            };

            collected.push(entry);

            if (el.parentElement === this.contentRoot) {
                topLevelCollected.push(entry);
            }
        }

        // Ensure ascending order by lineStart; for nested blocks starting on the same line
        // (e.g., <blockquote> and its first child <p>), prefer the more specific (narrower) span last
        // or keep stable DOM preorder.
        collected.sort((a, b) => {
            if (a.lineStart !== b.lineStart) {
                return a.lineStart - b.lineStart;
            }
            return (b.lineEnd - b.lineStart) - (a.lineEnd - a.lineStart);
        });

        topLevelCollected.sort((a, b) => a.lineStart - b.lineStart);

        this.blocks = collected;
        this.scrollBlocks = topLevelCollected.length > 0 ? topLevelCollected : collected;
        this.geometryDirty = true;
    }

    /**
     * Marks cached vertical pixel offsets as stale (e.g., after async Mermaid SVG hydration)
     * and optionally re-applies the last known editor scroll position.
     */
    public refreshGeometry(reapplyLastScroll = false): void {
        this.geometryDirty = true;
        if (reapplyLastScroll && this.scrollBlocks.length > 0) {
            this.scrollToLogicalLine(this.lastTargetLine, this.lastTotalLines);
        }
    }

    /**
     * Scrolls the WebView2 viewport to match Scintilla's 0-based `targetLine`
     * using O(log N) binary search and piecewise linear interpolation.
     *
     * @param targetLine 0-based first visible logical line in Scintilla.
     * @param totalLines Total logical line count of the document.
     */
    public scrollToLogicalLine(targetLine: number, totalLines: number): void {
        const clampedLine = Math.max(0, targetLine);
        const safeTotalLines = Math.max(1, totalLines);
        this.lastTargetLine = clampedLine;
        this.lastTotalLines = safeTotalLines;

        const maxScrollTop = Math.max(0, this.viewport.scrollHeight - this.viewport.clientHeight);
        if (maxScrollTop <= 0) {
            return;
        }

        if (clampedLine <= 0) {
            this.applyProgrammaticScrollTop(0);
            return;
        }

        if (clampedLine >= safeTotalLines - 1) {
            this.applyProgrammaticScrollTop(maxScrollTop);
            return;
        }

        this.ensureGeometryMeasured();

        if (this.scrollBlocks.length === 0) {
            const proportionalRatio = clampedLine / Math.max(1, safeTotalLines - 1);
            this.applyProgrammaticScrollTop(proportionalRatio * maxScrollTop);
            return;
        }

        const targetScrollTop = this.interpolateScrollTopForLine(clampedLine, safeTotalLines, maxScrollTop);
        this.applyProgrammaticScrollTop(Math.min(maxScrollTop, Math.max(0, targetScrollTop)));
    }

    /**
     * Highlights the most specific DOM block that spans the current 0-based editor caret line.
     */
    public highlightCaretLine(caretLine: number): void {
        if (this.blocks.length === 0 || caretLine < 0) {
            this.clearActiveCursorElement();
            return;
        }

        // Binary search to locate the last block whose lineStart <= caretLine
        let low = 0;
        let high = this.blocks.length - 1;
        let candidateIndex = -1;

        while (low <= high) {
            const mid = (low + high) >>> 1;
            if (this.blocks[mid].lineStart <= caretLine) {
                candidateIndex = mid;
                low = mid + 1;
            } else {
                high = mid - 1;
            }
        }

        if (candidateIndex === -1) {
            this.clearActiveCursorElement();
            return;
        }

        // Walk backward from candidateIndex over nearby blocks to find the tightest enclosing block
        // where lineStart <= caretLine < lineEnd.
        let bestElement: HTMLElement | null = null;
        let bestSpan = Number.MAX_SAFE_INTEGER;

        for (let i = candidateIndex; i >= 0; i--) {
            const entry = this.blocks[i];
            if (entry.lineStart <= caretLine && caretLine < entry.lineEnd) {
                const span = entry.lineEnd - entry.lineStart;
                if (span <= bestSpan) {
                    bestSpan = span;
                    bestElement = entry.element;
                }
            }
            // Stop scanning far behind once we pass well above top-level containers
            if (caretLine - entry.lineStart > 250 && bestElement !== null) {
                break;
            }
        }

        if (bestElement === null) {
            bestElement = this.blocks[candidateIndex].element;
        }

        if (this.activeCursorElement !== bestElement) {
            if (this.activeCursorElement) {
                this.activeCursorElement.classList.remove('active-cursor-block');
            }
            bestElement.classList.add('active-cursor-block');
            this.activeCursorElement = bestElement;
        }
    }

    /**
     * Releases event listeners and observers.
     */
    public dispose(): void {
        this.viewport.removeEventListener('scroll', this.handleViewportScroll);
        this.resizeObserver.disconnect();
        if (this.trailingEmitTimer !== null) {
            window.clearTimeout(this.trailingEmitTimer);
            this.trailingEmitTimer = null;
        }
        this.clearActiveCursorElement();
    }

    private clearActiveCursorElement(): void {
        if (this.activeCursorElement) {
            this.activeCursorElement.classList.remove('active-cursor-block');
            this.activeCursorElement = null;
        }
    }

    private applyProgrammaticScrollTop(targetTop: number): void {
        if (Math.abs(this.viewport.scrollTop - targetTop) < 0.5) {
            return;
        }
        this.programmaticLockUntil = performance.now() + PROGRAMMATIC_SCROLL_LOCK_MS;
        this.viewport.scrollTop = targetTop;
    }

    /**
     * Measures vertical geometry of top-level layout blocks (`this.scrollBlocks`).
     *
     * Fast path (real browser): reads primitive `offsetTop` and `offsetHeight` properties directly
     * without allocating `DOMRect` objects or computing viewport transformation matrices.
     * Fallback path (test DOM environments where `offsetHeight === 0`): uses `getBoundingClientRect()`.
     */
    private ensureGeometryMeasured(): void {
        if (!this.geometryDirty || this.scrollBlocks.length === 0) {
            return;
        }

        const blocks = this.scrollBlocks;
        const count = blocks.length;

        // Fast path when real browser layout is active (`contentRoot.offsetHeight > 0`)
        if (this.contentRoot.offsetHeight > 0) {
            const rootOffsetTop = this.contentRoot.offsetTop;
            for (let i = 0; i < count; i++) {
                const block = blocks[i];
                const el = block.element;
                block.offsetTop = rootOffsetTop + el.offsetTop;
                block.height = Math.max(1, el.offsetHeight);
            }
        } else {
            const viewportRect = this.viewport.getBoundingClientRect();
            const currentScrollTop = this.viewport.scrollTop;

            for (let i = 0; i < count; i++) {
                const block = blocks[i];
                const rect = block.element.getBoundingClientRect();
                block.offsetTop = rect.top - viewportRect.top + currentScrollTop;
                block.height = Math.max(1, rect.height);
            }
        }

        this.geometryDirty = false;
    }

    /**
     * Computes the exact vertical pixel coordinate for `targetLine` using O(log N) binary search
     * and piecewise linear interpolation across mapped blocks.
     */
    private interpolateScrollTopForLine(
        targetLine: number,
        totalLines: number,
        maxScrollTop: number
    ): number {
        const blocks = this.scrollBlocks;
        const count = blocks.length;

        // Before the first mapped block
        const first = blocks[0];
        if (targetLine < first.lineStart) {
            if (first.lineStart <= 0) {
                return first.offsetTop;
            }
            const fraction = targetLine / first.lineStart;
            return fraction * first.offsetTop;
        }

        // Binary search for the rightmost block with lineStart <= targetLine
        let low = 0;
        let high = count - 1;
        let idx = 0;

        while (low <= high) {
            const mid = (low + high) >>> 1;
            if (blocks[mid].lineStart <= targetLine) {
                idx = mid;
                low = mid + 1;
            } else {
                high = mid - 1;
            }
        }

        const current = blocks[idx];

        // Case 1: targetLine falls directly within [current.lineStart, current.lineEnd)
        if (targetLine <= current.lineEnd) {
            const lineSpan = Math.max(1, current.lineEnd - current.lineStart);
            const fraction = Math.min(1, Math.max(0, (targetLine - current.lineStart) / lineSpan));
            return current.offsetTop + fraction * current.height;
        }

        // Case 2: targetLine falls in the gap between `current` and `blocks[idx + 1]`
        if (idx + 1 < count) {
            const next = blocks[idx + 1];
            const currentBottom = current.offsetTop + current.height;
            const gapLines = Math.max(1, next.lineStart - current.lineEnd);
            const gapPixels = Math.max(0, next.offsetTop - currentBottom);
            const fraction = Math.min(1, Math.max(0, (targetLine - current.lineEnd) / gapLines));
            return currentBottom + fraction * gapPixels;
        }

        // Case 3: targetLine is beyond the last block in the document
        const lastBottom = current.offsetTop + current.height;
        const remainingLines = Math.max(1, totalLines - current.lineEnd);
        const remainingPixels = Math.max(0, maxScrollTop - lastBottom);
        const fraction = Math.min(1, Math.max(0, (targetLine - current.lineEnd) / remainingLines));
        return lastBottom + fraction * remainingPixels;
    }

    /**
     * Inverse mapping: computes the 0-based logical line at the top of the WebView2 viewport
     * using O(log N) binary search over block `offsetTop` coordinates.
     */
    private computeLogicalLineFromScrollTop(scrollTop: number): number {
        if (scrollTop <= 1) {
            return 0;
        }

        this.ensureGeometryMeasured();

        const blocks = this.scrollBlocks;
        const count = blocks.length;
        if (count === 0) {
            const maxScroll = Math.max(1, this.viewport.scrollHeight - this.viewport.clientHeight);
            return Math.round((scrollTop / maxScroll) * Math.max(0, this.lastTotalLines - 1));
        }

        // Binary search for the rightmost block with offsetTop <= scrollTop
        let low = 0;
        let high = count - 1;
        let idx = -1;

        while (low <= high) {
            const mid = (low + high) >>> 1;
            if (blocks[mid].offsetTop <= scrollTop) {
                idx = mid;
                low = mid + 1;
            } else {
                high = mid - 1;
            }
        }

        if (idx === -1) {
            const first = blocks[0];
            if (first.offsetTop <= 0) {
                return first.lineStart;
            }
            const fraction = Math.min(1, Math.max(0, scrollTop / first.offsetTop));
            return Math.round(fraction * first.lineStart);
        }

        const current = blocks[idx];
        const currentBottom = current.offsetTop + current.height;

        if (scrollTop <= currentBottom) {
            const pixelFraction = Math.min(
                1,
                Math.max(0, (scrollTop - current.offsetTop) / Math.max(1, current.height))
            );
            const lineSpan = Math.max(1, current.lineEnd - current.lineStart);
            return Math.floor(current.lineStart + pixelFraction * lineSpan);
        }

        if (idx + 1 < count) {
            const next = blocks[idx + 1];
            const gapPixels = Math.max(1, next.offsetTop - currentBottom);
            const gapLines = Math.max(0, next.lineStart - current.lineEnd);
            const pixelFraction = Math.min(1, Math.max(0, (scrollTop - currentBottom) / gapPixels));
            return Math.floor(current.lineEnd + pixelFraction * gapLines);
        }

        return current.lineEnd;
    }

    private emitPreviewScrolledThrottled(line: number): void {
        const now = performance.now();
        const elapsed = now - this.lastOutgoingEmitTime;

        if (elapsed >= OUTGOING_SCROLL_THROTTLE_MS) {
            if (this.trailingEmitTimer !== null) {
                window.clearTimeout(this.trailingEmitTimer);
                this.trailingEmitTimer = null;
            }
            this.lastOutgoingEmitTime = now;
            this.lastReportedLine = line;
            this.onPreviewScrolled(line);
            return;
        }

        this.pendingOutgoingLine = line;
        if (this.trailingEmitTimer === null) {
            const delay = Math.max(8, OUTGOING_SCROLL_THROTTLE_MS - elapsed);
            this.trailingEmitTimer = window.setTimeout(() => {
                this.trailingEmitTimer = null;
                if (performance.now() < this.programmaticLockUntil) {
                    return;
                }
                const targetLine = this.pendingOutgoingLine;
                if (targetLine >= 0 && targetLine !== this.lastReportedLine) {
                    this.lastOutgoingEmitTime = performance.now();
                    this.lastReportedLine = targetLine;
                    this.onPreviewScrolled(targetLine);
                }
            }, delay);
        }
    }

    private readonly handleViewportScroll = (): void => {
        if (performance.now() < this.programmaticLockUntil) {
            return;
        }

        if (this.rafPending) {
            return;
        }

        this.rafPending = true;
        requestAnimationFrame(() => {
            this.rafPending = false;

            if (performance.now() < this.programmaticLockUntil) {
                return;
            }

            const line = this.computeLogicalLineFromScrollTop(this.viewport.scrollTop);
            if (line >= 0 && line !== this.lastReportedLine) {
                this.emitPreviewScrolledThrottled(line);
            }
        });
    };
}
