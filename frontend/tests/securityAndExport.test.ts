import { beforeEach, describe, expect, it } from 'vitest';
import { MarkdownEngine } from '../src/parser/markdownEngine';
import { buildStandaloneHtmlDocument } from '../src/export/standaloneHtmlExporter';
import { setUiLanguage } from '../src/i18n/strings';
import { ThemeManager } from '../src/theme/themeManager';
import { resetMermaidState } from '../src/parser/mermaidManager';

describe('HTML XSS Sanitization', () => {
  let engine: MarkdownEngine;

  beforeEach(() => {
    setUiLanguage('en');
    engine = new MarkdownEngine();
  });

  it('strips scripts, inline event handlers, iframes, meta refresh, and javascript URLs', () => {
    const maliciousMarkdown = [
      '<script>window.chrome.webview.postMessage({type:"OPEN_EXTERNAL_LINK",url:"calc.exe"})</script>',
      '<img src="x" onerror="alert(1)" alt="broken">',
      '<svg onload="alert(2)"><foreignObject><img src="x" onerror="alert(3)"></foreignObject></svg>',
      '<iframe src="https://evil.example"></iframe>',
      '<meta http-equiv="refresh" content="0;url=file:///C:/Windows/System32/cmd.exe">',
      '<a href="javascript:alert(4)">Click</a>',
      '<input type="text" value="injected">'
    ].join('\n\n');

    const html = engine.render(maliciousMarkdown);
    const container = document.createElement('div');
    container.innerHTML = html;

    expect(container.querySelector('script')).toBeNull();
    expect(container.querySelector('iframe')).toBeNull();
    expect(container.querySelector('meta')).toBeNull();
    expect(container.querySelector('input[type="text"]')).toBeNull();
    expect(html.toLowerCase()).not.toContain('onerror');
    expect(html.toLowerCase()).not.toContain('onload');
    expect(html.toLowerCase()).not.toContain('javascript:');
  });

  it('preserves GFM task checkboxes, KaTeX MathML/styles, and Mermaid SVG foreignObject labels', () => {
    const safeMarkdown = [
      '- [x] Completed task',
      '- [ ] Pending task',
      '',
      '$$\\frac{a}{b} = c$$',
      '',
      '<svg viewBox="0 0 100 40"><foreignObject width="100" height="40"><div>Node Label</div></foreignObject></svg>'
    ].join('\n');

    const html = engine.render(safeMarkdown);
    const container = document.createElement('div');
    container.innerHTML = html;

    const checkboxes = container.querySelectorAll<HTMLInputElement>('input.task-list-item-checkbox');
    expect(checkboxes.length).toBe(2);
    expect(checkboxes[0].disabled).toBe(true);
    expect(checkboxes[0].checked).toBe(true);

    expect(container.querySelector('.katex-block-container')).not.toBeNull();
    expect(container.querySelector('math')).not.toBeNull();
    expect(container.querySelector('svg foreignObject')).not.toBeNull();
  });
});

describe('Standalone HTML Exporter', () => {
  it('uses active UI language, escapes title, strips editor UI, and inlines workspace images', async () => {
    setUiLanguage('es');

    const preview = document.createElement('article');
    preview.innerHTML = [
      '<p class="active-cursor-block">Hello</p>',
      '<div class="code-block-wrapper"><button class="code-copy-btn">Copiar</button><pre><code>x = 1</code></pre></div>',
      '<img src="https://npp-workspace.local/img/logo.png" alt="Logo">'
    ].join('');

    const html = await buildStandaloneHtmlDocument({
      previewElement: preview,
      filePath: 'C:\\docs\\Spec & <Design>.md',
      isDark: true,
      workspaceBaseUrl: 'https://npp-workspace.local/',
      assetFetcher: async (url) => {
        if (url === 'https://npp-workspace.local/img/logo.png') {
          return 'data:image/png;base64,AAAA';
        }
        return null;
      }
    });

    expect(html).toContain('<html lang="es" data-theme="dark"');
    expect(html).toContain('<title>Spec &amp; &lt;Design&gt;.md</title>');
    expect(html).not.toContain('code-copy-btn');
    expect(html).not.toContain('active-cursor-block');
    expect(html).toContain('src="data:image/png;base64,AAAA"');
  });
});

describe('ThemeManager', () => {
  beforeEach(() => {
    resetMermaidState(true);
  });

  it('applies CSS custom properties and notifies only when dark/light polarity changes', () => {
    const polarityEvents: boolean[] = [];
    const manager = new ThemeManager((isDark) => {
      polarityEvents.push(isDark);
    });

    manager.applyTheme({
      isDark: true,
      background: '#1E1E1E',
      foreground: '#D4D4D4',
      panelBackground: '#252526',
      accent: '#3794FF',
      border: '#3C3C3C',
      mutedText: '#858585'
    });
    expect(polarityEvents).toEqual([]);
    expect(document.documentElement.getAttribute('data-theme')).toBe('dark');
    expect(document.documentElement.style.getPropertyValue('--bg-primary')).toBe('#1E1E1E');

    manager.applyTheme({
      isDark: false,
      background: '#FFFFFF',
      foreground: '#1F2328',
      panelBackground: '#F6F8FA',
      accent: '#0969DA',
      border: '#D0D7DE',
      mutedText: '#656D76'
    });
    expect(polarityEvents).toEqual([false]);
    expect(manager.isDark).toBe(false);
    expect(document.documentElement.getAttribute('data-theme')).toBe('light');
  });
});
