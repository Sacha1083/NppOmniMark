using System;
using System.Globalization;
using System.Text;

namespace NppOmniMark.Core.Models
{
    /// <summary>
    /// Virtual host names served by WebView2 through <c>SetVirtualHostNameToFolderMapping</c>.
    /// Using HTTPS virtual hosts (instead of <c>file://</c>) gives the preview a secure, CORS-friendly
    /// origin that works fully offline.
    /// </summary>
    public static class PreviewHosts
    {
        /// <summary>Host mapped to the plugin <c>assets</c> folder (HTML, JS, CSS, fonts).</summary>
        public const string AssetsHostName = "npp-markdown.local";

        /// <summary>Host mapped to the folder of the active Markdown document (relative images, etc.).</summary>
        public const string WorkspaceHostName = "npp-workspace.local";

        /// <summary>Base URL of the assets host, including the trailing slash.</summary>
        public const string AssetsBaseUrl = "https://" + AssetsHostName + "/";

        /// <summary>Base URL of the workspace host, including the trailing slash.</summary>
        public const string WorkspaceBaseUrl = "https://" + WorkspaceHostName + "/";

        /// <summary>Entry page loaded by the preview panel.</summary>
        public const string EntryPageUrl = AssetsBaseUrl + "index.html";
    }

    /// <summary>
    /// Discriminators of the IPC envelopes exchanged between the C# host and the WebView2 page.
    /// </summary>
    public static class IpcMessageTypes
    {
        /// <summary>Host → preview: full Markdown document to render.</summary>
        public const string RenderMarkdown = "RENDER_MD";

        /// <summary>Host → preview: editor viewport moved; preview should follow.</summary>
        public const string SyncScroll = "SYNC_SCROLL";

        /// <summary>Host → preview: editor theme changed.</summary>
        public const string ApplyTheme = "APPLY_THEME";

        /// <summary>Host → preview: request a self-contained HTML snapshot for export.</summary>
        public const string RequestHtmlExport = "REQUEST_HTML_EXPORT";

        /// <summary>Host → preview: set the diagnostic HUD bar expanded/collapsed state.</summary>
        public const string SetHudVisible = "SET_HUD_VISIBLE";

        /// <summary>Host → preview: set the UI display language (<c>"es"</c> or <c>"en"</c>).</summary>
        public const string SetLanguage = "SET_LANGUAGE";

        /// <summary>Preview → host: user scrolled the preview; editor should follow.</summary>
        public const string PreviewScrolled = "PREVIEW_SCROLLED";

        /// <summary>Preview → host: user activated an external link.</summary>
        public const string OpenExternalLink = "OPEN_EXTERNAL_LINK";

        /// <summary>Preview → host: page finished bootstrapping and is ready to receive messages.</summary>
        public const string WebViewReady = "WEBVIEW_READY";

        /// <summary>Preview → host: standalone HTML snapshot assembled and ready to be saved to disk.</summary>
        public const string HtmlExportReady = "HTML_EXPORT_READY";

        /// <summary>Preview → host: user clicked the Export to PDF button in the HUD bar.</summary>
        public const string ExportPdfRequested = "EXPORT_PDF_REQUESTED";

        /// <summary>Preview → host: user clicked the Export to HTML button in the HUD bar.</summary>
        public const string ExportHtmlRequested = "EXPORT_HTML_REQUESTED";

        /// <summary>Preview → host: user toggled the diagnostic HUD visibility state.</summary>
        public const string HudVisibilityChanged = "HUD_VISIBILITY_CHANGED";
    }

    /// <summary>Kinds of messages the host understands when they arrive from the preview.</summary>
    public enum IncomingMessageKind
    {
        /// <summary>Unrecognized or malformed message; must be ignored.</summary>
        Unknown = 0,

        /// <summary><see cref="IpcMessageTypes.WebViewReady"/>.</summary>
        WebViewReady = 1,

        /// <summary><see cref="IpcMessageTypes.PreviewScrolled"/>.</summary>
        PreviewScrolled = 2,

        /// <summary><see cref="IpcMessageTypes.OpenExternalLink"/>.</summary>
        OpenExternalLink = 3,

        /// <summary><see cref="IpcMessageTypes.HtmlExportReady"/>.</summary>
        HtmlExportReady = 4,

        /// <summary><see cref="IpcMessageTypes.ExportPdfRequested"/>.</summary>
        ExportPdfRequested = 5,

        /// <summary><see cref="IpcMessageTypes.ExportHtmlRequested"/>.</summary>
        ExportHtmlRequested = 6,

