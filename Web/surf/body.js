// How the knight moves on a board. His feet are planted on the deck and his legs bend to reach them; his hips swing free on springs between them, his chest leads the turn,
// his eyes go before his chest, and his arms come last and swing past. Tricks: he reaches for the rail he grabs, tucks for a flip and opens out of it, winds up for a spin.
//   SurfBody.ride(f, S, w, dt, fac)   the pose, before the joints ease       after(f, S, w, dt, fac)   once he's placed: feet on the board, hand on the rail
//   SurfBody.paddle(f, t, stroke)      pop(f, S, w, dt, k, fac)   from his belly to his feet       tumble(f, t)   in the wash
// f: index.html's makeKnight. In the board's own space the nose is +z and up is +y; fac: which way he faces (a quarter turn to one side or the other). Looks only.
(function () {
  "use strict"; var V3 = THREE.Vector3, sin = Math.sin, cos = Math.cos, abs = Math.abs, max = Math.max, min = Math.min, PI = Math.PI, q1 = new THREE.Quaternion(), q2 = new THREE.Quaternion(), q3 = new THREE.Quaternion(), e1 = new THREE.Euler(), a1 = new V3(), a2 = new V3();
  function cl(v, a, b) { return v < a ? a : v > b ? b : v; } function sm(x) { x = cl(x, 0, 1); return x * x * (3 - 2 * x); } function mix(a, b, k) { return a + (b - a) * k; }
  function spring(o, to, w, z, dt) { for (var n = max(1, Math.ceil(dt * 90)), h = dt / n; n--;) { o.v += (w * w * (to - o.x) - 2 * z * w * o.v) * h; o.x += o.v * h; } return o.x; }
  function state(f) { return f.B || (f.B = { r: { x: 0, v: 0 }, r2: { x: 0, v: 0 }, c: { x: 0.4, v: 0 }, hx: { x: 0, v: 0 }, hz: { x: 0, v: 0 }, tw: { x: 0, v: 0 }, air: false, ik: 0, g: 0, spin: 0, th: 0, up: { x: 0, v: 0 } }); }
  function set(J, n, x, y, z) { J[n].rotation.set(x, y || 0, z || 0); }
  function arm(J, s, x, z, e) { var q = s === "l" ? 1 : -1; J["upperarm_" + s].rotation.set(x, 0, q * z); J["lowerarm_" + s].rotation.set(e, 0, 0); J["hand_" + s].rotation.set(-0.12, 0, q * 0.10); J["half_" + s].quaternion.identity().slerp(J["upperarm_" + s].quaternion, 0.6); }
  // the joints ease at different speeds: his back answers first, his hands last
  var RATE = { pelvis: 18, spine_02: 15, spine_03: 12, Head: 10, upperarm_l: 9.5, upperarm_r: 9.5, half_l: 9.5, half_r: 9.5, lowerarm_l: 7.5, lowerarm_r: 7.5, hand_l: 6.5, hand_r: 6.5 };

  function ride(f, S, w, dt, fac) {
    var J = f.J, B = state(f), a = S.air, t = S.t, n = fac < 0 ? 1 : -1, F = n > 0 ? "l" : "r", K = n > 0 ? "r" : "l", rail = a || S.floatT > 0 ? 0 : S.rail, v = cl(S.v / 14, 0, 1.2), lt = S.lipTrickT > 0 ? sin((1 - S.lipTrickT / 0.6) * PI) : 0;
    // toe: over his toes, chest to the water; heel: sat back on his heels
    var r = spring(B.r, rail, 13, 0.75, dt), r2 = spring(B.r2, rail, 7, 0.42, dt), toe = max(0, r), heel = max(0, -r), dth = (S.th - B.th) / max(dt, 0.004); B.th = S.th; dth = cl(dth, -6, 6); var up = spring(B.up, abs(dth) > 5.9 ? 0 : dth, 8, 0.7, dt);
    var load = S.loading ? min(1, S.load / 0.45) : S.pumpPulse || 0, tube = S.tube > 0, nose = S.hangT > 0 ? sm(S.hangT / 0.9) : 0, sp = a ? a.spin : 0, ds = cl((sp - B.spin) / max(dt, 0.004), 0, 12); B.spin = sp;
    var c = tube ? 0.98 : S.stall ? 0.75 : S.floatT > 0 ? 0.42 + 0.12 * sin(t * 7) : 0.30 + 0.62 * load + 0.42 * abs(r) * v + 0.10 * abs(up) * 0.25; c = mix(c, 0.10, nose); if (S.walkT > 0) c = 0.12;
    var grab = a && a.grabName || a && a.grab > 0.08 && "INDY GRAB" || (!a && S.railGrabbed && abs(S.rail) > 0.45 ? "RAIL" : !a && tube && S.barrelGrab ? "PIG DOG" : null), fp = a && a.flip && a.flipP < 1 ? a.flipP : -1, tuck = fp >= 0 && a.flip !== "SUPERMAN" ? sm(fp / 0.22) * (1 - sm((fp - 0.68) / 0.27)) : 0, su = a && a.flip === "SUPERMAN" && fp >= 0 ? sm(fp / 0.25) * (1 - sm((fp - 0.70) / 0.28)) : 0;
    if (a) { var low = a.vy < -2.5 && !grab && fp < 0; c = a.t < 0.12 ? -0.1 : low ? 0.22 : a.special ? 0.35 : 0.55 + (ds > 1 ? 0.18 : 0); c = mix(mix(c, 1.12, tuck), -0.1, su); if (grab) c = 1.18; if (a.t < 0.02 && !B.air) B.c.v -= 4; B.air = true; } else if (B.air) { B.air = false; B.c.v += 9; B.r2.v += 2.5; }   // off the lip he springs up; coming down his knees take it
    c = spring(B.c, c, 13, 0.55, dt); var h = 0.70 - 0.36 * cl(c, -0.18, 1.28), chat = v * 0.006 * sin(t * 27) + 0.004 * sin(t * 1.9);
    // hips: forward over the front foot when he's driving, back on the tail when he turns hard or stalls; out over his toes, or back over his heels
    var hx = spring(B.hx, a ? 0 : 0.05 * v - 0.13 * abs(r) - (S.stall ? 0.14 : 0) + 0.06 * load - 0.10 * lt, 9, 0.6, dt), hz = spring(B.hz, 0.02 + 0.09 * toe - 0.17 * heel - 0.05 * c + (tube ? -0.06 : 0), 9, 0.6, dt), lead = n * (-0.62 * r - 0.05 * up) + (ds > 0.5 ? cl(ds, 0, 8) * 0.07 * w.dir : 0), tw = spring(B.tw, lead, 10, 0.5, dt);
    if (lt && S.lipTrick) tw -= (S.lipTrick === "TAIL SLIDE" ? 0.5 : S.lipTrick === "FINS-FREE SNAP" ? 0.9 : S.lipTrick === "LIP SLASH" ? -0.6 : 0.5) * lt;
    f.body.rotation.set(0, fac, 0); f.body.position.set(0, 0.09, 0); J.pelvis.position.set(n * hx, f.sole + h + chat, hz); J.pelvis.rotation.set(0.10 + 0.24 * c + 0.10 * toe + 0.26 * heel, n * 0.24 + tw * 0.35, -n * 0.05 + n * 0.10 * r2);
    var dip = grab ? 0.42 : 0, arch = 0.42 * nose + (S.floatT > 0 ? 0.12 : 0) + (a && a.special ? 0.25 : 0), bend = 0.08 + 0.24 * c + 0.16 * toe + 0.10 * heel + dip + 0.35 * tuck - arch;
    set(J, "spine_02", bend, n * 0.16 + tw * 0.40, n * (0.07 * sin(t * 1.4) - 0.16 * r2 * 0.6 - (S.stall ? 0.12 : 0))); set(J, "spine_03", 0.04 + bend * 0.62, n * 0.14 + tw * 0.45, n * (0.05 * sin(t * 1.4 + 0.8) - 0.10 * r2));
    var lean = 0.14 + 0.24 * c + bend * 1.6; set(J, "Head", cl(-lean * 0.72, -0.95, 0.2) + 0.7 * tuck - 0.15 * nose, n * cl(0.66 - 0.22 * tuck, 0, 1) + cl(tw * 0.55, -0.45, 0.45), -n * 0.10 * r2);
    if (su) { J.pelvis.rotation.x *= 1 - su; J.pelvis.position.set(mix(J.pelvis.position.x, 0, su), mix(J.pelvis.position.y, f.hip0, su), mix(J.pelvis.position.z, 0, su)); ["pelvis", "spine_02", "spine_03"].forEach(function (k) { J[k].rotation.y *= 1 - su; J[k].rotation.z *= 1 - su; }); J.spine_02.rotation.x = mix(J.spine_02.rotation.x, -0.14, su); J.spine_03.rotation.x = mix(J.spine_03.rotation.x, -0.16, su); J.Head.rotation.set(mix(J.Head.rotation.x, -0.65, su), J.Head.rotation.y * (1 - su), 0); }
    // arms: loose and low, one ahead, one behind; thrown about by what the rest of him does
    var s1 = sin(t * 2.1), s2 = sin(t * 1.7 + 1), fx = -0.42 - 0.40 * toe + 0.15 * heel - 0.30 * load + 0.10 * s1 + 0.35 * r2, fz = 0.82 - 0.20 * toe + 0.42 * heel + 0.08 * s2 + 0.22 * abs(r2 - r) * 2, fe = -0.62 + 0.25 * heel - 0.12 * s1, kx = 0.10 - 0.75 * toe - 0.10 * heel + 0.35 * load - 0.10 * s2 - 0.45 * r2, kz = 0.92 - 0.25 * toe + 0.60 * heel + 0.09 * s1, ke = -0.72 + 0.35 * heel + 0.30 * toe;
    if (tube) { fx = -1.05 + 0.06 * s1; fz = 0.42; fe = -0.35; kx = 0.25; kz = 1.25 + 0.10 * sin(t * 5); ke = -0.35; }   // pointing the way out, the other hand trailing in the wall
    if (S.floatT > 0) { fx = -0.15; fz = 1.45 + 0.22 * sin(t * 8); fe = -0.25; kx = 0.05; kz = 1.50 - 0.22 * sin(t * 8); ke = -0.3; }
    if (S.stall && !tube) { kx = 0.55; kz = 0.7; ke = -0.2; fx = -0.95; fz = 0.55; }
    if (nose) { fx = mix(fx, 0.55, nose); kx = mix(kx, 0.60, nose); fz = mix(fz, 0.55, nose); kz = mix(kz, 0.62, nose); fe = mix(fe, -0.15, nose); ke = mix(ke, -0.15, nose); }
    if (S.bogT > 0.1) { fz += 0.7 * sin(t * 17); kz += 0.7 * sin(t * 15 + 2); fx += 0.5 * sin(t * 13); }
    if (lt) { fz += 0.55 * lt; kx -= 0.9 * lt; kz += 0.30 * lt; fx += 0.5 * lt; }
    if (a) { var rise = sm(a.vy / 6); fx = -0.55 - 0.5 * rise; kx = -0.15 - 0.4 * rise; fz = 1.15 + 0.15 * s1; kz = 1.20 - 0.15 * s1; fe = -0.55; ke = -0.55; if (ds > 1) { fx = -0.95; kx = -0.75; fz = 0.55; kz = 0.45; fe = ke = -1.35; } if (a.special) { var fl = 0.35 * sin(t * 9); fx = kx = -0.05; fz = kz = 1.75 + fl; fe = ke = -0.12; } if (grab) { fx = 0.15; fz = 2.05; fe = -0.25; kx = 0.15; kz = 2.05; ke = -0.25; } if (tuck && !su) { fx = mix(fx, -1.15, tuck); kx = mix(kx, -1.15, tuck); fz = mix(fz, 0.22, tuck); kz = mix(kz, 0.22, tuck); fe = mix(fe, -1.25, tuck); ke = mix(ke, -1.25, tuck); } }
    if (su) { fx = kx = mix(fx, -2.55, su); fz = kz = mix(fz, 0.20, su); fe = ke = mix(fe, -0.10, su); }
    if (grab && !a) { fz = 1.5; kz = 1.5; }
    arm(J, F, fx, fz, fe); arm(J, K, kx, kz, ke); if (J.cape) { J.cape.rotation.set(0.45 + 0.08 * sin(t * 5.1), 0, -n * 0.45); J.cape2.rotation.set(0.2, 0, -n * 0.2); }
    // legs as they'd hang if the board were gone: for flying, and for the moment between
    ["l", "r"].forEach(function (s) { var g = s === "l" ? 1 : -1; J["thigh_" + s].rotation.set(su ? 0.05 + 0.10 * sin(t * 11 + g) : -0.7, 0, g * (su ? 0.14 : 0.3)); J["calf_" + s].rotation.set(su ? 0.12 : 0.9, 0, 0); J["foot_" + s].rotation.set(su ? 0.8 : -0.2, 0, 0); });
    B.su = su; B.grab = grab; B.fast = a || grab || lt ? 1.9 : 1; B.nose = nose; B.lt = lt; B.lead = n;
    if (f.last && B.ik > 0.5) ["thigh_l", "calf_l", "foot_l", "thigh_r", "calf_r", "foot_r"].forEach(function (k) { if (f.last[k]) f.last[k].copy(J[k].quaternion); });
  }
  function rate(f, k) { var B = f.B; return (RATE[k] || 13) * (B && B.live ? B.fast || 1 : 1); }
  function after(f, S, w, dt, fac, off) {   // off: one of the signatures has him: let go of the board
    var B = state(f), J = f.J, a = S.air, n = fac < 0 ? 1 : -1, nx = fac < 0 ? -1 : 1, F = n > 0 ? "l" : "r", K = n > 0 ? "r" : "l", kf = a && a.flip === "KICK FLIP" && a.flipP < 1 ? a.flipP : -1, bz = f.body.position.z, q = f.tilt, i;
    if (off) { B.ik = 0; B.g = 0; return; }
    if (B.su > 0) { q1.copy(f.body.quaternion); q2.setFromEuler(e1.set(PI * 0.47, 0, 0)); f.body.quaternion.copy(q1.slerp(q2, B.su)); f.body.position.y += 0.42 * B.su; f.body.position.z -= 0.98 * B.su; }
    if (S.lipTrickT > 0) { var br = f.board.rotation.y; f.body.rotation.y += br * (S.lipTrick === "FINS-FREE SNAP" ? 0.86 : 0.45); }
    // a flip goes round the middle of him, not round his feet
    if (a && a.flip && a.flipP < 1 && a.flip !== "KICK FLIP" && a.flip !== "SUPERMAN") { a1.set(0, 0.62, 0); a2.copy(a1).applyQuaternion(f.tilt.quaternion); f.tilt.position.copy(a1.sub(a2)); } else f.tilt.position.set(0, S.lipTrickT > 0 && S.lipTrick === "REENTRY" ? 0.75 * abs(sin(f.tilt.rotation.x)) : 0, 0);
    B.ik += (1 - B.ik) * (1 - Math.exp(-14 * dt)); var W = B.ik * (1 - sm(B.su * 1.6)); f.root.updateMatrixWorld(true); f.tilt.getWorldQuaternion(q3); var twist = S.lipTrickT > 0 || (a && a.flip !== "KICK FLIP") ? f.board.quaternion : null, walk = S.hangT > 0 && S.hangT < 0.9 ? S.hangT / 0.9 : -1;
    if (W > 0.01) [[F, 1], [K, -1]].forEach(function (o) {
      var s = o[0], front = o[1] > 0, th = J["thigh_" + s], ca = J["calf_" + s], ft = J["foot_" + s], z = front ? mix(0.29, 0.10, B.nose) : mix(-0.33, -0.06, B.nose), y = 0.09 + f.sole, x = nx * -0.03, was = [th.quaternion.clone(), ca.quaternion.clone(), ft.quaternion.clone()];
      if (walk >= 0) { var st = walk * 3 + (front ? 0 : 0.5); st -= Math.floor(st); z += (st < 0.5 ? mix(-0.18, 0.20, sm(st * 2)) : mix(0.20, -0.18, sm(st * 2 - 1))) * sin(walk * PI); y += 0.10 * max(0, sin(st * 2 * PI)) * sin(walk * PI); }   // cross-stepping up to the nose
      if (kf >= 0) { y += 0.40 * sin(kf * PI); z *= 1 + 0.15 * sin(kf * PI); }
      a1.set(x, y, z); if (twist) { a1.y -= 0.09; a1.applyQuaternion(twist); a1.y += 0.09; } a1.z += bz + 0; f.tilt.localToWorld(a1); a2.set(nx * 1.0, 0.25, (front ? 0.62 : -0.50)).applyQuaternion(q3); HANDS.reach(th, ca, ft, a1, a2);
      q2.setFromEuler(e1.set(0, fac - nx * (front ? 0.45 : -0.10), 0)); q1.copy(q3); if (twist) q1.multiply(twist); q1.multiply(q2); ft.parent.getWorldQuaternion(q2).invert(); ft.quaternion.copy(q2.multiply(q1));
      [th, ca, ft].forEach(function (b, k) { q1.copy(b.quaternion); b.quaternion.copy(was[k]).slerp(q1, W); }); th.updateMatrixWorld(true); });
    // the hand on the rail
    var G = B.grab, P = { "INDY GRAB": [K, 1, 0.02], "MUTE GRAB": [F, 1, 0.10], STALEFISH: [K, -1, -0.12], LIEN: [F, -1, 0.22], "TAIL GRAB": [K, 0, -0.62], RAIL: [S.rail > 0 ? K : F, S.rail > 0 ? 1 : -1, 0.05], "PIG DOG": [F, 1, 0.34] }[G]; if (P) B.P = P; B.g += ((P ? 1 : 0) - B.g) * (1 - Math.exp(-15 * dt));
    if (B.g > 0.02 && B.P) { var s = B.P[0], u = J["upperarm_" + s], l = J["lowerarm_" + s], hd = J["hand_" + s], keep = [u.quaternion.clone(), l.quaternion.clone()]; a1.set(nx * B.P[1] * 0.25, 0.15, B.P[2]); a1.z += bz; f.tilt.localToWorld(a1); a2.set(nx * B.P[1] * 0.6, 0.4, B.P[2] > 0 ? 0.5 : -0.6).applyQuaternion(q3); HANDS.reach(u, l, hd, a1, a2); [u, l].forEach(function (b, k) { q1.copy(b.quaternion); b.quaternion.copy(keep[k]).slerp(q1, B.g); }); HANDS.fist(J, s, 0.8 * B.g); B.fist = s; } else if (B.fist) { HANDS.fist(J, B.fist, 0); B.fist = null; }
  }
  // tricks at the lip that move the whole board: where it goes, before his feet are put on it
  function lip(f, S, dir) { var k = sin(cl(1 - S.lipTrickT / 0.6, 0, 1) * PI), n = S.lipTrick, b = f.board.rotation; if (n === "TAIL SLIDE") b.y = 1.15 * k; else if (n === "FINS-FREE SNAP") b.y = 2.3 * k; else if (n === "LIP SLASH") { b.y = -0.85 * k; f.tilt.rotation.z += 0.45 * k * dir; } else if (n === "REENTRY") { var p = 1 - S.lipTrickT / 0.6; f.tilt.rotation.x += -0.75 * sin(min(1, p * 2) * PI) + 0.35 * sin(cl(p * 2 - 1, 0, 1) * PI); } else { b.y = 0.55 * k; f.tilt.rotation.z += 0.32 * k * dir; } }

  // on his belly: each arm reaches out ahead, digs, pulls through under the board and comes back over with the elbow high; his shoulders roll and his feet flutter
  function paddle(f, t, stroke) {
    var J = f.J, a = t * (stroke ? 5.4 : 1.6), k = stroke ? 1 : 0.35; f.body.rotation.set(PI / 2, 0, 0); f.body.position.set(0, 0.25, -0.98); J.pelvis.position.set(0, f.hip0, 0); set(J, "pelvis", 0, 0.05 * k * sin(a), 0);
    set(J, "spine_02", -0.16, 0.12 * k * sin(a), 0.05 * k * cos(a)); set(J, "spine_03", -0.24, 0.16 * k * sin(a), 0.06 * k * cos(a)); set(J, "Head", -0.72 + 0.05 * sin(a * 2), -0.18 * k * sin(a), 0);
    ["l", "r"].forEach(function (s, i) { var ph = (a / (2 * PI) + (i ? 0.5 : 0)) % 1; if (ph < 0) ph++; var pull = ph < 0.55, u = pull ? ph / 0.55 : (ph - 0.55) / 0.45, e = sm(u); if (stroke) arm(J, s, pull ? mix(-2.75, -0.35, e) : mix(-0.35, -2.75, e), pull ? mix(0.20, 0.42, sin(u * PI)) : mix(0.3, 1.25, sin(u * PI)), pull ? mix(-0.12, -0.55, sin(u * PI)) : mix(-0.25, -1.45, sin(u * PI))); else arm(J, s, -1.95 + 0.12 * sin(a + i * PI), 0.55, -0.75);
      var g = i ? -1 : 1; set(J, "thigh_" + s, 0.05 + 0.07 * k * sin(a * 2 + i * PI), 0, g * 0.06); set(J, "calf_" + s, 0.18 + 0.16 * k * max(0, sin(a * 2 + i * PI + 1)), 0, 0); set(J, "foot_" + s, 0.9, 0, 0); });
    if (J.cape) { J.cape.rotation.set(-0.08, 0, 0); J.cape2.rotation.set(0, 0, 0); } if (f.B) { f.B.ik = 0; f.B.live = false; f.B.g = 0; }
  }
  // up: hands flat by his ribs, a push, the feet drawn through under him, then up out of the crouch
  function pop(f, S, w, dt, k, fac) {
    var J = f.J, B = state(f); if (k < 0.28) { paddle(f, S.t, k < 0.12); if (k >= 0.12) { var p = sm((k - 0.12) / 0.16); ["l", "r"].forEach(function (s) { arm(J, s, mix(-1.2, -0.95, p), 0.35, mix(-1.7, -0.55, p)); }); J.spine_02.rotation.x = -0.16 - 0.30 * p; J.spine_03.rotation.x = -0.24 - 0.30 * p; f.body.position.y += 0.10 * p; } return false; }
    var u = sm((k - 0.28) / 0.34); ride(f, S, w, dt, fac); B.live = true; B.fast = 1.6; if (u < 1) { B.c.x = max(B.c.x, 1.15); B.c.v = 0; q2.setFromEuler(e1.set(PI / 2, 0, 0)); q1.copy(f.body.quaternion); f.body.quaternion.copy(q2.slerp(q1, u)); f.body.position.set(0, mix(0.35, 0.09, u) + 0.22 * sin(u * PI), mix(-0.98, 0, u)); var n = fac < 0 ? 1 : -1; ["l", "r"].forEach(function (s) { arm(J, s, mix(-0.95, -0.6, u), mix(0.35, 0.9, u), mix(-0.5, -0.7, u)); }); }
    B.pop = u; return true;
  }
  function tumble(f, t) { var J = f.J, k = 0.9; f.body.rotation.set(0, 0, 0); set(J, "pelvis", 0.3 * sin(t * 5), 0.3 * sin(t * 4 + 1), 0); set(J, "spine_02", 0.35 * sin(t * 6), 0.3 * sin(t * 5 + 2), 0.25 * sin(t * 7)); set(J, "spine_03", 0.3 * sin(t * 6 - 0.6), 0.3 * sin(t * 5 + 1.4), 0); set(J, "Head", 0.4 * sin(t * 7), 0.4 * sin(t * 6), 0); ["l", "r"].forEach(function (s, i) { var o = i * 2.3; arm(J, s, -1.1 + 1.3 * sin(t * 7 + o), 1.1 + k * sin(t * 6 + o * 1.7), -0.7 + 0.6 * sin(t * 9 + o)); var g = i ? -1 : 1; set(J, "thigh_" + s, -0.7 + 0.8 * sin(t * 6 + o), 0, g * (0.35 + 0.2 * sin(t * 5 + o))); set(J, "calf_" + s, 0.9 + 0.7 * sin(t * 7 + o + 1), 0, 0); set(J, "foot_" + s, 0.4, 0, 0); }); if (f.B) { f.B.ik = 0; f.B.live = false; } }
  window.SurfBody = { ride: ride, after: after, lip: lip, paddle: paddle, pop: pop, tumble: tumble, rate: rate };
})();
