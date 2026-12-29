"""Rewards, interface, coins, tools, radio: anything a hand or a payment makes."""
from dsp import *


# ------------------------------------------------------------------ the ding
def bell(f, dur, bright=1.0, warm=1.0, rng=None):
    """Glockenspiel bar over a warm felted bell, one octave of body underneath."""
    t = tt(dur)
    n = len(t)
    s = (587.33 / f) ** .45                                  # higher notes ring shorter
    x = np.zeros(n)
    beat = 1 + .0011
    parts = [(1, .80, .40), (beat, .42, .62), (2.0, .30 * warm, .34), (.5, .46 * warm, .42), (3.0, .13 * warm, .20),
             (2.756, .46 * bright, .15), (5.404, .26 * bright, .06), (8.933, .10 * bright, .022), (4.0, .09, .15)]
    for r, a, d in parts:
        if f * r > 15000:
            continue
        x += a * np.sin(TAU * f * r * t + r) * np.exp(-t / (d * s))
    x -= x[0] * np.exp(-t / .0005)
    x *= np.clip(t / .0012, 0, 1) ** .7
    if rng is not None:                                      # soft mallet
        m = sos(rng.normal(size=n), "bandpass", (900, 5200)) * np.exp(-t / .0035)
        x += .16 * pkn(m) + .20 * np.sin(phase(150 + 120 * np.exp(-t / .01))) * np.exp(-t / .02)
    return x


def snowroom(x, rng, wet=.30, t60=1.3):
    """Snow-muffled street: tail has no top."""
    tail = conv(x, reverb_ir(rng, t60, 180, 2600, .014, 1.5))
    return x + wet * tail * (np.sqrt(np.mean(x ** 2)) / (np.sqrt(np.mean(tail ** 2)) + 1e-9))


@family("ding", 8, lufs=-16, vol=.8, q=5.5, note="D major pentatonic, D5 up to F#6")
def _(rng, i):
    f = hz(["D5", "E5", "F#5", "A5", "B5", "D6", "E6", "F#6"][i])
    dur = 2.1
    n = ns(dur)
    x = np.zeros(n)
    put(x, bell(f, dur, 1.0, 1.0, rng), 0)
    put(x, bell(f * 2, 1.4, .5, .4), ns(.055), .16)            # a glint an octave up
    pad = np.zeros(n)                                       # the warmth under it: root and fifth, breathing in
    t = np.arange(n) / SR
    for r, a in ((.5, 1), (.75, .5), (1.0, .35)):
        for det in (-.0018, .0018):
            pad += a * np.sin(TAU * f * r * (1 + det) * t + rng.random() * 6)
    x += .055 * pad * env_ad(n, .07, .42)
    x = snowroom(x, rng, .34)
    return fade(sos(x, "highpass", 120), .0005, .5)


@family("site_open", 3, lufs=-16, vol=.85, q=5.5, note="three notes and a warm chord")
def _(rng, i):
    notes = [["D5", "F#5", "A5", "D6"], ["A4", "D5", "F#5", "A5"], ["B4", "D5", "F#5", "B5"]][i]
    root = [["D3", "A3", "F#4"], ["D3", "A3", "E4"], ["G2", "D3", "B3"]][i]
    n = ns(3.0)
    t = np.arange(n) / SR
    x = np.zeros(n)
    at = [0, .13, .26]
    for k in range(3):
        put(x, bell(hz(notes[k]), 2.4, .9, 1.1, rng), ns(at[k]), [.75, .8, 1][k])
    put(x, bell(hz(notes[3]), 1.8, .7, .6), ns(.40), .30)
    pad = np.zeros(n)
    for r in root + notes[:3]:
        f = hz(r)
        for det in (-.003, .001, .0035):
            for h in range(1, 7):
                pad += np.sin(TAU * f * h * (1 + det) * t + rng.random() * 6) / h ** 1.7
    x += .33 * pkn(pad) * env_ad(n, .32, .62)
    for k in range(10):                                     # lights coming on, one after another
        f = hz(rng.choice(["D7", "E7", "F#7", "A6", "B6", "A7"]))
        put(x, modal([f, f * 2.76], [.16, .04], [1, .2], .6, rng), ns(rng.uniform(.3, 1.2)), rng.uniform(.015, .05))
    x = snowroom(x, rng, .36, 1.6)
    return fade(sos(x, "highpass", 80), .0005, .7)


