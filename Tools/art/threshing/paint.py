# The threshing floor where the Lumins teach (Scripts/LuminarSpar.cs): the floor itself, seen from above, and a stand of ripe wheat.
#   python3 Tools/art/threshing/paint.py <out dir>
import sys, numpy as np
from PIL import Image, ImageDraw, ImageFilter
out = sys.argv[1]; rng = np.random.default_rng(12); N = 2048; S = N / 20.0   # twenty metres across
def noise(n, cells):
    a = np.zeros((n, n)); amp = 1
    for c in cells: a += amp * np.asarray(Image.fromarray((rng.random((c, c)) * 255).astype('uint8')).resize((n, n), Image.BICUBIC), float) / 255; amp *= .55
    return (a - a.min()) / (a.max() - a.min())
y, x = np.mgrid[0:N, 0:N]; dx, dy = (x - N / 2) / S, (y - N / 2) / S; r = np.hypot(dx, dy); ang = np.arctan2(dy, dx) % (2 * np.pi)
wob = (noise(N, [24, 60]) - .5) * .10; rr = r + wob; img = np.zeros((N, N, 3)); joint = np.ones((N, N)); shade = np.ones((N, N))
rings = [1.5, 2.6, 3.6, 4.7, 5.7, 6.8, 7.8, 8.8, 9.6]; base = np.array([176, 158, 128.])
tone = np.zeros((N, N, 3)); prev = 0
for i, R in enumerate(rings):
    m = (rr >= prev) & (rr < R); n = max(1, int(round(2 * np.pi * (prev + R) / 2 / 1.25))) if prev else 1; cuts = np.sort((np.arange(n) + rng.uniform(-.18, .18, n)) / n * 2 * np.pi); k = np.searchsorted(cuts, ang) % n
    cols = base + rng.normal(0, 9, (n, 1)) + rng.normal(0, 2.2, (n, 3)) + (np.array([14, 8, -6.]) if i % 3 == 1 else 0); tone[m] = cols[k][m]
    e = np.minimum(np.abs(rr - prev) if prev else 9, np.abs(rr - R))
    if n > 1: e = np.minimum(e, np.min([np.abs((ang - c + np.pi) % (2 * np.pi) - np.pi) for c in cuts], 0) * np.maximum(r, .1))
    joint[m] = np.clip(e / .05, 0, 1)[m]; shade[m] = (.86 + .14 * np.clip(e / .22, 0, 1))[m]; prev = R
g = noise(N, [12, 40, 130, 400]); f = noise(N, [300, 700]); img = tone * (.80 + .30 * g[..., None]) * (.92 + .16 * f[..., None]) * shade[..., None]; img = img * joint[..., None] + np.array([70, 56, 40.]) * (1 - joint[..., None])
# the wheel, the thorns and the crown, laid in darker stone at the middle; gold long since worn from it
mk = Image.new('L', (N, N), 0); d = ImageDraw.Draw(mk); c = N / 2
def ring(R, w): d.ellipse([c - R * S, c - R * S, c + R * S, c + R * S], outline=255, width=int(w * S))
ring(2.35, .16); ring(.42, .12)
for a in range(8): t = a * np.pi / 4; d.line([c + .4 * S * np.cos(t), c + .4 * S * np.sin(t), c + 2.25 * S * np.cos(t), c + 2.25 * S * np.sin(t)], fill=255, width=int(.11 * S))
pts = [[c + (3.05 + .13 * np.sin(11 * t + p)) * S * np.cos(t) * 1.0 for t in [0]] for p in (0,)]
for p in (0, np.pi):
    q = [(c + (3.05 + .13 * np.sin(11 * t + p)) * S * np.cos(t), c + (3.05 + .13 * np.sin(11 * t + p)) * S * np.sin(t)) for t in np.linspace(0, 2 * np.pi, 700)]; d.line(q, fill=255, width=int(.07 * S), joint='curve')
