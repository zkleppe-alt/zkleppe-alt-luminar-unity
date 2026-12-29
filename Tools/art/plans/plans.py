"""The artist's plans of Hearthvale: every building drawn to scale from what the game really builds (plan.txt: name, colour, place, size, turn of every piece,
written by the stand-in from LuminarSceneBuilder), as pages: plans.html, a PDF and a picture of each.   python3 plans.py plan.txt hearthvale.json cottage.png out/"""
import sys, json, math, html, asyncio, os, collections, base64
PLAN, LAY, COT, OUT = sys.argv[1:5]; os.makedirs(OUT + '/pages', exist_ok=True); esc = html.escape
B = collections.OrderedDict(); cur = None
for l in open(PLAN):
    if l.startswith('## '): n, k, w, d = l[3:].strip().split('|'); key = n if n not in B else n + ' 2'; cur = B[key] = dict(name=n, kind=k, w=float(w), d=float(d), L=[]); continue
    p = l.rstrip('\n').split('\t'); c = p[1].split('|'); cur['L'].append(dict(n=p[0], m=c[0], c=tuple(float(v) for v in c[1:4]) if len(c) > 3 else None, p=[float(v) for v in p[2:5]], s=[float(v) for v in p[5:8]], q=[float(v) for v in p[8:12]]))
J = json.load(open(LAY)); JB = {b['name']: b for b in J['buildings']}
PEOPLE = 'Pelvis Belly Chest_ Belt Tunic_Hem Neck Head Nose Eye Hair Hair_Back Upper_Arm Forearm Hand Thigh Shin Boot Foot Skirt Headscarf Scarf_Drape Beard Bun Kettle_Helm Helm_Brim Tabard Shaft Spearhead'.replace('_', ' ').split(' ')
PEOPLE = {'Pelvis', 'Belly', 'Belt', 'Tunic Hem', 'Neck', 'Head', 'Nose', 'Eye', 'Hair', 'Hair Back', 'Upper Arm', 'Forearm', 'Hand', 'Thigh', 'Shin', 'Boot', 'Foot', 'Skirt', 'Headscarf', 'Scarf Drape', 'Beard', 'Bun', 'Kettle Helm', 'Helm Brim', 'Tabard', 'Shaft', 'Spearhead'}
def rot(q, v):
    x, y, z, w = q; a, b, c = v; tx, ty, tz = 2 * (y * c - z * b), 2 * (z * a - x * c), 2 * (x * b - y * a); return (a + w * tx + y * tz - z * ty, b + w * ty + z * tx - x * tz, c + w * tz + x * ty - y * tx)
def corners(o): return [tuple(o['p'][i] + r[i] for i in range(3)) for sx in (-.5, .5) for sy in (-.5, .5) for sz in (-.5, .5) for r in [rot(o['q'], (sx * o['s'][0], sy * o['s'][1], sz * o['s'][2]))]]
def hull(P):
    P = sorted(set((round(a, 3), round(b, 3)) for a, b in P))
    if len(P) < 3: return P
    def half(P):
        h = []
        for p in P:
            while len(h) > 1 and (h[-1][0] - h[-2][0]) * (p[1] - h[-2][1]) - (h[-1][1] - h[-2][1]) * (p[0] - h[-2][0]) <= 0: h.pop()
            h.append(p)
        return h[:-1]
    return half(P) + half(P[::-1])
