#!/usr/bin/env bash
# Runs a Unity editor without a window and talks to it.
#   tools/editor.sh start | stop | refresh | play | leave | log [n] | call Type.Method [args...]
set -euo pipefail
cd "$(dirname "$0")/.."
project="${GAME_PROJECT:-$PWD/game}"; port="${HOTMITTS_REMOTE:-$(cat port 2>/dev/null || echo 7711)}"; url="http://127.0.0.1:$port"
version=$(sed -n 's/^m_EditorVersion: //p' game/ProjectSettings/ProjectVersion.txt)
unity="${UNITY:-$HOME/Unity/Hub/Editor/$version/Editor/Unity}"
ready() { for _ in $(seq 1 "${1:-600}"); do s=$(curl -s -m 5 "$url/ping" || true); [[ "$s" == ok*compiling=False* ]] && { echo "$s"; return 0; }; kill -0 "$(cat "$project/Temp/remote.pid" 2>/dev/null || echo 0)" 2>/dev/null || { echo "editor is gone"; grep -a -E 'error CS|Exception|Fatal|failed' "$project/Logs/remote.log" | sort -u | head -20; return 1; }; sleep .5; done; echo timeout; return 1; }
case "${1:-}" in
  start) mkdir -p "$project/Temp" "$project/Logs"
    HOTMITTS_REMOTE=$port setsid nohup "$unity" -batchmode -projectPath "$project" ${UNITY_ARGS:-} -logFile "$project/Logs/remote.log" > /dev/null 2>&1 < /dev/null &
    sleep 3; mkdir -p "$project/Temp"; pgrep -f -- "-projectPath $project" | head -1 > "$project/Temp/remote.pid"; ready 1200 ;;
  stop) curl -s -m 5 "$url/call?m=UnityEditor.EditorApplication.Exit&a=0" > /dev/null || true; sleep 1; pkill -f -- "-batchmode -projectPath $project" || true ;;
  refresh) curl -s -m 300 "$url/refresh" > /dev/null || true; sleep .7; ready; [[ $(curl -s "$url/ping") == *failed=False* ]] || { tac "$project/Logs/remote.log" | awk '/Compil/{n++} n>40{exit} {print}' | grep -a 'error CS' | sort -u | head -40; exit 1; } ;;
  play) curl -s "$url/play"; for _ in $(seq 1 240); do [[ $(curl -s -m 5 "$url/ping" || true) == *playing=True*compiling=False* ]] && exit 0; sleep .25; done; exit 1 ;;
  leave) curl -s "$url/stop"; sleep .5; ready ;;
  log) curl -s "$url/log" | tail -n "${2:-40}" ;;
  call) m=$2; shift 2; q="m=$m"; for a in "$@"; do q+="&a=$(python3 -c 'import sys,urllib.parse as u; print(u.quote(sys.argv[1], safe=""))' "$a")"; done; curl -s -m "${WAIT:-600}" "$url/call?$q"; echo ;;
  *) sed -n 2,4p "$0" ;;
esac
