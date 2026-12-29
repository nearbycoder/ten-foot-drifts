"""Instruments, hall and mastering for the Ten Foot Drifts score. Everything is computed, nothing is sampled.

Tempo is dotted-quarter = 84, so at 44.1 kHz an eighth is exactly 10500 samples and a bar of 6/8 is 63000.
Loops are rendered on a circle: notes wrap round the end, and every filter and the hall are circular
convolutions of exactly the loop length, so the seam does not exist.
"""
import functools
import zlib
import numpy as np
from scipy import fft as sfft
from scipy import signal
from scipy.ndimage import minimum_filter1d, uniform_filter1d

SR = 44100
E = 10500          # samples in an eighth note
BAR = 6 * E
TAU = 2 * np.pi
PC = dict(C=0, D=2, E=4, F=5, G=7, A=9, B=11)


def N(name):
    """'F#4' -> midi number."""
    s = name[1:]
    a = PC[name[0]]
    while s and s[0] in '#b':
        a += 1 if s[0] == '#' else -1
        s = s[1:]
    return a + 12 * (int(s) + 1)


def hz(m):
    return 440.0 * 2 ** ((np.asarray(m, dtype=float) - 69) / 12)


def rng_for(*key):
    return np.random.default_rng(zlib.crc32(repr(key).encode()))


def fade_out(n, k):
    e = np.ones(n)
    k = min(k, n)
    e[n - k:] = 0.5 + 0.5 * np.cos(np.pi * np.arange(k) / k)
    return e


def onepole(x, fc, axis=0):
    a = np.exp(-TAU * fc / SR)
    return signal.lfilter([1 - a], [1, -a], x, axis=axis)


def pan2(x, p):
    """Equal-power pan of a mono array, p in -1..1."""
    a = (p + 1) * np.pi / 4
    return np.stack([x * np.cos(a), x * np.sin(a)], 1) * 1.2


# ---------------------------------------------------------------- struck and plucked

@functools.lru_cache(maxsize=None)
def piano(m, dur, vel, var=0):
    """Felt piano: stiff-string partials, two strings per note beating in stereo, felt hammer, damper."""
    r = rng_for('pno', m, var)
    f0 = hz(m)
    n_s = int(min(dur + 0.45, 7.0) * SR)
    t = np.arange(n_s) / SR
    B = 0.00022 * 2 ** ((m - 55) / 10) + 0.00008
    k = np.arange(1, 40)
    f = k * f0 * np.sqrt(1 + B * k * k)
    keep = f < 8500
    k, f = k[keep], f[keep]
    fc = 300 + 0.85 * f0 + 1250 * vel ** 1.3
    a = np.abs(np.sin(np.pi * k * 0.117)) + 0.04
    a = a / a[0] / (1 + (f / fc) ** 2) ** 0.95 * np.exp(-f / 5200)
    if m < 48:                      # small upright: low fundamentals are weak
        a[0] *= 0.75
    t60 = 17 * 2 ** (-(m - 45) / 16)
    t60 = np.clip(t60, 1.6, 18) / (1 + 0.22 * (k - 1) ** 1.05)
    out = np.zeros((n_s, 2))
    for i in range(len(k)):
        d1 = np.exp(-6.9 * t / (t60[i] * 0.42))
        d2 = np.exp(-6.9 * t / (t60[i] * 1.25))
        env = 0.72 * d1 + 0.28 * d2
        c = r.normal(0, 0.35) + 0.42
        p1, p2 = r.uniform(0, 0.6, 2)
        w1 = np.sin(TAU * f[i] * 2 ** (c / 2400) * t + p1)
        w2 = np.sin(TAU * f[i] * 2 ** (-c / 2400) * t + p2)
        out[:, 0] += a[i] * env * (0.68 * w1 + 0.32 * w2)
        out[:, 1] += a[i] * env * (0.32 * w1 + 0.68 * w2)
    at = int((0.0075 - 0.0035 * vel) * SR)
    out[:at] *= (0.5 - 0.5 * np.cos(np.pi * np.arange(at) / at))[:, None]
    # felt and key: a soft thud and the faintest breath of the action
    th = r.normal(size=(4000, 2))
    th = onepole(onepole(th, 210), 340) * np.exp(-np.arange(4000) / 700)[:, None]
    br = onepole(onepole(r.normal(size=(5000, 2)), 1500), 2500) * np.exp(-np.arange(5000) / 900)[:, None]
    out[:4000] += th * 0.75 * (0.4 + vel)
    out[:5000] += br * 0.05 * (0.5 + vel)
    e = np.ones(n_s)
    off = int(dur * SR)
    if off < n_s:
        e[off:] = np.exp(-np.arange(n_s - off) / (0.085 * SR))
    e *= fade_out(n_s, 1500)
    p = np.clip((m - 62) / 45, -0.5, 0.5)
    out[:, 0] *= 1 - 0.55 * max(p, 0)
    out[:, 1] *= 1 + 0.55 * min(p, 0)
    return out * e[:, None] * vel ** 1.4


