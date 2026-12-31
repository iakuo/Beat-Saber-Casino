# Hand slap (dap), falling body, and the restroom: water, flush, hand dryer, fizz, hiccup, bubbles. Run from the project folder; writes unity/Assets/Snd/*.wav
import numpy as np, scipy.io.wavfile as wav
from scipy.signal import butter, sosfilt, lfilter, fftconvolve
SR = 44100; rng = np.random.default_rng(41); T = lambda s: np.arange(int(SR * s)) / SR
def filt(x, lo=None, hi=None, n=2): return sosfilt(butter(n, [lo, hi] if lo and hi else lo or hi, "band" if lo and hi else "high" if lo else "low", fs=SR, output="sos"), x)
def reson(x, f, q): # one air or skin resonance, with a peak gain of about 1
    w = 2 * np.pi * f / SR; a = np.sin(w) / (2 * q); return lfilter([a, 0, -a], [1 + a, -2 * np.cos(w), 1 - a], x)
def put(o, at, s, g=1.): i = int(at * SR); s = s[:max(0, len(o) - i)]; o[i:i + len(s)] += s * g
def hall(x, early=.3, tail=.12, d=.3): # a carpeted hall: a few soft early echoes, then a short dark tail
    o = x.copy()
    for t, g in ((.0071, .5), (.0113, .42), (.0169, .36), (.0228, .3), (.0307, .24), (.0415, .17)): put(o, t, filt(x, 180, 4200 - t * 5e4), early * g * rng.choice([-1, 1]))
    n = int(SR * d); ir = filt(rng.standard_normal(n), 200, 3400) * np.exp(-np.arange(n) / SR * 17); ir /= np.sqrt((ir ** 2).sum()); return o + tail * fftconvolve(x, ir)[:len(x)]
def save(n, x, peak=.85, loop=False, drive=1.15):
    x = x - x.mean(); x = np.tanh(x / np.abs(x).max() * drive)
    if not loop: m = int(SR * .02); x[-m:] *= np.linspace(1, 0, m)
    x *= peak / np.abs(x).max(); wav.write(f"unity/Assets/Snd/{n}.wav", SR, (x * 32767).astype(np.int16)); X = np.abs(np.fft.rfft(x)) ** 2; f = np.fft.rfftfreq(len(x), 1 / SR); e = np.cumsum(x[::-1] ** 2)[::-1]; e = e / e[0]; print(f"{n:9} {len(x) / SR:4.2f} s  centre {(X * f).sum() / X.sum():5.0f} Hz  -20 dB after {np.argmax(e < .01) / SR * 1000:4.0f} ms  loudest at {np.argmax(np.abs(x)) / SR * 1000:4.1f} ms")
def loopy(x, m): n = int(SR * m); a = x[:n] * np.sin(np.linspace(0, np.pi / 2, n)) + x[-n:] * np.cos(np.linspace(0, np.pi / 2, n)); return np.concatenate([a, x[n:-n]]) # crossfades the end into the start

# Dap. Skin on skin has no pitch: palm heel, palm and fingers land within a few milliseconds of each other, each a sharp puff of noise. The pocket of air
# between two cupped palms colours it around 500 to 1100 Hz, and the hands then close with a small second contact.
for k in range(4):
    o = np.zeros(int(SR * .42)); cup = rng.uniform(520, 700); land = np.concatenate([[0], np.sort(rng.uniform(.0004, .0052, 6))]); amp = np.concatenate([[1], rng.uniform(.3, .85, 6)])
    ex = np.zeros(int(SR * .11))
    for t, g in zip(land, amp): n = int(SR * .02); x = np.arange(n) / SR; put(ex, t, rng.standard_normal(n) * np.exp(-x / rng.uniform(.0009, .0021)) * np.minimum(1, x / .00012), g)
    slap = 1.5 * reson(ex, cup, 1.9) + 1.35 * reson(ex, cup * rng.uniform(1.7, 1.95), 1.8) + .9 * reson(ex, rng.uniform(2100, 2700), 1.5) + .34 * filt(ex, 3200, 9000) + .9 * reson(ex, 210, 1.1)
    x = np.arange(len(ex)) / SR; slap *= np.exp(-x / .021); put(o, .001, slap); x = T(.07); put(o, 0, np.sin(2 * np.pi * 118 * x) * np.exp(-x / .014) * np.minimum(1, x / .001), .42 * np.abs(slap).max()) # weight of two arms
    g = int(SR * .05); x = np.arange(g) / SR; grip = filt(rng.standard_normal(g), 350, 2600) * np.sin(np.pi * x / x[-1]) ** 2; put(o, rng.uniform(.05, .066), grip / np.abs(grip).max(), .075 * np.abs(slap).max()); save(f"dap{k + 1}", hall(o), .92, drive=1.6)

