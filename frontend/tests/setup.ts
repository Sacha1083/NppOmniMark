// Minimal ResizeObserver polyfill for jsdom unit tests.
if (typeof globalThis.ResizeObserver === 'undefined') {
  class ResizeObserverStub implements ResizeObserver {
    public observe(): void {}
    public unobserve(): void {}
    public disconnect(): void {}
  }
  globalThis.ResizeObserver = ResizeObserverStub;
}
