#!/usr/bin/env bash
# Makes the small pictures of the website and of the browser page from the ones in the game.
set -euo pipefail
cd "$(dirname "$0")/.."
icons=game/Assets/Resources/Icons app=game/Assets/Icons to=web/pictures page=game/Assets/WebGLTemplates/Mitts
mkdir -p "$to/patches" web/fonts "$page/boot" "$page/icons"
small() { magick "$1" -resize "$3" -quality 86 -define webp:alpha-quality=90 "$2"; }

for f in "$icons"/p_*.png; do n=$(basename "$f" .png); small "$f" "$to/patches/${n#p_}.webp" 192x192; done
for n in ice kettle puff seed mitt; do small "$icons/$n.png" "$to/$n.webp" 192x192; done
for n in toastie cuppa moka picnic; do small "$icons/h_$n.png" "$to/$n.webp" 256x256; done
small "$icons/coalby.png" "$to/coalby.webp" 256x256; small "$icons/coalby.png" "$page/boot/coalby.webp" 192x192
small "$icons/logo.png" "$to/logo.webp" 1200x; small "$icons/logo.png" "$to/logo-small.webp" 300x; small "$icons/logo.png" "$page/boot/logo.webp" 1000x

size() { magick "$app/app.png" -resize "$1x$1" -strip "$page/icons/$2"; }
size 64 favicon-64.png; size 180 apple-touch-icon.png; size 192 icon-192.png; size 512 icon-512.png
magick "$app/app_back.png" "$app/app_fore.png" -composite -resize 512x512 -strip "$page/icons/icon-maskable-512.png"

for f in Grandstander-Heavy:grandstander Fredoka-Body:fredoka; do
  cp "game/Assets/Resources/Fonts/${f%:*}.ttf" "build/${f#*:}.ttf"; woff2_compress "build/${f#*:}.ttf" > /dev/null 2>&1; mv "build/${f#*:}.woff2" web/fonts/; rm "build/${f#*:}.ttf"
done
cp web/fonts/grandstander.woff2 "$page/boot/"
cp game/Assets/Resources/Fonts/*-OFL.txt web/fonts/; cp game/Assets/Resources/Fonts/Grandstander-OFL.txt "$page/boot/" # the licence goes wherever the letters go

# names and texts of the patches, straight from the game
python3 - <<'P'
import json, re
out = []
for m in re.finditer(r'Add\(P\.(\w+), Square\.(\w+), \d+, \d+, "([^"]+)", "([^"]+)"', open('game/Assets/Scripts/Core/Patches.cs').read()):
    out.append({'id': m[1], 'name': m[3], 'about': m[4]})
assert len(out) == 44, len(out)
json.dump(out, open('web/patches.json', 'w'), ensure_ascii=False, separators=(',', ':'))
P
du -sh web "$page"
