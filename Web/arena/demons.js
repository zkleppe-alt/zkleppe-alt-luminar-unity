// The browser game's own demons, as they are (3dlumi/src/engine/demons2.js, V329; their hides are hides.js, from models/demon_models2.js).
// Only these two lines are the arena's: what the file expects to find about it.
var SHARED = function (x) { return x; }, ENGINE = { P: { x: 0, z: 0 } };
// ════════════════════════════════════════════════════════════════
//  DEMONS2 (V329) — the demons after Breath of the Wild's monsters, on skeletons (Zak: "BotW monsters", the four kinds
//  kept, "rigged and animated"). The hides are sculpted by tools/sculpt_demons2.py (DEMON2_DATA, models/demon_models2.js):
//  one smooth skin each, painted in broad colour, with its bones and each vertex's four bone weights.
//  DEMONS2.make(kind, level, {night, tint, boss}) → THREE.Group like DEMONS.make (userData.mats for the hit flash, eyes,
//  wings on g.w1 / g['w-1'], g.animate(dt, mode, k, foe)), or null where the data hasn't loaded.
// ════════════════════════════════════════════════════════════════
const DEMONS2=(function(){
  const KINDS=['pounce','claw','brute','spit'];
  const bin=(b64,T)=>{ const s=atob(b64), u=new Uint8Array(s.length); for(let i=0;i<s.length;i++) u[i]=s.charCodeAt(i); return new T(u.buffer); };
  const GEO={};
  function geo(D,kind){ if(GEO[kind]) return GEO[kind]; const g=new THREE.BufferGeometry(), P=bin(D.p,Int16Array), Q=bin(D.q,Int8Array), C=bin(D.c,Uint8Array), J=bin(D.j,Uint8Array), Wt=bin(D.w,Uint8Array), I=D.i32?bin(D.i,Uint32Array):bin(D.i,Uint16Array);
    const pos=new Float32Array(P.length), nor=new Float32Array(Q.length), col=new Float32Array(C.length), sw=new Float32Array(Wt.length);
    for(let i=0;i<P.length;i++) pos[i]=P[i]/D.s; for(let i=0;i<Q.length;i++) nor[i]=Q[i]/127; for(let i=0;i<C.length;i++) col[i]=C[i]/255; for(let i=0;i<Wt.length;i++) sw[i]=Wt[i]/255;
    g.setAttribute('position',new THREE.BufferAttribute(pos,3)); g.setAttribute('normal',new THREE.BufferAttribute(nor,3)); g.setAttribute('color',new THREE.BufferAttribute(col,3));
    g.setAttribute('skinIndex',new THREE.Uint16BufferAttribute(Array.from(J),4)); g.setAttribute('skinWeight',new THREE.BufferAttribute(sw,4)); g.setIndex(new THREE.BufferAttribute(I,1));
    g.computeBoundingSphere(); g.boundingSphere.radius*=1.6; return GEO[kind]=g; g.userData.shared=true; }
  const EYEC={pounce:0xffc83a,claw:0xff5a3a,brute:0xff8a2a,spit:0xb8ff5a};
  const _G={}; const glow=h=>_G[h]||(_G[h]=SHARED(new THREE.MeshBasicMaterial({color:h})));
  const _D={}; const dripM=h=>_D[h]||(_D[h]=SHARED(new THREE.MeshPhongMaterial({color:h,transparent:true,opacity:0.7,shininess:90,specular:0xffffff})));
  const EYEG=new THREE.SphereGeometry(1,12,10);
  const _HALO={}; function haloMat(h){ if(_HALO[h]) return _HALO[h]; const cv=document.createElement('canvas'); cv.width=cv.height=32; const x=cv.getContext('2d'), gr=x.createRadialGradient(16,16,0,16,16,16), col=new THREE.Color(h);
    gr.addColorStop(0,`rgba(${col.r*255|0},${col.g*255|0},${col.b*255|0},0.9)`); gr.addColorStop(1,'rgba(0,0,0,0)'); x.fillStyle=gr; x.fillRect(0,0,32,32);
    return _HALO[h]=SHARED(new THREE.SpriteMaterial({map:new THREE.CanvasTexture(cv),transparent:true,depthWrite:false,blending:THREE.AdditiveBlending,opacity:0.55})); }
  const AURA=SHARED(new THREE.MeshBasicMaterial({color:0x7a2ad0,transparent:true,opacity:0.32,depthWrite:false,blending:THREE.AdditiveBlending}));
  const ready=()=>typeof DEMON2_DATA!=='undefined'&&!!DEMON2_DATA&&!(typeof LOOK2!=='undefined'&&!LOOK2);

  // ── V329: how each one moves. Every frame the bones go back to rest and the pose of the moment is laid over it, from what
  //  the fight says it is doing (foe d: lunge 1 wind-up / 2 the blow / 3 open, hurt, stag, down, asleep, dying) and how fast
  //  it is going. Procedural, not baked clips: the wind-up follows the fight's own count, so what you read is exactly when it
  //  comes. ──
  const cl=(v,a,b)=>Math.max(a,Math.min(b,v)), sm=u=>u*u*(3-2*u), E=new THREE.Euler(), QQ=new THREE.Quaternion();
  function ANIM(kind,g,rig,by,eyeG,drips){
    const B=Object.values(by); B.forEach(b=>{ b.userData.q0=b.quaternion.clone(); b.userData.p0=b.position.clone(); b.userData.s0=b.scale.clone(); });
    let t=Math.random()*10, ph=Math.random()*6, sp=0, lx=null, lz=null, blink=2+Math.random()*3, bl=0, look=0, hurtT=0, lastHurt=0, dieU=0, strikeT=0, lastL=0, hopY=0;
    const R=(n,x,y,z)=>{ const b=by[n]; if(!b) return; E.set(x||0,y||0,z||0); QQ.setFromEuler(E); b.quaternion.multiply(QQ); };
    const P=(n,x,y,z)=>{ const b=by[n]; if(b) b.position.add(new THREE.Vector3(x||0,y||0,z||0)); };
    const S=(n,k,ky)=>{ const b=by[n]; if(b) b.scale.set(b.userData.s0.x*k,b.userData.s0.y*(ky==null?k:ky),b.userData.s0.z*k); };
    const LR=(f)=>{ f('_L',1); f('_R',-1); };
    return (dt,mode,k,d)=>{ dt=Math.min(0.1,dt||0.016); t+=dt; d=d||{};
      B.forEach(b=>{ b.quaternion.copy(b.userData.q0); b.position.copy(b.userData.p0); b.scale.copy(b.userData.s0); }); rig.rotation.set(0,0,0); rig.position.set(0,0,0);
      // how fast it is really going
      const gx=g.position.x, gz=g.position.z; if(lx!==null&&dt>0){ const v=Math.hypot(gx-lx,gz-lz)/dt; sp+=(Math.min(6,v)-sp)*Math.min(1,dt*8); } lx=gx; lz=gz;
      const moving=sp>0.15||mode==='walk', run=cl((sp-1.3)/1.2,0,1), wk=cl(sp/0.6,0,1)*(moving?1:0);
      ph+=dt*(2.2+sp*3.2)*(kind==='brute'?0.7:kind==='spit'?0.75:1);
      const s1=Math.sin(ph), c1=Math.cos(ph);
      // what the fight says
      const dying=d.alive===false, tell=d.lunge===1, blow=d.lunge===2, open=d.lunge===3, down=(d.down||0)>0||d.asleep, stag=(d.stag||0)>0;
      const wu=tell?sm(cl(1-(d.lt||0)/Math.max(1,d.lt0||18),0,1)):0;
      if(blow&&lastL!==2) strikeT=0; lastL=d.lunge||0; if(blow) strikeT+=dt; const su=cl(strikeT/0.28,0,1);
      if((d.hurt||0)>lastHurt) hurtT=0.32; lastHurt=d.hurt||0; hurtT=Math.max(0,hurtT-dt); const hu=hurtT>0?Math.sin(hurtT/0.32*Math.PI):0;
      if(dying) dieU=Math.min(1,dieU+dt*3.2); else dieU=0;
      const br=Math.sin(t*(kind==='brute'?1.6:2.4));   // breath
      // where you are, to look at
      let la=0; if(typeof ENGINE!=='undefined'&&ENGINE.P){ la=Math.atan2(ENGINE.P.x-gx,ENGINE.P.z-gz)-g.rotation.y; la=Math.atan2(Math.sin(la),Math.cos(la)); } look+=(cl(la,-0.7,0.7)-look)*Math.min(1,dt*5);
      const calm=!tell&&!blow&&!down&&!dying&&!stag;
      if(kind==='pounce'){   // ── the Hound: trot to gallop; crouch, spring ──
        const A=0.5*wk*(1-run)+0.85*run;
        if(run>0.05){ const g1=Math.sin(ph*1.3), g2=Math.sin(ph*1.3+0.9); LR((s,sd)=>{ R('fu'+s,-A*g1); R('fl'+s,0.6*Math.max(0,g1)*run); R('hu'+s,A*g2); R('hl'+s,-0.5*Math.max(0,-g2)); }); R('spine',0.18*g1*run); R('chest',-0.12*g1*run); P('hips',0,0.03*Math.abs(g1)*run,0); }
        else { LR((s,sd)=>{ const q=sd>0?s1:-s1; R('fu'+s,-A*q); R('fl'+s,0.5*Math.max(0,q)*wk); R('hu'+s,A*q); R('hl'+s,-0.4*Math.max(0,-q)*wk); }); P('hips',0,0.015*Math.abs(c1)*wk,0); }
        R('tail1',0.15+0.1*Math.sin(t*2),Math.sin(t*(moving?6:2.5))*0.35); R('tail2',0,Math.sin(t*(moving?6:2.5)-0.8)*0.4); R('tail3',0,Math.sin(t*(moving?6:2.5)-1.6)*0.45);
        if(calm){ R('neck',0.05*s1*wk,look*0.4); R('head',0.04*Math.sin(t*1.7),look*0.6); R('jaw',0.12+0.08*Math.sin(t*9)); S('chest',1+0.025*br); }   // panting
        if(tell){ P('hips',0,-0.09*wu,0); P('chest',0,-0.06*wu,0); LR(s=>{ R('fu'+s,-0.35*wu); R('fl'+s,0.75*wu); R('hu'+s,0.55*wu); R('hl'+s,-0.9*wu); }); R('head',0.25*wu,look*0.5); R('neck',0.15*wu); R('jaw',0.35*wu); R('tail1',0.4*wu); }
        if(blow){ const e=1-Math.abs(su*2-1)*0.4; LR(s=>{ R('fu'+s,-1.1*e); R('fl'+s,-0.2*e); R('hu'+s,0.95*e); R('hl'+s,0.4*e); }); R('spine',-0.15*e); R('head',-0.25*e); R('jaw',0.7*e); P('hips',0,0.06*e,0); }
        if(open){ R('jaw',0.25+0.15*Math.sin(t*14)); R('head',0.15); }
      }
      else if(kind==='claw'){   // ── the Raker: a stooped lope, arms swinging; rear up, rake ──
        const A=(0.45+0.25*run)*wk;
        LR((s,sd)=>{ const q=sd>0?s1:-s1; R('th'+s,-A*q); R('kn'+s,0.7*Math.max(0,-q)*wk+0.1); R('an'+s,-0.2*Math.max(0,q)*wk); R('sh'+s,A*0.8*q,0,sd*0.06); R('el'+s,-0.25-0.2*Math.max(0,q)*wk); R('wr'+s,0.1*Math.sin(t*3+sd)); });
        P('hips',0,0.02*Math.abs(c1)*wk,0); R('hips',0,0.08*s1*wk,0.06*s1*wk); R('spine',0.12+0.06*run,0,0); R('chest',0.04*br,-0.06*s1*wk);
        R('tail1',0,0.2*Math.sin(t*2)); R('tail2',0,0.25*Math.sin(t*2-0.7));
        if(calm){ R('neck',0,look*0.35,0.06*Math.sin(t*1.3)); R('head',0.05*Math.sin(t*0.9),look*0.55,0.12*Math.sin(t*1.3)); R('jaw',0.08+0.05*Math.sin(t*2)); }
        if(tell){ R('spine',-0.35*wu); R('chest',-0.25*wu); LR((s,sd)=>{ R('sh'+s,-2.3*wu,0,sd*0.35*wu); R('el'+s,-0.7*wu); R('wr'+s,-0.4*wu); }); R('head',-0.25*wu,look*0.4); R('jaw',0.5*wu); P('hips',0,0.04*wu,0); }
        if(blow){ const a=sm(cl(su*1.6,0,1)), b2=sm(cl(su*1.6-0.6,0,1)); R('spine',0.35*a); R('chest',0.2*a,0.4*(a-b2)); R('sh_L',-2.3+2.6*a,0,0.35-0.6*a); R('sh_R',-2.3+2.6*b2,0,-0.35+0.6*b2); R('el_L',-0.7+0.5*a); R('el_R',-0.7+0.5*b2); R('jaw',0.6); R('head',0.2*a); }
        if(open){ R('spine',0.3); LR(s=>{ R('sh'+s,0.2); R('el'+s,-0.2); }); R('jaw',0.3+0.1*Math.sin(t*10)); }
      }
      else if(kind==='brute'){   // ── the Ogre: a heavy lumber, the belly heaving; fists overhead, the slam ──
        const A=0.38*wk;
        LR((s,sd)=>{ const q=sd>0?s1:-s1; R('th'+s,-A*q); R('kn'+s,0.5*Math.max(0,-q)*wk); R('sh'+s,0.3*q*wk,0,sd*0.05); R('el'+s,-0.25-0.15*Math.max(0,-q)*wk); });
        rig.rotation.z=0.07*s1*wk; P('hips',0,0.03*Math.abs(c1)*wk,0); R('chest',0,-0.1*s1*wk,0);
        S('spine',1+0.035*br,1+0.02*br);
        if(calm){ R('head',0.05*Math.sin(t*0.7),look*0.6+(Math.sin(t*0.37)>0.93?0.25*Math.sin(t*14):0)); R('jaw',0.06+0.04*br); }
        if(tell){ LR((s,sd)=>{ R('sh'+s,-2.7*wu,0,sd*0.25*wu); R('el'+s,-0.9*wu); }); R('spine',-0.25*wu); R('chest',-0.2*wu); R('head',-0.3*wu); R('jaw',0.4*wu); P('hips',0,0.03*wu,0); }
        if(blow){ const a=sm(cl(su*2.2,0,1)); LR((s,sd)=>{ R('sh'+s,-2.7+2.6*a,0,sd*0.25*(1-a)); R('el'+s,-0.9+0.8*a); R('th'+s,-0.45*a); R('kn'+s,0.8*a); }); R('spine',-0.25+0.75*a); R('chest',-0.2+0.35*a); R('head',-0.3+0.6*a); R('jaw',0.5); P('hips',0,-0.12*a,0); }
        if(open){ R('spine',0.4); R('chest',0.15); LR(s=>{ R('sh'+s,0.1); R('th'+s,-0.35); R('kn'+s,0.7); }); P('hips',0,-0.1,0); R('head',0.15,0.15*Math.sin(t*3)); R('jaw',0.25+0.15*br); }
      }
      else {   // ── the Gorger: it hops; sucks in, spits ──
        let air=0; if(moving&&calm){ const hp=(ph*0.55)%1, a=hp<0.62?Math.sin(hp/0.62*Math.PI):0; air=a; hopY=0.2*a*(0.6+0.4*run); } else hopY*=Math.max(0,1-dt*10);
        const land=moving&&calm?Math.max(0,1-((ph*0.55)%1-0.62)/0.12)*(((ph*0.55)%1)>=0.62?1:0):0;
        rig.position.y=hopY;
        LR((s,sd)=>{ R('th'+s,0.9*air,0,0); R('kn'+s,-0.7*air); R('an'+s,0.6*air); R('ft'+s,0.5*air); R('sh'+s,-0.5*air); R('el'+s,0.3*air); });
        R('chest',-0.2*air); R('tail1',-0.35*air+0.1*Math.sin(t*1.5),0.15*Math.sin(t*1.2)); R('tail2',-0.2*air,0.2*Math.sin(t*1.2-0.6)); R('tail3',0,0.25*Math.sin(t*1.2-1.2));
        S('body',1+0.1*land-0.03*air,1-0.14*land+0.06*air);
        const sac=0.5+0.5*Math.sin(t*3.2); S('sac',1+0.22*sac);
        if(calm){ R('head',0.05*Math.sin(t*1.1),look*0.5); R('jaw',0.04*sac); }
        if(tell){ S('sac',1+0.75*wu); R('head',-0.3*wu,look*0.4); R('chest',-0.2*wu); LR(s=>{ R('th'+s,-0.15*wu); R('kn'+s,0.2*wu); }); S('body',1+0.06*wu,1+0.05*wu); }
        if(blow){ const a=sm(cl(su*2,0,1)); S('sac',1.75-0.95*a); R('head',-0.3+0.55*a); R('chest',-0.2+0.35*a); R('jaw',0.75*a); P('chest',0,0,0.06*a); }
        if(open){ S('sac',0.85); R('jaw',0.3+0.1*Math.sin(t*8)); S('body',1.04,0.94); }
        if(hu>0) S('body',1+0.12*hu,1-0.22*hu);
      }
      // struck: a flinch away, eyes shut
      if(hu>0&&!down&&!dying){ const sd=(Math.floor(t*3)%2?1:-1); R(by.spine?'spine':'body',-0.25*hu,0.2*sd*hu); if(by.head) R('head',-0.3*hu,0.3*sd*hu); if(by.jaw) R('jaw',0.4*hu); }
      // reeling: the whole of it sways, the head shakes
      if(stag&&!down&&!dying){ rig.rotation.z+=0.12*Math.sin(t*7); rig.rotation.x+=-0.08+0.05*Math.sin(t*5); if(by.head) R('head',0.2,0.35*Math.sin(t*11)); if(by.jaw) R('jaw',0.3); }
      // knocked down, asleep, or dying: over onto its side (the Ogre topples back like a felled tree)
      const lay=down?1:sm(dieU);
      if(lay>0){ const H=kind==='brute'?0.5:kind==='claw'?0.25:0.22;
        if(kind==='brute'){ rig.rotation.x=-1.45*lay; rig.position.y+=0.08*lay; }
        else { rig.rotation.z=1.45*lay; rig.position.y+=H*lay; }
        B.forEach(b=>{ if(/^(fu|fl|hu|hl|sh|el|th|kn)_/.test(b.name)) R(b.name,0.25*lay*Math.sin(b.id),0,0); }); if(by.jaw) R('jaw',0.35*lay); if(by.head) R('head',0.3*lay);
        if(d.asleep) S(by.spine?'spine':'body',1+0.03*br); }
      // eyes blink now and then; shut while down or dead
      blink-=dt; if(blink<0){ bl=0.12; blink=2.5+Math.random()*4; } bl=Math.max(0,bl-dt); const ey=(down||dying||hu>0.5)?0.08:bl>0?0.1:1; eyeG.forEach(e=>e.scale.y=ey);
      // drool swings with it
      drips.forEach((dr,i)=>{ dr.rotation.x=0.25*Math.sin(t*3+i)*0.4+(moving?-0.3*cl(sp/2,0,1):0); dr.rotation.z=0.15*Math.sin(t*2.3+i); dr.scale.y=1+0.15*Math.sin(t*1.7+i); });
    }; }
  function make(kind,level,o){ o=o||{}; if(!ready()) return null; kind=KINDS.includes(kind)?kind:KINDS[(kind|0)%4]; const D=DEMON2_DATA[kind]; if(!D) return null;
    const NF=o.night==null?-1:o.night%4, g=new THREE.Group();
    const toon=typeof BOSSART!=='undefined'&&BOSSART.toonMap;
    const bodyM=toon?new THREE.MeshToonMaterial({vertexColors:true,skinning:true,gradientMap:BOSSART.toonMap()}):new THREE.MeshLambertMaterial({vertexColors:true,skinning:true});
    if(NF>=0) bodyM.color.setHex(0xb888e0); else if(o.tint) bodyM.color.set(o.tint).lerp(new THREE.Color(0xffffff),0.45);
    // the skeleton, at rest where the sculpt was made
    const bones=[], by={}; D.bones.forEach(([n,p,at])=>{ const b=new THREE.Bone(); b.name=n; const par=p?by[p]:null; if(par){ const pp=D.bones.find(q=>q[0]===p)[2]; b.position.set(at[0]-pp[0],at[1]-pp[1],at[2]-pp[2]); par.add(b); } else b.position.set(at[0],at[1],at[2]); by[n]=b; bones.push(b); });
    const rig=new THREE.Group(); g.add(rig); bones.filter(b=>!b.parent).forEach(b=>rig.add(b));
    const mesh=new THREE.SkinnedMesh(geo(D,kind),bodyM); mesh.castShadow=true; mesh.frustumCulled=false; rig.add(mesh);
    rig.updateMatrixWorld(true); mesh.bind(new THREE.Skeleton(bones),new THREE.Matrix4());
    // a thing fixed to a bone at a point given in the sculpt's own (rest) space
    const at=(bn,obj,p)=>{ const b=by[bn]||bones[0]; const w=new THREE.Vector3(p[0],p[1],p[2]); b.updateMatrixWorld(true); obj.position.copy(b.worldToLocal(w.applyMatrix4(rig.matrixWorld))); b.add(obj); return obj; };
    const EYE=NF>=0?0xffd05a:EYEC[kind], halo=haloMat(EYE), eyes=D.eyes.map(e=>e.slice());
    const hb=by.head?'head':bones[0].name, H=D.head;
    if(NF===0) eyes.push([H[0],H[1]+0.09,H[2]+0.06,0.024,hb]);
    if(NF===3) for(let i=0;i<8;i++){ const a=i*2.4, r=0.03+0.07*Math.sqrt(i/8); eyes.push([H[0]+Math.sin(a)*r,H[1]+0.02+Math.cos(a)*r*0.9,H[2]+0.1,0.011+((i*7)%3)*0.005,hb]); }
    // V329b: eyes with a slit pupil and a glint, under the brow
    const eyeG=[]; eyes.forEach(([x,y,z,r,bn])=>{ const e=new THREE.Group(); at(bn||hb,e,[x,y,z]); eyeG.push(e);
      const sc=new THREE.Mesh(EYEG,glow(EYE)); sc.scale.setScalar(r*0.95); e.add(sc);
      const pu=new THREE.Mesh(EYEG,glow(0x0a0206)); pu.scale.set(r*0.26,r*0.8,r*0.3); pu.position.z=r*0.72; e.add(pu);
      const gl=new THREE.Mesh(EYEG,glow(0xffffff)); gl.scale.setScalar(r*0.16); gl.position.set(r*0.32,r*0.36,r*0.8); e.add(gl);
      const hs=new THREE.Sprite(halo); hs.scale.setScalar(r*6); hs.position.z=r*0.5; e.add(hs); });
    // drool and drips: a strand from the mouth and a drop at its end (slime and embers glow)
    const drips=[]; (D.drips||[]).forEach(([x,y,z,len,h,bn,lit])=>{ const d=new THREE.Group(); at(bn||hb,d,[x,y,z]);
      const m=lit?glow(h):dripM(h), L=Math.max(0.01,len);
      if(len>0){ const st=new THREE.Mesh(new THREE.CylinderGeometry(0.004,0.007,L,5),m); st.position.y=-L/2; d.add(st); }
      const dr=new THREE.Mesh(EYEG,m); dr.scale.set(0.014,0.02,0.014); dr.position.y=-L; d.add(dr); drips.push(d); });
    (D.glows||[]).forEach(([x,y,z,r,h,bn])=>{ const e=new THREE.Mesh(new THREE.SphereGeometry(r,8,6),glow(h)); at(bn||hb,e,[x,y,z]); });
    const V=new THREE.Vector3(), UP=new THREE.Vector3(0,1,0);
    (D.veins||[]).forEach(([a,b,r,h,bn])=>{ V.set(b[0]-a[0],b[1]-a[1],b[2]-a[2]); const len=V.length(), m=new THREE.Mesh(new THREE.CylinderGeometry(r,r*0.7,len,5),glow(h)); m.quaternion.setFromUnitVectors(UP,V.normalize()); at(bn||bones[0].name,m,[(a[0]+b[0])/2,(a[1]+b[1])/2,(a[2]+b[2])/2]); });
    if(NF===2) for(let i=0;i<8;i++){ const a=i*2.1, e=new THREE.Mesh(new THREE.SphereGeometry(0.02+(i%3)*0.008,6,4),glow(0x9ac83a)); at(bones[1]?bones[1].name:bones[0].name,e,[Math.sin(a)*0.18,H[1]*0.6+((i*37)%10)/50,Math.cos(a)*0.14]); }
    if(NF>=0){ const au=new THREE.Mesh(new THREE.CircleGeometry(0.75,28),AURA); au.rotation.x=-Math.PI/2; au.position.y=0.03; au.renderOrder=2; g.add(au); }
    const wingM=new THREE.MeshPhongMaterial({color:NF>=0?0x3a1450:kind==='claw'?0x4a1820:0x1e3a40,side:THREE.DoubleSide,shininess:4});
    if(D.wings){ const W2=D.wings; [-1,1].forEach(sd=>{ const w=new THREE.Group(); at(W2.bone||'chest',w,[sd*0.14,W2.y,W2.z]); g['w'+sd]=w;
      const sh=new THREE.Shape(); sh.moveTo(0,0); sh.lineTo(0.62,0.32); sh.lineTo(0.6,0.0);
      if(W2.ragged){ sh.lineTo(0.5,-0.1); sh.lineTo(0.47,-0.24); sh.lineTo(0.38,-0.12); sh.lineTo(0.3,-0.3); sh.lineTo(0.22,-0.14); sh.lineTo(0.08,-0.26); }
      else { sh.quadraticCurveTo(0.5,-0.06,0.45,-0.22); sh.quadraticCurveTo(0.33,-0.18,0.28,-0.34); sh.quadraticCurveTo(0.16,-0.22,0.04,-0.3); } sh.lineTo(0,0);
      const mem=new THREE.Mesh(new THREE.ShapeGeometry(sh),wingM); mem.scale.set(sd*W2.s,W2.s,1); mem.rotation.y=-sd*0.25; w.add(mem);
      [[0.62,0.32],[0.45,-0.22],[0.28,-0.34]].forEach(([x,y])=>{ const Ln=Math.hypot(x,y)*W2.s, b=new THREE.Mesh(new THREE.CylinderGeometry(0.012,0.02,Ln,4),wingM); b.position.set(sd*x*W2.s/2,y*W2.s/2,0.005); b.rotation.z=-sd*(Math.PI/2-Math.atan2(y,x)); w.add(b); }); }); }
    const s=(0.9+Math.min(0.5,(level||1)*0.012))*(NF>=0?1.25:1)*(kind==='brute'?1.12:kind==='pounce'?1.05:1); g.scale.setScalar(s*(o.boss?1.5:1));
    g.traverse(m=>{ if(m.isMesh) m.castShadow=true; }); g.userData.mats=[bodyM,wingM]; g.userData.kind=kind; g.userData.rigged=true; g.userData.bones=by; g.userData.drips=drips; g.userData.rig=rig;
    // rest turns, kept so a pose is always laid over rest
    bones.forEach(b=>{ b.userData.q0=b.quaternion.clone(); b.userData.p0=b.position.clone(); });
    g.pose=(fn)=>{ bones.forEach(b=>{ b.quaternion.copy(b.userData.q0); b.position.copy(b.userData.p0); }); if(fn) fn(by); };
    mesh.userData.inked=true;
    g.animate=ANIM(kind,g,rig,by,eyeG,drips);
    return g; }
  return {make,KINDS,ready};
})();
