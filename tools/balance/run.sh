#!/bin/bash
# Plays the whole game headless:  tools/balance/run.sh [careful|sloppy|idle|all|map] [-v] [name=value ...]
# Compiles Core and the bot with Unity's own compiler (no NuGet, no MSBuild) and runs it. NOBUILD=1 runs the last build.
R="$(cd "$(dirname "$0")/../.." && pwd)"; V=$(awk '/m_EditorVersion:/{print $2}' "$R/unity/ProjectSettings/ProjectVersion.txt"); N="$HOME/Unity/Hub/Editor/$V/Editor/Data/DotNetSdk"; O="$R/build/balance/bin"; mkdir -p "$O"
F=$(ls -d "$N"/shared/Microsoft.NETCore.App/* | tail -1)
if [ -z "$NOBUILD" ]; then
  { echo -nologo; echo -t:exe; echo -langversion:latest; echo -unsafe; echo -o+; echo -nullable:disable; echo -warn:0; echo "-out:$O/balance.dll"; for f in "$F"/System*.dll "$F"/mscorlib.dll "$F"/netstandard.dll; do echo "-r:$f"; done; find "$R/unity/Assets/Core" "$R/tools/balance" -name '*.cs'; } > "$O/balance.rsp"
  "$N/dotnet" "$N"/sdk/*/Roslyn/bincore/csc.dll "@$O/balance.rsp" || exit 2
  echo '{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.0"},"configProperties":{"System.Globalization.Invariant":true,"System.Runtime.TieredPGO":true}}}' > "$O/balance.runtimeconfig.json"
fi
exec "$N/dotnet" "$O/balance.dll" "$@"