@family("lamp_on", 4, lufs=-20, vol=.5, note="relay tick, then warm hum")
def _(rng, i):
    f = hz(["D3", "F#3", "A3", "D4"][i])
    n = ns(1.15)
    t = np.arange(n) / SR
    tick = np.zeros(n)
    put(tick, modal([1850, 2900, 4300], [.004, .003, .002], [1, .6, .3], .05, rng), 30)
    put(tick, modal([1400, 2500], [.005, .003], [1, .5], .05, rng), ns(.021 + .006 * i), .5)
    e = np.interp(t, [0, .03, .30, .45, 1.15], [0, .05, 1, .9, 0]) ** 1.3
    fl = 1 - .35 * np.exp(-t / .09) * (np.sin(TAU * 23 * t) > .2)
    hum = np.zeros(n)
    cut = np.interp(t, [0, .3, 1.15], [1.0, 5.0, 1.5])
    for h in range(1, 12):
        hum += np.sin(TAU * f * h * t + h * .7) / h ** 1.15 * np.exp(-h / cut)
    hum += .4 * np.sin(TAU * f * 1.003 * t)
    gl = tvband(rng.normal(size=n), f * 8, .3)
    x = .34 * pkn(tick) + .8 * pkn(hum) * e * fl + .03 * pkn(gl) * e
    return fade(verb(x, rng, .16, .5, 2400), .0005, .3)


# ------------------------------------------------------------------ money
@family("coin", 4, lufs=-19, vol=.6, note="old pound, two soft clinks")
def _(rng, i):
    n = ns(.55)
    x = np.zeros(n)
    base = [2380, 2520, 2240, 2660][i]
    r = [1, 1.083, 1.72, 2.31, 2.98]
    gap = [.062, .078, .055, .070][i]
    for k, (at, g, det) in enumerate(((0, .7, 1), (gap, 1, 1.12), (gap * 1.75, .38, 1.02))):
        m = modal([base * det * q for q in r], [.075, .085, .045, .028, .016], [1, .7, .55, .3, .14], .5, rng)
        put(x, m, ns(at + .0005), g)
        put(x, modal([720, 1130], [.006, .005], [1, .6], .05, rng), ns(at + .0005), g * .55)
    x = sos(x, "lowpass", 7200)
    return fade(verb(x, rng, .10, .35, 4000), .0005, .15)


@family("biscuit", 3, lufs=-17, vol=.75, note="tin lid, biscuits inside")
def _(rng, i):
    n = ns(.75)
    t = np.arange(n) / SR
    k = [1, 1.09, .92][i]
    scr = sos(rng.normal(size=n), "bandpass", (1200, 4200)) * np.interp(t, [0, .05, .09, .1], [0, .5, 1, 0]) * .12
    x = scr
    p = .1
    m = t - p
    on = m > 0
    pop = np.where(on, np.sin(TAU * k * (330 * m + 260 * .02 * (1 - np.exp(-np.maximum(m, 0) / .02)))) * np.exp(-np.maximum(m, 0) / .035), 0)
    x = x + 1.0 * pop
    tin = modal([k * f for f in (412, 655, 905, 1240, 1710, 2380, 3150)], [.10, .11, .085, .07, .05, .035, .02],
                [.8, .7, 1, .7, .5, .32, .18], .6, rng)
    put(x, tin, ns(p), .30)
    put(x, tin, ns(p + .11), .10)
    for _ in range(9):
        put(x, modal([rng.uniform(600, 1500), rng.uniform(1600, 2600)], [.007, .004], [1, .4], .05, rng), ns(p + rng.uniform(.04, .3)), rng.uniform(.03, .12))
    x = sos(x, "lowpass", 6500)
    return fade(verb(x, rng, .12, .35, 3000), .002, .2)


# ------------------------------------------------------------------ workshop
def metal(rng, base, d=.05, dur=.4, bright=1.0):
    r = [1, 1.47, 2.09, 2.83, 3.92, 5.31]
    return modal([base * q * rng.uniform(.985, 1.015) for q in r], [d, d * .9, d * .7, d * .5, d * .3, d * .2],
                 [1, .8, .7 * bright, .5 * bright, .35 * bright, .2 * bright], dur, rng)


