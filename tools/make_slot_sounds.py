# Slot machine, Plinko and Bloq-A-Mole sounds, built from struck-metal and coin models. Run from the project folder; writes unity/Assets/Snd/slot_*.wav
import numpy as np, scipy.io.wavfile as wav
from scipy.signal import butter, sosfilt, fftconvolve
SR = 44100; rng = np.random.default_rng(29); T = lambda s: np.arange(int(SR * s)) / SR
def band(x, lo, hi): return sosfilt(butter(2, [lo, hi], "band", fs=SR, output="sos"), x)
def modes(fs, amps, decays, d): x = T(d); return sum(a * np.exp(-x * k) * np.sin(2 * np.pi * f * x + rng.uniform(0, 6)) for f, a, k in zip(fs, amps, decays))
def hit(d, bright=1.0, weight=1.0, pitch=1.0):
    """Metal part striking a steel cabinet: contact noise, ringing plate, low body thump."""
    x = T(d); n = rng.standard_normal(len(x)); snap = band(n, 1500, 9000) * np.exp(-x * 420) * .9 * bright
    plate = modes(np.array([410, 733, 1190, 1874, 2790, 4120]) * pitch * rng.uniform(.985, 1.015, 6), [.5, .42, .36, .3, .2, .12], [38, 44, 60, 80, 110, 150], d) * bright * .55
    f = 62 + 70 * np.exp(-x * 45); thump = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-x * 26) * 1.25 * weight; return snap + plate + thump + band(n, 120, 700) * np.exp(-x * 70) * .8 * weight
def chime(f, d, k=6.5):
    """Bright electronic bell, the voice of a casino floor."""
    x = T(d); return (np.sin(2 * np.pi * f * x + 1.6 * np.exp(-x * 14) * np.sin(2 * np.pi * f * 3.01 * x)) + .35 * np.sin(2 * np.pi * f * 2 * x) * np.exp(-x * 5) + .12 * np.sin(2 * np.pi * f * 4.02 * x) * np.exp(-x * 11)) * np.exp(-x * k) * np.minimum(1, x * 900)
def strike(d=.5): return modes([1244, 2480, 3105, 4630, 6320, 8010], [1, .8, .6, .42, .28, .15], [5, 6.5, 8, 12, 18, 26], d) # clapper on a steel alarm bell
def coin(d=.32, hard=1.0):
    f = rng.uniform(3300, 5200); ring = modes(f * np.array([1, 1.49, 2.09, 2.73]), [1, .7, .45, .25], np.array([18, 24, 34, 50]) * rng.uniform(.8, 1.4), d); x = T(d); tray = modes([318, 545, 862, 1310], [.7, .6, .45, .3], [30, 36, 48, 60], d); return (ring * .55 + tray * .5 * hard + band(rng.standard_normal(len(x)), 2500, 12000) * np.exp(-x * 600) * .5)
def put(o, at, s, g=1.0, wrap=False):
    i = int(at * SR)
    if wrap: np.add.at(o, (i + np.arange(len(s))) % len(o), s * g)
    else: s = s[:max(0, len(o) - i)]; o[i:i + len(s)] += s * g
def room(x, wet=.16, d=.38): n = int(SR * d); ir = band(rng.standard_normal(n), 250, 6500) * np.exp(-np.arange(n) / SR * 13); ir /= np.sqrt((ir ** 2).sum()); return x + wet * fftconvolve(x, ir)[:len(x)]
def save(name, x, peak=.85, loop=False):
    x = np.tanh(x / np.abs(x).max() * 1.25); x = x - x.mean()
    if not loop: n = int(SR * .03); x[-n:] *= np.linspace(1, 0, n)
    x *= peak / np.abs(x).max(); wav.write(f"unity/Assets/Snd/{name}.wav", SR, (x * 32767).astype(np.int16)); print(f"{name:14} {len(x) / SR:4.1f} s  rms {20 * np.log10(np.sqrt((x ** 2).mean())):6.1f} dB  centre {(np.abs(np.fft.rfft(x)) * np.fft.rfftfreq(len(x), 1 / SR)).sum() / np.abs(np.fft.rfft(x)).sum():5.0f} Hz")
N = lambda semis, base=523.25: base * 2 ** (semis / 12) # from C5

