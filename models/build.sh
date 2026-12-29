#!/bin/bash
# Compiles one group of models with Bloodshot, writes build/models/<name>.bsm and bakes them into unity/Assets/Resources/Models/<name>.bytes.
#   models/build.sh <group> [names]      group: truck village nature city folk (any models/<group>.blood)
#   NOBAKE=1 models/build.sh ...         only the .bsm files
R="$(cd "$(dirname "$0")/.." && pwd)"; G="$1"; shift
[ -f "$R/models/$G.blood" ] || { echo "no models/$G.blood"; exit 1; }
B="$R/build/bs-$G"; [ -w /dev/shm ] && B="/dev/shm/tfd-bs-$G/bs"   # in memory: the disk is slow when the machine is busy
O="$R/build/models"; D="$B/src/examples/studies/tfd_$G"; mkdir -p "$O" "$R/build"
exec 9>"$R/build/.lock-$G"; flock 9
[ -d "$B/.toolchain" ] || { rm -rf "$B"; mkdir -p "$(dirname "$B")"; cp -a --reflink=auto "$R/build/bloodshot" "$B"; rm -rf "$B/.git" "$B/target/celadon" "$B"/target/cup.*; }
mkdir -p "$D"; UP="$(echo "$G" | tr a-z A-Z)"
main() { cat <<BLOOD
/// Writes the $G models of Ten Foot Drifts. Made by models/build.sh.
namespace bloodshot.tfd
pub fn main() -> u8 {
    provide { std.sys.SystemFs, std.sys.SystemEnv, std.sys.SystemStdio } {
    let args = std.os.args(); let dir = if args.len() > 0 { args[0].clone() } else { "." }
    let want: Vec<str> = []
    if args.len() > 1 { for i in 1..args.len() { want.push(args[i].clone()) } } else { for n in $UP { want.push(n.clone()) } }
    if want.len() == 1 && want[0] == "list" { for n in $UP { std.sys.Stdio.eprintln(n.clone()) }; return 0 }
    for n in want { match make_$G(n) { .Some { value } => write_model(dir, value), .None => std.sys.Stdio.eprintln("no such model: \$n") } }
    0
    }
}
BLOOD
}
put() { cmp -s "$1" "$2" || cp "$1" "$2"; }
main > "$B/main.tmp"; put "$B/main.tmp" "$D/main.blood"; put "$R/models/kit.blood" "$D/kit.blood"
for f in "$R/models/$G.blood" "$R/models/${G}"_*.blood; do [ -f "$f" ] && put "$f" "$D/$(basename "$f")"; done
for f in "$D"/*.blood; do n="$(basename "$f")"; [ "$n" = main.blood ] || [ -f "$R/models/$n" ] || rm "$f"; done
[ "${B#/dev/shm}" = "$B" ] || { export BLOOD_CACHE_DIR="$(dirname "$B")/cache"; mkdir -p -m 700 "$BLOOD_CACHE_DIR"; }
export WGPU_HOME="$HOME/.local/opt/wgpu-29"
cd "$B"; H="$(cat "$D"/*.blood | sha1sum)"   # the compiler is slow when the machine is busy: only when something changed
if [ ! -x "target/tfd_$G" ] || [ "$H" != "$(cat .made 2>/dev/null)" ]; then rm -f .made; ./scripts/bloodshot build "tfd_$G" || { echo "BUILD FAILED: $G"; exit 1; }; echo "$H" >.made; fi
if [ $# -gt 0 ]; then N=("$@"); else mapfile -t N < <(./target/tfd_$G . list 2>&1); fi
printf "%s\n" "${N[@]}" | xargs -P 6 -n 1 ./target/tfd_$G "$O" 2>&1
[ -n "$NOBAKE" ] || "$R/tools/models.sh" bake "${N[@]}"
