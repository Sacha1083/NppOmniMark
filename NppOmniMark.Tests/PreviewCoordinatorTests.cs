using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using NppOmniMark.Core.Abstractions;
using NppOmniMark.Core.Models;
using NppOmniMark.Core.Pipeline;

namespace NppOmniMark.Tests
{
    /// <summary>
    /// Unit tests verifying <see cref="PreviewCoordinator"/> zero-CPU background guarantees when hidden
    /// and 150 ms anti-rebound bidirectional scroll synchronization protection.
    /// </summary>
    public static class PreviewCoordinatorTests
    {
        private sealed class FakeEditorGateway : IEditorGateway
        {
            public int ReadDocumentTextCallCount;
            public int ScrollToDocumentLineCallCount;
            public long LastScrolledLine = -1;
            public string DocumentText = "# Live Preview\r\nParagraph content.";
            public DocumentMetadata Metadata = new DocumentMetadata(
                new IntPtr(1),
                @"C:\Repo\README.md",
                @"C:\Repo",
                caretLine: 5,
                firstVisibleLine: 0,
                totalLines: 120,
                linesOnScreen: 40);

            public IntPtr GetCurrentScintilla() => new IntPtr(1001);

            public string ReadDocumentText()
            {
                Interlocked.Increment(ref ReadDocumentTextCallCount);
                return DocumentText;
            }

            public DocumentMetadata GetCurrentDocumentMetadata() => Metadata;

            public string GetPluginsConfigDirectory() => Path.GetTempPath();

            public EditorTheme GetCurrentEditorTheme() => new EditorTheme(
                isDarkMode: true,
                editorBackground: new RgbColor(30, 30, 30),
                editorForeground: new RgbColor(220, 220, 220),
                panelBackground: new RgbColor(37, 37, 38),
                accent: new RgbColor(79, 193, 255),
                border: new RgbColor(60, 60, 60),
                mutedText: new RgbColor(133, 133, 133));

            public void ScrollToDocumentLine(long logicalLine)
            {
                Interlocked.Increment(ref ScrollToDocumentLineCallCount);
                LastScrolledLine = logicalLine;
            }
        }

        private sealed class FakePreviewRenderer : IPreviewRenderer
        {
            public bool IsVisible { get; set; }
            public bool IsReady { get; set; } = true;

            public readonly List<RenderMarkdownPayload> SentMarkdownPayloads = new List<RenderMarkdownPayload>();
            public readonly List<SyncScrollPayload> SentScrollPayloads = new List<SyncScrollPayload>();
            public readonly ManualResetEventSlim MarkdownUpdateReceived = new ManualResetEventSlim(false);

            public event EventHandler<PreviewScrolledEventArgs> OnPreviewScrolled;
            public event EventHandler OnWebViewReady;
            public event EventHandler<string> OnExternalLinkRequested;
            public event EventHandler<bool> OnHudVisibilityChanged;

            public void SendMarkdownUpdate(RenderMarkdownPayload payload)
            {
                lock (SentMarkdownPayloads)
                {
                    SentMarkdownPayloads.Add(payload);
                }
                MarkdownUpdateReceived.Set();
            }

            public void SendScrollSync(SyncScrollPayload payload)
            {
                lock (SentScrollPayloads)
                {
                    SentScrollPayloads.Add(payload);
                }
            }

            public Task InitializeAsync() => Task.CompletedTask;
            public void OpenDevTools() { }
            public void SendThemeUpdate(EditorTheme theme) { }
            public void SendScrollSyncEnabled(bool enabled) { }
            public void SendHudVisibility(bool visible) { }
            public void UpdateWorkspaceMapping(string directoryPath) { }
            public Task<bool> ExportToPdfInteractiveAsync(string currentFilePath) => Task.FromResult(true);
            public void RequestHtmlExport(string currentFilePath) { }

            public void SimulatePreviewScrolled(long line, double ratio = 0.5)
            {
                OnPreviewScrolled?.Invoke(this, new PreviewScrolledEventArgs(line));
            }

            public void SimulateWebViewReady()
            {
                OnWebViewReady?.Invoke(this, EventArgs.Empty);
            }

            public void SimulateExternalLink(string url)
            {
                OnExternalLinkRequested?.Invoke(this, url);
            }

            public void SimulateHudVisibilityChanged(bool visible)
            {
                OnHudVisibilityChanged?.Invoke(this, visible);
            }

            public void Dispose() { }
        }

