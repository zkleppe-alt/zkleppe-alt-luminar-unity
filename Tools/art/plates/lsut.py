import gzip,struct,numpy as np
JO=["pelvis","spine_02","spine_03","Head","upperarm_l","lowerarm_l","hand_l","upperarm_r","lowerarm_r","hand_r","thigh_l","calf_l","foot_l","thigh_r","calf_r","foot_r","half_l","half_r","cape","cape2","fing_l","tip_l","thumb_l","fing_r","tip_r","thumb_r"]
def read(path):
    b=gzip.decompress(open(path,'rb').read()); at=8; d=dict(ver=struct.unpack_from('<i',b,4)[0])
    def take(t,c,sh=None):
        nonlocal at; a=np.frombuffer(b,t,c,at); at+=a.nbytes; return a.reshape(sh).copy() if sh else a.copy()
    I=lambda:int(take('<i4',1)[0]); F=lambda:float(take('<f4',1)[0]); v3=(-1,3)
    d['steel'],d['arm'],d['leg']=F(),F(),F(); nv=I(); Q,Y=take('u1',2); d['P']=take('<i2',nv*3,v3)/8000.; d['Q']=take('<i2',nv*3,v3)/8000. if Q else None
    d['N']=take('i1',nv*3,v3)/127.; d['U']=take('<u2',nv*2,(-1,2))/65535.; d['S']=take('u1',nv*4,(-1,4)); d['W']=take('u1',nv*4,(-1,4)); d['Y']=take('u1',nv) if Y else None; d['T']=take('<u2',I(),v3).astype(int)
    ns=I(); SQ=take('u1',1)[0]; d['ns']=ns
    if ns: d['SP']=take('<i2',ns*3,v3); d['SQ']=take('<i2',ns*3,v3) if SQ else None; d['SN']=take('i1',ns*3,v3); d['SU']=take('<u2',ns*2,(-1,2))/65535.; d['SK']=take('u1',ns); d['ST']=take('<u2',I(),v3)
    d['nets']=[]
    for _ in range(I()): h=take('u1',7); pad=F(); c=(int(h[4])+1)*(int(h[5])+1)*3; d['nets'].append((h,pad,take('<f4',c*2)))
    d['blade']=take('<u2',I(),v3).astype(int); d['scab']=take('<u2',I(),v3).astype(int); d['parts']={}
    for _ in range(I()): l=int(take('u1',1)[0]); n=bytes(take('u1',l)).decode(); d['parts'][n]=take('<i4',I())
    d['hands']=b[at:]; return d
def write(d,path):
    w=[b'LSUT',struct.pack('<i',d['ver']),struct.pack('<3f',d['steel'],d['arm'],d['leg'])]; a=w.append; nv=len(d['P']); assert nv<65536,nv
    i2=lambda v:np.clip(np.round(v*8000),-32767,32767).astype('<i2').tobytes(); i1=lambda v:np.clip(np.round(v*127),-127,127).astype('i1').tobytes(); u2=lambda v:np.clip(np.round(v*65535),0,65535).astype('<u2').tobytes(); tri=lambda t:(a(struct.pack('<i',t.size)),a(t.astype('<u2').tobytes()))
    a(struct.pack('<iBB',nv,d['Q'] is not None,d['Y'] is not None)); a(i2(d['P'])); d['Q'] is not None and a(i2(d['Q'])); a(i1(d['N'])); a(u2(d['U'])); a(d['S'].astype('u1').tobytes()); a(d['W'].astype('u1').tobytes()); d['Y'] is not None and a(d['Y'].astype('u1').tobytes()); tri(d['T'])
    ns=d['ns']; a(struct.pack('<iB',ns,ns>0 and d['SQ'] is not None))
    if ns: a(d['SP'].tobytes()); d['SQ'] is not None and a(d['SQ'].tobytes()); a(d['SN'].tobytes()); a(u2(d['SU'])); a(d['SK'].tobytes()); tri(d['ST'])
    a(struct.pack('<i',len(d['nets'])))
    for h,pad,g in d['nets']: a(h.tobytes()); a(struct.pack('<f',pad)); a(g.tobytes())
    tri(d['blade']); tri(d['scab']); a(struct.pack('<i',len(d['parts'])))
    for n,r in d['parts'].items(): e=n.encode(); a(struct.pack('<B',len(e))+e+struct.pack('<i',len(r))+np.array(r,'<i4').tobytes())
    a(d['hands']); open(path,'wb').write(gzip.compress(b''.join(w),9,mtime=0))
