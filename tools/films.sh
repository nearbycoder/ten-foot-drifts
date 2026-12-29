#!/bin/bash
# The moving pictures of the site, all taken from the REAL game (the Linux player, no window):
#   tools/films.sh                       everything: captures every shot, then cuts hero, verbs, loop and trailer
#   tools/films.sh shoot [shot ...]      only capture (all shots, or the ones named), into build/film/clips
#   tools/films.sh cut [hero verb-1 verb-2 verb-3 loop trailer]     only cut again from the clips that are there
#   tools/films.sh look <shot>           a contact sheet of a clip: build/film/look/<shot>.jpg
# The shots (camera paths and what she does) are in tools/films/shots.sh. The words are in tools/films/trailer.sh.
# JOBS=3 how many players at once. BUILD=1 rebuilds the player first if a source is newer (otherwise the current player is used).
set -u; R="$(cd "$(dirname "$0")/.." && pwd)"; cd "$R" || exit 1; export TMPDIR="$R/build/tmp"; F="$R/build/film"; C="$F/clips"; mkdir -p "$TMPDIR" "$C" "$F/look" "$F/log" site/media site/img press; JOBS=${JOBS:-3}
FF="ffmpeg -hide_banner -loglevel error -nostdin -y"; CLEAN="-map_metadata -1 -map_chapters -1 -fflags +bitexact -flags:v +bitexact -flags:a +bitexact"; X="-c:v libx264 -preset slow -profile:v high -pix_fmt yuv420p -colorspace bt709 -color_primaries bt709 -color_trc bt709 -movflags +faststart"
declare -A SEC RES DO EXTRA; ORDER=(); shot() { ORDER+=("$1"); SEC[$1]=$2; RES[$1]=$3; DO[$1]=$4; EXTRA[$1]=${5:-}; }; . tools/films/shots.sh

# one shot: run the player, turn its pictures into one nearly lossless clip, throw the pictures away
take() {
  local n=$1 s=${SEC[$1]} t0=$SECONDS k; [ -n "$s" ] || { echo "no shot called $n"; return 1; }; local want h; want=$(awk -v s="$s" 'BEGIN{printf "%d", s*30+.5}')
  for k in 1 2 3; do
    rm -rf "$F/seq/$n"; until [ -x build/out/dev/TenFootDrifts.x86_64 ]; do sleep 2; done
    h=1; grep -qaP 's\x00t\x00e\x00e\x00r\x00' build/out/dev/TenFootDrifts_Data/Managed/TenFoot.Game.dll || h=.6667   # a player from before the film clock was made even
    MAXT=${MAXT:-300} NOBUILD=1 tools/shot.sh "film/seq/$n" "wait .6; play; hud off; ${DO[$n]}; haste $h; film f $s 30" -res "${RES[$n]}" -new 1 -quality "${QUALITY:-3}" ${EXTRA[$n]} > "$F/log/$n.txt" 2>&1
    [ "$(ls "$F/seq/$n/f" 2>/dev/null | wc -l)" -ge "$want" ] && break; echo "$n: try $k came to nothing ($(tail -1 "$F/log/$n.txt"))"; sleep 3
  done
  [ "$(ls "$F/seq/$n/f" 2>/dev/null | wc -l)" -ge "$want" ] || return 1
  $FF -framerate 30 -i "$F/seq/$n/f/%04d.jpg" -vf "scale=in_range=pc:out_range=tv:out_color_matrix=bt709,format=yuv420p" -c:v libx264 -preset veryfast -crf 11 -g 15 -colorspace bt709 -color_primaries bt709 -color_trc bt709 "$C/$n.tmp.mp4" && mv "$C/$n.tmp.mp4" "$C/$n.mp4" && rm -rf "$F/seq/$n"
  grep -aE "Exception|SHOT .*: |BUILD FAILED" "$F/log/$n.txt" | head -3; echo "$n: $((SECONDS - t0)) s"
}
shoot() { [ "${BUILD:-0}" = 1 ] && tools/shot.sh film/seq/_build "end"; local n; for n in "$@"; do while [ "$(jobs -rp | wc -l)" -ge "$JOBS" ]; do wait -n; done; take "$n" & sleep .3; done; wait; }
look() { local n=$1 d; d=$(ffprobe -v error -show_entries format=duration -of csv=p=0 "$C/$n.mp4"); $FF -i "$C/$n.mp4" -vf "fps=${N:-9}/$d,scale=640:-2,tile=3x3:padding=4" -frames:v 1 -q:v 3 "$F/look/$n.jpg"; }
poster() { $FF -i "$1" -frames:v 1 -c:v libwebp -quality 84 -map_metadata -1 "$2"; }   # the very first frame
check() { local b d; b=$(stat -c %s "$1"); d=$(ffprobe -v error -show_entries format=duration -of csv=p=0 "$1"); printf '%-24s %5.2f MB of %s, %.1f s%s\n' "$1" "$(awk -v b="$b" 'BEGIN{print b/1000000}')" "$(awk -v l="$2" 'BEGIN{print l/10}')" "$d" "$([ "$b" -gt $(($2 * 100000)) ] && echo '  TOO BIG')"; }
# encode <in> <filter> <out> <crf> <limit in tenths of a MB>: a coarser setting until it fits
encode() { local q=$4 b; while :; do $FF -i "$1" -vf "$2" -an $X -tune film -crf "$q" $CLEAN "$3"; b=$(stat -c %s "$3"); [ "$b" -le $(($5 * 100000)) ] || [ "$q" -ge 34 ] && break; q=$((q + 1)); done; echo "crf $q"; check "$3" "$5"; }
# loop: the last second fades into a second of the same shot from just before its first frame, so the end meets the beginning
seam() { local in=$1 fade=$2 size=$3 d; d=$(ffprobe -v error -show_entries format=duration -of csv=p=0 "$in"); echo "split[a][b];[a]trim=start=$fade,setpts=PTS-STARTPTS[m];[b]trim=0:$fade,setpts=PTS-STARTPTS[h];[m][h]xfade=transition=fade:duration=$fade:offset=$(awk -v d="$d" -v f="$fade" 'BEGIN{print d-2*f}'),scale=$size:flags=lanczos,format=yuv420p"; }
cut() {
  local w; for w in "$@"; do case $w in
    hero) encode "$C/hero.mp4" "$(seam "$C/hero.mp4" 1 1920:1080)" site/media/hero.mp4 21 58; poster site/media/hero.mp4 site/img/hero.webp ;;
    verb-*) encode "$C/$w.mp4" "$(seam "$C/$w.mp4" 0.6 1280:720)" "site/media/$w.mp4" 20 24; poster "site/media/$w.mp4" "site/img/$w.webp" ;;
    loop) . tools/films/loop.sh ;;
    trailer) . tools/films/trailer.sh ;;
  esac; done
}
case ${1:-all} in
  all) shoot "${ORDER[@]}"; cut hero verb-1 verb-2 verb-3 loop trailer ;;
  shoot) shift; [ $# = 0 ] && set -- "${ORDER[@]}"; shoot "$@"; for n in "$@"; do [ -f "$C/$n.mp4" ] && look "$n"; done ;;
  cut) shift; [ $# = 0 ] && set -- hero verb-1 verb-2 verb-3 loop trailer; cut "$@" ;;
  look) shift; for n in "$@"; do look "$n"; done ;;
  *) sed -n 2,9p "$0" ;;
esac
date +%T
