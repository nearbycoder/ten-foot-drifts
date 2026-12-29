"""The county: weather, ice, water, birds, people, animals, traffic, machines."""
from dsp import *


# ------------------------------------------------------------------ wind
def wind(rng, n, centre, swing, width, gust, whistle=0.0, rate=.5):
    """One side of the wind: a moving band of air with whistles in the gaps."""
    g = lfo(n, rng, rate, 0, 1, .4)
    fc = centre * 2 ** (swing * (g - .5) * 2 + .15 * lfo(n, rng, 3, -1, 1))
    a = tvband(pnoise(n, rng, slope=.5), fc, width)
    a = norm(a) * ((1 - gust) + gust * g ** 1.3)
    b = tvband(pnoise(n, rng, slope=.5), fc * 3.3, .7)
    y = a + .26 * norm(b) * g ** 2
    if whistle:
        for r, k in ((2.1, 1), (3.15, .6), (4.7, .3)):
            y += whistle * k * norm(tvband(pnoise(n, rng), fc * r, .045, nb=110)) * lfo(n, rng, 1.2, 0, 1) ** 2 * g
    return y, g


def wide(rng, n, fn, common=.55):
    m, l, r = fn(rng), fn(rng), fn(rng)
    return np.stack([common * m + (1 - common) * l, common * m + (1 - common) * r], 1)


@sound("wind_calm", loop=True, stereo=True, lufs=-24, vol=.45, q=4, note="soft air over snow")
def _(rng):
    n = ns(8.0)
    x = wide(rng, n, lambda r: wind(r, n, 330, .5, .8, .55, .05)[0])
    air = np.stack([pnoise(n, rng, bp(1500, 6500), .6) for _ in range(2)], 1) * .06
    return ff(x + air, mul(hp(70), lp(6500, 1)))


@sound("wind_strong", loop=True, stereo=True, lufs=-20, vol=.6, q=4, note="gusts with a little whistle")
def _(rng):
    n = ns(8.0)
    x = wide(rng, n, lambda r: wind(r, n, 430, .8, .75, .7, .17, .75)[0])
    low = np.stack([pnoise(n, rng, bp(45, 170), .6) for _ in range(2)], 1) * lfo(n, rng, 2, .3, 1)[:, None] * .4
    return ff(x + low, mul(hp(45), lp(6500, 1)))


@sound("blizzard", loop=True, stereo=True, lufs=-18, vol=.75, q=4, note="wind_strong with ice in it")
def _(rng):
    n = ns(8.0)
    x = wide(rng, n, lambda r: wind(r, n, 520, .9, .8, .6, .30, 1.1)[0])
    low = np.stack([pnoise(n, rng, bp(38, 190), .6) for _ in range(2)], 1) * lfo(n, rng, 4, .35, 1)[:, None] * .75
    g = lfo(n, rng, 3, .1, 1) ** 1.5
    ice = np.stack([ff(grains(n, rng, 9000, 2200, 7500, .0004, .0018, .8, g), bp(2000, 7600)) for _ in range(2)], 1)
    hiss = np.stack([tvband(pnoise(n, rng), 3000 * 2 ** (g - .5), .7) for _ in range(2)], 1) * g[:, None]
    return ff(x + low + .16 * norm(ice) + .20 * norm(hiss), mul(hp(38), lp(7000, 1)))


# ------------------------------------------------------------------ avalanche
def tumbling(rng, n, circ, body=1.0):
    f = pnoise if circ else (lambda n, r, H=None, slope=0: pnoise(n, r, H, slope))
    low = f(n, rng, bp(28, 130, 2), .7) * lfo(n, rng, 7, .35, 1)
    mid = f(n, rng, bp(120, 620), .5) * lfo(n, rng, 11, .4, 1, .1)
    ch = ff(grains(n, rng, int(260 * n / SR), 90, 520, .01, .05, .8, lfo(n, rng, 6, .1, 1)), bp(70, 1100))
    air = tvband(f(n, rng, slope=.4), 1300 * 2 ** lfo(n, rng, 4, -.4, .4), .9)
    return .85 * norm(low) * body + .85 * norm(mid) + .6 * norm(ch) + .55 * norm(air)


@sound("avalanche", stereo=True, lufs=-14, vol=1.0, q=4.5, note="crack, growing roar, hush")
def _(rng):
    n = ns(6.0)
    t = np.arange(n) / SR
    env = seg([(0, 0), (.35, .03), (1.0, .16), (2.0, .42), (3.0, 1), (3.7, .92), (4.4, .35), (5.1, .10), (6.0, 0)], n, .3)
    m = tumbling(rng, n, False)
    s = np.stack([.6 * m + .55 * tumbling(rng, n, False), .6 * m + .55 * tumbling(rng, n, False)], 1)
    # it opens up as it comes, and closes as it settles
    dark = ff(s, lp(260, 1))
    op = seg([(0, 0), (1, .2), (2.9, 1), (3.8, .8), (4.8, .15), (6.0, 0)], n, .3)[:, None]
    s = (dark * 1.3 * (1 - op) + s * op) * env[:, None]
    # the slab lets go
    cr = np.zeros(n)
    for at, g in ((.03, 1), (.052, .7), (.10, .5), (.19, .35), (.33, .28), (.52, .15)):
        put(cr, crack(rng, .7, 1.0), ns(at), g)
        put(cr, sos(rng.normal(size=ns(.3)), "bandpass", (350, 4200)) * np.exp(-tt(.3) / .022), ns(at), g * .8)
    boom = np.sin(phase(38 + 60 * np.exp(-t / .06))) * np.exp(-t / .32) * np.clip(t / .004, 0, 1)
    c = verb(pkn(cr), rng, .5, 1.8, 1800)
    s += np.stack([c, np.roll(c, ns(.011)) * .85], 1) * 3.4 + (1.3 * boom)[:, None]
    # powder settling in the hush
    hush = np.stack([tvband(rng.normal(size=n), 2600 * 2 ** (-.35 * t), .8) for _ in range(2)], 1)
    s += .16 * norm(hush) * seg([(0, 0), (2.8, .3), (4.1, 1), (5.0, .5), (6.0, 0)], n, .2)[:, None]
    return fade(s, .001, .8)


