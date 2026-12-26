"""Synthesises the audio clips, the tiling water normal map, and URP smoothness masks."""
import bpy, os, wave, glob
import numpy as np

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
AUD = os.path.join(ROOT, "Assets", "Resources", "Audio")
TEX = os.path.join(ROOT, "Assets", "Textures")
os.makedirs(AUD, exist_ok=True)
SR = 44100
R = np.random.RandomState(12)


def band(n, lo, hi, tilt=0.0):
    """Loopable band-limited noise shaped in the frequency domain."""
    f = np.fft.rfftfreq(n, 1 / SR)
    m = np.zeros_like(f)
    k = (f >= lo) & (f <= hi)
    m[k] = (f[k] / max(lo, 1)) ** tilt
    m *= 1 / (1 + (f / hi) ** 8)
    x = np.fft.irfft(m * np.exp(2j * np.pi * R.rand(len(f))), n)
    return x / np.abs(x).max()


def save(name, x, peak=.8):
    x = np.asarray(x)
    x = x / np.abs(x).max() * peak
    with wave.open(os.path.join(AUD, name + ".wav"), "wb") as w:
        w.setnchannels(1 if x.ndim == 1 else 2)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((x * 32767).astype("<i2").tobytes())


T = lambda s: np.arange(int(s * SR)) / SR
env = lambda t, a, d: np.minimum(t / a, 1) * np.exp(-t / d)


def place(buf, x, at, g=1.0):
    i = int(at * SR)
    idx = (np.arange(len(x)) + i) % len(buf)
    buf[idx] += x * g


# waves lapping on the pier, stereo, seamless because every modulator completes whole cycles
D = 24
t = T(D)
chan = []
for c in range(2):
    swell = sum(a * np.clip(np.sin(2 * np.pi * k * t / D + p + c * .5), 0, 1) ** 2 for k, a, p in ((4, 1, 0), (5, .7, 2), (7, .5, 4)))
    s = band(len(t), 180, 5200, -.75) * (.18 + .55 * swell) + band(len(t), 45, 260, -.4) * (.35 + .3 * swell)
    s += band(len(t), 250, 900, -.5) * .10 * (1 + .6 * np.sin(2 * np.pi * 2 * t / D))      # wind
    for _ in range(26):                      # water slapping the hull
        q = T(.35)
        f = R.uniform(240, 520)
        place(s, np.sin(2 * np.pi * (f * q + 260 * q ** 2)) * env(q, .012, .055), R.uniform(0, D), R.uniform(.03, .10))
    chan.append(s)
save("ambience_sea", np.stack(chan, 1), .6)

# gulls
b = np.zeros(int(22 * SR))
for at in (1.2, 1.9, 2.5, 9.0, 9.7, 15.5, 16.0, 16.6, 17.3):
    d = R.uniform(.32, .55)
    q = T(d)
    p = q / d
    f = R.uniform(900, 1150) * (1 + .55 * np.sin(np.pi * p ** .6)) + 25 * np.sin(2 * np.pi * 32 * q)
    ph = 2 * np.pi * np.cumsum(f) / SR
    v = sum(np.sin(ph * h) / h ** 1.1 for h in (1, 2, 3, 4)) * np.sin(np.pi * p) ** .7 * (.8 + .2 * np.sin(2 * np.pi * 55 * q))
    g = R.uniform(.3, 1)
    for k in range(4):
        place(b, v, at + k * .11, g * .38 ** k)
save("ambience_gulls", b, .35)

# crickets and a distant owl for the night
D = 16
t = T(D)
n = np.zeros(len(t))
for f, rate, ph in ((4300, 2.5, 0), (4750, 2.0, .3), (3900, 3.0, .6)):
    ch = (np.sin(2 * np.pi * (rate * t + ph)) > .1) * np.clip(np.sin(2 * np.pi * 30 * t), 0, 1) ** 2
    n += np.sin(2 * np.pi * f * t) * ch * .3
for at in (4, 4.7, 12, 12.7):
    q = T(.5)
    place(n, np.sin(2 * np.pi * (370 * q - 30 * q ** 2)) * np.sin(np.pi * q / .5) ** 2, at, .35)
save("ambience_night", n + band(len(t), 100, 700, -.8) * .12, .32)


def click(f, d=.02):
    q = T(d)
    return (np.sin(2 * np.pi * f * q) + .6 * np.sin(2 * np.pi * f * 2.7 * q) + .5 * R.randn(len(q))) * np.exp(-q / (d * .16))


# reel handle turning: gear whirr with light pawl clicks
x = band(int(1.2 * SR), 300, 3200, -.5) * .22
t = T(1.2)
x *= 1 + .5 * np.sin(2 * np.pi * 5 * t)
for k in range(36):
    place(x, click(2600 + 300 * (k % 3)), k / 30, .30)
save("reel_loop", x, .5)
# drag slipping under load: fast ratchet
x = np.zeros(int(1.0 * SR))
for k in range(62):
    place(x, click(3300 + 250 * (k % 2), .016), k / 62, .8 + .2 * (k % 4 == 0))
save("drag_loop", x, .5)

