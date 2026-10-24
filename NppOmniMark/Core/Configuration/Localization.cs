using System;
using System.Globalization;

namespace NppOmniMark.Core.Configuration
{
    /// <summary>
    /// Supported UI language preferences for NppOmniMark.
    /// </summary>
    public enum AppLanguage
    {
        /// <summary>Automatically detects the language from the operating system UI culture (Spanish if "es", English fallback otherwise).</summary>
        Auto = 0,

        /// <summary>Spanish ("es").</summary>
        Spanish = 1,

        /// <summary>English ("en").</summary>
        English = 2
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
        /// Returns the localized notification message shown when GPU hardware acceleration is toggled.
        /// </summary>
        public string FormatHardwareAccelerationChangedMessage(bool enabled)
        {
            return enabled ? _hwAccelEnabledMessage : _hwAccelDisabledMessage;
        }
    }

    /// <summary>
    /// Provides zero-dependency localization for Spanish ("es") and English ("en") with automatic OS UI culture detection.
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
            settingsLanguageEnglishOption: "English (Inglés)",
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
            settingsLanguageSpanishOption: "Español (Spanish)",
            settingsLanguageEnglishOption: "English",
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
        /// Determines whether the effective UI language is Spanish based on the user's <paramref name="preference"/>
        /// and the operating system UI culture (<see cref="CultureInfo.CurrentUICulture"/> when <paramref name="systemCulture"/> is null).
        /// </summary>
        public static bool IsSpanish(AppLanguage preference, CultureInfo systemCulture = null)
        {
            switch (preference)
            {
                case AppLanguage.Spanish:
                    return true;
                case AppLanguage.English:
                    return false;
                case AppLanguage.Auto:
                default:
                    CultureInfo culture = systemCulture ?? CultureInfo.CurrentUICulture;
                    if (culture == null)
                        return false;

                    return string.Equals(culture.TwoLetterISOLanguageName, "es", StringComparison.OrdinalIgnoreCase);
            }
        }

        /// <summary>
        /// Returns the two-letter ISO language code (<c>"es"</c> or <c>"en"</c>) for the effective UI language.
        /// </summary>
        public static string GetEffectiveLanguageCode(AppLanguage preference, CultureInfo systemCulture = null)
        {
            return IsSpanish(preference, systemCulture) ? "es" : "en";
        }

        /// <summary>
        /// Resolves the <see cref="LocalizedStrings"/> table for the specified <paramref name="preference"/>.
        /// </summary>
        public static LocalizedStrings Get(AppLanguage preference, CultureInfo systemCulture = null)
        {
            return IsSpanish(preference, systemCulture) ? Spanish : English;
        }
    }
}
