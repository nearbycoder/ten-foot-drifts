"""Small synthesis toolbox for the Ten Foot Drifts sound effects.

Everything that loops is built circularly (periodic noise, periodic LFOs, grains
that wrap round the end, FFT filters), so loops have no seam to hide.
"""
import zlib
import numpy as np
from scipy import signal

SR = 44100
TAU = 2 * np.pi

SOUNDS = {}


def sound(name, loop=False, stereo=False, lufs=None, vol=1.0, q=4.5, note=""):
    """Register a maker: fn(rng) -> array (n,) or (n, 2)."""
    def deco(fn):
        SOUNDS[name] = dict(fn=fn, loop=loop, stereo=stereo, lufs=lufs, vol=vol, q=q, note=note)
        return fn
    return deco


def family(prefix, count, **kw):
    """Register prefix_1..count: fn(rng, i) with i from 0."""
    def deco(fn):
        for i in range(count):
            SOUNDS[f"{prefix}_{i + 1}"] = dict(
                fn=(lambda rng, i=i: fn(rng, i)), loop=kw.get("loop", False), stereo=kw.get("stereo", False),
                lufs=kw.get("lufs"), vol=kw.get("vol", 1.0), q=kw.get("q", 4.5), note=kw.get("note", ""))
        return fn
    return deco


def rng_for(name):
    return np.random.default_rng(zlib.crc32(name.encode()))


def ns(t):
    return int(round(t * SR))


def tt(dur):
    return np.arange(ns(dur)) / SR


def db(x):
    return 10 ** (x / 20)


# ---------------------------------------------------------------- filters
def lp(fc, n=2):
    return lambda f: 1 / np.sqrt(1 + (f / fc) ** (2 * n))


def hp(fc, n=2):
    return lambda f: 1 / np.sqrt(1 + (fc / np.maximum(f, 1e-3)) ** (2 * n))


def bp(lo, hi, n=2):
    a, b = hp(lo, n), lp(hi, n)
    return lambda f: a(f) * b(f)


def peak(fc, octs, gain=1.0):
    return lambda f: gain * np.exp(-0.5 * (np.log2(np.maximum(f, 1e-3) / fc) / octs) ** 2)


def add(*fs):
    return lambda f: sum(g(f) for g in fs)


def mul(*fs):
    def h(f):
        r = 1.0
        for g in fs:
            r = r * g(f)
        return r
    return h


def ff(x, H):
    """Circular zero-phase filter (loops, noise)."""
    X = np.fft.rfft(x, axis=0)
    f = np.fft.rfftfreq(len(x), 1 / SR)
    h = H(f)
    h[0] = 0
    return np.fft.irfft(X * (h if x.ndim == 1 else h[:, None]), len(x), axis=0)


def sos(x, kind, fc, n=2):
    s = signal.butter(n, fc, kind, fs=SR, output="sos")
    return signal.sosfilt(s, x, axis=0)


def pnoise(n, rng, H=None, slope=0.0):
    """Periodic gaussian noise with amplitude spectrum f^-slope * H(f), unit RMS."""
    f = np.fft.rfftfreq(n, 1 / SR)
    m = len(f)
    S = rng.normal(size=m) + 1j * rng.normal(size=m)
    a = np.ones(m) if slope == 0 else np.maximum(f, 15.0) ** (-slope)
    if H is not None:
        a = a * H(f)
    a[0] = 0
    x = np.fft.irfft(S * a, n)
    return x / (np.std(x) + 1e-12)


def lfo(n, rng, fmax, lo=0.0, hi=1.0, power=0.3):
    """Smooth periodic random curve between lo and hi."""
    dur = n / SR
    k = max(1, int(round(fmax * dur)))
    t = np.arange(n) / n
    x = np.zeros(n)
    for j in range(1, k + 1):
        x += rng.normal() * j ** (-power) * np.cos(TAU * (j * t + rng.random()))
    x -= x.min()
    x /= x.max() + 1e-12
    return lo + (hi - lo) * x


