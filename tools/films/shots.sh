# Every shot of the site's films:  shot <name> <seconds> <size> "<what happens before the camera runs>"      commands: unity/Assets/Game/Shots.cs
# The fifth word, if there is one, goes to the player as it is.
# "road r metres dir" puts her on road r, "go r dir" drives along it by the real stick, "cam ride|dolly seconds  x h z  look x h z  fov ..." is the film camera. Roads: 0 is the main road from the depot to the station.
EARLY="buy blade_2; buy lights; buy engine; buy gearbox; buy mouldboard"
MID="buy blade_v; buy lights; buy engine; buy gearbox; buy mouldboard; buy chains; buy heater; buy horn; buy aerial; buy wing_r; buy boost"

# ---- site
shot hero 13.4 1920x1080 "$EARLY; road 0 352 -1; go 0 -1; wait 2; cam ride 14  -2.6 2.6 12.5  3.6 1.6 2  40   -3.4 3 10.5  3.7 1.5 2  41"
shot verb-1 8.4 1920x1080 "$EARLY; road 0 66 1; go 0 1; wait 2; cam ride 9  -5 5.4 -9.5  .2 .5 5  46   -3.6 3.6 -8.2  .4 .8 6  46"
shot verb-2 8.4 1920x1080 "$EARLY; clear 357.5 123.5 8; road 0 148 -1 -2; go 0 -1 -2.8 .9; wait .8; cam dolly 9  351 3.2 146  358 2 124  46   346 2.8 142  359 2.2 122  42"
shot verb-3 9 1920x1080 "openseg 0 7; openseg 60 81; openseg 123 123; openseg 126 130; clear 268 126 11; clear 286 128 11; clear 262 99 11; clear 294 101 11; clear 312 105 11; clear 284 146 11; clear 283 184 10; clear 359 122 12; clear 408 150 15; clear 398 196 10; clear 414 190 12; clear 336 212 12; clear 446 226 14; road 0 40 1; wait 4; dothaw 0; wait 1.2"

# ---- trailer
shot t-night 6 1920x1080 "mood 8; buy engine; road 0 40 1; go 0 1 0 .7; wait 2.2; cam ride 5  -5.0 2.9 -6.8  1.2 1.0 7  44   -4.4 2.4 -5.8  1.2 1.0 8  46"
shot t-wide 5 1920x1080 "$EARLY; road 0 338 1; go 0 1; wait 1.5; cam dolly 5.5  452 15 262  566 2 326  38   462 12 268  566 3 326  38"
shot t-push 5 1920x1080 "road 0 24 1; go 0 1; wait .7; cam ride 5  -4.2 1.3 7.6  .6 .9 2.6  36   -5.4 1.5 8.6  .4 1.1 2.4  38"
shot t-lane 4 1920x1080 "$EARLY; road 0 330 -1; go 0 -1; wait 1.8; cam ride 4  -4.5 1.5 12  -.6 1.5 2  36   -5.5 1.9 9.5  -.6 1.4 2  40"
shot t-lake 4 1920x1080 "$MID; at 540 372 80; steer 80; wait 1.4; cam ride 4  6.5 6.5 9.5  0 .3 -3.5  46   5 5.4 8.4  0 .5 -3  46"
shot t-pass 4 1920x1080 "$MID; openseg 0 27; road 0 1500 1; go 0 1; wait 1.5; cam ride 4  -3 6 -12.5  1.5 0 8  50   -1.5 4.6 -11  1 1 10  50"
shot t-slide 7 1920x1080 "$MID; openseg 0 26; road 0 1200 1; wait 1; horn; cam dolly 12  214 4.6 518  194 9 537  46   213 4.4 519  195 7 536  46; wait 2.6"
shot t-blower 4 1920x1080 "$MID; buy blower; openseg 0 37; road 0 1985 1; go 0 1; wait 1.6; cam ride 4  -5 4 10.5  .6 1.6 2  42   -6.6 4.4 8.5  .6 1.7 2  42"
shot t-flame 4 1920x1080 "$MID; buy flame; keep flame; mood 8; road 0 330 -1; go 0 -1 0 .7; wait 2; cam ride 4  5.6 2.4 8.5  0 .8 4  46   5.0 2.2 7.6  .2 .8 4.4  44"
shot t-city 9 1920x1080 "openregion 3; road 0 2100 1; dothaw 3; wait 4"
shot t-hud 4 1920x1080 "$EARLY; buy tow; openseg 0 1; money 140; road 0 126 1; go 0 1; hud on; follow; wait 9"
shot t-depot 5 1920x1080 "money 700; biscuits 9; buy blade_2; buy lights; hud on; depot; wait 1.6" "-depottour 2.6 -depotact 1"
shot t-spring 6 1920x1080 "$EARLY; openregion 0; thaw 0; wait .5; road 0 100 1; go 0 1; wait 1.2; cam dolly 6  337 9.5 119  353 3 150  46   329 8 121  353 4 156  46"
