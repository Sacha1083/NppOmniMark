using System;
using System.Globalization;
using System.IO;
using System.Text;
using NppOmniMark.Core.Diagnostics;
using NppOmniMark.Core.Models;

namespace NppOmniMark.Core.Configuration
{
    /// <summary>
    /// Standard paper sizes supported for PDF export.
    /// </summary>
    public enum PdfPageSize
    {
        /// <summary>ISO A4 (210 × 297 mm / 8.27 × 11.69 in).</summary>
        A4 = 0,

        /// <summary>US Letter (215.9 × 279.4 mm / 8.5 × 11.0 in).</summary>
        Letter = 1,

        /// <summary>US Legal (215.9 × 355.6 mm / 8.5 × 14.0 in).</summary>
        Legal = 2,

        /// <summary>ISO A3 (297 × 420 mm / 11.69 × 16.54 in).</summary>
        A3 = 3,

        /// <summary>ISO A5 (148 × 210 mm / 5.83 × 8.27 in).</summary>
        A5 = 4
    }

    /// <summary>
    /// Page orientation for PDF export.
    /// </summary>
    public enum PdfPageOrientation
    {
        /// <summary>Portrait (vertical) orientation.</summary>
        Portrait = 0,

        /// <summary>Landscape (horizontal) orientation.</summary>
        Landscape = 1
    }

    /// <summary>
    /// Margin preset options for PDF export.
    /// </summary>
    public enum PdfMarginPreset
    {
        /// <summary>Standard margins (10 mm / ~0.39 in on all sides).</summary>
        Standard = 0,

        /// <summary>Narrow margins (5 mm / ~0.20 in on all sides).</summary>
        Narrow = 1,

        /// <summary>Wide margins (20 mm / ~0.79 in on all sides).</summary>
        Wide = 2,

        /// <summary>No margins (0 mm on all sides).</summary>
        None = 3,

        /// <summary>User-defined custom margins in millimeters.</summary>
        Custom = 4
    }

    /// <summary>
    /// Represents persistent user preferences for the NppOmniMark plugin stored in
    /// <c>%APPDATA%\Notepad++\plugins\config\NppOmniMark\settings.json</c>.
    /// Uses zero-dependency JSON serialization and deserialization.
    /// </summary>
    public sealed class PluginSettings
    {
        /// <summary>Default minimum allowed WebView2 zoom factor.</summary>
        public const double MinZoomFactor = 0.25;

        /// <summary>Default maximum allowed WebView2 zoom factor.</summary>
        public const double MaxZoomFactor = 4.0;

        /// <summary>Minimum allowed PDF margin in millimeters.</summary>
        public const double MinMarginMm = 0.0;

        /// <summary>Maximum allowed PDF margin in millimeters.</summary>
        public const double MaxMarginMm = 50.0;

        /// <summary>Millimeters per inch conversion constant.</summary>
        public const double MillimetersPerInch = 25.4;

        private double _zoomFactor = 1.0;
        private double _pdfMarginTopMm = 10.0;
        private double _pdfMarginBottomMm = 10.0;
        private double _pdfMarginLeftMm = 10.0;
        private double _pdfMarginRightMm = 10.0;

        /// <summary>
        /// Gets or sets a value indicating whether bidirectional scroll synchronization
        /// between Scintilla and the WebView2 preview is enabled. Defaults to <c>true</c>.
        /// </summary>
        public bool SyncScrollEnabled { get; set; } = true;

        /// <summary>
        /// Gets or sets a value indicating whether the top diagnostic telemetry HUD bar
        /// is expanded in the preview panel. Defaults to <c>true</c>.
        /// </summary>
        public bool HudVisible { get; set; } = true;

        /// <summary>
        /// Gets or sets a value indicating whether the preview docking panel should open
        /// automatically whenever a Markdown buffer (<c>.md</c>, <c>.markdown</c>, <c>.mdown</c>) is activated.
        /// Defaults to <c>false</c>.
        /// </summary>
        public bool AutoOpenOnMarkdownFiles { get; set; } = false;

