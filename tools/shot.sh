#!/bin/bash
# Pictures of the REAL game (a Linux player, no window):
#   tools/shot.sh <folder-under-build> "wait 1; play; drive 0 3; shot first; lab 7 off; shot nomirror" [-res 1280x720] [-quality 2] [-new 1]
# Rebuilds the player when sources are newer (one build at a time, everybody else waits), falls back to the last good one if somebody's file does not compile. Commands: see Assets/Game/Shots.cs. NOBUILD=1 skips the check.
[ -z "${XAUTHORITY:-}" ] && for a in "/run/user/$(id -u)"/xauth_*; do [ -r "$a" ] && export XAUTHORITY="$a"; done   # started outside the desktop session: the cookie of our own display
[ -z "${DISPLAY:-}" ] && [ -S /tmp/.X11-unix/X0 ] && export DISPLAY=:0
export TMPDIR="$(cd "$(dirname "$0")/.." && pwd)/build/tmp"; mkdir -p "$TMPDIR"
R="$(cd "$(dirname "$0")/.." && pwd)"; O="$R/build/$1"; S="$2"; shift 2; mkdir -p "$O" "$R/build/logs"; P="$R/build/out/dev/TenFootDrifts.x86_64"; ST="$R/build/out/.devstamp"
if [ -z "$NOBUILD" ]; then
  ASK=$(mktemp "$TMPDIR/ask.XXXX")   # a build that started after this moment already holds my edits, whatever others typed since
  exec 7>"$R/build/.dev.lock"; flock 7
  if [ -x "$P" ] && [ "$ST" -nt "$ASK" ]; then :; elif [ ! -x "$P" ] || [ ! -f "$ST" ] || [ -n "$(find "$R/unity/Assets" -newer "$ST" -type f ! -name '*.meta' -print -quit)" ]; then
    touch "$ST.new"; [ -d "$R/build/out/dev" ] && { rm -rf "$R/build/out/dev.good"; cp -a --reflink=auto "$R/build/out/dev" "$R/build/out/dev.good"; }
    if "$R/tools/build.sh" dev > "$R/build/logs/dev.txt" 2>&1 && [ -x "$P" ]; then mv "$ST.new" "$ST"; echo "built $(date +%T)"; else echo "BUILD FAILED (using the last good player):"; grep -E "error|Shader error" "$R/build/logs/dev.txt" | head -15; [ -x "$P" ] || { rm -rf "$R/build/out/dev"; [ -d "$R/build/out/dev.good" ] && cp -a --reflink=auto "$R/build/out/dev.good" "$R/build/out/dev"; }; touch -r "$ST.new" "$ST" 2>/dev/null; fi
  fi
  RUN="$R/build/out/run-$$"; cp -a --reflink=auto "$R/build/out/dev" "$RUN"; exec 7>&-; rm -f "$ASK"
else RUN="$R/build/out/run-$$"; cp -a --reflink=auto "$R/build/out/dev" "$RUN"; fi
trap 'rm -rf "$RUN"' EXIT; L="$O/player.log"
timeout "${MAXT:-240}" "$RUN/TenFootDrifts.x86_64" -batchmode -logFile "$L" -nosave 1 -mute 1 -out "$O" -do "$S" "$@" >/dev/null 2>&1; X=$?
grep -aE "^(SHOT|TFD|AUTO)|Exception|^Error|Shader error|error:" "$L" | awk '!s[$0]++' | head -${MAX:-40}; echo "exit $X, pictures in $O"