_edges_cache = {}


def tvband(x, fc, octs, nb=40, lo=40.0, hi=16000.0):
    """Moving band-pass: gaussian (in octaves) around fc(t). Circular, no clicks."""
    n = len(x)
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(n, 1 / SR)
    lf = np.log2(np.maximum(f, 1.0))
    c = np.linspace(np.log2(lo), np.log2(hi), nb)
    d = c[1] - c[0]
    lfc = np.log2(np.broadcast_to(fc, n))
    w = np.broadcast_to(octs, n)
    out = np.zeros(n)
    for cc in c:
        h = np.clip(1 - np.abs(lf - cc) / d, 0, 1)
        h = np.sin(h * np.pi / 2) ** 2
        b = np.fft.irfft(X * h, n)
        out += b * np.exp(-0.5 * ((cc - lfc) / w) ** 2)
    return out


# ---------------------------------------------------------------- building blocks
def env_ad(n, a, d, curve=1.0):
    """Attack (s) then exponential decay with time constant d (s)."""
    t = np.arange(n) / SR
    e = np.exp(-np.maximum(t - a, 0) / d)
    at = np.clip(t / max(a, 1e-5), 0, 1)
    return (np.sin(at * np.pi / 2) ** 2) ** curve * e


def modal(freqs, decays, amps, dur, rng=None, glide=0.0):
    t = tt(dur)
    x = np.zeros(len(t))
    for f, d, a in zip(freqs, decays, amps):
        if f > SR * 0.45:
            continue
        ph = 0.0 if rng is None else rng.uniform(-0.4, 0.4)
        if glide:
            p = TAU * f * (t + glide * 0.02 * (1 - np.exp(-t / 0.02)))
        else:
            p = TAU * f * t
        x += a * np.exp(-t / d) * np.sin(p + ph)
    k = min(len(t), 24)
    x[:k] *= np.linspace(0, 1, k)
    return x


def put(x, g, at, gain=1.0, wrap=False):
    """Add grain g into x at sample position at."""
    at = int(at)
    n = len(x)
    if wrap:
        idx = (at + np.arange(len(g))) % n
        np.add.at(x, idx, g * gain)
        return
    if at >= n:
        return
    if at < 0:
        g, at = g[-at:], 0
    e = min(n, at + len(g))
    x[at:e] += g[: e - at] * gain


def cconv(x, h):
    """Circular convolution (h may be shorter or longer)."""
    n = len(x)
    if len(h) > n:
        m = int(np.ceil(len(h) / n))
        h = np.pad(h, (0, m * n - len(h))).reshape(m, n).sum(0)
    return np.fft.irfft(np.fft.rfft(x) * np.fft.rfft(h, n), n)


def conv(x, h):
    return signal.fftconvolve(x, h)[: len(x)]


def reverb_ir(rng, t60=0.8, lo=200, hi=3500, pre=0.008, damp=1.0, early=6):
    """Noise-tail impulse response; highs die first (snow swallows them)."""
    n = ns(t60 * 1.2)
    t = np.arange(n) / SR
    out = np.zeros(n)
    bands = [(lo, 500, 1.0), (500, 1100, 0.9), (1100, 2400, 0.72), (2400, max(hi, 2500), 0.5)]
    for a, b, k in bands:
        x = pnoise(n, rng, bp(a, b, 2))
        out += x * np.exp(-6.9 * t / (t60 * (1 - damp * (1 - k)))) * k
    out *= np.clip(t / 0.012, 0, 1)
    out /= np.sqrt(np.sum(out ** 2)) + 1e-12
    p = ns(pre)
    ir = np.zeros(n + p)
    ir[p:] = out
    for j in range(early):
        ir[p + int(rng.uniform(0, 0.03) * SR)] += rng.choice([-1, 1]) * 0.12 * 0.8 ** j
    return ir