        /// <summary><see cref="IpcMessageTypes.HudVisibilityChanged"/>.</summary>
        HudVisibilityChanged = 7
    }

    /// <summary>Payload of the <see cref="IpcMessageTypes.RenderMarkdown"/> message.</summary>
    public sealed class RenderMarkdownPayload
    {
        /// <summary>Initializes a new render payload.</summary>
        /// <param name="markdown">Document text (possibly truncated).</param>
        /// <param name="isTruncated">True when the document exceeded the preview size limit.</param>
        /// <param name="metadata">Metadata snapshot of the document.</param>
        /// <param name="workspaceBaseUrl">Base URL for relative resources, or empty when unavailable.</param>
        /// <param name="reason">Diagnostic reason for the render (for example <c>edit</c> or <c>full</c>).</param>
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

        /// <summary>Document text.</summary>
        public string Markdown { get; }

        /// <summary>True when only a prefix of the document is included.</summary>
        public bool IsTruncated { get; }

        /// <summary>Full path (or tab caption) of the document.</summary>
        public string FilePath { get; }

        /// <summary>Directory of the document on disk, or empty.</summary>
        public string BaseDirectory { get; }

        /// <summary>Virtual host URL mapped to <see cref="BaseDirectory"/>, or empty.</summary>
        public string WorkspaceBaseUrl { get; }

        /// <summary>Total logical lines.</summary>
        public long TotalLines { get; }

        /// <summary>Logical caret line.</summary>
        public long CaretLine { get; }

        /// <summary>First visible logical line.</summary>
        public long FirstVisibleLine { get; }

        /// <summary>Diagnostic render reason.</summary>
        public string Reason { get; }
    }

    /// <summary>Payload of the <see cref="IpcMessageTypes.SyncScroll"/> message.</summary>
    public sealed class SyncScrollPayload
    {
        /// <summary>Initializes a new scroll payload.</summary>
        public SyncScrollPayload(long firstVisibleLine, long caretLine, long totalLines, long linesOnScreen)
        {
            FirstVisibleLine = firstVisibleLine;
            CaretLine = caretLine;
            TotalLines = totalLines;
            LinesOnScreen = linesOnScreen;
        }

        /// <summary>First visible logical line in the editor.</summary>
        public long FirstVisibleLine { get; }

        /// <summary>Logical caret line.</summary>
        public long CaretLine { get; }

        /// <summary>Total logical lines.</summary>
        public long TotalLines { get; }

        /// <summary>Display lines that fit in the editor viewport.</summary>
        public long LinesOnScreen { get; }
    }

    /// <summary>Payload of the <see cref="IpcMessageTypes.ApplyTheme"/> message.</summary>
    public sealed class ApplyThemePayload
    {
        /// <summary>Initializes a new theme payload.</summary>
        /// <param name="theme">Theme snapshot to forward.</param>
        public ApplyThemePayload(EditorTheme theme)
        {
            Theme = theme ?? throw new ArgumentNullException(nameof(theme));
        }

        /// <summary>Theme snapshot.</summary>
        public EditorTheme Theme { get; }
    }

    /// <summary>
    /// Strongly typed view of a message received from the preview (or round-tripped envelope).
    /// Only the fields relevant to the message <see cref="Kind"/> or <see cref="RawType"/> are populated.
    /// </summary>
    public struct IncomingMessage
    {
        /// <summary>Recognized message kind.</summary>
        public IncomingMessageKind Kind;

        /// <summary>Raw <c>type</c> discriminator as sent by the page or host.</summary>
        public string RawType;

        /// <summary>Envelope sequence number when present.</summary>
        public long Sequence;

        /// <summary>Envelope timestamp in Unix milliseconds when present.</summary>
        public double SentAt;

        /// <summary>Target logical line (<see cref="IncomingMessageKind.PreviewScrolled"/>).</summary>
        public long Line;

        /// <summary>True when <see cref="Line"/> was present in the message.</summary>
        public bool HasLine;

        /// <summary>Requested URL (<see cref="IncomingMessageKind.OpenExternalLink"/>).</summary>
        public string Url;

        /// <summary>Self-contained HTML payload (<see cref="IncomingMessageKind.HtmlExportReady"/>).</summary>
        public string Html;

        /// <summary>HUD visibility state (<see cref="IncomingMessageKind.HudVisibilityChanged"/> or <see cref="IpcMessageTypes.SetHudVisible"/>).</summary>
        public bool Visible;

