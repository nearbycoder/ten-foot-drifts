"""The Way Home: one eight-bar tune, a bridge, and the people who play it."""
import itertools
import numpy as np
from synth import N, Cue, bars, bass, cymbal_swell, drum, piano, pluck, rng_for, timp, SR, E

box = lambda m, d, v, var=0: bars(m, d, v, 'box', var)
glock = lambda m, d, v, var=0: bars(m, d, v, 'glock', var)
vibes = lambda m, d, v, var=0: bars(m, d, v, 'vibes', var)
celesta = lambda m, d, v, var=0: bars(m, d, v, 'celesta', var)
nylon = lambda m, d, v, var=0: pluck(m, d, v, 'nylon', var)
harp = lambda m, d, v, var=0: pluck(m, d, v, 'harp', var)
pizz = lambda m, d, v, var=0: pluck(m, d, v, 'pizz', var)


def tune(s, vel=.7, at=0, tr=0):
    """'F#4:2 A4:1 -:3 |' -> notes, in eighths. The phrase breathes: louder up the hill, softer coming home."""
    out, p = [], 0.0
    for tok in s.replace('|', ' ').split():
        n, d = tok.split(':')
        d = float(d)
        if n != '-':
            out.append([p, d, N(n) + tr, 0])
        p += d
    if out:
        ms = np.array([o[2] for o in out], float)
        lo, hi = ms.min(), max(ms.max(), ms.min() + 1)
        for o in out:
            strong = .05 if o[0] % 6 == 0 else (.02 if o[0] % 3 == 0 else -.05)
            o[3] = float(np.clip(vel * (.86 + .22 * (o[2] - lo) / (hi - lo)) + strong, .08, 1))
            o[0] += at
    return [tuple(o) for o in out]


# the tune: up the hill, and back down it
A = ('F#4:2 A4:1 D5:2 C#5:1 | B4:3 A4:2 G4:1 | F#4:2 A4:1 B4:2 A4:1 | E4:4 D4:1 E4:1 |'
     'F#4:2 A4:1 D5:2 E5:1 | F#5:3 D5:2 B4:1 | A4:2 F#4:1 G4:2 E4:1 | D4:6 |')
# with a few more footsteps in it
A2 = ('F#4:2 A4:1 D5:2 C#5:1 | B4:2 C#5:1 A4:2 G4:1 | F#4:2 A4:1 B4:1 C#5:1 A4:1 | E4:4 D4:1 E4:1 |'
      'F#4:1 G4:1 A4:1 D5:2 E5:1 | F#5:2 E5:1 D5:2 B4:1 | A4:2 F#4:1 G4:2 E4:1 | D4:6 |')
# the bridge: the view from the top
B = ('B4:2 D5:1 G5:3 | F#5:2 D5:1 A4:3 | G4:2 B4:1 E5:3 | E5:2 C#5:1 A4:3 |'
     'B4:2 D5:1 G5:2 F#5:1 | F#5:2 E5:1 D5:3 | E5:2 D5:1 B4:2 G4:1 | A4:5 -:1 |')
# first half of the tune only, as an echo
ECHO = '-:6 | -:6 | -:6 | A4:2 D5:1 E5:3 | -:6 | -:6 | -:6 | D5:2 A4:1 F#4:3 |'
TENOR = ('D4:6 | D4:3 B3:3 | A3:6 | D4:3 C#4:3 | D4:6 | F#4:3 D4:3 | F#4:3 C#4:3 | D4:2 E4:1 F#4:2 A4:1 |')
DESC = ('F#5:6 | G5:3 D5:3 | A5:6 | E5:2 F#5:1 G5:2 E5:1 | F#5:6 | A5:3 B5:3 | A5:3 G5:3 | F#5:6 |')
DESCB = ('D5:6 | A5:6 | B5:3 G5:3 | A5:3 G5:3 | B5:6 | A5:3 F#5:3 | G5:6 | G5:3 E5:3 |')
MINOR = {N('F#4') % 12: -1, N('C#4') % 12: -1, N('B4') % 12: -1}

QUAL = {'': [0, 4, 7], 'm': [0, 3, 7], '7': [0, 4, 7, 10], 'maj7': [0, 4, 7, 11], 'M7': [4, 7, 11], 'm7': [0, 3, 7, 10], 'add9': [0, 2, 4, 7],
        'sus4': [0, 5, 7], '7sus4': [0, 5, 7, 10], '69': [0, 4, 7, 9, 2], 'maj9': [4, 7, 11, 2], 'm9': [3, 7, 10, 2],
        '13': [4, 10, 2, 9], '9': [0, 4, 10, 2], 'dim7': [0, 3, 6, 9], '5': [0, 7], '6': [0, 4, 7, 9]}


def prog(s, at=0):
    """'D | G A | ...' one bar each, or two half-bars -> [(start8, len8, bass pc, [pcs])]"""
    out = []
    for i, bar in enumerate(x for x in s.split('|') if x.strip()):
        cs = bar.split()
        for j, c in enumerate(cs):
            c, _, bs = c.partition('/')
            k = 2 if len(c) > 1 and c[1] in '#b' else 1
            root = N(c[:k] + '4') % 12
            pcs = [(root + q) % 12 for q in QUAL[c[k:]]]
            out.append((at + i * 6 + j * 6 / len(cs), 6 / len(cs), N(bs + '4') % 12 if bs else root, pcs))
    return out


CH_A = 'Dadd9 | GM7 | D/F# | Asus4 A | Bm7 | GM7 | D/A A7 | Dadd9 |'
CH_A2 = 'D | G6 | Bm7 | A7sus4 A | Bm7 D/A | D/F# G | D/A A7 | D |'
CH_B = 'G | D/F# | Em7 | A | G | Bm | Em7 | A7sus4 A7 |'
CH_PASS = 'Bm | G | D/F# | Asus4 A | Bm | D/F# G | D/A A | Bm |'
CH_PASSB = 'G | D/F# | Em7 | F#m | G | Bm | Em7 | Asus4 A |'
CH_CITY = 'D69 | Gmaj9 | F#m7 Bm7 | Em7 A9 | Bm7 | Gmaj7 G#dim7 | F#m7 A9 | D69 |'
CH_CITY2 = 'D69 | Gmaj9 | F#m7 B9 | Em7 A9 | Bm7 | Gmaj7 G#dim7 | D/A A9 | D69 |'
CH_CITYB = 'G69 | D69/F# | Em7 | A9 | G69 | Bm7 | Em7 | A7sus4 A9 |'
CH_MIN = 'Dm | Dm | Gm7 | Gm7 | Bbmaj7 | Bbmaj7 | C | C | Dm | Dm | Bb | Bb | F/A | C | Dm | D5 |'


def near(pc, ref):
    d = (pc - ref) % 12
    return ref + (d if d < 6 else d - 12)


def voices(pr, nv, lo, hi):
    """Voice-leading by brute force: the smallest total movement wins, every voice becomes a line."""
    prev, rows = None, []
    for st, ln, bs, pcs in pr:
        pool = [m for m in range(lo, hi + 1) if m % 12 in pcs]
        best, bc = None, 1e9
        need = set(pcs[:4]) if nv >= len(pcs) else set()
        for c in itertools.combinations(pool, nv):
            gaps = np.diff(c)
            if (gaps < 2).any() or (gaps > 9).any() or gaps[0] < 3:
                continue
            iv = [y - x for i, x in enumerate(c) for y in c[i + 1:]]
            rub = 6 * sum(q in (13, 25) for q in iv) + 3 * sum(q == 1 for q in iv)      # no minor ninths in the furniture
            miss = rub + len(need - {x % 12 for x in c}) * 3 + (0 if len({x % 12 for x in c}) == min(nv, len(pcs)) else 2)
            cost = miss + (sum(abs(a - b) for a, b in zip(c, prev)) if prev else abs(np.mean(c) - (lo + hi) / 2) * 2) + .15 * abs(np.mean(c) - (lo + hi) / 2)
            if cost < bc:
                best, bc = c, cost
        if best is None:
            best = tuple(sorted(pool, key=lambda m: abs(m - (lo + hi) / 2))[:nv])
            best = tuple(sorted(best))
        rows.append((st, ln, best))
        prev = best
    out = []
    for v in range(nv):
        ns = []
        for st, ln, c in rows:
            if ns and ns[-1][2] == c[v] and abs(ns[-1][0] + ns[-1][1] - st) < .01 and ns[-1][1] < 18:
                ns[-1][1] += ln
            else:
                ns.append([st, ln, c[v]])
        out.append(ns)
    return out, rows


