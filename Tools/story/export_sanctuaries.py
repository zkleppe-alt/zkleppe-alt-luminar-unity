# What each clean chapel holds (Assets/Luminar/Resources/Story/sanctuaries.json), from the browser game: its priest and what he teaches, and its page of the Scriptures in Greek; and the King James Bible
# (Resources/Bible/kjv.bytes). python3 export_sanctuaries.py <3dlumi> <Assets/Luminar>. The Greek is the Robinson-Pierpont Byzantine text and the English beside it the browser game's own; the KJV is the 1769 text. All free to use.
import sys, re, json, gzip, subprocess, collections, os
G, A = sys.argv[1:3]; head = open(f'{G}/src/data/built/head.js', errors='ignore').read(); arr = lambda k: json.JSONDecoder().raw_decode(head[head.index(f'"{k}":') + len(k) + 3:])[0]
js = r'''const s=require('fs').readFileSync(process.argv[1],'utf8'),out={},re=/^\s{4}(\w+):\{ ref:/gm;let m;while(m=re.exec(s)){const i=m.index+m[0].indexOf('{');let d=0,q=null,k=i;for(;k<s.length;k++){const c=s[k];if(q){if(c==='\\')k++;else if(c===q)q=null;continue}if("'\"`".includes(c)){q=c;continue}if(c==='{')d++;if(c==='}'&&--d===0)break}out[m[1]]=(0,eval)('('+s.slice(i,k+1)+')')}console.log(JSON.stringify(out))'''
P = json.loads(subprocess.run(['node', '-e', js, f'{G}/src/engine/greek.js'], capture_output=True, text=True, check=True).stdout); pages = ['matt6a', 'matt6b', 'john8_12', 'john10_11', 'john11_25', 'matt5_3', 'john1_29', 'matt5_8', 'john8_32', 'john11_35']
json.dump(dict(chapels=[dict(priest=p, teachings=t, greekRef=P[k]['ref'], greek=' '.join(w[0] for v in P[k]['verses'] for w in v[1]), english=P[k]['en']) for p, t, k in zip(arr('priests'), arr('teachings'), pages)]), open(f'{A}/Resources/Story/sanctuaries.json', 'w'), ensure_ascii=False, indent=1)
out, was = [], (None, None)
for k, t in json.load(open(f'{G}/src/data/vendor/kjv/verses-1769.json')).items():
    b, c = re.match(r'(.+) (\d+):\d+$', k).groups()
    if b != was[0]: out.append('#' + b)
    if (b, c) != was: out.append('=' + c)
    was = (b, c); out.append(re.sub(r'\s+', ' ', t.replace('[', '').replace(']', '').replace('# ', '¶ ').strip()))
os.makedirs(f'{A}/Resources/Bible', exist_ok=True); open(f'{A}/Resources/Bible/kjv.bytes', 'wb').write(gzip.compress('\n'.join(out).encode(), 9, mtime=0))
