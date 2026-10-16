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
        /// Initializes the underlying WebView2 environment and CoreWebView2 control asynchronously.
        /// Configures runtime loader search paths, user data folders, and virtual host mappings.
        /// </summary>
        Task InitializeAsync();

        /// <summary>
        /// Dispatches a serialized <c>RENDER_MD</c> envelope to WebView2.
        /// </summary>
        /// <param name="payload">Payload containing Markdown source, metadata, and reason.</param>
        void SendMarkdownUpdate(RenderMarkdownPayload payload);

        /// <summary>
        /// Dispatches a serialized <c>SYNC_SCROLL</c> envelope to WebView2 to synchronize the preview position.
        /// </summary>
        /// <param name="payload">Payload containing visible line and caret metrics.</param>
        void SendScrollSync(SyncScrollPayload payload);

        /// <summary>
        /// Dispatches a serialized <c>APPLY_THEME</c> envelope to WebView2 containing editor color definitions.
        /// </summary>
        /// <param name="theme">Current theme parameters.</param>
        void SendThemeUpdate(EditorTheme theme);

        /// <summary>
        /// Dynamically registers or updates the virtual host folder mapping for <c>https://npp-workspace.local</c>
        /// pointing to the active document's containing folder.
        /// </summary>
        /// <param name="directoryPath">Absolute folder path on the local filesystem.</param>
        void UpdateWorkspaceMapping(string directoryPath);

        /// <summary>
        /// Opens the WebView2 Chromium Developer Tools window (available in Debug or via command).
        /// </summary>
        void OpenDevTools();
    }
}