def pad(c, bus, timbre, pr, nv, lo, hi, vel=.5, bright=.35, swell=None, players=None):
    vs, _ = voices(pr, nv, lo, hi)
    for i, ns in enumerate(vs):
        f = swell or (lambda t: 1)
        c.sing(bus, timbre, [(a, b, m, float(np.clip(vel * f(a), .05, 1))) for a, b, m in ns], bright, players)


def arp(c, bus, inst, pr, lo, hi, pats, vel=.5, ring=.5, step=1, basslo=None, swell=None, seed=0):
    """Broken chords. A pattern is six characters: b = bass, 0-9 = chord note counted from the bottom, . = rest."""
    r = rng_for('arp', bus, seed)
    _, rows = voices(pr, 4, lo, hi)
    out = []
    for (st, ln, vs), (_, _, bs, _) in zip(rows, pr):
        p = pats[int(st // 6) % len(pats)]
        for k in range(int(ln / step)):
            e = st + k * step
            ch = p[int((e % 6) / step) % len(p)]
            if ch == '.':
                continue
            m = near(bs, basslo) if ch == 'b' else vs[min(int(ch), 3)] + (12 if int(ch) > 3 else 0)
            v = vel * (1.12 if e % 6 == 0 else 1.0 if e % 3 == 0 else .82) * r.uniform(.9, 1.08) * (swell(e) if swell else 1)
            out.append((e, 1.0 if ring else step, m, v))
    c.hit(bus, inst, out, ring=ring)


def walk(c, bus, pr, ref=N('E2'), vel=.65, style='two', swell=None):
    out = []
    r = rng_for('walk', bus)
    for i, (st, ln, bs, pcs) in enumerate(pr):
        m = near(bs, ref + 2)
        if m < N('D2'):
            m += 12
        nx = near(pr[(i + 1) % len(pr)][2], ref + 2)
        fifth = m + 7 if (bs + 7) % 12 in pcs and m + 7 <= N('D3') else (m - 5 if (bs + 7) % 12 in pcs and m - 5 >= N('D2') else m)
        f = swell(st) if swell else 1
        if style == 'long' or ln <= 3:
            out.append((st, ln * .95, m, vel * f))
        elif style == 'two':
            out += [(st, 2.8, m, vel * f), (st + 3, 2.4, fifth, vel * .82 * f)]
            if i % 4 == 3:
                out.append((st + 5, .9, nx + (2 if nx < fifth else -2) if nx != fifth else nx, vel * .6 * f))
        elif style == 'walk':
            third = m + ((4 if (bs + 4) % 12 in pcs else 3))
            out += [(st, 1.9, m, vel * f), (st + 2, .9, third, vel * .6 * f), (st + 3, 1.9, fifth, vel * .85 * f),
                    (st + 5, .9, nx + (1 if r.random() < .5 else -1), vel * .62 * f)]
        elif style == 'jig':
            out += [(st, 1.7, m, vel * f), (st + 2, .8, m, vel * .55 * f), (st + 3, 1.7, fifth, vel * .85 * f)]
    c.hit(bus, bass, out, human=.005)


def under(notes, pr, gap=3, vel=.8, reach=9):
    """A second voice that only ever stands on the chord: the nearest chord note at least `gap` below."""
    out = []
    for a, b, m, v in notes:
        pcs = next((q[3] for q in pr if q[0] - .3 <= a < q[0] + q[1] - .3), None) or [m % 12]
        k = next((x for x in range(m - gap, m - 13, -1) if x % 12 in pcs), m - 12)
        out.append((a, b, k, v * vel))
    return out


def minor(notes):
    return [(a, b, m + MINOR.get(m % 12, 0), v) for a, b, m, v in notes]


def slow(notes, k=2, at=0):
    return [((a - at) * k + at, b * k, m, v) for a, b, m, v in notes]


def up(notes, tr=12, vel=1.0):
    return [(a, b, m + tr, v * vel) for a, b, m, v in notes]


def brushes(c, bus, b0, nb, vel=.6, fill=True, kick=True):
    r = rng_for('br', bus, b0)
    sw, tp, kk = [], [], []
    for b in range(b0, b0 + nb):
        t = b * 6
        sw += [(t, vel * .8), (t + 3, vel)]
        tp += [(t + 3, vel * .62)]
        if r.random() < .55:
            tp.append((t + 2, vel * .28))
        if r.random() < .6:
            tp.append((t + 5, vel * .34))
        if fill and b % 8 == 7:
            tp += [(t + 4, vel * .4), (t + 4.5, vel * .3), (t + 5, vel * .5), (t + 5.5, vel * .36)]
        if kick:
            kk.append((t, vel * .62))
            if b % 2:
                kk.append((t + 5, vel * .4))
    c.perc(bus, 'swish', sw)
    c.perc(bus, 'tap', tp)
    if kick:
        c.perc(bus, 'kick', kk)


def dbl(c, bus, inst, notes, vel=.5, ring=1.5):
    c.hit(bus, inst, [(a, b, m, v * vel / .7) for a, b, m, v in notes], ring=ring)


AABA = CH_A + CH_A2 + CH_B + CH_A


# ================================================================ regions. a bus is '<instrument>_<layer>'

def village():
    """Rose dawn. Kitchen piano, a guitar on the step, a clarinet across the green."""
    c = Cue(32, rt=1.9, bright=.5, seed=11, size=.8)
    p = prog(AABA)
    arp(c, 'guitar_a', nylon, p, N('A3'), N('F#5'), ['b12321', 'b13231', 'b12312', 'b.1232'], .50, .75, basslo=N('E3'))
    pad(c, 'strings_a', 'strings', p, 3, N('A3'), N('E5'), .40, .2, players=5)
    c.hit('piano_a', piano, [(a, min(5.5, ln * .95), near(b, N('D3')), .30) for a, ln, b, _ in p] +
          [(a + 3, 3, near(b, N('D3')) + (7 if (b + 7) % 12 in q else 12), .20) for a, ln, b, q in p if a % 12 == 6 and ln == 6], ring=.8)
    c.hit('box_a', box, tune('-:3 D6:1 A5:1 F#5:1', .4, 7 * 6) + tune('-:3 E6:1 C#6:1 A5:1', .36, 23 * 6) + tune('-:3 F#6:1 D6:2', .34, 31 * 6), ring=2)
    # b: the tune
    a1, br, a3 = tune(A, .62), tune(B, .60, 16 * 6), tune(A, .66, 24 * 6)
    c.hit('piano_b', piano, a1 + br + a3 + tune(ECHO, .4, 48), ring=.45)
    c.hit('piano_b', piano, [(a, b, m, v * .5) for a, b, m, v in under(br, p, 6) if a % 3 == 0 and b <= 3] +
          [(a, b, m, v * .5) for a, b, m, v in under(a3, p, 6) if a % 3 == 0], ring=.3)
    c.sing('reed_b', 'reed', tune('D5:3 A4:3 | B4:2 C#5:1 D5:3 | -:3 A4:1 B4:1 C#5:1 | E5:4 -:2 | D5:3 A4:3 | B4:3 D5:2 G4:1 | F#4:3 G4:2 E4:1 | F#4:5 -:1', .55, 48), .45)
    walk(c, 'bass_b', p, vel=.6)
    # c: the whole village
    c.sing('strings_c', 'strings', tune(DESC, .5, 0) + tune(DESC, .55, 24 * 6), .4)
    c.sing('strings_c', 'strings', tune(TENOR, .5, 0) + tune(TENOR, .5, 48) + tune(TENOR, .55, 24 * 6), .35)
    c.sing('strings_c', 'strings', tune(A2, .55, 48) + tune(DESCB, .5, 96), .45)
    pad(c, 'accordion_c', 'accordion', p, 3, N('F#3'), N('B4'), .42, .35)
    brushes(c, 'perc_c', 0, 32, .55)
    dbl(c, 'glock_c', glock, up(tune(A, .5, 24 * 6)), .42)
    lv = {'a': {'guitar_a': (-22, -11), 'strings_a': (-27, -7), 'piano_a': (-26, -9), 'box_a': (-30, -5)},
          'b': {'piano_b': (-20, -10), 'reed_b': (-22.5, -8), 'bass_b': (-24.5, -20)},
          'c': {'strings_c': (-22, -8), 'accordion_c': (-27, -11), 'perc_c': (-29, -12), 'glock_c': (-31, -6)}}
    return c, lv


def lake():
    """Pale gold and mist: skaters. Harp and vibraphone hang in a big room, a music box has the tune."""
    c = Cue(32, rt=3.4, bright=.6, seed=22, size=1.4)
    ca = 'Dadd9 | G/D | D | Asus4/D A/D | Bm7 | GM7 | D/A A7 | Dadd9 |'
    p = prog(ca + ca + CH_B + ca)
    arp(c, 'harp_a', harp, p, N('D4'), N('A5'), ['b.1.3.', 'b.2.4.', '..1.3.', 'b.3.5.'], .46, 2.2, basslo=N('D3'))
    c.hit('vibes_a', vibes, [(a + (2 if i % 2 else 3), 3.4 if i % 2 else 2.6, 60 + (pc - 60) % 12 + 12, .36) for i, (a, l, b, pcs) in enumerate(p) if a % 6 == 0 for pc in (pcs[-2:] if l == 6 else pcs[-1:])], ring=.15)
    pad(c, 'strings_a', 'strings', p, 3, N('D4'), N('A5'), .36, .12, swell=lambda t: .8 + .35 * np.sin(np.pi * (t % 24) / 24))
    # b
    a1 = up(tune(A, .6), 12)
    c.hit('box_b', box, a1 + up(tune(A, .6, 144), 12), ring=2.2)
    c.hit('box_b', box, [(a, 2, m, .36) for a, b, m, v in under(up(a1 + up(tune(A, .6, 144), 12), -12), p, 3) if a % 6 == 0 and b >= 2], ring=2)
    c.sing('cello_b', 'cello', tune('D3:5 E3:1 | G3:3 B3:3 | A3:5 F#3:1 | E3:4 -:2 | D3:2 F#3:1 B3:2 C#4:1 | D4:3 B3:2 G3:1 | F#3:3 E3:3 | D3:5 -:1', .6, 48) + tune(B, .66, 96, -12), .5)
    c.sing('flute_b', 'flute', tune('-:3 F#5:1 E5:1 D5:1 | D5:5 -:1 | -:3 A5:1 F#5:1 D5:1 | E5:5 -:1 | -:3 A5:1 B5:1 C#6:1 | D6:3 B5:2 G5:1 | F#5:3 E5:2 C#5:1 | D5:5 -:1', .5, 48), .4)
    walk(c, 'bass_b', p, vel=.5, style='long')
    # c: the skating waltz
    _, rows = voices(p, 3, N('D4'), N('D5'))
    r = []
    for (a, ln, vs), (_, _, bs, _) in zip(rows, p):
        r.append((a, 1, near(bs, N('F3')), .66))
        for k in ((1, 2, 4, 5) if ln == 6 else (1, 2)):
            r += [(a + k, .8, m, .40 if k % 3 == 1 else .33) for m in vs]
    c.hit('pizz_c', pizz, r, ring=.3)
    c.sing('strings_c', 'strings', tune(A, .58, 0, 12) + tune(DESC, .5, 48) + up(tune(B, .56, 96), 0) + tune(A2, .62, 144, 12), .4)
    c.sing('strings_c', 'strings', tune(TENOR, .5, 0, 0) + tune(TENOR, .5, 48) + under(tune(B, .6, 96), p, 6) + tune(TENOR, .55, 144), .35)
    c.sing('horn_c', 'horn', tune('A3:6 | B3:6 | A3:6 | D4:3 C#4:3 | D4:6 | B3:6 | A3:6 | A3:5 -:1', .45, 0) + tune('D4:6 | A3:6 | B3:6 | C#4:6 | D4:6 | D4:6 | B3:6 | D4:3 C#4:2 -:1', .45, 96), .3, players=2)
    c.perc('sleigh_c', 'sleigh', [(b * 6 + k, v) for b in range(32) if b % 16 >= 8 or b > 23 for k, v in ((0, .55), (3, .38))])
    c.hit('glock_c', glock, [(b * 6 + k, 1, N(n), .4) for b in range(3, 32, 4) for k, n in ((3, 'A6'), (4, 'E6'), (5, 'C#6'))] , ring=2)
    lv = {'a': {'harp_a': (-22, -7), 'vibes_a': (-27, -5), 'strings_a': (-25, -5)},
          'b': {'box_b': (-21, -7), 'cello_b': (-21, -8), 'flute_b': (-24, -6), 'bass_b': (-26, -18)},
          'c': {'strings_c': (-20.5, -7), 'pizz_c': (-24, -9), 'horn_c': (-27, -7), 'sleigh_c': (-37, -8), 'glock_c': (-32, -5)}}
    return c, lv


def pas():
    """Low hard light, long blue shadows, a long climb. Strings dig in; a horn calls across the valley."""
    c = Cue(32, rt=2.6, bright=.45, seed=33, size=1.2)
    p = prog(CH_PASS + CH_PASS + CH_PASSB + CH_A2)
    ost = []
    pats = [(0, 7, 12, 0, 12, 7), (0, 7, 12, 7, 0, 7)]
    for a, ln, bs, pcs in p:
        root = near(bs, N('A2'))
        th = 12 + (3 if (bs + 3) % 12 in pcs else 4)
        q = [x if x != 7 or (bs + 7) % 12 in pcs else 8 for x in pats[int(a // 6) % 2]]
        for k in range(int(ln)):
            ost.append((a + k, .72, root + (q[k % 6] if not (k == 4 and a % 12 == 6) else th), .62 if k % 3 == 0 else .42))
    c.sing('strings_spic_a', 'spic', ost, .4)
    pad(c, 'strings_a', 'strings', p, 3, N('F#3'), N('D5'), .36, .18, swell=lambda t: .75 + .4 * (t % 48) / 48)
    c.hit('piano_a', piano, [(a, 5, near(b, N('G2')), .46) for a, l, b, _ in p if a % 12 == 0] + [(a, 5, near(b, N('G2')) + 12, .36) for a, l, b, _ in p if a % 12 == 0] +
          [(a + 4, 2, near(b, N('F#5')), .24) for a, l, b, _ in p if a % 12 == 6], ring=1.2)
    # b
    c.sing('horn_b', 'horn', tune(A, .68) + tune(A, .74, 144), .5)
    c.sing('horn_b', 'horn', under(tune(A, .6, 144), p, 3, .85), .4, players=2)
    c.sing('fiddle_b', 'fiddle', tune('-:6 | -:6 | -:6 | -:3 E5:1 F#5:1 G5:1 | F#5:3 D5:3 | A4:3 D5:3 | E5:2 G4:1 A4:2 C#5:1 | B4:5 -:1', .55, 48) + tune(B, .68, 96), .5)
    arp(c, 'guitar_b', nylon, p, N('B3'), N('F#5'), ['b13213', 'b12321'], .52, .5, basslo=N('E3'))
    walk(c, 'bass_b', p, vel=.7, style='two')
    # c: boots
    tom = []
    for b in range(32):
        t = b * 6
        tom += [(t, .8), (t + 3, .55)] + ([(t + 5, .42)] if b % 2 else [(t + 2, .32)]) + ([(t + 4, .5), (t + 4.5, .4), (t + 5.5, .5)] if b % 8 == 7 else [])
    c.perc('perc_toms_c', 'tom', tom)
    c.perc('perc_toms_c', 'kick', [(b * 6, .8) for b in range(32)])
    c.perc('perc_c', 'tap', [(b * 6 + k, v) for b in range(32) for k, v in ((3, .5), (1, .2), (4, .25), (5, .3))])
    c.sing('strings_c', 'strings', up(tune(A, .6)) + tune(DESC, .55, 48) + up(tune(DESCB, .6, 96), 0) + up(tune(A2, .68, 144)), .5)
    c.sing('strings_c', 'strings', tune(TENOR, .55) + tune(A2, .6, 48) + under(tune(B, .75, 96), p, 3) + tune(A2, .66, 144), .45)
    pad(c, 'accordion_c', 'accordion', p, 3, N('F#3'), N('A4'), .5, .4)
    c.hit('timp_c', timp, [(b * 6, 2, N('B2') if b % 8 not in (3, 6) else N('A2'), .5) for b in range(0, 32) if b % 4 in (0, 3)], ring=1)
    lv = {'a': {'strings_spic_a': (-22, -10, 'strings'), 'strings_a': (-26, -7), 'piano_a': (-24, -8)},
          'b': {'horn_b': (-20.5, -7), 'fiddle_b': (-21.5, -8), 'guitar_b': (-26, -12), 'bass_b': (-24, -20)},
          'c': {'strings_c': (-20.5, -8), 'perc_toms_c': (-24, -9, 'perc'), 'perc_c': (-32, -12), 'accordion_c': (-27, -11), 'timp_c': (-26, -8)}}
    return c, lv


def city():
    """Violet dusk, sodium lamps, one bar still open under nine metres of snow."""
    c = Cue(32, rt=1.7, bright=.35, seed=44, size=.7)
    p = prog(CH_CITY + CH_CITY2 + CH_CITYB + CH_CITY)
    _, rows = voices(p, 4, N('E3'), N('C#5'))
    r = rng_for('city')
    comp = []
    for (a, ln, vs), i in zip(rows, range(999)):
        at = a + [0, 2, 0, 1][i % 4] if ln == 6 else a
        for j, m in enumerate(vs):
            comp.append((at + j * .06, ln - (at - a), m, .36))
        if ln == 6 and i % 2 == 0:
            comp += [(a + 5, .9, m, .24) for m in vs[1:]]
    c.hit('piano_a', piano, comp, ring=.25)
    c.hit('piano_a', piano, [(a, ln * .9, near(b, N('G2')), .30) for a, ln, b, _ in p], ring=.3)
    _, r2 = voices(p, 3, N('G4'), N('G5'))
    vb = []
    for i, (a, ln, vs) in enumerate(r2):
        if ln == 6:
            vb += [(a + 1.0, 4.5, vs[0], .36), (a + 2, 3.5, vs[1], .38), (a + 3, 3, vs[2], .42)] if i % 2 == 0 else [(a + 3, 3, vs[2], .38), (a + 4, 2, vs[1], .33), (a + 5, 1.5, vs[0], .3)]
        else:
            vb += [(a, 3, vs[1], .36), (a + 2, 1.5, vs[2], .3)]
    c.hit('vibes_a', vibes, vb, ring=.4)
    pad(c, 'accordion_a', 'accordion', p, 3, N('G3'), N('D5'), .34, .18, swell=lambda t: .8 + .3 * np.sin(np.pi * (t % 24) / 24))
    # b
    lay = lambda ns: [(a + (.12 if a % 3 == 0 else .22), b, m, v) for a, b, m, v in ns]
    c.sing('reed_b', 'reed', lay(tune(A, .62, 0)) + lay(tune('F#4:3 E4:2 D4:1 | D4:3 B3:3 | A3:2 C#4:1 D4:2 F#4:1 | G4:3 E4:2 C#4:1 | F#4:3 D4:3 | -:6 | -:3 C#4:1 E4:1 G4:1 | F#4:5 -:1', .5, 144)), .45)
    c.sing('reed_b', 'reed', lay(tune(B, .64, 96)), .5)
    dbl(c, 'vibes_b', vibes, tune(A2, .6, 48), .6, .5)
    c.hit('piano_b', piano, up(tune(A, .56, 144), 12) + up(tune(A, .4, 144), 0), ring=.5)
    walk(c, 'bass_b', p, vel=.66, style='walk')
    # c
    brushes(c, 'perc_c', 0, 32, .62)
    c.perc('perc_ride_c', 'ride', [(b * 6 + k, v) for b in range(32) for k, v in ((0, .5), (2, .28), (3, .45), (5, .3))])
    c.sing('strings_c', 'strings', tune('F#5:6 | F#5:3 D5:3 | E5:3 D5:3 | D5:3 C#5:3 | D5:6 | B4:3 D5:3 | C#5:3 B4:3 | A4:6 |', .5, 0) + tune('F#5:6 | A5:3 F#5:3 | E5:3 D#5:3 | D5:3 C#5:3 | D5:3 E5:3 | F#5:3 F5:3 | F#5:3 G5:3 | F#5:6 |', .55, 48) +
           tune('B4:6 | D5:6 | D5:6 | C#5:6 | D5:6 | F#5:3 A5:3 | G5:6 | G5:3 E5:3 |', .55, 96) + tune(A, .55, 144, 12), .4)
    pad(c, 'strings_low_c', 'strings', p, 3, N('E3'), N('A4'), .45, .25, players=5)
    c.sing('cello_c', 'cello', tune('A3:6 | B3:6 | C#4:3 D4:3 | B3:3 A3:3 | F#3:6 | G3:3 G#3:3 | A3:3 G3:3 | F#3:6 |', .5, 0) + tune('D4:2 E4:1 D4:3 | D4:3 A3:3 | B3:2 D4:1 G4:3 | E4:3 C#4:3 | D4:6 | D4:3 A3:3 | B3:6 | D4:3 C#4:3', .55, 96), .4)
    lv = {'a': {'piano_a': (-22.5, -10), 'vibes_a': (-25, -8), 'accordion_a': (-28, -10)},
          'b': {'reed_b': (-20.5, -8), 'vibes_b': (-23, -8), 'piano_b': (-21.5, -9), 'bass_b': (-22.5, -20)},
          'c': {'strings_c': (-22, -7), 'strings_low_c': (-25, -8), 'cello_c': (-25, -9), 'perc_c': (-26, -13), 'perc_ride_c': (-34, -12, 'perc')}}
    return c, lv


def station():
    """Night blizzard on Mount Dither. The tune has lost its sharps, and walks at half pace. Near the end it finds them."""
    c = Cue(32, rt=4.4, bright=.4, seed=55, size=1.6)
    p = prog(CH_MIN + 'Bbmaj7 | Bbmaj7 | Gm7 | Gm7 | Bbmaj7 | C | Asus4 | A | Dadd9 | G/D | D | Asus4/D A/D | Bm7 | D/F# G | D/A A7 | D5 |')
    rise = lambda t: .72 + .3 * np.sin(np.pi * (t % 48) / 48) + (.12 if t >= 144 else 0)
    c.wind('wind_a', 260, 1300, .10, 9, whistle=.7)
    pad(c, 'choir_a', 'choir', p, 3, N('A3'), N('E5'), .5, .25, swell=rise)
    c.sing('strings_a', 'strings', [(k * 24, 24, m, v) for k in range(8) for m, v in ((N('D2'), .42),)], .15, players=4)
    c.hit('piano_a', piano, [(k * 12 + d, 8, N(n), v) for k, (d, n, v) in enumerate([(3, 'D5', .34), (6, 'A5', .3), (3, 'F5', .32), (8, 'D6', .28), (3, 'A5', .34), (6, 'F5', .3), (3, 'E5', .32), (6, 'G5', .28),
          (3, 'D6', .32), (6, 'Bb5', .3), (3, 'D5', .34), (6, 'E6', .28), (3, 'F#5', .36), (6, 'A5', .32), (3, 'D6', .34), (6, 'F#6', .28)])], ring=3)
    # b
    m1 = slow(minor(tune(A, .66)))
    c.sing('cello_b', 'cello', up([(a, b * .98, m, v) for a, b, m, v in m1], -12), .5)
    c.sing('cello_b', 'cello', tune('D3:9 A3:3 | Bb3:9 A3:3 | D4:6 C4:6 | E4:6 C#4:5 -:1', .62, 96), .5)
    c.hit('box_b', box, up(tune(A, .52, 144), 12), ring=2.6)
    c.hit('box_b', box, [(a, 3, N(n), .34) for a, n in ((21, 'D6'), (22, 'A5'), (23, 'F5'), (45, 'E6'), (46, 'C6'), (47, 'G5'), (69, 'D6'), (70, 'Bb5'), (71, 'F5'), (93, 'A5'), (94, 'D6'))], ring=2.6)
    walk(c, 'bass_b', p, vel=.6, style='long')
    # c
    c.sing('strings_c', 'strings', m1 + tune('D5:12 | Bb4:12 | F5:6 E5:6 | D5:6 C#5:6', .62, 96) + tune(A, .74, 144, 12), .45)
    c.sing('strings_c', 'strings', tune('A4:12 | G4:12 | A4:12 | G4:12 | A4:12 | F4:12 | F4:6 E4:6 | D4:12', .55) + tune('F4:12 | G4:12 | D5:6 C5:6 | A4:12', .58, 96) + tune(A, .68, 144), .4)
    c.sing('horn_c', 'horn', tune('D3:12 | D3:12 | F3:12 | E3:12 | D3:6 A3:6 | Bb3:12 | A3:6 G3:6 | D3:12 | F3:12 | G3:12 | Bb3:6 C4:6 | E4:6 C#4:6', .5) + tune(TENOR, .62, 144), .4)
    c.hit('timp_c', timp, [(k * 12 + o, 3, N('D2') if k % 4 != 3 else N('A2'), v) for k in range(12) for o, v in ((0, .5), (9, .3))] + [(132 + k * .5, 1, N('A2'), .16 + .3 * (k / 24) ** 1.5) for k in range(24)] + [(144, 3, N('D2'), .75), (168, 3, N('D2'), .6)], ring=2)
    c.put('cym_c', c.pos(144) - 5.0 * SR, cymbal_swell(5.0, 4, .8, 3))
    c.perc('sleigh_c', 'sleigh', [(144 + b * 6 + k, v) for b in range(8) for k, v in ((0, .5), (3, .34))])
    lv = {'a': {'wind_a': (-31, -16), 'choir_a': (-22, -5), 'strings_a': (-26, -9), 'piano_a': (-25, -3)},
          'b': {'cello_b': (-20, -6), 'box_b': (-24.5, -5), 'bass_b': (-27, -18)},
          'c': {'strings_c': (-20, -6), 'horn_c': (-25, -6), 'timp_c': (-25, -7), 'cym_c': (-28, -8), 'sleigh_c': (-39, -8)}}
    return c, lv


# ================================================================ single pieces

def title():
    """One felt piano, one window, some wind."""
    c = Cue(32, rt=2.4, bright=.4, seed=66, size=1.0)
    c.wind('wind_a', 300, 1100, .09, 4, whistle=.5)
    a1, a3 = tune(A, .58), tune(A2, .62, 96)
    c.hit('piano_a', piano, a1 + a3 + tune('-:6 | -:3 F#5:1 E5:1 D5:1 | E5:4 -:2 | -:6 | -:6 | -:3 A5:1 F#5:1 E5:1 | D5:4 -:2 | -:6', .42, 48) +
          tune('-:6 | -:6 | D5:3 C#5:3 | B4:3 A4:3 | B4:3 D5:2 G4:1 | F#4:3 E4:3 | D4:6 | -:6', .46, 144), ring=.8, human=.010)
    p = prog(CH_A + 'Bm7 | G | D/F# | A7sus4 | Bm7 | G | A7sus4 | D |' + CH_A2 + 'G | A/G | F#m7 | Bm7 | G | A7sus4 | Dadd9 | Dadd9 |')
    arp(c, 'piano_lh_a', piano, p, N('F#3'), N('D5'), ['b.1.2.', 'b.12.1', 'b.2.1.', 'b.1.2.'], .34, 1.0, basslo=N('E2'))
    return c, {'a': {'wind_a': (-37, -14), 'piano_a': (-20, -8), 'piano_lh_a': (-24.5, -8, 'piano')}}


def spring_a():
    """The same streets, with the windows open."""
    c = Cue(32, rt=1.6, bright=.75, seed=77, size=.8)
    p = prog(AABA)
    arp(c, 'guitar_a', nylon, p, N('D4'), N('A5'), ['b13232', 'b21323', 'b13213', 'b23121'], .54, .5, basslo=N('F#3'))
    _, rows = voices(p, 3, N('F#4'), N('F#5'))
    c.hit('pizz_a', pizz, [(a + k, .7, m, .36) for a, ln, vs in rows for k in ((2, 5) if ln == 6 else (2,)) for m in vs] + [(a, .9, near(b, N('F#3')), .5) for a, l, b, _ in p], ring=.2)
    c.sing('flute_a', 'flute', tune(A2, .58, 0, 12) + tune(B, .6, 96, 0), .5)
    c.sing('fiddle_a', 'fiddle', tune(A, .56, 48) + tune(A2, .58, 144), .4)
    c.sing('flute_a', 'flute', tune('-:6 | -:3 D6:1 B5:1 G5:1 | -:6 | E5:1 F#5:1 G5:1 A5:3 | -:6 | -:6 | -:6 | D6:2 A5:1 F#5:3', .42, 48) + tune(DESC, .42, 144), .4)
    c.sing('reed_a', 'reed', tune(TENOR, .5, 0) + under(tune(B, .6, 96), p) + tune(TENOR, .5, 144), .4)
    walk(c, 'bass_a', p, vel=.6)
    c.perc('perc_a', 'shaker', [(b * 6 + k, v) for b in range(32) for k, v in zip(range(6), (.6, .3, .42, .55, .3, .42))])
    c.hit('glock_a', glock, tune('-:3 F#6:1 A6:1 D7:1', .34, 42) + tune('-:3 E6:1 A6:1 C#7:1', .34, 138), ring=2)
    pad(c, 'strings_a', 'strings', p, 3, N('A3'), N('D5'), .36, .2, players=5)
    return c, {'a': {'guitar_a': (-22.5, -12), 'pizz_a': (-25, -11), 'flute_a': (-22, -8), 'fiddle_a': (-22, -9), 'reed_a': (-26, -9), 'bass_a': (-25, -20),
                     'perc_a': (-37, -14), 'glock_a': (-32, -6), 'strings_a': (-28, -8)}}


def depot():
    """The tune through the garage radio, a bit out of the way, waltzing with somebody."""
    c = Cue(32, rt=.7, bright=.3, seed=88, size=.35)
    p = prog(CH_A2 + CH_A2 + CH_B + CH_A2)
    _, rows = voices(p, 3, N('D4'), N('D5'))
    c.hit('guitar_a', nylon, [(a + k, .7, m, .42 if k % 3 == 1 else .34) for a, ln, vs in rows for k in ((1, 2, 4, 5) if ln == 6 else (1, 2)) for m in vs], ring=.1)
    walk(c, 'bass_a', p, vel=.7, style='jig')
    c.sing('accordion_a', 'accordion', tune(A, .62, 0) + tune(B, .62, 96) + tune(A2, .66, 144), .6)
    c.sing('accordion_a', 'accordion', under(tune(B, .6, 96), p) + under(tune(A2, .6, 144), p), .5)
    c.sing('fiddle_a', 'fiddle', tune(A2, .6, 48, 12) + tune(DESC, .42, 144), .5)
    c.sing('reed_a', 'reed', tune(TENOR, .5, 0) + tune(TENOR, .55, 48) + tune(TENOR, .5, 144), .4)
    brushes(c, 'perc_a', 0, 32, .6)
    return c, {'a': {'guitar_a': (-24, -14), 'bass_a': (-22, -18), 'accordion_a': (-20, -12), 'fiddle_a': (-22, -12), 'reed_a': (-25, -12), 'perc_a': (-29, -14)}}


def _tutti(c, b0, text, chords, v=.75, drums=True, tag='', low=True):
    """Everybody."""
    at = b0 * 6
    m, p = tune(text, v, at), prog(chords, at)
    nb = len(p) and int(round((p[-1][0] + p[-1][1] - at) / 6))
    c.sing('strings_mel' + tag, 'strings', up(m), .62, players=8)
    c.sing('strings_mel' + tag, 'strings', m, .6)
    c.sing('strings_mel' + tag, 'fiddle', up(m, 0, .8), .5, late=.012)
    c.sing('horn_x' + tag, 'horn', up(m, -12) if max(x[2] for x in m) >= N('G5') else m, .55, players=4)
    pad(c, 'strings_pad' + tag, 'strings', p, 4, N('D3'), N('B4'), v * .8, .4)
    pad(c, 'choir_x' + tag, 'choir', p, 3, N('A3'), N('F#5'), v * .8, .45)
    arp(c, 'harp_x' + tag, harp, p, N('D4'), N('A5'), ['b12345', 'b13254'], v * .8, 1.2, basslo=N('D3'))
    walk(c, 'bass_x' + tag, p, vel=v)
    c.sing('cello_low' + tag, 'cello', [(a, l, near(b, N('A2')), v * .8) for a, l, b, _ in p], .4)
    dbl(c, 'glock_x' + tag, glock, up(m), v * .55)
    if drums:
        c.hit('timp_x' + tag, timp, [(at + b * 6, 2, N('D3') if b % 8 not in (3, 6) else N('A2'), v * (.8 if b % 4 == 0 else .5)) for b in range(nb) if b % 2 == 0 or b % 8 in (3,)], ring=1)
        c.perc('perc_x' + tag, 'tom', [(at + b * 6 + k, v * q) for b in range(nb) for k, q in ((0, .8), (3, .5), (5, .35))])
        brushes(c, 'perc_br' + tag, b0, nb, v * .7)


TUTTI_LV = {'strings_mel': (-19, -8), 'horn_x': (-23, -8), 'strings_pad': (-23, -8), 'choir_x': (-26, -7), 'harp_x': (-26, -8), 'bass_x': (-24.5, -20),
            'cello_low': (-25, -10), 'glock_x': (-31, -6), 'timp_x': (-25, -9), 'perc_x': (-28, -10, 'perc'), 'perc_br': (-32, -12, 'perc'), 'cym': (-26, -8)}


def _chord(c, at, ln, v, big=True):
    """The last chord: D, spread over everyone."""
    for ms, bus, t, br in ((('D3', 'A3', 'F#4', 'D5'), 'strings_pad', 'strings', .5), (('A4', 'F#5', 'A5', 'D6'), 'strings_mel', 'strings', .5), (('D4', 'F#4', 'A4'), 'choir_x', 'choir', .5), (('D3', 'A3', 'D4'), 'horn_x', 'horn', .5), (('D2',), 'cello_low', 'cello', .4)):
        for m in ms:
            c.sing(bus, t, [(at, ln, N(m), v)], br)
    c.hit('bass_x', bass, [(at, 6, N('D2'), v)])
    if big:
        c.hit('timp_x', timp, [(at, 4, N('D2'), v), (at, 4, N('D3'), v * .7)], ring=2)
    c.hit('harp_x', harp, [(at + k * .16, 6, N(n), v * .8) for k, n in enumerate(('D3', 'A3', 'D4', 'F#4', 'A4', 'D5', 'F#5', 'A5', 'D6'))], ring=3)


def thaw():
    """Spring rolls outwards from the bandstand."""
    c = Cue(28, loop=False, tail=5.0, rt=2.8, bright=.75, seed=99, size=1.3)
    p0 = prog('G/D | A/D | G/D | A7sus4 A7 |')
    arp(c, 'harp_x', harp, p0, N('D4'), N('A5'), ['012345', '013245'], .6, 1.4, swell=lambda t: .7 + .02 * t)
    c.sing('flute_x', 'flute', tune('-:3 D6:1 E6:1 F#6:1 | E6:3 -:3 | -:3 B5:1 C#6:1 D6:1 | E6:2 D6:1 C#6:2 A5:1', .55), .5)
    pad(c, 'strings_pad', 'strings', p0, 4, N('A3'), N('F#5'), .5, .35, swell=lambda t: .55 + .026 * t)
    c.sing('horn_x', 'horn', tune('-:6 | -:6 | D4:3 G4:3 | A4:3 C#5:3', .6), .5)
    c.hit('timp_x', timp, [(18 + k * .5, 1, N('A2'), .12 + .5 * (k / 12) ** 1.6) for k in range(12)])
    c.put('cym', c.pos(24) - 3.4 * SR, cymbal_swell(3.4, 4.0, .9, 1))
    _tutti(c, 4, A, CH_A2, .72)
    c.sing('flute_x', 'flute', tune(DESC, .6, 24), .5)
    _tutti(c, 12, B, CH_B, .74)
    c.sing('flute_x', 'flute', tune(DESCB, .6, 72, 0), .5)
    c.put('cym', c.pos(120) - 3.0 * SR, cymbal_swell(3.0, 4.0, 1.0, 2))
    _tutti(c, 20, A2.replace('D4:6 |', 'D4:6 |'), CH_A2.replace('| D |', '| G/D |') if False else CH_A2, .88)
    c.sing('flute_x', 'flute', up(tune('F#5:6 | G5:3 D5:3 | A5:6 | E5:2 F#5:1 G5:2 E5:1 | F#5:6 | A5:3 B5:3 | A5:3 G5:3 | F#5:6', .62, 120), 0), .6)
    c.put('cym', c.pos(168) - 1.6 * SR, cymbal_swell(1.6, 4.5, 1.0, 4))
    _chord(c, 168, 13, .8)
    c.auto = [(0, 0), (28, 0), (28.6, 1.5), (45, 2)]
    lv = dict(TUTTI_LV, flute_x=(-24, -8))
    lv['harp_x'] = (-24, -8)
    return c, {'a': lv}


def ending():
    """The long drive home. One piano sets off; at every village somebody gets in."""
    c = Cue(96, loop=False, tail=13.0, rt=2.6, bright=.55, seed=123, size=1.2)
    # 1 the cab, alone
    c.hit('piano_mel', piano, tune(A, .50), ring=.8, human=.010)
    arp(c, 'piano_lh', piano, prog(CH_A), N('F#3'), N('D5'), ['b.1.2.', 'b.12.1'], .30, 1.0, basslo=N('E2'))
    # 2 village: guitar and clarinet
    arp(c, 'guitar_x', nylon, prog(CH_A2, 48), N('A3'), N('F#5'), ['b12321', 'b13231'], .50, .75, basslo=N('E3'))
    c.sing('reed_x', 'reed', tune(A2, .60, 48), .45)
    c.hit('piano_mel', piano, tune('D4:6 | G3:3 B3:3 | D4:6 | C#4:6 | D4:3 E4:3 | D4:6 | A3:3 C#4:3 | D4:6', .36, 48), ring=.8)
    # 3 lake: music box, harp, cello
    arp(c, 'harp_x', harp, prog(CH_B, 96), N('D4'), N('A5'), ['b.1.3.', 'b.2.4.'], .5, 2, basslo=N('D3'))
    c.sing('cello_solo', 'cello', tune(B, .66, 96, -12), .5)
    c.hit('box_x', box, [(a, 2, m, .42) for a, b, m, v in up(tune(B, .5, 96)) if a % 3 == 0], ring=2.4)
    # 4 the skaters wave
    p = prog(CH_A, 144)
    _, rows = voices(p, 3, N('D4'), N('D5'))
    c.hit('pizz_x', pizz, [(a, 1, near(b, N('F3')), .62) for a, l, b, _ in p] + [(a + k, .8, m, .38) for a, ln, vs in rows for k in ((1, 2, 4, 5) if ln == 6 else (1, 2)) for m in vs], ring=.3)
    c.sing('flute_x', 'flute', tune(A, .58, 144, 12), .5)
    c.sing('strings_mel', 'strings', tune(TENOR, .42, 144), .3)
    c.hit('box_x', box, up(tune(A, .5, 144), 12), ring=2.2)
    walk(c, 'bass_x', prog(CH_A2, 48) + prog(CH_B, 96) + p, vel=.52)
    # 5 the pass: horns and boots
    p = prog(CH_PASS + CH_PASSB, 192)
    ost = []
    for a, ln, bs, pcs in p:
        r0 = near(bs, N('A2'))
        ost += [(a + k, .72, r0 + (0, 7, 12, 0, 12, 7)[k % 6], (.6 if k % 3 == 0 else .42)) for k in range(int(ln))]
    c.sing('strings_spic', 'spic', ost, .4)
    c.sing('horn_x', 'horn', tune(A, .62, 192), .5)
    pad(c, 'strings_pad', 'strings', p, 3, N('F#3'), N('D5'), .42, .3)
    c.perc('perc_x', 'tom', [(192 + b * 6 + k, v) for b in range(16) for k, v in ((0, .55), (3, .36), (5, .28))])
    c.sing('fiddle_x', 'fiddle', tune(B, .68, 240), .5)
    c.sing('fiddle_x', 'fiddle', under(tune(B, .7, 240), p), .45)
    arp(c, 'guitar_x', nylon, p, N('B3'), N('F#5'), ['b13213'], .52, .5, basslo=N('E3'))
    walk(c, 'bass_x', p, vel=.62)
    # 6 the city: the bar is open, everybody is outside it
    p = prog(CH_CITY, 288)
    _, rows = voices(p, 4, N('E3'), N('C#5'))
    c.hit('piano_lh', piano, [(a + j * .05, ln, m, .36) for a, ln, vs in rows for j, m in enumerate(vs)], ring=.3)
    dbl(c, 'vibes_x', vibes, tune(A, .6, 288), .55, .6)
    c.sing('reed_x', 'reed', tune('D5:3 A4:3 | B4:3 D5:3 | C#5:3 B4:3 | D5:3 C#5:3 | B4:3 D5:3 | F#5:3 F5:3 | E5:3 C#5:3 | D5:5 -:1', .52, 288), .4)
    walk(c, 'bass_x', p, vel=.6, style='walk')
    brushes(c, 'perc_br', 48, 8, .5)
    # 7 the mountain behind us, in the mirror
    p = prog('Dm | Gm7 | Bbmaj7 | C | Bb | C | Asus4 | A7 |', 336)
    pad(c, 'choir_x', 'choir', p, 3, N('A3'), N('F5'), .55, .3, swell=lambda t: .7 + .006 * (t - 336))
    c.sing('cello_solo', 'cello', minor(tune('F#4:2 A4:1 D5:2 C#5:1 | B4:3 A4:2 G4:1 | F#4:2 A4:1 B4:2 A4:1 | E4:5 -:1', .6, 336, -12)), .5)
    c.sing('strings_mel', 'strings', tune('D5:6 | E5:6 | D5:3 E5:3 | C#5:3 E5:3', .55, 360) + tune('F4:6 | G4:6 | A4:6 | G4:6', .5, 360), .45)
    c.hit('timp_x', timp, [(366 + k * .5, 1, N('A2'), .08 + .55 * (k / 36) ** 1.8) for k in range(36)])
    c.put('cym', c.pos(384) - 5.5 * SR, cymbal_swell(5.5, 4.5, .9, 5))
    # 8 home
    _tutti(c, 64, A, CH_A2, .76)
    c.hit('piano_mel', piano, up(tune(A, .6, 384), 12), ring=.6)
    c.sing('flute_x', 'flute', tune(DESC, .6, 384), .5)
    _tutti(c, 72, B, CH_B, .78)
    c.put('cym', c.pos(480) - 3.0 * SR, cymbal_swell(3.0, 4.5, 1.0, 6))
    _tutti(c, 80, A2, CH_A2, .90)
    c.sing('flute_x', 'flute', tune(DESC, .66, 480), .6)
    pad(c, 'accordion_x', 'accordion', prog(CH_A2 + CH_B + CH_A2, 384), 3, N('F#3'), N('B4'), .55, .4)
    c.perc('sleigh_x', 'sleigh', [(480 + b * 6 + k, v) for b in range(8) for k, v in ((0, .55), (3, .4))])
    # 9 the door, the kettle
    p = prog('G | A/G | F#m7 | Bm7 | G | D/F# | Em7 | A7sus4 A7 |', 528)
    c.hit('piano_mel', piano, tune('B4:2 D5:1 G5:3 | E5:2 C#5:1 A4:3 | A4:2 C#5:1 F#5:3 | D5:4 -:2 | B4:2 D5:1 G5:2 F#5:1 | F#5:2 E5:1 D5:3 | E5:3 D5:2 B4:1 | A4:6', .46, 528), ring=1)
    pad(c, 'strings_pad', 'strings', p, 4, N('D3'), N('B4'), .46, .25, swell=lambda t: 1 - .005 * (t - 528))
    c.sing('cello_solo', 'cello', tune('G3:3 D4:3 | C#4:6 | C#4:3 A3:3 | B3:5 -:1 | G3:3 B3:3 | A3:6 | G3:3 B3:3 | D4:3 C#4:3', .5, 528), .4)
    arp(c, 'guitar_x', nylon, p, N('A3'), N('F#5'), ['b12321', 'b13231'], .44, .9, basslo=N('E3'))
    walk(c, 'bass_x', p, vel=.5, style='long')
    # 10 the last light goes on
    for m, bus, t in (('D3', 'strings_pad', 'strings'), ('A3', 'strings_pad', 'strings'), ('F#4', 'strings_pad', 'strings'), ('D2', 'cello_solo', 'cello')):
        c.sing(bus, t, [(576, 50, N(m), .42)], .2)
    c.hit('bass_x', bass, [(576, 8, N('D2'), .34)])
    c.hit('piano_mel', piano, [(576 + k * .3, 12, N(n), .28) for k, n in enumerate(('D3', 'A3', 'D4', 'F#4'))], ring=3)
    last = [(0, 'F#5'), (2.1, 'A5'), (3.2, 'D6'), (5.4, 'C#6'), (6.8, 'B5'), (10.2, 'A5'), (12.8, 'G5'), (14.4, 'F#5'), (17.2, 'E5'), (21.0, 'D5')]
    c.hit('box_x', box, [(581 + a, 4, N(n), .50 - .008 * a) for a, n in last] + [(605.5, 6, N('D6'), .26)], ring=3)
    lv = dict(TUTTI_LV)
    c.auto = [(0, -5), (11, -4.5), (22, -4), (34, -2.5), (45, -.5), (57, .5), (67.5, 1), (69.5, -2.5), (79, -2.5), (88, -1), (91.4, .5), (113, .5), (114.3, 2), (125.5, 1.5), (127, -1), (137, -3), (150, -1)]
    lv.update({'piano_mel': (-22, -8, 'piano'), 'piano_lh': (-26, -8, 'piano'), 'guitar_x': (-25, -11), 'reed_x': (-23, -8), 'cello_solo': (-22.5, -8, 'cello'), 'box_x': (-25.5, -5),
               'pizz_x': (-26, -9), 'flute_x': (-24, -8), 'strings_spic': (-25, -10, 'strings'), 'fiddle_x': (-22.5, -8), 'vibes_x': (-23.5, -8), 'accordion_x': (-29, -11), 'sleigh_x': (-39, -8)})
    return c, {'a': lv}


def trailer():
    """Thirty-eight seconds. Hits at 12, 22 and 31."""
    # eighths -> seconds: a breath, 8 bars to 12 s, 7 bars to 22 s, 6 broadening bars to 31 s, then the end
    xs, ys = [-3, 0, 48, 90, 126, 174], [-.143, .5714, 12.0, 22.0, 31.0, 43.5]
    c = Cue(1, loop=False, tail=38.0 - 6 * E / SR, rt=2.8, bright=.65, seed=321, size=1.3, tmap=lambda e: np.interp(e, xs, ys) * SR)
    c.wind('wind_x', 300, 1100, .1, 7, whistle=.5)
    c.buses['wind_x'] *= np.interp(np.arange(c.n) / SR, [0, .4, 9, 13, 38], [0, 1, 1, 0, 0])[:, None]
    c.hit('piano_mel', piano, tune('F#4:2 A4:1 D5:2 C#5:1 | B4:3 A4:2 G4:1 | F#4:2 A4:1 B4:2 A4:1 | E4:4 D4:1 E4:1 | F#4:2 A4:1 D5:2 E5:1 | F#5:3 D5:2 B4:1 | A4:2 F#4:1 G4:2 E4:1 | A4:3 B4:1 C#5:1 E5:1', .56), ring=.7)
    arp(c, 'piano_lh', piano, prog('Dadd9 | Gmaj7 | D/F# | Asus4 A | Bm7 | D/F# G | D/A A7 | A7sus4 |'), N('F#3'), N('D5'), ['b.1.2.', 'b.12.1'], .32, 1.0, basslo=N('E2'))
    pad(c, 'strings_pad', 'strings', prog('Bm7 | D/F# G | D/A A7 | A7sus4 |', 24), 4, N('A3'), N('E5'), .5, .35, swell=lambda t: .4 + .028 * (t - 24))
    c.put('cym', c.pos(48) - 2.8 * SR, cymbal_swell(2.8, 3, .7, 1))
    boom = lambda t, v: c.put('perc_boom', t * SR - 40, drum('boom', v))
    boom(12, .8); boom(22, .9); boom(31, 1.0)
    # 12 s: the road opens
    p = prog('Bm | G | D/F# | Asus4 A | Bm | D/F# G | A7sus4 A |', 48)
    ost = [(a + k, .72, near(bs, N('A2')) + (0, 7, 12, 0, 12, 7)[k % 6], (.68 if k % 3 == 0 else .46)) for a, ln, bs, _ in p for k in range(int(ln))]
    c.sing('strings_spic', 'spic', ost, .5)
    c.sing('horn_x', 'horn', tune('F#4:2 A4:1 D5:2 C#5:1 | B4:3 A4:2 G4:1 | F#4:2 A4:1 B4:2 A4:1 | E4:4 D4:1 E4:1 | F#4:2 A4:1 D5:2 E5:1 | F#5:3 D5:2 B4:1 | A4:3 B4:2 C#5:1', .72, 48), .6)
    pad(c, 'strings_pad', 'strings', p, 4, N('F#3'), N('D5'), .55, .4)
    c.perc('perc_x', 'tom', [(48 + b * 6 + k, v) for b in range(7) for k, v in ((0, .75), (2, .3), (3, .55), (5, .42))] + [(84 + k * .5, .3 + .05 * k) for k in range(12)])
    walk(c, 'bass_x', p, vel=.7)
    c.hit('timp_x', timp, [(48, 3, N('B2'), .75), (60, 3, N('D3'), .5), (72, 3, N('B2'), .6)] + [(84 + k * .5, 1, N('A2'), .2 + .5 * (k / 12) ** 1.6) for k in range(12)], ring=1)
    c.sing('strings_mel', 'strings', tune('F#5:6 | G5:3 D5:3 | A5:6 | E5:6 | F#5:6 | A5:3 B5:3 | A5:2 B5:1 C#6:3', .55, 48), .5)
    c.put('cym', c.pos(90) - 2.4 * SR, cymbal_swell(2.4, 3.5, .9, 2))
    # 22 s: everything
    _tutti(c, 15, 'B4:2 D5:1 G5:3 | F#5:2 D5:1 A4:3 | G4:2 B4:1 E5:3 | E5:2 C#5:1 A4:3 | B4:2 D5:1 G5:2 F#5:1 | A5:3 B5:2 C#6:1', 'G | D/F# | Em7 | A | G | A7sus4 A7', .84)
    c.hit('timp_x', timp, [(90, 3, N('G2'), .9), (120, 1, N('A2'), .5)] + [(121 + k * .5, 1, N('A2'), .35 + .06 * k) for k in range(10)], ring=1)
    c.put('cym', c.pos(126) - 2.2 * SR, cymbal_swell(2.2, 5, 1.0, 3))
    # 31 s: home
    c.hit('timp_x', timp, [(126, 4, N('D2'), .95), (126, 4, N('D3'), .8)], ring=2)
    c.sing('strings_mel', 'strings', tune('D6:3 A5:3 | F#5:2 A5:1 D6:3', .88, 126) + tune('F#5:3 D5:3 | D5:2 E5:1 F#5:3', .8, 126), .6)
    c.sing('horn_x', 'horn', tune('F#4:2 A4:1 D5:2 C#5:1 | B4:2 C#5:1 D5:3', .8, 126), .6)
    pad(c, 'strings_pad', 'strings', prog('D | D/F#', 126), 4, N('D3'), N('B4'), .8, .5)
    pad(c, 'choir_x', 'choir', prog('D | D/F#', 126), 3, N('A3'), N('F#5'), .8, .5)
    c.hit('bass_x', bass, [(126, 5, N('D2'), .8), (132, 5, N('D2'), .7)])
    arp(c, 'harp_x', harp, prog('D | D/F#', 126), N('D4'), N('A5'), ['b12345'], .8, 1.4, basslo=N('D3'))
    c.hit('glock_x', glock, up(tune('F#4:2 A4:1 D5:2 C#5:1 | B4:2 C#5:1 D5:3', .8, 126), 24), ring=2)
    c.perc('perc_x', 'tom', [(126 + b * 6 + k, v) for b in range(2) for k, v in ((0, 1), (3, .7), (5, .5))] + [(138, 1)])
    c.hit('timp_x', timp, [(132, 3, N('G2'), .8), (138, 4, N('D2'), .95)], ring=2)
    _chord(c, 138, 11, .9)
    c.auto = [(0, -3.5), (8, -2.5), (11.9, -1.5), (12, 0), (21.9, .5), (22, 1), (28.5, 0), (30.6, -4.5), (30.97, -4.5), (31, 3), (34, 3.5), (38, 3)]
    c.hit('box_x', box, [(141 + a, 4, N(n), .5) for a, n in ((0, 'F#5'), (1, 'A5'), (2, 'D6'))], ring=2.5)
    lv = dict(TUTTI_LV)
    lv.update({'wind_x': (-34, -14), 'piano_mel': (-22, -8, 'piano'), 'piano_lh': (-26, -8, 'piano'), 'strings_spic': (-23, -10, 'strings'), 'perc_boom': (-22, -10, 'perc'), 'box_x': (-27, -5), 'perc_x': (-26, -10, 'perc'), 'horn_x': (-21.5, -8)})
    return c, {'a': lv}


ALL = dict(village=village, lake=lake, **{'pass': pas}, city=city, station=station, title=title, spring_a=spring_a, depot=depot, thaw=thaw, ending=ending, trailer=trailer)
