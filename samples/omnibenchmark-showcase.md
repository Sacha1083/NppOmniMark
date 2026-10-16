# NppOmniMark — Technical Showcase & Rendering Torture Test

> **Executive Summary:** This document exercises every subsystem of the **NppOmniMark** rendering pipeline in real time: GitHub Flavored Markdown (GFM), zero-LOH UTF-8 buffer streaming, Pandoc-compliant currency vs. LaTeX disambiguation, `cyrb53` LRU-memoized **KaTeX** equations, asynchronous **Mermaid** SVG diagrams, **Highlight.js** syntax highlighting, **morphdom** incremental DOM reconciliation, and piecewise linear scroll synchronization.

---

## 1. GFM Typography, Task Lists & Nested Blockquotes

### 1.1 Interactive Engineering Checklist

- [x] **Phase 1 — Native Win32 & Scintilla Host (`C# / .NET Framework 4.8`)**
  - [x] Zero-LOH UTF-8 buffer reading via `SCI_GETCHARACTERPOINTER` (`2520`) and unsafe pointer decoding
  - [x] Adaptive keystroke debouncing (`40 ms` / `120 ms` / `250 ms`) marshaled onto the main STA thread
  - [x] Reflection-free `FastJsonSerializer` with `ThreadStatic` pooled `StringBuilder`
- [x] **Phase 2 — Offline-First Frontend Engine (`TypeScript + Vite`)**
  - [x] Source-line injection (`data-line-start` / `data-line-end`) across all block-level tokens
  - [x] `LruCache<K, V>` memoization keyed by 53-bit `cyrb53` hashes for KaTeX and Mermaid
  - [x] Flicker-free DOM patching via `morphdom` with `data-render-hash` subtree preservation
- [x] **Phase 3 — Production Capabilities & Verification**
  - [x] Native vector PDF export (`CoreWebView2.PrintToPdfAsync`) with `@media print` page-break rules
  - [x] Self-contained single-file HTML export with embedded CSS, MathML/HTML equations, and inline SVGs
  - [ ] Optional custom user stylesheet injection (planned for `v1.1.0`)

### 1.2 Nested Technical Advisories

> **Architecture Note — Why Virtual Hosts Instead of `file://`?**
> Navigating a `WebView2` control directly to `file://` origins triggers strict Chromium local-file CORS restrictions, breaking ES module imports and `.woff2` font loading.
>
> > **Security Guarantee:** `NppOmniMark` maps two isolated virtual HTTPS origins via `SetVirtualHostNameToFolderMapping`:
> > 1. `https://npp-markdown.local/` $\rightarrow$ Read-only plugin `assets/` bundle (`index.html`, JS chunks, `.woff2` fonts).
> > 2. `https://npp-workspace.local/` $\rightarrow$ Active document directory for seamless relative image rendering (`./diagrams/arch.png`).

---

## 2. Performance Telemetry & Comparison Matrix

| Subsystem Metric | Legacy IE11 / `WebBrowser` Plugins | Naive Full-InnerHTML WebView2 | **NppOmniMark (`v1.0.0`)** |
| :--- | :---: | :---: | :--- |
| **Scintilla Buffer Read (5 MB)** | `byte[]` on LOH (~15 MB GC churn) | `byte[]` on LOH (~10 MB GC churn) | **Zero-LOH `SCI_GETCHARACTERPOINTER`** |
| **Background CPU (Panel Hidden)** | Continuous parsing on `SCN_MODIFIED` | Unthrottled IPC serialization | **Strict `0.0%` CPU (`IsVisible` gate)** |
| **DOM Update Strategy** | Full document reload (flicker) | `element.innerHTML = html` | **`morphdom` Incremental Tree Diffing** |
| **KaTeX / Mermaid Re-render** | Unsupported or external CDN | Re-parsed on every keystroke | **`O(1)` `cyrb53` LRU Cache Lookup** |
| **Scroll Synchronization** | Proportional `%` (drifts on images) | Top-element snapping | **Piecewise Linear Interpolation** |
| **Network Dependency** | External CDN scripts required | Mixed CDN / local | **100% Offline-First (`0` external requests)** |

---

