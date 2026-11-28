/**
 * Escapes HTML special characters for safe text interpolation.
 */
export function escapeHtml(raw: string): string {
  return raw
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;');
}

/**
 * Escapes HTML special characters including single quotes for attribute values.
 */
export function escapeHtmlAttr(raw: string): string {
  return escapeHtml(raw).replace(/'/g, '&#39;');
}