def col(c, k=1.): return '#%02x%02x%02x' % tuple(int(max(0, min(1, v ** .75 * k)) * 255) for v in c) if c else '#bbb'
ft = lambda m: f"{m:.1f} m ({m * 3.281:.0f} ft)"
SKIPU = ('Log Seam', 'Log End', 'Room Light', 'Ceiling', 'Light', 'Board Seam')
# ── names on the plans ── what the game calls it: (what the artist reads, one number for all of them)
ITEM = {'Table Top': 'Table', 'Chair Seat': 'Chair', 'Bed Frame': 'Bed', 'Bedside Table': 'Bedside table with a candle', 'Bedroom Rug': 'Rug', 'Hearth Rug': 'Hearth rug', 'Hearth Breast': 'Stone hearth and chimney', 'Shelf': 'Shelf with books and jars', 'Cupboard': 'Tall cupboard', 'Chest': 'Wooden chest', 'Foot Chest': 'Chest at the foot of the bed', 'Barrel': 'Barrel', 'Peg Rail': 'Peg rail with a cloak', 'Toy Horse': 'Toy horse', 'Toy Chest': 'Toy chest and ball', 'Spinning Wheel': 'Spinning wheel and yarn basket', 'Find Stand': 'Small stand with the keepsake', 'Honey Bench': 'Honey bench: jars, smoker, hive frames', 'Oven': 'Domed bread oven', 'Loaf Rack': 'Loaf rack with a baker’s peel', 'Workbench': 'Workbench with saw and plane', 'Cradle': 'Half-made cradle', 'Plank': 'Planks leaning', 'Loom Bench': 'Loom and bench', 'Folded Cloth': 'Folded cloth', 'Grain Sack': 'Grain sacks', 'Vegetable Basket': 'Vegetable basket', 'Hoe': 'Hoe and rake', 'Crook Rack': 'Rack of crooks', 'Fleece': 'Pile of fleeces', 'Milk Pail': 'Milk pail', 'Carving Bench': 'Carving bench, shavings, carved birds', 'Shaving Horse': 'Shaving horse', 'Hoops': 'Barrel hoops', 'Trap Bench': 'Trap bench', 'Pelt': 'Pelts on the wall', 'Snowshoes': 'Snowshoes', 'Churn': 'Butter churn', 'Dairy Table': 'Dairy table: cheeses, crocks', 'Basket': 'Basket with a cloth', 'Desk': 'Desk with the watch-book', 'Weapon Rack': 'Weapon rack', 'Spear Rack': 'Spear rack', 'Tool Board': 'Tool board on the wall', 'Scales Bench': 'Bench with flour scales', 'Flour Sack': 'Flour sacks', 'Wheat Sheaf': 'Wheat sheaf', 'Net': 'Fishing net', 'Rope Coil': 'Rope coil', 'Oar': 'Oars', 'Model Boat': 'Model boat', 'Sitting Table': 'Small table', 'Linen Chest': 'Linen chest', 'Sitting Rug': 'Rug',
    'Bar': 'The bar, with a shelf of mugs', 'Cask': 'Casks on a rack', 'Settle': 'High-backed settle', 'Trestle Top': 'Long trestle table', 'Corner Table': 'Corner table', 'Inglenook': 'Great inglenook fire with a cauldron', 'Washstand': 'Washstand and basin', 'Passage Runner': 'Long runner', 'Bench Seat': 'Bench', 'Flower Tub': 'Flower tub',
    'Altar': 'Altar with cloth, candles', 'Lectern': 'Lectern with an open Bible', 'Font': 'Stone font', 'Pew Seat': 'Pew', 'Aisle Runner': 'Aisle runner', 'Bell Rope': 'Bell rope', 'Sacks': 'Flour sacks', 'Saw Head': 'The saw in its frame', 'Log': 'The log being cut', 'Planks': 'Stacked planks', 'Sawdust': 'Sawdust heap', 'Hay Bale': 'Hay bales', 'Trough': 'Trough', 'Brazier': 'Brazier', 'Slate': 'The twins’ slate', 'Book': 'The open book'}
