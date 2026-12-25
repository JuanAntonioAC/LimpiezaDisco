# LimpiezaDisco

Utilidad **gratis y de código abierto** (MIT) para recuperar espacio borrando **caches regenerables**. No es un “optimizador mágico”: primero **escanea**, tú **eliges**, y cada ruta queda en un **log**.

| Plataforma | Qué usas |
| --- | --- |
| Windows | App MAUI de escritorio |
| Mac | App MAUI (Mac Catalyst) |
| Linux | CLI `limpieza` (mismo motor) |
| Android / iOS | App MAUI **fase 2**: solo caché de esta app. El sistema no deja vaciar otras apps. |

## Qué no hace

- No borra documentos, fotos ni código fuente.
- No desinstala programas.
- No “limpia el registro”.
- No borra el historial de chats de Cursor (`state.vscdb`).
- No borra el disco del emulador Android salvo que lo marques (`android-avd`).
- En el teléfono **no** puede limpiar Chrome, WhatsApp ni el almacenamiento de otras apps.

## Cómo usarla

### App (Windows / Mac)

1. **Escanear** — mide categorías. No borra nada.
2. Revisa casillas. Por defecto solo están marcadas las **seguras**.
3. **Simular** — dry-run: escribe el log como si borrara.
4. **Limpiar marcadas** — pide confirmación. Si hay ítems de sistema, avisa que hace falta administrador.
5. **Abrir log** — JSONL con cada ruta, bytes y errores (archivo en uso, permiso).

### CLI (Linux, y también Windows/Mac)

```bash
limpieza scan
limpieza clean --dry-run
limpieza clean
limpieza clean --only temp,browsers,nuget
limpieza clean --admin          # seguras + Windows Update / apt; hay que ir elevado
limpieza log --last
```

Sin `--only`, `clean` **solo** aplica categorías de riesgo `Safe` (más las de administrador con `--admin`). Una opción o un id mal escrito detiene el comando sin borrar nada.

Log: `%LOCALAPPDATA%/LimpiezaDisco/logs` (Windows), `~/Library/Application Support/LimpiezaDisco/logs` (Mac), `~/.local/share/LimpiezaDisco/logs` (Linux).

## Categorías

| Id | Riesgo | Por defecto | Qué borra |
| --- | --- | --- | --- |
| `temp` | Seguro | sí | TEMP, solo archivos con más de 24 horas |
| `recycle-bin` | Seguro | sí | Papelera |
| `browsers` | Seguro | sí | Cache/Code Cache de Chrome, Edge, Safari. No favoritos ni contraseñas |
| `nuget` | Seguro | sí | HTTP cache de NuGet |
| `winget` | Seguro | sí | Instaladores descargados en `TEMP\WinGet`. No los programas de `WinGet\Packages` |
| `android-snapshots` | Seguro | sí | Snapshot de arranque rápido (`default_boot`). Los que guardaste con nombre se quedan |
| `cursor` | Seguro | sí | CachedData/logs de Cursor. **No** settings, chats ni snapshots |
| `cursor-snapshots` | Opt-in | no | Copias de proyectos que guarda Cursor |
| `discord-old` | Seguro | sí | Versiones `app-*` viejas de Discord |
| `os-user-cache` | Seguro | sí | `~/Library/Caches` (Mac), `~/.cache` (Linux), menos lo que pertenece a otra categoría |
| `dev-pkg-cache` | Seguro | sí | npm / pip / Homebrew |
| `zoom-downloads` | Seguro | sí | `ZoomDownload` |
| `office` | Regenerable | no | SolutionPackages / WebView2 de Office |
| `outlook-webview` | Regenerable | no | Cache WebView de Outlook. No el correo |
| `azure-functions` | Regenerable | no | Runtimes de Azure Functions Tools |
| `repo-bin-obj` | Opt-in | no | `bin`/`obj` de proyectos .NET bajo `~/source`, `~/Projects` o `~/repos` |
| `android-avd` | Opt-in | no | AVD completo (hay que recrear el emulador) |
| `xcode-deriveddata` | Opt-in | no | DerivedData de Xcode |
| `windows-update` | Admin | no | `SoftwareDistribution\Download` |
| `apt-cache` | Admin | no | `/var/cache/apt/archives` |
| `mobile-app-cache` | Seguro | móvil | Solo caché de esta app |

Admin **nunca** es silencioso: hay que marcar la categoría y, en CLI, pasar `--admin` con el proceso elevado. El helper no recibe un script libre: solo esas rutas.

## Primera vez en Mac

La app no está notarizada (Apple cobra por eso), así que macOS la bloquea al abrirla por primera vez:

1. Arrastra `LimpiezaDisco.app` a Aplicaciones y ábrela; macOS mostrará un aviso.
2. Ve a **Ajustes del Sistema > Privacidad y seguridad** y pulsa **Abrir igualmente**.
3. Para medir y vaciar la Papelera y la caché de Safari, activa LimpiezaDisco (o Terminal, si usas el CLI) en **Privacidad y seguridad > Acceso total al disco**. Sin ese permiso aparecen como 0 B.

## Desarrollar

```bash
dotnet test tests/LimpiezaDisco.Core.Tests/LimpiezaDisco.Core.Tests.csproj
dotnet run --project src/LimpiezaDisco.Cli -- scan
dotnet build src/LimpiezaDisco.App/LimpiezaDisco.App.csproj -f net11.0-windows10.0.19041.0
```

## Publicar / instaladores

Scripts en [`packaging/`](packaging/):

- Windows: `packaging/windows/publish.ps1` (self-contained + Inno Setup si tienes `iscc`)
- Mac: `packaging/macos/publish.sh`, o el workflow `Mac` de GitHub Actions si no tienes una Mac
- Linux CLI: `packaging/linux/publish.sh` (binario `linux-x64` / `linux-arm64` y esqueleto `.deb`)

## Confianza

Lee `src/LimpiezaDisco.Core/CategoryCatalog.cs` y los proveedores en `src/LimpiezaDisco.Core/Providers/`. Si pides administrador, estás autorizando **solo** las categorías de riesgo Admin que hayas marcado.
