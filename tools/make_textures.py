"""Generates every casino texture. Usage: make_textures.py <outdir> <job>"""
import sys, math, os
from PIL import Image, ImageDraw, ImageFont, ImageFilter
out, job = sys.argv[1], sys.argv[2]
F = "C:/Windows/Fonts/"
def font(sz, bold=True, name=None): return ImageFont.truetype(F + (name or ("bahnschrift.ttf" if bold else "segoeui.ttf")), int(sz))
RED, BLUE = (255, 48, 72), (40, 150, 255)
def save(im, n): im.save(os.path.join(out, n + ".png")); print(n, im.size)
def text(d, xy, s, sz, fill, anchor="mm", name=None): d.text(xy, s, font=font(sz, name=name), fill=fill, anchor=anchor)
def rtext(im, xy, s, sz, fill, ang, name=None):
    f = font(sz, name=name); b = f.getbbox(s); w, h = int(b[2] + 20), int(sz * 1.6)
    t = Image.new("RGBA", (w, h)); ImageDraw.Draw(t).text((w / 2, h / 2), s, font=f, fill=fill, anchor="mm")
    t = t.rotate(ang, expand=True, resample=Image.BICUBIC)
    im.paste(t, (int(xy[0] - t.width / 2), int(xy[1] - t.height / 2)), t)
def arctext(im, cx, cy, r, s, sz, fill, mid=90, up=True):
    """text along an arc; mid angle in degrees (90 = bottom of image)"""
    f = font(sz); ws = [f.getlength(c) for c in s]; tot = sum(ws); a = -tot / 2
    for c, w in zip(s, ws):
        off = math.degrees((a + w / 2) / r); a += w
        th = math.radians(mid - off if up else mid + off)
        if c != " ": rtext(im, (cx + r * math.cos(th), cy + r * math.sin(th)), c, sz, fill, 90 - math.degrees(th) if up else 270 - math.degrees(th))
def arrow_note(d, cx, cy, s, col):
    d.rounded_rectangle((cx - s, cy - s, cx + s, cy + s), s * .28, fill=tuple(int(c * .45) for c in col), outline=col, width=max(2, int(s * .1)))
    d.polygon([(cx - s * .62, cy - s * .6), (cx + s * .62, cy - s * .6), (cx, cy + s * .1)], fill="white")
def saber(d, x0, y0, x1, y1, col, w):
    for k, a in ((2.6, .35), (1.7, .6)): d.line((x0, y0, x1, y1), fill=tuple(int(c * a) for c in col), width=int(w * k))
    d.line((x0, y0, x1, y1), fill=tuple(min(255, c + 130) for c in col), width=int(w))
    hx, hy = x0 + (x0 - x1) * .22, y0 + (y0 - y1) * .22
    d.line((x0, y0, hx, hy), fill=(70, 74, 86), width=int(w * 1.9))
def suit(d, k, x, y, s, col):
    if k == 0:   # spade
        d.ellipse((x - s, y - s * .25, x, y + s * .7), fill=col); d.ellipse((x, y - s * .25, x + s, y + s * .7), fill=col)
        d.polygon([(x - s * .93, y + s * .02), (x + s * .93, y + s * .02), (x, y - s)], fill=col); d.polygon([(x, y), (x - s * .4, y + s), (x + s * .4, y + s)], fill=col)
    elif k == 1: # heart
        d.ellipse((x - s, y - s * .8, x + s * .04, y + s * .2), fill=col); d.ellipse((x - s * .04, y - s * .8, x + s, y + s * .2), fill=col)
        d.polygon([(x - s * .93, y - s * .03), (x + s * .93, y - s * .03), (x, y + s)], fill=col)
    elif k == 2: # club
        for a, b in ((0, -.5), (-.5, .2), (.5, .2)): d.ellipse((x + s * (a - .48), y + s * (b - .48), x + s * (a + .48), y + s * (b + .48)), fill=col)
        d.polygon([(x, y - s * .1), (x - s * .4, y + s), (x + s * .4, y + s)], fill=col)
    else: d.polygon([(x, y - s), (x + s * .72, y), (x, y + s), (x - s * .72, y)], fill=col)
