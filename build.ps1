# Builds LightColorPicker.exe using the in-box .NET Framework C# compiler (no SDK required).
$ErrorActionPreference = 'Stop'

$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { throw "csc.exe not found at $csc" }

$root = $PSScriptRoot
$src  = Join-Path $root 'src'
$out  = Join-Path $root 'LightColorPicker.exe'
$manifest = Join-Path $src 'app.manifest'
$icon = Join-Path $src 'app.ico'
$sources = Get-ChildItem -Path $src -Filter *.cs | ForEach-Object { $_.FullName }

# Generate the exe icon if it's missing.
if (-not (Test-Path $icon)) {
    & (Join-Path $root 'generate-icon.ps1')
}

$refs = @(
    '/r:System.dll',
    '/r:System.Drawing.dll',
    '/r:System.Windows.Forms.dll'
)

& $csc /nologo /target:winexe /platform:x64 /optimize+ `
    "/out:$out" "/win32manifest:$manifest" "/win32icon:$icon" `
    $refs $sources

if ($LASTEXITCODE -ne 0) { throw "Build failed (exit $LASTEXITCODE)" }
Write-Host "Built: $out"
Get-Item $out | Select-Object Name, Length, LastWriteTime
