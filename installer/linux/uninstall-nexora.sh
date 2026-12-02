#!/usr/bin/env bash
set -euo pipefail

# Pencopot pemasangan NEXORA Point of Sale di Linux (tidak menghapus data toko pengguna di ~/.local/share/NEXORA)
for base in "/opt/nexora" "${HOME}/.local/opt/nexora"; do
  if [ -d "$base" ]; then
    rm -rf "$base"
    echo "Menghapus folder aplikasi: $base"
  fi
done

rm -f "/usr/local/bin/nexora" "${HOME}/.local/bin/nexora" \
      "/usr/share/applications/nexora.desktop" "${HOME}/.local/share/applications/nexora.desktop" \
      "${HOME}/Desktop/NEXORA.desktop" \
      "/usr/share/icons/hicolor/256x256/apps/nexora.png" "${HOME}/.local/share/icons/hicolor/256x256/apps/nexora.png"

echo "Aplikasi NEXORA berhasil dicopot. Data basis data toko tetap aman di ~/.local/share/NEXORA."
