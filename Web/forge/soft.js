// The soft painted look: quiet colours in two tones, metal drawn as bands of light, and a fine brown-grey line round everything. Lays over any man and his gear as they
// stand, and comes off again.   SOFT.on(scene, rider) after he's been dressed or armed; SOFT.off(scene); SOFT.tall(rider, k): longer in the leg (k), a shade less in the head
(function () {
  "use strict";
 const VS=(line)=>`#include <common>
 #include <skinning_pars_vertex>
 #include <color_pars_vertex>
 varying vec3 vN; varying vec3 vP; varying vec3 vW; uniform float uW; uniform float uB; 
 vec3 heroic(vec3 p){ if(uB<.5) return p; float a=abs(p.x),s=sign(p.x);
   float sh=smoothstep(.15,.24,a)*smoothstep(1.16,1.30,p.y)*(1.-smoothstep(1.80,1.95,p.y)); vec3 c=vec3(s*.20,1.40,0.); p=mix(p,c+(p-c)*vec3(1.04,1.02,1.02),sh);
   float w=exp(-pow((p.y-1.06)/.13,2.))*(1.-smoothstep(.17,.23,a)); p.x*=1.-.13*w; p.z*=1.-.10*w; float lg=smoothstep(.98,.80,p.y); p.x=mix(p.x,s*.100+(p.x-s*.100)*.88,lg); p.z*=mix(1.,.93,lg);
   float gl=smoothstep(.24,.12,p.y); return p; }
 void main(){
 #include <beginnormal_vertex>
 #include <skinbase_vertex>
 #include <skinnormal_vertex>
 #include <color_vertex>
 vec3 transformed=heroic(position);
 ${line?'transformed+=normalize(normal)*0.0;':''}
 #include <skinning_vertex>
 vec3 n=normalize(normalMatrix*objectNormal); vN=n;
 vec4 mv=modelViewMatrix*vec4(transformed,1.); vW=(modelMatrix*vec4(transformed,1.)).xyz; ${line?'mv.xyz+=n*uW*clamp(-mv.z/4.,.6,1.6); mv.z-=.002;':''} vP=mv.xyz; gl_Position=projectionMatrix*mv; }`;
 const FS=`#include <common>
 #include <color_pars_fragment>
 varying vec3 vN; varying vec3 vP; varying vec3 vW; uniform vec3 uC; uniform float uM; uniform float uD; uniform vec3 uL; uniform vec3 uRim;
 vec3 sat(vec3 c,float s){ float l=dot(c,vec3(.3,.59,.11)); return max(vec3(0.),mix(vec3(l),c,s)); }
 void main(){ vec3 c=uC;
 #ifdef USE_COLOR
 c*=vColor;
 #endif
 vec3 n=normalize(vN); vec3 v=normalize(-vP); if(uD>.5&&dot(n,v)<0.) n=-n; float d=dot(n,normalize(uL));
 float lit=smoothstep(-.06,.10,d), hi=smoothstep(.45,.95,d);
 c=sat(c,.70); c=mix(c,vec3(.80,.79,.76),.13); vec3 dark=c*vec3(.66,.67,.79); vec3 col=mix(dark,c*vec3(1.05,1.03,.98),lit); col=mix(col,min(vec3(1.),c*1.08+.05),hi*.6);
 if(uM>.5){ vec3 r=reflect(-v,n); float h=r.y*.85+.25*r.x; vec3 wh=min(vec3(1.,.995,.96),c*1.7+.06); vec3 lo=c*vec3(.66,.68,.79), mid=c*vec3(.88,.90,.97), up=min(vec3(1.),c*1.07+.045); col=mix(lo,mid,smoothstep(-.35,.10,h)); col=mix(col,up,smoothstep(.22,.42,h)*(.35+.65*lit)); float s=max(0.,dot(r,normalize(uL))); col=mix(col,wh,smoothstep(.93,.975,s)*.8); col=mix(col,c*vec3(.52,.53,.66),smoothstep(-.30,-.38,h)*(1.-smoothstep(-.62,-.70,h))*.8); }
 float f=1.-max(0.,dot(n,v)); col=mix(col,uRim,smoothstep(.62,.95,f)*smoothstep(0.,.5,n.y*.6+n.x*.6)*.45);
 float up2=smoothstep(.0,1.9,vW.y); col*=mix(vec3(.90,.92,.93),vec3(1.02,1.01,.99),up2);
 gl_FragColor=vec4(col,1.); }`;
 
  var INK = null, RIM = null, SUN = null, made = new Map();
  function paint(m, sk) { if (!m || m.isShaderMaterial || m.transparent || m.map || m.isMeshBasicMaterial || !m.isMaterial || m.isSpriteMaterial || m.isLineBasicMaterial) return m; var k = m.uuid + sk; if (made.has(k)) return made.get(k); var o = new THREE.ShaderMaterial({ vertexShader: VS(false), fragmentShader: FS, uniforms: { uC: { value: m.color.clone() }, uM: { value: m.envMap || (m.shininess || 0) > 45 ? 1 : 0 }, uD: { value: m.side === THREE.DoubleSide ? 1 : 0 }, uL: { value: SUN }, uRim: { value: RIM }, uW: { value: 0 }, uB: { value: 0 } }, skinning: sk, vertexColors: m.vertexColors, side: m.side, extensions: { derivatives: true } }); made.set(k, o); return o; }
  function on(scene, line) { INK = INK || new THREE.Color("#4a4048"); RIM = RIM || new THREE.Color("#fff4dc"); SUN = SUN || new THREE.Vector3(0.55, 0.75, 0.60); var add = []; scene.traverse(function (o) { if (!o.isMesh || o.userData.ink || o.userData.plain) return; var sk = !!o.isSkinnedMesh, a = Array.isArray(o.material), l = a ? o.material : [o.material], n = l.map(function (m) { return paint(m, sk); }); if (!n.some(function (m, i) { return m !== l[i]; })) return; o.userData.plain = o.material; o.material = a ? n : n[0]; if (o.geometry.attributes.normal && !o.userData.noink) add.push([o, sk]); });
    add.forEach(function (p) { var o = p[0], m = INKM[p[1]] = INKM[p[1]] || new THREE.ShaderMaterial({ vertexShader: VS(true), fragmentShader: "uniform vec3 uI; void main() { gl_FragColor = vec4(uI, 1.0); }", uniforms: { uI: { value: INK }, uW: { value: line || 0.0030 }, uB: { value: 0 } }, skinning: p[1], side: THREE.BackSide }), c; if (p[1]) { c = new THREE.SkinnedMesh(o.geometry, m); c.bindMode = o.bindMode; c.bind(o.skeleton, o.bindMatrix); } else c = new THREE.Mesh(o.geometry, m); c.frustumCulled = false; c.userData.ink = 1; o.add(c); if (p[1]) c.matrixAutoUpdate = true; }); }
  var INKM = {}; function off(scene) { var rid = []; scene.traverse(function (o) { if (o.userData.ink) rid.push(o); else if (o.userData.plain) { o.material = o.userData.plain; o.userData.plain = null; } }); rid.forEach(function (o) { o.parent.remove(o); }); }
  // the lift goes on his hips, not his root, so whatever moves him about needn't know
  function tall(man, k) { var J = man.J; if (man.hip0 === undefined) man.hip0 = man.hip.y; ["l", "r"].forEach(function (s) { var z = k > 1 ? 1.26 : 1; J["thigh_" + s].scale.set(1, k, z); J["foot_" + s].scale.set(1, 1 / k, (k > 1 ? 1.06 : 1) / z); /* z: his legs from front to back; the artist drew him from the front, and from the side they were sticks */ }); J.Head.scale.setScalar(k > 1 ? 0.91 : 1); man.hip.y = man.hip0 + 0.792 * (k - 1); }
  window.SOFT = { on: on, off: off, tall: tall };
})();
