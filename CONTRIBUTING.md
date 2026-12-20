# Contributing to NppOmniMark

English · [Español](CONTRIBUTING.es.md)

Thanks for taking an interest in **NppOmniMark**! This is a small open-source project, so the process is intentionally lightweight. Whether you are fixing a bug, improving documentation, refining a translation, or opening a pull request, your help is welcome.

---

## Ways to Contribute

- **Report bugs** that affect rendering, scroll sync, exports, theming, or Notepad++ stability.
- **Suggest features or improvements** that fit a fast, offline-first Markdown previewer.
- **Improve documentation** in [`README.md`](README.md), [`README.es.md`](README.es.md), or this guide.
- **Refine or fix translations** for the 12 supported locales.
- **Submit code changes** via pull requests.

---

## Reporting Bugs & Suggesting Features

Open an issue on [GitHub Issues](https://github.com/Sacha1083/NppOmniMark/issues).

For **bug reports**, please include:

- **Notepad++ version and architecture** (`x64` or `x86`)
- **NppOmniMark version** (from **Plugins → NppOmniMark → About…**)
- **Windows version**
- **Steps to reproduce** and expected vs. actual behavior
- A **minimal Markdown snippet** or screenshot when relevant

For **feature requests**, briefly describe the problem you are trying to solve and how you expect it to behave.

---

## Development Setup & Verification

Requires **Windows 10 / 11**, **Node.js 22.12+**, and **MSBuild** (Visual Studio 2022 or JetBrains Rider, targeting `.NET Framework 4.8`). See [Building from Source & Tests](README.md#building-from-source--tests) for full details.

Run the same checks used by [`ci.yml`](.github/workflows/ci.yml) before opening a PR:

```powershell
# 1. Frontend lint, unit tests, typecheck, and offline bundle -> NppOmniMark/assets/
cd frontend
npm ci
npm run lint
npm test
npm run build
cd ..

# 2. Host solution build (x64 & x86) and xUnit tests
msbuild NppOmniMark.sln /t:Restore /v:minimal
msbuild NppOmniMark.sln /t:Rebuild /p:Configuration=Release /p:Platform=x64 /v:minimal
msbuild NppOmniMark.sln /t:Rebuild /p:Configuration=Release /p:Platform=x86 /v:minimal
& "$env:USERPROFILE\.nuget\packages\xunit.runner.console\2.9.2\tools\net472\xunit.console.exe" .\NppOmniMark.Tests\bin\Release-x64\NppOmniMark.Tests.dll -noshadow
& "$env:USERPROFILE\.nuget\packages\xunit.runner.console\2.9.2\tools\net472\xunit.console.x86.exe" .\NppOmniMark.Tests\bin\Release-x86\NppOmniMark.Tests.dll -noshadow
```

To build, stage into `dist/`, and deploy locally to Notepad++, you can use [`scripts/deploy-local.ps1`](scripts/deploy-local.ps1) (or pass `-StageOnly` to skip copying into Notepad++).

> **Note:** `NppOmniMark/assets/`, `frontend/dist/`, and `dist/` are generated build outputs ignored by Git — do not commit them.

---

## Pull Request Workflow & Conventions

- **Start small / discuss big changes first:** for typos, docs, or small bug fixes, feel free to open a PR directly. For new features or larger refactors, open an issue first so we can agree on the approach.
- **Keep PRs focused:** one logical change per PR makes review much faster.
- **Commit style:** follow [Conventional Commits](https://www.conventionalcommits.org/) to keep history clean, for example:
  - `feat(ui): ...`
  - `fix(ipc): ...`
  - `docs: ...`
  - `chore(deps): ...`
  - `test: ...`
- **Formatting:** follow [`.editorconfig`](.editorconfig) (UTF-8, LF line endings, trailing newline, `4` spaces for C#/XML/project files, `2` spaces for TS/JS/JSON/YAML).
- **CI checks:** make sure ESLint, Vitest, the frontend build, and both `x64` / `x86` builds and xUnit suites pass.

---

## Project Guardrails

Please keep these core constraints in mind when changing code:

- **100% offline & strict security:** never introduce CDNs, remote fonts/scripts, or `file://` URLs. All dynamic HTML must continue to pass through **DOMPurify**, respect the CSP, and keep external link navigation limited to allowed schemes (`http`, `https`, `mailto`).
- **Performance:** preserve `0.0%` idle CPU usage when the preview panel is hidden (no active document reads, timers, or IPC while hidden).
- **Lean dependencies:** avoid adding unnecessary packages, especially in `frontend/`, since everything is bundled directly into the plugin package.

---

## Translations

UI strings live in `NppOmniMark/Resources/Locales/` as JSON files, with [`en.json`](NppOmniMark/Resources/Locales/en.json) as the reference set of keys. If you add or rename a key, update all 12 locale files — [`LocalizationTests.cs`](NppOmniMark.Tests/LocalizationTests.cs) checks that every locale populates every string property.

---

## License

By contributing to NppOmniMark, you agree that your contributions will be licensed under the [Apache License 2.0](LICENSE).