        /// <summary>
        /// Gets or sets a value indicating whether GPU hardware acceleration is enabled for the WebView2 runtime.
        /// When <c>false</c>, passes <c>--disable-gpu</c> to Chromium during environment creation.
        /// Defaults to <c>true</c>.
        /// </summary>
        public bool HardwareAccelerationEnabled { get; set; } = true;

        /// <summary>
        /// Gets or sets the UI display language preference.
        /// Defaults to <see cref="AppLanguage.Auto"/> (automatic system UI culture detection).
        /// </summary>
        public AppLanguage Language { get; set; } = AppLanguage.Auto;

        /// <summary>
        /// Gets or sets the WebView2 zoom factor, clamped to the range [<see cref="MinZoomFactor"/>, <see cref="MaxZoomFactor"/>].
        /// Defaults to <c>1.0</c>.
        /// </summary>
        public double ZoomFactor
        {
            get => _zoomFactor;
            set
            {
                if (double.IsNaN(value) || double.IsInfinity(value))
                {
                    _zoomFactor = 1.0;
                }
                else if (value < MinZoomFactor)
                {
                    _zoomFactor = MinZoomFactor;
                }
                else if (value > MaxZoomFactor)
                {
                    _zoomFactor = MaxZoomFactor;
                }
                else
                {
                    _zoomFactor = value;
                }
            }
        }

        /// <summary>
        /// Gets or sets the preferred paper size for PDF exports. Defaults to <see cref="PdfPageSize.A4"/>.
        /// </summary>
        public PdfPageSize PdfPageSize { get; set; } = PdfPageSize.A4;

        /// <summary>
        /// Gets or sets the preferred page orientation for PDF exports. Defaults to <see cref="PdfPageOrientation.Portrait"/>.
        /// </summary>
        public PdfPageOrientation PdfOrientation { get; set; } = PdfPageOrientation.Portrait;

        /// <summary>
        /// Gets or sets the preferred margin preset for PDF exports. Defaults to <see cref="PdfMarginPreset.Standard"/> (10 mm).
        /// </summary>
        public PdfMarginPreset PdfMarginPreset { get; set; } = PdfMarginPreset.Standard;

        /// <summary>
        /// Gets or sets the top PDF margin in millimeters (clamped to [0, 50]). Defaults to <c>10.0</c>.
        /// </summary>
        public double PdfMarginTopMm
        {
            get => _pdfMarginTopMm;
            set => _pdfMarginTopMm = ClampMarginMm(value);
        }

        /// <summary>
        /// Gets or sets the bottom PDF margin in millimeters (clamped to [0, 50]). Defaults to <c>10.0</c>.
        /// </summary>
        public double PdfMarginBottomMm
        {
            get => _pdfMarginBottomMm;
            set => _pdfMarginBottomMm = ClampMarginMm(value);
        }

        /// <summary>
        /// Gets or sets the left PDF margin in millimeters (clamped to [0, 50]). Defaults to <c>10.0</c>.
        /// </summary>
        public double PdfMarginLeftMm
        {
            get => _pdfMarginLeftMm;
            set => _pdfMarginLeftMm = ClampMarginMm(value);
        }

        /// <summary>
        /// Gets or sets the right PDF margin in millimeters (clamped to [0, 50]). Defaults to <c>10.0</c>.
        /// </summary>
        public double PdfMarginRightMm
        {
            get => _pdfMarginRightMm;
            set => _pdfMarginRightMm = ClampMarginMm(value);
        }

        /// <summary>
        /// Gets or sets a value indicating whether background colors and graphics are included in PDF exports.
        /// Defaults to <c>true</c>.
        /// </summary>
        public bool PdfPrintBackgrounds { get; set; } = true;

        /// <summary>
        /// Gets or sets a value indicating whether the document header and footer are included in PDF exports.
        /// Defaults to <c>false</c>.
        /// </summary>
        public bool PdfPrintHeaderAndFooter { get; set; } = false;

        /// <summary>
        /// Gets the absolute file path where this settings instance is persisted, or empty if in-memory only.
        /// </summary>
        public string SettingsFilePath { get; set; } = string.Empty;

