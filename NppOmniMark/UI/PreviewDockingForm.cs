using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Kbg.NppPluginNET.PluginInfrastructure;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using NppOmniMark.Core.Abstractions;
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
        private readonly WebView2 _webView;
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
        public PreviewDockingForm(IEditorGateway editorGateway)
        {
            _editorGateway = editorGateway ?? throw new ArgumentNullException(nameof(editorGateway));

            // Configure Form for Notepad++ Docking Manager
            FormBorderStyle = FormBorderStyle.None;
            TopLevel = false;
            KeyPreview = true;
            ShowInTaskbar = false;
            Text = "Markdown Live Preview";

            // Initialize WinForms WebView2 control
            _webView = new WebView2
            {
                Dock = DockStyle.Fill,
                DefaultBackgroundColor = System.Drawing.Color.FromArgb(30, 30, 30)
            };

            Controls.Add(_webView);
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

                // 3. Create isolated CoreWebView2Environment
                CoreWebView2Environment env = await CoreWebView2Environment.CreateAsync(
                    browserExecutableFolder: null,
                    userDataFolder: udfPath,
                    options: null).ConfigureAwait(true);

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
                string sourcePath = string.IsNullOrWhiteSpace(suggestedSourcePath)
                    ? _editorGateway.GetCurrentDocumentMetadata().FilePath
                    : suggestedSourcePath;

                using (var dialog = CreateExportSaveDialog(sourcePath, ".pdf", "PDF Document (*.pdf)|*.pdf", "Export Markdown Preview to PDF"))
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(dialog.FileName))
                        return false;

                    CoreWebView2PrintSettings printSettings = _webView.CoreWebView2.Environment.CreatePrintSettings();
                    printSettings.ShouldPrintBackgrounds = true;
                    printSettings.ShouldPrintHeaderAndFooter = false;
                    printSettings.MarginTop = 0.4;
                    printSettings.MarginBottom = 0.4;
                    printSettings.MarginLeft = 0.4;
                    printSettings.MarginRight = 0.4;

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

                using (var dialog = CreateExportSaveDialog(sourcePath, ".html", "HTML Document (*.html)|*.html", "Export Markdown Preview to Standalone HTML"))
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

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            if (!_isDisposed)
            {
                _isDisposed = true;
                _isReady = false;

                if (disposing)
                {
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
