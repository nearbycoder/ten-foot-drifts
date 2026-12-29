"""Maureen: engine, plough, scrapes, bolt-on machines, impacts."""
from dsp import *


# ------------------------------------------------------------------ engine
def engine(rng, dur, cycles, load, bright, knock, whine, air):
    """One six-cylinder diesel. `cycles` = whole engine cycles (6 firings) in the loop."""
    n = ns(dur)
    fires = cycles * 6
    f0 = fires / dur
    # firing times: slow lope + tiny jitter, all periodic
    lope = lfo(n, rng, 1.6, -1, 1) * (0.012 if load < 0.2 else 0.004)
    cyl = 1 + rng.normal(0, 0.17 - 0.06 * load, 6)          # each cylinder has its own voice
    cylk = 1 + rng.normal(0, 0.35, 6)
    pulses = np.zeros(n)
    knocks = np.zeros(n)
    ticks = np.zeros(n)
    per = n / fires
    for k in range(fires):
        p = k * per
        p += per * (lope[int(p) % n] * 3 + rng.normal(0, 0.008) + 0.012 * np.sin(k * TAU / 6 * 1.0 + 1))
        a = cyl[k % 6] * (1 + rng.normal(0, 0.05))
        i = int(np.floor(p))
        fr = p - i
        pulses[i % n] += a * (1 - fr)
        pulses[(i + 1) % n] += a * fr
        knocks[(i + ns(0.0015)) % n] += cylk[k % 6] * (1 + rng.normal(0, 0.2))
        for h in (0.31, 0.77):                               # valve gear
            ticks[int(p + per * h) % n] += (0.5 + 0.5 * rng.random()) * (1.0 if k % 3 else 1.5)
    # exhaust: a round pressure pulse through a long pipe and a tin silencer
    t = tt(0.25)
    w = 0.0042 - 0.0012 * load
    pulse = (t / w) * np.exp(1 - t / w) - 0.45 * (t / (w * 2.6)) * np.exp(1 - t / (w * 2.6))
    pipe = pulse + 0.42 * np.interp(t - 0.0118, t, pulse, left=0) - 0.22 * np.interp(t - 0.0205, t, pulse, left=0)
    ex = cconv(pulses, pipe)
    ex = norm(ex)
    ex = np.tanh(ex * (0.9 + 1.0 * load) + 0.25)             # blown silencer warmth
    ex -= ex.mean()
    body = add(peak(92, 0.45, 1.5), peak(188, 0.30, 1.15), peak(335, 0.32, 0.85), peak(610, 0.4, 0.45 * bright),
               lambda f: 0.30 * lp(260 + 420 * bright, 1)(f), lambda f: 0.05 * bright * lp(2200, 1)(f))
    ex = norm(ff(ex, mul(body, hp(28, 2))))
    # combustion clatter: hammer on a big iron block
    kn = modal([610, 940, 1290, 1730, 2280, 3010], [.0085, .007, .006, .005, .004, .003],
               [.9, 1, .8, .62, .4, .2], 0.06, rng)
    nz = pnoise(n, rng, bp(500, 3200))
    kenv = cconv(knocks, np.exp(-tt(0.05) / 0.006) * np.clip(tt(0.05) / 0.0006, 0, 1))
    clat = norm(cconv(knocks, kn)) * 0.62 + norm(nz * kenv) * 0.5
    clat = ff(clat, mul(hp(380, 2), lp(2700, 2)))
    tick = norm(cconv(ticks, modal([1850, 2640, 3720], [.003, .0025, .002], [1, .7, .35], 0.03, rng)))
    tick = ff(tick, lp(4200, 2))
    # induction breath, chopped by the firing
    chop = norm(cconv(pulses, np.exp(-tt(0.08) / 0.010)))
    br = pnoise(n, rng, bp(180, 1100), 0.35) * (0.6 + 0.4 * chop / (np.abs(chop).max() + 1e-9))
    # timing gears and gearbox, turning with the crank
    crank = f0 / 3
    pos = TAU * np.arange(n) / n
    wh = np.zeros(n)
    for m, a in ((23, 1.0), (46, 0.45), (31, 0.55)):
        cyc = round(crank * m * dur)
        wh += a * np.sin(cyc * pos + 0.8 * np.sin(round(crank * dur) * pos) + rng.random() * 6)
    wh = norm(wh * (0.75 + 0.25 * lfo(n, rng, 6)))
    # sub: the cab floor
    sub = np.sin(round(f0 * dur) * pos) * 0.6 + np.sin(round(f0 * dur / 2) * pos + 1) * 0.35
    x = ex + knock * norm(clat) + 0.05 * tick * (1.6 - load) + air * norm(br) + whine * wh + 0.22 * sub * (1.1 - load)
    x *= 1 + 0.05 * lfo(n, rng, 3, -1, 1)
    # a little cab: early slap that glues it
    x = x + 0.22 * ff(np.roll(x, ns(0.0063)), lp(900)) - 0.15 * ff(np.roll(x, ns(0.0127)), lp(700))
    # weight you can hear on a laptop: less floor, more chest and iron
    eq = add(lambda f: 1 - .52 * lp(118, 3)(f), peak(260, .45, .35), peak(520, .5, .75), peak(1050, .45, .35))
    return ff(x, mul(hp(32), lp(5200, 1), eq))


