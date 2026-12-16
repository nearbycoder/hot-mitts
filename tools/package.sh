#!/usr/bin/env bash
# Packs the finished players from tools/build.sh into the files of a release, with checksums.
#
#   tools/package.sh            build/release/* -> build/assets/HotMitts-*
#
# The iOS apps come from a Mac: tools/ios.sh turns the Xcode projects into build/release/ios-app and ios-simulator-app. They are left out if they are not there.
set -euo pipefail
cd "$(dirname "$0")/.."
name=HotMitts from="${GAME_BUILD_DIR:-$PWD/build/release}" out="$PWD/build/assets"
work=$(mktemp -d "${TMPDIR:-/tmp}/mitts.XXXXXX"); trap 'rm -rf "$work"' EXIT
rm -rf "$out"; mkdir -p "$out"

copy() { mkdir -p "$2"; rsync -a --exclude .DS_Store --exclude '*.pdb' --exclude '*.dSYM' --exclude '*BackUpThisFolder*' --exclude '*DoNotShip*' --exclude '*_BurstDebugInformation*' "$1/" "$2/"; }

app=$(ls -d "$from"/mac/*.app); copy "$app" "$work/mac/$(basename "$app")"
(cd "$work/mac" && zip -Xqry "$out/$name-macOS.zip" ./*.app)

copy "$from/windows" "$work/windows/$name"; test -s "$work/windows/$name/$name.exe"
(cd "$work/windows" && zip -Xqr "$out/$name-Windows.zip" "$name")

copy "$from/linux" "$work/linux/$name"; chmod +x "$work/linux/$name/$name.x86_64"
(cd "$work/linux" && tar --owner=root:0 --group=root:0 -czf "$out/$name-Linux.tar.gz" "$name")

install -m 644 "$from/android/$name.apk" "$out/$name-Android.apk"

if [[ -d "$from/ios-app" ]]; then
  copy "$from/ios-app" "$work/phone/Payload"; test -z "$(find "$work/phone" -name embedded.mobileprovision)"
  (cd "$work/phone" && zip -Xqry "$out/$name-iOS-unsigned.ipa" Payload)
fi
if [[ -d "$from/ios-simulator-app" ]]; then copy "$from/ios-simulator-app" "$work/simulator"; (cd "$work/simulator" && zip -Xqry "$out/$name-iOS-Simulator.zip" ./*.app); fi

copy "$from/web" "$work/web/$name-Web"; cp docs/Web.txt "$work/web/$name-Web/README.txt"
(cd "$work/web" && zip -Xqr "$out/$name-Web.zip" "$name-Web")

cd "$out"
for file in *.zip *.ipa *.apk; do [[ ! -e "$file" ]] || unzip -tq "$file" > /dev/null; done
tar -tzf "$name-Linux.tar.gz" > /dev/null
sha256sum "$name"-* > SHA256SUMS.txt
ls -lh | awk 'NR > 1 { print $5, $9 }'
