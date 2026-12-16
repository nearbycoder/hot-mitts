#!/usr/bin/env bash
# Runs on a Mac with Xcode: turns the Xcode projects from "tools/build.sh ios ios-simulator" into apps.
#
#   tools/ios.sh [FOLDER]     FOLDER/ios and FOLDER/ios-simulator -> FOLDER/ios-app/*.app and FOLDER/ios-simulator-app/*.app
#
# The phone app is not signed. To put it on a phone, sign it with your own Apple account (Xcode, Sideloadly, AltStore).
set -euo pipefail
from="$(cd "${1:-$(dirname "$0")/../build/release}" && pwd)"
[[ "$(uname)" == Darwin ]] || { echo "This needs a Mac with Xcode." >&2; exit 1; }

app() { # <folder> <sdk> <destination>
  local project log="$from/xcode-$1.log"; [[ -d "$from/$1" ]] || return 0
  project=$(ls -d "$from/$1/"*.xcodeproj | head -1); chmod -R u+rwX "$from/$1"; find "$from/$1" -name '*.sh' -exec chmod +x {} +
  xcodebuild -project "$project" -scheme "$(basename "$project" .xcodeproj)" -configuration Release -sdk "$2" -destination "$3" -derivedDataPath "$from/xcode-$1" \
    CODE_SIGNING_ALLOWED=NO CODE_SIGNING_REQUIRED=NO CODE_SIGN_IDENTITY='' ENABLE_USER_SCRIPT_SANDBOXING=NO build > "$log" 2>&1 || { grep -iE 'error:|failed' "$log" | cut -c1-260 | tail -30; return 1; }
  rm -rf "$from/$1-app"; mkdir -p "$from/$1-app"; cp -R "$from/xcode-$1/Build/Products/Release-$2/"*.app "$from/$1-app/"; ls -d "$from/$1-app/"*.app
}

app ios iphoneos 'generic/platform=iOS'
app ios-simulator iphonesimulator 'generic/platform=iOS Simulator'