@sound("avalanche_far", loop=True, lufs=-22, vol=.5, note="a long way up and behind a ridge")
def _(rng):
    n = ns(6.0)
    x = tumbling(rng, n, True, 1.4)
    x = cconv(x, reverb_ir(rng, 1.6, 60, 700, .03))
    return ff(x, mul(hp(35), lp(330, 1), lp(1300, 2)))


# ------------------------------------------------------------------ ice
def crack(rng, dur=.5, size=1.0):
    n = ns(dur)
    t = np.arange(n) / SR
    x = sos(rng.normal(size=n), "bandpass", (500, 7000)) * np.exp(-t / .0035)
    for k in range(5):
        a = rng.uniform(0, .05) * size
        m = ns(.04)
        put(x, sos(rng.normal(size=m), "bandpass", (700, 5500)) * np.exp(-tt(.04) / rng.uniform(.0015, .005)), ns(a), rng.uniform(.2, .7))
    x += .5 * modal([rng.uniform(240, 340), 620, 1050, 1800], [.03, .022, .014, .008], [1, .8, .6, .4], dur, rng)
    return x


@family("ice_crack", 3, lufs=-16, vol=.75, note="lake ice: crack, then it sings downwards")
def _(rng, i):
    n = ns(1.3)
    t = np.arange(n) / SR
    x = 1.25 * pkn(crack(rng, 1.3))
    # dispersion in a plate: high arrives first, low last
    for k, (g, top) in enumerate(((1, 3600), (.5, 2400), (.35, 5200))[: 2 + (i != 1)]):
        d = [.055, .075, .045][i] * (1 + .3 * k)
        f = 190 + top * np.exp(-t / d)
        w = np.sin(phase(f)) * np.exp(-t / (d * 2.6)) * np.clip(t / .003, 0, 1)
        put(x, w, ns(.012 + .07 * k), g * .55)
    boom = np.sin(phase(70 + 60 * np.exp(-t / .03))) * np.exp(-t / .14) * np.clip(t / .003, 0, 1)
    x += .32 * boom
    if i == 2:
        put(x, crack(rng, .5), ns(.21), .35)
    x = verb(x, rng, .34, 1.4, 3000)
    return fade(sos(x, "lowpass", 7000), .0016, .4)


@sound("ice_over", lufs=-18, vol=.75, note="frost racing across the windscreen")
def _(rng):
    n = ns(2.8)
    t = np.arange(n) / SR
    dens = seg([(0, .05), (.4, .25), (1.5, 1), (2.0, .8), (2.3, .12), (2.8, 0)], n, .05)
    x = np.zeros(n)
    c = np.cumsum(dens)
    sc = [hz(k) for k in ("D6", "E6", "G6", "A#6", "D7", "E7", "G7", "A7")]
    for _ in range(210):
        p = np.interp(rng.uniform(0, c[-1]), c, np.arange(n))
        u = p / n
        f = sc[min(7, int(rng.triangular(0, 7 * min(1, u * 1.3), 7.99)))] * rng.uniform(.985, 1.015)
        put(x, modal([f, f * 2.41, f * 3.9], [rng.uniform(.02, .11), .02, .008], [1, .35, .15], .4), p, np.exp(rng.normal(-1.2, .6)))
    tickle = sos(grains(n, rng, 5200, 2300, 8000, .0004, .0022, .8, dens, wrap=False), "highpass", 1500)
    creak = np.zeros(n)
    for a, L in ((.35, .5), (1.05, .45), (1.7, .4)):
        m = ns(L)
        f = np.linspace(48, 150, m) * (1 + .03 * rng.normal(size=m).cumsum() / np.sqrt(m))
        ph = phase(f) / TAU
        tr = np.zeros(m)
        k = np.flatnonzero(np.diff(np.floor(ph)) > 0)
        tr[k] = rng.uniform(.4, 1, len(k))
        put(creak, conv(tr, modal([720, 1180, 1930, 2900], [.010, .008, .005, .003], [1, .8, .6, .3], .05, rng)) * np.sin(np.linspace(0, np.pi, m)), ns(a))
    cold = tvband(rng.normal(size=n), 900 * 2 ** (1.4 * t / 2.8), .5) * dens
    y = .75 * pkn(x) + .42 * pkn(tickle) + .30 * pkn(creak) + .16 * pkn(cold)
    put(y, crack(rng, .4), ns(2.12), .30)
    return fade(sos(verb(y, rng, .25, .9, 5000), "lowpass", 8500), .01, .35)


def bloom(rng, notes, n, rise, bright=1.0, det=.003):
    """Warm string-ish chord, opened by a slow filter."""
    t = np.arange(n) / SR
    L = np.zeros(n)
    R = np.zeros(n)
    for q, name in enumerate(notes):
        f = hz(name)
        for h in range(1, int(min(14, 5000 / f)) + 1):
            a = h ** -1.25 * np.clip(rise * bright * 9 - h * .55, 0, 1)
            for k, d in enumerate((-det, 0, det)):
                w = a * np.sin(TAU * (f * h * (1 + .25 * d) + 90 * d * (1 + .13 * q)) * t + rng.random() * 6)
                L += w * (1.0 if k != 2 else .35)
                R += w * (1.0 if k != 0 else .35)
    return np.stack([L, R], 1)


@sound("warm_up", lufs=-19, vol=.7, note="heat again; shoulders drop")
def _(rng):
    n = ns(2.8)
    t = np.arange(n) / SR
    r = seg([(0, .04), (.9, .8), (1.3, .75), (2.8, .1)], n, .15)
    pad = bloom(rng, ["D3", "A3", "D4", "F#4", "E5"], n, r).sum(1)
    e = seg([(0, 0), (.8, 1), (1.4, .85), (2.8, 0)], n, .15)
    breath = tvband(rng.normal(size=n), 480 * 2 ** (1.2 * r), .7) * e
    y = .75 * pkn(pad * e) + .14 * pkn(breath)
    for a, f, g in ((.5, "A5", .10), (.72, "D6", .12), (.98, "F#6", .09)):
        put(y, modal([hz(f), hz(f) * 2.0], [.32, .12], [1, .15], 1.6), ns(a), g)
    for _ in range(14):                                     # frost letting go
        f = rng.uniform(900, 2400)
        put(y, modal([f], [.02], [1], .1), ns(rng.uniform(.05, .9)), rng.uniform(.01, .05))
    return fade(verb(y, rng, .25, 1.2, 2600), .02, .6)


