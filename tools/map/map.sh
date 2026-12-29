#!/bin/bash
# Builds the county without Unity, checks it and draws it:  tools/map/map.sh [out.png] [x0 z0 size]
R="$(cd "$(dirname "$0")/../.." && pwd)"; V=$(awk '/m_EditorVersion:/{print $2}' "$R/unity/ProjectSettings/ProjectVersion.txt"); D="$HOME/Unity/Hub/Editor/$V/Editor/Data/DotNetSdk"; O="$R/build/county"; mkdir -p "$O"
NS=$(ls -d "$D"/packs/Microsoft.NETCore.App.Ref/*/ref/net* | tail -1); RT=$(ls "$D/shared/Microsoft.NETCore.App" | tail -1)
"$D/dotnet" "$D"/sdk/*/Roslyn/bincore/csc.dll -nologo -t:exe -optimize+ -langversion:latest -nostdlib -warn:0 $(ls "$NS"/*.dll | sed 's/^/-r:/') -out:"$O/map.dll" "$R"/tools/map/Map.cs "$R"/unity/Assets/Core/Basics.cs "$R"/unity/Assets/Core/County*.cs || exit 1
echo "{\"runtimeOptions\":{\"tfm\":\"net${RT%%.*}.0\",\"framework\":{\"name\":\"Microsoft.NETCore.App\",\"version\":\"$RT\"}}}" > "$O/map.runtimeconfig.json"
"$D/dotnet" "$O/map.dll" "${1:-$O/map.png}" "${@:2}"
