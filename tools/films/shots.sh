# Every shot of the site's films:  shot <name> <seconds> <size> "<what happens before the camera runs>"      commands: unity/Assets/Game/Shots.cs
# "road r metres dir" puts her on road r, "go r dir" drives along it by the real stick, "cam ride|dolly seconds  x h z  look x h z  fov ..." is the film camera. Roads: 0 is the main road from the depot to the station.
EARLY="buy blade_2; buy lights; buy engine; buy gearbox; buy mouldboard"
MID="buy blade_v; buy lights; buy engine; buy gearbox; buy mouldboard; buy chains; buy heater; buy horn; buy aerial; buy wing_r; buy boost"

# ---- site
shot hero 13.4 1920x1080 "$EARLY; road 0 400 -1; go 0 -1; wait 2; cam ride 14  -5.2 1.7 12  -3.4 1.7 2  40   -6.4 2.3 10.5  -3.8 1.6 2  41"
shot verb-1 8.4 1920x1080 "$EARLY; road 0 66 1; go 0 1; wait 2; cam ride 9  -5 5.4 -9.5  .2 .5 5  46   -3.6 3.6 -8.2  .4 .8 6  46"
shot verb-2 8.4 1920x1080 "$EARLY; openseg 0 1; clear 352 129 5; clear 363 128 4; clear 348 124 5; road 0 96 1 1.5; go 0 1 2.2 .8; cam dolly 9  352 3.2 147  358 2 124  46   345 2.6 142  359 2.2 122  42"
shot verb-3 9 1920x1080 "openregion 0; road 0 40 1; dothaw 0; wait 2.2"

# ---- trailer
shot t-night 5 1920x1080 "$EARLY; road 0 2690 1; go 0 1 0 .8; wait .8; cam dolly 5  2 2 2  2 2 2 40"
shot t-wide 5 1920x1080 "at 262 112 90; cam dolly 5.5  398 17 236  322 3 130  40   384 14 224  316 3 128  40"
shot t-push 5 1920x1080 "road 0 24 1; go 0 1; wait .7; cam ride 5  -4.2 1.3 7.6  .6 .9 2.6  36   -5.4 1.5 8.6  .4 1.1 2.4  38"
shot t-lane 4 1920x1080 "$EARLY; road 0 330 -1; go 0 -1; wait 1.8; cam ride 4  -4.5 1.5 12  -.6 1.5 2  36   -5.5 1.9 9.5  -.6 1.4 2  40"
shot t-lake 4 1920x1080 "$MID; openregion 1; mood -1; at 540 360 75; drive 78 1.6; keep none; cam ride 4  6 1.4 9  .4 1.2 1  42   7.5 1.6 7  .4 1.2 1  42"
shot t-pass 4 1920x1080 "$MID; openseg 0 27; road 0 1500 1; go 0 1; wait 1.5; cam ride 4  -8 7 -13  2 0 8  50   -4 5 -11  1 1 10  50"
shot t-slide 7 1920x1080 "$MID; openseg 0 26; road 0 1262 1; horn; wait 2.3"
shot t-blower 4 1920x1080 "$MID; buy blower; openseg 0 40; road 0 2010 1; go 0 1; wait 1.6; cam ride 4  -6 2.2 11  1 2 2  44   -8 3 9  1 2 2  44"
shot t-flame 4 1920x1080 "$MID; buy flame; keep flame; road 0 2660 1; go 0 1; wait 1.4; cam ride 4  -6 2 10  0 1.6 3  42   -7 2.4 8  0 1.6 3  42"
shot t-city 9 1920x1080 "openregion 3; road 0 2100 1; dothaw 3; wait 4"
shot t-hud 4 1920x1080 "$EARLY; openseg 0 6; road 0 430 1; go 0 1; wait 2.5; hud on; follow; wait .5"
shot t-depot 5 1920x1080 "money 60000; biscuits 40; buy blade_v; buy lights; hud on; depot; wait 2"
shot t-spring 6 1920x1080 "$EARLY; openregion 0; thaw 0; wait .5; road 0 100 1; go 0 1; wait 1.2; cam dolly 6  335 9 118  352 3 150  46   322 7 124  350 4 158  46"
