import { describe, expect, it } from 'vitest';
import { MarkdownEngine } from '../src/parser/markdownEngine';
import { reconcilePreviewDom } from '../src/dom/reconciler';
import { ScrollSyncController } from '../src/dom/scrollSync';

describe('Incremental DOM Reconciler (morphdom + data-render-hash)', () => {
    it('preserves exact DOM node references for unchanged hashed subtrees while updating shifted line numbers', () => {
        const engine = new MarkdownEngine();
        const container = document.createElement('article');

        const initialDoc = [
            '# Title',
            '',
            '```typescript',
            'const answer: number = 42;',
            '```',
            '',
            '$$',
            '\\nabla \\cdot \\mathbf{E} = \\frac{\\rho}{\\varepsilon_0}',
            '$$'
        ].join('\n');

        reconcilePreviewDom(container, engine.render(initialDoc));

        const codeBlockBefore = container.querySelector('.code-block-wrapper') as HTMLElement;
        const codeInnerBefore = codeBlockBefore.querySelector('pre code') as HTMLElement;
        const mathBlockBefore = container.querySelector('.katex-block-container') as HTMLElement;
        const mathInnerBefore = mathBlockBefore.querySelector('.katex') as HTMLElement;

        expect(codeBlockBefore).not.toBeNull();
        expect(mathBlockBefore).not.toBeNull();
        expect(codeBlockBefore.getAttribute('data-line-start')).toBe('2');
        expect(mathBlockBefore.getAttribute('data-line-start')).toBe('6');

        // Insert 3 new lines at the top of the document without changing the code block or equation
        const updatedDoc = [
            '# Title Updated',
            '',
            'New introductory paragraph inserted above.',
            '',
            '```typescript',
            'const answer: number = 42;',
            '```',
            '',
            '$$',
            '\\nabla \\cdot \\mathbf{E} = \\frac{\\rho}{\\varepsilon_0}',
            '$$'
        ].join('\n');

        reconcilePreviewDom(container, engine.render(updatedDoc));

        const codeBlockAfter = container.querySelector('.code-block-wrapper') as HTMLElement;
        const codeInnerAfter = codeBlockAfter.querySelector('pre code') as HTMLElement;
        const mathBlockAfter = container.querySelector('.katex-block-container') as HTMLElement;
        const mathInnerAfter = mathBlockAfter.querySelector('.katex') as HTMLElement;

        // Exact same DOM references must be preserved (zero subtree recreation!)
        expect(codeBlockAfter).toBe(codeBlockBefore);
        expect(codeInnerAfter).toBe(codeInnerBefore);
        expect(mathBlockAfter).toBe(mathBlockBefore);
        expect(mathInnerAfter).toBe(mathInnerBefore);

        // Line attributes on the preserved outer nodes must reflect the 2-line downward shift
        expect(codeBlockAfter.getAttribute('data-line-start')).toBe('4');
        expect(codeBlockAfter.getAttribute('data-line-end')).toBe('7');
        expect(mathBlockAfter.getAttribute('data-line-start')).toBe('8');
        expect(mathBlockAfter.getAttribute('data-line-end')).toBe('11');
    });
});

