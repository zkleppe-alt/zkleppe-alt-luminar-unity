#!/usr/bin/env python3
"""The Homestead's music: "Home by Evening", a slow three-time for lute and flute, with a low fiddle-like shawm under it and no drums.
Writes Web/homestead/audio/*.mp3 and Assets/Luminar/Resources/Homestead/*.ogg.   python3 Tools/audio/homestead.py"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import songs as S; from songs import *
S.WEB = f'{ROOT}/Web/homestead/audio'; S.UNI = f'{ROOT}/Assets/Luminar/Resources/Homestead'
for d in (S.WEB, S.UNI): os.makedirs(d, exist_ok=True)
def evening():
    s = Song(84); A = 'G D Em C G D C G'.split(); B = 'C G Am D C G D G'.split(); C = 'Em Bm C G Am Em D D'.split()
    ma = 'B4 1.5 C5 .5 D5 1 | A4 2 D4 1 | G4 1 A4 1 B4 1 | C5 2 E4 1 | D5 1.5 C5 .5 B4 1 | A4 1 F#4 1 A4 1 | G4 1 E4 1 F#4 1 | G4 2 r 1'
    mb = 'E5 1.5 D5 .5 C5 1 | D5 2 B4 1 | C5 1 B4 1 A4 1 | A4 2 D5 1 | E5 1 F#5 .5 E5 .5 C5 1 | D5 1 B4 1 G4 1 | A4 1.5 B4 .5 A4 1 | G4 2 r 1'
    mc = 'B4 1 E5 1 G5 1 | F#5 2 D5 1 | E5 1.5 D5 .5 C5 1 | B4 2 D5 1 | C5 1 B4 1 A4 1 | B4 1 G4 1 E4 1 | F#4 1 G4 1 A4 1 | D5 2 r 1'
    def bar(b, c, v):
        r = ch(c, 38)[0]; r -= 12 if r > 47 else 0; s.add(b, 2.6, BASS, r, .5); q = ch(c, 50); q = q + [q[0] + 12, q[1] + 12]
        for k, i in enumerate((0, 1, 2, 3, 2, 1)): s.add(b + k * .5, 1.2, LUTE, q[i], v * (.52 if k else .66), -.25)
    b = 0
    for c in 'G C G D'.split(): bar(b, c, .8); b += 3
    for ch_, mel, how in ((A, ma, 0), (A, ma, 1), (B, mb, 1), (A, ma, 2), (C, mc, 1), (B, mb, 2), (A, ma, 0)):
        for i, c in enumerate(ch_): bar(b + i * 3, c, .85)
        if how == 0: s.line(b, mel, LUTE, .8, .15)
        if how >= 1: s.line(b, mel, FLUTE, .55, .15)
        if how == 2: s.line(b, mel, SHAWM, .16, .35, -12); s.line(b, mel, LUTE, .4, -.1)
        b += 24
    for c in 'C G D G'.split(): bar(b, c, .6); b += 3
    s.render('home-by-evening', .8, .4)
if __name__ == '__main__': evening()
