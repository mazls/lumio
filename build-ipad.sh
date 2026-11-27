#!/usr/bin/env bash
# Builds Lumio for a real iPad and installs it over USB/WLAN.
#
#   ./build-ipad.sh            build + install on the connected iPad
#   ./build-ipad.sh --sim      build + run in the iPad simulator instead
#
# One-time setup for a real iPad (free Apple ID is enough for testing, apps then expire after 7 days):
#   1. Xcode > Settings > Accounts: sign in with your Apple ID.
#   2. Connect the iPad, trust this Mac, enable Settings > Privacy & Security > Developer Mode.
#   3. In Xcode create any iOS app with bundle id io.github.mazls.lumio, select your team and run it once
#      on the iPad: Xcode then creates the signing certificate and provisioning profile this script uses.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cd "$ROOT"

if ! command -v dotnet >/dev/null 2>&1 && [ -x "$HOME/.dotnet/dotnet" ]; then
    export DOTNET_ROOT="$HOME/.dotnet"
    export PATH="$HOME/.dotnet:$PATH"
fi
dotnet workload list | grep -q '^ios ' || dotnet workload install ios

PROJECT=src/Lumio.App.iOS/Lumio.App.iOS.csproj
BUNDLE_ID=io.github.mazls.lumio

if [ "${1:-}" = "--sim" ]; then
    dotnet build "$PROJECT" -c Debug -r iossimulator-arm64
    APP="src/Lumio.App.iOS/bin/Debug/net10.0-ios/iossimulator-arm64/Lumio.app"
    SIM="$(xcrun simctl list devices available | grep -m1 -E 'iPad (Air|Pro)' | sed -E 's/.*\(([0-9A-F-]{36})\).*/\1/')"
    xcrun simctl boot "$SIM" 2>/dev/null || true
    open -a Simulator
    xcrun simctl install "$SIM" "$APP"
    xcrun simctl launch "$SIM" "$BUNDLE_ID"
    exit 0
fi

echo "==> Lumio fuer iPad bauen (Release, ios-arm64)"
dotnet publish "$PROJECT" -c Release -r ios-arm64 -p:CodesignKey="Apple Development" -p:BuildIpa=true \
    -o "$ROOT/dist/ipad"

APP="$(find src/Lumio.App.iOS/bin/Release/net10.0-ios/ios-arm64 -maxdepth 1 -name 'Lumio.app' | head -1)"
DEVICE="$(xcrun devicectl list devices 2>/dev/null | grep iPad | grep -v simulated | grep -m1 -oE '[0-9A-F]{8}-[0-9A-F-]{20,}' || true)"
if [ -z "$DEVICE" ]; then
    echo "Kein iPad gefunden. Die IPA liegt in dist/ipad - iPad anschliessen und erneut starten."
    exit 0
fi

echo "==> Auf iPad $DEVICE installieren"
xcrun devicectl device install app --device "$DEVICE" "$APP"
xcrun devicectl device process launch --device "$DEVICE" "$BUNDLE_ID" || true
echo "Fertig. Lumio laeuft auf dem iPad."
