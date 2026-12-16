#!/usr/bin/env bash
# Opens a valley that the robot has played up to some point in the windowless editor: tools/stage.sh 55 [run]. Stages: 2 10 25 40 55 70 85 97
cd "$(dirname "$0")/.."; port="${HOTMITTS_REMOTE:-$(cat port 2>/dev/null || echo 7711)}"; home="$HOME/.local/share/hot-mitts-editor-$port"; mkdir -p "$home"
cp "build/sim/${2:-a}.csv.$1.json" "$home/cosy.json"; tools/editor.sh call Dev.Load 0 > /dev/null; sleep 1
for _ in $(seq 1 60); do s=$(tools/editor.sh call Dev.State); [[ "$s" == ready* ]] && break; sleep .5; done; echo "$s"