describe('ScrollSyncController (Binary Search & Piecewise Linear Interpolation)', () => {
    function createMockedViewportEnvironment() {
        const viewport = document.createElement('main');
        const contentRoot = document.createElement('article');
        viewport.appendChild(contentRoot);

        // Configure viewport scroll dimensions: 2000px total height, 500px clientHeight => maxScrollTop = 1500px
        Object.defineProperty(viewport, 'scrollHeight', { value: 2000, configurable: true });
        Object.defineProperty(viewport, 'clientHeight', { value: 500, configurable: true });
        viewport.scrollTop = 0;

        viewport.getBoundingClientRect = () => ({
            top: 0,
            left: 0,
            bottom: 500,
            right: 800,
            width: 800,
            height: 500,
            x: 0,
            y: 0,
            toJSON: () => ({})
        });

        // Create 3 mapped blocks with known logical lines and vertical pixel geometries:
        // Block 0: lines [0, 10)  -> top: 0px,   height: 200px (20px per line)
        // Block 1: lines [10, 30) -> top: 200px, height: 600px (30px per line)
        // Block 2: lines [40, 50) -> top: 900px, height: 400px (40px per line)
        const specs = [
            { lineStart: 0, lineEnd: 10, top: 0, height: 200 },
            { lineStart: 10, lineEnd: 30, top: 200, height: 600 },
            { lineStart: 40, lineEnd: 50, top: 900, height: 400 }
        ];

        for (const spec of specs) {
            const block = document.createElement('div');
            block.setAttribute('data-line-start', String(spec.lineStart));
            block.setAttribute('data-line-end', String(spec.lineEnd));
            block.getBoundingClientRect = () => ({
                top: spec.top - viewport.scrollTop,
                left: 0,
                bottom: spec.top + spec.height - viewport.scrollTop,
                right: 800,
                width: 800,
                height: spec.height,
                x: 0,
                y: spec.top - viewport.scrollTop,
                toJSON: () => ({})
            });
            contentRoot.appendChild(block);
        }

        return { viewport, contentRoot };
    }

    it('interpolates logical lines to pixel scrollTop accurately (intra-block, inter-block gap, and bounds)', () => {
        const { viewport, contentRoot } = createMockedViewportEnvironment();
        const reportedLines: number[] = [];

        const controller = new ScrollSyncController(viewport, contentRoot, (line) => {
            reportedLines.push(line);
        });
        controller.invalidateLineMap();

        // Line 0 -> 0px
        controller.scrollToLogicalLine(0, 60);
        expect(viewport.scrollTop).toBe(0);

        // Line 5 (halfway through Block 0: [0, 10) -> 0 + 0.5 * 200 = 100px)
        controller.scrollToLogicalLine(5, 60);
        expect(viewport.scrollTop).toBeCloseTo(100, 1);

        // Line 20 (halfway through Block 1: [10, 30) -> 200 + 0.5 * 600 = 500px)
        controller.scrollToLogicalLine(20, 60);
        expect(viewport.scrollTop).toBeCloseTo(500, 1);

        // Line 35 (halfway in the gap [30, 40) between Block 1 bottom=800px and Block 2 top=900px -> 850px)
        controller.scrollToLogicalLine(35, 60);
        expect(viewport.scrollTop).toBeCloseTo(850, 1);

        // Last line of document (59 of 60) -> maxScrollTop (1500px)
        controller.scrollToLogicalLine(59, 60);
        expect(viewport.scrollTop).toBe(1500);

        controller.dispose();
    });

    it('highlights the tightest block matching the active caret line', () => {
        const { viewport, contentRoot } = createMockedViewportEnvironment();
        const controller = new ScrollSyncController(viewport, contentRoot, () => {});
        controller.invalidateLineMap();

        const blocks = contentRoot.querySelectorAll<HTMLElement>('[data-line-start]');

        controller.highlightCaretLine(15);
        expect(blocks[1].classList.contains('active-cursor-block')).toBe(true);
        expect(blocks[0].classList.contains('active-cursor-block')).toBe(false);

        controller.highlightCaretLine(42);
        expect(blocks[1].classList.contains('active-cursor-block')).toBe(false);
        expect(blocks[2].classList.contains('active-cursor-block')).toBe(true);

        controller.dispose();
    });

    it('computes inverse pixel-to-line mapping on user scroll when not locked by programmatic scroll', async () => {
        const { viewport, contentRoot } = createMockedViewportEnvironment();
        const reportedLines: number[] = [];

        const controller = new ScrollSyncController(viewport, contentRoot, (line) => {
            reportedLines.push(line);
        });
        controller.invalidateLineMap();

        // Simulate user scrolling directly to 500px (which is halfway through Block 1 [10, 30) => line 20)
        viewport.scrollTop = 500;
        viewport.dispatchEvent(new Event('scroll'));

        await new Promise((resolve) => requestAnimationFrame(resolve));
        expect(reportedLines).toEqual([20]);

        controller.dispose();
    });
});