WALLS = lambda n: ('Wall' in n or n in ('Buttress', 'Tomb Back', 'Plinth')) and 'Over' not in n and 'Cross' not in n
def plan(b, lo, hi, scale, rooms=(), y1=1.0, extra=None, pad=1.1, only=None, notes=(), dims=True, zmin=None, zmax=None):
    """from straight above, the front door at the bottom. lo..hi: the heights of the floor shown"""
    L = [o for o in b['L'] if o['n'] not in PEOPLE and not o['n'].startswith(SKIPU) and not (o['n'] == 'Chest' and o['s'][0] < .45) and o['n'] != 'Porch Roof' and not (o['n'] == 'Inglenook' and lo > 4)]; W, D = b['w'], b['d']; base = [o for o in L if abs(o['p'][0]) < W / 2 + 3.2 and abs(o['p'][2]) < D / 2 + 5.2]; S = []; xs = []; zs = []
    def X(x): return -x * scale
    def Y(z): return z * scale
    def poly(o, fill, st='#4a3b2a', w=1., op=1, dash=''):
        P = hull([(X(c[0]), Y(c[2])) for c in corners(o)]); S.append(f"<polygon points='{' '.join(f'{a:.1f},{c:.1f}' for a, c in P)}' fill='{fill}' stroke='{st}' stroke-width='{w}' opacity='{op}' {dash}/>")
    def span(o): y = [c[1] for c in corners(o)]; return min(y), max(y)
    outd = [o for o in base if o['n'] in ('Porch Deck', 'Doorstep', 'Terrace', 'Balcony', 'Chapel Steps', 'Stair Step', 'Deck', 'Tower Floor', 'Tomb Stair', 'Tomb Step')]
    for o in outd:
        a, c = span(o)
        if a < hi and (c > lo - .4) and (o['n'] != 'Balcony' or lo > 3) and (o['n'] not in ('Porch Deck', 'Doorstep', 'Terrace') or lo < 1): poly(o, '#e4d3b4', '#a08a68', .8)
    S.append(f"<rect x='{X(W / 2):.1f}' y='{Y(-D / 2):.1f}' width='{W * scale:.1f}' height='{D * scale:.1f}' fill='#f3e8d2'/>") if b['kind'] in ('log', 'cottage', 'inn', 'mill', 'chapel', 'sawmill', 'barn', 'watchtower', 'tomb') else None
    items = []; seen = collections.OrderedDict()
    for o in base:
        a, c = span(o); n = o['n']
        if n in ('Bedroom Rug', 'Hearth Rug', 'Sitting Rug', 'Aisle Runner', 'Passage Runner', 'Sanctuary Step', 'Hearthstone') and lo - .1 < c < hi: poly(o, col(o['c'], 1.15), '#8a5a44', .7, .75)
    for o in base:
        a, c = span(o); n = o['n']
        if WALLS(n) or n in ('Plinth', 'Footing', 'Roof', 'Ridge', 'Gables') or n in [q['n'] for q in outd] or 'Rug' in n or 'Runner' in n or n in ('Sanctuary Step', 'Hearthstone', 'Floorboards', 'Nave Floor', 'Floor') or n.startswith('Upper Floor') or 'Ceiling' in n or 'Beam' in n or 'Over' in n: continue
        if c < lo or a > hi - .3 or a < lo - .45 and c > hi + .4 and n not in ('Hearth Breast', 'Chimney', 'Inglenook', 'Oven', 'Leg', 'Shed Post', 'Post', 'Corner Post', 'Porch Post'): continue
        if any(k in n for k in ('Window', 'Shutter', 'Flower', 'Lantern', 'Door', 'Threshold', 'Lancet', 'Corner Post', 'Lean-to', 'Cloak', 'Jamb', 'Horn', 'Hanging', 'Jetty', 'Bracket', 'Sign', 'Tie ', 'Dormer', 'Brace', 'Rail Post', 'Baluster', 'Lintel', 'Herb', 'Arch', 'Gravestone', 'Spire', 'Belfry', 'Tower Side', 'Tower Front', 'Upper Side', 'Gable')) and n not in ('Flower Tub',): continue
        items.append((a, o))
    for a, o in sorted(items, key=lambda t: t[0]): poly(o, col(o['c'], 1.12), '#54402c', .8)
    for o in base:
        a, c = span(o); n = o['n']
        if WALLS(n) or n in ('Tower Side', 'Tower Front', 'Upper Side'):
            if a < lo + 1.2 and c > lo + 1.0 and n != 'Plinth': poly(o, '#5b4a3a' if n != 'Inner Wall' else '#8d7860', '#3a2e22', .6)
    for o in base:   # windows, doors
        a, c = span(o); n = o['n']
        if n in ('Window', 'Lancet', 'East Window') and lo < (a + c) / 2 < hi: q = dict(o, s=[o['s'][0], o['s'][1], .5] if o['s'][0] > o['s'][2] else [.5, o['s'][1], o['s'][2]]); poly(q, '#a9d3ea', '#2c6a8c', 1.4)
        if n in ('Door', 'Upper Door', 'Mill Door', 'Terrace Door') and lo < (a + c) / 2 < hi:
            w = max(o['s'][0], o['s'][2]); x, z = X(o['p'][0]), Y(o['p'][2] if n != 'Terrace Door' else -b['d'] / 2 + .25); s = w * scale; S.append(f"<rect x='{x - s / 2:.1f}' y='{z - .3 * scale:.1f}' width='{s:.1f}' height='{.6 * scale:.1f}' fill='#f3e8d2'/><path d='M{x - s / 2:.1f},{z:.1f} v{-s:.1f} A{s:.1f},{s:.1f} 0 0 1 {x + s / 2:.1f},{z:.1f}' fill='none' stroke='#1f3f7a' stroke-width='1.6'/>")
        if n == 'Inner Wall Over Door' and lo < a < hi + .3: x, z = X(o['p'][0]), Y(o['p'][2]); s = max(o['s'][0], o['s'][2]) * scale; S.append(f"<path d='M{x - s / 2:.1f},{z:.1f} h{s:.1f}' stroke='#1f3f7a' stroke-width='1.6' stroke-dasharray='4 3'/>")
    if extra: S.append(extra(X, Y, scale))
    for (x0, x1, z0, z1, t, sub) in rooms:   # a name in the clearest corner of each room
        cx, cz = X((x0 + x1) / 2), Y((z0 + z1) / 2); S.append(f"<g text-anchor='middle'><text x='{cx:.0f}' y='{cz:.0f}' class='rn'>{esc(t)}</text><text x='{cx:.0f}' y='{cz + 17:.0f}' class='rs'>{esc(sub)}</text></g>")
    # numbers
    no = {}; marks = []
    for a, o in sorted(items, key=lambda t: (t[1]['p'][2], -t[1]['p'][0])):
        if o['n'] in ITEM and (o['n'] != 'Bench Seat' or True):
            lab = ITEM[o['n']]; no.setdefault(lab, len(no) + 1); marks.append((X(o['p'][0]), Y(o['p'][2]), no[lab], lab))
    for o in base:
        a, c = span(o)
        if o['n'] in ('Bedroom Rug', 'Hearth Rug', 'Sitting Rug', 'Aisle Runner', 'Passage Runner') and lo - .1 < c < hi: lab = ITEM[o['n']]; no.setdefault(lab, len(no) + 1); marks.append((X(o['p'][0]) + 14, Y(o['p'][2]) + 12, no[lab], lab))
    put = []
    for x, y, k, lab in marks:
        if any(k == q[2] and math.hypot(x - q[0], y - q[1]) < 60 for q in put): continue
        for _ in range(8):
            t = next((q for q in put if math.hypot(x - q[0], y - q[1]) < 21), None)
            if not t: break
            dx, dy = x - t[0], y - t[1]; l = math.hypot(dx, dy) or 1; dx, dy = (dx / l, dy / l) if l > 1 else (0, 1); x, y = t[0] + dx * 22, t[1] + dy * 22
        put.append((x, y, k)); S.append(f"<circle cx='{x:.1f}' cy='{y:.1f}' r='10' fill='#fff' stroke='#1f3f7a' stroke-width='1.5'/><text x='{x:.1f}' y='{y + 4.3:.1f}' text-anchor='middle' class='nn'>{k}</text>")
    x0, x1 = X(W / 2), X(-W / 2); uw = [Y(c[2]) for o in base if o['n'] == 'Upper Wall' and lo > 3 for c in corners(o)]; z0, z1 = min([Y(-D / 2)] + uw), max([Y(D / 2)] + uw); front = max([Y(max(c[2] for c in corners(o))) for o in outd if lo < 1 and o['n'] != 'Stair Step'] + [z1]) if lo < 1 or b['kind'] == 'log' else z1
    front = max([front] + [y + 4 for _, y, _ in put]); top = min([z0] + [Y(min(c[2] for c in corners(o))) for o in outd if o['n'] == 'Terrace' and lo < 1])
    if dims: S.append(f"<g class='dm'><path d='M{x0},{top - 16} H{x1} M{x0},{top - 22} v12 M{x1},{top - 22} v12 M{x0 - 16},{z0} V{z1} M{x0 - 22},{z0} h12 M{x0 - 22},{z1} h12'/><text x='{(x0 + x1) / 2}' y='{top - 24}' text-anchor='middle'>{ft(W)}</text><text transform='translate({x0 - 24},{(z0 + z1) / 2}) rotate(-90)' text-anchor='middle'>{ft(D)}</text></g>")
    right = max([X(min(c[0] for c in corners(o))) for o in outd] + [x1]) if lo < 1 else x1; left = min([X(max(c[0] for c in corners(o))) for o in outd] + [x0])
    x0 = min(x0, left) - 48; y0 = top - 48; w = max(right, x1) + 14 - x0; h = front + 30 - y0; S.append(f"<text x='{(X(W / 2) + X(-W / 2)) / 2:.0f}' y='{front + 20:.0f}' text-anchor='middle' class='fr'>▲ FRONT (the way in)</text>")
    return f"<svg viewBox='{x0:.0f} {y0:.0f} {w:.0f} {h:.0f}' width='{w:.0f}' height='{h:.0f}'>{''.join(S)}</svg>", [(k, l) for l, k in no.items()]