def verb(x, rng, wet=0.25, t60=0.8, hi=3500, lo=200, pre=0.008, damp=1.0, circ=False):
    ir = reverb_ir(rng, t60, lo, hi, pre, damp)
    w = cconv(x, ir) if circ else conv(x, ir)
    return x + wet * w


def grains(n, rng, count, flo, fhi, dlo, dhi, amp_sigma=0.8, dens=None, wrap=True, q=3.0, attack=0.0004):
    """Clouds of tiny damped noise-ish pings: snow crystals, crackle, grit."""
    x = np.zeros(n)
    if dens is None:
        pos = rng.uniform(0, n, count)
    else:
        c = np.cumsum(np.maximum(dens, 0))
        pos = np.interp(rng.uniform(0, c[-1], count), c, np.arange(n))
    for p in pos:
        f = np.exp(rng.uniform(np.log(flo), np.log(fhi)))
        d = np.exp(rng.uniform(np.log(dlo), np.log(dhi)))
        m = max(16, int(d * 6 * SR))
        t = np.arange(m) / SR
        e = np.exp(-t / d) * np.clip(t / attack, 0, 1)
        g = np.sin(TAU * f * t + rng.uniform(0, TAU))
        if q < 50:
            g = g * (0.6 + 0.4 * np.sin(TAU * f * rng.uniform(1.3, 2.7) * t + rng.uniform(0, TAU)))
        put(x, g * e, p, np.exp(amp_sigma * min(rng.normal(), 1.6)), wrap)   # no single grain may stick out of a loop
    return x


def sat(x, drive=1.0, bias=0.0):
    y = np.tanh(drive * x + bias)
    return y - np.mean(y)


def fade(x, a=0.003, b=0.03):
    x = np.array(x, float)
    na, nb_ = max(1, ns(a)), max(1, ns(b))
    ra = np.sin(np.linspace(0, np.pi / 2, na)) ** 2
    rb = np.cos(np.linspace(0, np.pi / 2, nb_)) ** 2
    if x.ndim == 2:
        ra, rb = ra[:, None], rb[:, None]
    x[:na] *= ra
    x[-nb_:] *= rb
    return x


def norm(x, r=1.0):
    return x * (r / (np.sqrt(np.mean(x ** 2)) + 1e-12))


def pkn(x, p=1.0):
    return x * (p / (np.max(np.abs(x)) + 1e-12))


def pan(x, p):
    """Equal-power pan, p in -1..1 (scalar or curve)."""
    a = (np.asarray(p) + 1) * np.pi / 4
    return np.stack([x * np.cos(a), x * np.sin(a)], 1) * 1.0


def seg(points, n, smooth=0.0):
    """Piecewise-linear curve through (time, value) points, optional smoothing (s)."""
    t = np.arange(n) / SR
    y = np.interp(t, [p[0] for p in points], [p[1] for p in points])
    if smooth:
        k = max(3, ns(smooth))
        w = np.hanning(k)
        y = np.convolve(np.pad(y, k, mode="edge"), w / w.sum(), "same")[k:-k]
    return y


def phase(f):
    return TAU * np.cumsum(f) / SR


# ---------------------------------------------------------------- notes
NOTE = {n: i for i, n in enumerate(["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"])}


def hz(name):
    return 440.0 * 2 ** ((NOTE[name[:-1]] + 12 * (int(name[-1]) + 1) - 69) / 12)


# ---------------------------------------------------------------- voices (additive formants)
VOWEL = {  # F1..F4 female-ish
    "a": (850, 1300, 2800, 3900), "e": (600, 2100, 2900, 4000), "i": (350, 2650, 3300, 4200),
    "o": (520, 950, 2750, 3800), "u": (380, 1000, 2700, 3700), "m": (280, 1050, 2300, 3500),
    "ae": (800, 1750, 2700, 3900), "uh": (650, 1250, 2700, 3900), "er": (520, 1500, 2000, 3700),
}


