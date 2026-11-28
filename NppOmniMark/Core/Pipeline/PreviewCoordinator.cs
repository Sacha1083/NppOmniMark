using System;
using System.Diagnostics;
using NppOmniMark.Core.Abstractions;
using NppOmniMark.Core.Diagnostics;
using NppOmniMark.Core.Models;
using NppOmniMark.Core.Security;

namespace NppOmniMark.Core.Pipeline
{
    /// <summary>
    /// Orchestrates editor notifications, adaptive debouncing, bidirectional scroll sync,
    /// external link safety checks, and IPC dispatching to WebView2.
    /// </summary>
    public sealed class PreviewCoordinator : IDisposable
    {
        private const int ScrollExclusionWindowMs = 150;

        /// <summary>Maximum UTF-8 byte length rendered live (5 MB, matching the UI truncation notice).</summary>
        public const int MaxDocumentBytesLimit = 5 * 1024 * 1024;

        private readonly IEditorGateway _editorGateway;
        private readonly IPreviewRenderer _previewRenderer;
        private readonly AdaptiveDebouncer _debouncer;
        private readonly Action<Uri> _externalLinkLauncher;

        private int _lastPreviewScrollTick;
        private int _lastEditorScrollTick;
        private long _lastSyncedFirstVisibleLine = -1;
        private long _lastSyncedCaretLine = -1;
        private long _lastSyncedTotalLines = -1;
        private string _lastMappedWorkspace = string.Empty;
        private bool _isDisposed;

        /// <summary>Controls whether bidirectional scroll synchronization is active.</summary>
        public bool IsScrollSyncEnabled { get; set; } = true;

        public PreviewCoordinator(
            IEditorGateway editorGateway,
            IPreviewRenderer previewRenderer,
            AdaptiveDebouncer debouncer = null,
            Action<Uri> externalLinkLauncher = null)
        {
            _editorGateway = editorGateway ?? throw new ArgumentNullException(nameof(editorGateway));
            _previewRenderer = previewRenderer ?? throw new ArgumentNullException(nameof(previewRenderer));
            _debouncer = debouncer ?? new AdaptiveDebouncer();
            _externalLinkLauncher = externalLinkLauncher ?? LaunchExternalUri;

            int initialTick = unchecked(Environment.TickCount - (ScrollExclusionWindowMs * 10));
            _lastPreviewScrollTick = initialTick;
            _lastEditorScrollTick = initialTick;

            _previewRenderer.OnPreviewScrolled += HandlePreviewScrolled;
            _previewRenderer.OnWebViewReady += HandleWebViewReady;
            _previewRenderer.OnExternalLinkRequested += HandleExternalLinkRequested;
        }

        public void HandleDocumentModified()
        {
            if (_isDisposed || !_previewRenderer.IsVisible || !_previewRenderer.IsReady)
                return;

            DocumentMetadata metadata = _editorGateway.GetCurrentDocumentMetadata();
            _debouncer.Debounce(metadata.TotalLines, () =>
            {
                if (_isDisposed || !_previewRenderer.IsVisible || !_previewRenderer.IsReady)
                    return;

                PerformFullRender(reason: "edit");
            });
        }

        public void HandleViewportUpdated()
        {
            if (_isDisposed || !IsScrollSyncEnabled || !_previewRenderer.IsVisible || !_previewRenderer.IsReady)
                return;

            // Suppress echoes triggered by a recent preview-to-editor scroll.
            int now = Environment.TickCount;
            int elapsed = unchecked(now - _lastPreviewScrollTick);
            if (elapsed >= 0 && elapsed < ScrollExclusionWindowMs)
                return;

            DocumentMetadata metadata = _editorGateway.GetCurrentDocumentMetadata();
            if (metadata.FirstVisibleLine == _lastSyncedFirstVisibleLine &&
                metadata.CaretLine == _lastSyncedCaretLine &&
                metadata.TotalLines == _lastSyncedTotalLines)
            {
                return;
            }

            _lastEditorScrollTick = now;
            _lastSyncedFirstVisibleLine = metadata.FirstVisibleLine;
            _lastSyncedCaretLine = metadata.CaretLine;
            _lastSyncedTotalLines = metadata.TotalLines;

            var payload = new SyncScrollPayload(
                metadata.FirstVisibleLine,
                metadata.CaretLine,
                metadata.TotalLines,
                metadata.LinesOnScreen);

            _previewRenderer.SendScrollSync(payload);
        }

