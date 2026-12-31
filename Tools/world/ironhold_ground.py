# Ironhold's ground: iron rock underfoot with patches of dry scrub on it, where it was an even mix of iron rock and meadow (which came out a muddy gold). Within the walls whole; fading into what was there
# before out to 260 m. Run once over World/splat*.png (it leaves alone what isn't both).
#   python3 Tools/world/ironhold_ground.py
import json, os, numpy as np
from PIL import Image
from scipy import ndimage as nd
W = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Luminar', 'World') + '/'
w = json.load(open(W + 'world.json')); c = json.load(open(W + 'Villages/ironhold.json'))['centre']; n = w['alphaRes']; L = [l['name'] for l in w['layers']]; I, M, S = (L.index(k) for k in ('Iron rock', 'Meadow', 'Dry scrub'))
pics = [np.array(Image.open(W + f'splat{k}.png').convert('RGBA')) for k in range(w['splats'])]; a = np.concatenate(pics, 2).astype(np.float32)[::-1].copy(); X, Z = np.meshgrid((np.arange(n) + .5) * w['size'][0] / n - c[0], (np.arange(n) + .5) * w['size'][2] / n - c[2]); r = np.hypot(X, Z)
g = np.random.default_rng(11); N = nd.gaussian_filter(g.standard_normal((n, n)), 3.2); N = N / N.std() * .6 + (lambda q: q / q.std() * .4)(nd.gaussian_filter(g.standard_normal((n, n)), 1.1)); near = np.clip((260 - r) / 130, 0, 1); near = near * near * (3 - 2 * near)
t = a[..., I] + a[..., M]; share = a[..., I] / np.maximum(t, 1); s = np.clip((share - .56) * 2.2 + .80 + N * .55, 0, 1); f = s * s * (3 - 2 * s); on = near * (t > 25) * (share > .2)
new_i = t * f; new_s = t * (1 - f); a[..., S] += on * new_s; a[..., I] += on * (new_i - a[..., I]); a[..., M] *= 1 - on; a = np.clip(a + .5, 0, 255).astype(np.uint8)[::-1]
for k in range(len(pics)): Image.fromarray(a[..., k * 4:k * 4 + 4]).save(W + f'splat{k}.png')
print('iron rock within 90 m: %.2f of the ground' % (a[::-1][r < 90][:, I].mean() / 255))