        /// <summary>True when <see cref="Visible"/> was present in the message.</summary>
        public bool HasVisible;

        /// <summary>Language code (<c>"es"</c> or <c>"en"</c>) captured when deserializing <see cref="IpcMessageTypes.SetLanguage"/>.</summary>
        public string Language;

        /// <summary>Markdown text captured when deserializing a <see cref="IpcMessageTypes.RenderMarkdown"/> envelope.</summary>
        public string Markdown;

        /// <summary>Truncation flag captured when deserializing a <see cref="IpcMessageTypes.RenderMarkdown"/> envelope.</summary>
        public bool IsTruncated;

        /// <summary>File path captured when deserializing a <see cref="IpcMessageTypes.RenderMarkdown"/> envelope.</summary>
        public string FilePath;

        /// <summary>Base directory captured when deserializing a <see cref="IpcMessageTypes.RenderMarkdown"/> envelope.</summary>
        public string BaseDirectory;

        /// <summary>Workspace base URL captured when deserializing a <see cref="IpcMessageTypes.RenderMarkdown"/> envelope.</summary>
        public string WorkspaceBaseUrl;

        /// <summary>Reason string captured when deserializing a <see cref="IpcMessageTypes.RenderMarkdown"/> envelope.</summary>
        public string Reason;

        /// <summary>Total lines captured when deserializing <c>RENDER_MD</c> or <c>SYNC_SCROLL</c>.</summary>
        public long TotalLines;

        /// <summary>Caret line captured when deserializing <c>RENDER_MD</c> or <c>SYNC_SCROLL</c>.</summary>
        public long CaretLine;

        /// <summary>First visible line captured when deserializing <c>RENDER_MD</c> or <c>SYNC_SCROLL</c>.</summary>
        public long FirstVisibleLine;

        /// <summary>Lines on screen captured when deserializing <c>SYNC_SCROLL</c>.</summary>
        public long LinesOnScreen;

        /// <summary>Dark mode flag captured when deserializing <c>APPLY_THEME</c>.</summary>
        public bool IsDark;

        /// <summary>Background hex color captured when deserializing <c>APPLY_THEME</c>.</summary>
        public string Background;

        /// <summary>Foreground hex color captured when deserializing <c>APPLY_THEME</c>.</summary>
        public string Foreground;

        /// <summary>Panel background hex color captured when deserializing <c>APPLY_THEME</c>.</summary>
        public string PanelBackground;

        /// <summary>Accent hex color captured when deserializing <c>APPLY_THEME</c>.</summary>
        public string Accent;

        /// <summary>Border hex color captured when deserializing <c>APPLY_THEME</c>.</summary>
        public string Border;

        /// <summary>Muted text hex color captured when deserializing <c>APPLY_THEME</c>.</summary>
        public string MutedText;
    }

    /// <summary>
    /// Allocation-conscious, reflection-free JSON serializer for the IPC envelopes.
    /// <para>
    /// Outgoing envelopes have the shape <c>{"type":"…","seq":n,"sentAt":ms,"payload":{…}}</c> and are
    /// written by hand into a per-thread pooled <see cref="StringBuilder"/>; string escaping copies
    /// unescaped runs in bulk, so a multi-megabyte document is escaped with a single linear pass.
    /// </para>
    /// <para>
    /// Incoming messages are parsed by a tiny recursive-descent scanner that only materializes the
    /// fields the host cares about (<c>type</c>, <c>line</c>, <c>url</c>, <c>html</c>, <c>visible</c>), accepting them either at the
    /// top level or inside a <c>payload</c> object, and safely skipping everything else.
    /// </para>
    /// </summary>
    public static class FastJsonSerializer
    {
        /// <summary>Upper bound for messages coming from the page (16 MB to accommodate standalone HTML exports).</summary>
        public const int MaxIncomingMessageLength = 16 * 1024 * 1024;

        private const int MaxNestingDepth = 32;
        private const int MaxCachedBuilderCapacity = 1 << 20; // 1M chars (~2 MB) retained at most.
        private const long UnixEpochTicks = 621355968000000000L;
        private const string HexDigits = "0123456789abcdef";

        [ThreadStatic]
        private static StringBuilder t_cachedBuilder;

        /// <summary>Returns the current UTC time as fractional Unix milliseconds (sub-millisecond precision).</summary>
        public static double GetUnixTimeMilliseconds()
        {
            return (DateTime.UtcNow.Ticks - UnixEpochTicks) / (double)TimeSpan.TicksPerMillisecond;
        }

        #region Serialization (host → preview)

