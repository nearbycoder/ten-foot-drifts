"""Render, master, encode and check the score.

    build/music-venv/bin/python audio/music/render.py [cue ...]      (no names = everything, 6 processes)
"""
import os
for k in ('OMP_NUM_THREADS', 'OPENBLAS_NUM_THREADS', 'MKL_NUM_THREADS'):
    os.environ.setdefault(k, '1')
import json
import subprocess
import sys
import time
from multiprocessing import get_context
from pathlib import Path
import numpy as np
from scipy import fft as sfft
from scipy.io import wavfile
sys.path.insert(0, str(Path(__file__).parent))
import score
from synth import SR, blocks_lufs, limit, lufs, mag_eq, rng_for, true_peak, uniform_filter1d, TAU

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'unity/Assets/Resources/Audio/Music'
TMP = ROOT / 'build/music'
# loudness: layers are stems that are added together, so each sits lower and the sum lands on target
TARGET = {'a': -21.0, 'ab': -17.8, 'abc': -15.8}
SOLO = dict(title=-19.0, spring_a=-18.0, depot=-18.0, thaw=-15.5, ending=-17.0, trailer=-15.0)
Q = dict(title=4, spring_a=4, thaw=4.5, ending=4, trailer=5)


def eqx(x, eq):
    F = sfft.rfftfreq(len(x), 1 / SR)
    return sfft.irfft(sfft.rfft(x, axis=0, workers=2) * mag_eq(F, eq)[:, None], len(x), axis=0, workers=2)


MASTER = [('hp', 32, 2), ('pk', 190, -2.2, .7), ('hs', 3200, 3.0), ('lp', 15000, 2)]


def ride(x, loop, room=2.0, ratio=.65):
    """A hand on the fader: when a bar jumps out more than `room` dB above its own surroundings, ease it back."""
    pad = 5 * SR
    p = (np.pad(x, ((pad, pad), (0, 0)), mode='wrap' if loop else 'edge') ** 2).sum(1)
    f = lambda w: 10 * np.log10(np.maximum(uniform_filter1d(uniform_filter1d(p, w), w), 1e-9))
    over = np.maximum(0, f(int(.09 * SR)) - np.maximum(f(int(1.6 * SR)), -45) - room)
    g = uniform_filter1d(uniform_filter1d(-ratio * over, int(.06 * SR)), int(.06 * SR))
    return x * 10 ** (g[pad:-pad] / 20)[:, None]


def radio(x):
    """A small wooden garage radio: narrow, warm, a little driven, nearly mono, a breath of static."""
    mid = x.mean(1)
    side = (x[:, 0] - x[:, 1]) * .5
    y = np.stack([mid + .22 * side, mid - .22 * side], 1)
    y = eqx(y, [('hp', 170, 2), ('lp', 4200, 3), ('pk', 420, 3, 1.2), ('pk', 1500, 2, 1.2), ('pk', 850, -1.5, 2)])
    y = y / np.sqrt((y ** 2).mean()) * .16
    y = np.tanh(1.5 * y + .10) - np.tanh(.10)
    r = rng_for('static')
    n = len(y)
    F = sfft.rfftfreq(n, 1 / SR)
    hiss = sfft.irfft(np.exp(1j * r.uniform(0, TAU, len(F))) * mag_eq(F, [('hp', 900, 1), ('lp', 3200, 2)]) * (F > 0), n)
    hiss *= (1 + .4 * np.sin(TAU * 5 * np.arange(n) / n)) / hiss.std() * .0011
    cr = np.zeros(n)
    at = r.integers(0, n, int(n / SR * 2.2))
    cr[at] = r.exponential(1, len(at)) * r.choice([-1, 1], len(at))
    cr = eqx(cr[:, None], [('hp', 700, 1), ('lp', 2800, 2)])[:, 0]
    y = y + (hiss + cr * .05)[:, None]
    return eqx(y, [('hp', 120, 2), ('lp', 4500, 2)])


def encode(name, x, q, loop):
    TMP.mkdir(parents=True, exist_ok=True)
    OUT.mkdir(parents=True, exist_ok=True)
    w = TMP / f'{name}.wav'
    r = rng_for('dither', name)
    d = (r.random(x.shape) - r.random(x.shape)) / 32768
    wavfile.write(w, SR, (np.clip(x + d, -1, 1) * 32767).astype(np.int16))
    o = OUT / f'{name}.ogg'
    subprocess.run(['ffmpeg', '-y', '-v', 'error', '-i', str(w), '-map_metadata', '-1', '-c:a', 'libvorbis', '-q:a', str(q), str(o)], check=True)


def finish(name, x, loop):
    """x is final audio. Returns the numbers for LIST.md."""
    encode(name, x, Q.get(name, 3), loop)
    return measure(name, len(x), loop)


