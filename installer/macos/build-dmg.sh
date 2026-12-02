#!/usr/bin/env bash
set -euo pipefail

# Membangun bundel NEXORA.app dan disk image .dmg untuk macOS
# Penggunaan: ./build-dmg.sh <versi> <arch: arm64|x64> <folder_publish> <folder_output>

VERSI="${1:-1.1.0}"
ARCH="${2:-arm64}"
PUBLISH_DIR="${3:?Tentukan folder publish}"
OUT_DIR="${4:-./dist}"
AKAR_REPO="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"

STAGING="$(mktemp -d)"
trap 'rm -rf "$STAGING"' EXIT

DMG_STAGE="$STAGING/dmg"
APP_BUNDLE="$DMG_STAGE/NEXORA.app"
mkdir -p "$APP_BUNDLE/Contents/MacOS" "$APP_BUNDLE/Contents/Resources"

cp -a "$PUBLISH_DIR/." "$APP_BUNDLE/Contents/MacOS/"
chmod +x "$APP_BUNDLE/Contents/MacOS/Nexora.Desktop"

sed "s/__VERSI__/${VERSI}/g" "$AKAR_REPO/installer/macos/Info.plist" > "$APP_BUNDLE/Contents/Info.plist"

if [ -f "$AKAR_REPO/assets/branding/nexora.icns" ]; then
  cp "$AKAR_REPO/assets/branding/nexora.icns" "$APP_BUNDLE/Contents/Resources/nexora.icns"
elif command -v sips >/dev/null 2>&1 && command -v iconutil >/dev/null 2>&1; then
  ICONSET="$STAGING/nexora.iconset"
  mkdir -p "$ICONSET"
  SRC_PNG="$AKAR_REPO/assets/branding/nexora-icon-512.png"
  for sz in 16 32 128 256 512; do
    sips -z "$sz" "$sz" "$SRC_PNG" --out "$ICONSET/icon_${sz}x${sz}.png" >/dev/null
    sz2=$((sz * 2))
    [ "$sz2" -le 512 ] && sips -z "$sz2" "$sz2" "$SRC_PNG" --out "$ICONSET/icon_${sz}x${sz}@2x.png" >/dev/null
  done
  iconutil -c icns "$ICONSET" -o "$APP_BUNDLE/Contents/Resources/nexora.icns"
fi

cp "$AKAR_REPO/LICENSE" "$APP_BUNDLE/Contents/Resources/LICENSE.txt"
cp "$AKAR_REPO/THIRD_PARTY_LICENSES.md" "$APP_BUNDLE/Contents/Resources/"
cp "$AKAR_REPO/ASSETS_LICENSES.md" "$APP_BUNDLE/Contents/Resources/"

# Penandatanganan ad-hoc wajib pada macOS Apple Silicon (arm64) agar kernel mengizinkan eksekusi
if command -v codesign >/dev/null 2>&1; then
  find "$APP_BUNDLE/Contents/MacOS" -type f \( -name "*.dylib" -o -name "*.so" \) -exec codesign --force --sign - {} +
  codesign --force --deep --sign - "$APP_BUNDLE"
fi

ln -s /Applications "$DMG_STAGE/Applications"
cp "$AKAR_REPO/installer/macos/install-macos.sh" "$DMG_STAGE/Buka_Terminal_Jika_Diblokir_Gatekeeper.command"
chmod +x "$DMG_STAGE/Buka_Terminal_Jika_Diblokir_Gatekeeper.command"

mkdir -p "$OUT_DIR"
SUFFIX="macOS-${ARCH}"
DMG_OUT="$OUT_DIR/Nexora-v${VERSI}-${SUFFIX}.dmg"
for coba in 1 2 3; do
  if hdiutil create \
    -volname "NEXORA ${VERSI}" \
    -srcfolder "$DMG_STAGE" \
    -ov \
    -format UDZO \
    "$DMG_OUT"; then
    break
  fi
  echo "hdiutil sibuk (percobaan $coba/3), mencoba ulang..."
  sleep 3
  [ "$coba" -eq 3 ] && exit 1
done

echo "Disk image DMG selesai dibuat: $OUT_DIR/Nexora-v${VERSI}-${SUFFIX}.dmg"