        /// <summary>Serializes a <see cref="IpcMessageTypes.RenderMarkdown"/> envelope.</summary>
        public static string SerializeRenderMarkdown(RenderMarkdownPayload payload, long sequence, double sentAtUnixMs)
        {
            if (payload == null)
                throw new ArgumentNullException(nameof(payload));

            long estimate = 512L
                + payload.Markdown.Length + (payload.Markdown.Length >> 4)
                + ((long)payload.FilePath.Length + payload.BaseDirectory.Length) * 2;
            StringBuilder sb = AcquireBuilder(estimate > int.MaxValue ? int.MaxValue : (int)estimate);

            WriteEnvelopeStart(sb, IpcMessageTypes.RenderMarkdown, sequence, sentAtUnixMs);
            sb.Append("\"markdown\":");
            AppendJsonString(sb, payload.Markdown);
            sb.Append(",\"isTruncated\":").Append(payload.IsTruncated ? "true" : "false");
            sb.Append(",\"filePath\":");
            AppendJsonString(sb, payload.FilePath);
            sb.Append(",\"baseDirectory\":");
            AppendJsonString(sb, payload.BaseDirectory);
            sb.Append(",\"workspaceBaseUrl\":");
            AppendJsonString(sb, payload.WorkspaceBaseUrl);
            sb.Append(",\"totalLines\":");
            AppendInt64(sb, payload.TotalLines);
            sb.Append(",\"caretLine\":");
            AppendInt64(sb, payload.CaretLine);
            sb.Append(",\"firstVisibleLine\":");
            AppendInt64(sb, payload.FirstVisibleLine);
            sb.Append(",\"reason\":");
            AppendJsonString(sb, payload.Reason);
            sb.Append("}}");

            return ToStringAndRelease(sb);
        }

        /// <summary>Serializes a <see cref="IpcMessageTypes.SyncScroll"/> envelope.</summary>
        public static string SerializeSyncScroll(SyncScrollPayload payload, long sequence, double sentAtUnixMs)
        {
            if (payload == null)
                throw new ArgumentNullException(nameof(payload));

            StringBuilder sb = AcquireBuilder(256);
            WriteEnvelopeStart(sb, IpcMessageTypes.SyncScroll, sequence, sentAtUnixMs);
            sb.Append("\"firstVisibleLine\":");
            AppendInt64(sb, payload.FirstVisibleLine);
            sb.Append(",\"caretLine\":");
            AppendInt64(sb, payload.CaretLine);
            sb.Append(",\"totalLines\":");
            AppendInt64(sb, payload.TotalLines);
            sb.Append(",\"linesOnScreen\":");
            AppendInt64(sb, payload.LinesOnScreen);
            sb.Append("}}");
            return ToStringAndRelease(sb);
        }

        /// <summary>Serializes an <see cref="IpcMessageTypes.ApplyTheme"/> envelope.</summary>
        public static string SerializeApplyTheme(ApplyThemePayload payload, long sequence, double sentAtUnixMs)
        {
            if (payload == null)
                throw new ArgumentNullException(nameof(payload));

            EditorTheme theme = payload.Theme;
            StringBuilder sb = AcquireBuilder(384);
            WriteEnvelopeStart(sb, IpcMessageTypes.ApplyTheme, sequence, sentAtUnixMs);
            sb.Append("\"isDark\":").Append(theme.IsDarkMode ? "true" : "false");
            AppendColorProperty(sb, "background", theme.EditorBackground);
            AppendColorProperty(sb, "foreground", theme.EditorForeground);
            AppendColorProperty(sb, "panelBackground", theme.PanelBackground);
            AppendColorProperty(sb, "accent", theme.Accent);
            AppendColorProperty(sb, "border", theme.Border);
            AppendColorProperty(sb, "mutedText", theme.MutedText);
            sb.Append("}}");
            return ToStringAndRelease(sb);
        }

        /// <summary>Serializes a <see cref="IpcMessageTypes.RequestHtmlExport"/> envelope.</summary>
        public static string SerializeRequestHtmlExport(long sequence, double sentAtUnixMs)
        {
            StringBuilder sb = AcquireBuilder(128);
            WriteEnvelopeStart(sb, IpcMessageTypes.RequestHtmlExport, sequence, sentAtUnixMs);
            sb.Append("}}");
            return ToStringAndRelease(sb);
        }