PIPS = {1: [(0, 0)], 2: [(0, -1), (0, 1)], 3: [(0, -1), (0, 0), (0, 1)], 4: [(-1, -1), (1, -1), (-1, 1), (1, 1)], 5: [(-1, -1), (1, -1), (-1, 1), (1, 1), (0, 0)],
 6: [(-1, -1), (1, -1), (-1, 0), (1, 0), (-1, 1), (1, 1)], 7: [(-1, -1), (1, -1), (-1, 0), (1, 0), (-1, 1), (1, 1), (0, -.5)], 8: [(-1, -1), (1, -1), (-1, 0), (1, 0), (-1, 1), (1, 1), (0, -.5), (0, .5)],
 9: [(-1, -1), (1, -1), (-1, -.33), (1, -.33), (-1, .33), (1, .33), (-1, 1), (1, 1), (0, 0)], 10: [(-1, -1), (1, -1), (-1, -.33), (1, -.33), (-1, .33), (1, .33), (-1, 1), (1, 1), (0, -.67), (0, .67)]}
def cards():
    S = 2; W, H = 156 * S, 220 * S; im = Image.new("RGB", (13 * W, 5 * H), (250, 250, 252))
    for s in range(4):
        col = (22, 24, 34) if s in (0, 2) else (214, 24, 48)
        for r in range(13):
            c = Image.new("RGB", (W, H), (250, 250, 252)); d = ImageDraw.Draw(c); n = "A23456789"[r] if r < 9 else ("10", "J", "Q", "K")[r - 9]
            half = Image.new("RGBA", (W, H)); h = ImageDraw.Draw(half)
            text(h, (25 * S, 28 * S), n, 40 * S if n != "10" else 32 * S, col); suit(h, s, 25 * S, 62 * S, 12 * S, col)
            c.paste(half, (0, 0), half); half = half.rotate(180); c.paste(half, (0, 0), half); d = ImageDraw.Draw(c)
            cx, cy = W / 2, H / 2
            if r == 0: suit(d, s, cx, cy, 40 * S, col)
            elif r < 10:
                for px, py in PIPS[r + 1]: suit(d, s, cx + px * 28 * S, cy + py * 70 * S, 13 * S, col)
            else:
                nc = RED if s in (1, 3) else BLUE
                d.rounded_rectangle((44 * S, 24 * S, W - 44 * S, H - 24 * S), 8 * S, fill=(18, 18, 30), outline=nc, width=2 * S)
                if r >= 11: saber(d, 58 * S, 160 * S, 104 * S, 66 * S, RED, 3 * S); saber(d, 98 * S, 160 * S, 52 * S, 66 * S, BLUE, 3 * S)
                arrow_note(d, cx, cy + 4 * S, 22 * S, nc)
                if r == 12: d.polygon([(cx - 22 * S, 62 * S), (cx - 26 * S, 38 * S), (cx - 10 * S, 50 * S), (cx, 32 * S), (cx + 10 * S, 50 * S), (cx + 26 * S, 38 * S), (cx + 22 * S, 62 * S)], fill=(255, 200, 60))
                if r == 11: d.arc((cx - 22 * S, 38 * S, cx + 22 * S, 82 * S), 180, 360, fill=(255, 200, 60), width=5 * S)
                suit(d, s, cx, H - 44 * S, 11 * S, nc)
            d.rounded_rectangle((1, 1, W - 2, H - 2), 12 * S, outline=(190, 192, 200), width=2)
            im.paste(c, (r * W, s * H))
    b = Image.new("RGB", (W, H), (250, 250, 252)); d = ImageDraw.Draw(b); d.rounded_rectangle((8 * S, 8 * S, W - 8 * S, H - 8 * S), 8 * S, fill=(16, 14, 30))
    for y in range(-2, 14):
        for x in range(-1, 9):
            X, Y = 8 * S + x * 20 * S + (y % 2) * 10 * S, 8 * S + y * 18 * S
            if 14 * S < X < W - 14 * S and 14 * S < Y < H - 14 * S: d.polygon([(X - 6 * S, Y - 5 * S), (X + 6 * S, Y - 5 * S), (X, Y + 4 * S)], fill=(120, 20, 44) if (x + y) % 2 else (18, 62, 120))
    arrow_note(d, W * .36, H / 2, 24 * S, RED); arrow_note(d, W * .64, H / 2, 24 * S, BLUE); im.paste(b, (0, 4 * H))
    save(im.resize((13 * 156, 5 * 220), Image.LANCZOS), "cards")
