# ⚡ NppOmniMark (`npp-omnimark`)

> **High-performance, 100% offline-first native docking Markdown, LaTeX, and Mermaid preview engine for Notepad++ powered by Microsoft Edge WebView2, zero-LOH buffer streaming, and incremental DOM diffing.**

🌐 **[English](README.md) | [Español](README.es.md)**

[![CI](https://github.com/Sacha1083/NppOmniMark/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Sacha1083/NppOmniMark/actions/workflows/ci.yml)
[![Release Packaging](https://github.com/Sacha1083/NppOmniMark/actions/workflows/release.yml/badge.svg)](https://github.com/Sacha1083/NppOmniMark/actions/workflows/release.yml)
[![Platform](https://img.shields.io/badge/Notepad%2B%2B-x64%20%7C%20x86-007ACC?logo=notepad%2B%2B&logoColor=white)](#-installation--deployment)
[![Runtime](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4?logo=dotnet&logoColor=white)](#-quick-start--local-development)
[![Engine](https://img.shields.io/badge/WebView2-Chromium%20Evergreen-0078D7?logo=microsoftedge&logoColor=white)](#-system-architecture)
[![Frontend](https://img.shields.io/badge/Frontend-TypeScript%20%7C%20Vite-3178C6?logo=typescript&logoColor=white)](#-quick-start--local-development)
[![Performance](https://img.shields.io/badge/Memory-Zero--LOH%20Allocations-success)](#1-zero-loh-scintilla-buffer-streaming-sci_getcharacterpointer)
[![Privacy](https://img.shields.io/badge/Privacy-100%25%20Offline%20%7C%20Zero%20Telemetry-brightgreen)](#4-air-gapped-virtual-host-isolation--csp-security)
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

---

## ✨ Key Technical Capabilities

### ⚡ Zero-LOH Scintilla Buffer Streaming (`SCI_GETCHARACTERPOINTER`)
- **Direct Gap Buffer Access:** Rather than allocating temporary `byte[]` arrays via `SCI_GETTEXT`—which in .NET Framework causes buffers $\ge 85{,}000$ bytes to land on the **Large Object Heap (LOH)** and trigger costly Gen 2 garbage collections—`ScintillaGateway` retrieves a direct pointer via `SCI_GETCHARACTERPOINTER` (`2520`).
- **Zero-Copy UTF-8 Decoding:** Direct pointer decoding into managed `System.String` using `new string((sbyte*)ptr, 0, length, Encoding.UTF8)` eliminates intermediate allocations and eliminates typing latency on files exceeding 100,000 lines.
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
  - `https://npp-workspace.local/`: Dynamically scoped to the directory of the active Markdown file, allowing relative image paths (`![Architecture](./docs/arch.png)`) to resolve securely.
- **External Link Containment:** Intercepts `NavigationStarting` and `NewWindowRequested`, redirecting external links (`http://`, `https://`, `mailto:`) to the default OS browser while enforcing a strict Content Security Policy.

### 🎨 Deep Scintilla & Notepad++ Theme Synchronization
- **Native Color Extraction:** Queries Scintilla and Notepad++ colors dynamically via Win32 `COLORREF` APIs (`NPPM_GETEDITORDEFAULTBACKGROUNDCOLOR`, `NPPM_GETEDITORDEFAULTFOREGROUNDCOLOR`).
- **Automatic Dark/Light Mode:** Automatically applies corresponding dark and light styling palettes (`#1e1e1e` dark theme vs. clean GitHub light theme), adjusting typography, code block syntax highlighting, and SVG stroke colors seamlessly.

### 📊 Diagnostic HUD Bar & Real-Time Performance Telemetry
- **Real-Time Instrumentation:** Collapsible telemetry bar integrated directly above the preview canvas showing:
  - Active document path and total line count.
  - Live caret position (`Line`, `Col`).
  - Total rendering pipeline latency (in milliseconds).
  - KaTeX LRU hit rate (%) and Mermaid LRU hit rate (%).
- **Quick Actions:** Single-click buttons for immediate **PDF** and **HTML** document generation.

### 📄 Vector PDF & Standalone Single-File HTML Export Pipelines
- **Vector PDF Generation:** Leverages Chromium's `CoreWebView2.PrintToPdfAsync` with dedicated `@media print` rules, generating clean page breaks, vector text, and scalable SVG diagrams.
- **Self-Contained HTML Export:** Inlines all necessary CSS styles, SVG diagrams, and KaTeX HTML/MathML into a single standalone `.html` file that can be distributed and viewed offline in any browser without external dependencies.

---

## 🛠️ System Architecture

```
                  +-------------------------------------------------------------+
                  |                 Notepad++ Host Process                      |
                  |                (Win32 / .NET Framework 4.8)                 |
                  +------------------------------+------------------------------+
                                                 |
         +---------------------------------------+---------------------------------------+
         |                                                                               |
         v                                                                               v
+-----------------------------------+                           +-----------------------------------+
|     Scintilla Buffer Interop      |                           |     Preview Docking Window        |
|  (P/Invoke & Unmanaged Pointers)  |                           |     (Native Win32 Docking)        |
+-----------------+-----------------+                           +-----------------+-----------------+
                  |                                                               |
                  | SCI_GETCHARACTERPOINTER (Zero-LOH)                            | PostWebMessageAsJson
                  v                                                               v
+-----------------------------------+                           +-----------------------------------+
|      PreviewCoordinator           |-------------------------->|    Microsoft Edge WebView2        |
|  - Strict 0.0% CPU Inactive Gate  |                           |  - CoreWebView2 Environment       |
|  - 150ms Anti-Rebound Guard       |                           |  - Virtual Host Security Mapping  |
|  - FastJsonSerializer (Zero-Refl) |                           +-----------------+-----------------+
+-----------------+-----------------+                                             |
                  ^                                                               |
                  | SCN_MODIFIED / SCN_UPDATEUI                                   | IPC Message Dispatch
                  |                                                               v
+-----------------+-----------------+                           +-----------------------------------+
|      AdaptiveDebouncer            |                           |    Offline Frontend Engine        |
|  40ms (<1k) | 120ms | 250ms (>5k) |                           |  - markdown-it (GFM + Tasks)      |
+-----------------------------------+                           |  - cyrb53 LRU Cache (Math & SVG)  |
                                                                |  - morphdom DOM Reconciler        |
                                                                |  - ScrollSyncController (Bi-Dir)  |
                                                                +-----------------------------------+
```

---

## 📊 Architectural Benchmark & Comparison

| Capability | Legacy IE11 (`WebBrowser`) Plugins | Naive WebView2 Plugins | **NppOmniMark** |
| :--- | :--- | :--- | :--- |
| **Rendering Engine** | Deprecated Trident (IE11) | Chromium (`innerHTML` replacement) | **Chromium + `morphdom` Incremental Diffing** |
| **Buffer Access** | `SCI_GETTEXT` allocates `byte[]` on LOH | `byte[]` + UTF-8 copy per keystroke | **Zero-LOH `SCI_GETCHARACTERPOINTER` (`2520`)** |
| **Background CPU** | Parses on every notification | Serializes IPC while hidden | **Strict `0.0%` CPU (`IsVisible` short-circuit)** |
| **Diagram & Math Caching** | None / Requires remote CDN | Re-renders all blocks on every edit | **$O(1)$ `cyrb53` LRU Cache (500 Math / 150 SVG)** |
| **Scroll Synchronization** | Percentage-based (drifts on graphs) | Heading jump or simple ratio | **Piecewise Linear Interpolation + 150ms Guard** |
| **Offline Reliability** | Broken without internet | Breaks without `cdn.jsdelivr.net` | **100% Offline Bundle (Local `.woff2` + Assets)** |
| **Document Export** | Browser print dialog only | Raw unstyled HTML snippet | **Vector PDF (`PrintToPdfAsync`) & Standalone HTML** |

---

## 🎮 Menu Commands & Shortcuts

Accessible under **Plugins $\rightarrow$ NppOmniMark** in Notepad++:

| Menu Command | Shortcut | Description |
| :--- | :---: | :--- |
| **Toggle Markdown Preview** | `Ctrl+Alt+M` | Toggles the dockable live preview panel (`DWS_DF_CONT_RIGHT`). |
| **Synchronize Scroll** | — | Enables or disables bidirectional synchronized scrolling between editor and preview. |
| **Auto-Open on Markdown Files** | — | Automatically displays the preview dock when opening a `.md` / `.markdown` buffer. |
| **Export to PDF...** | — | Renders a high-resolution vector PDF using `CoreWebView2.PrintToPdfAsync`. |
| **Export to HTML...** | — | Generates a standalone, self-contained single `.html` document with inlined assets. |
| **Open DevTools** | — | Launches Chromium F12 Developer Tools for performance profiling and DOM inspection. |
| **About NppOmniMark** | — | Displays version, architecture target, runtime telemetry, and licensing info. |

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
  "zoomFactor": 1.0
}
```

---

## 🚀 Quick Start & Local Development

### Prerequisites
- **Windows 10 / 11** with [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/en-us/microsoft-edge/webview2/) (standard on Windows 10/11).
- **Node.js 20+** and `npm`.
- **Visual Studio 2022**, **JetBrains Rider**, or **MSBuild** with **.NET Framework 4.8 / 4.8.1 Developer Pack**.
- **NuGet CLI** (`nuget.exe` in system PATH).

### 1. Build & Test the Frontend Engine (`TypeScript + Vite`)
```powershell
cd frontend
npm ci
npm test          # Runs Vitest unit tests (hashAndCache, markdownPipeline, reconcilerAndScroll)
npm run build     # Compiles offline bundle and assets into ../NppOmniMark/assets/
cd ..
```

### 2. Build & Test the C# Host (`MSBuild`)
```powershell
# Restore NuGet packages (WebView2 SDK, UnmanagedExports)
nuget restore NppOmniMark.sln

# Build Release targets for both x64 and x86
msbuild NppOmniMark.sln /t:Rebuild /p:Configuration=Release /p:Platform=x64 /v:minimal
msbuild NppOmniMark.sln /t:Rebuild /p:Configuration=Release /p:Platform=x86 /v:minimal

# Run the automated host unit tests
.\NppOmniMark.Tests\bin\Release-x64\NppOmniMark.Tests.exe
```

### 3. All-in-One Local Build & Deployment Script (`deploy-local.ps1`)

> [!NOTE]
> Pressing **"Build Solution" in Rider or Visual Studio** only compiles the C# host to `NppOmniMark\bin\<Configuration>-<Platform>\`. It does **not** re-bundle the TypeScript/Vite frontend and does **not** update `dist/` or install into Notepad++.

To automate the complete pipeline (compiling the frontend, building C#, staging the distribution bundle in `dist/`, and optionally deploying to Notepad++), use [`scripts/deploy-local.ps1`](scripts/deploy-local.ps1):

```powershell
# 🚀 Active Dev: Build everything + auto-deploy & test in Notepad++
# 1. Compiles Vite frontend bundle into NppOmniMark/assets/
# 2. Builds C# solution with MSBuild
# 3. Packages clean staging bundle into dist/NppOmniMark/
# 4. Safely closes Notepad++, copies plugin to C:\Program Files\Notepad++\plugins\ (auto-elevates via UAC), and restarts Notepad++
.\scripts\deploy-local.ps1

# 📦 Staging Only: Compile everything & update dist/ without touching Notepad++
# Runs steps 1-3 above, leaving the finished distribution folder in dist/NppOmniMark/
.\scripts\deploy-local.ps1 -StageOnly

# 🛠️ Debug or custom install directory
.\scripts\deploy-local.ps1 -Configuration Debug -NotepadPlusPlusDir "C:\Program Files\Notepad++"
```

---

## 🧪 Automated Testing & Continuous Integration

Continuous integration is enforced via **GitHub Actions** ([`.github/workflows/ci.yml`](.github/workflows/ci.yml)) on every push and pull request targeting `main`.

Run the automated verification suite locally:

```powershell
# 1. Frontend Test Suite (Vitest)
cd frontend
npm test
cd ..

# 2. Host Unit Tests (C# - x64)
.\NppOmniMark.Tests\bin\Release-x64\NppOmniMark.Tests.exe

# 3. Host Unit Tests (C# - x86)
.\NppOmniMark.Tests\bin\Release-x86\NppOmniMark.Tests.exe
```

The test suite covers:
- **`FastJsonSerializerTests`**: Ensures zero-allocation JSON serialization of document state and configuration DTOs.
- **`AdaptiveDebouncerTests`**: Verifies dynamic latency throttling across varying line-count distributions.
- **`PreviewCoordinatorTests`**: Validates the 0% CPU gate, visibility toggles, and scroll exclusion timers.
- **`RgbColorAndThemeTests`**: Tests Win32 `COLORREF` bitwise parsing and theme contrast calculations.
- **Frontend Vitest Suite**: Verifies `cyrb53` hashing collisions, LRU cache eviction policies, `markdown-it` parsing pipeline, and `morphdom` subtree preservation.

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

## 🏆 Technical Challenges & Architecture Case Studies

During the development of **NppOmniMark**, three critical engineering challenges were solved to achieve native 60 FPS typing responsiveness and deterministic rendering:

### 1. ⚡ Large Object Heap (LOH) Exhaustion & UI Thread Freezes
- **The Challenge:** Notepad++ buffers can easily contain megabytes of text. Standard C# plugin templates call `SCI_GETTEXT`, requiring a managed `byte[]` allocation on every document modification event. Any allocation $\ge 85{,}000$ bytes lands on the **Large Object Heap (LOH)**, triggering Gen 2 garbage collections that freeze Notepad++'s main UI thread during continuous typing.
- **Definitive Resolution:** Implemented `ScintillaGateway.ReadDocumentText()`, which directly queries Scintilla's internal gap buffer using `SCI_GETCHARACTERPOINTER` (`2520`). By passing the raw pointer directly to `new string((sbyte*)ptr, 0, length, Encoding.UTF8)`, intermediate array allocations are completely eliminated.

### 2. 🎨 DOM Thrashing & Diagram Flicker via Incremental Diffing
- **The Challenge:** Rendering complex Mermaid state machines and multi-line KaTeX proofs requires several milliseconds of CPU time. Replacing `element.innerHTML` on every keystroke causes visible white flickering, resets user scroll position, and deselects highlighted text.
- **Definitive Resolution:** Integrated **`morphdom`** combined with a custom deterministic 53-bit hashing algorithm (`cyrb53`). Blocks are indexed by source lines and stamped with `data-render-hash`. When a keystroke occurs elsewhere in the document, `morphdom` verifies hash equality in $O(1)$ and preserves existing SVG DOM nodes, eliminating all rendering flicker.

### 3. 📐 Bidirectional Scroll Drift Across Asymmetric Content Heights
- **The Challenge:** In Markdown documents containing large charts or equations, visual height does not correlate linearly with document line count. Standard percentage-based scrolling produces severe visual drift, while naive heading-jumping creates jarring view jumps.
- **Definitive Resolution:** Developed `ScrollSyncController` with an asynchronous `ResizeObserver` cache. The controller maps line ranges to sub-pixel client rects and applies **piecewise linear interpolation** within the active block. Bidirectional feedback loops are prevented by an atomic 150 ms anti-rebound exclusion guard shared between Scintilla and WebView2.

---

## 📄 License

Licensed under the **Apache License 2.0** - see the [`LICENSE`](./LICENSE) file for complete details.

---

## 👤 Author

Created with ❤️ by **Carlos ([@Sacha1083](https://github.com/Sacha1083))** from Crevillente, Alicante.
