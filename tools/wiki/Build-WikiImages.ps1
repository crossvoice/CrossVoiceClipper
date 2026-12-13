<#
.SYNOPSIS
  Builds the wiki's screenshots and demo animations from the web client's real screens.

.DESCRIPTION
  The screens come from the web checks run with a large window:
    $env:CLIPPER_SHOT_SIZE = '1920x1200'; $env:CLIPPER_EVIDENCE = '<folder>'; npx playwright test   (in src/CrossVoiceClipper.Web)
  which leaves <folder>\screens\<name>-en.png and -es.png. wiki-images.json says which screens become images (1280 px wide,
  optionally cut at a height so nothing below shows) and which become animations: one screen per step, 960 px wide, with a band
  that says «n/N» and the step in the page's language; each step lasts 2 s and the last 3.2 s. Writes into docs/wiki/images.
  Needs ffmpeg on PATH. Compatible with Windows PowerShell 5.1.
#>
param(
    [Parameter(Mandatory = $true)][string]$Screens,
    [string]$Only = ''
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$out = Join-Path $root 'docs\wiki\images'
$spec = Get-Content -Raw -Encoding UTF8 (Join-Path $PSScriptRoot 'wiki-images.json') | ConvertFrom-Json
$work = Join-Path ([IO.Path]::GetTempPath()) ('clipper-wiki-' + [Guid]::NewGuid().ToString('N').Substring(0, 8))
New-Item -ItemType Directory -Force $work | Out-Null

function Get-Shot([string]$name, [string]$lang) {
    $path = Join-Path $Screens "$name-$lang.png"
    if (-not (Test-Path -LiteralPath $path)) { throw "missing screen $path" }
    return [System.Drawing.Image]::FromFile($path)
}

function Save-Scaled($img, [int]$width, [double]$cut, [string]$path) {
    $height = [int][math]::Round($img.Height * $width / $img.Width)
    $keep = if ($cut -gt 0) { [int][math]::Round($height * $cut) } else { $height }
    $bmp = New-Object System.Drawing.Bitmap $width, $keep
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.DrawImage($img, 0, 0, $width, $height)
    $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose()
}

foreach ($image in $spec.images) {
    if ($Only -and $image.name -notlike $Only) { continue }
    foreach ($lang in 'en', 'es') {
        $img = Get-Shot $image.shot $lang
        $cut = if ($image.PSObject.Properties.Name -contains 'cut') { [double]$image.cut } else { 0 }
        Save-Scaled $img 1280 $cut (Join-Path $out "$($image.name)-$lang.png")
        $img.Dispose()
    }
    "image $($image.name)"
}

$band = 52
$bandBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 13, 17, 23))
$accent = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 88, 166, 255))
$text = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 230, 230, 235))
$bold = New-Object System.Drawing.Font 'Segoe UI', 17, ([System.Drawing.FontStyle]::Bold), ([System.Drawing.GraphicsUnit]::Pixel)
$plain = New-Object System.Drawing.Font 'Segoe UI', 17, ([System.Drawing.FontStyle]::Regular), ([System.Drawing.GraphicsUnit]::Pixel)
foreach ($gif in $spec.gifs) {
    if ($Only -and $gif.name -notlike $Only) { continue }
    foreach ($lang in 'en', 'es') {
        $dir = Join-Path $work "$($gif.name)-$lang"
        New-Item -ItemType Directory -Force $dir | Out-Null
        $steps = @($gif.steps)
        $list = New-Object System.Collections.Generic.List[string]
        for ($i = 0; $i -lt $steps.Count; $i++) {
            $img = Get-Shot $steps[$i].shot $lang
            $h = [int][math]::Round($img.Height * 960 / $img.Width)
            $bmp = New-Object System.Drawing.Bitmap 960, ($h + $band)
            $g = [System.Drawing.Graphics]::FromImage($bmp)
            $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
            $g.DrawImage($img, 0, 0, 960, $h)
            $g.FillRectangle($bandBrush, 0, $h, 960, $band)
            $count = "$($i + 1)/$($steps.Count)"
            $g.DrawString($count, $bold, $accent, 18, $h + 14)
            $w = $g.MeasureString($count, $bold).Width
            $g.DrawString($steps[$i].$lang, $plain, $text, 18 + $w + 10, $h + 14)
            $frame = Join-Path $dir ('{0:D2}.png' -f $i)
            $bmp.Save($frame, [System.Drawing.Imaging.ImageFormat]::Png)
            $g.Dispose(); $bmp.Dispose(); $img.Dispose()
            $list.Add("file '$($frame -replace '\\', '/')'")
            $list.Add('duration ' + $(if ($i -eq $steps.Count - 1) { '3.2' } else { '2' }))
        }
        $list.Add("file '$((Join-Path $dir ('{0:D2}.png' -f ($steps.Count - 1))) -replace '\\', '/')'")
        $concat = Join-Path $dir 'frames.txt'
        [IO.File]::WriteAllLines($concat, $list)
        $palette = Join-Path $dir 'palette.png'
        $target = Join-Path $out "$($gif.name)-$lang.gif"
        & ffmpeg -v error -f concat -safe 0 -i $concat -vf 'palettegen=max_colors=128:stats_mode=full' -y $palette
        & ffmpeg -v error -f concat -safe 0 -i $concat -i $palette -lavfi 'paletteuse=dither=none' -loop 0 -y $target
        if ($LASTEXITCODE -ne 0) { throw "ffmpeg failed for $target" }
        "gif $($gif.name)-$lang $([math]::Round((Get-Item $target).Length / 1KB)) KB"
    }
}
Remove-Item -Recurse -Force $work
