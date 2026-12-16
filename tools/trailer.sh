#!/usr/bin/env bash
# Shoots and cuts the moving pictures of the website: the trailer with music, and the silent loop behind the title.
#   tools/trailer.sh shoot [SCENE...]    films the scenes (needs the windowless editor and the robot's valleys from tools/sim.sh)
#   tools/trailer.sh cut                 build/film/*.mp4 -> web/pictures/trailer.mp4, hero.webm, hero.mp4, hero.webp
# Every scene lasts whole bars of the valley's tune (92 beats a minute), so the cuts fall on the beat.
set -euo pipefail
cd "$(dirname "$0")/.."; film=build/film; mkdir -p $film
scenes=(winter punch kettle stalk quilt crew boom flop glide geyser wake party)
declare -A long=([winter]=5.4 [punch]=5.4 [kettle]=2.8 [stalk]=2.8 [quilt]=5.4 [crew]=5.4 [boom]=2.8 [flop]=2.8 [glide]=5.4 [geyser]=2.8 [wake]=36 [party]=14) at=([winter]=2 [punch]=2 [kettle]=10 [stalk]=25 [quilt]=40 [crew]=55 [boom]=40 [flop]=70 [glide]=85 [geyser]=55 [wake]=85 [party]=85)

if [[ "${1:-}" == shoot ]]; then shift; [[ $# -gt 0 ]] || set -- "${scenes[@]}"; for s in "$@"; do [[ $s == quilt ]] && export UI=1 || unset UI; tools/film.sh "$s" "${long[$s]}" "${at[$s]}" "${RUN:-a}" | tail -1; done; exit; fi

bar=2.608696;
head=game/Assets/Resources/Fonts/Grandstander-Heavy.ttf work=$film/cut; rm -rf $work; mkdir -p $work; list=$work/list.txt
n=0
part() { # <scene> <from second> <bars> [text [how far above the lower edge]]
  local out; out=$(printf '%s/%02d.mp4' $work $n); n=$((n + 1)); local time; time=$(awk "BEGIN{print $3*$bar}"); local text=""
  if [[ -n "${4:-}" ]]; then printf '%s' "$4" > "$out.txt"; text=",drawtext=fontfile=$head:textfile=$out.txt:fontsize=74:fontcolor=0xfff3da:borderw=7:bordercolor=0x201a3c:x=(w-text_w)/2:y=h-${5:-190}-14*exp(-9*t)*cos(16*t):alpha='min(1\,t*6)*min(1\,max(0\,($time-t)*5))'"; fi
  ffmpeg -y -v error -ss "$2" -t "$time" -i "$film/$1.mp4" -vf "fps=30,format=yuv420p$text" -an -c:v libx264 -crf 14 -preset fast "$out"; echo "file '$(basename "$out")'" >> $list
}
part winter 0.2 2 "The Sun has overslept. Again." 118
part punch 0.1 2 "So Coalby puts his mitts on."
part kettle 0.1 1 "Boil the chips"
part stalk 0.1 1 "Feed the Sunstalk"
part quilt 0.2 2 "Sew yourself stronger"
part crew 0.15 2 "Wake up the kitchen"
part boom 0.1 1
part flop 0.1 1
part geyser 0.1 1
part glide 0.2 2
part wake "${WAKE:-12.1}" 3 "Punch winter until he wakes up."
part party 1 2
ffmpeg -y -v error -f concat -safe 0 -i $list -c copy $work/picture.mp4
# the last picture: the logo on the party, going dark
ffmpeg -y -v error -ss 6.5 -t "$(awk "BEGIN{print 2*$bar}")" -i $film/party.mp4 -i game/Assets/Resources/Icons/logo.png -filter_complex "[0:v]fps=30,eq=brightness=-.16:saturation=.85,boxblur=8[b];[1:v]scale=1100:-1[l];[b][l]overlay=(W-w)/2:120-40*exp(-7*t)*cos(13*t):format=auto,drawtext=fontfile=$head:text='Free in your browser, and for Windows, Mac, Linux, Android and iOS':fontsize=44:fontcolor=0xfff3da:borderw=5:bordercolor=0x201a3c:x=(w-text_w)/2:y=h-250:alpha='min(1\,max(0\,(t-.6)*3))',drawtext=fontfile=$head:text='nearbycoder.github.io/hot-mitts':fontsize=52:fontcolor=0xffc53d:borderw=6:bordercolor=0x201a3c:x=(w-text_w)/2:y=h-170:alpha='min(1\,max(0\,(t-1)*3))',fade=t=out:st=4.5:d=0.7,format=yuv420p" -an -c:v libx264 -crf 14 -preset fast $work/zz.mp4
printf "file 'picture.mp4'\nfile 'zz.mp4'\n" > $work/all.txt; ffmpeg -y -v error -f concat -safe 0 -i $work/all.txt -c copy $work/whole.mp4
# the band joins in one by one, like in the game
m=game/Assets/Resources/Audio/Music; total=$(ffprobe -v error -show_entries format=duration -of csv=p=0 $work/whole.mp4); in_() { echo "volume='min(1\,max(0\,(t-$1*$bar)/1.2))':eval=frame"; }
ffmpeg -y -v error -i $work/whole.mp4 -i $m/valley_0_frost.ogg -i $m/valley_1_ember.ogg -i $m/valley_2_drizzle.ogg -i $m/valley_3_bloom.ogg -i $m/valley_4_sun.ogg -i $m/valley_5_summer.ogg -filter_complex "[2:a]$(in_ 2)[a];[3:a]$(in_ 4)[b];[4:a]$(in_ 6)[c];[5:a]$(in_ 9)[d];[6:a]$(in_ 13)[e];[1:a][a][b][c][d][e]amix=inputs=6:normalize=0,loudnorm=I=-15:TP=-1.5:LRA=11,afade=t=out:st=$(awk "BEGIN{print $total-1.6}"):d=1.6[s]" -map 0:v -map "[s]" -t "$total" -c:v libx264 -crf 26 -preset slow -pix_fmt yuv420p -movflags +faststart -c:a aac -b:a 160k web/pictures/trailer.mp4

# the loop behind the title: no words, no sound, small, and mirrored, so that Coalby stands beside the logo and not behind it
: > $work/loop.txt; for s in "punch 0.1 3.2" "boom 0.1 2.6" "flop 0.1 2.2" "glide 0.4 4" "crew 1.5 3.8"; do read -r a b c <<< "$s"; ffmpeg -y -v error -ss "$b" -t "$c" -i $film/$a.mp4 -vf "scale=1280:-2,hflip,fps=30,format=yuv420p" -an -c:v libx264 -crf 14 -preset fast $work/loop-$a.mp4; echo "file 'loop-$a.mp4'" >> $work/loop.txt; done
ffmpeg -y -v error -f concat -safe 0 -i $work/loop.txt -c copy $work/loop.mp4
ffmpeg -y -v error -i $work/loop.mp4 -c:v libx264 -crf 30 -preset veryslow -pix_fmt yuv420p -movflags +faststart web/pictures/hero.mp4
ffmpeg -y -v error -i $work/loop.mp4 -c:v libvpx-vp9 -crf 43 -b:v 0 -row-mt 1 -deadline good -cpu-used 2 web/pictures/hero.webm
ffmpeg -y -v error -ss 0.75 -i $work/loop.mp4 -frames:v 1 $work/hero.png; magick $work/hero.png -quality 82 web/pictures/hero.webp
ls -la web/pictures/{trailer.mp4,hero.*} | awk '{print $5, $9}'
