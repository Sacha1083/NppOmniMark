# ⚡ NppOmniMark (`npp-omnimark`)

> **High-performance, 100% offline-first native docking Markdown, LaTeX, and Mermaid preview engine for Notepad++ powered by Microsoft Edge WebView2, zero-LOH buffer streaming, and incremental DOM diffing.**

🌐 **[English](README.md) | [Español](README.es.md)**

[![CI](https://github.com/Sacha1083/NppOmniMark/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Sacha1083/NppOmniMark/actions/workflows/ci.yml)
[![Release Packaging](https://github.com/Sacha1083/NppOmniMark/actions/workflows/release.yml/badge.svg)](https://github.com/Sacha1083/NppOmniMark/actions/workflows/release.yml)
[![Platform](https://img.shields.io/badge/Notepad%2B%2B-x64%20%7C%20x86-007ACC?logo=notepad%2B%2B&logoColor=white)](#-installation--deployment)
[![Runtime](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4?logo=dotnet&logoColor=white)](#-local-development--building-from-source)
[![Engine](https://img.shields.io/badge/WebView2-Chromium%20Evergreen-0078D7?logo=microsoftedge&logoColor=white)](#-system-architecture)
[![Frontend](https://img.shields.io/badge/Frontend-TypeScript%20%7C%20Vite-3178C6?logo=typescript&logoColor=white)](#-local-development--building-from-source)
[![Languages](https://img.shields.io/badge/Languages-12%20Locales%20Supported-orange)](#-multilingual-support--settings)
[![Performance](https://img.shields.io/badge/Memory-Zero--LOH%20Allocations-success)](#-zero-loh-scintilla-buffer-streaming-sci_getcharacterpointer)
[![Privacy](https://img.shields.io/badge/Privacy-100%25%20Offline%20%7C%20Zero%20Telemetry-brightgreen)](#-air-gapped-virtual-host-isolation--csp-security)
[![License: Apache 2.0](https://img.shields.io/badge/License-Apache%202.0-blue.svg)](LICENSE)

---

## 📖 About the Project

**NppOmniMark** is a modern, production-grade native docking plugin for **Notepad++** (x64 and x86) engineered to deliver instant, real-time rendering of **GitHub Flavored Markdown (GFM)**, **complex LaTeX mathematics (KaTeX)**, **interactive Mermaid diagrams**, and **multi-language syntax highlighting (`highlight.js`)**.

For years, Markdown rendering in Notepad++ has relied either on antiquated `System.Windows.Forms.WebBrowser` wrappers bound to Internet Explorer 11 (Trident)—which crash on modern CSS, lack WebAssembly, and fail to render standard MathML/SVG—or on naive Chromium ports that replace `element.innerHTML` on every keystroke, causing severe UI thread micro-stutters, lost scroll positions, and excessive garbage collection pauses.

**NppOmniMark** solves these limitations through an uncompromising systems-programming architecture:
- **Zero-Allocation Buffer Streaming:** Reads Scintilla's internal gap buffer via raw pointer interop without intermediate byte array allocations.
- **Incremental DOM Reconciliation:** Patches only mutated HTML subtrees via `morphdom` while preserving expensive KaTeX equations and Mermaid SVG graphs in an $O(1)$ LRU cache.
- **Strict 0.0% Background CPU:** Completely disables document reading, timers, and IPC when the preview panel is hidden or collapsed.
- **100% Air-Gapped Execution:** Embeds all mathematical fonts, scripts, and stylesheets into local offline assets with zero external CDN dependencies.
- **Native Localization (12 Languages):** Full bilingual & multilingual support with automatic OS language detection across menus, dialogs, and frontend elements.

> [!TIP]
> ### 💻 System Requirements for Users (Zero Extra Setup)
> **Just want to use the plugin in Notepad++?** You do **NOT** need to install Node.js, npm, or any development tools!
> - **Operating System:** Windows 10 or Windows 11 (64-bit or 32-bit).
> - **WebView2 Runtime:** Included and preinstalled by default on Windows 10 and 11.
>
> In short: **As long as you have Windows installed on your PC, NppOmniMark will work out of the box.** Just install it and enjoy! *(Tools like Node.js and MSBuild are only needed if you plan to compile the source code yourself).*

---

## 🛠️ System Architecture

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/architecture_dark_en.png">
  <source media="(prefers-color-scheme: light)" srcset="docs/images/architecture_light_en.png">
  <img alt="NppOmniMark System Architecture" src="docs/images/architecture_light_en.png" width="100%">
</picture>

<details>
  <summary><b>🔍 View textual architecture breakdown and data flow (Accessibility & SEO)</b></summary>

### Architectural Components and Data Flow

1. **Notepad++ Host Process (Win32 / .NET Framework 4.8 / C#):**
   - **Scintilla Buffer Interop (`ScintillaGateway`):** Directly queries Scintilla's internal gap buffer using `SCI_GETCHARACTERPOINTER` (`2520`). Uses direct pointer decoding to avoid allocating arrays on the Large Object Heap (LOH).
   - **Adaptive Debouncer (`AdaptiveDebouncer`):** Dynamically scales latency thresholds according to buffer size (40 ms for $<1\text{k}$ lines, 120 ms for $1\text{k}-5\text{k}$ lines, 250 ms for $>5\text{k}$ lines) to prioritize editor keystroke responsiveness.
   - **Preview Coordinator (`PreviewCoordinator`):** Manages rendering state, enforces the strict 0.0% inactive CPU gate when the docking panel is hidden, and applies a 150 ms anti-rebound exclusion guard to prevent bidirectional scroll feedback loops.
   - **Fast JSON Serialization (`FastJsonSerializer`):** Zero-reflection manual JSON builder and lightweight scanner for high-speed IPC communication.
   - **Docking Form (`PreviewDockingForm`) & Export Service (`DocumentExportService`):** Native Win32 docking panel housing Microsoft Edge WebView2 and a smooth cold-start splash overlay, delegating interactive PDF/HTML save dialogs and file output to `DocumentExportService`.
   - **Modal Dialogs:** Dedicated `SettingsDialog` (language, scroll sync, GPU acceleration, DevTools), `PdfExportOptionsDialog` (page format, margins, background colors), and `AboutDialog` (metadata and repository link).

2. **IPC Communication Channel (Chromium Bridge):**
   - Direct asynchronous JSON messaging over `PostWebMessageAsJson` and `WebMessageReceived` with discrete contracts: Host → WebView2 (`RENDER_MD`, `SYNC_SCROLL`, `APPLY_THEME`, `REQUEST_HTML_EXPORT`, `SET_HUD_VISIBLE`, `SET_LANGUAGE`) and WebView2 → Host (`WEBVIEW_READY`, `PREVIEW_SCROLLED`, `OPEN_EXTERNAL_LINK`, `HTML_EXPORT_READY`, `EXPORT_PDF_REQUESTED`, `EXPORT_HTML_REQUESTED`, `HUD_VISIBILITY_CHANGED`).

3. **Offline Frontend Engine (Chromium WebView2 / TypeScript / Vite):**
   - **Virtual Host Security Mapping:** `https://npp-markdown.local/` serves bundled scripts, styles, and KaTeX fonts. `https://npp-workspace.local/` resolves local relative image links without exposing the `file://` protocol.
   - **Markdown Parser (`markdown-it`):** Full GFM compliance, tables, task lists, and syntax highlighting via `highlight.js`.
   - **Lazy Mermaid & Two-Tier LRU Memoization Cache:** Mermaid is lazy-loaded on demand (`import('mermaid')`), backed by 500 KaTeX math formula slots and 150 Mermaid SVG diagram slots keyed with 53-bit `cyrb53` deterministic hashes.
   - **Incremental DOM Reconciler (`morphdom`):** Evaluates `data-render-hash` attributes to update only modified DOM subtrees in $O(1)$, eliminating layout flicker and retaining active text selections.
   - **Scroll Synchronization Controller (`ScrollSyncController`):** Computes sub-pixel layout anchors via `ResizeObserver` and piecewise linear interpolation to correlate asymmetric rendered heights with editor line positions.

</details>

---

## ✨ Key Technical Capabilities

### ⚡ Zero-LOH Scintilla Buffer Streaming (`SCI_GETCHARACTERPOINTER`)
- **Direct Gap Buffer Access:** Rather than allocating temporary `byte[]` arrays via `SCI_GETTEXT`—which in .NET Framework causes buffers $\ge 85{,}000$ bytes to land on the **Large Object Heap (LOH)** and trigger costly Gen 2 garbage collections—`ScintillaGateway` retrieves a direct pointer via `SCI_GETCHARACTERPOINTER` (`2520`).
- **Zero-Copy UTF-8 Decoding & 5 MB Safety Cap:** Direct pointer decoding via `Encoding.UTF8.GetString(nativeBytes, bytesToDecode)` caps raw buffers at 5 MB on a valid UTF-8 code-point boundary before allocating any managed string, eliminating typing latency on huge files.
- **Adaptive Debounce Controller:** Dispatches document updates with self-tuning thresholds:
  - Small files ($< 1{,}000$ lines): **40 ms** (instant feedback).
  - Medium files ($1{,}000 - 5{,}000$ lines): **120 ms**.
  - Large files ($> 5{,}000$ lines): **250 ms** (prioritizes Scintilla typing responsiveness).

### 🔄 Flicker-Free Incremental DOM Diffing (`morphdom` + `cyrb53` LRU Cache)
- **Deterministic Subtree Hashing:** Every parsed block token is tagged with `data-line-start`, `data-line-end`, and a deterministic 53-bit `cyrb53` hash (`data-render-hash`).
- **O(1) Subtree Skipping:** During DOM patching, `onBeforeElUpdated` performs an instant hash check:
  ```typescript
  if (fromEl.getAttribute('data-render-hash') === toEl.getAttribute('data-render-hash')) {
    return false; // Skip entire subtree reconciliation in O(1)
  }
  ```
- **Flicker Elimination:** Retains already hydrated `<svg>` elements from Mermaid diagrams, pre-rendered KaTeX nodes, and active text selection without layout thrashing.
- **Two-Tier LRU Memoization:**
  - KaTeX equation cache: **500 entries** (instant rendering of recurring mathematical symbols).
  - Mermaid SVG graph cache: **150 entries** (completely bypasses Mermaid parsing on unrelated line edits).

### 📐 Sub-Pixel Mathematical Scroll Synchronization
- **Overcoming Layout Density Mismatch:** Rendered diagrams and display equations have vastly different pixel heights than their raw Markdown source lines, rendering naive percentage-based scrolling completely inaccurate.
- **Piecewise Linear Interpolation:** `ScrollSyncController` tracks layout anchors via a native `ResizeObserver`, performing binary search ($O(\log N)$) followed by piecewise interpolation:
  $$\text{scrollTop} = \text{anchor.offsetTop} + \left( \frac{\text{targetLine} - \text{anchor.lineStart}}{\max(1,\, \text{anchor.lineEnd} - \text{anchor.lineStart})} \right) \times \text{anchor.offsetHeight}$$
- **Word-Wrap & Code-Folding Translation:** Converts logical document lines to visual display lines using Scintilla's `SCI_VISIBLEFROMDOCLINE` (`2220`) prior to invoking `SCI_SETFIRSTVISIBLELINE` (`2613`).
- **150 ms Anti-Rebound Exclusion Guard:** Bi-directional scroll feedback loops between Scintilla and WebView2 are strictly neutralized by an atomic timestamp guard.

### 🔒 Air-Gapped Virtual Host Isolation & CSP Security
- **No `file://` Protocol Exposure:** WebView2 never accesses direct filesystem URIs, preventing local file directory traversal attacks.
- **Dedicated Virtual Host Mapping:**
  - `https://npp-markdown.local/`: Maps to the plugin's local read-only `assets/` directory (bundled scripts, styles, and 20 offline `.woff2` KaTeX fonts).
  - `https://npp-workspace.local/`: Dynamically scoped to the directory of the active Markdown file, allowing relative image paths (`![Architecture](./docs/images/arch.png)`) to resolve securely.
- **XSS Sanitization & Strict CSP:** Raw HTML inside Markdown is sanitized with **DOMPurify** (preserving GFM task checkboxes, KaTeX MathML, and Mermaid SVG labels while stripping `<script>`, `<iframe>`, `<meta>`, and inline `on*` handlers), paired with a strict Content Security Policy without `'unsafe-inline'` scripts.
- **External Link Containment:** Intercepts `NavigationStarting` and `NewWindowRequested`, validating every URI against a strict C# scheme allowlist (`http://`, `https://`, `mailto:`) before launching the default OS browser.

### 🎨 Deep Scintilla & Notepad++ Theme Synchronization
- **Native Color Extraction:** Queries Scintilla and Notepad++ colors dynamically via Win32 `COLORREF` APIs (`NPPM_GETEDITORDEFAULTBACKGROUNDCOLOR`, `NPPM_GETEDITORDEFAULTFOREGROUNDCOLOR`).
- **Automatic Dark/Light Mode:** Automatically applies corresponding dark and light styling palettes (`#1e1e1e` dark theme vs. clean GitHub light theme), adjusting typography, code block syntax highlighting, and SVG stroke colors seamlessly.
- **Smooth Splash Transition:** Seamless loading splash overlay prevents cold-start WebView2 blank flashes while initializing the Chromium environment.

### 📊 Diagnostic HUD Bar & Real-Time Performance Telemetry
- **Real-Time Instrumentation:** Collapsible telemetry bar integrated directly above the preview canvas showing:
  - Active document filename (with full path tooltip) and total logical line count (`Lines`).
  - Live editor caret line (`Ln`).
  - Total rendering pipeline latency (`Render`, in milliseconds).
  - Live **KaTeX** and **Mermaid** LRU cache hit rates and entry counts.
  - Current UI theme polarity (`Dark`/`Light`).
- **Quick Actions:** Single-click buttons for immediate **PDF** and **HTML** document generation, plus a **Hide/Show** toggle.

### 📄 Advanced Vector PDF & Standalone Single-File HTML Export
- **Custom Page Setup & Margins:** Dedicated `PdfExportOptionsDialog` allows customizing paper sizes (A4, Letter, Legal, A3, A5), orientation (Portrait, Landscape), and margin presets (Standard 10 mm, Narrow 5 mm, Wide 20 mm, None 0 mm, or Custom mm).
- **Print Backgrounds & Preview:** Options to print background colors (code blocks, quotes, tables), include headers/footers, or open the Chromium Browser Print Preview before saving.
- **Self-Contained HTML Export:** Inlines all necessary CSS styles, local `.woff2` KaTeX fonts, SVG diagrams, KaTeX HTML/MathML, and relative workspace images (`https://npp-workspace.local/...` embedded as `data:` URLs up to 5 MB) into a single standalone `.html` file viewable offline in any modern browser without external dependencies.

---

## 🌐 Multilingual Support & Settings

NppOmniMark features zero-dependency native localization across both the C# WinForms host (menus, dialogs, splash overlay) and the TypeScript WebView2 frontend (HUD, copy code buttons, size limit warnings).

| Language | Code | Native Name |
| :--- | :---: | :--- |
| **Automatic** | `auto` | Auto-detected from Windows OS UI Culture |
| **English** | `en` | English |
| **Spanish** | `es` | Español |
| **Valencian** | `va` | Valencià |
| **French** | `fr` | Français |
| **German** | `de` | Deutsch |
| **Catalan** | `ca` | Català |
| **Italian** | `it` | Italiano |
| **Portuguese** | `pt` | Português |
| **Simplified Chinese** | `zh` | 简体中文 |
| **Russian** | `ru` | Русский |
| **Japanese** | `ja` | 日本語 |
| **Korean** | `ko` | 한국어 |

---

## 📊 Architectural Benchmark & Comparison

| Capability | Legacy IE11 (`WebBrowser`) Plugins | Naive WebView2 Plugins | **NppOmniMark** |
| :--- | :--- | :--- | :--- |
| **Rendering Engine** | Deprecated Trident (IE11) | Chromium (`innerHTML` replacement) | **Chromium + `morphdom` Incremental Diffing** |
| **Buffer Access** | `SCI_GETTEXT` allocates `byte[]` on LOH | `byte[]` + UTF-8 copy per keystroke | **Zero-LOH `SCI_GETCHARACTERPOINTER` (`2520`)** |
| **Background CPU** | Parses on every notification | Serializes IPC while hidden | **Strict `0.0%` CPU (`IsVisible` short-circuit)** |
| **Diagram & Math Caching** | None / Requires remote CDN | Re-renders all blocks on every edit | **$O(1)$ `cyrb53` LRU Cache (500 Math / 150 SVG)** |
| **Scroll Synchronization** | Percentage-based (drifts on graphs) | Heading jump or simple ratio | **Piecewise Linear Interpolation + 150ms Guard** |
| **GPU Acceleration Control** | Fixed to Trident software renderer | No toggle available | **Configurable WebView2 Hardware Acceleration** |
| **Offline Reliability** | Broken without internet | Breaks without `cdn.jsdelivr.net` | **100% Offline Bundle (Local `.woff2` + Assets)** |
| **Document Export** | Browser print dialog only | Raw unstyled HTML snippet | **Custom Vector PDF Dialog & Standalone HTML** |
| **Localization** | Hardcoded English | Monolingual | **12 Languages + OS Auto-Detection** |

---

## 🎮 Menu Commands & Shortcuts

Accessible under **Plugins $\rightarrow$ NppOmniMark** in Notepad++ (with native menu separators and real-time Win32 dynamic translation):

```text
Toggle Markdown Live Preview     [Ctrl+Shift+M]
Synchronize Scroll
───────────────────────────────────────────────
Export to PDF...
Export to HTML...
───────────────────────────────────────────────
Settings...
About...
```

| Menu Command | Shortcut | Description |
| :--- | :---: | :--- |
| **Toggle Markdown Live Preview** | `Ctrl+Shift+M` | Toggles the dockable live preview panel (`DWS_DF_CONT_RIGHT`). |
| **Synchronize Scroll** | — | Toggles bidirectional synchronized scrolling between editor and preview. |
| **Export to PDF...** | — | Opens the Page Setup dialog to configure paper size, margins, and render vector PDF. |
| **Export to HTML...** | — | Generates a standalone, self-contained single `.html` document with inlined assets. |
| **Settings...** | — | Opens modal dialog to configure language, auto-open, GPU acceleration, and DevTools. |
| **About...** | — | Displays version, architecture target (`x64`/`x86`), feature summary, and GitHub link. |

### Configuration Persistence (`settings.json`)

User preferences are persisted automatically across sessions in:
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

## 🚀 Local Development & Building from Source

> [!NOTE]
> **Notice for regular users:** This section is **only** for developers who want to modify the source code and compile the plugin themselves. Regular users do **not** need Node.js, npm, or Visual Studio to use the plugin.

### Developer Prerequisites (Only for compiling from source)
- **Windows 10 / 11** with [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/en-us/microsoft-edge/webview2/).
- **Node.js 20+** and `npm` *(only required to build the offline frontend assets)*.
- **JetBrains Rider**, **Visual Studio 2022**, or **MSBuild** *(targets `.NET Framework 4.8` using NuGet reference assemblies—no global `nuget.exe` required)*.

### 1. Lint, Test & Build the Frontend Engine (`TypeScript + Vite`)

> [!IMPORTANT]
> `NppOmniMark/assets/` is a generated build output and is not tracked in Git. Always run `npm run build` inside `frontend/` on a fresh clone before compiling the C# solution.

```powershell
cd frontend
npm ci
npm run lint      # Runs ESLint across src/ and tests/
npm test          # Runs Vitest unit tests (security, export, mermaid, pipeline, scroll)
npm run build     # Compiles offline bundle and assets into ../NppOmniMark/assets/
cd ..
```

### 2. Build & Test the C# Host (`MSBuild + xUnit`)
```powershell
# Restore NuGet packages (WebView2 SDK, UnmanagedExports, xUnit, .NET 4.8 ref assemblies)
msbuild NppOmniMark.sln /t:Restore /v:minimal

# Build Release targets for both x64 and x86
msbuild NppOmniMark.sln /t:Rebuild /p:Configuration=Release /p:Platform=x64 /v:minimal
msbuild NppOmniMark.sln /t:Rebuild /p:Configuration=Release /p:Platform=x86 /v:minimal

# Run the xUnit host test suite (x64)
& "$env:USERPROFILE\.nuget\packages\xunit.runner.console\2.9.2\tools\net472\xunit.console.exe" .\NppOmniMark.Tests\bin\Release-x64\NppOmniMark.Tests.dll -noshadow
```

### 3. All-in-One Local Build & Deployment Script (`deploy-local.ps1`)

> [!NOTE]
> Compiling the C# host in Rider or Visual Studio only outputs to `NppOmniMark\bin\<Configuration>-<Platform>\`. It does **not** re-bundle the TypeScript/Vite frontend or stage the finished plugin directory.

Use [`scripts/deploy-local.ps1`](scripts/deploy-local.ps1) to automate the entire lifecycle:

```powershell
# 🚀 Active Dev: Build frontend + build C# + stage + auto-install & launch Notepad++
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\deploy-local.ps1

# 📦 Staging Only: Compile everything & update dist/ without restarting Notepad++
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\deploy-local.ps1 -StageOnly
```

---

## 🧪 Automated Testing & Continuous Integration

Continuous integration is enforced via **GitHub Actions** ([`.github/workflows/ci.yml`](.github/workflows/ci.yml)) on every push and pull request targeting `main`.

Run the automated verification suite locally:

```powershell
# 1. Frontend Lint & Test Suite (ESLint + Vitest)
npm.cmd run lint --prefix frontend
npm.cmd test --prefix frontend

# 2. Host Unit Tests (C# xUnit - x64)
& "$env:USERPROFILE\.nuget\packages\xunit.runner.console\2.9.2\tools\net472\xunit.console.exe" .\NppOmniMark.Tests\bin\Release-x64\NppOmniMark.Tests.dll -noshadow
```

The test suite covers:
- **`ExternalLinkValidatorTests` & `Utf8TruncationTests`**: Verifies strict URI scheme allowlisting (`http`/`https`/`mailto`) and multi-byte safe UTF-8 truncation.
- **`FastJsonSerializerTests`**: Ensures reflection-free JSON serialization/parsing of IPC messages, settings, and embedded locale dictionaries.
- **`AdaptiveDebouncerTests`**: Verifies dynamic latency throttling across varying line-count distributions.
- **`PreviewCoordinatorTests`**: Validates the 0.0% CPU gate, bidirectional scroll sync toggle, buffer activation, truncation propagation, and scroll exclusion timers.
- **`PluginSettingsTests`, `LocalizationTests` & `RgbColorAndThemeTests`**: Tests Win32 `COLORREF` parsing, atomic settings persistence, invalid enum rejection, and completeness across all 12 embedded locales.
- **Frontend Vitest Suite**: Verifies DOMPurify XSS sanitization, lazy-loaded Mermaid rendering, standalone HTML export, `ThemeManager`, `cyrb53` hashing, LRU cache eviction, `markdown-it` pipeline, and `morphdom` reconciliation.

---

## 📦 Installation & Deployment

### Option A — Notepad++ Plugins Admin (Recommended)
1. In Notepad++, open **Plugins $\rightarrow$ Plugins Admin...**
2. Search for **NppOmniMark**.
3. Check the box and click **Install**. Notepad++ will restart automatically with the plugin active.

### Option B — Manual Installation
1. Download the latest `NppOmniMark-vX.Y.Z-x64.zip` (for 64-bit Notepad++) or `NppOmniMark-vX.Y.Z-x86.zip` (for 32-bit Notepad++) from [**GitHub Releases**](https://github.com/Sacha1083/NppOmniMark/releases).
2. Extract the archive into your Notepad++ plugin directory (`%PROGRAMFILES%\Notepad++\plugins\NppOmniMark\`):

```text
<Notepad++ Installation Directory>\
└── plugins\
    └── NppOmniMark\
        ├── NppOmniMark.dll
        ├── Microsoft.Web.WebView2.Core.dll
        ├── Microsoft.Web.WebView2.WinForms.dll
        ├── WebView2Loader.dll
        ├── runtimes\
        │   └── win-x64\native\WebView2Loader.dll   (or win-x86)
        └── assets\
            ├── index.html
            ├── bundles\
            │   ├── index.js
            │   ├── index.css
            │   └── *.js                            (lazy-loaded Mermaid chunks)
            └── fonts\
                ├── KaTeX_Main-Regular.woff2
                ├── KaTeX_Math-Italic.woff2
                └── ...
```

---

## 📄 License

Licensed under the **Apache License 2.0** - see the [`LICENSE`](./LICENSE) file for complete details.

---

## 👤 Author

Created with ❤️ by **Carlos ([@Sacha1083](https://github.com/Sacha1083))** from Crevillente, Alicante.
Repository: [https://github.com/Sacha1083/NppOmniMark](https://github.com/Sacha1083/NppOmniMark)
