#!/usr/bin/env python3
"""Bakes the wordmark (enamel letters with snow lying on them) and the frost on the windscreen:  python tools/bake/ui.py   (needs numpy, scipy, pillow)"""
import os, numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage as nd
R = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))); OUT = R + '/unity/Assets/Resources/UI'; F = R + '/unity/Assets/Resources/Fonts/Display.ttf'; rng = np.random.default_rng(7)
def rgb(h): return np.array([h >> 16 & 255, h >> 8 & 255, h & 255], float) / 255
def noise(h, w, s, seed): r = np.random.default_rng(seed); g = r.random((int(h / s) + 3, int(w / s) + 3)); z = nd.zoom(g, s, order=3)[:h, :w]; return np.clip(z, 0, 1)
def over(dst, col, a): a = np.clip(a, 0, 1)[..., None]; c = col if np.ndim(col) == 3 else np.ones(dst.shape[:2] + (3,)) * col; na = a + dst[..., 3:] * (1 - a); dst[..., :3] = np.where(na > 1e-5, (c * a + dst[..., :3] * dst[..., 3:] * (1 - a)) / np.maximum(na, 1e-5), dst[..., :3]); dst[..., 3:] = na
def sm(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def word():
    S = 2; W, H = 1600 * S, 760 * S; M = Image.new('L', (W, H), 0); d = ImageDraw.Draw(M)
    def line(txt, size, y, track, lift):
        f = ImageFont.truetype(F, size * S); ws = [f.getlength(c) for c in txt]; tot = sum(ws) + track * S * (len(txt) - 1); x = (W - tot) / 2
        for c, w, l in zip(txt, ws, lift): d.text((x, (y + l) * S), c, font=f, fill=255, anchor='ls'); x += w + track * S
    line('TEN FOOT', 226, 262, 6, [6, 0, 3, 0, -2, 4, 0, 5]); line('DRIFTS', 356, 604, 3, [4, -3, 5, 0, -4, 6])
    m = np.asarray(M, float) / 255; yy = np.linspace(0, 1, H)[:, None] * np.ones((1, W)); xx = np.linspace(0, 1, W)[None] * np.ones((H, 1)); img = np.zeros((H, W, 4)); b = m > .5
    out = nd.distance_transform_edt(~b); outline = sm(-out, -15 * S, -13 * S)
    ext = b.copy();
    for k in range(1, 15 * S): ext |= np.roll(b, k, 0)
    eo = nd.distance_transform_edt(~ext); edge = sm(-eo, -11 * S, -9.6 * S); sh = nd.gaussian_filter(np.roll(edge, 14 * S, 0), 16 * S); over(img, rgb(0x0B1726), sh * .62)
    over(img, rgb(0x14262C), edge); over(img, rgb(0x8A3D12) * (.8 + .35 * noise(H, W, 90, 3))[..., None], nd.gaussian_filter(ext.astype(float), .8 * S))
    ins = nd.distance_transform_edt(b); n = noise(H, W, 26, 5) * .5 + noise(H, W, 9, 6) * .5; ty = np.where(yy < .39, yy / .39, (yy - .39) / .46); base = rgb(0xF6A63A)[None, None] * (1 - np.clip(ty, 0, 1))[..., None] + rgb(0xDB701B)[None, None] * np.clip(ty, 0, 1)[..., None]; base *= (.94 + .12 * n)[..., None]
    bev = nd.gaussian_filter(np.minimum(ins, 9 * S), 2.2 * S); gy, gx = np.gradient(bev); li = np.clip((-gy * .8 - gx * .35) * -1, -1, 1); base = np.clip(base * (1 + .34 * -np.clip(-li, -1, 1))[..., None], 0, 1)
    line_in = sm(ins, 12 * S, 13.4 * S) * (1 - sm(ins, 16 * S, 17.4 * S)); base = base * (1 - .72 * line_in[..., None]) + rgb(0xFFF0D2) * .72 * line_in[..., None]
    chips = (noise(H, W, 11, 11) > .90) & (ins < 11 * S) & (ins > 0); base = np.where(nd.gaussian_filter(chips.astype(float), 1.2 * S)[..., None] > .5, rgb(0x5A3A2A) * (.8 + .4 * n)[..., None], base); over(img, base, nd.gaussian_filter(m, .5 * S))
    # snow: everything that faces up holds some, more on wide tops
    dp = 13 * S; top = b & ~np.roll(b, dp, 0); lab, k = nd.label(top); w = np.zeros(k + 1); sl = nd.find_objects(lab)
    for i, s in enumerate(sl): w[i + 1] = s[1].stop - s[1].start
    wide = np.clip(w[lab] / (130 * S), 0, 1); core = nd.binary_erosion(top, iterations=2) & (wide > .16); hgt = np.zeros((H, W)); acc = np.zeros((H, W)); nz = noise(H, W, 64, 21)
    for up in range(0, 46 * S, 2): acc = np.maximum(acc, np.roll(core * (wide ** .7) * (.55 + .8 * nz) * 46 * S > up, -up, 0) * 1.0)
    acc = np.maximum(acc, core); snow = nd.gaussian_filter(acc, 6.5 * S); drip = noise(H, W, 30, 33); body = sm(snow, .40 + .08 * drip, .52 + .08 * drip)
    # the drift the bottom row is standing in
    u = np.linspace(0, 1, W); hl = 54 + 46 * np.sin(u * 7.4 + .6) + 24 * np.sin(u * 17 + 2) + 14 * np.sin(u * 31); env = np.clip(np.minimum(u, 1 - u) / .13, 0, 1) ** .8; dt = (640 - hl * env * .92 - 26 * env) * S; bot = (668 + 14 * np.sin(u * 5)) * S; Y = np.arange(H)[:, None]; dr = sm(Y - dt[None], -2 * S, 3 * S) * (1 - sm(Y, bot[None] - 40 * S * (1 - env[None] * .6), bot[None])) * sm(env[None], 0, .25)
    face = nd.gaussian_filter(np.roll(body, 9 * S, 0), 5 * S) * m * (1 - body); over(img, rgb(0x3A1A12), face * .5); face = nd.gaussian_filter(np.roll(dr, -10 * S, 0), 9 * S) * m * (1 - dr); over(img, rgb(0x274A78), face * .42)
    def lay(a, depth, seed):
        hh = nd.gaussian_filter(a, depth * S); gy, gx = np.gradient(hh); g = np.hypot(gx, gy) + 1e-6; k = np.clip(g * depth * S * 2.2, 0, 1); lit = np.clip(.5 + .5 * (gy * .82 + gx * .45) / g * k + (1 - k) * .30, 0, 1); lit = np.clip(lit + .05 * (noise(H, W, 7, seed) - .5), 0, 1); c = rgb(0x8FAED6) * (1 - lit)[..., None] + rgb(0xFFFDFA) * lit[..., None]; c = c * (1 - .12 * (1 - lit))[..., None] + rgb(0xFFD9C2) * .12 * ((1 - lit) * lit * 2)[..., None]; over(img, np.clip(c, 0, 1), a)
    over(img, rgb(0x14262C), (nd.gaussian_filter(body, 2.5 * S) * .55) * (1 - body)); lay(body, 7, 41); lay(dr, 16, 43); sp = (rng.random((H, W)) > .99984) & (nd.gaussian_filter((body + dr), 26 * S) > .05); over(img, rgb(0xFFFFFF), nd.gaussian_filter(sp.astype(float), 1.5 * S) * 14)
    im = Image.fromarray((np.clip(img, 0, 1) * 255).astype('uint8'), 'RGBA'); im = im.resize((W // S, H // S), Image.LANCZOS); bb = im.getchannel('A').point(lambda v: 255 if v > 6 else 0).getbbox(); im = im.crop(bb); w4, h4 = im.width // 4 * 4, im.height // 4 * 4; im = im.crop((0, 0, w4, h4)); im.save(OUT + '/wordmark.png'); print('wordmark', im.size)
def frost():
    W, H = 1024, 576; a = np.zeros((H, W)); im = Image.new('L', (W * 2, H * 2), 0); d = ImageDraw.Draw(im)
    def fern(x, y, ang, ln, w, dep):
        n = max(3, int(ln / 9)); 
        for i in range(n):
            t = i / n; x2 = x + np.cos(ang) * 9; y2 = y + np.sin(ang) * 9; c = int(255 * (1 - t) ** .6 * (.55 + .45 * (dep == 0))); d.line((x, y, x2, y2), fill=max(c, 40), width=max(1, int(w * (1 - t)))); x, y = x2, y2; ang += rng.normal(0, .045)
            if dep < 2 and i > 1 and i % (2 if dep else 2) == 0:
                for s in (-1, 1): fern(x, y, ang + s * (1.02 + rng.normal(0, .08)), ln * (1 - t) * (.36 + .16 * rng.random()), w * .5, dep + 1)
    for i in range(170):
        e = rng.random() * 2 * (W + H) * 2; W2, H2 = W * 2, H * 2
        if e < W2: x, y, an = e, 0, np.pi / 2
        elif e < W2 * 2: x, y, an = e - W2, H2, -np.pi / 2
        elif e < W2 * 2 + H2: x, y, an = 0, e - W2 * 2, 0
        else: x, y, an = W2, e - W2 * 2 - H2, np.pi
        cx = abs(x / W2 - .5) * 2; cy = abs(y / H2 - .5) * 2; fern(x, y, an + rng.normal(0, .42), (150 + 330 * rng.random()) * (.5 + .7 * cx * cy), 6, 0)
    f = np.asarray(im.resize((W, H), Image.LANCZOS), float) / 255; x = np.abs(np.linspace(-1, 1, W))[None]; y = np.abs(np.linspace(-1, 1, H))[:, None]; r = (x ** 3.2 + y ** 3.2) ** (1 / 3.2); n = noise(H, W, 40, 51) * .6 + noise(H, W, 13, 52) * .4; haze = sm(r + .22 * (n - .5), .66, 1.14); a = np.clip(haze * .72 + f * (.35 + .65 * sm(r, .45, .95)) * .95, 0, 1); c = rgb(0xBFD9EE)[None, None] * (1 - f)[..., None] + rgb(0xFFFFFF) * f[..., None]
    Image.fromarray((np.dstack([c, np.clip(a, 0, 1)]) * 255).astype('uint8'), 'RGBA').save(OUT + '/frost.png'); print('frost')
if __name__ == '__main__': os.makedirs(OUT, exist_ok=True); word(); frost()
