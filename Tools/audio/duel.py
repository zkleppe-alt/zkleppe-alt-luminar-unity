#!/usr/bin/env python3
"""The duel's music and sounds: "Steel and Courtesy", a quick three-time for lute, flute and hand drums, and blades on blades and on
shields. The crowd and the herald's trumpets are the joust's. Writes Web/duel/audio/*.mp3 and Assets/Luminar/Resources/Duel/*.ogg.
python3 Tools/audio/duel.py"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import songs as S; from songs import *
S.WEB = f'{ROOT}/Web/duel/audio'; S.UNI = f'{ROOT}/Assets/Luminar/Resources/Duel'
for d in (S.WEB, S.UNI): os.makedirs(d, exist_ok=True)
G, SR = S.G, S.SR
def dance():
    s = Song(176); A = 'Dm Dm C C Dm Dm Am Am Dm Dm C C F C Dm Dm'.split(); B = 'F F C C Dm Dm Am Am F F C C Gm Am Dm Dm'.split()
    ma = 'D5 1 E5 .5 F5 .5 E5 1 | D5 1 A4 2 | C5 1 D5 .5 E5 .5 D5 1 | C5 1 G4 2 | D5 1 E5 .5 F5 .5 G5 1 | A5 1.5 G5 .5 F5 1 | E5 1 C5 1 A4 1 | E5 2 r 1 | D5 1 E5 .5 F5 .5 E5 1 | D5 1 A4 2 | C5 1 D5 .5 E5 .5 D5 1 | C5 1 G4 1 C5 1 | A5 1 G5 .5 F5 .5 G5 1 | E5 1 D5 .5 C5 .5 E5 1 | D5 3 | D5 2 r 1'
    lo = 'A4 1 C5 1 C5 1 | A4 1 F4 2 | G4 1 B4 1 B4 1 | G4 1 E4 2 | A4 1 C5 1 D5 1 | F5 1.5 E5 .5 D5 1 | C5 1 A4 1 E4 1 | C5 2 r 1 | A4 1 C5 1 C5 1 | A4 1 F4 2 | G4 1 B4 1 B4 1 | G4 1 E4 1 G4 1 | F5 1 E5 .5 D5 .5 E5 1 | C5 1 B4 .5 G4 .5 C5 1 | A4 3 | A4 2 r 1'
    mb = 'A5 1.5 G5 .5 F5 1 | A5 1 C6 2 | G5 1.5 F5 .5 E5 1 | G5 1 C5 2 | F5 1 E5 .5 D5 .5 F5 1 | A5 1 D5 2 | E5 1 F5 .5 G5 .5 E5 1 | A4 3 | A5 1.5 G5 .5 F5 1 | A5 1 C6 2 | G5 1 A5 .5 G5 .5 E5 1 | G5 1 C6 2 | A#5 1 A5 .5 G5 .5 A#5 1 | A5 1 E5 1 C5 1 | D5 3 | D5 2 r 1'
    def bar(b, c, i, full):
        r = ch(c, 38)[0]; r -= 12 if r > 47 else 0; s.add(b, .9, BASS, r, .85); s.add(b + 2, .7, BASS, r + 7, .55)
        for x, v in ((1, .5), (1.5, .3), (2, .5)):
            for k, q in enumerate(ch(c, 57)): s.add(b + x + k * .012, .3, MUTE, q, v, -.4)
        s.add(b, .3, KICK, 0, .75); s.add(b, .2, TOM, 41, .7, -.2); s.add(b + 1.5, .1, TOM, 48, .45, .15); s.add(b + 2, .15, TOM, 45, .6, .1); s.add(b + 2.5, .1, TOM, 48, .4, .1)
        if full:
            for x in (0, 1, 2): s.add(b + x, .1, TAMB, 0, .45 if x == 0 else .3, .4)
            if i % 2: s.add(b + 2, .2, SNARE, 0, .5); s.add(b + 2.5, .1, SNARE, 0, .35)
    b = 0
    for k in range(4): bar(b, 'Dm', k, False); b += 3
    for kind in 'aAbAbB':
        for i, c in enumerate(A if kind in 'aA' else B): bar(b + i * 3, c, i, kind != 'a')
        if kind == 'a': s.line(b, ma, LUTE, .9, -.1); s.line(b, lo, LUTE, .5, .3, -12)
        if kind == 'A': s.line(b, ma, FLUTE, .8, .1); s.line(b, ma, LUTE, .6, -.25); s.line(b, lo, SHAWM, .28, .35)
        if kind == 'b': s.line(b, mb, SHAWM, .62, .1); s.line(b, mb, LUTE, .5, -.3, -12)
        if kind == 'B': s.line(b, mb, FLUTE, .75, -.1); s.line(b, mb, SHAWM, .45, .2, -12); s.line(b, mb, LUTE, .5, -.3)
        s.add(b, 1, ZILL, 0, .5, .3); b += 48
    s.render('steel-and-courtesy', .6, .35)
def sounds():
    T = lambda sec: np.arange(int(sec * SR)) / SR
    def ring(sec, fs, jit=0.): t = T(sec); return sum((np.sin(2 * np.pi * f * (1 + G.uniform(-jit, jit)) * t + f) * np.exp(-t / d) * g)[:, None] for f, d, g in fs)
    steel = ((1240, .16, .5), (2070, .22, .5), (3180, .17, .42), (4630, .12, .3), (6120, .08, .22))
    for i in range(3): save(f'clash{i + 1}', flt(noise(.7), 'band', [1800, 9000], 1) * env(.7, .0006, .012) * 1.9 + ring(.7, [(f * (1 + .07 * (i - 1)), d, g) for f, d, g in steel], .02) + ring(.7, ((190, .05, .7),)), .8)
    long = [(f * 1.12, d * 3.4, g) for f, d, g in steel]; t = T(1.7); y = flt(noise(1.7), 'band', [2500, 11000], 1) * env(1.7, .0006, .02) * 2.2 + ring(1.7, long) * (1 + .3 * np.sin(2 * np.pi * 7 * t))[:, None] + flt(noise(1.7), 'band', [3000, 7000], 1) * env(1.7, .05, .09) * .5; save('parry', y, .9)
    for i in range(2): save(f'shield{i + 1}', ring(.5, ((150 - 14 * i, .07, 1.2), (310, .04, .7), (520, .03, .5))) * 1.4 + flt(noise(.5), 'band', [700, 4200], 1) * env(.5, .001, .02) * 1.2 + ring(.5, ((1650, .06, .25), (2480, .05, .2))), .85)
    for i in range(2): save(f'hit{i + 1}', ring(.5, ((92 - 8 * i, .09, 1.6), (180, .05, .7))) + flt(noise(.5), 'band', [900, 5000], 1) * env(.5, .001, .035) * 1.1 + sum(np.roll(ring(.5, ((G.uniform(2500, 5200), .02, .3),)), int(G.uniform(.004, .07) * SR), 0) for _ in range(9)), .85)
    for i in range(3):
        sec = .34; t = T(sec); n = noise(sec); q = np.zeros_like(n); e = np.exp(-((t - .12) / .055) ** 2)
        for k, f in enumerate((700, 1200, 1900, 2800)): q += flt(n, 'band', [f * (1 + .1 * i), f * (1.5 + .1 * i)], 1) * (np.exp(-((t - .08 - .02 * k) / .045) ** 2))[:, None]
        save(f'swish{i + 1}', q * e[:, None], .55)
    for i in range(2): save(f'step{i + 1}', flt(noise(.22), 'band', [350 + 120 * i, 2300], 1) * env(.22, .012, .045) + ring(.22, ((85, .03, .5),)), .5)
    t = T(1.1); f = 146.8; y = sum(np.sin(2 * np.pi * f * k * t + .02 * np.sin(2 * np.pi * 5 * t)) / k ** 1.1 for k in range(1, 9)) * np.clip(t / .06, 0, 1) * np.exp(-np.maximum(0, t - .35) / .22); save('crush', y[:, None] * .5, .6)
    save('breath', flt(noise(.8), 'band', [500, 1900], 1) * (np.exp(-((T(.8) - .2) / .1) ** 2) + .7 * np.exp(-((T(.8) - .55) / .1) ** 2))[:, None], .5)
    for f in ('clash1', 'clash2', 'clash3', 'parry', 'shield1', 'shield2', 'hit1', 'hit2', 'swish1', 'swish2', 'swish3', 'step1', 'step2', 'crush', 'breath'): S.out(f, '80k')
if __name__ == '__main__':
    for k in sys.argv[1:] or ('dance', 'sounds'): globals()[k]()
