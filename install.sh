#!/bin/bash
# Installs or updates NotchHub for Mac in the Applications folder, then opens it.
#
#   curl -fsSL https://raw.githubusercontent.com/Hunnuz13/NotchHub/main/install.sh | bash
#
# An app downloaded this way opens without macOS's "could not verify" message, which
# browsers trigger by marking downloads. Run the same command again to update.
set -euo pipefail

URL="https://github.com/Hunnuz13/NotchHub/releases/latest/download/NotchHub-macOS.zip"

if [ "$(uname)" != "Darwin" ]; then
  echo "This installer is for Mac. On Windows, download NotchHub from https://github.com/Hunnuz13/NotchHub/releases/latest" >&2
  exit 1
fi

# /Applications, or ~/Applications for accounts that cannot write there
DEST="/Applications"
if [ ! -w "$DEST" ]; then DEST="$HOME/Applications"; mkdir -p "$DEST"; fi

TMP="$(mktemp -d)"
trap 'rm -rf "$TMP"' EXIT

echo "Downloading NotchHub…"
curl -fL --progress-bar "$URL" -o "$TMP/NotchHub.zip"
ditto -x -k "$TMP/NotchHub.zip" "$TMP"
if [ ! -d "$TMP/NotchHub.app" ]; then
  echo "The download did not contain NotchHub.app. Please try again later." >&2
  exit 1
fi

if pgrep -x NotchHub >/dev/null; then
  echo "Closing the running NotchHub…"
  pkill -x NotchHub || true
  sleep 1
fi

rm -rf "$DEST/NotchHub.app"
mv "$TMP/NotchHub.app" "$DEST/"
# In case the zip itself was marked as downloaded
xattr -dr com.apple.quarantine "$DEST/NotchHub.app" 2>/dev/null || true

VERSION="$(/usr/libexec/PlistBuddy -c 'Print CFBundleShortVersionString' "$DEST/NotchHub.app/Contents/Info.plist")"
echo "NotchHub $VERSION is installed in $DEST and opening now."
echo "Allow Location (for prayer times) and Notifications (for reminders) when macOS asks."
open "$DEST/NotchHub.app"
