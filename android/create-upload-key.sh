#!/usr/bin/env bash
# Creates the upload key that signs the BESTI app for Google Play (run ONCE).
# The key lives OUTSIDE the repo. Keep it and its password safe (Passwords app):
# without it no update can be uploaded until Google support resets the upload key.
set -euo pipefail

KEY_DIR="$(cd "$(dirname "$0")/../.." && pwd)/besti-android-nokkel"
KEY_FILE="$KEY_DIR/besti-upload.keystore"

if [ -f "$KEY_FILE" ]; then
    echo "The key already exists: $KEY_FILE"
    exit 0
fi

# keytool comes with the JDK that Bubblewrap installed (path saved in ~/.bubblewrap/config.json)
JDK_PATH="$(node -p "require(process.env.HOME + '/.bubblewrap/config.json').jdkPath")"
KEYTOOL="$(find "$JDK_PATH" -name keytool -type f | head -n 1)"

mkdir -p "$KEY_DIR"
# keytool asks for the password itself, so it never shows up on screen or in history
"$KEYTOOL" -genkeypair -v \
    -keystore "$KEY_FILE" \
    -alias besti \
    -keyalg RSA -keysize 2048 -validity 10000 \
    -dname "CN=BESTI, O=BESTI, C=NO"

echo "Key saved: $KEY_FILE"
