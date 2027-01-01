# the Shadow Imp's wings from their own picture (batch 10), in place of those cut from the whole of him, the same size and on the same joint:  python3 impwings.py <Assets/Luminar> <folder of 02-wings>
import sys; OUT,SRC=sys.argv[1:3]; from solid import *
P=OUT+'/Resources/Demons/guard0_painted.bytes'; d=open(P,'rb').read(); o=12; many=struct.unpack_from('<i',d,o)[0]; o+=4
for _ in range(many): o+=1+d[o]+12; nv,nt=struct.unpack_from('<ii',d,o); o+=8+nv*(12+3+8)+nt*2
o+=1+d[o]*20; assert d[o]==1; o+=1; at=struct.unpack_from('<3f',d,o); q=o+12; nv,nt=struct.unpack_from('<ii',d,q); v=np.frombuffer(d,'<f4',nv*3,q+8).reshape(-1,3); print('old wing',at,v.min(0),v.max(0))
w=v.max(0)-v.min(0); vm,ix,uv,V,N,T=piece(SRC,w[1]*1.05,half=-1,R=.02,tris=2600,N=512,cell=2.,mode='wing',root=20); print('new',V.min(0),V.max(0))
V=V-[V[:,0].max(),V[:,1].max(),V[:,2].max()]; V=V*[w[0]/np.ptp(V[:,0]),1,min(1.,.45/np.ptp(V[:,2]))]+[v[:,0].max(),v[:,1].max(),.04]
with open(P,'wb') as f: f.write(d[:q]); mesh(f,V,N,uv,ix)
cv2.imwrite(OUT+'/Resources/Demons/guard0_wing.png',T)