@functools.lru_cache(maxsize=None)
def bars(m, dur, vel, kind='box', var=0):
    """Tuned metal: music box comb, glockenspiel, vibraphone, celesta."""
    r = rng_for(kind, m, var)
    f0 = hz(m)
    spec = {
        'box': ([1, 2.003, 5.93, 9.4], [1, .10, .11, .03], [2.6, 1.2, .25, .12]),
        'glock': ([1, 2.756, 5.404], [1, .16, .05], [3.0, .7, .25]),
        'vibes': ([1, 3.984, 9.9], [1, .13, .02], [5.0, 1.5, .3]),
        'celesta': ([1, 2.0, 4.02, 6.8], [1, .22, .07, .02], [2.2, 1.3, .5, .2]),
    }[kind]
    t60 = np.array(spec[2]) * 2 ** (-(m - 76) / 26)
    n_s = int(min(t60[0] * 0.95, dur + (3.0 if kind != 'vibes' else 1.0), 5.5) * SR)
    t = np.arange(n_s) / SR
    out = np.zeros((n_s, 2))
    for q, a, d in zip(*spec[:2], t60):
        f = f0 * q
        if f > 9500:
            continue
        a = a * (0.55 + 0.6 * vel if q > 1 else 1) / (1 + (f / 6000) ** 2)
        for c in (0, 1):
            det = r.normal(0, 0.8)
            out[:, c] += a * np.sin(TAU * f * 2 ** (det / 1200) * t + r.uniform(0, 1)) * np.exp(-6.9 * t / d)
    if kind == 'vibes':
        ph = r.uniform(0, TAU)
        trem = 1 - 0.16 * (1 + np.sin(TAU * 4.6 * t + ph)) * np.minimum(1, t / 0.4)
        out *= trem[:, None]
        off = int(dur * SR)
        if off < n_s:
            out[off:] *= np.exp(-np.arange(n_s - off) / (0.22 * SR))[:, None]
    at = int({'box': .0012, 'glock': .0018, 'vibes': .005, 'celesta': .003}[kind] * SR)
    out[:at] *= np.linspace(0, 1, at)[:, None]
    tick = onepole(signal.lfilter([1, -0.9], [1], r.normal(size=600)), 3500) * np.exp(-np.arange(600) / 90)
    out[:600] += (tick * {'box': .10, 'glock': .05, 'vibes': .03, 'celesta': .03}[kind])[:, None]
    p = np.clip(r.normal(0, 0.18) + (m - 80) / 60, -0.6, 0.6)
    out[:, 0] *= 1 - 0.6 * max(p, 0)
    out[:, 1] *= 1 + 0.6 * min(p, 0)
    return out * fade_out(n_s, 2500)[:, None] * vel ** 1.4


@functools.lru_cache(maxsize=None)
def pluck(m, dur, vel, kind='nylon', var=0):
    """Extended Karplus-Strong: Lagrange-tuned loop, pluck position comb, finger noise."""
    r = rng_for(kind, m, var)
    f0 = hz(m) * 2 ** (r.normal(0, 1.2) / 1200)
    T, s, pos, fex = {
        'nylon': (3.4, .30, .17, 1200 + 2900 * vel),
        'harp': (5.0, .22, .30, 1400 + 2600 * vel),
        'pizz': (0.75, .46, .22, 700 + 1500 * vel),
    }[kind]
    T = T * 2 ** (-(m - 55) / 22)
    n_s = int(min(T * 1.05, dur + 0.5, 6) * SR)
    P = SR / f0 - s                      # the one-zero damping filter delays by s
    D = int(np.floor(P)) - 1
    fr = P - D                           # 1..2: cubic Lagrange is best centred
    x = np.arange(4)
    lag = np.array([np.prod([(fr - j) / (i - j) for j in x if j != i]) for i in x])
    g = 10 ** (-3 / (T * f0))
    loop = np.convolve(lag, [1 - s, s]) * g
    den = np.zeros(D + len(loop))
    den[0] = 1
    den[D:] -= loop
    L = int(round(SR / f0))
    ex = np.zeros(n_s)
    tri = np.interp(np.arange(L), [0, L * pos, L - 1], [0, 1, 0]) - 0.5
    ex[:L] = 0.55 * tri * np.hanning(L) ** 0.3 + 0.35 * r.normal(size=L) * np.hanning(L) ** 0.5
    ex = onepole(onepole(ex, fex), fex * 1.7)
    d = max(1, int(L * pos))
    ex[d:] -= 0.75 * ex[:-d].copy()
    y = signal.lfilter([1.0], den, ex)
    y -= onepole(y, 35)
    y /= np.sqrt(np.mean(y[:4 * L] ** 2)) * 3 + 1e-9
    nz = onepole(signal.lfilter([1, -1], [1], r.normal(size=1500)), 2600) * np.exp(-np.arange(1500) / 260)
    y[:min(1500, n_s)] += nz[:n_s] * 0.10 * (0.4 + vel)
    e = fade_out(n_s, 1500)
    off = int(dur * SR)
    if off < n_s:
        e[off:] *= np.exp(-np.arange(n_s - off) / ((0.09 if kind != 'harp' else .35) * SR))
    y *= e * vel ** 1.4
    w = 0.25 if kind != 'harp' else 0.5
    return pan2(y, np.clip((m - 60) / 40, -1, 1) * w + r.normal(0, 0.05))