        public void HandleBufferActivated()
        {
            if (_isDisposed)
                return;

            _debouncer.Cancel();

            if (!_previewRenderer.IsVisible || !_previewRenderer.IsReady)
                return;

            SyncWorkspaceMapping();
            PerformFullRender(reason: "buffer_switch");
            HandleViewportUpdated();
        }

        public void HandleThemeChanged()
        {
            if (_isDisposed || !_previewRenderer.IsReady)
                return;

            EditorTheme theme = _editorGateway.GetCurrentEditorTheme();
            _previewRenderer.SendThemeUpdate(theme);
        }

        public void PerformFullRender(string reason = "manual")
        {
            if (_isDisposed || !_previewRenderer.IsReady)
                return;

            DocumentMetadata metadata = _editorGateway.GetCurrentDocumentMetadata();
            string text = _editorGateway.ReadDocumentText(MaxDocumentBytesLimit, out bool isTruncated);
            if (isTruncated)
            {
                PluginLog.Warn("Document exceeded 5 MB limit. Truncated for live preview.");
            }

            string workspaceUrl = metadata.HasBaseDirectory ? PreviewHosts.WorkspaceBaseUrl : string.Empty;
            var payload = new RenderMarkdownPayload(text, isTruncated, metadata, workspaceUrl, reason);

            _lastSyncedFirstVisibleLine = -1;
            _lastSyncedCaretLine = -1;
            _lastSyncedTotalLines = -1;

            _previewRenderer.SendMarkdownUpdate(payload);
        }

        private void SyncWorkspaceMapping()
        {
            DocumentMetadata metadata = _editorGateway.GetCurrentDocumentMetadata();
            string baseDir = metadata.BaseDirectory;

            if (!string.Equals(_lastMappedWorkspace, baseDir, StringComparison.OrdinalIgnoreCase))
            {
                _lastMappedWorkspace = baseDir;
                _previewRenderer.UpdateWorkspaceMapping(baseDir);
            }
        }

        private void HandlePreviewScrolled(object sender, PreviewScrolledEventArgs e)
        {
            if (_isDisposed || !IsScrollSyncEnabled)
                return;

            // Suppress echoes triggered by a recent editor-to-preview scroll.
            int now = Environment.TickCount;
            int elapsed = unchecked(now - _lastEditorScrollTick);
            if (elapsed >= 0 && elapsed < ScrollExclusionWindowMs)
                return;

            _lastPreviewScrollTick = now;
            _editorGateway.ScrollToDocumentLine(e.TargetLogicalLine);
        }

        private void HandleWebViewReady(object sender, EventArgs e)
        {
            if (_isDisposed)
                return;

            PluginLog.Info("WebView2 client declared ready. Performing initial bootstrap sync.");
            SyncWorkspaceMapping();
            HandleThemeChanged();
            PerformFullRender(reason: "webview_ready");
            HandleViewportUpdated();
        }

        private void HandleExternalLinkRequested(object sender, string url)
        {
            if (!ExternalLinkValidator.TryValidate(url, out Uri safeUri))
            {
                PluginLog.Warn("Blocked unsafe external link request: " + (url ?? "<null>"));
                return;
            }

            try
            {
                _externalLinkLauncher(safeUri);
            }
            catch (Exception ex)
            {
                PluginLog.Error("Failed to open external link: " + safeUri.AbsoluteUri, ex);
            }
        }

        private static void LaunchExternalUri(Uri uri)
        {
            var psi = new ProcessStartInfo(uri.AbsoluteUri)
            {
                UseShellExecute = true
            };
            Process.Start(psi);
        }

        public void Dispose()
        {
            if (_isDisposed)
                return;

            _isDisposed = true;
            _debouncer.Cancel();
            _debouncer.Dispose();

            _previewRenderer.OnPreviewScrolled -= HandlePreviewScrolled;
            _previewRenderer.OnWebViewReady -= HandleWebViewReady;
            _previewRenderer.OnExternalLinkRequested -= HandleExternalLinkRequested;
        }
    }
}
