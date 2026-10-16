using System;

namespace NppOmniMark.Core.Models
{
    /// <summary>
    /// Immutable snapshot of the metadata of the document currently active in Notepad++.
    /// All line numbers are zero-based logical (document) lines, never wrapped display lines.
    /// </summary>
    public sealed class DocumentMetadata
    {
        /// <summary>Initializes a new metadata snapshot.</summary>
        public DocumentMetadata(
            IntPtr bufferId,
            string filePath,
            string baseDirectory,
            long caretLine,
            long firstVisibleLine,
            long totalLines,
            long linesOnScreen)
        {
            BufferId = bufferId;
            FilePath = filePath ?? string.Empty;
            BaseDirectory = baseDirectory ?? string.Empty;
            CaretLine = caretLine;
            FirstVisibleLine = firstVisibleLine;
            TotalLines = totalLines;
            LinesOnScreen = linesOnScreen;
        }

        /// <summary>Notepad++ buffer identifier of the active document.</summary>
        public IntPtr BufferId { get; }

        /// <summary>
        /// Full path returned by <c>NPPM_GETFULLCURRENTPATH</c>. For unsaved documents this is the
        /// tab caption (for example <c>new 1</c>), not a rooted path.
        /// </summary>
        public string FilePath { get; }

        /// <summary>
        /// Existing directory that contains the document, used to resolve relative resources.
        /// Empty when the document has never been saved.
        /// </summary>
        public string BaseDirectory { get; }

        /// <summary>Logical line that contains the caret.</summary>
        public long CaretLine { get; }

        /// <summary>First logical line visible at the top of the editor viewport.</summary>
        public long FirstVisibleLine { get; }

        /// <summary>Total number of logical lines in the document.</summary>
        public long TotalLines { get; }

        /// <summary>Number of display lines that fit in the editor viewport.</summary>
        public long LinesOnScreen { get; }

        /// <summary>True when the document has been saved to disk at least once.</summary>
        public bool HasBaseDirectory
        {
            get { return BaseDirectory.Length != 0; }
        }
    }
}