@sound("engine_idle", loop=True, lufs=-20, vol=.55, note="25.5 Hz firing, lopes a little")
def _(rng):
    return engine(rng, 4.0, 17, 0.05, 0.55, 0.40, 0.010, 0.10)


@sound("engine_low", loop=True, lufs=-20, vol=.6, note="40.5 Hz firing")
def _(rng):
    return engine(rng, 4.0, 27, 0.35, 0.75, 0.33, 0.016, 0.14)


@sound("engine_mid", loop=True, lufs=-20, vol=.65, note="60 Hz firing")
def _(rng):
    return engine(rng, 4.0, 40, 0.65, 0.95, 0.27, 0.022, 0.18)


@sound("engine_high", loop=True, lufs=-20, vol=.7, note="85.5 Hz firing")
def _(rng):
    return engine(rng, 4.0, 57, 1.0, 1.15, 0.22, 0.028, 0.22)


@sound("turbo_whistle", loop=True, lufs=-24, vol=.18, note="pitch it with revs, 0.7 to 1.4")
def _(rng):
    n = ns(4.0)
    w = lfo(n, rng, 5, -1, 1)
    f = 2350 * (1 + 0.006 * w)
    f += (round(np.sum(f) / SR) - np.sum(f) / SR) / 4.0      # whole number of cycles
    p = phase(f)
    x = np.sin(p) + 0.22 * np.sin(2 * p + 1) + 0.10 * np.sin(np.round(1.5 * 4) / 4 * p)
    a = 0.7 + 0.3 * lfo(n, rng, 7)
    hiss = norm(tvband(pnoise(n, rng), f, 0.16))
    air = pnoise(n, rng, bp(900, 5000), 0.3)
    return x * a * 0.6 + 0.55 * hiss + 0.16 * air


# ------------------------------------------------------------------ plough
def carve(rng, n, centre, spread, lift):
    """The skier's shhhh: noise whose colour breathes, never static."""
    fc = centre * 2 ** lfo(n, rng, 2.2, -spread, spread)
    a = tvband(pnoise(n, rng, slope=0.35), fc, 0.95)
    fc2 = centre * 2.7 * 2 ** lfo(n, rng, 3.5, -spread, spread)
    b = tvband(pnoise(n, rng, slope=0.35), fc2, 0.6)
    fl = 0.72 + 0.28 * lfo(n, rng, 9, 0, 1, 0.1)
    return norm(a) * (0.8 + 0.2 * lfo(n, rng, 3)) + lift * norm(b) * fl