o = np.zeros(int(SR * .6)); x = T(.3) # a body landing on carpet
for t, g, f in ((0, 1, 62), (.085, .55, 78), (.15, .35, 90)): put(o, t, np.sin(2 * np.pi * np.cumsum(f + 40 * np.exp(-x * 50)) / SR) * np.exp(-x * 24) + .5 * filt(rng.standard_normal(len(x)), 120, 900) * np.exp(-x * 55), g)
save("bump", hall(o, .2, .1), .8)

def drops(d, rate, lo, hi): # water is thousands of little bubbles, each a short rising sine
    o = np.zeros(int(SR * d))
    for t in rng.uniform(0, d, int(d * rate)): f = np.exp(rng.uniform(np.log(lo), np.log(hi))); n = int(SR * min(.05, 14 / f)); x = np.arange(n) / SR; put(o, t, np.sin(2 * np.pi * f * x * (1 + 3 * x)) * np.exp(-x * f * .17) * np.minimum(1, x * f), rng.uniform(.1, 1) ** 2)
    return o
tap = drops(2.6, 1500, 700, 5200) + .28 * filt(rng.standard_normal(int(SR * 2.6)), 900, 7500); save("tap", loopy(tap, .3), .5, True)
d = 4.2; x = T(d); rush = np.minimum(1, x / .25) * np.where(x < 1.7, 1, np.exp(-(x - 1.7) * 1.9)); fl = (filt(rng.standard_normal(len(x)), 180, 2600) * .8 + drops(d, 900, 180, 1500) * .9) * rush; y = T(1.1); put(fl, 1.9, np.sin(2 * np.pi * np.cumsum(95 + 60 * y + 22 * np.sin(2 * np.pi * 11 * y)) / SR) * np.sin(np.pi * y / 1.1) ** 1.5, .55); put(fl, 0, filt(rng.standard_normal(1800), 900, 3500) * np.exp(-np.arange(1800) / 240), .8); save("flush", hall(fl, .5, .3, .5), .75)
x = T(2.4); air = filt(rng.standard_normal(len(x)), 250, 6500) + .6 * filt(rng.standard_normal(len(x)), 600, 1300); mot = sum(np.sin(2 * np.pi * f * x + p) * g for f, g, p in ((210, .5, 0), (420, .35, 1), (841.7, .2, 2), (1262.5, .1, 3))); save("dryer", loopy(air + mot * .5, .4), .5, True)
o = np.zeros(int(SR * 1.1)); x = T(1.0); put(o, 0, filt(rng.standard_normal(len(x)), 2500, 11000) * np.exp(-x * 4.5) * np.minimum(1, x * 30), .5); b = drops(1.0, 260, 1500, 6000) * np.exp(-x * 2.6); put(o, 0, b, .9); put(o, 0, filt(rng.standard_normal(900), 700, 3000) * np.exp(-np.arange(900) / 110), 1.3); save("fizz", hall(o, .15, .08), .7)
for k in range(2): x = T(.16); f = np.where(x < .07, 330 + 40 * k + 2600 * x, 520 - 900 * (x - .07)); v = np.cumsum(f) / SR; s = sum(np.sin(2 * np.pi * v * h) / h ** 1.25 for h in range(1, 14)); s = reson(s, 760, 3) + .8 * reson(s, 1500, 4) + .3 * reson(s, 2700, 4); o = np.zeros(int(SR * .3)); put(o, 0, s * np.minimum(1, x * 220) * np.where(x < .1, 1, np.exp(-(x - .1) * 90))); save(f"hic{k + 1}", hall(o, .2, .1), .6)
o = np.zeros(int(SR * 1.2)); f0 = [300, 370, 440, 520, 640, 760]
for i, f in enumerate(f0): x = T(.12); put(o, i * .11 + rng.uniform(0, .03), np.sin(2 * np.pi * np.cumsum(f * (1 + 5 * x)) / SR) * np.exp(-x * 30) * np.minimum(1, x * 250))
save("bubbles", hall(o, .25, .12), .6)
