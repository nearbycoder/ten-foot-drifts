#!/bin/bash
# Compiles the camera that models/view.sh uses (models/view/main.blood -> build/view-bin/tfd_view). The old one keeps working meanwhile.
R="$(cd "$(dirname "$0")/../.." && pwd)"; B="$R/build/bs-view"; D="$B/src/examples/studies/tfd_view"; export WGPU_HOME="$HOME/.local/opt/wgpu-29"
exec 9>"$R/build/.lock-view"; flock 9; [ -d "$B/.toolchain" ] || { rm -rf "$B"; cp -a --reflink=auto "$R/build/bloodshot" "$B"; }
mkdir -p "$D" "$R/build/view-bin"; cp "$R"/models/view/*.blood "$D/"; cd "$B" && ./scripts/bloodshot build tfd_view || exit 1
cp target/tfd_view "$R/build/view-bin/.new" && mv "$R/build/view-bin/.new" "$R/build/view-bin/tfd_view"
