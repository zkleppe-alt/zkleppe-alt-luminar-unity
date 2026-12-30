import json,sys,math,gzip
sys.path.insert(0,'/tmp'); import gh  # gh.H: the 2049 x 2049 terrain heights in metres
import numpy as np
from PIL import Image,ImageDraw,ImageFont,ImageFilter
R='/home/claude/zkleppe-alt-luminar-unity/Assets/Luminar/World/'
W=json.load(open(R+'world.json')); names=[l['name'] for l in W['layers']]
sp=np.concatenate([np.asarray(Image.open(R+f'splat{k}.png').convert('RGBA')) for k in range(3)],-1).astype(float)[::-1]/255
F='/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf'
import os
def font(s,b=False):
    for p in (F%('-Bold' if b else ''),'/usr/share/fonts/truetype/liberation/LiberationSans-%s.ttf'%('Bold' if b else 'Regular')):
        if os.path.exists(p): return ImageFont.truetype(p,s)
    return ImageFont.load_default()
pal=dict(zip(names,[(166,190,110),(150,168,104),(176,126,100),(232,212,160),(206,188,136),(104,132,82),(166,160,150),(240,244,248),(134,126,120),(120,134,100),(206,178,132),(238,226,188)]))
COL={'home':(176,104,66),'holy':(222,190,84),'trade':(86,120,176),'work':(136,110,84),'wall':(108,104,100),'water':(70,130,160),'open':(214,196,160),'dark':(96,64,110)}
def kind(b):
    k=b['kind']
    if k in('chapel','templecourt','mausoleum','cloister','hermitage','wayside','tomb','barrow','kingstombs','stones','stoa'): return 'holy'
    if k in('inn','market','bazaar','souk','arcade','serai','stall','spices','rugrack'): return 'trade'
    if k in('mill','sawmill','forge','smelter','mine','headframe','shed','slag','barn','pen','crane','slip','racks','lighthouse','adit','sawpit','frame','washing','henhouse','hives'): return 'work'
    if k in('keep','gate','watchtower','bastion','citadel','greathall','manor','refugetower','pgate','throne','platform','belltower','lookout','balcony'): return 'wall'
    if k in('ruin','vault','chimney','cellar','cave','demon'): return 'dark'
    if k in('pool','stillpool','falls','ford','aldricfalls','quay','breakwater','pier','boardwalk','ship','boat','grotto','bridge','ropebridge','timberbridge','stonebridge'): return 'water'
    if k in('garden','pasture','yard','court','stage','kingscourt','terrace','firering','camp','gorge','swordstone','eldan','hammock'): return 'open'
    return 'home'