@sound("buy", lufs=-16, vol=.8, note="ratchet, clunk, ring of the spanner")
def _(rng):
    n = ns(1.35)
    x = np.zeros(n)
    at = 0.0
    for k in range(7):
        put(x, metal(rng, 980 + 26 * k, .010, .08), ns(at), .42 + .03 * k)
        put(x, metal(rng, 420, .008, .06, .4), ns(at + .002), .28)
        at += .047 - .0022 * k
    at += .05
    t = tt(.4)
    put(x, np.sin(phase(78 + 90 * np.exp(-t / .015))) * np.exp(-t / .06), ns(at), 1.0)
    put(x, metal(rng, 262, .06, .5, .8), ns(at), .55)
    put(x, sos(rng.normal(size=ns(.1)), "bandpass", (400, 2600)) * np.exp(-tt(.1) / .008), ns(at), .35)
    for f, a in ((hz("D6"), .22), (hz("A6"), .12), (hz("D6") * 2.76, .05)):
        put(x, modal([f, f * 1.002], [.28, .3], [1, .6], .9), ns(at + .012), a)
    x = sos(x, "lowpass", 6500)
    return fade(verb(x, rng, .20, .7, 3000), .0005, .3)


@sound("bolt", lufs=-16, vol=.7, note="impact wrench, short")
def _(rng):
    n = ns(.85)
    t = np.arange(n) / SR
    sp = np.interp(t, [0, .07, .42, .60], [.2, 1, .8, 0])
    ph = phase(60 + 190 * sp)
    mot = sum(np.sin(k * ph + k) / k ** .9 for k in range(1, 14)) * np.interp(t, [0, .03, .45, .6], [0, 1, .8, 0])
    mot = sos(mot, "bandpass", (180, 2400))
    air = tvband(rng.normal(size=n), 1200 + 2400 * sp, .6) * np.interp(t, [0, .02, .45, .75], [0, 1, .8, 0])
    x = .34 * pkn(mot) + .22 * pkn(air)
    at = .09
    k = 0
    while at < .46:
        put(x, metal(rng, 540 + 9 * k, .016, .12), ns(at), .5 * rng.uniform(.8, 1.1))
        tb = tt(.05)
        put(x, np.sin(TAU * 130 * tb) * np.exp(-tb / .012), ns(at), .5)
        at += .031 + .0006 * k
        k += 1
    put(x, metal(rng, 480, .05, .3), ns(.5), .45)
    return fade(verb(sos(sat(x, .9), "lowpass", 5600), rng, .14, .5, 2600), .002, .2)


@sound("deny", lufs=-19, vol=.6, note="two dull knocks, not a buzzer")
def _(rng):
    n = ns(.5)
    x = np.zeros(n)
    for at, f, g in ((0, 176, 1), (.115, 147, .85)):
        t = tt(.35)
        k = modal([f, f * 1.9, f * 2.9, f * 4.3], [.055, .03, .016, .008], [1, .5, .28, .12], .35)
        k += .16 * sos(rng.normal(size=len(t)), "lowpass", 1100) * np.exp(-t / .008)
        put(x, k, ns(at + .001), g)
    return fade(verb(sos(x, "lowpass", 1700), rng, .1, .3, 1500), .002, .12)


# ------------------------------------------------------------------ interface
@sound("ui_hover", lufs=-26, vol=.35, note="barely a tick")
def _(rng):
    x = modal([1175, 1760, 2637], [.011, .008, .005], [1, .4, .2], .09)
    x[: ns(.03)] += .05 * sos(rng.normal(size=ns(.03)), "bandpass", (1000, 4000)) * np.exp(-tt(.03) / .004)
    return fade(x, .001, .03)


@sound("ui_tap", lufs=-20, vol=.5, note="felt on wood")
def _(rng):
    n = ns(.16)
    t = np.arange(n) / SR
    x = np.sin(phase(440 + 210 * np.exp(-t / .006))) * np.exp(-t / .022)
    x += .32 * modal([1175, 1840, 2700], [.014, .008, .005], [1, .5, .25], .16)
    x += .12 * sos(rng.normal(size=n), "lowpass", 2500) * np.exp(-t / .004)
    return fade(x, .0016, .05)


