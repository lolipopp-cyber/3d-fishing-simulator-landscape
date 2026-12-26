"""Bakes the tiling cloud texture (R billows, G detail, B cirrus) and previews the sky shader on the CPU.
Plain Python: needs numpy and Pillow, not Blender. Run with --preview to draw Tools/Preview/sky.png."""
import os, sys
import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
N = 1024
R = np.random.RandomState(5)


def grid():
    y, x = np.mgrid[0:N, 0:N] / N
    return x, y


def perlin(f):
    x, y = grid()
    x, y = x * f, y * f
    a = R.rand(f, f) * 2 * np.pi
    gx, gy = np.cos(a), np.sin(a)
    i, j = np.floor(x).astype(int), np.floor(y).astype(int)
    u, v = x - i, y - j
    w = lambda t: t * t * t * (t * (t * 6 - 15) + 10)
    d = lambda di, dj: gx[(j + dj) % f, (i + di) % f] * (u - di) + gy[(j + dj) % f, (i + di) % f] * (v - dj)
    return (d(0, 0) * (1 - w(u)) + d(1, 0) * w(u)) * (1 - w(v)) + (d(0, 1) * (1 - w(u)) + d(1, 1) * w(u)) * w(v)


def fbm(f, o=6, g=.52):
    s, a = 0, 1
    for _ in range(o):
        s = s + perlin(f) * a
        a *= g
        f *= 2
    return s


def worley(f):
    x, y = grid()
    x, y = x * f, y * f
    p = R.rand(f, f, 2)
    i, j = np.floor(x).astype(int), np.floor(y).astype(int)
    best = np.full((N, N), 9.)
    for di in (-1, 0, 1):
        for dj in (-1, 0, 1):
            q = p[(j + dj) % f, (i + di) % f]
            best = np.minimum(best, (i + di + q[..., 0] - x) ** 2 + (j + dj + q[..., 1] - y) ** 2)
    return 1 - np.clip(np.sqrt(best), 0, 1)


def norm(a):
    lo, hi = np.percentile(a, (1, 99))
    return np.clip((a - lo) / (hi - lo), 0, 1)


def warp(a, dx, dy, k):
    y, x = np.mgrid[0:N, 0:N]
    return a[(y + (dy * k).astype(int)) % N, (x + (dx * k).astype(int)) % N]


out = os.path.join(ROOT, "Assets", "Textures", "Cloud_Mask.png")
if "--keep" not in sys.argv:
    bill = .55 * worley(7) + .28 * worley(15) + .17 * worley(31)
    shape = norm(norm(fbm(4)) * .62 + norm(bill) * .38)
    detail = norm(.5 * worley(18) + .3 * worley(37) + .2 * worley(70) + .5 * norm(fbm(12, 5)))
    cir = warp(norm(fbm(3, 7, .6)), norm(fbm(3, 3)) - .5, norm(fbm(3, 3)) - .5, 160)
    Image.fromarray((np.stack([shape, detail, cir], -1) * 255 + .5).astype(np.uint8)).save(out)

