<#
.SYNOPSIS
  Makes a throwaway code signing certificate as a PFX file for Sign-Files.ps1 -Mode test (S11.4, D189), as Overlay's C6-SIGN01 did.

.DESCRIPTION
  RSA 3072, 60 days, code signing usage, subject «CrossVoice Clipper TEST ONLY - untrusted». Written to -Folder (default
  .local\publish\test-cert, ignored by Git) as test.pfx with a random password in password.txt. It is never imported into any
  certificate store and never published. Uses OpenSSL (Git for Windows ships it). Compatible with Windows PowerShell 5.1.
#>
param([string]$Folder)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
if (-not $Folder) { $Folder = Join-Path $root '.local\publish\test-cert' }
if (Test-Path -LiteralPath (Join-Path $Folder 'test.pfx')) { "exists: $Folder\test.pfx"; return }
$openssl = @((Get-Command openssl -ErrorAction SilentlyContinue).Source, "$env:ProgramFiles\Git\mingw64\bin\openssl.exe", "$env:ProgramFiles\Git\usr\bin\openssl.exe") |
    Where-Object { $_ -and (Test-Path -LiteralPath $_) } | Select-Object -First 1
if (-not $openssl) { throw 'OpenSSL not found (Git for Windows ships it)' }
New-Item -ItemType Directory -Force -Path $Folder | Out-Null
$password = -join ((48..57) + (65..90) + (97..122) | Get-Random -Count 24 | ForEach-Object { [char]$_ })
[System.IO.File]::WriteAllText((Join-Path $Folder 'password.txt'), $password)
$key = Join-Path $Folder 'test.key'
# OpenSSL writes progress to standard error, which Windows PowerShell 5.1 turns into errors under 'Stop'.
$ErrorActionPreference = 'Continue'
$crt = Join-Path $Folder 'test.crt'
& $openssl req -x509 -newkey rsa:3072 -sha256 -days 60 -nodes -keyout $key -out $crt -subj '/CN=CrossVoice Clipper TEST ONLY - untrusted' -addext 'keyUsage=critical,digitalSignature' -addext 'extendedKeyUsage=codeSigning' 2>&1 | Out-Null
if ($LASTEXITCODE -ne 0) { throw "openssl req failed ($LASTEXITCODE)" }
& $openssl pkcs12 -export -out (Join-Path $Folder 'test.pfx') -inkey $key -in $crt -passout "pass:$password" -keypbe AES-256-CBC -certpbe AES-256-CBC -macalg sha256 2>&1 | Out-Null
if ($LASTEXITCODE -ne 0) { throw "openssl pkcs12 failed ($LASTEXITCODE)" }
$ErrorActionPreference = 'Stop'
Remove-Item -LiteralPath $key
"written: $Folder\test.pfx"
