// The knight standing, walking and running: the animator's own movements (gait_data.js, out of the Universal Animation Library by Tools/art/gait.py), blended by how fast he goes and fitted to his longer legs,
// with whichever foot is lower always on the ground. The same sums as LuminarGait.cs.   GAIT.pose(J, hip, v, dt, st) sets his joints; st: { ph: 0, t: 0 }, kept from frame to frame
(function () {
  "use strict"; var Q = THREE.Quaternion, V = THREE.Vector3, G = window.GAITS, NAME = { hips: "pelvis", spine: "spine_02", chest: "spine_03", head: "Head", arm_l: "upperarm_l", arm_r: "upperarm_r", fore_l: "lowerarm_l", fore_r: "lowerarm_r", thigh_l: "thigh_l", thigh_r: "thigh_r", shin_l: "calf_l", shin_r: "calf_r", foot_l: "foot_l", foot_r: "foot_r" }, KEYS = Object.keys(NAME), a = new Q(), b = new Q();
  function cl(x) { return Math.max(0, Math.min(1, x)); } function ss(x) { x = cl(x); return x * x * (3 - 2 * x); }
  function turn(c, k, ph, o) { var x = (ph - Math.floor(ph)) * c.n, i = Math.floor(x) % c.n, j = (i + 1) % c.n, t = c.turn[k]; a.fromArray(t, i * 4); b.fromArray(t, j * 4); return o.copy(a).slerp(b, x - Math.floor(x)); }
  function num(L, n, w, d, ph) { var x = (ph - Math.floor(ph)) * n, i = Math.floor(x) % n, j = (i + 1) % n, u = x - Math.floor(x); return L[i * w + d] * (1 - u) + L[j * w + d] * u; }
  // how much of each clip, and how far one cycle takes him: steps come quicker as he speeds up, but not in proportion
  function mix(v) { var f = v < 1.1 ? 0.55 + 0.2 * v / 1.1 : v < 3.6 ? 0.77 + 0.53 * (v - 1.1) / 2.5 : 1.30 + 0.16 * (v - 3.6) / 1.8; return { on: ss(v / 0.9), run: cl((v / f - 1.5) / 3.7), dash: cl((v - 4) / 1.8), f: f }; }
  var T = {}; KEYS.forEach(function (k) { T[k] = new Q(); }); var w1 = new Q(), w2 = new Q(), w3 = new Q(), p = new V();
  function pose(J, hip, v, dt, st) {
    var m = mix(v), k9 = J.thigh_l.scale.y, A = J.calf_l.position.length() * k9, B = J.foot_l.position.length() * k9, L = A + B; st.ph = (st.ph + dt * m.f) % 1; st.t += dt / G.idle.dur; var ph = st.ph;
    KEYS.forEach(function (k) { var o = T[k]; turn(G.idle, k, st.t, o); if (m.on > 0) { turn(G.walk, k, ph, w1); if (m.run > 0) { turn(G.jog, k, ph, w2); if (m.dash > 0) w2.slerp(turn(G.sprint, k, ph, w3), m.dash * 0.6); w1.slerp(w2, m.run); } o.slerp(w1, m.on); } });
    [["l", 1], ["r", -1]].forEach(function (s) { w1.setFromAxisAngle(p.set(0, 0, 1), 0.10 * s[1]); T["arm_" + s[0]].premultiply(w1); });   // his arms clear of the armor
    var get = function (d) { var i = num(G.idle.hips, G.idle.n, 3, d, st.t), w = num(G.walk.hips, 24, 3, d, ph), j = num(G.jog.hips, 24, 3, d, ph); return i + (w + (j - w) * m.run - i) * m.on; }, fly = num(G.jog.fly, 24, 1, 0, ph) * m.run * m.on * 0.55, low = 1e9;
    ["l", "r"].forEach(function (s) { w1.copy(T.hips).multiply(T["thigh_" + s]); var y = J["thigh_" + s].position.clone().applyQuaternion(T.hips).y - J["thigh_" + s].position.y; y += p.set(0, -A, 0).applyQuaternion(w1).y; w1.multiply(T["shin_" + s]); y += p.set(0, -B, 0).applyQuaternion(w1).y; w1.multiply(T["foot_" + s]); low = Math.min(low, y + p.set(0, -0.09, -0.07).applyQuaternion(w1).y, y + p.set(0, -0.09, 0.15).applyQuaternion(w1).y); });
    KEYS.forEach(function (k) { J[NAME[k]].quaternion.copy(T[k]); }); J.pelvis.position.set(hip.x + get(0) * L * 0.7, hip.y - L - 0.09 - low + fly * L, hip.z);
    return m;
  }
  window.GAIT = { pose: pose, mix: mix };
})();
