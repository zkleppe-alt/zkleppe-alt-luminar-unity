"""Draw a dungeon plan (the browser's grid format) as a labelled map: python3 draw_grid_plan.py crystal_browser.json out.png "Title" """
import json, sys, math
import matplotlib; matplotlib.use("Agg"); import matplotlib.pyplot as plt
from matplotlib.patches import Rectangle
L = json.load(open(sys.argv[1])); out = sys.argv[2]; title = sys.argv[3]
labels = json.loads(sys.argv[4]) if len(sys.argv) > 4 else {}
fig, axes = plt.subplots(1, 2, figsize=(14, 8.5), gridspec_kw=dict(width_ratios=[80, 44]))
fig.patch.set_facecolor("#16181c")
MARK = {"C": ("#e8b84a", "chest"), "Q": ("#ffd24a", "great chest"), "t": ("#c9c2b0", "tablet"), "k": ("#9fb7d8", "book"), "p": ("#d0483a", ""), "c": ("#d0483a", ""), "b": ("#d0483a", ""), "s": ("#d0483a", ""),
        "m": ("#ff2d2d", "warden"), "O": ("#8b8f98", ""), "T": ("#a69c8c", ""), "q": ("#ff9d2e", "pulley"), "U": ("#fff3a8", "sun"), "e": ("#c48a3a", "bracket"), "o": ("#e0a84a", "disc"),
        "W": ("#b07a5a", "cracked"), "H": ("#8a6a48", ""), "|": ("#5a8a5a", ""), "F": ("#ff8a3a", ""), "l": ("#ffcc66", ""), "A": ("#ffffff", "tomb"), "S": ("#7ad0ff", "in"), "N": ("#7ad0ff", "nave"),
        "v": ("#7ad0ff", "down"), "u": ("#7ad0ff", "up"), "r": ("#6a8a3a", "roots"), "a": ("#9a948c", "ash"), "x": ("#c87a3a", "rod"), "f": ("#9ad8ff", "storm"), "P": ("#d8b060", "plate"), "B": ("#b0a48c", "block"), "R": ("#d8d8e0", "ring"), "y": ("#7ad8a0", "vane"), "%": ("#b8864a", "crumble")}
for li, (D, ax) in enumerate(zip(L, axes)):
    rows = D["rows"]; H = len(rows); W = max(len(r) for r in rows)
    raised = D.get("raised", []) + [dict(r=q["r"], h=(q["h0"] + q["h1"]) / 2) for q in D.get("ramps", [])]
    def h_at(x, y):
        for q in raised:
            r = q["r"]
            if r[0] <= x <= r[2] and r[1] <= y <= r[3]: return q["h"]
        return 0.0
    dk = D.get("dark")
    for y in range(H):
        for x in range(W):
            c = rows[y][x] if x < len(rows[y]) else "#"
            if c == "#": continue
            hh = h_at(x, y); g = min(0.9, max(0.12, 0.32 + 0.06 * min(hh, 7.5)))
            col = (g * 0.9, g * 0.95, g * 1.05)
            if c == "_": col = (0.62, 0.82, 0.95)
            if c == "h": col = (0.78, 0.3, 0.12)
            if c == "X": col = (0.06, 0.04, 0.04)
            if c in "LG": col = (0.75, 0.55, 0.25) if c == "L" else (0.95, 0.8, 0.3)
            if c.isdigit(): col = (0.55, 0.55, 0.62)
            for wq in D.get("water", []):
                r = wq["r"]
                if r[0] <= x <= r[2] and r[1] <= y <= r[3] and hh < wq["hi"]: col = (0.16, 0.30, 0.42)
            if dk and dk[0] <= x <= dk[2] and dk[1] <= y <= dk[3]: col = tuple(v * 0.45 for v in col)
            ax.add_patch(Rectangle((x, -y - 1), 1, 1, color=col, lw=0))
            if c in MARK:
                mc, _ = MARK[c]; ax.add_patch(Rectangle((x + 0.2, -y - 0.8), 0.6, 0.6, color=mc, lw=0))
    for k, v in (labels.get(str(li)) or {}).items():
        x, y = map(float, k.split(",")); ax.text(x, -y, v, color="white", fontsize=8, ha="center", va="center", weight="bold",
                                                 bbox=dict(boxstyle="round,pad=0.2", fc="#000000aa", ec="none"))
    ax.set_xlim(0, W); ax.set_ylim(-H, 0); ax.set_aspect("equal"); ax.axis("off"); ax.set_title(D["name"], color="white")
fig.suptitle(title, color="white", fontsize=14)
import os
fig.text(0.01, 0.01, os.environ.get("LEGEND") or "orange square: pulley (Lydia's rope)   pale blue: ice   red: demons   gold: chests   brighter floor = higher   dim box = in the dark (lantern)", color="#ccc", fontsize=8)
fig.savefig(out, dpi=110, bbox_inches="tight", facecolor=fig.get_facecolor())
