<#
.SYNOPSIS
  Renders every HTML file of a folder to a PNG of 2400 x 1350 (2048 x 1152 CSS pixels), as the mockups are, with headless Microsoft Edge.
#>
param([Parameter(Mandatory = $true)][string]$In, [Parameter(Mandatory = $true)][string]$Out)
$ErrorActionPreference = 'Stop'
$edge = "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe"
New-Item -ItemType Directory -Force -Path $Out | Out-Null
foreach ($file in Get-ChildItem -LiteralPath $In -Filter '*.html' | Sort-Object Name) {
    $png = Join-Path $Out ($file.BaseName + '.png')
    if (Test-Path -LiteralPath $png) { Remove-Item -LiteralPath $png }
    $url = 'file:///' + ($file.FullName -replace '\\', '/')
    $options = @('--headless=new', '--disable-gpu', '--hide-scrollbars', "--user-data-dir=$(Join-Path $env:TEMP 'clipper-images-edge')",
        '--window-size=2048,1152', '--force-device-scale-factor=1.171875', '--virtual-time-budget=3000', "--screenshot=$png", $url)
    Start-Process -FilePath $edge -ArgumentList $options -Wait -WindowStyle Hidden
    "{0} bytes={1}" -f $file.BaseName, (Get-Item -LiteralPath $png).Length
}