# ------------------------------------------------------------------ water
def bubble(rng, f, d, rise=.12):
    m = int(d * 7 * SR)
    t = np.arange(m) / SR
    return np.sin(TAU * f * (t + rise * t * t / (d * 4))) * np.exp(-t / d) * np.clip(t / .0008, 0, 1)


def drip(rng, f):
    """A drop into a small pool: tick, gap, then the plink."""
    m = ns(.16)
    t = np.arange(m) / SR
    x = .16 * np.sin(TAU * f * 2.6 * t) * np.exp(-t / .0012)
    put(x, bubble(rng, f, rng.uniform(.010, .022), .5), ns(rng.uniform(.006, .014)))
    return x


@sound("water_stream", loop=True, stereo=True, lufs=-23, vol=.5, q=4, note="a brook under melting ice")
def _(rng):
    n = ns(7.0)
    out = np.zeros((n, 2))
    for _ in range(1500):
        f = np.exp(rng.normal(np.log(880), .5))
        f = np.clip(f, 260, 3600)
        b = bubble(rng, f, 7.5 / f * rng.uniform(.7, 1.6), rng.uniform(.05, .3))
        g = np.clip(np.exp(rng.normal(0, .7)), .1, 2.2) * (500 / f) ** .35
        a = (rng.uniform(-.85, .85) + 1) * np.pi / 4
        p = rng.uniform(0, n)
        put(out[:, 0], b, p, g * np.cos(a), True)
        put(out[:, 1], b, p, g * np.sin(a), True)
    wash = np.stack([tvband(pnoise(n, rng, slope=.5), 900 * 2 ** lfo(n, rng, 3, -.3, .3), 1.0) for _ in range(2)], 1)
    low = np.stack([pnoise(n, rng, bp(140, 420), .4) for _ in range(2)], 1) * lfo(n, rng, 3, .5, 1)[:, None]
    return ff(norm(out) + .42 * norm(wash) + .26 * norm(low), mul(hp(120), lp(6500, 2)))


@sound("hot_spring", loop=True, lufs=-23, vol=.5, note="big slow bubbles and steam")
def _(rng):
    n = ns(6.0)
    x = np.zeros(n)
    for j in range(170):
        f = np.exp(rng.uniform(np.log(140), np.log(700)))
        b = bubble(rng, f, 9 / f * rng.uniform(.8, 1.4), rng.uniform(.3, .9))
        p = (j + rng.uniform(-1.5, 1.5)) * n / 170
        put(x, b, p, np.clip(np.exp(rng.normal(0, .5)), .3, 1.7) * (250 / f) ** .3, True)
        if rng.random() < .4:
            put(x, bubble(rng, f * 1.6, 7 / f, .5), p + ns(.05), .4, True)
    steam = tvband(pnoise(n, rng), 3000 * 2 ** lfo(n, rng, 1.5, -.3, .3), .8) * lfo(n, rng, 2, .5, 1)
    simmer = pnoise(n, rng, bp(200, 900), .5) * lfo(n, rng, 5, .5, 1)
    y = norm(x) + .22 * norm(steam) + .3 * norm(simmer)
    return ff(y + .3 * cconv(y, reverb_ir(rng, .6, 150, 2200)), mul(hp(80), lp(5200, 2)))


@sound("thaw_rise", stereo=True, lufs=-15, vol=.95, q=5, note="ice breaks, drips multiply, a chord blooms")
def _(rng):
    n = ns(8.0)
    t = np.arange(n) / SR
    s = np.zeros((n, 2))

    def at(g, sec, gain, p):
        a = (p + 1) * np.pi / 4
        put(s[:, 0], g, ns(sec), gain * np.cos(a))
        put(s[:, 1], g, ns(sec), gain * np.sin(a))
    # ice gives way, near then far
    for sec, g, p in ((.02, 1, -.1), (.07, .6, .3), (.42, .7, .5), (.62, .4, -.6), (1.05, .55, -.3), (1.5, .35, .7), (1.95, .3, -.8), (2.6, .18, .4)):
        at(pkn(crack(rng, .6)), sec, g * .42, p)
        d = .06 * rng.uniform(.8, 1.4)
        m = tt(.7)
        at(np.sin(phase(180 + 3000 * np.exp(-m / d))) * np.exp(-m / (d * 2.4)) * np.clip(m / .003, 0, 1), sec + .012, g * .20, -p)
    boom = np.sin(phase(42 + 55 * np.exp(-t / .06))) * np.exp(-t / .4) * np.clip(t / .004, 0, 1)
    s += (.42 * boom)[:, None]
    sh = grains(n, rng, 2600, 900, 5200, .001, .008, .8, seg([(0, .3), (.1, 1), (1.2, .5), (2.6, 0), (8, 0)], n), wrap=False)
    s += pan(.20 * pkn(sh), .5 * np.sin(TAU * .4 * t))
    # drips, first one, then all of them, tuned to the chord
    sc = [hz(k) for k in ("D5", "F#5", "A5", "B5", "D6", "E6", "F#6", "A6", "D7")]
    dens = seg([(0, 0), (.7, .03), (2.2, .22), (4.2, 1), (5.8, .8), (7.0, .2), (8, 0)], n, .2)
    c = np.cumsum(dens)
    for _ in range(330):
        p = np.interp(rng.uniform(0, c[-1]), c, np.arange(n)) / SR
        at(drip(rng, sc[rng.integers(9)] * rng.uniform(.992, 1.008)), p, np.exp(rng.normal(-2.3, .5)), rng.uniform(-.9, .9))
    run = np.stack([tvband(rng.normal(size=n), 1000 * 2 ** (.5 * np.sin(TAU * .3 * t + k)), .9) for k in range(2)], 1)
    s += .10 * pkn(run) * seg([(0, 0), (2, .05), (4.5, 1), (6.2, .7), (8, 0)], n, .3)[:, None]
    # and the ground breathes out
    r = seg([(0, 0), (1.2, .06), (3.2, .45), (4.9, 1), (6.0, .7), (8, .1)], n, .4)
    pad = bloom(rng, ["D2", "A2", "D3", "F#3", "A3", "E4", "F#4", "A4", "D5"], n, r)
    s += .62 * pkn(pad * seg([(0, 0), (1.0, .05), (3.0, .45), (4.7, 1), (6.0, .75), (8, 0)], n, .4)[:, None])
    for sec, nt, g, p in ((3.3, "D5", .10, -.4), (3.7, "F#5", .11, .3), (4.1, "A5", .12, -.2), (4.5, "D6", .14, .3), (4.9, "F#6", .12, 0), (5.5, "A6", .06, -.5)):
        f = hz(nt)
        at(modal([f, f * 2, f * 2.756, f * .5], [.7, .3, .12, .5], [1, .2, .2, .3], 2.6), sec, g, p)
    w = np.stack([conv(s[:, k], reverb_ir(rng, 1.9, 180, 3200, .015, 1.2)) for k in (0, 1)], 1)
    return fade(s + .26 * w, .001, 1.2)


