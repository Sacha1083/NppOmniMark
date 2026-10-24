using System;
using System.IO;
using System.Text;
using Kbg.NppPluginNET.PluginInfrastructure;
using NppOmniMark.Core.Abstractions;
using NppOmniMark.Core.Diagnostics;
using NppOmniMark.Core.Models;

namespace NppOmniMark.Infrastructure
{
    /// <summary>
    /// High-performance, zero-allocation native gateway implementing <see cref="IEditorGateway"/>.
    /// Directly communicates with Scintilla and Notepad++ Win32 window handles via P/Invoke.
    /// Provides zero-LOH-allocation UTF-8 document extraction directly from Scintilla's internal buffer.
    /// </summary>
    public sealed class ScintillaGateway : IEditorGateway
    {
        // Scintilla message constants (explicit definitions ensure safety regardless of template enum changes)
        public const uint SCI_GETLENGTH = 2006;
        public const uint SCI_GETCURRENTPOS = 2008;
        public const uint SCI_GETFIRSTVISIBLELINE = 2152;
        public const uint SCI_GETLINECOUNT = 2154;
        public const uint SCI_LINEFROMPOSITION = 2166;
        public const uint SCI_VISIBLEFROMDOCLINE = 2220;
        public const uint SCI_DOCLINEFROMVISIBLE = 2221;
        public const uint SCI_LINESONSCREEN = 2370;
        public const uint SCI_STYLEGETFORE = 2481;
        public const uint SCI_STYLEGETBACK = 2482;
        public const uint SCI_GETCHARACTERPOINTER = 2520;
        public const uint SCI_SETFIRSTVISIBLELINE = 2613;
        public const int STYLE_DEFAULT = 32;

        // Notepad++ message constants
        public const uint NPPM_ISDARKMODEENABLED = (uint)(NppMsg.NPPMSG + 107);
        private const int MaxPathBufferSize = 260 * 4;

        /// <inheritdoc />
        public IntPtr GetCurrentScintilla()
        {
            IntPtr nppHandle = PluginBase.nppData._nppHandle;
            if (nppHandle == IntPtr.Zero)
                return IntPtr.Zero;

            int curScintilla = 0;
            Win32.SendMessage(nppHandle, (uint)NppMsg.NPPM_GETCURRENTSCINTILLA, 0, out curScintilla);
            return (curScintilla == 0) ? PluginBase.nppData._scintillaMainHandle : PluginBase.nppData._scintillaSecondHandle;
        }

        /// <inheritdoc />
        public unsafe string ReadDocumentText()
        {
            IntPtr scintillaHandle = GetCurrentScintilla();
            if (scintillaHandle == IntPtr.Zero)
                return string.Empty;

            // 1. Query the length of the document in bytes.
            IntPtr lengthPtr = Win32.SendMessage(scintillaHandle, SCI_GETLENGTH, IntPtr.Zero, IntPtr.Zero);
            int byteLength = lengthPtr.ToInt32();
            if (byteLength <= 0)
                return string.Empty;

            // 2. Query direct pointer to Scintilla's contiguous internal buffer (SCI_GETCHARACTERPOINTER = 2520).
            IntPtr charPtr = Win32.SendMessage(scintillaHandle, SCI_GETCHARACTERPOINTER, IntPtr.Zero, IntPtr.Zero);
            if (charPtr == IntPtr.Zero)
                return string.Empty;

            // 3. Decode UTF-8 string directly from native memory without intermediate managed byte[] allocation on LOH.
            byte* nativeBytes = (byte*)charPtr.ToPointer();
            try
            {
                return Encoding.UTF8.GetString(nativeBytes, byteLength);
            }
            catch (Exception ex)
            {
                PluginLog.Error("ScintillaGateway.ReadDocumentText decoding UTF-8", ex);
                return string.Empty;
            }
        }

