#!/bin/bash
# Every still picture of the site, the press folder and docs/GRAPHICS.md, all from the REAL game (the Linux player):
#   tools/stills.sh                    take the current player (build/out/dev), photograph everything, write all files
#   tools/stills.sh files              only write the files again from the pictures in build/stills
#   tools/stills.sh lab|parts|press    only that group, then the files
# Cameras: tools/stills/lab.txt (the twelve techniques), parts.sh, press.sh. The films and their posters: tools/films.sh. The icon: tools/icons.sh
set -u; R="$(cd "$(dirname "$0")/.." && pwd)"; cd "$R" || exit 1; export TMPDIR="$R/build/tmp"; S=build/stills; mkdir -p docs/graphics site/img press "$S"; WHAT="${1:-all}"
if [ "$WHAT" != files ]; then tools/stills/run.sh --take || exit 1; for g in lab parts press; do [ "$WHAT" = all ] || [ "$WHAT" = $g ] || continue; tools/stills/$g.sh || echo "$g: something failed"; done; fi
web() { magick "$1" -resize "$2^" -gravity center -extent "$2" -strip -quality "${4:-82}" -define webp:method=6 "$3"; }; jpg() { magick "$1" -resize "$2^" -gravity center -extent "$2" -strip -interlace Plane -sampling-factor 4:2:0 -quality "${4:-86}" "$3"; }
for f in $S/lab/*-on.png; do n=$(basename "${f%-on.png}"); for k in on off; do jpg "$S/lab/$n-$k.png" 1280x720 "docs/graphics/$n-$k.jpg" 84; done; done
for n in 05-shadows 06-subsurface 07-reflection 08-caustics 10-fog 11-bloom; do for k in on off; do [ -f "$S/lab/$n-$k.png" ] && web "$S/lab/$n-$k.png" 1600x900 "site/img/lab-${n#*-}-$k.webp" 80; done; done
for i in 1 2 3 4 5 6; do case $i in 1) z=1280x800;; 6) z=1600x900;; *) z=960x720;; esac; [ -f "$S/parts/part-$i.png" ] && web "$S/parts/part-$i.png" $z "site/img/part-$i.webp" 82; done
for i in 1 2 3 4; do [ -f "$S/press/shot-$i.png" ] && jpg "$S/press/shot-$i.png" 1920x1080 "press/shot-$i.jpg" 88; done
[ -f "$S/press/card.png" ] && jpg "$S/press/card.png" 1600x900 press/card.jpg 90
du -ch docs/graphics/*.jpg press/*.jpg site/img/*.webp 2>/dev/null | tail -1