        /// <summary>
        /// Verifies the strict 0% CPU background guarantee: when <c>IPreviewRenderer.IsVisible == false</c>,
        /// <c>PreviewCoordinator</c> never calls <c>IEditorGateway.ReadDocumentText()</c> or sends IPC messages.
        /// </summary>
        public static void ZeroCpuGuaranteeWhenPreviewIsHidden()
        {
            var gateway = new FakeEditorGateway();
            var renderer = new FakePreviewRenderer
            {
                IsVisible = false,
                IsReady = true
            };

            using (var debouncer = new AdaptiveDebouncer(syncContext: null))
            using (var coordinator = new PreviewCoordinator(gateway, renderer, debouncer))
            {
                for (int i = 0; i < 25; i++)
                {
                    coordinator.HandleDocumentModified();
                    coordinator.HandleViewportUpdated();
                }

                coordinator.HandleBufferActivated();
                Thread.Sleep(100);

                TestAssert.AreEqual(0, gateway.ReadDocumentTextCallCount,
                    "ReadDocumentText() must NEVER be called when IsVisible == false");
                TestAssert.AreEqual(0, renderer.SentMarkdownPayloads.Count,
                    "No RENDER_MARKDOWN payloads should be emitted when hidden");
                TestAssert.AreEqual(0, renderer.SentScrollPayloads.Count,
                    "No SYNC_SCROLL payloads should be emitted when hidden");
            }
        }

        /// <summary>
        /// Verifies that when the panel is visible and ready, document modifications read the buffer
        /// and dispatch the rendered Markdown payload after the adaptive debounce window.
        /// </summary>
        public static void DispatchesMarkdownRenderWhenVisibleAndReady()
        {
            var gateway = new FakeEditorGateway();
            var renderer = new FakePreviewRenderer
            {
                IsVisible = true,
                IsReady = true
            };

            using (var debouncer = new AdaptiveDebouncer(syncContext: null))
            using (var coordinator = new PreviewCoordinator(gateway, renderer, debouncer))
            {
                coordinator.HandleDocumentModified();

                bool received = renderer.MarkdownUpdateReceived.Wait(TimeSpan.FromMilliseconds(1500));
                TestAssert.IsTrue(received, "Expected SendMarkdownUpdate to be called after debounce");
                TestAssert.AreEqual(1, gateway.ReadDocumentTextCallCount, "ReadDocumentText called once");
                TestAssert.AreEqual(1, renderer.SentMarkdownPayloads.Count, "One markdown payload sent");
                TestAssert.AreEqual(gateway.DocumentText, renderer.SentMarkdownPayloads[0].Markdown, "Markdown content matches");
            }
        }

        /// <summary>
        /// Verifies that the 150 ms anti-rebound exclusion window prevents infinite ping-pong scroll loops
        /// between Scintilla and WebView2 in both directions.
        /// </summary>
        public static void AntiReboundGuardPreventsBidirectionalScrollLoops()
        {
            var gateway = new FakeEditorGateway();
            var renderer = new FakePreviewRenderer
            {
                IsVisible = true,
                IsReady = true
            };

            using (var debouncer = new AdaptiveDebouncer(syncContext: null))
            using (var coordinator = new PreviewCoordinator(gateway, renderer, debouncer))
            {
                // 1. Preview scrolls to line 85 -> Editor scrolls immediately
                renderer.SimulatePreviewScrolled(85, 0.7);
                TestAssert.AreEqual(1, gateway.ScrollToDocumentLineCallCount, "Preview scroll forwards to editor");
                TestAssert.AreEqual(85L, gateway.LastScrolledLine, "Target logical line forwarded");

                // Immediate SCN_UPDATEUI echo from Scintilla within < 150 ms must be suppressed
                coordinator.HandleViewportUpdated();
                TestAssert.AreEqual(0, renderer.SentScrollPayloads.Count,
                    "Anti-rebound guard must block editor-to-preview echo within 150 ms");

                // 2. Wait for the 150 ms exclusion window to expire
                Thread.Sleep(180);

                // Now a legitimate editor scroll must be forwarded to WebView2
                coordinator.HandleViewportUpdated();
                TestAssert.AreEqual(1, renderer.SentScrollPayloads.Count,
                    "Editor scroll after exclusion window must be forwarded to preview");

                // Immediate PREVIEW_SCROLLED echo from WebView2 within < 150 ms must be suppressed
                renderer.SimulatePreviewScrolled(90, 0.75);
                TestAssert.AreEqual(1, gateway.ScrollToDocumentLineCallCount,
                    "Anti-rebound guard must block preview-to-editor echo within 150 ms");
            }
        }
    }
}
