#!/usr/bin/env python3
"""The joust's music and sounds: a tournament march for shawms, drums and hurdy-gurdy, the herald's fanfares, hooves, the crowd and the
lances. Writes Web/joust/audio/*.mp3 and Assets/Luminar/Resources/Joust/*.ogg.   python3 Tools/audio/joust.py"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import songs as S; from songs import *
S.WEB = f'{ROOT}/Web/joust/audio'; S.UNI = f'{ROOT}/Assets/Luminar/Resources/Joust'
for d in (S.WEB, S.UNI): os.makedirs(d, exist_ok=True)
G, SR = S.G, S.SR
def march():   # "Lances at Noon"
    s = Song(140); A = 'D D C G D D A D'.split(); B = 'Bm G D A Bm G A A'.split()
    ma = 'D5 1 F#5 .5 E5 .5 D5 1 A4 1 | D5 .5 E5 .5 F#5 .5 G5 .5 A5 2 | G5 1 E5 .5 F5 .5 G5 1 E5 1 | D5 1.5 B4 .5 G4 2 | D5 1 F#5 .5 E5 .5 D5 1 A4 1 | D5 .5 E5 .5 F#5 .5 A5 .5 B5 2 | A5 1 G5 .5 F#5 .5 E5 1 C#5 1 | D5 3 r 1'
    lo = 'A4 1 A4 1 F#4 1 F#4 1 | A4 1 A4 1 F#5 2 | E5 1 C5 1 E5 1 C5 1 | B4 1.5 G4 .5 D4 2 | A4 1 A4 1 F#4 1 F#4 1 | A4 1 A4 1 D5 2 | C#5 1 C#5 1 A4 1 A4 1 | F#4 3 r 1'
    mb = 'B5 2 A5 .5 F#5 .5 D5 1 | B4 1 D5 1 G5 2 | F#5 1.5 G5 .5 A5 1 F#5 1 | E5 3 r 1 | B5 1 D6 .5 C#6 .5 B5 1 F#5 1 | G5 1.5 A5 .5 B5 1 G5 1 | A5 1 B5 .5 A5 .5 G5 .5 F#5 .5 E5 1 | A5 3 r 1'
    def beat(b, last, full):   # the gallop: long-short-short
        for x in range(4): s.add(b + x, .2, TOM, 41 if x % 2 == 0 else 45, .85, -.2); s.add(b + x + .5, .1, TOM, 48, .5, .1); s.add(b + x + .75, .1, TOM, 48, .62, .1)
        s.add(b, .3, KICK, 0, .9); s.add(b + 2, .3, KICK, 0, .8)
        if full:
            for x in (1, 3): s.add(b + x, .2, SNARE, 0, .7); s.add(b + x + .75, .1, SNARE, 0, .35)
            for x in range(8): s.add(b + x / 2, .1, TAMB, 0, .5 if x % 2 == 0 else .3, .4)
        if last: fill(s, b + 2, 2)
    def back(b, c):
        r = ch(c, 38)[0]
        for x in range(4): s.add(b + x, .45, BASS, r - (12 if r > 47 else 0), .85); s.add(b + x + .5, .2, BASS, r - (12 if r > 47 else 0) + 7, .5); s.add(b + x + .75, .2, BASS, r - (12 if r > 47 else 0) + 7, .55)
        for x in (.5, 1.5, 2.5, 3.5):
            for i, q in enumerate(ch(c, 57)): s.add(b + x + i * .015, .3, MUTE, q, .5, -.4)
    b = 0
    for k in range(2): beat(b, k == 1, False); s.line(b, 'D3 2 A2 2', GURDY, .5); b += 4
    def sec(kind):
        nonlocal b; C = A if kind in 'aA' else B
        for i, c in enumerate(C): back(b + i * 4, c); beat(b + i * 4, i == 7, kind != 'a')
        s.add(b, 1, ZILL, 0, .7, .3)
        if kind == 'a': s.line(b, ma, SHAWM, .8, .1)
        if kind == 'A': s.line(b, ma, SHAWM, .85, .15); s.line(b, lo, SHAWM, .6, -.35); s.line(b, ma, FLUTE, .35, -.1, 12)
        if kind == 'b': s.line(b, mb, FLUTE, .75, -.1); s.line(b, mb, LUTE, .5, .3, -12, trem=.25)
        b += 32
    sec('a'); sec('A'); sec('b'); sec('A'); sec('b')
    s.render('lances-at-noon', .7, .4)
def stings():
    def one(name, f, wet=.8): s = Song(116); f(s); s.render(name, wet, .3, lufs=-15)
    one('fanfare', lambda s: (s.line(0, 'D5 .5 D5 .17 D5 .17 D5 .16 A4 .5 D5 .5 F#5 .5 D5 .5 A5 2.4', SHAWM, .95, .2), s.line(0, 'A4 .5 A4 .17 A4 .17 A4 .16 F#4 .5 A4 .5 D5 .5 A4 .5 F#5 2.4', SHAWM, .75, -.3), [s.add(3 + i / 6, .2, SNARE, 0, .4 + .08 * i) for i in range(6)], s.add(3, 1, KICK, 0, 1)))
    one('ready', lambda s: (s.line(0, 'A4 .33 A4 .33 A4 .34 D5 1.8', SHAWM, .9), s.line(1, 'F#4 1.8', SHAWM, .7, -.3), s.add(1, 1, KICK, 0, .9)))
    one('win', lambda s: (s.line(0, 'D5 .33 D5 .33 D5 .34 G5 .75 F#5 .25 G5 .5 A5 .5 B5 1 A5 .5 G5 .5 A5 .5 D6 3', SHAWM, .95, .15), s.line(1, 'B4 .75 A4 .25 B4 .5 D5 .5 G5 1 F#5 .5 E5 .5 E5 .5 F#5 3', SHAWM, .75, -.3), s.line(1, 'G3 2 D3 1 A3 1.5 D3 3', GURDY, .7, .3), [s.add(x, .4, k, 0, .9) for x, k in ((1, KICK), (2, KICK), (3, KICK), (4, KICK), (5.5, KICK), (5.5, ZILL))], fill(s, 4.5, 1)))
    one('lose', lambda s: (s.line(0, 'D5 .75 C5 .25 A4 .5 F4 .5 G4 .5 E4 .5 D4 2.5', SHAWM, .7), s.line(0, 'D3 2 A2 1 D3 2.5', GURDY, .5, .3)))
def crowd(sec, n, pitch, swell, bright=1.):   # many voices on open vowels
    t = np.arange(int(sec * SR)) / SR; y = np.zeros((len(t), 2)); F = ((730, 1090, 2440), (570, 840, 2410), (660, 1720, 2410), (400, 800, 2300))
    bank = [np.zeros((len(t), 2)) for _ in F]
    for i in range(n):
        f0 = pitch * (1.9 if G.random() < .4 else 1) * 2 ** G.uniform(-.35, .35); a = G.uniform(0, sec * .25); d = G.uniform(.45, 1.) * (sec - a); q = np.clip((t - a) / d, 0, 1); f = f0 * (1 + .22 * np.sin(q * np.pi) + .012 * np.sin(2 * np.pi * G.uniform(4, 7) * t + i) + .02 * slow(sec, 5, -1, 1)[:, 0]); ph = np.cumsum(f) / SR
        v = (2 * (ph % 1) - 1) * np.sin(np.pi * q) ** .6 * (q > 0) * G.uniform(.4, 1.); p = G.uniform(.15, .85); bank[i % 4] += np.stack([v * (1 - p), v * p], 1)
    for b_, fs in zip(bank, F): y += reson(b_, ((fs[0], 1.), (fs[1], .6), (fs[2], .3 * bright)), 5)
    return (y + flt(noise(sec), 'band', [900, 4200], 1) * np.abs(y).mean() * .8) * swell(t / sec)[:, None]
def sounds():
    save('cheer', crowd(3.4, 90, 190, lambda u: np.clip(u * 7, 0, 1) * (1 - u) ** .7, 1.4), .85); save('gasp', crowd(1.3, 40, 210, lambda u: np.clip(u * 5, 0, 1) * (1 - u) ** 1.5), .6)
    x = crowd(9., 70, 140, lambda u: 1 + 0 * u, .6); k = noise(9.); loop('murmur', flt(x, 'low', 1600, 1) * slow(9., 2., .5, 1.1, 2) + flt(k, 'band', [300, 1400], 1) * np.abs(x).mean() * .7, 7., .10)
    for i in range(3):   # a hoof in sand: a thump and a scuff
        sec = .34; t = np.arange(int(sec * SR)) / SR; f = 78 - 7 * i; save(f'hoof{i + 1}', (np.sin(2 * np.pi * (f * t + 2.2 * (1 - np.exp(-t / .018)))) * np.exp(-t / .055))[:, None] * 1.3 + flt(noise(sec), 'band', [500 + 150 * i, 2600], 1) * env(sec, .006, .035) * .8)
    def crack(sec, k):   # ash breaking: a hard snap, splinters after it, and the blow's weight
        t = np.arange(int(sec * SR)) / SR; y = flt(noise(sec), 'band', [900, 9000], 1) * env(sec, .0006, .022) * 2.4 + (np.sin(2 * np.pi * (70 * t + 4 * (1 - np.exp(-t / .03)))) * np.exp(-t / .13))[:, None] * 1.3
        for _ in range(k):
            a = G.uniform(.0, .28) ** 1.2; i = int(a * SR); L = min(int(.06 * SR), len(t) - i); q = np.arange(L) / SR; y[i:i + L] += (flt(noise(.07)[:L], 'band', [G.uniform(700, 1800), G.uniform(3000, 8000)], 1) * np.exp(-q / G.uniform(.004, .016))[:, None]) * G.uniform(.4, 1.6) * np.exp(-a * 5)
        return y
    ring = lambda sec, fs: sum((np.sin(2 * np.pi * f * np.arange(int(sec * SR)) / SR + f) * np.exp(-np.arange(int(sec * SR)) / SR / d) * g)[:, None] for f, d, g in fs); steel = ((1130, .22, .5), (1790, .30, .4), (2870, .2, .35), (4210, .14, .25))
    save('shatter', crack(1.4, 34) + ring(1.4, steel) * .5, .95); save('blow', crack(.8, 5) * .7 + ring(.8, steel) * .8, .85); save('glance', flt(noise(.7), 'band', [2500, 9000], 1) * env(.7, .002, .06) + ring(.7, ((1670, .3, .6), (2540, .26, .5), (3910, .2, .35))) * .9, .7)
    sec = 1.; t = np.arange(int(sec * SR)) / SR; save('fall', (np.sin(2 * np.pi * (52 * t + 3 * (1 - np.exp(-t / .04)))) * np.exp(-t / .16))[:, None] * 1.5 + flt(noise(sec), 'band', [300, 3000], 1) * env(sec, .01, .12) + np.roll(ring(sec, ((890, .09, .4), (1430, .08, .4), (2310, .06, .3))), int(.05 * SR), 0) * .7)
    for f in ('cheer', 'gasp', 'hoof1', 'hoof2', 'hoof3', 'shatter', 'blow', 'glance', 'fall'): S.out(f, '80k')
if __name__ == '__main__':
    for k in sys.argv[1:] or ('march', 'stings', 'sounds'): globals()[k]()
