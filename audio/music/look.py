"""Pictures of the sound: log-frequency spectrograms with the loudness curve, several cues on one sheet.

    look.py out.png name [name ...] [from=SEC to=SEC]
"""
import subprocess
import sys
from pathlib import Path
import matplotlib
matplotlib.use('Agg')
import matplotlib.pyplot as plt
import numpy as np
from scipy import signal
sys.path.insert(0, str(Path(__file__).parent))
from synth import SR, blocks_lufs

OUT = Path(__file__).resolve().parents[2] / 'unity/Assets/Resources/Audio/Music'


def load(name):
    raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', str(OUT / f'{name}.ogg'), '-f', 'f32le', '-'], capture_output=True).stdout
    return np.frombuffer(raw, np.float32).reshape(-1, 2).astype(float)


if __name__ == '__main__':
    dst = sys.argv[1]
    names = [a for a in sys.argv[2:] if '=' not in a]
    opt = dict(a.split('=') for a in sys.argv[2:] if '=' in a)
    fig, ax = plt.subplots(len(names), 1, figsize=(17, 3.9 * len(names)), squeeze=False)
    for a, nm in zip(ax[:, 0], names):
        y = sum(load(x) for x in nm.split('+'))
        t0 = float(opt.get('from', 0))
        y = y[int(t0 * SR):int(float(opt.get('to', 999)) * SR)]
        nf = 8192
        f, t, S = signal.stft(y.mean(1), SR, nperseg=nf, noverlap=nf - max(512, len(y) // 1700), window='hann')
        fl = np.geomspace(40, 14000, 420)
        D = 20 * np.log10(np.abs(S) + 1e-7)
        D = np.stack([np.interp(fl, f, D[:, i]) for i in range(D.shape[1])], 1)
        a.pcolormesh(t + t0, fl, D, vmin=-95, vmax=-22, cmap='magma', shading='auto', rasterized=True)
        a.set_yscale('log')
        a.set_yticks([55, 110, 220, 440, 880, 1760, 3520, 7040], ['55', '110', '220', '440', '880', '1k7', '3k5', '7k'])
        b = a.twinx()
        l = -.691 + 10 * np.log10(blocks_lufs(y) + 1e-9)
        b.plot(np.arange(len(l)) * .1 + .2 + t0, l, color='#7fe0ff', lw=1)
        b.set_ylim(-60, -5)
        a.set_title(nm, loc='left', fontsize=10)
        for k in range(int(t0 / (8 * 63000 / SR)), 20):
            x = k * 8 * 63000 / SR
            if t0 <= x < t0 + len(y) / SR:
                a.axvline(x, color='w', lw=.4, alpha=.5)
    plt.tight_layout()
    plt.savefig(dst, dpi=70)
