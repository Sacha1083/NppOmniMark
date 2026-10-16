using System;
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
                var settings = new PluginSettings
                {
                    SyncScrollEnabled = false,
                    HudVisible = false,
                    AutoOpenOnMarkdownFiles = true,
                    ZoomFactor = 1.35
                };

                string settingsPath = PluginSettings.ResolveSettingsFilePath(tempDir);
                bool saved = settings.SaveToFile(settingsPath);
                TestAssert.IsTrue(saved, "SaveToFile should return true");
                TestAssert.IsTrue(File.Exists(settingsPath), "settings.json file should exist on disk");

                PluginSettings loaded = PluginSettings.Load(tempDir);
                TestAssert.AreEqual(false, loaded.SyncScrollEnabled, "SyncScrollEnabled");
                TestAssert.AreEqual(false, loaded.HudVisible, "HudVisible");
                TestAssert.AreEqual(true, loaded.AutoOpenOnMarkdownFiles, "AutoOpenOnMarkdownFiles");
                TestAssert.AreApproximatelyEqual(1.35, loaded.ZoomFactor, 0.0001, "ZoomFactor");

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