# ------------------------------------------------------------------ birds
def chirp(pts, dur, h=(1, .06, .02), trem=0, depth=0):
    n = ns(dur)
    f = seg([(a * dur, b) for a, b in pts], n, min(.006, dur / 6))
    t = np.arange(n) / SR
    e = np.sin(np.pi * np.clip(t / dur, 0, 1)) ** .8
    if trem:
        e = e * (1 - depth * (.5 + .5 * np.sin(TAU * trem * t)))
    p = phase(f)
    return sum(a * np.sin((k + 1) * p) for k, a in enumerate(h)) * e


def robin(rng):
    """Thin silver phrases: a few long wires, then a quick tumble."""
    out = np.zeros(ns(2.4))
    p = .0
    for _ in range(rng.integers(1, 3)):
        a = rng.uniform(3600, 6400)
        L = rng.uniform(.11, .24)
        put(out, chirp([(0, a), (.5, a * rng.uniform(.88, 1.12)), (1, a * rng.uniform(.85, 1.15))], L), ns(p), rng.uniform(.5, .8))
        p += L + rng.uniform(.02, .06)
    for _ in range(rng.integers(2, 4)):
        k = rng.integers(3, 8)
        a = rng.uniform(3000, 5600)
        r = rng.uniform(.93, 1.05)
        L = rng.uniform(.035, .065)
        up = rng.uniform(.75, 1.35)
        for j in range(k):
            if p > 2.1:
                break
            put(out, chirp([(0, a), (.45, a * up), (1, a * rng.uniform(.9, 1))], L), ns(p), rng.uniform(.4, 1) * (1 - .06 * j))
            p += L + .012
            a *= r
        p += rng.uniform(.03, .09)
    return out


def blackbird(rng, i):
    """Low flute, unhurried, ends in a squeak."""
    ph = [
        [(1760, 1980, .16), (2217, 2217, .13), (1760, 1650, .22), (2349, 1976, .24)],
        [(1976, 2349, .12), (2349, 2349, .16), (1976, 1760, .13), (1480, 1760, .28)],
        [(2349, 2093, .18), (1760, 1760, .10), (1976, 2217, .12), (1760, 1568, .26)],
    ][i % 3]
    out = np.zeros(ns(2.2))
    p = 0.0
    for a, b, L in ph:
        put(out, chirp([(0, a * .97), (.2, a), (.75, b), (1, b * .97)], L * 1.15, (1, .13, .05), rng.uniform(20, 34), .2), ns(p), rng.uniform(.8, 1))
        p += L * 1.12 + rng.uniform(.0, .03)
    for _ in range(rng.integers(4, 7)):
        a = rng.uniform(3800, 6500)
        put(out, chirp([(0, a), (.5, a * rng.uniform(.7, 1.3)), (1, a * .9)], rng.uniform(.03, .06)), ns(p), rng.uniform(.1, .25))
        p += rng.uniform(.035, .07)
    return out


@sound("birds_spring", loop=True, stereo=True, lufs=-25, vol=.5, q=4.5, note="two robins, one blackbird, distant others")
def _(rng):
    n = ns(14.0)
    dry = np.zeros((n, 2))
    far = np.zeros((n, 2))

    def bird(x, sec, g, p, wet):
        a = (p + 1) * np.pi / 4
        for k, w in ((0, np.cos(a)), (1, np.sin(a))):
            put(dry[:, k], x, ns(sec) + (k * ns(.0003) if p < 0 else 0), g * w * (1 - wet), True)
            put(far[:, k], x, ns(sec), g * w * wet, True)
    for j, sec in enumerate((.6, 5.1, 9.9)):
        bird(blackbird(rng, j), sec, .85, -.45, .35)
    for sec in (3.0, 7.7, 12.4):
        bird(robin(rng), sec, .50, .55, .35)
    for sec in (2.2, 6.4, 11.2):
        bird(sos(robin(rng), "lowpass", 5200), sec, .24, -.8, .75)
    for sec in (4.3, 8.9, 13.2):                              # great tit, two gardens away
        for q in range(4):
            bird(chirp([(0, 4100), (1, 4000)], .09), sec + q * .31, .13, .15, .7)
            bird(chirp([(0, 3150), (1, 3080)], .11), sec + .12 + q * .31, .13, .15, .7)
    for _ in range(26):                                       # sparrows in the gutter
        a = rng.uniform(2800, 4600)
        bird(chirp([(0, a), (.4, a * 1.3), (1, a * .85)], rng.uniform(.04, .08), (1, .3, .15)), rng.uniform(0, 14), rng.uniform(.03, .09), rng.uniform(-.9, .9), .6)
    w = np.stack([cconv(far[:, k] + .3 * dry[:, k], reverb_ir(rng, 1.5, 700, 6000, .02, .6)) for k in (0, 1)], 1)
    air = np.stack([pnoise(n, rng, add(bp(140, 700), lambda f: .12 * bp(1500, 6000)(f)), .5) for _ in range(2)], 1) * lfo(n, rng, .5, .5, 1)[:, None]
    return ff(dry + .8 * w + .016 * air, mul(hp(100), lp(9500, 2)))


