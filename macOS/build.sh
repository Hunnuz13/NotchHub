#!/bin/zsh
# Builds NotchHub.app into macOS/build — one app for Apple Silicon and Intel Macs, macOS 13 Ventura or newer.
#   ./build.sh          build the app
#   ./build.sh --zip    also make dist/NotchHub-macOS.zip for a release
#   ICON=light ./build.sh   use the light app icon (dark is the default)
set -e
cd "$(dirname "$0")"
APP=build/NotchHub.app
MIN_MACOS=13.0
VERSION=${VERSION:-1.1.0}

rm -rf "$APP"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources" build/obj

FRAMEWORKS=(-framework AppKit -framework SwiftUI -framework CoreLocation -framework IOKit
            -framework ServiceManagement -framework AVFoundation -framework UserNotifications)
for ARCH in arm64 x86_64; do
  swiftc -O -swift-version 5 -target $ARCH-apple-macos$MIN_MACOS "${FRAMEWORKS[@]}" \
    Sources/*.swift -o build/obj/NotchHub-$ARCH
done
lipo -create build/obj/NotchHub-arm64 build/obj/NotchHub-x86_64 -output "$APP/Contents/MacOS/NotchHub"
rm -rf build/obj

cp "Resources/Icon/AppIcon-${ICON:-dark}.icns" "$APP/Contents/Resources/AppIcon.icns"
# Optional: Athan recordings placed in ./Adhan (makkah.mp3, madinah.mp3, aqsa.mp3, *_fajr.mp3) are bundled
if [ -d Adhan ]; then cp -R Adhan "$APP/Contents/Resources/"; fi

cat > "$APP/Contents/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleName</key><string>NotchHub</string>
  <key>CFBundleDisplayName</key><string>NotchHub</string>
  <key>CFBundleIdentifier</key><string>local.notchhub.app</string>
  <key>CFBundleExecutable</key><string>NotchHub</string>
  <key>CFBundleIconFile</key><string>AppIcon</string>
  <key>CFBundlePackageType</key><string>APPL</string>
  <key>CFBundleShortVersionString</key><string>$VERSION</string>
  <key>CFBundleVersion</key><string>$VERSION</string>
  <key>LSMinimumSystemVersion</key><string>$MIN_MACOS</string>
  <key>LSUIElement</key><true/>
  <key>NSHighResolutionCapable</key><true/>
  <key>NSLocationUsageDescription</key><string>NotchHub uses your location to calculate prayer times.</string>
  <key>NSLocationWhenInUseUsageDescription</key><string>NotchHub uses your location to calculate prayer times.</string>
</dict>
</plist>
PLIST
codesign --force --sign - "$APP"
echo "Built $PWD/$APP"

if [[ "$1" == "--zip" ]]; then
  mkdir -p ../dist
  rm -f ../dist/NotchHub-macOS.zip
  ditto -c -k --keepParent "$APP" ../dist/NotchHub-macOS.zip
  echo "Packed $(cd ..; pwd)/dist/NotchHub-macOS.zip"
fi
