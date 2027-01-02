"""The Luminar Knight, plate by plate: the artist's ten plates (each from the front, at 45 degrees and from the side), every one a thin shell of its own
laid over the undersuit and hung on one joint, so that no plate bends: narrow ones slide over each other instead.
    python3 Tools/art/plates/plates.py <folder with the plates' pictures>        -> Assets/Luminar/Resources/Suits/plated*.bytes, from azure's undersuit, helm, cape and sword"""
import sys, os, glob
import numpy as np, cv2
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); import lsut
OUT = os.environ.get('SUITS') or HERE + '/../../../Assets/Luminar/Resources/Suits/'; SRC = HERE + '/../../../Assets/Luminar/Resources/Suits/'
J = lsut.JO.index; sm = lambda t: (lambda t: t * t * (3 - 2 * t))(np.clip(t, 0, 1))
NU, NV = 33, 11
# Each lame: f: its rows in the front picture, [(how far down it, [(out from the middle, row), ...])]; s: the same in the side one, [(x, row), ...] from its front edge back; zc, ze: how far out it stands in the
# middle and at its edge, by row; arc: how far round it goes; on: joints (its left ones) and how much of each; under: how many lie over it
P = {}
P['shoulder'] = dict(pic='03 shoulder', cx=272, at=(.240, 1.535, 0), face=(1, 0), row0=72, px=.00046, py=.00043, lames=[
    dict(f=[(0, [(0, 68), (60, 77), (120, 114), (170, 164), (207, 232), (228, 318)]), (1, [(0, 374), (70, 383), (100, 396), (133, 418), (150, 388), (176, 335), (190, 322), (228, 346)])], zc=[(68, -120), (76, -60), (90, 10), (110, 70), (150, 130), (200, 172), (260, 198), (374, 212)], ze=[(300, -75)], on={'half': 1}),
    dict(f=[(0, [(0, 384), (128, 424), (158, 392)]), (1, [(0, 499), (90, 509), (140, 527), (161, 541)])], zc=[(384, 200), (499, 206)], ze=[(384, -50)], on={'half': .55, 'upperarm': .45}, under=1),
    dict(f=[(0, [(0, 509), (125, 534), (150, 545)]), (1, [(0, 631), (90, 641), (150, 668), (176, 676)])], zc=[(500, 192), (640, 206)], ze=[(500, -50)], on={'half': .2, 'upperarm': .8}, under=2)])
P['upperarm'] = dict(pic='04 upper arm', cx=245, at=(.2515, 1.345, 0), face=(1, 0), row0=70, px=.000325, py=.00031, lames=[
    dict(f=[(0, [(0, 76), (30, 88), (50, 72), (100, 76), (170, 90), (212, 116)]), (1, [(0, 500), (20, 482), (80, 458), (150, 466), (192, 482)])], s=[(0, [(75, 105), (130, 82), (250, 97), (392, 152)]), (1, [(68, 508), (150, 480), (270, 510), (372, 538)])], zc=[(76, 222), (490, 215)], ze=[(100, 0)], round=.92, on={'upperarm': 1}, under=1)])
P['elbow'] = dict(pic='05 elbow', cx=197, at=(.2582, 1.1376, .0), face=(.72, -.69), row0=325, px=.00053, py=.00036, lames=[
    dict(f=[(0, [(0, 27), (60, 47), (110, 92), (131, 128)]), (1, [(0, 195), (60, 205), (105, 245), (126, 262)])], s=[(0, [(222, 28), (318, 122)]), (1, [(108, 190), (190, 205), (258, 250)])], zc=[(27, 118), (190, 124)], ze=[(27, -75)], on={'upperarm': 1}, under=1),
    dict(f=[(0, [(0, 480), (60, 470), (105, 430), (118, 405)]), (1, [(0, 649), (60, 628), (126, 561)])], s=[(0, [(128, 478), (190, 455), (245, 408)]), (1, [(170, 649), (250, 615), (316, 561)])], zc=[(480, 118), (649, 116)], ze=[(405, -75)], on={'lowerarm': 1}, under=1),
    dict(f=[(0, [(0, 180), (70, 202), (115, 250), (138, 322)]), (.5, [(0, 322), (139, 323)]), (1, [(0, 469), (70, 446), (115, 398), (138, 326)])], s=[(0, [(108, 178), (190, 198), (255, 262), (280, 322)]), (.5, [(28, 318), (75, 322), (280, 325)]), (1, [(112, 470), (190, 440), (250, 392), (280, 328)])], zc=[(180, 128), (230, 150), (300, 172), (322, 178), (345, 172), (420, 150), (469, 128)], ze=[(300, -40)], on={'upperarm': .5, 'lowerarm': .5})])
