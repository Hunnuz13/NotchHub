#!/bin/zsh
# Builds NotchHub.app into macOS/build — one app for Apple Silicon and Intel Macs, macOS 13 Ventura or newer.
#   ./build.sh          build the app
#   ./build.sh --zip    also make dist/NotchHub-macOS.zip for a release
#   ./build.sh --dmg    also make dist/NotchHub-macOS.dmg (drag NotchHub to Applications)
#   ICON=dark ./build.sh    the dark icon on Macs older than macOS 26 (light is the default)
set -e
cd "$(dirname "$0")"
APP=build/NotchHub.app
MIN_MACOS=13.0
VERSION=${VERSION:-1.4.4}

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

cp "Resources/Icon/AppIcon-${ICON:-light}.icns" "$APP/Contents/Resources/AppIcon.icns"
# The icon that follows light and dark mode (macOS 26 and newer) needs Apple's asset tool, which comes with
# Xcode. Without it the app keeps the one icon above.
ICON_NAME=""
if xcrun --find actool >/dev/null 2>&1; then
  mkdir -p build/icon
  xcrun actool Resources/Icon/AppIcon.icon --compile build/icon --output-format human-readable-text --notices --warnings \
    --output-partial-info-plist build/icon/partial.plist --app-icon AppIcon --include-all-app-icons \
    --enable-on-demand-resources NO --development-region en --target-device mac \
    --minimum-deployment-target $MIN_MACOS --platform macosx || true
  if [[ -f build/icon/Assets.car ]]; then
    cp build/icon/Assets.car "$APP/Contents/Resources/Assets.car"
    ICON_NAME="  <key>CFBundleIconName</key><string>AppIcon</string>"
    echo "App icon: light and dark (Assets.car)"
    xcrun assetutil --info build/icon/Assets.car 2>/dev/null | grep -E '"(Appearance|Name|RenditionName)"' | sort | uniq -c || true
  else
    echo "App icon: actool made no Assets.car, so the app keeps one icon"
  fi
  rm -rf build/icon
fi
# The built-in Athan recordings (makkah, madinah, aqsa, makkah_fajr)
cp -R Resources/Adhan "$APP/Contents/Resources/"

# Now Playing: the MediaRemote Adapter (BSD 3-Clause, ThirdParty/mediaremote-adapter). The system's
# /usr/bin/perl loads this framework, so it is bundled but not linked.
MRA=ThirdParty/mediaremote-adapter
FW="$APP/Contents/Frameworks/MediaRemoteAdapter.framework"
mkdir -p "$FW/Versions/A/Resources"
clang -dynamiclib -fobjc-arc -fvisibility=default -O2 -arch arm64 -arch x86_64 -mmacosx-version-min=$MIN_MACOS \
  -I$MRA/include -I$MRA/src $MRA/src/adapter/*.m $MRA/src/private/*.m $MRA/src/utility/*.m \
  -framework Foundation -framework AppKit -framework UniformTypeIdentifiers \
  -install_name @rpath/MediaRemoteAdapter.framework/Versions/A/MediaRemoteAdapter \
  -o "$FW/Versions/A/MediaRemoteAdapter"
ln -s A "$FW/Versions/Current"
ln -s Versions/Current/MediaRemoteAdapter "$FW/MediaRemoteAdapter"
ln -s Versions/Current/Resources "$FW/Resources"
cat > "$FW/Versions/A/Resources/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleExecutable</key><string>MediaRemoteAdapter</string>
  <key>CFBundleIdentifier</key><string>com.vandenbe.MediaRemoteAdapter</string>
  <key>CFBundleName</key><string>MediaRemoteAdapter</string>
  <key>CFBundlePackageType</key><string>FMWK</string>
  <key>CFBundleShortVersionString</key><string>0.1</string>
  <key>CFBundleVersion</key><string>0.1.0</string>
</dict>
</plist>
PLIST
codesign --force --sign - "$FW"
cp $MRA/bin/mediaremote-adapter.pl "$APP/Contents/Resources/"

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
$ICON_NAME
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

if [[ " $* " == *" --zip "* ]]; then
  mkdir -p ../dist
  rm -f ../dist/NotchHub-macOS.zip
  ditto -c -k --keepParent "$APP" ../dist/NotchHub-macOS.zip
  echo "Packed $(cd ..; pwd)/dist/NotchHub-macOS.zip"
fi

if [[ " $* " == *" --dmg "* ]]; then
  mkdir -p ../dist
  rm -f ../dist/NotchHub-macOS.dmg
  STAGE=$(mktemp -d)
  cp -R "$APP" "$STAGE/"
  ln -s /Applications "$STAGE/Applications"
  hdiutil create -volname "NotchHub" -srcfolder "$STAGE" -ov -format UDZO ../dist/NotchHub-macOS.dmg >/dev/null
  rm -rf "$STAGE"
  echo "Packed $(cd ..; pwd)/dist/NotchHub-macOS.dmg"
fi
