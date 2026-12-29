"""Measure every shipped file again, check the promises, refresh build/music/report.json and LIST.md."""
import json
import runpy
from pathlib import Path
import numpy as np
import render
from look import load
from synth import lufs, true_peak

LOOPS = [f'{r}_{k}' for r in ('village', 'lake', 'pass', 'city', 'station') for k in 'abc'] + ['title', 'spring_a', 'depot']
WANT = {**{n: 32 * 63000 for n in LOOPS}, 'thaw': int(28 * 63000 + 5 * 44100), 'ending': int(96 * 63000 + 13 * 44100), 'trailer': 38 * 44100}
if __name__ == '__main__':
    R, bad = {}, []
    for n, w in WANT.items():
        if not (render.OUT / f'{n}.ogg').exists():
            bad.append(f'{n} is missing')
            continue
        r = render.measure(n, w, n in LOOPS)
        r['bars'] = r['samples'] / 63000
        R[n] = r
        if r['samples'] != w:
            bad.append(f"{n}: {r['samples']} samples, wanted {w}")
        if r['tp'] > -1:
            bad.append(f"{n}: true peak {r['tp']}")
        if r.get('seam', 0) > 1.2:
            bad.append(f"{n}: seam step {r['seam']} times the local slope")
        print(f"{n:11s} {r['secs']:8.3f}s {r['lufs']:6.1f} LUFS {r['tp']:6.2f} dBTP {r['kb']:5d} kB seam {r.get('seam', '-')} bands {r['bands']} corr {r['corr']}")
    for g in ('village', 'lake', 'pass', 'city', 'station'):
        a, b, c = (load(f'{g}_{k}') for k in 'abc')
        print(f'{g:8s} a+b {lufs(a + b):6.1f}  a+b+c {lufs(a + b + c):6.1f} LUFS, peak {20 * np.log10(true_peak(a + b + c)):5.2f} dBTP')
        if 20 * np.log10(true_peak(a + b + c)) > -.3:
            bad.append(f'{g}: the sum of the layers peaks too high')
    mb = sum(f.stat().st_size for f in render.OUT.glob('*.ogg')) / 1e6
    if mb > 14:
        bad.append(f'{mb:.1f} MB')
    (render.TMP / 'report.json').write_text(json.dumps(R, indent=1))
    runpy.run_path(str(Path(__file__).parent / 'listing.py'))
    print(f'{mb:.2f} MB,', 'PROBLEMS: ' + '; '.join(bad) if bad else 'all checks pass')
