#!/usr/bin/env bash
set -euo pipefail

# Membangun AppImage portabel lintas distro Linux untuk NEXORA Point of Sale
# Penggunaan: ./build-appimage.sh <versi> <arch: x86_64|aarch64> <folder_publish> <folder_output>

VERSI="${1:-1.1.0}"
ARCH="${2:-x86_64}"
PUBLISH_DIR="${3:?Tentukan folder publish}"
OUT_DIR="${4:-./dist}"
AKAR_REPO="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"

STAGING="$(mktemp -d)"
trap 'rm -rf "$STAGING"' EXIT

APPDIR="$STAGING/Nexora.AppDir"
mkdir -p "$APPDIR/usr/bin" "$APPDIR/usr/share/icons/hicolor/256x256/apps" "$APPDIR/usr/share/doc/nexora"

cp -a "$PUBLISH_DIR/." "$APPDIR/usr/bin/"
find "$APPDIR/usr/bin" -type f ! -name "Nexora.Desktop" -exec chmod 0644 {} +
find "$APPDIR/usr/bin" -type f -name "*.so*" -exec chmod 0755 {} +
chmod 0755 "$APPDIR/usr/bin/Nexora.Desktop"
cp "$AKAR_REPO/assets/branding/nexora-icon-256.png" "$APPDIR/nexora.png"
cp "$AKAR_REPO/assets/branding/nexora-icon-256.png" "$APPDIR/.DirIcon"
cp "$AKAR_REPO/assets/branding/nexora-icon-256.png" "$APPDIR/usr/share/icons/hicolor/256x256/apps/nexora.png"
cp "$AKAR_REPO/LICENSE" "$APPDIR/usr/share/doc/nexora/LICENSE"

cat > "$APPDIR/nexora.desktop" <<'EOF'
[Desktop Entry]
Type=Application
Name=NEXORA Point of Sale
Comment=Platform kasir dan manajemen toko luring-pertama
Exec=Nexora.Desktop
Icon=nexora
Terminal=false
Categories=Office;Finance;
StartupWMClass=Nexora.Desktop
EOF

cat > "$APPDIR/AppRun" <<'EOF'
#!/bin/sh
HERE="$(dirname "$(readlink -f "$0")")"
export PATH="$HERE/usr/bin:$PATH"
exec "$HERE/usr/bin/Nexora.Desktop" "$@"
EOF
chmod +x "$APPDIR/AppRun"

TOOL_BIN="$STAGING/appimagetool.AppImage"
TOOL_URL="https://github.com/AppImage/appimagetool/releases/download/continuous/appimagetool-${ARCH}.AppImage"
curl -fsSL "$TOOL_URL" -o "$TOOL_BIN"
chmod +x "$TOOL_BIN"

mkdir -p "$OUT_DIR"
APPIMAGE_SUFFIX="$( [ "$ARCH" = "aarch64" ] && echo "linux-arm64" || echo "linux-x64" )"
ARCH="$ARCH" "$TOOL_BIN" --appimage-extract-and-run "$APPDIR" "$OUT_DIR/Nexora-v${VERSI}-${APPIMAGE_SUFFIX}.AppImage"
echo "AppImage selesai dibuat: $OUT_DIR/Nexora-v${VERSI}-${APPIMAGE_SUFFIX}.AppImage"