@functools.lru_cache(maxsize=None)
def bass(m, dur, vel, var=0):
    """Upright bass: a round finger, wood, a little growl that opens after the attack."""
    r = rng_for('bass', m, var)
    f0 = hz(m)
    n_s = int(min(dur + 0.3, 3.5) * SR)
    t = np.arange(n_s) / SR
    ph = TAU * np.cumsum(f0 * 2 ** (14 * np.exp(-t / 0.05) / 1200)) / SR
    y = np.zeros(n_s)
    for k in range(1, 15):
        f = k * f0 * np.sqrt(1 + 0.00025 * k * k)
        if f > 1800:
            break
        a = (abs(np.sin(np.pi * k * 0.23)) + .05) / k ** 0.75 / (1 + (f / (260 + 380 * vel)) ** 2)
        T = 3.4 / (1 + 0.32 * (k - 1))
        env = np.exp(-6.9 * t / T)
        if k in (2, 3, 4, 5):
            env = env * (0.75 + 0.6 * (1 - np.exp(-t / 0.09)) * np.exp(-t / 0.7))
        y += a * env * np.sin(ph * f / f0 + r.uniform(0, .5))
    at = int(0.006 * SR)
    y[:at] *= np.linspace(0, 1, at) ** 1.5
    q = min(5000, n_s)
    th = onepole(onepole(r.normal(size=q), 260), 700) * np.exp(-np.arange(q) / 900)
    y[:q] += th * 1.6 * vel
    e = fade_out(n_s, 1200)
    off = int(dur * SR)
    if off < n_s:
        e[off:] *= np.exp(-np.arange(n_s - off) / (0.06 * SR))
    return pan2(y * e * vel ** 1.3, 0.0)


# ---------------------------------------------------------------- brushes, drums, bells

def _bp(x, lo, hi):
    s = signal.butter(2, [lo, hi], 'bandpass', fs=SR, output='sos')
    return signal.sosfilt(s, x, axis=0)


@functools.lru_cache(maxsize=None)
def drum(kind, vel=0.7, var=0):
    r = rng_for('drum', kind, var)
    if kind == 'swish':            # a brush drawn round the head
        n = int(0.62 * SR)
        x = _bp(r.normal(size=(n, 2)), 1100, 5200)
        u = np.arange(n) / n
        e = np.sin(np.pi * u ** 0.7) ** 1.6
        o = onepole(x * e[:, None], 4200) * 0.5
        lr = 0.5 + 0.3 * np.cos(np.pi * u + r.uniform(-.4, .4))
        return o * np.stack([lr, 1 - lr], 1) * 2 * vel ** 1.3
    if kind == 'tap':              # brush tap on the snare
        n = int(0.26 * SR)
        t = np.arange(n) / SR
        x = _bp(r.normal(size=(n, 2)), 900, 5000) * (np.exp(-t / .035) + .22 * np.exp(-t / .11))[:, None]
        b = sum(a * np.sin(TAU * f * t + r.uniform(0, 6)) * np.exp(-t / d) for f, a, d in
                ((186, .55, .05), (278, .3, .035), (331, .2, .03)))
        o = onepole(x, 4500) * .8 + b[:, None] * .5
        o[:60] *= np.linspace(0, 1, 60)[:, None]
        return o * fade_out(n, 2000)[:, None] * vel ** 1.4
    if kind == 'kick':             # feathered bass drum with a felt beater
        n = int(0.42 * SR)
        t = np.arange(n) / SR
        ph = TAU * np.cumsum(50 + 34 * np.exp(-t / .03)) / SR
        o = np.sin(ph) * np.exp(-t / .13) + .25 * np.sin(ph * 1.6) * np.exp(-t / .05)
        o += onepole(onepole(r.normal(size=n), 400), 900) * np.exp(-t / .014) * 1.3
        o[:130] *= np.linspace(0, 1, 130)
        return pan2(o * fade_out(n, 3000) * vel ** 1.4, 0)
    if kind in ('tom', 'boom'):
        big = kind == 'boom'
        n = int((2.8 if big else .9) * SR)
        t = np.arange(n) / SR
        f0 = 44 if big else 86 * 2 ** (r.integers(-1, 2) * 3 / 12)
        o = np.zeros(n)
        for q, a, d in ((1, 1, .75), (1.59, .42, .3), (2.14, .28, .2), (2.65, .16, .12), (3.2, .1, .08)):
            o += a * np.sin(TAU * f0 * q * np.cumsum(1 + .16 * np.exp(-t / .035)) / SR) * np.exp(-t / (d * (1 if big else .3)))
        o += onepole(onepole(r.normal(size=n), 700), 1500) * np.exp(-t / .03) * (2.4 if big else 1.4)
        o[:90] *= np.linspace(0, 1, 90)
        return pan2(o * fade_out(n, 6000) * vel ** 1.4, 0 if big else -.25 + .25 * (var % 3))
    if kind == 'sleigh':           # a shaken strap of twenty small bells, never brighter than snow
        n = int(0.5 * SR)
        t = np.arange(n) / SR
        o = np.zeros((n, 2))
        for i in range(34):
            f = r.uniform(2600, 7200)
            at = int(abs(r.normal(0, .022)) * SR)
            d = r.uniform(.05, .16)
            s = np.sin(TAU * f * t[:n - at]) * np.exp(-t[:n - at] / d)
            p = r.uniform(.2, .8)
            a = r.uniform(.3, 1) / (1 + (f / 5000) ** 3)
            o[at:, 0] += s * a * p
            o[at:, 1] += s * a * (1 - p)
        o[:80] *= np.linspace(0, 1, 80)[:, None]
        return o * fade_out(n, 5000)[:, None] * .16 * vel ** 1.4
    if kind == 'shaker':
        n = int(0.16 * SR)
        u = np.arange(n) / n
        return onepole(_bp(r.normal(size=(n, 2)), 2500, 7000), 5000) * (np.sin(np.pi * u ** .6) ** 2)[:, None] * vel ** 1.4
    if kind == 'ride':
        n = int(1.4 * SR)
        t = np.arange(n) / SR
        o = np.zeros((n, 2))
        for i in range(40):
            f = r.uniform(900, 6800)
            for c in (0, 1):
                o[:, c] += np.sin(TAU * f * t + r.uniform(0, 6)) * np.exp(-t / r.uniform(.12, .5)) / (1 + (f / 3500) ** 2) * r.uniform(.3, 1)
        o[:70] *= np.linspace(0, 1, 70)[:, None]
        return o * fade_out(n, 8000)[:, None] * .12 * vel ** 1.4
    raise KeyError(kind)