t = T(.7)
w = band(len(t), 500, 6500, -.4) * np.exp(-((t - .24) / .10) ** 2)
line = np.zeros(int(1.7 * SR))
place(line, w, 0)
q = T(1.35)
line[int(.3 * SR):int(.3 * SR) + len(q)] += band(len(q), 1400, 5200, -.6) * .30 * np.exp(-q / .5) * (1 + .5 * np.sin(2 * np.pi * (55 * q - 14 * q ** 2)))
save("cast", line, .7)


def splash(d, lo, hi, bubbles, g):
    t = T(d)
    s = band(len(t), lo, hi, -.65) * env(t, .006, d * .20) + band(len(t), 60, 400, -.3) * env(t, .004, d * .09) * 1.1
    for _ in range(bubbles):
        q = T(.14)
        f = R.uniform(380, 1500)
        i = int(R.uniform(.03, d * .7) * SR)
        y = np.sin(2 * np.pi * (f * q + f * 2.2 * q ** 2)) * env(q, .004, .028) * R.uniform(.05, .22) * g
        m = min(len(y), len(s) - i)
        s[i:i + m] += y[:m]
    return s * np.minimum(1, (d - t) / .05)


save("splash_small", splash(.8, 500, 6500, 12, 1), .55)
save("splash_big", splash(2.0, 180, 7000, 42, 1), .85)
q = T(.32)
save("bite", np.sin(2 * np.pi * (240 * q + 620 * q ** 2)) * env(q, .006, .07) + .5 * splash(.32, 700, 4000, 4, 1), .8)
q = T(.6)
save("snap", band(len(q), 900, 9000, -.3) * np.exp(-q / .018) + .5 * np.sin(2 * np.pi * (1500 * q - 1000 * q ** 2)) * np.exp(-q / .08), .8)


def pluck(f, d=1.2):
    q = T(d)
    return sum(np.sin(2 * np.pi * f * h * q) * np.exp(-q * (3.2 + 2.2 * h)) / h ** 1.4 for h in (1, 2, 3, 4)) * np.minimum(q / .004, 1)


def tune(notes, d):
    b = np.zeros(int(d * SR))
    for at, f, g in notes:
        p = pluck(f)
        i = int(at * SR)
        m = min(len(p), len(b) - i)
        b[i:i + m] += p[:m] * g
    return b * np.minimum(1, (d - T(d)) / .1)


save("catch", tune([(0, 392, 1), (.12, 494, 1), (.24, 587, 1), (.38, 784, 1.2), (.38, 494, .6), (.62, 988, .8)], 2.0), .6)
save("lost", tune([(0, 392, 1), (.18, 330, 1), (.38, 262, 1.1)], 1.6), .5)
save("coin", tune([(0, 1175, .8), (.07, 1568, 1)], .9), .4)
q = T(.07)
save("click", np.sin(2 * np.pi * 620 * q) * env(q, .002, .014) + .15 * R.randn(len(q)) * np.exp(-q / .004), .4)


# ------------------------------------------------------------------ textures
def write_png(path, rgba):
    h, w = rgba.shape[:2]
    im = bpy.data.images.new(os.path.basename(path), w, h, alpha=True)
    im.colorspace_settings.name = "Non-Color"
    im.alpha_mode = "CHANNEL_PACKED"
    im.pixels.foreach_set(np.clip(rgba, 0, 1).astype(np.float32).ravel())
    im.filepath_raw = path
    im.file_format = "PNG"
    im.save()


N = 512
k = np.fft.fftfreq(N) * N
kx, ky = np.meshgrid(k, k)
km = np.hypot(kx, ky) + 1e-6
spec = km ** -2.1 * np.exp(-(3.5 / km) ** 2) * np.exp(-(km / 110) ** 2) * (.35 + (kx / km) ** 2)
h = np.real(np.fft.ifft2(spec * np.exp(2j * np.pi * R.rand(N, N))))
gx = np.real(np.fft.ifft2(1j * kx * np.fft.fft2(h)))
gy = np.real(np.fft.ifft2(1j * ky * np.fft.fft2(h)))
s = .42 / np.sqrt((gx ** 2 + gy ** 2).mean())
nrm = np.stack([-gx * s, -gy * s, np.ones_like(gx)], -1)
nrm /= np.linalg.norm(nrm, axis=-1, keepdims=True)
write_png(os.path.join(TEX, "Water_Normal.png"), np.concatenate([nrm * .5 + .5, np.ones((N, N, 1))], -1))

for f in glob.glob(os.path.join(TEX, "PBR", "*_Rough.jpg")):       # metallic = 0, alpha = smoothness
    im = bpy.data.images.load(f)
    im.colorspace_settings.name = "Non-Color"
    w, hh = im.size
    px = np.empty(w * hh * 4, np.float32)
    im.pixels.foreach_get(px)
    r = px.reshape(hh, w, 4)[..., 0]
    out = np.zeros((hh, w, 4), np.float32)
    out[..., 3] = 1 - r
    write_png(f.replace("_Rough.jpg", "_Mask.png"), out)
    os.remove(f)
print("MEDIA DONE", sorted(os.listdir(AUD)))
