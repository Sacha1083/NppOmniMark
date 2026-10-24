using System;
using System.Globalization;

namespace NppOmniMark.Core.Configuration
{
    /// <summary>
    /// Supported UI language preferences for NppOmniMark.
    /// </summary>
    public enum AppLanguage
    {
        /// <summary>Automatically detects the language from the operating system UI culture.</summary>
        Auto = 0,

        /// <summary>Spanish ("es").</summary>
        Spanish = 1,

        /// <summary>English ("en").</summary>
        English = 2,

        /// <summary>Valencian ("va").</summary>
        Valencian = 3,

        /// <summary>French ("fr").</summary>
        French = 4,

        /// <summary>German ("de").</summary>
        German = 5,

        /// <summary>Catalan ("ca").</summary>
        Catalan = 6,

        /// <summary>Italian ("it").</summary>
        Italian = 7,

        /// <summary>Portuguese ("pt").</summary>
        Portuguese = 8,

        /// <summary>Simplified Chinese ("zh").</summary>
        SimplifiedChinese = 9,

        /// <summary>Russian ("ru").</summary>
        Russian = 10,

        /// <summary>Japanese ("ja").</summary>
        Japanese = 11,

        /// <summary>Korean ("ko").</summary>
        Korean = 12
    }

    /// <summary>
    /// Immutable set of localized UI strings for a single language.
    /// </summary>
    public sealed class LocalizedStrings
    {
        public string LanguageCode { get; }

        // Notepad++ Plugin Menu
        public string MenuTogglePreview { get; }
        public string MenuSyncScroll { get; }
        public string MenuExportPdf { get; }
        public string MenuExportHtml { get; }
        public string MenuSettings { get; }
        public string MenuAbout { get; }

        // Docking Panel & Splash Overlay
        public string DockingPanelTitle { get; }
        public string SplashLoadingTitle { get; }
        public string SplashLoadingSubtitle { get; }

        // Save File Dialogs
        public string ExportPdfSaveDialogFilter { get; }
        public string ExportPdfSaveDialogTitle { get; }
        public string ExportHtmlSaveDialogFilter { get; }
        public string ExportHtmlSaveDialogTitle { get; }

        // PDF Export Options Dialog
        public string PdfDialogTitle { get; }
        public string PdfPageFormatGroup { get; }
        public string PdfPaperSizeLabel { get; }
        public string PdfPaperSizeA4 { get; }
        public string PdfPaperSizeLetter { get; }
        public string PdfPaperSizeLegal { get; }
        public string PdfPaperSizeA3 { get; }
        public string PdfPaperSizeA5 { get; }
        public string PdfOrientationLabel { get; }
        public string PdfOrientationPortrait { get; }
        public string PdfOrientationLandscape { get; }
        public string PdfMarginsGroup { get; }
        public string PdfMarginPresetLabel { get; }
        public string PdfMarginStandard { get; }
        public string PdfMarginNarrow { get; }
        public string PdfMarginWide { get; }
        public string PdfMarginNone { get; }
        public string PdfMarginCustom { get; }
        public string PdfMarginTopLabel { get; }
        public string PdfMarginBottomLabel { get; }
        public string PdfMarginLeftLabel { get; }
        public string PdfMarginRightLabel { get; }
        public string PdfAppearanceGroup { get; }
        public string PdfPrintBackgroundsCheckbox { get; }
        public string PdfPrintHeaderFooterCheckbox { get; }
        public string PdfBrowserPrintPreviewButton { get; }
        public string PdfSaveButton { get; }
        public string PdfCancelButton { get; }

        // Settings Dialog
        public string SettingsDialogTitle { get; }
        public string SettingsLanguageGroup { get; }
        public string SettingsLanguageLabel { get; }
        public string SettingsLanguageAutoOption { get; }
        public string SettingsLanguageSpanishOption { get; }
        public string SettingsLanguageEnglishOption { get; }
        public string SettingsLanguageValencianOption { get; }
        public string SettingsLanguageFrenchOption { get; }
        public string SettingsLanguageGermanOption { get; }
        public string SettingsLanguageCatalanOption { get; }
        public string SettingsLanguageItalianOption { get; }
        public string SettingsLanguagePortugueseOption { get; }
        public string SettingsLanguageSimplifiedChineseOption { get; }
        public string SettingsLanguageRussianOption { get; }
        public string SettingsLanguageJapaneseOption { get; }
        public string SettingsLanguageKoreanOption { get; }
        public string SettingsBehaviorGroup { get; }
        public string SettingsAutoOpenMarkdownCheckbox { get; }
        public string SettingsSyncScrollCheckbox { get; }
        public string SettingsShowHudCheckbox { get; }
        public string SettingsPerformanceGroup { get; }
        public string SettingsHardwareAccelerationCheckbox { get; }
        public string SettingsHardwareAccelerationHint { get; }
        public string SettingsOpenDevToolsButton { get; }
        public string SettingsSaveButton { get; }
        public string SettingsCancelButton { get; }

        // About Dialog
        public string AboutDialogTitle { get; }
        public string AboutSubtitle { get; }
        public string AboutDescription { get; }
        public string AboutCloseButton { get; }

        // Notifications
        private readonly string _hwAccelEnabledMessage;
        private readonly string _hwAccelDisabledMessage;

        public LocalizedStrings(
            string languageCode,
            string menuTogglePreview,
            string menuSyncScroll,
            string menuExportPdf,
            string menuExportHtml,
            string menuSettings,
            string menuAbout,
            string dockingPanelTitle,
            string splashLoadingTitle,
            string splashLoadingSubtitle,
            string exportPdfSaveDialogFilter,
            string exportPdfSaveDialogTitle,
            string exportHtmlSaveDialogFilter,
            string exportHtmlSaveDialogTitle,
            string pdfDialogTitle,
            string pdfPageFormatGroup,
            string pdfPaperSizeLabel,
            string pdfPaperSizeA4,
            string pdfPaperSizeLetter,
            string pdfPaperSizeLegal,
            string pdfPaperSizeA3,
            string pdfPaperSizeA5,
            string pdfOrientationLabel,
            string pdfOrientationPortrait,
            string pdfOrientationLandscape,
            string pdfMarginsGroup,
            string pdfMarginPresetLabel,
            string pdfMarginStandard,
            string pdfMarginNarrow,
            string pdfMarginWide,
            string pdfMarginNone,
            string pdfMarginCustom,
            string pdfMarginTopLabel,
            string pdfMarginBottomLabel,
            string pdfMarginLeftLabel,
            string pdfMarginRightLabel,
            string pdfAppearanceGroup,
            string pdfPrintBackgroundsCheckbox,
            string pdfPrintHeaderFooterCheckbox,
            string pdfBrowserPrintPreviewButton,
            string pdfSaveButton,
            string pdfCancelButton,
            string settingsDialogTitle,
            string settingsLanguageGroup,
            string settingsLanguageLabel,
            string settingsLanguageAutoOption,
            string settingsLanguageSpanishOption,
            string settingsLanguageEnglishOption,
            string settingsLanguageValencianOption,
            string settingsLanguageFrenchOption,
            string settingsLanguageGermanOption,
            string settingsLanguageCatalanOption,
            string settingsLanguageItalianOption,
            string settingsLanguagePortugueseOption,
            string settingsLanguageSimplifiedChineseOption,
            string settingsLanguageRussianOption,
            string settingsLanguageJapaneseOption,
            string settingsLanguageKoreanOption,
            string settingsBehaviorGroup,
            string settingsAutoOpenMarkdownCheckbox,
            string settingsSyncScrollCheckbox,
            string settingsShowHudCheckbox,
            string settingsPerformanceGroup,
            string settingsHardwareAccelerationCheckbox,
            string settingsHardwareAccelerationHint,
            string settingsOpenDevToolsButton,
            string settingsSaveButton,
            string settingsCancelButton,
            string aboutDialogTitle,
            string aboutSubtitle,
            string aboutDescription,
            string aboutCloseButton,
            string hwAccelEnabledMessage,
            string hwAccelDisabledMessage)
        {
            LanguageCode = languageCode;
            MenuTogglePreview = menuTogglePreview;
            MenuSyncScroll = menuSyncScroll;
            MenuExportPdf = menuExportPdf;
            MenuExportHtml = menuExportHtml;
            MenuSettings = menuSettings;
            MenuAbout = menuAbout;
            DockingPanelTitle = dockingPanelTitle;
            SplashLoadingTitle = splashLoadingTitle;
            SplashLoadingSubtitle = splashLoadingSubtitle;
            ExportPdfSaveDialogFilter = exportPdfSaveDialogFilter;
            ExportPdfSaveDialogTitle = exportPdfSaveDialogTitle;
            ExportHtmlSaveDialogFilter = exportHtmlSaveDialogFilter;
            ExportHtmlSaveDialogTitle = exportHtmlSaveDialogTitle;
            PdfDialogTitle = pdfDialogTitle;
            PdfPageFormatGroup = pdfPageFormatGroup;
            PdfPaperSizeLabel = pdfPaperSizeLabel;
            PdfPaperSizeA4 = pdfPaperSizeA4;
            PdfPaperSizeLetter = pdfPaperSizeLetter;
            PdfPaperSizeLegal = pdfPaperSizeLegal;
            PdfPaperSizeA3 = pdfPaperSizeA3;
            PdfPaperSizeA5 = pdfPaperSizeA5;
            PdfOrientationLabel = pdfOrientationLabel;
            PdfOrientationPortrait = pdfOrientationPortrait;
            PdfOrientationLandscape = pdfOrientationLandscape;
            PdfMarginsGroup = pdfMarginsGroup;
            PdfMarginPresetLabel = pdfMarginPresetLabel;
            PdfMarginStandard = pdfMarginStandard;
            PdfMarginNarrow = pdfMarginNarrow;
            PdfMarginWide = pdfMarginWide;
            PdfMarginNone = pdfMarginNone;
            PdfMarginCustom = pdfMarginCustom;
            PdfMarginTopLabel = pdfMarginTopLabel;
            PdfMarginBottomLabel = pdfMarginBottomLabel;
            PdfMarginLeftLabel = pdfMarginLeftLabel;
            PdfMarginRightLabel = pdfMarginRightLabel;
            PdfAppearanceGroup = pdfAppearanceGroup;
            PdfPrintBackgroundsCheckbox = pdfPrintBackgroundsCheckbox;
            PdfPrintHeaderFooterCheckbox = pdfPrintHeaderFooterCheckbox;
            PdfBrowserPrintPreviewButton = pdfBrowserPrintPreviewButton;
            PdfSaveButton = pdfSaveButton;
            PdfCancelButton = pdfCancelButton;
            SettingsDialogTitle = settingsDialogTitle;
            SettingsLanguageGroup = settingsLanguageGroup;
            SettingsLanguageLabel = settingsLanguageLabel;
            SettingsLanguageAutoOption = settingsLanguageAutoOption;
            SettingsLanguageSpanishOption = settingsLanguageSpanishOption;
            SettingsLanguageEnglishOption = settingsLanguageEnglishOption;
            SettingsLanguageValencianOption = settingsLanguageValencianOption;
            SettingsLanguageFrenchOption = settingsLanguageFrenchOption;
            SettingsLanguageGermanOption = settingsLanguageGermanOption;
            SettingsLanguageCatalanOption = settingsLanguageCatalanOption;
            SettingsLanguageItalianOption = settingsLanguageItalianOption;
            SettingsLanguagePortugueseOption = settingsLanguagePortugueseOption;
            SettingsLanguageSimplifiedChineseOption = settingsLanguageSimplifiedChineseOption;
            SettingsLanguageRussianOption = settingsLanguageRussianOption;
            SettingsLanguageJapaneseOption = settingsLanguageJapaneseOption;
            SettingsLanguageKoreanOption = settingsLanguageKoreanOption;
            SettingsBehaviorGroup = settingsBehaviorGroup;
            SettingsAutoOpenMarkdownCheckbox = settingsAutoOpenMarkdownCheckbox;
            SettingsSyncScrollCheckbox = settingsSyncScrollCheckbox;
            SettingsShowHudCheckbox = settingsShowHudCheckbox;
            SettingsPerformanceGroup = settingsPerformanceGroup;
            SettingsHardwareAccelerationCheckbox = settingsHardwareAccelerationCheckbox;
            SettingsHardwareAccelerationHint = settingsHardwareAccelerationHint;
            SettingsOpenDevToolsButton = settingsOpenDevToolsButton;
            SettingsSaveButton = settingsSaveButton;
            SettingsCancelButton = settingsCancelButton;
            AboutDialogTitle = aboutDialogTitle;
            AboutSubtitle = aboutSubtitle;
            AboutDescription = aboutDescription;
            AboutCloseButton = aboutCloseButton;
            _hwAccelEnabledMessage = hwAccelEnabledMessage;
            _hwAccelDisabledMessage = hwAccelDisabledMessage;
        }