        /// <summary>Serializes a <see cref="IpcMessageTypes.SetHudVisible"/> envelope.</summary>
        public static string SerializeSetHudVisible(bool visible, long sequence, double sentAtUnixMs)
        {
            StringBuilder sb = AcquireBuilder(160);
            WriteEnvelopeStart(sb, IpcMessageTypes.SetHudVisible, sequence, sentAtUnixMs);
            sb.Append("\"visible\":").Append(visible ? "true" : "false");
            sb.Append("}}");
            return ToStringAndRelease(sb);
        }

        /// <summary>Serializes a <see cref="IpcMessageTypes.SetLanguage"/> envelope.</summary>
        public static string SerializeSetLanguage(string language, long sequence, double sentAtUnixMs)
        {
            StringBuilder sb = AcquireBuilder(160);
            WriteEnvelopeStart(sb, IpcMessageTypes.SetLanguage, sequence, sentAtUnixMs);
            sb.Append("\"language\":");
            AppendJsonString(sb, string.IsNullOrEmpty(language) ? "en" : language);
            sb.Append("}}");
            return ToStringAndRelease(sb);
        }

        /// <summary>
        /// Appends <paramref name="value"/> as a quoted JSON string literal, escaping per RFC 8259.
        /// U+2028/U+2029 and unpaired surrogates are also escaped so the output is always valid JSON
        /// and valid JavaScript.
        /// </summary>
        public static void AppendJsonString(StringBuilder sb, string value)
        {
            if (sb == null)
                throw new ArgumentNullException(nameof(sb));

            sb.Append('"');
            if (!string.IsNullOrEmpty(value))
            {
                int length = value.Length;
                int runStart = 0;
                for (int i = 0; i < length; i++)
                {
                    char c = value[i];

                    if (c >= 0x20 && c != '"' && c != '\\')
                    {
                        // Fast path: the overwhelming majority of characters.
                        if (c < 0x2028)
                            continue;
                        if (c > 0x2029 && (c < 0xD800 || c > 0xDFFF))
                            continue;
                        if (c >= 0xD800 && c <= 0xDBFF && i + 1 < length && char.IsLowSurrogate(value[i + 1]))
                        {
                            i++; // Valid surrogate pair: keep both code units verbatim.
                            continue;
                        }
                    }

                    if (i > runStart)
                        sb.Append(value, runStart, i - runStart);
                    AppendEscapedChar(sb, c);
                    runStart = i + 1;
                }

                if (runStart < length)
                    sb.Append(value, runStart, length - runStart);
            }
            sb.Append('"');
        }

        private static void AppendEscapedChar(StringBuilder sb, char c)
        {
            switch (c)
            {
                case '"': sb.Append("\\\""); return;
                case '\\': sb.Append("\\\\"); return;
                case '\n': sb.Append("\\n"); return;
                case '\r': sb.Append("\\r"); return;
                case '\t': sb.Append("\\t"); return;
                case '\b': sb.Append("\\b"); return;
                case '\f': sb.Append("\\f"); return;
                default:
                    sb.Append("\\u")
                      .Append(HexDigits[(c >> 12) & 0xF])
                      .Append(HexDigits[(c >> 8) & 0xF])
                      .Append(HexDigits[(c >> 4) & 0xF])
                      .Append(HexDigits[c & 0xF]);
                    return;
            }
        }

        /// <summary>Appends a culture-invariant integer without allocating intermediate strings.</summary>
        public static void AppendInt64(StringBuilder sb, long value)
        {
            if (value == 0)
            {
                sb.Append('0');
                return;
            }

            if (value == long.MinValue)
            {
                sb.Append("-9223372036854775808");
                return;
            }

            if (value < 0)
            {
                sb.Append('-');
                value = -value;
            }

            // 19 digits is the maximum for a positive long.
            unsafe
            {
                char* buffer = stackalloc char[20];
                int pos = 20;
                while (value != 0)
                {
                    long quotient = value / 10;
                    buffer[--pos] = (char)('0' + (int)(value - (quotient * 10)));
                    value = quotient;
                }
                sb.Append(buffer + pos, 20 - pos);
            }
        }

        private static void WriteEnvelopeStart(StringBuilder sb, string type, long sequence, double sentAtUnixMs)
        {
            sb.Append("{\"type\":\"").Append(type).Append("\",\"seq\":");
            AppendInt64(sb, sequence);
            sb.Append(",\"sentAt\":");
            if (double.IsNaN(sentAtUnixMs) || double.IsInfinity(sentAtUnixMs))
                sb.Append('0');
            else
                sb.Append(sentAtUnixMs.ToString("0.###", CultureInfo.InvariantCulture));
            sb.Append(",\"payload\":{");
        }