P['forearm'] = dict(pic='06 forearm', cx=200, at=(.2605, 1.045, .009), face=(1, 0), row0=60, big=[(60, 1.10), (350, 1.12), (560, 1.04)], px=.00048, py=.00033, lames=[
    dict(f=[(0, [(0, 66), (60, 74), (115, 90), (150, 86), (157, 120)]), (.5, [(0, 300), (114, 300)]), (.86, [(0, 468), (60, 473), (99, 492)]), (1, [(0, 548), (60, 557), (98, 580), (107, 596)])], s=[(0, [(118, 102), (155, 75), (210, 92), (283, 97), (345, 200)]), (.5, [(92, 300), (290, 330)]), (.86, [(60, 490), (130, 502), (192, 530), (225, 545)]), (1, [(46, 574), (120, 592), (195, 618), (225, 630)])], zc=[(66, 142), (300, 122), (560, 104)], ze=[(66, 0)], round=.9, on={'lowerarm': 1})])
P['hip'] = dict(pic='07 hip', cx=187, at=(.100, 1.03, .005), face=(.90, .44), row0=142, px=.00056, py=.00046, flat=1, lames=[
    dict(f=[(0, [(0, 142), (136, 143)]), (1, [(0, 375), (145, 299)])], zc=[(142, 212), (375, 242)], ze=[(142, 142), (375, 172)], arc=62, on={'pelvis': .75, 'thigh': .25}),
    dict(f=[(0, [(0, 380), (135, 306)]), (1, [(0, 512), (145, 411)])], zc=[(380, 246), (512, 250)], ze=[(300, 176)], arc=62, on={'pelvis': .5, 'thigh': .5}, under=1),
    dict(f=[(0, [(0, 518), (130, 418)]), (.35, [(0, 560), (146, 500)]), (1, [(0, 709), (75, 636), (147, 540)])], zc=[(516, 246), (709, 236)], ze=[(420, 176)], arc=62, on={'pelvis': .35, 'thigh': .65}, under=2)])
P['thigh'] = dict(pic='08 thigh', cx=190, at=(.1051, .865, 0), face=(0, 1), row0=30, big=[(30, 1.20), (300, 1.22), (670, 1.20)], px=.00062, py=.00037, lames=[
    dict(f=[(0, [(0, 68), (70, 57), (144, 32)]), (.5, [(0, 245), (157, 245)]), (1, [(0, 455), (55, 474), (100, 502), (128, 518)])], s=[(0, [(44, 102), (110, 62), (262, 28)]), (.5, [(46, 250), (272, 245)]), (1, [(60, 466), (175, 536), (233, 536)])], zc=[(68, 158), (250, 145), (455, 126)], ze=[(30, -40)], straps=[(110, 200), (330, 410)], on={'thigh': 1}),
    dict(f=[(0, [(0, 462), (55, 480), (120, 520)]), (1, [(0, 669), (134, 578)])], s=[(0, [(68, 478), (170, 542), (230, 542)]), (1, [(82, 668), (150, 622), (236, 588)])], zc=[(455, 118), (669, 112)], ze=[(500, -40)], on={'thigh': 1}, under=1)])
P['knee'] = dict(pic='09 knee', cx=172, at=(.1051, .5826, 0), face=(0, 1), row0=440, big=[(60, 1.22), (440, 1.26), (725, 1.28)], px=.00062, py=.00028, lames=[
    dict(f=[(0, [(0, 84), (106, 60)]), (.5, [(0, 200), (116, 200)]), (1, [(0, 312), (50, 330), (95, 385)])], s=[(0, [(74, 108), (150, 62), (237, 27)]), (.5, [(86, 215), (252, 215)]), (1, [(88, 335), (165, 392), (230, 392)])], zc=[(84, 112), (200, 124), (312, 134)], ze=[(84, -30)], on={'thigh': 1}, under=2),
    dict(f=[(0, [(0, 575), (50, 550), (95, 500)]), (1, [(0, 723), (60, 682), (108, 592)])], s=[(0, [(112, 578), (160, 548), (222, 500)]), (1, [(142, 721), (200, 655), (250, 590)])], zc=[(575, 124), (723, 112)], ze=[(500, -20)], on={'calf': 1}, under=1),
    dict(f=[(0, [(0, 332), (50, 364), (80, 405), (96, 436)]), (.5, [(0, 438), (97, 438)]), (1, [(0, 571), (50, 535), (80, 480), (96, 440)])], s=[(0, [(84, 348), (135, 388), (185, 440)]), (.5, [(30, 450), (185, 450)]), (1, [(106, 566), (150, 520), (185, 460)])], tall=1.6, zc=[(332, 126), (438, 168), (571, 122)], ze=[(438, -22)], disc=(190, 450, 39, .034, .0775), sharp=1, on={'thigh': .5, 'calf': .5})])
