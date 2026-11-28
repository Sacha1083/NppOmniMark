using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using NppOmniMark.Core.Abstractions;
using NppOmniMark.Core.Models;
using NppOmniMark.Core.Pipeline;
using Xunit;

namespace NppOmniMark.Tests
{
    public sealed class PreviewCoordinatorTests
    {
        private sealed class FakeEditorGateway : IEditorGateway
        {
            public int ReadDocumentTextCallCount;
            public int ScrollToDocumentLineCallCount;
            public long LastScrolledLine = -1;
            public bool ForceTruncated;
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

            public string ReadDocumentText() => ReadDocumentText(int.MaxValue, out _);

            public string ReadDocumentText(int maxBytes, out bool isTruncated)
            {
                Interlocked.Increment(ref ReadDocumentTextCallCount);
                isTruncated = ForceTruncated;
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
            public readonly List<string> MappedWorkspaces = new List<string>();
            public readonly ManualResetEventSlim MarkdownUpdateReceived = new ManualResetEventSlim(false);

            public event EventHandler<PreviewScrolledEventArgs> OnPreviewScrolled;
            public event EventHandler OnWebViewReady;
            public event EventHandler<string> OnExternalLinkRequested;
            public event EventHandler<bool> OnHudVisibilityChanged;
            public event EventHandler<double> OnZoomFactorChanged;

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
            public void SetZoomFactor(double zoomFactor) { }
            public void OpenDevTools() { }
            public void SendThemeUpdate(EditorTheme theme) { }
            public void SendHudVisibility(bool visible) { }
            public void SendLanguageUpdate(string languageCode) { }
            public void UpdateLocalizedUi() { }
            public void UpdateWorkspaceMapping(string directoryPath) => MappedWorkspaces.Add(directoryPath);
            public Task<bool> ExportToPdfInteractiveAsync(string currentFilePath) => Task.FromResult(true);
            public void RequestHtmlExport(string currentFilePath) { }

            public void SimulatePreviewScrolled(long line) => OnPreviewScrolled?.Invoke(this, new PreviewScrolledEventArgs(line));
            public void SimulateWebViewReady() => OnWebViewReady?.Invoke(this, EventArgs.Empty);
            public void SimulateExternalLink(string url) => OnExternalLinkRequested?.Invoke(this, url);
            public void SimulateHudVisibilityChanged(bool visible) => OnHudVisibilityChanged?.Invoke(this, visible);
            public void SimulateZoomChanged(double zoom) => OnZoomFactorChanged?.Invoke(this, zoom);

            public void Dispose() { }
        }

        [Fact]
        public void ZeroCpuGuaranteeWhenPreviewIsHidden()
        {
            var gateway = new FakeEditorGateway();
            var renderer = new FakePreviewRenderer { IsVisible = false, IsReady = true };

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

                Assert.Equal(0, gateway.ReadDocumentTextCallCount);
                Assert.Empty(renderer.SentMarkdownPayloads);
                Assert.Empty(renderer.SentScrollPayloads);
            }
        }

        [Fact]
        public void DispatchesMarkdownRenderWhenVisibleAndReady()
        {
            var gateway = new FakeEditorGateway();
            var renderer = new FakePreviewRenderer { IsVisible = true, IsReady = true };

            using (var debouncer = new AdaptiveDebouncer(syncContext: null))
            using (var coordinator = new PreviewCoordinator(gateway, renderer, debouncer))
            {
                coordinator.HandleDocumentModified();

                Assert.True(renderer.MarkdownUpdateReceived.Wait(TimeSpan.FromMilliseconds(1500)));
                Assert.Equal(1, gateway.ReadDocumentTextCallCount);
                Assert.Single(renderer.SentMarkdownPayloads);
                Assert.Equal(gateway.DocumentText, renderer.SentMarkdownPayloads[0].Markdown);
            }
        }

        [Fact]
        public void AntiReboundGuardPreventsBidirectionalScrollLoops()
        {
            var gateway = new FakeEditorGateway();
            var renderer = new FakePreviewRenderer { IsVisible = true, IsReady = true };

            using (var debouncer = new AdaptiveDebouncer(syncContext: null))
            using (var coordinator = new PreviewCoordinator(gateway, renderer, debouncer))
            {
                renderer.SimulatePreviewScrolled(85);
                Assert.Equal(1, gateway.ScrollToDocumentLineCallCount);
                Assert.Equal(85L, gateway.LastScrolledLine);

                coordinator.HandleViewportUpdated();
                Assert.Empty(renderer.SentScrollPayloads);

                Thread.Sleep(180);

                coordinator.HandleViewportUpdated();
                Assert.Single(renderer.SentScrollPayloads);

                renderer.SimulatePreviewScrolled(90);
                Assert.Equal(1, gateway.ScrollToDocumentLineCallCount);
            }
        }

        [Fact]
        public void DisablingScrollSyncBlocksBothDirections()
        {
            var gateway = new FakeEditorGateway();
            var renderer = new FakePreviewRenderer { IsVisible = true, IsReady = true };

            using (var debouncer = new AdaptiveDebouncer(syncContext: null))
            using (var coordinator = new PreviewCoordinator(gateway, renderer, debouncer))
            {
                coordinator.IsScrollSyncEnabled = false;

                coordinator.HandleViewportUpdated();
                renderer.SimulatePreviewScrolled(42);

                Assert.Empty(renderer.SentScrollPayloads);
                Assert.Equal(0, gateway.ScrollToDocumentLineCallCount);
            }
        }

        [Fact]
        public void HandleBufferActivatedMapsWorkspaceAndPropagatesTruncation()
        {
            var gateway = new FakeEditorGateway { ForceTruncated = true };
            var renderer = new FakePreviewRenderer { IsVisible = true, IsReady = true };

            using (var debouncer = new AdaptiveDebouncer(syncContext: null))
            using (var coordinator = new PreviewCoordinator(gateway, renderer, debouncer))
            {
                coordinator.HandleBufferActivated();

                Assert.Single(renderer.MappedWorkspaces);
                Assert.Equal(@"C:\Repo", renderer.MappedWorkspaces[0]);
                Assert.Single(renderer.SentMarkdownPayloads);
                Assert.True(renderer.SentMarkdownPayloads[0].IsTruncated);
            }
        }

        [Fact]
        public void BlocksUnsafeExternalLinksAndLaunchesAllowedUris()
        {
            var gateway = new FakeEditorGateway();
            var renderer = new FakePreviewRenderer { IsVisible = true, IsReady = true };
            var launched = new List<Uri>();

            using (var debouncer = new AdaptiveDebouncer(syncContext: null))
            using (var coordinator = new PreviewCoordinator(gateway, renderer, debouncer, uri => launched.Add(uri)))
            {
                renderer.SimulateExternalLink("file:///C:/Windows/System32/cmd.exe");
                renderer.SimulateExternalLink("javascript:alert(1)");
                renderer.SimulateExternalLink(@"\\evil\share\run.exe");
                renderer.SimulateExternalLink("https://github.com/Sacha1083/NppOmniMark");

                Assert.Single(launched);
                Assert.Equal("https://github.com/Sacha1083/NppOmniMark", launched[0].AbsoluteUri);
            }
        }
    }
}