        /// <summary>
        /// Returns the uniform margin in millimeters for a given non-custom <see cref="PdfMarginPreset"/>.
        /// </summary>
        public static double GetPresetMarginMillimeters(PdfMarginPreset preset)
        {
            switch (preset)
            {
                case PdfMarginPreset.Narrow:
                    return 5.0;
                case PdfMarginPreset.Wide:
                    return 20.0;
                case PdfMarginPreset.None:
                    return 0.0;
                case PdfMarginPreset.Standard:
                default:
                    return 10.0;
            }
        }

        /// <summary>
        /// Resolves the page width and height in inches for <see cref="PdfPageSize"/>.
        /// </summary>
        public void GetPageDimensionsInInches(out double widthInches, out double heightInches)
        {
            switch (PdfPageSize)
            {
                case PdfPageSize.Letter:
                    widthInches = 8.5;
                    heightInches = 11.0;
                    break;
                case PdfPageSize.Legal:
                    widthInches = 8.5;
                    heightInches = 14.0;
                    break;
                case PdfPageSize.A3:
                    widthInches = 297.0 / MillimetersPerInch;
                    heightInches = 420.0 / MillimetersPerInch;
                    break;
                case PdfPageSize.A5:
                    widthInches = 148.0 / MillimetersPerInch;
                    heightInches = 210.0 / MillimetersPerInch;
                    break;
                case PdfPageSize.A4:
                default:
                    widthInches = 210.0 / MillimetersPerInch;
                    heightInches = 297.0 / MillimetersPerInch;
                    break;
            }
        }

        /// <summary>
        /// Resolves the effective top, bottom, left, and right PDF margins in inches based on <see cref="PdfMarginPreset"/>.
        /// </summary>
        public void GetEffectiveMarginsInInches(
            out double topInches,
            out double bottomInches,
            out double leftInches,
            out double rightInches)
        {
            if (PdfMarginPreset == PdfMarginPreset.Custom)
            {
                topInches = PdfMarginTopMm / MillimetersPerInch;
                bottomInches = PdfMarginBottomMm / MillimetersPerInch;
                leftInches = PdfMarginLeftMm / MillimetersPerInch;
                rightInches = PdfMarginRightMm / MillimetersPerInch;
                return;
            }

            double uniformInches = GetPresetMarginMillimeters(PdfMarginPreset) / MillimetersPerInch;
            topInches = uniformInches;
            bottomInches = uniformInches;
            leftInches = uniformInches;
            rightInches = uniformInches;
        }

        private static double ClampMarginMm(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                return 10.0;
            if (value < MinMarginMm)
                return MinMarginMm;
            if (value > MaxMarginMm)
                return MaxMarginMm;
            return value;
        }

