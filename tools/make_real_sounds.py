# Sounds cut from a real recording of a gambling machine (see Credits in the README), and what is built from them. Run from the project folder after
# make_slot_sounds.py. Needs build/dl/poker.wav: the recording as 44.1 kHz mono.
import numpy as np, scipy.io.wavfile as wav, os
from scipy.signal import butter, sosfiltfilt, stft, istft, resample, fftconvolve
SR = 44100; rng = np.random.default_rng(7); raw = wav.read("build/dl/poker.wav")[1] / 32768.; S = "unity/Assets/Snd/"
T = lambda s: np.arange(int(SR * s)) / SR
def filt(x, lo=None, hi=None): return sosfiltfilt(butter(2, [lo, hi] if lo and hi else lo or hi, "band" if lo and hi else "high" if lo else "low", fs=SR, output="sos"), x)
noise = np.median(np.abs(stft(raw[int(50 * SR):int(56 * SR)], SR, nperseg=1024)[2]), axis=1, keepdims=True) # the quiet room between plays
def clean(x, k=2.6, floor=.06): f = stft(x, SR, nperseg=1024)[2]; g = np.clip(1 - (k * noise / (np.abs(f) + 1e-9)) ** 2, floor, 1); g[:, 1:-1] = (g[:, :-2] + g[:, 1:-1] + g[:, 2:]) / 3; return istft(f * g, SR, nperseg=1024)[1][:len(x)]
def cut(a, b): return clean(filt(raw[int((a - .1) * SR):int((b + .1) * SR)], 90))[int(.1 * SR):-int(.1 * SR)]
def fade(x, i=.004, o=.05): x = x.copy(); n, m = int(i * SR), int(o * SR); x[:n] *= np.linspace(0, 1, n); x[-m:] *= np.linspace(1, 0, m) ** 1.5; return x
def pitch(x, r): return resample(x, int(len(x) / r))
def put(o, at, s, g=1.): i = int(at * SR); s = s[:max(0, len(o) - i)]; o[i:i + len(s)] += s * g
def room(x, wet=.13, d=.5): n = int(SR * d); ir = filt(rng.standard_normal(n), 200, 5200) * np.exp(-np.arange(n) / SR * 10); ir /= np.sqrt((ir ** 2).sum()); return x + wet * fftconvolve(x, ir)[:len(x)]
def save(n, x, peak=.85, loop=False): x = x - x.mean(); x = np.tanh(x / np.abs(x).max() * 1.2); x = x if loop else fade(x, .001, .04); x *= peak / np.abs(x).max(); wav.write(S + n + ".wav", SR, (x * 32767).astype(np.int16)); print(f"{n:12} {len(x) / SR:4.1f} s  rms {20 * np.log10(np.sqrt((x ** 2).mean())):6.1f} dB")
def old(n): x = wav.read(S + n + ".wav")[1]; x = x / 32768.; return x if x.ndim == 1 else x.mean(1)

# single coins, each from its first knock to the next one
pay = cut(87.8, 92.4); e = np.sqrt(np.convolve(pay ** 2, np.ones(220) / 220, "same")); on = []; i = int(.3 * SR)
while i < len(e) - SR // 4:
    if e[i] > .045 and e[i] > 2.4 * e[i - 700:i - 200].mean(): on.append(i); i += int(.17 * SR)
    else: i += 60
coins = [fade(pay[max(0, a - 160):b - 200], .001, .06) for a, b in zip(on, on[1:] + [len(pay) - 9000]) if b - a < SR]; coins = [c / np.abs(c).max() for c in coins]; print(len(coins), "real coins", [round(len(c) / SR, 2) for c in coins])
drop = fade(cut(30.82, 31.5), .002, .15); clunk = fade(cut(71.72, 72.15), .001, .12); clunk /= np.abs(clunk).max(); drop /= np.abs(drop).max()
def pour(o, t0, d, per, g):
    for t in np.sort(rng.uniform(0, 1, int(d * per))) * d: put(o, t0 + t, pitch(coins[rng.integers(len(coins))], rng.uniform(.93, 1.1)), g * rng.uniform(.5, 1))

