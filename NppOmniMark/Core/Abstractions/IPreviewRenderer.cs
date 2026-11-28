using System;
using System.Threading.Tasks;
using NppOmniMark.Core.Models;

namespace NppOmniMark.Core.Abstractions
{
    /// <summary>
    /// Event arguments containing preview scroll details emitted by the WebView2 client.
    /// </summary>
    public sealed class PreviewScrolledEventArgs : EventArgs
    {
        /// <summary>
        /// Initializes a new instance of <see cref="PreviewScrolledEventArgs"/>.
        /// </summary>
        /// <param name="targetLogicalLine">Zero-based target logical document line.</param>
        public PreviewScrolledEventArgs(long targetLogicalLine)
        {
            TargetLogicalLine = targetLogicalLine;
        }

        /// <summary>
        /// Zero-based logical document line that the preview wants the editor to scroll to.
        /// </summary>
        public long TargetLogicalLine { get; }
    }

    /// <summary>
    /// Abstraction representing the WebView2 preview surface and IPC transmission channel.
    /// Decouples business logic and orchestration from concrete WinForms/WebView2 components.
    /// </summary>
    public interface IPreviewRenderer : IDisposable
    {
        /// <summary>
        /// Gets a value indicating whether the preview docking window is currently visible to the user.
        /// If hidden or minimized, background update operations can be throttled or suspended.
        /// </summary>
        bool IsVisible { get; }

        /// <summary>
        /// Gets a value indicating whether CoreWebView2 has completed initialization and the diagnostic/rendering
        /// DOM has declared itself ready to accept IPC payloads.
        /// </summary>
        bool IsReady { get; }

        /// <summary>
        /// Occurs when the user scrolls the preview document and the preview requests an editor scroll synchronization.
        /// </summary>
        event EventHandler<PreviewScrolledEventArgs> OnPreviewScrolled;

        /// <summary>
        /// Occurs when the WebView2 DOM has finished loading and sent its initial <c>WEBVIEW_READY</c> handshake.
        /// </summary>
        event EventHandler OnWebViewReady;

        /// <summary>
        /// Occurs when the user clicks a link targeting an external resource outside the virtual hosts.
        /// </summary>
        event EventHandler<string> OnExternalLinkRequested;

        /// <summary>
        /// Occurs when the user toggles the diagnostic HUD bar visibility inside the preview panel.
        /// </summary>
        event EventHandler<bool> OnHudVisibilityChanged;

        /// <summary>
        /// Occurs when the user changes the WebView2 zoom level.
        /// </summary>
        event EventHandler<double> OnZoomFactorChanged;

        /// <summary>
        /// Initializes the underlying WebView2 environment and CoreWebView2 control asynchronously.
        /// </summary>
        Task InitializeAsync();

        /// <summary>
        /// Applies a saved zoom factor to the WebView2 surface.
        /// </summary>
        void SetZoomFactor(double zoomFactor);

        /// <summary>
        /// Dispatches a serialized <c>RENDER_MD</c> envelope to WebView2.
        /// </summary>
        void SendMarkdownUpdate(RenderMarkdownPayload payload);

        /// <summary>
        /// Dispatches a serialized <c>SYNC_SCROLL</c> envelope to WebView2.
        /// </summary>
        void SendScrollSync(SyncScrollPayload payload);

        /// <summary>
        /// Dispatches a serialized <c>APPLY_THEME</c> envelope to WebView2.
        /// </summary>
        void SendThemeUpdate(EditorTheme theme);

        /// <summary>
        /// Dispatches a serialized <c>SET_HUD_VISIBLE</c> envelope to WebView2.
        /// </summary>
        void SendHudVisibility(bool visible);

        /// <summary>
        /// Dispatches a serialized <c>SET_LANGUAGE</c> envelope to WebView2.
        /// </summary>
        void SendLanguageUpdate(string languageCode);

        /// <summary>
        /// Refreshes native WinForms labels and captions for the active UI language.
        /// </summary>
        void UpdateLocalizedUi();

        /// <summary>
        /// Dynamically registers or updates the virtual host folder mapping for <c>https://npp-workspace.local</c>
        /// pointing to the active document's containing folder.
        /// </summary>
        /// <param name="directoryPath">Absolute folder path on the local filesystem.</param>
        void UpdateWorkspaceMapping(string directoryPath);

        /// <summary>
        /// Prompts the user with a <c>SaveFileDialog</c> and exports the rendered preview to a PDF document
        /// using <c>CoreWebView2.PrintToPdfAsync</c>.
        /// </summary>
        /// <param name="suggestedSourcePath">Full path of the active Markdown buffer used to suggest the default filename.</param>
        /// <returns><c>true</c> if the PDF was exported successfully; otherwise <c>false</c>.</returns>
        Task<bool> ExportToPdfInteractiveAsync(string suggestedSourcePath);

        /// <summary>
        /// Requests a self-contained HTML snapshot (including rendered KaTeX, inline Mermaid SVGs, and embedded CSS)
        /// from the WebView2 frontend and prompts the user with a <c>SaveFileDialog</c> to save it to disk.
        /// </summary>
        /// <param name="suggestedSourcePath">Full path of the active Markdown buffer used to suggest the default filename.</param>
        void RequestHtmlExport(string suggestedSourcePath);

        /// <summary>
        /// Opens the WebView2 Chromium Developer Tools window (available in Debug or via command).
        /// </summary>
        void OpenDevTools();
    }
}