## 3. Currency vs. Inline LaTeX Disambiguation Torture Test

A classic failure mode in Markdown math parsers is misinterpreting currency amounts as inline LaTeX spans. Consider the following paragraph where financial figures and inline mathematical expressions coexist on the exact same line:

The enterprise site license costs **$100** for a starter team and **$250** per additional seat (or **$1,500** for an unlimited division tier), whereas the amortized per-request latency satisfies $\mathcal{L}(n) = \mathcal{O}(\log n) + \epsilon$ with $\epsilon \le 0.05\text{ ms}$ and throughput scaling as $\Theta(N \cdot \mu)$ across $N = 64$ worker threads. Even edge cases like `5$10` or trailing `$` symbols remain untouched literal text while adjacent inline math like $e^{i\pi} + 1 = 0$ and $\nabla \times \mathbf{E} = -\frac{\partial \mathbf{B}}{\partial t}$ renders with full typographical precision.

---

## 4. Advanced Mathematical Typesetting (KaTeX)

### 4.1 Continuous Fourier Transform & Parseval's Theorem

For any square-integrable function $f \in L^2(\mathbb{R})$, the continuous Fourier transform $\hat{f}(\xi)$ and its inverse are defined by:

$$
\hat{f}(\xi) = \int_{-\infty}^{\infty} f(x)\, e^{-2\pi i x \xi}\, dx, \qquad f(x) = \int_{-\infty}^{\infty} \hat{f}(\xi)\, e^{2\pi i x \xi}\, d\xi
$$

By Plancherel's theorem, the inner product and energy norm are preserved across spatial and frequency domains:

$$
\int_{-\infty}^{\infty} |f(x)|^2\, dx = \int_{-\infty}^{\infty} |\hat{f}(\xi)|^2\, d\xi
$$

### 4.2 Incompressible Navier–Stokes Equations

The conservation of momentum and mass for an incompressible Newtonian fluid with velocity field $\mathbf{u}(\mathbf{x}, t)$, pressure $p$, kinematic viscosity $\nu$, and external body force $\mathbf{f}$ is governed by:

$$
\begin{aligned}
\frac{\partial \mathbf{u}}{\partial t} + (\mathbf{u} \cdot \nabla)\mathbf{u} &= -\frac{1}{\rho}\nabla p + \nu \nabla^2 \mathbf{u} + \mathbf{f} \\
\nabla \cdot \mathbf{u} &= 0
\end{aligned}
$$

### 4.3 Jacobian Matrix & Multivariate Gaussian Density

Given a differentiable mapping $\mathbf{F} : \mathbb{R}^n \to \mathbb{R}^m$ and a $d$-dimensional random vector $\mathbf{x} \sim \mathcal{N}(\boldsymbol{\mu}, \boldsymbol{\Sigma})$ with positive-definite covariance matrix $\boldsymbol{\Sigma} \in \mathbb{R}^{d \times d}$:

$$
\mathbf{J}_{\mathbf{F}}(\mathbf{x}) = \begin{bmatrix}
\dfrac{\partial F_1}{\partial x_1} & \dfrac{\partial F_1}{\partial x_2} & \cdots & \dfrac{\partial F_1}{\partial x_n} \\[1.2ex]
\dfrac{\partial F_2}{\partial x_1} & \dfrac{\partial F_2}{\partial x_2} & \cdots & \dfrac{\partial F_2}{\partial x_n} \\[0.8ex]
\vdots & \vdots & \ddots & \vdots \\[0.8ex]
\dfrac{\partial F_m}{\partial x_1} & \dfrac{\partial F_m}{\partial x_2} & \cdots & \dfrac{\partial F_m}{\partial x_n}
\end{bmatrix}, \qquad
p(\mathbf{x} \mid \boldsymbol{\mu}, \boldsymbol{\Sigma}) = \frac{1}{(2\pi)^{d/2} |\boldsymbol{\Sigma}|^{1/2}} \exp\!\left( -\frac{1}{2} (\mathbf{x} - \boldsymbol{\mu})^\top \boldsymbol{\Sigma}^{-1} (\mathbf{x} - \boldsymbol{\mu}) \right)
$$

---

