# The Microsoft Visual C++ runtime that the Windows engine needs (torch, CTranslate2, ONNX Runtime and llama.cpp import
# msvcp140.dll and vcomp140.dll), copied into the program's «vcruntime» folder from Visual Studio's app-local redistributable
# files. Windows does not include it, and the per-user setup cannot run Microsoft's installer; the Host places these DLLs next
# to the engine's python.exe and llama-server.exe before starting them. Every file is pinned by its SHA-256, so a different
# Visual Studio update stops the build instead of changing what ships.
param([Parameter(Mandatory)][string]$Destination)
$ErrorActionPreference = 'Stop'

$version = '14.50.35710'
$files = [ordered]@{
    'Microsoft.VC145.CRT\concrt140.dll'            = 'b2faf3b85b23c840b654e57d5497a0ad31acd02fb01856cad4725a1715d5f78e'
    'Microsoft.VC145.CRT\msvcp140.dll'             = 'def46aa6a8f72f27bafac0c43334419486a4d1dcdb6c479a8ef7034b3e1fa4cb'
    'Microsoft.VC145.CRT\msvcp140_1.dll'           = '2dd670f874562fbdca5b022df1943d70a57ba91fde559280e3a1daebe4db2380'
    'Microsoft.VC145.CRT\msvcp140_2.dll'           = '1d60da3ac2b06482912ca852fa7047436e6e474b4cfffa3bf77f4598cfbf454c'
    'Microsoft.VC145.CRT\msvcp140_atomic_wait.dll' = 'e7963645e0d1db08e300614d4c5fa7194bd8173e9ab7a5558859e6b232ed3241'
    'Microsoft.VC145.CRT\msvcp140_codecvt_ids.dll' = 'ae8d922b00cdd93e3ebecc37beb46c800f383ebdeb9f9e5b84e04a72428b6fb3'
    'Microsoft.VC145.CRT\vcruntime140.dll'         = '184146852727a9db4eea06178716bec3cdbb1015c911f6b0f915b184ad7775b2'
    'Microsoft.VC145.CRT\vcruntime140_1.dll'       = 'e6bfb3662ab4b1969a73441dbe35c96d51441b6bff8cf1fe7430bd5b246ca605'
    'Microsoft.VC145.OpenMP\vcomp140.dll'          = '31af29c03643f8396a6f26bcd601c6369d26493d7d78b714827ab2801bd284c7'
}

$roots = @(${env:ProgramFiles(x86)}, $env:ProgramFiles) | Where-Object { $_ } |
    ForEach-Object { Join-Path $_ 'Microsoft Visual Studio' } | Where-Object { Test-Path -LiteralPath $_ }
$redist = $roots | ForEach-Object { Get-ChildItem -LiteralPath $_ -Directory | ForEach-Object { Get-ChildItem -LiteralPath $_.FullName -Directory } } |
    ForEach-Object { Join-Path $_.FullName "VC\Redist\MSVC\$version\x64" } | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $redist) { throw "the Visual C++ $version redistributable files were not found (Visual Studio or its Build Tools, with the x64 C++ tools)" }

New-Item -ItemType Directory -Force -Path $Destination | Out-Null
foreach ($entry in $files.GetEnumerator()) {
    $source = Join-Path $redist $entry.Key
    $hash = (Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($hash -ne $entry.Value) { throw "$source has SHA-256 $hash, expected $($entry.Value)" }
    Copy-Item -LiteralPath $source -Destination $Destination
}
"vc runtime: $($files.Count) files of $version into $Destination"
