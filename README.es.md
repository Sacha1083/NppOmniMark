<div align="center">

<img src="docs/images/npp-omnimark.svg" alt="NppOmniMark logo" width="96" height="96" />

# NppOmniMark

**Plugin nativo acoplable de previsualización en vivo Markdown, LaTeX y Mermaid 100 % offline para Notepad++**

[![Notepad++](https://img.shields.io/badge/Notepad%2B%2B-x64%20%7C%20x86-28A745?logo=notepad%2B%2B&logoColor=white)](https://github.com/Sacha1083/NppOmniMark/releases/latest)
[![Runtime](https://img.shields.io/badge/.NET%204.8-WebView2-0969DA?logo=dotnet&logoColor=white)](#arquitectura)
[![CI](https://github.com/Sacha1083/NppOmniMark/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Sacha1083/NppOmniMark/actions/workflows/ci.yml)
[![Release](https://github.com/Sacha1083/NppOmniMark/actions/workflows/release.yml/badge.svg)](https://github.com/Sacha1083/NppOmniMark/actions/workflows/release.yml)
[![License: Apache 2.0](https://img.shields.io/badge/License-Apache%202.0-3FB950)](LICENSE)

[English](README.md) · Español

</div>

---

## Por qué NppOmniMark

- **Streaming Zero-LOH y `0,0 %` CPU en reposo**: lee el *gap buffer* interno de Scintilla mediante `SCI_GETCHARACTERPOINTER` (límite seguro de `5 MB` en fronteras UTF-8) con debounce adaptativo (`40` / `120` / `250 ms`), y detiene por completo lecturas, temporizadores e IPC cuando el panel está oculto.
- **Renderizado incremental sin parpadeos**: renderiza **GFM**, **LaTeX (`KaTeX`)**, diagramas **Mermaid** con carga diferida y resaltado de sintaxis (`highlight.js`, con copia en un clic), actualizando solo los subárboles modificados del DOM con `morphdom` (hashes `cyrb53`) y una caché LRU de dos niveles (`500` fórmulas / `150` diagramas).
- **Scroll sincronizado subpíxel y temas nativos**: interpolación lineal por tramos (`ResizeObserver`, compatible con ajuste de línea y plegado de código, guarda antirrebote de `150 ms`) y sincronización automática de paleta clara/oscura desde Notepad++ (`COLORREF`).
- **100 % offline y seguridad aislada**: empaqueta todos los scripts, estilos y las `20` fuentes `.woff2` de KaTeX localmente tras hosts virtuales (`npp-markdown.local` y `npp-workspace.local`, sin exponer `file://`), con sanitización XSS mediante **DOMPurify**, CSP estricta y lista blanca de URIs externas (`http`, `https`, `mailto`).
- **Exportación, barra HUD y 12 idiomas**: diálogo de exportación a **PDF** vectorial (tamaño, orientación, márgenes, fondos y vista previa), exportación a **HTML** autónomo en un solo archivo (CSS, fuentes e imágenes incrustadas), HUD plegable de telemetría con accesos rápidos PDF/HTML, diálogos High-DPI y `12` idiomas con autodetección de Windows (`es`, `en`, `va`, `fr`, `de`, `ca`, `it`, `pt`, `zh`, `ru`, `ja`, `ko`).

---

## Instalación rápida

Funciona directamente en **Windows 10 / 11** (`x64` o `x86`, usando el Microsoft Edge WebView2 Runtime incluido en Windows — sin necesidad de Node.js ni herramientas de desarrollo):

- **Plugins Admin de Notepad++ (Recomendada)**: abre **Plugins → Plugins Admin…**, busca **NppOmniMark**, marca la casilla y haz clic en **Install**.
- **Instalación manual**: descarga `NppOmniMark-v<versión>-x64.zip` (o `-x86.zip`) desde [**Releases**](https://github.com/Sacha1083/NppOmniMark/releases/latest) y extrae su contenido en `%PROGRAMFILES%\Notepad++\plugins\NppOmniMark\` (o `%PROGRAMFILES(X86)%\Notepad++\plugins\NppOmniMark\` en Notepad++ de 32 bits).

---

## Comandos y configuración

Accesibles en Notepad++ desde **Plugins → NppOmniMark**:

| Comando | Atajo | Acción |
| :--- | :--- | :--- |
| **Alternar vista previa Markdown** | `Ctrl + Shift + M` | Mostrar u ocultar el panel acoplable de vista previa en vivo |
| **Sincronizar desplazamiento** | — | Activar o desactivar el scroll bidireccional sincronizado |
| **Exportar a PDF…** | — | Abrir configuración de página y generar un PDF vectorial |
| **Exportar a HTML…** | — | Guardar un archivo `.html` autónomo con todos los recursos incrustados |
| **Configuración…** | — | Ajustar idioma, apertura automática en Markdown, sincronización de scroll, HUD, GPU y DevTools |
| **Acerca de…** | — | Mostrar versión, arquitectura (`x64` / `x86`) y enlace al repositorio |

Las preferencias (incluido el zoom `25 %–400 %` y el formato PDF) se guardan automáticamente en `%APPDATA%\Notepad++\plugins\config\NppOmniMark\settings.json`.

---

## Compilación desde el código fuente y pruebas

Requiere **Windows 10 / 11**, **Node.js 22.12+** y **MSBuild** (Visual Studio 2022 o JetBrains Rider, compilando contra `.NET Framework 4.8` mediante paquetes NuGet de ensamblados de referencia). `NppOmniMark/assets/` se genera al compilar el frontend y no está versionado en Git.

```powershell
# 1. Validar, probar y compilar los recursos offline del frontend en NppOmniMark/assets/
cd frontend
npm ci
npm run lint
npm test
npm run build
cd ..

# 2. Restaurar, compilar Release (x64 / x86) y ejecutar tests xUnit del host
msbuild NppOmniMark.sln /t:Restore /v:minimal
msbuild NppOmniMark.sln /t:Rebuild /p:Configuration=Release /p:Platform=x64 /v:minimal
msbuild NppOmniMark.sln /t:Rebuild /p:Configuration=Release /p:Platform=x86 /v:minimal
& "$env:USERPROFILE\.nuget\packages\xunit.runner.console\2.9.2\tools\net472\xunit.console.exe" .\NppOmniMark.Tests\bin\Release-x64\NppOmniMark.Tests.dll -noshadow
& "$env:USERPROFILE\.nuget\packages\xunit.runner.console\2.9.2\tools\net472\xunit.console.x86.exe" .\NppOmniMark.Tests\bin\Release-x86\NppOmniMark.Tests.dll -noshadow

# 3. Script todo en uno: compilar, empaquetar en dist/ y desplegar en Notepad++
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\deploy-local.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\deploy-local.ps1 -StageOnly
```

---

## Arquitectura

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/architecture_dark_es.png">
  <source media="(prefers-color-scheme: light)" srcset="docs/images/architecture_light_es.png">
  <img alt="Arquitectura del Sistema NppOmniMark" src="docs/images/architecture_light_es.png" width="100%">
</picture>

- **`NppOmniMark`** (C# / `.NET 4.8` / Win32): interop Zero-LOH con Scintilla, `PreviewCoordinator`, `AdaptiveDebouncer`, IPC JSON sin reflexión, host acoplable WebView2, diálogos High-DPI y `12` idiomas embebidos.
- **`frontend`** (TypeScript / Vite): pipeline offline `markdown-it` + `KaTeX` + `Mermaid` bajo demanda + `highlight.js`, sanitizador `DOMPurify`, reconciliador incremental `morphdom`, `ScrollSyncController`, HUD de telemetría y exportador HTML autónomo.
- **`NppOmniMark.Tests`** y **CI/CD**: validación automática con ESLint + Vitest + xUnit en `x64`/`x86` ([`ci.yml`](.github/workflows/ci.yml)) y empaquetado de releases ZIP + SHA-256 para Plugins Admin ([`release.yml`](.github/workflows/release.yml)).

---

<div align="center">

Licencia [Apache 2.0](LICENSE) · Creado por [Carlos (@Sacha1083)](https://github.com/Sacha1083)

</div>