def elev(b, side, scale, title, near=None):
    """from in front (side 0), or from the side with the front at the left (1): a guide to size"""
    L = [o for o in b['L'] if o['n'] not in PEOPLE and 'Light' not in o['n'] and o['c'] and abs(o['p'][0]) < b['w'] / 2 + 6 and abs(o['p'][2]) < b['d'] / 2 + 8]; S = []
    P2 = (lambda c: (-c[0], c[1], c[2])) if side == 0 else (lambda c: (-c[2], c[1], -c[0])); F = []
    for o in L:
        if o['n'] in ('Gables',): continue
        C = [P2(c) for c in corners(o)]; F.append((max(c[2] for c in C), o['n'], hull([(c[0], c[1]) for c in C]), col(o['c'])))
    for o in L:
        if o['n'] == 'Spire': x, z = P2(o['p'])[0], P2(o['p'])[2]; w = o['s'][0] / 2; F = [f for f in F if f[1] != 'Spire'] + [(z + w, 'Spire', [(x - w, o['p'][1]), (x, o['p'][1] + o['s'][1]), (x + w, o['p'][1])], col(o['c']))]
    roofs = [o for o in L if o['n'] == 'Roof']; g = [o for o in L if o['n'] == 'Gables']
    if roofs and g:
        along = abs(roofs[0]['p'][0]) > .5; ry = max(o['p'][1] for o in L if o['n'] == 'Ridge'); w = (b['w'] if along else b['d']) / 2; y = g[0]['p'][1]
        if along == (side == 0): F.append(((b['d'] if side == 0 else b['w']) / 2 + .01, 'Gable', [(-w, y), (0, ry - .1), (w, y)], col(g[0]['c'])))
    F.sort(key=lambda t: t[0]); xs = [p[0] for f in F for p in f[2]]; ys = [p[1] for f in F for p in f[2]]; X = lambda x: x * scale; Y = lambda y: -y * scale
    for _, n, P, c in F: S.append(f"<polygon points='{' '.join(f'{X(a):.1f},{Y(max(d, -.1)):.1f}' for a, d in P)}' fill='{c}' stroke='#3d2f22' stroke-width='.6'/>")
    x0, x1, t = min(xs), max(xs), max(ys); low = t * scale < 135; mx = x1 + .9; S.append(f"<path d='M{X(x0 - .6):.0f},0 H{X(mx + .6):.0f}' stroke='#6a5a44' stroke-width='1.5'/>")
    m = scale * 1.8; S.append(f"<g transform='translate({X(mx):.1f},0)' fill='#1f3f7a'><circle cx='0' cy='{-m * .92:.1f}' r='{m * .08:.1f}'/><rect x='{-m * .13:.1f}' y='{-m * .82:.1f}' width='{m * .26:.1f}' height='{m * .42:.1f}' rx='3'/><rect x='{-m * .11:.1f}' y='{-m * .42:.1f}' width='{m * .09:.1f}' height='{m * .42:.1f}'/><rect x='{m * .02:.1f}' y='{-m * .42:.1f}' width='{m * .09:.1f}' height='{m * .42:.1f}'/></g>")
    S.append(f"<g class='dm'><path d='M{X(x0) - 14:.0f},0 V{Y(t):.0f} M{X(x0) - 20:.0f},0 h12 M{X(x0) - 20:.0f},{Y(t):.0f} h12'/>" + ('' if low else f"<text transform='translate({X(x0) - 20:.0f},{Y(t) / 2:.0f}) rotate(-90)' text-anchor='middle'>{ft(t)} tall</text>") + "</g>"); tt = max(t, 1.95)
    vx = X(x0) - 40; w = X(mx) + 24 - vx; return f"<figure><svg viewBox='{vx:.0f} {Y(tt) - 10:.0f} {w:.0f} {-Y(tt) + 18:.0f}' width='{w:.0f}' height='{-Y(tt) + 18:.0f}'>{''.join(S)}</svg><figcaption>{title}{': ' + ft(t) + ' tall' if low else ''}</figcaption></figure>"
