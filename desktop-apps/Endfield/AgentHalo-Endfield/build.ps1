param(
    [string]$OutDir = "$PSScriptRoot\out",
    [string]$Name = "3xgcafe-Agent-Endfield.exe"
)

$ErrorActionPreference = "Stop"

$csc  = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$wpf  = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"
$sxaml = "C:\Windows\Microsoft.NET\assembly\GAC_MSIL\System.Xaml\v4.0_4.0.0.0__b77a5c561934e089\System.Xaml.dll"

if (-not (Test-Path $csc)) { throw "csc.exe not found: $csc" }
if (-not (Test-Path $wpf)) { throw "WPF folder not found: $wpf" }
if (-not (Test-Path $sxaml)) { throw "System.Xaml not found: $sxaml" }

New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$sources = Get-ChildItem "$PSScriptRoot\src" -Filter *.cs -Recurse | ForEach-Object { $_.FullName }
$out = Join-Path $OutDir $Name
if (Test-Path $out) { Remove-Item $out -Force }

$argsList = @(
    "/nologo", "/target:winexe", "/platform:x64", "/optimize+", "/warn:4",
    "/codepage:65001",
    "/win32manifest:$PSScriptRoot\src\app.manifest",
    "/out:$out",
    "/r:$wpf\PresentationFramework.dll",
    "/r:$wpf\PresentationCore.dll",
    "/r:$wpf\WindowsBase.dll",
    "/r:$sxaml",
    "/r:System.Core.dll",
    "/r:System.dll"
) + $sources

& $csc @argsList
if ($LASTEXITCODE -ne 0) { throw "build failed (exit $LASTEXITCODE)" }

$f = Get-Item $out
Write-Host ("OK  {0}  {1:N0} bytes" -f $f.Name, $f.Length)
