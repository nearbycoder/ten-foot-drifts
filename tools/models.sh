#!/bin/bash
# Every model, from code to what the game reads.
#   tools/models.sh                 builds each models/<group>.blood that changed, then bakes what changed
#   tools/models.sh all             the same, but everything
#   tools/models.sh bake [names]    only bakes (all that changed, or these)
R="$(cd "$(dirname "$0")/.." && pwd)"; cd "$R" || exit 1; O=unity/Assets/Resources/Models; M=build/models; mkdir -p "$O" "$M"
export CARGO_TARGET_DIR="$R/build/bake-target"; T="$CARGO_TARGET_DIR/release/bake"
( flock 9; [ -x "$T" ] && [ "$T" -nt tools/bake/src/main.rs ] || cargo build -q --release --manifest-path tools/bake/Cargo.toml ) 9>"$R/build/.lock-bake" || exit 1
bake() {
  local l=() n
  if [ $# -gt 0 ]; then for n in "$@"; do [ -f "$M/$n.bsm" ] && l+=("$M/$n.bsm") || echo "!!!! $n was never built"; done
  else for n in "$M"/*.bsm; do b="$O/$(basename "$n" .bsm).bytes"; case "$n" in */zz_*) continue;; esac; if [ ! -f "$b" ] || [ "$n" -nt "$b" ] || [ "$T" -nt "$b" ] || [ models/MATERIALS.md -nt "$b" ]; then l+=("$n"); fi; done; fi
  export NOFAR="$(cat models/truck*.blood models/folk*.blood 2>/dev/null | grep -oE '"[a-z][a-z0-9_]+"' | tr -d '"' | sort -u | tr '\n' ' ')"   # always seen from near: no far version
  [ ${#l[@]} -eq 0 ] || "$T" models/MATERIALS.md "$O" "${l[@]}"
}
if [ "$1" = bake ]; then shift; bake "$@"; exit; fi
bad=()
for f in models/*.blood; do
  g="$(basename "$f" .blood)"; case "$g" in kit|zz*|*_*) continue;; esac
  s="build/.built-$g"; new=; for q in "$f" models/kit.blood models/build.sh models/${g}_*.blood; do [ -f "$q" ] && { [ ! -f "$s" ] || [ "$q" -nt "$s" ]; } && new=1; done
  [ -n "$new" ] || [ "$1" = all ] || continue
  touch "$s.try"; echo "== $g"; if NOBAKE=1 models/build.sh "$g"; then mv "$s.try" "$s"; else bad+=("$g"); rm -f "$s.try"; fi
done
bake
[ ${#bad[@]} -eq 0 ] || { echo "!!!! did not compile: ${bad[*]}"; exit 1; }