@sound("plough_soft", loop=True, lufs=-20, vol=.75, q=5, note="powder over steel; the sound of the game")
def _(rng):
    n = ns(6.0)
    sh = carve(rng, n, 1200, 0.62, 0.50)
    swell = lfo(n, rng, 1.4, .70, 1, .2)                       # long, slow edges, like linked turns
    # powder: thousands of crystals ticking off the blade, in little gusts
    d = lfo(n, rng, 7, 0.25, 1, 0.1) ** 1.5
    cr = grains(n, rng, 9000, 1700, 7600, .0004, .0024, 1.05, d)
    cr = ff(cr, mul(hp(1300), lp(7800, 2)))
    # flurries: little armfuls of powder leaving the blade, about eight a second, each its own size
    flur = np.zeros(n)
    k = 50
    for j in range(k):
        size = rng.random()
        L = ns(.10 + .22 * size)
        m = np.arange(L) / SR
        e = np.clip(m / (.010 + .03 * size), 0, 1) ** 1.5 * np.exp(-m / (.030 + .06 * size)) * np.clip((L - np.arange(L)) / 900, 0, 1)
        c = 3400 * 2 ** (-2.0 * size + rng.uniform(-.3, .3))
        g = pnoise(L, rng, peak(c, .55, 1.0), .2) * e
        put(flur, g, (j + rng.uniform(-.45, .45)) * n / k, .45 + .75 * rng.random() ** 1.5, True)
    clump = grains(n, rng, 650, 420, 1500, .003, .012, 0.85, d)
    clump = ff(clump, bp(250, 2200))
    # weight: snow rolling over itself in the bow wave
    roll = pnoise(n, rng, bp(90, 340, 2), 0.6) * (0.55 + 0.45 * lfo(n, rng, 4))
    # the blade itself, only just there, in D
    ring = pnoise(n, rng)
    st = np.zeros(n)
    for f, a in ((293.7, 1), (587.3, .8), (880, .55), (1480, .3)):
        st += a * ff(ring, peak(f, 0.018, 1.0)) * lfo(n, rng, 2, 0.3, 1)
    x = 0.80 * sh * swell + 0.55 * norm(cr) + 0.36 * norm(clump) + 0.62 * norm(flur) + 0.55 * norm(roll) + 0.11 * norm(st)
    return ff(x, mul(hp(70), lp(8800, 2), add(lambda f: 1 + 0 * f, peak(3300, 0.45, -0.28))))


@sound("plough_heavy", loop=True, lufs=-20, vol=.8, q=4.5, note="crossfade over plough_soft with depth")
def _(rng):
    n = ns(6.0)
    rum = pnoise(n, rng, bp(42, 150, 2), 0.7) * (0.6 + 0.4 * lfo(n, rng, 5))
    mush = tvband(pnoise(n, rng, slope=0.5), 420 * 2 ** lfo(n, rng, 3, -0.5, 0.5), 0.8) * (0.65 + 0.35 * lfo(n, rng, 8, power=0.1))
    d = lfo(n, rng, 6, 0.1, 1, 0.1) ** 2
    chunk = grains(n, rng, 1300, 170, 900, .006, .028, 0.8, d, q=3)
    chunk = ff(chunk, bp(110, 1700))
    crisp = ff(grains(n, rng, 5000, 1200, 4800, .0006, .003, 0.7, d), bp(1000, 5200))
    # creak: packed snow slipping and sticking against the mouldboard
    cre = np.zeros(n)
    for _ in range(9):
        L = ns(rng.uniform(0.22, 0.6))
        f = np.linspace(rng.uniform(62, 110), rng.uniform(80, 165), L) * (1 + 0.05 * np.cumsum(rng.normal(size=L)) / np.sqrt(L))
        p = phase(f) / TAU
        trig = np.zeros(L)
        k = np.flatnonzero(np.diff(np.floor(p)) > 0)
        trig[k] = rng.uniform(0.5, 1, len(k))
        g = conv(trig, modal([310, 520, 790, 1240], [.012, .010, .007, .004], [1, .8, .5, .25], .06, rng))
        put(cre, g * np.sin(np.linspace(0, np.pi, L)) ** 1.5, rng.uniform(0, n), rng.uniform(.4, 1), True)
    x = 0.95 * norm(rum) + 0.85 * norm(mush) + 0.55 * norm(chunk) + 0.24 * norm(crisp) + 0.20 * norm(cre)
    return ff(x, mul(hp(38), lp(6000, 1)))


def singing(rng, n, modes, q, move=2.0, floor=0.15):
    src = pnoise(n, rng)
    x = np.zeros(n)
    for f, a in modes:
        x += a * norm(ff(src, peak(f, q, 1.0))) * lfo(n, rng, move, floor, 1)
    return norm(x)


