"""Synthesises machine sounds. Usage: make_sounds.py <outdir>"""
import sys, wave, numpy as np
SR = 44100; rng = np.random.default_rng(7); out = sys.argv[1]
def t(s): return np.arange(int(SR * s)) / SR
def save(n, x, peak=.8):
    x = x / (np.abs(x).max() + 1e-9) * peak
    with wave.open(f"{out}/{n}.wav", "wb") as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x * 32767).astype("<i2").tobytes())
def bell(f, d, k=5): x = t(d); return sum(np.sin(2 * np.pi * f * m * x) * a * np.exp(-x * k * (1 + m * .35)) for m, a in ((1, 1), (2.01, .45), (3.02, .22), (5.4, .1)))
def mix(items, L):
    y = np.zeros(int(SR * L))
    for at, s in items: i = int(at * SR); s = s[:len(y) - i]; y[i:i + len(s)] += s
    return y
def noise(d): return rng.standard_normal(int(SR * d))
def lp(x, k): return np.convolve(x, np.ones(k) / k, "same")
def click(f, d=.05, k=120): x = t(d); return np.sin(2 * np.pi * f * x) * np.exp(-x * k) + .35 * noise(d)[:len(x)] * np.exp(-x * k * 2.5)
N = lambda n: 440 * 2 ** ((n - 69) / 12)
save("win_small", mix([(i * .09, bell(N(n), .7)) for i, n in enumerate((76, 79, 84, 88))], 1.1))
save("win_big", mix([(i * .085, bell(N(n), .9, 4)) for i, n in enumerate((72, 76, 79, 84, 79, 84, 88, 91, 96, 91, 96, 100))] + [(1.05, bell(N(n), 1.4, 2.5)) for n in (72, 79, 84, 88)], 2.6))
save("jackpot", mix([(i * .075, bell(N((72, 76, 79, 84, 88, 91)[i % 6] + 12 * (i // 24)), .6, 5)) for i in range(60)] + [(i * .05, .35 * click(3200 + 900 * rng.random(), .08, 60)) for i in range(90)], 5.2))
save("lose", mix([(0, bell(N(64), .5, 7)), (.16, bell(N(59), .7, 6))], .9), .5)
save("click", click(1500, .06, 90), .5); save("denied", mix([(0, np.sign(np.sin(2 * np.pi * 150 * t(.12))) * .5), (.16, np.sign(np.sin(2 * np.pi * 120 * t(.18))) * .5)], .4), .35)
save("reel_stop", mix([(0, click(210, .14, 40)), (.004, click(900, .06, 110))], .16), .75)
x = t(1.0); save("reel_spin", mix([(i / 20, click(640 + 60 * (i % 3), .045, 110)) for i in range(20)], 1) + .10 * np.sin(2 * np.pi * 110 * x) + .05 * lp(noise(1), 9), .5)
save("tick", click(2300, .035, 170), .6); save("peg", bell(N(91), .16, 22), .45)
x = t(2.0); save("ball_roll", lp(noise(2), 14) * (1 + .35 * np.sin(2 * np.pi * 3 * x)) + .25 * np.sin(2 * np.pi * 420 * x + 3 * np.sin(2 * np.pi * 5 * x)) * .12, .45)
save("ball_drop", mix([(a, click(2600 - 250 * i, .05, 120) * (.95 ** i)) for i, a in enumerate((0, .13, .22, .34, .40, .45, .48))], .6), .7)
x = t(1.6); save("explode", lp(noise(1.6), 22) * np.exp(-x * 3.2) * 3 + np.sin(2 * np.pi * (70 - 25 * x) * x) * np.exp(-x * 3), .85)
save("race", mix([(b + o, lp(noise(.09), 26) * np.exp(-t(.09) * 45) * a) for b in np.arange(0, 1.92, .32) for o, a in ((0, 1), (.075, .8), (.15, 1.1))], 1.92), .6)
save("cash", mix([(0, click(3000, .05)), (.05, bell(N(93), .8, 5)), (.12, bell(N(98), .9, 5))], 1.1), .6)
