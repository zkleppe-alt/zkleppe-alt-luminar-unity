# The southern coast and the three isles for the phone's sailing (Web/sail): their heights and ground colours off the real land, and the harbour towns' roofs.
#   python3 Tools/world/sail_coast.py   ->  Web/sail/coast.bin, coast.json      (x east; z south is minus Unity's z, as three.js has it; sea level 0)
import gzip, json, math, os
import numpy as np
from PIL import Image
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'); W = R + '/Assets/Luminar/World/'; w = json.load(open(W + 'world.json')); n = w['heightRes']; SX, SY, SZ = w['size']; sea = w['seaLevel']
H = np.frombuffer(gzip.open(W + 'heights.r16.gz').read(), '<u2').reshape(n, n) / 65535 * SY - sea
a = np.concatenate([np.array(Image.open(W + f'splat{k}.png').convert('RGBA')) for k in range(w['splats'])], 2).astype(float)[::-1]; a /= a.sum(2, keepdims=True) + 1e-9
C = {'Meadow': (142, 178, 82), 'Fell grass': (128, 160, 80), 'Iron rock': (168, 116, 88), 'Desert sand': (232, 206, 146), 'Dry scrub': (192, 176, 112), 'Forest floor': (92, 122, 66), 'Rock': (158, 150, 140), 'Snow': (240, 242, 244), 'Ash': (150, 144, 142), 'Marsh': (118, 136, 92), 'Road dirt': (206, 172, 118), 'Sand and salt': (240, 224, 178)}; col = a @ np.array([C[l['name']] for l in w['layers']], float)
out = open(R + '/Web/sail/coast.bin', 'wb'); parts = []
def grid(x0, x1, z0, z1, st):
    i = np.arange(round(x0 / SX * (n - 1)), round(x1 / SX * (n - 1)) + 1, st); j = np.arange(round(z0 / SZ * (n - 1)), round(z1 / SZ * (n - 1)) + 1, st); h = H[np.ix_(j, i)]; c = col[np.ix_(np.clip(j * col.shape[0] // n, 0, col.shape[0] - 1), np.clip(i * col.shape[1] // n, 0, col.shape[1] - 1))]; c = np.where((h < 1.2)[..., None], np.array((236, 216, 166)), c)
    at = out.tell(); out.write(np.clip(np.round(h * 40), -32000, 32000).astype('<i2').tobytes()); out.write(np.clip(c, 0, 255).astype(np.uint8).tobytes()); out.write(b'\0' * (-out.tell() % 4)); parts.append({'at': at, 'ni': len(i), 'nj': len(j), 'x': i[0] * SX / (n - 1), 'z': j[0] * SZ / (n - 1), 'sx': st * SX / (n - 1), 'sz': st * SZ / (n - 1)})
grid(0, 2280, 560, 1500, 8); grid(150, 560, 120, 420, 3); grid(740, 1290, 20, 430, 4); grid(1450, 1840, 100, 420, 3); grid(0, 2280, 0, 640, 16)   # the coast; Mistral; Tabor; Sunfall; the sea floor between
houses = []
for f in ('saltmere', 'stormgate'):
    V = json.load(open(W + f'Villages/{f}.json')); cx, cy, cz = V['centre']
    for b in V['buildings']:
        if not b.get('w') or b['w'] * b['d'] < 30 or b['kind'] in ('grotto', 'ship', 'boat', 'boardwalk', 'slip', 'racks', 'market', 'garden', 'plaza', 'court'): continue
        x, z = cx + b['x'], cz + b['z']; y = H[int(np.clip(z / SZ * (n - 1), 0, n - 1)), int(np.clip(x / SX * (n - 1), 0, n - 1))]; k = b['kind']; houses.append([round(x, 1), round(float(max(y, 0.4)), 1), round(z, 1), round(b['w'], 1), round(b['d'], 1), b.get('yaw', 0), 'pier' if k in ('pier', 'quay') else 'mole' if k == 'breakwater' else 'light' if k == 'lighthouse' else 'chapel' if k == 'chapel' else 'house', f == 'stormgate'])
json.dump({'parts': parts, 'houses': houses}, open(R + '/Web/sail/coast.json', 'w')); print(out.tell(), len(houses), sorted({(b[6]) for b in houses}))