def measure(name, want, loop):
    """Decode the shipped file and look at it: length, loudness, true peak, seam, spectral balance."""
    raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', str(OUT / f'{name}.ogg'), '-f', 'f32le', '-'], capture_output=True).stdout
    y = np.frombuffer(raw, np.float32).reshape(-1, 2).astype(float)
    res = dict(name=name, secs=len(y) / SR, samples=len(y), want=want, lufs=round(float(lufs(y)), 1), tp=round(20 * np.log10(true_peak(y)), 2),
               kb=(OUT / f'{name}.ogg').stat().st_size // 1024, loop=loop)
    if loop:                      # is the seam rougher than the music either side of it?
        j = np.abs(y[0] - y[-1]).max()
        d = np.abs(np.diff(np.vstack([y[-SR:], y[:SR]]), axis=0)).max(1)
        res['seam'] = round(float(j / (np.percentile(d, 99.5) + 1e-9)), 2)
        two = np.vstack([y, y])
        b = 10 * np.log10(blocks_lufs(two[len(y) - 2 * SR:len(y) + 2 * SR]) + 1e-9)
        res['seam_db'] = round(float(np.abs(np.diff(b)).max()), 1)
    F = np.fft.rfftfreq(1 << 15, 1 / SR)
    P = np.zeros(len(F))
    m = y.mean(1)
    for i in range(0, len(m) - (1 << 15), 1 << 15):
        P += np.abs(np.fft.rfft(m[i:i + (1 << 15)] * np.hanning(1 << 15))) ** 2
    P /= P.sum()
    res['bands'] = [round(float(10 * np.log10(P[(F >= a) & (F < b)].sum() + 1e-12)), 1) for a, b in ((20, 120), (120, 300), (300, 1000), (1000, 3000), (3000, 6000), (6000, 16000))]
    res['corr'] = round(float(np.corrcoef(y[:, 0], y[:, 1])[0, 1]), 2)
    return res


def render(name):
    try:
        return _render(name)
    except Exception:
        import traceback
        print('FAILED', name, traceback.format_exc(), flush=True)
        return []


def _render(name):
    t = time.time()
    c, lv = score.ALL[name]()
    out = []
    if len(lv) == 3:
        st = {k: ride(eqx(c.mix(lv[k]), MASTER), True) for k in 'abc'}
        # the bed alone, the bed with the tune, everybody: solve each gain in turn
        a = st['a'] * 10 ** ((TARGET['a'] - lufs(st['a'])) / 20)
        def solve(base, x, tgt):
            lo, hi = -40.0, 40.0
            for _ in range(14):
                g = (lo + hi) / 2
                if lufs(base + x * 10 ** (g / 20)) < tgt:
                    lo = g
                else:
                    hi = g
            return x * 10 ** (g / 20)
        b = solve(a, st['b'], TARGET['ab'])
        cc = solve(a + b, st['c'], TARGET['abc'])
        full, red = limit(a + b + cc, -1.3)
        g = np.where(np.abs(a + b + cc) > 1e-6, full / np.where(np.abs(a + b + cc) > 1e-6, a + b + cc, 1), 1).min(1)[:, None]
        for k, x in (('a', a), ('b', b), ('c', cc)):
            r = finish(f'{name}_{k}', limit(x * g, -1.4)[0], True)
            r['sum_red'] = round(float(red), 1)
            r['stem_lufs_sum'] = round(float(lufs(full)), 1)
            out.append(r)
        np.save(TMP / f'{name}_full.npy', full.astype(np.float32))
    else:
        x = c.mix(lv['a'])
        x = radio(x) if name == 'depot' else eqx(x, MASTER)
        if name not in ('trailer', 'thaw'):
            x = ride(x, c.loop)
        if not c.loop:
            n = len(x)
            f = np.ones(n)
            k = int((1.8 if name != 'ending' else 5.0) * SR)
            f[-k:] = (.5 + .5 * np.cos(np.pi * np.arange(k) / k))
            f[:200] = np.linspace(0, 1, 200)
            x = x * f[:, None]
        for _ in range(3):
            x = x * 10 ** ((SOLO[name] - lufs(x)) / 20)
            x, red = limit(x, -1.4, c.loop)
        r = finish(name, x, c.loop)
        r['sum_red'] = round(float(red), 1)
        out.append(r)
    for r in out:
        r['took'] = round(time.time() - t, 1)
        r['bars'] = r['samples'] / 63000
        print(json.dumps(r), flush=True)
    return out


if __name__ == '__main__':
    names = sys.argv[1:] or list(score.ALL)
    with get_context('fork').Pool(min(6, len(names))) as p:
        rs = [r for rr in p.imap_unordered(render, names, chunksize=1) for r in rr]
    f = TMP / 'report.json'
    old = json.loads(f.read_text()) if f.exists() else {}
    old.update({r['name']: r for r in rs})
    f.write_text(json.dumps(old, indent=1))
    print('total MB', round(sum(x.stat().st_size for x in OUT.glob('*.ogg')) / 1e6, 2))
