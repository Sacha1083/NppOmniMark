using System;
using System.Collections.Generic;
using System.Text;
using NppOmniMark.Core.Models;
using NppOmniMark.Core.Serialization;
using Xunit;

namespace NppOmniMark.Tests
{
    public sealed class FastJsonSerializerTests
    {
        [Fact]
        public void RoundTripAllIpcContracts()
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
            Assert.True(FastJsonSerializer.TryDeserialize(renderJson, out IncomingMessage parsedRender));
            Assert.Equal(IpcMessageTypes.RenderMarkdown, parsedRender.RawType);
            Assert.Equal(101L, parsedRender.Sequence);
            Assert.InRange(parsedRender.SentAt, 1700000000123.4, 1700000000123.6);
            Assert.Equal("# Architecture\r\nHello **World**!", parsedRender.Markdown);
            Assert.False(parsedRender.IsTruncated);
            Assert.Equal(@"C:\Users\dev\docs\architecture.md", parsedRender.FilePath);
            Assert.Equal(@"C:\Users\dev\docs", parsedRender.BaseDirectory);
            Assert.Equal("https://npp-workspace.local/", parsedRender.WorkspaceBaseUrl);
            Assert.Equal(128L, parsedRender.CaretLine);
            Assert.Equal(110L, parsedRender.FirstVisibleLine);
            Assert.Equal(950L, parsedRender.TotalLines);
            Assert.Equal("edit", parsedRender.Reason);

            var scrollPayload = new SyncScrollPayload(240, 255, 1800, 60);
            string scrollJson = FastJsonSerializer.SerializeSyncScroll(scrollPayload, sequence: 102, sentAtUnixMs: 1700000000200.0);
            Assert.True(FastJsonSerializer.TryDeserialize(scrollJson, out IncomingMessage parsedScroll));
            Assert.Equal(IpcMessageTypes.SyncScroll, parsedScroll.RawType);
            Assert.Equal(240L, parsedScroll.FirstVisibleLine);
            Assert.Equal(255L, parsedScroll.CaretLine);
            Assert.Equal(1800L, parsedScroll.TotalLines);
            Assert.Equal(60L, parsedScroll.LinesOnScreen);

            var theme = new EditorTheme(
                isDarkMode: true,
                editorBackground: new RgbColor(0x1E, 0x1E, 0x1E),
                editorForeground: new RgbColor(0xD4, 0xD4, 0xD4),
                panelBackground: new RgbColor(0x25, 0x25, 0x26),
                accent: new RgbColor(0x4F, 0xC1, 0xFF),
                border: new RgbColor(0x3C, 0x3C, 0x3C),
                mutedText: new RgbColor(0x85, 0x85, 0x85));

            string themeJson = FastJsonSerializer.SerializeApplyTheme(new ApplyThemePayload(theme), sequence: 103, sentAtUnixMs: 1700000000300.0);
            Assert.True(FastJsonSerializer.TryDeserialize(themeJson, out IncomingMessage parsedTheme));
            Assert.Equal(IpcMessageTypes.ApplyTheme, parsedTheme.RawType);
            Assert.True(parsedTheme.IsDark);
            Assert.Equal("#1E1E1E", parsedTheme.Background);
            Assert.Equal("#D4D4D4", parsedTheme.Foreground);
            Assert.Equal("#252526", parsedTheme.PanelBackground);
            Assert.Equal("#4FC1FF", parsedTheme.Accent);
            Assert.Equal("#3C3C3C", parsedTheme.Border);
            Assert.Equal("#858585", parsedTheme.MutedText);

            string hudFlagJson = FastJsonSerializer.SerializeSetHudVisible(true, sequence: 104, sentAtUnixMs: 1700000000400.0);
            Assert.True(FastJsonSerializer.TryDeserialize(hudFlagJson, out IncomingMessage parsedHudFlag));
            Assert.Equal(IpcMessageTypes.SetHudVisible, parsedHudFlag.RawType);
            Assert.True(parsedHudFlag.HasVisible);
            Assert.True(parsedHudFlag.Visible);

            string setLangJson = FastJsonSerializer.SerializeSetLanguage("es", sequence: 106, sentAtUnixMs: 1700000000450.0);
            Assert.True(FastJsonSerializer.TryDeserialize(setLangJson, out IncomingMessage parsedSetLang));
            Assert.Equal(IpcMessageTypes.SetLanguage, parsedSetLang.RawType);
            Assert.Equal("es", parsedSetLang.Language);

            string reqExportJson = FastJsonSerializer.SerializeRequestHtmlExport(sequence: 105, sentAtUnixMs: 1700000000500.0);
            Assert.True(FastJsonSerializer.TryDeserialize(reqExportJson, out IncomingMessage parsedReqExport));
            Assert.Equal(IpcMessageTypes.RequestHtmlExport, parsedReqExport.RawType);

