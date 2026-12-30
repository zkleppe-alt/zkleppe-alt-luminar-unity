# Paints the crypt's own pictures (Assets/Luminar/Art/Valley/crypt*.jpg|png), inked and shaded like the artist's Hearthvale stone. His pictures of the same names replace them.
# python3 Tools/art/crypt.py Assets/Luminar/Art/Valley
import sys, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
out = sys.argv[1]; R = random.Random(11)
hx = lambda h: tuple(int(h[i:i + 2], 16) for i in (1, 3, 5)); mix = lambda a, b, t: tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))
INK = hx('#241d1c')
def stone(d, pts, col, w=5, light=0.30, facets=5, wrapN=None):   # one stone: ink round it, a lit top-left edge, a shaded foot, a few flat facets of the brush
    offs = [(0, 0)] if not wrapN else [(a, b) for a in (-wrapN[0], 0, wrapN[0]) for b in (-wrapN[1], 0, wrapN[1])]
    xs = [p[0] for p in pts]; ys = [p[1] for p in pts]; cx, cy = sum(xs) / len(xs), sum(ys) / len(ys); bw, bh = max(xs) - min(xs), max(ys) - min(ys)
    fac = []
    for _ in range(facets):
        x, y = R.uniform(min(xs) + bw * .15, max(xs) - bw * .15), R.uniform(min(ys) + bh * .2, max(ys) - bh * .2); r = min(95, min(bw, bh) * R.uniform(.12, .30)); n = R.randint(4, 6); a0 = R.random() * 6.28
        fac.append(([(x + math.cos(a0 + k * 6.283 / n) * r * R.uniform(.7, 1.4) * 1.3, y + math.sin(a0 + k * 6.283 / n) * r * R.uniform(.6, 1.1)) for k in range(n)], mix(col, R.choice([(255, 246, 226), (40, 34, 44)]), R.uniform(.05, .13))))
    cr = None
    if R.random() < .22:
        x, y = R.uniform(min(xs) + bw * .2, max(xs) - bw * .2), min(ys) + bh * .06; cr = [(x, y)]
        for _ in range(R.randint(2, 4)): x += R.uniform(-.16, .16) * bw; y += bh * R.uniform(.12, .24); cr.append((x, y))
    for ox, oy in offs:
        q = [(x + ox, y + oy) for x, y in pts]
        if wrapN and (max(p[0] for p in q) < -30 or min(p[0] for p in q) > wrapN[0] + 30 or max(p[1] for p in q) < -30 or min(p[1] for p in q) > wrapN[1] + 30): continue
        d.polygon(q, fill=INK); s = lambda k, dx=0, dy=0: [(cx + ox + (x - cx) * (1 - k * 2 / max(bw, 1)) + dx, cy + oy + (y - cy) * (1 - k * 2 / max(bh, 1)) + dy) for x, y in pts]
        d.polygon(s(w * .6), fill=mix(col, (30, 24, 34), .34)); d.polygon(s(w * 1.3, -w * .35, -w * .6), fill=mix(col, (255, 244, 220), light)); d.polygon(s(w * 2.1, w * .1, w * .1), fill=col)
        for f, c in fac: d.polygon([(x + ox, y + oy) for x, y in f], fill=c)
        if cr: d.line([(x + ox, y + oy) for x, y in cr], fill=mix(col, INK, .75), width=max(2, int(w * .5)))
def corner(x0, y0, x1, y1, j, c=None):   # a block with worn corners
    c = c if c is not None else min(x1 - x0, y1 - y0) * .12; J = lambda: R.uniform(-j, j)
    return [(x0 + c + J(), y0 + J()), (x1 - c + J(), y0 + J()), (x1 + J(), y0 + c + J()), (x1 + J(), y1 - c + J()), (x1 - c + J(), y1 + J()), (x0 + c + J(), y1 + J()), (x0 + J(), y1 - c + J()), (x0 + J(), y0 + c + J())]
def moss(d, N, n, cols, lo=4, hi=12, at=None):
    for _ in range(n):
        x, y = at() if at else (R.random() * N[0], R.random() * N[1]); c = R.choice(cols)
        for _ in range(R.randint(4, 9)):
            r = R.uniform(lo, hi); px, py = x + R.gauss(0, hi * 1.3), y + R.gauss(0, hi * .7)
            for ox in (-N[0], 0, N[0]):
                for oy in (-N[1], 0, N[1]): d.ellipse([px + ox - r, py + oy - r * .7, px + ox + r, py + oy + r * .7], fill=mix(c, (30, 40, 20), R.uniform(0, .3)))
