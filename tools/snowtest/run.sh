#!/bin/bash
# Drives the snow field without Unity and draws it:  tools/snowtest/run.sh   (pictures in build/snowfield)
R="$(cd "$(dirname "$0")/../.." && pwd)"; V=$(awk '/m_EditorVersion:/{print $2}' "$R/unity/ProjectSettings/ProjectVersion.txt"); export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
K="$HOME/Unity/Hub/Editor/$V/Editor/Data/DotNetSdk"; O="$R/build/snowfield"; mkdir -p "$O/bin"; F=$(ls -d "$K"/shared/Microsoft.NETCore.App/* | tail -1); rm -f "$O/bin/snowtest.dll"
{ for f in "$F"/System*.dll "$F/netstandard.dll" "$F/mscorlib.dll"; do case "$f" in *Native*) ;; *) echo "-r:$f";; esac; done; } > "$O/bin/refs.rsp"
"$K/dotnet" "$K"/sdk/*/Roslyn/bincore/csc.dll -nologo -t:exe -langversion:latest -unsafe -optimize+ -nostdlib -warn:0 @"$O/bin/refs.rsp" -out:"$O/bin/snowtest.dll" "$R"/tools/snowtest/Program.cs "$R"/unity/Assets/Core/*.cs | grep error | sort -u
echo "{\"runtimeOptions\":{\"tfm\":\"net10.0\",\"framework\":{\"name\":\"Microsoft.NETCore.App\",\"version\":\"$(basename "$F")\"},\"configProperties\":{\"System.Globalization.Invariant\":true,\"System.Runtime.TieredPGO\":false}}}" > "$O/bin/snowtest.runtimeconfig.json"
"$K/dotnet" "$O/bin/snowtest.dll" "$O" "$@"
