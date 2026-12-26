// A painted meadow to stand him in: MEADOW(w, h, light) gives [the picture behind, the grass and flowers before his feet]. DAY, EVE, ASH: three lights
(()=>{
 const mk=(W,H)=>{const c=document.createElement('canvas');c.width=W;c.height=H;return c};
 window.MEADOW=(W,H,o)=>{ let s=o.seed||7; const R=()=>(s=(s*16807)%2147483647)/2147483647, rr=(a,b)=>a+(b-a)*R(); const c=mk(W,H),g=c.getContext('2d'),hz=H*(o.hz||.60);
  const G=g.createLinearGradient(0,0,0,hz);o.sky.forEach((q,i)=>G.addColorStop(i/(o.sky.length-1),q));g.fillStyle=G;g.fillRect(0,0,W,H);
  const puff=(x,y,r,col,a)=>{const q=g.createRadialGradient(x,y,r*.15,x,y,r);q.addColorStop(0,col+a+')');q.addColorStop(.62,col+a*.75+')');q.addColorStop(1,col+'0)');g.fillStyle=q;g.beginPath();g.arc(x,y,r,0,7);g.fill()};
  const cloud=(x,y,w,h)=>{for(let i=0;i<70;i++){const t=rr(-1,1),k=Math.sqrt(Math.max(0,1-t*t));puff(x+t*w,y+rr(0,h*.35),rr(.10,.22)*w*(.4+.6*k),o.shade,.30)}for(let i=0;i<110;i++){const t=rr(-1,1),k=Math.sqrt(Math.max(0,1-t*t));puff(x+t*w-w*.03,y-rr(0,1)*h*k,rr(.07,.19)*w*(.35+.65*k),o.light,.42)}};
  (o.clouds||[[.22,.34,.24,.13],[.80,.22,.30,.17],[.55,.50,.40,.07]]).forEach(q=>cloud(q[0]*W,q[1]*H,q[2]*W,q[3]*H));
  // hills, each nearer and greener
  o.hills.forEach((col,k)=>{const y0=hz-H*(.085-.030*k),A=H*(.050-.008*k),p=rr(0,9),f=1.3+k*.6;const Y=x=>y0-A*(Math.sin(x/W*f*3.1+p)+.45*Math.sin(x/W*f*7.7+p*2)+(k<2?.16*Math.sin(x/W*41+p):0));g.fillStyle=col;g.beginPath();g.moveTo(0,H);for(let x=0;x<=W;x+=4)g.lineTo(x,Y(x));g.lineTo(W,H);g.fill();
   if(k>=1)for(let i=0;i<46;i++){const x=rr(0,W),y=Y(x)+rr(2,H*.03),r=H*(.004+.004*k)*rr(.7,1.6);for(let j=0;j<5;j++){g.fillStyle=o.trees[(R()*o.trees.length)|0];g.globalAlpha=.55;g.beginPath();g.ellipse(x+rr(-r,r),y-rr(0,r*1.5),r,r*.85,0,0,7);g.fill()}g.globalAlpha=1}
   const m=g.createLinearGradient(0,y0-A*1.4,0,y0+H*.10);m.addColorStop(0,o.haze+'0)');m.addColorStop(1,o.haze+(.50-.12*k)+')');g.fillStyle=m;g.fillRect(0,y0-A*1.6,W,H*.2)});
  const q=g.createLinearGradient(0,hz,0,H);o.field.forEach((v,i)=>q.addColorStop(i/(o.field.length-1),v));g.fillStyle=q;g.beginPath();g.moveTo(0,H);for(let x=0;x<=W;x+=6)g.lineTo(x,hz+H*.02*Math.sin(x/W*3+1));g.lineTo(W,H);g.fill();
  for(let i=0;i<2600;i++){const t=Math.pow(R(),.7),y=hz+H*.02+t*(H*.42),x=rr(0,W),l=(.004+.030*t)*H;g.strokeStyle=o.blades[(R()*o.blades.length)|0];g.globalAlpha=.18+.22*R();g.lineWidth=1+t*2.2;g.beginPath();g.moveTo(x,y);g.quadraticCurveTo(x+l*.15,y-l*.6,x+l*rr(.1,.6),y-l);g.stroke()}
  const flower=(g,x,y,r)=>{const col=o.flowers[(R()*o.flowers.length)|0];g.fillStyle=col;for(let j=0;j<5;j++){const a=j*1.256+rr(0,1);g.beginPath();g.ellipse(x+Math.cos(a)*r*.62,y+Math.sin(a)*r*.36,r*.5,r*.30,a,0,7);g.fill()}g.fillStyle=o.heart;g.beginPath();g.arc(x,y,r*.24,0,7);g.fill()};
  g.globalAlpha=.85;for(let i=0;i<420;i++){const t=Math.pow(R(),1.1),y=hz+H*.03+t*H*.36;flower(g,rr(0,W),y,H*(.0015+.0085*t))}
  g.globalAlpha=1; const f=mk(W,H),h=f.getContext('2d'),fy=o.fy||.93;for(let i=0;i<900;i++){const x=rr(0,W),y=H*(fy+rr(.02,.16)),l=H*rr(.05,.12);h.strokeStyle=o.blades[(R()*o.blades.length)|0];h.globalAlpha=.75;h.lineWidth=rr(1.5,4);h.beginPath();h.moveTo(x,y);h.quadraticCurveTo(x+l*.08,y-l*.6,x+l*rr(.1,.5),y-l);h.stroke()}
  h.globalAlpha=.95;for(let i=0;i<85;i++)flower(h,rr(0,W),H*rr(fy-.025,1.01),H*rr(.008,.016));for(let i=0;i<16;i++){h.globalAlpha=.7;h.fillStyle=o.flowers[0];h.save();h.translate(rr(0,W),rr(.1,.9)*H);h.rotate(rr(0,6));h.beginPath();h.ellipse(0,0,H*.0045,H*.0022,0,0,7);h.fill();h.restore()}
  return [c,f]; };
 window.DAY={sky:['#8fb7d2','#b7d2dc','#e6ebdf'],light:'rgba(255,253,246,',shade:'rgba(190,202,216,',haze:'rgba(226,234,226,',hills:['#a9bfc6','#9db8ae','#93b092'],trees:['#7d9a83','#8aa687','#718f7c'],field:['#a5bd8a','#97b27a','#7f9d69'],blades:['#7f9f66','#a9c283','#6d8c5e','#c2d199'],flowers:['#fffdf4','#fffaf0','#f3e6b4','#e9d9e6'],heart:'#e6bf5a'};
 window.EVE={sky:['#8ea3c0','#d9c0b8','#f6dcae'],light:'rgba(255,240,214,',shade:'rgba(196,172,182,',haze:'rgba(250,226,190,',hills:['#a9a6b8','#ab9f9c','#a59c7e'],trees:['#8a8272','#97907a'],field:['#c9b37c','#b5a36c','#8f8757'],blades:['#a69a5e','#cdb97b','#8a8052','#e0cc92'],flowers:['#fff4dc','#ffe9c4','#f6d59a'],heart:'#d99a48'};
 window.ASH={sky:['#6f7484','#8f8b93','#c0b1a8'],light:'rgba(186,180,184,',shade:'rgba(112,112,126,',haze:'rgba(186,174,170,',hills:['#858692','#7d7a7c','#737065'],trees:['#5c5a58','#6a665e'],field:['#8b8672','#797560','#5f5c4c'],blades:['#77725a','#94907a','#5d5a48'],flowers:['#d9cfc4','#c7a49a'],heart:'#8a5a4a'};
})();
