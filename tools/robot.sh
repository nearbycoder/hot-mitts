#!/usr/bin/env bash
# Lets the robot play a new game in the windowless editor and reports as it goes: tools/robot.sh [times as fast] [real minutes] [mode]
cd "$(dirname "$0")/.."; tools/look.sh "Size 1600 900" Interface 1 "Robot ${1:-8}" | tail -3
for ((i = 0; i < ${2:-10}; i++)); do sleep 60; r=$(tools/editor.sh call Dev.Report); echo "${r%%|*}| ${r##* }"; [[ "$r" == *"THE END"* ]] && break; done; echo "$r"
