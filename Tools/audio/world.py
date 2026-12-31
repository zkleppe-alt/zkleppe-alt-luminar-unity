# The world's sounds for Unity, out of the 3D browser game itself (src/engine/audio2d.js and sound.js, read and never changed): each of its made sounds is played once into a file, its chiptunes and its
# beds of wind, river, fire, leaves and voices too, and its recordings are packed smaller. Writes Assets/Luminar/Resources/World/*.ogg (a tune has a - in its name: it's streamed).
#   python3 Tools/audio/world.py <3dlumi> Assets/Luminar/Resources/World
import sys, os, base64, subprocess, json
from playwright.sync_api import sync_playwright
G, OUT = sys.argv[1], sys.argv[2]; os.makedirs(OUT, exist_ok=True); a2 = open(G + '/src/engine/audio2d.js').read(); snd = open(G + '/src/engine/sound.js').read()
def sub(s, a, b): assert a in s, a; return s.replace(a, b, 1)
a2 = sub(a2, 'const C=window.AudioContext||window.webkitAudioContext; if(!C) return null;', 'const C=window.OFF;'); a2 = a2.replace("audio.ctx.state==='running'", 'true').replace("c.state==='running'", 'true').replace("c.state!=='running'", 'false').replace("if(audio.ctx.state==='suspended') audio.ctx.resume();", '').replace("if(c.state==='suspended') c.resume();", '')
a2 = sub(a2, 'c.currentTime + 0.25', 'c.currentTime + (window.AHEAD||0.25)'); snd = sub(snd, 'function step(surf,soft)', 'window.CHIRP=()=>chirp(); window.CRICK=()=>crickets(); window.THUN=()=>thunder(); window.AMB=()=>buildAmb(); function step(surf,soft)')
JOBS = {f'step_{s}_{i}': (f"SFX.step('{s}');" if i == 1 else f"SFX.step('{s}');SFX.step('{s}');", .5) for s in ('stone', 'wood', 'sand', 'snow', 'water', 'plank', 'gravel', 'grass', 'earth') for i in (1, 2, 3)}   # (2, 3: said below)
JOBS.update({k: (f"SFX.play({v});", L) for k, v, L in [('swing', "'swing'", 1), ('hit', "'hit'", 1.2), ('crit', "'hit',true", 1.6), ('block', "'block'", 1.2), ('parry', "'parry'", 1.2), ('dodge', "'dodge'", 1), ('hurt', "'hurt'", 1.2), ('bossRoar', "'bossRoar'", 3), ('bossTelegraph', "'bossTelegraph'", 1.6), ('bossStrike', "'bossStrike'", 1.6), ('wingbeat', "'wingbeat'", .6), ('knock', "'knock'", 1.6), ('splash', "'splash'", 1), ('chestOpen', "'chestOpen'", 2.4), ('hoof_1', "'hoof'", .5), ('hoof_2', "'hoof'", .5), ('mount', "'mount'", 2), ('door', "'door',true", 1.6), ('blip', "'click'", .5), ('menu', "'menu',true", .8), ('potion', "'potion'", 2), ('coin', "'coin'", 1.2), ('levelUp', "'levelUp'", 3), ('portal', "'portal'", 3)]})
JOBS.update({'say_' + v: (f"SFX.voice('{v}');", L) for v, L in (('hammer', 2), ('laugh', 1.6), ('anvil', 2.4), ('gull', 2), ('chapelbell', 9), ('owl', 2.2), ('woodpecker', 1.6), ('frog', 1.6), ('chime', 4))})
JOBS.update({f'bird_{i}': ('CHIRP();', 1.2) for i in range(1, 6)}); JOBS['crickets'] = ('CRICK();', .4)
for k in ('wind', 'fire', 'river', 'crowd', 'leaves'): JOBS['bed_' + k] = (f"const m=AMB(); m['{k}'].g.gain.value=0.35;", 13)
CHIP = {'boss': 140, 'town': 112, 'finale': 152}   # their beats a minute: 32 quarter-beats round
for k, bpm in CHIP.items(): JOBS['tune-' + k] = (f"window.AHEAD={60 / bpm / 4 * 32 * 3:.6f}; AUDIO2D.musicPlay('{k}'); AUDIO2D.musicPump();", 60 / bpm / 4 * 32 * 3 + .06)
RUN = '''async([a2,snd,js,secs])=>{ const sr=44100; window.OFF=function(){ return new OfflineAudioContext(2,Math.ceil(sr*secs),sr); }; window.AHEAD=0; const keep=window.requestAnimationFrame; window.requestAnimationFrame=()=>0; localStorage.clear();
  const AUDIO2D=new Function(a2+';return AUDIO2D')(); window.AUDIO2D=AUDIO2D; window.SFX=new Function('AUDIO2D',snd+';return SFX')(AUDIO2D); AUDIO2D.A(); (new Function(js))(); const b=await AUDIO2D.audio.ctx.startRendering(); window.requestAnimationFrame=keep;
  const L=b.getChannelData(0),R=b.getChannelData(1),o=new Int16Array(L.length); let top=0; for(let i=0;i<L.length;i++){ const v=(L[i]+R[i])/2; top=Math.max(top,Math.abs(v)); } const k=top>0.9?0.9/top:1; for(let i=0;i<L.length;i++) o[i]=Math.round((L[i]+R[i])/2*k*32767); let s='',u=new Uint8Array(o.buffer); for(let i=0;i<u.length;i+=32768) s+=String.fromCharCode.apply(null,u.subarray(i,i+32768)); return [btoa(s),top]; }'''
