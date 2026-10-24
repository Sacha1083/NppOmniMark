using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Kbg.NppPluginNET.PluginInfrastructure;
using NppOmniMark.Core.Configuration;
using NppOmniMark.Core.Diagnostics;
using NppOmniMark.Core.Pipeline;
using NppOmniMark.Infrastructure;
using NppOmniMark.UI;

namespace NppOmniMark
{
    /// <summary>
    /// Composition root and native entry point orchestrating plugin commands, docking window registration,
    /// persistent user settings, PDF/HTML exports, and surgical Scintilla/Notepad++ notification filtering.
    /// </summary>
    public static class Main
    {
        public const string PluginName = "NppOmniMark";

        private const int CmdTogglePreview = 0;
        private const int CmdSyncScroll = 1;
        private const int CmdAutoOpenMarkdown = 2;
        private const int CmdHardwareAcceleration = 3;
        private const int CmdExportPdf = 4;
        private const int CmdExportHtml = 5;
        private const int CmdOpenDevTools = 6;

        private static ScintillaGateway _editorGateway;
        private static PreviewDockingForm _dockingForm;
        private static PreviewCoordinator _coordinator;
        private static PluginSettings _settings;
        private static Icon _tabIcon;
        private static IntPtr _ptrNppTbData = IntPtr.Zero;
        private static bool _scrollSyncEnabled = true;

        /// <summary>
        /// Initializes the plugin command menu, loads persistent settings, and sets up assembly dependency resolution.
        /// Called by unmanaged export <c>setInfo</c> during Notepad++ startup.
        /// </summary>
        public static void CommandMenuInit()
        {
            AppDomain.CurrentDomain.AssemblyResolve += ResolvePluginDependencies;

            _editorGateway = new ScintillaGateway();
            _settings = PluginSettings.Load(_editorGateway.GetPluginsConfigDirectory());
            _scrollSyncEnabled = _settings.SyncScrollEnabled;

            // Command 0: Toggle Markdown Live Preview
            PluginBase.SetCommand(
                CmdTogglePreview,
                "Toggle Markdown Live Preview",
                TogglePreview,
                new ShortcutKey(true, true, false, Keys.M), // Ctrl + Alt + M
                false);

            // Command 1: Synchronize Scroll
            PluginBase.SetCommand(
                CmdSyncScroll,
                "Synchronize Scroll",
                ToggleScrollSync,
                new ShortcutKey(false, false, false, Keys.None),
                _scrollSyncEnabled);

            // Command 2: Auto-Open on Markdown Files
            PluginBase.SetCommand(
                CmdAutoOpenMarkdown,
                "Auto-Open on Markdown Files",
                ToggleAutoOpenMarkdown,
                new ShortcutKey(false, false, false, Keys.None),
                _settings.AutoOpenOnMarkdownFiles);

            // Command 3: Enable GPU Hardware Acceleration
            PluginBase.SetCommand(
                CmdHardwareAcceleration,
                "Enable GPU Acceleration",
                ToggleHardwareAcceleration,
                new ShortcutKey(false, false, false, Keys.None),
                _settings.HardwareAccelerationEnabled);

            // Command 4: Export to PDF...
            PluginBase.SetCommand(
                CmdExportPdf,
                "Export to PDF...",
                ExportToPdf,
                new ShortcutKey(false, false, false, Keys.None),
                false);

            // Command 5: Export to HTML...
            PluginBase.SetCommand(
                CmdExportHtml,
                "Export to HTML...",
                ExportToHtml,
                new ShortcutKey(false, false, false, Keys.None),
                false);

            // Command 6: Open Chromium DevTools (Debug)
            PluginBase.SetCommand(
                CmdOpenDevTools,
                "Open DevTools (Debug)",
                OpenDevTools,
                new ShortcutKey(false, false, false, Keys.None),
                false);
        }

        /// <summary>
        /// Registers toolbar icons if requested by Notepad++.
        /// </summary>
        public static void SetToolBarIcons()
        {
            // Toolbar icons can be registered here in future phases
        }

