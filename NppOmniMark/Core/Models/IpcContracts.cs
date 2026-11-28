using System;

namespace NppOmniMark.Core.Models
{
    /// <summary>
    /// IPC message type discriminators exchanged between the C# host and WebView2.
    /// </summary>
    public static class IpcMessageTypes
    {
        public const string RenderMarkdown = "RENDER_MD";
        public const string SyncScroll = "SYNC_SCROLL";
        public const string ApplyTheme = "APPLY_THEME";
        public const string RequestHtmlExport = "REQUEST_HTML_EXPORT";
        public const string SetHudVisible = "SET_HUD_VISIBLE";
        public const string SetLanguage = "SET_LANGUAGE";

        public const string PreviewScrolled = "PREVIEW_SCROLLED";
        public const string OpenExternalLink = "OPEN_EXTERNAL_LINK";
        public const string WebViewReady = "WEBVIEW_READY";
        public const string HtmlExportReady = "HTML_EXPORT_READY";
        public const string ExportPdfRequested = "EXPORT_PDF_REQUESTED";
        public const string ExportHtmlRequested = "EXPORT_HTML_REQUESTED";
        public const string HudVisibilityChanged = "HUD_VISIBILITY_CHANGED";
    }

    /// <summary>
    /// Recognized incoming IPC message kinds from the WebView2 frontend.
    /// </summary>
    public enum IncomingMessageKind
    {
        Unknown = 0,
        WebViewReady = 1,
        PreviewScrolled = 2,
        OpenExternalLink = 3,
        HtmlExportReady = 4,
        ExportPdfRequested = 5,
        ExportHtmlRequested = 6,
        HudVisibilityChanged = 7
    }

    /// <summary>
    /// Payload of a RENDER_MD message.
    /// </summary>
    public sealed class RenderMarkdownPayload
    {
        public RenderMarkdownPayload(string markdown, bool isTruncated, DocumentMetadata metadata, string workspaceBaseUrl, string reason)
        {
            if (metadata == null)
                throw new ArgumentNullException(nameof(metadata));

            Markdown = markdown ?? string.Empty;
            IsTruncated = isTruncated;
            FilePath = metadata.FilePath;
            BaseDirectory = metadata.BaseDirectory;
            WorkspaceBaseUrl = workspaceBaseUrl ?? string.Empty;
            TotalLines = metadata.TotalLines;
            CaretLine = metadata.CaretLine;
            FirstVisibleLine = metadata.FirstVisibleLine;
            Reason = reason ?? string.Empty;
        }

        public string Markdown { get; }
        public bool IsTruncated { get; }
        public string FilePath { get; }
        public string BaseDirectory { get; }
        public string WorkspaceBaseUrl { get; }
        public long TotalLines { get; }
        public long CaretLine { get; }
        public long FirstVisibleLine { get; }
        public string Reason { get; }
    }

    /// <summary>
    /// Payload of a SYNC_SCROLL message.
    /// </summary>
    public sealed class SyncScrollPayload
    {
        public SyncScrollPayload(long firstVisibleLine, long caretLine, long totalLines, long linesOnScreen)
        {
            FirstVisibleLine = firstVisibleLine;
            CaretLine = caretLine;
            TotalLines = totalLines;
            LinesOnScreen = linesOnScreen;
        }

        public long FirstVisibleLine { get; }
        public long CaretLine { get; }
        public long TotalLines { get; }
        public long LinesOnScreen { get; }
    }

    /// <summary>
    /// Payload of an APPLY_THEME message.
    /// </summary>
    public sealed class ApplyThemePayload
    {
        public ApplyThemePayload(EditorTheme theme)
        {
            Theme = theme ?? throw new ArgumentNullException(nameof(theme));
        }

        public EditorTheme Theme { get; }
    }

    /// <summary>
    /// Parsed representation of an incoming IPC message or round-tripped envelope.
    /// </summary>
    public struct IncomingMessage
    {
        public IncomingMessageKind Kind;
        public string RawType;
        public long Sequence;
        public double SentAt;
        public long Line;
        public bool HasLine;
        public string Url;
        public string Html;
        public bool Visible;
        public bool HasVisible;
        public string Language;
        public string Markdown;
        public bool IsTruncated;
        public string FilePath;
        public string BaseDirectory;
        public string WorkspaceBaseUrl;
        public string Reason;
        public long TotalLines;
        public long CaretLine;
        public long FirstVisibleLine;
        public long LinesOnScreen;
        public bool IsDark;
        public string Background;
        public string Foreground;
        public string PanelBackground;
        public string Accent;
        public string Border;
        public string MutedText;
    }
}