        /// <inheritdoc />
        public DocumentMetadata GetCurrentDocumentMetadata()
        {
            IntPtr nppHandle = PluginBase.nppData._nppHandle;
            IntPtr scintillaHandle = GetCurrentScintilla();

            IntPtr bufferId = IntPtr.Zero;
            string fullPath = string.Empty;
            string baseDir = string.Empty;

            if (nppHandle != IntPtr.Zero)
            {
                bufferId = Win32.SendMessage(nppHandle, (uint)NppMsg.NPPM_GETCURRENTBUFFERID, IntPtr.Zero, IntPtr.Zero);

                var sb = new StringBuilder(MaxPathBufferSize);
                Win32.SendMessage(nppHandle, (uint)NppMsg.NPPM_GETFULLCURRENTPATH, (IntPtr)sb.Capacity, sb);
                fullPath = sb.ToString();

                if (!string.IsNullOrEmpty(fullPath))
                {
                    try
                    {
                        if (Path.IsPathRooted(fullPath))
                        {
                            string dir = Path.GetDirectoryName(fullPath);
                            if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                            {
                                baseDir = dir;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        PluginLog.Warn("Failed to resolve base directory for " + fullPath + ": " + ex.Message);
                    }
                }
            }

            long caretLine = 0;
            long firstVisibleDocLine = 0;
            long totalLines = 0;
            long linesOnScreen = 0;

            if (scintillaHandle != IntPtr.Zero)
            {
                IntPtr pos = Win32.SendMessage(scintillaHandle, SCI_GETCURRENTPOS, IntPtr.Zero, IntPtr.Zero);
                IntPtr cLine = Win32.SendMessage(scintillaHandle, SCI_LINEFROMPOSITION, pos, IntPtr.Zero);
                caretLine = cLine.ToInt64();

                IntPtr firstVisDisplay = Win32.SendMessage(scintillaHandle, SCI_GETFIRSTVISIBLELINE, IntPtr.Zero, IntPtr.Zero);
                IntPtr firstDocLine = Win32.SendMessage(scintillaHandle, SCI_DOCLINEFROMVISIBLE, firstVisDisplay, IntPtr.Zero);
                firstVisibleDocLine = firstDocLine.ToInt64();

                IntPtr lineCount = Win32.SendMessage(scintillaHandle, SCI_GETLINECOUNT, IntPtr.Zero, IntPtr.Zero);
                totalLines = lineCount.ToInt64();

                IntPtr onScreen = Win32.SendMessage(scintillaHandle, SCI_LINESONSCREEN, IntPtr.Zero, IntPtr.Zero);
                linesOnScreen = onScreen.ToInt64();
            }

            return new DocumentMetadata(
                bufferId,
                fullPath,
                baseDir,
                caretLine,
                firstVisibleDocLine,
                totalLines,
                linesOnScreen);
        }

        /// <inheritdoc />
        public string GetPluginsConfigDirectory()
        {
            IntPtr nppHandle = PluginBase.nppData._nppHandle;
            if (nppHandle == IntPtr.Zero)
                return string.Empty;

            var sb = new StringBuilder(MaxPathBufferSize);
            Win32.SendMessage(nppHandle, (uint)NppMsg.NPPM_GETPLUGINSCONFIGDIR, (IntPtr)sb.Capacity, sb);
            return sb.ToString();
        }

        /// <inheritdoc />
        public EditorTheme GetCurrentEditorTheme()
        {
            IntPtr nppHandle = PluginBase.nppData._nppHandle;
            IntPtr scintillaHandle = GetCurrentScintilla();

            bool isDarkMode = false;
            if (nppHandle != IntPtr.Zero)
            {
                IntPtr res = Win32.SendMessage(nppHandle, NPPM_ISDARKMODEENABLED, IntPtr.Zero, IntPtr.Zero);
                isDarkMode = (res.ToInt64() != 0);
            }

            // Defaults in case Scintilla handle is temporarily unavailable
            RgbColor editorBg = isDarkMode ? new RgbColor(30, 30, 30) : new RgbColor(255, 255, 255);
            RgbColor editorFg = isDarkMode ? new RgbColor(220, 220, 220) : new RgbColor(30, 30, 30);

            if (scintillaHandle != IntPtr.Zero)
            {
                IntPtr bgRef = Win32.SendMessage(scintillaHandle, SCI_STYLEGETBACK, (IntPtr)STYLE_DEFAULT, IntPtr.Zero);
                IntPtr fgRef = Win32.SendMessage(scintillaHandle, SCI_STYLEGETFORE, (IntPtr)STYLE_DEFAULT, IntPtr.Zero);

                int bgVal = bgRef.ToInt32();
                int fgVal = fgRef.ToInt32();

                if (bgVal >= 0)
                    editorBg = RgbColor.FromColorRef(bgVal);
                if (fgVal >= 0)
                    editorFg = RgbColor.FromColorRef(fgVal);
            }

            // If background is dark (or dark mode flag active), adjust UI palette to match
            bool effectiveDark = isDarkMode || (editorBg.Luminance < 128.0);

            RgbColor panelBg = effectiveDark ? new RgbColor(37, 37, 38) : new RgbColor(245, 245, 245);
            RgbColor accent = effectiveDark ? new RgbColor(86, 156, 214) : new RgbColor(9, 105, 218);
            RgbColor border = effectiveDark ? new RgbColor(60, 60, 60) : new RgbColor(216, 222, 228);
            RgbColor muted = effectiveDark ? new RgbColor(140, 140, 140) : new RgbColor(101, 109, 118);

            return new EditorTheme(effectiveDark, editorBg, editorFg, panelBg, accent, border, muted);
        }

        /// <inheritdoc />
        public void ScrollToDocumentLine(long logicalLine)
        {
            IntPtr scintillaHandle = GetCurrentScintilla();
            if (scintillaHandle == IntPtr.Zero || logicalLine < 0)
                return;

            // Convert logical document line to visible display line (accounting for code folds)
            IntPtr displayLine = Win32.SendMessage(scintillaHandle, SCI_VISIBLEFROMDOCLINE, (IntPtr)logicalLine, IntPtr.Zero);
            IntPtr currentFirstVisible = Win32.SendMessage(scintillaHandle, SCI_GETFIRSTVISIBLELINE, IntPtr.Zero, IntPtr.Zero);
            if (currentFirstVisible != displayLine)
            {
                Win32.SendMessage(scintillaHandle, SCI_SETFIRSTVISIBLELINE, displayLine, IntPtr.Zero);
            }
        }
    }
}
