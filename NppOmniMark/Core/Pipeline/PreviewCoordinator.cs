using System;
using System.Diagnostics;
using NppOmniMark.Core.Abstractions;
using NppOmniMark.Core.Diagnostics;
using NppOmniMark.Core.Models;

namespace NppOmniMark.Core.Pipeline
{
    /// <summary>
    /// Central coordinator orchestrating editor notifications, adaptive debouncing,
    /// bidirectional scroll synchronization with anti-rebound protection, and IPC dispatching to WebView2.
    /// </summary>
    public sealed class PreviewCoordinator : IDisposable
    {
        private const int ScrollExclusionWindowMs = 150;
        private const int MaxDocumentBytesLimit = 10 * 1024 * 1024; // 10 MB sanity limit

        private readonly IEditorGateway _editorGateway;
        private readonly IPreviewRenderer _previewRenderer;
        private readonly AdaptiveDebouncer _debouncer;

        private int _lastPreviewScrollTick;
        private int _lastEditorScrollTick;
        private long _lastSyncedFirstVisibleLine = -1;
        private long _lastSyncedCaretLine = -1;
        private long _lastSyncedTotalLines = -1;
        private string _lastMappedWorkspace = string.Empty;
        private bool _isDisposed;

        /// <summary>
        /// Initializes a new instance of <see cref="PreviewCoordinator"/>.
        /// </summary>
        /// <param name="editorGateway">Scintilla and Notepad++ gateway.</param>
        /// <param name="previewRenderer">WebView2 preview renderer.</param>
        /// <param name="debouncer">Adaptive debouncer.</param>
        public PreviewCoordinator(
            IEditorGateway editorGateway,
            IPreviewRenderer previewRenderer,
            AdaptiveDebouncer debouncer = null)
        {
            _editorGateway = editorGateway ?? throw new ArgumentNullException(nameof(editorGateway));
            _previewRenderer = previewRenderer ?? throw new ArgumentNullException(nameof(previewRenderer));
            _debouncer = debouncer ?? new AdaptiveDebouncer();

            int initialTick = unchecked(Environment.TickCount - (ScrollExclusionWindowMs * 10));
            _lastPreviewScrollTick = initialTick;
            _lastEditorScrollTick = initialTick;

            // Wire up incoming messages from preview
            _previewRenderer.OnPreviewScrolled += HandlePreviewScrolled;
            _previewRenderer.OnWebViewReady += HandleWebViewReady;
            _previewRenderer.OnExternalLinkRequested += HandleExternalLinkRequested;
        }

        /// <summary>
        /// Handles document text modifications (e.g., from <c>SCN_MODIFIED</c>).
        /// If the preview is hidden or not ready, returns immediately (0% CPU impact).
        /// </summary>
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

        /// <summary>
        /// Handles viewport scroll and caret movements (e.g., from <c>SCN_UPDATEUI</c>).
        /// Applies anti-rebound guard to avoid ping-pong loops when scrolling was initiated by the preview.
        /// </summary>
        public void HandleViewportUpdated()
        {
            if (_isDisposed || !_previewRenderer.IsVisible || !_previewRenderer.IsReady)
                return;

            // Anti-rebound guard: check if this update was triggered by our own recent preview-to-editor scroll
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

        /// <summary>
        /// Handles document buffer activation or file save events (<c>NPPN_BUFFERACTIVATED</c>, <c>NPPN_FILESAVED</c>).
        /// Updates workspace directory mapping and triggers a full render.
        /// </summary>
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

        /// <summary>
        /// Handles theme and styling changes (<c>NPPN_DARKMODECHANGED</c>, <c>NPPN_WORDSTYLESUPDATED</c>).
        /// </summary>
        public void HandleThemeChanged()
        {
            if (_isDisposed || !_previewRenderer.IsReady)
                return;

            EditorTheme theme = _editorGateway.GetCurrentEditorTheme();
            _previewRenderer.SendThemeUpdate(theme);
        }

        /// <summary>
        /// Forces an immediate full render and scroll sync of the current document.
        /// </summary>
        /// <param name="reason">Diagnostic reason descriptor.</param>
        public void PerformFullRender(string reason = "manual")
        {
            if (_isDisposed || !_previewRenderer.IsReady)
                return;

            DocumentMetadata metadata = _editorGateway.GetCurrentDocumentMetadata();
            string text = _editorGateway.ReadDocumentText();

            bool isTruncated = false;
            if (text.Length > MaxDocumentBytesLimit)
            {
                text = text.Substring(0, MaxDocumentBytesLimit);
                isTruncated = true;
                PluginLog.Warn("Document exceeded maximum size limit. Truncated for preview.");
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
            if (_isDisposed)
                return;

            // Check if this was an echo from our recent editor-to-preview sync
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
            if (string.IsNullOrEmpty(url))
                return;

            try
            {
                var psi = new ProcessStartInfo(url)
                {
                    UseShellExecute = true
                };
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                PluginLog.Error("Failed to open external link: " + url, ex);
            }
        }

        /// <inheritdoc />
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
