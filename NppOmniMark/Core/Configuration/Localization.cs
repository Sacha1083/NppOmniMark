using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using NppOmniMark.Core.Diagnostics;
using NppOmniMark.Core.Serialization;

namespace NppOmniMark.Core.Configuration
{
    public enum AppLanguage
    {
        Auto = 0,
        Spanish = 1,
        English = 2,
        Valencian = 3,
        French = 4,
        German = 5,
        Catalan = 6,
        Italian = 7,
        Portuguese = 8,
        SimplifiedChinese = 9,
        Russian = 10,
        Japanese = 11,
        Korean = 12
    }

    /// <summary>
    /// Immutable set of localized UI strings loaded from embedded JSON resources.
    /// </summary>
    public sealed class LocalizedStrings
    {
        public string LanguageCode { get; private set; }

        public string MenuTogglePreview { get; private set; }
        public string MenuSyncScroll { get; private set; }
        public string MenuExportPdf { get; private set; }
        public string MenuExportHtml { get; private set; }
        public string MenuSettings { get; private set; }
        public string MenuAbout { get; private set; }

        public string DockingPanelTitle { get; private set; }
        public string SplashLoadingTitle { get; private set; }
        public string SplashLoadingSubtitle { get; private set; }

        public string ExportPdfSaveDialogFilter { get; private set; }
        public string ExportPdfSaveDialogTitle { get; private set; }
        public string ExportHtmlSaveDialogFilter { get; private set; }
        public string ExportHtmlSaveDialogTitle { get; private set; }

        public string PdfDialogTitle { get; private set; }
        public string PdfPageFormatGroup { get; private set; }
        public string PdfPaperSizeLabel { get; private set; }
        public string PdfPaperSizeA4 { get; private set; }
        public string PdfPaperSizeLetter { get; private set; }
        public string PdfPaperSizeLegal { get; private set; }
        public string PdfPaperSizeA3 { get; private set; }
        public string PdfPaperSizeA5 { get; private set; }
        public string PdfOrientationLabel { get; private set; }
        public string PdfOrientationPortrait { get; private set; }
        public string PdfOrientationLandscape { get; private set; }
        public string PdfMarginsGroup { get; private set; }
        public string PdfMarginPresetLabel { get; private set; }
        public string PdfMarginStandard { get; private set; }
        public string PdfMarginNarrow { get; private set; }
        public string PdfMarginWide { get; private set; }
        public string PdfMarginNone { get; private set; }
        public string PdfMarginCustom { get; private set; }
        public string PdfMarginTopLabel { get; private set; }
        public string PdfMarginBottomLabel { get; private set; }
        public string PdfMarginLeftLabel { get; private set; }
        public string PdfMarginRightLabel { get; private set; }
        public string PdfAppearanceGroup { get; private set; }
        public string PdfPrintBackgroundsCheckbox { get; private set; }
        public string PdfPrintHeaderFooterCheckbox { get; private set; }
        public string PdfBrowserPrintPreviewButton { get; private set; }
        public string PdfSaveButton { get; private set; }
        public string PdfCancelButton { get; private set; }

        public string SettingsDialogTitle { get; private set; }
        public string SettingsLanguageGroup { get; private set; }
        public string SettingsLanguageLabel { get; private set; }
        public string SettingsLanguageAutoOption { get; private set; }
        public string SettingsLanguageSpanishOption { get; private set; }
        public string SettingsLanguageEnglishOption { get; private set; }
        public string SettingsLanguageValencianOption { get; private set; }
        public string SettingsLanguageFrenchOption { get; private set; }
        public string SettingsLanguageGermanOption { get; private set; }
        public string SettingsLanguageCatalanOption { get; private set; }
        public string SettingsLanguageItalianOption { get; private set; }
        public string SettingsLanguagePortugueseOption { get; private set; }
        public string SettingsLanguageSimplifiedChineseOption { get; private set; }
        public string SettingsLanguageRussianOption { get; private set; }
        public string SettingsLanguageJapaneseOption { get; private set; }
        public string SettingsLanguageKoreanOption { get; private set; }
        public string SettingsBehaviorGroup { get; private set; }
        public string SettingsAutoOpenMarkdownCheckbox { get; private set; }
        public string SettingsSyncScrollCheckbox { get; private set; }
        public string SettingsShowHudCheckbox { get; private set; }
        public string SettingsPerformanceGroup { get; private set; }
        public string SettingsHardwareAccelerationCheckbox { get; private set; }
        public string SettingsHardwareAccelerationHint { get; private set; }
        public string SettingsOpenDevToolsButton { get; private set; }
        public string SettingsSaveButton { get; private set; }
        public string SettingsCancelButton { get; private set; }

