"""Verify the rendered files and draw contact sheets.

python check.py                 table of problems
python check.py out.png a b c   spectrogram sheet of the named sounds
"""
import os
import sys

import numpy as np
from scipy import signal

import make
from dsp import SOUNDS, SR, lufs

WANT = """engine_idle engine_low engine_mid engine_high turbo_whistle plough_soft plough_heavy scrape_road scrape_ice blower
rotary flame brine thump_1..3 clunk_1..3 crunch_1..4 puff_1..3 ding_1..8 lamp_on_1..4 site_open_1..3 coin_1..4 biscuit_1..3
buy bolt deny ui_hover ui_tap ui_open ui_close radio_on radio_off radio_static radio_talk_1..6 horn_1..2 whoosh heater_on
ice_crack_1..3 ice_over warm_up towed avalanche avalanche_far wind_calm wind_strong blizzard birds_spring water_stream
hot_spring city_hum train_whistle church_bell town_cheer dog_bark_1..2 cat_purr penguin skates_1..3 traffic_pass_1..3
thaw_rise machine_loop machine_stop stamp step_snow_1..4"""


def wanted():
    out = []
    for w in WANT.split():
        if ".." in w:
            p, r = w.rsplit("_", 1)
            a, b = r.split("..")
            out += [f"{p}_{i}" for i in range(int(a), int(b) + 1)]
        else:
            out.append(w)
    return out


def load(name):
    s = SOUNDS[name]
    return make.decode(os.path.join(make.OUT, name + ".ogg"), 2 if s["stereo"] else 1)


def bands(x):
    m = x if x.ndim == 1 else x.mean(1)
    f, p = signal.welch(m, SR, nperseg=min(8192, len(m)))
    tot = p.sum()
    e = [0, 120, 300, 1000, 3000, 6000, 22050]
    return [100 * p[(f >= a) & (f < b)].sum() / tot for a, b in zip(e, e[1:])]


def seam(x):
    """Loop joint against the rest of the file: worst high-passed 2 ms window near the joint, as a percentile and ratio."""
    m = x if x.ndim == 1 else x.mean(1)
    y = np.roll(m, len(m) // 2)
    h = signal.sosfiltfilt(signal.butter(2, 1500, "highpass", fs=SR, output="sos"), y)
    k = 88
    e = np.sqrt(np.convolve(h ** 2, np.ones(k) / k, "same"))
    c = len(m) // 2
    j = e[c - 100: c + 100].max()
    return j / np.median(e), 100 * np.mean(e < j)


def table():
    ok = True
    w = wanted()
    for n in w:
        if n not in SOUNDS or not os.path.exists(os.path.join(make.OUT, n + ".ogg")):
            print("MISSING", n)
            ok = False
    for n in SOUNDS:
        if n not in w:
            print("EXTRA", n)
    print(f"{'name':16s} {'sec':>5} {'peak':>6} {'lufs':>6} {'dc':>8}  <120 <300  <1k  <3k  <6k  up   seam")
    for n in w:
        x = load(n)
        s = SOUNDS[n]
        pk = 20 * np.log10(np.abs(x).max() + 1e-12)
        dc = np.abs(np.mean(x)) / (np.sqrt(np.mean(x ** 2)) + 1e-12)
        b = bands(x)
        fl = []
        extra = ""
        if s["loop"]:
            r, pc = seam(x)
            extra = f"x{r:.2f} p{pc:.0f}"
            if pc > 99.7 and r > 3:
                fl.append("SEAM?")
            if len(x) / SR < 3:
                fl.append("SHORT")
        else:
            a = np.abs(x[:3]).max()
            z = np.abs(x[-40:]).max()
            if a > .02 or z > .004:
                fl.append(f"EDGE {a:.3f} {z:.3f}")
        if pk > -0.99:
            fl.append("PEAK")
        if dc > .01:
            fl.append("DC")
        if fl:
            ok = False
        print(f"{n:16s} {len(x) / SR:5.2f} {pk:6.2f} {lufs(x, s['loop']):6.1f} {dc:8.5f} " + " ".join(f"{v:4.0f}" for v in b) + f"  {extra} {' '.join(fl)}")
    size = sum(os.path.getsize(os.path.join(make.OUT, n + ".ogg")) for n in w) / 1e6
    print(len(w), "wanted,", round(size, 2), "MB,", "ALL GOOD" if ok and size < 6 else "PROBLEMS")


def sheet(path, names):
    import matplotlib
    matplotlib.use("Agg")
    import matplotlib.pyplot as plt
    c = 4 if len(names) > 4 else len(names)
    r = int(np.ceil(len(names) / c))
    fig, ax = plt.subplots(r * 2, c, figsize=(4.6 * c, 3.5 * r), gridspec_kw=dict(height_ratios=[1, 3] * r), squeeze=False)
    for a in ax.flat:
        a.axis("off")
    for i, n in enumerate(names):
        x = load(n)
        m = x if x.ndim == 1 else x.mean(1)
        a, b = ax[(i // c) * 2][i % c], ax[(i // c) * 2 + 1][i % c]
        a.plot(np.arange(len(m)) / SR, m, lw=.3, color="k")
        a.set_ylim(-1, 1)
        a.set_xlim(0, len(m) / SR)
        a.set_title(n, fontsize=9, pad=2)
        N = 2048 if len(m) > SR // 2 else 512
        f, t, S = signal.spectrogram(m, SR, "hann", N, N - max(32, len(m) // 900), scaling="spectrum")
        S = 10 * np.log10(S + 1e-14)
        b.axis("on")
        b.pcolormesh(t, f[1:], S[1:], vmin=S.max() - 75, vmax=S.max(), cmap="magma", rasterized=True)
        b.set_yscale("log")
        b.set_ylim(40, 16000)
        b.tick_params(labelsize=6)
    fig.tight_layout(pad=.4)
    fig.savefig(path, dpi=75)


if __name__ == "__main__":
    if len(sys.argv) > 1:
        sheet(sys.argv[1], sys.argv[2:])
    else:
        table()