@sound("scrape_road", loop=True, lufs=-21, vol=.5, note="steel edge on asphalt, tuned to D")
def _(rng):
    n = ns(5.0)
    grit = 0.45 + 0.55 * np.abs(norm(pnoise(n, rng, bp(12, 70)))) / 2.2
    ring = singing(rng, n, [(588, .8), (742, .6), (884, 1), (1177, .75), (1482, .6), (1771, .42), (2349, .3), (2980, .2)], 0.012, 5)
    ring2 = singing(rng, n, [(441, .5), (663, .5), (1021, .5), (1654, .4), (2205, .3)], 0.045, 5)
    rasp = pnoise(n, rng, bp(420, 3300), 0.55) * grit
    peb = ff(grains(n, rng, 2600, 900, 4200, .0008, .004, 0.9, lfo(n, rng, 8, .1, 1)), bp(700, 4800))
    low = pnoise(n, rng, bp(110, 420), 0.4) * (0.6 + 0.4 * grit)
    x = 0.75 * ring * (0.65 + 0.35 * grit) + 0.42 * ring2 * grit + 0.62 * norm(rasp) + 0.26 * norm(peb) + 0.55 * norm(low)
    return ff(x, mul(hp(90), lp(4600, 2)))


@sound("scrape_ice", loop=True, lufs=-21, vol=.5, note="glassy, sings in D")
def _(rng):
    n = ns(6.0)
    sing = singing(rng, n, [(587.3, .55), (880, .8), (1174.7, 1), (1480, .7), (1760, .7), (2349, .5), (2960, .32), (3520, .22)], 0.0022, 1.6, 0.02)
    glass = singing(rng, n, [(1318, .5), (1976, .6), (2637, .5), (3951, .3)], 0.008, 4, 0.0)
    fizz = tvband(pnoise(n, rng), 3600 * 2 ** lfo(n, rng, 2, -.35, .35), 0.6) * (0.6 + 0.4 * lfo(n, rng, 8))
    ch = ff(grains(n, rng, 1500, 2200, 6800, .001, .007, 0.8, lfo(n, rng, 6, .05, 1)), bp(1800, 7600))
    low = pnoise(n, rng, bp(130, 480), 0.4)
    x = 0.95 * sing + 0.34 * glass + 0.33 * norm(fizz) + 0.17 * norm(ch) + 0.34 * norm(low)
    x = x + 0.25 * cconv(x, reverb_ir(rng, 0.7, 300, 5000))
    return ff(x, mul(hp(90), lp(7600, 2)))


# ------------------------------------------------------------------ machines on the front
@sound("blower", loop=True, lufs=-20, vol=.6, note="impeller plus a jet of snow")
def _(rng):
    n = ns(4.0)
    pos = TAU * np.arange(n) / n
    B = 4 * 104
    wob = 0.5 * np.sin(4 * 3 * pos) + 0.3 * np.sin(4 * 7 * pos + 1)
    ph = B * pos + wob
    x = sum(a * np.sin(k * ph + k * k) for k, a in ((1, 1), (2, .7), (3, .42), (4, .26), (5, .16), (6, .1), (8, .05)))
    chop = (0.5 + 0.5 * np.cos(ph)) ** 1.5
    jet = pnoise(n, rng, bp(500, 4200), 0.4)
    auger = np.zeros(n)
    for k in range(4 * 9):
        put(auger, modal([230, 410, 690, 1080], [.03, .022, .014, .008], [1, .8, .5, .3], .12, rng), k * n / 36 + rng.normal(0, 90), rng.uniform(.5, 1), True)
    hiss = ff(grains(n, rng, 6000, 1500, 6000, .0005, .002, .7, lfo(n, rng, 8, .3, 1)), bp(1400, 6500))
    y = 0.62 * norm(x) * (0.85 + 0.15 * lfo(n, rng, 5)) + 0.78 * norm(jet * (0.45 + 0.55 * chop)) + 0.2 * norm(auger) + 0.24 * norm(hiss)
    y += 0.3 * norm(pnoise(n, rng, bp(60, 220), .4))
    y *= lfo(n, rng, 2.5, .72, 1, .1)                         # it bites, clears, bites
    return ff(sat(y, 0.6), mul(hp(45), lp(6200, 2)))


