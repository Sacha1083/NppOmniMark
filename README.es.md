# ⚡ NppOmniMark (`npp-omnimark`)

> **Motor nativo acoplable de previsualización Markdown, LaTeX y Mermaid de alto rendimiento y 100% offline para Notepad++, impulsado por Microsoft Edge WebView2, streaming de búfer Zero-LOH y reconciliación incremental del DOM.**

🌐 **[English](README.md) | [Español](README.es.md)**

[![CI](https://github.com/Sacha1083/NppOmniMark/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Sacha1083/NppOmniMark/actions/workflows/ci.yml)
[![Release Packaging](https://github.com/Sacha1083/NppOmniMark/actions/workflows/release.yml/badge.svg)](https://github.com/Sacha1083/NppOmniMark/actions/workflows/release.yml)
[![Platform](https://img.shields.io/badge/Notepad%2B%2B-x64%20%7C%20x86-007ACC?logo=notepad%2B%2B&logoColor=white)](#-instalación-y-despliegue)
[![Runtime](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4?logo=dotnet&logoColor=white)](#-guía-rápida-y-desarrollo-local)
[![Engine](https://img.shields.io/badge/WebView2-Chromium%20Evergreen-0078D7?logo=microsoftedge&logoColor=white)](#-arquitectura-del-sistema)
[![Frontend](https://img.shields.io/badge/Frontend-TypeScript%20%7C%20Vite-3178C6?logo=typescript&logoColor=white)](#-guía-rápida-y-desarrollo-local)
[![Performance](https://img.shields.io/badge/Memory-Zero--LOH%20Allocations-success)](#1-streaming-de-búfer-scintilla-zero-loh-sci_getcharacterpointer)
[![Privacy](https://img.shields.io/badge/Privacy-100%25%20Offline%20%7C%20Zero%20Telemetry-brightgreen)](#4-aislamiento-virtual-host-air-gapped-y-seguridad-csp)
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

---

## ✨ Capacidades Técnicas Principales

### ⚡ Streaming de búfer Scintilla Zero-LOH (`SCI_GETCHARACTERPOINTER`)
- **Acceso directo al Gap Buffer:** En lugar de asignar arrays temporales `byte[]` mediante `SCI_GETTEXT`—lo cual en .NET Framework provoca que búferes $\ge 85{,}000$ bytes caigan en el **Large Object Heap (LOH)** desencadenando costosas recolecciones Gen 2—`ScintillaGateway` obtiene un puntero nativo directo mediante `SCI_GETCHARACTERPOINTER` (`2520`).
- **Decodificación UTF-8 Zero-Copy:** La decodificación directa del puntero a `System.String` administrado mediante `new string((sbyte*)ptr, 0, length, Encoding.UTF8)` suprime asignaciones intermedias y elimina por completo la latencia de escritura en archivos de más de 100.000 líneas.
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
- **Ajuste de ajuste de línea (Word-Wrap) y pliegue de código:** Traduce líneas lógicas a líneas visuales usando `SCI_VISIBLEFROMDOCLINE` (`2220`) antes de invocar `SCI_SETFIRSTVISIBLELINE` (`2613`).
- **Guarda de exclusión antirrebote de 150 ms:** Los bucles de retroalimentación bidireccional entre Scintilla y WebView2 quedan bloqueados por una guarda temporal atómica.

### 🔒 Aislamiento Virtual Host Air-Gapped y Seguridad CSP
- **Sin exposición del protocolo `file://`:** WebView2 jamás accede directamente a rutas de archivos del sistema operativo mediante `file://`, evitando vulnerabilidades de escalado de directorios (*path traversal*).
- **Mapeo de host virtual dedicado:**
  - `https://npp-markdown.local/`: Mapea a la carpeta local de solo lectura `assets/` del plugin (scripts empaquetados, estilos y 20 fuentes KaTeX `.woff2`).
  - `https://npp-workspace.local/`: Mapea dinámicamente al directorio del archivo Markdown abierto, permitiendo resolver rutas relativas de imágenes (`![Arquitectura](./docs/arch.png)`) de forma segura.
- **Contención de enlaces externos:** Intercepta `NavigationStarting` y `NewWindowRequested`, redirigiendo enlaces externos (`http://`, `https://`, `mailto:`) al navegador predeterminado del sistema bajo una estricta directiva CSP.

### 🎨 Sincronización profunda con los temas de Notepad++ y Scintilla
- **Extracción nativa de colores:** Lee los colores de Scintilla y Notepad++ mediante las APIs Win32 `COLORREF` (`NPPM_GETEDITORDEFAULTBACKGROUNDCOLOR`, `NPPM_GETEDITORDEFAULTFOREGROUNDCOLOR`).
- **Modo Claro / Oscuro automático:** Aplica automáticamente la paleta correspondiente (tema oscuro `#1e1e1e` o tema claro estilo GitHub), adaptando tipografías, resaltado de sintaxis y trazos SVG en tiempo real.

### 📊 Barra HUD de diagnóstico y telemetría en tiempo real
- **Instrumentación integrada:** Barra plegable situada sobre el lienzo de previsualización que muestra:
  - Ruta del documento activo y recuento de líneas.
  - Posición del cursor en tiempo real (`Línea`, `Col`).
  - Latencia total del pipeline de renderizado (en milisegundos).
  - Tasa de acierto de la caché LRU de KaTeX (%) y Mermaid (%).
- **Acciones directas:** Botones de un solo clic para exportación inmediata a **PDF** y **HTML**.

### 📄 Exportación vectorial a PDF y HTML autónomo de archivo único
- **Generación de PDF vectorial:** Utiliza `CoreWebView2.PrintToPdfAsync` con reglas dedicadas `@media print`, produciendo saltos de página limpios, texto vectorial nítido y diagramas SVG escalables.
- **Exportación HTML autocontenida:** Incrusta todos los estilos CSS, diagramas SVG y código KaTeX/MathML en un único archivo `.html` independiente, listo para enviar o visualizar en cualquier navegador sin dependencias externas.

---

## 🛠️ Arquitectura del Sistema

```
                  +-------------------------------------------------------------+
                  |               Proceso Host de Notepad++                     |
                  |                (Win32 / .NET Framework 4.8)                 |
                  +------------------------------+------------------------------+
                                                 |
         +---------------------------------------+---------------------------------------+
         |                                                                               |
         v                                                                               v
+-----------------------------------+                           +-----------------------------------+
|    Interop de Búfer Scintilla     |                           |    Ventana de Acoplamiento (UI)  |
|  (P/Invoke y Punteros Nativos)    |                           |     (Native Win32 Docking)        |
+-----------------+-----------------+                           +-----------------+-----------------+
                  |                                                               |
                  | SCI_GETCHARACTERPOINTER (Zero-LOH)                            | PostWebMessageAsJson
                  v                                                               v
+-----------------------------------+                           +-----------------------------------+
|      PreviewCoordinator           |-------------------------->|    Microsoft Edge WebView2        |
|  - Puerta 0.0% CPU Inactiva       |                           |  - Entorno CoreWebView2           |
|  - Guarda Antirrebote 150ms       |                           |  - Mapeo Virtual Host de Seguridad|
|  - FastJsonSerializer (Zero-Refl) |                           +-----------------+-----------------+
+-----------------+-----------------+                                             |
                  ^                                                               |
                  | SCN_MODIFIED / SCN_UPDATEUI                                   | Despacho Mensajes IPC
                  |                                                               v
+-----------------+-----------------+                           +-----------------------------------+
|      AdaptiveDebouncer            |                           |     Motor Frontend Offline        |
|  40ms (<1k) | 120ms | 250ms (>5k) |                           |  - markdown-it (GFM + Tareas)     |
+-----------------------------------+                           |  - Caché LRU cyrb53 (Math y SVG)  |
                                                                |  - Reconciliador DOM morphdom     |
                                                                |  - ScrollSyncController (Bi-Dir)  |
                                                                +-----------------------------------+
```

---

## 📊 Comparativa Arquitectónica

| Característica | Plugins heredados IE11 (`WebBrowser`) | Plugins WebView2 ingenuos | **NppOmniMark** |
| :--- | :--- | :--- | :--- |
| **Motor de Renderizado** | Trident obsoleto (IE11) | Chromium (reemplazo íntegro de `innerHTML`) | **Chromium + Diffing Incremental con `morphdom`** |
| **Acceso al Búfer** | `SCI_GETTEXT` asigna `byte[]` en el LOH | Copia `byte[]` + UTF-8 en cada pulsación | **Zero-LOH `SCI_GETCHARACTERPOINTER` (`2520`)** |
| **CPU en Segundo Plano** | Parsea en cada notificación | Serializa IPC aun estando oculto | **Estricto `0.0%` CPU (retorno inmediato si `IsVisible == false`)** |
| **Caché de Fórmulas y Diagramas** | Inexistente / Requiere CDN externa | Re-renderiza todo en cada pulsación | **Caché LRU `cyrb53` en $O(1)$ (500 Math / 150 SVG)** |
| **Sincronización de Scroll** | Basada en porcentajes (desfase con gráficos) | Saltos bruscos por cabecera | **Interpolación Lineal por Tramos + Guarda de 150 ms** |
| **Uso Offline** | No funciona sin internet | Falla al faltar `cdn.jsdelivr.net` | **Paquete 100% Offline (Fuentes locales `.woff2` + Assets)** |
| **Exportación** | Solo diálogo de impresión del navegador | Fragmento HTML plano sin estilos | **PDF Vectorial (`PrintToPdfAsync`) y HTML Autónomo** |

---

## 🎮 Comandos de Menú y Atajos

Accesibles en Notepad++ bajo **Plugins $\rightarrow$ NppOmniMark**:

| Comando | Atajo | Descripción |
| :--- | :---: | :--- |
| **Toggle Markdown Preview** | `Ctrl+Alt+M` | Abre o cierra el panel de previsualización en vivo acoplable (`DWS_DF_CONT_RIGHT`). |
| **Synchronize Scroll** | — | Activa o desactiva el scroll bidireccional sincronizado entre el editor y la vista previa. |
| **Auto-Open on Markdown Files** | — | Despliega automáticamente el panel de previsualización al abrir un archivo `.md` / `.markdown`. |
| **Export to PDF...** | — | Genera un archivo PDF vectorial de alta resolución mediante `CoreWebView2.PrintToPdfAsync`. |
| **Export to HTML...** | — | Genera un documento `.html` autocontenido e independiente con todos los recursos incrustados. |
| **Open DevTools** | — | Abre las herramientas de desarrollo F12 de Chromium para depuración e inspección del DOM. |
| **About NppOmniMark** | — | Muestra información de versión, arquitectura, telemetría y licencia. |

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
  "zoomFactor": 1.0
}
```

---

## 🚀 Guía Rápida y Desarrollo Local

### Requisitos Previos
- **Windows 10 / 11** con [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/en-us/microsoft-edge/webview2/) (incluido de serie en Windows 10/11).
- **Node.js 20+** y `npm`.
- **JetBrains Rider**, **Visual Studio 2022** o **MSBuild** con el paquete de desarrollo **.NET Framework 4.8 / 4.8.1 Developer Pack**.
- **NuGet CLI** (`nuget.exe` accesible en el PATH del sistema).

---

### ¿Dónde compila Rider vs. el Script de Despliegue?

Es fundamental comprender la diferencia entre compilar desde el IDE y ejecutar el script automatizado:

1. **Al pulsar "Build whole solution" en Rider o Visual Studio:**
   - Compila únicamente el código C# a la carpeta interna del proyecto:
     - `Release | x64` $\rightarrow$ `NppOmniMark\bin\Release-x64\`
     - `Debug | x64` $\rightarrow$ `NppOmniMark\bin\Debug-x64\`
   - **NO** recompila el frontend web en TypeScript/Vite.
   - **NO** actualiza la carpeta empaquetada `dist\NppOmniMark\`.
   - **NO** copia los archivos a la carpeta de plugins de Notepad++.

2. **Al ejecutar el script de despliegue (`deploy-local.ps1`):**
   - Automatiza la compilación completa de ambos mundos (Frontend + C#) y empaqueta la distribución en `dist\NppOmniMark\`.

---

### 1. Compilar y probar el Frontend (`TypeScript + Vite`)
```powershell
cd frontend
npm ci
npm test          # Ejecuta los tests unitarios con Vitest
npm run build     # Compila el bundle offline y fuentes KaTeX en ../NppOmniMark/assets/
cd ..
```

### 2. Compilar y probar el Host C# (`MSBuild`)
```powershell
# Restaurar paquetes NuGet (WebView2 SDK, UnmanagedExports)
nuget restore NppOmniMark.sln

# Compilar configuraciones Release para x64 y x86
msbuild NppOmniMark.sln /t:Rebuild /p:Configuration=Release /p:Platform=x64 /v:minimal
msbuild NppOmniMark.sln /t:Rebuild /p:Configuration=Release /p:Platform=x86 /v:minimal

# Ejecutar los tests unitarios automatizados de C#
.\NppOmniMark.Tests\bin\Release-x64\NppOmniMark.Tests.exe
```

### 3. Script Todo-en-Uno de Compilación y Despliegue Local (`deploy-local.ps1`)

Para orquestar todo el pipeline de forma automática (compilar frontend, compilar C#, empaquetar `dist/` e instalar en Notepad++), utiliza [`scripts/deploy-local.ps1`](scripts/deploy-local.ps1):

```powershell
# 🚀 Desarrollo Activo: Compila todo, despliega en caliente y abre Notepad++ (Recomendado)
# 1. Compila el bundle de Vite en NppOmniMark/assets/
# 2. Compila la solución C# con MSBuild (Release-x64 por defecto)
# 3. Empaqueta la distribución limpia en dist/NppOmniMark/
# 4. Cierra Notepad++ si estuviera abierto, copia los archivos a C:\Program Files\Notepad++\plugins\NppOmniMark\
#    (solicitando elevación UAC de administrador si es necesario) y reinicia Notepad++ con el documento de prueba.
.\scripts\deploy-local.ps1

# 📦 Solo Empaquetado: Compila todo y actualiza dist/ SIN tocar ni abrir Notepad++
# Ejecuta los pasos 1 a 3 anteriores y deja el paquete listo para distribuir en dist/NppOmniMark/
.\scripts\deploy-local.ps1 -StageOnly

# 🛠️ Configuración Debug o ruta personalizada de Notepad++
.\scripts\deploy-local.ps1 -Configuration Debug -NotepadPlusPlusDir "C:\Program Files\Notepad++"
```

---

## 🧪 Pruebas Automatizadas e Integración Continua (CI)

La integración continua se valida en cada push y pull request a la rama `main` mediante **GitHub Actions** ([`.github/workflows/ci.yml`](.github/workflows/ci.yml)).

Para ejecutar la suite de pruebas localmente:

```powershell
# 1. Suite de pruebas Frontend (Vitest)
cd frontend
npm test
cd ..

# 2. Pruebas Unitarias Host C# (x64)
.\NppOmniMark.Tests\bin\Release-x64\NppOmniMark.Tests.exe

# 3. Pruebas Unitarias Host C# (x86)
.\NppOmniMark.Tests\bin\Release-x86\NppOmniMark.Tests.exe
```

La suite cubre:
- **`FastJsonSerializerTests`**: Verifica la serialización JSON sin reflexión ni asignaciones de memoria para estado e IPC.
- **`AdaptiveDebouncerTests`**: Comprueba la modulación dinámica de latencia según el volumen de líneas.
- **`PreviewCoordinatorTests`**: Valida la compuerta de 0% CPU en segundo plano, visibilidad y temporizadores de exclusión de scroll.
- **`RgbColorAndThemeTests`**: Comprueba el parseo binario de `COLORREF` Win32 y el cálculo de contrastes de tema.
- **Frontend Vitest Suite**: Evalúa colisiones del hash `cyrb53`, políticas de expulsión de la caché LRU, el pipeline de análisis de `markdown-it` y la preservación de nodos con `morphdom`.

---

## 📦 Instalación y Despliegue

### Opción A — Notepad++ Plugins Admin (Recomendado)
1. En Notepad++, abre **Plugins $\rightarrow$ Plugins Admin...**
2. Busca **NppOmniMark**.
3. Marca la casilla y haz clic en **Install**. Notepad++ se reiniciará con el plugin activado.

### Opción B — Instalación Manual
1. Descarga el archivo `NppOmniMark-vX.Y.Z-x64.zip` (para Notepad++ de 64 bits) o `NppOmniMark-vX.Y.Z-x86.zip` (para 32 bits) desde [**GitHub Releases**](https://github.com/Sacha1083/NppOmniMark/releases).
2. Extrae el contenido en el directorio de plugins de Notepad++ (`%PROGRAMFILES%\Notepad++\plugins\NppOmniMark\`):

```text
<Directorio de Instalación de Notepad++>\
└── plugins\
    └── NppOmniMark\
        ├── NppOmniMark.dll
        ├── Microsoft.Web.WebView2.Core.dll
        ├── Microsoft.Web.WebView2.WinForms.dll
        ├── WebView2Loader.dll
        └── assets\
            ├── index.html
            ├── bundles\
            │   ├── index.js
            │   └── index.css
            └── fonts\
                ├── KaTeX_Main-Regular.woff2
                ├── KaTeX_Math-Italic.woff2
                └── ...
```

---

## 🏆 Desafíos Técnicos y Casos de Estudio de Arquitectura

Durante el desarrollo de **NppOmniMark**, se resolvieron tres desafíos críticos de ingeniería para garantizar 60 FPS nativos y renderizado determinista:

### 1. ⚡ Saturación del Large Object Heap (LOH) y Bloqueos de Interfaz
- **El reto:** Los búferes de Notepad++ pueden contener fácilmente megabytes de texto. Las plantillas estándar de plugins C# invocan `SCI_GETTEXT`, lo que exige asignar un array administrado `byte[]` en cada modificación. Cualquier asignación $\ge 85{,}000$ bytes cae en el **Large Object Heap (LOH)**, disparando recolecciones de basura Gen 2 que congelan el hilo de interfaz de Notepad++ al teclear continuamente.
- **Resolución definitiva:** Se implementó `ScintillaGateway.ReadDocumentText()`, que accede directamente al *gap buffer* interno de Scintilla mediante `SCI_GETCHARACTERPOINTER` (`2520`). Pasando el puntero directamente al constructor `new string((sbyte*)ptr, 0, length, Encoding.UTF8)`, las asignaciones intermedias de arrays quedan completamente suprimidas.

### 2. 🎨 Parpadeo de Diagramas y Saturación del DOM mediante Diffing Incremental
- **El reto:** Renderizar autómatas Mermaid complejos y demostraciones matemáticas KaTeX de múltiples líneas consume varios milisegundos de CPU. Sustituir `element.innerHTML` en cada pulsación produce parpadeos blancos, restablece la posición de scroll y anula la selección de texto activa.
- **Resolución definitiva:** Integración de **`morphdom`** junto a un algoritmo determinista de hash de 53 bits (`cyrb53`). Los bloques se indexan por rango de líneas y se sellan con `data-render-hash`. Al teclear en cualquier otra parte del documento, `morphdom` comprueba la igualdad de hash en $O(1)$ y preserva los nodos SVG existentes intactos, eliminando todo parpadeo.

### 3. 📐 Desfase de Scroll Bidireccional ante Alturas Asimétricas de Contenido
- **El reto:** En documentos Markdown con diagramas extensos o fórmulas matemáticas, la altura visual no guarda relación lineal con el número de líneas de código fuente. El scroll porcentual produce un desfase visual severo y los saltos por cabecera generan movimientos bruscos.
- **Resolución definitiva:** Desarrollo de `ScrollSyncController` asistido por un observador asíncrono `ResizeObserver`. El controlador mapea rangos de líneas a rectángulos de cliente a nivel subpíxel y aplica **interpolación lineal por tramos** dentro del bloque activo. Los bucles de retroalimentación se anulan mediante una guarda antirrebote de 150 ms compartida entre Scintilla y WebView2.

---

## 📄 Licencia

Publicado bajo la **Licencia Apache 2.0** - consulta el archivo [`LICENSE`](./LICENSE) para más detalles.

---

## 👤 Autor

Creado con ❤️ por **Carlos ([@Sacha1083](https://github.com/Sacha1083))** desde Crevillente, Alicante.
