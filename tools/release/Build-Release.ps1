<#
.SYNOPSIS
  Builds CrossVoice Clipper's Windows installer (S11.2, D174): the Desktop and the Host published self-contained for win-x64 into
  one folder, and the Inno Setup 6 setup made from it, with its SHA-256.

.DESCRIPTION
  Output: artifacts\release\<Version>\ (ignored by Git):
    app\                                          the published program (what the setup installs)
    CrossVoiceClipper-<Version>-windows-x64-setup.exe
    CrossVoiceClipper-<Version>-windows-x64-setup.exe.sha256   («<hash>  <file>», as sha256sum writes it)
  The suite runs first unless -SkipTests. -TestBuild compiles the setup under the tests' own name and AppId («CrossVoice Clipper
  Test», see clipper.iss), so Test-Installer.ps1 never meets a real install. -AppDir compiles an already published folder (for
  example an older version's) instead of publishing this tree. Needs Inno Setup 6 (ISCC.exe), per user or per machine.
  Compatible with Windows PowerShell 5.1.

.EXAMPLE
  powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\release\Build-Release.ps1
#>
param(
    [string]$Version,
    [switch]$SkipTests,
    [switch]$TestBuild,
    [string]$AppDir,
    [string]$OutputRoot
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
if (-not $Version) {
    $Version = ([xml](Get-Content -LiteralPath (Join-Path $root 'Directory.Build.props') -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
}
if ($Version -notmatch '^\d+\.\d+\.\d+(-[0-9A-Za-z.]+)?$') { throw "not a version: $Version" }
if (-not $OutputRoot) { $OutputRoot = Join-Path $root 'artifacts\release' }
$out = Join-Path $OutputRoot $Version

$iscc = @(
    (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'),
    (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'),
    (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe')
) | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $iscc) { throw 'Inno Setup 6 is not installed (winget install --id JRSoftware.InnoSetup --scope user)' }

Push-Location $root
try {
    New-Item -ItemType Directory -Force -Path $out | Out-Null
    if (-not $AppDir) {
        & dotnet build CrossVoiceClipper.slnx -c Release -nologo -v q "-p:Version=$Version"
        if ($LASTEXITCODE -ne 0) { throw "build failed ($LASTEXITCODE)" }
        $webProject = Join-Path $root 'src\CrossVoiceClipper.Web'
        Push-Location $webProject
        try {
            if (-not (Test-Path -LiteralPath 'node_modules')) {
                & npm.cmd ci --no-audit --no-fund
                if ($LASTEXITCODE -ne 0) { throw "npm ci failed ($LASTEXITCODE)" }
            }
            & npm.cmd run build
            if ($LASTEXITCODE -ne 0) { throw "web build failed ($LASTEXITCODE)" }
        }
        finally {
            Pop-Location
        }
        if (-not $SkipTests) {
            & dotnet run --project tests\CrossVoiceClipper.Tests -c Release --no-build
            if ($LASTEXITCODE -ne 0) { throw "tests failed ($LASTEXITCODE)" }
        }
        $AppDir = Join-Path $out 'app'
        if (Test-Path -LiteralPath $AppDir) { Remove-Item -LiteralPath $AppDir -Recurse -Force }
        # Self-contained (D174): one .NET runtime beside both programs, nothing to install first.
        foreach ($project in @('src\CrossVoiceClipper.Host\CrossVoiceClipper.Host.csproj', 'src\CrossVoiceClipper.Desktop\CrossVoiceClipper.Desktop.csproj')) {
            & dotnet publish $project -c Release -r win-x64 --self-contained true -o $AppDir -nologo -v q "-p:Version=$Version" -p:DebugType=None -p:DebugSymbols=false
            if ($LASTEXITCODE -ne 0) { throw "publish failed for $project ($LASTEXITCODE)" }
        }
        Copy-Item -LiteralPath (Join-Path $webProject 'dist') -Destination (Join-Path $AppDir 'web') -Recurse
        Get-ChildItem -LiteralPath $AppDir -Recurse -Filter '*.pdb' | Remove-Item -Force
        Get-ChildItem -LiteralPath (Join-Path $AppDir 'inference') -Recurse -Directory -Filter '__pycache__' | Remove-Item -Recurse -Force
    }
    $AppDir = (Resolve-Path -LiteralPath $AppDir).Path
    foreach ($required in @('CrossVoiceClipper.Desktop.exe', 'CrossVoiceClipper.Host.exe', 'es\CrossVoiceClipper.Desktop.resources.dll', 'e_sqlite3.dll', 'THIRD-PARTY-NOTICES.txt', 'LICENSE', 'NOTICE', 'inference\clipper_inference.py', 'inference\mossformer2_se\LICENSE', 'web\index.html')) {
        if (-not (Test-Path -LiteralPath (Join-Path $AppDir $required))) { throw "missing from the program: $required" }
    }

    $defines = @("/DAppVersion=$Version", "/DSourceDir=$AppDir", "/DOutputDir=$out")
    if ($TestBuild) { $defines += '/DTestBuild=1' }
    & $iscc /Q @defines (Join-Path $PSScriptRoot 'clipper.iss')
    if ($LASTEXITCODE -ne 0) { throw "ISCC failed ($LASTEXITCODE)" }
    $name = if ($TestBuild) { "CrossVoiceClipperTest-$Version-windows-x64-setup.exe" } else { "CrossVoiceClipper-$Version-windows-x64-setup.exe" }
    $setup = Join-Path $out $name
    $hash = (Get-FileHash -LiteralPath $setup -Algorithm SHA256).Hash.ToLowerInvariant()
    [System.IO.File]::WriteAllText("$setup.sha256", "$hash  $name`n", (New-Object System.Text.UTF8Encoding($false)))
    "program: $AppDir ($([math]::Round(((Get-ChildItem -LiteralPath $AppDir -Recurse -File | Measure-Object Length -Sum).Sum) / 1MB)) MB, $((Get-ChildItem -LiteralPath $AppDir -Recurse -File).Count) files)"
    "setup: $setup ($([math]::Round((Get-Item -LiteralPath $setup).Length / 1MB, 1)) MB)"
    "sha256: $hash"
}
finally {
    Pop-Location
}
