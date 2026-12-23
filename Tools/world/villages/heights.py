"""Ground heights at a village's buildings and the steepest stretch of each lane: python3 heights.py ironhold"""
import json, gzip, math, os, sys
import numpy as np, cv2
HERE = os.path.dirname(os.path.abspath(__file__)); R = os.path.join(HERE, "..", "..", "..")
m = json.load(open(os.path.join(R, "Assets/Luminar/World/world.json"))); S = m["size"]; res = m["heightRes"]
h = np.frombuffer(gzip.open(os.path.join(R, "Assets/Luminar/World/heights.r16.gz")).read(), "<u2").reshape(res, res).astype(np.float32) / 65535 * S[1]
lay = json.load(open(os.path.join(HERE, sys.argv[1].lower() + ".json"), encoding="utf-8"))
v = next(v for v in m["villages"] if v["name"] == lay["village"])
def H(x, z):
    gx, gz = (v["x"] + x) / S[0] * (res - 1), (v["z"] + z) / S[2] * (res - 1)
    return float(cv2.remap(h, np.float32([[gx]]), np.float32([[gz]]), cv2.INTER_LINEAR)[0, 0]) - v["y"]
for b in lay["buildings"]:
    if b["kind"] in ("brazier", "banner", "cart", "barrels", "rack"): continue
    print(f"{b['name']:34s} {H(b['x'], b['z']):6.1f} m")
for kind in ("lanes", "rails"):
    for i, L in enumerate(lay.get(kind, [])):
        p = np.array(L["points"]).reshape(-1, 2); worst = 0; where = p[0]
        for a, b in zip(p[:-1], p[1:]):
            n = max(2, int(np.linalg.norm(b - a) / 2))
            for t in range(n):
                q0 = a + (b - a) * t / n; q1 = a + (b - a) * (t + 1) / n
                g_ = math.degrees(math.atan2(abs(H(*q1) - H(*q0)), np.linalg.norm(q1 - q0)))
                if g_ > worst: worst, where = g_, q0
        print(f"{kind[:-1]} {i}: steepest {worst:.0f} deg at ({where[0]:.0f}, {where[1]:.0f}), from {H(*p[0]):.1f} to {H(*p[-1]):.1f} m")
