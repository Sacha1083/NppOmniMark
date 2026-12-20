import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import {
  configureMermaid,
  getMermaidCacheStats,
  hydratePendingMermaidDiagrams,
  renderMermaidFence,
  resetMermaidState,
  setMermaidLoaderForTests,
  type MermaidLoader,
  type MermaidRuntime
} from '../src/parser/mermaidManager';
import { setUiLanguage } from '../src/i18n/strings';

describe('MermaidManager (lazy loading, LRU cache, and localized errors)', () => {
  let initializeMock: ReturnType<typeof vi.fn<MermaidRuntime['initialize']>>;
  let renderMock: ReturnType<typeof vi.fn<MermaidRuntime['render']>>;
  let loaderMock: ReturnType<typeof vi.fn<MermaidLoader>>;

  beforeEach(() => {
    resetMermaidState(true);
    setUiLanguage('en');

    initializeMock = vi.fn<MermaidRuntime['initialize']>();
    renderMock = vi.fn<MermaidRuntime['render']>(async (_id: string, code: string) => ({
      svg: `<svg data-code="${code.length}"><g/></svg>`,
      diagramType: 'flowchart'
    }));
    loaderMock = vi.fn<MermaidLoader>(async () => ({
      initialize: initializeMock,
      render: renderMock
    }));
    setMermaidLoaderForTests(loaderMock);
  });

  afterEach(() => {
    setMermaidLoaderForTests(null);
    document.body.innerHTML = '';
  });

  it('does not load Mermaid runtime when no pending diagrams exist', async () => {
    const root = document.createElement('article');
    root.innerHTML = '<p>Plain markdown only</p>';
    document.body.appendChild(root);

    await hydratePendingMermaidDiagrams(root);
    expect(loaderMock).not.toHaveBeenCalled();
  });

  it('lazy-loads Mermaid, hydrates pending diagrams, and serves subsequent renders from LRU cache', async () => {
    const diagramCode = 'graph TD\n  A --> B';
    const root = document.createElement('article');
    root.innerHTML = renderMermaidFence(diagramCode, [0, 3]);
    document.body.appendChild(root);

    const onHydrated = vi.fn();
    await hydratePendingMermaidDiagrams(root, onHydrated);

    expect(loaderMock).toHaveBeenCalledTimes(1);
    expect(initializeMock).toHaveBeenCalledTimes(1);
    expect(renderMock).toHaveBeenCalledTimes(1);
    expect(onHydrated).toHaveBeenCalledTimes(1);
    expect(root.querySelector('.mermaid-rendered svg')).not.toBeNull();

    // Second render of the same diagram should be served synchronously from cache.
    const cachedHtml = renderMermaidFence(diagramCode, [0, 3]);
    expect(cachedHtml).toContain('mermaid-rendered');
    expect(cachedHtml).toContain('<svg');
    expect(getMermaidCacheStats().hits).toBe(1);
  });

  it('invalidates cached SVGs when theme polarity switches', async () => {
    const diagramCode = 'sequenceDiagram\n  A->>B: Hi';
    const root = document.createElement('article');
    root.innerHTML = renderMermaidFence(diagramCode, [0, 2]);
    document.body.appendChild(root);

    await hydratePendingMermaidDiagrams(root);
    expect(getMermaidCacheStats().size).toBe(1);

    const changed = configureMermaid(false);
    expect(changed).toBe(true);
    expect(getMermaidCacheStats().size).toBe(0);
  });

  it('displays localized error badges when Mermaid parsing fails', async () => {
    setUiLanguage('es');
    renderMock.mockRejectedValueOnce(new Error('Parse error on line 1'));

    const root = document.createElement('article');
    root.innerHTML = renderMermaidFence('graph INVALID', [0, 2]);
    document.body.appendChild(root);

    await hydratePendingMermaidDiagrams(root);

    const badge = root.querySelector('.mermaid-error-badge');
    expect(badge?.textContent).toBe('Error de sintaxis en Mermaid');
  });
});
