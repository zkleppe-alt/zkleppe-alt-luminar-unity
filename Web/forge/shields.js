// His shields: the kite he's always carried, a small round one and a tower. Face toward +z, the grip at the middle. a, b: his cloth's colours;
// t: what its rim and boss are made of (forge/rules.js TIER: 0 wood, 1 rusty, 2 iron, 3 steel, 4 light stone); 3 with gold is the knight's own.
(function (root) {
  "use strict";
  // his shield: parry (s: how soon before the blow he must raise it), block (what still gets through), red (and of a blow that can't be blocked), move (how fast
  // he goes behind it), run (and with it at his side). A shield's a trade, not a better or a worse one
  var KINDS = [
    { id: "kite", name: "Kite shield", units: 3, parry: 0.20, block: 0.10, red: 0.5, move: 0.55, run: 1, note: "The knight's own. Good at everything." },
    { id: "round", name: "Round shield", units: 2, parry: 0.29, block: 0.26, red: 0.75, move: 0.85, run: 1.05, note: "Small and quick. Much easier to parry with, and you hardly slow down, but more gets past it." },
    { id: "tower", name: "Tower shield", units: 5, parry: 0.12, block: 0.02, red: 0.22, move: 0.36, run: 0.90, stand: 1, note: "A wall. Almost nothing gets through, and even a red blow only costs you a little. But it's slow, and hard to parry with." }];
  // its metal: a little less gets through a better one (against steel)
  var METAL = [1.6, 1.3, 1.1, 1, 0.85]; function through(i, t) { return KINDS[i].block * METAL[t]; }
  var HV, PI = Math.PI, sin = Math.sin, cos = Math.cos, RIM = ["#8a6238", "#8a5a3c", "#7c8088", "#c4ccd6", "#cfeaff"], BOSS = ["#6e4a28", "#74482e", "#5e626a", "#e4e8ee", "#f4fbff"], two = null;
  function face(P, C, pt, col, nu, nv) { var c = new THREE.Color(); for (var i = 0; i < nu; i++) for (var j = 0; j < nv; j++) { var q = [[i, j], [i + 1, j], [i + 1, j + 1], [i, j], [i + 1, j + 1], [i, j + 1]]; c.set(col((i + 0.5) / nu * 2 - 1, (j + 0.5) / nv * 2 - 1)); q.forEach(function (k) { var p = pt(k[0] / nu * 2 - 1, k[1] / nv * 2 - 1); P.push(p[0], p[1], p[2]); C.push(c.r, c.g, c.b); }); } }
  function make(id, a, b, t) {
    HV = window.HV; t = t === undefined ? 3 : t; if (id === "kite" && t === 3) return window.JV.shield(a, b); var P = [], C = [], L = [], rim = RIM[t], i;
    if (id === "round") { var r = 0.29; face(P, C, function (u, v) { var a1 = u * PI, d = (v + 1) / 2 * r; return [sin(a1) * d, cos(a1) * d, 0.10 * (1 - d * d / r / r)]; }, function (u, v) { return v > 0.76 ? rim : Math.floor((u + 1) * 4) % 2 ? a : b; }, 32, 8); L.push([new THREE.TorusGeometry(r, 0.016, 6, 26), rim, [0, 0, 0]], [HV.sph(12, 8), BOSS[t], [0, 0, 0.09], 0, [0.09, 0.09, 0.07]]); for (i = 0; i < 8; i++) L.push([HV.sph(6, 4), BOSS[t], [sin(i * PI / 4) * 0.255, cos(i * PI / 4) * 0.255, 0.03], 0, [0.016, 0.016, 0.014]]); }
    else if (id === "tower") { var W = 0.36, H = 0.62; face(P, C, function (u, v) { return [u * W, v * H, 0.13 * (1 - u * u)]; }, function (u, v) { return Math.abs(u) > 0.87 || Math.abs(v) > 0.93 ? rim : Math.abs(u) < 0.16 || Math.abs(v - 0.25) < 0.10 ? b : a; }, 16, 28); [-1, 1].forEach(function (s) { L.push([new THREE.BoxGeometry(0.025, H * 2, 0.03), rim, [s * W, 0, 0]]); }); [0.5, -0.5].forEach(function (v) { for (var k = 0; k < 6; k++) { var u = (k + 0.5) / 3 - 1; L.push([new THREE.BoxGeometry(W / 3 * 1.03, 0.045, 0.02), rim, [u * W, v * H, 0.13 * (1 - u * u) + 0.008], [0, 2 * 0.13 / W * u * 0.9, 0]]); } }); L.push([HV.sph(12, 8), BOSS[t], [0, 0.155, 0.13], 0, [0.085, 0.085, 0.06]]); }
    else { var hw = function (v) { return v > -0.1 ? 0.33 : 0.33 * Math.pow(Math.max(0, 1 - Math.pow((-0.1 - v) / 0.9, 1.7)), 0.8); }; face(P, C, function (u, v) { return [u * hw(v), v * 0.42, 0.07 * (1 - u * u)]; }, function (u, v) { return Math.max(Math.abs(u), Math.abs(v)) > 0.88 ? rim : Math.abs(u) < 0.17 || Math.abs(v - 0.2) < 0.15 ? b : a; }, 12, 12); L.push([HV.sph(12, 8), BOSS[t], [0, 0, 0.075], 0, [0.12, 0.12, 0.05]]); }
    var g = new THREE.BufferGeometry(); g.setAttribute("position", new THREE.Float32BufferAttribute(P, 3)); g.setAttribute("color", new THREE.Float32BufferAttribute(C, 3)); g.computeVertexNormals(); two = two || new THREE.MeshLambertMaterial({ vertexColors: true, side: THREE.DoubleSide }); var G = new THREE.Group(); G.add(new THREE.Mesh(g, two), new THREE.Mesh(HV.glue(L), HV.mat)); return G;
  }
  root.SHIELDS = { KINDS: KINDS, through: through, make: make }; if (typeof module !== "undefined") module.exports = root.SHIELDS;
})(typeof window !== "undefined" ? window : global);
