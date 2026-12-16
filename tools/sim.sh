#!/usr/bin/env bash
# Measures the pace of the game: a windowless player in which the robot plays the whole story as fast as the processor can.
#
#   tools/sim.sh build                       makes the player (build/sim)
#   tools/sim.sh run NAME [minutes] [mode]   plays; writes build/sim/NAME.csv and .log
set -euo pipefail
cd "$(dirname "$0")/.."
case "$1" in
  build) for f in Helpers/Crew World/IceField World/Loose; do f="game/Assets/Scripts/$f.cs"; grep -q "Art.Blind" "$f" || sed -i "s/Graphics.RenderMeshInstanced(/if (!Art.Blind) Graphics.RenderMeshInstanced(/" "$f"; done
         GAME_BUILD_DIR="$PWD/build/sim" GAME_DEFINES=ROBOT tools/build.sh linux ;;
  run) home="$PWD/build/sim/home-$2"; rm -rf "$home"; mkdir -p "$home"; XDG_DATA_HOME="$home" ROBOT_FILE="$PWD/build/sim/$2.csv" ROBOT_MINUTES="${3:-150}" ROBOT_MODE="${4:-0}" build/sim/linux/HotMitts.x86_64 -batchmode -nographics -logFile "$PWD/build/sim/$2.log" > /dev/null 2>&1; grep '\[robot\]' build/sim/$2.log | tail -2 ;;
esac
