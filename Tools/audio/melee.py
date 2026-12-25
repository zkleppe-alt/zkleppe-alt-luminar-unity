#!/usr/bin/env python3
"""The melee's music and its rally horn: "Shoulder to Shoulder", a stamping four for shawm, lute, flute and big drums. The blades are the
duel's, the crowd and trumpets the joust's. Writes Web/melee/audio/*.mp3 and Assets/Luminar/Resources/Melee/*.ogg.
python3 Tools/audio/melee.py"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import songs as S; from songs import *
S.WEB = f'{ROOT}/Web/melee/audio'; S.UNI = f'{ROOT}/Assets/Luminar/Resources/Melee'
for d in (S.WEB, S.UNI): os.makedirs(d, exist_ok=True)
SR = S.SR
def tune():
    s = Song(152); A = 'Em Em D D Em Em G D Em Em D D C D Em Em'.split(); B = 'G G D D Am Am Em Em G G D D C D Em Em'.split()
    ma = 'E5 1 E5 .5 F#5 .5 G5 1 F#5 .5 E5 .5 | E5 1 B4 1 B4 2 | D5 1 D5 .5 E5 .5 F#5 1 E5 .5 D5 .5 | D5 1 A4 1 A4 2 | E5 1 E5 .5 F#5 .5 G5 1 A5 1 | B5 1.5 A5 .5 G5 1 F#5 1 | G5 1 F#5 .5 E5 .5 D5 1 B4 1 | D5 3 r 1 | E5 1 E5 .5 F#5 .5 G5 1 F#5 .5 E5 .5 | E5 1 B4 1 B4 2 | D5 1 D5 .5 E5 .5 F#5 1 E5 .5 D5 .5 | D5 1 A4 1 A4 2 | C5 1 E5 1 G5 1 E5 1 | F#5 1 E5 .5 D5 .5 F#5 1 A5 1 | E5 3 r 1 | E5 1 E5 1 E5 2'
    mb = 'B5 1.5 A5 .5 G5 1 B5 1 | D6 2 B5 2 | A5 1.5 G5 .5 F#5 1 A5 1 | A5 2 F#5 2 | E5 1 A5 1 C6 1 B5 .5 A5 .5 | A5 2 E5 2 | G5 1 F#5 .5 E5 .5 F#5 1 G5 1 | E5 3 r 1 | B5 1.5 A5 .5 G5 1 B5 1 | D6 2 B5 2 | A5 1.5 G5 .5 F#5 1 A5 1 | A5 2 F#5 2 | G5 1 E5 1 C5 1 E5 1 | F#5 1 G5 .5 F#5 .5 D5 1 F#5 1 | E5 3 r 1 | E5 1 E5 1 E5 2'
    def bar(b, c, i, lv):
        r = ch(c, 38)[0]; r -= 12 if r > 47 else 0
        for x, q in ((0, r), (1.5, r), (2, r + 7), (3, r)): s.add(b + x, .8, BASS, q, .8 if x == 0 else .6)
        for x in (0, 2): s.add(b + x, .3, KICK, 0, .95); s.add(b + x, .3, TOM, 38, .9, -.1)
        s.add(b + 1.5, .2, KICK, 0, .5)
        for x in (1, 3): s.add(b + x, .2, SNARE, 0, .55 if lv else .35); s.add(b + x, .15, TOM, 45, .5, .2)
        if lv:
            for x in range(8): s.add(b + x / 2, .1, TAMB, 0, .4 if x % 2 else .22, .4)
        for x in (.5, 1, 1.5, 2.5, 3, 3.5):
            for k, q in enumerate(ch(c, 55)): s.add(b + x + k * .01, .25, MUTE, q, .38, -.4)
        if i % 8 == 7: fill(s, b + 2)
    b = 0
    for k in range(4): bar(b, 'Em', 0, 0); b += 4
    for kind in 'aAbAbB':
        for i, c in enumerate(A if kind in 'aA' else B): bar(b + i * 4, c, i, kind != 'a')
        m = ma if kind in 'aA' else mb
        if kind == 'a': s.line(b, m, LUTE, .9, -.1); s.line(b, m, SHAWM, .3, .3, -12)
        else: s.line(b, m, SHAWM, .62 if kind != 'B' else .55, .15); s.line(b, m, FLUTE, .5, -.25, 0 if kind != 'B' else 12); s.line(b, m, LUTE, .5, -.35, -12)
        s.add(b, 1, ZILL, 0, .5, .3); b += 64
    s.render('shoulder-to-shoulder', .6, .35)
def horn():
    t = np.arange(int(1.9 * SR)) / SR; y = np.zeros_like(t)
    for f, a, z in ((146.8, 0, .55), (220, .42, .62), (293.7, .82, 1.9)):
        u = np.clip(t - a, 0, None); e = np.where((t >= a) & (t < z + .15), np.clip(u / .05, 0, 1) * np.exp(-np.clip(t - (z if z < 1.8 else 1.35), 0, None) / .12), 0)
        for v in (-1, 0, 1): y += e * sum(np.sin(2 * np.pi * f * (1 + v * .004) * k * t + v) / k ** 1.05 for k in range(1, 10)) * .3
    save('rally', S.verb(np.stack([y, y], 1), .4) if hasattr(S, 'verb') else y[:, None] * np.ones((1, 2)), .8); S.out('rally', '80k')
if __name__ == '__main__':
    for k in sys.argv[1:] or ('tune', 'horn'): globals()[k]()