            Assert.True(FastJsonSerializer.TryDeserialize("{\"type\":\"PREVIEW_SCROLLED\",\"payload\":{\"line\":73,\"ratio\":0.425}}", out IncomingMessage parsedIncomingScroll));
            Assert.Equal(IncomingMessageKind.PreviewScrolled, parsedIncomingScroll.Kind);
            Assert.True(parsedIncomingScroll.HasLine);
            Assert.Equal(73L, parsedIncomingScroll.Line);

            Assert.True(FastJsonSerializer.TryDeserialize("{\"type\":\"OPEN_EXTERNAL_LINK\",\"payload\":{\"url\":\"https://github.com/notepad-plus-plus/notepad-plus-plus\"}}", out IncomingMessage parsedLink));
            Assert.Equal(IncomingMessageKind.OpenExternalLink, parsedLink.Kind);
            Assert.Equal("https://github.com/notepad-plus-plus/notepad-plus-plus", parsedLink.Url);

            Assert.True(FastJsonSerializer.TryDeserialize("{\"type\":\"HTML_EXPORT_READY\",\"payload\":{\"html\":\"<!DOCTYPE html><html><body><h1>Export</h1></body></html>\"}}", out IncomingMessage parsedHtmlExport));
            Assert.Equal(IncomingMessageKind.HtmlExportReady, parsedHtmlExport.Kind);
            Assert.Equal("<!DOCTYPE html><html><body><h1>Export</h1></body></html>", parsedHtmlExport.Html);
        }

        [Fact]
        public void ExtremeCharacterEscapingRoundTrip()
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
            var metadata = new DocumentMetadata(IntPtr.Zero, @"C:\Users\dev\docs\file.md", @"C:\Users\dev\docs", 10, 0, 50, 25);
            var payload = new RenderMarkdownPayload(complexMarkdown, false, metadata, "https://npp-workspace.local/", "torture_test");

            string json = FastJsonSerializer.SerializeRenderMarkdown(payload, sequence: 1, sentAtUnixMs: 1000.0);
            Assert.True(FastJsonSerializer.TryDeserialize(json, out IncomingMessage parsed));
            Assert.Equal(complexMarkdown, parsed.Markdown);
            Assert.Equal(@"C:\Users\dev\docs\file.md", parsed.FilePath);
        }

        [Fact]
        public void MassiveMarkdownPayloadOverOneMegabyte()
        {
            const string section = "## Section Heading\r\n\r\nParagraph with **bold**, *italic*, `$E = mc^2$`, and path `C:\\temp\\test.md`.\r\n\r\n```csharp\r\npublic void Execute() => Console.WriteLine(\"Hello!\");\r\n```\r\n\r\n";
            int repeatCount = (1200 * 1024) / section.Length + 1;
            var builder = new StringBuilder(section.Length * repeatCount);
            for (int i = 0; i < repeatCount; i++)
            {
                builder.Append(section);
            }

            string massiveMarkdown = builder.ToString();
            Assert.True(massiveMarkdown.Length > 1024 * 1024);

            var metadata = new DocumentMetadata(new IntPtr(99), @"D:\LargeRepo\massive.md", @"D:\LargeRepo", 4500, 4480, repeatCount * 9, 50);
            var payload = new RenderMarkdownPayload(massiveMarkdown, false, metadata, "https://npp-workspace.local/", "large_file");

            string json = FastJsonSerializer.SerializeRenderMarkdown(payload, sequence: 2, sentAtUnixMs: 2000.0);
            Assert.True(FastJsonSerializer.TryDeserialize(json, out IncomingMessage parsed));
            Assert.Equal(massiveMarkdown.Length, parsed.Markdown.Length);
            Assert.Equal(massiveMarkdown, parsed.Markdown);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("{not valid json")]
        [InlineData("{\"payload\":{}}")]
        public void RejectsMalformedJsonSafely(string rawJson)
        {
            Assert.False(FastJsonSerializer.TryDeserialize(rawJson, out _));
        }

        [Fact]
        public void ParsesFlatJsonObjectsAndSkipsNestedValues()
        {
            const string json = "{\"str\":\"Line1\\r\\nLine2\",\"num\":1.5,\"flag\":true,\"empty\":null,\"nested\":{\"ignored\":123},\"arr\":[1,2]}";
            Assert.True(FastJsonSerializer.TryParseFlatObject(json, out Dictionary<string, JsonPrimitiveValue> entries));
            Assert.Equal("Line1\r\nLine2", entries["str"].StringValue);
            Assert.Equal(1.5, entries["num"].NumberValue, precision: 5);
            Assert.True(entries["flag"].BoolValue);
            Assert.Equal(JsonPrimitiveKind.Null, entries["empty"].Kind);
            Assert.False(entries.ContainsKey("nested"));
            Assert.False(entries.ContainsKey("arr"));
        }
    }
}
