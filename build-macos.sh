#!/usr/bin/env bash
# Builds Lumio.app for Macs with Apple silicon (Intel Macs are not supported).
# Output: dist/macos/Lumio.app and dist/macos/Lumio-macOS-<version>-<arch>.zip
set -euo pipefail

RID="osx-arm64"
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cd "$ROOT"

if ! command -v dotnet >/dev/null 2>&1 && [ -x "$HOME/.dotnet/dotnet" ]; then
    export DOTNET_ROOT="$HOME/.dotnet"
    export PATH="$HOME/.dotnet:$PATH"
fi

VERSION="$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' Directory.Build.props)"
OUT="$ROOT/dist/macos"
PUBLISH="$OUT/publish-$RID"
APP="$OUT/Lumio.app"

echo "==> Lumio $VERSION fuer $RID veroeffentlichen"
rm -rf "$PUBLISH" "$APP"
dotnet publish src/Lumio.App.Avalonia/Lumio.App.Avalonia.csproj \
    -c Release -r "$RID" --self-contained true \
    -p:UseAppHost=true -o "$PUBLISH"

echo "==> App-Bundle erstellen"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"
cp -R "$PUBLISH/." "$APP/Contents/MacOS/"

# ffmpeg (webcam, video sound, MP4) and gphoto2 (DSLR) ship inside the app, so the user only has to start it.
# Taken from this build Mac's Homebrew; dylibbundler copies their libraries next to them.
TOOLS="$APP/Contents/Resources/tools"
if [ "$(uname -m)" != "arm64" ]; then
    echo "Lumio fuer macOS wird auf einem Mac mit Apple-Chip gebaut (ffmpeg/gphoto2 kommen aus dessen Homebrew)." >&2
    exit 1
fi
if command -v brew >/dev/null 2>&1; then
    for formula in ffmpeg gphoto2 dylibbundler; do
        brew list "$formula" >/dev/null 2>&1 || brew install "$formula"
    done
    echo "==> ffmpeg und gphoto2 einbetten"
    BREW="$(brew --prefix)"
    mkdir -p "$TOOLS/bin" "$TOOLS/lib"
    cp -L "$BREW/bin/ffmpeg" "$BREW/bin/gphoto2" "$TOOLS/bin/"

    # libgphoto2 loads camera drivers (camlibs) and USB/PTP port drivers (iolibs) as plugins at runtime
    GP="$(brew --prefix libgphoto2)/lib"
    for plugins in libgphoto2 libgphoto2_port; do
        src="$(find "$GP/$plugins" -mindepth 1 -maxdepth 1 -type d | head -1)"
        mkdir -p "$TOOLS/$plugins/$(basename "$src")"
        cp -L "$src"/*.so "$TOOLS/$plugins/$(basename "$src")/"
    done

    # Everything resolves its libraries from Resources/tools/lib (binaries and plugins are both one level below)
    FIX=()
    for f in "$TOOLS"/bin/* "$TOOLS"/libgphoto2*/*/*.so; do
        chmod u+w "$f"
        FIX+=(-x "$f")
    done
    dylibbundler -of -b "${FIX[@]}" -d "$TOOLS/lib" -p "@loader_path/../lib/" >/dev/null
    # Plugins sit two levels below tools/: point them at ../../lib
    for f in "$TOOLS"/libgphoto2*/*/*.so; do
        otool -L "$f" | awk '/@loader_path\/..\/lib\//{print $1}' | while read -r dep; do
            install_name_tool -change "$dep" "${dep/@loader_path\/..\/lib\//@loader_path/../../lib/}" "$f" 2>/dev/null
        done
    done

    # Modified binaries lose their signature; Apple silicon refuses to run unsigned code
    find "$TOOLS" -type f \( -perm -u+x -o -name "*.dylib" -o -name "*.so" \) -exec codesign --force --sign - {} \; 2>/dev/null
else
    echo "Hinweis: Homebrew fehlt - Lumio.app wird ohne ffmpeg/gphoto2 gebaut (nur Testkamera, CUPS-Druck)."
fi

# App icon (.icns) from the logo
ICONSET="$OUT/Lumio.iconset"
rm -rf "$ICONSET" && mkdir -p "$ICONSET"
for size in 16 32 128 256 512; do
    sips -s format png -z $size $size assets/logo.png --out "$ICONSET/icon_${size}x${size}.png" >/dev/null
    sips -s format png -z $((size * 2)) $((size * 2)) assets/logo.png --out "$ICONSET/icon_${size}x${size}@2x.png" >/dev/null
done
iconutil -c icns "$ICONSET" -o "$APP/Contents/Resources/Lumio.icns"
rm -rf "$ICONSET"

cat > "$APP/Contents/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleDevelopmentRegion</key><string>en</string>
    <key>CFBundleLocalizations</key><array><string>en</string><string>de</string></array>
    <key>CFBundleName</key><string>Lumio</string>
    <key>CFBundleDisplayName</key><string>Lumio</string>
    <key>CFBundleIdentifier</key><string>io.github.mazls.lumio</string>
    <key>CFBundleVersion</key><string>$VERSION</string>
    <key>CFBundleShortVersionString</key><string>$VERSION</string>
    <key>CFBundleExecutable</key><string>Lumio</string>
    <key>CFBundleIconFile</key><string>Lumio</string>
    <key>CFBundlePackageType</key><string>APPL</string>
    <key>LSMinimumSystemVersion</key><string>12.0</string>
    <key>LSApplicationCategoryType</key><string>public.app-category.photography</string>
    <key>NSHighResolutionCapable</key><true/>
    <key>NSCameraUsageDescription</key><string>Lumio uses the camera to take the photo booth pictures.</string>
    <key>NSMicrophoneUsageDescription</key><string>Lumio records the sound for video messages.</string>
    <key>NSLocalNetworkUsageDescription</key><string>Lumio looks for photo printers such as the Canon Selphy on your Wi-Fi.</string>
    <key>NSBonjourServices</key><array><string>_ipp._tcp</string><string>_ipps._tcp</string></array>
</dict>
</plist>
PLIST

# German permission texts (macOS shows these dialogs in the system language)
mkdir -p "$APP/Contents/Resources/de.lproj" "$APP/Contents/Resources/en.lproj"
cp src/Lumio.App.iOS/Resources/de.lproj/InfoPlist.strings "$APP/Contents/Resources/de.lproj/InfoPlist.strings"
cp src/Lumio.App.iOS/Resources/en.lproj/InfoPlist.strings "$APP/Contents/Resources/en.lproj/InfoPlist.strings"

# Ad-hoc signature: required on Apple silicon; first launch needs right click > "Oeffnen" (not notarized)
codesign --force --deep --sign - "$APP"

ZIP="$OUT/Lumio-macOS-${RID#osx-}.zip"
rm -f "$ZIP"
ditto -c -k --keepParent "$APP" "$ZIP"
rm -rf "$PUBLISH"

echo
echo "Fertig: $APP"
echo "        $ZIP"
echo
[ -d "$TOOLS/bin" ] && echo "ffmpeg und gphoto2 sind eingebettet - Lumio.app muss nur gestartet werden." || true