o = np.zeros(int(SR * 2.8)); pour(o, 0, 2.2, 11, .8); save("slot_coins", room(o), .8)
for i in range(3): x = np.zeros(int(SR * .6)); put(x, 0, pitch(coins[(i * 3 + 1) % len(coins)], 1 + .04 * (i - 1)), 1); save(f"coin{i + 1}", room(x, .08), .8)
for n in range(1, 4): x = old(f"slot_stop{n}"); x = np.pad(x, (0, max(0, len(clunk) - len(x)))); put(x, 0, pitch(clunk, .92 + .05 * n), .75); save(f"slot_stop{n}", x) # the real machine's clunk under the reel stop
x = np.pad(old("slot_lever"), (0, int(SR * .35))); put(x, 0, drop, .45); save("slot_lever", x) # a real coin goes in as the handle comes down
for n, t0, d, per in (("slot_win", .35, .9, 9), ("slot_big", .4, 2.8, 12), ("slot_jackpot", .3, 5.6, 15)): x = np.pad(old(n), (0, int(SR * .5))); y = np.zeros(len(x)); pour(y, t0, d, per, .5); save(n, x * .8 + room(y))

# wins at the tables: real chips pushed over the felt, and a warm chime
chips = [old(f"chip{i}") for i in (1, 2, 3)] + [old("stack")]; bell = lambda f, d: (np.sin(2 * np.pi * f * T(d)) + .3 * np.sin(4 * np.pi * f * T(d)) * np.exp(-T(d) * 6) + .1 * np.sin(2 * np.pi * 5.4 * f * T(d)) * np.exp(-T(d) * 14)) * np.exp(-T(d) * 4.2) * np.minimum(1, T(d) * 400)
def slide(o, at, n, g):
    for i in range(n): put(o, at + i * .055 + rng.uniform(0, .02), pitch(chips[rng.integers(4)], rng.uniform(.9, 1.12)), g * rng.uniform(.5, 1))
o = np.zeros(int(SR * 1.5)); slide(o, 0, 7, .8); [put(o, .1 + i * .09, bell(f, 1.2), .16) for i, f in enumerate((659.3, 987.8))]; save("win_small", room(o, .16))
o = np.zeros(int(SR * 2.8)); slide(o, 0, 18, .8); pour(o, .5, 1.2, 6, .28); [put(o, .1 + i * .1, bell(f, 2), .16) for i, f in enumerate((523.3, 659.3, 784, 1046.5, 1318.5))]; save("win_big", room(o, .2))
o = np.zeros(int(SR * 5.6)); slide(o, 0, 40, .7); pour(o, .4, 4.2, 9, .4); [put(o, .08 + r * 1.1 + i * .1, bell(f * (1, 1.122, 1.335, 1.498)[r], 1.8), .17) for r in range(4) for i, f in enumerate((523.3, 659.3, 784, 1046.5))]; save("jackpot", room(o, .22))

# other people playing further away
for n, a, b in (("floor1", 34, 39), ("floor2", 42.6, 48.8), ("floor3", 76.3, 83.6)): x = fade(room(cut(a, b), .5, .9), .5, 1.2); save(n, filt(x, 120, 5200), .6)

# the reset bomb: a falling whistle, then the blast with a long rumble
D = 1.5; x = T(D); wh = np.sin(2 * np.pi * np.cumsum(1700 - 1250 * (x / D) ** 1.4) / SR) * (x / D) ** 1.2 * .22 * (1 + .1 * np.sin(2 * np.pi * 7 * x)); wh[-300:] *= np.linspace(1, 0, 300); save("bomb_fall", wh, .5)
x = T(7.5); n = rng.standard_normal(len(x)); o = np.sin(2 * np.pi * np.cumsum(26 + 60 * np.exp(-x * 5)) / SR) * np.exp(-x * 1.1) * 1.3; o += filt(n, 60, 900) * np.exp(-x * 3.2) * 2.2 * np.minimum(1, x * 60); r = filt(rng.standard_normal(len(x)), 25, 170); o += r / r.std() * .42 * np.exp(-x * .55) * (1 - np.exp(-x * 3)) * (1 + .35 * np.sin(2 * np.pi * .9 * x)); o += filt(rng.standard_normal(len(x)), 300, 2600) * np.exp(-x * .9) * .12; save("nuke", o * np.minimum(1, (7.5 - x) / 1.5), .9)
for n in ("coin1", "coin2", "coin3", "floor1", "floor2", "floor3", "bomb_fall", "nuke"):
    m = S + n + ".wav.meta"
    if not os.path.exists(m): import re, uuid; open(m, "w").write(re.sub(r"guid: \w+", "guid: " + uuid.uuid5(uuid.NAMESPACE_URL, "bgc-" + n).hex, open(S + "coins.wav.meta").read()))
