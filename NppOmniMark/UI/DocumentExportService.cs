using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using NppOmniMark.Core.Abstractions;
using NppOmniMark.Core.Configuration;
using NppOmniMark.Core.Diagnostics;

namespace NppOmniMark.UI
{
    /// <summary>
    /// Handles interactive PDF and standalone HTML export dialogs and file output.
    /// </summary>
    internal sealed class DocumentExportService
    {
        private readonly IEditorGateway _editorGateway;
        private readonly PluginSettings _settings;
        private readonly IWin32Window _dialogOwner;
        private string _pendingHtmlExportSourcePath = string.Empty;

        public DocumentExportService(IEditorGateway editorGateway, PluginSettings settings, IWin32Window dialogOwner)
        {
            _editorGateway = editorGateway ?? throw new ArgumentNullException(nameof(editorGateway));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _dialogOwner = dialogOwner ?? throw new ArgumentNullException(nameof(dialogOwner));
        }

        /// <summary>
        /// Captures the source document path before asking WebView2 to build a standalone HTML snapshot.
        /// </summary>
        public void CaptureHtmlExportSourcePath(string suggestedSourcePath)
        {
            _pendingHtmlExportSourcePath = ResolveSourcePath(suggestedSourcePath);
        }

        /// <summary>
        /// Prompts for PDF layout options and saves the rendered document via CoreWebView2.PrintToPdfAsync.
        /// </summary>
        public async Task<bool> ExportToPdfInteractiveAsync(CoreWebView2 coreWebView2, string suggestedSourcePath)
        {
            if (coreWebView2 == null)
                return false;

            try
            {
                bool openBrowserPreview;
                using (var optionsDialog = new PdfExportOptionsDialog(_settings))
                {
                    if (optionsDialog.ShowDialog(_dialogOwner) != DialogResult.OK)
                        return false;

                    _settings.Save();
                    openBrowserPreview = optionsDialog.OpenBrowserPrintPreviewRequested;
                }

                if (openBrowserPreview)
                {
                    coreWebView2.ShowPrintUI(CoreWebView2PrintDialogKind.Browser);
                    return true;
                }

                string sourcePath = ResolveSourcePath(suggestedSourcePath);
                LocalizedStrings strings = Localization.Get(_settings.Language);
                using (var dialog = CreateExportSaveDialog(sourcePath, ".pdf", strings.ExportPdfSaveDialogFilter, strings.ExportPdfSaveDialogTitle))
                {
                    if (dialog.ShowDialog(_dialogOwner) != DialogResult.OK || string.IsNullOrWhiteSpace(dialog.FileName))
                        return false;

                    CoreWebView2PrintSettings printSettings = coreWebView2.Environment.CreatePrintSettings();

                    _settings.GetPageDimensionsInInches(out double pageWidthInches, out double pageHeightInches);
                    _settings.GetEffectiveMarginsInInches(
                        out double marginTopInches,
                        out double marginBottomInches,
                        out double marginLeftInches,
                        out double marginRightInches);

                    printSettings.PageWidth = pageWidthInches;
                    printSettings.PageHeight = pageHeightInches;
                    printSettings.Orientation = _settings.PdfOrientation == PdfPageOrientation.Landscape
                        ? CoreWebView2PrintOrientation.Landscape
                        : CoreWebView2PrintOrientation.Portrait;
                    printSettings.MarginTop = marginTopInches;
                    printSettings.MarginBottom = marginBottomInches;
                    printSettings.MarginLeft = marginLeftInches;
                    printSettings.MarginRight = marginRightInches;
                    printSettings.ShouldPrintBackgrounds = _settings.PdfPrintBackgrounds;
                    printSettings.ShouldPrintHeaderAndFooter = _settings.PdfPrintHeaderAndFooter;

                    bool succeeded = await coreWebView2.PrintToPdfAsync(dialog.FileName, printSettings).ConfigureAwait(true);
                    if (succeeded)
                        PluginLog.Info("Exported PDF successfully to: " + dialog.FileName);
                    else
                        PluginLog.Warn("CoreWebView2.PrintToPdfAsync returned false for: " + dialog.FileName);

                    return succeeded;
                }
            }
            catch (Exception ex)
            {
                PluginLog.Error("DocumentExportService.ExportToPdfInteractiveAsync", ex);
                return false;
            }
        }

        /// <summary>
        /// Prompts for a target path and writes the standalone HTML snapshot received from WebView2.
        /// </summary>
        public void SaveExportedHtmlInteractive(string htmlContent)
        {
            if (string.IsNullOrEmpty(htmlContent))
                return;

            // Consume and clear the captured path so subsequent exports always use the active tab.
            string capturedPath = _pendingHtmlExportSourcePath;
            _pendingHtmlExportSourcePath = string.Empty;

            try
            {
                string sourcePath = ResolveSourcePath(capturedPath);
                LocalizedStrings strings = Localization.Get(_settings.Language);
                using (var dialog = CreateExportSaveDialog(sourcePath, ".html", strings.ExportHtmlSaveDialogFilter, strings.ExportHtmlSaveDialogTitle))
                {
                    if (dialog.ShowDialog(_dialogOwner) != DialogResult.OK || string.IsNullOrWhiteSpace(dialog.FileName))
                        return;

                    File.WriteAllText(dialog.FileName, htmlContent, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
                    PluginLog.Info("Exported standalone HTML successfully to: " + dialog.FileName);
                }
            }
            catch (Exception ex)
            {
                PluginLog.Error("DocumentExportService.SaveExportedHtmlInteractive", ex);
            }
        }

        private string ResolveSourcePath(string suggestedSourcePath)
        {
            return string.IsNullOrWhiteSpace(suggestedSourcePath)
                ? _editorGateway.GetCurrentDocumentMetadata().FilePath
                : suggestedSourcePath;
        }

        private static SaveFileDialog CreateExportSaveDialog(string sourceFilePath, string targetExtension, string filter, string title)
        {
            string defaultFileName = "document" + targetExtension;
            string initialDirectory = string.Empty;

            if (!string.IsNullOrWhiteSpace(sourceFilePath))
            {
                try
                {
                    string baseName = Path.GetFileNameWithoutExtension(sourceFilePath);
                    if (!string.IsNullOrWhiteSpace(baseName))
                    {
                        defaultFileName = baseName + targetExtension;
                    }

                    string dir = Path.GetDirectoryName(sourceFilePath);
                    if (!string.IsNullOrWhiteSpace(dir) && Directory.Exists(dir))
                    {
                        initialDirectory = dir;
                    }
                }
                catch (ArgumentException)
                {
                    // Ignore invalid path characters from unsaved buffer captions.
                }
            }

            var dialog = new SaveFileDialog
            {
                Title = title,
                Filter = filter,
                DefaultExt = targetExtension.TrimStart('.'),
                FileName = defaultFileName,
                AddExtension = true,
                OverwritePrompt = true
            };

            if (!string.IsNullOrEmpty(initialDirectory))
            {
                dialog.InitialDirectory = initialDirectory;
            }

            return dialog;
        }
    }
}
