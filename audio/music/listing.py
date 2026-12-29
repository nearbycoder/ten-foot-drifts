"""Write LIST.md from the numbers the renderer measured."""
import json
from pathlib import Path
ROOT = Path(__file__).resolve().parents[2]
R = json.loads((ROOT / 'build/music/report.json').read_text())
WHAT = {
    'village_a': 'bed: finger-picked nylon guitar, soft string trio, low piano, a rare music-box answer', 'village_b': 'felt piano has the tune, clarinet answers, upright bass',
    'village_c': 'violins (descant, tenor, tune), accordion, brushes, glockenspiel',
    'lake_a': 'bed: harp over a pedal D, vibraphone, high strings, a very big room', 'lake_b': 'music box has the tune, cello and flute answer, cello takes the bridge, bass',
    'lake_c': 'the skating waltz: pizzicato oom-pah-pah, violins with the tune, two horns, sleigh bells, glockenspiel',
    'pass_a': 'bed: strings digging in on low broken chords, held strings, deep piano', 'pass_b': 'horn has the tune, fiddle has the bridge, guitar, bass',
    'pass_c': 'boots on boards (toms and felt kick), violins in octaves, accordion, timpani',
    'city_a': 'bed: late-bar piano chords, vibraphone, quiet accordion', 'city_b': 'clarinet has the tune a little behind the beat, vibraphone, then piano; walking bass',
    'city_c': 'brushes and ride, violins, low strings, cello counter-line',
    'station_a': 'bed: wind, wordless choir, low D, single piano notes far apart', 'station_b': 'cello has the tune in the minor at half pace; at bar 25 a music box finds the major',
    'station_c': 'full strings, horns, timpani, one cymbal swell into bar 25 where it turns to D major, sleigh bells',
    'title': 'solo felt piano and wind', 'spring_a': 'thawed regions: guitar, flute, fiddle, pizzicato, shaker', 'depot': 'accordion band waltzing through a small garage radio (narrow, nearly mono, a little static)',
    'thaw': 'full spring orchestra: 4 bars of lift, tune, bridge, tune again, last chord at 40.0 s', 'ending': 'the long drive home: solo piano; village 11.4 s; lake 22.9; skaters 34.3; pass 45.7; city 68.6; mountain 80.0; everybody 91.4 to 125.7; piano again; held chord 137.1 with music box to the end',
    'trailer': 'hits at 12.0, 22.0 and 31.0 s, last chord at 34.0 s, rings to 38',
}
KEY = {'pass': 'B minor to D major', 'station': 'D minor, D major from bar 25'}
o = ['# The score: "The Way Home"', '',
     'Eight bars in D major, 6/8, dotted quarter = 84. One bar is 63000 samples at 44.1 kHz (1.428571 s), 32 bars are 2016000 samples (45.714 s). Everything is synthesised by the Python in this folder: `build/music-venv/bin/python audio/music/render.py [names]` (needs numpy, scipy, ffmpeg).', '',
     '**How to play the layers.** `_a`, `_b`, `_c` of a region are stems of one mix: start all three on the same dspTime, loop each, leave `_a` at volume 1 and fade `_b` and `_c` between 0 and 1. At full volume the sum peaks below -1 dBFS, so no limiter is needed. Levels are set as a sum: a alone about -21 LUFS, a+b about -18, a+b+c about -16. All regions share tempo, length and bar grid, so regions can be crossfaded at any bar line (best at a multiple of 8 bars = 11.43 s).', '',
     '| name | seconds | bars | key | loop | LUFS | true peak dBTP | what |', '|---|---|---|---|---|---|---|---|']
for n, w in WHAT.items():
    if n not in R:
        continue
    r = R[n]
    bars = {'thaw': '28 + ring', 'ending': '96 + ring', 'trailer': 'free (3 hits)'}.get(n, f"{r['bars']:.0f}")
    o.append(f"| {n} | {r['secs']:.3f} | {bars} | {KEY.get(n.split('_')[0], 'D major')} | {'yes' if r['loop'] else 'no, plays once'} | {r['lufs']} | {r['tp']} | {w} |")
o += ['', 'Tempo: dotted quarter = 84 in every file. The trailer bends slightly (80 to 84) so its bars land on the three hits.',
      '', 'Files: `unity/Assets/Resources/Audio/Music/<name>.ogg`, stereo 44.1 kHz Vorbis. Load with `Resources.Load<AudioClip>("Audio/Music/village_a")`. Suggested import: Vorbis quality 0.6 or higher, Compressed In Memory for the stems (all three must start together), Streaming is fine for title, thaw, ending.']
(ROOT / 'audio/music/LIST.md').write_text('\n'.join(o) + '\n')