P['shin'] = dict(pic='10 shin', cx=148, at=(.1051, .527, 0), face=(0, 1), row0=85, big=[(30, 1.20), (150, 1.26), (300, 1.36), (460, 1.34), (600, 1.16), (760, 1.12)], px=.00068, py=.00070, lames=[
    dict(f=[(0, [(0, 245), (92, 150)]), (.3, [(0, 310), (109, 285)]), (.68, [(0, 460), (67, 460)]), (1, [(0, 560), (84, 600)])], s=[(0, [(80, 250), (185, 168), (244, 150)]), (.3, [(80, 300), (248, 290)]), (.68, [(112, 460), (222, 460)]), (1, [(110, 556), (165, 590), (240, 590)])], zc=[(245, 82), (310, 84), (460, 66), (560, 82)], ze=[(245, 0)], round=.95, on={'calf': 1}, under=1),
    dict(f=[(0, [(0, 88), (45, 65), (97, 29)]), (1, [(0, 259), (50, 205), (95, 146)])], s=[(0, [(30, 97), (135, 26)]), (1, [(78, 256), (185, 152)])], zc=[(88, 104), (259, 88)], ze=[(30, 10)], on={'calf': 1}),
    dict(f=[(0, [(0, 606), (50, 624), (90, 664)]), (1, [(0, 714), (60, 726), (97, 757)])], s=[(0, [(98, 645), (170, 692)]), (1, [(32, 730), (150, 779)])], zc=[(606, 98), (714, 136)], ze=[(642, -10)], on={'calf': .5, 'foot': .5}, under=1),
    dict(f=[(0, [(0, 534), (60, 562), (90, 592)]), (1, [(0, 611), (50, 626), (95, 668)])], s=[(0, [(105, 546), (160, 598), (208, 573), (250, 608)]), (1, [(70, 612), (170, 686), (256, 618)])], zc=[(534, 84), (611, 104)], ze=[(534, 0)], round=.8, on={'calf': 1})])
tab = lambda p, x: np.interp(x, [a for a, _ in p], [b for _, b in p])
def sheet(rows, q, v):   # q across (0 to 1 of each row's width), v down: where it lies in the picture
    V = [r[0] for r in rows]; XY = []
    for _, line in rows: l = np.array(line, float); x = l[0, 0] + (l[-1, 0] - l[0, 0]) * q; XY.append((x, np.interp(x, l[:, 0], l[:, 1]) if l[-1, 0] > l[0, 0] else np.full_like(x, l[0, 1])))
    XY = np.array(XY); v = np.broadcast_to(v, q.shape); i = np.clip(np.searchsorted(V, v, 'right') - 1, 0, len(V) - 2); V = np.array(V); f = (v - V[i]) / (V[i + 1] - V[i]); a = np.indices(q.shape)
    g = lambda c: XY[(i, c, *a)] * (1 - f) + XY[(i + 1, c, *a)] * f; return g(0), g(1)
