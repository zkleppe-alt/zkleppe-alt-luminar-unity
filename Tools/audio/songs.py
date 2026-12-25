#!/usr/bin/env python3
"""The surf's music and sounds: six tunes of our own for lute, recorder, shawm, hurdy-gurdy and drums, and the sea itself.
Writes Web/surf/audio/*.mp3 (the phone test) and Assets/Luminar/Resources/Surf/*.ogg (Unity).   python3 Tools/audio/songs.py"""
import os, random, re, subprocess, sys
import numpy as np
from scipy.signal import butter, sosfilt
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(os.path.dirname(HERE)); WEB = f'{ROOT}/Web/surf/audio'; UNI = f'{ROOT}/Assets/Luminar/Resources/Surf'; TMP = '/tmp/band'
for d in (WEB, UNI, TMP): os.makedirs(d, exist_ok=True)
subprocess.check_call(['gcc', '-O3', '-march=native', '-ffast-math', f'{HERE}/band.c', '-o', f'{TMP}/band', '-lm'])
LUTE, MUTE, BASS, FLUTE, GURDY, SHAWM, KICK, SNARE, TAMB, SHAKE, ZILL, TOM, RIM, DRIVE, DMUTE, BELL = range(16)
PC = dict(C=0, D=2, E=4, F=5, G=7, A=9, B=11)
def n(s): return PC[s[0]] + s.count('#') - s[1:].count('b') + 12 * (int(s[-1]) + 1)
def ch(s, lo):   # a chord's notes from the lowest at or above lo: "Am", "G", "F#m"
    r = PC[s[0]] + s.count('#'); r += 12 * ((lo - r + 11) // 12); t = 3 if s.endswith('m') else 4; return [r, r + t, r + 7]
class Song:
    def __init__(s, bpm, swing=0.): s.b = 60 / bpm; s.ev = []; s.r = random.Random(5); s.sw = swing; s.at = 0
    def t(s, beat):   # swung sixteenths (or eighths for swing > 1)
        if s.sw: h = beat % .5; beat = beat - h + (h * (1 + s.sw) if h < .25 else .25 * (1 + s.sw) + (h - .25) * (1 - s.sw))
        return beat * s.b
    def add(s, beat, ln, ins, m, v, pan=0., loose=.005): s.ev.append((max(0, s.t(beat) + s.r.gauss(0, loose)), ln * s.b, ins, m, max(.05, v * s.r.uniform(.92, 1.06)), pan))
    def line(s, at, text, ins, v=.8, pan=0., tr=0, gate=.92, trem=0):   # "A4 1.5  C5 .5  r 1 | ..."
        q = text.replace('|', ' ').split(); b = at
        for a, l in zip(q[::2], q[1::2]):
            l = float(l)
            if a != 'r':
                m = n(a) + tr
                if trem and l >= .5:
                    k = int(round(l / trem))
                    for i in range(k): s.add(b + i * trem, trem * 1.6, ins, m, v * (1 if i == 0 else .62 + .16 * (i % 2 == 0)), pan, .003)
                else: s.add(b, l * gate, ins, m, v * (1.06 if b % 2 == 0 else 1), pan)
            b += l
        return b - at
    def render(s, name, wet=.5, echo=0., web='112k', title=None, lufs=-15):
        s.ev.sort(); p = f'{TMP}/{name}'; open(p + '.txt', 'w').write('\n'.join('%.4f %.4f %d %d %.3f %.2f' % e for e in s.ev)); print(subprocess.check_output([f'{TMP}/band', p + '.txt', p + '.wav', str(wet), str(echo)], text=True).strip()); out(name, web, lufs)
def out(name, web='96k', lufs=None):
    p = f'{TMP}/{name}.wav'; af = ['-af', f'loudnorm=I={lufs}:TP=-1.5:LRA=11', '-ar', '44100'] if lufs else []
    subprocess.check_call(['ffmpeg', '-v', 'error', '-y', '-i', p, *af, '-c:a', 'libmp3lame', '-b:a', web, f'{WEB}/{name}.mp3']); subprocess.check_call(['ffmpeg', '-v', 'error', '-y', '-i', p, *af, '-c:a', 'libvorbis', '-q:a', '4', f'{UNI}/{name}.ogg'])
def fill(s, b, beats=2, v=.8):   # round the drums
    for i in range(int(beats * 4)): s.add(b + i / 4, .2, [SNARE, SNARE, TOM, TOM][i * 4 // int(beats * 4)], [0, 0, 52, 46][i * 4 // int(beats * 4)], v * (.65 + .35 * i / beats / 4), -.3 + .6 * i / beats / 4)

def surf():   # "Storm the Breakers": tremolo lute and a galloping beat
    s = Song(168); A = 'Am Am G G F F E E'.split(); B = 'Dm Dm Am Am Dm Dm E E'.split()
    ma = 'A4 1.5 C5 .5 E5 1 D5 .5 C5 .5 | A4 2 r .5 G4 .5 A4 .5 C5 .5 | B4 1.5 D5 .5 G5 1 F5 .5 D5 .5 | B4 2 r .5 A4 .5 B4 .5 D5 .5 | C5 1.5 F5 .5 A5 1 G5 .5 F5 .5 | E5 1 F5 1 D5 1 C5 1 | B4 1 G#4 1 E5 1 D5 1 | E5 3 r 1'
    mb = 'D5 1 F5 1 A5 2 | G5 1 F5 1 E5 1 D5 1 | C5 1 E5 1 A5 2 | E5 3 r 1 | D5 1 F5 1 A5 1 D6 1 | C6 1 A5 1 F5 1 D5 1 | E5 1.5 G#5 .5 B5 2 | E6 2 D6 1 B5 1'
    def beat(b, last):
        s.add(b, .3, KICK, 0, .95); s.add(b + 2.5, .3, KICK, 0, .85); 
        if last: s.add(b + 1, .2, SNARE, 0, .85); fill(s, b + 2, 2); return
        for x, v in ((1, .85), (1.5, .6), (3, .9)): s.add(b + x, .2, SNARE, 0, v)
        for x in range(8): s.add(b + x / 2, .1, TAMB, 0, .62 if x % 2 == 0 else .4, .35)
    def back(b, c, skank=True):
        r = ch(c, 38)[0]
        for x, d in ((0, 0), (.5, 0), (1, 7), (1.5, 0), (2, 12), (2.5, 7), (3, 5 if c != 'E' else 4), (3.5, 7)): s.add(b + x, .45, BASS, r + d - (12 if r + d > 52 else 0), .8)
        if skank:
            for x in (1, 3):
                for i, q in enumerate(ch(c, 55)): s.add(b + x + i * .02, .3, MUTE, q, .6, -.45)
    b = 0
    for k in range(4):   # the intro: low strings and toms
        s.line(b, 'A2 .5 A2 .5 C3 .5 A2 .5 D3 .5 A2 .5 E3 .5 D3 .5', LUTE, .85, .1)
        for x in range(8): s.add(b + x / 2, .2, TOM, 45 if x % 4 else 41, .55 + .06 * k, -.2)
        if k > 1: beat(b, k == 3)
        b += 4
    def sec(kind):
        nonlocal b; C = A if kind in 'aA' else B
        for i, c in enumerate(C): back(b + i * 4, c); beat(b + i * 4, i == 7)
        s.add(b, 1, ZILL, 0, .7, .3)
        if kind == 'a': s.line(b, ma, LUTE, .95, .05, trem=.25)
        if kind == 'A': s.line(b, ma, LUTE, .95, .1, trem=.25); s.line(b, ma, FLUTE, .5, -.25, 12)
        if kind == 'b': s.line(b, mb, FLUTE, .8, -.1); s.line(b, mb, LUTE, .5, .3, -12, trem=.5)
        b += 32
    sec('a'); sec('A'); sec('b'); sec('a')
    for k in range(4):   # just the drums and the low string
        for x in range(16): s.add(b + x / 4, .15, TOM, [41, 45, 48, 45][x % 4] + (7 if k % 2 and x > 11 else 0), .5 + .35 * (x % 4 == 0) + .05 * k, -.4 + .8 * (x % 8) / 8)
        s.add(b, 2, KICK, 0, .9); s.line(b, 'E2 1.5 E2 .5 F2 1 E2 1', LUTE, .9); b += 4
    sec('b'); sec('A'); s.line(b, 'A4 .5 G4 .5 E4 .5 G4 .5 A4 3', LUTE, .95)
    for q in (45, 52, 57, 60, 64, 69): s.add(b + 2 + (q - 45) * .008, 3, LUTE, q, .7)
    s.add(b + 2, 2, KICK, 0, 1); s.add(b + 2, 2, ZILL, 0, .9); s.render('storm-the-breakers', .75, .8)

def punk():   # "Three Chords and a Drawbridge"
    s = Song(184); V = 'D D A A Bm Bm G G'.split(); C = 'G A D Bm G A Bm D'.split()
    mv = 'A4 1 F#4 1 A4 1 B4 1 | A4 3 r 1 | C#5 1 A4 1 C#5 1 D5 1 | C#5 2 B4 1 A4 1 | B4 1 D5 1 F#5 1 D5 1 | B4 3 r 1 | G4 1 B4 1 D5 1 E5 1 | D5 3 r 1'
    mc = 'D5 1 D5 .5 E5 .5 D5 1 B4 1 | C#5 1 C#5 .5 D5 .5 E5 2 | F#5 1 F#5 .5 G5 .5 A5 1 F#5 1 | D5 3 r 1 | D5 1 D5 .5 E5 .5 D5 1 G5 1 | E5 1 F#5 .5 G5 .5 E5 2 | F#5 1.5 E5 .5 D5 1 E5 1 | D5 3 r 1'
    def pw(b, c, mute=False, half=False):
        r = ch(c, 38)[0]; r -= 12 if r > 47 else 0
        for x in range(8):
            if half and x % 4: continue
            v = .85 if x % 2 == 0 else .7
            for i, q in enumerate((r, r + 7, r + 12)): s.add(b + x / 2 + i * .008, 2 if half else .44, DMUTE if mute and x not in (0, 3, 6) else DRIVE, q + 0, v * (.8 if i else 1), -.35, .003); s.add(b + x / 2 + .02 + i * .008, 2 if half else .44, DMUTE if mute and x not in (0, 3, 6) else DRIVE, q, v * .8, .35, .004)
            s.add(b + x / 2, 1.9 if half else .45, BASS, r if r < 45 else r - 12, .85, 0, .003)
    def beat(b, kind=0):
        if kind == 2: s.add(b, .3, KICK, 0, 1); s.add(b + 2, .3, SNARE, 0, 1); s.add(b + 2.75, .3, KICK, 0, .7); [s.add(b + x, .1, TAMB, 0, .5, .3) for x in range(4)]; return
        for x in (0, 1.5, 2) if kind == 0 else (0, 1.5): s.add(b + x, .3, KICK, 0, .95)
        if kind == 1: s.add(b + 1, .2, SNARE, 0, .95); fill(s, b + 2, 2, .95)
        else: [s.add(b + x, .2, SNARE, 0, .95) for x in (1, 3)]
        for x in range(8): s.add(b + x / 2, .1, TAMB, 0, .6 if x % 2 == 0 else .42, .3)
    for x in range(4): s.add(x, .1, RIM, 0, .9)
    b = 4
    for i, c in enumerate('D A Bm G'.split()): pw(b, c); beat(b, i == 3); b += 4
    s.add(4, 1, ZILL, 0, .9)
    def verse(lead):
        nonlocal b
        for i, c in enumerate(V): pw(b + 4 * i, c, True); beat(b + 4 * i, i == 7)
        s.line(b, mv, lead, 1.7 if lead == LUTE else .85, .1, 12 if lead == FLUTE else 0); s.line(b, mv, MUTE, .4, -.2, 12) if lead == FLUTE else None; b += 32
    def chorus(big):
        nonlocal b
        for i, c in enumerate(C): pw(b + 4 * i, c); beat(b + 4 * i, i == 7)
        s.add(b, 1, ZILL, 0, .9); s.add(b + 16, 1, ZILL, 0, .7, -.3); s.line(b, mc, SHAWM, .75, .12); s.line(b, mc, FLUTE, .62, -.15, 12 if big else 0); b += 32
    verse(LUTE); chorus(False); verse(FLUTE); chorus(True)
    for i, c in enumerate('Bm Bm G G D D A A'.split()): pw(b + 4 * i, c, half=True); beat(b + 4 * i, 1 if i == 7 else 2)   # half time: heads down
    s.line(b, 'F#5 3 E5 1 | D5 2 B4 2 | D5 3 E5 1 | B4 4 | F#5 3 A5 1 | F#5 2 D5 2 | E5 2 C#5 1 E5 1 | A5 4', SHAWM, .8, .05); b += 32
    chorus(True); chorus(True)
    for q in (38, 45, 50): s.add(b, 4, DRIVE, q, .9, -.3); s.add(b, 4, DRIVE, q, .8, .3)
    s.add(b, 1, KICK, 0, 1); s.add(b, 2, ZILL, 0, 1); s.add(b, 3, BASS, 38, .9); s.line(b, 'D6 3', FLUTE, .6); s.render('three-chords-and-a-drawbridge', .35, .1)

def reggae():   # "Slow Tide Abbey"
    s = Song(80, .28); A = 'Am Dm G C'.split(); B = 'F G Am Am'.split()
    ma = 'r .5 E5 .5 E5 .5 D5 .5 C5 1 A4 1 | r .5 F5 .5 F5 .5 E5 .5 D5 2 | r .5 D5 .5 D5 .5 E5 .5 D5 .5 B4 .5 G4 1 | C5 .75 D5 .25 E5 2.5 r .5'
    mb = 'r .5 A5 .5 A5 .5 G5 .5 F5 1 C5 1 | r .5 B5 .5 B5 .5 A5 .5 G5 1 D5 1 | C5 .5 D5 .5 E5 .5 G5 .5 A5 2 | r 1 E5 .5 D5 .5 C5 .5 A4 1.5'
    def groove(b, c, last=False, thin=False):
        t = ch(c, 57); r = ch(c, 33)[0]; third = t[1] - t[0]
        for x in (.5, 1.5, 2.5, 3.5):
            for i, q in enumerate(t): s.add(b + x + i * .012, .16, MUTE, q, .85, -.35, .003); s.add(b + x + i * .008, .14, MUTE, q + 12, .4, -.3, .003)
            if not thin: [s.add(b + x + d, .1, GURDY, q, v, .4) for q in t for d, v in ((-.25, .16), (0, .3), (.25, .16))]
        for x, d, l in ((0, 0, .6), (.75, 0, .22), (1.5, 7, .4), (2, 12, .5), (2.75, 7, .22), (3, third, .4), (3.5, 0, .4)): s.add(b + x, l, BASS, r + d, .95)
        if thin: return
        s.add(b + 2, .4, KICK, 0, 1); s.add(b + 2, .1, RIM, 0, .9, .1); s.add(b + 2, .2, SNARE, 0, .3)
        for x in range(16): s.add(b + x / 4, .08, SHAKE, 0, .6 if x % 4 == 2 else .3, .35)
        if last: [s.add(b + 3 + i / 4, .2, TOM, [55, 52, 48, 45][i], .7, -.3 + i * .2) for i in range(4)]
    b = 0; [s.add(i / 4, .2, TOM, [55, 55, 50, 45][i], .8, -.3 + .2 * i) for i in range(4)]; b = 1
    for c in ('Am', 'Am'): groove(b, c, thin=False); b += 4
    for kind in 'A A B L A B A'.split():
        C = B if kind == 'B' else A
        for i, c in enumerate(C): groove(b + 4 * i, c, i == 3)
        if kind == 'A': s.line(b, ma, FLUTE, .8, .05)
        if kind == 'B': s.line(b, mb, FLUTE, .8, .05); s.line(b, mb, SHAWM, .28, -.2, -12)
        if kind == 'L': s.line(b, 'A4 .5 C5 .5 E5 .5 C5 .25 D5 .25 E5 1 r .5 D5 .5 | F5 .5 E5 .5 D5 .5 A4 .5 D5 1.5 r .5 | B4 .5 D5 .5 G5 .5 D5 .25 E5 .25 D5 1 B4 1 | C5 .5 E5 .5 G5 .5 E5 .5 C5 2', LUTE, .95, .1)
        b += 16
    for q in (45, 52, 57, 60, 64): s.add(b + (q - 45) * .01, 4, LUTE, q, .8)
    s.add(b, 3, BASS, 33, .9); s.add(b, 1, KICK, 0, .8); s.line(b, 'A5 3.5', FLUTE, .6); s.render('slow-tide-abbey', .6, .55)

def rock():   # "Siege Engine"
    s = Song(118); C = 'C G D Em C G D Em'.split(); riff = 'E2 .5 E2 .5 G2 .5 E2 .5 A2 .5 E2 .5 A#2 .25 A2 .25 G2 .5 | E2 .5 E2 .5 G2 .5 E2 .5 D3 .5 B2 .5 A2 .5 G2 .5'
    mc = 'E5 1.5 D5 .5 C5 1 G5 1 | D5 2 B4 1 D5 1 | A5 1.5 F#5 .5 D5 1 A5 1 | G5 1 F#5 .5 E5 .5 B4 2 | E5 1 G5 1 C6 2 | B5 1.5 A5 .5 G5 1 D5 1 | F#5 1 A5 1 F#5 1 D5 1 | E5 3 r 1'
    licks = ['r 1 B5 .5 A5 .5 G5 .5 A5 .5 B5 1 | D6 .5 B5 .5 A5 .5 G5 .5 E5 2', 'r 1 E5 .5 G5 .5 A5 .5 A#5 .25 A5 .25 G5 1 | A5 .5 G5 .5 E5 .5 D5 .5 E5 2', 'r .5 B5 .25 D6 .25 E6 1.5 D6 .5 B5 1 | A5 .5 B5 .5 A5 .5 G5 .5 E5 2', 'E5 .5 G5 .5 A5 .5 B5 .5 D6 .5 B5 .5 E6 1 | D6 .5 B5 .5 A5 .25 G5 .25 E5 .5 E5 2']
    def beat(b, last=False):
        for x in (0, 2, 2.5): s.add(b + x, .3, KICK, 0, 1)
        s.add(b + 1, .2, SNARE, 0, 1)
        if last: fill(s, b + 3 - 1, 2, .95)
        else: s.add(b + 3, .2, SNARE, 0, 1)
        for x in range(8): s.add(b + x / 2, .1, TAMB, 0, .6 if x % 2 == 0 else .4, .3)
    def rf(b):
        for p, d in ((-.35, 0), (.35, 0)):
            s.line(b, riff, DRIVE, .9, p, 0, .85); s.line(b, riff, DRIVE, .7, p, 7, .85)
        s.line(b, riff, BASS, .9)
    b = 0; rf(0); [s.add(x, .1, RIM, 0, .7) for x in (4, 5, 6, 7)]; rf(8); beat(8); beat(12, True); b = 16
    def verse(o):
        nonlocal b
        for k in range(4): rf(b + 8 * k); beat(b + 8 * k); beat(b + 8 * k + 4, k == 3); s.line(b + 8 * k, licks[(k + o) % 4], FLUTE, .8, .05)
        s.add(b, 1, ZILL, 0, .9); b += 32
    def chorus():
        nonlocal b
        for i, c in enumerate(C):
            r = ch(c, 38)[0]; r -= 12 if r > 47 else 0
            for x, l in ((0, 1.4), (1.5, .45), (2, .9), (3, .9)):
                for q in (r, r + 7, r + 12): s.add(b + 4 * i + x, l, DRIVE, q, .85, -.35); s.add(b + 4 * i + x + .015, l, DRIVE, q, .75, .35)
            for x in range(8): s.add(b + 4 * i + x / 2, .45, BASS, r if r < 45 else r - 12, .85)
            beat(b + 4 * i, i == 7)
        s.add(b, 1, ZILL, 0, 1); s.add(b + 16, 1, ZILL, 0, .8, -.3); s.line(b, mc, SHAWM, .85, .08); s.line(b, mc, GURDY, .35, -.2, -12); b += 32
    verse(0); chorus(); rf(b); beat(b); beat(b + 4, True); b += 8; verse(1); chorus(); rf(b)
    for x in (0, 4): beat(b + x)
    b += 8
    for q in (40, 47, 52): s.add(b, 4, DRIVE, q, .95, -.3); s.add(b, 4, DRIVE, q, .85, .3)
    s.add(b, 1, KICK, 0, 1); s.add(b, 1, ZILL, 0, 1); s.add(b, 3, BASS, 40, .9); s.line(b, 'E6 3', FLUTE, .6); s.render('siege-engine', .4, .15)

def ska():   # "The Skanking Friar"
    s = Song(156); A = 'G Em C D'.split(); B = 'C D G G C D Em D'.split()
    ma = 'D5 .5 r .5 D5 .5 E5 .5 G5 1 r 1 | r .5 G5 .5 F#5 .5 E5 .5 B4 1 r 1 | C5 .5 r .5 C5 .5 D5 .5 E5 1 G5 1 | F#5 .5 E5 .5 D5 1 A4 1 r 1'
    mb = 'G5 1 E5 .5 G5 .5 C6 1 B5 1 | A5 1 F#5 .5 A5 .5 D6 2 | B5 1 D6 .5 B5 .5 G5 2 | D5 .5 E5 .5 G5 .5 A5 .5 B5 1 r 1 | G5 1 E5 .5 G5 .5 C6 1 B5 1 | A5 1 F#5 .5 A5 .5 D6 2 | B5 1 G5 1 E5 1 G5 1 | A5 2 F#5 1 A5 1'
    def groove(b, c, nx, last=False):
        t = ch(c, 55); r = ch(c, 38)[0]; r -= 12 if r > 46 else 0; m = t[1] - t[0]; r2 = ch(nx, 38)[0]; r2 -= 12 if r2 > 46 else 0
        for x in (.5, 1.5, 2.5, 3.5):
            for i, q in enumerate(t + [t[0] + 12]): s.add(b + x + i * .01, .12, MUTE, q, .85, -.4, .003)
        for x, q in enumerate((r, r + m, r + 7, r2 + (2 if r2 < r + 7 else -2))): s.add(b + x, .85, BASS, q, .9)
        for x in (0, 2): s.add(b + x, .3, KICK, 0, .9)
        if last: s.add(b + 1, .2, SNARE, 0, .8); fill(s, b + 2, 2)
        else: [s.add(b + x, .2, SNARE, 0, .85) for x in (1, 3)]
        for x in range(8): s.add(b + x / 2, .1, TAMB, 0, .58 if x % 2 else .36, .35)
    b = 0
    def sec(C, k=1):
        nonlocal b; L = C * k
        for i, c in enumerate(L): groove(b + 4 * i, c, L[(i + 1) % len(L)], i == len(L) - 1)
        s.add(b, 1, ZILL, 0, .6, .3); b += 4 * len(L)
    fill(s, 0, 2); b = 2; sec(A)
    for part in 'aabacbA':
        o = b
        if part == 'b': sec(B); s.line(o, mb, FLUTE, .8, .1); s.line(o, mb, LUTE, .45, -.1, -12, trem=.5)
        elif part == 'c': sec(A); s.line(o, 'G4 .5 B4 .5 D5 .5 B4 .5 G5 .5 D5 .5 B4 .5 D5 .5 | E5 .5 G5 .5 E5 .5 B4 .5 G4 1 B4 1 | C5 .5 E5 .5 G5 .5 E5 .5 C5 .5 E5 .5 G5 1 | F#5 .5 A5 .5 F#5 .5 D5 .5 A4 1 r 1', LUTE, .95, .1)
        else:
            for q in range(2 if part == 'A' else 1): o = b; sec(A); s.line(o, ma, SHAWM, .8, .15); s.line(o, ma, FLUTE, .6, -.15, 12); s.line(o, ma, GURDY, .3, -.3, -12)
    for q in (43, 50, 55, 59, 62, 67): s.add(b, .3, MUTE, q, .9); s.add(b + 1, 2.5, LUTE, q, .8)
    for x in (0, 1): s.add(b + x, .3, KICK, 0, 1); s.add(b + x, .2, SNARE, 0, .8)
    s.line(b, 'G5 .5 r .5 G5 2.5', SHAWM, .8); s.line(b, 'B5 .5 r .5 B5 2.5', FLUTE, .7); s.render('the-skanking-friar', .4, .15)

def vespers():   # "Vespers at the Point": for sitting out the back
    s = Song(88); C = 'D Bm G A D F#m G D'.split()
    m = 'F#5 2 A5 1 F#5 1 | E5 1 D5 1 B4 2 | D5 2 B4 1 D5 1 | E5 3 r 1 | F#5 2 A5 1 B5 1 | A5 2 F#5 1 C#5 1 | D5 1.5 E5 .5 F#5 1 E5 1 | D5 3 r 1'
    b = 0
    for k in range(4):
        for i, c in enumerate(C):
            r = ch(c, 43)[0]; r -= 12 if r > 50 else 0; t = 3 if c.endswith('m') else 4; o = b + 4 * i
            for x, d in enumerate((0, 7, 12, 12 + t, 19, 12 + t, 12, 7)): s.add(o + x / 2, 2.6, LUTE, r + d, (.75 if x == 0 else .5) + .05 * (x == 4), -.2 + .05 * x, .008)
            if k: s.add(o, 3.5, BASS, r - 12 if r - 12 >= 33 else r, .5)
            if k > 1:
                s.add(o, .4, TOM, 43, .4); s.add(o + 2.5, .3, TOM, 48, .28); [s.add(o + x / 2, .08, SHAKE, 0, .3 if x % 2 else .18, .4) for x in range(8)]
        if k in (1, 3): s.line(b, m, FLUTE, .62, .1)
        if k == 2: s.line(b, m, LUTE, .8, .2, 0, 1.4)
        if k == 3: s.line(b, 'D5 4 | B4 4 | B4 4 | C#5 4 | A4 4 | A4 4 | B4 3 A4 1 | F#4 4', FLUTE, .3, -.35)
        b += 32
    for q in (38, 45, 50, 54, 57, 62): s.add(b + (q - 38) * .03, 5, LUTE, q, .65)
    s.line(b, 'D5 4.5', FLUTE, .4); s.render('vespers-at-the-point', .9, .25, lufs=-18)

def stings():
    def one(name, f, wet=.7, lufs=None): s = Song(120); f(s); s.render(name, wet, .2, lufs=lufs or -16)
    one('ready', lambda s: [s.add(i * .16, 1.5, BELL, q, .8 - .05 * i, -.2 + .1 * i) for i, q in enumerate((74, 78, 81, 86))])
    one('sig', lambda s: [(s.line(0, 'D5 .25 D5 .25 F#5 .5 A5 1.6', SHAWM, .9), s.line(0, 'A4 .25 A4 .25 D5 .5 F#5 1.6', SHAWM, .7, -.3), s.line(0, 'D4 .5 D4 .5 D4 1.6', GURDY, .8, .3)), s.add(0, 1, KICK, 0, 1), s.add(1, 1, KICK, 0, 1), s.add(1, 1, ZILL, 0, .9)])
    one('win', lambda s: [(s.line(0, 'G4 .33 G4 .33 G4 .34 C5 1 G4 .5 C5 .5 E5 .5 G5 2.5', SHAWM, .9), s.line(1, 'E4 1 E4 .5 G4 .5 C5 .5 E5 2.5', SHAWM, .7, -.3), s.line(1, 'C3 1 C3 1 C3 .5 C3 2.5', GURDY, .8, .3))] + [s.add(x, .3, k, 45, .9) for x, k in ((0, SNARE), (.33, SNARE), (.66, SNARE), (1, KICK), (2, KICK), (3, SNARE), (3.5, KICK), (3.5, ZILL))])
    one('bank', lambda s: [s.add(i * .05, 1.2, LUTE, q, .75, -.2 + .08 * i) for i, q in enumerate((50, 57, 62, 66, 69, 74))])
    one('tap', lambda s: [s.add(0, .1, MUTE, 74, .8), s.add(0, .1, RIM, 0, .3)], .2)

# ---------- the sea ----------
SR = 44100; G = np.random.default_rng(4)
def flt(x, kind, f, o=2): return sosfilt(butter(o, f, kind, fs=SR, output='sos'), x, axis=0)
def noise(sec, c=2): return G.standard_normal((int(sec * SR), c))
def slow(sec, hz, lo, hi, c=1):   # a slow wander between lo and hi
    k = max(4, int(sec * hz)); p = G.random((k + 3, c)); x = np.linspace(0, k, int(sec * SR)); i = x.astype(int); f = (x - i)[:, None]; f = f * f * (3 - 2 * f); return lo + (hi - lo) * (p[i] * (1 - f) + p[i + 1] * f)
def save(name, x, peak=.8, web='80k'):
    import wave
    x = x / np.abs(x).max() * peak; w = wave.open(f'{TMP}/{name}.wav', 'wb'); w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((np.clip(x, -1, 1) * 32000).astype('<i2').tobytes()); w.close(); print(name, round(len(x) / SR, 2)); return x
def loop(name, x, sec, rms):   # the end melted into the start; the web's copy runs on past both ends, so its loop points sit inside
    L = int(sec * SR); X = len(x) - L; f = np.linspace(0, 1, X)[:, None]; y = x[X:].copy() * 1.0; y[-X:] = x[-X:] * np.cos(f * np.pi / 2) + x[:X] * np.sin(f * np.pi / 2); y = np.tanh(y / np.sqrt((y * y).mean()) * rms * 1.2) / 1.2; pk = np.abs(y).max()
    save(name, y, pk); subprocess.check_call(['ffmpeg', '-v', 'error', '-y', '-i', f'{TMP}/{name}.wav', '-c:a', 'libvorbis', '-q:a', '3', f'{UNI}/{name}.ogg'])
    p = int(.25 * SR); save(name + '-w', np.concatenate([y[-p:], y, y[:p]]), pk); subprocess.check_call(['ffmpeg', '-v', 'error', '-y', '-i', f'{TMP}/{name}-w.wav', '-c:a', 'libmp3lame', '-b:a', '80k', f'{WEB}/{name}.mp3'])
def env(sec, a, d): t = np.arange(int(sec * SR)) / SR; return ((1 - np.exp(-t / a)) * np.exp(-t / d))[:, None]
def sweep(sec, f): return np.cumsum(f) / SR * 2 * np.pi
def reson(x, fs, q=9): return sum(flt(x, 'bandpass', [f * (1 - 1 / q), f * (1 + 1 / q)], 1) * g for f, g in fs)
def sea():
    s = 9.; loop('sea', flt(noise(s + 2), 'low', 420) * slow(s + 2, .35, .4, 1.1) * 1.3 + flt(noise(s + 2), 'band', [500, 3800], 1) * slow(s + 2, .5, .05, .5, 2) * .5, s, .13)
    x = noise(8.); loop('roar', flt(x, 'low', 190) * 2.6 + flt(x, 'band', [200, 1500], 1) * slow(8, 3, .7, 1.1, 2) + flt(noise(8.), 'high', 2500, 1) * slow(8, 9, .12, .5, 2) * .6, 6.5, .16)
    x = noise(7.); loop('tube', reson(x, ((150, 2.), (235, 1.6), (390, 1.), (610, .5)), 6) * slow(7, 2.4, .7, 1.15, 2) * 2 + flt(x, 'high', 3200, 1) * slow(7, 12, .02, .22, 2) * .5, 5.5, .15)
    x = noise(7.); loop('wind', flt(x, 'band', [380, 1500], 1) * slow(7, 1.4, .45, 1.1, 2) + flt(x, 'low', 160) * slow(7, 2, .3, 1.) * .9, 5.5, .13)
    x = noise(5.); loop('carve', flt(x, 'band', [1300, 7500], 1) * slow(5, 24, .55, 1.1, 2) + flt(x, 'band', [350, 900], 1) * .35, 4., .14)
    def splash(sec, big):
        x = noise(sec); y = flt(x, 'band', [500, 6500], 1) * env(sec, .012, .22 * big) + flt(x, 'low', 260) * env(sec, .004, .14 * big) * 1.6 * big; t = np.arange(len(x)) / SR
        for _ in range(int(22 * big)):   # drops falling back
            a = G.uniform(.08, sec * .75); f = G.uniform(700, 2600); i = int(a * SR); n_ = min(len(x) - i, 2600); q = np.arange(n_) / SR; y[i:i + n_] += (np.sin(2 * np.pi * (f * q + f * 5 * q * q)) * np.exp(-q / .012))[:, None] * G.uniform(.02, .12) * np.array([G.uniform(.4, 1), G.uniform(.4, 1)])
        return y
    save('splash', splash(1.1, 1)); save('crash', splash(2.6, 2.6))
    x = noise(.9); t = np.arange(len(x)) / SR; save('spray', flt(x, 'band', [1800, 9500], 1) * env(.9, .035, .17))
    x = noise(.5); t = np.arange(len(x)) / SR; save('land', (np.sin(2 * np.pi * (62 * t + 3 * (1 - np.exp(-t / .03)))) * np.exp(-t / .07))[:, None] * 1.3 + flt(x, 'band', [600, 5000], 1) * env(.5, .004, .09))
    sec = 1.3; x = noise(sec); t = np.arange(len(x)) / SR; k = np.sin(np.clip(t / 1.1, 0, 1) * np.pi)[:, None] ** 2; save('whoosh', flt(x, 'band', [250, 1400], 1) * k + flt(x, 'band', [1500, 5000], 1) * k ** 3 * .5)
    sec = 2.4; x = noise(sec); t = np.arange(len(x)) / SR; y = flt(x, 'low', 330) * env(sec, .03, .7) * 2.2 + splash(sec, 1) * .25   # under: a boom and bubbles
    for _ in range(46):
        a = G.uniform(.1, 1.9); f = G.uniform(180, 720); i = int(a * SR); n_ = min(len(x) - i, 5000); q = np.arange(n_) / SR; y[i:i + n_] += (np.sin(2 * np.pi * (f * q + f * 3.5 * q * q)) * np.exp(-q / .03))[:, None] * G.uniform(.1, .5) * np.array([G.uniform(.3, 1), G.uniform(.3, 1)])
    save('under', y)
    sec = 1.; t = np.arange(int(sec * SR)) / SR; x = noise(sec); ring = sum(np.sin(2 * np.pi * f * t) * np.exp(-t / d) * g for f, d, g in ((2210, .5, .3), (3380, .35, .25), (4730, .28, .2), (6150, .2, .15), (7900, .12, .1))); save('sword', (ring * np.clip((t - .12) / .05, 0, 1))[:, None] * .7 + flt(x, 'band', [2500, 9500], 1) * (np.clip(t / .13, 0, 1) ** 2 * np.exp(-np.clip(t - .13, 0, None) / .03))[:, None] * .8)
    sec = 3.6; t = np.arange(int(sec * SR)) / SR; f = 150 + 210 * np.sin(np.clip(t / 2.6, 0, 1) * np.pi) ** 1.5 + 60 * np.sin(np.clip((t - 1.8) / 1.4, 0, 1) * np.pi) + 5 * np.sin(t * 34); ph = sweep(sec, f); e = np.clip(t / .25, 0, 1) * np.clip((3.2 - t) / .8, 0, 1)
    w = (np.sin(ph) + .5 * np.sin(2 * ph) + .22 * np.sin(3 * ph) + .1 * np.sin(5 * ph)) * e; d1 = int(.19 * SR); y = np.stack([w, w], 1)
    for k in range(1, 6): y[d1 * k:, k % 2] += w[:-d1 * k] * .5 ** k; y[d1 * k:, 1 - k % 2] += w[:-d1 * k] * .3 ** k
    save('whale', flt(y, 'low', 1800, 1))
    sec = 1.7; t = np.arange(int(sec * SR)) / SR; y = np.zeros(len(t))   # a gull: three falling cries
    for a, l in ((0, .42), (.5, .3), (.86, .26), (1.18, .24)):
        q = np.clip((t - a) / l, 0, 1); f = 1150 + 700 * np.sin(q * np.pi * .75) - 380 * q; on = np.sin(np.clip(q, 0, 1) * np.pi) ** .7 * (q > 0) * (q < 1); ph = sweep(sec, f); y += (np.sin(ph) + .6 * np.sin(2 * ph) + .4 * np.sin(3 * ph) + .15 * np.sin(4 * ph)) * on * (1 + .25 * np.sin(2 * np.pi * 62 * t))
    save('gull', np.stack([y, np.roll(y, 300) * .7], 1), .6)
    for f in ('splash', 'crash', 'spray', 'land', 'whoosh', 'under', 'sword', 'whale', 'gull'): out(f, '80k')
if __name__ == '__main__':
    G_ = dict(surf=surf, punk=punk, reggae=reggae, rock=rock, ska=ska, vespers=vespers, stings=stings, sea=sea)
    for k in sys.argv[1:] or G_: G_[k]()