        /// <summary>
        /// Surgical notification filter routing high-frequency Scintilla and Notepad++ events.
        /// Evaluates strict bitmasks on SCN_MODIFIED and SCN_UPDATEUI to eliminate redundant CPU cycles.
        /// </summary>
        /// <param name="nc">The blittable Scintilla / Notepad++ notification structure.</param>
        public static void OnNotification(ScNotification nc)
        {
            uint code = nc.Header.Code;

            switch (code)
            {
                // 1. Text modification: STRICT bitmask filtering.
                // Ignore styling (SC_MOD_CHANGESTYLE), folding, annotations, or lexer mutations completely!
                case (uint)SciMsg.SCN_MODIFIED:
                {
                    const int textModMask = (int)(SciMsg.SC_MOD_INSERTTEXT | SciMsg.SC_MOD_DELETETEXT);
                    if ((nc.ModificationType & textModMask) != 0)
                    {
                        _coordinator?.HandleDocumentModified();
                    }
                    break;
                }

                // 2. Viewport and Selection updates: STRICT bitmask filtering.
                // React only to vertical scroll or cursor position changes.
                case (uint)SciMsg.SCN_UPDATEUI:
                {
                    if (_scrollSyncEnabled)
                    {
                        const int updateMask = (int)(SciMsg.SC_UPDATE_V_SCROLL | SciMsg.SC_UPDATE_SELECTION);
                        if ((nc.Updated & updateMask) != 0)
                        {
                            _coordinator?.HandleViewportUpdated();
                        }
                    }
                    break;
                }

                // 3. Tab switching and buffer lifecycle events
                case (uint)NppMsg.NPPN_BUFFERACTIVATED:
                {
                    if (_settings != null && _settings.AutoOpenOnMarkdownFiles)
                    {
                        bool isPanelVisible = _dockingForm != null && !_dockingForm.IsDisposed && _dockingForm.IsVisible;
                        if (!isPanelVisible && _editorGateway != null)
                        {
                            string activePath = _editorGateway.GetCurrentDocumentMetadata().FilePath;
                            if (PluginSettings.IsMarkdownFilePath(activePath))
                            {
                                ShowPreviewPanel();
                                break;
                            }
                        }
                    }

                    _coordinator?.HandleBufferActivated();
                    break;
                }

                case (uint)NppMsg.NPPN_FILESAVED:
                {
                    _coordinator?.HandleBufferActivated();
                    break;
                }

                // 4. Editor color scheme and dark mode transitions
                case (uint)NppMsg.NPPN_DARKMODECHANGED:
                case (uint)NppMsg.NPPN_WORDSTYLESUPDATED:
                {
                    _coordinator?.HandleThemeChanged();
                    break;
                }

                // 5. Host shutdown
                case (uint)NppMsg.NPPN_SHUTDOWN:
                {
                    PluginCleanUp();
                    break;
                }
            }
        }

        /// <summary>
        /// Toggles visibility of the Markdown Live Preview docking panel.
        /// Lazily instantiates the form, coordinator, and docking registration on first request.
        /// </summary>
        public static void TogglePreview()
        {
            try
            {
                if (_dockingForm == null || _dockingForm.IsDisposed)
                {
                    ShowPreviewPanel();
                    return;
                }

                if (_dockingForm.IsVisible)
                {
                    Win32.SendMessage(PluginBase.nppData._nppHandle, (uint)NppMsg.NPPM_DMMHIDE, 0, _dockingForm.Handle);
                    Win32.SendMessage(PluginBase.nppData._nppHandle, (uint)NppMsg.NPPM_SETMENUITEMCHECK, PluginBase._funcItems.Items[CmdTogglePreview]._cmdID, 0);
                }
                else
                {
                    ShowPreviewPanel();
                }
            }
            catch (Exception ex)
            {
                PluginLog.Error("Main.TogglePreview", ex);
            }
        }

        private static void ShowPreviewPanel()
        {
            EnsureInitialized();
            Win32.SendMessage(PluginBase.nppData._nppHandle, (uint)NppMsg.NPPM_DMMSHOW, 0, _dockingForm.Handle);
            Win32.SendMessage(PluginBase.nppData._nppHandle, (uint)NppMsg.NPPM_SETMENUITEMCHECK, PluginBase._funcItems.Items[CmdTogglePreview]._cmdID, 1);

            _coordinator.PerformFullRender(reason: "show_preview");
            if (_scrollSyncEnabled)
            {
                _coordinator.HandleViewportUpdated();
            }
        }