def symbols():
    C = 512; im = Image.new("RGB", (4 * C, 2 * C), (244, 244, 250)); d = ImageDraw.Draw(im); c = lambda i: ((i % 4) * C + C / 2, (i // 4) * C + C / 2)
    arrow_note(d, *c(0), 170, RED); arrow_note(d, *c(1), 170, BLUE)
    x, y = c(2)
    for k in range(12):
        a = k * math.pi / 6; d.polygon([(x + 200 * math.cos(a), y + 200 * math.sin(a)), (x + 120 * math.cos(a + .2), y + 120 * math.sin(a + .2)), (x + 120 * math.cos(a - .2), y + 120 * math.sin(a - .2))], fill=(40, 42, 52))
    d.ellipse((x - 135, y - 135, x + 135, y + 135), fill=(26, 27, 36)); d.ellipse((x - 70, y - 85, x - 15, y - 35), fill=(120, 124, 140))
    x, y = c(3); saber(d, x - 120, y + 125, x + 140, y - 175, RED, 24); saber(d, x + 120, y + 125, x - 140, y - 175, BLUE, 24)
    x, y = c(4)
    for k in (-1, 0, 1): d.rounded_rectangle((x - 200, y + k * 125 - 52, x + 200, y + k * 125 + 52), 18, fill=(18, 20, 40), outline=(255, 200, 60), width=8); text(d, (x, y + k * 125), "BAR", 88, (255, 255, 255))
    x, y = c(5); text(d, (x + 8, y + 10), "7", 470, (90, 0, 16)); text(d, (x, y), "7", 470, (240, 26, 52))
    x, y = c(6); p = [(x + (210 if k % 2 == 0 else 92) * math.sin(k * math.pi / 5), y - (210 if k % 2 == 0 else 92) * math.cos(k * math.pi / 5)) for k in range(10)]; d.polygon(p, fill=(255, 190, 40)); text(d, (x, y + 14), "WILD", 100, (110, 30, 0))
    x, y = c(7); d.polygon([(x - 200, y - 60), (x - 110, y - 165), (x + 110, y - 165), (x + 200, y - 60), (x, y + 195)], fill=(70, 215, 255)); d.polygon([(x - 90, y - 60), (x + 90, y - 60), (x, y + 195)], fill=(170, 240, 255)); d.polygon([(x - 200, y - 60), (x + 200, y - 60), (x + 110, y - 165), (x - 110, y - 165)], fill=(130, 228, 255))
    save(im.resize((1024, 512), Image.LANCZOS), "symbols")
def carpet():
    N = 1024; im = Image.new("RGB", (N, N), (20, 15, 34)); d = ImageDraw.Draw(im)
    for ox in (0, 512):
        for oy in (0, 512):
            c = RED if (ox + oy) % 1024 == 0 else BLUE; dk = tuple(int(v * .42) for v in c); X, Y = ox + 256, oy + 256
            d.polygon([(X, oy), (ox + 512, Y), (X, oy + 512), (ox, Y)], fill=(27, 20, 48)); 
            for k in range(3): r = 215 - k * 46; d.polygon([(X, Y - r), (X + r, Y), (X, Y + r), (X - r, Y)], outline=tuple(int(v * (1 - k * .25)) for v in dk), width=10)
            d.rounded_rectangle((X - 58, Y - 58, X + 58, Y + 58), 16, fill=dk); d.polygon([(X - 36, Y - 34), (X + 36, Y - 34), (X, Y + 8)], fill=(150, 146, 170))
            for sx, sy in ((0, 0),): d.ellipse((ox - 20, oy - 20, ox + 20, oy + 20), fill=(120, 92, 40))
    for q in ((1024, 0), (0, 1024), (1024, 1024)): d.ellipse((q[0] - 20, q[1] - 20, q[0] + 20, q[1] + 20), fill=(120, 92, 40))
    import numpy as np; a = np.asarray(im).astype(float); rng = np.random.default_rng(1); a *= rng.uniform(.8, 1.15, (N, N, 1)); save(Image.fromarray(a.clip(0, 255).astype("uint8")), "carpet")
def carpet_n():
    """normal map: looped yarn in rows, with the pattern's lines tufted higher. Tiles, like the carpet itself (2.6 m a side)"""
    import numpy as np
    N = 2048; rng = np.random.default_rng(7); y, x = np.mgrid[0:N, 0:N].astype(float); C = 192; s = N / C; row = np.floor(y / s); xs = x + (row % 2) * s / 2; cx = np.floor(xs / s).astype(int) % C; cy = row.astype(int) % C
    jx, jy, jh = (rng.uniform(-1, 1, (C, C)) for _ in range(3)); u = (xs / s) % 1 - .5 + jx[cy, cx] * .22; v = (y / s) % 1 - .5 + jy[cy, cx] * .22; r = np.sqrt((u * 1.05) ** 2 + (v * 1.05) ** 2) * 2; tuft = np.sqrt(np.clip(1 - r * r, 0, 1)) * (1 + .45 * jh[cy, cx])
    col = Image.open(os.path.join(out, "carpet.png")).convert("L").filter(ImageFilter.GaussianBlur(3)).resize((N, N), Image.BICUBIC); pile = np.clip(np.asarray(col).astype(float) / 70, 0, 1)
    f = np.fft.rfft2(rng.normal(size=(N, N))); ky = np.fft.fftfreq(N)[:, None] * N; kx = np.fft.rfftfreq(N)[None] * N; k = np.hypot(kx, ky); wear = np.fft.irfft2(f * np.exp(-(k / 14) ** 2), s=(N, N)); wear /= np.abs(wear).max(); fz = np.fft.irfft2(f * np.exp(-(k / 420) ** 2), s=(N, N)); fz /= fz.std()
    h = tuft * 3.8 + fz * .32 + pile * 13 + wear * 9; gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) / 2; gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) / 2; n = np.dstack([-gx * .85, gy * .85, np.ones_like(h)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
    save(Image.fromarray(((n * .5 + .5) * 255).round().astype("uint8")), "carpet_n")
def felt(name, base, title, lines, spots):
    """half-moon felt; image bottom = player side"""
    W, H = 2048, 1024; im = Image.new("RGB", (W, H), base); d = ImageDraw.Draw(im); lt = (235, 225, 190)
    d.arc((90, -934, W - 90, 934), 0, 180, fill=lt, width=6); 
    arctext(im, W / 2, -500, 905, title, 78, (255, 205, 90))
    for i, l in enumerate(lines): arctext(im, W / 2, -500, 1005 + i * 62, l, 40, lt)
    d = ImageDraw.Draw(im)
    for x, y, r, s in spots: d.ellipse((x - r, y - r, x + r, y + r), outline=lt, width=7); text(d, (x, y), s, 34 if len(s) > 4 else 46, lt)
    arrow_note(d, 330, 170, 60, RED); arrow_note(d, W - 330, 170, 60, BLUE)
    save(im.resize((1024, 512), Image.LANCZOS), name)
RO = [0, 32, 15, 19, 4, 21, 2, 25, 17, 34, 6, 27, 13, 36, 11, 30, 8, 23, 10, 5, 24, 16, 33, 1, 20, 14, 31, 9, 22, 18, 29, 7, 28, 12, 35, 3, 26]
REDS = {1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36}
def rcol(n): return (10, 130, 70) if n == 0 else (190, 18, 40) if n in REDS else (18, 18, 24)
def rwheel():
    N = 2048; c = N / 2; im = Image.new("RGB", (N, N), (60, 30, 16)); d = ImageDraw.Draw(im); st = 360 / 37
    for i, n in enumerate(RO):
        a = i * st - 90 - st / 2; d.pieslice((8, 8, N - 8, N - 8), a, a + st, fill=rcol(n), outline=(230, 190, 90), width=5)
    for i, n in enumerate(RO): th = math.radians(i * st - 90); rtext(im, (c + 920 * math.cos(th), c + 920 * math.sin(th)), str(n), 84, (255, 255, 255), -i * st)
    d = ImageDraw.Draw(im); d.ellipse((c - 820, c - 820, c + 820, c + 820), outline=(230, 190, 90), width=10); d.ellipse((c - 560, c - 560, c + 560, c + 560), fill=(74, 36, 18), outline=(230, 190, 90), width=14)
    for k in range(8): th = k * math.pi / 4; d.line((c, c, c + 540 * math.cos(th), c + 540 * math.sin(th)), fill=(110, 58, 28), width=16)
    save(im.resize((1024, 1024), Image.LANCZOS), "rwheel")
def rlayout():
    # 14 columns x 5 rows of 146px cells: col0 zero, 1-12 numbers, 13 column bets; row 3 dozens, row 4 outside
    U = 146; W, H = 14 * U, 5 * U; im = Image.new("RGB", (W, H), (8, 74, 58)); d = ImageDraw.Draw(im); lt = (240, 232, 205)
    def cell(x0, y0, x1, y1, s, fill=None, sz=62): d.rectangle((x0 * U, y0 * U, x1 * U, y1 * U), fill=fill, outline=lt, width=5); text(d, ((x0 + x1) * U / 2, (y0 + y1) * U / 2), s, sz, "white")
    cell(0, 0, 1, 3, "0", rcol(0), 90)
    for n in range(1, 37): x = (n - 1) // 3 + 1; y = 2 - (n - 1) % 3; cell(x, y, x + 1, y + 1, str(n), rcol(n), 72)
    for y in range(3): cell(13, y, 14, y + 1, "2:1")
    for k, s in enumerate(("1st 12", "2nd 12", "3rd 12")): cell(1 + k * 4, 3, 5 + k * 4, 4, s)
    for k, s in enumerate(("1-18", "EVEN", "RED", "BLACK", "ODD", "19-36")): cell(1 + k * 2, 4, 3 + k * 2, 5, s, rcol(1) if s == "RED" else rcol(2) if s == "BLACK" else None)
    save(im, "rlayout")
def craps():
    # 8 x 4 grid of zones, matches CrapsLogic zone table
    U = 250; W, H = 8 * U, 4 * U; im = Image.new("RGB", (W, H), (8, 62, 104)); d = ImageDraw.Draw(im); lt = (240, 232, 205); Y = (255, 205, 70)
    def z(x0, y0, x1, y1, s, sub="", c=lt, sz=80): d.rectangle((x0 * U + 8, y0 * U + 8, x1 * U - 8, y1 * U - 8), outline=lt, width=6); text(d, ((x0 + x1) * U / 2, (y0 + y1) * U / 2 - (24 if sub else 0)), s, sz, c); sub and text(d, ((x0 + x1) * U / 2, (y0 + y1) * U / 2 + 52), sub, 38, lt)
    for k, s in enumerate(("4", "5", "SIX", "8", "NINE", "10")): z(k, 0, k + 1, 1, s, "PLACE", Y, 100 if len(s) < 3 else 80)
    z(6, 0, 8, 1, "ANY SEVEN", "4 TO 1", (255, 80, 90), 70)
    z(0, 1, 6, 2, "FIELD   2 · 3 · 4 · 9 · 10 · 11 · 12", "2 PAYS DOUBLE   12 PAYS TRIPLE", Y, 74); z(6, 1, 8, 2, "ANY CRAPS", "7 TO 1", (255, 80, 90), 70)
    z(0, 2, 6, 3, "DON'T PASS BAR", "12 IS A PUSH", sz=90); z(6, 2, 8, 3, "YO ELEVEN", "15 TO 1", (255, 80, 90), 70)
    z(0, 3, 8, 4, "PASS LINE", "", "white", 150); save(im.resize((1600, 800), Image.LANCZOS), "craps")
def sicbo():
    U = 250; W, H = 8 * U, 4 * U; im = Image.new("RGB", (W, H), (96, 14, 40)); d = ImageDraw.Draw(im); lt = (245, 230, 200)
    def z(x0, y0, x1, y1, s, sub, sz=90): d.rectangle((x0 * U + 8, y0 * U + 8, x1 * U - 8, y1 * U - 8), outline=(255, 200, 90), width=6); text(d, ((x0 + x1) * U / 2, (y0 + y1) * U / 2 - 24), s, sz, lt); text(d, ((x0 + x1) * U / 2, (y0 + y1) * U / 2 + 58), sub, 36, (255, 200, 90))
    z(0, 0, 2, 1, "SMALL", "4-10 · 1:1"); z(2, 0, 4, 1, "ODD", "1:1"); z(4, 0, 6, 1, "EVEN", "1:1"); z(6, 0, 8, 1, "BIG", "11-17 · 1:1")
    P = {4: 60, 5: 30, 6: 18, 7: 12, 8: 8, 9: 7, 10: 6, 11: 6, 12: 7, 13: 8, 14: 12, 15: 18, 16: 30, 17: 60}
    for i, (n, p) in enumerate(P.items()): z(i % 8, 1 + i // 8, i % 8 + 1, 2 + i // 8, str(n), f"{p}:1", 100)
    z(6, 2, 8, 3, "ANY TRIPLE", "30:1", 70)
    for n in range(6): z(n, 3, n + 1, 4, "· " + str(n + 1) + " ·", "1:1 2:1 3:1", 90)
    z(6, 3, 8, 4, "BEAT SIC BO", "TRIPLES BEAT SMALL / BIG", 60); save(im.resize((1600, 800), Image.LANCZOS), "sicbo")
BIG = [1, 2, 1, 5, 1, 2, 1, 10, 1, 2, 1, 5, 1, 2, 1, 20, 1, 2, 1, 5, 1, 2, 1, 10, 1, 2, 1, 40, 1, 2, 1, 5, 1, 2, 1, 10, 1, 2, 5, 1, 2, 1, 20, 1, 2, 5, 1, 2, 1, 5, 1, 2, 10, 45]
def bigsix():
    N = 2048; c = N / 2; im = Image.new("RGB", (N, N), (20, 16, 34)); d = ImageDraw.Draw(im); st = 360 / len(BIG)
    C = {1: (32, 98, 190), 2: (190, 28, 56), 5: (120, 44, 190), 10: (16, 150, 110), 20: (230, 130, 20), 40: (245, 200, 40), 45: (240, 240, 250)}
    for i, n in enumerate(BIG): a = i * st - 90 - st / 2; d.pieslice((6, 6, N - 6, N - 6), a, a + st, fill=C[n], outline=(250, 220, 140), width=5)
    for i, n in enumerate(BIG): th = math.radians(i * st - 90); rtext(im, (c + 900 * math.cos(th), c + 900 * math.sin(th)), {40: "40", 45: "BS"}.get(n, str(n)), 74, (20, 20, 30) if n >= 40 else (255, 255, 255), -i * st)
    d = ImageDraw.Draw(im); d.ellipse((c - 600, c - 600, c + 600, c + 600), fill=(18, 14, 34), outline=(250, 220, 140), width=16)
    saber(d, c - 260, c + 300, c + 260, c - 330, RED, 34); saber(d, c + 260, c + 300, c - 260, c - 330, BLUE, 34); save(im.resize((1024, 1024), Image.LANCZOS), "bigsix")
def digits():
    U = 102; im = Image.new("RGB", (10 * U + 4, 10 * U + 4), (120, 120, 120)); d = ImageDraw.Draw(im)
    for n in range(100):
        x, y = n % 10 * U, n // 10 * U; d.rounded_rectangle((x + 4, y + 4, x + U - 4, y + U - 4), 14, fill=(150, 150, 150), outline=(215, 215, 215), width=3); n and text(d, (x + U / 2, y + U / 2), {97: "?", 98: "X", 99: "*"}.get(n, str(n)), 58, "white")
    save(im, "digits")
def chip():
    N = 512; c = 256; im = Image.new("RGB", (N, N), (255, 255, 255)); d = ImageDraw.Draw(im); g = 205
    d.ellipse((0, 0, N, N), fill=(g, g, g))
    for k in range(8): d.pieslice((0, 0, N, N), k * 45 - 9, k * 45 + 9, fill="white")
    d.ellipse((60, 60, 452, 452), fill=(120, 120, 120), outline="white", width=8); d.ellipse((110, 110, 402, 402), fill=(225, 225, 225))
    d.polygon([(c - 90, c - 80), (c + 90, c - 80), (c, c + 40)], fill=(90, 90, 90)); d.rounded_rectangle((c - 120, c - 115, c + 120, c + 115), 40, outline=(90, 90, 90), width=14); save(im.resize((256, 256), Image.LANCZOS), "chip")
G, B_, M, T, O = (10, 84, 62), (12, 44, 104), (96, 16, 44), (58, 24, 96), (24, 70, 84)
J = dict(cards=cards, symbols=symbols, carpet=carpet, carpet_n=carpet_n, rwheel=rwheel, rlayout=rlayout, craps=craps, sicbo=sicbo, bigsix=bigsix, digits=digits, chip=chip,
 felt_bj=lambda: felt("felt_bj", G, "BLACKJACK PAYS 3 TO 2", ["DEALER MUST STAND ON ALL 17s"], [(1024, 830, 92, "BET")]),
 felt_bac=lambda: felt("felt_bac", M, "BACCARAT", ["TIE PAYS 8 TO 1  ·  BANKER PAYS 0.95 TO 1"], [(560, 700, 88, "PLAYER"), (1024, 830, 88, "TIE"), (1488, 700, 88, "BANKER")]),
 felt_holdem=lambda: felt("felt_holdem", B_, "CASINO HOLD'EM", ["DEALER QUALIFIES WITH A PAIR OF 4s"], [(900, 820, 88, "ANTE"), (1148, 820, 88, "CALL")]),
 felt_tcp=lambda: felt("felt_tcp", T, "THREE CARD POKER", ["DEALER PLAYS WITH QUEEN HIGH OR BETTER"], [(780, 800, 82, "PAIR+"), (1024, 830, 82, "ANTE"), (1268, 800, 82, "PLAY")]),
 felt_hilo=lambda: felt("felt_hilo", O, "HIGHER OR LOWER", ["CASH OUT ANY TIME  ·  TIES LOSE"], [(1024, 830, 92, "BET")]))
J[job]()
