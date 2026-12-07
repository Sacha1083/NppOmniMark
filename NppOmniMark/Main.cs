using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Kbg.NppPluginNET.PluginInfrastructure;
using NppOmniMark.Core.Abstractions;
using NppOmniMark.Core.Configuration;
using NppOmniMark.Core.Diagnostics;
using NppOmniMark.Core.Pipeline;
using NppOmniMark.Infrastructure;
using NppOmniMark.UI;

namespace NppOmniMark
{
    /// <summary>
    /// Composition root and native entry point orchestrating plugin commands, docking registration,
    /// persistent settings, exports, and Scintilla/Notepad++ notification routing.
    /// </summary>
    public static class Main
    {
        public const string PluginName = "NppOmniMark";

        private const int CmdTogglePreview = 0;
        private const int CmdSyncScroll = 1;
        private const int CmdSeparator1 = 2;
        private const int CmdExportPdf = 3;
        private const int CmdExportHtml = 4;
        private const int CmdSeparator2 = 5;
        private const int CmdSettings = 6;
        private const int CmdAbout = 7;

        private const uint MiimString = 0x00000040;

        private enum PendingExportAction
        {
            None = 0,
            Pdf = 1,
            Html = 2
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct NativeMenuItemInfoW
        {
            public uint cbSize;
            public uint fMask;
            public uint fType;
            public uint fState;
            public uint wID;
            public IntPtr hSubMenu;
            public IntPtr hbmpChecked;
            public IntPtr hbmpUnchecked;
            public UIntPtr dwItemData;
            public IntPtr dwTypeData;
            public uint cch;
            public IntPtr hbmpItem;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool SetMenuItemInfoW(IntPtr hMenu, uint uItem, bool fByPosition, ref NativeMenuItemInfoW lpmii);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool GetMenuItemInfoW(IntPtr hMenu, uint uItem, bool fByPosition, ref NativeMenuItemInfoW lpmii);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        private static ScintillaGateway _editorGateway;
        private static PreviewDockingForm _dockingForm;
        private static IPreviewRenderer _previewRenderer;
        private static PreviewCoordinator _coordinator;
        private static PluginSettings _settings;
        private static Icon _tabIcon;
        private static IntPtr _tabIconHandle = IntPtr.Zero;
        private static IntPtr _ptrNppTbData = IntPtr.Zero;
        private static System.Windows.Forms.Timer _pendingExportTimer;
        private static PendingExportAction _pendingExport = PendingExportAction.None;
        private static bool _scrollSyncEnabled = true;

        public static void CommandMenuInit()
        {
            AppDomain.CurrentDomain.AssemblyResolve += ResolvePluginDependencies;

            _editorGateway = new ScintillaGateway();
            _settings = PluginSettings.Load(_editorGateway.GetPluginsConfigDirectory());
            _scrollSyncEnabled = _settings.SyncScrollEnabled;
            LocalizedStrings strings = Localization.Get(_settings.Language);

            PluginBase.SetCommand(
                CmdTogglePreview,
                strings.MenuTogglePreview,
                TogglePreview,
                new ShortcutKey(true, false, true, Keys.M),
                false);

            PluginBase.SetCommand(
                CmdSyncScroll,
                strings.MenuSyncScroll,
                ToggleScrollSync,
                new ShortcutKey(false, false, false, Keys.None),
                _scrollSyncEnabled);

            PluginBase.SetCommand(CmdSeparator1, "---", null);

            PluginBase.SetCommand(
                CmdExportPdf,
                strings.MenuExportPdf,
                ExportToPdf,
                new ShortcutKey(false, false, false, Keys.None),
                false);

            PluginBase.SetCommand(
                CmdExportHtml,
                strings.MenuExportHtml,
                ExportToHtml,
                new ShortcutKey(false, false, false, Keys.None),
                false);

            PluginBase.SetCommand(CmdSeparator2, "---", null);

            PluginBase.SetCommand(
                CmdSettings,
                strings.MenuSettings,
                OpenSettingsDialog,
                new ShortcutKey(false, false, false, Keys.None),
                false);

            PluginBase.SetCommand(
                CmdAbout,
                strings.MenuAbout,
                OpenAboutDialog,
                new ShortcutKey(false, false, false, Keys.None),
                false);
        }

        public static void SetToolBarIcons()
        {
        }

        public static void OnNotification(ScNotification nc)
        {
            uint code = nc.Header.Code;

            switch (code)
            {
                case (uint)SciMsg.SCN_MODIFIED:
                {
                    const int textModMask = (int)(SciMsg.SC_MOD_INSERTTEXT | SciMsg.SC_MOD_DELETETEXT);
                    if ((nc.ModificationType & textModMask) != 0)
                    {
                        _coordinator?.HandleDocumentModified();
                    }
                    break;
                }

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

                case (uint)NppMsg.NPPN_BUFFERACTIVATED:
                {
                    if (_settings != null && _settings.AutoOpenOnMarkdownFiles)
                    {
                        bool isPanelVisible = _dockingForm != null && !_dockingForm.IsDisposed && _previewRenderer != null && _previewRenderer.IsVisible;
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

                case (uint)NppMsg.NPPN_DARKMODECHANGED:
                case (uint)NppMsg.NPPN_WORDSTYLESUPDATED:
                {
                    _coordinator?.HandleThemeChanged();
                    break;
                }

                case (uint)NppMsg.NPPN_SHUTDOWN:
                {
                    PluginCleanUp();
                    break;
                }
            }
        }

        public static void TogglePreview()
        {
            try
            {
                if (_dockingForm == null || _dockingForm.IsDisposed)
                {
                    ShowPreviewPanel();
                    return;
                }

                if (_previewRenderer != null && _previewRenderer.IsVisible)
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

        public static void ToggleScrollSync()
        {
            _scrollSyncEnabled = !_scrollSyncEnabled;
            Win32.SendMessage(
                PluginBase.nppData._nppHandle,
                (uint)NppMsg.NPPM_SETMENUITEMCHECK,
                PluginBase._funcItems.Items[CmdSyncScroll]._cmdID,
                _scrollSyncEnabled ? 1 : 0);

            if (_coordinator != null)
            {
                _coordinator.IsScrollSyncEnabled = _scrollSyncEnabled;
            }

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

        public static void OpenSettingsDialog()
        {
            try
            {
                if (_editorGateway == null)
                    _editorGateway = new ScintillaGateway();

                if (_settings == null)
                    _settings = PluginSettings.Load(_editorGateway.GetPluginsConfigDirectory());

                IWin32Window owner = GetMainWindowOwner();
                using (var dialog = new SettingsDialog(_settings, OpenDevTools))
                {
                    if (dialog.ShowDialog(owner) != DialogResult.OK)
                        return;

                    _settings.Save();

                    _scrollSyncEnabled = _settings.SyncScrollEnabled;
                    if (_coordinator != null)
                    {
                        _coordinator.IsScrollSyncEnabled = _scrollSyncEnabled;
                    }

                    if (PluginBase.nppData._nppHandle != IntPtr.Zero && PluginBase._funcItems.Items.Count > CmdSyncScroll)
                    {
                        Win32.SendMessage(
                            PluginBase.nppData._nppHandle,
                            (uint)NppMsg.NPPM_SETMENUITEMCHECK,
                            PluginBase._funcItems.Items[CmdSyncScroll]._cmdID,
                            _scrollSyncEnabled ? 1 : 0);
                    }

                    UpdatePluginMenuItemTexts();

                    if (_dockingForm != null && !_dockingForm.IsDisposed && _previewRenderer != null)
                    {
                        _previewRenderer.UpdateLocalizedUi();
                        _previewRenderer.SendHudVisibility(_settings.HudVisible);
                        _previewRenderer.SendLanguageUpdate(Localization.GetEffectiveLanguageCode(_settings.Language));
                    }

                    if (_scrollSyncEnabled && _coordinator != null)
                    {
                        _coordinator.HandleViewportUpdated();
                    }

                    if (dialog.HardwareAccelerationChanged)
                    {
                        LocalizedStrings strings = Localization.Get(_settings.Language);
                        string message = strings.FormatHardwareAccelerationChangedMessage(_settings.HardwareAccelerationEnabled);
                        if (owner != null)
                            MessageBox.Show(owner, message, PluginName, MessageBoxButtons.OK, MessageBoxIcon.Information);
                        else
                            MessageBox.Show(message, PluginName, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                PluginLog.Error("Main.OpenSettingsDialog", ex);
            }
        }

        public static void OpenAboutDialog()
        {
            try
            {
                IWin32Window owner = GetMainWindowOwner();
                using (var dialog = new AboutDialog(_settings))
                {
                    dialog.ShowDialog(owner);
                }
            }
            catch (Exception ex)
            {
                PluginLog.Error("Main.OpenAboutDialog", ex);
            }
        }

        private static IWin32Window GetMainWindowOwner()
        {
            return UiDpiHelper.CreateOwnerOrNull(PluginBase.nppData._nppHandle);
        }

        private static void UpdatePluginMenuItemTexts()
        {
            try
            {
                IntPtr nppHandle = PluginBase.nppData._nppHandle;
                if (nppHandle == IntPtr.Zero || _settings == null)
                    return;

                IntPtr mainMenu = Win32.GetMenu(nppHandle);
                if (mainMenu == IntPtr.Zero)
                    return;

                LocalizedStrings strings = Localization.Get(_settings.Language);
                SetPluginMenuCommandText(mainMenu, CmdTogglePreview, strings.MenuTogglePreview, "\tCtrl+Shift+M");
                SetPluginMenuCommandText(mainMenu, CmdSyncScroll, strings.MenuSyncScroll);
                SetPluginMenuCommandText(mainMenu, CmdExportPdf, strings.MenuExportPdf);
                SetPluginMenuCommandText(mainMenu, CmdExportHtml, strings.MenuExportHtml);
                SetPluginMenuCommandText(mainMenu, CmdSettings, strings.MenuSettings);
                SetPluginMenuCommandText(mainMenu, CmdAbout, strings.MenuAbout);
            }
            catch (Exception ex)
            {
                PluginLog.Warn("Main.UpdatePluginMenuItemTexts: " + ex.Message);
            }
        }

        private static void SetPluginMenuCommandText(IntPtr hMenu, int commandIndex, string text, string defaultShortcutSuffix = null)
        {
            if (commandIndex < 0 || commandIndex >= PluginBase._funcItems.Items.Count)
                return;

            int cmdId = PluginBase._funcItems.Items[commandIndex]._cmdID;
            if (cmdId <= 0)
                return;

            // Preserve any custom shortcut assigned in Notepad++ Shortcut Mapper.
            string shortcutSuffix = ReadExistingShortcutSuffix(hMenu, (uint)cmdId);
            if (shortcutSuffix == null && !string.IsNullOrEmpty(defaultShortcutSuffix))
            {
                shortcutSuffix = defaultShortcutSuffix;
            }

            string finalText = string.IsNullOrEmpty(shortcutSuffix) ? text : text + shortcutSuffix;
            IntPtr textPtr = Marshal.StringToHGlobalUni(finalText);
            try
            {
                var mii = new NativeMenuItemInfoW
                {
                    cbSize = (uint)Marshal.SizeOf(typeof(NativeMenuItemInfoW)),
                    fMask = MiimString,
                    dwTypeData = textPtr
                };
                SetMenuItemInfoW(hMenu, (uint)cmdId, false, ref mii);
            }
            finally
            {
                Marshal.FreeHGlobal(textPtr);
            }
        }

        private static string ReadExistingShortcutSuffix(IntPtr hMenu, uint cmdId)
        {
            var probe = new NativeMenuItemInfoW
            {
                cbSize = (uint)Marshal.SizeOf(typeof(NativeMenuItemInfoW)),
                fMask = MiimString,
                dwTypeData = IntPtr.Zero,
                cch = 0
            };

            if (!GetMenuItemInfoW(hMenu, cmdId, false, ref probe) || probe.cch == 0)
                return null;

            uint charCapacity = probe.cch + 1;
            IntPtr buffer = Marshal.AllocHGlobal((int)(charCapacity * 2));
            try
            {
                var reader = new NativeMenuItemInfoW
                {
                    cbSize = (uint)Marshal.SizeOf(typeof(NativeMenuItemInfoW)),
                    fMask = MiimString,
                    dwTypeData = buffer,
                    cch = charCapacity
                };

                if (!GetMenuItemInfoW(hMenu, cmdId, false, ref reader))
                    return null;

                string current = Marshal.PtrToStringUni(buffer);
                if (string.IsNullOrEmpty(current))
                    return null;

                int tabIndex = current.IndexOf('\t');
                return tabIndex >= 0 ? current.Substring(tabIndex) : string.Empty;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        public static void ExportToPdf()
        {
            try
            {
                if (_dockingForm == null || _dockingForm.IsDisposed || _previewRenderer == null || !_previewRenderer.IsVisible)
                {
                    ShowPreviewPanel();
                }

                if (_previewRenderer != null && _previewRenderer.IsReady)
                {
                    string filePath = _editorGateway?.GetCurrentDocumentMetadata().FilePath ?? string.Empty;
                    _ = _previewRenderer.ExportToPdfInteractiveAsync(filePath);
                }
                else
                {
                    // Queue export until cold-start WebView2 initialization and first render finish.
                    _pendingExport = PendingExportAction.Pdf;
                }
            }
            catch (Exception ex)
            {
                PluginLog.Error("Main.ExportToPdf", ex);
            }
        }

        public static void ExportToHtml()
        {
            try
            {
                if (_dockingForm == null || _dockingForm.IsDisposed || _previewRenderer == null || !_previewRenderer.IsVisible)
                {
                    ShowPreviewPanel();
                }

                if (_previewRenderer != null && _previewRenderer.IsReady)
                {
                    string filePath = _editorGateway?.GetCurrentDocumentMetadata().FilePath ?? string.Empty;
                    _previewRenderer.RequestHtmlExport(filePath);
                }
                else
                {
                    // Queue export until cold-start WebView2 initialization and first render finish.
                    _pendingExport = PendingExportAction.Html;
                }
            }
            catch (Exception ex)
            {
                PluginLog.Error("Main.ExportToHtml", ex);
            }
        }

        public static void OpenDevTools()
        {
            _previewRenderer?.OpenDevTools();
        }

        public static void PluginCleanUp()
        {
            try
            {
                AppDomain.CurrentDomain.AssemblyResolve -= ResolvePluginDependencies;
                DisposePendingExportTimer();
                _pendingExport = PendingExportAction.None;

                _settings?.Save();
                _coordinator?.Dispose();
                _coordinator = null;

                if (_dockingForm != null && !_dockingForm.IsDisposed)
                {
                    _dockingForm.Close();
                    _dockingForm.Dispose();
                }
                _dockingForm = null;
                _previewRenderer = null;

                ReleaseTabIcon();
                ReleaseDockingData();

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
                _editorGateway = new ScintillaGateway();

            if (_settings == null)
                _settings = PluginSettings.Load(_editorGateway.GetPluginsConfigDirectory());

            _dockingForm = new PreviewDockingForm(_editorGateway, _settings);
            _previewRenderer = _dockingForm;

            // Explicitly capture or install a WinForms SynchronizationContext for STA marshaling.
            SynchronizationContext uiContext = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
            var debouncer = new AdaptiveDebouncer(uiContext);
            _coordinator = new PreviewCoordinator(_editorGateway, _previewRenderer, debouncer)
            {
                IsScrollSyncEnabled = _scrollSyncEnabled
            };

            _previewRenderer.OnWebViewReady += (_, __) =>
            {
                if (_settings != null && _previewRenderer != null)
                {
                    _previewRenderer.SetZoomFactor(_settings.ZoomFactor);
                    _previewRenderer.SendHudVisibility(_settings.HudVisible);
                    _previewRenderer.SendLanguageUpdate(Localization.GetEffectiveLanguageCode(_settings.Language));
                }

                SchedulePendingExportIfNeeded();
            };

            _previewRenderer.OnHudVisibilityChanged += (_, isVisible) =>
            {
                if (_settings != null && _settings.HudVisible != isVisible)
                {
                    _settings.HudVisible = isVisible;
                    _settings.Save();
                }
            };

            _previewRenderer.OnZoomFactorChanged += (_, zoom) =>
            {
                if (_settings != null && Math.Abs(_settings.ZoomFactor - zoom) > 0.005)
                {
                    _settings.ZoomFactor = zoom;
                    _settings.Save();
                }
            };

            RegisterDockingWindow(_dockingForm);
            _ = _previewRenderer.InitializeAsync();
        }

        private static void SchedulePendingExportIfNeeded()
        {
            PendingExportAction action = _pendingExport;
            if (action == PendingExportAction.None || _dockingForm == null || _dockingForm.IsDisposed)
                return;

            _pendingExport = PendingExportAction.None;
            DisposePendingExportTimer();

            // Wait briefly so the initial RENDER_MD message finishes painting before exporting.
            _pendingExportTimer = new System.Windows.Forms.Timer { Interval = 180 };
            _pendingExportTimer.Tick += (_, __) =>
            {
                DisposePendingExportTimer();
                if (_previewRenderer == null || !_previewRenderer.IsReady)
                    return;

                string filePath = _editorGateway?.GetCurrentDocumentMetadata().FilePath ?? string.Empty;
                if (action == PendingExportAction.Pdf)
                {
                    _ = _previewRenderer.ExportToPdfInteractiveAsync(filePath);
                }
                else if (action == PendingExportAction.Html)
                {
                    _previewRenderer.RequestHtmlExport(filePath);
                }
            };
            _pendingExportTimer.Start();
        }

        private static void DisposePendingExportTimer()
        {
            if (_pendingExportTimer != null)
            {
                _pendingExportTimer.Stop();
                _pendingExportTimer.Dispose();
                _pendingExportTimer = null;
            }
        }

        private static void RegisterDockingWindow(PreviewDockingForm form)
        {
            ReleaseTabIcon();
            Size smallIcon = SystemInformation.SmallIconSize;
            int iconSize = Math.Max(16, Math.Min(smallIcon.Width, smallIcon.Height));
            float scale = iconSize / 16F;

            using (var bmp = new Bitmap(iconSize, iconSize))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    using (var brush = new SolidBrush(Color.FromArgb(9, 105, 218)))
                    {
                        g.FillRectangle(brush, scale, scale, 14F * scale, 14F * scale);
                    }
                    using (var pen = new Pen(Color.White, 1.5F * scale))
                    {
                        g.DrawLines(pen, new[]
                        {
                            new PointF(3F * scale, 12F * scale),
                            new PointF(3F * scale, 4F * scale),
                            new PointF(8F * scale, 9F * scale),
                            new PointF(13F * scale, 4F * scale),
                            new PointF(13F * scale, 12F * scale)
                        });
                    }
                }
                _tabIconHandle = bmp.GetHicon();
                _tabIcon = Icon.FromHandle(_tabIconHandle);
            }

            LocalizedStrings strings = Localization.Get(_settings != null ? _settings.Language : AppLanguage.Auto);
            var tbData = new NppTbData
            {
                hClient = form.Handle,
                pszName = strings.DockingPanelTitle,
                dlgID = CmdTogglePreview,
                uMask = NppTbMsg.DWS_DF_CONT_RIGHT | NppTbMsg.DWS_ICONTAB,
                hIconTab = _tabIcon.Handle,
                pszModuleName = PluginName
            };

            ReleaseDockingData();
            _ptrNppTbData = Marshal.AllocHGlobal(Marshal.SizeOf(tbData));
            Marshal.StructureToPtr(tbData, _ptrNppTbData, false);
            Win32.SendMessage(PluginBase.nppData._nppHandle, (uint)NppMsg.NPPM_DMMREGASDCKDLG, 0, _ptrNppTbData);
        }

        private static void ReleaseTabIcon()
        {
            if (_tabIcon != null)
            {
                _tabIcon.Dispose();
                _tabIcon = null;
            }

            // Icon.FromHandle does not destroy the underlying GDI HICON on Dispose.
            if (_tabIconHandle != IntPtr.Zero)
            {
                DestroyIcon(_tabIconHandle);
                _tabIconHandle = IntPtr.Zero;
            }
        }

        private static void ReleaseDockingData()
        {
            if (_ptrNppTbData != IntPtr.Zero)
            {
                Marshal.DestroyStructure(_ptrNppTbData, typeof(NppTbData));
                Marshal.FreeHGlobal(_ptrNppTbData);
                _ptrNppTbData = IntPtr.Zero;
            }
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