        /// <summary>
        /// Toggles synchronized bidirectional scrolling between Scintilla and WebView2 and persists the setting.
        /// </summary>
        public static void ToggleScrollSync()
        {
            _scrollSyncEnabled = !_scrollSyncEnabled;
            Win32.SendMessage(
                PluginBase.nppData._nppHandle,
                (uint)NppMsg.NPPM_SETMENUITEMCHECK,
                PluginBase._funcItems.Items[CmdSyncScroll]._cmdID,
                _scrollSyncEnabled ? 1 : 0);

            if (_settings != null)
            {
                _settings.SyncScrollEnabled = _scrollSyncEnabled;
                _settings.Save();
            }

            if (_scrollSyncEnabled && _coordinator != null)
            {
                _coordinator.HandleViewportUpdated();
            }
        }

        /// <summary>
        /// Toggles automatic opening of the preview panel when switching to a Markdown buffer and persists the setting.
        /// </summary>
        public static void ToggleAutoOpenMarkdown()
        {
            if (_settings == null)
                return;

            _settings.AutoOpenOnMarkdownFiles = !_settings.AutoOpenOnMarkdownFiles;
            Win32.SendMessage(
                PluginBase.nppData._nppHandle,
                (uint)NppMsg.NPPM_SETMENUITEMCHECK,
                PluginBase._funcItems.Items[CmdAutoOpenMarkdown]._cmdID,
                _settings.AutoOpenOnMarkdownFiles ? 1 : 0);

            _settings.Save();
        }

