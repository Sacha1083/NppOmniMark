using System;
using NppOmniMark.Core.Models;

namespace NppOmniMark.Core.Abstractions
{
    /// <summary>
    /// Decoupled gateway contract abstracting Scintilla and Notepad++ Win32 editor interactions.
    /// Encapsulates zero-allocation buffer reading, viewport inspection, theme querying,
    /// and synchronized document navigation.
    /// </summary>
    public interface IEditorGateway
    {
        /// <summary>
        /// Gets the native Win32 window handle (HWND) of the currently active Scintilla editor view.
        /// Corresponds to <c>NPPM_GETCURRENTSCINTILLA</c>.
        /// </summary>
        /// <returns>Native handle to the active Scintilla control, or <see cref="IntPtr.Zero"/> if unavailable.</returns>
        IntPtr GetCurrentScintilla();

        /// <summary>
        /// Reads the full active document text encoded as UTF-8 directly from Scintilla's internal buffer
        /// using <c>SCI_GETCHARACTERPOINTER</c> and unsafe pointer arithmetic.
        /// Completely avoids intermediate large byte array allocations on the Large Object Heap (LOH).
        /// </summary>
        /// <returns>The complete decoded document text as a string.</returns>
        string ReadDocumentText();

        /// <summary>
        /// Captures an immutable snapshot of the active document's metadata, including file path,
        /// directory, cursor line, visible lines, and total line count.
        /// </summary>
        /// <returns>A populated <see cref="DocumentMetadata"/> snapshot.</returns>
        DocumentMetadata GetCurrentDocumentMetadata();

        /// <summary>
        /// Gets the absolute directory path where Notepad++ plugins should persist configuration data.
        /// Corresponds to <c>NPPM_GETPLUGINSCONFIGDIR</c>.
        /// </summary>
        /// <returns>The directory path on disk.</returns>
        string GetPluginsConfigDirectory();

        /// <summary>
        /// Inspects Notepad++ and Scintilla styling to capture the current editor visual theme.
        /// </summary>
        /// <returns>A populated <see cref="EditorTheme"/> snapshot.</returns>
        EditorTheme GetCurrentEditorTheme();

        /// <summary>
        /// Scrolls the active Scintilla editor viewport so that the specified zero-based logical line
        /// is visible at the top of the display window.
        /// Converts the logical document line to a display line considering folded regions.
        /// </summary>
        /// <param name="logicalLine">Zero-based logical document line index.</param>
        void ScrollToDocumentLine(long logicalLine);
    }
}
