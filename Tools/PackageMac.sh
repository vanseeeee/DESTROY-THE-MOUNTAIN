#!/bin/bash
# Only called for a freshly built local development player.
set -euo pipefail
app=${DTM_MAC_APP:?missing player path}
folder=$(dirname "$app")
zip="$(dirname "$folder")/DestroyTheMountain-$(basename "$folder").zip"
plist="$app/Contents/Info.plist"
fail() { echo "$*" >&2; exit 1; }
[[ -d "$app/Contents/Resources/Data" && -s "$plist" ]] || fail "Incomplete Unity .app"
[[ ! -e "$zip" && ! -e "$zip.partial" ]] || fail "Archive already exists"
exe=$(plutil -extract CFBundleExecutable raw -o - "$plist")
[[ -n "$exe" && "$exe" != */* ]] || fail "Invalid bundle executable"
binary="$app/Contents/MacOS/$exe"
[[ -x "$binary" ]] || fail "Missing executable"
file -b "$binary" | grep -qw arm64 || fail "Player has no Apple Silicon slice. Select Apple Silicon in the macOS Build Profile."
plutil -extract NSMicrophoneUsageDescription raw -o - "$plist" | grep -q '[^[:space:]]' || fail "Missing microphone description"

# Unity signs the local player. If the LAN prompt needs adding, renew that
# local signature and keep the Unity entitlements. Never replace a Developer ID.
if ! plutil -extract NSLocalNetworkUsageDescription raw -o - "$plist" >/dev/null 2>&1; then
    details=$(codesign -dv "$app" 2>&1 || true)
    if [[ "$details" == *TeamIdentifier=* && "$details" != *TeamIdentifier=not\ set* ]]; then
        fail "Add NSLocalNetworkUsageDescription before signing with a distribution identity."
    fi
    plutil -insert NSLocalNetworkUsageDescription -string "Локальная сеть нужна для совместной игры с друзьями." "$plist"
    if codesign -d "$app" 2>/dev/null; then
        codesign --force --sign - --preserve-metadata=entitlements "$app"
    else
        codesign --sign - "$app"
    fi
fi
codesign --verify --deep --strict "$app"
ditto -c -k --sequesterRsrc --keepParent "$app" "$zip.partial"
unzip -tq "$zip.partial" >/dev/null
mv "$zip.partial" "$zip"
printf 'macOS arm64\n%s\n' "$(basename "$zip")" > "$folder/BUILD_OK.txt"