@sound("rotary", loop=True, lufs=-19, vol=.75, note="two metres of rotor; big and round")
def _(rng):
    n = ns(5.0)
    pos = TAU * np.arange(n) / n
    B = 5 * 11                                                # each great paddle, 11 a second
    ph = B * pos + 0.6 * np.sin(5 * pos + .4) + 0.35 * np.sin(10 * pos + 2)
    thud = np.maximum(np.cos(ph), 0) ** 3
    low = pnoise(n, rng, bp(38, 170), .6) * (0.35 + 0.95 * thud)
    tone = sum(a * np.sin(k * ph * 4) for k, a in ((1, 1), (2, .8), (3, .55), (4, .35), (5, .2), (7, .1)))
    jet = tvband(pnoise(n, rng, slope=.45), 900 * 2 ** lfo(n, rng, 3, -.4, .4), 1.1) * (0.5 + 0.5 * np.roll(thud, 500))
    whine = np.sin(5 * 294 * pos + .5 * np.sin(5 * 3 * pos)) + .5 * np.sin(5 * 441 * pos) + .25 * np.sin(5 * 588 * pos)
    whine *= 0.6 + 0.4 * lfo(n, rng, 4)
    ch = ff(grains(n, rng, 1600, 160, 900, .006, .025, .8, lfo(n, rng, 7, .1, 1)), bp(120, 1500))
    sp = ff(grains(n, rng, 5000, 1300, 5200, .0005, .0025, .7), bp(1200, 5600))
    y = 1.0 * norm(low) + 0.42 * norm(tone) + 0.8 * norm(jet) + 0.12 * norm(whine) + 0.3 * norm(ch) + 0.17 * norm(sp)
    return ff(sat(y, 0.55), mul(hp(34), lp(5600, 2)))


@sound("flame", loop=True, lufs=-20, vol=.6, note="gas burner, soft roar")
def _(rng):
    n = ns(5.0)
    fl = lfo(n, rng, 14, 0.35, 1, 0.15)
    low = pnoise(n, rng, bp(55, 260), .5) * fl
    mid = tvband(pnoise(n, rng, slope=.5), 520 * 2 ** lfo(n, rng, 9, -.6, .6), .9) * (0.5 + 0.5 * np.roll(fl, 300))
    jet = pnoise(n, rng, bp(1500, 5200), .3) * (0.75 + 0.25 * fl)
    pop = ff(grains(n, rng, 160, 400, 2600, .001, .006, .9, lfo(n, rng, 5, .02, 1) ** 2), bp(300, 3600))
    y = 0.95 * norm(low) + 0.85 * norm(mid) + 0.30 * norm(jet) + 0.16 * norm(pop)
    return ff(y, mul(hp(45), lp(6000, 2)))


@sound("brine", loop=True, lufs=-22, vol=.4, note="spray bar and a small pump")
def _(rng):
    n = ns(4.0)
    pos = TAU * np.arange(n) / n
    pump = 0.5 + 0.5 * np.sin(4 * 11 * pos + .4 * np.sin(4 * pos))
    hiss = tvband(pnoise(n, rng), 3900 * 2 ** lfo(n, rng, 3, -.2, .2), .75) * (.82 + .18 * pump)
    drops = ff(grains(n, rng, 4200, 1100, 5200, .0008, .004, .8, q=100), bp(900, 6000))
    thr = sum(np.sin(4 * 11 * k * pos + k) / k for k in range(2, 24)) * 1.0
    thr = ff(thr, bp(90, 420))
    y = .8 * norm(hiss) + .42 * norm(drops) + .16 * norm(thr) + .2 * norm(pnoise(n, rng, bp(300, 1200), .5))
    return ff(y, mul(hp(110), lp(7600, 2)))


# ------------------------------------------------------------------ impacts
@family("thump", 3, lufs=-15, vol=.9, note="blade meets a deep drift")
def _(rng, i):
    n = ns([1.0, 1.05, 1.15][i])
    t = np.arange(n) / SR
    f = [57, 52, 47][i] + [95, 100, 85][i] * np.exp(-t / .035)
    boom = np.sin(phase(f)) * env_ad(n, .004, [.085, .10, .12][i])
    boom = np.tanh(boom * 1.5)
    slap = sos(rng.normal(size=n), "lowpass", 620) * env_ad(n, .002, .035)
    pack = sos(rng.normal(size=n), "bandpass", (170, 1300)) * env_ad(n, .008, .10)
    d = np.exp(-t / .13)
    ch = grains(n, rng, 420, 220, 1700, .003, .014, .7, d, wrap=False)
    sp = tvband(rng.normal(size=n), 2600 * 2 ** (-t * 1.6), .95) * env_ad(n, .05, .22)
    cr = sos(grains(n, rng, 900, 1500, 6500, .0005, .002, .7, np.clip(t / .05, 0, 1) * np.exp(-t / .22), wrap=False), "lowpass", 7000)
    y = .62 * pkn(boom) + .75 * pkn(slap) + 1.0 * pkn(pack) + .75 * pkn(ch) + .45 * pkn(sp) + .30 * pkn(cr)
    return fade(sat(y, .9), .001, .2)


