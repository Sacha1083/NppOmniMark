import type { ApplyThemePayload } from '../types/ipc';
import { configureMermaid } from '../parser/mermaidManager';

/**
 * Callback invoked when the dark/light mode polarity changes and diagrams
 * sensitive to theme palettes (such as Mermaid SVGs) should be re-rendered.
 */
export type ThemePolarityChangedCallback = (isDark: boolean) => void;

/**
 * Synchronizes Notepad++ visual theme colors and dark/light mode state with
 * CSS custom properties, highlight.js syntax palettes, and Mermaid diagram themes.
 */
export class ThemeManager {
    private currentIsDark = true;
    private readonly onPolarityChanged: ThemePolarityChangedCallback;

    public constructor(onPolarityChanged: ThemePolarityChangedCallback) {
        this.onPolarityChanged = onPolarityChanged;
        // Initialize Mermaid with default dark mode matching initial HTML shell
        configureMermaid(this.currentIsDark);
    }

    /**
     * Returns whether dark mode is currently active.
     */
    public get isDark(): boolean {
        return this.currentIsDark;
    }

    /**
     * Applies an `APPLY_THEME` IPC payload from the C# host to the document root.
     */
    public applyTheme(payload: ApplyThemePayload): void {
        const root = document.documentElement;
        const isDark = Boolean(payload.isDark);

        root.setAttribute('data-theme', isDark ? 'dark' : 'light');
        root.classList.toggle('theme-dark', isDark);
        root.classList.toggle('theme-light', !isDark);

        if (payload.background) {
            root.style.setProperty('--bg-primary', payload.background);
        }
        if (payload.foreground) {
            root.style.setProperty('--fg-primary', payload.foreground);
        }
        if (payload.panelBackground) {
            root.style.setProperty('--bg-secondary', payload.panelBackground);
        }
        if (payload.accent) {
            root.style.setProperty('--accent-color', payload.accent);
        }
        if (payload.border) {
            root.style.setProperty('--border-color', payload.border);
        }
        if (payload.mutedText) {
            root.style.setProperty('--fg-muted', payload.mutedText);
        }

        const polarityChanged = configureMermaid(isDark);
        this.currentIsDark = isDark;

        if (polarityChanged) {
            this.onPolarityChanged(isDark);
        }
    }
}
