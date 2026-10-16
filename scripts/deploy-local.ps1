<#
.SYNOPSIS
    Stages and deploys the compiled NppOmniMark plugin and its offline WebView2 assets to a local Notepad++ installation.

.DESCRIPTION
    1. Inspects the PE header of notepad++.exe to determine the target architecture (x64 or x86).
    2. Optionally rebuilds the Vite frontend bundle and the C# solution (Release configuration by default).
    3. Stages the exact Notepad++ plugin folder layout inside dist\NppOmniMark at the repository root.
    4. Unless -StageOnly is specified, closes any running Notepad++ instance, copies dist\NppOmniMark into
       C:\Program Files\Notepad++\plugins\NppOmniMark (auto-elevating via UAC if needed), and launches Notepad++.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $false)]
    [ValidateSet("Release", "Debug")]
    [string]$Configuration = "Release",

    [Parameter(Mandatory = $false)]
    [string]$NotepadPlusPlusDir = "C:\Program Files\Notepad++",

    [Parameter(Mandatory = $false)]
    [switch]$SkipBuild,

    [Parameter(Mandatory = $false)]
    [switch]$StageOnly,

    [Parameter(Mandatory = $false)]
    [switch]$LaunchNotepad = $true
)

$ErrorActionPreference = "Stop"
$RepoRoot = Split-Path -Parent $PSScriptRoot

function Get-PeArchitecture {
    param([string]$ExePath)

    if (-not (Test-Path -LiteralPath $ExePath)) {
        return "x64"
    }

    $stream = [System.IO.File]::OpenRead($ExePath)
    $reader = New-Object System.IO.BinaryReader($stream)
    try {
        $stream.Seek(0x3C, [System.IO.SeekOrigin]::Begin) | Out-Null
        $peOffset = $reader.ReadInt32()
        $stream.Seek($peOffset + 4, [System.IO.SeekOrigin]::Begin) | Out-Null
        $machine = $reader.ReadUInt16()

        switch ($machine) {
            0x8664 { return "x64" }
            0x014C { return "x86" }
            0xAA64 { return "arm64" }
            default { throw ("Unsupported PE Machine type: 0x{0:X4}" -f $machine) }
        }
    }
    finally {
        $reader.Dispose()
        $stream.Dispose()
    }
}

function Find-MSBuildExecutable {
    $candidates = @(
        "C:\Users\carlo\AppData\Local\Programs\Rider\tools\MSBuild\Current\Bin\MSBuild.exe",
        "${env:ProgramFiles}\Microsoft Visual Studio\2022\Enterprise\MSBuild\Current\Bin\MSBuild.exe",
        "${env:ProgramFiles}\Microsoft Visual Studio\2022\Professional\MSBuild\Current\Bin\MSBuild.exe",
        "${env:ProgramFiles}\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe",
        "${env:ProgramFiles(x86)}\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\MSBuild.exe"
    )

    foreach ($candidate in $candidates) {
        if (Test-Path -LiteralPath $candidate) {
            return $candidate
        }
    }

    $cmd = Get-Command msbuild.exe -ErrorAction SilentlyContinue
    if ($null -ne $cmd) {
        return $cmd.Source
    }

    throw "Unable to locate MSBuild.exe on this machine."
}

$nppExe = Join-Path $NotepadPlusPlusDir "notepad++.exe"
$arch = Get-PeArchitecture -ExePath $nppExe
Write-Host "[NppOmniMark] Detected Notepad++ architecture: $arch ($nppExe)" -ForegroundColor Cyan

if (-not $SkipBuild) {
    Write-Host "[NppOmniMark] Building offline frontend assets (Vite)..." -ForegroundColor Cyan
    Push-Location (Join-Path $RepoRoot "frontend")
    try {
        & npm.cmd run build
        if ($LASTEXITCODE -ne 0) {
            throw "Frontend build failed with exit code $LASTEXITCODE."
        }
    }
    finally {
        Pop-Location
    }

    $msbuildExe = Find-MSBuildExecutable
    $slnPath = Join-Path $RepoRoot "NppOmniMark.sln"
    Write-Host "[NppOmniMark] Building C# solution ($Configuration|$arch) via $msbuildExe..." -ForegroundColor Cyan
    & $msbuildExe $slnPath /t:Build "/p:Configuration=$Configuration" "/p:Platform=$arch" /v:minimal
    if ($LASTEXITCODE -ne 0) {
        throw "MSBuild failed with exit code $LASTEXITCODE."
    }
}