        /// <summary>
        /// Returns the localized display name for a given <paramref name="language"/> option in settings.
        /// </summary>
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

        /// <summary>
        /// Returns the localized notification message shown when GPU hardware acceleration is toggled.
        /// </summary>
        public string FormatHardwareAccelerationChangedMessage(bool enabled)
        {
            return enabled ? _hwAccelEnabledMessage : _hwAccelDisabledMessage;
        }
    }

    /// <summary>
    /// Provides zero-dependency localization for all supported interface languages
    /// with automatic OS UI culture detection.
    /// </summary>
    public static class Localization
    {
        /// <summary>
        /// Spanish ("es") localized strings.
        /// </summary>
        public static readonly LocalizedStrings Spanish = new LocalizedStrings(
            languageCode: "es",
            menuTogglePreview: "Alternar vista previa Markdown",
            menuSyncScroll: "Sincronizar desplazamiento",
            menuExportPdf: "Exportar a PDF...",
            menuExportHtml: "Exportar a HTML...",
            menuSettings: "Configuración...",
            menuAbout: "Acerca de...",
            dockingPanelTitle: "Markdown Live Preview",
            splashLoadingTitle: "Cargando WebView2...",
            splashLoadingSubtitle: "Iniciando motor de previsualización...",
            exportPdfSaveDialogFilter: "Documento PDF (*.pdf)|*.pdf",
            exportPdfSaveDialogTitle: "Exportar vista previa Markdown a PDF",
            exportHtmlSaveDialogFilter: "Documento HTML (*.html)|*.html",
            exportHtmlSaveDialogTitle: "Exportar vista previa Markdown a HTML independiente",
            pdfDialogTitle: "Exportar a PDF — Formato y Márgenes",
            pdfPageFormatGroup: "Formato de página",
            pdfPaperSizeLabel: "Tamaño de papel:",
            pdfPaperSizeA4: "A4 (210 × 297 mm) — Recomendado",
            pdfPaperSizeLetter: "Carta / Letter (215.9 × 279.4 mm)",
            pdfPaperSizeLegal: "Oficio / Legal (215.9 × 355.6 mm)",
            pdfPaperSizeA3: "A3 (297 × 420 mm)",
            pdfPaperSizeA5: "A5 (148 × 210 mm)",
            pdfOrientationLabel: "Orientación:",
            pdfOrientationPortrait: "Vertical (Portrait)",
            pdfOrientationLandscape: "Horizontal (Landscape)",
            pdfMarginsGroup: "Márgenes del documento",
            pdfMarginPresetLabel: "Tipo de margen:",
            pdfMarginStandard: "Estándar (10 mm)",
            pdfMarginNarrow: "Estrecho (5 mm)",
            pdfMarginWide: "Amplio (20 mm)",
            pdfMarginNone: "Sin márgenes (0 mm)",
            pdfMarginCustom: "Personalizado (mm)...",
            pdfMarginTopLabel: "Superior (mm):",
            pdfMarginBottomLabel: "Inferior (mm):",
            pdfMarginLeftLabel: "Izquierdo (mm):",
            pdfMarginRightLabel: "Derecho (mm):",
            pdfAppearanceGroup: "Opciones de apariencia",
            pdfPrintBackgroundsCheckbox: "Imprimir colores y fondos (bloques de código, tablas y citas)",
            pdfPrintHeaderFooterCheckbox: "Incluir cabecera y pie de página (fecha, título y numeración)",
            pdfBrowserPrintPreviewButton: "Vista previa de impresión...",
            pdfSaveButton: "Guardar PDF...",
            pdfCancelButton: "Cancelar",
            settingsDialogTitle: "Configuración — NppOmniMark",
            settingsLanguageGroup: "Idioma de la interfaz",
            settingsLanguageLabel: "Idioma:",
            settingsLanguageAutoOption: "Automático (Idioma del sistema)",
            settingsLanguageSpanishOption: "Español",
            settingsLanguageEnglishOption: "Inglés (English)",
            settingsLanguageValencianOption: "Valenciano (Valencià)",
            settingsLanguageFrenchOption: "Francés (Français)",
            settingsLanguageGermanOption: "Alemán (Deutsch)",
            settingsLanguageCatalanOption: "Catalán (Català)",
            settingsLanguageItalianOption: "Italiano",
            settingsLanguagePortugueseOption: "Portugués (Português)",
            settingsLanguageSimplifiedChineseOption: "Chino simplificado (简体中文)",
            settingsLanguageRussianOption: "Ruso (Русский)",
            settingsLanguageJapaneseOption: "Japonés (日本語)",
            settingsLanguageKoreanOption: "Coreano (한국어)",
            settingsBehaviorGroup: "Comportamiento y visualización",
            settingsAutoOpenMarkdownCheckbox: "Abrir vista previa automáticamente en archivos Markdown (.md)",
            settingsSyncScrollCheckbox: "Sincronizar desplazamiento entre el editor y la vista previa",
            settingsShowHudCheckbox: "Mostrar barra superior de métricas y diagnóstico (HUD)",
            settingsPerformanceGroup: "Rendimiento y diagnóstico",
            settingsHardwareAccelerationCheckbox: "Activar aceleración por hardware (GPU) en WebView2",
            settingsHardwareAccelerationHint: "Nota: Cambiar la aceleración por GPU se aplicará al reiniciar Notepad++.",
            settingsOpenDevToolsButton: "Abrir herramientas de desarrollo (DevTools)...",
            settingsSaveButton: "Guardar",
            settingsCancelButton: "Cancelar",
            aboutDialogTitle: "Acerca de NppOmniMark",
            aboutSubtitle: "Motor de vista previa Markdown en tiempo real para Notepad++",
            aboutDescription: "Renderizado de alto rendimiento basado en Microsoft Edge WebView2 con soporte offline para GitHub Flavored Markdown (GFM), ecuaciones matemáticas KaTeX, diagramas Mermaid, resaltado de sintaxis, sincronización de desplazamiento proporcional y exportación nativa a PDF y HTML.",
            aboutCloseButton: "Aceptar",
            hwAccelEnabledMessage: "La aceleración por hardware (GPU) se ha activado.\r\n\r\nEl cambio se aplicará la próxima vez que inicies Notepad++.",
            hwAccelDisabledMessage: "La aceleración por hardware (GPU) se ha desactivado.\r\n\r\nEl cambio se aplicará la próxima vez que inicies Notepad++.");