def shape(p, l, th, v, down=0.):   # where it lies on him: across, out, and up
    if 'round' in l: q = np.abs(np.sin(th)); x, r = sheet(l['f'], q, v); rc = sheet(l['f'], np.zeros_like(q), v)[1]; c = np.cos(th); z = tab(l['zc'], rc) * np.where(c > 0, c, c * l['round']); d = l.get('under', 0) * .0035 + down; X, Z, Y = np.sign(th) * x * p['px'] * tab(p.get('big', [(0, 1)]), r), z * p['px'] * tab(p.get('big', [(0, 1)]), r), p['at'][1] - (r - p['row0']) * p['py'] * l.get('tall', 1); n = np.hypot(X, Z) + 1e-6; return X - X / n * d, Y, Z - Z / n * d
    A = np.radians(l.get('arc', 90)); q = np.abs(np.sin(th)) / np.sin(A); x, r = sheet(l['f'], q, v); c = (np.cos(th) - np.cos(A)) / (1 - np.cos(A))
    if l.get('sharp'): c = c * .45 + .55 * (1 - np.abs(th) / A)
    rc = sheet(l['f'], np.zeros_like(q), v)[1]; z = tab(l['ze'], r) + (tab(l['zc'], rc) - tab(l['ze'], r)) * c; d = l.get('under', 0) * .0035 + down
    X, Z, Y = np.sign(th) * x * p['px'] * tab(p.get('big', [(0, 1)]), r), z * p['px'] * tab(p.get('big', [(0, 1)]), r), p['at'][1] - (r - p['row0']) * p['py'] * l.get('tall', 1); n = np.hypot(X, Z) + 1e-6; return X - X / n * d, Y, Z - Z / n * d
def skin(im):   # his plates only: the grey page round them painted over with the plate's own colours
    v = im.astype(int); page = (np.abs(v - np.array([200, 200, 200])).max(2) < 16).astype(np.uint8); n, lab, st, _ = cv2.connectedComponentsWithStats(page, connectivity=4); m = np.zeros(page.shape, bool)
    for i in range(1, n):
        x, y, w, h = st[i, :4]
        if x == 0 or y == 0 or x + w == page.shape[1] or y + h == page.shape[0]: m |= lab == i
    keep = cv2.erode((~m).astype(np.uint8), np.ones((7, 7), np.uint8)); _, li = cv2.distanceTransformWithLabels(1 - keep, cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL); ys, xs = np.where(keep); by = np.zeros(li.max() + 1, int); by[li[ys, xs]] = np.arange(len(ys)); k = by[li]; return im[ys[k], xs[k]]
def picture(folder, name):
    got = [glob.glob(f'{folder}/{name}*{v}.png')[0] for v in ('1 front', '3 side')]; return [skin(cv2.imread(g)).astype(np.float32) for g in got]
def paint(p, l, front, side, w, h):
    A = np.radians(180 if 'round' in l else l.get('arc', 90)); th, v = np.meshgrid((np.arange(w) + .5) / w * 2 * A - A, (np.arange(h) + .5) / h); q = np.abs(np.sin(th)) / np.sin(min(A, np.pi / 2)); x, r = sheet(l['f'], q * .985, v); I = cv2.remap(front, (p['cx'] + np.sign(th) * x).astype(np.float32), r.astype(np.float32), cv2.INTER_CUBIC, borderMode=cv2.BORDER_REPLICATE)
    if 's' in l: X, R = sheet(l['s'], (1 - np.cos(th)) / 2 if 'round' in l else 1 - np.cos(th), v); S = cv2.remap(side, X.astype(np.float32), R.astype(np.float32), cv2.INTER_CUBIC, borderMode=cv2.BORDER_REPLICATE); k = (sm((np.abs(np.degrees(th)) - 48) / 10) * sm((132 - np.abs(np.degrees(th))) / 10))[..., None]; I = I * (1 - k) + S * k
    return np.clip(I, 0, 255)
def thin(d, parts, T, tris, order):   # his undersuit made to fill the plates: fuller legs, hamstrings and calves, and boots to match
    for n, k9 in (('uleg', 1.10), ('uarm', 1.0), ('boot', 1.10)):
        ix = np.unique(tris[order.index(n)]); v = d['P'][ix]; c = np.where(v[:, 0] < 0, -1, 1) * (.254 if n == 'uarm' else .1051); k = 1 - (1 - k9) * (sm((v[:, 1] - .40) / .08) * sm((.90 - v[:, 1]) / .08) if n == 'uleg' else 1); k = np.where((n == 'uleg') & (v[:, 1] < .46), 1.25, k); v[:, 0] = c + (v[:, 0] - c) * k; v[:, 2] *= (np.where((n == 'uleg') & (v[:, 2] < 0), k * 1.14, k) if n != 'boot' else 1.04); d['P'][ix] = v; d['Q'][ix] = v