def twotone(rng, a, b, up):
    n = ns(.42)
    t = np.arange(n) / SR
    x = np.zeros(n)
    for at, f, g in ((0.03, a, .8), (.105, b, 1)):
        put(x, modal([f, f * 2, f * 3.01, f * .5], [.075, .04, .02, .06], [1, .25, .1, .3], .35), ns(at), g)
    fc = np.interp(t, [0, .2, .42], [700, 2600, 2000] if up else [2400, 800, 500])
    paper = tvband(rng.normal(size=n), fc, .7) * np.interp(t, [0, .05, .12, .3], [0, 1, .5, 0])
    return fade(verb(x + .16 * pkn(paper), rng, .12, .4, 2600), .003, .12)


@sound("ui_open", lufs=-20, vol=.5, note="page out, D then A")
def _(rng):
    return twotone(rng, hz("D5"), hz("A5"), True)


@sound("ui_close", lufs=-20, vol=.5, note="page back, A then D")
def _(rng):
    return twotone(rng, hz("A5"), hz("D5"), False)


@sound("stamp", lufs=-15, vol=.85, note="form 9, stamped")
def _(rng):
    n = ns(.7)
    x = np.zeros(n)
    put(x, metal(rng, 610, .012, .1, .5), ns(.001), .22)       # lever
    a = .075
    t = tt(.4)
    put(x, np.sin(phase(84 + 120 * np.exp(-t / .010))) * np.exp(-t / .055), ns(a), 1)
    put(x, modal([188, 296, 455, 720], [.06, .045, .025, .012], [1, .7, .5, .3], .35, rng), ns(a), .5)
    put(x, sos(rng.normal(size=ns(.2)), "bandpass", (500, 3800)) * np.exp(-tt(.2) / .009), ns(a), .42)
    put(x, metal(rng, 830, .035, .25, .5), ns(a + .003), .12)
    tt2 = tt(.18)
    put(x, sos(rng.normal(size=len(tt2)), "bandpass", (1500, 5500)) * np.sin(np.pi * tt2 / .18) ** 2, ns(.26), .055)
    put(x, metal(rng, 520, .010, .1, .5), ns(.30), .12)
    return fade(verb(sos(x, "lowpass", 6000), rng, .16, .5, 2600), .0005, .2)


# ------------------------------------------------------------------ radio
def speaker(x):
    """Dashboard speaker: narrow, slightly torn, papery."""
    x = sos(x, "highpass", 330)
    x = sos(x, "lowpass", 2900, 3)
    x = np.tanh(1.7 * pkn(x))
    x = x + .35 * sos(x, "bandpass", (850, 1500), 1)
    return sos(sos(x, "highpass", 240), "lowpass", 3400, 3)


@sound("radio_static", loop=True, lufs=-30, vol=.2, note="quiet on purpose")
def _(rng):
    n = ns(5.0)
    x = pnoise(n, rng, bp(420, 2800), .35) * (.7 + .3 * lfo(n, rng, 6))
    cr = ff(grains(n, rng, 260, 700, 2800, .0006, .003, 1.0, lfo(n, rng, 4, .02, 1) ** 2), bp(500, 3200))
    pos = TAU * np.arange(n) / n
    het = np.sin(5 * 1240 * pos + 14 * np.sin(5 * pos)) * lfo(n, rng, 1.2, 0, 1) ** 2
    return norm(x) + .3 * norm(cr) + .05 * het + .05 * np.sin(5 * 100 * pos) + .03 * np.sin(5 * 200 * pos)


@sound("radio_on", lufs=-18, vol=.6, note="click, tuning sweep, settles")
def _(rng):
    n = ns(1.25)
    t = np.arange(n) / SR
    st = tvband(rng.normal(size=n), np.interp(t, [0, .5, 1.25], [900, 1900, 1300]), .7)
    st = st * np.interp(t, [0, .05, .14, .5, .8, 1.25], [0, 0, 1, .7, .25, 0]) * (.7 + .3 * np.sin(TAU * 17 * t + 5 * np.sin(TAU * 3 * t)))
    f = seg([(0, 300), (.15, 2300), (.38, 520), (.55, 1300), (.75, 880), (1.25, 880)], n, .06)
    wh = np.sin(phase(f)) * np.interp(t, [0, .12, .2, .6, .85, 1.0], [0, 0, .5, .45, .3, 0])
    y = speaker(.8 * pkn(st) + .55 * wh) * .55
    put(y, metal(rng, 900, .008, .08, .7), ns(.004), .5)
    tb = tt(.08)
    put(y, np.sin(TAU * 170 * tb) * np.exp(-tb / .014), ns(.004), .5)
    return fade(y, .0005, .2)


