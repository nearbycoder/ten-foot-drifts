#!/bin/bash
# One run of the scripted camera with a player that nobody rebuilds underneath us:   tools/stills/run.sh <folder under build/stills> "<script>" [-res 1600x900]
# The player is copied once from build/out/dev (or from PLAYER=<folder of a Linux player>) by   tools/stills/run.sh --take
R="$(cd "$(dirname "$0")/../.." && pwd)"; W="$R/build/stills"; export TMPDIR="$R/build/tmp"; mkdir -p "$W" "$TMPDIR"; ME="$W/player"
[ -z "${XAUTHORITY:-}" ] && for a in "/run/user/$(id -u)"/xauth_*; do [ -r "$a" ] && export XAUTHORITY="$a"; done
[ -z "${DISPLAY:-}" ] && [ -S /tmp/.X11-unix/X0 ] && export DISPLAY=:0
whole() { [ -x "$1/TenFootDrifts.x86_64" ] && [ -f "$1/TenFootDrifts_Data/level0" ] && [ -f "$1/TenFootDrifts_Data/resources.assets" ] && [ -f "$1/TenFootDrifts_Data/boot.config" ] && [ -f "$1/UnityPlayer.so" ]; }
if [ "$1" = --take ]; then
  S="${PLAYER:-$R/build/out/dev}"; for i in $(seq 90); do whole "$S" && break; S="${PLAYER:-$R/build/out/dev}"; whole "$S" || { [ -z "$PLAYER" ] && whole "$R/build/out/dev.good" && S="$R/build/out/dev.good" && break; }; sleep 2; done
  whole "$S" || { echo "no whole player in $S"; exit 1; }; rm -rf "$ME.new"; cp -a --reflink=auto "$S" "$ME.new" && whole "$ME.new" || exit 1; rm -rf "$ME"; mv "$ME.new" "$ME"; echo "player taken from $S, made $(date -r "$ME/TenFootDrifts_Data/level0" +%T)"; exit 0
fi
whole "$ME" || "$0" --take || exit 1; O="$W/$1"; S="$2"; shift 2; mkdir -p "$O"; L="$O/player.log"
timeout "${MAXT:-240}" "$ME/TenFootDrifts.x86_64" -batchmode -logFile "$L" -nosave 1 -mute 1 -new 1 -quality "${QUALITY:-3}" -out "$O" -do "$S" "$@" >/dev/null 2>&1; X=$?
grep -aE "^SHOT stat|Exception|^Error|Shader error|SHOT .*: System" "$L" | awk '!s[$0]++' | head -${MAX:-12}; [ $X = 0 ] || echo "exit $X"; exit $X