        private static void AppendColorProperty(StringBuilder sb, string name, RgbColor color)
        {
            sb.Append(",\"").Append(name).Append("\":\"").Append(color.ToHex()).Append('"');
        }

        private static StringBuilder AcquireBuilder(int capacity)
        {
            StringBuilder cached = t_cachedBuilder;
            if (cached != null && cached.Capacity >= capacity)
            {
                t_cachedBuilder = null;
                cached.Clear();
                return cached;
            }
            return new StringBuilder(capacity);
        }

        private static string ToStringAndRelease(StringBuilder sb)
        {
            string result = sb.ToString();
            if (sb.Capacity <= MaxCachedBuilderCapacity)
            {
                sb.Clear();
                t_cachedBuilder = sb;
            }
            return result;
        }

        #endregion

        #region Deserialization (preview → host)

        /// <summary>
        /// Parses a message sent by the preview page. Never throws: malformed, oversized or unknown
        /// messages simply return <c>false</c> or <see cref="IncomingMessageKind.Unknown"/>.
        /// </summary>
        /// <param name="json">Raw JSON text of the message.</param>
        /// <param name="message">Parsed message when the method returns <c>true</c>.</param>
        /// <returns><c>true</c> when the text is a well-formed JSON object with a <c>type</c> string.</returns>
        public static bool TryDeserialize(string json, out IncomingMessage message)
        {
            message = default(IncomingMessage);
            if (string.IsNullOrEmpty(json) || json.Length > MaxIncomingMessageLength)
                return false;

            var scanner = new JsonScanner(json);
            try
            {
                scanner.SkipWhitespace();
                if (!scanner.TryParseMessageObject(0, ref message))
                    return false;
                scanner.SkipWhitespace();
                if (!scanner.IsAtEnd)
                    return false;
            }
            catch (FormatException)
            {
                return false;
            }

            if (message.RawType == null)
                return false;

            message.Kind = MapKind(message.RawType);
            return true;
        }

        private static IncomingMessageKind MapKind(string type)
        {
            if (string.Equals(type, IpcMessageTypes.PreviewScrolled, StringComparison.Ordinal))
                return IncomingMessageKind.PreviewScrolled;
            if (string.Equals(type, IpcMessageTypes.WebViewReady, StringComparison.Ordinal))
                return IncomingMessageKind.WebViewReady;
            if (string.Equals(type, IpcMessageTypes.OpenExternalLink, StringComparison.Ordinal))
                return IncomingMessageKind.OpenExternalLink;
            if (string.Equals(type, IpcMessageTypes.HtmlExportReady, StringComparison.Ordinal))
                return IncomingMessageKind.HtmlExportReady;
            if (string.Equals(type, IpcMessageTypes.ExportPdfRequested, StringComparison.Ordinal))
                return IncomingMessageKind.ExportPdfRequested;
            if (string.Equals(type, IpcMessageTypes.ExportHtmlRequested, StringComparison.Ordinal))
                return IncomingMessageKind.ExportHtmlRequested;
            if (string.Equals(type, IpcMessageTypes.HudVisibilityChanged, StringComparison.Ordinal))
                return IncomingMessageKind.HudVisibilityChanged;
            return IncomingMessageKind.Unknown;
        }

        /// <summary>Forward-only JSON scanner over a string. Throws <see cref="FormatException"/> on malformed input.</summary>
        private struct JsonScanner
        {
            private readonly string _text;
            private int _pos;

            public JsonScanner(string text)
            {
                _text = text;
                _pos = 0;
            }

            public bool IsAtEnd
            {
                get { return _pos >= _text.Length; }
            }

            public void SkipWhitespace()
            {
                while (_pos < _text.Length)
                {
                    char c = _text[_pos];
                    if (c != ' ' && c != '\t' && c != '\n' && c != '\r')
                        break;
                    _pos++;
                }
            }