@family("clunk", 3, lufs=-15, vol=.85, note="something metal under the snow")
def _(rng, i):
    base = [196, 147, 233][i]
    ra = [1, 1.52, 2.34, 3.41, 4.87, 6.9, 9.1]
    n = ns(.95)
    t = np.arange(n) / SR
    a = [1, .85, .8, .55, .4, .22, .12]
    d = [.20, .17, .12, .085, .06, .035, .02]
    m = modal([base * r * rng.uniform(.98, 1.02) for r in ra], d, a, .95, rng)
    m = m + .5 * np.roll(np.pad(m, (0, 0)), 0)
    second = np.zeros(n)
    put(second, modal([base * 1.31 * r for r in ra], [x * .6 for x in d], a, .5, rng), ns(.085 + .02 * i), .33)
    thud = np.sin(phase(62 + 80 * np.exp(-t / .02))) * env_ad(n, .002, .07)
    hit = sos(rng.normal(size=n), "bandpass", (300, 2600)) * env_ad(n, .0006, .008)
    pow_ = sos(rng.normal(size=n), "bandpass", (700, 4500)) * env_ad(n, .03, .1)
    y = .8 * pkn(m) + second * .5 + .75 * pkn(thud) + .4 * pkn(hit) + .1 * pkn(pow_)
    y = sos(y, "lowpass", 4200)
    return fade(verb(y, rng, .12, .4, 2200), .0008, .2)


@family("crunch", 4, lufs=-16, vol=.75, note="snow bank lets go")
def _(rng, i):
    n = ns([.75, .9, .8, 1.0][i])
    t = np.arange(n) / SR
    dens = np.zeros(n)
    k = [3, 4, 5, 6][i]
    ts = np.sort(rng.uniform(0, .32, k))
    ts[0] = 0.004
    for j, q in enumerate(ts):
        dens += (t > q) * np.exp(-np.maximum(t - q, 0) / rng.uniform(.03, .08)) * rng.uniform(.5, 1) * (1.2 if j == 0 else 1)
    dens += .12 * np.exp(-t / .3)
    squeak = grains(n, rng, 1500, 420, 1900, .002, .009, .8, dens, wrap=False)
    cry = grains(n, rng, 2600, 1700, 6000, .0005, .002, .8, dens, wrap=False)
    low = sos(rng.normal(size=n), "bandpass", (70, 330)) * np.convolve(dens, np.hanning(600) / 300, "same")
    fall = tvband(rng.normal(size=n), 1500 * 2 ** (-1.2 * t), .9) * np.interp(t, [0, .08, .3, n / SR], [0, .6, .5, 0])
    y = .9 * pkn(squeak) + .5 * pkn(cry) + .8 * pkn(low) + .24 * pkn(fall)
    return fade(sos(sat(y, 1.1), "lowpass", 7000), .001, .18)


@family("puff", 3, lufs=-18, vol=.8, note="the last ten per cent poofs away")
def _(rng, i):
    n = ns([.8, .9, 1.0][i])
    t = np.arange(n) / SR
    fc = seg([(0, 420), (.06, 1500), (.3, 1000), (1, 480)], n, .03) * [1, 1.15, .88][i]
    air = tvband(rng.normal(size=n), fc, .85) * env_ad(n, .035, .14)
    top = tvband(rng.normal(size=n), fc * 3.2, .6) * env_ad(n, .06, .18)
    low = np.sin(phase(95 + 90 * np.exp(-t / .05))) * env_ad(n, .012, .07)
    y = pkn(air) + .26 * pkn(top) + .30 * pkn(low)
    # a pinch of glitter, in key
    for q in range(9):
        f = hz(["D7", "F#7", "A7", "B6", "E7", "A6"][rng.integers(6)])
        put(y, modal([f, f * 2.76], [.10, .03], [1, .2], .4, rng), ns(rng.uniform(.05, .42)), rng.uniform(.012, .04))
    return fade(y, .004, .3)
