using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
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

        /// <inheritdoc />
        public bool IsReady => _isReady && !_isDisposed && _webView?.CoreWebView2 != null;

        /// <inheritdoc />
        public bool IsVisible => Visible && !IsDisposed && ClientRectangle.Width > 0 && ClientRectangle.Height > 0;

        /// <inheritdoc />
        public event EventHandler<PreviewScrolledEventArgs> OnPreviewScrolled;

        /// <inheritdoc />
        public event EventHandler OnWebViewReady;

        /// <inheritdoc />
        public event EventHandler<string> OnExternalLinkRequested;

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
        public void OpenDevTools()
        {
            if (IsReady)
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

#if DEBUG
            settings.AreDevToolsEnabled = true;
#else
            settings.AreDevToolsEnabled = false;
#endif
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
                }
            }
            catch (Exception ex)
            {
                PluginLog.Error("PreviewDockingForm.HandleWebMessageReceived", ex);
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
                    if (_webView?.CoreWebView2 != null)
                    {
                        _webView.CoreWebView2.WebMessageReceived -= HandleWebMessageReceived;
                        _webView.CoreWebView2.NavigationStarting -= HandleNavigationStarting;
                        _webView.CoreWebView2.NewWindowRequested -= HandleNewWindowRequested;
                    }

                    _webView?.Dispose();
                }
            }

            base.Dispose(disposing);
        }
    }
}
