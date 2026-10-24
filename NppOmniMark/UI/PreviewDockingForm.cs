using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Kbg.NppPluginNET.PluginInfrastructure;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using NppOmniMark.Core.Abstractions;
using NppOmniMark.Core.Configuration;
using NppOmniMark.Core.Diagnostics;
using NppOmniMark.Core.Models;

namespace NppOmniMark.UI
{
    /// <summary>
    /// Dockable Windows Form hosting Microsoft Edge WebView2 inside Notepad++'s Docking Manager.
    /// Implements <see cref="IPreviewRenderer"/>, handling loader discovery, user data isolation,
    /// CORS-free offline virtual host mappings, security lockdowns, and bidirectionally synchronized IPC.
    /// </summary>
    public sealed class PreviewDockingForm : Form, IPreviewRenderer
    {
        private readonly IEditorGateway _editorGateway;
        private readonly PluginSettings _settings;
        private readonly WebView2 _webView;
        private readonly Panel _splashPanel;
        private readonly Label _splashTitleLabel;
        private readonly Label _splashSubtitleLabel;
        private readonly ProgressBar _splashProgressBar;
        private Timer _splashDismissTimer;
        private bool _isReady;
        private long _messageSequence;
        private bool _isInitializing;
        private bool _isDisposed;
        private string _pendingHtmlExportSourcePath = string.Empty;

        /// <inheritdoc />
        public bool IsReady => _isReady && !_isDisposed && _webView?.CoreWebView2 != null;

        /// <inheritdoc />
        public bool IsVisible => !_isDisposed && IsHandleCreated && Win32.IsWindowVisible(Handle) && ClientRectangle.Width > 0 && ClientRectangle.Height > 0;

        /// <inheritdoc />
        public event EventHandler<PreviewScrolledEventArgs> OnPreviewScrolled;

        /// <inheritdoc />
        public event EventHandler OnWebViewReady;

        /// <inheritdoc />
        public event EventHandler<string> OnExternalLinkRequested;

        /// <inheritdoc />
        public event EventHandler<bool> OnHudVisibilityChanged;

        /// <summary>
        /// Occurs when the user changes the WebView2 zoom level (e.g., via Ctrl + Mouse Wheel).
        /// </summary>
        public event EventHandler<double> OnZoomFactorChanged;

        /// <summary>
        /// Initializes a new instance of <see cref="PreviewDockingForm"/>.
        /// </summary>
        /// <param name="editorGateway">Gateway for editor state, config directory, and theme querying.</param>
        /// <param name="settings">Optional persistent settings instance for PDF export options.</param>
        public PreviewDockingForm(IEditorGateway editorGateway, PluginSettings settings = null)
        {
            _editorGateway = editorGateway ?? throw new ArgumentNullException(nameof(editorGateway));
            _settings = settings ?? PluginSettings.Load(_editorGateway.GetPluginsConfigDirectory());
            LocalizedStrings strings = Localization.Get(_settings.Language);

            // Configure Form for Notepad++ Docking Manager
            FormBorderStyle = FormBorderStyle.None;
            TopLevel = false;
            KeyPreview = true;
            ShowInTaskbar = false;
            Text = strings.DockingPanelTitle;

            Color initialBg = Color.FromArgb(30, 30, 30);
            Color initialFg = Color.FromArgb(212, 212, 212);
            Color initialMuted = Color.FromArgb(133, 133, 133);

            try
            {
                EditorTheme initialTheme = _editorGateway.GetCurrentEditorTheme();
                if (initialTheme != null)
                {
                    initialBg = Color.FromArgb(initialTheme.EditorBackground.R, initialTheme.EditorBackground.G, initialTheme.EditorBackground.B);
                    initialFg = Color.FromArgb(initialTheme.EditorForeground.R, initialTheme.EditorForeground.G, initialTheme.EditorForeground.B);
                    initialMuted = Color.FromArgb(initialTheme.MutedText.R, initialTheme.MutedText.G, initialTheme.MutedText.B);
                }
            }
            catch
            {
                // Use fallback dark palette if editor handles are not yet available
            }

            BackColor = initialBg;

            // Initialize WinForms WebView2 control
            _webView = new WebView2
            {
                Dock = DockStyle.Fill,
                DefaultBackgroundColor = initialBg
            };

            // Initialize native WinForms splash overlay so cold start has 0ms visual feedback
            _splashPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = initialBg,
                Visible = true
            };