        public string AboutDialogTitle { get; private set; }
        public string AboutSubtitle { get; private set; }
        public string AboutDescription { get; private set; }
        public string AboutCloseButton { get; private set; }

        private string _hwAccelEnabledMessage;
        private string _hwAccelDisabledMessage;

        private LocalizedStrings()
        {
        }

        internal static LocalizedStrings FromMap(Dictionary<string, string> values, LocalizedStrings fallback)
        {
            return new LocalizedStrings
            {
                LanguageCode = Pick(values, "languageCode", fallback?.LanguageCode ?? "en"),
                MenuTogglePreview = Pick(values, "menuTogglePreview", fallback?.MenuTogglePreview),
                MenuSyncScroll = Pick(values, "menuSyncScroll", fallback?.MenuSyncScroll),
                MenuExportPdf = Pick(values, "menuExportPdf", fallback?.MenuExportPdf),
                MenuExportHtml = Pick(values, "menuExportHtml", fallback?.MenuExportHtml),
                MenuSettings = Pick(values, "menuSettings", fallback?.MenuSettings),
                MenuAbout = Pick(values, "menuAbout", fallback?.MenuAbout),
                DockingPanelTitle = Pick(values, "dockingPanelTitle", fallback?.DockingPanelTitle),
                SplashLoadingTitle = Pick(values, "splashLoadingTitle", fallback?.SplashLoadingTitle),
                SplashLoadingSubtitle = Pick(values, "splashLoadingSubtitle", fallback?.SplashLoadingSubtitle),
                ExportPdfSaveDialogFilter = Pick(values, "exportPdfSaveDialogFilter", fallback?.ExportPdfSaveDialogFilter),
                ExportPdfSaveDialogTitle = Pick(values, "exportPdfSaveDialogTitle", fallback?.ExportPdfSaveDialogTitle),
                ExportHtmlSaveDialogFilter = Pick(values, "exportHtmlSaveDialogFilter", fallback?.ExportHtmlSaveDialogFilter),
                ExportHtmlSaveDialogTitle = Pick(values, "exportHtmlSaveDialogTitle", fallback?.ExportHtmlSaveDialogTitle),
                PdfDialogTitle = Pick(values, "pdfDialogTitle", fallback?.PdfDialogTitle),
                PdfPageFormatGroup = Pick(values, "pdfPageFormatGroup", fallback?.PdfPageFormatGroup),
                PdfPaperSizeLabel = Pick(values, "pdfPaperSizeLabel", fallback?.PdfPaperSizeLabel),
                PdfPaperSizeA4 = Pick(values, "pdfPaperSizeA4", fallback?.PdfPaperSizeA4),
                PdfPaperSizeLetter = Pick(values, "pdfPaperSizeLetter", fallback?.PdfPaperSizeLetter),
                PdfPaperSizeLegal = Pick(values, "pdfPaperSizeLegal", fallback?.PdfPaperSizeLegal),
                PdfPaperSizeA3 = Pick(values, "pdfPaperSizeA3", fallback?.PdfPaperSizeA3),
                PdfPaperSizeA5 = Pick(values, "pdfPaperSizeA5", fallback?.PdfPaperSizeA5),
                PdfOrientationLabel = Pick(values, "pdfOrientationLabel", fallback?.PdfOrientationLabel),
                PdfOrientationPortrait = Pick(values, "pdfOrientationPortrait", fallback?.PdfOrientationPortrait),
                PdfOrientationLandscape = Pick(values, "pdfOrientationLandscape", fallback?.PdfOrientationLandscape),
                PdfMarginsGroup = Pick(values, "pdfMarginsGroup", fallback?.PdfMarginsGroup),
                PdfMarginPresetLabel = Pick(values, "pdfMarginPresetLabel", fallback?.PdfMarginPresetLabel),
                PdfMarginStandard = Pick(values, "pdfMarginStandard", fallback?.PdfMarginStandard),
                PdfMarginNarrow = Pick(values, "pdfMarginNarrow", fallback?.PdfMarginNarrow),
                PdfMarginWide = Pick(values, "pdfMarginWide", fallback?.PdfMarginWide),
                PdfMarginNone = Pick(values, "pdfMarginNone", fallback?.PdfMarginNone),
                PdfMarginCustom = Pick(values, "pdfMarginCustom", fallback?.PdfMarginCustom),
                PdfMarginTopLabel = Pick(values, "pdfMarginTopLabel", fallback?.PdfMarginTopLabel),
                PdfMarginBottomLabel = Pick(values, "pdfMarginBottomLabel", fallback?.PdfMarginBottomLabel),
                PdfMarginLeftLabel = Pick(values, "pdfMarginLeftLabel", fallback?.PdfMarginLeftLabel),
                PdfMarginRightLabel = Pick(values, "pdfMarginRightLabel", fallback?.PdfMarginRightLabel),
                PdfAppearanceGroup = Pick(values, "pdfAppearanceGroup", fallback?.PdfAppearanceGroup),
                PdfPrintBackgroundsCheckbox = Pick(values, "pdfPrintBackgroundsCheckbox", fallback?.PdfPrintBackgroundsCheckbox),
                PdfPrintHeaderFooterCheckbox = Pick(values, "pdfPrintHeaderFooterCheckbox", fallback?.PdfPrintHeaderFooterCheckbox),
                PdfBrowserPrintPreviewButton = Pick(values, "pdfBrowserPrintPreviewButton", fallback?.PdfBrowserPrintPreviewButton),
                PdfSaveButton = Pick(values, "pdfSaveButton", fallback?.PdfSaveButton),
                PdfCancelButton = Pick(values, "pdfCancelButton", fallback?.PdfCancelButton),
                SettingsDialogTitle = Pick(values, "settingsDialogTitle", fallback?.SettingsDialogTitle),
                SettingsLanguageGroup = Pick(values, "settingsLanguageGroup", fallback?.SettingsLanguageGroup),
                SettingsLanguageLabel = Pick(values, "settingsLanguageLabel", fallback?.SettingsLanguageLabel),
                SettingsLanguageAutoOption = Pick(values, "settingsLanguageAutoOption", fallback?.SettingsLanguageAutoOption),
                SettingsLanguageSpanishOption = Pick(values, "settingsLanguageSpanishOption", fallback?.SettingsLanguageSpanishOption),
                SettingsLanguageEnglishOption = Pick(values, "settingsLanguageEnglishOption", fallback?.SettingsLanguageEnglishOption),
                SettingsLanguageValencianOption = Pick(values, "settingsLanguageValencianOption", fallback?.SettingsLanguageValencianOption),
                SettingsLanguageFrenchOption = Pick(values, "settingsLanguageFrenchOption", fallback?.SettingsLanguageFrenchOption),
                SettingsLanguageGermanOption = Pick(values, "settingsLanguageGermanOption", fallback?.SettingsLanguageGermanOption),
                SettingsLanguageCatalanOption = Pick(values, "settingsLanguageCatalanOption", fallback?.SettingsLanguageCatalanOption),
                SettingsLanguageItalianOption = Pick(values, "settingsLanguageItalianOption", fallback?.SettingsLanguageItalianOption),
                SettingsLanguagePortugueseOption = Pick(values, "settingsLanguagePortugueseOption", fallback?.SettingsLanguagePortugueseOption),
                SettingsLanguageSimplifiedChineseOption = Pick(values, "settingsLanguageSimplifiedChineseOption", fallback?.SettingsLanguageSimplifiedChineseOption),
                SettingsLanguageRussianOption = Pick(values, "settingsLanguageRussianOption", fallback?.SettingsLanguageRussianOption),
                SettingsLanguageJapaneseOption = Pick(values, "settingsLanguageJapaneseOption", fallback?.SettingsLanguageJapaneseOption),
                SettingsLanguageKoreanOption = Pick(values, "settingsLanguageKoreanOption", fallback?.SettingsLanguageKoreanOption),
                SettingsBehaviorGroup = Pick(values, "settingsBehaviorGroup", fallback?.SettingsBehaviorGroup),
                SettingsAutoOpenMarkdownCheckbox = Pick(values, "settingsAutoOpenMarkdownCheckbox", fallback?.SettingsAutoOpenMarkdownCheckbox),
                SettingsSyncScrollCheckbox = Pick(values, "settingsSyncScrollCheckbox", fallback?.SettingsSyncScrollCheckbox),
                SettingsShowHudCheckbox = Pick(values, "settingsShowHudCheckbox", fallback?.SettingsShowHudCheckbox),
                SettingsPerformanceGroup = Pick(values, "settingsPerformanceGroup", fallback?.SettingsPerformanceGroup),
                SettingsHardwareAccelerationCheckbox = Pick(values, "settingsHardwareAccelerationCheckbox", fallback?.SettingsHardwareAccelerationCheckbox),
                SettingsHardwareAccelerationHint = Pick(values, "settingsHardwareAccelerationHint", fallback?.SettingsHardwareAccelerationHint),
                SettingsOpenDevToolsButton = Pick(values, "settingsOpenDevToolsButton", fallback?.SettingsOpenDevToolsButton),
                SettingsSaveButton = Pick(values, "settingsSaveButton", fallback?.SettingsSaveButton),
                SettingsCancelButton = Pick(values, "settingsCancelButton", fallback?.SettingsCancelButton),
                AboutDialogTitle = Pick(values, "aboutDialogTitle", fallback?.AboutDialogTitle),
                AboutSubtitle = Pick(values, "aboutSubtitle", fallback?.AboutSubtitle),
                AboutDescription = Pick(values, "aboutDescription", fallback?.AboutDescription),
                AboutCloseButton = Pick(values, "aboutCloseButton", fallback?.AboutCloseButton),
                _hwAccelEnabledMessage = Pick(values, "hwAccelEnabledMessage", fallback?._hwAccelEnabledMessage),
                _hwAccelDisabledMessage = Pick(values, "hwAccelDisabledMessage", fallback?._hwAccelDisabledMessage)
            };
        }

