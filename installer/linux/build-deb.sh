#!/usr/bin/env bash
set -euo pipefail

# Membangun paket Debian/Ubuntu .deb resmi untuk NEXORA Point of Sale
# Penggunaan: ./build-deb.sh <versi> <arch: amd64|arm64> <folder_publish> <folder_output>

VERSI="${1:-1.1.0}"
ARCH="${2:-amd64}"
PUBLISH_DIR="${3:?Tentukan folder publish}"
OUT_DIR="${4:-./dist}"
AKAR_REPO="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"

STAGING="$(mktemp -d)"
trap 'rm -rf "$STAGING"' EXIT

PKG_ROOT="$STAGING/nexora_${VERSI}_${ARCH}"
mkdir -p \
  "$PKG_ROOT/DEBIAN" \
  "$PKG_ROOT/opt/nexora" \
  "$PKG_ROOT/usr/bin" \
  "$PKG_ROOT/usr/share/applications" \
  "$PKG_ROOT/usr/share/icons/hicolor/256x256/apps" \
  "$PKG_ROOT/usr/share/icons/hicolor/512x512/apps" \
  "$PKG_ROOT/usr/share/doc/nexora"

cp -a "$PUBLISH_DIR/." "$PKG_ROOT/opt/nexora/"
find "$PKG_ROOT/opt/nexora" -type f ! -name "Nexora.Desktop" -exec chmod 0644 {} +
find "$PKG_ROOT/opt/nexora" -type f -name "*.so*" -exec chmod 0755 {} +
chmod 0755 "$PKG_ROOT/opt/nexora/Nexora.Desktop"

ln -s /opt/nexora/Nexora.Desktop "$PKG_ROOT/usr/bin/nexora"
cp "$AKAR_REPO/installer/linux/nexora.desktop" "$PKG_ROOT/usr/share/applications/nexora.desktop"
cp "$AKAR_REPO/assets/branding/nexora-icon-256.png" "$PKG_ROOT/usr/share/icons/hicolor/256x256/apps/nexora.png"
cp "$AKAR_REPO/assets/branding/nexora-icon-512.png" "$PKG_ROOT/usr/share/icons/hicolor/512x512/apps/nexora.png"
cp "$AKAR_REPO/LICENSE" "$PKG_ROOT/usr/share/doc/nexora/copyright"
cp "$AKAR_REPO/THIRD_PARTY_LICENSES.md" "$PKG_ROOT/usr/share/doc/nexora/"
cp "$AKAR_REPO/ASSETS_LICENSES.md" "$PKG_ROOT/usr/share/doc/nexora/"

INSTALLED_KB=$(du -sk "$PKG_ROOT/opt/nexora" | cut -f1)

cat > "$PKG_ROOT/DEBIAN/control" <<EOF
Package: nexora-pos
Version: $VERSI
Section: office
Priority: optional
Architecture: $ARCH
Installed-Size: $INSTALLED_KB
Depends: libx11-6, libice6, libsm6, libfontconfig1, libfreetype6, zlib1g, fonts-dejavu-core | fonts-liberation
Maintainer: Kontributor NEXORA <https://github.com/hairift/Point-of-Sale>
Homepage: https://github.com/hairift/Point-of-Sale
Description: Enterprise All-in-One Offline-First Point of Sale
 NEXORA adalah platform kasir dan manajemen bisnis desktop yang beroperasi
 secara luring penuh menggunakan .NET 8 LTS, Avalonia UI, dan SQLCipher AES-256.
EOF

cat > "$PKG_ROOT/DEBIAN/postinst" <<'EOF'
#!/bin/sh
set -e
command -v update-desktop-database >/dev/null 2>&1 && update-desktop-database -q /usr/share/applications || true
command -v gtk-update-icon-cache >/dev/null 2>&1 && gtk-update-icon-cache -q -t /usr/share/icons/hicolor || true
exit 0
EOF
chmod 0755 "$PKG_ROOT/DEBIAN/postinst"

cat > "$PKG_ROOT/DEBIAN/postrm" <<'EOF'
#!/bin/sh
set -e
command -v update-desktop-database >/dev/null 2>&1 && update-desktop-database -q /usr/share/applications || true
command -v gtk-update-icon-cache >/dev/null 2>&1 && gtk-update-icon-cache -q -t /usr/share/icons/hicolor || true
exit 0
EOF
chmod 0755 "$PKG_ROOT/DEBIAN/postrm"

mkdir -p "$OUT_DIR"
dpkg-deb --root-owner-group --build "$PKG_ROOT" "$OUT_DIR/nexora_${VERSI}_${ARCH}.deb"
echo "Paket DEB selesai dibuat: $OUT_DIR/nexora_${VERSI}_${ARCH}.deb"
