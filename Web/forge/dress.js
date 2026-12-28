// The painted suits (wraps.js) worn in the games. Whoever has on the Luminar Knight's armor in its own blue, or the Armor of God, wears the one made from its paintings;
// anything else he has forged stays as it was. He keeps on what he has until the new one has come down, so no game waits for it.
//   where a game dresses him through ARMOUR.wear there is nothing to do.   DRESS.me(man, dyed) and DRESS.tick(man, T, dt): for the games that never did (dyed: he rides in other colours)
//   DRESS.night(k): how much light falls on him (1 day)      window.TALL9: stand him in the longer proportions of the paintings
(function () {
  "use strict"; var A = window.ARMOUR, W = window.WRAPS, old = A.wear;
  // Robby's and the owl's are worn when all three pieces were forged to their pattern
  var SETS = ["robby", "sable", "crimson", "forest", "argent", "gilt", "stormward", "fallen", "champion", "ranger", "deepwater", "gideon", "wyrm", "guardian", "winter"]; function same(h, b, c) { for (var i = 0; i < SETS.length; i++) { var p = A.BY[SETS[i]]; if (p && h && b && c && "" + p.h === "" + h && "" + p.b === "" + b && "" + p.c.slice(0, 4) === "" + c.slice(0, 4)) return SETS[i]; } return null; }
  function which(q) { var k = q && q.key || q; return k === "azure" || k === "glory" || SETS.indexOf(k) >= 0 ? k : q && q.h ? same(q.h, q.b, q.c) : null; } function tall(man, k) { if (window.TALL9 && window.SOFT && man.hip) window.SOFT.tall(man, k); }
  function on(man, k) { tall(man, 1.17); W.BY[k].build = 1; var s = W.wear(man, W.BY[k]); if (k === "glory") { s.s.god = 1; if (A.wings) A.wings(man); } return s; }
  A.wear = function (man, q, a, b) { if (q && q.wrap) return old(man, q, a, b); var k = a ? null : which(q); man.want9 = k; if (k && W.ready(k)) return on(man, k); tall(man, 1); var s = old(man, q, a, b); if (k) W.load(k, function (ok) { if (ok && man.want9 === k) on(man, k); }); return s; };
  function chosen() { try { var S = JSON.parse(localStorage.getItem("luminar.suits") || "null") || {}, o = S.on, d = function (k) { var p = (S[k] || []).filter(function (p) { return p.i === o[k]; })[0]; return p && p.d; }; return !o ? "azure" : o.god ? "glory" : o.h === 1 && o.b === 2 && o.c === 3 ? "azure" : same(d("h"), d("b"), d("c")); } catch (e) { return "azure"; } }
  function off(man) { var s = man.skin, u = s && s.userData; if (!man.suit) return; A.strip(man); tall(man, 1); man.g.setIndex(new THREE.BufferAttribute(new Uint16Array(man.whole), 1)); if (u.round) { man.g.attributes.normal.array.set(u.round); man.g.attributes.normal.needsUpdate = true; u.round = null; } if (u.own) { s.material = u.own; u.own = null; } }
  function me(man, dyed) { var k = chosen(); if (k === "azure" && dyed) k = null; man.want9 = k; if (!k) return off(man); if (W.ready(k)) return on(man, k); W.load(k, function (ok) { if (ok && man.want9 === k) on(man, k); }); }
  window.DRESS = { me: me, tick: function (man, T, dt) { if (man.suit) A.tick(man, T, dt, 0); }, night: function (k) { W.LIGHT.setRGB(k, k, Math.min(1, k * 1.08)); } };
})();
