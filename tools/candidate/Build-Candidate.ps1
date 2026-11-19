<#
.SYNOPSIS
  Builds a runnable local candidate of CrossVoice Clipper: the Desktop and the Host
  published together into one folder, after the maintained tests pass.

.DESCRIPTION
  Output: artifacts\candidates\<Name>\ (ignored by Git). Framework-dependent, win-x64:
  it needs the .NET 10 Desktop and ASP.NET Core runtimes. The candidate uses the normal
  application data folder (%LOCALAPPDATA%\CrossVoiceClipper) unless the variable
  CROSSVOICE_CLIPPER_DATA points elsewhere. Compatible with Windows PowerShell 5.1.

.EXAMPLE
  powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\candidate\Build-Candidate.ps1 -Name s1
#>
param(
    [string]$Name = 's1',
    [switch]$SkipTests
)
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$out = Join-Path $root "artifacts\candidates\$Name"

Push-Location $root
try {
    & dotnet build CrossVoiceClipper.slnx -c Release -nologo -v q
    if ($LASTEXITCODE -ne 0) { throw "build failed ($LASTEXITCODE)" }
    if (-not $SkipTests) {
        & dotnet run --project tests\CrossVoiceClipper.Tests -c Release --no-build
        if ($LASTEXITCODE -ne 0) { throw "tests failed ($LASTEXITCODE)" }
    }
    if (Test-Path -LiteralPath $out) { Remove-Item -LiteralPath $out -Recurse -Force }
    foreach ($project in @('src\CrossVoiceClipper.Host\CrossVoiceClipper.Host.csproj', 'src\CrossVoiceClipper.Desktop\CrossVoiceClipper.Desktop.csproj')) {
        & dotnet publish $project -c Release -r win-x64 --self-contained false -o $out -nologo -v q
        if ($LASTEXITCODE -ne 0) { throw "publish failed for $project ($LASTEXITCODE)" }
    }
    foreach ($required in @('CrossVoiceClipper.Desktop.exe', 'CrossVoiceClipper.Host.exe', 'es\CrossVoiceClipper.Desktop.resources.dll', 'e_sqlite3.dll', 'THIRD-PARTY-NOTICES.txt', 'inference\clipper_inference.py', 'inference\mossformer2_se\mossformer2_se_wrapper.py', 'inference\mossformer2_se\LICENSE')) {
        if (-not (Test-Path -LiteralPath (Join-Path $out $required))) { throw "missing from the candidate: $required" }
    }
    $desktop = Get-Item -LiteralPath (Join-Path $out 'CrossVoiceClipper.Desktop.exe')
    "candidate: $out"
    "version: $($desktop.VersionInfo.ProductVersion)"
    "files: $((Get-ChildItem -LiteralPath $out -Recurse -File).Count)"
}
finally {
    Pop-Location
}