SKIP={'banner','woodpile','cactus','palm','barrels','cart','rack','brazier','jugs','card','lamppost','camel','board','washing','apron','rugrack','spices','marker','seat','verse','standing','logpile'}
def draw(v,out,S=1500):
    j=json.load(open(R+f'Villages/{v}.json')); c=j['centre']; B=[b for b in j['buildings'] if b['kind'] not in SKIP]
    pts=[(b['x'],b['z']) for b in B]; xs=[p[0] for p in pts]; zs=[p[1] for p in pts]; pad=16; x0,x1,z0,z1=min(xs)-pad,max(xs)+pad,min(zs)-pad,max(zs)+pad
    if v=='hellgate': x0,x1,z0,z1=-135,95,-135,95
    s=max(x1-x0,z1-z0); mx,mz=(x0+x1)/2,(z0+z1)/2; x0,z0=mx-s/2,mz-s/2; k=S/s
    P=lambda x,z:((x-x0)*k,S-(z-z0)*k)
    n=500; gx=(c[0]+x0+(np.arange(n)+.5)/n*s); gz=(c[2]+z0+(n-.5-np.arange(n))/n*s); X,Z=np.meshgrid(gx,gz)
    fx=np.clip(X/2280*2048,0,2047); fz=np.clip(Z/3192*2048,0,2047); i=fx.astype(int);q=fz.astype(int);u=fx-i;w=fz-q; H=gh.H
    h=(H[q,i]*(1-u)+H[q,i+1]*u)*(1-w)+(H[q+1,i]*(1-u)+H[q+1,i+1]*u)*w
    ai=np.clip((X/2280*sp.shape[1]).astype(int),0,sp.shape[1]-1); aj=np.clip((Z/3192*sp.shape[0]).astype(int),0,sp.shape[0]-1)
    wt=sp[aj,ai]; base=(wt[...,:len(names),None]*np.array([pal[a] for a in names],float)).sum(2)/np.maximum(wt[...,:len(names)].sum(-1),1e-3)[...,None]
    dy,dx=np.gradient(h,s/n); shade=np.clip(1+(-dx*0.6+dy*0.6)*0.55,0.55,1.25); img=base*shade[...,None]
    img=np.where((h<20)[...,None],np.array([112,172,190.])*np.clip(1+(h-20)[...,None]*0.03,.6,1),img)
    lev=np.floor(h/4); cont=(np.abs(np.diff(lev,axis=0,append=lev[-1:]))+np.abs(np.diff(lev,axis=1,append=lev[:,-1:])))>0; img=np.where((cont&(h>=20))[...,None],img*0.90,img)
    im=Image.fromarray(np.clip(img,0,255).astype('uint8')).resize((S,S),Image.BICUBIC); d=ImageDraw.Draw(im,'RGBA')
    for r in W.get('rivers',[]):
        p=r['points']; L=[(p[a]-c[0],p[a+2]-c[2],p[a+3]) for a in range(0,len(p),4)]
        for a,b in zip(L,L[1:]):
            if max(abs(a[0]-mx),abs(a[1]-mz))<s: d.line([P(*a[:2]),P(*b[:2])],fill=(112,172,190,255),width=max(2,int((a[2]+b[2])*k))); d.ellipse([P(b[0],b[1])[0]-b[2]*k,P(b[0],b[1])[1]-b[2]*k,P(b[0],b[1])[0]+b[2]*k,P(b[0],b[1])[1]+b[2]*k],fill=(112,172,190,255))
    for l in W.get('lakes',[]):
        a=P(l['x']-c[0]-l['rx'],l['z']-c[2]+l['rz']); b=P(l['x']-c[0]+l['rx'],l['z']-c[2]-l['rz'])
        if b[0]>0 and a[0]<S and b[1]>0 and a[1]<S: d.ellipse([*a,*b],fill=(112,172,190,235))
    for ln in j.get('lanes',[]):
        p=ln.get('points') or []; 
        if p and isinstance(p[0],(int,float)): p=[(p[a],p[a+1]) for a in range(0,len(p)-1,2)]
        if len(p)>1: d.line([P(*q[:2]) for q in p],fill=(214,190,146,255),width=max(4,int((ln.get('width') or ln.get('w') or 3)*k)),joint='curve')
    def rect(b,w=None,dd=None):
        w=(w or b.get('w') or 3)/2; dd=(dd or b.get('d') or 3)/2; a=math.radians(b.get('yaw') or 0); ca,sa=math.cos(a),math.sin(a)
        return [P(b['x']+lx*ca+lz*sa,b['z']-lx*sa+lz*ca) for lx,lz in((-w,-dd),(w,-dd),(w,dd),(-w,dd))]
    sq=j.get('square')
    if sq and sq.get('w'): d.polygon(rect(dict(sq)),fill=(222,206,172,255),outline=(150,130,100))
    for wl in j.get('walls',[]):
        p=wl.get('points') or []
        if p and isinstance(p[0],(int,float)): p=[(p[a],p[a+1]) for a in range(0,len(p)-1,2)]
        if len(p)>1: d.line([P(*q[:2]) for q in p]+([P(*p[0][:2])] if wl.get('closed') else []),fill=(92,88,84,255),width=max(6,int(3*k)),joint='curve')
    pl=j.get('palisade')
    if pl and pl.get('radius'): a=P((pl.get('x') or 0)-pl['radius'],(pl.get('z') or 0)+pl['radius']); b=P((pl.get('x') or 0)+pl['radius'],(pl.get('z') or 0)-pl['radius']); d.ellipse([*a,*b],outline=(112,82,54,255),width=5)
    for b in B:
        if b['kind']=='circlewall':
            r=b['r']; a=P(b['fx']-r,b['fz']+r); e=P(b['fx']+r,b['fz']-r); d.arc([*a,*e],b['arc'][0]-90,b['arc'][1]-90,fill=(92,88,84,255),width=max(6,int(3*k)))
    order=sorted([b for b in B if b['kind']!='circlewall'],key=lambda b:-(b.get('w') or 1)*(b.get('d') or 1))
    for b in order:
        kd=kind(b); 
        if b['kind']=='bigtree': r=(b.get('deckR') or 6); a=P(b['x']-r,b['z']+r); e=P(b['x']+r,b['z']-r); d.ellipse([*a,*e],fill=(92,122,72,170),outline=(60,84,48)); continue
        if b['kind']=='tree': a=P(b['x']-5,b['z']+5); e=P(b['x']+5,b['z']-5); d.ellipse([*a,*e],fill=(92,132,72,220)); continue
        w=max(b.get('w') or 3,3); dd=max(b.get('d') or 3,3); d.polygon(rect(b,w,dd),fill=COL[kd]+((190,) if kd=='open' else (255,)),outline=(50,40,34))
        if kd in('home','trade','holy') and w>6: p=rect(b,w*0.12,dd*0.98); d.line([p[0],p[2]],fill=(255,240,210,120),width=2)
    # labels: the notable places, grouped, placed clear of each other
    lab=[]; seen={}
    for b in B:
        n=b['name'].split(' (')[0]; g=__import__('re').sub(r'\s*\d+$','',n); seen.setdefault(g,[]).append(b)
    for g,l in seen.items():
        if g in('Water Trough',) or l[0]['kind'] in('demon','chest','felled','tree','lamp'): continue
        lab.append((g if len(l)==1 else g+(' ×%d'%len(l) if len(l)<30 else ''),sum(b['x'] for b in l)/len(l) if len(l)<4 else l[len(l)//2]['x'],sum(b['z'] for b in l)/len(l) if len(l)<4 else l[len(l)//2]['z'],max((b.get('w') or 1)*(b.get('d') or 1) for b in l)))
    lab.sort(key=lambda t:-t[3]); boxes=[]; fs=font(19,True)
    for t,x,z,a in lab[:46]:
        px,py=P(x,z); 
        if not(0<px<S and 0<py<S): continue
        tw=d.textlength(t,font=fs); best=None
        for rad in (0,22,40,60,84,110):
            for an in range(0,360,30):
                cx=px+rad*1.5*math.cos(math.radians(an)); cy=py+rad*math.sin(math.radians(an)); bx=[cx-tw/2-5,cy-13,cx+tw/2+5,cy+13]
                if bx[0]<4 or bx[2]>S-4 or bx[1]<4 or bx[3]>S-44: continue
                if all(bx[2]<o[0] or bx[0]>o[2] or bx[3]<o[1] or bx[1]>o[3] for o in boxes): best=(bx,cx,cy); break
            if best: break
        if not best: continue
        bx,cx,cy=best; boxes.append(bx)
        if abs(cx-px)+abs(cy-py)>30: d.line([(px,py),(cx,cy)],fill=(40,30,26,200),width=2)
        d.rounded_rectangle(bx,6,fill=(255,250,238,228),outline=(90,74,58,255)); d.text((cx,cy),t,font=fs,fill=(38,30,26),anchor='mm')
    # scale and north
    m=20 if s<260 else 50; d.rectangle([20,S-34,20+m*k,S-28],fill=(38,30,26)); d.text((26+m*k,S-31),f'{m} metres',font=font(20,True),fill=(38,30,26),anchor='lm'); d.polygon([(S-40,24),(S-54,62),(S-40,52),(S-26,62)],fill=(38,30,26)); d.text((S-40,78),'N',font=font(22,True),fill=(38,30,26),anchor='mm')
    im.convert('RGB').save(out,quality=88); return s
os.makedirs('/tmp/maps',exist_ok=True)
for v in sys.argv[1:]: print(v,round(draw(v,f'/tmp/maps/{v}.jpg')))