$sourceBinDir = Join-Path $RepoRoot "NppOmniMark\bin\$Configuration-$arch"
if (-not (Test-Path -LiteralPath (Join-Path $sourceBinDir "NppOmniMark.dll"))) {
    throw "Compiled plugin DLL not found at: $sourceBinDir\NppOmniMark.dll"
}

# 1. Stage ready-to-copy plugin directory in dist\NppOmniMark
$stagePluginDir = Join-Path $RepoRoot "dist\NppOmniMark"
if (Test-Path -LiteralPath $stagePluginDir) {
    Remove-Item -LiteralPath $stagePluginDir -Recurse -Force
}
New-Item -ItemType Directory -Force -Path $stagePluginDir | Out-Null

Copy-Item -LiteralPath (Join-Path $sourceBinDir "NppOmniMark.dll") -Destination $stagePluginDir -Force
Copy-Item -LiteralPath (Join-Path $sourceBinDir "Microsoft.Web.WebView2.Core.dll") -Destination $stagePluginDir -Force
Copy-Item -LiteralPath (Join-Path $sourceBinDir "Microsoft.Web.WebView2.WinForms.dll") -Destination $stagePluginDir -Force

$nativeLoader = Join-Path $sourceBinDir "runtimes\win-$arch\native\WebView2Loader.dll"
Copy-Item -LiteralPath $nativeLoader -Destination (Join-Path $stagePluginDir "WebView2Loader.dll") -Force

$stageNativeDir = Join-Path $stagePluginDir "runtimes\win-$arch\native"
New-Item -ItemType Directory -Force -Path $stageNativeDir | Out-Null
Copy-Item -LiteralPath $nativeLoader -Destination $stageNativeDir -Force

Copy-Item -LiteralPath (Join-Path $sourceBinDir "assets") -Destination (Join-Path $stagePluginDir "assets") -Recurse -Force

Write-Host "[NppOmniMark] Staged ready-to-copy plugin bundle at: $stagePluginDir" -ForegroundColor Green

if ($StageOnly) {
    return
}

# 2. Close any running Notepad++ process cleanly so DLL files are not locked
$runningProcesses = Get-Process -Name "notepad++" -ErrorAction SilentlyContinue
if ($null -ne $runningProcesses) {
    Write-Host "[NppOmniMark] Closing running Notepad++ instance(s)..." -ForegroundColor Yellow
    foreach ($proc in $runningProcesses) {
        $null = $proc.CloseMainWindow()
    }
    Start-Sleep -Milliseconds 800
    $stillRunning = Get-Process -Name "notepad++" -ErrorAction SilentlyContinue
    if ($null -ne $stillRunning) {
        Stop-Process -Name "notepad++" -Force -ErrorAction SilentlyContinue
        Start-Sleep -Milliseconds 400
    }
}

# 3. Copy to C:\Program Files\Notepad++\plugins\NppOmniMark
$targetPluginDir = Join-Path $NotepadPlusPlusDir "plugins\NppOmniMark"
try {
    Write-Host "[NppOmniMark] Copying staged files to $targetPluginDir..." -ForegroundColor Cyan
    New-Item -ItemType Directory -Force -Path $targetPluginDir | Out-Null
    Copy-Item -Path (Join-Path $stagePluginDir "*") -Destination $targetPluginDir -Recurse -Force
    Write-Host "[NppOmniMark] Deployed directly to $targetPluginDir." -ForegroundColor Green
}
catch {
    Write-Host "[NppOmniMark] Direct write requires Administrator privileges. Requesting UAC elevation..." -ForegroundColor Yellow
    $elevatedCmd = "New-Item -ItemType Directory -Force -Path '$targetPluginDir' | Out-Null; Copy-Item -Path '$stagePluginDir\*' -Destination '$targetPluginDir' -Recurse -Force"
    $proc = Start-Process -FilePath "powershell.exe" -Verb RunAs -Wait -PassThru -ArgumentList @(
        "-NoProfile",
        "-ExecutionPolicy", "Bypass",
        "-Command", $elevatedCmd
    )
    if ($proc.ExitCode -ne 0) {
        throw "Elevated copy failed with exit code $($proc.ExitCode)."
    }
    Write-Host "[NppOmniMark] Deployed via UAC elevation to $targetPluginDir." -ForegroundColor Green
}

if ($LaunchNotepad -and (Test-Path -LiteralPath $nppExe)) {
    $showcasePath = Join-Path $RepoRoot "samples\omnibenchmark-showcase.md"
    Write-Host "[NppOmniMark] Launching Notepad++ with showcase document: $showcasePath" -ForegroundColor Cyan
    Start-Process -FilePath $nppExe -ArgumentList @("`"$showcasePath`"")
}
