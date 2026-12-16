#!/usr/bin/env bash
# Builds Hot Mitts. Unity runs without a window, and every platform gets its own copy of the project so they can build side by side.
#
#   tools/build.sh                    everything that can be built here
#   tools/build.sh web linux          only these: web linux windows mac android ios ios-simulator
#
# UNITY           the editor, if it is not where Unity Hub puts it
# GAME_BUILD_DIR  where the players go (build/release)
# GAME_WEB_CODE   BuildTimes for a quick web build, RuntimeSpeedLTO for the release
set -euo pipefail
cd "$(dirname "$0")/.."
root=$PWD version=$(sed -n 's/^m_EditorVersion: //p' game/ProjectSettings/ProjectVersion.txt)
case "$(uname)" in Darwin) hub="/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity" engines="/Applications/Unity/Hub/Editor/$version/PlaybackEngines" ;; *) hub="$HOME/Unity/Hub/Editor/$version/Editor/Unity" engines="$HOME/Unity/Hub/Editor/$version/Editor/Data/PlaybackEngines" ;; esac
unity="${UNITY:-$hub}"
export GAME_BUILD_DIR="${GAME_BUILD_DIR:-$root/build/release}"
mkdir -p "$GAME_BUILD_DIR"

run() { # <platform> <build target> <method>
  local log="$GAME_BUILD_DIR/$1.log" copy="$root/build/projects/$1"
  mkdir -p "$copy"
  rsync -a --delete --exclude /Library --exclude /Temp --exclude /Logs --exclude /UserSettings --exclude /Screenshots --exclude '*.gen.*' game/ "$copy/"
  [[ -d "$copy/Library" || ! -d game/Library ]] || rsync -a --exclude 'Bee' --exclude 'PlayerDataCache' --exclude '*.lock' --exclude 'ilpp.pid' game/Library/ "$copy/Library/"
  "$unity" -batchmode -quit -projectPath "$copy" -buildTarget "$2" -executeMethod "BuildGame.$3" -logFile "$log" || { echo "$1 failed:"; grep -a -i -E 'error|exception|failed' "$log" | cut -c1-300 | sort -u | tail -30; return 1; }
  grep -a -m1 '\[BuildGame\]' "$log"
}

android() {
  # The signing key lives outside the repository. Keep a copy of it: updates have to be signed with the same one.
  local keys="${HOTMITTS_SIGNING:-$HOME/.config/hot-mitts/signing}"
  export JAVA_HOME="${JAVA_HOME:-$engines/AndroidPlayer/OpenJDK}"
  (umask 077; mkdir -p "$keys")
  case "$(cd "$keys" && pwd -P)/" in "$root/"*) echo "Keep the signing folder outside of this repository." >&2; return 1 ;; esac
  if [[ ! -f "$keys/mitts.keystore" && ! -f "$keys/passphrase" ]]; then
    (umask 077; openssl rand -hex 32 > "$keys/passphrase"
     "$JAVA_HOME/bin/keytool" -genkeypair -noprompt -alias mitts -keyalg RSA -keysize 4096 -sigalg SHA256withRSA -validity 14600 -storetype PKCS12 -keystore "$keys/mitts.keystore" -storepass:file "$keys/passphrase" -keypass:file "$keys/passphrase" -dname "CN=Hot Mitts, O=Nearby Games")
  fi
  [[ -s "$keys/mitts.keystore" && -s "$keys/passphrase" ]] || { echo "The signing folder $keys is incomplete." >&2; return 1; }
  # Unity writes the passphrase into its Gradle project and its build plans and leaves it there. The next build makes these files again.
  trap "grep -rlF --null -f '$keys/passphrase' '$root/build/projects/android/Library/Bee' | xargs -0 rm -f" EXIT
  ANDROID_KEYSTORE="$keys/mitts.keystore" ANDROID_KEY_ALIAS=mitts ANDROID_KEYSTORE_PASS="$(cat "$keys/passphrase")" run android Android Android
}

one() {
  case "$1" in
    web) run web WebGL Web ;;
    linux) run linux StandaloneLinux64 Linux ;;
    windows) run windows StandaloneWindows64 Windows ;;
    mac) run mac StandaloneOSX Mac ;;
    android) android ;;
    ios) run ios iOS iOS ;;
    ios-simulator) run ios-simulator iOS iOSSimulator ;;
    *) echo "There is no platform called $1." >&2; return 2 ;;
  esac
}

[[ $# -gt 0 ]] || set -- web linux windows mac android ios ios-simulator
failed=0; jobs=()
for p in "$@"; do one "$p" & jobs+=($!); done
for j in "${jobs[@]}"; do wait "$j" || failed=1; done
exit $failed
