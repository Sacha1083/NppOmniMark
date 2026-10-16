using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Kbg.NppPluginNET.PluginInfrastructure;
using NppOmniMark.Core.Diagnostics;
using NppOmniMark.Core.Pipeline;
using NppOmniMark.Infrastructure;
using NppOmniMark.UI;

namespace NppOmniMark
{
    /// <summary>
    /// Composition root and native entry point orchestrating plugin commands, docking window registration,
    /// and surgical Scintilla/Notepad++ notification filtering.
    /// </summary>
    public static class Main
    {
        public const string PluginName = "NppOmniMark";

        private const int CmdTogglePreview = 0;
        private const int CmdSyncScroll = 1;
        private const int CmdOpenDevTools = 2;

        private static ScintillaGateway _editorGateway;
        private static PreviewDockingForm _dockingForm;
        private static PreviewCoordinator _coordinator;
        private static Icon _tabIcon;
        private static bool _scrollSyncEnabled = true;

        /// <summary>
        /// Initializes the plugin command menu and assembly dependency resolution.
        /// Called by unmanaged export <c>setInfo</c> during Notepad++ startup.
        /// </summary>
        public static void CommandMenuInit()
        {
            AppDomain.CurrentDomain.AssemblyResolve += ResolvePluginDependencies;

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

            // Command 2: Open Chromium DevTools (Debug)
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
                EnsureInitialized();

                bool isCurrentlyVisible = _dockingForm.Visible;
                if (isCurrentlyVisible)
                {
                    Win32.SendMessage(PluginBase.nppData._nppHandle, (uint)NppMsg.NPPM_DMMHIDE, 0, _dockingForm.Handle);
                    Win32.SendMessage(PluginBase.nppData._nppHandle, (uint)NppMsg.NPPM_SETMENUITEMCHECK, PluginBase._funcItems.Items[CmdTogglePreview]._cmdID, 0);
                }
                else
                {
                    Win32.SendMessage(PluginBase.nppData._nppHandle, (uint)NppMsg.NPPM_DMMSHOW, 0, _dockingForm.Handle);
                    Win32.SendMessage(PluginBase.nppData._nppHandle, (uint)NppMsg.NPPM_SETMENUITEMCHECK, PluginBase._funcItems.Items[CmdTogglePreview]._cmdID, 1);

                    // If form became visible, trigger refresh
                    _coordinator.PerformFullRender(reason: "show_preview");
                    if (_scrollSyncEnabled)
                    {
                        _coordinator.HandleViewportUpdated();
                    }
                }
            }
            catch (Exception ex)
            {
                PluginLog.Error("Main.TogglePreview", ex);
            }
        }

        /// <summary>
        /// Toggles synchronized bidirectional scrolling between Scintilla and WebView2.
        /// </summary>
        public static void ToggleScrollSync()
        {
            _scrollSyncEnabled = !_scrollSyncEnabled;
            Win32.SendMessage(
                PluginBase.nppData._nppHandle,
                (uint)NppMsg.NPPM_SETMENUITEMCHECK,
                PluginBase._funcItems.Items[CmdSyncScroll]._cmdID,
                _scrollSyncEnabled ? 1 : 0);

            if (_scrollSyncEnabled && _coordinator != null)
            {
                _coordinator.HandleViewportUpdated();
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

            _editorGateway = new ScintillaGateway();
            _dockingForm = new PreviewDockingForm(_editorGateway);
            _coordinator = new PreviewCoordinator(_editorGateway, _dockingForm);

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
                hIconTab = (uint)_tabIcon.Handle,
                pszModuleName = PluginName
            };

            IntPtr ptrTbData = Marshal.AllocHGlobal(Marshal.SizeOf(tbData));
            try
            {
                Marshal.StructureToPtr(tbData, ptrTbData, false);
                Win32.SendMessage(PluginBase.nppData._nppHandle, (uint)NppMsg.NPPM_DMMREGASDCKDLG, 0, ptrTbData);
            }
            finally
            {
                Marshal.FreeHGlobal(ptrTbData);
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
