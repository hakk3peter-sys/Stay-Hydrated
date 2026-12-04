#!/bin/bash
# Baut Trinkerinnerung.app, kopiert sie nach ~/Applications und startet sie.
set -e
cd "$(dirname "$0")"

if ! command -v swiftc >/dev/null 2>&1; then
    echo "Swift-Compiler fehlt. Bitte einmal ausführen:  xcode-select --install"
    echo "Danach dieses Skript erneut starten."
    exit 1
fi

APP="Trinkerinnerung.app"
rm -rf "$APP"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"

echo "→ Kompiliere …"
swiftc -O -swift-version 5 main.swift \
    -o "$APP/Contents/MacOS/Trinkerinnerung" \
    -framework Cocoa -framework Carbon -framework ServiceManagement

cp Info.plist "$APP/Contents/Info.plist"
codesign --force --deep -s - "$APP" >/dev/null 2>&1 || true

DEST="$HOME/Applications"
mkdir -p "$DEST"
pkill -x Trinkerinnerung 2>/dev/null || true
rm -rf "$DEST/$APP"
cp -R "$APP" "$DEST/"

echo "→ Fertig: $DEST/$APP"
open "$DEST/$APP"
echo "Das 💧 erscheint jetzt oben in deiner Menüleiste."