        /// <summary>
        /// English ("en") localized strings.
        /// </summary>
        public static readonly LocalizedStrings English = new LocalizedStrings(
            languageCode: "en",
            menuTogglePreview: "Toggle Markdown Live Preview",
            menuSyncScroll: "Synchronize Scroll",
            menuExportPdf: "Export to PDF...",
            menuExportHtml: "Export to HTML...",
            menuSettings: "Settings...",
            menuAbout: "About...",
            dockingPanelTitle: "Markdown Live Preview",
            splashLoadingTitle: "Loading WebView2...",
            splashLoadingSubtitle: "Starting preview engine...",
            exportPdfSaveDialogFilter: "PDF Document (*.pdf)|*.pdf",
            exportPdfSaveDialogTitle: "Export Markdown Preview to PDF",
            exportHtmlSaveDialogFilter: "HTML Document (*.html)|*.html",
            exportHtmlSaveDialogTitle: "Export Markdown Preview to Standalone HTML",
            pdfDialogTitle: "Export to PDF — Page Setup & Margins",
            pdfPageFormatGroup: "Page Format",
            pdfPaperSizeLabel: "Paper size:",
            pdfPaperSizeA4: "A4 (210 × 297 mm) — Recommended",
            pdfPaperSizeLetter: "Letter (215.9 × 279.4 mm / 8.5 × 11 in)",
            pdfPaperSizeLegal: "Legal (215.9 × 355.6 mm / 8.5 × 14 in)",
            pdfPaperSizeA3: "A3 (297 × 420 mm)",
            pdfPaperSizeA5: "A5 (148 × 210 mm)",
            pdfOrientationLabel: "Orientation:",
            pdfOrientationPortrait: "Portrait (Vertical)",
            pdfOrientationLandscape: "Landscape (Horizontal)",
            pdfMarginsGroup: "Document Margins",
            pdfMarginPresetLabel: "Margin preset:",
            pdfMarginStandard: "Standard (10 mm)",
            pdfMarginNarrow: "Narrow (5 mm)",
            pdfMarginWide: "Wide (20 mm)",
            pdfMarginNone: "None (0 mm)",
            pdfMarginCustom: "Custom (mm)...",
            pdfMarginTopLabel: "Top (mm):",
            pdfMarginBottomLabel: "Bottom (mm):",
            pdfMarginLeftLabel: "Left (mm):",
            pdfMarginRightLabel: "Right (mm):",
            pdfAppearanceGroup: "Appearance Options",
            pdfPrintBackgroundsCheckbox: "Print background colors and graphics (code blocks, tables, quotes)",
            pdfPrintHeaderFooterCheckbox: "Include header and footer (date, title, and page numbers)",
            pdfBrowserPrintPreviewButton: "Browser Print Preview...",
            pdfSaveButton: "Save PDF...",
            pdfCancelButton: "Cancel",
            settingsDialogTitle: "Settings — NppOmniMark",
            settingsLanguageGroup: "Interface Language",
            settingsLanguageLabel: "Language:",
            settingsLanguageAutoOption: "Auto (System language)",
            settingsLanguageSpanishOption: "Spanish (Español)",
            settingsLanguageEnglishOption: "English",
            settingsLanguageValencianOption: "Valencian (Valencià)",
            settingsLanguageFrenchOption: "French (Français)",
            settingsLanguageGermanOption: "German (Deutsch)",
            settingsLanguageCatalanOption: "Catalan (Català)",
            settingsLanguageItalianOption: "Italian (Italiano)",
            settingsLanguagePortugueseOption: "Portuguese (Português)",
            settingsLanguageSimplifiedChineseOption: "Simplified Chinese (简体中文)",
            settingsLanguageRussianOption: "Russian (Русский)",
            settingsLanguageJapaneseOption: "Japanese (日本語)",
            settingsLanguageKoreanOption: "Korean (한국어)",
            settingsBehaviorGroup: "Behavior & Display",
            settingsAutoOpenMarkdownCheckbox: "Automatically open preview on Markdown files (.md)",
            settingsSyncScrollCheckbox: "Synchronize scrolling between editor and preview",
            settingsShowHudCheckbox: "Show top diagnostic and metrics bar (HUD)",
            settingsPerformanceGroup: "Performance & Diagnostics",
            settingsHardwareAccelerationCheckbox: "Enable GPU hardware acceleration in WebView2",
            settingsHardwareAccelerationHint: "Note: Changing GPU acceleration will take effect after restarting Notepad++.",
            settingsOpenDevToolsButton: "Open Developer Tools (DevTools)...",
            settingsSaveButton: "Save",
            settingsCancelButton: "Cancel",
            aboutDialogTitle: "About NppOmniMark",
            aboutSubtitle: "Real-Time Live Markdown Preview Engine for Notepad++",
            aboutDescription: "High-performance preview powered by Microsoft Edge WebView2 with full offline support for GitHub Flavored Markdown (GFM), KaTeX math equations, Mermaid diagrams, syntax highlighting, proportional scroll synchronization, and native PDF/HTML export.",
            aboutCloseButton: "OK",
            hwAccelEnabledMessage: "GPU hardware acceleration has been enabled.\r\n\r\nThe change will take effect the next time you start Notepad++.",
            hwAccelDisabledMessage: "GPU hardware acceleration has been disabled.\r\n\r\nThe change will take effect the next time you start Notepad++.");

        /// <summary>
        /// Valencian ("va") localized strings.
        /// </summary>
        public static readonly LocalizedStrings Valencian = new LocalizedStrings(
            languageCode: "va",
            menuTogglePreview: "Alternar vista prèvia Markdown",
            menuSyncScroll: "Sincronitzar desplaçament",
            menuExportPdf: "Exportar a PDF...",
            menuExportHtml: "Exportar a HTML...",
            menuSettings: "Configuració...",
            menuAbout: "Quant a...",
            dockingPanelTitle: "Markdown Live Preview",
            splashLoadingTitle: "Carregant WebView2...",
            splashLoadingSubtitle: "Iniciant motor de vista prèvia...",
            exportPdfSaveDialogFilter: "Document PDF (*.pdf)|*.pdf",
            exportPdfSaveDialogTitle: "Exportar vista prèvia Markdown a PDF",
            exportHtmlSaveDialogFilter: "Document HTML (*.html)|*.html",
            exportHtmlSaveDialogTitle: "Exportar vista prèvia Markdown a HTML independent",
            pdfDialogTitle: "Exportar a PDF — Format i Marges",
            pdfPageFormatGroup: "Format de pàgina",
            pdfPaperSizeLabel: "Mida de paper:",
            pdfPaperSizeA4: "A4 (210 × 297 mm) — Recomanat",
            pdfPaperSizeLetter: "Carta / Letter (215.9 × 279.4 mm)",
            pdfPaperSizeLegal: "Ofici / Legal (215.9 × 355.6 mm)",
            pdfPaperSizeA3: "A3 (297 × 420 mm)",
            pdfPaperSizeA5: "A5 (148 × 210 mm)",
            pdfOrientationLabel: "Orientació:",
            pdfOrientationPortrait: "Vertical (Retrat)",
            pdfOrientationLandscape: "Horitzontal (Apassionat)",
            pdfMarginsGroup: "Marges del document",
            pdfMarginPresetLabel: "Tipus de marge:",
            pdfMarginStandard: "Estàndard (10 mm)",
            pdfMarginNarrow: "Estret (5 mm)",
            pdfMarginWide: "Ample (20 mm)",
            pdfMarginNone: "Sense marges (0 mm)",
            pdfMarginCustom: "Personalitzat (mm)...",
            pdfMarginTopLabel: "Superior (mm):",
            pdfMarginBottomLabel: "Inferior (mm):",
            pdfMarginLeftLabel: "Esquerre (mm):",
            pdfMarginRightLabel: "Dret (mm):",
            pdfAppearanceGroup: "Opcions d'aparença",
            pdfPrintBackgroundsCheckbox: "Imprimir colors i fons (blocs de codi, taules i cites)",
            pdfPrintHeaderFooterCheckbox: "Incloure capçalera i peu de pàgina (data, títol i numeració)",
            pdfBrowserPrintPreviewButton: "Vista prèvia d'impressió...",
            pdfSaveButton: "Guardar PDF...",
            pdfCancelButton: "Cancel·lar",
            settingsDialogTitle: "Configuració — NppOmniMark",
            settingsLanguageGroup: "Idioma de la interfície",
            settingsLanguageLabel: "Idioma:",
            settingsLanguageAutoOption: "Automàtic (Idioma del sistema)",
            settingsLanguageSpanishOption: "Castellà (Español)",
            settingsLanguageEnglishOption: "Anglés (English)",
            settingsLanguageValencianOption: "Valencià",
            settingsLanguageFrenchOption: "Francés (Français)",
            settingsLanguageGermanOption: "Alemany (Deutsch)",
            settingsLanguageCatalanOption: "Català",
            settingsLanguageItalianOption: "Italià (Italiano)",
            settingsLanguagePortugueseOption: "Portugués (Português)",
            settingsLanguageSimplifiedChineseOption: "Xinés simplificat (简体中文)",
            settingsLanguageRussianOption: "Rus (Русский)",
            settingsLanguageJapaneseOption: "Japonés (日本語)",
            settingsLanguageKoreanOption: "Coreà (한국어)",
            settingsBehaviorGroup: "Comportament i visualització",
            settingsAutoOpenMarkdownCheckbox: "Obrir vista prèvia automàticament en fitxers Markdown (.md)",
            settingsSyncScrollCheckbox: "Sincronitzar desplaçament entre l'editor i la vista prèvia",
            settingsShowHudCheckbox: "Mostrar barra superior de mètriques i diagnòstic (HUD)",
            settingsPerformanceGroup: "Rendiment i diagnòstic",
            settingsHardwareAccelerationCheckbox: "Activar acceleració per maquinari (GPU) en WebView2",
            settingsHardwareAccelerationHint: "Nota: Canviar l'acceleració per GPU s'aplicarà en reiniciar Notepad++.",
            settingsOpenDevToolsButton: "Obrir ferramentes de desenvolupament (DevTools)...",
            settingsSaveButton: "Guardar",
            settingsCancelButton: "Cancel·lar",
            aboutDialogTitle: "Quant a NppOmniMark",
            aboutSubtitle: "Motor de vista prèvia Markdown en temps real per a Notepad++",
            aboutDescription: "Renderització d'alt rendiment basada en Microsoft Edge WebView2 amb suport fora de línia per a GitHub Flavored Markdown (GFM), equacions matemàtiques KaTeX, diagrames Mermaid, ressaltat de sintaxi, sincronització de desplaçament proporcional i exportació nativa a PDF i HTML.",
            aboutCloseButton: "Acceptar",
            hwAccelEnabledMessage: "L'acceleració per maquinari (GPU) s'ha activat.\r\n\r\nEl canvi s'aplicarà la pròxima vegada que inicies Notepad++.",
            hwAccelDisabledMessage: "L'acceleració per maquinari (GPU) s'ha desactivat.\r\n\r\nEl canvi s'aplicarà la pròxima vegada que inicies Notepad++.");

