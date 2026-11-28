export type UiLanguage = 'es' | 'en' | 'va' | 'fr' | 'de' | 'ca' | 'it' | 'pt' | 'zh' | 'ru' | 'ja' | 'ko';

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
  mermaidSyntaxIncomplete: string;
  mermaidSyntaxError: string;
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
  copyCodeTitle: 'Copiar código al portapapeles',
  mermaidSyntaxIncomplete: 'Sintaxis de Mermaid incompleta',
  mermaidSyntaxError: 'Error de sintaxis en Mermaid'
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
  copyCodeTitle: 'Copy code to clipboard',
  mermaidSyntaxIncomplete: 'Mermaid Syntax Incomplete',
  mermaidSyntaxError: 'Mermaid Syntax Error'
};

const VALENCIAN_STRINGS: UiStrings = {
  language: 'va',
  ready: 'Llest',
  untitled: 'Sense títol',
  linesLabel: 'Línies',
  lnLabel: 'Lín',
  renderLabel: 'Render',
  themeLabel: 'Tema',
  themeDark: 'Fosc',
  themeLight: 'Clar',
  hideHud: 'Ocultar',
  showHud: 'Dades',
  exportPdfTitle: 'Exportar document a PDF',
  exportHtmlTitle: 'Exportar a HTML independent',
  toggleHudTitle: 'Mostrar o ocultar mètriques',
  truncationBanner:
    'El document supera el límit de seguretat de 5 MB per a la vista prèvia en viu. Mostrant contingut truncat per a un rendiment òptim.',
  copyCode: 'Copiar',
  copiedCode: '¡Copiat!',
  copyCodeTitle: 'Copiar codi al porta-retalls',
  mermaidSyntaxIncomplete: 'Sintaxi de Mermaid incompleta',
  mermaidSyntaxError: 'Error de sintaxi en Mermaid'
};

const FRENCH_STRINGS: UiStrings = {
  language: 'fr',
  ready: 'Prêt',
  untitled: 'Sans titre',
  linesLabel: 'Lignes',
  lnLabel: 'Lg',
  renderLabel: 'Rendu',
  themeLabel: 'Thème',
  themeDark: 'Sombre',
  themeLight: 'Clair',
  hideHud: 'Masquer',
  showHud: 'Stats',
  exportPdfTitle: 'Exporter le document au format PDF',
  exportHtmlTitle: 'Exporter en HTML autonome',
  toggleHudTitle: 'Afficher ou masquer les métriques',
  truncationBanner:
    "Le document dépasse la limite de sécurité de 5 Mo pour l'aperçu en direct. Affichage du contenu tronqué pour des performances optimales.",
  copyCode: 'Copier',
  copiedCode: 'Copié !',
  copyCodeTitle: 'Copier le code dans le presse-papiers',
  mermaidSyntaxIncomplete: 'Syntaxe Mermaid incomplète',
  mermaidSyntaxError: 'Erreur de syntaxe Mermaid'
};

const GERMAN_STRINGS: UiStrings = {
  language: 'de',
  ready: 'Bereit',
  untitled: 'Unbenannt',
  linesLabel: 'Zeilen',
  lnLabel: 'Zl',
  renderLabel: 'Render',
  themeLabel: 'Design',
  themeDark: 'Dunkel',
  themeLight: 'Hell',
  hideHud: 'Ausblenden',
  showHud: 'Stats',
  exportPdfTitle: 'Dokument als PDF exportieren',
  exportHtmlTitle: 'Als eigenständiges HTML exportieren',
  toggleHudTitle: 'Telemetrie-Metriken ein-/ausblenden',
  truncationBanner:
    'Dokument überschreitet das 5-MB-Sicherheitslimit für die Live-Vorschau. Gekürzter Inhalt wird für optimale Geschwindigkeit angezeigt.',
  copyCode: 'Kopieren',
  copiedCode: 'Kopiert!',
  copyCodeTitle: 'Code in die Zwischenablage kopieren',
  mermaidSyntaxIncomplete: 'Mermaid-Syntax unvollständig',
  mermaidSyntaxError: 'Mermaid-Syntaxfehler'
};

const CATALAN_STRINGS: UiStrings = {
  language: 'ca',
  ready: 'A punt',
  untitled: 'Sense títol',
  linesLabel: 'Línies',
  lnLabel: 'Lín',
  renderLabel: 'Render',
  themeLabel: 'Tema',
  themeDark: 'Fosc',
  themeLight: 'Clar',
  hideHud: 'Amaga',
  showHud: 'Dades',
  exportPdfTitle: 'Exporta el document a PDF',
  exportHtmlTitle: 'Exporta a HTML independent',
  toggleHudTitle: 'Mostra o amaga mètriques',
  truncationBanner:
    'El document supera el límit de seguretat de 5 MB per a la visualització prèvia en viu. Es mostra contingut truncat per a un rendiment òptim.',
  copyCode: 'Copia',
  copiedCode: 'Copiat!',
  copyCodeTitle: 'Copia el codi al porta-retalls',
  mermaidSyntaxIncomplete: 'Sintaxi de Mermaid incompleta',
  mermaidSyntaxError: 'Error de sintaxi de Mermaid'
};