import numpy as np
LEVEL = {}
def ogg(name, x, q=4): x = np.clip(x, -32767, 32767).astype('<i2'); subprocess.run(['ffmpeg', '-loglevel', 'error', '-y', '-f', 's16le', '-ar', '44100', '-ac', '1', '-i', '-', '-c:a', 'libvorbis', '-q:a', str(q), f'{OUT}/{name}.ogg'], input=x.tobytes(), check=True)
with sync_playwright() as p:
    b = p.chromium.launch(executable_path='/usr/bin/google-chrome', args=['--no-sandbox']); pg = b.new_page(); pg.route('http://x/*', lambda r: r.fulfill(body='<body></body>', content_type='text/html')); pg.goto('http://x/')
    for k, (js, secs) in JOBS.items():
        if k.startswith('step_') and k[-1] != '1': js = js.split(';')[0] + ';'
        d, top = pg.evaluate(RUN, [a2, snd, js, secs]); x = np.frombuffer(base64.b64decode(d), '<i2').astype(np.float64)
        if k.startswith('bed_'):   # round without a seam: its last second laid over its first
            n = 44100; x = x[n:]; f = np.linspace(0, 1, n); body = x[:-n].copy(); body[:n] = body[:n] * np.sqrt(f) + x[-n:] * np.sqrt(1 - f); x = body * (9000 / max(1, np.abs(x).max()))
        elif k.startswith('tune-'): n = int(round(60 / CHIP[k[5:]] / 4 * 32 * 44100)); at = int(.06 * 44100); x = x[at + n:at + 2 * n]   # the second time round, so what rings over from the end is under the start
        else:
            peak = max(1, np.abs(x).max()); loud = np.where(np.abs(x) > peak * .004)[0]; x = x[:min(len(x), loud[-1] + 1200)] * (19660 / peak); LEVEL[k] = round(min(1., top / .6), 4)   # kept full, and how loud it really was beside it
        print(k, f'{len(x) / 44100:.2f}s', f'top {top:.3f}'); ogg(k, x, 3 if k.startswith('bed_') else 4)
    b.close()
for src, name in (('theme-luminar', 'theme-luminar'), ('theme-inn', 'theme-inn'), ('theme-forest', 'theme-forest'), ('last-knight---dungeon-theme', 'theme-dungeon'), ('last-knight-chapel-theme', 'theme-chapel')):
    subprocess.run(['ffmpeg', '-loglevel', 'error', '-y', '-i', f'{G}/music/{src}.mp3', '-vn', '-map_metadata', '-1', '-c:a', 'libvorbis', '-q:a', '3', f'{OUT}/{name}.ogg'], check=True)
open(OUT + '/levels.json', 'w').write(json.dumps({'names': list(LEVEL), 'levels': list(LEVEL.values())}))
