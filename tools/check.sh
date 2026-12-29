#!/bin/bash
# Compiles the game's C# without the editor and prints errors:  tools/check.sh [filter]
R="$(cd "$(dirname "$0")/.." && pwd)"; V=$(awk '/m_EditorVersion:/{print $2}' "$R/unity/ProjectSettings/ProjectVersion.txt"); D="$HOME/Unity/Hub/Editor/$V/Editor/Data"; O="$R/build/check/$$"; mkdir -p "$O"; trap 'rm -rf "$O"' EXIT
NS=$(ls -d "$D"/DotNetSdk/packs/Microsoft.NETCore.App.Ref/*/ref/net* | tail -1)
refs() { for f in "$NS"/*.dll; do echo "-r:$f"; done; }
eng() { find "$D/Managed/UnityEngine" -name '*.dll' | sed 's/^/-r:/'; for f in "$R"/unity/Library/ScriptAssemblies/Unity.{InputSystem,RenderPipelines.Core.Runtime,RenderPipelines.Universal.Runtime,Mathematics,Collections}.dll; do [ -f "$f" ] && echo "-r:$f"; done; }
csc() { timeout 50 "$D/DotNetSdk/dotnet" "$D"/DotNetSdk/sdk/*/Roslyn/bincore/csc.dll -shared -nologo -t:library -langversion:latest -unsafe -nostdlib -warn:0 -nullable:disable "$@" 2>&1 | grep -E "error" | sed "s#$R/unity/Assets/##" | sort -u; }
refs > "$O/ns.rsp"; { cat "$O/ns.rsp"; eng; } > "$O/eng.rsp"
{ csc @"$O/ns.rsp" -out:"$O/Core.dll" $(find "$R/unity/Assets/Core" -name '*.cs'); csc @"$O/eng.rsp" -define:UNITY_7000_0_OR_NEWER,ENABLE_INPUT_SYSTEM -out:"$O/Kit.dll" $(find "$R/unity/Assets/Kit/Runtime" -name '*.cs'); [ -f "$O/Core.dll" ] && csc @"$O/eng.rsp" -r:"$O/Core.dll" -r:"$O/Kit.dll" -define:UNITY_7000_0_OR_NEWER,ENABLE_INPUT_SYSTEM -out:"$O/Game.dll" $(find "$R/unity/Assets/Game" -name '*.cs'); } | { [ -n "$1" ] && grep -E "$1" || cat; } | head -60
[ -f "$O/Core.dll" ] && echo "core ok"; [ -f "$O/Game.dll" ] && echo "game ok"; exit 0
