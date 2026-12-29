#!/bin/bash
# Six parts, bolted on in the depot yard (the flame bar: at dusk in the city). Writes build/stills/parts/part-N.png
R="$(cd "$(dirname "$0")/../.." && pwd)"; W="$R/build/stills/parts"; mkdir -p "$W"; run() { local n=$1; shift; "$R/tools/stills/run.sh" "parts/$n" "$@"; mv "$W/$n"/*.png "$W/" 2>/dev/null; }
Y="play; hud off; clear 250 112 9; wait 1"
run a "$Y; buy wing_r; buy heater; wait .8; res 960x720; rel 7.4 2.1 4.2 -117 11 34; wait .3; shot part-2; rel 3 3.7 4.5 -141.8 6.4 26; wait .3; shot part-5; openregion 3; at 708 716 200; buy flame; wait 1.6; rel 7.8 1.9 7.4 -112 6 44; flame .1; shot part-4" &
run b "$Y; buy blade_v; wait .8; res 1280x800; rel 3.6 2.4 9.8 -153 10 33; wait .3; shot part-1; buy blower; wait .8; res 960x720; rel 3.5 2.4 9.4 -153 10 38; wait .3; shot part-3" &
run c "$Y; buy rotary; wait .8; res 1600x900; rel 4.4 2.4 12.5 -160 4 32; wait .3; shot part-6" & wait
