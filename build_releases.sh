#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_PATH="$ROOT_DIR/TheGooooooooooooberPrincess"
DIST_DIR="$ROOT_DIR/Dist"

# Limpiar variables heredadas de entornos Snap/Windows que rompen Bee.Stevedore en Linux
unset USERPROFILE || true
export XDG_CACHE_HOME="${XDG_CACHE_HOME:-$HOME/.cache}"
export XDG_CONFIG_HOME="${XDG_CONFIG_HOME:-$HOME/.config}"

if ! command -v unity >/dev/null 2>&1; then
  echo "Error: unity CLI no encontrado en PATH." >&2
  exit 1
fi

echo "==> Limpiando carpeta Dist/..."
rm -rf "$DIST_DIR/Windows" "$DIST_DIR/Linux" "$DIST_DIR/SpaceEscape-Windows-x64.zip" "$DIST_DIR/SpaceEscape-Linux-x64.zip"
mkdir -p "$DIST_DIR/Windows" "$DIST_DIR/Linux"

echo "==> Compilando Space Escape para Windows x64 (.exe)..."
unity build "$PROJECT_PATH" \
  --target StandaloneWindows64 \
  --output "$DIST_DIR/Windows/SpaceEscape.exe" \
  --allow-dirty-build \
  --no-banner

echo "==> Compilando Space Escape para Linux x64 (.x86_64)..."
unity build "$PROJECT_PATH" \
  --target StandaloneLinux64 \
  --output "$DIST_DIR/Linux/SpaceEscape.x86_64" \
  --allow-dirty-build \
  --no-banner

echo "==> Limpiando artefactos de depuración..."
rm -rf "$DIST_DIR/Windows/"*_BackUpThisFolder_ButDontShipItWithYourGame "$DIST_DIR/Windows/"*_BurstDebugInformation_DoNotShip "$DIST_DIR/Windows/"*.provenance.json
rm -rf "$DIST_DIR/Linux/"*_BackUpThisFolder_ButDontShipItWithYourGame "$DIST_DIR/Linux/"*_BurstDebugInformation_DoNotShip "$DIST_DIR/Linux/"*.provenance.json
chmod +x "$DIST_DIR/Linux/SpaceEscape.x86_64"

echo "==> Empaquetando archivos .zip para GitHub Releases..."
(cd "$DIST_DIR/Windows" && zip -rq ../SpaceEscape-Windows-x64.zip .)
(cd "$DIST_DIR/Linux" && zip -rq ../SpaceEscape-Linux-x64.zip .)

echo "==> ¡Listo!"
ls -lh "$DIST_DIR/"*.zip
