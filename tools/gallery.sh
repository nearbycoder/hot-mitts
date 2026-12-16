#!/usr/bin/env bash
# Takes the big pictures of the website with the windowless editor: the gallery, the valley in winter and in spring, and the card for links.
#   tools/gallery.sh shoot     pictures into build/gallery (needs the robot's valleys from tools/sim.sh, see stage.sh; RUN is their name)
#   tools/gallery.sh cut       the chosen ones -> web/pictures
set -euo pipefail
cd "$(dirname "$0")/.."; run="${RUN:-a}" raw=build/gallery shots=build/shots to=web/pictures
if [[ "${1:-}" == shoot ]]; then
  mkdir -p $raw; export SIZE="2560 1440"
  for s in "boom 2.8 40" "crew 3 55" "party 5 85"; do read -r name long stage <<< "$s"; hud=1; [[ $name == party ]] && hud=; UI=$hud tools/film.sh "$name" "$long" "$stage" "$run"; rm -rf "${raw:?}/$name"; mv "build/film/$name" $raw/; done
  STAGE="70 $run" tools/look.sh "Size 2560 1440" Interface 1 "DevPuzzlesb.Meet 8" 3 "Shot g-puzzle" "Give 400 9 2" | tail -1
  STAGE="70 $run" tools/look.sh "Size 2560 1440" Interface 1 "Give 400 9 2" Quilt 5 "Shot g-quilt" | tail -1
  STAGE="55 $run" tools/look.sh "Size 2560 1440" Interface 1 "Go 44 4 80 6 6.8" 2 "Shot g-meadow" | tail -1
  STAGE="2 $run" tools/look.sh "Size 1920 1080" 1 DevFilm.Pair 1 "Shot g-winter" | tail -1; STAGE="100 $run" tools/look.sh "Size 1920 1080" 1 DevFilm.Pair 1 "Shot g-spring" | tail -1; exit
fi
shot() { magick "$1" -crop "${3:-2560x1440+0+0}" +repage -resize '1280x720!' -quality 84 "$to/shot-$2.webp"; }
shot "$raw/boom/${BOOM:-00046}.jpg" 1; shot $shots/g-meadow.jpg 2; shot $shots/g-quilt.jpg 3; shot "$raw/crew/${CREW:-00005}.jpg" 4 2176x1224+0+60; shot $shots/g-puzzle.jpg 5; shot "$raw/party/${PARTY:-00110}.jpg" 6
for s in winter spring; do magick $shots/g-$s.jpg -quality 84 $to/$s.webp; done
magick $shots/g-spring.jpg -resize 1200x -gravity south -crop 1200x630+0+0 +repage \( game/Assets/Resources/Icons/logo.png -resize 440x \) -gravity northwest -geometry +10+8 -composite -quality 88 $to/card.jpg