            /// <summary>
            /// Parses an object, capturing top-level and <c>payload</c> properties, and skipping any unknown member.
            /// </summary>
            public bool TryParseMessageObject(int depth, ref IncomingMessage message)
            {
                if (depth > 1)
                {
                    SkipValue(depth);
                    return true;
                }

                Expect('{');
                SkipWhitespace();
                if (TryConsume('}'))
                    return true;

                while (true)
                {
                    SkipWhitespace();
                    string key = ReadString();
                    SkipWhitespace();
                    Expect(':');
                    SkipWhitespace();

                    char next = Peek();
                    if (depth == 0 && key == "type" && next == '"')
                    {
                        message.RawType = ReadString();
                    }
                    else if (depth == 0 && key == "seq" && IsNumberStart(next))
                    {
                        message.Sequence = (long)ReadNumber();
                    }
                    else if (depth == 0 && key == "sentAt" && IsNumberStart(next))
                    {
                        message.SentAt = ReadNumber();
                    }
                    else if (key == "line" && IsNumberStart(next))
                    {
                        double value = ReadNumber();
                        if (!double.IsNaN(value) && !double.IsInfinity(value))
                        {
                            if (value < 0)
                                value = 0;
                            message.Line = value >= long.MaxValue ? long.MaxValue : (long)Math.Floor(value);
                            message.HasLine = true;
                        }
                    }
                    else if (key == "url" && next == '"')
                    {
                        message.Url = ReadString();
                    }
                    else if (key == "html" && next == '"')
                    {
                        message.Html = ReadString();
                    }
                    else if (key == "visible" && (next == 't' || next == 'f'))
                    {
                        message.Visible = ReadBoolean();
                        message.HasVisible = true;
                    }
                    else if (key == "language" && next == '"')
                    {
                        message.Language = ReadString();
                    }
                    else if (key == "markdown" && next == '"')
                    {
                        message.Markdown = ReadString();
                    }
                    else if (key == "isTruncated" && (next == 't' || next == 'f'))
                    {
                        message.IsTruncated = ReadBoolean();
                    }
                    else if (key == "filePath" && next == '"')
                    {
                        message.FilePath = ReadString();
                    }
                    else if (key == "baseDirectory" && next == '"')
                    {
                        message.BaseDirectory = ReadString();
                    }
                    else if (key == "workspaceBaseUrl" && next == '"')
                    {
                        message.WorkspaceBaseUrl = ReadString();
                    }
                    else if (key == "reason" && next == '"')
                    {
                        message.Reason = ReadString();
                    }
                    else if (key == "totalLines" && IsNumberStart(next))
                    {
                        message.TotalLines = (long)ReadNumber();
                    }
                    else if (key == "caretLine" && IsNumberStart(next))
                    {
                        message.CaretLine = (long)ReadNumber();
                    }
                    else if (key == "firstVisibleLine" && IsNumberStart(next))
                    {
                        message.FirstVisibleLine = (long)ReadNumber();
                    }
                    else if (key == "linesOnScreen" && IsNumberStart(next))
                    {
                        message.LinesOnScreen = (long)ReadNumber();
                    }
                    else if (key == "isDark" && (next == 't' || next == 'f'))
                    {
                        message.IsDark = ReadBoolean();
                    }
                    else if (key == "background" && next == '"')
                    {
                        message.Background = ReadString();
                    }
                    else if (key == "foreground" && next == '"')
                    {
                        message.Foreground = ReadString();
                    }
                    else if (key == "panelBackground" && next == '"')
                    {
                        message.PanelBackground = ReadString();
                    }
                    else if (key == "accent" && next == '"')
                    {
                        message.Accent = ReadString();
                    }
                    else if (key == "border" && next == '"')
                    {
                        message.Border = ReadString();
                    }
                    else if (key == "mutedText" && next == '"')
                    {
                        message.MutedText = ReadString();
                    }
                    else if (depth == 0 && key == "payload" && next == '{')
                    {
                        if (!TryParseMessageObject(depth + 1, ref message))
                            return false;
                    }
                    else
                    {
                        SkipValue(depth + 1);
                    }

                    SkipWhitespace();
                    if (TryConsume(','))
                        continue;
                    Expect('}');
                    return true;
                }
            }

            private static bool IsNumberStart(char c)
            {
                return c == '-' || (c >= '0' && c <= '9');
            }

            private bool ReadBoolean()
            {
                char c = Peek();
                if (c == 't')
                {
                    ExpectLiteral("true");
                    return true;
                }
                ExpectLiteral("false");
                return false;
            }

            private void SkipValue(int depth)
            {
                if (depth > MaxNestingDepth)
                    throw new FormatException("JSON nesting too deep.");

                SkipWhitespace();
                char c = Peek();
                switch (c)
                {
                    case '"':
                        SkipString();
                        return;
                    case '{':
                        _pos++;
                        SkipWhitespace();
                        if (TryConsume('}'))
                            return;
                        while (true)
                        {
                            SkipWhitespace();
                            SkipString();
                            SkipWhitespace();
                            Expect(':');
                            SkipValue(depth + 1);
                            SkipWhitespace();
                            if (TryConsume(','))
                                continue;
                            Expect('}');
                            return;
                        }
                    case '[':
                        _pos++;
                        SkipWhitespace();
                        if (TryConsume(']'))
                            return;
                        while (true)
                        {
                            SkipValue(depth + 1);
                            SkipWhitespace();
                            if (TryConsume(','))
                                continue;
                            Expect(']');
                            return;
                        }
                    case 't':
                        ExpectLiteral("true");
                        return;
                    case 'f':
                        ExpectLiteral("false");
                        return;
                    case 'n':
                        ExpectLiteral("null");
                        return;
                    default:
                        ReadNumber();
                        return;
                }
            }

