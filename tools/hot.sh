#!/bin/bash
# Seconds instead of minutes: compiles Core and Game and puts them in a private copy of the last Linux development player, then takes pictures with it.
#   tools/hot.sh <folder-under-build> "<shot script>" [-res 1280x720] [-quality 2] [-new 1]        FROM=<player folder>  another player      SWAP=0  do not compile again
# Only C# is new: a changed shader, model, texture or sound needs `tools/build.sh dev`.
[ -z "${XAUTHORITY:-}" ] && for a in "/run/user/$(id -u)"/xauth_*; do [ -r "$a" ] && export XAUTHORITY="$a"; done
[ -z "${DISPLAY:-}" ] && [ -S /tmp/.X11-unix/X0 ] && export DISPLAY=:0
R="$(cd "$(dirname "$0")/.." && pwd)"; export TMPDIR="$R/build/tmp"; O="$R/build/$1"; S="$2"; shift 2; mkdir -p "$O" "$TMPDIR"; H="$R/build/hot"; FROM="${FROM:-$R/build/out/dev}"; [ -x "$FROM/TenFootDrifts.x86_64" ] || FROM="$R/build/out/dev.good"
V=$(awk '/m_EditorVersion:/{print $2}' "$R/unity/ProjectSettings/ProjectVersion.txt"); D="$HOME/Unity/Hub/Editor/$V/Editor/Data"
if [ "${SWAP:-1}" = 1 ]; then
  exec 6>"$R/build/.hot.lock"; flock 6; rm -rf "$H/player"; mkdir -p "$H"; cp -a --reflink=auto "$FROM" "$H/player"; M="$H/player/TenFootDrifts_Data/Managed"
  NS=$(ls -d "$D"/DotNetSdk/packs/Microsoft.NETCore.App.Ref/*/ref/net* | tail -1); for f in "$NS"/*.dll; do echo "-r:$f"; done > "$H/ns.rsp"
  { cat "$H/ns.rsp"; find "$D/Managed/UnityEngine" -name '*.dll' | sed 's/^/-r:/'; for f in "$M"/Unity.{InputSystem,RenderPipelines.Core.Runtime,RenderPipelines.Universal.Runtime,Mathematics,Collections}.dll; do [ -f "$f" ] && echo "-r:$f"; done; } > "$H/eng.rsp"   # the player's own libraries: the editor's have other signatures
  csc() { "$D/DotNetSdk/dotnet" "$D"/DotNetSdk/sdk/*/Roslyn/bincore/csc.dll -shared -nologo -t:library -optimize+ -langversion:latest -unsafe -nostdlib -warn:0 "$@" 2>&1 | grep -E "error" | head -8; }
  K=$(ls "$M" | grep -iE '^kit.*\.dll$' | head -1); rm -f "$H"/TenFoot.*.dll
  csc @"$H/ns.rsp" -out:"$H/TenFoot.Core.dll" $(find "$R/unity/Assets/Core" -name '*.cs'); csc @"$H/eng.rsp" -r:"$H/TenFoot.Core.dll" -r:"$M/$K" -define:UNITY_7000_0_OR_NEWER,ENABLE_INPUT_SYSTEM -out:"$H/TenFoot.Game.dll" $(find "$R/unity/Assets/Game" -name '*.cs')
  [ -f "$H/TenFoot.Game.dll" ] || { echo "does not compile"; exit 1; }; cp "$H"/TenFoot.{Core,Game}.dll "$M/"; exec 6>&-
fi
RUN="$H/run-$$"; cp -a --reflink=auto "$H/player" "$RUN"; trap 'rm -rf "$RUN"' EXIT; L="$O/player.log"
timeout "${MAXT:-100}" "$RUN/TenFootDrifts.x86_64" -batchmode -logFile "$L" -nosave 1 -mute 1 -out "$O" -do "$S" "$@" >/dev/null 2>&1; X=$?
grep -aE "^(SHOT|TFD|AUTO)|Exception|^Error|Shader error|error:" "$L" | awk '!s[$0]++' | head -${MAX:-40}; echo "exit $X, pictures in $O"
