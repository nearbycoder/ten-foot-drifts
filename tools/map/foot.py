#!/usr/bin/env python3
"""Sizes of the finished models on the ground, for County.Foot:  tools/map/foot.py"""
import struct, glob, os
root = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../unity/Assets/Resources/Models")
for f in sorted(glob.glob(root + "/*.bytes")):
    name = os.path.basename(f)[:-6]
    if name.endswith("_far"): continue
    b = open(f, "rb").read()
    if b[:4] != b"TFM1": print(name, "?", b[:4]); continue
    n, i = struct.unpack_from("<i", b, 4)[0], 8; lo = [9e9] * 3; hi = [-9e9] * 3
    for _ in range(n):
        l = struct.unpack_from("<i", b, i)[0]; node = b[i + 4:i + 4 + l].decode(); i += 4 + l; v, t = struct.unpack_from("<ii", b, i); q = struct.unpack_from("<6f", b, i + 8); i += 32
        i += v * 20 + (t * 2 if v <= 65535 else t * 4); i = (i + 3) & ~3
        if node in ("snow", "leaf"): continue
        for k in range(3): lo[k] = min(lo[k], q[k]); hi[k] = max(hi[k], q[k] + q[k + 3])
    print(f"{name:18} x {lo[0]:6.2f}..{hi[0]:6.2f}  z {lo[2]:6.2f}..{hi[2]:6.2f}  y {lo[1]:5.2f}..{hi[1]:5.2f}")
