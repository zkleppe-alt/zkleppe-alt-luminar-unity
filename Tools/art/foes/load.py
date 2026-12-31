import struct,numpy as np,io
R='/home/claude/zkleppe-alt-luminar-unity/Assets/Luminar/Resources/Demons/'
import glob,os
if not os.path.exists(R): R=os.path.dirname(glob.glob('/home/claude/zkleppe-alt-luminar-unity/Assets/**/demons.bytes',recursive=True)[0])+'/'
class B:
    def __init__(s,p): s.d=open(p,'rb').read(); s.o=0
    def u(s,f): f='<'+f; v=struct.unpack_from(f,s.d,s.o); s.o+=struct.calcsize(f); return v if len(v)>1 else v[0]
    def raw(s,n): v=s.d[s.o:s.o+n]; s.o+=n; return v
    def arr(s,t,n): v=np.frombuffer(s.d,t,n,s.o); s.o+=v.nbytes; return v
def demons():
    b=B(R+'demons.bytes'); b.raw(4); out={}
    for _ in range(b.u('i')):
        nm=lambda:b.raw(b.u('H')).decode(); id=nm(); nj=b.u('B'); J=[(nm(),b.u('b'),np.array(b.u('3f'))) for _ in range(nj)]
        n,t=b.u('ii'); s=b.u('f'); v=b.arr('<i2',n*3).reshape(-1,3)/s; nn=b.arr('i1',n*3).reshape(-1,3)/127.; c=b.arr('u1',n*3).reshape(-1,3); ji=b.arr('u1',n*4).reshape(-1,4); jw=b.arr('u1',n*4).reshape(-1,4).astype(float); jw/=np.maximum(jw.sum(1,keepdims=True),1); tr=b.arr('<u2',t).reshape(-1,3)
        head=b.u('3f'); eyes=[(b.u('3f'),b.u('f'),b.u('B')) for _ in range(b.u('B'))]; gl=[(b.u('3f'),b.u('f'),b.u('i'),b.u('B')) for _ in range(b.u('B'))]; dr=[]
        for _ in range(b.u('B')): dr.append((b.u('3f'),b.u('f'),b.u('i'),b.u('B'))); b.u('B')
        w=b.u('B'); wd=(b.u('3f'),b.u('B')) if w else None
        out[id]=dict(J=J,v=v,n=nn,c=c,ji=ji.astype(int),jw=jw,t=tr.astype(int),head=head,eyes=eyes,glows=gl,drips=dr,wings=wd)
    return out
def parts(id):
    b=B(R+id+'.bytes'); b.raw(4); lo=b.u('f') if id!='wraith' else 0.; hi=b.u('f'); P=[]
    for _ in range(b.u('i')):
        nm=b.raw(b.u('B')).decode(); at=np.array(b.u('3f')); n,t=b.u('ii'); s=b.u('f'); v=b.arr('<i2',n*3).reshape(-1,3)/s; nn=b.arr('i1',n*3).reshape(-1,3)/127.; c=b.arr('u1',n*3).reshape(-1,3); tr=b.arr('<u2',t).reshape(-1,3).astype(int); P.append(dict(name=nm,at=at,v=v,n=nn,c=c,t=tr))
    eyes=[(b.u('3f'),b.u('f'),b.u('i')) for _ in range(b.u('B'))] if id!='wraith' else []
    return dict(low=lo,high=hi,P=P,eyes=eyes)
