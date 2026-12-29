#!/bin/bash
# The four press pictures, the icon and the raw frames of the key art. Writes build/stills/press/{shot-1..4,icon}.png and card/*.jpg
R="$(cd "$(dirname "$0")/../.." && pwd)"; W="$R/build/stills/press"; mkdir -p "$W"; run() { local n=$1; shift; "$R/tools/stills/run.sh" "press/$n" "$@"; mv "$W/$n"/*.png "$W/" 2>/dev/null; }
run a "wait 1; play; hud on; res 1920x1080; road 0 200 -1; wait 1; go 0 -1; wait 4.5; shot shot-1; halt; hud off; openregion 1; at 600 352 200; wait 2; look truck 11 30 4 1.6 42; wait .3; shot shot-2" -res 1920x1080 &
run b "play; hud off; openregion 3; at 708 712 0; wait 2; look truck 12 30 4 1.7 42; wait .3; shot shot-3; openregion 4; at 480 944 170; mood 6; wait 2; look truck 14 28 1 2.6 46; wait .3; shot shot-4" -res 1920x1080 &
rm -rf "$W/card"; run card "play; hud off; buy engine; buy gearbox; buy boost; buy lights; clear 612 305 7; clear 641 306 12; road 0 456 1; wait 1; pose 639.5 18.8 303 263 5 30; boost 1.6; go 0 1; film f 2 20" &
run icon "play; hud off; openregion 1; at 590 340 20; mood 2; wait 2; rel 0 1.95 13 180 .6 17; wait .3; shot icon; at 600 370 -20; mood 2; wait 2; rel 0 1.95 13 180 .6 17; wait .3; shot icon-b; at 340 131 60; mood 2; wait 2; rel 0 1.95 13 180 .6 17; wait .3; shot icon-c; at 300 549 270; mood -1; wait 2; rel 0 1.95 13 180 .6 17; wait .3; shot icon-d" -res 1024x1024 & wait
