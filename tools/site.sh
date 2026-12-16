#!/usr/bin/env bash
# Puts the website together: web/ with the browser version of the game under play/.
#
#   tools/site.sh               build/site
#   tools/site.sh publish       build/site -> branch gh-pages, which GitHub Pages serves
set -euo pipefail
cd "$(dirname "$0")/.."
site="$PWD/build/site" game="${GAME_BUILD_DIR:-$PWD/build/release}/web"
rm -rf "$site"; mkdir -p "$site/play"
rsync -a --exclude .DS_Store web/ "$site/"
rsync -a --exclude .DS_Store "$game/" "$site/play/"
# how much the browser version loads, the way GitHub sends it
mb=$(($(cat "$site/play"/Build*/*.pack "$site/play"/Build*/*.gz 2> /dev/null | wc -c) / 1048576 + $(cat "$site/play"/Build*/*.{js,wasm} | gzip -6 | wc -c) / 1048576 + 1))
sed -i "s/about [0-9]* MB/about $mb MB/g" "$site/index.html"
touch "$site/.nojekyll"
du -sh "$site" | cut -f1
[[ "${1:-}" == publish ]] || exit 0
origin=$(git remote get-url origin) from=$(git rev-parse --short HEAD)
git -C "$site" init -q -b gh-pages
git -C "$site" add -A
git -C "$site" -c user.name="$(git log -1 --format=%an)" -c user.email="$(git log -1 --format=%ae)" commit -q -m "Site from $from" -m "$(git log -1 --format='%(trailers:only,unfold)')"
git -C "$site" push -q --force "$origin" gh-pages
rm -rf "$site/.git"