def soft(im, blur=1.1, grain=5):
    a = np.asarray(im.filter(ImageFilter.GaussianBlur(blur)).convert('RGB')).astype(float); g = np.random.default_rng(3).normal(0, grain, a.shape[:2])[..., None]; return Image.fromarray(np.clip(a + g, 0, 255).astype('uint8'))
def save(im, name, size, q=88): soft(im).resize(size, Image.LANCZOS).save(f'{out}/{name}.jpg', quality=q)
MOSS = [hx('#6b7a34'), hx('#7f8f3e'), hx('#55682f')]
# --- the floor: big worn flags, laid broken ---
N = 1536; im = Image.new('RGB', (N, N), INK); d = ImageDraw.Draw(im); y = 0; rows = [300, 250, 330, 280, 376]
for r, h in enumerate(rows):
    ws = []; t = 0
    while t < N - 260: w = R.randint(230, 430); ws.append(w); t += w
    ws[-1] += N - t; x = R.randint(0, 200)
    for w in ws: stone(d, corner(x + 3, y + 3, x + w - 3, y + h - 3, 5, 16), mix(hx(R.choice(['#8d8780', '#96907f', '#857f7c', '#9a9184', '#7e7a7c'])), hx('#8a847c'), .3), 6, .20, 6, (N, N)); x += w
    y += h
moss(d, (N, N), 26, MOSS, 4, 9, lambda: (R.random() * N, sum(rows[:R.randint(0, 4)]) + R.uniform(-4, 4))); save(im, 'cryptfloor', (1024, 1024))
# --- the vault: small rough stones on edge, darker ---
im = Image.new('RGB', (N, N), hx('#1d1819')); d = ImageDraw.Draw(im); h = N / 12
for r in range(12):
    x = (r % 2) * 60 + R.randint(0, 30); t = 0; ws = []
    while t < N - 190: w = R.randint(120, 200); ws.append(w); t += w
    ws[-1] += N - t
    for w in ws: stone(d, corner(x + 3, r * h + 3, x + w - 3, r * h + h - 3, 4, 14), hx(R.choice(['#6d6764', '#76706a', '#645f60', '#7c756c'])), 5, .16, 3, (N, N)); x += w
save(im, 'cryptvault', (1024, 1024))
# --- bones: skulls in rows between stacked thigh-bones ---
BONE = [hx('#d9caa2'), hx('#cbb98e'), hx('#e2d6b4'), hx('#c2ae83')]
def skull(d, x, y, s, W):
    c = R.choice(BONE); t = R.uniform(-.12, .12); jaw = R.random() < .6
    for ox in (-W, 0, W):
        X = x + ox; E = lambda a, b, c1, e, f: d.ellipse([X + a * s + t * s * b - c1 * s, y + b * s - e * s, X + a * s + t * s * b + c1 * s, y + b * s + e * s], fill=f)
        E(0, -.10, 1.0, .92, INK); E(0, .62, .60, .46, INK); E(0, -.10, .92, .84, mix(c, (90, 60, 40), .30)); E(-.08, -.18, .80, .70, c); E(-.22, -.38, .42, .30, mix(c, (255, 250, 230), .45)); E(0, .58, .50, .36, mix(c, (90, 60, 40), .16))
        for k in (-1, 1): E(.38 * k, .10, .27, .27, INK); E(.38 * k + .05, .16, .15, .13, hx('#4a3428')); E(.74 * k, .30, .17, .13, mix(c, (90, 60, 40), .3))
        d.polygon([(X - s * .10, y + s * .50), (X, y + s * .28), (X + s * .10, y + s * .50)], fill=INK)
        for k in range(-3, 4): d.line([(X + k * s * .11, y + s * .66), (X + k * s * .11, y + s * .88)], fill=INK, width=max(2, int(s * .035)))
        d.line([(X - s * .38, y + s * .76), (X + s * .38, y + s * .76)], fill=INK, width=max(2, int(s * .035)))
