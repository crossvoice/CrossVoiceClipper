<#
.SYNOPSIS
  Builds a runnable local candidate of CrossVoice Clipper: the Desktop and the Host
  published together into one folder, after the maintained tests pass. Since L1, also the
  headless Linux build of the Host and the tests (D140).

.DESCRIPTION
  Output: artifacts\candidates\<Name>\ (ignored by Git). Framework-dependent, win-x64:
  it needs the .NET 10 Desktop and ASP.NET Core runtimes. The candidate uses the normal
  application data folder (%LOCALAPPDATA%\CrossVoiceClipper) unless the variable
  CROSSVOICE_CLIPPER_DATA points elsewhere. Compatible with Windows PowerShell 5.1.

  L1: artifacts\candidates\<Name>-linux\ and <Name>-linux.tar.gz hold the Host and the test
  program for linux-x64, self-contained (no .NET needed on the Linux PC), the inference
  script, and the scripts of tools\candidate\linux (see its README). -SkipLinux leaves them out.

.EXAMPLE
  powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\candidate\Build-Candidate.ps1 -Name l1
#>
param(
    [string]$Name = 's1',
    [switch]$SkipTests,
    [switch]$SkipLinux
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

    if (-not $SkipLinux) {
        # L1 (D140, D142): the headless Linux build for my Kubuntu PC.
        $linux = Join-Path $root "artifacts\candidates\$Name-linux"
        $archive = "$linux.tar.gz"
        foreach ($old in @($linux, $archive)) { if (Test-Path -LiteralPath $old) { Remove-Item -LiteralPath $old -Recurse -Force } }
        foreach ($pair in @(@('src\CrossVoiceClipper.Host\CrossVoiceClipper.Host.csproj', 'host'), @('tests\CrossVoiceClipper.Tests\CrossVoiceClipper.Tests.csproj', 'tests'))) {
            & dotnet publish $pair[0] -c Release -r linux-x64 --self-contained true -o (Join-Path $linux $pair[1]) -nologo -v q
            if ($LASTEXITCODE -ne 0) { throw "Linux publish failed for $($pair[0]) ($LASTEXITCODE)" }
        }
        # The live checks find the inference script under src\inference above the test program.
        $inference = Join-Path $linux 'src\inference'
        New-Item -ItemType Directory -Force -Path $inference | Out-Null
        Get-ChildItem -LiteralPath (Join-Path $root 'src\inference') -Force | Where-Object { $_.Name -ne '__pycache__' } |
            Copy-Item -Destination $inference -Recurse -Force
        Get-ChildItem -LiteralPath $inference -Recurse -Directory -Filter '__pycache__' | Remove-Item -Recurse -Force
        # The README and the scripts, with Linux line ends whatever Git checked out.
        foreach ($file in Get-ChildItem -LiteralPath (Join-Path $root 'tools\candidate\linux') -File) {
            $text = [System.IO.File]::ReadAllText($file.FullName) -replace "`r`n", "`n"
            [System.IO.File]::WriteAllText((Join-Path $linux $file.Name), $text, (New-Object System.Text.UTF8Encoding($false)))
        }
        foreach ($required in @('host\CrossVoiceClipper.Host', 'host\CrossVoiceClipper.Host.dll', 'host\libe_sqlite3.so', 'host\inference\clipper_inference.py', 'tests\CrossVoiceClipper.Tests', 'tests\Fixtures\linux-archives\ffmpeg-fixture.tar.xz', 'src\inference\clipper_inference.py', 'src\inference\mossformer2_se\LICENSE', 'run-suite.sh', 'run-live.sh', 'run-host.sh', 'README.md')) {
            if (-not (Test-Path -LiteralPath (Join-Path $linux $required))) { throw "missing from the Linux build: $required" }
        }
        & "$env:SystemRoot\System32\tar.exe" -czf $archive -C (Split-Path -Parent $linux) (Split-Path -Leaf $linux)
        if ($LASTEXITCODE -ne 0) { throw "tar failed ($LASTEXITCODE)" }
        "linux build: $linux"
        "linux archive: $archive ($([math]::Round((Get-Item -LiteralPath $archive).Length / 1MB)) MB)"
        "linux files: $((Get-ChildItem -LiteralPath $linux -Recurse -File).Count)"
    }
}
finally {
    Pop-Location
}
