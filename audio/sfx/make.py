"""Render every sound effect: python make.py [name or prefix ...]

Writes unity/Assets/Resources/Audio/Sfx/<name>.ogg and audio/sfx/LIST.md.
Loudness: loops by whole-file K-weighted loudness, shots by their loudest 200 ms.
"""
import os
import subprocess
import sys
from concurrent.futures import ProcessPoolExecutor

for k in ("OMP_NUM_THREADS", "OPENBLAS_NUM_THREADS"):
    os.environ.setdefault(k, "1")

import numpy as np  # noqa: E402
import dsp  # noqa: E402
import truck, chimes, world  # noqa: E402,F401,E401

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
OUT = os.path.join(ROOT, "unity/Assets/Resources/Audio/Sfx")
CEIL = -1.0


def encode(x, path, q):
    ch = 1 if x.ndim == 1 else 2
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(dsp.SR), "-ac", str(ch), "-i", "-",
                    "-c:a", "libvorbis", "-q:a", str(q), "-map_metadata", "-1", path],
                   input=x.astype("<f4").tobytes(), check=True)


def decode(path, ch):
    r = subprocess.run(["ffmpeg", "-v", "error", "-i", path, "-f", "f32le", "-"], capture_output=True, check=True).stdout
    x = np.frombuffer(r, "<f4").astype(float)
    return x if ch == 1 else x.reshape(-1, 2)


def render(name):
    s = dsp.SOUNDS[name]
    x = np.asarray(s["fn"](dsp.rng_for(name)), float)
    assert np.all(np.isfinite(x)), name
    assert (x.ndim == 2) == s["stereo"], name
    x = x - x.mean(0)
    if not s["loop"]:
        x = dsp.fade(x, .0004, .01)
    target = s["lufs"] if s["lufs"] is not None else (-20 if s["loop"] else -16)
    ceil = CEIL - .25
    for _ in range(4):                                        # loudness and ceiling pull on each other
        x = x * dsp.db(target - dsp.lufs(x, s["loop"]))
        over = 20 * np.log10(np.max(np.abs(x)) + 1e-12) - ceil
        if over > 5:                                          # never squash more than 5 dB
            x = x * dsp.db(5 - over)
        x = dsp.limit(x, dsp.db(ceil), s["loop"])
        if over <= 0:
            break
    path = os.path.join(OUT, name + ".ogg")
    for _ in range(4):
        encode(x, path, s["q"])
        y = decode(path, x.ndim)
        p = 20 * np.log10(np.max(np.abs(y)) + 1e-12)
        if p <= CEIL:
            break
        x = x * dsp.db(CEIL - .1 - p)
    edge = ""
    if s["loop"]:                                             # what did the codec do to the joint?
        assert len(y) == len(x), (name, len(y), len(x))
        a, b = (x, y) if x.ndim == 1 else (x[:, 0], y[:, 0])
        e = np.roll(b - a, len(a) // 2)
        c = len(a) // 2
        edge = f"joint error {np.std(e[c - 300:c + 300]) / np.std(e):.2f}x step {abs(b[0] - b[-1]) / np.std(np.diff(b)):.2f}"
    return name, len(x) / dsp.SR, p, dsp.lufs(x, s["loop"]), os.path.getsize(path), edge


def write_list():
    rows = []
    total = 0
    for name, s in dsp.SOUNDS.items():
        path = os.path.join(OUT, name + ".ogg")
        if not os.path.exists(path):
            continue
        x = decode(path, 2 if s["stereo"] else 1)
        total += os.path.getsize(path)
        rows.append(f"| {name} | {len(x) / dsp.SR:.2f} | {'yes' if s['loop'] else 'no'} | {'stereo' if s['stereo'] else 'mono'} | "
                    f"{dsp.lufs(x, s['loop']):.0f} | {s['vol']:.2f} | {s['note']} |")
    with open(os.path.join(HERE, "LIST.md"), "w") as f:
        f.write("# Sound effects\n\nAll synthesised by the scripts in this folder (`make.py` renders, `check.py` verifies). "
                "Resources path: `Audio/Sfx/<name>`. 44.1 kHz ogg, true ceiling -1 dBFS. LUFS is whole-file for loops and the loudest 200 ms for shots. "
                "`mix` is a suggested starting volume. Almost everything pitched is in D major (pentatonic for the dings; ice_over is cold on purpose), so it sits on music in D or B minor.\n\n"
                f"{len(rows)} files, {total / 1e6:.2f} MB.\n\n"
                "| name | seconds | loop | channels | LUFS | mix | what |\n|---|---|---|---|---|---|---|\n" + "\n".join(rows) + "\n")
    print(len(rows), "files", round(total / 1e6, 2), "MB")


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    want = sys.argv[1:]
    names = [n for n in dsp.SOUNDS if not want or any(n == w or n.startswith(w + "_") or n.startswith(w) for w in want)]
    bad = 0
    with ProcessPoolExecutor(int(os.environ.get("JOBS", 5))) as ex:
        futs = {n: ex.submit(render, n) for n in names}
        for n, f in futs.items():
            try:
                r = f.result()
                print(f"{r[0]:16s} {r[1]:5.2f}s peak {r[2]:6.2f} lufs {r[3]:6.1f} {r[4] / 1000:6.1f} kB {r[5]}")
            except Exception as e:
                bad += 1
                print("FAILED", n, repr(e))
    write_list()
    sys.exit(bad > 0)
