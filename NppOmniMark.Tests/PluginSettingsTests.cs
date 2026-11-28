using System;
using System.IO;
using NppOmniMark.Core.Configuration;
using Xunit;

namespace NppOmniMark.Tests
{
    public sealed class PluginSettingsTests
    {
        [Fact]
        public void PersistsAndRestoresPluginSettingsAtomically()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "NppOmniMarkTests_" + Guid.NewGuid().ToString("N"));
            try
            {
                var defaults = new PluginSettings();
                Assert.True(defaults.HardwareAccelerationEnabled);
                Assert.Equal(AppLanguage.Auto, defaults.Language);

                var settings = new PluginSettings
                {
                    SyncScrollEnabled = false,
                    HudVisible = false,
                    AutoOpenOnMarkdownFiles = true,
                    HardwareAccelerationEnabled = false,
                    Language = AppLanguage.English,
                    ZoomFactor = 1.35,
                    PdfPageSize = PdfPageSize.A4,
                    PdfOrientation = PdfPageOrientation.Landscape,
                    PdfMarginPreset = PdfMarginPreset.Custom,
                    PdfMarginTopMm = 12.5,
                    PdfMarginBottomMm = 15.0,
                    PdfMarginLeftMm = 8.0,
                    PdfMarginRightMm = 8.0,
                    PdfPrintBackgrounds = false,
                    PdfPrintHeaderAndFooter = true
                };

                string settingsPath = PluginSettings.ResolveSettingsFilePath(tempDir);
                Assert.True(settings.SaveToFile(settingsPath));
                Assert.True(File.Exists(settingsPath));

                // Save again to test atomic overwrite and verify no temp files are left behind.
                settings.ZoomFactor = 1.5;
                Assert.True(settings.SaveToFile(settingsPath));
                Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(settingsPath), "*.tmp"));

                PluginSettings loaded = PluginSettings.Load(tempDir);
                Assert.False(loaded.SyncScrollEnabled);
                Assert.False(loaded.HudVisible);
                Assert.True(loaded.AutoOpenOnMarkdownFiles);
                Assert.False(loaded.HardwareAccelerationEnabled);
                Assert.Equal(AppLanguage.English, loaded.Language);
                Assert.Equal(1.5, loaded.ZoomFactor, precision: 4);
                Assert.Equal(PdfPageSize.A4, loaded.PdfPageSize);
                Assert.Equal(PdfPageOrientation.Landscape, loaded.PdfOrientation);
                Assert.Equal(PdfMarginPreset.Custom, loaded.PdfMarginPreset);
                Assert.Equal(12.5, loaded.PdfMarginTopMm, precision: 3);
                Assert.Equal(15.0, loaded.PdfMarginBottomMm, precision: 3);
                Assert.Equal(8.0, loaded.PdfMarginLeftMm, precision: 3);
                Assert.Equal(8.0, loaded.PdfMarginRightMm, precision: 3);
                Assert.False(loaded.PdfPrintBackgrounds);
                Assert.True(loaded.PdfPrintHeaderAndFooter);

                loaded.GetPageDimensionsInInches(out double pageW, out double pageH);
                Assert.Equal(210.0 / 25.4, pageW, precision: 3);
                Assert.Equal(297.0 / 25.4, pageH, precision: 3);

                loaded.GetEffectiveMarginsInInches(out double topIn, out double bottomIn, out double leftIn, out double rightIn);
                Assert.Equal(12.5 / 25.4, topIn, precision: 3);
                Assert.Equal(15.0 / 25.4, bottomIn, precision: 3);
                Assert.Equal(8.0 / 25.4, leftIn, precision: 3);
                Assert.Equal(8.0 / 25.4, rightIn, precision: 3);

                loaded.ZoomFactor = 99.0;
                Assert.Equal(PluginSettings.MaxZoomFactor, loaded.ZoomFactor, precision: 4);
                loaded.ZoomFactor = 0.01;
                Assert.Equal(PluginSettings.MinZoomFactor, loaded.ZoomFactor, precision: 4);
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    try { Directory.Delete(tempDir, recursive: true); } catch { }
                }
            }
        }

        [Fact]
        public void RejectsUndefinedEnumNumbersAndCorruptedJsonSafely()
        {
            Assert.False(PluginSettings.TryDeserialize("{corrupt json", out _));
            Assert.False(PluginSettings.TryDeserialize("", out _));

            const string invalidEnumsJson = "{\"pdfPageSize\":\"999\",\"pdfOrientation\":\"42\",\"pdfMarginPreset\":\"-1\",\"language\":\"99\",\"zoomFactor\":2.0}";
            Assert.True(PluginSettings.TryDeserialize(invalidEnumsJson, out PluginSettings parsed));
            Assert.Equal(PdfPageSize.A4, parsed.PdfPageSize);
            Assert.Equal(PdfPageOrientation.Portrait, parsed.PdfOrientation);
            Assert.Equal(PdfMarginPreset.Standard, parsed.PdfMarginPreset);
            Assert.Equal(AppLanguage.Auto, parsed.Language);
            Assert.Equal(2.0, parsed.ZoomFactor, precision: 4);
        }

        [Theory]
        [InlineData("README.md", true)]
        [InlineData(@"C:\docs\spec.MARKDOWN", true)]
        [InlineData("notes.mdown", true)]
        [InlineData("notes.txt", false)]
        [InlineData("", false)]
        public void DetectsMarkdownFileExtensions(string path, bool expected)
        {
            Assert.Equal(expected, PluginSettings.IsMarkdownFilePath(path));
        }
    }
}
