"""The knight, for Unity: the browser game's hero, sculpted from the concept sheet (HERO_KNIGHT).

  python3 Tools/art/knight.py [path to the 3dlumi repo]   (default: ../zkleppe-alt/3dlumi beside this repo)

Reads models/hero_knight.js (tools/sculpt_knight.py there: modelled in Blender from Zak's concept sheet, bevelled,
subdivided, its shadows baked into the vertices) and writes Assets/Luminar/Art/Knight/knight.bytes for the menu builders
(LuminarSceneBuilder.Knight.cs). Each piece rides one joint of the rig, as it does in the browser:
  torso (breastplate, mail, surcoat with the Jerusalem cross, belts and pouches, the cowl), skirtF / skirtB (the surcoat's
  dagged front and back), sh (pauldron and arm plate), el (vambrace and couter), hand (gauntlet), hip (cuisse), knee
  (poleyn, greave and sabaton), head (the great helm), plume, cape (split at its hinge into cape and cape2), shield.
Positions stay in the browser rig's metres about each joint (the builder scales the whole knight to 1.8 m); x is
mirrored here for Unity's left-handed space.
"""
import base64, json, os, struct, sys
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", ".."))
SRC = os.path.abspath(sys.argv[1] if len(sys.argv) > 1 else os.path.join(REPO, "..", "zkleppe-alt", "3dlumi"))
OUT = os.path.join(REPO, "Assets", "Luminar", "Art", "Knight")
os.makedirs(OUT, exist_ok=True)

s = open(os.path.join(SRC, "models", "hero_knight.js")).read()
D = json.loads(s[s.index("{"):s.rindex("}") + 1])
def b64(x, dt): return np.frombuffer(base64.b64decode(x), dt)

CAPE_HINGE = -0.45   # where the cape's two hinged lengths meet, below its pivot (the rig flutters each)
parts = []
for pt in D["parts"]:
    v = b64(pt["p"], np.int16).reshape(-1, 3) / 16000.0
    n = b64(pt["q"], np.int8).reshape(-1, 3) / 127.0
    ao = b64(pt["c"], np.uint8).astype(float)[:len(v)] / 255.0 if pt.get("c") else np.ones(len(v))
    t = b64(pt["i"], np.uint32 if pt.get("i32") else np.uint16).reshape(-1, 3).astype(int)
    soft = pt["mat"] in ("cape", "tunic", "scarf")
    ao = 0.62 + 0.38 * ao ** 0.8 if soft else 0.3 + 0.7 * ao ** 0.8          # (the browser's own mix: cloth takes its shadows lightly)
    base = dict(seg=pt["seg"], side=pt.get("side", ""), mat=pt["mat"], v=v, n=n, ao=ao, t=t)
    if pt["seg"] == "cape":   # split at the hinge: the lower length rides its own joint, measured from the hinge
        cy = v[t].mean(1)[:, 1]
        for seg, keep, dy in (("cape", cy >= CAPE_HINGE, 0.0), ("cape2", cy < CAPE_HINGE, -CAPE_HINGE)):
            tt = t[keep]
            if not len(tt): continue
            used = np.unique(tt); remap = -np.ones(len(v), int); remap[used] = np.arange(len(used))
            q = dict(base); q.update(seg=seg, v=v[used] + [0, dy, 0], n=n[used], ao=ao[used], t=remap[tt]); parts.append(q)
        continue
    parts.append(base)

def wstr(f, x): b = x.encode(); f.write(struct.pack("<H", len(b))); f.write(b)
def warr(f, a, dt="<f4"): a = np.ascontiguousarray(a, dtype=dt); f.write(struct.pack("<I", a.size)); f.write(a.tobytes())
with open(os.path.join(OUT, "knight.bytes"), "wb") as f:
    f.write(b"LUMK"); f.write(struct.pack("<II", 1, len(parts)))
    for p in parts:
        wstr(f, p["seg"]); wstr(f, p["side"]); wstr(f, p["mat"])
        v = p["v"].copy(); v[:, 0] *= -1; nn = p["n"].copy(); nn[:, 0] *= -1   # mirrored for Unity: his left goes to -x
        warr(f, v); warr(f, nn); warr(f, p["ao"]); warr(f, p["t"][:, [0, 2, 1]], "<i4")
print(f"knight.bytes: {len(parts)} pieces, {sum(len(p['v']) for p in parts)} vertices, {sum(len(p['t']) for p in parts)} triangles; "
      f"{os.path.getsize(os.path.join(OUT, 'knight.bytes')) / 1e6:.1f} MB")
