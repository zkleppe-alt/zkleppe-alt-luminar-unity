# where each chapter begins when it's chosen from the menu: on the road, a little way outside its town, facing it
import json,math,sys,os
R=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','..','Assets','Luminar') if '--here' in sys.argv else '/home/claude/zkleppe-alt-luminar-unity/Assets/Luminar'
W=json.load(open(R+'/World/world.json')); V={v['name']:v for v in W['villages']}
order=['Hearthvale','Ironhold','Saltmere','Thornwood','Dusthaven','Crystalpeak','Ashfield','Stormgate','Shadowmere','Hellgate']
def line(r):
    p=r['points']; q=[(p[i],p[i+1]) for i in range(0,len(p),2)]; o=[]
    for (a,b),(c,d) in zip(q,q[1:]):
        n=max(1,int(math.hypot(c-a,d-b)/2)); o+=[(a+(c-a)*k/n,b+(d-b)*k/n) for k in range(n)]
    return o+[q[-1]]
L=[line(r) for r in W['roads']]; out=[]
for i,t in enumerate(order):
    if i==0: continue
    v=V[t]; pv=V[order[i-1]]; j=json.load(open(f'{R}/World/Villages/{t.lower()}.json')); c=j['centre']
    solid=[(c[0]+b['x'],c[2]+b['z'],max(b.get('w') or 1,b.get('d') or 1)/2) for b in j['buildings']]
    for w in j.get('walls',[]):
        p=w.get('points') or []; solid+=[(c[0]+p[k],c[2]+p[k+1],3) for k in range(0,len(p)-1,2)]
    reach=max([math.hypot(x-v['x'],z-v['z'])+r for x,z,r in solid if math.hypot(x-v['x'],z-v['z'])<150] or [0])
    sp=v.get('spawn') or [v['x'],0,v['z']]; best=None
    for l in L:
        for q in (l,l[::-1]):   # q[0] near the town
            if math.hypot(q[0][0]-v['x'],q[0][1]-v['z'])>v['radius']+140: continue
            far=math.hypot(q[-1][0]-pv['x'],q[-1][1]-pv['z'])
            for k,(x,z) in enumerate(q):
                if math.hypot(x-sp[0],z-sp[2])<v['radius']+28: continue
                if any(math.hypot(x-a,z-b)<r+9 for a,b,r in solid): continue
                s=(far,x,z,q[max(0,k-6)]); best=min(best,s) if best else s; break
    if best is None:   # Hellgate: its road ends at the Outer Gate, far below the middle of the city
        l=min((q for l in L for q in (l,l[::-1])),key=lambda q:math.hypot(q[0][0]-v['x'],q[0][1]-v['z'])); best=(0,*l[12],l[4])
    far,x,z,to=best; yaw=math.degrees(math.atan2(to[0]-x,to[1]-z))%360
    out.append(dict(chapter=i+1,town=t,x=round(x,1),z=round(z,1),yaw=round(yaw,1))); print(out[-1],'reach',round(reach),'from town',round(math.hypot(x-v['x'],z-v['z'])),'road starts',round(far),'from',order[i-1])
json.dump(dict(starts=out),open(R+'/Resources/Story/starts.json','w'),indent=1)
