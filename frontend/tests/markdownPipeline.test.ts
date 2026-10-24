import { beforeEach, describe, expect, it } from 'vitest';
import { MarkdownEngine } from '../src/parser/markdownEngine';
import { clearKatexCache, getKatexCacheStats } from '../src/parser/katexPlugin';
import { resolveUiLanguage, setUiLanguage } from '../src/i18n/strings';

describe('MarkdownEngine AST Pipeline (Line Maps, KaTeX, Workspace Assets, GFM)', () => {
    let engine: MarkdownEngine;

    beforeEach(() => {
        clearKatexCache();
        setUiLanguage('en');
        engine = new MarkdownEngine();
    });

    describe('lineMapPlugin (0-based Scintilla logical line mapping)', () => {
        it('injects exact 0-based data-line-start and data-line-end onto headings, paragraphs, code blocks, and table rows', () => {
            const markdown = [
                '# Heading Line 0',           // line 0
                '',                           // line 1
                'Paragraph line 2',           // line 2
                'Paragraph line 3',           // line 3
                '',                           // line 4
                '| Col A | Col B |',          // line 5 (header row)
                '| ----- | ----- |',          // line 6 (separator)
                '| Val 1 | Val 2 |',          // line 7 (body row 1)
                '| Val 3 | Val 4 |',          // line 8 (body row 2)
                '',                           // line 9
                '```csharp',                  // line 10
                'var x = 42;',                // line 11
                '```'                         // line 12
            ].join('\n');

            const html = engine.render(markdown);
            const container = document.createElement('div');
            container.innerHTML = html;

            const h1 = container.querySelector('h1');
            expect(h1).not.toBeNull();
            expect(h1?.getAttribute('data-line-start')).toBe('0');
            expect(h1?.getAttribute('data-line-end')).toBe('1');

            const p = container.querySelector('p');
            expect(p).not.toBeNull();
            expect(p?.getAttribute('data-line-start')).toBe('2');
            expect(p?.getAttribute('data-line-end')).toBe('4');

            const rows = container.querySelectorAll('table tr');
            expect(rows.length).toBe(3);
            expect(rows[0].getAttribute('data-line-start')).toBe('5');
            expect(rows[0].getAttribute('data-line-end')).toBe('6');
            expect(rows[1].getAttribute('data-line-start')).toBe('7');
            expect(rows[1].getAttribute('data-line-end')).toBe('8');
            expect(rows[2].getAttribute('data-line-start')).toBe('8');
            expect(rows[2].getAttribute('data-line-end')).toBe('9');

            const codeBlock = container.querySelector('.code-block-wrapper');
            expect(codeBlock).not.toBeNull();
            expect(codeBlock?.getAttribute('data-line-start')).toBe('10');
            expect(codeBlock?.getAttribute('data-line-end')).toBe('13');
            expect(codeBlock?.getAttribute('data-render-hash')).toBeTruthy();
        });
    });

    describe('katexPlugin (LaTeX Math & LRU Memoization)', () => {
        it('renders inline math ($E=mc^2$) and ignores currency amounts ($50 and $100)', () => {
            const markdown = 'Einstein wrote $E=mc^2$, while tickets cost $50 and $100 today.';
            const html = engine.render(markdown);

            const container = document.createElement('div');
            container.innerHTML = html;

            const inlineMath = container.querySelectorAll('.katex-inline');
            expect(inlineMath.length).toBe(1);
            expect(inlineMath[0].getAttribute('data-render-hash')).toBeTruthy();
            expect(container.textContent).toContain('$50 and $100');
        });

        it('renders display math blocks ($$...$$) and memoizes repeated formulas in the LRU cache', () => {
            const markdown = [
                '$$',
                '\\int_{-\\infty}^{\\infty} e^{-x^2} dx = \\sqrt{\\pi}',
                '$$',
                '',
                '$$',
                '\\int_{-\\infty}^{\\infty} e^{-x^2} dx = \\sqrt{\\pi}',
                '$$'
            ].join('\n');

            const html = engine.render(markdown);
            const container = document.createElement('div');
            container.innerHTML = html;

            const mathBlocks = container.querySelectorAll('.katex-block-container');
            expect(mathBlocks.length).toBe(2);

            const hash1 = mathBlocks[0].getAttribute('data-render-hash');
            const hash2 = mathBlocks[1].getAttribute('data-render-hash');
            expect(hash1).toBeTruthy();
            expect(hash1).toBe(hash2);

            const stats = getKatexCacheStats();
            expect(stats.misses).toBe(1);
            expect(stats.hits).toBe(1);
            expect(stats.size).toBe(1);
        });
    });

    describe('workspaceAssetPlugin (Virtual Host Image Resolution)', () => {
        it('rewrites relative Markdown and HTML image paths to https://npp-workspace.local/ while preserving external and data URLs', () => {
            const markdown = [
                '![Architecture](./img/arch.png)',
                '![Subfolder](<assets/flow chart.svg>)',
                '![External](https://example.com/logo.png)',
                '![Inline](data:image/png;base64,iVBORw0KGgo=)',
                '<img src="local/pic.jpg" alt="Raw HTML" />'
            ].join('\n\n');

            const html = engine.render(markdown, {
                workspaceBaseUrl: 'https://npp-workspace.local/'
            });

            const container = document.createElement('div');
            container.innerHTML = html;

            const images = container.querySelectorAll('img');
            expect(images.length).toBe(5);
            expect(images[0].getAttribute('src')).toBe('https://npp-workspace.local/img/arch.png');
            expect(images[1].getAttribute('src')).toBe('https://npp-workspace.local/assets/flow%20chart.svg');
            expect(images[2].getAttribute('src')).toBe('https://example.com/logo.png');
            expect(images[3].getAttribute('src')).toBe('data:image/png;base64,iVBORw0KGgo=');
            expect(images[4].getAttribute('src')).toBe('https://npp-workspace.local/local/pic.jpg');
        });
    });

    describe('i18n (Multilingual UI Localization)', () => {
        it('resolves language codes and localizes code block copy buttons across supported languages', () => {
            expect(resolveUiLanguage('es-ES')).toBe('es');
            expect(resolveUiLanguage('es')).toBe('es');
            expect(resolveUiLanguage('en-US')).toBe('en');
            expect(resolveUiLanguage('fr-FR')).toBe('fr');
            expect(resolveUiLanguage('de-DE')).toBe('de');
            expect(resolveUiLanguage('ca-ES')).toBe('ca');
            expect(resolveUiLanguage('it-IT')).toBe('it');
            expect(resolveUiLanguage('va')).toBe('va');
            expect(resolveUiLanguage('pt-BR')).toBe('pt');
            expect(resolveUiLanguage('zh-CN')).toBe('zh');
            expect(resolveUiLanguage('ru-RU')).toBe('ru');
            expect(resolveUiLanguage('ja-JP')).toBe('ja');
            expect(resolveUiLanguage('ko-KR')).toBe('ko');
            expect(resolveUiLanguage('nl-NL')).toBe('en'); // fallback

            setUiLanguage('es');
            const esHtml = engine.render('```ts\nconst x = 1;\n```');
            const esContainer = document.createElement('div');
            esContainer.innerHTML = esHtml;
            const esCopyBtn = esContainer.querySelector('.code-copy-btn');
            expect(esCopyBtn?.textContent).toBe('Copiar');
            expect(esCopyBtn?.getAttribute('title')).toBe('Copiar código al portapapeles');

            setUiLanguage('en');
            const enHtml = engine.render('```ts\nconst x = 1;\n```');
            const enContainer = document.createElement('div');
            enContainer.innerHTML = enHtml;
            const enCopyBtn = enContainer.querySelector('.code-copy-btn');
            expect(enCopyBtn?.textContent).toBe('Copy');
            expect(enCopyBtn?.getAttribute('title')).toBe('Copy code to clipboard');

            setUiLanguage('fr');
            const frHtml = engine.render('```ts\nconst x = 1;\n```');
            const frContainer = document.createElement('div');
            frContainer.innerHTML = frHtml;
            const frCopyBtn = frContainer.querySelector('.code-copy-btn');
            expect(frCopyBtn?.textContent).toBe('Copier');

            setUiLanguage('de');
            const deHtml = engine.render('```ts\nconst x = 1;\n```');
            const deContainer = document.createElement('div');
            deContainer.innerHTML = deHtml;
            const deCopyBtn = deContainer.querySelector('.code-copy-btn');
            expect(deCopyBtn?.textContent).toBe('Kopieren');
        });
    });
});