        /// <summary>
        /// French ("fr") localized strings.
        /// </summary>
        public static readonly LocalizedStrings French = new LocalizedStrings(
            languageCode: "fr",
            menuTogglePreview: "Basculer l'aperçu Markdown",
            menuSyncScroll: "Synchroniser le défilement",
            menuExportPdf: "Exporter en PDF...",
            menuExportHtml: "Exporter en HTML...",
            menuSettings: "Paramètres...",
            menuAbout: "À propos de...",
            dockingPanelTitle: "Markdown Live Preview",
            splashLoadingTitle: "Chargement de WebView2...",
            splashLoadingSubtitle: "Démarrage du moteur d'aperçu...",
            exportPdfSaveDialogFilter: "Document PDF (*.pdf)|*.pdf",
            exportPdfSaveDialogTitle: "Exporter l'aperçu Markdown en PDF",
            exportHtmlSaveDialogFilter: "Document HTML (*.html)|*.html",
            exportHtmlSaveDialogTitle: "Exporter l'aperçu Markdown en HTML autonome",
            pdfDialogTitle: "Exporter en PDF — Mise en page et marges",
            pdfPageFormatGroup: "Format de page",
            pdfPaperSizeLabel: "Format de papier :",
            pdfPaperSizeA4: "A4 (210 × 297 mm) — Recommandé",
            pdfPaperSizeLetter: "Lettre / Letter (215.9 × 279.4 mm)",
            pdfPaperSizeLegal: "Légal / Legal (215.9 × 355.6 mm)",
            pdfPaperSizeA3: "A3 (297 × 420 mm)",
            pdfPaperSizeA5: "A5 (148 × 210 mm)",
            pdfOrientationLabel: "Orientation :",
            pdfOrientationPortrait: "Portrait (Vertical)",
            pdfOrientationLandscape: "Paysage (Horizontal)",
            pdfMarginsGroup: "Marges du document",
            pdfMarginPresetLabel: "Type de marge :",
            pdfMarginStandard: "Standard (10 mm)",
            pdfMarginNarrow: "Étroite (5 mm)",
            pdfMarginWide: "Large (20 mm)",
            pdfMarginNone: "Aucune (0 mm)",
            pdfMarginCustom: "Personnalisée (mm)...",
            pdfMarginTopLabel: "Haut (mm) :",
            pdfMarginBottomLabel: "Bas (mm) :",
            pdfMarginLeftLabel: "Gauche (mm) :",
            pdfMarginRightLabel: "Droite (mm) :",
            pdfAppearanceGroup: "Options d'apparence",
            pdfPrintBackgroundsCheckbox: "Imprimer les arrière-plans et graphiques (code, tableaux, citations)",
            pdfPrintHeaderFooterCheckbox: "Inclure en-tête et pied de page (date, titre et numérotation)",
            pdfBrowserPrintPreviewButton: "Aperçu avant impression du navigateur...",
            pdfSaveButton: "Enregistrer le PDF...",
            pdfCancelButton: "Annuler",
            settingsDialogTitle: "Paramètres — NppOmniMark",
            settingsLanguageGroup: "Langue de l'interface",
            settingsLanguageLabel: "Langue :",
            settingsLanguageAutoOption: "Automatique (Langue du système)",
            settingsLanguageSpanishOption: "Espagnol (Español)",
            settingsLanguageEnglishOption: "Anglais (English)",
            settingsLanguageValencianOption: "Valencien (Valencià)",
            settingsLanguageFrenchOption: "Français",
            settingsLanguageGermanOption: "Allemand (Deutsch)",
            settingsLanguageCatalanOption: "Catalan (Català)",
            settingsLanguageItalianOption: "Italien (Italiano)",
            settingsLanguagePortugueseOption: "Portugais (Português)",
            settingsLanguageSimplifiedChineseOption: "Chinois simplifié (简体中文)",
            settingsLanguageRussianOption: "Russe (Русский)",
            settingsLanguageJapaneseOption: "Japonais (日本語)",
            settingsLanguageKoreanOption: "Coréen (한국어)",
            settingsBehaviorGroup: "Comportement et affichage",
            settingsAutoOpenMarkdownCheckbox: "Ouvrir l'aperçu automatiquement sur les fichiers Markdown (.md)",
            settingsSyncScrollCheckbox: "Synchroniser le défilement entre l'éditeur et l'aperçu",
            settingsShowHudCheckbox: "Afficher la barre supérieure de diagnostic et métriques (HUD)",
            settingsPerformanceGroup: "Performances et diagnostic",
            settingsHardwareAccelerationCheckbox: "Activer l'accélération matérielle (GPU) dans WebView2",
            settingsHardwareAccelerationHint: "Remarque : La modification de l'accélération GPU prendra effet au redémarrage de Notepad++.",
            settingsOpenDevToolsButton: "Ouvrir les outils de développement (DevTools)...",
            settingsSaveButton: "Enregistrer",
            settingsCancelButton: "Annuler",
            aboutDialogTitle: "À propos de NppOmniMark",
            aboutSubtitle: "Moteur d'aperçu Markdown en temps réel pour Notepad++",
            aboutDescription: "Rendu haute performance propulsé par Microsoft Edge WebView2 avec support hors ligne complet pour GitHub Flavored Markdown (GFM), équations mathématiques KaTeX, diagrammes Mermaid, coloration syntaxique, synchronisation proportionnelle du défilement et export natif PDF/HTML.",
            aboutCloseButton: "OK",
            hwAccelEnabledMessage: "L'accélération matérielle (GPU) a été activée.\r\n\r\nLe changement prendra effet au prochain démarrage de Notepad++.",
            hwAccelDisabledMessage: "L'accélération matérielle (GPU) a été désactivée.\r\n\r\nLe changement prendra effet au prochain démarrage de Notepad++.");

        /// <summary>
        /// German ("de") localized strings.
        /// </summary>
        public static readonly LocalizedStrings German = new LocalizedStrings(
            languageCode: "de",
            menuTogglePreview: "Markdown-Live-Vorschau umschalten",
            menuSyncScroll: "Bildlauf synchronisieren",
            menuExportPdf: "Als PDF exportieren...",
            menuExportHtml: "Als HTML exportieren...",
            menuSettings: "Einstellungen...",
            menuAbout: "Über...",
            dockingPanelTitle: "Markdown Live Preview",
            splashLoadingTitle: "WebView2 wird geladen...",
            splashLoadingSubtitle: "Vorschau-Engine wird gestartet...",
            exportPdfSaveDialogFilter: "PDF-Dokument (*.pdf)|*.pdf",
            exportPdfSaveDialogTitle: "Markdown-Vorschau als PDF exportieren",
            exportHtmlSaveDialogFilter: "HTML-Dokument (*.html)|*.html",
            exportHtmlSaveDialogTitle: "Markdown-Vorschau als eigenständiges HTML exportieren",
            pdfDialogTitle: "Als PDF exportieren — Seitenlayout & Ränder",
            pdfPageFormatGroup: "Seitenformat",
            pdfPaperSizeLabel: "Papierformat:",
            pdfPaperSizeA4: "A4 (210 × 297 mm) — Empfohlen",
            pdfPaperSizeLetter: "Letter (215.9 × 279.4 mm)",
            pdfPaperSizeLegal: "Legal (215.9 × 355.6 mm)",
            pdfPaperSizeA3: "A3 (297 × 420 mm)",
            pdfPaperSizeA5: "A5 (148 × 210 mm)",
            pdfOrientationLabel: "Ausrichtung:",
            pdfOrientationPortrait: "Hochformat (Portrait)",
            pdfOrientationLandscape: "Querformat (Landscape)",
            pdfMarginsGroup: "Dokumentränder",
            pdfMarginPresetLabel: "Rändervorlage:",
            pdfMarginStandard: "Standard (10 mm)",
            pdfMarginNarrow: "Schmal (5 mm)",
            pdfMarginWide: "Breit (20 mm)",
            pdfMarginNone: "Keine (0 mm)",
            pdfMarginCustom: "Benutzerdefiniert (mm)...",
            pdfMarginTopLabel: "Oben (mm):",
            pdfMarginBottomLabel: "Unten (mm):",
            pdfMarginLeftLabel: "Links (mm):",
            pdfMarginRightLabel: "Rechts (mm):",
            pdfAppearanceGroup: "Darstellungsoptionen",
            pdfPrintBackgroundsCheckbox: "Hintergrundfarben und Grafiken drucken (Codeblöcke, Tabellen, Zitate)",
            pdfPrintHeaderFooterCheckbox: "Kopf- und Fußzeile einschließen (Datum, Titel und Seitenzahlen)",
            pdfBrowserPrintPreviewButton: "Browser-Druckvorschau...",
            pdfSaveButton: "PDF speichern...",
            pdfCancelButton: "Abbrechen",
            settingsDialogTitle: "Einstellungen — NppOmniMark",
            settingsLanguageGroup: "Benutzeroberflächensprache",
            settingsLanguageLabel: "Sprache:",
            settingsLanguageAutoOption: "Automatisch (Systemsprache)",
            settingsLanguageSpanishOption: "Spanisch (Español)",
            settingsLanguageEnglishOption: "Englisch (English)",
            settingsLanguageValencianOption: "Valencianisch (Valencià)",
            settingsLanguageFrenchOption: "Französisch (Français)",
            settingsLanguageGermanOption: "Deutsch",
            settingsLanguageCatalanOption: "Katalanisch (Català)",
            settingsLanguageItalianOption: "Italienisch (Italiano)",
            settingsLanguagePortugueseOption: "Portugiesisch (Português)",
            settingsLanguageSimplifiedChineseOption: "Vereinfachtes Chinesisch (简体中文)",
            settingsLanguageRussianOption: "Russisch (Русский)",
            settingsLanguageJapaneseOption: "Japanisch (日本語)",
            settingsLanguageKoreanOption: "Koreanisch (한국어)",
            settingsBehaviorGroup: "Verhalten & Anzeige",
            settingsAutoOpenMarkdownCheckbox: "Vorschau bei Markdown-Dateien (.md) automatisch öffnen",
            settingsSyncScrollCheckbox: "Bildlauf zwischen Editor und Vorschau synchronisieren",
            settingsShowHudCheckbox: "Obere Status- und Metrikleiste (HUD) anzeigen",
            settingsPerformanceGroup: "Leistung & Diagnose",
            settingsHardwareAccelerationCheckbox: "GPU-Hardwarebeschleunigung in WebView2 aktivieren",
            settingsHardwareAccelerationHint: "Hinweis: Die Änderung der GPU-Beschleunigung wird nach einem Neustart von Notepad++ wirksam.",
            settingsOpenDevToolsButton: "Entwicklertools (DevTools) öffnen...",
            settingsSaveButton: "Speichern",
            settingsCancelButton: "Abbrechen",
            aboutDialogTitle: "Über NppOmniMark",
            aboutSubtitle: "Echtzeit-Markdown-Vorschau-Engine für Notepad++",
            aboutDescription: "Hochleistungs-Rendering basierend auf Microsoft Edge WebView2 mit vollständiger Offline-Unterstützung für GitHub Flavored Markdown (GFM), mathematische KaTeX-Formeln, Mermaid-Diagramme, Syntax-Highlighting, proportionale Bildlaufsynchronisation und nativen PDF/HTML-Export.",
            aboutCloseButton: "OK",
            hwAccelEnabledMessage: "Die GPU-Hardwarebeschleunigung wurde aktiviert.\r\n\r\nDie Änderung wird beim nächsten Start von Notepad++ wirksam.",
            hwAccelDisabledMessage: "Die GPU-Hardwarebeschleunigung wurde deaktiviert.\r\n\r\nDie Änderung wird beim nächsten Start von Notepad++ wirksam.");