W, Hh = 1536, 1536; im = Image.new('RGB', (W, Hh), hx('#1a1312')); d = ImageDraw.Draw(im); band = Hh / 3
for b in range(3):
    y0 = b * band
    for r in range(4):   # the ends of thigh-bones, packed like cordwood
        for k in range(20):
            x = (k + (r % 2) * .5) * W / 20 + R.uniform(-6, 6); y = y0 + 34 + r * 62 + R.uniform(-5, 5); c = R.choice(BONE); r0 = R.uniform(27, 34)
            for ox in (-W, 0, W):
                for e, f in ((1.12, INK), (.98, mix(c, (90, 60, 40), .35))): d.ellipse([x + ox - r0 * e * 1.15, y - r0 * e, x + ox + r0 * e * 1.15, y + r0 * e], fill=f)
                for q in (-1, 1): d.ellipse([x + ox + q * r0 * .5 - r0 * .55, y - r0 * .62, x + ox + q * r0 * .5 + r0 * .55, y + r0 * .46], fill=c); d.ellipse([x + ox + q * r0 * .5 - r0 * .38, y - r0 * .52, x + ox + q * r0 * .5 + r0 * .1, y - r0 * .1], fill=mix(c, (255, 250, 230), .5))
    for k in range(7): skull(d, (k + .5) * W / 7 + R.uniform(-5, 5), y0 + band - 122 + R.uniform(-4, 4), 100, W)
save(im, 'cryptbones', (1024, 1024))
# --- carving helpers: cut into the stone (dark above-left, light below-right) ---
def cut(d, shape, col, w=6):
    shape(d, -w * .5, -w * .7, mix(col, INK, .80)); shape(d, w * .6, w * .8, mix(col, (255, 246, 224), .42)); shape(d, 0, 0, mix(col, INK, .50))
def cross(cx, cy, h, t):
    def f(d, ox, oy, c):
        a = t / 2; w = h * .31; yb = cy - h * .16
        d.polygon([(cx + ox + x, y + oy) for x, y in [(-a, cy - h / 2), (a, cy - h / 2), (a, yb - a), (w, yb - a * 1.5), (w, yb + a * 1.5), (a, yb + a), (a * 1.35, cy + h / 2), (-a * 1.35, cy + h / 2), (-a, yb + a), (-w, yb + a * 1.5), (-w, yb - a * 1.5), (-a, yb - a)]], fill=c)
    return f
def crook(cx, cy, h, t, side=1):
    def f(d, ox, oy, c):
        r = h * .16; pts = [(cx, cy + h / 2), (cx, cy - h / 2 + r)] + [(cx + side * (r - math.cos(a) * r), cy - h / 2 + r - math.sin(a) * r) for a in [k * math.pi * 1.25 / 14 for k in range(15)]]
        d.line([(x + ox, y + oy) for x, y in pts], fill=c, width=int(t), joint='curve')
        for x, y in (pts[0], pts[-1]): d.ellipse([x + ox - t / 2, y + oy - t / 2, x + ox + t / 2, y + oy + t / 2], fill=c)
    return f
SLAB = hx('#a39a8a')
def slab(w, h, col=SLAB, pieces=1):
    im = Image.new('RGB', (w, h), INK); d = ImageDraw.Draw(im); stone(d, corner(4, 4, w - 4, h - 4, 3, 26), col, 10, .30, 16); return im, d
