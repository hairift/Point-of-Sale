#!/usr/bin/env bash
set -euo pipefail

# Pemasang satu langkah NEXORA Point of Sale untuk Linux (Ubuntu, Debian, Fedora, Arch, dll.)
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
APP_SRC="${SCRIPT_DIR}/app"
[ -d "$APP_SRC" ] || APP_SRC="$SCRIPT_DIR"

ACCEPT_LICENSE=false
USE_SYSTEM=false
NO_DESKTOP=false

for arg in "$@"; do
  case "$arg" in
    -y|--yes|--accept-license) ACCEPT_LICENSE=true ;;
    --system) USE_SYSTEM=true ;;
    --no-desktop) NO_DESKTOP=true ;;
    *)
      echo "Opsi tidak dikenal: $arg"
      echo "Penggunaan: $0 [--yes] [--system] [--no-desktop]"
      exit 1
      ;;
  esac
done

if [ ! -f "$APP_SRC/Nexora.Desktop" ]; then
  echo "Kesalahan: berkas biner Nexora.Desktop tidak ditemukan di $APP_SRC"
  exit 1
fi

echo "====================================================="
echo "  Pemasang NEXORA Enterprise Point of Sale (Linux)"
echo "====================================================="
echo "Aplikasi ini berlisensi GNU AGPL-3.0 dan berjalan luring penuh."
echo "Akun awal : OWNER01 (PIN: 123456) | KASIR01 (PIN: 112233)"
echo ""

if [ "$ACCEPT_LICENSE" = false ]; then
  read -r -p "Setujui lisensi GNU AGPL-3.0 dan lanjutkan pemasangan? [y/N] " jawab
  case "$jawab" in
    y|Y|yes|YES|ya|YA) ;;
    *)
      echo "Pemasangan dibatalkan."
      exit 1
      ;;
  esac
fi

if [ "$USE_SYSTEM" = true ] || [ "$(id -u)" -eq 0 ]; then
  INSTALL_DIR="/opt/nexora"
  BIN_DIR="/usr/local/bin"
  APPS_DIR="/usr/share/applications"
  ICON_DIR="/usr/share/icons/hicolor/256x256/apps"
else
  INSTALL_DIR="${HOME}/.local/opt/nexora"
  BIN_DIR="${HOME}/.local/bin"
  APPS_DIR="${HOME}/.local/share/applications"
  ICON_DIR="${HOME}/.local/share/icons/hicolor/256x256/apps"
fi

echo "Memasang ke: $INSTALL_DIR"
mkdir -p "$INSTALL_DIR" "$BIN_DIR" "$APPS_DIR" "$ICON_DIR"
cp -a "$APP_SRC/." "$INSTALL_DIR/"
chmod +x "$INSTALL_DIR/Nexora.Desktop"

ln -sf "$INSTALL_DIR/Nexora.Desktop" "$BIN_DIR/nexora"

if [ -f "$SCRIPT_DIR/nexora-256.png" ]; then
  cp -f "$SCRIPT_DIR/nexora-256.png" "$ICON_DIR/nexora.png"
elif [ -f "$INSTALL_DIR/nexora-256.png" ]; then
  cp -f "$INSTALL_DIR/nexora-256.png" "$ICON_DIR/nexora.png"
fi

cat > "$APPS_DIR/nexora.desktop" <<EOF
[Desktop Entry]
Version=1.0
Type=Application
Name=NEXORA Point of Sale
GenericName=Enterprise Point of Sale
Comment=Platform kasir dan manajemen toko luring-pertama
Exec=$INSTALL_DIR/Nexora.Desktop
Icon=nexora
Terminal=false
Categories=Office;Finance;
StartupNotify=true
StartupWMClass=Nexora.Desktop
EOF
chmod +x "$APPS_DIR/nexora.desktop"

if [ "$NO_DESKTOP" = false ] && [ -d "${HOME}/Desktop" ] && [ "$(id -u)" -ne 0 ]; then
  cp -f "$APPS_DIR/nexora.desktop" "${HOME}/Desktop/NEXORA.desktop"
  chmod +x "${HOME}/Desktop/NEXORA.desktop"
  command -v gio >/dev/null 2>&1 && gio set "${HOME}/Desktop/NEXORA.desktop" metadata::trusted true 2>/dev/null || true
fi

command -v update-desktop-database >/dev/null 2>&1 && update-desktop-database "$APPS_DIR" 2>/dev/null || true
command -v gtk-update-icon-cache >/dev/null 2>&1 && gtk-update-icon-cache -q -t "$(dirname "$(dirname "$ICON_DIR")")" 2>/dev/null || true

echo ""
echo "Pemasangan selesai."
echo "Jalankan dari menu aplikasi desktop atau ketik: nexora"
