#!/bin/bash
# The twelve techniques, each on and off: one frozen moment, one camera, one switch.   tools/stills/lab.sh [numbers, for example "05 07"]
# Table: tools/stills/lab.txt. Writes build/stills/lab/NN-name-{on,off}.png; tools/stills.sh makes the files for docs and site from them.
R="$(cd "$(dirname "$0")/../.." && pwd)"; W="$R/build/stills/${LABDIR:-lab}"; mkdir -p "$W"; T="${TABLE:-$R/tools/stills/lab.txt}"
trim() { sed 's/^ *//; s/ *$//'; }; ask=" ${*:-01 02 03 04 05 06 07 08 09 10 11 12} "; declare -A S; keys=()
while IFS='|' read -r n name pre cam; do n=$(echo "$n" | trim); [[ "$n" =~ ^[0-9]+$ ]] || continue; [[ "$ask" == *" $n "* ]] || continue; name=$(echo "$name" | trim); pre=$(echo "$pre" | trim); pre="${pre:-wait .1}"; k=$((10#$n))
  [ -n "${S[$pre]+x}" ] || { keys+=("$pre"); S[$pre]="play; hud off; $pre; wait .5"; }
  S[$pre]+="; $(echo "$cam" | trim); wait 1.6; menu; wait .8; shot $n-$name-on; lab $k off; wait .8; shot $n-$name-off; lab $k on; play; wait .1"
done < "$T"
i=0; for p in "${keys[@]}"; do i=$((i+1)); "$R/tools/stills/run.sh" "${LABDIR:-lab}/run$i" "${S[$p]}" -res 1600x900 & [ $((i % 3)) = 0 ] && wait; done; wait
for d in "$W"/run*; do for f in "$d"/*.png; do [ -f "$f" ] && mv "$f" "$W/"; done; done
for f in "$W"/*-on.png; do o="${f%-on.png}-off.png"; [ -f "$o" ] && printf '%-18s %s\n' "$(basename "${f%-on.png}")" "$(compare -metric MAE "$f" "$o" null: 2>&1 | sed -E 's/.*\(([^)]*)\).*/\1/' | awk '{printf "differs by %.2f percent", $1*100}')"; done
