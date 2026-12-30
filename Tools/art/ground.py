# Paints the stand-in ground and water tiles (Assets/Luminar/Art/Ground): 1024 px, seamless, brush strokes in the valley's colours. The artist's own pictures of the same names replace them.
# python3 Tools/art/ground.py Assets/Luminar/Art/Ground
import sys, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
out = sys.argv[1]; N = 1024; S = 2
def mix(a, b, t): return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))
def hexc(h): return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5))
def noise(seed, cells, amp):   # soft patches that wrap
    r = np.random.default_rng(seed); g = r.random((cells, cells)); g = np.tile(g, (3, 3)); im = Image.fromarray((g * 255).astype('uint8')).resize((N * 3, N * 3), Image.BICUBIC).crop((N, N, 2 * N, 2 * N)); return (np.asarray(im) / 255 - 0.5) * 2 * amp
def base(col, seed):
    a = np.ones((N, N, 3)) * np.array(col); n = noise(seed, 5, 0.09) + noise(seed + 1, 13, 0.05); return Image.fromarray(np.clip(a * (1 + n[..., None]), 0, 255).astype('uint8'))
def wrap(draw, pts, fill, w=None):
    for dx in (-N, 0, N):
        for dy in (-N, 0, N):
            q = [(x + dx, y + dy) for x, y in pts]
            if max(p[0] for p in q) < -20 or min(p[0] for p in q) > N + 20 or max(p[1] for p in q) < -20 or min(p[1] for p in q) > N + 20: continue
            draw.polygon(q, fill=fill) if w is None else draw.line(q, fill=fill, width=w, joint='curve')
def blades(im, cols, count, lo, hi, rnd, lean=0.35):
    d = ImageDraw.Draw(im)
    for _ in range(count):   # tufts of three to five tapered strokes
        x, y = rnd.random() * N, rnd.random() * N; c = rnd.choice(cols)
        for k in range(rnd.randint(3, 5)):
            l = rnd.uniform(lo, hi); a = rnd.gauss(0, lean); w = rnd.uniform(3.0, 5.5); bx = x + rnd.uniform(-9, 9); tip = (bx + math.sin(a) * l, y - math.cos(a) * l); mid = (bx + math.sin(a * 0.4) * l * 0.55, y - l * 0.55)
            wrap(d, [(bx - w / 2, y), (mid[0] - w / 2.6, mid[1]), tip, (mid[0] + w / 2.6, mid[1]), (bx + w / 2, y)], mix(c, (255, 255, 210) if k == 0 else (30, 50, 20), 0.10 if k == 0 else 0.05 * k))
    return im
def dabs(im, cols, count, lo, hi, rnd, flat=0.6, edge=None):   # loaded-brush dabs: soil, sand, moss, stone faces
    d = ImageDraw.Draw(im)
    for _ in range(count):
        x, y, r = rnd.random() * N, rnd.random() * N, rnd.uniform(lo, hi); a0 = rnd.random() * 6.28; n = rnd.randint(6, 9); ph = [rnd.uniform(0.75, 1.15) for _ in range(n)]
        def ring(k, ox=0, oy=0): return [(x + ox + math.cos(a0 + i * 6.283 / n) * r * ph[i] * k, y + oy + math.sin(a0 + i * 6.283 / n) * r * ph[i] * flat * k) for i in range(n)]
        c = rnd.choice(cols)
        if edge: wrap(d, ring(1.10, 1, 2), edge)
        wrap(d, ring(1.0), c)
        if edge: wrap(d, ring(0.62, -r * 0.12, -r * 0.14), mix(c, (255, 250, 230), 0.16))
    return im
def save(im, name, blur=0.6): im.filter(ImageFilter.GaussianBlur(blur)).convert('RGB').save(f'{out}/{name}.jpg', quality=90)
R = random.Random(4)
def grass(name, b, cols, count=2600, lo=16, hi=40, extra=None):
    im = dabs(base(b, len(name)), [mix(b, c, 0.45) for c in cols], 420, 14, 46, R); im = blades(im, cols, count, lo, hi, R)
    if extra: extra(im)
    save(im, name)
H = lambda *h: [hexc(x) for x in h]
def daisies(im):
    d = ImageDraw.Draw(im)
    for _ in range(16):
        x, y = R.random() * N, R.random() * N
        for k in range(5): a = k * 1.2566; wrap(d, [(x + math.cos(a + t) * r, y + math.sin(a + t) * r) for t, r in ((-0.45, 3), (-0.3, 8), (0.3, 8), (0.45, 3))], (250, 248, 236))
        wrap(d, [(x + math.cos(t) * 3.2, y + math.sin(t) * 3.2) for t in (0, 1, 2, 3, 4, 5)], (240, 196, 62))