## 5. Multi-Language Syntax Highlighting (`highlight.js`)

### 5.1 C# — Zero-LOH Scintilla Character Pointer Reading

```csharp
public unsafe string ReadDocumentText()
{
    IntPtr sci = GetCurrentScintilla();
    if (sci == IntPtr.Zero)
        return string.Empty;

    long lengthBytes = SendScintilla(sci, SciMsg.SCI_GETLENGTH, IntPtr.Zero, IntPtr.Zero).ToInt64();
    if (lengthBytes <= 0)
        return string.Empty;

    IntPtr charPointer = SendScintilla(sci, SciMsg.SCI_GETCHARACTERPOINTER, IntPtr.Zero, IntPtr.Zero);
    if (charPointer == IntPtr.Zero)
        return string.Empty;

    // Decode UTF-8 directly from Scintilla's gap buffer without allocating a byte[] on the LOH
    return new string((sbyte*)charPointer, 0, (int)lengthBytes, Encoding.UTF8);
}
```

### 5.2 TypeScript — Piecewise Linear Scroll Interpolation

```typescript
export function computeScrollTopForLine(
    targetLine: number,
    anchors: ReadonlyArray<LineAnchor>,
    maxScrollTop: number
): number {
    if (anchors.length === 0 || maxScrollTop <= 0) {
        return 0;
    }

    // Binary search for the anchor whose [lineStart, lineEnd] interval brackets targetLine
    let low = 0;
    let high = anchors.length - 1;
    while (low <= high) {
        const mid = (low + high) >>> 1;
        const anchor = anchors[mid];
        if (targetLine < anchor.lineStart) {
            high = mid - 1;
        } else if (targetLine > anchor.lineEnd) {
            low = mid + 1;
        } else {
            const span = Math.max(1, anchor.lineEnd - anchor.lineStart);
            const fraction = (targetLine - anchor.lineStart) / span;
            return Math.min(maxScrollTop, Math.max(0, anchor.offsetTop + fraction * anchor.offsetHeight));
        }
    }
    return 0;
}
```

### 5.3 Rust — Lock-Free Ring Buffer Telemetry Aggregator

```rust
use std::sync::atomic::{AtomicUsize, Ordering};

pub struct TelemetryRing<const N: usize> {
    samples_us: [AtomicUsize; N],
    write_idx: AtomicUsize,
}

impl<const N: usize> TelemetryRing<N> {
    #[inline]
    pub fn record_latency_us(&self, elapsed_us: usize) {
        let slot = self.write_idx.fetch_add(1, Ordering::Relaxed) % N;
        self.samples_us[slot].store(elapsed_us, Ordering::Release);
    }

    pub fn mean_latency_ms(&self) -> f64 {
        let sum: usize = self.samples_us.iter().map(|s| s.load(Ordering::Acquire)).sum();
        (sum as f64) / (N as f64 * 1_000.0)
    }
}
```

### 5.4 SQL & JSON — IPC Envelope Inspection

```sql
SELECT
    message_type,
    COUNT(*)                                       AS total_dispatches,
    ROUND(AVG(render_duration_ms), 2)              AS avg_render_ms,
    ROUND(PERCENTILE_CONT(0.99) WITHIN GROUP (ORDER BY render_duration_ms), 2) AS p99_render_ms
FROM ipc_telemetry_events
WHERE session_date >= CURRENT_DATE - INTERVAL '7 days'
GROUP BY message_type
ORDER BY total_dispatches DESC;
```

```json
{
  "type": "RENDER_MD",
  "seq": 1042,
  "sentAt": 1729086420125.4,
  "payload": {
    "filePath": "C:\\Users\\dev\\RiderProjects\\NppOmniMark\\samples\\omnibenchmark-showcase.md",
    "baseDirectory": "C:\\Users\\dev\\RiderProjects\\NppOmniMark\\samples",
    "workspaceBaseUrl": "https://npp-workspace.local/",
    "totalLines": 265,
    "caretLine": 148,
    "firstVisibleLine": 130,
    "isTruncated": false,
    "reason": "edit"
  }
}
```

---

## 6. Architecture & Protocol Diagrams (Mermaid)