        /// <summary>
        /// Catalan ("ca") localized strings.
        /// </summary>
        public static readonly LocalizedStrings Catalan = new LocalizedStrings(
            languageCode: "ca",
            menuTogglePreview: "Commuta la visualització prèvia de Markdown",
            menuSyncScroll: "Sincronitza el desplaçament",
            menuExportPdf: "Exporta a PDF...",
            menuExportHtml: "Exporta a HTML...",
            menuSettings: "Configuració...",
            menuAbout: "Quant a...",
            dockingPanelTitle: "Markdown Live Preview",
            splashLoadingTitle: "Carregant WebView2...",
            splashLoadingSubtitle: "Iniciant el motor de previsualització...",
            exportPdfSaveDialogFilter: "Document PDF (*.pdf)|*.pdf",
            exportPdfSaveDialogTitle: "Exporta la visualització prèvia de Markdown a PDF",
            exportHtmlSaveDialogFilter: "Document HTML (*.html)|*.html",
            exportHtmlSaveDialogTitle: "Exporta la visualització prèvia de Markdown a HTML independent",
            pdfDialogTitle: "Exporta a PDF — Format i marges",
            pdfPageFormatGroup: "Format de pàgina",
            pdfPaperSizeLabel: "Mida del paper:",
            pdfPaperSizeA4: "A4 (210 × 297 mm) — Recomanat",
            pdfPaperSizeLetter: "Carta / Letter (215.9 × 279.4 mm)",
            pdfPaperSizeLegal: "Ofici / Legal (215.9 × 355.6 mm)",
            pdfPaperSizeA3: "A3 (297 × 420 mm)",
            pdfPaperSizeA5: "A5 (148 × 210 mm)",
            pdfOrientationLabel: "Orientació:",
            pdfOrientationPortrait: "Vertical (Retrat)",
            pdfOrientationLandscape: "Horitzontal (Paisatge)",
            pdfMarginsGroup: "Marges del document",
            pdfMarginPresetLabel: "Tipus de marge:",
            pdfMarginStandard: "Estàndard (10 mm)",
            pdfMarginNarrow: "Estret (5 mm)",
            pdfMarginWide: "Ample (20 mm)",
            pdfMarginNone: "Sense marges (0 mm)",
            pdfMarginCustom: "Personalitzat (mm)...",
            pdfMarginTopLabel: "Superior (mm):",
            pdfMarginBottomLabel: "Inferior (mm):",
            pdfMarginLeftLabel: "Esquerre (mm):",
            pdfMarginRightLabel: "Dret (mm):",
            pdfAppearanceGroup: "Opcions d'aparença",
            pdfPrintBackgroundsCheckbox: "Imprimeix colors i fons (blocs de codi, taules i cites)",
            pdfPrintHeaderFooterCheckbox: "Inclou capçalera i peu de pàgina (data, títol i numeració)",
            pdfBrowserPrintPreviewButton: "Visualització prèvia d'impressió...",
            pdfSaveButton: "Desa el PDF...",
            pdfCancelButton: "Cancel·la",
            settingsDialogTitle: "Configuració — NppOmniMark",
            settingsLanguageGroup: "Llengua de la interfície",
            settingsLanguageLabel: "Llengua:",
            settingsLanguageAutoOption: "Automàtic (Llengua del sistema)",
            settingsLanguageSpanishOption: "Espanyol (Castellà)",
            settingsLanguageEnglishOption: "Anglès (English)",
            settingsLanguageValencianOption: "Valencià",
            settingsLanguageFrenchOption: "Francès (Français)",
            settingsLanguageGermanOption: "Alemany (Deutsch)",
            settingsLanguageCatalanOption: "Català",
            settingsLanguageItalianOption: "Italià (Italiano)",
            settingsLanguagePortugueseOption: "Portuguès (Português)",
            settingsLanguageSimplifiedChineseOption: "Xinès simplificat (简体中文)",
            settingsLanguageRussianOption: "Rus (Русский)",
            settingsLanguageJapaneseOption: "Japonès (日本語)",
            settingsLanguageKoreanOption: "Coreà (한국어)",
            settingsBehaviorGroup: "Comportament i visualització",
            settingsAutoOpenMarkdownCheckbox: "Obre la visualització prèvia automàticament en fitxers Markdown (.md)",
            settingsSyncScrollCheckbox: "Sincronitza el desplaçament entre l'editor i la visualització prèvia",
            settingsShowHudCheckbox: "Mostra la barra superior de mètriques i diagnòstic (HUD)",
            settingsPerformanceGroup: "Rendiment i diagnòstic",
            settingsHardwareAccelerationCheckbox: "Activa l'acceleració per maquinari (GPU) a WebView2",
            settingsHardwareAccelerationHint: "Nota: El canvi d'acceleració per GPU s'aplicarà en reiniciar el Notepad++.",
            settingsOpenDevToolsButton: "Obre les eines de desenvolupament (DevTools)...",
            settingsSaveButton: "Desa",
            settingsCancelButton: "Cancel·la",
            aboutDialogTitle: "Quant a NppOmniMark",
            aboutSubtitle: "Motor de visualització prèvia Markdown en temps real per al Notepad++",
            aboutDescription: "Renderització d'alt rendiment basada en Microsoft Edge WebView2 amb suport fora de línia per a GitHub Flavored Markdown (GFM), equacions matemàtiques KaTeX, diagrames Mermaid, ressaltat de sintaxi, sincronització de desplaçament proporcional i exportació nativa a PDF i HTML.",
            aboutCloseButton: "D'acord",
            hwAccelEnabledMessage: "L'acceleració per maquinari (GPU) s'ha activat.\r\n\r\nEl canvi s'aplicarà la propera vegada que inicieu el Notepad++.",
            hwAccelDisabledMessage: "L'acceleració per maquinari (GPU) s'ha desactivat.\r\n\r\nEl canvi s'aplicarà la propera vegada que inicieu el Notepad++.");

        /// <summary>
        /// Italian ("it") localized strings.
        /// </summary>
        public static readonly LocalizedStrings Italian = new LocalizedStrings(
            languageCode: "it",
            menuTogglePreview: "Attiva/disattiva anteprima Markdown",
            menuSyncScroll: "Sincronizza scorrimento",
            menuExportPdf: "Esporta in PDF...",
            menuExportHtml: "Esporta in HTML...",
            menuSettings: "Impostazioni...",
            menuAbout: "Informazioni su...",
            dockingPanelTitle: "Markdown Live Preview",
            splashLoadingTitle: "Caricamento WebView2...",
            splashLoadingSubtitle: "Avvio del motore di anteprima...",
            exportPdfSaveDialogFilter: "Documento PDF (*.pdf)|*.pdf",
            exportPdfSaveDialogTitle: "Esporta anteprima Markdown in PDF",
            exportHtmlSaveDialogFilter: "Documento HTML (*.html)|*.html",
            exportHtmlSaveDialogTitle: "Esporta anteprima Markdown in HTML autonomo",
            pdfDialogTitle: "Esporta in PDF — Layout di pagina e margini",
            pdfPageFormatGroup: "Formato pagina",
            pdfPaperSizeLabel: "Formato carta:",
            pdfPaperSizeA4: "A4 (210 × 297 mm) — Consigliato",
            pdfPaperSizeLetter: "Lettera / Letter (215.9 × 279.4 mm)",
            pdfPaperSizeLegal: "Legale / Legal (215.9 × 355.6 mm)",
            pdfPaperSizeA3: "A3 (297 × 420 mm)",
            pdfPaperSizeA5: "A5 (148 × 210 mm)",
            pdfOrientationLabel: "Orientamento:",
            pdfOrientationPortrait: "Verticale (Ritratto)",
            pdfOrientationLandscape: "Orizzontale (Paesaggio)",
            pdfMarginsGroup: "Margini del documento",
            pdfMarginPresetLabel: "Tipo di margine:",
            pdfMarginStandard: "Standard (10 mm)",
            pdfMarginNarrow: "Stretto (5 mm)",
            pdfMarginWide: "Ampio (20 mm)",
            pdfMarginNone: "Nessuno (0 mm)",
            pdfMarginCustom: "Personalizzato (mm)...",
            pdfMarginTopLabel: "Superiore (mm):",
            pdfMarginBottomLabel: "Inferiore (mm):",
            pdfMarginLeftLabel: "Sinistro (mm):",
            pdfMarginRightLabel: "Destro (mm):",
            pdfAppearanceGroup: "Opzioni di aspetto",
            pdfPrintBackgroundsCheckbox: "Stampa colori ed elementi di sfondo (blocchi di codice, tabelle, citazioni)",
            pdfPrintHeaderFooterCheckbox: "Includi intestazione e piè di pagina (data, titolo e numeri di pagina)",
            pdfBrowserPrintPreviewButton: "Anteprima di stampa del browser...",
            pdfSaveButton: "Salva PDF...",
            pdfCancelButton: "Annulla",
            settingsDialogTitle: "Impostazioni — NppOmniMark",
            settingsLanguageGroup: "Lingua dell'interfaccia",
            settingsLanguageLabel: "Lingua:",
            settingsLanguageAutoOption: "Automatico (Lingua del sistema)",
            settingsLanguageSpanishOption: "Spagnolo (Español)",
            settingsLanguageEnglishOption: "Inglese (English)",
            settingsLanguageValencianOption: "Valenziano (Valencià)",
            settingsLanguageFrenchOption: "Francese (Français)",
            settingsLanguageGermanOption: "Tedesco (Deutsch)",
            settingsLanguageCatalanOption: "Catalano (Català)",
            settingsLanguageItalianOption: "Italiano",
            settingsLanguagePortugueseOption: "Portoghese (Português)",
            settingsLanguageSimplifiedChineseOption: "Cinese semplificato (简体中文)",
            settingsLanguageRussianOption: "Russo (Русский)",
            settingsLanguageJapaneseOption: "Giapponese (日本語)",
            settingsLanguageKoreanOption: "Coreano (한국어)",
            settingsBehaviorGroup: "Comportamento e visualizzazione",
            settingsAutoOpenMarkdownCheckbox: "Apri automaticamente l'anteprima per i file Markdown (.md)",
            settingsSyncScrollCheckbox: "Sincronizza lo scorrimento tra editor e anteprima",
            settingsShowHudCheckbox: "Mostra la barra superiore di metriche e diagnostica (HUD)",
            settingsPerformanceGroup: "Prestazioni e diagnostica",
            settingsHardwareAccelerationCheckbox: "Attiva l'accelerazione hardware (GPU) in WebView2",
            settingsHardwareAccelerationHint: "Nota: La modifica dell'accelerazione GPU diventerà effettiva dopo il riavvio di Notepad++.",
            settingsOpenDevToolsButton: "Apri strumenti di sviluppo (DevTools)...",
            settingsSaveButton: "Salva",
            settingsCancelButton: "Annulla",
            aboutDialogTitle: "Informazioni su NppOmniMark",
            aboutSubtitle: "Motore di anteprima Markdown in tempo reale per Notepad++",
            aboutDescription: "Rendering ad alte prestazioni basato su Microsoft Edge WebView2 con supporto offline completo per GitHub Flavored Markdown (GFM), formule matematiche KaTeX, diagrammi Mermaid, evidenziazione della sintassi, sincronizzazione proporzionale dello scorrimento ed esportazione nativa in PDF e HTML.",
            aboutCloseButton: "OK",
            hwAccelEnabledMessage: "L'accelerazione hardware (GPU) è stata attivata.\r\n\r\nLa modifica diventerà effettiva al prossimo riavvio di Notepad++.",
            hwAccelDisabledMessage: "L'accelerazione hardware (GPU) è stata disattivata.\r\n\r\nLa modifica diventerà effettiva al prossimo riavvio di Notepad++.");