const ITALIAN_STRINGS: UiStrings = {
  language: 'it',
  ready: 'Pronto',
  untitled: 'Senza titolo',
  linesLabel: 'Linee',
  lnLabel: 'Ln',
  renderLabel: 'Render',
  themeLabel: 'Tema',
  themeDark: 'Scuro',
  themeLight: 'Chiaro',
  hideHud: 'Nascondi',
  showHud: 'Stats',
  exportPdfTitle: 'Esporta documento in PDF',
  exportHtmlTitle: 'Esporta in HTML autonomo',
  toggleHudTitle: 'Mostra o nascondi le metriche',
  truncationBanner:
    "Il documento supera il limite di sicurezza di 5 MB per l'anteprima in tempo reale. Mostra contenuto troncato per garantire la massima reattività.",
  copyCode: 'Copia',
  copiedCode: 'Copiato!',
  copyCodeTitle: 'Copia il codice negli appunti',
  mermaidSyntaxIncomplete: 'Sintassi Mermaid incompleta',
  mermaidSyntaxError: 'Errore di sintassi Mermaid'
};

const PORTUGUESE_STRINGS: UiStrings = {
  language: 'pt',
  ready: 'Pronto',
  untitled: 'Sem título',
  linesLabel: 'Linhas',
  lnLabel: 'Lin',
  renderLabel: 'Render',
  themeLabel: 'Tema',
  themeDark: 'Escuro',
  themeLight: 'Claro',
  hideHud: 'Ocultar',
  showHud: 'Estatísticas',
  exportPdfTitle: 'Exportar documento para PDF',
  exportHtmlTitle: 'Exportar para HTML independente',
  toggleHudTitle: 'Alternar métricas de telemetria',
  truncationBanner:
    'O documento excede o limite de segurança de 5 MB para visualização ao vivo. Exibindo conteúdo truncado para melhor desempenho.',
  copyCode: 'Copiar',
  copiedCode: 'Copiado!',
  copyCodeTitle: 'Copiar código para a área de transferência',
  mermaidSyntaxIncomplete: 'Sintaxe Mermaid incompleta',
  mermaidSyntaxError: 'Erro de sintaxe Mermaid'
};

const SIMPLIFIED_CHINESE_STRINGS: UiStrings = {
  language: 'zh',
  ready: '就绪',
  untitled: '无标题',
  linesLabel: '行数',
  lnLabel: '行',
  renderLabel: '渲染',
  themeLabel: '主题',
  themeDark: '深色',
  themeLight: '浅色',
  hideHud: '隐藏',
  showHud: '统计',
  exportPdfTitle: '将文档导出为 PDF',
  exportHtmlTitle: '导出为独立 HTML',
  toggleHudTitle: '显示或隐藏统计信息',
  truncationBanner:
    '文档超过 5 MB 实时预览安全限制。为保证流畅响应，当前显示截断内容。',
  copyCode: '复制',
  copiedCode: '已复制！',
  copyCodeTitle: '复制源代码到剪贴板',
  mermaidSyntaxIncomplete: 'Mermaid 语法未完成',
  mermaidSyntaxError: 'Mermaid 语法错误'
};

const RUSSIAN_STRINGS: UiStrings = {
  language: 'ru',
  ready: 'Готово',
  untitled: 'Без названия',
  linesLabel: 'Строки',
  lnLabel: 'Стр',
  renderLabel: 'Рендер',
  themeLabel: 'Тема',
  themeDark: 'Темная',
  themeLight: 'Светлая',
  hideHud: 'Скрыть',
  showHud: 'Инфо',
  exportPdfTitle: 'Экспортировать документ в PDF',
  exportHtmlTitle: 'Экспортировать в автономный HTML',
  toggleHudTitle: 'Показать или скрыть метрики',
  truncationBanner:
    'Размер документа превышает лимит безопасности 5 МБ для интерактивного предпросмотра. Показано сокращенное содержимое для лучшей производительности.',
  copyCode: 'Копировать',
  copiedCode: 'Скопировано!',
  copyCodeTitle: 'Копировать код в буфер обмена',
  mermaidSyntaxIncomplete: 'Незавершенный синтаксис Mermaid',
  mermaidSyntaxError: 'Ошибка синтаксиса Mermaid'
};

