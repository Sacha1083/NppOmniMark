using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using NppOmniMark.Core.Diagnostics;
using NppOmniMark.Core.Serialization;

namespace NppOmniMark.Core.Configuration
{
    public enum PdfPageSize
    {
        A4 = 0,
        Letter = 1,
        Legal = 2,
        A3 = 3,
        A5 = 4
    }

    public enum PdfPageOrientation
    {
        Portrait = 0,
        Landscape = 1
    }

    public enum PdfMarginPreset
    {
        Standard = 0,
        Narrow = 1,
        Wide = 2,
        None = 3,
        Custom = 4
    }

    /// <summary>
    /// Persistent user preferences stored in settings.json inside the Notepad++ plugins config directory.
    /// </summary>
    public sealed class PluginSettings
    {
        public const double MinZoomFactor = 0.25;
        public const double MaxZoomFactor = 4.0;
        public const double MinMarginMm = 0.0;
        public const double MaxMarginMm = 50.0;
        public const double MillimetersPerInch = 25.4;

        private double _zoomFactor = 1.0;
        private double _pdfMarginTopMm = 10.0;
        private double _pdfMarginBottomMm = 10.0;
        private double _pdfMarginLeftMm = 10.0;
        private double _pdfMarginRightMm = 10.0;

        public bool SyncScrollEnabled { get; set; } = true;
        public bool HudVisible { get; set; } = true;
        public bool AutoOpenOnMarkdownFiles { get; set; } = false;
        public bool HardwareAccelerationEnabled { get; set; } = true;
        public AppLanguage Language { get; set; } = AppLanguage.Auto;

        public double ZoomFactor
        {
            get => _zoomFactor;
            set
            {
                if (double.IsNaN(value) || double.IsInfinity(value))
                    _zoomFactor = 1.0;
                else if (value < MinZoomFactor)
                    _zoomFactor = MinZoomFactor;
                else if (value > MaxZoomFactor)
                    _zoomFactor = MaxZoomFactor;
                else
                    _zoomFactor = value;
            }
        }

        public PdfPageSize PdfPageSize { get; set; } = PdfPageSize.A4;
        public PdfPageOrientation PdfOrientation { get; set; } = PdfPageOrientation.Portrait;
        public PdfMarginPreset PdfMarginPreset { get; set; } = PdfMarginPreset.Standard;

        public double PdfMarginTopMm
        {
            get => _pdfMarginTopMm;
            set => _pdfMarginTopMm = ClampMarginMm(value);
        }

        public double PdfMarginBottomMm
        {
            get => _pdfMarginBottomMm;
            set => _pdfMarginBottomMm = ClampMarginMm(value);
        }

        public double PdfMarginLeftMm
        {
            get => _pdfMarginLeftMm;
            set => _pdfMarginLeftMm = ClampMarginMm(value);
        }

        public double PdfMarginRightMm
        {
            get => _pdfMarginRightMm;
            set => _pdfMarginRightMm = ClampMarginMm(value);
        }

        public bool PdfPrintBackgrounds { get; set; } = true;
        public bool PdfPrintHeaderAndFooter { get; set; } = false;
        public string SettingsFilePath { get; set; } = string.Empty;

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

        public static PluginSettings Load(string pluginsConfigDir)
        {
            return LoadFromFile(ResolveSettingsFilePath(pluginsConfigDir));
        }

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

        public bool Save()
        {
            return SaveToFile(SettingsFilePath);
        }

        /// <summary>
        /// Saves settings atomically using a temporary file in the same directory to avoid partial writes.
        /// </summary>
        public bool SaveToFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                return false;

            string tempPath = null;
            try
            {
                string dir = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string json = Serialize(this);
                var utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
                tempPath = filePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
                File.WriteAllText(tempPath, json, utf8NoBom);

                if (File.Exists(filePath))
                {
                    try
                    {
                        File.Replace(tempPath, filePath, null);
                    }
                    catch (IOException)
                    {
                        File.Copy(tempPath, filePath, overwrite: true);
                        File.Delete(tempPath);
                    }
                }
                else
                {
                    File.Move(tempPath, filePath);
                }

                tempPath = null;
                SettingsFilePath = filePath;
                return true;
            }
            catch (Exception ex)
            {
                PluginLog.Error("PluginSettings.SaveToFile(" + filePath + ")", ex);
                return false;
            }
            finally
            {
                if (!string.IsNullOrEmpty(tempPath) && File.Exists(tempPath))
                {
                    try { File.Delete(tempPath); } catch { }
                }
            }
        }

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
        /// Parses settings using the shared RFC 8259 JSON scanner. Missing or invalid fields retain defaults.
        /// </summary>
        public static bool TryDeserialize(string json, out PluginSettings settings)
        {
            settings = new PluginSettings();
            if (!FastJsonSerializer.TryParseFlatObject(json, out Dictionary<string, JsonPrimitiveValue> entries, StringComparer.OrdinalIgnoreCase))
                return false;

            if (TryGetBool(entries, "syncScrollEnabled", out bool syncScroll))
                settings.SyncScrollEnabled = syncScroll;

            if (TryGetBool(entries, "hudVisible", out bool hudVisible))
                settings.HudVisible = hudVisible;

            if (TryGetBool(entries, "autoOpenOnMarkdownFiles", out bool autoOpen))
                settings.AutoOpenOnMarkdownFiles = autoOpen;

            if (TryGetBool(entries, "hardwareAccelerationEnabled", out bool hwAccel))
                settings.HardwareAccelerationEnabled = hwAccel;

            if (TryGetString(entries, "language", out string languageStr) &&
                TryParseLanguage(languageStr, out AppLanguage parsedLanguage))
            {
                settings.Language = parsedLanguage;
            }

            if (TryGetNumber(entries, "zoomFactor", out double zoom))
                settings.ZoomFactor = zoom;

            if (TryGetString(entries, "pdfPageSize", out string pageSizeStr) &&
                TryParseDefinedEnum(pageSizeStr, out PdfPageSize pageSize))
            {
                settings.PdfPageSize = pageSize;
            }

            if (TryGetString(entries, "pdfOrientation", out string orientationStr) &&
                TryParseDefinedEnum(orientationStr, out PdfPageOrientation orientation))
            {
                settings.PdfOrientation = orientation;
            }

            if (TryGetString(entries, "pdfMarginPreset", out string presetStr) &&
                TryParseDefinedEnum(presetStr, out PdfMarginPreset marginPreset))
            {
                settings.PdfMarginPreset = marginPreset;
            }

            if (TryGetNumber(entries, "pdfMarginTopMm", out double topMm))
                settings.PdfMarginTopMm = topMm;

            if (TryGetNumber(entries, "pdfMarginBottomMm", out double bottomMm))
                settings.PdfMarginBottomMm = bottomMm;

            if (TryGetNumber(entries, "pdfMarginLeftMm", out double leftMm))
                settings.PdfMarginLeftMm = leftMm;

            if (TryGetNumber(entries, "pdfMarginRightMm", out double rightMm))
                settings.PdfMarginRightMm = rightMm;

            if (TryGetBool(entries, "pdfPrintBackgrounds", out bool printBg))
                settings.PdfPrintBackgrounds = printBg;

            if (TryGetBool(entries, "pdfPrintHeaderAndFooter", out bool printHf))
                settings.PdfPrintHeaderAndFooter = printHf;

            return true;
        }

