<#
.SYNOPSIS
  Signs files with Authenticode in one signtool call (S11.4, D189), as CrossVoice Overlay does: SHA-256 file digests and, with the
  real certificate, Certum's RFC 3161 timestamp.

.DESCRIPTION
  Modes:
    real  my Certum certificate in the SimplySign virtual card, picked by its SHA-1 thumbprint from the current user's
          store (SimplySign Desktop must be logged in); timestamp http://time.certum.pl with SHA-256.
    test  a throwaway PFX (tools\release\New-TestCertificate.ps1), no timestamp, so no request leaves the PC. A test signature is
          not trusted by Windows; it only proves that the files are signed by that certificate.
  One signtool call signs every file, so SimplySign asks at most once. A file that already carries a signature is refused: the
  caller decides what is signed. Afterwards every file is checked: signed by that thumbprint and, in real mode, valid and
  timestamped. signtool.exe is the Windows SDK's x64 one, its SHA-256 printed.
  Compatible with Windows PowerShell 5.1.

.EXAMPLE
  powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\release\Sign-Files.ps1 -Mode test -Pfx .local\publish\test-cert\test.pfx -Files a.exe,b.dll
#>
param(
    [Parameter(Mandatory)][ValidateSet('real', 'test')][string]$Mode,
    [Parameter(Mandatory)][string[]]$Files,
    [string]$Thumbprint,
    [string]$Pfx
)
$ErrorActionPreference = 'Stop'
$TimestampUrl = 'http://time.certum.pl'

function Find-SignTool {
    $kits = Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\bin'
    $found = Get-ChildItem -LiteralPath $kits -Directory -ErrorAction SilentlyContinue | Where-Object { $_.Name -match '^10\.' } |
        Sort-Object { [version]$_.Name } -Descending | ForEach-Object { Join-Path $_.FullName 'x64\signtool.exe' } |
        Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    if (-not $found) { throw 'signtool.exe not found (Windows SDK, x64)' }
    $found
}

$signtool = Find-SignTool
$files = @($Files | ForEach-Object { (Resolve-Path -LiteralPath $_).Path })
if ($files.Count -eq 0) { throw 'no files to sign' }
if (($files | Sort-Object -Unique).Count -ne $files.Count) { throw 'a file is listed twice' }
foreach ($file in $files) {
    if ((Get-AuthenticodeSignature -LiteralPath $file).Status -ne 'NotSigned') { throw "already signed: $file" }
}

if ($Mode -eq 'real') {
    if ($Thumbprint -notmatch '^[0-9A-Fa-f]{40}$') { throw 'real mode needs the certificate''s SHA-1 thumbprint (-Thumbprint)' }
    $Thumbprint = $Thumbprint.ToUpperInvariant()
    $cert = Get-Item -LiteralPath "Cert:\CurrentUser\My\$Thumbprint" -ErrorAction SilentlyContinue
    if (-not $cert) { throw "the certificate $Thumbprint is not in the current user's store (is SimplySign Desktop logged in?)" }
    $options = @('/fd', 'SHA256', '/d', 'CrossVoice Clipper', '/sha1', $Thumbprint, '/tr', $TimestampUrl, '/td', 'SHA256')
}
else {
    if (-not $Pfx -or -not (Test-Path -LiteralPath $Pfx)) { throw 'test mode needs the throwaway PFX (-Pfx)' }
    $Pfx = (Resolve-Path -LiteralPath $Pfx).Path
    $password = (Get-Content -LiteralPath (Join-Path (Split-Path -Parent $Pfx) 'password.txt') -Raw).Trim()
    $Thumbprint = (New-Object System.Security.Cryptography.X509Certificates.X509Certificate2($Pfx, $password)).Thumbprint
    $options = @('/fd', 'SHA256', '/d', 'CrossVoice Clipper', '/f', $Pfx, '/p', $password)
}

"signtool: $signtool (sha256 $((Get-FileHash -LiteralPath $signtool -Algorithm SHA256).Hash.ToLowerInvariant()))"
"signing $($files.Count) files, mode $Mode, thumbprint $Thumbprint"
$output = & $signtool sign @options @files 2>&1
$code = $LASTEXITCODE
if ($Mode -eq 'test') { $output = $output | ForEach-Object { "$_".Replace($password, '<test password>') } }
if ($code -ne 0) { $output | Select-Object -Last 15 | ForEach-Object { "  $_" }; throw "signtool failed ($code)" }

$bad = @()
foreach ($file in $files) {
    $signature = Get-AuthenticodeSignature -LiteralPath $file
    $ok = $signature.SignerCertificate -and $signature.SignerCertificate.Thumbprint -eq $Thumbprint
    if ($Mode -eq 'real') { $ok = $ok -and $signature.Status -eq 'Valid' -and $null -ne $signature.TimeStamperCertificate }
    if (-not $ok) { $bad += "$file ($($signature.Status))" }
}
if ($bad.Count) { throw "not signed as expected: $($bad -join '; ')" }
"signed and checked: $($files.Count) files"