const JAPANESE_STRINGS: UiStrings = {
  language: 'ja',
  ready: '準備完了',
  untitled: '無題',
  linesLabel: '行数',
  lnLabel: '行',
  renderLabel: '描画',
  themeLabel: 'テーマ',
  themeDark: 'ダーク',
  themeLight: 'ライト',
  hideHud: '非表示',
  showHud: 'ステータス',
  exportPdfTitle: 'ドキュメントを PDF にエクスポート',
  exportHtmlTitle: 'スタンドアロン HTML にエクスポート',
  toggleHudTitle: 'テレメトリ指標の表示/非表示',
  truncationBanner:
    'ドキュメントがライブプレビューの 5 MB 安全制限を超えています。快適な操作性を維持するため、一部を切り詰めて表示しています。',
  copyCode: 'コピー',
  copiedCode: 'コピー完了！',
  copyCodeTitle: 'コードをクリップボードにコピー',
  mermaidSyntaxIncomplete: 'Mermaid 構文が不完全です',
  mermaidSyntaxError: 'Mermaid 構文エラー'
};

const KOREAN_STRINGS: UiStrings = {
  language: 'ko',
  ready: '준비 완료',
  untitled: '제목 없음',
  linesLabel: '줄 수',
  lnLabel: '줄',
  renderLabel: '렌더링',
  themeLabel: '테마',
  themeDark: '어둡게',
  themeLight: '밝게',
  hideHud: '숨기기',
  showHud: '상태',
  exportPdfTitle: '문서를 PDF로 내보내기',
  exportHtmlTitle: '독립 실행형 HTML로 내보내기',
  toggleHudTitle: '원격 측정 지표 표시/숨기기',
  truncationBanner:
    '문서가 라이브 미리보기 5 MB 안전 한도를 초과했습니다. 원활한 반응 속도를 위해 축약된 콘텐츠를 표시합니다.',
  copyCode: '복사',
  copiedCode: '복사됨!',
  copyCodeTitle: '코드를 클립보드에 복사',
  mermaidSyntaxIncomplete: 'Mermaid 구문이 완전하지 않습니다',
  mermaidSyntaxError: 'Mermaid 구문 오류'
};

const STRING_TABLES: Record<UiLanguage, UiStrings> = {
  es: SPANISH_STRINGS,
  en: ENGLISH_STRINGS,
  va: VALENCIAN_STRINGS,
  fr: FRENCH_STRINGS,
  de: GERMAN_STRINGS,
  ca: CATALAN_STRINGS,
  it: ITALIAN_STRINGS,
  pt: PORTUGUESE_STRINGS,
  zh: SIMPLIFIED_CHINESE_STRINGS,
  ru: RUSSIAN_STRINGS,
  ja: JAPANESE_STRINGS,
  ko: KOREAN_STRINGS
};

let activeLanguage: UiLanguage = 'en';

export function resolveUiLanguage(rawLanguage?: string | null): UiLanguage {
  if (!rawLanguage) {
    return 'en';
  }
  const normalized = rawLanguage.trim().toLowerCase();
  if (normalized.startsWith('es') || normalized === 'spanish') return 'es';
  if (normalized.startsWith('va') || normalized.includes('valenc')) return 'va';
  if (normalized.startsWith('fr') || normalized === 'french' || normalized === 'francais') return 'fr';
  if (normalized.startsWith('de') || normalized === 'german' || normalized === 'deutsch') return 'de';
  if (normalized.startsWith('ca') || normalized === 'catalan' || normalized === 'catala') return 'ca';
  if (normalized.startsWith('it') || normalized === 'italian' || normalized === 'italiano') return 'it';
  if (normalized.startsWith('pt') || normalized === 'portuguese' || normalized === 'portugues') return 'pt';
  if (normalized.startsWith('zh') || normalized.startsWith('cn') || normalized.includes('chinese')) return 'zh';
  if (normalized.startsWith('ru') || normalized === 'russian') return 'ru';
  if (normalized.startsWith('ja') || normalized.startsWith('jp') || normalized === 'japanese') return 'ja';
  if (normalized.startsWith('ko') || normalized.startsWith('kr') || normalized === 'korean') return 'ko';
  if (normalized.startsWith('en') || normalized === 'english') return 'en';
  return 'en';
}

export function setUiLanguage(rawLanguage?: string | null): UiStrings {
  activeLanguage = resolveUiLanguage(rawLanguage);
  return getUiStrings(activeLanguage);
}

export function getCurrentUiLanguage(): UiLanguage {
  return activeLanguage;
}

export function getUiStrings(lang: UiLanguage = activeLanguage): UiStrings {
  return STRING_TABLES[lang] || ENGLISH_STRINGS;
}
