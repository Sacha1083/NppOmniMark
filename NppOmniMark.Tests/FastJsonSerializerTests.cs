using System;
using System.Text;
using NppOmniMark.Core.Models;

namespace NppOmniMark.Tests
{
    /// <summary>
    /// Unit tests verifying <see cref="FastJsonSerializer"/> zero-dependency IPC serialization,
    /// round-trip deserialization, control character escaping, Unicode surrogate handling,
    /// and large document (>1 MB) throughput.
    /// </summary>
    public static class FastJsonSerializerTests
    {
        /// <summary>
        /// Verifies round-trip serialization and deserialization of all outgoing and incoming IPC message types.
        /// </summary>
        public static void RoundTripAllIpcContracts()
        {
            var metadata = new DocumentMetadata(
                new IntPtr(42),
                @"C:\Users\dev\docs\architecture.md",
                @"C:\Users\dev\docs",
                caretLine: 128,
                firstVisibleLine: 110,
                totalLines: 950,
                linesOnScreen: 45);

            var renderPayload = new RenderMarkdownPayload(
                "# Architecture\r\nHello **World**!",
                isTruncated: false,
                metadata: metadata,
                workspaceBaseUrl: "https://npp-workspace.local/",
                reason: "edit");

            string renderJson = FastJsonSerializer.SerializeRenderMarkdown(renderPayload, sequence: 101, sentAtUnixMs: 1700000000123.5);
            TestAssert.IsTrue(FastJsonSerializer.TryDeserialize(renderJson, out IncomingMessage parsedRender), "Deserialize RENDER_MD");
            TestAssert.AreEqual(IpcMessageTypes.RenderMarkdown, parsedRender.RawType, "RawType");
            TestAssert.AreEqual(101L, parsedRender.Sequence, "Sequence");
            TestAssert.AreApproximatelyEqual(1700000000123.5, parsedRender.SentAt, 0.1, "SentAt");
            TestAssert.AreEqual("# Architecture\r\nHello **World**!", parsedRender.Markdown, "Markdown");
            TestAssert.AreEqual(false, parsedRender.IsTruncated, "IsTruncated");
            TestAssert.AreEqual(@"C:\Users\dev\docs\architecture.md", parsedRender.FilePath, "FilePath");
            TestAssert.AreEqual(@"C:\Users\dev\docs", parsedRender.BaseDirectory, "BaseDirectory");
            TestAssert.AreEqual("https://npp-workspace.local/", parsedRender.WorkspaceBaseUrl, "WorkspaceBaseUrl");
            TestAssert.AreEqual(128L, parsedRender.CaretLine, "CaretLine");
            TestAssert.AreEqual(110L, parsedRender.FirstVisibleLine, "FirstVisibleLine");
            TestAssert.AreEqual(950L, parsedRender.TotalLines, "TotalLines");
            TestAssert.AreEqual("edit", parsedRender.Reason, "Reason");

            var scrollPayload = new SyncScrollPayload(240, 255, 1800, 60);
            string scrollJson = FastJsonSerializer.SerializeSyncScroll(scrollPayload, sequence: 102, sentAtUnixMs: 1700000000200.0);
            TestAssert.IsTrue(FastJsonSerializer.TryDeserialize(scrollJson, out IncomingMessage parsedScroll), "Deserialize SYNC_SCROLL");
            TestAssert.AreEqual(IpcMessageTypes.SyncScroll, parsedScroll.RawType, "SyncScroll RawType");
            TestAssert.AreEqual(240L, parsedScroll.FirstVisibleLine, "SyncScroll FirstVisibleLine");
            TestAssert.AreEqual(255L, parsedScroll.CaretLine, "SyncScroll CaretLine");
            TestAssert.AreEqual(1800L, parsedScroll.TotalLines, "SyncScroll TotalLines");
            TestAssert.AreEqual(60L, parsedScroll.LinesOnScreen, "SyncScroll LinesOnScreen");

            var theme = new EditorTheme(
                isDarkMode: true,
                editorBackground: new RgbColor(0x1E, 0x1E, 0x1E),
                editorForeground: new RgbColor(0xD4, 0xD4, 0xD4),
                panelBackground: new RgbColor(0x25, 0x25, 0x26),
                accent: new RgbColor(0x4F, 0xC1, 0xFF),
                border: new RgbColor(0x3C, 0x3C, 0x3C),
                mutedText: new RgbColor(0x85, 0x85, 0x85));

            string themeJson = FastJsonSerializer.SerializeApplyTheme(new ApplyThemePayload(theme), sequence: 103, sentAtUnixMs: 1700000000300.0);
            TestAssert.IsTrue(FastJsonSerializer.TryDeserialize(themeJson, out IncomingMessage parsedTheme), "Deserialize APPLY_THEME");
            TestAssert.AreEqual(IpcMessageTypes.ApplyTheme, parsedTheme.RawType, "Theme RawType");
            TestAssert.AreEqual(true, parsedTheme.IsDark, "Theme IsDark");
            TestAssert.AreEqual("#1E1E1E", parsedTheme.Background, "Theme Background");
            TestAssert.AreEqual("#D4D4D4", parsedTheme.Foreground, "Theme Foreground");
            TestAssert.AreEqual("#252526", parsedTheme.PanelBackground, "Theme PanelBackground");
            TestAssert.AreEqual("#4FC1FF", parsedTheme.Accent, "Theme Accent");
            TestAssert.AreEqual("#3C3C3C", parsedTheme.Border, "Theme Border");
            TestAssert.AreEqual("#858585", parsedTheme.MutedText, "Theme MutedText");

            string hudFlagJson = FastJsonSerializer.SerializeSetHudVisible(true, sequence: 104, sentAtUnixMs: 1700000000400.0);
            TestAssert.IsTrue(FastJsonSerializer.TryDeserialize(hudFlagJson, out IncomingMessage parsedHudFlag));
            TestAssert.AreEqual(IpcMessageTypes.SetHudVisible, parsedHudFlag.RawType);
            TestAssert.IsTrue(parsedHudFlag.HasVisible);
            TestAssert.AreEqual(true, parsedHudFlag.Visible);

            string setLangJson = FastJsonSerializer.SerializeSetLanguage("es", sequence: 106, sentAtUnixMs: 1700000000450.0);
            TestAssert.IsTrue(FastJsonSerializer.TryDeserialize(setLangJson, out IncomingMessage parsedSetLang));
            TestAssert.AreEqual(IpcMessageTypes.SetLanguage, parsedSetLang.RawType);
            TestAssert.AreEqual("es", parsedSetLang.Language);

            string reqExportJson = FastJsonSerializer.SerializeRequestHtmlExport(sequence: 105, sentAtUnixMs: 1700000000500.0);
            TestAssert.IsTrue(FastJsonSerializer.TryDeserialize(reqExportJson, out IncomingMessage parsedReqExport));
            TestAssert.AreEqual(IpcMessageTypes.RequestHtmlExport, parsedReqExport.RawType);

            string incomingScrollJson = "{\"type\":\"PREVIEW_SCROLLED\",\"payload\":{\"line\":73,\"ratio\":0.425}}";
            TestAssert.IsTrue(FastJsonSerializer.TryDeserialize(incomingScrollJson, out IncomingMessage parsedIncomingScroll));
            TestAssert.AreEqual(IncomingMessageKind.PreviewScrolled, parsedIncomingScroll.Kind);
            TestAssert.AreEqual(IpcMessageTypes.PreviewScrolled, parsedIncomingScroll.RawType);
            TestAssert.IsTrue(parsedIncomingScroll.HasLine);
            TestAssert.AreEqual(73L, parsedIncomingScroll.Line);

            string incomingLinkJson = "{\"type\":\"OPEN_EXTERNAL_LINK\",\"payload\":{\"url\":\"https://github.com/notepad-plus-plus/notepad-plus-plus\"}}";
            TestAssert.IsTrue(FastJsonSerializer.TryDeserialize(incomingLinkJson, out IncomingMessage parsedLink));
            TestAssert.AreEqual(IncomingMessageKind.OpenExternalLink, parsedLink.Kind);
            TestAssert.AreEqual("https://github.com/notepad-plus-plus/notepad-plus-plus", parsedLink.Url);

            string incomingHtmlExportJson = "{\"type\":\"HTML_EXPORT_READY\",\"payload\":{\"html\":\"<!DOCTYPE html><html><body><h1>Export</h1></body></html>\",\"title\":\"spec.md\"}}";
            TestAssert.IsTrue(FastJsonSerializer.TryDeserialize(incomingHtmlExportJson, out IncomingMessage parsedHtmlExport));
            TestAssert.AreEqual(IncomingMessageKind.HtmlExportReady, parsedHtmlExport.Kind);
            TestAssert.AreEqual(IpcMessageTypes.HtmlExportReady, parsedHtmlExport.RawType);
            TestAssert.AreEqual("<!DOCTYPE html><html><body><h1>Export</h1></body></html>", parsedHtmlExport.Html);
        }