        private static bool TryGetBool(Dictionary<string, JsonPrimitiveValue> entries, string key, out bool value)
        {
            if (entries.TryGetValue(key, out JsonPrimitiveValue entry) && entry.Kind == JsonPrimitiveKind.Boolean)
            {
                value = entry.BoolValue;
                return true;
            }
            value = false;
            return false;
        }

        private static bool TryGetNumber(Dictionary<string, JsonPrimitiveValue> entries, string key, out double value)
        {
            if (entries.TryGetValue(key, out JsonPrimitiveValue entry) && entry.Kind == JsonPrimitiveKind.Number)
            {
                value = entry.NumberValue;
                return true;
            }
            value = 0;
            return false;
        }

        private static bool TryGetString(Dictionary<string, JsonPrimitiveValue> entries, string key, out string value)
        {
            if (entries.TryGetValue(key, out JsonPrimitiveValue entry) && entry.Kind == JsonPrimitiveKind.String)
            {
                value = entry.StringValue;
                return true;
            }
            value = string.Empty;
            return false;
        }

        private static bool TryParseDefinedEnum<TEnum>(string raw, out TEnum parsed) where TEnum : struct
        {
            parsed = default(TEnum);
            if (string.IsNullOrWhiteSpace(raw))
                return false;

            // Reject numeric strings such as "999" or "0" so settings stay readable and strictly validated.
            string trimmed = raw.Trim();
            if (char.IsDigit(trimmed[0]) || trimmed[0] == '-' || trimmed[0] == '+')
                return false;

            return Enum.TryParse(trimmed, ignoreCase: true, out parsed) &&
                   Enum.IsDefined(typeof(TEnum), parsed);
        }

        private static bool TryParseLanguage(string raw, out AppLanguage language)
        {
            language = AppLanguage.Auto;
            if (string.IsNullOrWhiteSpace(raw))
                return false;

            string trimmed = raw.Trim();
            if (TryParseDefinedEnum(trimmed, out AppLanguage parsedEnum))
            {
                language = parsedEnum;
                return true;
            }

            if (trimmed.StartsWith("es", StringComparison.OrdinalIgnoreCase)) { language = AppLanguage.Spanish; return true; }
            if (trimmed.StartsWith("en", StringComparison.OrdinalIgnoreCase)) { language = AppLanguage.English; return true; }
            if (trimmed.StartsWith("va", StringComparison.OrdinalIgnoreCase) || trimmed.IndexOf("valenc", StringComparison.OrdinalIgnoreCase) >= 0) { language = AppLanguage.Valencian; return true; }
            if (trimmed.StartsWith("fr", StringComparison.OrdinalIgnoreCase)) { language = AppLanguage.French; return true; }
            if (trimmed.StartsWith("de", StringComparison.OrdinalIgnoreCase)) { language = AppLanguage.German; return true; }
            if (trimmed.StartsWith("ca", StringComparison.OrdinalIgnoreCase)) { language = AppLanguage.Catalan; return true; }
            if (trimmed.StartsWith("it", StringComparison.OrdinalIgnoreCase)) { language = AppLanguage.Italian; return true; }
            if (trimmed.StartsWith("pt", StringComparison.OrdinalIgnoreCase)) { language = AppLanguage.Portuguese; return true; }
            if (trimmed.StartsWith("zh", StringComparison.OrdinalIgnoreCase) || trimmed.StartsWith("cn", StringComparison.OrdinalIgnoreCase)) { language = AppLanguage.SimplifiedChinese; return true; }
            if (trimmed.StartsWith("ru", StringComparison.OrdinalIgnoreCase)) { language = AppLanguage.Russian; return true; }
            if (trimmed.StartsWith("ja", StringComparison.OrdinalIgnoreCase) || trimmed.StartsWith("jp", StringComparison.OrdinalIgnoreCase)) { language = AppLanguage.Japanese; return true; }
            if (trimmed.StartsWith("ko", StringComparison.OrdinalIgnoreCase) || trimmed.StartsWith("kr", StringComparison.OrdinalIgnoreCase)) { language = AppLanguage.Korean; return true; }

            return false;
        }
    }
}
