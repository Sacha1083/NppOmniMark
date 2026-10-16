# NppOmniMark

[![CI Build & Tests](https://img.shields.io/github/actions/workflow/status/carlos/NppOmniMark/ci.yml?branch=main&label=CI%20%28x64%20%7C%20x86%29)](.github/workflows/ci.yml)
[![Release Packaging](https://img.shields.io/github/actions/workflow/status/carlos/NppOmniMark/release.yml?label=Plugins%20Admin%20Package)](.github/workflows/release.yml)
[![Platform](https://img.shields.io/badge/Notepad%2B%2B-x64%20%7C%20x86-blue)](#installation)
[![Runtime](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4)](#build--automated-verification)
[![Engine](https://img.shields.io/badge/WebView2-Chromium%20Offline--First-0078D7)](#system-architecture)
[![License: MIT](https://img.shields.io/badge/License-MIT-success.svg)](#license)

**NppOmniMark** is a high-performance, 100% offline-first native docking plugin for **Notepad++** that delivers real-time **GitHub Flavored Markdown (GFM)**, **LaTeX mathematics (KaTeX)**, **Mermaid diagrams**, and **multi-language syntax highlighting (`highlight.js`)** powered by Microsoft Edge **WebView2**.

Engineered from the ground up with Clean Architecture, unsafe Win32/Scintilla pointer interop, and incremental DOM reconciliation, **NppOmniMark** eliminates the memory churn, UI thread freezes, and scroll drift that plague legacy `System.Windows.Forms.WebBrowser` (IE11/Trident) and naive full-reload Markdown plugins.

---

## Why NppOmniMark?

| Capability | Legacy IE11 (`WebBrowser`) Plugins | Naive WebView2 Plugins | **NppOmniMark** |
| :--- | :--- | :--- | :--- |
| **Rendering Engine** | Deprecated Trident (IE11) | Chromium (full `innerHTML` replacement) | **Chromium + `morphdom` Incremental Diffing** |
| **Scintilla Text Extraction** | `SCI_GETTEXT` allocates `byte[]` on LOH | `byte[]` + UTF-8 copy per keystroke | **Zero-LOH `SCI_GETCHARACTERPOINTER` (`2520`)** |
| **Background CPU (Panel Closed)** | Parses on every `SCN_MODIFIED` | Serializes IPC while hidden | **Strict `0.0%` CPU (`IsVisible` gate)** |
| **LaTeX & Mermaid Caching** | None or requires internet CDN | Re-renders all blocks on every edit | **`O(1)` `cyrb53` LRU Cache (`500` KaTeX / `150` Mermaid)** |
| **Scroll Synchronization** | Naive percentage ratio (drifts on diagrams) | Jumps to top of nearest heading | **Piecewise Linear Interpolation + `150ms` Guard** |
| **Offline & Air-Gapped Ready** | Broken without internet for math/diagrams | Depends on `cdn.jsdelivr.net` | **100% Offline Bundle (Local `.woff2` Fonts + JS/CSS)** |
| **Document Export** | Browser print dialog only | Raw unstyled HTML snippet | **Vector PDF (`PrintToPdfAsync`) & Standalone Single-File HTML** |

---

## System Architecture

```mermaid
flowchart LR
    subgraph NPP["Notepad++ Process (Win32 + .NET Framework 4.8)"]
        direction TB
        SCI["Scintilla Editor Buffer<br/>SCI_GETCHARACTERPOINTER (Zero-LOH)"]
        GW["ScintillaGateway<br/>Win32 P/Invoke & COLORREF Theme"]
        DEB["AdaptiveDebouncer<br/>40ms (<1k) | 120ms (<=5k) | 250ms (>5k)"]
        COORD["PreviewCoordinator<br/>0% CPU Gate & 150ms Scroll Guard"]
        SER["FastJsonSerializer<br/>Zero-Reflection ThreadStatic Builder"]
        DOCK["PreviewDockingForm<br/>Win32 Docking Window & SaveFileDialog"]
    end

    subgraph WV2["WebView2 Isolated Virtual Origins"]
        direction TB
        VHOST["https://npp-markdown.local<br/>https://npp-workspace.local"]
        MD["MarkdownEngine (markdown-it)<br/>GFM + Task Lists + Line Mapping"]
        CACHE["cyrb53 LRU Memoization<br/>KaTeX (500) & Mermaid SVG (150)"]
        RECON["morphdom Reconciler<br/>Preserves Hashed DOM Subtrees"]
        SCROLL["ScrollSyncController<br/>Binary Search + Piecewise Interpolation"]
    end

    SCI -->|"Unsafe UTF-8 Ptr"| GW
    GW --> COORD
    DEB -->|"STA Thread Dispatch"| COORD
    COORD --> SER
    SER -->|"PostWebMessageAsJson"| DOCK
    DOCK --> VHOST
    VHOST --> MD
    MD --> CACHE
    CACHE --> RECON
    RECON --> SCROLL
    SCROLL -->|"PREVIEW_SCROLLED"| DOCK
    DOCK --> COORD
    COORD -->|"SCI_SETFIRSTVISIBLELINE"| GW
```

---

## Key Engineering Highlights

### 1. Zero-LOH Scintilla Buffer Streaming (`SCI_GETCHARACTERPOINTER`)
In .NET Framework, allocating a temporary `byte[]` buffer for any document larger than `85,000` bytes places the array directly on the **Large Object Heap (LOH)**, causing severe Generation 2 garbage collection pauses during continuous typing.
`ScintillaGateway.ReadDocumentText()` queries `SCI_GETLENGTH` (`2006`) and `SCI_GETCHARACTERPOINTER` (`2520`) to obtain a direct read-only pointer to Scintilla's internal gap buffer, decoding UTF-8 bytes directly into a managed `System.String` via `new string((sbyte*)ptr, 0, length, Encoding.UTF8)` with **zero intermediate `byte[]` allocations**.

### 2. Strict `0% CPU` Background Guarantee
Developers use Notepad++ for log files, C++, JSON, and SQL just as often as Markdown. `PreviewCoordinator` enforces an immediate short-circuit gate (`if (!_previewRenderer.IsVisible || !_previewRenderer.IsReady) return;`) at the entry point of `HandleDocumentModified()`, `HandleViewportUpdated()`, and `HandleBufferActivated()`. When the docking panel is closed or collapsed, **zero Scintilla reads, zero timers, and zero JSON serializations occur**.

### 3. Flicker-Free Incremental DOM Reconciliation (`morphdom` + `cyrb53` LRU Cache)
Re-assigning `element.innerHTML` on every keystroke destroys scroll momentum, resets text selections, and forces expensive layout recalculations.
- **Source-Line & Content Hashing:** Every block-level token receives `data-line-start` and `data-line-end` attributes, while expensive blocks (highlighted code, KaTeX equations, and Mermaid diagrams) are stamped with a deterministic 53-bit `cyrb53` hash (`data-render-hash`).
- **O(1) Subtree Preservation:** During `morphdom` patching, `onBeforeElUpdated` compares `fromEl.getAttribute('data-render-hash') === toEl.getAttribute('data-render-hash')`. When the hashes match, `morphdom` skips the entire subtree in $O(1)$ time—preserving already hydrated `<svg>` diagrams, KaTeX DOM nodes, and `"Copied!"` button states without a single frame of flicker.

### 4. Mathematical Scroll Synchronization & Anti-Rebound Guard
Because rendered diagrams, tables, and display equations have vastly different pixel heights than their raw Markdown source lines, simple percentage-based scrolling quickly loses alignment.
- **`ScrollSyncController`** builds a sorted array of `[lineStart, lineEnd, offsetTop, offsetHeight]` anchors (`ResizeObserver`-aware) and performs an $O(\log N)$ binary search followed by **piecewise linear interpolation** within the active block:
  $$\text{scrollTop} = \text{anchor.offsetTop} + \frac{\text{targetLine} - \text{anchor.lineStart}}{\max(1,\, \text{anchor.lineEnd} - \text{anchor.lineStart})} \times \text{anchor.offsetHeight}$$
- **Word-Wrap & Code-Folding Aware:** On the C# host side, `ScintillaGateway.ScrollToDocumentLine` translates logical document lines into visual display lines via `SCI_VISIBLEFROMDOCLINE` (`2220`) before calling `SCI_SETFIRSTVISIBLELINE` (`2613`).
- **150 ms Exclusion Window:** Both `PreviewCoordinator` and `ScrollSyncController` enforce a `150 ms` anti-rebound window to prevent infinite `SCN_UPDATEUI` $\leftrightarrow$ `PREVIEW_SCROLLED` feedback loops.

### 5. 100% Offline-First Security & Virtual Host Isolation
`PreviewDockingForm` never navigates to `file://` URLs and makes zero external CDN calls:
- Maps `https://npp-markdown.local/` to the read-only plugin `assets/` folder containing the Vite production bundle and all 20 `.woff2` KaTeX mathematical fonts.
- Dynamically maps `https://npp-workspace.local/` to the directory of the active Markdown file so relative images (`![Architecture](./docs/diagram.png)`) resolve natively.
- Intercepts external navigation (`http://`, `https://`, `mailto:`) via `CoreWebView2.NavigationStarting` and `NewWindowRequested`, opening external links safely in the user's default OS browser while blocking arbitrary script execution via a strict Content Security Policy (CSP).

---

## Features & Menu Commands

Accessible under **Plugins $\rightarrow$ NppOmniMark** in Notepad++:

| Menu Command | Default Shortcut | Description |
| :--- | :---: | :--- |
| **Toggle Markdown Preview** | `Ctrl+Alt+M` | Opens or hides the dockable live preview panel (`DWS_DF_CONT_RIGHT`). |
| **Synchronize Scroll** | — | Toggles bidirectional scroll sync between Scintilla and the preview (persisted). |
| **Auto-Open on Markdown Files** | — | Automatically opens the preview panel when switching to a `.md` / `.markdown` buffer. |
| **Export to PDF...** | — | Exports the rendered document to a vector PDF via `CoreWebView2.PrintToPdfAsync` with `@media print` page-break rules. |
| **Export to HTML...** | — | Exports a single, self-contained `.html` file with embedded CSS, KaTeX HTML/MathML, and inline Mermaid `<svg>` diagrams. |
| **Open DevTools** | — | Opens the Chromium Developer Tools inspector for diagnostic inspection. |
| **About NppOmniMark** | — | Displays version, architecture, and runtime telemetry information. |

> **Diagnostic HUD Bar:** The collapsible top bar inside the preview panel displays real-time telemetry (`File`, `Lines`, `Caret`, `Render ms`, `KaTeX LRU hit rate`, `Mermaid LRU hit rate`) alongside quick-action **`PDF`** and **`HTML`** export buttons.

### User Configuration Persistence (`settings.json`)
User preferences are automatically persisted across Notepad++ sessions in:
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

## Build & Automated Verification

### Prerequisites
- **Windows 10 / 11** with [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/en-us/microsoft-edge/webview2/) (pre-installed on Windows 10/11).
- **Node.js 20+** and `npm`.
- **Visual Studio 2022 / JetBrains Rider** or **MSBuild** with **.NET Framework 4.8 / 4.8.1 Developer Pack**.

### 1. Build & Test the Frontend Engine (`TypeScript + Vite + Vitest`)
```powershell
cd frontend
npm ci
npm test          # Executes the Vitest unit test suite (hashAndCache, markdownPipeline, reconcilerAndScroll)
npm run build     # Type-checks and emits the offline bundle + .woff2 fonts into ../NppOmniMark/assets/
```

### 2. Build & Test the C# Host Layer (`MSBuild + NppOmniMark.Tests`)
```powershell
# Restore NuGet packages (Microsoft.Web.WebView2, UnmanagedExports.Repack.Upgrade)
nuget restore NppOmniMark.sln

# Build Release x64 and x86 targets
msbuild NppOmniMark.sln /t:Rebuild /p:Configuration=Release /p:Platform=x64 /v:minimal
msbuild NppOmniMark.sln /t:Rebuild /p:Configuration=Release /p:Platform=x86 /v:minimal

# Run the self-contained C# Host Unit Test Suite
.\NppOmniMark.Tests\bin\Release-x64\NppOmniMark.Tests.exe
```

---

## Installation

### Option A — Notepad++ Plugins Admin (Recommended)
1. Open Notepad++ and navigate to **Plugins $\rightarrow$ Plugins Admin...**
2. Search for **NppOmniMark**, check the box, and click **Install**.

### Option B — Manual Deployment
Download the latest `NppOmniMark-vX.Y.Z-x64.zip` (for 64-bit Notepad++) or `NppOmniMark-vX.Y.Z-x86.zip` (for 32-bit Notepad++) from **GitHub Releases** and extract it into `%PROGRAMFILES%\Notepad++\plugins\NppOmniMark\` so the folder structure matches:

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
            │   ├── index.css
            │   └── ...
            └── fonts\
                ├── KaTeX_Main-Regular.woff2
                └── ...
```

---

## Showcase Document

Open [`samples/omnibenchmark-showcase.md`](samples/omnibenchmark-showcase.md) in Notepad++ and press **`Ctrl+Alt+M`** to test GFM task lists, currency vs. LaTeX disambiguation, Navier–Stokes and Fourier equations, syntax-highlighted code blocks, and live Mermaid architecture diagrams.

---

## License

Released under the **MIT License**.