for i in range(33):
    t = i / 33 * 2 * np.pi; s = 1 if i % 2 else -1; a, b = 3.05 + .05 * s, 3.05 + .36 * s; d.polygon([(c + a * S * np.cos(t - .02), c + a * S * np.sin(t - .02)), (c + a * S * np.cos(t + .02), c + a * S * np.sin(t + .02)), (c + b * S * np.cos(t + .05), c + b * S * np.sin(t + .05))], fill=255)
mk = np.asarray(mk.filter(ImageFilter.GaussianBlur(1.6)), float) / 255; worn = mk * (.55 + .45 * noise(N, [30, 90])); img = img * (1 - worn[..., None]) + np.array([150, 108, 46.]) * (.75 + .5 * g[..., None]) * worn[..., None]
# chaff and straw on it, thick at the edge
st = Image.new('RGBA', (N, N), (0, 0, 0, 0)); d = ImageDraw.Draw(st)
for i in range(5200):
    R = 9.9 * rng.random() ** .32; t = rng.random() * 6.283; a = rng.random() * 3.14; L = rng.uniform(.05, .32) * S; px, py = c + R * S * np.cos(t), c + R * S * np.sin(t); col = tuple(int(v) for v in np.array([214, 178, 96]) * rng.uniform(.72, 1.12)); d.line([px, py, px + L * np.cos(a), py + L * np.sin(a)], fill=col + (int(rng.uniform(120, 235)),), width=int(rng.integers(1, 4)))
st = np.asarray(st, float); al = st[..., 3:] / 255; img = img * (1 - al) + st[..., :3] * al
earth = np.array([124, 96, 58.]) * (.7 + .5 * g[..., None]); k = np.clip((rr - 9.35) / .5, 0, 1)[..., None]; img = img * (1 - k) + earth * k
Image.fromarray(np.clip(img, 0, 255).astype('uint8')).save(out + '/floor.jpg', quality=90)
# wheat: one stand, the same at both sides
W, H = 1024, 512; im = Image.new('RGBA', (W * 2, H * 2), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
for layer in range(3):
    for i in range(74):
        x0 = rng.random() * W * 2; lean = rng.normal(0, 60); top = H * 2 * rng.uniform(.20, .42) + (2 - layer) * 30; f = .50 + .22 * layer; stem = tuple(int(v * f) for v in (196, 158, 78)); e9 = f * rng.uniform(.88, 1.08); ear = tuple(int(v * e9) for v in (232, 188, 96))
        for off in (-W * 2, 0, W * 2):
            P = [(x0 + off + lean * (u ** 2), H * 2 - (H * 2 - top) * u) for u in np.linspace(0, 1, 14)]; d.line(P, fill=stem + (255,), width=7, joint='curve'); tx, ty = P[-1]; ux, uy = P[-1][0] - P[-3][0], P[-1][1] - P[-3][1]; l = np.hypot(ux, uy); ux, uy = ux / l, uy / l
            for j in range(9):
                for s in (-1, 1):
                    bx, by = tx + ux * (j * 15 - 30), ty + uy * (j * 15 - 30); ex, ey = bx + ux * 24 - uy * s * 8, by + uy * 24 + ux * s * 8; d.line([bx, by, ex, ey], fill=ear + (255,), width=8); d.line([ex, ey, ex + ux * 46 - uy * s * 12, ey + uy * 46 + ux * s * 12], fill=ear + (255,), width=3)
            if i % 2: lx = x0 + off + lean * .2; ly = H * 2 * rng.uniform(.55, .8); s = 1 if i % 4 == 1 else -1; d.polygon([(lx, ly), (lx + s * 34, ly - 120), (lx + s * 92, ly - 150), (lx + s * 40, ly - 96)], fill=stem + (255,))
im = im.resize((W, H), Image.LANCZOS); a = np.asarray(im).copy(); solid = np.asarray(im.filter(ImageFilter.GaussianBlur(9))); k = solid[..., 3:] / 255.; fill = np.where(k > .02, solid[..., :3] / np.maximum(k, .02) * 1, [150, 120, 60]); a[..., :3] = np.where(a[..., 3:] > 200, a[..., :3], np.clip(solid[..., :3], 90, 255)); Image.fromarray(a).save(out + '/wheat.png')
