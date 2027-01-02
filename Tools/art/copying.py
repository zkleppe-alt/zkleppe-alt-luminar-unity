# The brothers' copying room, under Hearthvale's chapel (Editor/LuminarSceneBuilder.Copying.cs): the words on its wall, the plaster they're on, the ink that runs over them, and the stones of the great doors.
#   python3 Tools/art/copying.py Assets/Luminar/Art/Valley
import sys, numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
out = sys.argv[1]; rng = np.random.default_rng(5); F = '/usr/share/fonts/truetype/google-fonts/ofl/cardo/Cardo-Bold.ttf'
def noise(w, h, cells, r=rng):
    a = np.zeros((h, w)); amp = 1
    for c in cells: a += amp * np.asarray(Image.fromarray((r.random((max(2, c * h // w), c)) * 255).astype('uint8')).resize((w, h), Image.BICUBIC), float) / 255; amp *= .55
    return (a - a.min()) / (a.max() - a.min())
WORDS = ['The grass withereth,', 'the flower fadeth:', 'but the word', 'of our God', 'shall stand for ever.']
W, R = 1024, 204; sheet = np.zeros((1024, W, 4))
for i, s in enumerate(WORDS):
    k = 2; im = Image.new('L', (W * k, R * k), 0); red = Image.new('L', (W * k, R * k), 0); size = 150 * k
    while True:
        f = ImageFont.truetype(F, size); w = f.getlength(s)
        if w < (W - 60) * k and size < 132 * k: break
        size -= 2
    x, y = (W * k - w) / 2, R * k * .70; ImageDraw.Draw(im).text((x, y), s, font=f, fill=255, anchor='ls'); ImageDraw.Draw(red).text((x, y), s[0] if i in (0, 2) else '', font=f, fill=255, anchor='ls')
    im = im.resize((W, R), Image.LANCZOS); red = np.asarray(red.resize((W, R), Image.LANCZOS), float) / 255; a = np.asarray(im, float) / 255; n = noise(W, R, [40, 160]); a = np.clip(a * 1.35 - .25 * n * (n > .72), 0, 1)
    c = np.array([44, 30, 20.]) * (.8 + .5 * n[..., None]); c = c * (1 - red[..., None]) + np.array([150, 34, 22.]) * red[..., None]; sheet[i * R:(i + 1) * R, :, :3] = c; sheet[i * R:(i + 1) * R, :, 3] = a * 255
sheet[1020:] = [44, 30, 20, 0]; Image.fromarray(np.clip(sheet, 0, 255).astype('uint8'), 'RGBA').save(out + '/copywords.png')
# old plaster, warm, with the grid the brothers ruled in it
N = 1024; g = noise(N, N, [6, 24, 90, 300]); f = noise(N, N, [500]); p = np.array([214, 196, 158.]) * (.80 + .26 * g[..., None]) * (.95 + .08 * f[..., None]); st = np.clip((noise(N, N, [5, 14]) - .68) * 3, 0, 1)[..., None]; p = p * (1 - .28 * st) + np.array([120, 92, 60.]) * .28 * st; im = Image.fromarray(np.clip(p, 0, 255).astype('uint8')); d = ImageDraw.Draw(im, 'RGBA')
for _ in range(16):
    x, y = rng.random(2) * N; a = rng.random() * 6.28
    for _ in range(int(rng.integers(5, 15))): a += rng.normal(0, .6); nx, ny = x + 17 * np.cos(a), y + 17 * np.sin(a); d.line([x, y, nx, ny], fill=(92, 72, 48, 130), width=2); x, y = nx, ny
im.save(out + '/copywall.jpg', quality=90)
# ink, run down the wall
H = 512; yy, xx = np.mgrid[0:H, 0:N]; top = noise(N, H, [7, 20, 60]); m = np.zeros((H, N)); cx = (xx - N / 2) / (N * .47); cy = (yy - H * .40) / (H * .30); m = 1.12 - np.sqrt(cx ** 2 * .9 + cy ** 2) + (top - .5) * .95
for _ in range(30):
    x0 = rng.uniform(.07, .93) * N; w = rng.uniform(5, 15); e = H * rng.uniform(.60, .97); k = np.clip(1 - np.abs(xx - x0 - 3 * np.sin(yy / 37.)) / w, 0, 1) * (yy > H * .35) * (yy < e); drop = np.hypot(xx - x0 - 3 * np.sin(e / 37.), (yy - e) * .8) < w * 1.25; m = np.maximum(m, np.maximum((k > .12) * .8, drop * .8))
a = np.clip(m * 6, 0, 1); a[:3] = a[-3:] = 0; a[:, :3] = a[:, -3:] = 0; sh = noise(N, H, [10, 50]); c = np.array([16, 12, 26.])[None, None] * (.7 + 1.1 * sh[..., None] ** 3); Image.fromarray(np.dstack([np.clip(c, 0, 255), a * 255]).astype('uint8'), 'RGBA').save(out + '/copyblot.png')
# the stones over the great doors: three, and what's cut in them
S = Image.new('RGB', (1024, 768)); st = np.array([168, 156, 136.]) * (.74 + .34 * noise(1024, 768, [8, 30, 120, 420])[..., None]); S = st
for i, s in enumerate(['ALL SCRIPTURE', 'IS GIVEN BY INSPIRATION', 'OF GOD']):
    size = 150; t = s.split(' BY '); lines = [s] if len(t) == 1 else [t[0] + ' BY', t[1]]
    while max(ImageFont.truetype(F, size).getlength(l) for l in lines) > 900 or size * len(lines) > 205: size -= 2
    f = ImageFont.truetype(F, size); im = Image.new('L', (1024, 256), 0); dd = ImageDraw.Draw(im); n = len(lines)
    for j, l in enumerate(lines): dd.text((512, 128 + (j - (n - 1) / 2) * size * .98), l, font=f, fill=255, anchor='mm')
    a = np.asarray(im.filter(ImageFilter.GaussianBlur(1.2)), float) / 255; gy, gx = np.gradient(np.asarray(im.filter(ImageFilter.GaussianBlur(2)), float) / 255); z = S[i * 256:(i + 1) * 256]; z[:] = z * (1 - .55 * a[..., None]) + (gy * 1.0 + gx * .5)[..., None] * -190 * -1
    e = np.minimum.reduce([np.arange(256)[:, None] + 0 * gx, 255 - np.arange(256)[:, None] + 0 * gx, np.arange(1024)[None] + 0 * gx, 1023 - np.arange(1024)[None] + 0 * gx]); z[:] = z * np.clip(.62 + e / 26, 0, 1)[..., None]
Image.fromarray(np.clip(S, 0, 255).astype('uint8')).save(out + '/doorstones.jpg', quality=92)
# ink lying on a floor
M = 512; yy, xx = np.mgrid[0:M, 0:M] / M - .5; an = np.arctan2(yy, xx); rr = np.hypot(xx, yy); w = sum(a * np.sin(k * an + f) for k, a, f in ((2, .035, .6), (3, .03, 2.), (5, .022, 1.), (7, .014, 4.), (11, .008, 2.))); m = rr < .33 + w
for t, d, s in ((.5, .43, .022), (1.9, .44, .015), (2.6, .42, .028), (3.9, .45, .014), (5.2, .43, .020), (5.5, .465, .010)): m |= np.hypot(xx - d * np.cos(t), yy - d * np.sin(t)) < s
a = np.asarray(Image.fromarray((m * 255).astype('uint8')).filter(ImageFilter.GaussianBlur(1.5)), float); sh = np.exp(-((rr - .27 - w) / .018) ** 2) * (np.cos(an + 2.2) > .2) * .8; c = np.array([14, 11, 24.])[None, None] + sh[..., None] * np.array([70, 74, 110.]); Image.fromarray(np.dstack([np.clip(c, 0, 255), a]).astype('uint8'), 'RGBA').save(out + '/copypool.png')
# the drowned fold, beyond it: foam on running water, and the prints of small feet
A, B = 512, 128; yy, xx = np.mgrid[0:B, 0:A]; n1 = noise(A, B, [14, 40, 90]); n2 = noise(A, B, [9, 30]); e = np.clip(1 - np.abs(yy / B - .5) * 2.1, 0, 1) * np.clip(np.minimum(xx, A - xx) / 90, 0, 1); m = (np.abs(n1 - .5 - .05 * np.sin(xx / 40.)) < .035 + .05 * e) * (e > .25) * (n2 > .35); im = Image.fromarray((m * 255).astype('uint8')).filter(ImageFilter.GaussianBlur(1.1)); a = np.clip(np.asarray(im, float) * 1.5, 0, 255); a[:3] = a[-3:] = 0
Image.fromarray(np.dstack([np.full_like(a, 214), np.full_like(a, 232), np.full_like(a, 236), a]).astype('uint8'), 'RGBA').save(out + '/foldfoam.png')
im = Image.new('L', (512, 256), 0); d = ImageDraw.Draw(im)
for i in range(9):
    x = 28 + i * 54 + rng.normal(0, 5); y = 128 + (26 if i % 2 else -26) + rng.normal(0, 6); t = rng.normal(0, .16)
    for s in (-1, 1): p = np.array([(-13, 2.5), (2, 1.5), (15, 4), (11, 9), (-4, 10.5), (-13, 8)], float) * [1, s]; p = p @ np.array([[np.cos(t), np.sin(t)], [-np.sin(t), np.cos(t)]]) + [x, y]; d.polygon([tuple(q) for q in p], fill=255)
a = np.asarray(im.filter(ImageFilter.GaussianBlur(1)), float); Image.fromarray(np.dstack([np.full_like(a, 44), np.full_like(a, 34), np.full_like(a, 26), a]).astype('uint8'), 'RGBA').save(out + '/foldprints.png')
# and the sky, through the break in the hill
g = noise(256, 256, [4, 9, 24]); k = np.clip((g - .42) * 2.4, 0, 1)[..., None]; Image.fromarray(np.clip(np.array([126, 178, 224.]) * (1 - k) + np.array([246, 249, 252.]) * k, 0, 255).astype('uint8')).save(out + '/foldsky.jpg', quality=90)