            var centerGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 3,
                BackColor = Color.Transparent
            };
            centerGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            centerGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            centerGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            centerGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            centerGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            centerGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

            var stackPanel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                AutoSize = true,
                WrapContents = false,
                BackColor = Color.Transparent,
                Padding = new Padding(16)
            };

            _splashTitleLabel = new Label
            {
                Text = strings.SplashLoadingTitle,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold, GraphicsUnit.Point),
                ForeColor = initialFg,
                AutoSize = true,
                Anchor = AnchorStyles.None,
                TextAlign = ContentAlignment.MiddleCenter,
                Margin = new Padding(0, 0, 0, 6)
            };

            _splashSubtitleLabel = new Label
            {
                Text = strings.SplashLoadingSubtitle,
                Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point),
                ForeColor = initialMuted,
                AutoSize = true,
                Anchor = AnchorStyles.None,
                TextAlign = ContentAlignment.MiddleCenter,
                Margin = new Padding(0, 0, 0, 14)
            };

            _splashProgressBar = new ProgressBar
            {
                Style = ProgressBarStyle.Marquee,
                MarqueeAnimationSpeed = 25,
                Size = new Size(220, 6),
                Anchor = AnchorStyles.None,
                Margin = new Padding(0, 2, 0, 0)
            };

            stackPanel.Controls.Add(_splashTitleLabel);
            stackPanel.Controls.Add(_splashSubtitleLabel);
            stackPanel.Controls.Add(_splashProgressBar);
            centerGrid.Controls.Add(stackPanel, 1, 1);
            _splashPanel.Controls.Add(centerGrid);

            Controls.Add(_webView);
            Controls.Add(_splashPanel);
            _splashPanel.BringToFront();
        }

        /// <inheritdoc />
        public async Task InitializeAsync()
        {
            if (_isInitializing || _isReady || _isDisposed)
                return;

            _isInitializing = true;
            try
            {
                // 1. Locate and configure WebView2Loader.dll folder path
                ConfigureLoaderDllPath();

                // 2. Configure dedicated User Data Folder (EBWebView) inside %APPDATA%\Notepad++\plugins\config\NppOmniMark
                string udfPath = ResolveUserDataFolder();

                // 3. Create isolated CoreWebView2Environment (applying GPU acceleration preference)
                CoreWebView2EnvironmentOptions envOptions = null;
                if (_settings != null && !_settings.HardwareAccelerationEnabled)
                {
                    envOptions = new CoreWebView2EnvironmentOptions
                    {
                        AdditionalBrowserArguments = "--disable-gpu"
                    };
                    PluginLog.Info("GPU hardware acceleration disabled via settings (--disable-gpu).");
                }

                CoreWebView2Environment env = await CoreWebView2Environment.CreateAsync(
                    browserExecutableFolder: null,
                    userDataFolder: udfPath,
                    options: envOptions).ConfigureAwait(true);

                // 4. Initialize CoreWebView2 on the WinForms control
                await _webView.EnsureCoreWebView2Async(env).ConfigureAwait(true);

                // 5. Configure security lockdowns, context menus, and developer tools
                ConfigureSecurityAndSettings();

                // 6. Set up Virtual Host Name to Folder Mappings (Offline-First GFM + relative workspace assets)
                ConfigureVirtualHostMappings();

                // 7. Subscribe to lifecycle and IPC events
                _webView.CoreWebView2.WebMessageReceived += HandleWebMessageReceived;
                _webView.CoreWebView2.NavigationStarting += HandleNavigationStarting;
                _webView.CoreWebView2.NewWindowRequested += HandleNewWindowRequested;
                _webView.ZoomFactorChanged += HandleZoomFactorChanged;

                // 8. Navigate to the local diagnostic/rendering index page
                _webView.CoreWebView2.Navigate(PreviewHosts.EntryPageUrl);
                PluginLog.Info("Navigating preview to: " + PreviewHosts.EntryPageUrl);
            }
            catch (Exception ex)
            {
                PluginLog.Error("PreviewDockingForm.InitializeAsync", ex);
            }
            finally
            {
                _isInitializing = false;
            }
        }

        /// <summary>
        /// Applies a saved zoom factor to the WebView2 control.
        /// </summary>
        /// <param name="zoomFactor">Zoom factor between 0.25 and 4.0.</param>
        public void SetZoomFactor(double zoomFactor)
        {
            if (_isDisposed || _webView == null)
                return;

            try
            {
                if (zoomFactor >= 0.25 && zoomFactor <= 4.0 && Math.Abs(_webView.ZoomFactor - zoomFactor) > 0.001)
                {
                    _webView.ZoomFactor = zoomFactor;
                }
            }
            catch (Exception ex)
            {
                PluginLog.Error("PreviewDockingForm.SetZoomFactor", ex);
            }
        }

        /// <inheritdoc />
        public void SendMarkdownUpdate(RenderMarkdownPayload payload)
        {
            if (!IsReady || payload == null)
                return;

            try
            {
                long seq = ++_messageSequence;
                double sentAt = FastJsonSerializer.GetUnixTimeMilliseconds();
                string json = FastJsonSerializer.SerializeRenderMarkdown(payload, seq, sentAt);
                _webView.CoreWebView2.PostWebMessageAsJson(json);

                ScheduleDismissSplashOverlay();
            }
            catch (Exception ex)
            {
                PluginLog.Error("PreviewDockingForm.SendMarkdownUpdate", ex);
            }
        }

        /// <inheritdoc />
        public void SendScrollSync(SyncScrollPayload payload)
        {
            if (!IsReady || payload == null)
                return;

            try
            {
                long seq = ++_messageSequence;
                double sentAt = FastJsonSerializer.GetUnixTimeMilliseconds();
                string json = FastJsonSerializer.SerializeSyncScroll(payload, seq, sentAt);
                _webView.CoreWebView2.PostWebMessageAsJson(json);
            }
            catch (Exception ex)
            {
                PluginLog.Error("PreviewDockingForm.SendScrollSync", ex);
            }
        }

        /// <inheritdoc />
        public void SendThemeUpdate(EditorTheme theme)
        {
            if (theme != null && !_isDisposed)
            {
                Color bg = Color.FromArgb(theme.EditorBackground.R, theme.EditorBackground.G, theme.EditorBackground.B);
                Color fg = Color.FromArgb(theme.EditorForeground.R, theme.EditorForeground.G, theme.EditorForeground.B);
                Color muted = Color.FromArgb(theme.MutedText.R, theme.MutedText.G, theme.MutedText.B);

                BackColor = bg;
                if (_webView != null)
                {
                    _webView.DefaultBackgroundColor = bg;
                }
                if (_splashPanel != null)
                {
                    _splashPanel.BackColor = bg;
                    _splashTitleLabel.ForeColor = fg;
                    _splashSubtitleLabel.ForeColor = muted;
                }
            }

            if (!IsReady || theme == null)
                return;

            try
            {
                long seq = ++_messageSequence;
                double sentAt = FastJsonSerializer.GetUnixTimeMilliseconds();
                string json = FastJsonSerializer.SerializeApplyTheme(new ApplyThemePayload(theme), seq, sentAt);
                _webView.CoreWebView2.PostWebMessageAsJson(json);
            }
            catch (Exception ex)
            {
                PluginLog.Error("PreviewDockingForm.SendThemeUpdate", ex);
            }
        }

        /// <inheritdoc />
        public void SendHudVisibility(bool visible)
        {
            if (!IsReady)
                return;

            try
            {
                long seq = ++_messageSequence;
                double sentAt = FastJsonSerializer.GetUnixTimeMilliseconds();
                string json = FastJsonSerializer.SerializeSetHudVisible(visible, seq, sentAt);
                _webView.CoreWebView2.PostWebMessageAsJson(json);
            }
            catch (Exception ex)
            {
                PluginLog.Error("PreviewDockingForm.SendHudVisibility", ex);
            }
        }

        /// <summary>
        /// Dispatches a serialized <c>SET_LANGUAGE</c> envelope to WebView2 to synchronize the UI locale.
        /// </summary>
        /// <param name="languageCode">Two-letter ISO language code (<c>"es"</c> or <c>"en"</c>).</param>
        public void SendLanguageUpdate(string languageCode)
        {
            if (!IsReady)
                return;

            try
            {
                long seq = ++_messageSequence;
                double sentAt = FastJsonSerializer.GetUnixTimeMilliseconds();
                string json = FastJsonSerializer.SerializeSetLanguage(languageCode, seq, sentAt);
                _webView.CoreWebView2.PostWebMessageAsJson(json);
            }
            catch (Exception ex)
            {
                PluginLog.Error("PreviewDockingForm.SendLanguageUpdate", ex);
            }
        }

        /// <summary>
        /// Refreshes native WinForms labels and captions to match the current language in <see cref="PluginSettings"/>.
        /// </summary>
        public void UpdateLocalizedUi()
        {
            if (_isDisposed)
                return;

            LocalizedStrings strings = Localization.Get(_settings != null ? _settings.Language : AppLanguage.Auto);
            Text = strings.DockingPanelTitle;
            if (_splashTitleLabel != null)
            {
                _splashTitleLabel.Text = strings.SplashLoadingTitle;
            }
            if (_splashSubtitleLabel != null)
            {
                _splashSubtitleLabel.Text = strings.SplashLoadingSubtitle;
            }
        }

        /// <inheritdoc />
        public void UpdateWorkspaceMapping(string directoryPath)
        {
            if (_isDisposed || _webView?.CoreWebView2 == null)
                return;

            try
            {
                if (!string.IsNullOrEmpty(directoryPath) && Directory.Exists(directoryPath))
                {
                    _webView.CoreWebView2.SetVirtualHostNameToFolderMapping(
                        PreviewHosts.WorkspaceHostName,
                        directoryPath,
                        CoreWebView2HostResourceAccessKind.Allow);
                    PluginLog.Info("Mapped workspace virtual host to: " + directoryPath);
                }
                else
                {
                    try
                    {
                        _webView.CoreWebView2.ClearVirtualHostNameToFolderMapping(PreviewHosts.WorkspaceHostName);
                    }
                    catch
                    {
                        // Clearing an unmapped host can throw; safe to ignore
                    }
                }
            }
            catch (Exception ex)
            {
                PluginLog.Error("PreviewDockingForm.UpdateWorkspaceMapping", ex);
            }
        }

        /// <inheritdoc />
        public async Task<bool> ExportToPdfInteractiveAsync(string suggestedSourcePath)
        {
            if (!IsReady)
                return false;

            try
            {
                bool openBrowserPreview = false;
                using (var optionsDialog = new PdfExportOptionsDialog(_settings))
                {
                    if (optionsDialog.ShowDialog(this) != DialogResult.OK)
                        return false;

                    _settings.Save();
                    openBrowserPreview = optionsDialog.OpenBrowserPrintPreviewRequested;
                }

                if (openBrowserPreview)
                {
                    _webView.CoreWebView2.ShowPrintUI(CoreWebView2PrintDialogKind.Browser);
                    return true;
                }

                string sourcePath = string.IsNullOrWhiteSpace(suggestedSourcePath)
                    ? _editorGateway.GetCurrentDocumentMetadata().FilePath
                    : suggestedSourcePath;

                LocalizedStrings strings = Localization.Get(_settings != null ? _settings.Language : AppLanguage.Auto);
                using (var dialog = CreateExportSaveDialog(sourcePath, ".pdf", strings.ExportPdfSaveDialogFilter, strings.ExportPdfSaveDialogTitle))
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(dialog.FileName))
                        return false;

                    CoreWebView2PrintSettings printSettings = _webView.CoreWebView2.Environment.CreatePrintSettings();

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

                    bool succeeded = await _webView.CoreWebView2.PrintToPdfAsync(dialog.FileName, printSettings).ConfigureAwait(true);
                    if (succeeded)
                    {
                        PluginLog.Info("Exported PDF successfully to: " + dialog.FileName);
                    }
                    else
                    {
                        PluginLog.Warn("CoreWebView2.PrintToPdfAsync returned false for: " + dialog.FileName);
                    }
                    return succeeded;
                }
            }
            catch (Exception ex)
            {
                PluginLog.Error("PreviewDockingForm.ExportToPdfInteractiveAsync", ex);
                return false;
            }
        }

        /// <inheritdoc />
        public void RequestHtmlExport(string suggestedSourcePath)
        {
            if (!IsReady)
                return;

            try
            {
                _pendingHtmlExportSourcePath = string.IsNullOrWhiteSpace(suggestedSourcePath)
                    ? _editorGateway.GetCurrentDocumentMetadata().FilePath
                    : suggestedSourcePath;

                long seq = ++_messageSequence;
                double sentAt = FastJsonSerializer.GetUnixTimeMilliseconds();
                string json = FastJsonSerializer.SerializeRequestHtmlExport(seq, sentAt);
                _webView.CoreWebView2.PostWebMessageAsJson(json);
            }
            catch (Exception ex)
            {
                PluginLog.Error("PreviewDockingForm.RequestHtmlExport", ex);
            }
        }

        /// <inheritdoc />
        public void OpenDevTools()
        {
            if (!_isDisposed && _webView?.CoreWebView2 != null)
            {
                _webView.CoreWebView2.OpenDevToolsWindow();
            }
        }

        private void ConfigureLoaderDllPath()
        {
            try
            {
                string pluginDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? string.Empty;
                bool is64 = (IntPtr.Size == 8);
                string arch = is64 ? "x64" : "x86";

                string[] candidatePaths = new[]
                {
                    Path.Combine(pluginDir, "runtimes", is64 ? "win-x64" : "win-x86", "native"),
                    Path.Combine(pluginDir, arch),
                    pluginDir
                };

                foreach (string candidate in candidatePaths)
                {
                    string loaderFile = Path.Combine(candidate, "WebView2Loader.dll");
                    if (File.Exists(loaderFile))
                    {
                        CoreWebView2Environment.SetLoaderDllFolderPath(candidate);
                        PluginLog.Info("Configured WebView2Loader path: " + candidate);
                        return;
                    }
                }

                PluginLog.Warn("WebView2Loader.dll was not found in standard subdirectories under: " + pluginDir);
            }
            catch (Exception ex)
            {
                PluginLog.Error("PreviewDockingForm.ConfigureLoaderDllPath", ex);
            }
        }

        private string ResolveUserDataFolder()
        {
            string configDir = _editorGateway.GetPluginsConfigDirectory();
            if (string.IsNullOrEmpty(configDir))
            {
                configDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Notepad++",
                    "plugins",
                    "config");
            }

            string udfPath = Path.Combine(configDir, "NppOmniMark", "EBWebView");
            if (!Directory.Exists(udfPath))
            {
                Directory.CreateDirectory(udfPath);
            }

            return udfPath;
        }

        private void ConfigureSecurityAndSettings()
        {
            CoreWebView2Settings settings = _webView.CoreWebView2.Settings;
            settings.IsStatusBarEnabled = false;
            settings.AreDefaultContextMenusEnabled = false;
            settings.IsBuiltInErrorPageEnabled = false;
            settings.AreDevToolsEnabled = true;
        }

        private void ConfigureVirtualHostMappings()
        {
            string pluginDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? string.Empty;
            string assetsDir = Path.Combine(pluginDir, "assets");

            if (!Directory.Exists(assetsDir))
            {
                Directory.CreateDirectory(assetsDir);
            }

            _webView.CoreWebView2.SetVirtualHostNameToFolderMapping(
                PreviewHosts.AssetsHostName,
                assetsDir,
                CoreWebView2HostResourceAccessKind.Allow);

            PluginLog.Info("Mapped assets virtual host to: " + assetsDir);
        }

        private void HandleWebMessageReceived(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            try
            {
                string rawJson = e.WebMessageAsJson;
                if (string.IsNullOrEmpty(rawJson))
                {
                    rawJson = e.TryGetWebMessageAsString();
                }

                if (string.IsNullOrEmpty(rawJson))
                    return;

                if (!FastJsonSerializer.TryDeserialize(rawJson, out IncomingMessage message))
                    return;

                switch (message.Kind)
                {
                    case IncomingMessageKind.WebViewReady:
                        _isReady = true;
                        OnWebViewReady?.Invoke(this, EventArgs.Empty);
                        ScheduleDismissSplashOverlay();
                        break;

                    case IncomingMessageKind.PreviewScrolled:
                        if (message.HasLine)
                        {
                            OnPreviewScrolled?.Invoke(this, new PreviewScrolledEventArgs(message.Line));
                        }
                        break;

                    case IncomingMessageKind.OpenExternalLink:
                        if (!string.IsNullOrEmpty(message.Url))
                        {
                            OnExternalLinkRequested?.Invoke(this, message.Url);
                        }
                        break;

                    case IncomingMessageKind.ExportPdfRequested:
                        _ = ExportToPdfInteractiveAsync(_editorGateway.GetCurrentDocumentMetadata().FilePath);
                        break;

                    case IncomingMessageKind.ExportHtmlRequested:
                        RequestHtmlExport(_editorGateway.GetCurrentDocumentMetadata().FilePath);
                        break;

                    case IncomingMessageKind.HtmlExportReady:
                        if (!string.IsNullOrEmpty(message.Html))
                        {
                            SaveExportedHtmlInteractive(message.Html, _pendingHtmlExportSourcePath);
                        }
                        break;

                    case IncomingMessageKind.HudVisibilityChanged:
                        if (message.HasVisible)
                        {
                            OnHudVisibilityChanged?.Invoke(this, message.Visible);
                        }
                        break;
                }
            }
            catch (Exception ex)
            {
                PluginLog.Error("PreviewDockingForm.HandleWebMessageReceived", ex);
            }
        }

        private void SaveExportedHtmlInteractive(string htmlContent, string suggestedSourcePath)
        {
            try
            {
                string sourcePath = string.IsNullOrWhiteSpace(suggestedSourcePath)
                    ? _editorGateway.GetCurrentDocumentMetadata().FilePath
                    : suggestedSourcePath;

                LocalizedStrings strings = Localization.Get(_settings != null ? _settings.Language : AppLanguage.Auto);
                using (var dialog = CreateExportSaveDialog(sourcePath, ".html", strings.ExportHtmlSaveDialogFilter, strings.ExportHtmlSaveDialogTitle))
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(dialog.FileName))
                        return;

                    File.WriteAllText(dialog.FileName, htmlContent, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
                    PluginLog.Info("Exported standalone HTML successfully to: " + dialog.FileName);
                }
            }
            catch (Exception ex)
            {
                PluginLog.Error("PreviewDockingForm.SaveExportedHtmlInteractive", ex);
            }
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
                    // Ignore invalid path characters from unsaved buffer captions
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

        private void HandleZoomFactorChanged(object sender, EventArgs e)
        {
            if (_isDisposed || _webView == null)
                return;

            try
            {
                OnZoomFactorChanged?.Invoke(this, _webView.ZoomFactor);
            }
            catch (Exception ex)
            {
                PluginLog.Error("PreviewDockingForm.HandleZoomFactorChanged", ex);
            }
        }

        private void HandleNavigationStarting(object sender, CoreWebView2NavigationStartingEventArgs e)
        {
            if (string.IsNullOrEmpty(e.Uri))
                return;

            // Allow initial navigation to our virtual host
            if (e.Uri.StartsWith(PreviewHosts.AssetsBaseUrl, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(e.Uri, "about:blank", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            // Cancel external navigation within the preview panel and open externally
            e.Cancel = true;
            OnExternalLinkRequested?.Invoke(this, e.Uri);
        }

        private void HandleNewWindowRequested(object sender, CoreWebView2NewWindowRequestedEventArgs e)
        {
            e.Handled = true;
            if (!string.IsNullOrEmpty(e.Uri))
            {
                OnExternalLinkRequested?.Invoke(this, e.Uri);
            }
        }

        private void ScheduleDismissSplashOverlay()
        {
            if (_isDisposed || _splashPanel == null || !_splashPanel.Visible)
                return;

            if (_splashDismissTimer != null)
                return;

            _splashDismissTimer = new Timer
            {
                Interval = 35
            };
            _splashDismissTimer.Tick += (_, __) =>
            {
                if (_splashDismissTimer != null)
                {
                    _splashDismissTimer.Stop();
                    _splashDismissTimer.Dispose();
                    _splashDismissTimer = null;
                }

                if (!_isDisposed && _splashPanel != null && _splashPanel.Visible)
                {
                    _splashProgressBar.Style = ProgressBarStyle.Blocks;
                    _splashPanel.Visible = false;
                    _splashPanel.SendToBack();
                }
            };
            _splashDismissTimer.Start();
        }

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            if (!_isDisposed)
            {
                _isDisposed = true;
                _isReady = false;

                if (disposing)
                {
                    if (_splashDismissTimer != null)
                    {
                        _splashDismissTimer.Stop();
                        _splashDismissTimer.Dispose();
                        _splashDismissTimer = null;
                    }

                    if (_splashPanel != null)
                    {
                        _splashPanel.Dispose();
                    }

                    if (_webView != null)
                    {
                        _webView.ZoomFactorChanged -= HandleZoomFactorChanged;
                        if (_webView.CoreWebView2 != null)
                        {
                            _webView.CoreWebView2.WebMessageReceived -= HandleWebMessageReceived;
                            _webView.CoreWebView2.NavigationStarting -= HandleNavigationStarting;
                            _webView.CoreWebView2.NewWindowRequested -= HandleNewWindowRequested;
                        }

                        _webView.Dispose();
                    }
                }
            }

            base.Dispose(disposing);
        }
    }
}
