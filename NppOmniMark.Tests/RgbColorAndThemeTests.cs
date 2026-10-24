using System;
using System.Globalization;
using System.IO;
using NppOmniMark.Core.Configuration;
using NppOmniMark.Core.Models;

namespace NppOmniMark.Tests
{
    /// <summary>
    /// Unit tests verifying Win32 <c>COLORREF</c> (<c>0x00BBGGRR</c>) conversions, CSS hex formatting,
    /// ITU-R BT.601 relative luminance calculation, <see cref="EditorTheme"/> snapshots, and
    /// <see cref="PluginSettings"/> persistence.
    /// </summary>
    public static class RgbColorAndThemeTests
    {
        /// <summary>
        /// Verifies exact conversion from Win32 COLORREF (0x00BBGGRR) to (R, G, B) components and #RRGGBB hex strings.
        /// </summary>
        public static void ConvertsWin32ColorRefToRgbAndHex()
        {
            // Win32 COLORREF layout is 0x00BBGGRR:
            // R = 0x1E (30), G = 0x5A (90), B = 0xC8 (200) -> COLORREF = 0x00C85A1E
            int colorRef = 0x00C85A1E;
            RgbColor color = RgbColor.FromColorRef(colorRef);

            TestAssert.AreEqual((byte)0x1E, color.R, "Red channel");
            TestAssert.AreEqual((byte)0x5A, color.G, "Green channel");
            TestAssert.AreEqual((byte)0xC8, color.B, "Blue channel");
            TestAssert.AreEqual("#1E5AC8", color.ToHex(), "CSS Hex representation");
            TestAssert.AreEqual("#1E5AC8", color.ToString(), "ToString Hex representation");

            // Pure Red in COLORREF: 0x000000FF -> #FF0000
            TestAssert.AreEqual("#FF0000", RgbColor.FromColorRef(0x000000FF).ToHex(), "Pure Red COLORREF");
            // Pure Green in COLORREF: 0x0000FF00 -> #00FF00
            TestAssert.AreEqual("#00FF00", RgbColor.FromColorRef(0x0000FF00).ToHex(), "Pure Green COLORREF");
            // Pure Blue in COLORREF: 0x00FF0000 -> #0000FF
            TestAssert.AreEqual("#0000FF", RgbColor.FromColorRef(0x00FF0000).ToHex(), "Pure Blue COLORREF");
        }

        /// <summary>
        /// Verifies packed 0xRRGGBB conversion, value equality, and relative luminance (IsDark inference).
        /// </summary>
        public static void ComputesRelativeLuminanceAndEquality()
        {
            RgbColor darkBg = RgbColor.FromRgb(0x1E1E1E);
            RgbColor lightBg = RgbColor.FromRgb(0xFFFFFF);
            RgbColor pureBlack = new RgbColor(0, 0, 0);

            TestAssert.AreApproximatelyEqual(0.0, pureBlack.Luminance, 0.001, "Black luminance");
            TestAssert.AreApproximatelyEqual(255.0, lightBg.Luminance, 0.001, "White luminance");
            TestAssert.IsTrue(darkBg.Luminance < 128.0, "Dark background (#1E1E1E) luminance must be < 128");
            TestAssert.IsTrue(lightBg.Luminance >= 128.0, "Light background (#FFFFFF) luminance must be >= 128");

            RgbColor duplicate = new RgbColor(0x1E, 0x1E, 0x1E);
            TestAssert.IsTrue(darkBg.Equals(duplicate), "Value equality for identical RGB components");
            TestAssert.AreEqual(darkBg.GetHashCode(), duplicate.GetHashCode(), "Hash code equality");
        }