            private string ReadString()
            {
                Expect('"');
                int start = _pos;
                StringBuilder sb = null;

                while (true)
                {
                    if (_pos >= _text.Length)
                        throw new FormatException("Unterminated JSON string.");

                    char c = _text[_pos];
                    if (c == '"')
                    {
                        string result;
                        if (sb == null)
                            result = _text.Substring(start, _pos - start);
                        else
                        {
                            sb.Append(_text, start, _pos - start);
                            result = sb.ToString();
                        }
                        _pos++;
                        return result;
                    }

                    if (c < 0x20)
                        throw new FormatException("Control character in JSON string.");

                    if (c != '\\')
                    {
                        _pos++;
                        continue;
                    }

                    if (sb == null)
                        sb = new StringBuilder(Math.Max(16, (_pos - start) * 2));
                    sb.Append(_text, start, _pos - start);
                    _pos++; // Skip the backslash.
                    if (_pos >= _text.Length)
                        throw new FormatException("Truncated JSON escape.");

                    char escape = _text[_pos++];
                    switch (escape)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u': sb.Append(ReadHexCodeUnit()); break;
                        default: throw new FormatException("Invalid JSON escape.");
                    }
                    start = _pos;
                }
            }

            private void SkipString()
            {
                Expect('"');
                while (true)
                {
                    if (_pos >= _text.Length)
                        throw new FormatException("Unterminated JSON string.");
                    char c = _text[_pos++];
                    if (c == '"')
                        return;
                    if (c == '\\')
                    {
                        if (_pos >= _text.Length)
                            throw new FormatException("Truncated JSON escape.");
                        if (_text[_pos] == 'u')
                        {
                            _pos++;
                            ReadHexCodeUnit();
                        }
                        else
                        {
                            _pos++;
                        }
                    }
                    else if (c < 0x20)
                    {
                        throw new FormatException("Control character in JSON string.");
                    }
                }
            }

            private char ReadHexCodeUnit()
            {
                if (_pos + 4 > _text.Length)
                    throw new FormatException("Truncated \\u escape.");

                int value = 0;
                for (int i = 0; i < 4; i++)
                {
                    char h = _text[_pos++];
                    int digit;
                    if (h >= '0' && h <= '9') digit = h - '0';
                    else if (h >= 'a' && h <= 'f') digit = h - 'a' + 10;
                    else if (h >= 'A' && h <= 'F') digit = h - 'A' + 10;
                    else throw new FormatException("Invalid hex digit in \\u escape.");
                    value = (value << 4) | digit;
                }
                return (char)value;
            }

            private double ReadNumber()
            {
                int start = _pos;
                while (_pos < _text.Length)
                {
                    char c = _text[_pos];
                    if ((c >= '0' && c <= '9') || c == '-' || c == '+' || c == '.' || c == 'e' || c == 'E')
                        _pos++;
                    else
                        break;
                }

                if (_pos == start)
                    throw new FormatException("Expected a JSON value.");

                double value;
                if (!double.TryParse(_text.Substring(start, _pos - start), NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                    throw new FormatException("Invalid JSON number.");
                return value;
            }

            private char Peek()
            {
                if (_pos >= _text.Length)
                    throw new FormatException("Unexpected end of JSON.");
                return _text[_pos];
            }

            private bool TryConsume(char c)
            {
                if (_pos < _text.Length && _text[_pos] == c)
                {
                    _pos++;
                    return true;
                }
                return false;
            }

            private void Expect(char c)
            {
                if (!TryConsume(c))
                    throw new FormatException("Expected '" + c + "' at position " + _pos.ToString(CultureInfo.InvariantCulture) + ".");
            }

            private void ExpectLiteral(string literal)
            {
                if (string.CompareOrdinal(_text, _pos, literal, 0, literal.Length) != 0)
                    throw new FormatException("Invalid JSON literal.");
                _pos += literal.Length;
            }
        }

        #endregion
    }
}