        private static string Pick(Dictionary<string, string> values, string key, string fallback)
        {
            if (values != null && values.TryGetValue(key, out string value) && !string.IsNullOrEmpty(value))
                return value;
            return fallback ?? string.Empty;
        }

        public string GetLanguageOptionName(AppLanguage language)
        {
            switch (language)
            {
                case AppLanguage.Spanish: return SettingsLanguageSpanishOption;
                case AppLanguage.English: return SettingsLanguageEnglishOption;
                case AppLanguage.Valencian: return SettingsLanguageValencianOption;
                case AppLanguage.French: return SettingsLanguageFrenchOption;
                case AppLanguage.German: return SettingsLanguageGermanOption;
                case AppLanguage.Catalan: return SettingsLanguageCatalanOption;
                case AppLanguage.Italian: return SettingsLanguageItalianOption;
                case AppLanguage.Portuguese: return SettingsLanguagePortugueseOption;
                case AppLanguage.SimplifiedChinese: return SettingsLanguageSimplifiedChineseOption;
                case AppLanguage.Russian: return SettingsLanguageRussianOption;
                case AppLanguage.Japanese: return SettingsLanguageJapaneseOption;
                case AppLanguage.Korean: return SettingsLanguageKoreanOption;
                case AppLanguage.Auto:
                default:
                    return SettingsLanguageAutoOption;
            }
        }

