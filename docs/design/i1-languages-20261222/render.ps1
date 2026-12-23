<#
.SYNOPSIS
  Renders every mockup HTML in html/ to a PNG in png/ with headless Microsoft Edge.

.DESCRIPTION
  Every PNG is 2400 x 1350: pages of 1600 x 900 CSS pixels at device scale 1.5 and pages of 2048 x 1152 at 1.17, as each
  page's «canvas» meta says. Uses a throwaway Edge profile under the system temp folder. Compatible with Windows PowerShell 5.1.
#>
param([string]$Only = '*')
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$edge = "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe"
$profile = Join-Path $env:TEMP 'clipper-mockup-edge-languages'
$png = Join-Path $here 'png'
New-Item -ItemType Directory -Force -Path $png | Out-Null
Get-ChildItem -LiteralPath (Join-Path $here 'html') -Filter "$Only.html" | Sort-Object Name | ForEach-Object {
    $out = Join-Path $png ($_.BaseName + '.png')
    if (Test-Path -LiteralPath $out) { Remove-Item -LiteralPath $out }
    $width = 1600; $height = 900
    if ([IO.File]::ReadAllText($_.FullName) -match 'name="canvas" content="(\d+)x(\d+)"') { $width = [int]$Matches[1]; $height = [int]$Matches[2] }
    $scale = (2400 / $width).ToString([Globalization.CultureInfo]::InvariantCulture)
    $url = 'file:///' + ($_.FullName -replace '\\', '/')
    $args = @('--headless=new', '--disable-gpu', '--hide-scrollbars', "--user-data-dir=$profile",
        "--window-size=$width,$height", "--force-device-scale-factor=$scale", '--virtual-time-budget=3000',
        "--screenshot=$out", $url)
    $p = Start-Process -FilePath $edge -ArgumentList $args -PassThru -Wait -WindowStyle Hidden
    $size = if (Test-Path -LiteralPath $out) { (Get-Item -LiteralPath $out).Length } else { 0 }
    "{0} exit={1} bytes={2}" -f $_.BaseName, $p.ExitCode, $size
}
