#!/usr/bin/env bash
# A desk is a second copy of the project with a Unity editor of its own, so that two people can work at the same time.
#   tools/desk.sh open NAME PORT      copies the project to build/desks/NAME and starts its editor there
#   tools/desk.sh take NAME FILE...   brings everything new from the project to the desk, except the files you are working on
#   tools/desk.sh give NAME FILE...   puts files of the desk into the project
#   tools/desk.sh close NAME          stops its editor and deletes the desk
set -euo pipefail
cd "$(dirname "$0")/.."; cmd="${1:-}"; name="${2:-}"; desk="$PWD/build/desks/$name"; [[ -n "$name" ]] || { sed -n 2,6p "$0"; exit 1; }
case "$cmd" in
  open) [[ -d "$desk/game" ]] || { mkdir -p "$desk/game"; for d in Assets Packages ProjectSettings Library; do cp -a --reflink=auto "game/$d" "$desk/game/"; done; cp -a tools "$desk/"; rm -rf "$desk/game/Library/"*Lock* "$desk/game/Temp"; }
    echo "$3" > "$desk/port"; (cd "$desk" && unset HOTMITTS_REMOTE GAME_PROJECT && tools/editor.sh start) ;;
  take) shift 2; skip=(); for f in "$@"; do skip+=(--exclude "/${f#game/}" --exclude "/${f#game/}.meta"); done; rsync -a "${skip[@]}" game/Assets "$desk/game/"; rsync -a tools "$desk/" ;;
  give) shift 2; for f in "$@"; do mkdir -p "$(dirname "$f")"; cp -a "$desk/$f" "$f"; [[ ! -f "$desk/$f.meta" || -f "$f.meta" ]] || cp -a "$desk/$f.meta" "$f.meta"; echo "gave $f"; done ;;
  close) (cd "$desk" && tools/editor.sh stop) || true; sleep 2; rm -rf "$desk" ;;
esac
