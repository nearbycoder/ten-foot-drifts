#!/usr/bin/env python3
"""Turns every baked model (TFM1) in unity/Assets/Resources/Models into the small form the game downloads (TFM2, read by Game/ModelPack.cs).
   tools/packmodels.py          pack what is not packed yet          tools/packmodels.py --check    only say what it would save
Needs numpy. Running it twice does nothing. models/build.sh writes TFM1 again for the models it bakes; the game reads both."""
import glob, gzip, os, struct, sys
import numpy as np
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'); CHECK = '--check' in sys.argv

def parts(b):
    at = 4; n, = struct.unpack_from('<i', b, at); at += 4
    for _ in range(n):
        l, = struct.unpack_from('<i', b, at); at += 4; name = b[at:at + l]; at += l; vc, ic = struct.unpack_from('<ii', b, at); at += 8; box = b[at:at + 24]; at += 24
        v = np.frombuffer(b, np.uint8, vc * 20, at).reshape(vc, 20); at += vc * 20; w = 2 if vc <= 65535 else 4; ix = np.frombuffer(b, '<u2' if w == 2 else '<u4', ic, at).astype(np.int64); at += ic * w; at = (at + 3) & ~3; yield name, box, v, ix

def pack(b):
    ps = list(parts(b)); o = [b'TFM2', struct.pack('<i', len(ps))]
    for name, box, v, ix in ps:
        if len(ix):
            used, first = np.unique(ix, return_index=True); order = used[np.argsort(first)]; to = np.zeros(len(v), np.int64); to[order] = np.arange(len(order)); ix = to[ix]; v = v[order]
        else: v = v[:0]
        vc = len(v); o += [struct.pack('<i', len(name)), name, struct.pack('<ii', vc, len(ix)), box]; pos = v[:, :8].copy().view('<u2') if vc else np.zeros((0, 4), '<u2')
        for c in range(4):
            d = np.diff(pos[:, c], prepend=np.uint16(0)).astype(np.int16).astype(np.int32); z = ((d << 1) ^ (d >> 15)) & 0xffff; o += [(z & 255).astype(np.uint8).tobytes(), (z >> 8).astype(np.uint8).tobytes()]
        for c in range(8, 20): o.append(np.diff(v[:, c], prepend=np.uint8(0)).tobytes())
        top = np.maximum.accumulate(np.concatenate([[-1], ix]))[:-1] + 1; z = top - ix; assert (z >= 0).all(); o += [((z >> s) & 255).astype(np.uint8).tobytes() for s in ((0, 8) if vc <= 65535 else (0, 8, 16, 24))]
    return b''.join(o)

a = c = k = 0
for f in sorted(glob.glob(os.path.join(ROOT, 'unity/Assets/Resources/Models/*.bytes'))):
    b = open(f, 'rb').read()
    if b[:4] != b'TFM1': continue
    p = pack(b); a += len(gzip.compress(b, 6)); c += len(gzip.compress(p, 6)); k += 1
    if not CHECK: open(f + '.tmp', 'wb').write(p); os.replace(f + '.tmp', f)
print(f'{k} models, {a / 1e6:.1f} MB to download before, {c / 1e6:.1f} MB after' + (' (check only)' if CHECK else ''))