# ------------------------------------------------------------------ town
@sound("city_hum", loop=True, lufs=-24, vol=.45, note="Great Mither, awake again")
def _(rng):
    n = ns(8.0)
    pos = TAU * np.arange(n) / n
    low = pnoise(n, rng, bp(45, 230), .6) * lfo(n, rng, .8, .6, 1)
    tyres = tvband(pnoise(n, rng, slope=.5), 640 * 2 ** lfo(n, rng, .6, -.4, .4), .9) * lfo(n, rng, .7, .35, 1)
    ton = sum(a * np.sin(8 * f * pos + 2 * np.sin(k * pos)) * lfo(n, rng, .5, .2, 1) for k, (f, a) in enumerate(((73.375, 1), (110, .8), (146.875, .6), (220, .35)), 1))
    far = np.zeros(n)
    for _ in range(5):                                        # somebody parping two streets over
        L = ns(rng.uniform(.14, .3))
        f = rng.choice([370, 440, 330])
        tq = np.arange(L) / SR
        h = sum(np.sin(TAU * f * k * tq + k) / k for k in range(1, 7)) * np.sin(np.linspace(0, np.pi, L)) ** .4
        put(far, h, rng.uniform(0, n), rng.uniform(.3, 1), True)
    far = ff(cconv(far, reverb_ir(rng, 1.8, 150, 1500, .04)), lp(1100))
    y = norm(low) + .5 * norm(tyres) + .28 * norm(ton) + .09 * norm(far)
    return ff(y, mul(hp(45), lp(2600, 1)))


@sound("train_whistle", lufs=-16, vol=.8, note="the 08:14, finally")
def _(rng):
    n = ns(3.4)
    x = np.zeros(n)
    for a, L in ((.02, .30), (.66, 1.35)):
        m = ns(L + .2)
        t = np.arange(m) / SR
        e = np.interp(t, [0, .05, .12, L - .05, L + .14, L + .2], [0, .55, 1, .95, .1, 0])
        bend = 1 - .10 * np.exp(-t / .035) - .06 * np.clip((t - L + .03) / .15, 0, 1)
        v = 1 + .0035 * np.sin(TAU * 5.5 * t) * np.clip(t / .5, 0, 1)
        g = np.zeros(m)
        for f, k in ((587.3, 1), (740, .85), (880, .6)):      # three-chime, D major
            p = phase(f * bend * v * rng.uniform(.998, 1.002))
            br = 1 + .25 * sos(rng.normal(size=m), "lowpass", 60)
            g += k * (np.sin(p) + .30 * np.sin(2 * p + .5) + .16 * np.sin(3 * p + 1) + .06 * np.sin(4 * p)) * br
        steam = tvband(rng.normal(size=m), 1900, .9)
        put(x, (pkn(g) + .16 * pkn(steam)) * e, ns(a), .9)
    y = verb(sos(x, "lowpass", 5000), rng, .55, 2.0, 2400, 200, .05)
    return fade(y, .003, .7)


@sound("church_bell", lufs=-17, vol=.75, note="one strike, F#; let it ring")
def _(rng):
    f = 370.0
    n = ns(5.0)
    t = np.arange(n) / SR
    x = np.zeros(n)
    for r, a, d in ((.5, .55, 2.2), (1, .70, 1.5), (1.189, .62, 1.25), (1.5, .28, .7), (2.0, 1.0, .95), (2.52, .22, .4),
                    (3.0, .42, .5), (4.02, .34, .32), (5.05, .2, .2), (6.2, .13, .13), (7.4, .08, .08)):
        ph = rng.random() * 6
        for q, k in ((0, .72), (1, .28)):                      # every partial is a slow-beating pair, together at the strike
            x += k * a * np.sin(TAU * (f * r + q * (.45 + .3 * r)) * t + ph) * np.exp(-t / d)
    cl = sos(rng.normal(size=n), "bandpass", (900, 5000)) * np.exp(-t / .006)
    x = x * np.clip(t / .002, 0, 1) + .40 * pkn(cl) * np.abs(x).max()
    y = verb(x, rng, .30, 1.8, 2400, 150, .04)
    return fade(sos(y, "lowpass", 5500), .0008, 1.5)


@sound("town_cheer", lufs=-18, vol=.75, q=4, note="about twenty people, a street away")
def _(rng):
    n = ns(2.9)
    x = np.zeros(n)
    for v in range(20):
        man = v % 3 == 0
        kid = v % 5 == 1
        base = rng.uniform(120, 165) if man else (rng.uniform(330, 420) if kid else rng.uniform(205, 290))
        sc = .86 if man else (1.18 if kid else 1.0)
        L = rng.uniform(1.0, 1.9)
        m = ns(L)
        st = rng.uniform(0, .5) ** 1.3
        pk = rng.uniform(3, 8)
        sm = seg([(0, 0), (L * .22, pk), (L * .55, pk * .85), (L, -3)], m, .08) + .3 * lfo(m, rng, 7, -1, 1)
        vs = [("i", "e", "i"), ("o", "a", "ae"), ("u", "e", "i"), ("a", "a", "o")][rng.integers(4)]
        F = np.stack([seg([(0, VOWEL[vs[0]][j]), (L * .25, VOWEL[vs[1]][j]), (L * .8, VOWEL[vs[2]][j])], m, .06) * sc for j in range(4)], 1)
        a = seg([(0, 0), (.07, 1), (L * .6, .85), (L, 0)], m, .04)
        put(x, norm(voice(base * 2 ** (sm / 12), F, a, rng, .12, tilt=.8, fmax=4500)), ns(st), rng.uniform(.5, 1))
    cl = np.zeros(n)
    for v in range(11):                                       # mittens clapping
        p = rng.uniform(.3, .8)
        while p < 2.4:
            m = ns(.05)
            put(cl, sos(rng.normal(size=m), "bandpass", (500, 2100)) * np.exp(-tt(.05) / .006), ns(p), rng.uniform(.3, 1) * np.interp(p, [.3, 1, 2.4], [.4, 1, .2]))
            p += rng.normal(.21, .03)
    y = pkn(x) + .30 * pkn(cl)
    y = sos(y, "lowpass", 2600, 1)
    return fade(verb(y, rng, .75, 1.1, 2600, 200, .02), .01, .6)