        /// <summary>
        /// Determines whether the specified file path has a recognized Markdown file extension
        /// (<c>.md</c>, <c>.markdown</c>, <c>.mdown</c>, <c>.mkd</c>, <c>.mkdn</c>).
        /// </summary>
        /// <param name="filePath">Path or filename of the active buffer.</param>
        /// <returns><c>true</c> if the path ends with a Markdown extension; otherwise <c>false</c>.</returns>
        public static bool IsMarkdownFilePath(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                return false;

            string ext;
            try
            {
                ext = Path.GetExtension(filePath);
            }
            catch (ArgumentException)
            {
                return false;
            }

            if (string.IsNullOrEmpty(ext))
                return false;

            return string.Equals(ext, ".md", StringComparison.OrdinalIgnoreCase)
                || string.Equals(ext, ".markdown", StringComparison.OrdinalIgnoreCase)
                || string.Equals(ext, ".mdown", StringComparison.OrdinalIgnoreCase)
                || string.Equals(ext, ".mkd", StringComparison.OrdinalIgnoreCase)
                || string.Equals(ext, ".mkdn", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Resolves the canonical path to <c>settings.json</c> inside the Notepad++ plugins config directory.
        /// </summary>
        /// <param name="pluginsConfigDir">Directory returned by <c>NPPM_GETPLUGINSCONFIGDIR</c>, or null/empty to use <c>%APPDATA%</c>.</param>
        public static string ResolveSettingsFilePath(string pluginsConfigDir)
        {
            string baseDir = pluginsConfigDir;
            if (string.IsNullOrWhiteSpace(baseDir))
            {
                baseDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Notepad++",
                    "plugins",
                    "config");
            }

            return Path.Combine(baseDir, "NppOmniMark", "settings.json");
        }

        /// <summary>
        /// Loads user settings from <c>settings.json</c> inside the specified plugins configuration directory.
        /// Returns default settings if the file does not exist or cannot be parsed.
        /// </summary>
        /// <param name="pluginsConfigDir">Notepad++ plugins configuration directory.</param>
        public static PluginSettings Load(string pluginsConfigDir)
        {
            string filePath = ResolveSettingsFilePath(pluginsConfigDir);
            return LoadFromFile(filePath);
        }

        /// <summary>
        /// Loads user settings from an explicit file path.
        /// </summary>
        /// <param name="filePath">Full path to <c>settings.json</c>.</param>
        public static PluginSettings LoadFromFile(string filePath)
        {
            var settings = new PluginSettings
            {
                SettingsFilePath = filePath ?? string.Empty
            };

            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
                return settings;

            try
            {
                string json = File.ReadAllText(filePath, Encoding.UTF8);
                if (TryDeserialize(json, out PluginSettings parsed))
                {
                    parsed.SettingsFilePath = filePath;
                    return parsed;
                }
            }
            catch (Exception ex)
            {
                PluginLog.Warn("Failed to load PluginSettings from " + filePath + ": " + ex.Message);
            }

            return settings;
        }

        /// <summary>
        /// Persists the current settings to <see cref="SettingsFilePath"/> using UTF-8 encoding.
        /// </summary>
        public bool Save()
        {
            return SaveToFile(SettingsFilePath);
        }

        /// <summary>
        /// Persists the current settings to the specified <paramref name="filePath"/>.
        /// </summary>
        public bool SaveToFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                return false;

            try
            {
                string dir = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string json = Serialize(this);
                File.WriteAllText(filePath, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
                SettingsFilePath = filePath;
                return true;
            }
            catch (Exception ex)
            {
                PluginLog.Error("PluginSettings.SaveToFile(" + filePath + ")", ex);
                return false;
            }
        }

        /// <summary>
        /// Serializes a <see cref="PluginSettings"/> instance into a formatted JSON string.
        /// </summary>
        public static string Serialize(PluginSettings settings)
        {
            if (settings == null)
                throw new ArgumentNullException(nameof(settings));

            var sb = new StringBuilder(512);
            sb.Append("{\n");
            sb.Append("  \"syncScrollEnabled\": ").Append(settings.SyncScrollEnabled ? "true" : "false").Append(",\n");
            sb.Append("  \"hudVisible\": ").Append(settings.HudVisible ? "true" : "false").Append(",\n");
            sb.Append("  \"autoOpenOnMarkdownFiles\": ").Append(settings.AutoOpenOnMarkdownFiles ? "true" : "false").Append(",\n");
            sb.Append("  \"hardwareAccelerationEnabled\": ").Append(settings.HardwareAccelerationEnabled ? "true" : "false").Append(",\n");
            sb.Append("  \"language\": \"").Append(settings.Language.ToString()).Append("\",\n");
            sb.Append("  \"zoomFactor\": ").Append(settings.ZoomFactor.ToString("0.####", CultureInfo.InvariantCulture)).Append(",\n");
            sb.Append("  \"pdfPageSize\": \"").Append(settings.PdfPageSize.ToString()).Append("\",\n");
            sb.Append("  \"pdfOrientation\": \"").Append(settings.PdfOrientation.ToString()).Append("\",\n");
            sb.Append("  \"pdfMarginPreset\": \"").Append(settings.PdfMarginPreset.ToString()).Append("\",\n");
            sb.Append("  \"pdfMarginTopMm\": ").Append(settings.PdfMarginTopMm.ToString("0.##", CultureInfo.InvariantCulture)).Append(",\n");
            sb.Append("  \"pdfMarginBottomMm\": ").Append(settings.PdfMarginBottomMm.ToString("0.##", CultureInfo.InvariantCulture)).Append(",\n");
            sb.Append("  \"pdfMarginLeftMm\": ").Append(settings.PdfMarginLeftMm.ToString("0.##", CultureInfo.InvariantCulture)).Append(",\n");
            sb.Append("  \"pdfMarginRightMm\": ").Append(settings.PdfMarginRightMm.ToString("0.##", CultureInfo.InvariantCulture)).Append(",\n");
            sb.Append("  \"pdfPrintBackgrounds\": ").Append(settings.PdfPrintBackgrounds ? "true" : "false").Append(",\n");
            sb.Append("  \"pdfPrintHeaderAndFooter\": ").Append(settings.PdfPrintHeaderAndFooter ? "true" : "false").Append("\n");
            sb.Append("}");
            return sb.ToString();
        }

        /// <summary>
        /// Attempts to deserialize a <see cref="PluginSettings"/> instance from a JSON string.
        /// Missing properties retain their default values.
        /// </summary>
        public static bool TryDeserialize(string json, out PluginSettings settings)
        {
            settings = new PluginSettings();
            if (string.IsNullOrWhiteSpace(json))
                return false;

            int braceStart = json.IndexOf('{');
            int braceEnd = json.LastIndexOf('}');
            if (braceStart < 0 || braceEnd <= braceStart)
                return false;

            if (TryExtractBoolean(json, "syncScrollEnabled", out bool syncScroll))
                settings.SyncScrollEnabled = syncScroll;

            if (TryExtractBoolean(json, "hudVisible", out bool hudVisible))
                settings.HudVisible = hudVisible;

            if (TryExtractBoolean(json, "autoOpenOnMarkdownFiles", out bool autoOpen))
                settings.AutoOpenOnMarkdownFiles = autoOpen;

            if (TryExtractBoolean(json, "hardwareAccelerationEnabled", out bool hwAccel))
                settings.HardwareAccelerationEnabled = hwAccel;

            if (TryExtractString(json, "language", out string languageStr) &&
                TryParseLanguage(languageStr, out AppLanguage parsedLanguage))
            {
                settings.Language = parsedLanguage;
            }

            if (TryExtractDouble(json, "zoomFactor", out double zoom))
                settings.ZoomFactor = zoom;

            if (TryExtractString(json, "pdfPageSize", out string pageSizeStr) &&
                Enum.TryParse(pageSizeStr, ignoreCase: true, out PdfPageSize pageSize))
            {
                settings.PdfPageSize = pageSize;
            }

            if (TryExtractString(json, "pdfOrientation", out string orientationStr) &&
                Enum.TryParse(orientationStr, ignoreCase: true, out PdfPageOrientation orientation))
            {
                settings.PdfOrientation = orientation;
            }

            if (TryExtractString(json, "pdfMarginPreset", out string presetStr) &&
                Enum.TryParse(presetStr, ignoreCase: true, out PdfMarginPreset marginPreset))
            {
                settings.PdfMarginPreset = marginPreset;
            }

            if (TryExtractDouble(json, "pdfMarginTopMm", out double topMm))
                settings.PdfMarginTopMm = topMm;

            if (TryExtractDouble(json, "pdfMarginBottomMm", out double bottomMm))
                settings.PdfMarginBottomMm = bottomMm;

            if (TryExtractDouble(json, "pdfMarginLeftMm", out double leftMm))
                settings.PdfMarginLeftMm = leftMm;

            if (TryExtractDouble(json, "pdfMarginRightMm", out double rightMm))
                settings.PdfMarginRightMm = rightMm;

            if (TryExtractBoolean(json, "pdfPrintBackgrounds", out bool printBg))
                settings.PdfPrintBackgrounds = printBg;

            if (TryExtractBoolean(json, "pdfPrintHeaderAndFooter", out bool printHf))
                settings.PdfPrintHeaderAndFooter = printHf;

            return true;
        }

        private static bool TryParseLanguage(string raw, out AppLanguage language)
        {
            language = AppLanguage.Auto;
            if (string.IsNullOrWhiteSpace(raw))
                return false;

            string trimmed = raw.Trim();
            if (Enum.TryParse(trimmed, ignoreCase: true, out AppLanguage parsedEnum) &&
                Enum.IsDefined(typeof(AppLanguage), parsedEnum))
            {
                language = parsedEnum;
                return true;
            }

            if (trimmed.StartsWith("es", StringComparison.OrdinalIgnoreCase))
            {
                language = AppLanguage.Spanish;
                return true;
            }

            if (trimmed.StartsWith("en", StringComparison.OrdinalIgnoreCase))
            {
                language = AppLanguage.English;
                return true;
            }

            if (trimmed.StartsWith("va", StringComparison.OrdinalIgnoreCase) ||
                trimmed.IndexOf("valenc", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                language = AppLanguage.Valencian;
                return true;
            }

            if (trimmed.StartsWith("fr", StringComparison.OrdinalIgnoreCase))
            {
                language = AppLanguage.French;
                return true;
            }

            if (trimmed.StartsWith("de", StringComparison.OrdinalIgnoreCase))
            {
                language = AppLanguage.German;
                return true;
            }

            if (trimmed.StartsWith("ca", StringComparison.OrdinalIgnoreCase))
            {
                language = AppLanguage.Catalan;
                return true;
            }

            if (trimmed.StartsWith("it", StringComparison.OrdinalIgnoreCase))
            {
                language = AppLanguage.Italian;
                return true;
            }

            if (trimmed.StartsWith("pt", StringComparison.OrdinalIgnoreCase))
            {
                language = AppLanguage.Portuguese;
                return true;
            }

            if (trimmed.StartsWith("zh", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("cn", StringComparison.OrdinalIgnoreCase))
            {
                language = AppLanguage.SimplifiedChinese;
                return true;
            }

            if (trimmed.StartsWith("ru", StringComparison.OrdinalIgnoreCase))
            {
                language = AppLanguage.Russian;
                return true;
            }

            if (trimmed.StartsWith("ja", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("jp", StringComparison.OrdinalIgnoreCase))
            {
                language = AppLanguage.Japanese;
                return true;
            }

            if (trimmed.StartsWith("ko", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("kr", StringComparison.OrdinalIgnoreCase))
            {
                language = AppLanguage.Korean;
                return true;
            }

            return false;
        }

        private static bool TryExtractString(string json, string propertyName, out string value)
        {
            value = string.Empty;
            if (!TryLocatePropertyValue(json, propertyName, out int index))
                return false;

            if (index >= json.Length || json[index] != '"')
                return false;

            int start = index + 1;
            int end = json.IndexOf('"', start);
            if (end < 0)
                return false;

            value = json.Substring(start, end - start);
            return true;
        }

        private static bool TryExtractBoolean(string json, string propertyName, out bool value)
        {
            value = false;
            if (!TryLocatePropertyValue(json, propertyName, out int index))
                return false;

            if (string.CompareOrdinal(json, index, "true", 0, 4) == 0)
            {
                value = true;
                return true;
            }

            if (string.CompareOrdinal(json, index, "false", 0, 5) == 0)
            {
                value = false;
                return true;
            }

            return false;
        }

        private static bool TryExtractDouble(string json, string propertyName, out double value)
        {
            value = 1.0;
            if (!TryLocatePropertyValue(json, propertyName, out int index))
                return false;

            int end = index;
            while (end < json.Length)
            {
                char c = json[end];
                if ((c >= '0' && c <= '9') || c == '-' || c == '+' || c == '.' || c == 'e' || c == 'E')
                    end++;
                else
                    break;
            }

            if (end == index)
                return false;

            string token = json.Substring(index, end - index);
            return double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        private static bool TryLocatePropertyValue(string json, string propertyName, out int valueIndex)
        {
            valueIndex = -1;
            string pattern = "\"" + propertyName + "\"";
            int keyPos = json.IndexOf(pattern, StringComparison.OrdinalIgnoreCase);
            if (keyPos < 0)
                return false;

            int pos = keyPos + pattern.Length;
            while (pos < json.Length && char.IsWhiteSpace(json[pos]))
                pos++;

            if (pos >= json.Length || json[pos] != ':')
                return false;

            pos++;
            while (pos < json.Length && char.IsWhiteSpace(json[pos]))
                pos++;

            if (pos >= json.Length)
                return false;

            valueIndex = pos;
            return true;
        }
    }
}