        /// <summary>
        /// Portuguese ("pt") localized strings.
        /// </summary>
        public static readonly LocalizedStrings Portuguese = new LocalizedStrings(
            languageCode: "pt",
            menuTogglePreview: "Alternar visualização Markdown",
            menuSyncScroll: "Sincronizar rolagem",
            menuExportPdf: "Exportar para PDF...",
            menuExportHtml: "Exportar para HTML...",
            menuSettings: "Configurações...",
            menuAbout: "Sobre...",
            dockingPanelTitle: "Markdown Live Preview",
            splashLoadingTitle: "Carregando WebView2...",
            splashLoadingSubtitle: "Iniciando motor de visualização...",
            exportPdfSaveDialogFilter: "Documento PDF (*.pdf)|*.pdf",
            exportPdfSaveDialogTitle: "Exportar visualização Markdown para PDF",
            exportHtmlSaveDialogFilter: "Documento HTML (*.html)|*.html",
            exportHtmlSaveDialogTitle: "Exportar visualização Markdown para HTML independente",
            pdfDialogTitle: "Exportar para PDF — Configuração de Página e Margens",
            pdfPageFormatGroup: "Formato da página",
            pdfPaperSizeLabel: "Tamanho do papel:",
            pdfPaperSizeA4: "A4 (210 × 297 mm) — Recomendado",
            pdfPaperSizeLetter: "Carta / Letter (215.9 × 279.4 mm)",
            pdfPaperSizeLegal: "Ofício / Legal (215.9 × 355.6 mm)",
            pdfPaperSizeA3: "A3 (297 × 420 mm)",
            pdfPaperSizeA5: "A5 (148 × 210 mm)",
            pdfOrientationLabel: "Orientação:",
            pdfOrientationPortrait: "Retrato (Vertical)",
            pdfOrientationLandscape: "Paisagem (Horizontal)",
            pdfMarginsGroup: "Margens do documento",
            pdfMarginPresetLabel: "Tipo de margem:",
            pdfMarginStandard: "Padrão (10 mm)",
            pdfMarginNarrow: "Estreita (5 mm)",
            pdfMarginWide: "Larga (20 mm)",
            pdfMarginNone: "Nenhuma (0 mm)",
            pdfMarginCustom: "Personalizada (mm)...",
            pdfMarginTopLabel: "Superior (mm):",
            pdfMarginBottomLabel: "Inferior (mm):",
            pdfMarginLeftLabel: "Esquerda (mm):",
            pdfMarginRightLabel: "Direita (mm):",
            pdfAppearanceGroup: "Opções de aparência",
            pdfPrintBackgroundsCheckbox: "Imprimir cores e gráficos de fundo (código, tabelas, citações)",
            pdfPrintHeaderFooterCheckbox: "Incluir cabeçalho e rodapé (data, título e paginação)",
            pdfBrowserPrintPreviewButton: "Visualização de impressão do navegador...",
            pdfSaveButton: "Salvar PDF...",
            pdfCancelButton: "Cancelar",
            settingsDialogTitle: "Configurações — NppOmniMark",
            settingsLanguageGroup: "Idioma da interface",
            settingsLanguageLabel: "Idioma:",
            settingsLanguageAutoOption: "Automático (Idioma do sistema)",
            settingsLanguageSpanishOption: "Espanhol (Español)",
            settingsLanguageEnglishOption: "Inglês (English)",
            settingsLanguageValencianOption: "Valenciano (Valencià)",
            settingsLanguageFrenchOption: "Francês (Français)",
            settingsLanguageGermanOption: "Alemão (Deutsch)",
            settingsLanguageCatalanOption: "Catalão (Català)",
            settingsLanguageItalianOption: "Italiano",
            settingsLanguagePortugueseOption: "Português",
            settingsLanguageSimplifiedChineseOption: "Chinês Simplificado (简体中文)",
            settingsLanguageRussianOption: "Russo (Русский)",
            settingsLanguageJapaneseOption: "Japonês (日本語)",
            settingsLanguageKoreanOption: "Coreano (한국어)",
            settingsBehaviorGroup: "Comportamento e exibição",
            settingsAutoOpenMarkdownCheckbox: "Abrir visualização automaticamente em arquivos Markdown (.md)",
            settingsSyncScrollCheckbox: "Sincronizar rolagem entre editor e visualização",
            settingsShowHudCheckbox: "Exibir barra superior de métricas e diagnóstico (HUD)",
            settingsPerformanceGroup: "Desempenho e diagnóstico",
            settingsHardwareAccelerationCheckbox: "Ativar aceleração de hardware (GPU) no WebView2",
            settingsHardwareAccelerationHint: "Nota: A alteração da aceleração de GPU terá efeito após reiniciar o Notepad++.",
            settingsOpenDevToolsButton: "Abrir ferramentas de desenvolvedor (DevTools)...",
            settingsSaveButton: "Salvar",
            settingsCancelButton: "Cancelar",
            aboutDialogTitle: "Sobre o NppOmniMark",
            aboutSubtitle: "Motor de visualização ao vivo de Markdown em tempo real para Notepad++",
            aboutDescription: "Renderização de alto desempenho baseada no Microsoft Edge WebView2 com suporte offline completo para GitHub Flavored Markdown (GFM), equações matemáticas KaTeX, diagramas Mermaid, destaque de sintaxe, sincronização de rolagem proporcional e exportação nativa para PDF e HTML.",
            aboutCloseButton: "OK",
            hwAccelEnabledMessage: "A aceleração de hardware (GPU) foi ativada.\r\n\r\nA alteração terá efeito na próxima vez que você iniciar o Notepad++.",
            hwAccelDisabledMessage: "A aceleração de hardware (GPU) foi desativada.\r\n\r\nA alteração terá efeito na próxima vez que você iniciar o Notepad++.");

        /// <summary>
        /// Simplified Chinese ("zh") localized strings.
        /// </summary>
        public static readonly LocalizedStrings SimplifiedChinese = new LocalizedStrings(
            languageCode: "zh",
            menuTogglePreview: "切换 Markdown 实时预览",
            menuSyncScroll: "同步滚动",
            menuExportPdf: "导出为 PDF...",
            menuExportHtml: "导出为 HTML...",
            menuSettings: "设置...",
            menuAbout: "关于...",
            dockingPanelTitle: "Markdown Live Preview",
            splashLoadingTitle: "正在加载 WebView2...",
            splashLoadingSubtitle: "正在启动预览引擎...",
            exportPdfSaveDialogFilter: "PDF 文档 (*.pdf)|*.pdf",
            exportPdfSaveDialogTitle: "将 Markdown 预览导出为 PDF",
            exportHtmlSaveDialogFilter: "HTML 文档 (*.html)|*.html",
            exportHtmlSaveDialogTitle: "将 Markdown 预览导出为独立 HTML",
            pdfDialogTitle: "导出为 PDF — 页面设置与边距",
            pdfPageFormatGroup: "页面格式",
            pdfPaperSizeLabel: "纸张大小:",
            pdfPaperSizeA4: "A4 (210 × 297 mm) — 推荐",
            pdfPaperSizeLetter: "信纸 / Letter (215.9 × 279.4 mm)",
            pdfPaperSizeLegal: "法律纸 / Legal (215.9 × 355.6 mm)",
            pdfPaperSizeA3: "A3 (297 × 420 mm)",
            pdfPaperSizeA5: "A5 (148 × 210 mm)",
            pdfOrientationLabel: "纸张方向:",
            pdfOrientationPortrait: "纵向 (Portrait)",
            pdfOrientationLandscape: "横向 (Landscape)",
            pdfMarginsGroup: "文档页边距",
            pdfMarginPresetLabel: "边距预设:",
            pdfMarginStandard: "标准 (10 mm)",
            pdfMarginNarrow: "窄边距 (5 mm)",
            pdfMarginWide: "宽边距 (20 mm)",
            pdfMarginNone: "无边距 (0 mm)",
            pdfMarginCustom: "自定义 (mm)...",
            pdfMarginTopLabel: "上边距 (mm):",
            pdfMarginBottomLabel: "下边距 (mm):",
            pdfMarginLeftLabel: "左边距 (mm):",
            pdfMarginRightLabel: "右边距 (mm):",
            pdfAppearanceGroup: "外观选项",
            pdfPrintBackgroundsCheckbox: "打印背景颜色和图形（代码块、表格、引文）",
            pdfPrintHeaderFooterCheckbox: "包含页眉和页脚（日期、标题和页码）",
            pdfBrowserPrintPreviewButton: "浏览器打印预览...",
            pdfSaveButton: "保存 PDF...",
            pdfCancelButton: "取消",
            settingsDialogTitle: "设置 — NppOmniMark",
            settingsLanguageGroup: "界面语言",
            settingsLanguageLabel: "语言:",
            settingsLanguageAutoOption: "自动 (跟随系统语言)",
            settingsLanguageSpanishOption: "西班牙语 (Español)",
            settingsLanguageEnglishOption: "英语 (English)",
            settingsLanguageValencianOption: "瓦伦西亚语 (Valencià)",
            settingsLanguageFrenchOption: "法语 (Français)",
            settingsLanguageGermanOption: "德语 (Deutsch)",
            settingsLanguageCatalanOption: "加泰罗尼亚语 (Català)",
            settingsLanguageItalianOption: "意大利语 (Italiano)",
            settingsLanguagePortugueseOption: "葡萄牙语 (Português)",
            settingsLanguageSimplifiedChineseOption: "简体中文",
            settingsLanguageRussianOption: "俄语 (Русский)",
            settingsLanguageJapaneseOption: "日语 (日本語)",
            settingsLanguageKoreanOption: "韩语 (한국어)",
            settingsBehaviorGroup: "行为与显示",
            settingsAutoOpenMarkdownCheckbox: "打开 Markdown 文件 (.md) 时自动开启预览",
            settingsSyncScrollCheckbox: "在编辑器和预览之间同步滚动",
            settingsShowHudCheckbox: "显示顶部指标与诊断信息栏 (HUD)",
            settingsPerformanceGroup: "性能与诊断",
            settingsHardwareAccelerationCheckbox: "在 WebView2 中启用 GPU 硬件加速",
            settingsHardwareAccelerationHint: "提示：更改 GPU 硬件加速将在重启 Notepad++ 后生效。",
            settingsOpenDevToolsButton: "打开开发者工具 (DevTools)...",
            settingsSaveButton: "保存",
            settingsCancelButton: "取消",
            aboutDialogTitle: "关于 NppOmniMark",
            aboutSubtitle: "适用于 Notepad++ 的高性能实时 Markdown 预览引擎",
            aboutDescription: "基于 Microsoft Edge WebView2 构建的高性能预览，完全离线支持 GitHub Flavored Markdown (GFM)、KaTeX 数学公式、Mermaid 图表、语法高亮、比例平滑同步滚动以及原生 PDF/HTML 导出。",
            aboutCloseButton: "确定",
            hwAccelEnabledMessage: "GPU 硬件加速已启用。\r\n\r\n更改将在下次启动 Notepad++ 时生效。",
            hwAccelDisabledMessage: "GPU 硬件加速已禁用。\r\n\r\n更改将在下次启动 Notepad++ 时生效。");