### 6.1 End-to-End Rendering Pipeline (`flowchart TD`)

```mermaid
flowchart TD
    subgraph Host["C# Host Layer (.NET Framework 4.8)"]
        SCI["Scintilla Native Buffer<br/>(SCI_GETCHARACTERPOINTER)"]
        DEB["AdaptiveDebouncer<br/>(40ms / 120ms / 250ms)"]
        COORD["PreviewCoordinator<br/>(0% CPU Hidden Gate + 150ms Guard)"]
        JSON["FastJsonSerializer<br/>(Zero-Reflection Pooled StringBuilder)"]
    end

    subgraph WebView["WebView2 Chromium Engine (https://npp-markdown.local)"]
        MD["MarkdownEngine<br/>(markdown-it + Line Mapping)"]
        KATEX["KaTeX Plugin<br/>(cyrb53 LRU Cache: 500)"]
        MERM["Mermaid Hydrator<br/>(cyrb53 LRU Cache: 150)"]
        MORPH["morphdom Reconciler<br/>(Preserves Hashed Subtrees)"]
        SYNC["ScrollSyncController<br/>(Piecewise Linear Interpolation)"]
    end

    SCI -->|"UTF-8 Pointer"| COORD
    DEB -->|"STA Thread Callback"| COORD
    COORD -->|"IPC Envelope"| JSON
    JSON -->|"PostWebMessageAsJson"| MD
    MD --> KATEX
    MD --> MORPH
    MORPH --> MERM
    MORPH --> SYNC
    SYNC -->|"PREVIEW_SCROLLED"| COORD
```

### 6.2 Bidirectional IPC Handshake & Export Sequence (`sequenceDiagram`)

```mermaid
sequenceDiagram
    autonumber
    participant NPP as Notepad++ / Scintilla
    participant Host as PreviewCoordinator (C#)
    participant WV2 as PreviewDockingForm (WebView2)
    participant DOM as Frontend Engine (TS)

    NPP->>WV2: Open Docking Panel (DWS_DF_CONT_RIGHT)
    WV2->>DOM: Navigate to https://npp-markdown.local/index.html
    DOM-->>WV2: postMessage({ type: "WEBVIEW_READY" })
    WV2->>Host: OnWebViewReady
    Host->>WV2: APPLY_THEME + SET_HUD_VISIBLE + RENDER_MD
    WV2->>DOM: Reconcile DOM via morphdom & hydrate Mermaid SVGs

    Note over NPP,DOM: Live Editing & Bidirectional Scroll Loop
    NPP->>Host: SCN_MODIFIED (DM_MODIFIED)
    Host->>Host: AdaptiveDebouncer (40ms)
    Host->>WV2: RENDER_MD (Zero-LOH UTF-8 read)
    WV2->>DOM: Patch changed blocks only (O(1) KaTeX/Mermaid cache hits)

    Note over Host,DOM: Standalone HTML / Vector PDF Export
    DOM-->>WV2: postMessage({ type: "EXPORT_HTML_REQUESTED" })
    WV2->>DOM: REQUEST_HTML_EXPORT
    DOM-->>WV2: HTML_EXPORT_READY (Inlined CSS + MathML + SVGs)
    WV2->>WV2: SaveFileDialog -> Write UTF-8 .html
```

### 6.3 Preview Lifecycle State Machine (`stateDiagram-v2`)

```mermaid
stateDiagram-v2
    [*] --> Uninitialized
    Uninitialized --> InitializingWebView : TogglePreviewPanel()
    InitializingWebView --> ReadyVisible : WEBVIEW_READY Received
    ReadyVisible --> DebouncingEdit : SCN_MODIFIED
    DebouncingEdit --> RenderingPatch : Timer Expired (40/120/250ms)
    RenderingPatch --> ReadyVisible : morphdom Complete
    ReadyVisible --> SuspendedHidden : Panel Closed / Hidden (0% CPU)
    SuspendedHidden --> ReadyVisible : Panel Re-opened (Immediate Sync)
    ReadyVisible --> ExportingArtifact : Export PDF / HTML Requested
    ExportingArtifact --> ReadyVisible : File Saved to Disk
```
