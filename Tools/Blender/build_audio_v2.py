"""Extra clips for v2: engine, footsteps, cash register, scale, sonar, fuel. Plain Python with numpy."""
import os, wave
import numpy as np

AUD = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Resources", "Audio")
SR = 44100
R = np.random.RandomState(8)
T = lambda s: np.arange(int(s * SR)) / SR


def save(name, x, peak):
    x = x / np.abs(x).max() * peak
    with wave.open(os.path.join(AUD, name + ".wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype("<i2").tobytes())


def band(n, lo, hi, tilt=0.):
    f = np.fft.rfftfreq(n, 1 / SR)
    m = np.where((f >= lo) & (f <= hi), (np.maximum(f, 1) / lo) ** tilt, 0)
    x = np.fft.irfft(m * np.exp(2j * np.pi * R.rand(len(f))), n)
    return x / np.abs(x).max()


def put(b, x, at, g=1.):
    i = int(at * SR)
    m = min(len(x), len(b) - i)
    b[i:i + m] += x[:m] * g


# two-stroke idle: 2 s loop, every partial completes whole cycles so it is seamless; pitch follows throttle in game
t = T(2)
x = sum(np.sin(2 * np.pi * 27 * h * t + R.rand() * 6) / h ** .8 for h in range(1, 14))
fire = np.maximum(0, np.sin(2 * np.pi * 27 * t)) ** 5
x = x * .5 + fire * band(len(t), 90, 2600, -.7) * 2.4 + band(len(t), 300, 1800, -.5) * .35
save("engine_loop", np.tanh(x * .55), .7)
# water rushing past the hull
t = T(3)
save("wash_loop", band(len(t), 350, 7000, -.8) * (1 + .25 * np.sin(2 * np.pi * 2 * t / 3) + .15 * np.sin(2 * np.pi * 5 * t / 3)), .5)
for k in range(3):
    t = T(.22)
    f = 105 + 14 * k
    save(f"step_wood{k}", (np.sin(2 * np.pi * f * t) + .6 * np.sin(2 * np.pi * f * 2.3 * t)) * np.exp(-t / .035) + band(len(t), 400, 3500, -.6) * np.exp(-t / .014) * .8, .5)
    t = T(.26)
    save(f"step_stone{k}", band(len(t), 250 + 60 * k, 5200, -.7) * (np.exp(-t / .03) + .5 * np.exp(-((t - .09) / .035) ** 2)), .4)


def bell(f, d, bright=1.):
    q = T(d)
    return sum(np.sin(2 * np.pi * f * r * q) * np.exp(-q * dec) * a for r, a, dec in ((1, 1, 5), (2.76, .55 * bright, 8), (5.4, .3 * bright, 13), (8.9, .12 * bright, 20))) * np.minimum(q / .001, 1)


# cash register: drawer clunk, bell, then coins
b = np.zeros(int(1.9 * SR))
q = T(.12)
put(b, band(len(q), 200, 3000, -.5) * np.exp(-q / .02), 0, .8)
put(b, bell(2090, 1.4), .07, .8)
put(b, bell(2640, 1.2), .09, .5)
for i in range(11):
    put(b, bell(R.uniform(3400, 6200), .3, .6), .38 + i * .055 + R.uniform(0, .03), R.uniform(.12, .3))
q = T(.3)
put(b, (np.sin(2 * np.pi * 95 * q) + .4 * band(len(q), 150, 1500, -.5)) * np.exp(-q / .05), 1.35, .7)
save("cash", b, .7)
q = T(.5)
save("scale", (np.sin(2 * np.pi * 120 * q) * np.exp(-q / .04) + band(len(q), 900, 5000, -.4) * np.exp(-q / .02) * .5 + .25 * np.sin(2 * np.pi * 640 * q) * np.exp(-q / .16)), .6)
q = T(1.1)
save("sonar", np.sin(2 * np.pi * 1180 * q) * np.exp(-q / .20) * np.minimum(q / .004, 1) + .25 * np.sin(2 * np.pi * 1184 * np.maximum(q - .3, 0)) * np.exp(-np.maximum(q - .3, 0) / .2) * (q > .3), .35)
q = T(1.4)
g = band(len(q), 180, 1600, -.4) * (.5 + .5 * np.sin(2 * np.pi * (7 * q + 3 * q ** 2)) ** 2) * np.sin(np.pi * q / 1.4) ** .5
save("fuel", g, .6)
q = T(.4)
save("board", (np.sin(2 * np.pi * 78 * q) + .5 * np.sin(2 * np.pi * 131 * q)) * np.exp(-q / .07) + band(len(q), 200, 2500, -.6) * np.exp(-q / .03) * .7, .7)
q = T(.16)
save("tick", np.sin(2 * np.pi * 1500 * q) * np.exp(-q / .012) + .4 * np.sin(2 * np.pi * 900 * q) * np.exp(-q / .02), .3)