        /// <summary>
        /// Russian ("ru") localized strings.
        /// </summary>
        public static readonly LocalizedStrings Russian = new LocalizedStrings(
            languageCode: "ru",
            menuTogglePreview: "Переключить предпросмотр Markdown",
            menuSyncScroll: "Синхронизировать прокрутку",
            menuExportPdf: "Экспорт в PDF...",
            menuExportHtml: "Экспорт в HTML...",
            menuSettings: "Настройки...",
            menuAbout: "О программе...",
            dockingPanelTitle: "Markdown Live Preview",
            splashLoadingTitle: "Загрузка WebView2...",
            splashLoadingSubtitle: "Запуск модуля предпросмотра...",
            exportPdfSaveDialogFilter: "Документ PDF (*.pdf)|*.pdf",
            exportPdfSaveDialogTitle: "Экспорт предпросмотра Markdown в PDF",
            exportHtmlSaveDialogFilter: "Документ HTML (*.html)|*.html",
            exportHtmlSaveDialogTitle: "Экспорт предпросмотра Markdown в автономный HTML",
            pdfDialogTitle: "Экспорт в PDF — Параметры страницы и поля",
            pdfPageFormatGroup: "Формат страницы",
            pdfPaperSizeLabel: "Размер бумаги:",
            pdfPaperSizeA4: "A4 (210 × 297 мм) — Рекомендуется",
            pdfPaperSizeLetter: "Letter (215.9 × 279.4 мм)",
            pdfPaperSizeLegal: "Legal (215.9 × 355.6 мм)",
            pdfPaperSizeA3: "A3 (297 × 420 мм)",
            pdfPaperSizeA5: "A5 (148 × 210 мм)",
            pdfOrientationLabel: "Ориентация:",
            pdfOrientationPortrait: "Книжная (Вертикальная)",
            pdfOrientationLandscape: "Альбомная (Горизонтальная)",
            pdfMarginsGroup: "Поля документа",
            pdfMarginPresetLabel: "Шаблон полей:",
            pdfMarginStandard: "Стандартные (10 мм)",
            pdfMarginNarrow: "Узкие (5 мм)",
            pdfMarginWide: "Широкие (20 мм)",
            pdfMarginNone: "Без полей (0 мм)",
            pdfMarginCustom: "Пользовательские (мм)...",
            pdfMarginTopLabel: "Сверху (мм):",
            pdfMarginBottomLabel: "Снизу (мм):",
            pdfMarginLeftLabel: "Слева (мм):",
            pdfMarginRightLabel: "Справа (мм):",
            pdfAppearanceGroup: "Параметры внешнего вида",
            pdfPrintBackgroundsCheckbox: "Печатать цвета и фон (блоки кода, таблицы, цитаты)",
            pdfPrintHeaderFooterCheckbox: "Включать верхний и нижний колонтитулы (дата, заголовок, номера страниц)",
            pdfBrowserPrintPreviewButton: "Предпросмотр печати браузера...",
            pdfSaveButton: "Сохранить PDF...",
            pdfCancelButton: "Отмена",
            settingsDialogTitle: "Настройки — NppOmniMark",
            settingsLanguageGroup: "Язык интерфейса",
            settingsLanguageLabel: "Язык:",
            settingsLanguageAutoOption: "Автоматически (Язык системы)",
            settingsLanguageSpanishOption: "Испанский (Español)",
            settingsLanguageEnglishOption: "Английский (English)",
            settingsLanguageValencianOption: "Валенсийский (Valencià)",
            settingsLanguageFrenchOption: "Французский (Français)",
            settingsLanguageGermanOption: "Немецкий (Deutsch)",
            settingsLanguageCatalanOption: "Каталанский (Català)",
            settingsLanguageItalianOption: "Итальянский (Italiano)",
            settingsLanguagePortugueseOption: "Португальский (Português)",
            settingsLanguageSimplifiedChineseOption: "Китайский упрощенный (简体中文)",
            settingsLanguageRussianOption: "Русский",
            settingsLanguageJapaneseOption: "Японский (日本語)",
            settingsLanguageKoreanOption: "Корейский (한국어)",
            settingsBehaviorGroup: "Поведение и отображение",
            settingsAutoOpenMarkdownCheckbox: "Автоматически открывать предпросмотр для файлов Markdown (.md)",
            settingsSyncScrollCheckbox: "Синхронизировать прокрутку между редактором и предпросмотром",
            settingsShowHudCheckbox: "Показывать верхнюю панель метрик и диагностики (HUD)",
            settingsPerformanceGroup: "Производительность и диагностика",
            settingsHardwareAccelerationCheckbox: "Включить аппаратное ускорение GPU в WebView2",
            settingsHardwareAccelerationHint: "Примечание: Изменение аппаратного ускорения вступит в силу после перезапуска Notepad++.",
            settingsOpenDevToolsButton: "Открыть инструменты разработчика (DevTools)...",
            settingsSaveButton: "Сохранить",
            settingsCancelButton: "Отмена",
            aboutDialogTitle: "О программе NppOmniMark",
            aboutSubtitle: "Модуль интерактивного предпросмотра Markdown в реальном времени для Notepad++",
            aboutDescription: "Высокопроизводительный рендеринг на базе Microsoft Edge WebView2 с полной автономной поддержкой GitHub Flavored Markdown (GFM), математических формул KaTeX, диаграмм Mermaid, подсветки синтаксиса, пропорциональной синхронизации прокрутки и встроенного экспорта в PDF и HTML.",
            aboutCloseButton: "OK",
            hwAccelEnabledMessage: "Аппаратное ускорение (GPU) включено.\r\n\r\nИзменение вступит в силу при следующем запуске Notepad++.",
            hwAccelDisabledMessage: "Аппаратное ускорение (GPU) отключено.\r\n\r\nИзменение вступит в силу при следующем запуске Notepad++.");

        /// <summary>
        /// Japanese ("ja") localized strings.
        /// </summary>
        public static readonly LocalizedStrings Japanese = new LocalizedStrings(
            languageCode: "ja",
            menuTogglePreview: "Markdown プレビューの切り替え",
            menuSyncScroll: "スクロール同期",
            menuExportPdf: "PDF にエクスポート...",
            menuExportHtml: "HTML にエクスポート...",
            menuSettings: "設定...",
            menuAbout: "バージョン情報...",
            dockingPanelTitle: "Markdown Live Preview",
            splashLoadingTitle: "WebView2 を読み込み中...",
            splashLoadingSubtitle: "プレビューエンジンを起動しています...",
            exportPdfSaveDialogFilter: "PDF ドキュメント (*.pdf)|*.pdf",
            exportPdfSaveDialogTitle: "Markdown プレビューを PDF にエクスポート",
            exportHtmlSaveDialogFilter: "HTML ドキュメント (*.html)|*.html",
            exportHtmlSaveDialogTitle: "Markdown プレビューをスタンドアロン HTML にエクスポート",
            pdfDialogTitle: "PDF にエクスポート — ページ設定と余白",
            pdfPageFormatGroup: "ページ形式",
            pdfPaperSizeLabel: "用紙サイズ:",
            pdfPaperSizeA4: "A4 (210 × 297 mm) — 推奨",
            pdfPaperSizeLetter: "レター / Letter (215.9 × 279.4 mm)",
            pdfPaperSizeLegal: "リーガル / Legal (215.9 × 355.6 mm)",
            pdfPaperSizeA3: "A3 (297 × 420 mm)",
            pdfPaperSizeA5: "A5 (148 × 210 mm)",
            pdfOrientationLabel: "用紙の向き:",
            pdfOrientationPortrait: "縦向き (Portrait)",
            pdfOrientationLandscape: "横向き (Landscape)",
            pdfMarginsGroup: "余白設定",
            pdfMarginPresetLabel: "余白プリセット:",
            pdfMarginStandard: "標準 (10 mm)",
            pdfMarginNarrow: "狭い (5 mm)",
            pdfMarginWide: "広い (20 mm)",
            pdfMarginNone: "余白なし (0 mm)",
            pdfMarginCustom: "カスタム (mm)...",
            pdfMarginTopLabel: "上 (mm):",
            pdfMarginBottomLabel: "下 (mm):",
            pdfMarginLeftLabel: "左 (mm):",
            pdfMarginRightLabel: "右 (mm):",
            pdfAppearanceGroup: "外観オプション",
            pdfPrintBackgroundsCheckbox: "背景色と画像を印刷する (コードブロック、表、引用)",
            pdfPrintHeaderFooterCheckbox: "ヘッダーとフッターを含める (日付、タイトル、ページ番号)",
            pdfBrowserPrintPreviewButton: "ブラウザ印刷プレビュー...",
            pdfSaveButton: "PDF を保存...",
            pdfCancelButton: "キャンセル",
            settingsDialogTitle: "設定 — NppOmniMark",
            settingsLanguageGroup: "表示言語",
            settingsLanguageLabel: "言語:",
            settingsLanguageAutoOption: "自動 (システム言語)",
            settingsLanguageSpanishOption: "スペイン語 (Español)",
            settingsLanguageEnglishOption: "英語 (English)",
            settingsLanguageValencianOption: "バレンシア語 (Valencià)",
            settingsLanguageFrenchOption: "フランス語 (Français)",
            settingsLanguageGermanOption: "ドイツ語 (Deutsch)",
            settingsLanguageCatalanOption: "カタルーニャ語 (Català)",
            settingsLanguageItalianOption: "イタリア語 (Italiano)",
            settingsLanguagePortugueseOption: "ポルトガル語 (Português)",
            settingsLanguageSimplifiedChineseOption: "簡体字中国語 (简体中文)",
            settingsLanguageRussianOption: "ロシア語 (Русский)",
            settingsLanguageJapaneseOption: "日本語",
            settingsLanguageKoreanOption: "韓国語 (한국어)",
            settingsBehaviorGroup: "動作と表示",
            settingsAutoOpenMarkdownCheckbox: "Markdown ファイル (.md) を開いたときにプレビューを自動表示",
            settingsSyncScrollCheckbox: "エディタとプレビュー間でスクロールを同期する",
            settingsShowHudCheckbox: "上部ステータス・メトリクスバー (HUD) を表示",
            settingsPerformanceGroup: "パフォーマンスと診断",
            settingsHardwareAccelerationCheckbox: "WebView2 で GPU ハードウェアアクセラレーションを有効にする",
            settingsHardwareAccelerationHint: "注意: GPU アクセラレーションの変更は Notepad++ の再起動後に適用されます。",
            settingsOpenDevToolsButton: "開発者ツール (DevTools) を開く...",
            settingsSaveButton: "保存",
            settingsCancelButton: "キャンセル",
            aboutDialogTitle: "NppOmniMark について",
            aboutSubtitle: "Notepad++ 向けリアルタイム Markdown プレビューエンジン",
            aboutDescription: "Microsoft Edge WebView2 を採用した高速レンダリングエンジン。GitHub Flavored Markdown (GFM)、KaTeX 数式、Mermaid ダイアグラム、シンタックスハイライト、比例スクロール同期、ネイティブ PDF/HTML エクスポートに完全オフラインで対応しています。",
            aboutCloseButton: "OK",
            hwAccelEnabledMessage: "GPU ハードウェアアクセラレーションが有効になりました。\r\n\r\n変更は次回 Notepad++ 起動時に反映されます。",
            hwAccelDisabledMessage: "GPU ハードウェアアクセラレーションが無効になりました。\r\n\r\n変更は次回 Notepad++ 起動時に反映されます。");

