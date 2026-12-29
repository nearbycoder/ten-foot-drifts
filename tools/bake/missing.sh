#!/bin/bash
# Which models the game asks for by name and does not have (it draws a crate instead). Reads the county, the shop and the code that spawns things.
R="$(cd "$(dirname "$0")/../.." && pwd)"; cd "$R" || exit 1; M=unity/Assets/Resources/Models
grep -v '^const\|^let' models/{truck,village,nature,city,folk}*.blood -h | tr '\n' ' ' | grep -oE 'pub const [A-Z]+: *\[str; *[0-9]+\] *= *\[[^]]*\]' | grep -oE '"[a-z0-9_]+"' | tr -d '"' | sort -u > build/.promised
grep -ohE '"[a-z][a-z0-9_]{2,}"' unity/Assets/Core/County*.cs unity/Assets/Core/Upgrades.cs unity/Assets/Core/Rules*.cs unity/Assets/Game/*.cs | tr -d '"' | sort -u > build/.asked
echo "promised by the workshop, not baked:"; while read -r n; do [ -f "$M/$n.bytes" ] || printf '%s ' "$n"; done < build/.promised; echo
echo "in the county's props and sites, no such model:"
{ grep -ohE '(Prop|Row|Put|Line|Along)\("[a-z][a-z0-9_]*"' unity/Assets/Core/County*.cs; sed -n '/ Foot(string model) => model switch/,/};/p' unity/Assets/Core/County.Places.cs; grep -ohE 'Models\.(Get|Spawn|Has|Raw|Find|Bound)\("[a-z0-9_]+"' unity/Assets/Game/*.cs; } | grep -oE '"[a-z0-9_]+"' | tr -d '"' | sort -u | while read -r n; do [ -f "$M/$n.bytes" ] || printf '%s ' "$n"; done; echo
rm -f build/.promised build/.asked