        /// <summary>
        /// Verifies <see cref="PluginSettings"/> JSON round-trip and disk persistence in a temporary folder.
        /// </summary>
        public static void PersistsAndRestoresPluginSettings()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "NppOmniMarkTests_" + Guid.NewGuid().ToString("N"));
            try
            {
                var defaultSettings = new PluginSettings();
                TestAssert.AreEqual(true, defaultSettings.HardwareAccelerationEnabled, "HardwareAccelerationEnabled defaults to true");
                TestAssert.AreEqual(AppLanguage.Auto, defaultSettings.Language, "Language defaults to Auto");

                // Verify automatic and explicit language resolution
                TestAssert.AreEqual(true, Localization.IsSpanish(AppLanguage.Auto, new CultureInfo("es-ES")), "Auto with es-ES resolves to Spanish");
                TestAssert.AreEqual(false, Localization.IsSpanish(AppLanguage.Auto, new CultureInfo("en-US")), "Auto with en-US resolves to English");
                TestAssert.AreEqual(false, Localization.IsSpanish(AppLanguage.Auto, new CultureInfo("fr-FR")), "Auto with fr-FR is French, not Spanish");
                TestAssert.AreEqual("fr", Localization.GetEffectiveLanguageCode(AppLanguage.Auto, new CultureInfo("fr-FR")), "Auto with fr-FR resolves to fr");
                TestAssert.AreEqual("de", Localization.GetEffectiveLanguageCode(AppLanguage.Auto, new CultureInfo("de-DE")), "Auto with de-DE resolves to de");
                TestAssert.AreEqual("ca", Localization.GetEffectiveLanguageCode(AppLanguage.Auto, new CultureInfo("ca-ES")), "Auto with ca-ES resolves to ca");
                TestAssert.AreEqual("it", Localization.GetEffectiveLanguageCode(AppLanguage.Auto, new CultureInfo("it-IT")), "Auto with it-IT resolves to it");
                TestAssert.AreEqual("pt", Localization.GetEffectiveLanguageCode(AppLanguage.Auto, new CultureInfo("pt-BR")), "Auto with pt-BR resolves to pt");
                TestAssert.AreEqual("zh", Localization.GetEffectiveLanguageCode(AppLanguage.Auto, new CultureInfo("zh-CN")), "Auto with zh-CN resolves to zh");
                TestAssert.AreEqual("ru", Localization.GetEffectiveLanguageCode(AppLanguage.Auto, new CultureInfo("ru-RU")), "Auto with ru-RU resolves to ru");
                TestAssert.AreEqual("ja", Localization.GetEffectiveLanguageCode(AppLanguage.Auto, new CultureInfo("ja-JP")), "Auto with ja-JP resolves to ja");
                TestAssert.AreEqual("ko", Localization.GetEffectiveLanguageCode(AppLanguage.Auto, new CultureInfo("ko-KR")), "Auto with ko-KR resolves to ko");
                TestAssert.AreEqual(true, Localization.IsSpanish(AppLanguage.Spanish, new CultureInfo("en-US")), "Explicit Spanish overrides en-US");
                TestAssert.AreEqual(false, Localization.IsSpanish(AppLanguage.English, new CultureInfo("es-ES")), "Explicit English overrides es-ES");
                TestAssert.AreEqual("es", Localization.Get(AppLanguage.Spanish).LanguageCode, "Spanish LanguageCode");
                TestAssert.AreEqual("en", Localization.Get(AppLanguage.English).LanguageCode, "English LanguageCode");
                TestAssert.AreEqual("va", Localization.Get(AppLanguage.Valencian).LanguageCode, "Valencian LanguageCode");
                TestAssert.AreEqual("fr", Localization.Get(AppLanguage.French).LanguageCode, "French LanguageCode");
                TestAssert.AreEqual("de", Localization.Get(AppLanguage.German).LanguageCode, "German LanguageCode");
                TestAssert.AreEqual("ca", Localization.Get(AppLanguage.Catalan).LanguageCode, "Catalan LanguageCode");
                TestAssert.AreEqual("it", Localization.Get(AppLanguage.Italian).LanguageCode, "Italian LanguageCode");
                TestAssert.AreEqual("pt", Localization.Get(AppLanguage.Portuguese).LanguageCode, "Portuguese LanguageCode");
                TestAssert.AreEqual("zh", Localization.Get(AppLanguage.SimplifiedChinese).LanguageCode, "Simplified Chinese LanguageCode");
                TestAssert.AreEqual("ru", Localization.Get(AppLanguage.Russian).LanguageCode, "Russian LanguageCode");
                TestAssert.AreEqual("ja", Localization.Get(AppLanguage.Japanese).LanguageCode, "Japanese LanguageCode");
                TestAssert.AreEqual("ko", Localization.Get(AppLanguage.Korean).LanguageCode, "Korean LanguageCode");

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
                bool saved = settings.SaveToFile(settingsPath);
                TestAssert.IsTrue(saved, "SaveToFile should return true");
                TestAssert.IsTrue(File.Exists(settingsPath), "settings.json file should exist on disk");

                PluginSettings loaded = PluginSettings.Load(tempDir);
                TestAssert.AreEqual(false, loaded.SyncScrollEnabled, "SyncScrollEnabled");
                TestAssert.AreEqual(false, loaded.HudVisible, "HudVisible");
                TestAssert.AreEqual(true, loaded.AutoOpenOnMarkdownFiles, "AutoOpenOnMarkdownFiles");
                TestAssert.AreEqual(false, loaded.HardwareAccelerationEnabled, "HardwareAccelerationEnabled");
                TestAssert.AreEqual(AppLanguage.English, loaded.Language, "Language");
                TestAssert.AreApproximatelyEqual(1.35, loaded.ZoomFactor, 0.0001, "ZoomFactor");
                TestAssert.AreEqual(PdfPageSize.A4, loaded.PdfPageSize, "PdfPageSize");
                TestAssert.AreEqual(PdfPageOrientation.Landscape, loaded.PdfOrientation, "PdfOrientation");
                TestAssert.AreEqual(PdfMarginPreset.Custom, loaded.PdfMarginPreset, "PdfMarginPreset");
                TestAssert.AreApproximatelyEqual(12.5, loaded.PdfMarginTopMm, 0.001, "PdfMarginTopMm");
                TestAssert.AreApproximatelyEqual(15.0, loaded.PdfMarginBottomMm, 0.001, "PdfMarginBottomMm");
                TestAssert.AreApproximatelyEqual(8.0, loaded.PdfMarginLeftMm, 0.001, "PdfMarginLeftMm");
                TestAssert.AreApproximatelyEqual(8.0, loaded.PdfMarginRightMm, 0.001, "PdfMarginRightMm");
                TestAssert.AreEqual(false, loaded.PdfPrintBackgrounds, "PdfPrintBackgrounds");
                TestAssert.AreEqual(true, loaded.PdfPrintHeaderAndFooter, "PdfPrintHeaderAndFooter");

                loaded.GetPageDimensionsInInches(out double pageW, out double pageH);
                TestAssert.AreApproximatelyEqual(210.0 / 25.4, pageW, 0.001, "A4 width in inches");
                TestAssert.AreApproximatelyEqual(297.0 / 25.4, pageH, 0.001, "A4 height in inches");

                loaded.GetEffectiveMarginsInInches(out double topIn, out double bottomIn, out double leftIn, out double rightIn);
                TestAssert.AreApproximatelyEqual(12.5 / 25.4, topIn, 0.001, "Custom top margin in inches");
                TestAssert.AreApproximatelyEqual(15.0 / 25.4, bottomIn, 0.001, "Custom bottom margin in inches");
                TestAssert.AreApproximatelyEqual(8.0 / 25.4, leftIn, 0.001, "Custom left margin in inches");
                TestAssert.AreApproximatelyEqual(8.0 / 25.4, rightIn, 0.001, "Custom right margin in inches");

                // Verify zoom clamping
                loaded.ZoomFactor = 99.0;
                TestAssert.AreApproximatelyEqual(PluginSettings.MaxZoomFactor, loaded.ZoomFactor, 0.0001, "Max zoom clamp");
                loaded.ZoomFactor = 0.01;
                TestAssert.AreApproximatelyEqual(PluginSettings.MinZoomFactor, loaded.ZoomFactor, 0.0001, "Min zoom clamp");
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    try { Directory.Delete(tempDir, recursive: true); } catch { }
                }
            }
        }
    }
}
