"""Emulates NSToon + NSPixel on the preview passes. usage: post.py base out.png SCALE"""
import sys, json, numpy as np, OpenEXR, Imath
from PIL import Image
base, out, S = sys.argv[1], sys.argv[2], int(sys.argv[3]) if len(sys.argv) > 3 else 3
def rd(p):
    f = OpenEXR.InputFile(p); dw = f.header()['dataWindow']; w, h = dw.max.x + 1, dw.max.y + 1
    chs = sorted(f.header()['channels'].keys()); pick = lambda c: [k for k in chs if k.endswith('.' + c) or k == c][0]
    return np.stack([np.frombuffer(f.channel(pick(c), Imath.PixelType(Imath.PixelType.FLOAT)), np.float32).reshape(h, w) for c in 'RGB'], -1)
J = json.load(open(base + '.json'))
def hexlin(h):
    v = int(h, 16); c = np.array([((v >> 16) & 255) / 255, ((v >> 8) & 255) / 255, (v & 255) / 255])
    return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
alb = rd(base + '.albedo.exr'); emi = rd(base + '.emit.exr'); nb = rd(base + '.normal.exr'); z = rd(base + '.depth.exr')[..., 0]
sun = rd(base + '.light_sun.exr'); pts = rd(base + '.light_pts.exr')
H, W = z.shape; bg = z > 1e5
n = nb[..., [0, 2, 1]]   # Blender → Unity
sunc = hexlin(J['sun']); sunI = J['sunI']
# --- NSToon
k = sun.mean(-1) / max(1e-4, sunc.mean() * sunI)
band = np.where(k > .18, 1., np.where(k > .015, .55, 0.))
amb = hexlin(J['ground']) * .5 * (1 - (n[..., 1:2] * .5 + .5)) + hexlin(J['sky']) * .42 * (n[..., 1:2] * .5 + .5)
c = alb * (amb + sunc * sunI * band[..., None]) + alb * hexlin(J['shadow']) * (1 - band[..., None]) * .35
pl = pts.mean(-1, keepdims=True); hue = pts / np.maximum(pl, 1e-4)
pb = np.where(pl > .5, 1., np.where(pl > .2, .6, np.where(pl > .07, .28, 0.)))
up = np.clip(n[..., 1], 0, 1); wet = J['rain'] * np.clip((up - .7) / .25, 0, 1) if J['rain'] > 0 else np.zeros_like(up)
c *= (1 - wet * .35)[..., None]
c += alb * hue * pb * 1.2 + hue * (pl > .12) * .5 * wet[..., None]
c += emi
# --- NSPixel: outlines
def sh(a, dx, dy):
    return np.pad(a, [(1, 1), (1, 1)] + [(0, 0)] * (a.ndim - 2), mode='edge')[1 + dy:1 + dy + H, 1 + dx:1 + dx + W]
zz = np.where(bg, 1e3, z); dEdge = np.zeros_like(zz); nEdge = np.zeros_like(zz)
for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
    zn = sh(zz, dx, dy); nn = sh(n, dx, dy); dd = zn - zz; dEdge = np.maximum(dEdge, dd)
    cond = ((n - nn).sum(-1) > .02) & (dd > -.08); nEdge = np.maximum(nEdge, np.where(cond, 1 - (n * nn).sum(-1), 0))
lum0 = (c * [.3, .59, .11]).sum(-1)
ol = dEdge > .55
c = np.where(ol[..., None], c * (1 - .85) + (c * .22 + hexlin(J['shadow']) * .03) * .85, c)
c = np.where((~ol & (nEdge > .25))[..., None], c * np.where(lum0 < 1, 1.35, 1.1)[..., None], c)
# glow
yy, xx = np.mgrid[0:H, 0:W]; bayer = (np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) + .5) / 16; B = bayer[yy % 4, xx % 4]
g = np.zeros_like(c)
for j, (dx, dy) in enumerate([(2, 0), (-2, 0), (0, 2), (0, -2), (1, 1), (-1, 1), (1, -1), (-1, -1), (4, 0), (-4, 0), (0, 4), (0, -4)]):
    s = np.roll(np.roll(c, dy, 0), dx, 1); g += np.maximum(0, s - 1.2) * (.08 if j < 8 else .03)
c += np.floor(g * J['glow'] * 6 + .35) / 6
# fog (eye depth relative to the focus plane at 120)
fogc = hexlin(J['fog']); f = np.clip((zz - (120 + J['fogStart'] - 100)) / max(J['fogRange'], .01), 0, 1)
f = np.floor(f * 6 + .5) / 6; c = c * (1 - f[..., None]) + fogc * f[..., None]
c[bg] = fogc
# grade, roll-off, posterise
gr = hexlin(J['grade']); l = (c * [.3, .59, .11]).sum(-1, keepdims=True)
c = (l + (c - l) * J['sat']) * gr 
c = c / (1 + .16 * c) * 1.16
vq = np.stack([xx / (W - 1) * 2 - 1, yy / (H - 1) * 2 - 1], -1); vig = np.clip((vq ** 2).sum(-1) * .5 - .25, 0, 1)
c *= (1 - vig * .3)[..., None]
s = np.clip(c, 0, 1); s = np.where(s <= .0031308, s * 12.92, 1.055 * s ** (1 / 2.4) - .055)
L = J['levels']; s = s + (s * s * (3 - 2 * s) - s) * .3; s = np.floor(s * L + .5) / L
if J['rain'] > 0:
    rng = np.random.default_rng(3)
    for col in range(0, W + H, 3):
        if rng.random() < J['rain'] * .6:
            head = rng.integers(0, H); ln = rng.integers(5, 9)
            for t in range(ln):
                y = head + t; x = col - int(y * .3)
                if 0 <= x < W and 0 <= y < H: s[y, x] = s[y, x] * .55 + np.clip(fogc ** (1 / 2.2) * 2 + .2, 0, 1) * .45
img = Image.fromarray((np.clip(s, 0, 1) * 255).astype(np.uint8))
img = img.resize((W * S, H * S), Image.NEAREST); img.save(out); print('saved', out, W, H)