        /// <summary>
        /// Toggles GPU hardware acceleration for the WebView2 runtime (<c>--disable-gpu</c>) and persists the setting.
        /// </summary>
        public static void ToggleHardwareAcceleration()
        {
            if (_settings == null)
                return;

            _settings.HardwareAccelerationEnabled = !_settings.HardwareAccelerationEnabled;
            Win32.SendMessage(
                PluginBase.nppData._nppHandle,
                (uint)NppMsg.NPPM_SETMENUITEMCHECK,
                PluginBase._funcItems.Items[CmdHardwareAcceleration]._cmdID,
                _settings.HardwareAccelerationEnabled ? 1 : 0);

            _settings.Save();

            if (_dockingForm != null && !_dockingForm.IsDisposed)
            {
                string stateText = _settings.HardwareAccelerationEnabled ? "activado" : "desactivado";
                MessageBox.Show(
                    "La aceleración por hardware (GPU) se ha " + stateText + ".\r\n\r\n" +
                    "El cambio se aplicará la próxima vez que inicies Notepad++.",
                    PluginName,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
        }

        /// <summary>
        /// Exports the active Markdown preview to a PDF document via <c>CoreWebView2.PrintToPdfAsync</c>.
        /// </summary>
        public static void ExportToPdf()
        {
            try
            {
                if (_dockingForm == null || _dockingForm.IsDisposed || !_dockingForm.IsVisible)
                {
                    ShowPreviewPanel();
                }

                if (_dockingForm != null && _dockingForm.IsReady)
                {
                    string filePath = _editorGateway?.GetCurrentDocumentMetadata().FilePath ?? string.Empty;
                    _ = _dockingForm.ExportToPdfInteractiveAsync(filePath);
                }
            }
            catch (Exception ex)
            {
                PluginLog.Error("Main.ExportToPdf", ex);
            }
        }

        /// <summary>
        /// Exports the active Markdown preview to a self-contained standalone HTML file.
        /// </summary>
        public static void ExportToHtml()
        {
            try
            {
                if (_dockingForm == null || _dockingForm.IsDisposed || !_dockingForm.IsVisible)
                {
                    ShowPreviewPanel();
                }

                if (_dockingForm != null && _dockingForm.IsReady)
                {
                    string filePath = _editorGateway?.GetCurrentDocumentMetadata().FilePath ?? string.Empty;
                    _dockingForm.RequestHtmlExport(filePath);
                }
            }
            catch (Exception ex)
            {
                PluginLog.Error("Main.ExportToHtml", ex);
            }
        }

        /// <summary>
        /// Opens Chromium Developer Tools for the preview panel.
        /// </summary>
        public static void OpenDevTools()
        {
            _dockingForm?.OpenDevTools();
        }

        /// <summary>
        /// Clean, deterministic teardown of resources on Notepad++ shutdown.
        /// </summary>
        public static void PluginCleanUp()
        {
            try
            {
                _settings?.Save();
                _coordinator?.Dispose();
                _coordinator = null;

                if (_dockingForm != null && !_dockingForm.IsDisposed)
                {
                    _dockingForm.Close();
                    _dockingForm.Dispose();
                    _dockingForm = null;
                }

                if (_tabIcon != null)
                {
                    _tabIcon.Dispose();
                    _tabIcon = null;
                }

                if (_ptrNppTbData != IntPtr.Zero)
                {
                    Marshal.FreeHGlobal(_ptrNppTbData);
                    _ptrNppTbData = IntPtr.Zero;
                }

                _editorGateway = null;
            }
            catch (Exception ex)
            {
                PluginLog.Error("Main.PluginCleanUp", ex);
            }
        }

        private static void EnsureInitialized()
        {
            if (_dockingForm != null && !_dockingForm.IsDisposed)
                return;

            if (_editorGateway == null)
            {
                _editorGateway = new ScintillaGateway();
            }

            if (_settings == null)
            {
                _settings = PluginSettings.Load(_editorGateway.GetPluginsConfigDirectory());
            }

            _dockingForm = new PreviewDockingForm(_editorGateway, _settings);
            _coordinator = new PreviewCoordinator(_editorGateway, _dockingForm);

            _dockingForm.OnWebViewReady += (_, __) =>
            {
                if (_settings != null)
                {
                    _dockingForm.SetZoomFactor(_settings.ZoomFactor);
                    _dockingForm.SendHudVisibility(_settings.HudVisible);
                }
            };

            _dockingForm.OnHudVisibilityChanged += (_, isVisible) =>
            {
                if (_settings != null && _settings.HudVisible != isVisible)
                {
                    _settings.HudVisible = isVisible;
                    _settings.Save();
                }
            };

            _dockingForm.OnZoomFactorChanged += (_, zoom) =>
            {
                if (_settings != null && Math.Abs(_settings.ZoomFactor - zoom) > 0.005)
                {
                    _settings.ZoomFactor = zoom;
                    _settings.Save();
                }
            };

            // Register with Notepad++ Docking Manager
            RegisterDockingWindow(_dockingForm);

            // Begin async initialization of WebView2
            _ = _dockingForm.InitializeAsync();
        }

        private static void RegisterDockingWindow(PreviewDockingForm form)
        {
            // Generate a distinct 16x16 tab icon programmatically
            using (var bmp = new Bitmap(16, 16))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    using (var brush = new SolidBrush(Color.FromArgb(9, 105, 218)))
                    {
                        g.FillRectangle(brush, 1, 1, 14, 14);
                    }
                    using (var pen = new Pen(Color.White, 1.5f))
                    {
                        // Draw 'M' symbol
                        g.DrawLines(pen, new[]
                        {
                            new Point(3, 12),
                            new Point(3, 4),
                            new Point(8, 9),
                            new Point(13, 4),
                            new Point(13, 12)
                        });
                    }
                }
                _tabIcon = Icon.FromHandle(bmp.GetHicon());
            }

            var tbData = new NppTbData
            {
                hClient = form.Handle,
                pszName = "Markdown Live Preview",
                dlgID = CmdTogglePreview,
                uMask = NppTbMsg.DWS_DF_CONT_RIGHT | NppTbMsg.DWS_ICONTAB,
                hIconTab = _tabIcon.Handle,
                pszModuleName = PluginName
            };

            if (_ptrNppTbData != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(_ptrNppTbData);
            }

            _ptrNppTbData = Marshal.AllocHGlobal(Marshal.SizeOf(tbData));
            Marshal.StructureToPtr(tbData, _ptrNppTbData, false);
            Win32.SendMessage(PluginBase.nppData._nppHandle, (uint)NppMsg.NPPM_DMMREGASDCKDLG, 0, _ptrNppTbData);
        }

        private static Assembly ResolvePluginDependencies(object sender, ResolveEventArgs args)
        {
            try
            {
                string pluginDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? string.Empty;
                string assemblyName = new AssemblyName(args.Name).Name + ".dll";
                string candidate = Path.Combine(pluginDir, assemblyName);

                if (File.Exists(candidate))
                {
                    return Assembly.LoadFrom(candidate);
                }
            }
            catch (Exception ex)
            {
                PluginLog.Warn("Failed to resolve dependency: " + args.Name + " (" + ex.Message + ")");
            }
            return null;
        }
    }
}
