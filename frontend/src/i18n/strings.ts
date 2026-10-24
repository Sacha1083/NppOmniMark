export type UiLanguage = 'es' | 'en';

export interface UiStrings {
  language: UiLanguage;
  ready: string;
  untitled: string;
  linesLabel: string;
  lnLabel: string;
  renderLabel: string;
  themeLabel: string;
  themeDark: string;
  themeLight: string;
  hideHud: string;
  showHud: string;
  exportPdfTitle: string;
  exportHtmlTitle: string;
  toggleHudTitle: string;
  truncationBanner: string;
  copyCode: string;
  copiedCode: string;
  copyCodeTitle: string;
}

const SPANISH_STRINGS: UiStrings = {
  language: 'es',
  ready: 'Listo',
  untitled: 'Sin título',
  linesLabel: 'Líneas',
  lnLabel: 'Lín',
  renderLabel: 'Render',
  themeLabel: 'Tema',
  themeDark: 'Oscuro',
  themeLight: 'Claro',
  hideHud: 'Ocultar',
  showHud: 'Datos',
  exportPdfTitle: 'Exportar documento a PDF',
  exportHtmlTitle: 'Exportar a HTML independiente',
  toggleHudTitle: 'Mostrar u ocultar métricas',
  truncationBanner:
    'El documento supera el límite de seguridad de 5 MB para la vista previa en vivo. Mostrando contenido truncado para un rendimiento óptimo.',
  copyCode: 'Copiar',
  copiedCode: '¡Copiado!',
  copyCodeTitle: 'Copiar código al portapapeles'
};

const ENGLISH_STRINGS: UiStrings = {
  language: 'en',
  ready: 'Ready',
  untitled: 'Untitled',
  linesLabel: 'Lines',
  lnLabel: 'Ln',
  renderLabel: 'Render',
  themeLabel: 'Theme',
  themeDark: 'Dark',
  themeLight: 'Light',
  hideHud: 'Hide',
  showHud: 'Stats',
  exportPdfTitle: 'Export rendered document to PDF',
  exportHtmlTitle: 'Export self-contained standalone HTML',
  toggleHudTitle: 'Toggle telemetry metrics',
  truncationBanner:
    'Document exceeds the 5 MB live preview safety limit. Showing truncated content for optimal responsiveness.',
  copyCode: 'Copy',
  copiedCode: 'Copied!',
  copyCodeTitle: 'Copy code to clipboard'
};

let activeLanguage: UiLanguage = 'en';

/**
 * Normalizes a language identifier into `'es'` or `'en'` (with `'en'` as fallback).
 */
export function resolveUiLanguage(rawLanguage?: string | null): UiLanguage {
  if (!rawLanguage) {
    return 'en';
  }
  const normalized = rawLanguage.trim().toLowerCase();
  if (normalized.startsWith('es') || normalized === 'spanish') {
    return 'es';
  }
  return 'en';
}

/**
 * Sets the active UI language and returns the corresponding localized string table.
 */
export function setUiLanguage(rawLanguage?: string | null): UiStrings {
  activeLanguage = resolveUiLanguage(rawLanguage);
  return getUiStrings(activeLanguage);
}

/**
 * Returns the active UI language code (`'es'` or `'en'`).
 */
export function getCurrentUiLanguage(): UiLanguage {
  return activeLanguage;
}

/**
 * Returns the localized strings for the specified language (or the currently active language).
 */
export function getUiStrings(lang: UiLanguage = activeLanguage): UiStrings {
  return lang === 'es' ? SPANISH_STRINGS : ENGLISH_STRINGS;
}