def fit(b, lo, hi, room, **k):   # the largest scale at which it goes in (wide, high)
    s = 40.
    for _ in range(40):
        svg, key = plan(b, lo, hi, s, **k); h = svg.split("height='")[1].split("'")[0]; w = svg.split("width='")[1].split("'")[0]
        if float(w) <= room[0] and float(h) <= room[1]: return svg, key
        s *= .955
    return svg, key
def fite(b, side, room, title):
    s = 70.
    for _ in range(70):
        f = elev(b, side, s, title); h = float(f.split("height='")[1].split("'")[0]); w = float(f.split("width='")[1].split("'")[0])
        if w <= room[0] and h <= room[1]: return f
        s *= .95
    return f
PAGES = []
def page(title, sub, body, tag=''): PAGES.append((title, f"<section><header><h1>{esc(title)}</h1><p>{sub}</p><b class='tag'>{esc(tag)}</b></header>{body}<footer><span>Luminar · Hearthvale plans for the artist</span><span>{len(PAGES) + 1}</span></footer></section>"))
def ul(L): return '<ul>' + ''.join(f'<li>{t}</li>' for t in L) + '</ul>'
def keylist(K): return "<ol class='key'>" + ''.join(f"<li><i>{k}</i>{esc(l)}</li>" for k, l in K) + '</ol>'
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'hearthvale.py')).read())
CSS = """@page{size:1600px 1000px;margin:0}*{box-sizing:border-box}body{margin:0;background:#fff;font:17px/1.42 'Open Sans','Noto Sans','DejaVu Sans',sans-serif;color:#2b2320}section{width:1600px;height:1000px;padding:34px 46px 40px;position:relative;overflow:hidden;page-break-after:always;background:#fffdf8}header{border-bottom:3px solid #1f3f7a;padding-bottom:9px;margin-bottom:16px;position:relative}h1{font:700 36px/1.1 Lora,serif;margin:0;color:#1f3f7a}header p{margin:5px 0 0;font-size:18px;max-width:1240px}.tag{position:absolute;right:0;top:6px;background:#1f3f7a;color:#fff;font-size:15px;padding:5px 13px;border-radius:4px}h2{font:700 21px/1.2 Lora,serif;color:#9a5a12;margin:0 0 6px}h2+ul,h2+ol{margin-top:0}ul{margin:0 0 14px;padding-left:20px}li{margin:3px 0}footer{position:absolute;left:46px;right:46px;bottom:14px;display:flex;justify-content:space-between;color:#8a7c6c;font-size:14px}.g{display:grid;gap:26px}.key{list-style:none;margin:0 0 12px;padding:0;columns:1}.key.two{columns:2}.key.three{columns:3;font-size:15px;line-height:1.3}.sm .key{font-size:14.5px;line-height:1.25}.sm .key i{font-size:12px;line-height:17px;min-width:20px;height:20px}.key li{display:flex;gap:9px;align-items:baseline;break-inside:avoid;margin:2.5px 0}.key i{font:700 13px/19px 'Open Sans',sans-serif;border:1.5px solid #1f3f7a;border-radius:50%;min-width:22px;height:22px;text-align:center;font-style:normal;color:#1f3f7a}figure{margin:0;text-align:center}figcaption{font-size:14.5px;color:#6a5c4c;margin-top:3px}.rn{font:700 17px Lora,serif;fill:#7a1f1f;paint-order:stroke;stroke:#f8efdc;stroke-width:5px}.rs{font:14px 'Open Sans',sans-serif;fill:#5a2a2a;paint-order:stroke;stroke:#f8efdc;stroke-width:4px}.nn{font:700 12px 'Open Sans',sans-serif;fill:#1f3f7a}.dm path{stroke:#1f3f7a;stroke-width:1.2;fill:none}.dm text{font:600 14.5px 'Open Sans',sans-serif;fill:#1f3f7a}.fr{font:700 13.5px 'Open Sans',sans-serif;fill:#1f3f7a}table{border-collapse:collapse;width:100%;font-size:16px}td,th{border-bottom:1px solid #e0d4bf;padding:5px 9px;text-align:left;vertical-align:top}th{color:#9a5a12;font-family:Lora,serif}.box{background:#f6eedd;border-left:5px solid #c98a2b;padding:11px 16px;margin-bottom:14px}code{font:600 15px 'DejaVu Sans Mono',monospace;color:#7a1f1f}.new{color:#a04a00;font-weight:700}"""
DOC = f"<!DOCTYPE html><meta charset='utf-8'><title>Hearthvale plans</title><style>{CSS}</style>" + ''.join(p for _, p in PAGES); open(OUT + '/plans.html', 'w').write(DOC)
async def shoot():
    from playwright.async_api import async_playwright
    async with async_playwright() as p:
        b = await p.chromium.launch(executable_path='/usr/bin/google-chrome'); g = await b.new_page(viewport=dict(width=1600, height=1000)); await g.goto('file://' + os.path.abspath(OUT + '/plans.html')); await g.wait_for_timeout(600)
        over = await g.evaluate("[...document.querySelectorAll('section')].map((s,i)=>{const b=s.getBoundingClientRect(),f=s.querySelector('footer').getBoundingClientRect().top;let m=0,r=0;s.querySelectorAll('*').forEach(e=>{if(e.closest('footer'))return;const q=e.getBoundingClientRect();m=Math.max(m,q.bottom-f);r=Math.max(r,q.right-b.right+30)});return [i+1,Math.round(m),Math.round(r)]}).filter(a=>a[1]>0||a[2]>0)"); print('too full:', over)
        for i, s in enumerate(await g.query_selector_all('section')): n = ''.join(c if c.isalnum() else '-' for c in PAGES[i][0].replace('’', '').replace("'", '')).strip('-'); 
        S = await g.query_selector_all('section')
        for i, s in enumerate(S): n = ' '.join(''.join(c if c.isalnum() else ' ' for c in PAGES[i][0].replace('’', '').replace("'", '')).split()).replace(' ', '-').lower(); await s.screenshot(path=f'{OUT}/pages/{i + 1:02d}-{n}.png')
        await g.pdf(path=OUT + '/Hearthvale-plans.pdf', width='1600px', height='1000px', print_background=True, prefer_css_page_size=True); await b.close(); print(len(S), 'pages')
asyncio.run(shoot())
