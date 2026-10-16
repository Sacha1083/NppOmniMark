using System;
using System.Globalization;
using System.IO;
using System.Text;
using NppOmniMark.Core.Diagnostics;
using NppOmniMark.Core.Models;

namespace NppOmniMark.Core.Configuration
{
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

        private double _zoomFactor = 1.0;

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
        /// Gets the absolute file path where this settings instance is persisted, or empty if in-memory only.
        /// </summary>
        public string SettingsFilePath { get; set; } = string.Empty;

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

            var sb = new StringBuilder(256);
            sb.Append("{\n");
            sb.Append("  \"syncScrollEnabled\": ").Append(settings.SyncScrollEnabled ? "true" : "false").Append(",\n");
            sb.Append("  \"hudVisible\": ").Append(settings.HudVisible ? "true" : "false").Append(",\n");
            sb.Append("  \"autoOpenOnMarkdownFiles\": ").Append(settings.AutoOpenOnMarkdownFiles ? "true" : "false").Append(",\n");
            sb.Append("  \"zoomFactor\": ").Append(settings.ZoomFactor.ToString("0.####", CultureInfo.InvariantCulture)).Append("\n");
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

            if (TryExtractDouble(json, "zoomFactor", out double zoom))
                settings.ZoomFactor = zoom;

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