if "--preview" in sys.argv:
    tex = np.asarray(Image.open(out)).astype(float) / 255
    sm = lambda a, b, t: (lambda q: q * q * (3 - 2 * q))(np.clip((t - a) / (b - a), 0, 1))
    lerp = lambda a, b, t: a + (b - a) * t

    def samp(uv, c, lod=0):
        t = tex[..., c]
        for _ in range(int(lod)):
            t = (t[::2, ::2] + t[1::2, ::2] + t[::2, 1::2] + t[1::2, 1::2]) / 4
        n = t.shape[0]
        x, y = uv[..., 0] * n - .5, uv[..., 1] * n - .5
        i, j = np.floor(x).astype(int), np.floor(y).astype(int)
        u, v = x - i, y - j
        g = lambda a, b: t[(j + b) % n, (i + a) % n]
        return (g(0, 0) * (1 - u) + g(1, 0) * u) * (1 - v) + (g(0, 1) * (1 - u) + g(1, 1) * u) * v

    def sky(d, K):
        top, hor, glow, ga, cc, cs, sun, cover = [np.array(k, float) for k in K]
        sun = sun / np.linalg.norm(sun)
        up = np.maximum(d[..., 1:2], 0)
        c = lerp(hor, top, 1 - np.exp(-up * 4.2))
        c = lerp(c, top * .82, sm(.35, 1, up) * .55)
        mu = (d @ sun)[..., None]
        flat = lambda v: v / np.linalg.norm(v, axis=-1, keepdims=True)
        side = np.clip((flat(d[..., [0, 2]]) @ flat(sun[[0, 2]]))[..., None] * .5 + .5, 0, 1)
        c = c + glow * .055 / np.maximum(1.36 - 1.2 * mu, .02) ** 1.5
        c = lerp(c, c * .55 + glow * .62, np.exp(-up * 3) * side ** 2 * ga)
        c = c + glow * sm(.99958, .99972, mu) * 9
        uv = d[..., [0, 2]] / (np.maximum(d[..., 1:2], .012) + .11)
        a, b = uv * .15, uv * .43
        shape, detail, ahead = samp(a, 0)[..., None], samp(b, 1)[..., None], samp(a + sun[[0, 2]] * .016, 0, 1)[..., None]
        dens = shape - (1 - detail) * .22
        e = 1 - cover
        cov, thick = sm(e, e + .20, dens), sm(e + .08, e + .55, dens)
        lit = np.clip(.62 + (shape - ahead) * 4 + detail * .30 - thick * .62, 0, 1)
        cir = sm(.62, 1.05, samp(uv * np.array([.035, .11]), 2)[..., None]) * .34
        m = np.clip(mu, 0, 1)
        k = lerp(cs, cc, lit) + glow * (m ** 8 * .55 * (1 - thick) + m ** 64 * .6)
        w = np.clip(cov + cir * (1 - cov), 0, 1) * sm(.012, .16, d[..., 1:2]) * .94
        return lerp(c, lerp(cc, k, np.clip(cov * 2, 0, 1)), w)

    def aces(x):
        x = x * 1.19
        return np.clip(x * (2.51 * x + .03) / (x * (2.43 * x + .59) + .14), 0, 1)

    # same values as DayNight.Keys: top, horizon, glow, glow spread, cloud light, cloud shade, sun, cover
    KEYS = {
        "pagi": ((.060, .165, .40), (.62, .42, .30), (.95, .46, .18), .55, (.95, .70, .54), (.24, .26, .38), (.75, .16, .62), .56),
        "siang": ((.018, .105, .36), (.26, .46, .68), (.80, .76, .64), .06, (.98, .98, .98), (.30, .37, .48), (.2, .85, .5), .56),
        "senja": ((.050, .070, .22), (.66, .20, .075), (1.0, .27, .05), .85, (.95, .34, .16), (.15, .10, .19), (-.45, .06, .89), .58),
        "malam": ((.0022, .0050, .018), (.012, .023, .050), (.012, .018, .035), .0, (.026, .034, .056), (.005, .008, .018), (.1, -.5, .8), .48),
    }
    W, H = 600, 300
    rows = []
    for K in KEYS.values():
        yy, xx = np.mgrid[0:H, 0:W]
        d = np.stack([(xx - W / 2) / W * 1.9, (H * .93 - yy) / W * 1.9, np.ones((H, W))], -1)
        d /= np.linalg.norm(d, axis=-1, keepdims=True)
        rows.append((aces(sky(d, K)) ** (1 / 2.2) * 255).astype(np.uint8))
    Image.fromarray(np.vstack([np.hstack(rows[:2]), np.hstack(rows[2:])])).save(os.path.join(ROOT, "Tools", "Preview", "sky.png"))