        /// <summary>
        /// Verifies escaping of quotes, CRLF, tabs, Windows backslashes, ASCII control chars (0x00-0x1F),
        /// and UTF-16 surrogate pairs (emojis and mathematical symbols).
        /// </summary>
        public static void ExtremeCharacterEscapingRoundTrip()
        {
            var sb = new StringBuilder();
            sb.Append("Quotes: \"Hello\" and 'World'\r\n");
            sb.Append("Tabs:\tColumn1\tColumn2\n");
            sb.Append(@"Windows Path: C:\Users\dev\docs\file.md and \\server\share\folder\");
            sb.Append("\r\nControl Chars: ");
            for (int c = 0; c <= 0x1F; c++)
            {
                sb.Append((char)c);
            }
            sb.Append("\r\nUnicode & Emojis: 🚀 🧪 📐 𝄞 ∑ ∫ α β γ 中文 日本語 한국어");

            string complexMarkdown = sb.ToString();
            var metadata = new DocumentMetadata(
                IntPtr.Zero,
                @"C:\Users\dev\docs\file.md",
                @"C:\Users\dev\docs",
                10,
                0,
                50,
                25);

            var payload = new RenderMarkdownPayload(
                complexMarkdown,
                isTruncated: false,
                metadata: metadata,
                workspaceBaseUrl: "https://npp-workspace.local/",
                reason: "torture_test");

            string json = FastJsonSerializer.SerializeRenderMarkdown(payload, sequence: 1, sentAtUnixMs: 1000.0);
            TestAssert.IsTrue(FastJsonSerializer.TryDeserialize(json, out IncomingMessage parsed), "Round-trip complex escaped payload");
            TestAssert.AreEqual(complexMarkdown, parsed.Markdown, "Exact character preservation after round-trip");
            TestAssert.AreEqual(@"C:\Users\dev\docs\file.md", parsed.FilePath, "Exact Windows path preservation");
        }

        /// <summary>
        /// Verifies that documents larger than 1 MB serialize and deserialize accurately without truncation or failure.
        /// </summary>
        public static void MassiveMarkdownPayloadOverOneMegabyte()
        {
            const string section = "## Section Heading\r\n\r\nParagraph with **bold**, *italic*, `$E = mc^2$`, and path `C:\\temp\\test.md`.\r\n\r\n```csharp\r\npublic void Execute() => Console.WriteLine(\"Hello!\");\r\n```\r\n\r\n";
            int repeatCount = (1200 * 1024) / section.Length + 1;
            var builder = new StringBuilder(section.Length * repeatCount);
            for (int i = 0; i < repeatCount; i++)
            {
                builder.Append(section);
            }

            string massiveMarkdown = builder.ToString();
            TestAssert.IsTrue(massiveMarkdown.Length > 1024 * 1024, "Generated document must exceed 1 MB");

            var metadata = new DocumentMetadata(
                new IntPtr(99),
                @"D:\LargeRepo\massive.md",
                @"D:\LargeRepo",
                caretLine: 4500,
                firstVisibleLine: 4480,
                totalLines: repeatCount * 9,
                linesOnScreen: 50);

            var payload = new RenderMarkdownPayload(
                massiveMarkdown,
                isTruncated: false,
                metadata: metadata,
                workspaceBaseUrl: "https://npp-workspace.local/",
                reason: "large_file");

            string json = FastJsonSerializer.SerializeRenderMarkdown(payload, sequence: 2, sentAtUnixMs: 2000.0);
            TestAssert.IsTrue(FastJsonSerializer.TryDeserialize(json, out IncomingMessage parsed), "Deserialize >1 MB JSON payload");
            TestAssert.AreEqual(massiveMarkdown.Length, parsed.Markdown.Length, "Massive markdown length preserved");
            TestAssert.AreEqual(massiveMarkdown, parsed.Markdown, "Massive markdown content preserved");
        }

        /// <summary>
        /// Verifies that malformed or empty inputs return false safely without throwing exceptions.
        /// </summary>
        public static void RejectsMalformedJsonSafely()
        {
            TestAssert.IsFalse(FastJsonSerializer.TryDeserialize(null, out _), "Null input");
            TestAssert.IsFalse(FastJsonSerializer.TryDeserialize("", out _), "Empty input");
            TestAssert.IsFalse(FastJsonSerializer.TryDeserialize("   ", out _), "Whitespace input");
            TestAssert.IsFalse(FastJsonSerializer.TryDeserialize("{not valid json", out _), "Malformed JSON");
            TestAssert.IsFalse(FastJsonSerializer.TryDeserialize("{\"payload\":{}}", out _), "Missing type discriminator");
        }
    }
}
