#!/usr/bin/env bash
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
OUT="$ROOT/artifacts/linux"
VER="1.0.0"

publish_rid() {
  local rid="$1"
  mkdir -p "$OUT/$rid"
  dotnet publish "$ROOT/src/LimpiezaDisco.Cli/LimpiezaDisco.Cli.csproj" \
    -c Release \
    -r "$rid" \
    --self-contained \
    -p:PublishSingleFile=true \
    -p:IncludeNativeLibrariesForSelfExtract=true \
    -o "$OUT/$rid"
}

publish_rid linux-x64
publish_rid linux-arm64

# Esqueleto .deb para linux-x64
DEB="$OUT/deb/limpiezadisco_${VER}_amd64"
mkdir -p "$DEB/DEBIAN" "$DEB/usr/bin" "$DEB/usr/share/doc/limpiezadisco"
cat > "$DEB/DEBIAN/control" <<EOF
Package: limpiezadisco
Version: ${VER}
Section: utils
Priority: optional
Architecture: amd64
Maintainer: LimpiezaDisco <limpiezadisco@example.com>
Description: Limpieza honesta de caches regenerables (CLI).
 Primero escanea; el usuario elige qué borrar. Log JSONL auditable.
EOF
cp "$OUT/linux-x64/limpieza" "$DEB/usr/bin/limpieza"
cp "$ROOT/LICENSE" "$DEB/usr/share/doc/limpiezadisco/copyright"
cp "$ROOT/README.md" "$DEB/usr/share/doc/limpiezadisco/"
chmod 755 "$DEB/usr/bin/limpieza"
if command -v dpkg-deb >/dev/null; then
  dpkg-deb --build "$DEB" "$OUT/limpiezadisco_${VER}_amd64.deb"
  echo "deb: $OUT/limpiezadisco_${VER}_amd64.deb"
else
  echo "dpkg-deb no está; árbol del paquete en $DEB"
fi

echo "Binarios: $OUT/linux-x64/limpieza y $OUT/linux-arm64/limpieza"
echo "También: dotnet tool install -g LimpiezaDisco.Cli (después de empacar el nupkg)."