# ------------------------------------------------------------------ animals
@family("dog_bark", 2, lufs=-17, vol=.6, note="one woof, one double woof")
def _(rng, i):
    n = ns(.95)
    x = np.zeros(n)
    for k, (a, g) in enumerate(([(0.01, 1)], [(.01, .85), (.27, 1)])[i]):
        L = .19
        m = ns(L)
        t = np.arange(m) / SR
        f0 = seg([(0, 230), (.035, 430), (.09, 360), (L, 200)], m, .012) * (1 + .05 * k)
        F = np.stack([seg([(0, p), (.05, q), (L, r)], m, .01) for p, q, r in ((500, 950, 480), (1000, 1550, 950), (2300, 2500, 2200), (3500, 3600, 3400))], 1)
        e = np.interp(t, [0, .012, .06, .12, L], [0, 1, .8, .35, 0])
        v = voice(f0, F, e, rng, .16, bw=(140, 190, 260, 350), tilt=.55)
        v = pkn(v) * (1 + .5 * np.sin(phase(f0 * .5)))          # rough throat
        put(x, np.tanh(1.8 * pkn(v)), ns(a), g)
    return fade(verb(sos(x, "lowpass", 4200), rng, .22, .7, 2600), .002, .3)


@sound("cat_purr", loop=True, lufs=-24, vol=.5, note="in, out, in, out")
def _(rng):
    n = ns(5.2)
    x = np.zeros(n)
    half = n / 4
    for h in range(4):
        out = h % 2
        rate = 25.5 if out else 27.5
        k = int(half / SR * rate)
        for j in range(k):
            u = (j + .5) / k
            p = h * half + u * half + rng.normal(0, 30)
            a = np.sin(np.pi * u) ** .55 * (1.0 if out else .72) * (1 + rng.normal(0, .12))
            m = tt(.06)
            g = np.exp(-m / .007) * np.sin(TAU * (105 if out else 128) * m) + .55 * np.exp(-m / .005) * np.sin(TAU * (238 if out else 285) * m + 1)
            g += .22 * np.exp(-m / .004) * np.sin(TAU * 520 * m + 2)
            g = g + .28 * sos(rng.normal(size=len(m)), "bandpass", (180, 1300)) * np.exp(-m / .006)
            put(x, g * np.clip(m / .0015, 0, 1), p, a, True)
    pos = np.arange(n) / n
    br = tvband(pnoise(n, rng), np.where((pos * 4).astype(int) % 2, 800, 1250) * 1.0, .7) * np.abs(np.sin(TAU * pos * 2)) ** .7
    return ff(norm(x) + .10 * norm(br), mul(hp(55), lp(2400, 1)))


@sound("penguin", lufs=-18, vol=.65, note="three rising honks, nobody knows why")
def _(rng):
    n = ns(1.35)
    x = np.zeros(n)
    for a, L, st, g in ((.02, .17, 0, .7), (.27, .19, 2, .85), (.54, .46, 5, 1)):
        m = ns(L)
        t = np.arange(m) / SR
        f0 = 265 * 2 ** (st / 12) * seg([(0, .82), (L * .3, 1.06), (L * .7, 1.0), (L, .84)], m, .02)
        rat = 1 - .42 * (.5 + .5 * np.sin(phase(np.full(m, 33.0))))   # the rattle in the bray
        F = np.stack([seg([(0, p), (L * .4, q), (L, p)], m, .02) for p, q in ((620, 900), (1500, 1850), (2700, 2900), (3900, 4000))], 1)
        e = seg([(0, 0), (.025, 1), (L * .75, .9), (L, 0)], m, .012)
        put(x, pkn(voice(f0, F, e * rat, rng, .08, bw=(120, 160, 260, 380), tilt=.5)), ns(a), g)
    return fade(verb(sos(np.tanh(1.5 * x), "lowpass", 4300), rng, .22, .8, 3000), .003, .3)


# ------------------------------------------------------------------ feet, skates, cars
@family("skates", 3, lufs=-20, vol=.45, note="one push and glide")
def _(rng, i):
    n = ns([.75, .85, .7][i])
    t = np.arange(n) / SR
    L = n / SR
    e = np.interp(t, [0, .03, .12, L * .6, L], [0, .7, 1, .4, 0])
    fc = [2600, 2300, 2900][i] * 2 ** (-.7 * t / L)
    x = pkn(tvband(rng.normal(size=n), fc, .6)) * e
    s = np.zeros(n)
    for f, a in zip(([1175, 1760, 2349], [1320, 1976, 2637], [1480, 2217, 2960])[i], (1, .7, .4)):
        s += a * norm(ff(rng.normal(size=n), peak(f, .007, 1.0)))
    x = .8 * x + 1.0 * pkn(s) * e + .35 * pkn(sos(rng.normal(size=n), "bandpass", (420, 1300))) * e ** 2
    x += .22 * pkn(sos(grains(n, rng, 300, 1800, 6000, .0006, .003, .8, e, wrap=False), "lowpass", 7000)) * 1.0
    m = ns(.05)
    put(x, sos(rng.normal(size=m), "bandpass", (1500, 6000)) * np.exp(-tt(.05) / .009), 40, .30)
    return fade(verb(sos(x, "lowpass", 7500), rng, .16, .9, 4000), .002, .2)


@family("step_snow", 4, lufs=-20, vol=.45, note="heel, then toe, crump")
def _(rng, i):
    n = ns(.42)
    t = np.arange(n) / SR
    d = np.zeros(n)
    for a, g, k in ((.008, 1, .028), (.095 + .012 * i, .7, .04)):
        d += g * (t > a) * np.exp(-np.maximum(t - a, 0) / k)
    sq = grains(n, rng, 520, 380 + 40 * i, 1500, .002, .007, .7, d, wrap=False)
    cr = grains(n, rng, 900, 1700, 5600, .0005, .002, .8, d, wrap=False)
    lo = sos(rng.normal(size=n), "bandpass", (80, 260)) * d
    y = pkn(sq) + .5 * pkn(cr) + .55 * pkn(lo)
    return fade(sos(y, "lowpass", 6200), .002, .1)