grass('meadow', hexc('#789a48'), H('#8fb552', '#6a9038', '#a5c562', '#5d8434', '#86ab4a'), extra=daisies)
grass('fell_grass', hexc('#6f8a48'), H('#7f9a50', '#5f7c3c', '#97a85c', '#566f38', '#a9ad6a'), 2200, 20, 52)
grass('dry_scrub', hexc('#b09c66'), H('#c2ad72', '#9d8a56', '#d0bd84', '#8c7b4a'), 1300, 18, 44)
grass('marsh', hexc('#55643f'), H('#66774a', '#475537', '#7a8653', '#3d4c35', '#6d6f45'), 2000, 20, 56)
im = dabs(base(hexc('#3f5a2f'), 9), H('#4a6636', '#375028', '#5b6c34', '#2f4726'), 700, 10, 34, R); im = dabs(im, H('#8a6a35', '#a07a3a', '#75552c', '#6d7a36'), 420, 6, 13, R, 0.5); save(blades(im, H('#56773a', '#44622f'), 420, 14, 30, R), 'forest_floor')
im = dabs(base(hexc('#a08458'), 11), H('#ad9164', '#927650', '#b89c6e', '#876c48'), 900, 10, 40, R, 0.5); save(dabs(im, H('#b9a98a', '#a39478', '#8f8068', '#c6b797'), 210, 7, 20, R, 0.7, hexc('#6d583a')), 'road_dirt')
im = base(hexc('#dcc48a'), 13); d = ImageDraw.Draw(im)
for k in range(26):   # wind ripples
    y0, ph = k * N / 26, R.random() * 6.28; col = R.choice(H('#e8d29c', '#cfb578', '#e2ca90'))
    for sgn, c in ((0, col), (5, mix(col, (120, 90, 50), 0.22))): wrap(d, [(x, y0 + sgn + 9 * math.sin(x * 6.2832 * 3 / N + ph) + 5 * math.sin(x * 6.2832 * 5 / N + 2 * ph)) for x in range(0, N + 1, 16)], c, 6)
save(im, 'desert_sand', 1.4)
save(dabs(base(hexc('#e2d3a4'), 15), H('#ecdfb6', '#d6c590', '#f2e8c6', '#cbb983'), 1100, 5, 24, R, 0.5), 'sand_and_salt', 0.9)
def crag(name, b, cols, edge): save(dabs(dabs(base(hexc(b), 17), [mix(hexc(b), c, 0.6) for c in H(*cols)], 260, 40, 110, R, 0.7, hexc(edge)), H(*cols), 420, 14, 48, R, 0.7, hexc(edge)), name, 0.7)
crag('rock', '#8a8278', ('#9a9287', '#7c756c', '#a8a094', '#8d857a'), '#5b544d'); crag('iron_rock', '#9c5a40', ('#b06a4c', '#8b4d37', '#c07c5a', '#7d4431'), '#5a3024')
save(dabs(base(hexc('#e9eef4'), 19), H('#f5f8fb', '#dde6f0', '#ffffff', '#d2deeb'), 520, 18, 70, R, 0.45), 'snow', 2.0)
im = dabs(base(hexc('#57524e'), 21), H('#645e59', '#4a4643', '#736c65', '#3e3a38'), 900, 8, 36, R, 0.55); save(dabs(im, H('#8a5a3a', '#6b7a44'), 60, 4, 9, R, 0.6), 'ash')
# water: broad bands of blue-green and pale wandering crests, as a brush would lay them
yy, xx = np.mgrid[0:N, 0:N] / N * 2 * math.pi; w = np.zeros((N, N)); r = np.random.default_rng(3)
for _ in range(22):
    a, b = int(r.integers(-5, 6)), int(r.integers(1, 7)); w += np.sin(a * xx + b * yy + r.random() * 6.28 + 0.9 * np.sin(int(r.integers(1, 4)) * xx + r.random() * 6.28)) / (1.2 + 0.4 * (abs(a) + b))
w = (w - w.min()) / (w.max() - w.min()); lines = np.abs(np.sin(w * math.pi * 5)); deep, mid9, pale, foam = (np.array(hexc(c), float) for c in ('#2f7f9c', '#46a3b8', '#7cc8cf', '#dff5f1')); band = np.floor(w * 7) / 6; col = deep + (mid9 - deep) * band[..., None]
crest = np.clip((0.16 - lines) / 0.10, 0, 1) * np.clip(noise(5, 7, 1.0) + 0.55, 0, 1); col = col + (pale - col) * (crest * 0.85)[..., None]; spark = np.clip((0.05 - lines) / 0.03, 0, 1) * np.clip(noise(6, 9, 1.0) + 0.15, 0, 1); col = col + (foam - col) * (spark * 0.8)[..., None]
save(Image.fromarray(np.clip(col, 0, 255).astype('uint8')), 'water', 1.6)
