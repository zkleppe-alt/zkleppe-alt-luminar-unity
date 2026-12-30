# Pieces lifted out of batch 10's whole pictures of houses and village things: the gate's sign and banner, the flag, the antlers, the toys on the bench ... used by things.py, which passes where the pictures are.
import cv2, numpy as np, sys
P={}
def rd(n): return cv2.imread(P[n.split('/')[-1]],cv2.IMREAD_UNCHANGED)
def warp(n,q,w,h): return cv2.warpPerspective(rd(n),cv2.getPerspectiveTransform(np.float32(q),np.float32([(0,0),(w,0),(w,h),(0,h)])),(w,h),flags=cv2.INTER_AREA)
def poly(n,p,soft=1.2):
    im=rd(n); p=np.array(p,np.int32); x0,y0=p.min(0); x1,y1=p.max(0); m=np.zeros(im.shape[:2],np.uint8); cv2.fillPoly(m,[p],255,cv2.LINE_AA); im=im.copy(); im[...,3]=np.minimum(im[...,3],m); return im[y0:y1,x0:x1]
def grab(n,box,sure,no=(),it=6):
    im=rd(n); x0,y0,x1,y1=box; c=im[y0:y1,x0:x1]; g=np.full(c.shape[:2],cv2.GC_PR_BGD,np.uint8); g[c[...,3]<60]=cv2.GC_BGD
    for kind,pts,r in sure: 
        for a,b in zip(pts,pts[1:] or pts): cv2.line(g,(a[0]-x0,a[1]-y0),(b[0]-x0,b[1]-y0),cv2.GC_FGD if kind else cv2.GC_BGD,r)
    b=6; g[:b]=g[-b:]=0; g[:,:b]=g[:,-b:]=0
    cv2.grabCut(c[...,:3].copy(),g,None,np.zeros((1,65)),np.zeros((1,65)),it,cv2.GC_INIT_WITH_MASK); m=((g==1)|(g==3)).astype(np.uint8)*255; m=cv2.morphologyEx(m,cv2.MORPH_OPEN,np.ones((3,3),np.uint8))
    k,l,s,_=cv2.connectedComponentsWithStats(m); 
    for i in range(1,k): 
        if s[i,4]<600: m[l==i]=0
    m=cv2.GaussianBlur(m,(3,3),0); o=c.copy(); o[...,3]=np.minimum(c[...,3],m); return o
P1,P2,V1,V2='house_pictures_part_1/','house_pictures_part_2/','village_part_1/','village_part_2/'
def all():
    im=rd('palisade-strip'); w=im.shape[1]/16; sk=rd('bee-skep'); D={
     'gate-sign': poly(V1+'village-gate',[(754,440),(758,402),(788,398),(794,382),(1405,412),(1412,444),(1428,448),(1425,548),(1402,574),(1388,590),(780,567),(758,540)]),
     'gate-banner': poly(V1+'village-gate',[(438,606),(614,606),(618,985),(596,946),(530,1040),(470,946),(437,987)]),
     'antlers': grab(P1+'out-trapper',(1130,480,1590,806),[(1,[(1160,590),(1185,660),(1240,700),(1330,715)],14),(1,[(1200,600),(1200,530)],10),(1,[(1200,620),(1240,560),(1262,520)],10),(1,[(1240,680),(1285,610)],8),(1,[(1410,715),(1480,680),(1550,640),(1575,600)],14),(1,[(1500,660),(1475,570)],10),(1,[(1520,630),(1525,530)],10),(1,[(1350,680),(1355,790)],60),(1,[(1290,740),(1420,740)],20),(0,[(1300,520),(1420,520)],40),(0,[(1160,780),(1250,810)],16),(0,[(1460,800),(1560,740)],16),(0,[(1330,600),(1390,600)],30),(0,[(1290,795),(1325,800)],14),(0,[(1385,800),(1420,790)],14),(0,[(1165,660),(1190,730)],8),(0,[(1575,620),(1560,700)],8)]),
     'toys': grab(P2+'out-high',(500,1338,800,1478),[(1,[(568,1365),(568,1465)],50),(1,[(530,1462),(610,1462)],14),(1,[(650,1440),(790,1440)],18),(1,[(660,1410),(690,1410)],20),(1,[(705,1420),(735,1420)],20),(1,[(755,1412),(778,1412)],16),(0,[(620,1345),(630,1440)],8),(0,[(508,1360),(516,1430)],12),(0,[(540,1343),(600,1343)],6),(0,[(620,1400),(640,1462)],14),(0,[(720,1350),(740,1380)],16),(0,[(795,1380),(795,1460)],10)]),
     'pelt': grab(P1+'out-trapper',(415,1272,690,1600),[(1,[(550,1290),(550,1580)],90),(1,[(470,1290),(640,1290)],8),(1,[(470,1530),(640,1530)],8),(0,[(430,1330),(430,1480)],16),(0,[(675,1350),(675,1500)],10),(0,[(490,1560),(500,1592)],14),(0,[(600,1580),(640,1592)],16)]),
     'shield-spear': None,
     'loaf-sign': warp(P1+'out-bakehouse',[(124,1032),(347,1056),(347,1244),(126,1232)],300,250),
     'village-flag': poly(V1+'watchtower',[(526,72),(700,60),(1010,90),(1010,360),(760,352),(548,288),(526,282)]),
     'tomb-crooks': warp(V2+'tomb',[(880,285),(1420,285),(1420,482),(880,498)],540,205),
     'gravestone-a': poly(V2+'tomb',[(470,1300),(490,1175),(560,1112),(610,1105),(700,1145),(765,1195),(772,1300),(752,1440),(690,1468),(560,1455),(474,1430)]),
     'gravestone-b': poly(V2+'tomb',[(150,960),(230,900),(330,890),(390,960),(420,1060),(446,1170),(330,1196),(210,1190),(150,1060)]),
     'barn-loft': warp(V2+'barn',[(592,516),(924,494),(924,906),(592,914)],420,500),
     'barn-door': warp(V2+'barn',[(282,1098),(540,1118),(538,1700),(276,1714)],380,860),
     'brazier': poly(V1+'watchtower',[(700,650),(800,650),(846,735),(852,770),(844,848),(706,848)]),
     'oak-carving': poly(P2+'out-lodge',[(560,522),(716,312),(772,312),(958,478),(956,494),(566,548)]),
     'saw-blade': poly(V2+'sawmill',[(1002,706),(1078,706),(1076,900),(1006,908)]),
     'wash-white': poly(P2+'out-high',[(1318,1240),(1391,1256),(1389,1388),(1327,1375)]),
     'wash-blue': poly(P2+'out-high',[(1412,1266),(1481,1274),(1480,1414),(1412,1404)]),
     'wash-check': poly(P2+'out-high',[(1532,1276),(1604,1274),(1611,1406),(1538,1416)]),
     'stake': im[:, int(4*w)+2:int(5*w)-1], 'skep': sk[:int(sk.shape[0]*.775)],
    }; D['shield-spear']=shield(); return D
def shield():
    im=rd(P2+'out-watchman'); m=np.zeros(im.shape[:2],np.uint8); cv2.ellipse(m,(1054,1564),(88,115),6,0,360,255,-1,cv2.LINE_AA); cv2.fillPoly(m,[np.array([(1200,1104),(1216,1200),(1188,1240),(1128,1690),(1100,1690),(1168,1236),(1172,1196)],np.int32)],255,cv2.LINE_AA); o=im.copy(); o[...,3]=np.minimum(im[...,3],m); return o[1100:1694,960:1220]