@family("traffic_pass", 3, lufs=-18, vol=.55, note="small old car going by, very pleased")
def _(rng, i):
    L = [3.2, 3.4, 3.0][i]
    n = ns(L)
    t = np.arange(n) / SR
    v = [11, 10, 12.5][i]
    c = L * .47
    dist = np.sqrt((v * (t - c)) ** 2 + 4.5 ** 2)
    dop = 1 / (1 + (v * v * (t - c) / dist) / 343)
    amp = (4.5 / dist) ** 1.05
    fire = [58, 66, 74][i]
    ph = phase(fire * dop * (1 + .01 * np.sin(TAU * 1.3 * t)))
    # four-cylinder putter: a pulse train with uneven cylinders, through a small silencer
    fr = np.floor(ph / TAU).astype(int)
    trig = np.zeros(n)
    k = np.flatnonzero(np.diff(fr) > 0)
    cy = np.array([1, .8, 1.1, .72])
    trig[k] = cy[np.arange(len(k)) % 4] * (1 + rng.normal(0, .08, len(k)))
    m = tt(.06)
    pl = (m / .0022) * np.exp(1 - m / .0022) - .5 * (m / .0052) * np.exp(1 - m / .0052)
    ex = conv(trig, pl)
    ex = np.tanh(2.0 * pkn(ex))
    ex = pkn(ff(ex, add(peak(160, .4, .55), peak(340, .35, 1.1), peak(760, .45, 1.1), lambda f: .16 * lp(1800, 1)(f) * hp(90, 2)(f))))
    tap = pkn(sos(conv(trig, modal([1500, 2300, 3200], [.003, .002, .0015], [1, .6, .3], .02, rng)), "lowpass", 3600))
    ty = tvband(rng.normal(size=n), 850 * 2 ** (.9 * (amp - .5)), .9)
    spl = grains(n, rng, 1600, 1500, 5200, .0008, .003, .8, amp ** 1.6, wrap=False)
    y = .85 * ex + .20 * tap + .42 * pkn(ty)
    far = sos(y, "lowpass", 700, 1)
    y = (y * amp + far * (1 - amp) * .9) * amp + .10 * pkn(spl) * amp
    return fade(verb(y, rng, .12, .6, 1800), .35, .6)


# ------------------------------------------------------------------ horns
def reed(rng, f, n, bend, bright):
    t = np.arange(n) / SR
    p = phase(f * bend * (1 + .0015 * np.sin(TAU * 6 * t)))
    x = np.zeros(n)
    for h in range(1, int(min(26, 6500 / f)) + 1):
        x += np.sin(h * p + .25 * h) * h ** -bright * (1 + .9 * np.exp(-.5 * (np.log2(f * h / 1150) / .55) ** 2))
    return x


@sound("horn_1", lufs=-15, vol=.8, note="Maureen's own: D and F#, cheerful")
def _(rng):
    n = ns(.95)
    t = np.arange(n) / SR
    b = 1 - .05 * np.exp(-t / .02) - .03 * np.clip((t - .56) / .12, 0, 1)
    x = reed(rng, 293.7, n, b, .8) + .9 * reed(rng, 370, n, b, .8)
    x = np.tanh(1.2 * pkn(x)) * np.interp(t, [0, .018, .06, .56, .68], [0, .8, 1, .95, 0])
    return fade(verb(sos(x, "lowpass", 3600), rng, .24, .9, 2400), .001, .25)


@sound("horn_2", lufs=-14, vol=.85, note="air horn, D major, heard in the next valley")
def _(rng):
    n = ns(2.4)
    t = np.arange(n) / SR
    b = 1 - .07 * np.exp(-t / .03) - .045 * np.clip((t - 1.15) / .16, 0, 1)
    x = sum(g * reed(rng, f, n, b * (1 + rng.normal(0, .001)), .72) for f, g in ((146.8, 1), (220, .9), (293.7, .8), (370, .75)))
    e = np.interp(t, [0, .035, .12, 1.15, 1.33], [0, .7, 1, .97, 0])
    air = tvband(rng.normal(size=n), 2100, .8) * np.interp(t, [0, .02, .1, 1.15, 1.3, 1.5], [0, 1, .4, .4, .8, 0])
    x = np.tanh(1.3 * pkn(x)) * e + .05 * pkn(air)
    return fade(verb(sos(x, "lowpass", 3400), rng, .55, 1.9, 1900, 120, .06), .002, .7)


# ------------------------------------------------------------------ odds and ends
@sound("whoosh", lufs=-19, vol=.6, note="camera moves, panels fly")
def _(rng):
    n = ns(.75)
    t = np.arange(n) / SR
    fc = seg([(0, 320), (.27, 1900), (.75, 380)], n, .08)
    x = tvband(rng.normal(size=n), fc, .75) * seg([(0, 0), (.26, 1), (.42, .5), (.75, 0)], n, .06)
    y = tvband(rng.normal(size=n), fc * .35, .5) * seg([(0, 0), (.3, 1), (.75, 0)], n, .08)
    return fade(pkn(x) + .5 * pkn(y), .02, .15)


@sound("heater_on", lufs=-20, vol=.6, note="knob, fan, warm air")
def _(rng):
    n = ns(2.4)
    t = np.arange(n) / SR
    up = np.clip(1 - np.exp(-np.maximum(t - .05, 0) / .35), 0, 1)
    e = up * np.interp(t, [0, 1.3, 2.4], [1, 1, 0])
    fan = 34 + 96 * up
    p = phase(fan)
    ton = sum(np.sin(k * p + k) * a for k, a in ((1, .5), (2, 1), (4, .4), (7, .16))) * e
    air = tvband(rng.normal(size=n), 260 + 480 * up, .9) * e
    top = tvband(rng.normal(size=n), 1900, .7) * e
    x = .22 * pkn(ton) + .8 * pkn(air) + .12 * pkn(top)
    put(x, modal([820, 1480, 2300], [.008, .005, .003], [1, .6, .3], .06, rng), ns(.012), .35)
    tb = tt(.08)
    put(x, np.sin(TAU * 160 * tb) * np.exp(-tb / .014), ns(.012), .4)
    for k in range(5):                                      # tin duct stretching as it warms
        put(x, modal([1240 + 90 * k, 2010], [.012, .007], [1, .4], .1, rng), ns(rng.uniform(.6, 1.9)), rng.uniform(.03, .09))
    return fade(x, .001, .4)


