#!/usr/bin/env bash
# Genera, sin cuenta de pago de Apple:
#   LimpiezaDisco-<versión>.dmg        app universal (Apple Silicon + Intel), firma ad-hoc
#   limpieza-<versión>-osx-<arq>.tar.gz  CLI
# La app necesita macOS con Xcode y `dotnet workload install maui`. El CLI no necesita Xcode.
# Solo una parte: bash packaging/macos/publish.sh cli | app
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
OUT="$ROOT/artifacts/macos"
VER="1.0.0"
WHAT="${1:-all}"
mkdir -p "$OUT"

if [ "$WHAT" != "app" ]; then
for arch in arm64 x64; do
  dotnet publish "$ROOT/src/LimpiezaDisco.Cli/LimpiezaDisco.Cli.csproj" \
    -c Release \
    -r "osx-$arch" \
    --self-contained \
    -p:PublishSingleFile=true \
    -p:IncludeNativeLibrariesForSelfExtract=true \
    -o "$OUT/cli-$arch"
  # Apple Silicon no ejecuta binarios sin firma; la ad-hoc ("-") es gratis.
  if command -v codesign >/dev/null; then
    codesign --force --sign - "$OUT/cli-$arch/limpieza"
  fi
  tar -czf "$OUT/limpieza-$VER-osx-$arch.tar.gz" -C "$OUT/cli-$arch" limpieza
done
fi

if [ "$WHAT" = "cli" ]; then
  echo "CLI en $OUT"
  exit 0
fi

# Sin -r: en Release, MAUI compila x64 + arm64 en una sola .app.
# ReadyToRun exige una única arquitectura (NETSDK1191), por eso va desactivado.
BIN="$ROOT/src/LimpiezaDisco.App/bin/Release/net11.0-maccatalyst"
rm -rf "$BIN"
dotnet publish "$ROOT/src/LimpiezaDisco.App/LimpiezaDisco.App.csproj" \
  -c Release \
  -f net11.0-maccatalyst \
  -p:PublishReadyToRun=false \
  -p:CreatePackage=false \
  -p:EnableCodeSigning=false

APP="$(find "$BIN" -maxdepth 1 -name '*.app' -print -quit)"
if [ -z "$APP" ]; then
  echo "No se encontró la .app en $BIN" >&2
  exit 1
fi

STAGE="$OUT/dmg"
rm -rf "$STAGE"
mkdir -p "$STAGE"
cp -R "$APP" "$STAGE/LimpiezaDisco.app"
ln -s /Applications "$STAGE/Applications"
codesign --force --deep --sign - "$STAGE/LimpiezaDisco.app"
codesign --verify --deep --strict "$STAGE/LimpiezaDisco.app"
lipo -archs "$STAGE/LimpiezaDisco.app/Contents/MacOS/"*

hdiutil create -volname LimpiezaDisco -srcfolder "$STAGE" -ov -format UDZO "$OUT/LimpiezaDisco-$VER.dmg"
rm -rf "$STAGE"
echo "Listo: $OUT/LimpiezaDisco-$VER.dmg"
echo "Sin notarizar: la primera vez hay que ir a Ajustes > Privacidad y seguridad > Abrir igualmente."
