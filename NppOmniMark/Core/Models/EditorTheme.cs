namespace NppOmniMark.Core.Models
{
    /// <summary>
    /// Immutable description of the visual theme of the editor, forwarded to the preview so it can
    /// blend with Notepad++ (light, dark or any custom Style Configurator theme).
    /// </summary>
    public sealed class EditorTheme
    {
        /// <summary>Initializes a new theme snapshot.</summary>
        public EditorTheme(
            bool isDarkMode,
            RgbColor editorBackground,
            RgbColor editorForeground,
            RgbColor panelBackground,
            RgbColor accent,
            RgbColor border,
            RgbColor mutedText)
        {
            IsDarkMode = isDarkMode;
            EditorBackground = editorBackground;
            EditorForeground = editorForeground;
            PanelBackground = panelBackground;
            Accent = accent;
            Border = border;
            MutedText = mutedText;
        }

        /// <summary>True when Notepad++ dark mode is enabled (<c>NPPM_ISDARKMODEENABLED</c>).</summary>
        public bool IsDarkMode { get; }

        /// <summary>Background colour of the Scintilla default style.</summary>
        public RgbColor EditorBackground { get; }

        /// <summary>Foreground colour of the Scintilla default style.</summary>
        public RgbColor EditorForeground { get; }

        /// <summary>Background colour used for secondary surfaces (status bar, code blocks).</summary>
        public RgbColor PanelBackground { get; }

        /// <summary>Accent colour used for links and highlights.</summary>
        public RgbColor Accent { get; }

        /// <summary>Colour used for borders and separators.</summary>
        public RgbColor Border { get; }

        /// <summary>Colour used for secondary or disabled text.</summary>
        public RgbColor MutedText { get; }
    }
}