def cymbal_swell(dur, tail=3.0, peak=1.0, seed=0):
    """A suspended cymbal rolled with soft mallets: noise coloured by many modes, opening as it grows."""
    r = rng_for('cym', seed)
    n, k = int((dur + tail) * SR), int(dur * SR)
    x = r.normal(size=(n, 2))
    lo, hi = onepole(_bp(x, 350, 2400), 1800), onepole(_bp(x, 2400, 9000), 6500)
    e = np.ones(n)
    e[:k] = np.linspace(0, 1, k) ** 2.6
    e[k:] = np.exp(-np.arange(n - k) / (tail * SR / 4.5))
    e2 = np.ones(n)
    e2[:k] = np.linspace(0, 1, k) ** 4
    e2[k:] = np.exp(-np.arange(n - k) / (tail * SR / 8))
    return (lo * e[:, None] * .8 + hi * e2[:, None] * .8) * fade_out(n, 8000)[:, None] * peak


@functools.lru_cache(maxsize=None)
def timp(m, dur, vel=0.7, var=0):
    r = rng_for('timp', m, var)
    n = int(2.6 * SR)
    t = np.arange(n) / SR
    f = hz(m)
    o = np.zeros(n)
    for q, a, d in ((1, 1, .8), (1.5, .55, .55), (1.98, .35, .4), (2.44, .2, .3), (2.9, .1, .22), (.62, .3, .09)):
        o += a * np.sin(TAU * f * q * t + r.uniform(0, 1)) * np.exp(-t / d)
    o += onepole(onepole(r.normal(size=n), 500), 1100) * np.exp(-t / .02) * 2.2 * vel
    o[:150] *= np.linspace(0, 1, 150)
    return pan2(o * fade_out(n, 6000) * vel ** 1.4, .18)


# ---------------------------------------------------------------- bowed, blown and squeezed: legato lines

def _tab(amps):
    x = np.arange(2048) / 2048
    return np.append(sum(a * np.sin(TAU * (i + 1) * x) for i, a in enumerate(amps) if a), 0).astype(np.float32)


def _lp(f, fc, o=2):
    return 1 / (1 + (f / fc) ** o)


TIMBRE = {
    # soft(k,f), bright(k,f), players, detune cents, vibrato(cents, Hz), attack, release, glide, noise, spread s, width
    'strings': dict(s=lambda k, f: k ** -.8 * _lp(f, 2000), b=lambda k, f: k ** -.85 * _lp(f, 4600, 2.4),
                    n=7, det=6, vib=(11, 5.4), at=.22, rel=.34, gl=.045, noise=.020, spread=.022, width=.75),
    'spic': dict(s=lambda k, f: k ** -.95 * _lp(f, 2000), b=lambda k, f: k ** -.8 * _lp(f, 4400, 2.4),
                 n=6, det=6, vib=(3, 5.4), at=.022, rel=.13, gl=.01, noise=.05, spread=.009, width=.6),
    'fiddle': dict(s=lambda k, f: k ** -.8 * _lp(f, 2300), b=lambda k, f: k ** -.8 * _lp(f, 4800, 2.4),
                   n=2, det=4, vib=(14, 5.6), at=.09, rel=.2, gl=.035, noise=.03, spread=.012, width=.25),
    'cello': dict(s=lambda k, f: k ** -.9 * _lp(f, 1300), b=lambda k, f: k ** -.75 * _lp(f, 3200, 2.4),
                  n=2, det=3, vib=(15, 5.0), at=.13, rel=.3, gl=.05, noise=.022, spread=.012, width=.2),
    'reed': dict(s=lambda k, f: np.where(k % 2 == 1, k ** -1.15, .05 * k ** -.4) * _lp(f, 2300),
                 b=lambda k, f: np.where(k % 2 == 1, k ** -.75, .14 * k ** -.4) * _lp(f, 3000, 2.6),
                 n=1, det=0, vib=(5, 4.8), at=.055, rel=.12, gl=.022, noise=.016, spread=0, width=0),
    'flute': dict(s=lambda k, f: np.where(k < 6, np.array([0, 1, .28, .10, .03, .015])[np.minimum(k, 5).astype(int)], 0),
                  b=lambda k, f: np.where(k < 7, np.array([0, 1, .55, .22, .08, .04, .02])[np.minimum(k, 6).astype(int)], 0),
                  n=1, det=0, vib=(13, 5.1), at=.07, rel=.14, gl=.024, noise=.05, spread=0, width=0),
    'accordion': dict(s=lambda k, f: k ** -.75 * _lp(f, 1300) * (1 + .5 * np.cos(k * 1.1)),
                      b=lambda k, f: k ** -.6 * _lp(f, 2300) * (1 + .5 * np.cos(k * 1.1)),
                      n=3, det=0, fixed=(-6.5, 0, 7.5), vib=(0, 5), at=.10, rel=.16, gl=.004, noise=.006, spread=0, width=.35),
    'horn': dict(s=lambda k, f: k ** -.7 * _lp(f, 820, 2.8), b=lambda k, f: k ** -.35 * _lp(f, 1750, 3),
                 n=3, det=4, vib=(3, 4.6), at=.10, rel=.24, gl=.04, noise=.008, spread=.014, width=.3),
    'choir': dict(s=lambda k, f: k ** -1.1 * _lp(f, 800), b=lambda k, f: k ** -.9 * _lp(f, 1700),
                  n=8, det=8, vib=(17, 5.2), at=.45, rel=.7, gl=.08, noise=.03, spread=.035, width=.85),
}