        public string FormatHardwareAccelerationChangedMessage(bool enabled)
        {
            return enabled ? _hwAccelEnabledMessage : _hwAccelDisabledMessage;
        }
    }

    /// <summary>
    /// Loads and caches localized UI string tables from embedded JSON resources with OS language detection.
    /// </summary>
    public static class Localization
    {
        private const string ResourcePrefix = "NppOmniMark.Resources.Locales.";

        private static readonly ConcurrentDictionary<AppLanguage, LocalizedStrings> Cache =
            new ConcurrentDictionary<AppLanguage, LocalizedStrings>();

        public static LocalizedStrings English => Get(AppLanguage.English);
        public static LocalizedStrings Spanish => Get(AppLanguage.Spanish);

        public static AppLanguage ResolveEffectiveLanguage(AppLanguage preference, CultureInfo systemCulture = null)
        {
            if (preference != AppLanguage.Auto)
                return preference;

            CultureInfo culture = systemCulture ?? CultureInfo.CurrentUICulture;
            if (culture == null)
                return AppLanguage.English;

            string name = culture.Name ?? string.Empty;
            string iso = culture.TwoLetterISOLanguageName ?? string.Empty;

            if (name.IndexOf("valencia", StringComparison.OrdinalIgnoreCase) >= 0) return AppLanguage.Valencian;
            if (string.Equals(iso, "va", StringComparison.OrdinalIgnoreCase)) return AppLanguage.Valencian;
            if (string.Equals(iso, "es", StringComparison.OrdinalIgnoreCase)) return AppLanguage.Spanish;
            if (string.Equals(iso, "ca", StringComparison.OrdinalIgnoreCase)) return AppLanguage.Catalan;
            if (string.Equals(iso, "fr", StringComparison.OrdinalIgnoreCase)) return AppLanguage.French;
            if (string.Equals(iso, "de", StringComparison.OrdinalIgnoreCase)) return AppLanguage.German;
            if (string.Equals(iso, "it", StringComparison.OrdinalIgnoreCase)) return AppLanguage.Italian;
            if (string.Equals(iso, "pt", StringComparison.OrdinalIgnoreCase)) return AppLanguage.Portuguese;
            if (string.Equals(iso, "zh", StringComparison.OrdinalIgnoreCase)) return AppLanguage.SimplifiedChinese;
            if (string.Equals(iso, "ru", StringComparison.OrdinalIgnoreCase)) return AppLanguage.Russian;
            if (string.Equals(iso, "ja", StringComparison.OrdinalIgnoreCase)) return AppLanguage.Japanese;
            if (string.Equals(iso, "ko", StringComparison.OrdinalIgnoreCase)) return AppLanguage.Korean;

            return AppLanguage.English;
        }

