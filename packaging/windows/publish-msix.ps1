# Genera un MSIX (útil para Store o sideload). Requiere Windows SDK / workload MAUI.
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$out = Join-Path $root 'artifacts\windows\msix'
New-Item -ItemType Directory -Force -Path $out | Out-Null

dotnet publish (Join-Path $root 'src\LimpiezaDisco.App\LimpiezaDisco.App.csproj') `
  -c Release `
  -f net11.0-windows10.0.19041.0 `
  -p:WindowsPackageType=MSIX `
  -p:GenerateAppxPackageOnBuild=true `
  -o $out

Write-Host "Salida MSIX (si el SDK está instalado): $out"
