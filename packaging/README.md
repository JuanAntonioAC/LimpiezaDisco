# Publicación

Los scripts generan binarios self-contained. El instalador de Windows extra (Inno / MSIX) es opcional.

## Windows

```powershell
pwsh packaging/windows/publish.ps1
```

Salida: `artifacts/windows/app` (MAUI) y `artifacts/windows/cli/limpieza.exe`.

Si tienes [Inno Setup](https://jrsoftware.org/isinfo.php) (`iscc` en PATH), el mismo script genera `LimpiezaDisco-1.0.0-win-x64.exe`.

MSIX (sideload / Store):

```powershell
pwsh packaging/windows/publish-msix.ps1
```

## Mac

**Sin tener una Mac:** sube el repo a GitHub y ejecuta el workflow `Mac` (pestaña Actions). Deja el `.dmg` y el CLI en Artifacts. Es gratis en repositorios públicos.

**En una Mac**, con la versión de Xcode que pide el workload (27.2 para 11.0.101.1):

```bash
dotnet workload install maui
bash packaging/macos/publish.sh        # app + CLI
bash packaging/macos/publish.sh cli    # solo CLI, sin Xcode
```

La firma es ad-hoc (gratis). Para que se abra sin avisos en Macs ajenos hace falta el Apple Developer Program, de pago: certificado Developer ID + `notarytool` + `stapler`.

## Linux (CLI)

Desde Windows o Linux:

```bash
bash packaging/linux/publish.sh
```

O, ya generado en este repo:

- `artifacts/linux/linux-x64/limpieza`
- `artifacts/linux/linux-arm64/limpieza`

Si hay `dpkg-deb`, el script arma un `.deb`. También: `dotnet pack src/LimpiezaDisco.Cli` y `dotnet tool install -g LimpiezaDisco.Cli`.