def _slow(r, n, rate):
    k = int(n / SR * rate) + 4
    x = np.interp(np.arange(n) * rate / SR, np.arange(k), r.normal(size=k))
    return x


def line(notes, timbre, bright=0.5, seed=0, players=None):
    """Render a legato line. notes: (start, length, midi, vel) in samples. Yields (offset, stereo) phrases.

    One bow or one breath runs through the phrase: pitch glides, the tone dips at each change, vibrato
    arrives late on long notes, and brightness follows loudness. Each player is his own person.
    """
    T = TIMBRE[timbre]
    notes = sorted(notes)
    phr = []
    for nt in notes:
        if phr and nt[0] - (phr[-1][-1][0] + phr[-1][-1][1]) < 0.03 * SR:
            phr[-1].append(nt)
        else:
            phr.append([nt])
    np_ = players or T['n']
    for pi, ph in enumerate(phr):
        t0 = ph[0][0]
        end = ph[-1][0] + ph[-1][1] - t0
        rel = int(T['rel'] * SR)
        n = int(end + rel * 1.6)
        fmax = hz(max(x[2] for x in ph))
        fmean = hz(np.mean([x[2] for x in ph]))
        K = np.arange(1, max(3, min(60, int(9000 / fmax))) + 1).astype(float)
        a_s, a_b = np.asarray(T['s'](K, K * fmean), float), np.asarray(T['b'](K, K * fmean), float)
        a_s, a_b = a_s / np.sqrt((a_s ** 2).sum()), a_b / np.sqrt((a_b ** 2).sum())
        ts, tb = _tab(a_s), _tab(a_b)
        # score curves shared by everyone
        pit = np.zeros(n)
        lev = np.zeros(n)
        dip = np.ones(n)
        vibe = np.zeros(n)
        for i, (st, ln, m, v) in enumerate(ph):
            a, b = int(st - t0), int(ph[i + 1][0] - t0) if i + 1 < len(ph) else n
            pit[a:b] = m
            u = np.arange(b - a) / max(1, ln)
            shape = .84 + .22 * np.sin(np.pi * np.clip(u, 0, 1) ** .75) if ln > .5 * SR else np.ones(b - a)
            lev[a:b] = v * shape
            sec = np.arange(b - a) / SR
            vibe[a:b] = np.clip((sec - .22) / .5, 0, 1) if ln > .4 * SR else 0
            if i:
                w = int(.05 * SR)
                lo, hi = max(0, a - w), min(n, a + w)
                x = (np.arange(lo, hi) - a) / (.018 * SR)
                same = ph[i - 1][2] == m
                dip[lo:hi] = np.minimum(dip[lo:hi], 1 - (.62 if same else .30) * np.exp(-x * x))
        g = max(3, int(T['gl'] * SR))
        pit = uniform_filter1d(uniform_filter1d(pit, g, mode='nearest'), g, mode='nearest')
        lev = uniform_filter1d(uniform_filter1d(lev, int(.07 * SR), mode='nearest'), int(.05 * SR), mode='nearest')
        vibe = uniform_filter1d(vibe, int(.12 * SR), mode='nearest')
        at = min(int(T['at'] * SR), max(200, int(ph[0][1] * .8)))
        env = np.ones(n)
        env[:at] = .5 - .5 * np.cos(np.pi * np.arange(at) / at)
        end = int(end)
        env[end:] = np.exp(-4.2 * np.arange(n - end) / rel) * fade_out(n - end, (n - end) // 2)
        out = np.zeros((n, 2))
        for p in range(np_):
            r = rng_for(timbre, seed, pi, p)
            det = T['fixed'][p % 3] if 'fixed' in T else (r.normal(0, T['det']) if np_ > 1 else 0)
            t = np.arange(n) / SR
            rate = T['vib'][1] * r.uniform(.92, 1.08)
            vph = TAU * rate * t + .5 * _slow(r, n, 1.2) + r.uniform(0, TAU)
            cents = det + 2.2 * _slow(r, n, 2.5) + T['vib'][0] * r.uniform(.75, 1.25) * vibe * np.sin(vph)
            if timbre in ('reed', 'flute', 'horn'):
                cents = cents - 16 * np.exp(-t / .03)
            phs = np.cumsum(hz(pit + cents / 100)) / SR + r.uniform()
            amp = lev ** 1.35 * env * dip * (1 + .07 * _slow(r, n, 3)) * (1 + .05 * vibe * np.sin(vph + 1))
            br = np.clip(bright * (.25 + 1.0 * lev) * (.55 + .45 * env), 0, 1)
            x = (phs - np.floor(phs)) * 2048
            i0 = x.astype(np.int32)
            fr = (x - i0).astype(np.float32)
            sg = (ts[i0] * (1 - fr) + ts[i0 + 1] * fr) * (1 - br) + (tb[i0] * (1 - fr) + tb[i0 + 1] * fr) * br
            if T['noise']:
                nz = r.normal(size=n)
                nz = onepole(nz - onepole(nz, 700), 2600)
                sg = sg + nz * T['noise'] * 4 * (.6 + .8 * np.exp(-t / .06))
            sh = int(abs(r.normal(0, T['spread'])) * SR) if T['spread'] else 0
            y = sg * amp
            if sh:
                y = np.concatenate([np.zeros(sh), y[:-sh]]) * fade_out(n, 600)
            pn = 0 if np_ == 1 else T['width'] * (2 * (p + .5) / np_ - 1)
            out += pan2(y, pn)
        yield int(t0), out / np.sqrt(np_)


# ---------------------------------------------------------------- the room, the desk

def hall(rt=2.4, n=None, bright=.5, pre=.022, seed=1, size=1.0):
    """A synthesised hall: sparse early reflections, then decorrelated noise whose bands die at their own rates."""
    r = rng_for('hall', seed)
    ln = int(min(rt * 1.35, 6.5) * SR)
    t = np.arange(ln) / SR
    out = np.zeros((ln, 2))
    edges = [90, 200, 400, 800, 1600, 3200, 6400, 11000]
    mult = [1.18, 1.15, 1.05, 1.0, .82, .56, .32]
    gain = [.8, 1.0, 1.0, .95, .8, .45 + .4 * bright, .2 + .3 * bright]
    F = np.fft.rfftfreq(ln, 1 / SR)
    for lo, hi, m, g in zip(edges[:-1], edges[1:], mult, gain):
        for c in (0, 1):
            X = np.fft.rfft(r.normal(size=ln))
            w = 1 / (1 + (lo / np.maximum(F, 1)) ** 6) / (1 + (F / hi) ** 6)
            y = np.fft.irfft(X * w, ln)
            y /= y.std()
            out[:, c] += y * np.exp(-6.9 * t / (rt * m)) * g * np.sqrt((hi - lo) / 1000) ** .35
    out *= (1 - np.exp(-t / (.018 * size)))[:, None]
    out /= np.sqrt((out ** 2).sum(0).mean())
    er = np.zeros((ln, 2))
    for i in range(14):
        d = int((.008 + .075 * size * r.uniform() ** 1.2) * SR)
        c = r.uniform(.15, .85)
        a = .20 * np.exp(-d / SR / .05)
        er[d] += np.array([c, 1 - c]) * a * r.choice([-1, 1])
    er = onepole(er, 5000)
    p = int(pre * SR)
    ir = np.zeros((ln + p, 2))
    ir[p:] = out * .85
    ir[:ln] += er
    return ir


def mag_eq(F, eq):
    """Zero-phase magnitude curve. eq: ('hp',f,order) ('lp',f,order) ('pk',f,dB,Q) ('ls',f,dB) ('hs',f,dB)"""
    g = np.ones_like(F)
    f = np.maximum(F, 1e-3)
    for e in eq:
        if e[0] == 'hp':
            g = g / np.sqrt(1 + (e[1] / f) ** (2 * e[2]))
        elif e[0] == 'lp':
            g = g / np.sqrt(1 + (f / e[1]) ** (2 * e[2]))
        elif e[0] == 'pk':
            bw = np.log2(f / e[1]) * e[3] * 1.4
            g = g * 10 ** (e[2] * np.exp(-bw * bw) / 20)
        elif e[0] == 'ls':
            g = g * 10 ** (e[2] / (1 + (f / e[1]) ** 2) / 20)
        elif e[0] == 'hs':
            g = g * 10 ** (e[2] / (1 + (e[1] / f) ** 2) / 20)
    return g


BUS_EQ = {
    'piano': [('hp', 45, 2), ('pk', 2600, 1, 1), ('lp', 9000, 1)],
    'guitar': [('hp', 75, 2), ('pk', 102, 2.5, 3), ('pk', 205, 2.5, 3), ('pk', 390, 1.5, 3), ('pk', 1200, -1.5, 1), ('pk', 3200, 2, 1), ('lp', 9000, 1)],
    'harp': [('hp', 70, 2), ('pk', 260, 2, 1), ('lp', 7000, 1)],
    'pizz': [('hp', 80, 2), ('pk', 280, 4, 2), ('pk', 480, 2, 2), ('lp', 5000, 1)],
    'strings': [('hp', 60, 2), ('pk', 285, 3, 3), ('pk', 470, 2.5, 3), ('pk', 900, -2, 2), ('pk', 2300, 1.5, 1.5), ('pk', 3600, -2.5, 1.5), ('hs', 5000, 2), ('lp', 10000, 2)],
    'fiddle': [('hp', 150, 2), ('pk', 290, 3, 4), ('pk', 480, 4, 4), ('pk', 850, -3, 2), ('pk', 1150, 2, 4), ('pk', 2400, 2, 2), ('lp', 8500, 2)],
    'cello': [('hp', 55, 2), ('pk', 110, 2, 3), ('pk', 220, 3.5, 3), ('pk', 400, 2.5, 4), ('pk', 700, -3, 2), ('pk', 1500, 2, 2), ('lp', 7000, 2)],
    'reed': [('hp', 110, 2), ('pk', 1500, 2, 1.5), ('lp', 7000, 2)],
    'flute': [('hp', 200, 2), ('lp', 6500, 1)],
    'accordion': [('hp', 130, 2), ('pk', 600, 2, 1.5), ('pk', 1600, -1, 1), ('lp', 5200, 2)],
    'horn': [('hp', 70, 2), ('pk', 340, 2.5, 2), ('pk', 700, 1.5, 2), ('lp', 4800, 2)],
    'choir': [('hp', 120, 2), ('pk', 380, 5, 2.5), ('pk', 800, 4, 3), ('pk', 1500, -6, 1.5), ('pk', 2700, 3, 3), ('lp', 7000, 2)],
    'bass': [('hp', 34, 2), ('pk', 98, 2, 2), ('pk', 800, 2.5, 1), ('lp', 3800, 1)],
    'box': [('hp', 300, 2), ('lp', 7500, 2)], 'glock': [('hp', 300, 2), ('lp', 7500, 2)],
    'vibes': [('hp', 120, 2), ('lp', 6000, 2)], 'celesta': [('hp', 150, 2), ('lp', 6500, 2)],
    'perc': [('hp', 32, 2), ('lp', 7500, 2)], 'sleigh': [('hp', 1500, 2), ('lp', 7000, 2)],
    'timp': [('hp', 38, 2)], 'cym': [('hp', 250, 1), ('lp', 7500, 1)], 'wind': [],
}


# the wood round the strings: gain dB, decay s, low and high edge. A few milliseconds of diffuse glow.
BODY = {'piano': (-5, .050, 90, 2600), 'guitar': (-7, .022, 90, 2400), 'pizz': (-6, .018, 150, 2600), 'strings': (-8, .020, 180, 3800),
        'fiddle': (-7, .016, 200, 4200), 'cello': (-7, .022, 90, 2600), 'bass': (-10, .030, 50, 900), 'harp': (-10, .025, 100, 2500)}


def body(kind, L, F):
    g, tau, lo, hi = BODY[kind]
    r = rng_for('body', kind)
    n = int(tau * 7 * SR)
    ir = r.normal(size=(n, 2)) * np.exp(-np.arange(n) / tau / SR)[:, None]
    ir = _bp(ir, lo, hi)
    ir[:40] *= np.linspace(0, 1, 40)[:, None]
    ir *= 10 ** (g / 20) / np.sqrt((ir ** 2).sum(0))
    ir[0] += 1
    return sfft.rfft(ir, L, axis=0, workers=2)


def kweight(F):
    """BS.1770 weighting as a magnitude curve."""
    z = np.exp(-1j * TAU * F / SR)
    def bq(b, a):
        return np.abs((b[0] + b[1] * z + b[2] * z * z) / (1 + a[1] * z + a[2] * z * z))
    K = np.tan(np.pi * 1681.974450955533 / SR); Q = .7071752369554196
    Vh = 10 ** (3.999843853973347 / 20); Vb = Vh ** .4996667741545416
    a0 = 1 + K / Q + K * K
    w1 = bq([(Vh + Vb * K / Q + K * K) / a0, 2 * (K * K - Vh) / a0, (Vh - Vb * K / Q + K * K) / a0], [1, 2 * (K * K - 1) / a0, (1 - K / Q + K * K) / a0])
    K = np.tan(np.pi * 38.13547087602444 / SR); Q = .5003270373238773
    a0 = 1 + K / Q + K * K
    w2 = bq([1, -2, 1], [1, 2 * (K * K - 1) / a0, (1 - K / Q + K * K) / a0])
    return w1 * w2


def blocks_lufs(x):
    n = len(x)
    F = sfft.rfftfreq(n, 1 / SR)
    y = sfft.irfft(sfft.rfft(x, axis=0, workers=2) * kweight(F)[:, None], n, axis=0, workers=2)
    p = (y ** 2).sum(1)
    c = np.concatenate([[0], np.cumsum(p)])
    w, h = int(.4 * SR), int(.1 * SR)
    st = np.arange(0, max(1, n - w), h)
    return (c[np.minimum(st + w, n)] - c[st]) / w


def lufs(x):
    p = blocks_lufs(x)
    p = p[p > 10 ** ((-70 + .691) / 10)]
    if not len(p):
        return -99
    p2 = p[p > p.mean() * .1]
    return -.691 + 10 * np.log10(p2.mean())


def level(x):
    """How loud a part is when it is really playing: 85th percentile of 400 ms loudness."""
    p = blocks_lufs(x)
    p = p[p > p.max() * 1e-3]
    return -.691 + 10 * np.log10(np.percentile(p, 85) + 1e-12)


def true_peak(x):
    return np.abs(signal.resample_poly(np.vstack([x[-64:], x, x[:64]]), 4, 1, axis=0)).max()


def limit(x, ceil_db=-1.4, loop=True):
    c = 10 ** (ceil_db / 20)
    pad = 8192
    y = np.pad(x, ((pad, pad), (0, 0)), mode='wrap' if loop else 'constant')
    up = np.abs(signal.resample_poly(y, 4, 1, axis=0)).max(1)[:len(y) * 4].reshape(-1, 4).max(1)
    g = np.minimum(1, c / np.maximum(up, 1e-9))
    if g.min() >= 1:
        return x, 0.0
    w = int(.006 * SR) | 1
    g = minimum_filter1d(g, 2 * w)
    rel = int(.09 * SR)
    g = np.minimum(g, minimum_filter1d(g, rel))
    h = np.hanning(2 * w + 1)
    g = signal.fftconvolve(g, h / h.sum(), 'same')
    slow = uniform_filter1d(g, rel)
    g = np.minimum(g, slow)
    g = uniform_filter1d(g, w)
    return (y * g[:, None])[pad:-pad], 20 * np.log10(g.min())


class Cue:
    """A stack of buses on a circle (loop) or a strip (one-shot)."""

    def __init__(s, bars_, loop=True, tail=0.0, rt=2.2, bright=.5, seed=1, size=1.0, tmap=None):
        s.loop, s.n = loop, int(bars_ * BAR + tail * SR)
        s.buses, s.rt, s.bright, s.seed, s.size = {}, rt, bright, seed, size
        s.auto = None                      # optional fader moves: (seconds, dB)
        s.tmap = tmap                      # optional eighth -> sample map
        s.jit = rng_for('jit', seed)

    def pos(s, e8):
        return float(s.tmap(e8)) if s.tmap else e8 * E

    def put(s, bus, at, x, g=1.0):
        if bus not in s.buses:
            s.buses[bus] = np.zeros((s.n, 2))
        b, at, ln = s.buses[bus], int(at), len(x)
        if s.loop:
            at %= s.n
            while ln:
                k = min(ln, s.n - at)
                b[at:at + k] += x[:k] * g
                x, ln, at = x[k:], ln - k, 0
        else:
            if at < 0:
                x, ln, at = x[-at:], ln + at, 0
            k = min(ln, s.n - at)
            if k > 0:
                b[at:at + k] += x[:k] * g

    def hit(s, bus, inst, notes, ring=0.0, human=.007, **kw):
        """Struck and plucked notes: (start8, len8, midi, vel)."""
        for i, (st, ln, m, v) in enumerate(notes):
            v = float(np.clip(np.round(v * s.jit.uniform(.93, 1.07), 2), .05, 1))
            a = s.pos(st)
            d = round((s.pos(st + ln) - a) / SR + ring, 2)
            s.put(bus, a + s.jit.normal(0, human) * SR + (.010 * SR if human else 0), inst(int(m), d, v, var=int(s.jit.integers(0, 3)), **kw))

    def sing(s, bus, timbre, notes, bright=.5, players=None, late=.0):
        ns = [(int(s.pos(a) + late * SR), int(s.pos(a + b) - s.pos(a)), m, v) for a, b, m, v in notes]
        for at, x in line(ns, timbre, bright, seed=zlib.crc32((bus + str(len(s.buses)) + str(notes[0])).encode()) % 9999, players=players):
            s.put(bus, at, x)

    def perc(s, bus, kind, hits, human=.006):
        for st, v in hits:
            v = float(np.clip(np.round(v * s.jit.uniform(.88, 1.1), 2), .05, 1))
            lead = .30 if kind == 'swish' else 0
            s.put(bus, s.pos(st) - lead * SR * .6 + s.jit.normal(0, human) * SR, drum(kind, v, int(s.jit.integers(0, 5))))

    def wind(s, bus, lo=220, hi=900, gust=.12, seed=5, whistle=0.0):
        """Wind that has no beginning: band noise built from random phases, breathing on whole cycles of the loop."""
        r = rng_for('wind', seed)
        F = sfft.rfftfreq(s.n, 1 / SR)
        t = np.arange(s.n) / s.n
        out = np.zeros((s.n, 2))
        for i, fc in enumerate(np.geomspace(lo, hi, 5)):
            q = 1.2 + whistle * 3
            w = np.exp(-(np.log2(np.maximum(F, 1) / fc) * q) ** 2)
            cyc = max(1, int(s.n / SR * gust))
            g = 1 + .8 * np.sin(TAU * (r.integers(1, cyc + 1) * t + r.uniform())) + .5 * np.sin(TAU * (r.integers(1, 2 * cyc + 1) * t + r.uniform()))
            g = np.maximum(g, .04) ** 1.4
            for c in (0, 1):
                X = w * np.exp(1j * r.uniform(0, TAU, len(F)))
                y = sfft.irfft(X, s.n, workers=2)
                out[:, c] += y / y.std() * g * (fc / lo) ** -.5
        s.put(bus, 0, out * .1)

    def mix(s, levels, only=None):
        """levels: bus -> (target loudness when playing, reverb send dB[, eq kind]). Returns unmastered stereo."""
        L = s.n if s.loop else s.n + int(3 * SR)
        L = sfft.next_fast_len(L) if not s.loop else L
        F = sfft.rfftfreq(L, 1 / SR)
        ir = hall(s.rt, bright=s.bright, seed=s.seed, size=s.size)[:L]
        H = sfft.rfft(ir, L, axis=0, workers=2) * mag_eq(F, [('hp', 260, 2), ('lp', 8000, 1)])[:, None]
        X = np.zeros((len(F), 2), complex)
        for b, lv in levels.items():
            if b not in s.buses or (only and b not in only):
                continue
            kind = lv[2] if len(lv) > 2 else b.split('_')[0]
            B = sfft.rfft(s.buses[b], L, axis=0, workers=2) * mag_eq(F, BUS_EQ[kind])[:, None]
            if kind in BODY:
                B *= body(kind, L, F)
            y = sfft.irfft(B, L, axis=0, workers=2)[:s.n]
            g = 10 ** ((lv[0] - level(y)) / 20)
            X += B * g
            X += B * g * H * 10 ** (lv[1] / 20) * 1.0
        y = sfft.irfft(X, L, axis=0, workers=2)[:s.n]
        if s.auto:
            y = y * 10 ** (np.interp(np.arange(s.n) / SR, *zip(*s.auto)) / 20)[:, None]
        return y
