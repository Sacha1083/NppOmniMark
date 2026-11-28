# ⚡ NppOmniMark (`npp-omnimark`)

> **Motor nativo acoplable de previsualización Markdown, LaTeX y Mermaid de alto rendimiento y 100% offline para Notepad++, impulsado por Microsoft Edge WebView2, streaming de búfer Zero-LOH y reconciliación incremental del DOM.**

🌐 **[English](README.md) | [Español](README.es.md)**

[![CI](https://github.com/Sacha1083/NppOmniMark/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Sacha1083/NppOmniMark/actions/workflows/ci.yml)
[![Release Packaging](https://github.com/Sacha1083/NppOmniMark/actions/workflows/release.yml/badge.svg)](https://github.com/Sacha1083/NppOmniMark/actions/workflows/release.yml)
[![Platform](https://img.shields.io/badge/Notepad%2B%2B-x64%20%7C%20x86-007ACC?logo=notepad%2B%2B&logoColor=white)](#-instalación-y-despliegue)
[![Runtime](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4?logo=dotnet&logoColor=white)](#-desarrollo-local-y-compilación-desde-código-fuente)
[![Engine](https://img.shields.io/badge/WebView2-Chromium%20Evergreen-0078D7?logo=microsoftedge&logoColor=white)](#-arquitectura-del-sistema)
[![Frontend](https://img.shields.io/badge/Frontend-TypeScript%20%7C%20Vite-3178C6?logo=typescript&logoColor=white)](#-desarrollo-local-y-compilación-desde-código-fuente)
[![Idiomas](https://img.shields.io/badge/Idiomas-12%20Idiomas%20Disponibles-orange)](#-soporte-multilingüe-y-configuración)
[![Performance](https://img.shields.io/badge/Memory-Zero--LOH%20Allocations-success)](#-streaming-de-búfer-scintilla-zero-loh-sci_getcharacterpointer)
[![Privacy](https://img.shields.io/badge/Privacy-100%25%20Offline%20%7C%20Zero%20Telemetry-brightgreen)](#-aislamiento-virtual-host-air-gapped-y-seguridad-csp)
[![License: Apache 2.0](https://img.shields.io/badge/License-Apache%202.0-blue.svg)](LICENSE)

---

## 📖 Acerca del Proyecto

**NppOmniMark** es un plugin nativo acoplable de nivel de producción para **Notepad++** (arquitecturas x64 y x86), diseñado para ofrecer renderizado instantáneo y en tiempo real de **GitHub Flavored Markdown (GFM)**, **matemáticas complejas en LaTeX (KaTeX)**, **diagramas interactivos Mermaid** y **resaltado sintáctico multilenguaje (`highlight.js`)**.

Tradicionalmente, la previsualización de Markdown en Notepad++ dependía de controles obsoletos basados en `System.Windows.Forms.WebBrowser` anclados a Internet Explorer 11 (Trident)—incompatibles con CSS moderno, sin soporte de WebAssembly y con fallos al representar MathML/SVG estándar—o de adaptaciones ingenuas de Chromium que sustituyen `element.innerHTML` en cada pulsación de tecla, causando microbloqueos en el hilo de interfaz (UI thread), pérdida de la posición de scroll y pausas severas por recolección de basura (Garbage Collector).

**NppOmniMark** supera estas limitaciones mediante una arquitectura de ingeniería de sistemas sin concesiones:
- **Streaming de búfer con cero asignaciones:** Lectura directa del *gap buffer* de Scintilla mediante interoperabilidad de punteros nativos, eliminando arrays de bytes intermedios.
- **Reconciliación incremental del DOM:** Actualización exclusiva de subárboles HTML modificados mediante `morphdom`, conservando ecuaciones KaTeX y gráficos Mermaid SVG pre-renderizados en una caché LRU de complejidad $O(1)$.
- **Consumo estricto de 0.0% CPU en segundo plano:** Desactiva de inmediato la lectura de documentos, temporizadores y la mensajería IPC cuando el panel está oculto o colapsado.
- **Ejecución 100% offline (Air-Gapped):** Todas las fuentes matemáticas, scripts y estilos están incrustados localmente sin ninguna dependencia de CDNs externas.
- **Localización nativa (12 Idiomas):** Soporte bilingüe y multilingüe integral con detección automática del idioma del sistema operativo en menús, ventanas y visor web.

> [!TIP]
> ### 💻 Requisitos del Sistema para Usuarios (Listo para usar)
> **¿Solo quieres usar el plugin en Notepad++?** ¡**NO** necesitas instalar Node.js, npm ni ninguna herramienta de programación!
> - **Sistema Operativo:** Windows 10 o Windows 11 (ediciones de 64 o 32 bits).
> - **Microsoft Edge WebView2:** Ya viene preinstalado de fábrica en casi todos los ordenadores con Windows 10 y 11.
>
> En resumen: **Mientras tengas Windows en tu ordenador, NppOmniMark te va a funcionar de inmediato.** ¡Instalar y listo! *(Herramientas como Node.js y MSBuild solo son necesarias si vas a compilar el código fuente tú mismo).*

---

## 🛠️ Arquitectura del Sistema

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/architecture_dark_es.png">
  <source media="(prefers-color-scheme: light)" srcset="docs/images/architecture_light_es.png">
  <img alt="Arquitectura del Sistema NppOmniMark" src="docs/images/architecture_light_es.png" width="100%">
</picture>

<details>
  <summary><b>🔍 Ver descripción textual de la arquitectura y flujo de datos (Accesibilidad / SEO)</b></summary>

### Componentes de la Arquitectura y Flujo de Datos

1. **Proceso Host de Notepad++ (Win32 / .NET Framework 4.8 / C#):**
   - **Interop de Búfer Scintilla (`ScintillaGateway`):** Consulta directamente el *gap buffer* interno de Scintilla mediante `SCI_GETCHARACTERPOINTER` (`2520`). Decodifica directamente desde el puntero unmanaged a `System.String`, evitando crear arrays en el Large Object Heap (LOH).
   - **Debouncer Adaptativo (`AdaptiveDebouncer`):** Ajusta dinámicamente los intervalos de espera según el volumen de líneas del archivo (40 ms para $<1\text{k}$ líneas, 120 ms para $1\text{k}-5\text{k}$ líneas, 250 ms para $>5\text{k}$ líneas) priorizando siempre la fluidez de escritura en el editor.
   - **Coordinador de Vista Previa (`PreviewCoordinator`):** Controla el ciclo de vida de renderizado, bloquea el consumo de CPU al 0.0% estricto cuando el panel está oculto y aplica una guarda de exclusión antirrebote de 150 ms para impedir bucles infinitos de scroll.
   - **Serializador JSON Rápido (`FastJsonSerializer`):** Generador manual de JSON y escáner ultraligero sin reflexión para máxima velocidad en la mensajería IPC.
   - **Ventana de Acoplamiento (`PreviewDockingForm`) y Servicio de Exportación (`DocumentExportService`):** Formulario Win32 acoplable con WebView2 y pantalla de carga suave (*splash overlay*) para evitar parpadeos al iniciar, delegando los diálogos de guardado y exportación PDF/HTML a `DocumentExportService`.
   - **Diálogos Modales:** Ventana de «Configuración...» (`SettingsDialog`), diálogo avanzado de «Exportar a PDF...» (`PdfExportOptionsDialog`) y ventana de «Acerca de...» (`AboutDialog`) con enlace directo a GitHub.

2. **Canal de Comunicación IPC (Puente Chromium):**
   - Mensajería asíncrona bidireccional estructurada mediante `PostWebMessageAsJson` y `WebMessageReceived` con contratos discretos: Host → WebView2 (`RENDER_MD`, `SYNC_SCROLL`, `APPLY_THEME`, `REQUEST_HTML_EXPORT`, `SET_HUD_VISIBLE`, `SET_LANGUAGE`) y WebView2 → Host (`WEBVIEW_READY`, `PREVIEW_SCROLLED`, `OPEN_EXTERNAL_LINK`, `HTML_EXPORT_READY`, `EXPORT_PDF_REQUESTED`, `EXPORT_HTML_REQUESTED`, `HUD_VISIBILITY_CHANGED`).

3. **Motor Frontend Offline (Chromium WebView2 / TypeScript / Vite):**
   - **Mapeo Seguro de Hosts Virtuales:** `https://npp-markdown.local/` sirve scripts empaquetados, hojas de estilo y 20 fuentes KaTeX. `https://npp-workspace.local/` resuelve imágenes locales relativas de forma segura sin exponer el protocolo `file://`.
   - **Procesador Markdown (`markdown-it`):** Soporte total de GFM, tablas, listas de tareas y resaltado de sintaxis con `highlight.js`.
   - **Carga Perezosa de Mermaid y Caché LRU de Dos Niveles:** Mermaid se carga bajo demanda (`import('mermaid')`), respaldado por 500 ranuras para expresiones KaTeX y 150 ranuras para gráficos Mermaid SVG indexadas por hashes deterministas de 53 bits (`cyrb53`).
   - **Reconciliador Incremental del DOM (`morphdom`):** Compara los atributos `data-render-hash` y actualiza únicamente los bloques modificados en $O(1)$, evitando parpadeos visuales y reteniendo la selección de texto.
   - **Controlador de Sincronización de Scroll (`ScrollSyncController`):** Calcula anclajes a nivel subpíxel mediante `ResizeObserver` e interpolación lineal por tramos para correlacionar alturas renderizadas con líneas de texto en Scintilla.

</details>

---

## ✨ Capacidades Técnicas Principales

### ⚡ Streaming de búfer Scintilla Zero-LOH (`SCI_GETCHARACTERPOINTER`)
- **Acceso directo al Gap Buffer:** En lugar de asignar arrays temporales `byte[]` mediante `SCI_GETTEXT`—lo cual en .NET Framework provoca que búferes $\ge 85{,}000$ bytes caigan en el **Large Object Heap (LOH)** desencadenando costosas recolecciones Gen 2—`ScintillaGateway` obtiene un puntero nativo directo mediante `SCI_GETCHARACTERPOINTER` (`2520`).
- **Decodificación UTF-8 Zero-Copy y Límite Seguro de 5 MB:** La decodificación directa mediante `Encoding.UTF8.GetString(nativeBytes, bytesToDecode)` recorta el búfer en crudo a 5 MB respetando límites UTF-8 multibyte antes de asignar cadenas en memoria administrada, eliminando latencia en archivos gigantes.
- **Controlador Debounce Adaptativo:** Despacha actualizaciones con umbrales autoajustables:
  - Archivos pequeños ($< 1{,}000$ líneas): **40 ms** (respuesta inmediata).
  - Archivos medianos ($1{,}000 - 5{,}000$ líneas): **120 ms**.
  - Archivos grandes ($> 5{,}000$ líneas): **250 ms** (prioriza la fluidez de escritura en Scintilla).

### 🔄 Diffing incremental del DOM sin parpadeos (`morphdom` + Caché LRU `cyrb53`)
- **Hashing determinista de subárboles:** Cada bloque analizado se etiqueta con `data-line-start`, `data-line-end` y un hash `cyrb53` determinista de 53 bits (`data-render-hash`).
- **Omisión de subárboles en O(1):** Durante la reconciliación del DOM, `onBeforeElUpdated` comprueba el hash al instante:
  ```typescript
  if (fromEl.getAttribute('data-render-hash') === toEl.getAttribute('data-render-hash')) {
    return false; // Omite reconciliar el subárbol completo en O(1)
  }
  ```
- **Eliminación del parpadeo (Flicker):** Conserva elementos `<svg>` ya hidratados de Mermaid, nodos KaTeX y la selección de texto activa sin recálculos de diseño (*layout thrashing*).
- **Memoización LRU de dos niveles:**
  - Caché de fórmulas KaTeX: **500 entradas** (renderizado instantáneo de expresiones recurrentes).
  - Caché de diagramas SVG Mermaid: **150 entradas** (omite por completo el re-parseo de Mermaid al editar texto en otras líneas).

### 📐 Sincronización de scroll matemática a nivel subpíxel
- **Solución a la asimetría de densidades:** Los diagramas y ecuaciones matemáticas ocupan alturas en píxeles muy distintas a las líneas de texto Markdown equivalentes; un scroll basado en porcentajes simples resulta completamente impreciso.
- **Interpolación lineal por tramos:** `ScrollSyncController` rastrea los anclajes del diseño mediante `ResizeObserver`, realiza una búsqueda binaria ($O(\log N)$) y aplica interpolación lineal por tramos:
  $$\text{scrollTop} = \text{anchor.offsetTop} + \left( \frac{\text{targetLine} - \text{anchor.lineStart}}{\max(1,\, \text{anchor.lineEnd} - \text{anchor.lineStart})} \right) \times \text{anchor.offsetHeight}$$
- **Ajuste de salto de línea (Word-Wrap) y pliegue de código:** Traduce líneas lógicas a líneas visuales usando `SCI_VISIBLEFROMDOCLINE` (`2220`) antes de invocar `SCI_SETFIRSTVISIBLELINE` (`2613`).
- **Guarda de exclusión antirrebote de 150 ms:** Los bucles de retroalimentación bidireccional entre Scintilla y WebView2 quedan bloqueados por una guarda temporal atómica.

### 🔒 Aislamiento Virtual Host Air-Gapped y Seguridad CSP
- **Sin exposición del protocolo `file://`:** WebView2 jamás accede directamente a rutas de archivos del sistema operativo mediante `file://`, evitando vulnerabilidades de escalado de directorios (*path traversal*).
- **Mapeo de host virtual dedicado:**
  - `https://npp-markdown.local/`: Mapea a la carpeta local de solo lectura `assets/` del plugin (scripts empaquetados, estilos y 20 fuentes KaTeX `.woff2`).
  - `https://npp-workspace.local/`: Mapea dinámicamente al directorio del archivo Markdown abierto, permitiendo resolver rutas relativas de imágenes (`![Arquitectura](./docs/images/arch.png)`) de forma segura.
- **Sanitización XSS y CSP Estricta:** El HTML incrustado en Markdown se sanitiza con **DOMPurify** (conservando checkboxes GFM, MathML de KaTeX y etiquetas SVG de Mermaid mientras bloquea `<script>`, `<iframe>`, `<meta>` y handlers inline `on*`), junto con una CSP sin `'unsafe-inline'` en scripts.
- **Contención de enlaces externos:** Intercepta `NavigationStarting` y `NewWindowRequested`, validando cada URI con una lista blanca estricta en C# (`http://`, `https://`, `mailto:`) antes de abrir el navegador predeterminado del sistema.

### 🎨 Sincronización profunda con los temas de Notepad++ y Scintilla
- **Extracción nativa de colores:** Lee los colores de Scintilla y Notepad++ mediante las APIs Win32 `COLORREF` (`NPPM_GETEDITORDEFAULTBACKGROUNDCOLOR`, `NPPM_GETEDITORDEFAULTFOREGROUNDCOLOR`).
- **Modo Claro / Oscuro automático:** Aplica automáticamente la paleta correspondiente (tema oscuro `#1e1e1e` o tema claro estilo GitHub), adaptando tipografías, resaltado de sintaxis y trazos SVG en tiempo real.
- **Transición suave con pantalla de carga:** El *splash overlay* integrado previene parpadeos en negro durante la inicialización en frío de WebView2.

### 📊 Barra HUD de diagnóstico y telemetría en tiempo real
- **Instrumentación integrada:** Barra plegable situada sobre el lienzo de previsualización que muestra:
  - Nombre del documento activo (con ruta completa en el tooltip) y recuento total de líneas (`Lines`).
  - Línea actual del cursor en el editor (`Ln`).
  - Latencia total del pipeline de renderizado (`Render`, en milisegundos).
  - Tasa de aciertos y entradas en caché LRU de **KaTeX** y **Mermaid** en tiempo real.
  - Polaridad del tema activo (`Dark`/`Light`).
- **Acciones directas:** Botones de un solo clic para exportación inmediata a **PDF** y **HTML**, además de botón para ocultar/mostrar la barra.

### 📄 Exportación avanzada a PDF vectorial y HTML autónomo
- **Configuración de página y márgenes:** La ventana `PdfExportOptionsDialog` permite elegir tamaño de papel (A4, Carta, Oficio, A3, A5), orientación (Vertical u Horizontal) y márgenes (Estándar 10 mm, Estrecho 5 mm, Amplio 20 mm, Sin márgenes 0 mm o Personalizado).
- **Fondo y vista previa de impresión:** Casillas para imprimir colores y fondos (código, tablas, citas), incluir encabezado/pie de página y botón para abrir la vista previa de impresión nativa del navegador.
- **Exportación HTML autocontenida:** Incrusta todos los estilos CSS, fuentes locales `.woff2` de KaTeX, diagramas SVG, código KaTeX/MathML e imágenes locales del espacio de trabajo (`https://npp-workspace.local/...` embebidas como URLs `data:` de hasta 5 MB) en un único archivo `.html` independiente, listo para visualizar en cualquier navegador sin dependencias externas.

---

## 🌐 Soporte Multilingüe y Configuración

NppOmniMark cuenta con localización nativa sin dependencias externas tanto en el host C# WinForms (menús, diálogos, splash) como en el frontend WebView2 (barra HUD, botones de copia de código y alertas).

| Idioma | Código | Nombre Nativo |
| :--- | :---: | :--- |
| **Automático** | `auto` | Detectado automáticamente según el sistema operativo |
| **Español** | `es` | Español |
| **Inglés** | `en` | English |
| **Valenciano** | `va` | Valencià |
| **Francés** | `fr` | Français |
| **Alemán** | `de` | Deutsch |
| **Catalán** | `ca` | Català |
| **Italiano** | `it` | Italiano |
| **Portugués** | `pt` | Português |
| **Chino simplificado** | `zh` | 简体中文 |
| **Ruso** | `ru` | Русский |
| **Japonés** | `ja` | 日本語 |
| **Coreano** | `ko` | 한국어 |

---

## 📊 Comparativa de Arquitectura

| Capacidad | Plugins Tradicionales IE11 (`WebBrowser`) | Adaptaciones Básicas de WebView2 | **NppOmniMark** |
| :--- | :--- | :--- | :--- |
| **Motor de Renderizado** | Trident obsoleto (IE11) | Chromium (reemplazo íntegro de `innerHTML`) | **Chromium + Diffing Incremental con `morphdom`** |
| **Acceso al Búfer** | `SCI_GETTEXT` asigna `byte[]` en el LOH | Copia `byte[]` + UTF-8 en cada pulsación | **Zero-LOH `SCI_GETCHARACTERPOINTER` (`2520`)** |
| **CPU en Segundo Plano** | Parsea en cada notificación | Serializa IPC aun estando oculto | **Estricto `0.0%` CPU (retorno inmediato si `IsVisible == false`)** |
| **Caché de Fórmulas y Diagramas** | Inexistente / Requiere CDN externa | Re-renderiza todo en cada pulsación | **Caché LRU `cyrb53` en $O(1)$ (500 Math / 150 SVG)** |
| **Sincronización de Scroll** | Basada en porcentajes (desfase con gráficos) | Saltos bruscos por cabecera | **Interpolación Lineal por Tramos + Guarda de 150 ms** |
| **Aceleración por GPU** | Anclado al renderizador por software de Trident | Sin opción de ajuste | **Control de aceleración por hardware en WebView2** |
| **Uso Offline** | No funciona sin internet | Falla al faltar `cdn.jsdelivr.net` | **Paquete 100% Offline (Fuentes locales `.woff2` + Assets)** |
| **Exportación** | Solo diálogo de impresión del navegador | Fragmento HTML plano sin estilos | **Diálogo Avanzado PDF Vectorial y HTML Autónomo** |
| **Localización** | Textos fijos en inglés | Monolingüe | **12 Idiomas + Detección Automática de Windows** |

---

## 🎮 Comandos de Menú y Atajos

Accesibles en Notepad++ bajo **Plugins $\rightarrow$ NppOmniMark** (con separadores nativos y traducción Win32 en tiempo real):

```text
Alternar vista previa Markdown     [Ctrl+Shift+M]
Sincronizar desplazamiento
───────────────────────────────────────────────
Exportar a PDF...
Exportar a HTML...
───────────────────────────────────────────────
Configuración...
Acerca de...
```

| Comando | Atajo | Descripción |
| :--- | :---: | :--- |
| **Alternar vista previa Markdown** | `Ctrl+Shift+M` | Abre o cierra el panel de previsualización en vivo acoplable (`DWS_DF_CONT_RIGHT`). |
| **Sincronizar desplazamiento** | — | Activa o desactiva el scroll bidireccional sincronizado entre el editor y la vista previa. |
| **Exportar a PDF...** | — | Abre el diálogo de configuración de página y márgenes para exportar a PDF vectorial. |
| **Exportar a HTML...** | — | Genera un documento `.html` autocontenido e independiente con todos los recursos incrustados. |
| **Configuración...** | — | Abre la ventana de ajustes de idioma, apertura automática, aceleración GPU y DevTools. |
| **Acerca de...** | — | Muestra información de versión, arquitectura (`x64`/`x86`), descripción y enlace a GitHub. |

### Persistencia de Configuración (`settings.json`)

Las preferencias se guardan automáticamente entre sesiones en:
```text
%APPDATA%\Notepad++\plugins\config\NppOmniMark\settings.json
```
```json
{
  "syncScrollEnabled": true,
  "hudVisible": true,
  "autoOpenOnMarkdownFiles": false,
  "hardwareAccelerationEnabled": true,
  "language": "Auto",
  "zoomFactor": 1.0,
  "pdfPageSize": "A4",
  "pdfOrientation": "Portrait",
  "pdfMarginPreset": "Standard",
  "pdfMarginTopMm": 10.0,
  "pdfMarginBottomMm": 10.0,
  "pdfMarginLeftMm": 10.0,
  "pdfMarginRightMm": 10.0,
  "pdfPrintBackgrounds": true,
  "pdfPrintHeaderAndFooter": false
}
```

---

## 🚀 Desarrollo Local y Compilación desde Código Fuente

> [!NOTE]
> **Aviso para usuarios:** Esta sección está dirigida **exclusivamente** a desarrolladores que deseen modificar el código fuente y compilar el plugin por su cuenta. Los usuarios normales **no** necesitan instalar Node.js, npm ni Visual Studio para usar el plugin.

### Requisitos Previos de Desarrollo (Solo para compilar desde el código fuente)
- **Windows 10 / 11** con [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/en-us/microsoft-edge/webview2/).
- **Node.js 20+** y `npm` *(únicamente para compilar los recursos estáticos del frontend)*.
- **JetBrains Rider**, **Visual Studio 2022** o **MSBuild** *(compila contra `.NET Framework 4.8` mediante paquetes NuGet de ensamblados de referencia, sin necesidad de `nuget.exe`)*.

### 1. Validar, Probar y Compilar el Motor Frontend (`TypeScript + Vite`)

> [!IMPORTANT]
> La carpeta `NppOmniMark/assets/` es un artefacto generado al compilar y no está versionada en Git. Ejecuta siempre `npm run build` dentro de `frontend/` tras clonar el repositorio antes de compilar la solución C#.

```powershell
cd frontend
npm ci
npm run lint      # Ejecuta ESLint sobre src/ y tests/
npm test          # Ejecuta los tests unitarios con Vitest
npm run build     # Compila el bundle offline y los assets en ../NppOmniMark/assets/
cd ..
```

### 2. Compilar y Probar el Host C# (`MSBuild + xUnit`)
```powershell
# Restaurar paquetes NuGet (WebView2 SDK, UnmanagedExports, xUnit, ref assemblies .NET 4.8)
msbuild NppOmniMark.sln /t:Restore /v:minimal

# Compilar versiones Release para x64 y x86
msbuild NppOmniMark.sln /t:Rebuild /p:Configuration=Release /p:Platform=x64 /v:minimal
msbuild NppOmniMark.sln /t:Rebuild /p:Configuration=Release /p:Platform=x86 /v:minimal

# Ejecutar la suite xUnit del host (x64)
& "$env:USERPROFILE\.nuget\packages\xunit.runner.console\2.9.2\tools\net472\xunit.console.exe" .\NppOmniMark.Tests\bin\Release-x64\NppOmniMark.Tests.dll -noshadow
```

### 3. Script Automatizado de Compilación y Despliegue (`deploy-local.ps1`)

> [!NOTE]
> Compilar el proyecto C# en Rider o Visual Studio únicamente genera los binarios en `NppOmniMark\bin\<Configuration>-<Platform>\`. **No** reempaqueta los assets del frontend en Vite ni actualiza la carpeta `dist/`.

Utiliza [`scripts/deploy-local.ps1`](scripts/deploy-local.ps1) para automatizar todo el proceso:

```powershell
# 🚀 Desarrollo Activo: Compila frontend + compila C# + empaqueta en dist + instala en Notepad++
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\deploy-local.ps1

# 📦 Empaquetado Solo: Compila todo y actualiza dist/ sin reiniciar Notepad++
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\deploy-local.ps1 -StageOnly
```

---

## 🧪 Pruebas Automatizadas e Integración Continua

La integración continua está automatizada mediante **GitHub Actions** ([`.github/workflows/ci.yml`](.github/workflows/ci.yml)) para cada commit y pull request hacia la rama `main`.

Ejecuta las pruebas localmente:

```powershell
# 1. Lint y Pruebas del Frontend (ESLint + Vitest)
npm.cmd run lint --prefix frontend
npm.cmd test --prefix frontend

# 2. Pruebas Unitarias del Host (C# xUnit - x64)
& "$env:USERPROFILE\.nuget\packages\xunit.runner.console\2.9.2\tools\net472\xunit.console.exe" .\NppOmniMark.Tests\bin\Release-x64\NppOmniMark.Tests.dll -noshadow
```

Las pruebas verifican:
- **`ExternalLinkValidatorTests` y `Utf8TruncationTests`**: Validación estricta de esquemas URI (`http`/`https`/`mailto`) y truncado seguro en límites UTF-8 multibyte.
- **`FastJsonSerializerTests`**: Serialización y parseo JSON sin reflexión para IPC, ajustes y recursos de localización embebidos.
- **`AdaptiveDebouncerTests`**: Aceleración y throttling dinámico según el número de líneas.
- **`PreviewCoordinatorTests`**: Comprobación de 0.0% CPU en segundo plano, bloqueo bidireccional de scroll, cambio de pestaña, truncado y guarda antirrebote.
- **`PluginSettingsTests`, `LocalizationTests` y `RgbColorAndThemeTests`**: Decodificación `COLORREF`, guardado atómico, rechazo de enums inválidos y cobertura íntegra de los 12 idiomas embebidos.
- **Suite Vitest Frontend**: Sanitización XSS con DOMPurify, carga perezosa de Mermaid, exportación HTML independiente, `ThemeManager`, `cyrb53`, caché LRU y reconciliación con `morphdom`.

---

## 📦 Instalación y Despliegue

### Opción A — Plugins Admin de Notepad++ (Recomendada)
1. En Notepad++, abre el menú **Plugins $\rightarrow$ Plugins Admin...**
2. Busca **NppOmniMark**.
3. Marca la casilla y haz clic en **Install**. Notepad++ se reiniciará con el plugin activado.

### Opción B — Instalación Manual
1. Descarga la versión más reciente `NppOmniMark-vX.Y.Z-x64.zip` (para Notepad++ de 64 bits) o `NppOmniMark-vX.Y.Z-x86.zip` (para 32 bits) desde [**GitHub Releases**](https://github.com/Sacha1083/NppOmniMark/releases).
2. Extrae el contenido en la carpeta de plugins de Notepad++ (`%PROGRAMFILES%\Notepad++\plugins\NppOmniMark\`):

```text
<Directorio de Instalación de Notepad++>\
└── plugins\
    └── NppOmniMark\
        ├── NppOmniMark.dll
        ├── Microsoft.Web.WebView2.Core.dll
        ├── Microsoft.Web.WebView2.WinForms.dll
        ├── WebView2Loader.dll
        ├── runtimes\
        │   └── win-x64\native\WebView2Loader.dll   (o win-x86)
        └── assets\
            ├── index.html
            ├── bundles\
            │   ├── index.js
            │   ├── index.css
            │   └── *.js                            (chunks diferidos de Mermaid)
            └── fonts\
                ├── KaTeX_Main-Regular.woff2
                ├── KaTeX_Math-Italic.woff2
                └── ...
```

---

## 📄 Licencia

Publicado bajo licencia **Apache License 2.0** - consulta el archivo [`LICENSE`](./LICENSE) para más detalles.

---

## 👤 Autor

Creado con ❤️ por **Carlos ([@Sacha1083](https://github.com/Sacha1083))** desde Crevillente, Alicante.
Repositorio: [https://github.com/Sacha1083/NppOmniMark](https://github.com/Sacha1083/NppOmniMark)
