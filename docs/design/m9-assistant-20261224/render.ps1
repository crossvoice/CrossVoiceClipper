<#
.SYNOPSIS
  Renders every mockup HTML in html/ to a PNG in png/ with headless Microsoft Edge.

.DESCRIPTION
  2048 x 1152 CSS pixels at device scale 1.17 (2400 x 1350 PNG); the setting (254), as M1's sheets, 1600 x 900 at 1.5, four at a time, each with its own throwaway Edge
  profile under the system temp folder. Compatible with Windows PowerShell 5.1.
#>
param([string]$Only = '*')
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$edge = "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe"
$png = Join-Path $here 'png'
New-Item -ItemType Directory -Force -Path $png | Out-Null
$files = @(Get-ChildItem -LiteralPath (Join-Path $here 'html') -Filter "$Only.html" | Sort-Object Name)
for ($at = 0; $at -lt $files.Count; $at += 4) {
    $running = foreach ($slot in 0..3) {
        if ($at + $slot -ge $files.Count) { continue }
        $file = $files[$at + $slot]
        $out = Join-Path $png ($file.BaseName + '.png')
        if (Test-Path -LiteralPath $out) { Remove-Item -LiteralPath $out }
        $url = 'file:///' + ($file.FullName -replace '\\', '/')
        $options = @('--headless=new', '--disable-gpu', '--hide-scrollbars', "--user-data-dir=$(Join-Path $env:TEMP "clipper-mockup-edge-m9-$slot")",
            $(if ($file.Name -like '254-*') { '--window-size=1600,900' } else { '--window-size=2048,1152' }), $(if ($file.Name -like '254-*') { '--force-device-scale-factor=1.5' } else { '--force-device-scale-factor=1.171875' }), '--virtual-time-budget=3000', "--screenshot=$out", $url)
        [pscustomobject]@{ Name = $file.BaseName; Out = $out; Process = Start-Process -FilePath $edge -ArgumentList $options -PassThru -WindowStyle Hidden }
    }
    foreach ($r in $running) {
        $r.Process.WaitForExit()
        $size = if (Test-Path -LiteralPath $r.Out) { (Get-Item -LiteralPath $r.Out).Length } else { 0 }
        "{0} bytes={1}" -f $r.Name, $size
    }
}
