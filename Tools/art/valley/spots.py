# where the painted trees stand round Hearthvale, for Web/valley: the terrain's own trees (World/trees.json), by the same rule as PaintedKind in LuminarSceneBuilder.Grove.cs
import sys, json
w = 'Assets/Luminar/World/'; t = json.load(open(w + 'trees.json')); c = json.load(open(w + 'Villages/%s.json' % (sys.argv[1] if len(sys.argv) > 1 else 'hearthvale')))['centre']; out = {}
for i, (k, x, z, s, r) in enumerate(zip(t['k'], t['x'], t['z'], t['s'], t['r'])):
    k, x, z = t['kinds'][k], x - c[0], z - c[2]
    if x * x + z * z > 240 ** 2: continue
    n = {'Oak': 'birch' if i % 4 == 1 else 'oak', 'Willow': 'willow', 'Orchard': 'apple', 'Pine': 'pine'}.get(k)
    if n: out.setdefault(n, []).append([round(x, 1), round(-z, 1), round(s, 2), round(r % 360)])
json.dump(out, open('Web/%s/trees.json' % (sys.argv[1] if len(sys.argv) > 1 else 'valley'), 'w'), separators=(',', ':')); print({k: len(v) for k, v in out.items()})
