# The score: "The Way Home"

Eight bars in D major, 6/8, dotted quarter = 84. One bar is 63000 samples at 44.1 kHz (1.428571 s), 32 bars are 2016000 samples (45.714 s). Everything is synthesised by the Python in this folder: `build/music-venv/bin/python audio/music/render.py [names]` (needs numpy, scipy, ffmpeg).

**How to play the layers.** `_a`, `_b`, `_c` of a region are stems of one mix: start all three on the same dspTime, loop each, leave `_a` at volume 1 and fade `_b` and `_c` between 0 and 1. At full volume the sum peaks below -1 dBFS, so no limiter is needed. Levels are set as a sum: a alone about -21 LUFS, a+b about -18, a+b+c about -16. All regions share tempo, length and bar grid, so regions can be crossfaded at any bar line (best at a multiple of 8 bars = 11.43 s).

| name | seconds | bars | key | loop | LUFS | true peak dBTP | what |
|---|---|---|---|---|---|---|---|
| village_a | 45.714 | 32 | D major | yes | -21.0 | -8.59 | bed: finger-picked nylon guitar, soft string trio, low piano, a rare music-box answer |
| village_b | 45.714 | 32 | D major | yes | -20.6 | -7.47 | felt piano has the tune, clarinet answers, upright bass |
| village_c | 45.714 | 32 | D major | yes | -20.3 | -8.24 | violins (descant, tenor, tune), accordion, brushes, glockenspiel |
| lake_a | 45.714 | 32 | D major | yes | -21.0 | -8.61 | bed: harp over a pedal D, vibraphone, high strings, a very big room |
| lake_b | 45.714 | 32 | D major | yes | -20.7 | -8.33 | music box has the tune, cello and flute answer, cello takes the bridge, bass |
| lake_c | 45.714 | 32 | D major | yes | -20.3 | -8.79 | the skating waltz: pizzicato oom-pah-pah, violins with the tune, two horns, sleigh bells, glockenspiel |
| pass_a | 45.714 | 32 | B minor to D major | yes | -21.0 | -8.28 | bed: strings digging in on low broken chords, held strings, deep piano |
| pass_b | 45.714 | 32 | B minor to D major | yes | -20.6 | -7.17 | horn has the tune, fiddle has the bridge, guitar, bass |
| pass_c | 45.714 | 32 | B minor to D major | yes | -20.5 | -7.49 | boots on boards (toms and felt kick), violins in octaves, accordion, timpani |
| city_a | 45.714 | 32 | D major | yes | -21.0 | -7.57 | bed: late-bar piano chords, vibraphone, quiet accordion |
| city_b | 45.714 | 32 | D major | yes | -20.7 | -7.2 | clarinet has the tune a little behind the beat, vibraphone, then piano; walking bass |
| city_c | 45.714 | 32 | D major | yes | -20.2 | -8.1 | brushes and ride, violins, low strings, cello counter-line |
| station_a | 45.714 | 32 | D minor, D major from bar 25 | yes | -21.0 | -8.4 | bed: wind, wordless choir, low D, single piano notes far apart |
| station_b | 45.714 | 32 | D minor, D major from bar 25 | yes | -20.6 | -8.33 | cello has the tune in the minor at half pace; at bar 25 a music box finds the major |
| station_c | 45.714 | 32 | D minor, D major from bar 25 | yes | -20.1 | -7.71 | full strings, horns, timpani, one cymbal swell into bar 25 where it turns to D major, sleigh bells |
| title | 45.714 | 32 | D major | yes | -19.0 | -4.62 | solo felt piano and wind |
| spring_a | 45.714 | 32 | D major | yes | -18.0 | -5.12 | thawed regions: guitar, flute, fiddle, pizzicato, shaker |
| depot | 45.714 | 32 | D major | yes | -18.0 | -9.08 | accordion band waltzing through a small garage radio (narrow, nearly mono, a little static) |
| thaw | 45.000 | 28 + ring | D major | no, plays once | -15.5 | -1.27 | full spring orchestra: 4 bars of lift, tune, bridge, tune again, last chord at 40.0 s |
| ending | 150.143 | 96 + ring | D major | no, plays once | -17.0 | -1.33 | the long drive home: solo piano; village 11.4 s; lake 22.9; skaters 34.3; pass 45.7; city 68.6; mountain 80.0; everybody 91.4 to 125.7; piano again; held chord 137.1 with music box to the end |
| trailer | 38.000 | free (3 hits) | D major | no, plays once | -15.0 | -1.12 | hits at 12.0, 22.0 and 31.0 s, last chord at 34.0 s, rings to 38 |

Tempo: dotted quarter = 84 in every file. The trailer bends slightly (80 to 84) so its bars land on the three hits.

Files: `unity/Assets/Resources/Audio/Music/<name>.ogg`, stereo 44.1 kHz Vorbis. Load with `Resources.Load<AudioClip>("Audio/Music/village_a")`. Suggested import: Vorbis quality 0.6 or higher, Compressed In Memory for the stems (all three must start together), Streaming is fine for title, thaw, ending.