# --- a tomb's lid, from above: a border, a cross, a crook either side ---
im, d = slab(720, 1500); cut(d, lambda d, x, y, c: d.rounded_rectangle([62 + x, 62 + y, 658 + x, 1438 + y], 30, outline=c, width=13), SLAB); cut(d, cross(360, 720, 980, 104), SLAB, 9)
for s in (-1, 1): cut(d, crook(360 + s * 170, 1090, 400, 28, s), SLAB, 6)
moss(d, (720, 1500), 9, MOSS, 5, 13, lambda: (R.choice([20, 700]) + R.uniform(-16, 16), R.random() * 1500)); save(im, 'cryptlid', (480, 1000))
# --- a tomb's side: an arcade of little round arches, a lamb or a cross in each ---
im, d = slab(1800, 600)
for k in range(5):
    x = 200 + k * 350
    def arch(d, ox, oy, c, x=x): d.rectangle([x - 118 + ox, 260 + oy, x + 118 + ox, 520 + oy], fill=c); d.pieslice([x - 118 + ox, 142 + oy, x + 118 + ox, 378 + oy], 180, 360, fill=c)
    cut(d, arch, SLAB, 9); d.rectangle([x - 100, 262, x + 100, 506], fill=mix(SLAB, INK, .32)); d.pieslice([x - 100, 162, x + 100, 362], 180, 360, fill=mix(SLAB, INK, .32)); c = mix(SLAB, (255, 246, 224), .22)
    if k % 2: cross(x + 4, 348, 270, 34)(d, 5, 7, mix(SLAB, INK, .7)); cross(x + 4, 348, 270, 34)(d, 0, 0, c)
    else:   # a lamb at rest
        for ox, oy, q in ((6, 8, mix(SLAB, INK, .72)), (0, 0, c)):
            for a in range(10): px, py = x + 14 + math.cos(a * .63) * 50, 436 + math.sin(a * .63) * 24; d.ellipse([px - 25 + ox, py - 23 + oy, px + 25 + ox, py + 23 + oy], fill=q)
            for lx in (-34, 2, 40): d.rounded_rectangle([x + lx + ox, 468 + oy, x + lx + 30 + ox, 486 + oy], 8, fill=q)
            d.ellipse([x - 78 + ox, 356 + oy, x - 22 + ox, 404 + oy], fill=q); d.polygon([(x - 80 + ox, 382 + oy), (x - 66 + ox, 432 + oy), (x - 42 + ox, 432 + oy), (x - 30 + ox, 388 + oy)], fill=q); d.ellipse([x - 30 + ox, 380 + oy, x + 6 + ox, 396 + oy], fill=q); d.ellipse([x - 100 + ox, 380 + oy, x - 70 + ox, 394 + oy], fill=q)
        d.ellipse([x - 70, 392, x - 62, 400], fill=INK); d.ellipse([x - 48, 392, x - 40, 400], fill=INK); d.ellipse([x - 62, 422, x - 48, 430], fill=mix(SLAB, INK, .6))
cut(d, lambda d, x, y, c: (d.line([(40 + x, 92 + y), (1760 + x, 92 + y)], fill=c, width=10), d.line([(40 + x, 556 + y), (1760 + x, 556 + y)], fill=c, width=10)), SLAB); save(im, 'cryptside', (1024, 341))
# --- a carved band that repeats: cross, vine, cross ---
C2 = hx('#c9b893'); im = Image.new('RGB', (1024, 256), INK); d = ImageDraw.Draw(im); d.rectangle([0, 8, 1024, 248], fill=mix(C2, INK, .25)); d.rectangle([0, 14, 1024, 226], fill=C2); d.rectangle([0, 14, 1024, 28], fill=mix(C2, (255, 246, 224), .5))
for x in (0, 512, 1024): d.line([(x, 8), (x, 248)], fill=INK, width=5)
def vine(d, ox, oy, c):
    p = [(x, 128 + 44 * math.sin(x / 512 * 2 * math.pi)) for x in range(-20, 1050, 8)]; d.line([(x + ox, y + oy) for x, y in p], fill=c, width=13, joint='curve')
    for k in range(8): x = 64 + k * 128; s = -1 if k % 2 else 1; y = 128 + 44 * math.sin(x / 512 * 2 * math.pi); d.ellipse([x - 26 + ox, y + s * 34 - 17 + oy, x + 26 + ox, y + s * 34 + 17 + oy], fill=c)
cut(d, vine, C2, 6)
for x in (256, 768): d.ellipse([x - 78, 50, x + 78, 206], fill=C2, outline=mix(C2, INK, .6), width=7); cut(d, cross(x, 128, 122, 26), C2, 5)
save(im, 'cryptband', (1024, 256))
# --- a tablet: a cross over lines of old writing ---
im, d = slab(720, 960, hx('#aca18c')); cut(d, cross(360, 235, 270, 44), SLAB, 7)
for r in range(8):
    x = 110
    while x < 590: w = R.randint(34, 96); w = min(w, 612 - x); (lambda x=x, w=w, r=r: cut(d, lambda d, ox, oy, c: d.line([(x + ox, 440 + r * 56 + oy), (x + w + ox, 440 + r * 56 + oy)], fill=c, width=13), SLAB, 4))(); x += w + 26
