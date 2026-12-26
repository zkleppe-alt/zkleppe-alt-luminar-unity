// The painted suits (wraps.js) worn in the games. Whoever has on the Luminar Knight's armor in its own blue, or the Armor of God, wears the one made from its paintings;
// anything else he has forged stays as it was. He keeps on what he has until the new one has come down, so no game waits for it.
//   where a game dresses him through ARMOUR.wear there is nothing to do.   DRESS.me(man, dyed) and DRESS.tick(man, T, dt): for the games that never did (dyed: he rides in other colours)
//   DRESS.night(k): how much light falls on him (1 day)      window.TALL9: stand him in the longer proportions of the paintings
(function () {
  "use strict"; var A = window.ARMOUR, W = window.WRAPS, old = A.wear;
  function which(q) { var k = q && q.key || q; return k === "azure" || k === "glory" ? k : null; } function tall(man, k) { if (window.TALL9 && window.SOFT && man.hip) window.SOFT.tall(man, k); }
  function on(man, k) { tall(man, 1.17); W.BY[k].build = 1; var s = W.wear(man, W.BY[k]); if (k === "glory") { s.s.god = 1; if (A.wings) A.wings(man); } return s; }
  A.wear = function (man, q, a, b) { if (q && q.wrap) return old(man, q, a, b); var k = a ? null : which(q); man.want9 = k; if (k && W.ready(k)) return on(man, k); tall(man, 1); var s = old(man, q, a, b); if (k) W.load(k, function (ok) { if (ok && man.want9 === k) on(man, k); }); return s; };
  function chosen() { try { var o = (JSON.parse(localStorage.getItem("luminar.suits") || "null") || {}).on; return !o ? "azure" : o.god ? "glory" : o.h === 1 && o.b === 2 && o.c === 3 ? "azure" : null; } catch (e) { return "azure"; } }
  function off(man) { var s = man.skin, u = s && s.userData; if (!man.suit) return; A.strip(man); tall(man, 1); man.g.setIndex(new THREE.BufferAttribute(new Uint16Array(man.whole), 1)); if (u.round) { man.g.attributes.normal.array.set(u.round); man.g.attributes.normal.needsUpdate = true; u.round = null; } if (u.own) { s.material = u.own; u.own = null; } }
  function me(man, dyed) { var k = chosen(); if (k === "azure" && dyed) k = null; man.want9 = k; if (!k) return off(man); if (W.ready(k)) return on(man, k); W.load(k, function (ok) { if (ok && man.want9 === k) on(man, k); }); }
  window.DRESS = { me: me, tick: function (man, T, dt) { if (man.suit) A.tick(man, T, dt, 0); }, night: function (k) { W.LIGHT.setRGB(k, k, Math.min(1, k * 1.08)); } };
})();
