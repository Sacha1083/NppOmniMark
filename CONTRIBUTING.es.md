# Contribuir a NppOmniMark

[English](CONTRIBUTING.md) · Español

¡Gracias por tu interés en **NppOmniMark**! Este es un proyecto pequeño de código abierto, así que el proceso es intencionadamente ligero. Tanto si quieres reportar un fallo, mejorar la documentación, afinar una traducción o enviar un pull request, toda ayuda es bienvenida.

---

## Formas de contribuir

- **Reportar bugs** relacionados con el renderizado, el scroll sincronizado, las exportaciones, el tema o la estabilidad en Notepad++.
- **Proponer mejoras o funcionalidades** que encajen en un previsualizador Markdown rápido y offline.
- **Mejorar la documentación** en [`README.md`](README.md), [`README.es.md`](README.es.md) o esta guía.
- **Revisar o corregir traducciones** en los 12 idiomas disponibles.
- **Enviar cambios de código** mediante pull requests.

---

## Reportar bugs y proponer funcionalidades

Abre un issue en [GitHub Issues](https://github.com/Sacha1083/NppOmniMark/issues).

Para **reportes de bugs**, incluye por favor:

- **Versión y arquitectura de Notepad++** (`x64` o `x86`)
- **Versión de NppOmniMark** (en **Plugins → NppOmniMark → About…**)
- **Versión de Windows**
- **Pasos para reproducirlo** y el comportamiento esperado frente al real
- Un **fragmento Markdown mínimo** o una captura de pantalla si ayuda a verlo

Para **propuestas de funcionalidades**, explica brevemente qué problema quieres resolver y cómo esperarías que funcionase.

---

## Entorno de desarrollo y verificación

Necesitas **Windows 10 / 11**, **Node.js 22.12+** y **MSBuild** (Visual Studio 2022 o JetBrains Rider, compilando para `.NET Framework 4.8`). Consulta [Compilación desde el código fuente y pruebas](README.es.md#compilación-desde-el-código-fuente-y-pruebas) para más detalles.

Ejecuta las mismas comprobaciones que [`ci.yml`](.github/workflows/ci.yml) antes de abrir un PR:

```powershell
# 1. Lint, tests unitarios, verificación de tipos y bundle offline -> NppOmniMark/assets/
cd frontend
npm ci
npm run lint
npm test
npm run build
cd ..

# 2. Compilación de la solución (x64 y x86) y tests xUnit
msbuild NppOmniMark.sln /t:Restore /v:minimal
msbuild NppOmniMark.sln /t:Rebuild /p:Configuration=Release /p:Platform=x64 /v:minimal
msbuild NppOmniMark.sln /t:Rebuild /p:Configuration=Release /p:Platform=x86 /v:minimal
& "$env:USERPROFILE\.nuget\packages\xunit.runner.console\2.9.2\tools\net472\xunit.console.exe" .\NppOmniMark.Tests\bin\Release-x64\NppOmniMark.Tests.dll -noshadow
& "$env:USERPROFILE\.nuget\packages\xunit.runner.console\2.9.2\tools\net472\xunit.console.x86.exe" .\NppOmniMark.Tests\bin\Release-x86\NppOmniMark.Tests.dll -noshadow
```

Para compilar, preparar el paquete en `dist/` y desplegarlo localmente en Notepad++, puedes usar [`scripts/deploy-local.ps1`](scripts/deploy-local.ps1) (o pasar `-StageOnly` si no quieres copiarlo a Notepad++).

> **Nota:** `NppOmniMark/assets/`, `frontend/dist/` y `dist/` son salidas generadas ignoradas por Git — no las subas en tus commits.

---

## Flujo de Pull Requests y convenciones

- **Empieza en pequeño / comenta antes los cambios grandes:** para typos, documentación o arreglos pequeños puedes abrir el PR directamente. Para nuevas funcionalidades o refactors grandes, abre antes un issue para acordar el enfoque.
- **PRs enfocados:** un único cambio lógico por PR facilita mucho la revisión.
- **Estilo de commits:** usa [Conventional Commits](https://www.conventionalcommits.org/) para mantener el historial limpio, por ejemplo:
  - `feat(ui): ...`
  - `fix(ipc): ...`
  - `docs: ...`
  - `chore(deps): ...`
  - `test: ...`
- **Formato:** respeta [`.editorconfig`](.editorconfig) (UTF-8, saltos de línea LF, línea final, `4` espacios para C#/XML/archivos de proyecto y `2` espacios para TS/JS/JSON/YAML).
- **CI en verde:** asegúrate de que pasan ESLint, Vitest, el build del frontend y las compilaciones y suites xUnit de `x64` y `x86`.

---

## Reglas clave del proyecto

Ten en cuenta estas restricciones básicas al modificar código:

- **100 % offline y seguridad estricta:** no introduzcas CDNs, fuentes/scripts remotos ni URLs `file://`. Todo el HTML dinámico debe seguir pasando por **DOMPurify**, respetar la CSP y mantener los enlaces externos limitados a esquemas permitidos (`http`, `https`, `mailto`).
- **Rendimiento:** preserva el `0,0 %` de CPU en reposo cuando el panel de previsualización está oculto (sin lecturas del documento, temporizadores ni IPC activos).
- **Dependencias ligeras:** evita añadir paquetes innecesarios, sobre todo en `frontend/`, ya que todo se empaqueta directamente dentro del plugin.

---

## Traducciones

Los textos de la interfaz viven en `NppOmniMark/Resources/Locales/` en formato JSON, tomando [`en.json`](NppOmniMark/Resources/Locales/en.json) como referencia de claves. Si añades o renombras una clave, actualiza los 12 archivos de idioma: [`LocalizationTests.cs`](NppOmniMark.Tests/LocalizationTests.cs) comprueba que todos los idiomas rellenen cada propiedad de texto.

---

## Licencia

Al contribuir a NppOmniMark, aceptas que tus contribuciones queden licenciadas bajo la [Licencia Apache 2.0](LICENSE).
