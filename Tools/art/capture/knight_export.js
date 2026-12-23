async () => {
  const X=window.__KLK, K=X.ENGINE.K, r=K.rig, F=K.userData.b3, T=THREE;
  const piv=new Map(); const P=(o,n)=>{ if(o&&o.isObject3D) piv.set(o,n); };
  P(r.hips,'hips'); P(r.torso,'torso'); P(r.head,'head'); P(r.plume,'plume'); P(r.capeP,'capeP'); P(r.cape,'cape'); P(r.sh,'shield'); P(r.shM,'shieldMount');
  P(r.L.hip,'hipL'); P(r.L.knee,'kneeL'); P(r.R.hip,'hipR'); P(r.R.knee,'kneeR');
  P(r.AL.sh,'shL'); P(r.AL.el,'elL'); P(r.AL.hand,'handL'); P(r.AR.sh,'shR'); P(r.AR.el,'elR'); P(r.AR.hand,'handR');
  P(K._skF,'skirtF'); P(K._skB,'skirtB');
  const skip=[r.sword,r.sheathP,r.backP].filter(Boolean);
  // at rest: every joint unturned, the hips at their height; the body's bones follow the joints
  for(const [o] of piv) o.rotation.set(0,0,0);
  if(K.hipY!==undefined) r.hips.position.y=K.hipY;
  K.updateMatrixWorld(true); if(F&&F.sync) F.sync(); K.updateMatrixWorld(true);
  const Kinv=new T.Matrix4().copy(K.matrixWorld).invert();
  const b64=a=>{ const u=new Uint8Array(a.buffer,a.byteOffset,a.byteLength); let s=''; for(let i=0;i<u.length;i+=0x8000) s+=String.fromCharCode.apply(null,u.subarray(i,i+0x8000)); return btoa(s); };
  const bones=[], bix=new Map();
  const boneId=b=>{ if(bix.has(b.name)) return bix.get(b.name); const id=bones.length; bix.set(b.name,id); const m=new T.Matrix4().multiplyMatrices(Kinv,b.matrixWorld), p=new T.Vector3(), q=new T.Quaternion(), s=new T.Vector3(); m.decompose(p,q,s); bones.push({name:b.name,parent:b.parent&&b.parent.isBone?b.parent.name:null,p:p.toArray(),q:q.toArray(),s:s.toArray()}); return id; };
  const pivots={}; for(const [o,n] of piv){ const m=new T.Matrix4().multiplyMatrices(Kinv,o.matrixWorld), p=new T.Vector3(), q=new T.Quaternion(), s=new T.Vector3(); m.decompose(p,q,s); pivots[n]={p:p.toArray(),q:q.toArray(),s:s.toArray(),parent:o.parent&&piv.has(o.parent)?piv.get(o.parent):null}; }
  if(F&&F.body&&F.body.skeleton) F.body.skeleton.bones.forEach(b=>boneId(b)); const out=[]; const v=new T.Vector3(), nm=new T.Matrix3(); const texKeys=new Map(), textures={};
  K.traverse(m=>{ if(!m.isMesh) return; let vis=true, p=m; while(p){ if(!p.visible){ vis=false; break; } if(skip.includes(p)) { vis=false; break; } p=p.parent; } if(!vis) return;
    const mat=Array.isArray(m.material)?m.material[0]:m.material; if(!mat||mat.visible===false) return;
    const g=m.geometry, A=g.attributes.position, n=A.count, V=new Float32Array(n*3), N=new Float32Array(n*3);
    const rec={part:m.userData.part||'', seg:m.userData.seg||'', mtype:mat.type, col:mat.color?mat.color.getHex():0xffffff, side:mat.side, name:m.name||''};
    if(mat.emissive) rec.em=mat.emissive.getHex();
    if(m.isSkinnedMesh){ m.skeleton.update(); const M=new T.Matrix4().multiplyMatrices(Kinv,m.matrixWorld);
      for(let i=0;i<n;i++){ m.boneTransform(i,v); v.applyMatrix4(M); V[i*3]=v.x; V[i*3+1]=v.y; V[i*3+2]=v.z; }
      const SI=g.attributes.skinIndex, SW=g.attributes.skinWeight, BI=new Uint16Array(n*4), BW=new Float32Array(n*4); const map=m.skeleton.bones.map(boneId);
      for(let i=0;i<n;i++){ BI[i*4]=map[SI.getX(i)]; BI[i*4+1]=map[SI.getY(i)]; BI[i*4+2]=map[SI.getZ(i)]; BI[i*4+3]=map[SI.getW(i)]; BW[i*4]=SW.getX(i); BW[i*4+1]=SW.getY(i); BW[i*4+2]=SW.getZ(i); BW[i*4+3]=SW.getW(i); }
      rec.kind='skin'; rec.bi=b64(BI); rec.bw=b64(BW);
    } else {
      let q=m.parent; while(q&&!piv.has(q)) q=q.parent; const base=q||K; rec.kind='rigid'; rec.piv=q?piv.get(q):'root';
      const bi=new T.Matrix4().copy(base.matrixWorld).invert(), M=new T.Matrix4().multiplyMatrices(bi,m.matrixWorld); nm.getNormalMatrix(M);
      const Nn=g.attributes.normal;
      for(let i=0;i<n;i++){ v.fromBufferAttribute(A,i).applyMatrix4(M); V[i*3]=v.x; V[i*3+1]=v.y; V[i*3+2]=v.z; if(Nn){ v.fromBufferAttribute(Nn,i).applyMatrix3(nm).normalize(); N[i*3]=v.x; N[i*3+1]=v.y; N[i*3+2]=v.z; } }
      rec.n=b64(N);
    }
    rec.v=b64(V);
    const C=g.attributes.color; if(C){ const c=new Float32Array(n*3); for(let i=0;i<n;i++){ c[i*3]=C.getX(i); c[i*3+1]=C.getY(i); c[i*3+2]=C.getZ(i); } rec.c3=b64(c); rec.vc=!!mat.vertexColors; }
    if(mat.map&&g.attributes.uv){ const U=g.attributes.uv, uv=new Float32Array(n*2); for(let i=0;i<n;i++){ uv[i*2]=U.getX(i); uv[i*2+1]=U.getY(i); } rec.uv=b64(uv);
      const img=mat.map.image; let key=texKeys.get(img); if(!key){ key='tex'+texKeys.size; texKeys.set(img,key); try{ const cv=document.createElement('canvas'); cv.width=img.width; cv.height=img.height; cv.getContext('2d').drawImage(img,0,0); textures[key]=cv.toDataURL('image/png'); }catch(e){ textures[key]=null; } } rec.map=key; rec.flipY=mat.map.flipY; }
    let I; if(g.index){ I=new Uint32Array(g.index.count); for(let i=0;i<I.length;i++) I[i]=g.index.getX(i); } else { I=new Uint32Array(n); for(let i=0;i<n;i++) I[i]=i; }
    rec.i=b64(I); out.push(rec); });
  return {scale:K.scale.toArray(), hipY:K.hipY, pivots, bones, meshes:out, textures};
}