@sound("towed", lufs=-17, vol=.75, note="hook, chain, winch takes the weight")
def _(rng):
    n = ns(3.0)
    t = np.arange(n) / SR
    x = np.zeros(n)

    def link(a, g, b=1.0):
        f = rng.uniform(900, 1900) * b
        put(x, modal([f, f * 1.51, f * 2.27, f * 3.3], [.026, .02, .012, .007], [1, .8, .55, .3], .16, rng), ns(a), g)
    p = .03
    while p < .85:                                          # chain paid out
        link(p, rng.uniform(.12, .42))
        p += rng.exponential(.026) + .006
    tb = tt(.4)
    put(x, np.sin(phase(72 + 80 * np.exp(-tb / .015))) * np.exp(-tb / .07), ns(.95), .9)   # hook home
    put(x, modal([265, 410, 690, 1130, 1820], [.09, .07, .05, .03, .015], [1, .9, .7, .4, .25], .5, rng), ns(.95), .5)
    e = np.interp(t, [1.1, 1.3, 2.45, 2.8], [0, 1, .9, 0])
    sp = 46 + 14 * np.interp(t, [1.1, 1.5, 2.2, 2.8], [0, 1, .75, .5])
    ph = phase(sp)
    mot = sum(np.sin(k * ph + k) / k ** .8 for k in range(1, 16)) * e
    x += .26 * pkn(sos(mot, "bandpass", (70, 900)))
    x += .10 * pkn(sum(np.sin(k * ph * 7) / k for k in (1, 2)) * e)
    p, g = 1.22, .13
    while p < 2.6:                                          # pawl on the drum
        put(x, modal([1050, 1690, 2540], [.010, .007, .004], [1, .7, .4], .08, rng), ns(p), .30)
        put(x, modal([330, 540], [.016, .01], [1, .5], .08, rng), ns(p), .22)
        p += g
        g = min(.17, g * 1.02)
    for _ in range(9):
        link(rng.uniform(1.2, 2.5), rng.uniform(.03, .1), .8)
    return fade(verb(sos(x, "lowpass", 5200), rng, .2, .8, 2600), .001, .35)


def machine(rng, n, warp, circ, stop=None):
    """The forecasting machine: valves, brass cams, a card reader. warp(t) = speed curve."""
    dur = n / SR
    x = np.zeros(n)
    pos = np.cumsum(warp) / SR                                # machine time
    def hums(f, h, a):
        return a * np.sin(TAU * f * h * pos + h)
    hum = sum(hums(73.5, h, 1 / h ** 1.1) for h in range(1, 9)) + .5 * sum(hums(110.0, h, 1 / h ** 1.2) for h in range(1, 6))
    fan = pnoise(n, rng, bp(180, 1300), .5) * (.7 + .3 * np.sin(TAU * 12 * pos))
    ev = []
    T = pos[-1]
    b = 0.0
    k = 0
    while b < T - 1e-6:
        ev += [(b, "cam", 1.0 if k % 4 == 0 else .55), (b + .125, "tick", .5), (b + .1875, "tick", .3)]
        if k % 8 == 6:
            ev += [(b + j * .0417, "card", .5) for j in range(6)]
        if k % 8 == 3:
            ev += [(b + .06, "ping", .5)]
        b += .25
        k += 1
    for b, kind, g in ev:
        if b >= T:
            continue
        p = np.searchsorted(pos, b)
        if kind == "cam":
            h = modal([196, 330, 520, 910], [.03, .02, .012, .007], [1, .7, .5, .3], .15, rng)
        elif kind == "tick":
            h = modal([1650, 2480, 3600], [.006, .004, .003], [1, .6, .3], .05, rng) * .6
        elif kind == "card":
            h = sos(rng.normal(size=ns(.04)), "bandpass", (900, 3800)) * np.exp(-tt(.04) / .005) * .5
        else:
            h = modal([1174.7, 2349, 3237], [.18, .07, .04], [1, .3, .2], .7) * .4
        put(x, h, p, g, circ)
    return x, norm(hum), norm(fan)


@sound("machine_loop", loop=True, lufs=-21, vol=.6, note="forecasting machine at work, 120 bpm")
def _(rng):
    n = ns(4.0)
    x, hum, fan = machine(rng, n, np.ones(n), True)
    y = 2.6 * pkn(x) + .15 * hum + .085 * fan
    return ff(y + .2 * cconv(y, reverb_ir(rng, .9, 150, 2600)), mul(hp(50), lp(5600, 2)))


@sound("machine_stop", lufs=-17, vol=.85, note="it winds down, and it is quiet")
def _(rng):
    n = ns(5.0)
    t = np.arange(n) / SR
    w = np.interp(t, [0, .5, 3.3, 3.5, 5], [1, 1, .10, 0.0001, 0.0001])
    w = np.maximum(w, 1e-4) ** 1.15
    x, hum, fan = machine(rng, n, w, False)
    e = np.interp(t, [0, .5, 2.4, 3.35, 3.5], [1, 1, .75, .25, 0])
    y = 1.7 * pkn(x) + (.20 * hum * e + .12 * fan * np.clip(w, 0, 1) * e)
    y[ns(3.5):] = 0
    a = 3.42
    tb = tt(.6)
    put(y, np.sin(phase(58 + 70 * np.exp(-tb / .02))) * np.exp(-tb / .1), ns(a), .95)
    put(y, modal([174, 288, 455, 760, 1210], [.12, .09, .05, .03, .015], [1, .8, .6, .35, .2], .6, rng), ns(a), .5)
    put(y, modal([587.3, 1174.7, 1618, 293.7], [.55, .3, .12, .5], [1, .3, .2, .4], 1.5), ns(a + .32), .22)
    return fade(verb(sos(y, "lowpass", 5600), rng, .28, 1.2, 2600), .02, .5)
