<#
.SYNOPSIS
  Checks the Windows installer by script, silently (S11.2): install, update over an older version while a browser version's Host runs from the install, uninstall
  keeping and removing the data, and the desktop shortcuts, with a temporary install folder, data folder and library.

.DESCRIPTION
  Both setups must be test builds (Build-Release.ps1 -TestBuild): «CrossVoice Clipper Test» with its own AppId, so nothing here ever
  meets a real install. Every setup runs with /VERYSILENT /SUPPRESSMSGBOXES; no window opens and Clipper is never started by the setup.
  The Start menu entries are the real per-user ones under the test's name, removed by the uninstalls; the desktop shortcuts are made
  only in the last step, for a few seconds. Not covered: a Desktop window closing (it would open one on the desktop) and Clipper's
  uninstall window (/CLIPPERUI), which needs a person. A Host from another folder (-ForeignHost, e.g. a candidate) runs throughout and must
  survive every step. The log goes to -Log. Compatible with Windows PowerShell 5.1.

.EXAMPLE
  powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\release\Test-Installer.ps1 -OldSetup <0.20.0 test setup> -NewSetup <0.21.0 test setup>
#>
param(
    [Parameter(Mandatory)] [string]$OldSetup,
    [Parameter(Mandatory)] [string]$NewSetup,
    [string]$OldVersion = '0.20.0',
    [string]$NewVersion = '0.21.0',
    [string]$ForeignHost,
    [string]$Log
)
$ErrorActionPreference = 'Stop'
$name = 'CrossVoice Clipper Test'
$key = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\{6821DCAD-1E58-4B86-A0DE-D49FF912B4FF}_is1'
$work = Join-Path $env:TEMP ('clipper-installer-test-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
$install = Join-Path $work 'install'
$data = Join-Path $work 'data'
$library = Join-Path $work 'library'
$foreignData = Join-Path $work 'foreign-data'
$programs = [Environment]::GetFolderPath('Programs')
$desktop = [Environment]::GetFolderPath('DesktopDirectory')
$webNames = @("$name en el navegador", "$name in the browser")
$results = New-Object System.Collections.Generic.List[string]
$failures = 0

function Note([string]$text) { $results.Add($text); Write-Host $text }
function Check([bool]$ok, [string]$what) {
    if ($ok) { Note "  pass  $what" } else { $script:failures++; Note "  FAIL  $what" }
}
function Run-Setup([string]$exe, [string[]]$arguments, [string]$label) {
    $logFile = Join-Path $work "$label.log"
    $p = Start-Process -FilePath $exe -ArgumentList (@('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', "/LOG=`"$logFile`"") + $arguments) -PassThru -Wait
    Note "  $label exit=$($p.ExitCode)"
    return $p.ExitCode
}
function Run-Uninstall([string[]]$arguments, [string]$label) {
    $uninstaller = Join-Path $install 'unins000.exe'
    $logFile = Join-Path $work "$label.log"
    # The uninstaller copies itself to the temp folder and runs from there; wait until it has removed the program.
    $p = Start-Process -FilePath $uninstaller -ArgumentList (@('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', "/LOG=`"$logFile`"") + $arguments) -PassThru -Wait
    $deadline = (Get-Date).AddSeconds(90)
    while ((Test-Path -LiteralPath $uninstaller) -or (Test-Path -LiteralPath $key)) {
        if ((Get-Date) -gt $deadline) { break }
        Start-Sleep -Milliseconds 500
    }
    Start-Sleep -Seconds 2
    Note "  $label exit=$($p.ExitCode)"
}
function Shortcut([string]$path) {
    if (-not (Test-Path -LiteralPath $path)) { return $null }
    return (New-Object -ComObject WScript.Shell).CreateShortcut($path)
}
function Web-Link([string]$folder) {
    foreach ($n in $webNames) { $p = Join-Path $folder "$n.lnk"; if (Test-Path -LiteralPath $p) { return $p } }
    return $null
}
function Start-Host([string]$exe, [string]$dataFolder, [hashtable]$environment) {
    $info = New-Object System.Diagnostics.ProcessStartInfo $exe
    $info.Arguments = "--web --data `"$dataFolder`""
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    $info.RedirectStandardOutput = $true
    $info.WorkingDirectory = Split-Path -Parent $exe
    if ($environment) { foreach ($k in $environment.Keys) { $info.EnvironmentVariables[$k] = $environment[$k] } }
    $process = [System.Diagnostics.Process]::Start($info)
    $line = $null
    $task = $process.StandardOutput.ReadLineAsync()
    if ($task.Wait(45000)) { $line = $task.Result }
    return @{ Process = $process; Line = $line }
}
function Tree-Hash([string]$folder, [string[]]$skip) {
    $items = Get-ChildItem -LiteralPath $folder -Recurse -File | Where-Object { $rel = $_.FullName.Substring($folder.Length + 1); -not ($skip | Where-Object { $rel -like $_ }) } |
        Sort-Object FullName | ForEach-Object { $_.FullName.Substring($folder.Length + 1) + '=' + (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash }
    return ($items -join "`n")
}
function Leftovers() {
    $left = @()
    foreach ($folder in @($programs, $desktop)) {
        foreach ($n in @($name) + $webNames) { $p = Join-Path $folder "$n.lnk"; if (Test-Path -LiteralPath $p) { $left += $p } }
    }
    if (Test-Path -LiteralPath $key) { $left += $key }
    return $left
}

if (Test-Path -LiteralPath $key) { throw "a test install already exists ($key); uninstall it first" }
New-Item -ItemType Directory -Force -Path $work, $library | Out-Null
$env:CROSSVOICE_CLIPPER_DATA = $data
Note "S11.2 installer check $(Get-Date -Format s)"
Note "work: $work"
Note "old: $OldSetup ($((Get-FileHash -LiteralPath $OldSetup -Algorithm SHA256).Hash))"
Note "new: $NewSetup ($((Get-FileHash -LiteralPath $NewSetup -Algorithm SHA256).Hash))"
$foreign = $null
try {
    if ($ForeignHost) {
        # With no browser a Host ends by itself in a minute, and on a busy PC the steps take longer than that.
        $foreign = Start-Host $ForeignHost $foreignData @{ CROSSVOICE_CLIPPER_IDLE_SECONDS = '3600' }
        Note "foreign Host from $(Split-Path -Parent $ForeignHost): pid $($foreign.Process.Id), $($foreign.Line)"
    }

    Note "1. Install $OldVersion (both ways, no desktop shortcuts, in English)"
    Run-Setup $OldSetup @("/DIR=`"$install`"", '/MODE=both', '/NODESKTOP', '/LANG=en') 'install-old' | Out-Null
    $desktopExe = Join-Path $install 'CrossVoiceClipper.Desktop.exe'
    Check ((Test-Path -LiteralPath $desktopExe) -and (Test-Path -LiteralPath (Join-Path $install 'CrossVoiceClipper.Host.exe'))) 'both programs installed'
    Check ((Get-Item -LiteralPath $desktopExe).VersionInfo.ProductVersion -like "$OldVersion*") "the Desktop is $OldVersion"
    foreach ($f in 'LICENSE', 'NOTICE', 'THIRD-PARTY-NOTICES.txt', 'web\index.html', 'inference\clipper_inference.py', 'hostfxr.dll', 'coreclr.dll') {
        Check (Test-Path -LiteralPath (Join-Path $install $f)) "installed: $f"
    }
    Check (-not (Get-ChildItem -LiteralPath $install -Recurse -Filter '*.pdb')) 'no .pdb files'
    $config = Get-Content -LiteralPath (Join-Path $install 'CrossVoiceClipper.Host.runtimeconfig.json') -Raw
    Check ($config -match 'includedFrameworks') 'the Host is self-contained (runtimeconfig lists included frameworks)'
    $app = Shortcut (Join-Path $programs "$name.lnk")
    Check ($app -and $app.TargetPath -eq $desktopExe -and $app.Arguments -eq '') 'Start menu: the desktop app'
    $web = Web-Link $programs
    $webLink = if ($web) { Shortcut $web } else { $null }
    Check ($webLink -and $webLink.TargetPath -eq $desktopExe -and $webLink.Arguments -eq '--web') "Start menu: the browser version ($(Split-Path -Leaf "$web"))"
    # No icon of its own («,0») means the shell shows the target's: the exe's icon (111 A).
    Check ($webLink -and ($webLink.IconLocation -like "$desktopExe*" -or $webLink.IconLocation -eq ',0')) "the browser shortcut shows the exe icon ($($webLink.IconLocation))"
    Check (-not (Test-Path -LiteralPath (Join-Path $desktop "$name.lnk"))) 'no desktop shortcut with /NODESKTOP'
    $entry = Get-ItemProperty -LiteralPath $key
    Check ($entry.'Inno Setup: App Path' -eq $install) 'uninstall entry under HKCU with the install folder'
    Check ($entry.UninstallString -like '*unins000.exe" /SILENT /CLIPPERUI') "Windows' Uninstall runs Clipper's confirmation ($($entry.UninstallString))"

    Note "2. The installed Host starts with no .NET reachable, on the temporary data folder"
    $empty = Join-Path $work 'no-dotnet'
    New-Item -ItemType Directory -Force -Path $empty | Out-Null
    $hostRun = Start-Host (Join-Path $install 'CrossVoiceClipper.Host.exe') $data @{ DOTNET_ROOT = $empty; 'DOTNET_ROOT(x86)' = $empty; DOTNET_MULTILEVEL_LOOKUP = '0'; PATH = "$env:SystemRoot\System32;$env:SystemRoot" }
    Check ($hostRun.Line -match '"launch"') "the Host answered: $($hostRun.Line)"
    Check (Test-Path -LiteralPath (Join-Path $data 'clipper.db')) 'the data folder has its database'

    Note "3. Seed the data folder and the library"
    New-Item -ItemType Directory -Force -Path (Join-Path $data 'My library') | Out-Null
    [System.IO.File]::WriteAllText((Join-Path $data 'My library\clip.txt'), 'a library inside the data folder')
    New-Item -ItemType Directory -Force -Path (Join-Path $data 'models\engine') | Out-Null
    [System.IO.File]::WriteAllText((Join-Path $data 'models\engine\marker.bin'), 'engine')
    New-Item -ItemType Directory -Force -Path (Join-Path $library 'Project\clips') | Out-Null
    [System.IO.File]::WriteAllText((Join-Path $library 'Project\clips\Mando_greeting1_hello.wav'), 'audio')
    [System.IO.File]::WriteAllText((Join-Path $library 'Project\clipper-project.db'), 'project')
    $libraryBefore = Tree-Hash $library @()
    $dataBefore = Tree-Hash $data @('diagnostics\*', 'clipper.db*', 'host.*')

    Note "4. Update to $NewVersion while the installed Host runs"
    # D179: Clipper keeps the installed copy's language equal to its saved one (InstalledCopy, from the real install's folder only);
    # here the test writes the value a Spanish Clipper would, and the update must speak Spanish: its browser shortcut's name says so.
    $languageBefore = (Get-ItemProperty -LiteralPath $key).'Inno Setup: Language'
    Check ($languageBefore -eq 'en') "the first install spoke English (/LANG=en), so the update's language is Clipper's ($languageBefore)"
    Set-ItemProperty -LiteralPath $key -Name 'Inno Setup: Language' -Value 'es'
    $code = Run-Setup $NewSetup @() 'update'
    Check ($code -eq 0) 'the update succeeded'
    Check ($hostRun.Process.WaitForExit(5000)) 'the running Host from the install folder was closed'
    if ($foreign) { Check (-not $foreign.Process.HasExited) 'the Host from another folder still runs' }
    Check ((Get-Item -LiteralPath $desktopExe).VersionInfo.ProductVersion -like "$NewVersion*") "the Desktop is $NewVersion"
    foreach ($f in 'inference\scene_joins.py', 'inference\clip_cuts.py', 'inference\bs_roformer\LICENSE', 'source\clipper-source.zip') { Check (Test-Path -LiteralPath (Join-Path $install $f)) "installed by the update: $f" }
    # S11.4 (D189): a signed setup installs a signed uninstaller and signed programs, all by the setup's own signer.
    $setupSigner = (Get-AuthenticodeSignature -LiteralPath $NewSetup).SignerCertificate
    if ($setupSigner) {
        foreach ($f in @('unins000.exe', 'CrossVoiceClipper.Desktop.exe', 'CrossVoiceClipper.Host.exe', 'CrossVoiceClipper.Engine.dll', 'e_sqlite3.dll')) {
            $signer = (Get-AuthenticodeSignature -LiteralPath (Join-Path $install $f)).SignerCertificate
            Check ($signer -and $signer.Thumbprint -eq $setupSigner.Thumbprint) "signed by the setup's signer: $f"
        }
    }
    Check ((Shortcut (Join-Path $programs "$name.lnk")) -ne $null -and (Web-Link $programs) -ne $null) 'the previous choice (both ways) is kept'
    Check ((Test-Path -LiteralPath (Join-Path $programs "$name en el navegador.lnk")) -and -not (Test-Path -LiteralPath (Join-Path $programs "$name in the browser.lnk"))) "the update spoke Clipper's saved language, Spanish (the first install's was $languageBefore)"
    Check (-not (Test-Path -LiteralPath (Join-Path $desktop "$name.lnk"))) 'still no desktop shortcut'
    Check ((Tree-Hash $library @()) -eq $libraryBefore) 'the library is unchanged'
    Check ((Tree-Hash $data @('diagnostics\*', 'clipper.db*', 'host.*')) -eq $dataBefore) 'the data folder is unchanged (beyond what the running Host writes)'
    Check (Test-Path -LiteralPath (Join-Path $data 'clipper.db')) 'the database is still there'
    $updateLog = Get-Content -LiteralPath (Join-Path $work 'update.log') -Raw
    Check ($updateLog -match 'Clipper closed') 'the update log says it closed Clipper'

    Note "5. Uninstall, silent, keeping the data"
    Run-Uninstall @() 'uninstall-keep'
    Check (-not (Test-Path -LiteralPath $install)) 'the program folder is gone'
    Check (-not (Test-Path -LiteralPath $key)) 'the uninstall entry is gone'
    Check ((Shortcut (Join-Path $programs "$name.lnk")) -eq $null -and (Web-Link $programs) -eq $null) 'the Start menu entries are gone'
    Check ((Tree-Hash $library @()) -eq $libraryBefore) 'the library is unchanged'
    Check ((Test-Path -LiteralPath (Join-Path $data 'clipper.db')) -and (Test-Path -LiteralPath (Join-Path $data 'models\engine\marker.bin'))) 'the data folder is kept'
    if ($foreign) { Check (-not $foreign.Process.HasExited) 'the Host from another folder still runs' }

    Note "5b. A folder without Clipper's database is never emptied, even with /REMOVEDATA"
    $notData = Join-Path $work 'not-clipper'
    New-Item -ItemType Directory -Force -Path (Join-Path $notData 'models'), (Join-Path $notData 'work') | Out-Null
    [System.IO.File]::WriteAllText((Join-Path $notData 'models\mine.txt'), 'the user''s own folder')
    Run-Setup $NewSetup @("/DIR=`"$install`"", '/MODE=app', '/NODESKTOP') 'install-notdata' | Out-Null
    $env:CROSSVOICE_CLIPPER_DATA = $notData
    Run-Uninstall @('/REMOVEDATA') 'uninstall-notdata'
    $env:CROSSVOICE_CLIPPER_DATA = $data
    Check ((Test-Path -LiteralPath (Join-Path $notData 'models\mine.txt')) -and (Test-Path -LiteralPath (Join-Path $notData 'work'))) 'nothing removed where there is no clipper.db'
    Check (-not (Test-Path -LiteralPath $install)) 'the program folder is gone'

    Note "6. Install $NewVersion in the browser only, then uninstall removing the data"
    Run-Setup $NewSetup @("/DIR=`"$install`"", '/MODE=web', '/NODESKTOP') 'install-web' | Out-Null
    Check ((Shortcut (Join-Path $programs "$name.lnk")) -eq $null) 'no desktop-app entry with «En el navegador»'
    $web = Web-Link $programs
    Check ($web -ne $null -and (Shortcut $web).Arguments -eq '--web') 'the browser entry in the Start menu'
    Run-Uninstall @('/REMOVEDATA') 'uninstall-remove'
    Check (-not (Test-Path -LiteralPath $install)) 'the program folder is gone'
    foreach ($f in 'clipper.db', 'models', 'diagnostics', 'host.lock', 'host.json') { Check (-not (Test-Path -LiteralPath (Join-Path $data $f))) "data removed: $f" }
    Check (Test-Path -LiteralPath (Join-Path $data 'My library\clip.txt')) 'a folder the user placed inside the data folder stays'
    Check ((Tree-Hash $library @()) -eq $libraryBefore) 'the library is unchanged'
    if ($foreign) { Check (-not $foreign.Process.HasExited) 'the Host from another folder still runs' }

    Note "7. The desktop shortcuts (made and removed within seconds)"
    Run-Setup $NewSetup @("/DIR=`"$install`"", '/MODE=both') 'install-desktop' | Out-Null
    $d1 = Shortcut (Join-Path $desktop "$name.lnk")
    $d2 = Web-Link $desktop
    Check ($d1 -ne $null -and $d1.TargetPath -eq $desktopExe) 'desktop: the desktop app'
    Check ($d2 -ne $null -and (Shortcut $d2).Arguments -eq '--web') 'desktop: the browser version'
    Run-Uninstall @() 'uninstall-desktop'
    Check ((Shortcut (Join-Path $desktop "$name.lnk")) -eq $null -and (Web-Link $desktop) -eq $null) 'the desktop shortcuts are gone'
}
finally {
    if ($foreign -and -not $foreign.Process.HasExited) { $foreign.Process.Kill(); $foreign.Process.WaitForExit(5000) | Out-Null }
    $left = Leftovers
    if ($left) { $failures++; Note "  FAIL  left behind: $($left -join ', ')" } else { Note '  pass  nothing of the test install is left' }
    Note "result: $(if ($failures -eq 0) { 'all passed' } else { "$failures failed" })"
    if ($Log) {
        New-Item -ItemType Directory -Force -Path (Split-Path -Parent $Log) | Out-Null
        [System.IO.File]::WriteAllText($Log, ($results -join "`r`n") + "`r`n", (New-Object System.Text.UTF8Encoding($false)))
    }
}
if ($failures -gt 0) { exit 1 }
