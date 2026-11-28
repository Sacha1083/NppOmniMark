using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using NppOmniMark.Core.Models;

namespace NppOmniMark.Core.Serialization
{
    /// <summary>
    /// Primitive value kind produced by <see cref="FastJsonSerializer.TryParseFlatObject"/>.
    /// </summary>
    public enum JsonPrimitiveKind
    {
        Null = 0,
        String = 1,
        Number = 2,
        Boolean = 3
    }

    /// <summary>
    /// Typed primitive value parsed from a flat JSON object.
    /// </summary>
    public readonly struct JsonPrimitiveValue
    {
        public JsonPrimitiveValue(JsonPrimitiveKind kind, string stringValue, double numberValue, bool boolValue)
        {
            Kind = kind;
            StringValue = stringValue;
            NumberValue = numberValue;
            BoolValue = boolValue;
        }

        public JsonPrimitiveKind Kind { get; }
        public string StringValue { get; }
        public double NumberValue { get; }
        public bool BoolValue { get; }
    }

    /// <summary>
    /// Reflection-free JSON serializer and lightweight recursive-descent parser for IPC, settings, and locales.
    /// </summary>
    public static class FastJsonSerializer
    {
        /// <summary>Upper bound for incoming WebView2 messages (16 MB to accommodate standalone HTML exports).</summary>
        public const int MaxIncomingMessageLength = 16 * 1024 * 1024;

        private const int MaxNestingDepth = 32;
        private const int MaxCachedBuilderCapacity = 1 << 20;
        private const long UnixEpochTicks = 621355968000000000L;
        private const string HexDigits = "0123456789abcdef";

        [ThreadStatic]
        private static StringBuilder t_cachedBuilder;

        /// <summary>Returns the current UTC time in Unix milliseconds.</summary>
        public static double GetUnixTimeMilliseconds()
        {
            return (DateTime.UtcNow.Ticks - UnixEpochTicks) / (double)TimeSpan.TicksPerMillisecond;
        }

        #region Serialization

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

        public static string SerializeRequestHtmlExport(long sequence, double sentAtUnixMs)
        {
            StringBuilder sb = AcquireBuilder(128);
            WriteEnvelopeStart(sb, IpcMessageTypes.RequestHtmlExport, sequence, sentAtUnixMs);
            sb.Append("}}");
            return ToStringAndRelease(sb);
        }

        public static string SerializeSetHudVisible(bool visible, long sequence, double sentAtUnixMs)
        {
            StringBuilder sb = AcquireBuilder(160);
            WriteEnvelopeStart(sb, IpcMessageTypes.SetHudVisible, sequence, sentAtUnixMs);
            sb.Append("\"visible\":").Append(visible ? "true" : "false");
            sb.Append("}}");
            return ToStringAndRelease(sb);
        }

        public static string SerializeSetLanguage(string language, long sequence, double sentAtUnixMs)
        {
            StringBuilder sb = AcquireBuilder(160);
            WriteEnvelopeStart(sb, IpcMessageTypes.SetLanguage, sequence, sentAtUnixMs);
            sb.Append("\"language\":");
            AppendJsonString(sb, string.IsNullOrEmpty(language) ? "en" : language);
            sb.Append("}}");
            return ToStringAndRelease(sb);
        }

        /// <summary>Appends a quoted, RFC 8259 escaped JSON string literal.</summary>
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
                        if (c < 0x2028)
                            continue;
                        if (c > 0x2029 && (c < 0xD800 || c > 0xDFFF))
                            continue;
                        if (c >= 0xD800 && c <= 0xDBFF && i + 1 < length && char.IsLowSurrogate(value[i + 1]))
                        {
                            i++;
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

        /// <summary>Appends a culture-invariant 64-bit integer without intermediate allocations.</summary>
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

        #region Deserialization

        /// <summary>
        /// Parses an incoming WebView2 IPC message. Returns false on malformed or oversized input.
        /// </summary>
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

        /// <summary>
        /// Parses a flat JSON object into typed primitive entries, skipping any nested structures.
        /// </summary>
        public static bool TryParseFlatObject(
            string json,
            out Dictionary<string, JsonPrimitiveValue> entries,
            StringComparer keyComparer = null)
        {
            entries = null;
            if (string.IsNullOrEmpty(json) || json.Length > MaxIncomingMessageLength)
                return false;

            var result = new Dictionary<string, JsonPrimitiveValue>(keyComparer ?? StringComparer.Ordinal);
            var scanner = new JsonScanner(json);
            try
            {
                scanner.SkipWhitespace();
                scanner.ParseFlatObject(result);
                scanner.SkipWhitespace();
                if (!scanner.IsAtEnd)
                    return false;
            }
            catch (FormatException)
            {
                return false;
            }

            entries = result;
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

        private struct JsonScanner
        {
            private readonly string _text;
            private int _pos;

            public JsonScanner(string text)
            {
                _text = text;
                _pos = 0;
            }

            public bool IsAtEnd => _pos >= _text.Length;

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

            public void ParseFlatObject(Dictionary<string, JsonPrimitiveValue> target)
            {
                Expect('{');
                SkipWhitespace();
                if (TryConsume('}'))
                    return;

                while (true)
                {
                    SkipWhitespace();
                    string key = ReadString();
                    SkipWhitespace();
                    Expect(':');
                    SkipWhitespace();

                    char next = Peek();
                    if (next == '"')
                    {
                        target[key] = new JsonPrimitiveValue(JsonPrimitiveKind.String, ReadString(), 0, false);
                    }
                    else if (next == 't' || next == 'f')
                    {
                        target[key] = new JsonPrimitiveValue(JsonPrimitiveKind.Boolean, null, 0, ReadBoolean());
                    }
                    else if (next == 'n')
                    {
                        ExpectLiteral("null");
                        target[key] = new JsonPrimitiveValue(JsonPrimitiveKind.Null, null, 0, false);
                    }
                    else if (IsNumberStart(next))
                    {
                        target[key] = new JsonPrimitiveValue(JsonPrimitiveKind.Number, null, ReadNumber(), false);
                    }
                    else
                    {
                        SkipValue(1);
                    }

                    SkipWhitespace();
                    if (TryConsume(','))
                        continue;
                    Expect('}');
                    return;
                }
            }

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
                    _pos++;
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

                if (!double.TryParse(_text.Substring(start, _pos - start), NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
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