o = np.zeros(int(SR * .85)) # lever: ratchet teeth speeding up, end stop, spring back
for i, at in enumerate(np.cumsum([0, .062, .056, .05, .045, .041, .038, .036])): put(o, at, hit(.09, 1.1, .25, 1.25 + i * .03), .38 + i * .03)
x = T(.36); put(o, 0, band(rng.standard_normal(len(x)), 300, 1400) * np.sin(np.pi * x / .36) ** 2, .12); put(o, .37, hit(.3, .9, 1.3, .8), 1.0); x = T(.3); put(o, .46, np.sin(2 * np.pi * np.cumsum(190 + 60 * np.sin(2 * np.pi * 23 * x)) / SR) * np.exp(-x * 13), .16); put(o, .62, hit(.2, .7, .7, 1.0), .5); save("slot_lever", room(o))

L = 1.6; o = np.zeros(int(SR * L)) # reels: seamless loop of clattering strips, motor hum and the spinning tune
for i in range(48): put(o, i * L / 48 + rng.uniform(-.0015, .0015), hit(.05, .8, .22, 1.35 + .12 * (i % 3)), .3 if i % 3 else .44, True)
x = T(L); o += .06 * np.sin(2 * np.pi * 100 * x) + .035 * np.sin(2 * np.pi * 200 * x); w = band(np.tile(rng.standard_normal(len(o)), 3), 500, 2600)[len(o):2 * len(o)]; o += .035 * w * (1 + .5 * np.sin(2 * np.pi * 10 / L * x))
for i, s in enumerate([0, 4, 7, 12, 16, 12, 7, 4, 5, 9, 12, 17, 21, 17, 12, 9]): put(o, i * L / 16, chime(N(s), .32, 9), .27, True); put(o, i * L / 16 + .05, chime(N(s + 12), .2, 14), .07, True)
save("slot_reels", o, .6, True)

for i, s in enumerate([0, 4, 7]): o = np.zeros(int(SR * .55)); put(o, 0, hit(.35, 1, 1.35, .92 - .05 * i), 1); put(o, .028, hit(.15, .8, .4, 1.2), .3); put(o, .012, chime(N(s + 12), .5, 8), .34); save(f"slot_stop{i + 1}", room(o, .14))

def bell(o, at, d, g, rate=15): # alarm bell with a motor clapper
    for i in range(int(d * rate)): put(o, at + i / rate + rng.uniform(-.002, .002), strike(.45), g * (1 if i % 2 else .82))
def pour(o, at, d, per, g): # coins dropping into the tray, each with a few bounces
    for t0 in np.sort(rng.uniform(0, d, int(d * per))):
        gap, gg = rng.uniform(.05, .1), g * rng.uniform(.45, 1); put(o, at + t0, coin(), gg)
        for _ in range(rng.integers(1, 4)): t0 += gap; gap *= .62; gg *= .5; put(o, at + t0, coin(.18, .5), gg)
def climb(o, at, notes, step, g):
    for i, s in enumerate(notes): put(o, at + i * step, chime(N(s), .5, 7), g); put(o, at + i * step, chime(N(s + 7), .35, 9), g * .35)

o = np.zeros(int(SR * 1.5)); climb(o, 0, [0, 4, 7, 12, 7, 12, 16, 19], .075, .5); put(o, .62, chime(N(24), .85, 4.5), .6)
for i in range(12): put(o, .1 + i * .06, hit(.03, 1, 0, 2.0 + i * .05), .16)
save("slot_win", room(o))
o = np.zeros(int(SR * 3.6)); climb(o, 0, [0, 4, 7, 12, 16, 12, 16, 19, 24, 19, 24, 28], .085, .5); bell(o, .25, 2.2, .17)
for i in range(3): [put(o, 1.15 + i * .42, chime(N(s), .9, 4), .32) for s in ([5, 9, 12, 17], [7, 11, 14, 19], [12, 16, 19, 24])[i]]
pour(o, .5, 2.5, 16, .2); save("slot_big", room(o))
o = np.zeros(int(SR * 6.5)); bell(o, 0, 5.2, .22, 16)
for r in range(4): climb(o, .1 + r * 1.05, [q + (0, 2, 4, 5)[r] for q in (0, 4, 7, 12, 16, 19, 24, 19, 24, 28, 24, 28)], .08, .4)
for i, c in enumerate(([5, 9, 12, 17], [7, 11, 14, 19], [12, 16, 19, 24, 28])): [put(o, 4.35 + i * .33, chime(N(s), 1.4, 2.6), .34) for s in c]
pour(o, .4, 5.3, 24, .2); save("slot_jackpot", room(o))
o = np.zeros(int(SR * 2.4)); pour(o, 0, 1.9, 22, .6); save("slot_coins", room(o, .12), .75)