save(im, 'crypttablet', (480, 640))
# --- the seal in the hall floor: a crook and a cross in a ring of flags ---
im = Image.new('RGB', (1400, 1400), INK); d = ImageDraw.Draw(im); G = hx('#8d8780'); d.rectangle([0, 0, 1400, 1400], fill=G)
for k in range(20):
    a0, a1 = k * math.pi / 10 + .012, (k + 1) * math.pi / 10 - .012; pts = [(700 + math.cos(a0 + (a1 - a0) * t / 5) * 690, 700 + math.sin(a0 + (a1 - a0) * t / 5) * 690) for t in range(6)] + [(700 + math.cos(a1 - (a1 - a0) * t / 5) * 520, 700 + math.sin(a1 - (a1 - a0) * t / 5) * 520) for t in range(6)]; stone(d, pts, hx(['#b8a377', '#8d8780'][k % 2]), 7, .22, 3)
d.ellipse([186, 186, 1214, 1214], fill=INK); d.ellipse([194, 194, 1206, 1206], fill=hx('#9c9282')); d.ellipse([230, 230, 1170, 1170], outline=mix(hx('#c9a24a'), INK, .15), width=16)
for f, w in ((cross(700, 700, 780, 96), 9),): cut(d, f, hx('#9c9282'), w); f(d, 0, 0, hx('#b98f3e')); cross(692, 692, 740, 52)(d, 0, 0, hx('#dcb765'))
for s in (-1, 1): cut(d, crook(700 + s * 190, 880, 380, 32, s), hx('#9c9282'), 6)
m = Image.new('L', (1400, 1400), 0); ImageDraw.Draw(m).ellipse([6, 6, 1394, 1394], fill=255); im = soft(im).convert('RGBA'); im.putalpha(m); im.resize((1024, 1024), Image.LANCZOS).save(f'{out}/cryptseal.png')
# --- plain bone, iron, a wrapped shroud ---
a = Image.new('RGB', (512, 256), hx('#d3c49c')); d = ImageDraw.Draw(a)
for _ in range(120): x, y = R.random() * 512, R.random() * 256; d.ellipse([x - 30, y - 8, x + 30, y + 8], fill=mix(hx('#d3c49c'), R.choice([(255, 250, 230), (120, 90, 60)]), R.uniform(.05, .2)))
save(a, 'cryptbone', (256, 128))
a = Image.new('RGB', (512, 512), hx('#3a3a42')); d = ImageDraw.Draw(a)
for _ in range(260): x, y = R.random() * 512, R.random() * 512; w = R.uniform(10, 46); d.ellipse([x - w, y - w * .4, x + w, y + w * .4], fill=mix(hx('#3a3a42'), R.choice([(120, 124, 140), (20, 18, 24), (120, 70, 44)]), R.uniform(.06, .24)))
save(a, 'cryptiron', (256, 256))
for nm, c in (('cryptred', '#a92a24'), ('cryptblue', '#2c54b0'), ('cryptdark', '#120e10')):
    a = Image.new('RGB', (256, 256), hx(c)); d = ImageDraw.Draw(a)
    for _ in range(0 if nm == 'cryptdark' else 90): x, y = R.random() * 256, R.random() * 256; w = R.uniform(10, 40); d.polygon([(x - w, y), (x, y - w * .25), (x + w, y), (x, y + w * .3)], fill=mix(hx(c), R.choice([(255, 220, 190), (30, 10, 30)]), R.uniform(.05, .16)))
    save(a, nm, (128, 128))
L = hx('#cdbf9f'); a = Image.new('RGB', (1024, 512), L); d = ImageDraw.Draw(a)
for k in range(17):
    x = k * 64; s = 40 if k % 2 else -40; d.polygon([(x, 0), (x + 70, 0), (x + 70 + s, 512), (x + s, 512)], fill=mix(L, (255, 248, 226) if k % 2 else (120, 96, 70), .16)); d.line([(x, 0), (x + s, 512)], fill=mix(L, INK, .55), width=5); d.line([(x + 7, 0), (x + s + 7, 512)], fill=mix(L, (255, 250, 232), .6), width=4)
