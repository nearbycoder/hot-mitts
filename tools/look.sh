#!/usr/bin/env bash
# STAGE=55 starts in a valley that the robot has played to 55 % (see stage.sh), TITLE=1 stays on the title.
# Reloads the scripts, starts the game in the windowless editor and runs "Dev" commands, one per argument: tools/look.sh "Go 0 12 0 14 7" "Shot one" "DevStory.Ride"
cd "$(dirname "$0")/.."; tools/editor.sh leave > /dev/null; tools/editor.sh refresh || exit 1; tools/editor.sh play > /dev/null
for _ in $(seq 1 120); do s=$(tools/editor.sh call Dev.State); [[ "$s" == ready* ]] && break; sleep .5; done; if [[ -n "${STAGE:-}" ]]; then tools/stage.sh $STAGE; elif [[ -z "${TITLE:-}" ]]; then tools/editor.sh call Dev.Play > /dev/null; fi
for c in "$@"; do if [[ "$c" =~ ^[0-9.]+$ ]]; then sleep "$c"; else read -ra w <<< "$c"; m=${w[0]}; [[ "$m" == *.* ]] || m="Dev.$m"; tools/editor.sh call "$m" "${w[@]:1}"; fi; done
grep -a "Shader error" game/Logs/remote.log | sort -u | tail -5; tools/editor.sh log 400 | grep -aE "Exception|Error:" | sort | uniq -c | head
