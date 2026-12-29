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
    # L2 (D141): the web client, type-checked and built into src\CrossVoiceClipper.Web\dist (its packages pinned by its lock).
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
    $webDist = Join-Path $webProject 'dist'
    if (-not $SkipTests) {
        & dotnet run --project tests\CrossVoiceClipper.Tests -c Release --no-build
        if ($LASTEXITCODE -ne 0) { throw "tests failed ($LASTEXITCODE)" }
    }
    # M9.1 (D301): this version's own code and documents, as Build-Release.ps1 packs them, so the assistant can search them here too.
    $source = Join-Path ([System.IO.Path]::GetTempPath()) "clipper-source-$PID.zip"
    & dotnet run --project tests\CrossVoiceClipper.Tests -c Release --no-build -- --pack-source $root $source
    if ($LASTEXITCODE -ne 0) { throw "the source package failed ($LASTEXITCODE)" }
    if (Test-Path -LiteralPath $out) { Remove-Item -LiteralPath $out -Recurse -Force }
    foreach ($project in @('src\CrossVoiceClipper.Host\CrossVoiceClipper.Host.csproj', 'src\CrossVoiceClipper.Desktop\CrossVoiceClipper.Desktop.csproj')) {
        & dotnet publish $project -c Release -r win-x64 --self-contained false -o $out -nologo -v q
        if ($LASTEXITCODE -ne 0) { throw "publish failed for $project ($LASTEXITCODE)" }
    }
    # L2: the web client beside the Host, which serves it from «web», and the shortcut «CrossVoice Clipper en el navegador»: the
    # desktop's program with --web opens it in the default browser (D148 point 1).
    Copy-Item -LiteralPath $webDist -Destination (Join-Path $out 'web') -Recurse
    New-Item -ItemType Directory -Force -Path (Join-Path $out 'source') | Out-Null
    Copy-Item -LiteralPath $source -Destination (Join-Path $out 'source\clipper-source.zip')
    & (Join-Path $root 'tools\release\Copy-VcRuntime.ps1') -Destination (Join-Path $out 'vcruntime')
    $shell = New-Object -ComObject WScript.Shell
    $link = $shell.CreateShortcut((Join-Path $out 'CrossVoice Clipper en el navegador.lnk'))
    $link.TargetPath = Join-Path $out 'CrossVoiceClipper.Desktop.exe'
    $link.Arguments = '--web'
    $link.WorkingDirectory = $out
    $link.IconLocation = (Join-Path $out 'CrossVoiceClipper.Desktop.exe') + ',0'
    $link.Description = 'CrossVoice Clipper'
    $link.Save()
    # I1: every language's catalog beside the program (the «es», «de»… satellite folders).
    $satellites = Get-ChildItem -LiteralPath (Join-Path $root 'src\CrossVoiceClipper.Desktop\Localization') -Filter 'Strings.*.resx' |
        ForEach-Object { ($_.BaseName -replace '^Strings\.', '') + '\CrossVoiceClipper.Desktop.resources.dll' }
    foreach ($required in @($satellites) + @('CrossVoiceClipper.Desktop.exe', 'CrossVoiceClipper.Host.exe', 'e_sqlite3.dll', 'THIRD-PARTY-NOTICES.txt', 'LICENSE', 'NOTICE', 'inference\clipper_inference.py', 'inference\scene_joins.py', 'inference\clip_cuts.py', 'inference\bs_roformer\bs_roformer.py', 'inference\bs_roformer\LICENSE', 'inference\mossformer2_se\mossformer2_se_wrapper.py', 'inference\mossformer2_se\LICENSE', 'web\index.html', 'web\fonts\NotoSans-Regular.ttf', 'source\clipper-source.zip', 'vcruntime\msvcp140.dll', 'vcruntime\vcomp140.dll', 'CrossVoice Clipper en el navegador.lnk')) {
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
        # L2: the web client beside the Linux Host, and its Playwright checks with their pinned packages (no node_modules: the
        # script installs them on the Kubuntu PC).
        Copy-Item -LiteralPath $webDist -Destination (Join-Path $linux 'host\web') -Recurse
        New-Item -ItemType Directory -Force -Path (Join-Path $linux 'host\source') | Out-Null
        Copy-Item -LiteralPath $source -Destination (Join-Path $linux 'host\source\clipper-source.zip')
        # S11.1 (D175, D176): the licenses and the icon of the menu entry that S11.3's package adds.
        foreach ($file in @('LICENSE', 'NOTICE', 'src\CrossVoiceClipper.Desktop\THIRD-PARTY-NOTICES.txt', 'tools\icon\crossvoice-clipper.png')) {
            Copy-Item -LiteralPath (Join-Path $root $file) -Destination $linux
        }
        $checks = Join-Path $linux 'web-checks'
        New-Item -ItemType Directory -Force -Path (Join-Path $checks 'tests') | Out-Null
        foreach ($file in @('package.json', 'package-lock.json', 'playwright.config.ts')) { Copy-Item -LiteralPath (Join-Path $webProject $file) -Destination $checks }
        Get-ChildItem -LiteralPath (Join-Path $webProject 'tests') -File | Copy-Item -Destination (Join-Path $checks 'tests')
        # Two of the checks try the client's own functions (memory, selection).
        Copy-Item -LiteralPath (Join-Path $webProject 'src') -Destination $checks -Recurse
        foreach ($required in @('host\CrossVoiceClipper.Host', 'host\CrossVoiceClipper.Host.dll', 'host\libe_sqlite3.so', 'host\inference\clipper_inference.py', 'host\inference\scene_joins.py', 'host\inference\clip_cuts.py', 'host\inference\bs_roformer\LICENSE', 'host\web\index.html', 'host\source\clipper-source.zip', 'tests\CrossVoiceClipper.Tests', 'tests\Fixtures\linux-archives\ffmpeg-fixture.tar.xz', 'src\inference\clipper_inference.py', 'src\inference\mossformer2_se\LICENSE', 'web-checks\package-lock.json', 'web-checks\tests\clipper.ts', 'web-checks\src\memory.ts', 'run-suite.sh', 'run-live.sh', 'run-host.sh', 'clipper-web.sh', 'run-web-checks.sh', 'README.md', 'LICENSE', 'NOTICE', 'THIRD-PARTY-NOTICES.txt', 'crossvoice-clipper.png')) {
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
    if ($source -and (Test-Path -LiteralPath $source)) { Remove-Item -LiteralPath $source -Force }
    Pop-Location
}
