<#
.SYNOPSIS
  Renders every social preview HTML in html/ to a PNG in png/ with headless Microsoft Edge.

.DESCRIPTION
  1280 x 640 pixels at device scale 1, the size GitHub recommends (PNG under 1 MB). Uses a throwaway
  Edge profile under the system temp folder. Compatible with Windows PowerShell 5.1.
#>
param([string]$Only = '*')
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$edge = "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe"
$profileDir = Join-Path $env:TEMP 'clipper-mockup-edge-social'
$png = Join-Path $here 'png'
New-Item -ItemType Directory -Force -Path $png | Out-Null
Get-ChildItem -LiteralPath (Join-Path $here 'html') -Filter "$Only.html" | Sort-Object Name | ForEach-Object {
    $out = Join-Path $png ($_.BaseName + '.png')
    if (Test-Path -LiteralPath $out) { Remove-Item -LiteralPath $out }
    $url = 'file:///' + ($_.FullName -replace '\\', '/')
    $edgeArgs = @('--headless=new', '--disable-gpu', '--hide-scrollbars', "--user-data-dir=$profileDir",
        '--window-size=1280,640', '--force-device-scale-factor=1', '--virtual-time-budget=3000',
        "--screenshot=$out", $url)
    $p = Start-Process -FilePath $edge -ArgumentList $edgeArgs -PassThru -Wait -WindowStyle Hidden
    $size = if (Test-Path -LiteralPath $out) { (Get-Item -LiteralPath $out).Length } else { 0 }
    "{0} exit={1} bytes={2}" -f $_.BaseName, $p.ExitCode, $size
}
