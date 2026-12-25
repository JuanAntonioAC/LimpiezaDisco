# Publica la app Windows self-contained y, si Inno Setup está instalado, genera el instalador.
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$out = Join-Path $root 'artifacts\windows'
New-Item -ItemType Directory -Force -Path $out | Out-Null

dotnet publish (Join-Path $root 'src\LimpiezaDisco.App\LimpiezaDisco.App.csproj') `
  -c Release `
  -f net11.0-windows10.0.19041.0 `
  -r win-x64 `
  --self-contained `
  -p:WindowsPackageType=None `
  -p:PublishSingleFile=false `
  -o (Join-Path $out 'app')

dotnet publish (Join-Path $root 'src\LimpiezaDisco.Cli\LimpiezaDisco.Cli.csproj') `
  -c Release `
  -r win-x64 `
  --self-contained `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -o (Join-Path $out 'cli')

$iscc = Get-Command iscc -ErrorAction SilentlyContinue
if ($iscc) {
    & iscc (Join-Path $PSScriptRoot 'LimpiezaDisco.iss')
    Write-Host 'Instalador Inno generado.'
} else {
    Write-Host 'Inno Setup (iscc) no está en PATH. La app publicada está en artifacts/windows/app'
    Write-Host 'Instala Inno Setup y vuelve a ejecutar este script para generar el .exe de instalación.'
}
