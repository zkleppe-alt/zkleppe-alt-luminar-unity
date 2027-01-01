# What the named people carry (batch 10): python3 props.py <Assets/Luminar> <named-people folder>
import sys; OUT,SRC=sys.argv[1:3]; from solid import *
RES=OUT+'/Resources/Demons/'
# its height in metres; how round; where the hand takes it, up from the foot
K={'staff':('eldan/01-staff',1.95,.05,2600,.58),'halberd':('royal-guard/01-halberd',2.25,.03,3000,.47),'lute':('bard/01-lute',.80,.05,3600,.36)}
if __name__=='__main__':
    import view as vw; W=[]
    for k,(f,h,R,tr,g) in K.items():
        vm,ix,uv,v,n,T=piece(SRC+'/'+f,h,R,tr,512,1.8,at=(461/1024 if 0 else ({'halberd':.60,'staff':.5,'lute':.5}[k]),g)); save(RES+k,[('body',(0,0,0),v,n,uv,ix)],T,float(v[:,1].min()),float(v[:,1].max())); print(k,len(v),len(ix),v.min(0).round(2),v.max(0).round(2)); W+=[(v,n,uv,ix,T,y,((0,0,h*1.9),(0,h*(.5-g),0))) for y in(0,-40,-90,180)]
    vw.shot(W,'/tmp/jan1/props.png',size=(300,620),cols=6)
