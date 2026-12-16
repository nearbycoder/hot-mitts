#!/usr/bin/env bash
# Shoots a small scene for the trailer in the windowless editor, 30 pictures a second: tools/film.sh SCENE SECONDS [STAGE [RUN]]
# Scenes are in game/Assets/Editor/DevFilm.cs, stages are valleys the robot has played (see stage.sh). Result: build/film/SCENE.mp4
set -euo pipefail
cd "$(dirname "$0")/.."; size="${SIZE:-1920 1080}"
if [[ -n "${3:-}" ]]; then export STAGE="$3 ${4:-a}"; fi
tools/look.sh "Size $size" ${UI:+Interface} 1 "DevFilm.Roll $1 $2"
for _ in $(seq 1 900); do [[ "$(tools/editor.sh call DevFilm.Rolling)" == cut ]] && break; sleep 1; done
ffmpeg -y -v error -framerate 30 -i "build/film/$1/%05d.jpg" -c:v libx264 -crf 15 -preset fast -pix_fmt yuv420p "build/film/$1.mp4"
ls -la "build/film/$1.mp4" | awk '{print $5, $9}'
