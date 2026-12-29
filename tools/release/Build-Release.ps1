<#
.SYNOPSIS
  Builds CrossVoice Clipper's releases: the Windows installer (S11.2, D174), the Desktop and the Host published self-contained for
  win-x64 into one folder and the Inno Setup 6 setup made from it, and the Linux package (S11.3, D143), the Host published
  self-contained for linux-x64 with install.sh and uninstall.sh, each with its SHA-256.

.DESCRIPTION
  Output: artifacts\release\<Version>\ (ignored by Git):
    app\                                          the published program (what the setup installs)
    CrossVoiceClipper-<Version>-windows-x64-setup.exe
    CrossVoiceClipper-<Version>-windows-x64-setup.exe.sha256   («<hash>  <file>», as sha256sum writes it)
    linux\crossvoice-clipper-<Version>-linux-x64\               the Linux package's folder (what the archive holds)
    crossvoice-clipper-<Version>-linux-x64.tar.gz              written by build_linux_tar.py, with its execute bits
    crossvoice-clipper-<Version>-linux-x64.tar.gz.sha256
  The suite runs first unless -SkipTests. -TestBuild compiles the setup under the tests' own name and AppId («CrossVoice Clipper
  Test», see clipper.iss), so Test-Installer.ps1 never meets a real install. -AppDir compiles an already published folder (for
  example an older version's) instead of publishing this tree, and leaves Linux out. -SkipWindows and -SkipLinux leave one out.
  -Sign real|test (S11.4, D189) signs the Windows program before the setup is compiled: every PE file of app\ that carries no
  signature (Clipper's own and unsigned third-party ones; Microsoft's are already signed) in one Sign-Files.ps1 call, then the setup
  and its uninstaller through Inno Setup's SignTool. real needs -Thumbprint (the Certum certificate in SimplySign, logged in);
  test uses the throwaway PFX of New-TestCertificate.ps1 (-Pfx, default .local\publish\test-cert\test.pfx).
  Needs Inno Setup 6 (ISCC.exe), per user or per machine, for Windows, and Python 3 for the Linux archive.
  Compatible with Windows PowerShell 5.1.

.EXAMPLE
  powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\release\Build-Release.ps1
#>
param(
    [string]$Version,
    [switch]$SkipTests,
    [switch]$TestBuild,
    [string]$AppDir,
    [string]$OutputRoot,
    [switch]$SkipWindows,
    [switch]$SkipLinux,
    [ValidateSet('', 'real', 'test')][string]$Sign = '',
    [string]$Thumbprint,
    [string]$Pfx
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
if (-not $Version) {
    $Version = ([xml](Get-Content -LiteralPath (Join-Path $root 'Directory.Build.props') -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
}
if ($Version -notmatch '^\d+\.\d+\.\d+(-[0-9A-Za-z.]+)?$') { throw "not a version: $Version" }
if (-not $OutputRoot) { $OutputRoot = Join-Path $root 'artifacts\release' }
# Absolute, since Inno Setup reads OutputDir relative to clipper.iss.
if (-not [System.IO.Path]::IsPathRooted($OutputRoot)) { $OutputRoot = [System.IO.Path]::GetFullPath((Join-Path (Get-Location).Path $OutputRoot)) }
$out = Join-Path $OutputRoot $Version

if ($AppDir) { $SkipLinux = $true }
if ($Sign -eq 'real' -and $Thumbprint -notmatch '^[0-9A-Fa-f]{40}$') { throw '-Sign real needs the certificate''s SHA-1 thumbprint (-Thumbprint, 40 hex digits)' }
$iscc = @(
    (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'),
    (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'),
    (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe')
) | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $iscc -and -not $SkipWindows) { throw 'Inno Setup 6 is not installed (winget install --id JRSoftware.InnoSetup --scope user)' }

Push-Location $root
try {
    # I1 (D287): a release never ships a language as complete with a text missing, stale or unchecked.
    & python -I (Join-Path $root 'tools\localization\catalog.py') validate --release
    if ($LASTEXITCODE -ne 0) { throw 'a language''s catalog is not complete: run tools\localization\catalog.py export-work for it' }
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
        # M9.1 (D301): this version's own code and documents, which the assistant searches without a network: only what Git tracks and
        # SourceBook lets in, and the pack fails if one of my notes gets in.
        $source = Join-Path $out 'clipper-source.zip'
        & dotnet run --project tests\CrossVoiceClipper.Tests -c Release --no-build -- --pack-source $root $source
        if ($LASTEXITCODE -ne 0) { throw "the source package failed ($LASTEXITCODE)" }
        if (-not $SkipLinux) {
            # S11.3 (D143, D184-D186): the Linux package. The Host self-contained for linux-x64 with the web client beside it, the
            # scripts and the README with Linux line ends, the licenses and the menu entry's icon, and VERSION for install.sh.
            $package = "crossvoice-clipper-$Version-linux-x64"
            $linux = Join-Path $out "linux\$package"
            $archive = Join-Path $out "$package.tar.gz"
            foreach ($old in @((Join-Path $out 'linux'), $archive)) { if (Test-Path -LiteralPath $old) { Remove-Item -LiteralPath $old -Recurse -Force } }
            & dotnet publish src\CrossVoiceClipper.Host\CrossVoiceClipper.Host.csproj -c Release -r linux-x64 --self-contained true -o (Join-Path $linux 'host') -nologo -v q "-p:Version=$Version" -p:DebugType=None -p:DebugSymbols=false
            if ($LASTEXITCODE -ne 0) { throw "Linux publish failed ($LASTEXITCODE)" }
            Copy-Item -LiteralPath (Join-Path $webProject 'dist') -Destination (Join-Path $linux 'host\web') -Recurse
            New-Item -ItemType Directory -Force -Path (Join-Path $linux 'host\source') | Out-Null
            Copy-Item -LiteralPath $source -Destination (Join-Path $linux 'host\source')
            Get-ChildItem -LiteralPath $linux -Recurse -Filter '*.pdb' | Remove-Item -Force
            Get-ChildItem -LiteralPath (Join-Path $linux 'host\inference') -Recurse -Directory -Filter '__pycache__' | Remove-Item -Recurse -Force
            $utf8 = New-Object System.Text.UTF8Encoding($false)
            foreach ($file in Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'linux') -File) {
                [System.IO.File]::WriteAllText((Join-Path $linux $file.Name), ([System.IO.File]::ReadAllText($file.FullName) -replace "`r`n", "`n"), $utf8)
            }
            [System.IO.File]::WriteAllText((Join-Path $linux 'VERSION'), "$Version`n", $utf8)
            foreach ($file in @('LICENSE', 'NOTICE', 'src\CrossVoiceClipper.Desktop\THIRD-PARTY-NOTICES.txt', 'tools\icon\crossvoice-clipper.png')) {
                Copy-Item -LiteralPath (Join-Path $root $file) -Destination $linux
            }
            foreach ($required in @('install.sh', 'uninstall.sh', 'README.txt', 'VERSION', 'LICENSE', 'NOTICE', 'THIRD-PARTY-NOTICES.txt', 'crossvoice-clipper.png', 'host\CrossVoiceClipper.Host', 'host\libe_sqlite3.so', 'host\inference\clipper_inference.py', 'host\inference\scene_joins.py', 'host\inference\clip_cuts.py', 'host\inference\bs_roformer\LICENSE', 'host\inference\mossformer2_se\LICENSE', 'host\web\index.html', 'host\source\clipper-source.zip')) {
                if (-not (Test-Path -LiteralPath (Join-Path $linux $required))) { throw "missing from the Linux package: $required" }
            }
            $mtime = & git -C $root log -1 --format=%ct
            if ($LASTEXITCODE -ne 0 -or -not $mtime) { $mtime = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds() }
            & python (Join-Path $PSScriptRoot 'build_linux_tar.py') $linux $archive $mtime
            if ($LASTEXITCODE -ne 0) { throw "the Linux archive failed ($LASTEXITCODE)" }
            $hash = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant()
            [System.IO.File]::WriteAllText("$archive.sha256", "$hash  $package.tar.gz`n", $utf8)
            "linux package: $linux ($([math]::Round(((Get-ChildItem -LiteralPath $linux -Recurse -File | Measure-Object Length -Sum).Sum) / 1MB)) MB, $((Get-ChildItem -LiteralPath $linux -Recurse -File).Count) files)"
            "linux archive: $archive ($([math]::Round((Get-Item -LiteralPath $archive).Length / 1MB, 1)) MB)"
            "linux sha256: $hash"
        }
        if ($SkipWindows) { return }
        $AppDir = Join-Path $out 'app'
        if (Test-Path -LiteralPath $AppDir) { Remove-Item -LiteralPath $AppDir -Recurse -Force }
        # Self-contained (D174): one .NET runtime beside both programs, nothing to install first.
        foreach ($project in @('src\CrossVoiceClipper.Host\CrossVoiceClipper.Host.csproj', 'src\CrossVoiceClipper.Desktop\CrossVoiceClipper.Desktop.csproj')) {
            & dotnet publish $project -c Release -r win-x64 --self-contained true -o $AppDir -nologo -v q "-p:Version=$Version" -p:DebugType=None -p:DebugSymbols=false
            if ($LASTEXITCODE -ne 0) { throw "publish failed for $project ($LASTEXITCODE)" }
        }
        Copy-Item -LiteralPath (Join-Path $webProject 'dist') -Destination (Join-Path $AppDir 'web') -Recurse
        New-Item -ItemType Directory -Force -Path (Join-Path $AppDir 'source') | Out-Null
        Copy-Item -LiteralPath $source -Destination (Join-Path $AppDir 'source')
        & (Join-Path $PSScriptRoot 'Copy-VcRuntime.ps1') -Destination (Join-Path $AppDir 'vcruntime')
        Get-ChildItem -LiteralPath $AppDir -Recurse -Filter '*.pdb' | Remove-Item -Force
        Get-ChildItem -LiteralPath (Join-Path $AppDir 'inference') -Recurse -Directory -Filter '__pycache__' | Remove-Item -Recurse -Force
    }
    $AppDir = (Resolve-Path -LiteralPath $AppDir).Path
    # I1: every language's catalog beside the program (the «es», «de»… satellite folders).
    $satellites = Get-ChildItem -LiteralPath (Join-Path $root 'src\CrossVoiceClipper.Desktop\Localization') -Filter 'Strings.*.resx' |
        ForEach-Object { ($_.BaseName -replace '^Strings\.', '') + '\CrossVoiceClipper.Desktop.resources.dll' }
    foreach ($required in @($satellites) + @('CrossVoiceClipper.Desktop.exe', 'CrossVoiceClipper.Host.exe', 'e_sqlite3.dll', 'THIRD-PARTY-NOTICES.txt', 'LICENSE', 'NOTICE', 'inference\clipper_inference.py', 'inference\scene_joins.py', 'inference\clip_cuts.py', 'inference\bs_roformer\LICENSE', 'inference\mossformer2_se\LICENSE', 'web\index.html', 'source\clipper-source.zip', 'vcruntime\msvcp140.dll', 'vcruntime\vcomp140.dll')) {
        if (-not (Test-Path -LiteralPath (Join-Path $AppDir $required))) { throw "missing from the program: $required" }
    }

    $defines = @("/DAppVersion=$Version", "/DSourceDir=$AppDir", "/DOutputDir=$out")
    if ($TestBuild) { $defines += '/DTestBuild=1' }
    if ($Sign) {
        # D189: the program's unsigned PE files in one call, then Inno Setup signs the uninstaller and the setup with the same identity.
        if ($Sign -eq 'test' -and -not $Pfx) { $Pfx = Join-Path $root '.local\publish\test-cert\test.pfx' }
        $unsigned = @(Get-ChildItem -LiteralPath $AppDir -Recurse -File -Include '*.exe', '*.dll' |
            Where-Object { (Get-AuthenticodeSignature -LiteralPath $_.FullName).Status -eq 'NotSigned' } | ForEach-Object { $_.FullName })
        "unsigned PE files in the program: $($unsigned.Count)"
        if ($unsigned.Count) {
            & (Join-Path $PSScriptRoot 'Sign-Files.ps1') -Mode $Sign -Files $unsigned -Thumbprint $Thumbprint -Pfx $Pfx
        }
        $left = @(Get-ChildItem -LiteralPath $AppDir -Recurse -File -Include '*.exe', '*.dll' |
            Where-Object { (Get-AuthenticodeSignature -LiteralPath $_.FullName).Status -eq 'NotSigned' })
        if ($left.Count) { throw "still unsigned in the program: $($left.Count) files" }
        $signScript = (Join-Path $PSScriptRoot 'Sign-Files.ps1')
        $signArgs = if ($Sign -eq 'real') { "-Thumbprint $Thumbprint" } else { "-Pfx `$q$((Resolve-Path -LiteralPath $Pfx).Path)`$q" }
        $defines += '/DSigned=1'
        $defines += "/Sclipper=powershell.exe -NoProfile -ExecutionPolicy Bypass -File `$q$signScript`$q -Mode $Sign $signArgs -Files `$f"
    }
    & $iscc /Q @defines (Join-Path $PSScriptRoot 'clipper.iss')
    if ($LASTEXITCODE -ne 0) { throw "ISCC failed ($LASTEXITCODE)" }
    $name = if ($TestBuild) { "CrossVoiceClipperTest-$Version-windows-x64-setup.exe" } else { "CrossVoiceClipper-$Version-windows-x64-setup.exe" }
    $setup = Join-Path $out $name
    $hash = (Get-FileHash -LiteralPath $setup -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($Sign) {
        $signature = Get-AuthenticodeSignature -LiteralPath $setup
        if (-not $signature.SignerCertificate) { throw "the setup is not signed ($($signature.Status))" }
        "setup signed by: $($signature.SignerCertificate.Subject) ($($signature.Status))"
    }
    [System.IO.File]::WriteAllText("$setup.sha256", "$hash  $name`n", (New-Object System.Text.UTF8Encoding($false)))
    "program: $AppDir ($([math]::Round(((Get-ChildItem -LiteralPath $AppDir -Recurse -File | Measure-Object Length -Sum).Sum) / 1MB)) MB, $((Get-ChildItem -LiteralPath $AppDir -Recurse -File).Count) files)"
    "setup: $setup ($([math]::Round((Get-Item -LiteralPath $setup).Length / 1MB, 1)) MB)"
    "sha256: $hash"
}
finally {
    Pop-Location
}
