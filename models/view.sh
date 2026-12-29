#!/bin/bash
# A picture of a model, path-traced on snow: build/views/<name>.png
#   models/view.sh <group> <name> [yaw pitch dist] [x,y,z]    yaw 0 looks at the front (+Z), 90 at its left-hand (+X) side; dist 1 just fits, 0.4 is close; x,y,z is what to look at instead of the middle
#   models/view.sh <group> <name> sheet [pitch]               four sides in one picture: build/views/<name>_sheet.png
#   NODES=-snow (leave out) or NODES=body,snow (only these); by default everything but leaf. LIT=0: windows and lamps off. SPP=16: faster. SIZE=960x720. OUT=name: another file name.
# It draws what models/build.sh made (build/models/<name>.bsm) and builds it when the source is newer.
R="$(cd "$(dirname "$0")/.." && pwd)"; G="$1"; N="$2"; shift 2; V="$R/build/views"; mkdir -p "$V"; T="$R/build/bake-target/release/bake"; S="$R/build/models/$N.bsm"
[ -z "$BAKED" ] || { S="${BAKED_DIR:-$R/unity/Assets/Resources/Models}/$N.bytes"; OLD=1; OUT="${OUT:-${N}_baked}"; }   # BAKED=1: what the game gets, with the baked shade
new=; for q in "$R/models/$G.blood" "$R"/models/${G}_*.blood; do [ -f "$q" ] && { [ ! -f "$S" ] || [ "$q" -nt "$S" ]; } && new=1; done
if [ -n "$new" ] && [ -z "$OLD" ]; then "$R/models/build.sh" "$G" "$N" || exit 1; fi
[ -x "$T" ] || "$R/tools/models.sh" bake >/dev/null; [ -f "$S" ] || { echo "no build/models/$N.bsm"; exit 1; }
B="$R/build/bs-view"; F="$R/build/view-bin/tfd_view"; [ -x "$F" ] || "$R/models/view/build.sh" || exit 1
X="$(mktemp -d "$V/.$N.XXXX")"; trap 'rm -rf "$X"' EXIT
export BLOODSHOT_SPP="${SPP:-32}" TFD_VIEW="$X/m.tfv"
L="${LIT:-1}"
if [ "$1" = sheet ]; then
  O="${OUT:-${N}_sheet}"; "$T" "$R/models/MATERIALS.md" "$X/m.tfv" view "$S" "${NODES:-,}" "32,${2:-16},1,0,0,0,0,$L" || exit 1
  cd "$B" && "$F" --size "${SIZE:-720x540}" --scale 1 --stills "$X" --at f0,f1,f2,f3 >"$X/log" 2>&1 || { tail -5 "$X/log"; exit 1; }
  magick montage "$X"/f0.png "$X"/f1.png "$X"/f2.png "$X"/f3.png -tile 2x2 -geometry +4+4 "$V/$O.png"
else
  O="${OUT:-$N}"; A=0; [ -n "$4" ] && A=1; "$T" "$R/models/MATERIALS.md" "$X/m.tfv" view "$S" "${NODES:-,}" "${1:-32},${2:-16},${3:-1},${4:-0,0,0},$A,$L" || exit 1
  cd "$B" && "$F" --size "${SIZE:-960x720}" --scale 1 --still "$X/o.png" --at f0 >"$X/log" 2>&1 || { tail -5 "$X/log"; exit 1; }
  mv "$X/o.png" "$V/$O.png"
fi
echo "build/views/$O.png"