        /// <summary>
        /// Korean ("ko") localized strings.
        /// </summary>
        public static readonly LocalizedStrings Korean = new LocalizedStrings(
            languageCode: "ko",
            menuTogglePreview: "Markdown 실시간 미리보기 전환",
            menuSyncScroll: "스크롤 동기화",
            menuExportPdf: "PDF로 내보내기...",
            menuExportHtml: "HTML로 내보내기...",
            menuSettings: "설정...",
            menuAbout: "정보...",
            dockingPanelTitle: "Markdown Live Preview",
            splashLoadingTitle: "WebView2 로딩 중...",
            splashLoadingSubtitle: "미리보기 엔진 시작 중...",
            exportPdfSaveDialogFilter: "PDF 문서 (*.pdf)|*.pdf",
            exportPdfSaveDialogTitle: "Markdown 미리보기를 PDF로 내보내기",
            exportHtmlSaveDialogFilter: "HTML 문서 (*.html)|*.html",
            exportHtmlSaveDialogTitle: "Markdown 미리보기를 독립 실행형 HTML로 내보내기",
            pdfDialogTitle: "PDF로 내보내기 — 페이지 설정 및 여백",
            pdfPageFormatGroup: "페이지 형식",
            pdfPaperSizeLabel: "용지 크기:",
            pdfPaperSizeA4: "A4 (210 × 297 mm) — 권장",
            pdfPaperSizeLetter: "레터 / Letter (215.9 × 279.4 mm)",
            pdfPaperSizeLegal: "리갈 / Legal (215.9 × 355.6 mm)",
            pdfPaperSizeA3: "A3 (297 × 420 mm)",
            pdfPaperSizeA5: "A5 (148 × 210 mm)",
            pdfOrientationLabel: "용지 방향:",
            pdfOrientationPortrait: "세로 (Portrait)",
            pdfOrientationLandscape: "가로 (Landscape)",
            pdfMarginsGroup: "문서 여백",
            pdfMarginPresetLabel: "여백 기본값:",
            pdfMarginStandard: "표준 (10 mm)",
            pdfMarginNarrow: "좁게 (5 mm)",
            pdfMarginWide: "넓게 (20 mm)",
            pdfMarginNone: "여백 없음 (0 mm)",
            pdfMarginCustom: "사용자 지정 (mm)...",
            pdfMarginTopLabel: "위쪽 (mm):",
            pdfMarginBottomLabel: "아래쪽 (mm):",
            pdfMarginLeftLabel: "왼쪽 (mm):",
            pdfMarginRightLabel: "오른쪽 (mm):",
            pdfAppearanceGroup: "모양 옵션",
            pdfPrintBackgroundsCheckbox: "배경색 및 그래픽 인쇄 (코드 블록, 표, 인용문)",
            pdfPrintHeaderFooterCheckbox: "머리글 및 바닥글 포함 (날짜, 제목, 페이지 번호)",
            pdfBrowserPrintPreviewButton: "브라우저 인쇄 미리보기...",
            pdfSaveButton: "PDF 저장...",
            pdfCancelButton: "취소",
            settingsDialogTitle: "설정 — NppOmniMark",
            settingsLanguageGroup: "인터페이스 언어",
            settingsLanguageLabel: "언어:",
            settingsLanguageAutoOption: "자동 (시스템 언어)",
            settingsLanguageSpanishOption: "스페인어 (Español)",
            settingsLanguageEnglishOption: "영어 (English)",
            settingsLanguageValencianOption: "발렌시아어 (Valencià)",
            settingsLanguageFrenchOption: "프랑스어 (Français)",
            settingsLanguageGermanOption: "독일어 (Deutsch)",
            settingsLanguageCatalanOption: "카탈루냐어 (Català)",
            settingsLanguageItalianOption: "이탈리아어 (Italiano)",
            settingsLanguagePortugueseOption: "포르투갈어 (Português)",
            settingsLanguageSimplifiedChineseOption: "중국어 간체 (简体中文)",
            settingsLanguageRussianOption: "러시아어 (Русский)",
            settingsLanguageJapaneseOption: "일본어 (日本語)",
            settingsLanguageKoreanOption: "한국어",
            settingsBehaviorGroup: "동작 및 화면 표시",
            settingsAutoOpenMarkdownCheckbox: "Markdown 파일 (.md) 열 때 미리보기 자동 실행",
            settingsSyncScrollCheckbox: "편집기와 미리보기 간 스크롤 동기화",
            settingsShowHudCheckbox: "상단 진단 및 메트릭 표시줄 (HUD) 표시",
            settingsPerformanceGroup: "성능 및 진단",
            settingsHardwareAccelerationCheckbox: "WebView2에서 GPU 하드웨어 가속 사용",
            settingsHardwareAccelerationHint: "참고: GPU 가속 변경 사항은 Notepad++를 다시 시작한 후 적용됩니다.",
            settingsOpenDevToolsButton: "개발자 도구 (DevTools) 열기...",
            settingsSaveButton: "저장",
            settingsCancelButton: "취소",
            aboutDialogTitle: "NppOmniMark 정보",
            aboutSubtitle: "Notepad++용 실시간 Markdown 라이브 미리보기 엔진",
            aboutDescription: "Microsoft Edge WebView2 기반의 고성능 렌더링 엔진으로 GitHub Flavored Markdown (GFM), KaTeX 수식, Mermaid 다이어그램, 구문 강조, 비례 스크롤 동기화 및 기본 PDF/HTML 내보내기를 완전 오프라인으로 지원합니다.",
            aboutCloseButton: "확인",
            hwAccelEnabledMessage: "GPU 하드웨어 가속이 활성화되었습니다.\r\n\r\n변경 사항은 다음에 Notepad++를 시작할 때 적용됩니다.",
            hwAccelDisabledMessage: "GPU 하드웨어 가속이 비활성화되었습니다.\r\n\r\n변경 사항은 다음에 Notepad++를 시작할 때 적용됩니다.");

        /// <summary>
        /// Resolves the effective <see cref="AppLanguage"/> based on the specified user <paramref name="preference"/>
        /// and optional <paramref name="systemCulture"/> (defaults to <see cref="CultureInfo.CurrentUICulture"/>).
        /// </summary>
        public static AppLanguage ResolveEffectiveLanguage(AppLanguage preference, CultureInfo systemCulture = null)
        {
            if (preference != AppLanguage.Auto)
            {
                return preference;
            }

            CultureInfo culture = systemCulture ?? CultureInfo.CurrentUICulture;
            if (culture == null)
            {
                return AppLanguage.English;
            }

            string name = culture.Name ?? string.Empty;
            string iso = culture.TwoLetterISOLanguageName ?? string.Empty;

            if (name.IndexOf("valencia", StringComparison.OrdinalIgnoreCase) >= 0)
                return AppLanguage.Valencian;

            if (string.Equals(iso, "va", StringComparison.OrdinalIgnoreCase))
                return AppLanguage.Valencian;

            if (string.Equals(iso, "es", StringComparison.OrdinalIgnoreCase))
                return AppLanguage.Spanish;

            if (string.Equals(iso, "ca", StringComparison.OrdinalIgnoreCase))
                return AppLanguage.Catalan;

            if (string.Equals(iso, "fr", StringComparison.OrdinalIgnoreCase))
                return AppLanguage.French;

            if (string.Equals(iso, "de", StringComparison.OrdinalIgnoreCase))
                return AppLanguage.German;

            if (string.Equals(iso, "it", StringComparison.OrdinalIgnoreCase))
                return AppLanguage.Italian;

            if (string.Equals(iso, "pt", StringComparison.OrdinalIgnoreCase))
                return AppLanguage.Portuguese;

            if (string.Equals(iso, "zh", StringComparison.OrdinalIgnoreCase))
                return AppLanguage.SimplifiedChinese;

            if (string.Equals(iso, "ru", StringComparison.OrdinalIgnoreCase))
                return AppLanguage.Russian;

            if (string.Equals(iso, "ja", StringComparison.OrdinalIgnoreCase))
                return AppLanguage.Japanese;

            if (string.Equals(iso, "ko", StringComparison.OrdinalIgnoreCase))
                return AppLanguage.Korean;

            return AppLanguage.English;
        }

        /// <summary>
        /// Determines whether the effective UI language is Spanish based on the user's <paramref name="preference"/>
        /// and the operating system UI culture (<see cref="CultureInfo.CurrentUICulture"/> when <paramref name="systemCulture"/> is null).
        /// </summary>
        public static bool IsSpanish(AppLanguage preference, CultureInfo systemCulture = null)
        {
            return ResolveEffectiveLanguage(preference, systemCulture) == AppLanguage.Spanish;
        }

        /// <summary>
        /// Returns the two-letter ISO language code for the effective UI language.
        /// </summary>
        public static string GetEffectiveLanguageCode(AppLanguage preference, CultureInfo systemCulture = null)
        {
            AppLanguage effective = ResolveEffectiveLanguage(preference, systemCulture);
            switch (effective)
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

        /// <summary>
        /// Resolves the <see cref="LocalizedStrings"/> table for the specified <paramref name="preference"/>.
        /// </summary>
        public static LocalizedStrings Get(AppLanguage preference, CultureInfo systemCulture = null)
        {
            AppLanguage effective = ResolveEffectiveLanguage(preference, systemCulture);
            switch (effective)
            {
                case AppLanguage.Spanish: return Spanish;
                case AppLanguage.English: return English;
                case AppLanguage.Valencian: return Valencian;
                case AppLanguage.French: return French;
                case AppLanguage.German: return German;
                case AppLanguage.Catalan: return Catalan;
                case AppLanguage.Italian: return Italian;
                case AppLanguage.Portuguese: return Portuguese;
                case AppLanguage.SimplifiedChinese: return SimplifiedChinese;
                case AppLanguage.Russian: return Russian;
                case AppLanguage.Japanese: return Japanese;
                case AppLanguage.Korean: return Korean;
                default: return English;
            }
        }
    }
}