def mallet(f, d, soft=1.0): # warm glass-and-wood mallet: round fundamental, a touch of the 4th harmonic, breathy tap, long smooth tail
    x = T(d); a = np.minimum(1, x * 350); return a * (np.sin(2 * np.pi * f * x) * np.exp(-x * 7.5) + .28 * np.sin(2 * np.pi * f * 3.98 * x) * np.exp(-x * 24) * soft + .16 * np.sin(2 * np.pi * f * 2 * x) * np.exp(-x * 11) + .1 * np.sin(2 * np.pi * f * 1.004 * x) * np.exp(-x * 5)) + .1 * band(rng.standard_normal(len(x)), 900, 3200) * np.exp(-x * 170)
def lush(x, wet, d): # smoother, darker tail than room()
    n = int(SR * d); t = np.arange(n) / SR; ir = band(rng.standard_normal(n), 300, 3800) * np.exp(-t * 7) * np.minimum(1, t * 60); ir /= np.sqrt((ir ** 2).sum()); return x + wet * fftconvolve(x, ir)[:len(x)]
for i, f in enumerate((261.63, 523.25, 1046.5)): o = np.zeros(int(SR * .5)); put(o, 0, mallet(f, .48, 1 - .25 * i)); save(f"plink{i + 1}", lush(o, .22, .4), .7)
o = np.zeros(int(SR * .45)); x = T(.3); put(o, 0, np.sin(2 * np.pi * np.cumsum(300 + 420 * (x / .3) ** .5) / SR) * np.sin(np.pi * x / .3) ** 2 * .5); put(o, 0, band(rng.standard_normal(len(x)), 500, 2400) * np.sin(np.pi * x / .3) ** 3 * .25); save("plinko_drop", lush(o, .25, .35), .6)
for name, notes, d, g in (("low", (0, 7), .9, .5), ("mid", (0, 7, 12, 16), 1.3, .5), ("high", (0, 7, 12, 16, 19, 24, 31), 2.2, .5)): # landing: soft deep thump under a rolled chord
    o = np.zeros(int(SR * d)); x = T(.45); put(o, 0, np.sin(2 * np.pi * np.cumsum(52 + 75 * np.exp(-x * 38)) / SR) * np.exp(-x * 9) * np.minimum(1, x * 300), 1.0)
    for i, s in enumerate(notes): put(o, .02 + i * .045, mallet(N(s, 261.63), min(1.2, d - .02 - i * .045), .8), g * (.95 ** i))
    save(f"plinko_{name}", lush(o, .35, .7), .8)

for i in range(2): # note slice: quick airy swish into a crisp cut with a glassy edge
    o = np.zeros(int(SR * .42)); x = T(.2); sw = band(rng.standard_normal(len(x)), 1200 + 500 * i, 7500); put(o, 0, sw * np.exp(-((x - .045) / .03) ** 2) * .8); x = T(.3); put(o, .05, band(rng.standard_normal(len(x)), 2500, 11000) * np.exp(-x * 75) * 1.0); put(o, .05, modes([1960 * (1 + .12 * i), 3130, 4700], [.35, .25, .15], [22, 28, 40], .3)); put(o, .05, np.sin(2 * np.pi * np.cumsum(120 + 90 * np.exp(-x * 40)) / SR) * np.exp(-x * 28), .7); save(f"slice{i + 1}", room(o, .16, .25), .8)
o = np.zeros(int(SR * .22)); x = T(.16); put(o, 0, np.sin(2 * np.pi * np.cumsum(170 + 260 * (x / .16)) / SR) * np.sin(np.pi * x / .16) ** 1.5); save("mole_pop", o, .5)
o = np.zeros(int(SR * .4)); x = T(.36); put(o, 0, (np.sin(2 * np.pi * np.cumsum(190 - 90 * x / .36) / SR) + .4 * band(rng.standard_normal(len(x)), 200, 900)) * np.exp(-x * 14)); save("mole_miss", o, .55)