@sound("radio_off", lufs=-19, vol=.6, note="collapse and click")
def _(rng):
    n = ns(.5)
    t = np.arange(n) / SR
    st = tvband(rng.normal(size=n), 1800 * 2 ** (-t * 9), .6) * np.interp(t, [0, .01, .1, .22], [0, 1, .5, 0])
    wh = np.sin(phase(1200 * 2 ** (-t * 11) + 80)) * np.interp(t, [0, .01, .18, .3], [0, .5, .3, 0])
    y = speaker(.7 * pkn(st) + .5 * wh) * .5
    put(y, metal(rng, 760, .008, .08, .7), ns(.03), .6)
    tb = tt(.08)
    put(y, np.sin(TAU * 150 * tb) * np.exp(-tb / .016), ns(.03), .55)
    return fade(y, .003, .15)


@family("radio_talk", 6, lufs=-20, vol=.5, note="Pauline, no words, small speaker")
def _(rng, i):
    # each syllable: (vowel from, vowel to, length, pitch in semitones over 205 Hz)
    P = [
        [("m", "o", .16, 2), ("e", "i", .17, 5), ("uh", "m", .13, 3), ("a", "i", .30, 0)],
        [("uh", "er", .13, 0), ("m", "a", .16, 4), ("o", "u", .15, 6), ("i", "uh", .12, 3), ("ae", "m", .14, 2), ("o", "uh", .30, -2)],
        [("a", "uh", .20, 6), ("m", "i", .13, 3), ("uh", "o", .13, 1), ("e", "i", .16, 2), ("m", "ae", .26, 5)],
        [("u", "e", .14, -1), ("o", "m", .12, 1), ("i", "uh", .12, 3), ("a", "m", .17, 5), ("er", "o", .13, 2), ("uh", "i", .12, 1), ("m", "a", .34, -3)],
        [("m", "m", .20, 1), ("o", "a", .16, 5), ("i", "i", .30, 8)],
        [("ae", "uh", .13, 3), ("m", "u", .12, 1), ("e", "i", .15, 4), ("o", "m", .13, 2), ("uh", "a", .14, 0), ("er", "m", .12, 1), ("i", "o", .15, 3), ("uh", "uh", .3, -3)],
    ][i]
    gap = .012
    dur = sum(p[2] + gap for p in P) + .22
    n = ns(dur)
    pt, ft, at = [(0, P[0][3] - 1)], [(0, VOWEL[P[0][0]])], [(0, 0)]
    tc = .05
    for a, b, L, st in P:
        pt += [(tc + L * .25, st + .8), (tc + L * .8, st - .9)]
        ft += [(tc + L * .08, VOWEL["m"] if rng.random() < .45 else VOWEL[a]), (tc + L * .35, VOWEL[a]), (tc + L * .85, VOWEL[b])]
        at += [(tc, .22), (tc + L * .28, 1), (tc + L * .72, .85), (tc + L, .18)]
        tc += L + gap
    at += [(tc + .05, 0), (dur, 0)]
    semi = seg(pt + [(dur, pt[-1][1] - 1.5)], n, .07)
    t = np.arange(n) / SR
    f0 = 205 * 2 ** ((semi + .22 * np.sin(TAU * 5.3 * t) + .15 * lfo(n, rng, 8, -1, 1)) / 12)
    F = np.stack([seg([(x, v[j]) for x, v in ft], n, .045) for j in range(4)], 1)
    x = voice(f0, F, seg(at, n, .02), rng, .10, bw=(110, 150, 240, 350), tilt=.95, fgain=(1, .75, .35, .15))
    # a hand over the mouth: words lose their edges
    x = pkn(sos(x, "lowpass", 1900, 1))
    y = speaker(x)
    st = sos(rng.normal(size=n), "bandpass", (600, 2600)) * .012
    y = pkn(y) + st * np.interp(t, [0, .02, dur - .06, dur], [0, 1, 1, 0])
    return fade(verb(y, rng, .07, .25, 2500), .01, .06)