def build(folder):
    d = lsut.read(SRC + 'azure.bytes'); T, old = d['T'], d['parts']; gone = {'shoulder', 'upperarm', 'forearm', 'shin', 'thigh', 'shaft'}; order = [n for n in old if n not in gone]; tris = []; parts = {}; at = 0
    for n in order: r = old[n]; t = np.concatenate([T.ravel()[r[i]:r[i] + r[i + 1]] for i in range(0, len(r), 2)]).reshape(-1, 3); tris.append(t); parts[n] = [at, t.size]; at += t.size
    V = {k: [d[k]] for k in ('P', 'Q', 'N', 'U', 'S', 'W', 'Y')}; nv = len(d['P']); d['P'][:] = d['Q']; thin(d, parts, T, tris, order); WIDE = 3072; d['P'][:] = d['Q']
    big = cv2.imdecode(np.fromfile(SRC + 'azure_paint.bytes', np.uint8), 1); frm = cv2.imdecode(np.fromfile(SRC + 'azure_form.bytes', np.uint8), 1); H, W0 = big.shape[:2]; paper = np.zeros((H, WIDE, 3), np.uint8); paper[:, :W0] = big; form = np.zeros((H // 2, WIDE // 2, 3), np.uint8); form[:] = (255, 0, 128); form[:, :W0 // 2] = frm[:H // 2]; d['U'][:, 0] *= W0 / WIDE
    if d['ns']: d['SU'][:, 0] *= W0 / WIDE
    BELT = (WIDE - 204, H - 84); leather = cv2.imread(glob.glob(f'{folder}/08 thigh*3 side.png')[0])[128:196, 284:312]; paper[BELT[1]:BELT[1] + 80, BELT[0]:BELT[0] + 200] = cv2.resize(np.hstack([leather, leather[:, ::-1]] * 3), (200, 80), interpolation=cv2.INTER_CUBIC)
    cx, cy, row = W0 + 4, 4, 0
    for name, p in P.items():
        front, side = picture(folder, p['pic']); t0 = at
        for l in p['lames']:
            A = np.radians(180 if 'round' in l else l.get('arc', 90)); wide = max(x[-1][0] for _, x in l['f']) * (1.6 if 'round' in l else 1); tall = max(y for _, y in l['f'][-1][1]) - min(y for _, y in l['f'][0][1]); w, h = int(min(wide * 1.7, 440)) // 2 * 2, int(min(tall * .80, 360)) // 2 * 2
            if cx + w + 4 > WIDE: cx, cy, row = W0 + 4, cy + row + 6, 0
            assert cy + h + 4 < H, (name, cy, h); im = paint(p, l, front, side, w, h); paper[cy:cy + h, cx:cx + w] = im; row = max(row, h)
            hs = cv2.cvtColor(im.astype(np.uint8), cv2.COLOR_BGR2HSV).astype(float); brown = (hs[..., 2] < 120) & (hs[..., 1] > 70); dark = hs[..., 2] < 45; metal = cv2.GaussianBlur((~(brown | dark)).astype(np.float32), (0, 0), 1.5); g = cv2.GaussianBlur(im.mean(2).astype(np.float32), (0, 0), 1.); rel = np.clip(128 + (g - cv2.GaussianBlur(g, (0, 0), 9)) * .5, 0, 255)
            f9 = np.stack([np.full_like(metal, 255), metal * 255, rel], 2); x2, y2 = cx // 2, cy // 2; q9 = cv2.resize(f9, (w // 2, h // 2), interpolation=cv2.INTER_AREA); form[y2:y2 + h // 2, x2:x2 + w // 2] = q9
            th, v = np.meshgrid(np.linspace(-A, A, NU), np.linspace(0, 1, NV)); O = np.stack(shape(p, l, th, v), 2); I9 = np.stack(shape(p, l, th, v, .0045), 2); ring = [(0, j) for j in range(NU)] + [(i, NU - 1) for i in range(1, NV)] + [(NV - 1, j) for j in range(NU - 2, -1, -1)] + [(i, 0) for i in range(NV - 2, -1, -1)]; e = np.array(ring); G = np.concatenate([O.reshape(-1, 3), O[e[:, 0], e[:, 1]], I9[e[:, 0], e[:, 1]]]); nr = len(ring); b = NU * NV
            a = np.arange(b).reshape(NV, NU); qd = np.stack([a[:-1, :-1], a[1:, :-1], a[1:, 1:], a[:-1, 1:]], 2).reshape(-1, 4); t = np.vstack([qd[:, [0, 1, 2]], qd[:, [0, 2, 3]], *[[(b + i, b + nr + i, b + i + 1), (b + i + 1, b + nr + i, b + nr + i + 1)] for i in range(nr - 1)]])
            uu = np.stack([cx + .5 + (th / A * .5 + .5) * (w - 1), cy + .5 + v * (h - 1)], 2); ue = uu[e[:, 0], e[:, 1]]; mid = np.array([cx + w / 2, cy + h / 2]); ui = ue + np.clip(mid - ue, -4, 4); ue = ue + np.clip(mid - ue, -2, 2); U = np.concatenate([uu.reshape(-1, 2), ue, ui]); U = np.stack([U[:, 0] / WIDE, U[:, 1] / H], 1); U[:, 1] = 1 - U[:, 1]
            for s in (-1, 1):   # his left is -x
                fx, fz = p['face'][0] * s, p['face'][1]; n9 = np.hypot(fx, fz); fx, fz = fx / n9, fz / n9; q = np.stack([p['at'][0] * s + fx * G[:, 2] + fz * G[:, 0], G[:, 1], p['at'][2] + fz * G[:, 2] - fx * G[:, 0]], 1); c = q[:b].reshape(NV, NU, 3); ax = np.array([p['at'][0] * s, 0, p['at'][2]]); tt = t.copy(); gn = np.cross(q[t[:, 1]] - q[t[:, 0]], q[t[:, 2]] - q[t[:, 0]]); m = len(qd) * 2; out = (q[t[:, 0]] - ax) * [1, 0, 1]
                if (gn[:m] * out[:m]).sum() < 0: tt = tt[:, [0, 2, 1]]; gn = -gn
                nn = np.zeros_like(q); [np.add.at(nn, tt[:, i], gn) for i in range(3)]; nn /= np.linalg.norm(nn, axis=1, keepdims=True) + 1e-12
                S = np.zeros((len(q), 4), np.uint8); Wt = np.zeros((len(q), 4), np.uint8); left = 255; on = list(l['on'].items())
                for i, (j, k) in enumerate(on): S[:, i] = J(j if j == 'pelvis' else j + ('_l' if s < 0 else '_r')); k = left if i == len(on) - 1 else int(round(255 * k)); Wt[:, i] = k; left -= k
                tris.append(tt + nv); at += tt.size; nv += len(q); [V[k].append(x) for k, x in zip(('P', 'Q', 'N', 'U', 'S', 'W', 'Y'), (q, q, nn, U, S, Wt, np.zeros(len(q), np.uint8)))]
            cx += w + 6
            if 'disc' in l:   # the round boss at each side of his knee
                u0, v0, r9, big9, off = l['disc']; im = cv2.resize(side[v0 - r9:v0 + r9, u0 - r9:u0 + r9], (80, 80), interpolation=cv2.INTER_CUBIC); lx, ly = WIDE - 300, H - 84; paper[ly:ly + 80, lx:lx + 80] = np.clip(im, 0, 255); form[ly // 2:ly // 2 + 40, lx // 2:lx // 2 + 40] = (255, 255, 128); ph = np.linspace(0, 2 * np.pi, 19); rg = [(.0, .020), (.42, .010), (.72, .009), (.96, .007), (1., -.004)]
                for s in (-1, 1):
                    for o9 in (-1, 1):
                        q = np.array([[p['at'][0] * s + o9 * (off + h9), p['at'][1] + np.sin(a) * k9 * big9 * .86, p['at'][2] - .006 + np.cos(a) * k9 * big9] for k9, h9 in rg for a in ph]); nn = np.array([[o9 * .8, np.sin(a) * .6 * (k9 > 0), np.cos(a) * .6 * (k9 > 0)] for k9, _ in rg for a in ph]); nn /= np.linalg.norm(nn, axis=1, keepdims=True); a = np.arange(95).reshape(5, 19); qd = np.stack([a[:-1, :-1], a[1:, :-1], a[1:, 1:], a[:-1, 1:]], 2).reshape(-1, 4); tt = np.vstack([qd[:, [0, 1, 2]], qd[:, [0, 2, 3]]]); gn = np.cross(q[tt[:, 1]] - q[tt[:, 0]], q[tt[:, 2]] - q[tt[:, 0]]); tt = tt[:, ::-1] if (gn * nn[tt[:, 0]]).sum() < 0 else tt
                        U = np.array([[(lx + 40 - np.cos(a) * k9 * 38) / WIDE, 1 - (ly + 40 - np.sin(a) * k9 * 38) / H] for k9, _ in rg for a in ph]); S = np.zeros((95, 4), np.uint8); S[:, 0], S[:, 1] = (J('thigh_l'), J('calf_l')) if s < 0 else (J('thigh_r'), J('calf_r')); Wt = np.zeros((95, 4), np.uint8); Wt[:, 0] = 128; Wt[:, 1] = 127; tris.append(tt + nv); at += tt.size; nv += 95; [V[k].append(x) for k, x in zip(('P', 'Q', 'N', 'U', 'S', 'W', 'Y'), (q, q, nn, U, S, Wt, np.zeros(95, np.uint8)))]
            for r0, r1 in l.get('straps', []):   # leather round the back of his leg
                ph = np.linspace(-np.pi / 2, np.pi / 2, 13); rr = np.repeat([[r0], [r1]], 13, 1); k9 = (rr - 30) / 640.; rad = .108 - .036 * k9; X = np.sin(ph) * rad; Z = -np.cos(ph) * rad * 1.10; Y = p['at'][1] - (rr - p['row0']) * p['py']; lx, ly = BELT
                for s in (-1, 1):
                    q = np.stack([p['at'][0] * s + X, Y, p['at'][2] + Z], 2).reshape(-1, 3); nn = np.stack([X, 0 * X, Z], 2).reshape(-1, 3); nn /= np.linalg.norm(nn, axis=1, keepdims=True); a = np.arange(26).reshape(2, 13); qd = np.stack([a[:-1, :-1], a[1:, :-1], a[1:, 1:], a[:-1, 1:]], 2).reshape(-1, 4); tt = np.vstack([qd[:, [0, 1, 2]], qd[:, [0, 2, 3]]]); gn = np.cross(q[tt[:, 1]] - q[tt[:, 0]], q[tt[:, 2]] - q[tt[:, 0]]); tt = tt[:, ::-1] if (gn * nn[tt[:, 0]]).sum() < 0 else tt
                    U = np.stack([(lx + np.repeat([np.linspace(2, 198, 13)], 2, 0)) / WIDE, 1 - (ly + np.repeat([[2.], [78.]], 13, 1)) / H], 2).reshape(-1, 2); S = np.zeros((26, 4), np.uint8); S[:, 0] = J('thigh_l' if s < 0 else 'thigh_r'); Wt = np.zeros((26, 4), np.uint8); Wt[:, 0] = 255; tris.append(tt + nv); at += tt.size; nv += 26; [V[k].append(x) for k, x in zip(('P', 'Q', 'N', 'U', 'S', 'W', 'Y'), (q, q, nn, U, S, Wt, np.zeros(26, np.uint8)))]
        parts[name] = [t0, at - t0]
    T = np.vstack(tris); used = np.unique(np.concatenate([T.ravel(), d['blade'].ravel(), d['scab'].ravel()])); to = np.zeros(nv, int); to[used] = np.arange(len(used))
    for k in V: d[k] = np.concatenate(V[k])[used]
    d['T'] = to[T]; d['blade'] = to[d['blade']]; d['scab'] = to[d['scab']]; d['parts'] = parts
    if d['ns']:   # his hips are in plate now: no cloth at his sides
        keep = [i for i, (h, _, _) in enumerate(d['nets']) if h[0] < 2]; side9 = np.isin(d['SK'], [2, 3]); t = d['ST'].astype(int); print('   cloth kinds', np.unique(d['SK'])); d['nets'] = [d['nets'][i] for i in keep]; t = t[~side9[t].any(1)]; u9 = np.unique(t); to = np.zeros(d['ns'], int); to[u9] = np.arange(len(u9)); d['ST'] = to[t]; d['ns'] = len(u9)
        for k in ('SP', 'SQ', 'SN', 'SU', 'SK'): d[k] = d[k][u9]
    d['leg'] = .032   # his legs set a little farther apart, for they're stouter
    lsut.write(d, OUT + 'plated.bytes'); cv2.imencode('.jpg', paper, [1, 90])[1].tofile(OUT + 'plated_paint.bytes'); cv2.imencode('.jpg', form, [1, 88])[1].tofile(OUT + 'plated_form.bytes'); print('plated', len(d['P']), 'points', len(d['T']), 'triangles', 'picture used to row', cy + row, 'of', H)
if __name__ == '__main__': build(sys.argv[1])