def voice(f0, forms, amp, rng, breath=0.05, bw=(80, 110, 170, 250), tilt=1.1, fmax=6000, fgain=(1, .7, .4, .25)):
    """f0(t), forms (n,4) formant tracks, amp(t). Harmonics weighted by formant resonances."""
    n = len(f0)
    ph = phase(f0)
    kmax = int(fmax / np.min(f0[f0 > 0]))
    x = np.zeros(n)
    F = [forms[:, j] for j in range(4)]

    def res(f):
        g = 0.02
        for j in range(4):
            g = g + fgain[j] / np.sqrt(1 + ((f - F[j]) / bw[j]) ** 2)
        return g
    for k in range(1, kmax + 1):
        fk = f0 * k
        g = res(fk) * k ** (-tilt) * (fk < fmax)
        x += g * np.sin(k * ph + k * 0.3)
    if breath:
        nz = pnoise(n, rng, bp(300, 6000))
        b = np.zeros(n)
        for j in range(3):
            b += tvband(nz, np.clip(F[j], 60, 12000), 0.12) * fgain[j]
        pulse = 0.6 + 0.4 * np.cos(ph)
        x += breath * b * pulse * 3
    return x * amp


# ---------------------------------------------------------------- loudness (BS.1770 K-weighting)
def _biquad_k():
    out = []
    G, Q, fc = 4.0, 1 / np.sqrt(2), 1500.0
    A = 10 ** (G / 40)
    w = TAU * fc / SR
    al = np.sin(w) / (2 * Q)
    c = np.cos(w)
    b = [A * ((A + 1) + (A - 1) * c + 2 * np.sqrt(A) * al), -2 * A * ((A - 1) + (A + 1) * c),
         A * ((A + 1) + (A - 1) * c - 2 * np.sqrt(A) * al)]
    a = [(A + 1) - (A - 1) * c + 2 * np.sqrt(A) * al, 2 * ((A - 1) - (A + 1) * c),
         (A + 1) - (A - 1) * c - 2 * np.sqrt(A) * al]
    out.append((b, a))
    Q, fc = 0.5, 38.0
    w = TAU * fc / SR
    al = np.sin(w) / (2 * Q)
    c = np.cos(w)
    out.append(([(1 + c) / 2, -(1 + c), (1 + c) / 2], [1 + al, -2 * c, 1 - al]))
    return [(np.array(b) / a[0], np.array(a) / a[0]) for b, a in out]


_K = _biquad_k()


def lufs(x, loop):
    """Loops: whole-file loudness. Shots: loudest 200 ms."""
    y = x if x.ndim == 2 else x[:, None]
    if loop:
        y = np.concatenate([y[-SR // 2:], y])
    for b, a in _K:
        y = signal.lfilter(b, a, y, axis=0)
    if loop:
        y = y[SR // 2:]
    p = np.sum(y ** 2, 1)
    if loop:
        m = np.mean(p)
    else:
        w = ns(0.2)
        c = np.concatenate([[0], np.cumsum(np.pad(p, (0, w)))])
        m = np.max(c[w:] - c[:-w]) / w
    return -0.691 + 10 * np.log10(m + 1e-12)


def limit(x, ceil=db(-1.2), circ=False):
    """Look-ahead peak limiter, circular for loops."""
    from scipy.ndimage import minimum_filter1d, uniform_filter1d
    y = x if x.ndim == 2 else x[:, None]
    p = np.max(np.abs(y), 1)
    g = np.minimum(1, ceil / np.maximum(p, 1e-9))
    if g.min() >= 1:
        return x
    k = ns(0.004) | 1
    mode = "wrap" if circ else "nearest"
    g = minimum_filter1d(g, 2 * k + 1, mode=mode)
    g = uniform_filter1d(g, k, mode=mode)
    y = y * g[:, None]
    return y if x.ndim == 2 else y[:, 0]