save(a, 'cryptshroud', (512, 256))
# --- a web, for a corner and across a way (cut out) ---
im = Image.new('RGBA', (1024, 1024), (230, 226, 214, 0)); d = ImageDraw.Draw(im); P = lambda a, r: (512 + math.cos(a) * r, 512 + math.sin(a) * r); K = 14; jit = [R.uniform(-.1, .1) for _ in range(K)]
for k in range(K): d.line([(512, 512), P(k * 6.283 / K + jit[k], 720)], fill=(236, 232, 222, 255), width=7)
for r in range(1, 15):
    for k in range(K):
        a, b = k * 6.283 / K + jit[k], (k + 1) * 6.283 / K + jit[(k + 1) % K]; r0 = r * 48; d.line([P(a, r0), P((a + b) / 2, r0 * .88), P(b, r0)], fill=(232, 228, 218, 255), width=6 if r < 9 else 7, joint='curve')
im.save(f'{out}/cryptweb.png')
# --- the brothers' library: a shelf's width of old books, spine to spine (it repeats) ---
im = Image.new('RGB', (1536, 384), hx('#1b1312')); d = ImageDraw.Draw(im); x = 0; gold = hx('#c9a24a'); BK = [hx(c) for c in ('#7c2f28', '#2f4a68', '#4f5c30', '#75522a', '#5b3150', '#8c6b3a', '#39344a', '#6e3436', '#a08a5c', '#2f5a52')]
while x < 1536 - 20:
    w = min(R.randint(44, 96), 1536 - x); w = 1536 - x if 1536 - x - w < 40 else w; top = R.randint(26, 118); c = R.choice(BK); lean = 0
    if R.random() < .07: x += w; continue   # a gap, where one's been taken down
    d.rounded_rectangle([x + 1, top, x + w - 1, 382], 9, fill=INK); d.rounded_rectangle([x + 5, top + 5, x + w - 5, 382], 7, fill=mix(c, (20, 14, 20), .30)); d.rectangle([x + 8, top + 10, x + w - 13, 380], fill=c); d.rectangle([x + 9, top + 12, x + 9 + w * .16, 378], fill=mix(c, (255, 240, 214), .32)); d.rectangle([x + w * .70, top + 12, x + w - 12, 378], fill=mix(c, (24, 14, 24), .22))
    for k in range(R.randint(2, 4)):
        y = top + 34 + k * (330 - top) / 4; d.rectangle([x + 6, y, x + w - 6, y + 9], fill=mix(c, INK, .55)); d.rectangle([x + 6, y, x + w - 8, y + 4], fill=mix(c, (255, 240, 214), .35))
    if R.random() < .6: y = top + (384 - top) * .36; d.rectangle([x + 14, y, x + w - 16, y + 40], fill=mix(gold, c, .15)); d.line([(x + 18, y + 13), (x + w - 20, y + 13)], fill=mix(gold, INK, .6), width=4); d.line([(x + 18, y + 26), (x + w - 26, y + 26)], fill=mix(gold, INK, .6), width=4)
    if R.random() < .3: y = 330; d.line([(x + w / 2, y - 16), (x + w / 2, y + 22)], fill=gold, width=6); d.line([(x + w / 2 - 11, y - 4), (x + w / 2 + 11, y - 4)], fill=gold, width=6)
    x += w
save(im, 'cryptbooks', (1024, 256))
# --- an open book: two pages of a hand, a red letter ---
P1 = hx('#e8dab2'); im = Image.new('RGB', (1024, 704), hx('#5a2c22')); d = ImageDraw.Draw(im)
for s in (0, 1):
    x0 = 26 + s * 486; d.rectangle([x0, 22, x0 + 486, 682], fill=INK); d.rectangle([x0 + 4, 26, x0 + 482, 678], fill=P1); g0 = x0 + 482 if s == 0 else x0 + 4
    for k in range(9): q = g0 - k * 7 if s == 0 else g0 + k * 7; d.line([(q, 26), (q, 678)], fill=mix(P1, (110, 78, 48), .5 - k * .055), width=8)
    d.rectangle([x0 + 60, 84, x0 + 132, 162], fill=hx('#a5322a')); d.line([(x0 + 96, 96), (x0 + 96, 150)], fill=gold, width=9); d.line([(x0 + 76, 114), (x0 + 116, 114)], fill=gold, width=9)
    for r in range(12):
        y = 96 + r * 45; x = x0 + (150 if r < 2 else 60)
        while x < x0 + 404: w = min(R.randint(22, 66), x0 + 424 - x); d.line([(x, y), (x + w, y)], fill=mix(INK, P1, .25), width=9); x += w + 14
save(im, 'cryptpage', (512, 352))