        public static bool IsSpanish(AppLanguage preference, CultureInfo systemCulture = null)
        {
            return ResolveEffectiveLanguage(preference, systemCulture) == AppLanguage.Spanish;
        }

        public static string GetEffectiveLanguageCode(AppLanguage preference, CultureInfo systemCulture = null)
        {
            return ToLanguageCode(ResolveEffectiveLanguage(preference, systemCulture));
        }

        public static LocalizedStrings Get(AppLanguage preference, CultureInfo systemCulture = null)
        {
            AppLanguage effective = ResolveEffectiveLanguage(preference, systemCulture);
            return Cache.GetOrAdd(effective, LoadLanguage);
        }

        internal static string ToLanguageCode(AppLanguage language)
        {
            switch (language)
            {
                case AppLanguage.Spanish: return "es";
                case AppLanguage.English: return "en";
                case AppLanguage.Valencian: return "va";
                case AppLanguage.French: return "fr";
                case AppLanguage.German: return "de";
                case AppLanguage.Catalan: return "ca";
                case AppLanguage.Italian: return "it";
                case AppLanguage.Portuguese: return "pt";
                case AppLanguage.SimplifiedChinese: return "zh";
                case AppLanguage.Russian: return "ru";
                case AppLanguage.Japanese: return "ja";
                case AppLanguage.Korean: return "ko";
                default: return "en";
            }
        }

        private static LocalizedStrings LoadLanguage(AppLanguage language)
        {
            LocalizedStrings englishFallback = language == AppLanguage.English
                ? null
                : Cache.GetOrAdd(AppLanguage.English, LoadEnglishBase);

            string code = ToLanguageCode(language);
            Dictionary<string, string> values = ReadEmbeddedLocaleDictionary(code);
            return LocalizedStrings.FromMap(values, englishFallback);
        }

        private static LocalizedStrings LoadEnglishBase(AppLanguage _)
        {
            Dictionary<string, string> values = ReadEmbeddedLocaleDictionary("en");
            return LocalizedStrings.FromMap(values, null);
        }

        private static Dictionary<string, string> ReadEmbeddedLocaleDictionary(string languageCode)
        {
            string resourceName = ResourcePrefix + languageCode + ".json";
            Assembly assembly = typeof(Localization).Assembly;

            try
            {
                using (Stream stream = assembly.GetManifestResourceStream(resourceName))
                {
                    if (stream == null)
                    {
                        PluginLog.Warn("Embedded locale resource not found: " + resourceName);
                        return new Dictionary<string, string>(StringComparer.Ordinal);
                    }

                    using (var reader = new StreamReader(stream, Encoding.UTF8))
                    {
                        string json = reader.ReadToEnd();
                        if (!FastJsonSerializer.TryParseFlatObject(json, out Dictionary<string, JsonPrimitiveValue> raw))
                        {
                            PluginLog.Warn("Failed to parse embedded locale resource: " + resourceName);
                            return new Dictionary<string, string>(StringComparer.Ordinal);
                        }

                        var strings = new Dictionary<string, string>(raw.Count, StringComparer.Ordinal);
                        foreach (KeyValuePair<string, JsonPrimitiveValue> pair in raw)
                        {
                            if (pair.Value.Kind == JsonPrimitiveKind.String)
                            {
                                strings[pair.Key] = pair.Value.StringValue;
                            }
                        }
                        return strings;
                    }
                }
            }
            catch (Exception ex)
            {
                PluginLog.Error("Localization.ReadEmbeddedLocaleDictionary(" + languageCode + ")", ex);
                return new Dictionary<string, string>(StringComparer.Ordinal);
            }
        }
    }
}
