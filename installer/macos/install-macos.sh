#!/usr/bin/env bash
set -euo pipefail

# Skrip pembantu macOS: menghapus atribut karantina Gatekeeper setelah NEXORA.app disalin ke /Applications
TARGET_APP="/Applications/NEXORA.app"
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

echo "====================================================="
echo "  Utilitas Pemasangan NEXORA untuk macOS"
echo "====================================================="

if [ -d "$SCRIPT_DIR/NEXORA.app" ] && [ ! -d "$TARGET_APP" ]; then
  echo "Menyalin NEXORA.app ke /Applications..."
  cp -R "$SCRIPT_DIR/NEXORA.app" "$TARGET_APP"
fi

if [ ! -d "$TARGET_APP" ]; then
  echo "Seret terlebih dahulu NEXORA.app ke folder Applications sebelum menjalankan skrip ini."
  exit 1
fi

read -r -p "Setujui lisensi GNU AGPL-3.0 dan izinkan macOS menjalankan NEXORA.app? [y/N] " jawab
case "$jawab" in
  y|Y|yes|YES|ya|YA) ;;
  *)
    echo "Dibatalkan."
    exit 1
    ;;
esac

xattr -cr "$TARGET_APP" || true
echo "Selesai! Membuka NEXORA Point of Sale..."
open "$TARGET_APP"
