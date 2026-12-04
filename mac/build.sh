#!/bin/bash
# Builds "Stay Hydrated.app", copies it to ~/Applications and launches it.
set -e
cd "$(dirname "$0")"

if ! command -v swiftc >/dev/null 2>&1; then
    echo "Swift compiler not found. Please run once:  xcode-select --install"
    exit 1
fi

APP="Stay Hydrated.app"
rm -rf "$APP"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"

echo "→ Compiling …"
swiftc -O -swift-version 5 -target "$(uname -m)-apple-macos12.0" main.swift Strings.swift \
    -o "$APP/Contents/MacOS/StayHydrated" \
    -framework Cocoa -framework Carbon -framework ServiceManagement

cp Info.plist "$APP/Contents/Info.plist"
codesign --force --deep -s - "$APP" >/dev/null 2>&1 || true

DEST="$HOME/Applications"
mkdir -p "$DEST"
pkill -x StayHydrated 2>/dev/null || true
rm -rf "$DEST/$APP"
cp -R "$APP" "$DEST/"
echo "→ Done: $DEST/$APP"
open "$DEST/$APP"
echo "The 💧 now appears in your menu bar."
