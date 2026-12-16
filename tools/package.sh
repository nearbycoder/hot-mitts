#!/usr/bin/env bash
# Packs the finished players from tools/build.sh into the files of a release, with checksums.
#
#   tools/package.sh            build/release/* -> build/assets/HotMitts-*
#
# The iOS apps come from a Mac: tools/ios.sh turns the Xcode projects into build/release/ios-app and ios-simulator-app. They are left out if they are not there.
set -euo pipefail
cd "$(dirname "$0")/.."
for tool in rsync 7z unzip tar sha256sum; do command -v $tool > /dev/null || { echo "This needs the program $tool." >&2; exit 1; }; done
name=HotMitts from="${GAME_BUILD_DIR:-$PWD/build/release}" out="$PWD/build/assets"
work=$(mktemp -d "${TMPDIR:-/tmp}/mitts.XXXXXX"); trap 'rm -rf "$work"' EXIT
rm -rf "$out"; mkdir -p "$out"

copy() { mkdir -p "$2"; rsync -a --exclude .DS_Store --exclude '*.pdb' --exclude '*.dSYM' --exclude '*BackUpThisFolder*' --exclude '*DoNotShip*' --exclude '*_BurstDebugInformation*' "$1/" "$2/"; }

pack() { 7z a -tzip -mx9 -snl -bso0 -bsp0 "$out/$1" "${@:2}"; } # keeps links and the right to run, which the Mac app needs

app=$(ls -d "$from"/mac/*.app); copy "$app" "$work/mac/$(basename "$app")"
(cd "$work/mac" && pack "$name-macOS.zip" ./*.app)

copy "$from/windows" "$work/windows/$name"; test -s "$work/windows/$name/$name.exe"
(cd "$work/windows" && pack "$name-Windows.zip" "$name")

copy "$from/linux" "$work/linux/$name"; chmod +x "$work/linux/$name/$name.x86_64"
(cd "$work/linux" && tar --owner=root:0 --group=root:0 -czf "$out/$name-Linux.tar.gz" "$name")

install -m 644 "$from/android/$name.apk" "$out/$name-Android.apk"

if [[ -d "$from/ios-app" ]]; then
  copy "$from/ios-app" "$work/phone/Payload"; test -z "$(find "$work/phone" -name embedded.mobileprovision)"
  (cd "$work/phone" && pack "$name-iOS-unsigned.ipa" Payload)
fi
if [[ -d "$from/ios-simulator-app" ]]; then copy "$from/ios-simulator-app" "$work/simulator"; (cd "$work/simulator" && pack "$name-iOS-Simulator.zip" ./*.app); fi

copy "$from/web" "$work/web/$name-Web"; cp docs/Web.txt "$work/web/$name-Web/README.txt"
(cd "$work/web" && pack "$name-Web.zip" "$name-Web")

cd "$out"
for file in *.zip *.ipa *.apk; do [[ ! -e "$file" ]] || unzip -tq "$file" > /dev/null; done
tar -tzf "$name-Linux.tar.gz" > /dev/null
sha256sum "$name"-* > SHA256SUMS.txt
ls -lh | awk 'NR > 1 { print $5, $9 }'
