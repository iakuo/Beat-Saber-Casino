# The roulette spin and the flapper of the big wheels, built from a real wood impact (Kenney, CC0). Run from the project folder.
import numpy as np, scipy.io.wavfile as wav, re, uuid, os
from scipy.signal import butter, sosfiltfilt, resample, fftconvolve
SR = 44100; S = "unity/Assets/Snd/"; rng = np.random.default_rng(11)
def load(n): r, x = wav.read(S + n + ".wav"); x = x / 32768.; x = x if x.ndim == 1 else x.mean(1); x = x if r == SR else resample(x, int(len(x) * SR / r)); return x / np.abs(x).max()
def filt(x, lo=None, hi=None): return sosfiltfilt(butter(2, [lo, hi] if lo and hi else lo or hi, "band" if lo and hi else "high" if lo else "low", fs=SR, output="sos"), x)
def pitch(x, r): return resample(x, max(8, int(len(x) / r)))
def onset(x): i = int(np.argmax(np.abs(x) > .2)); return x[max(0, i - 20):]
def put(o, t, s, g): i = int(t * SR); s = s[:max(0, len(o) - i)]; o[i:i + len(s)] += s * g
def room(x, wet=.1, d=.35): n = int(SR * d); ir = filt(rng.standard_normal(n), 250, 4500) * np.exp(-np.arange(n) / SR * 13); ir /= np.sqrt((ir ** 2).sum()); return x + wet * fftconvolve(x, ir)[:len(x)]
def save(n, x, peak):
    x = x * peak / np.abs(x).max(); x[-300:] *= np.linspace(1, 0, 300); wav.write(S + n + ".wav", SR, (x * 32767).astype(np.int16)); print(n, round(len(x) / SR, 2), "s")
    m = S + n + ".wav.meta"
    if not os.path.exists(m): open(m, "w").write(re.sub(r"guid: \w+", "guid: " + uuid.uuid5(uuid.NAMESPACE_URL, "bgc-" + n).hex, open(S + "coins.wav.meta").read()))
wood = onset(load("dice_hit")); hit = [onset(load(n)) for n in ("dice_hit", "chip1", "chip3")]
def modes(fs, ds, gs, d): x = np.arange(int(SR * d)) / SR; return sum(g * np.sin(2 * np.pi * f * x + i) * np.exp(-x * k) for i, (f, k, g) in enumerate(zip(fs, ds, gs)))

# roulette: the same motion as RouletteTable.Spin, 6.2 s, leaves the rim at .66 and bounces every .26 s from .72
T = 6.2; n = int(SR * 6.9); x = np.arange(n) / SR; p = np.clip(x / T, 0, 1); v = (1 - p) ** 1.1; turn = -9 * (1 - p) ** 2.1
ir = wood[:int(.05 * SR)] * np.exp(-np.arange(int(.05 * SR)) / SR * 60); grains = (rng.random(n) < (250 + 1500 * v) / SR) * rng.lognormal(0, .7, n) * rng.choice([-1, 1], n); body = fftconvolve(grains, ir)[:n]
low, mid, high = filt(body, 170, 700), filt(body, 600, 2200), filt(body, 2000, 5200); low, mid, high = [q / q[:SR].std() for q in (low, mid, high)]
round_ = 1 + .38 * np.cos(2 * np.pi * turn) + .1 * np.cos(4 * np.pi * turn + 1) # comes past you once a lap
off = np.clip((.735 - p) / .06, 0, 1); start = np.clip(x / .12, 0, 1); roll = (low * .9 + mid * v ** .5 + high * .38 * v ** 1.3) * (.3 + .7 * v ** .7) * round_ * off * start * .13
o = roll; put(o, .03, pitch(wood, 1.25), .35)
def clack(t, g, r): put(o, t, pitch(wood, r) + 0, g * .9); put(o, t, pitch(hit[1 + rng.integers(2)], .62 * r), g * .28); q = modes([1850 * r, 3120 * r, 4470 * r], [70, 95, 130], [.5, .3, .16], .09); put(o, t, q, g * .4)
clack(.69 * T, .8, 1.35) # the metal diamond
for i in range(7):
    t = (.72 + i * np.pi / 75) * T; g = .95 * .8 ** i; clack(t, g, 1.5 + .12 * rng.standard_normal())
    for j in range(max(0, 3 - i // 2)): clack(t + .035 + j * .032 + rng.uniform(0, .012), g * .33 * .7 ** j, 1.8 + .15 * rng.standard_normal())
for i, t in enumerate((6.1, 6.15, 6.185)): clack(t, .2 * .7 ** i, 1.7)
save("roulette_spin", np.tanh(room(o) * 1.15), .9)

# a stiff leather flapper snapping off a wooden pin
for i in range(4):
    r = (.94, 1., 1.05, 1.1)[i]; o = np.zeros(int(SR * .075)); put(o, 0, pitch(wood, 1.1 * r)[:len(o)], .8); d = len(o); y = np.arange(d) / SR; snap = filt(rng.standard_normal(d), 1400, 5200) * np.exp(-y * 260); put(o, 0, snap / np.abs(snap).max(), .5); put(o, 0, modes([410 * r, 905 * r, 1530 * r], [55, 80, 120], [.5, .4, .25], .07), .55); save(f"flap{i + 1}", np.tanh(room(o, .06, .06) * 1.2), .8)
