// How he fishes: the cast, the wait, the strike, the fight and the catch. Nothing here decides anything about the fish (that's
// rules.js); it only moves him. Each part of him is on its own spring, so the big parts lead and the small ones follow after.
// His feet stay where they're put, his weight moves over them, both hands stay on the rod, and the rod bends to what's on the line.
// Everything is in his own space: +z is the way he faces, +x his left.
(function () {
  "use strict";
  var V3 = THREE.Vector3, sin = Math.sin, cos = Math.cos, PI = Math.PI, R = PI / 180, LEN = 2.9, BUTT = 0.36, WIND = 0.56;
  function clamp(x, a, b) { return x < a ? a : x > b ? b : x; } function lerp(a, b, k) { return a + (b - a) * k; } function ss(a, b, x) { x = clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
  var step9 = 0.016, K, L, H, rod, rest, reel, C = {}, me = { turn: 0, fish: 0 }, ph = "idle", t = 0, T = 0, pump = 0, crank = 0, twitch = 5, look = [0, 0, 3], shift = [0, 3], prevEl = 0, prevAz = 0, foot = null, tipV = new V3(), bobV = new V3(), bobAt = new V3(), hasBob = false, was = null, elV = 0, azV = 0;
  var v1 = new V3(), v2 = new V3(), v3 = new V3(), q1 = new THREE.Quaternion(), q2 = new THREE.Quaternion(), e1 = new THREE.Euler();
  // a spring: w how quick, z how much it's damped (under 1 it goes past and comes back)
  function sp(n, to, w, z, dt) { var c = C[n] = C[n] || [to, 0]; c[1] += ((to - c[0]) * w * w - 2 * z * w * c[1]) * dt; c[0] += c[1] * dt; return c[0]; }
  function g(n) { return C[n] ? C[n][0] : 0; }

  me.make = function (knight, look9, scene) {
    K = knight; L = look9; scene.remove(K.rod); var P = [], i; for (i = 0; i < 18; i++) { var a = i / 18 * LEN, b = (i + 1) / 18 * LEN; P.push(L.rod([0, 0, a], [0, 0, b], lerp(0.024, 0.006, i / 18), i % 6 === 5 ? "#d8b04a" : "#7a5230", lerp(0.024, 0.006, (i + 1) / 18))); }
    P.push(L.rod([0, 0, -BUTT], [0, 0, 0.34], 0.030, "#c8a060"), [L.ball(0.042, 8, 6), "#6a4426", [0, 0, -BUTT]], L.rod([0, -0.02, 0.18], [0, -0.09, 0.18], 0.016, "#8a6a3a"));
    rod = K.rod = new THREE.Mesh(L.glue(P), L.plain); rod.frustumCulled = false; rod.castShadow = true; rod.visible = false; rest = rod.geometry.attributes.position.array.slice(); scene.add(rod);
    // the winder under it, and its handle on his left
    reel = new THREE.Mesh(L.glue([[L.cyl(0.062, 0.062, 0.07, 14), "#d8c79a", [0, 0, 0], [0, 0, PI / 2]], [L.cyl(0.078, 0.078, 0.012, 14), "#8a5a30", [0.041, 0, 0], [0, 0, PI / 2]], [L.cyl(0.078, 0.078, 0.012, 14), "#8a5a30", [-0.041, 0, 0], [0, 0, PI / 2]], L.rod([0.05, 0, 0], [0.05, 0.07, 0], 0.010, "#b98a3a"), L.rod([0.05, 0.07, 0], [0.13, 0.07, 0], 0.014, "#6a4426")]), L.plain); reel.position.set(0, -0.10, 0.18); rod.add(reel);
  };
  me.start = function () { C = {}; palmAt = {}; last = {}; off = {}; ph = "idle"; t = 0; hasBob = false; was = null; me.turn = 0; me.fish = 0; pump = 0; prevEl = prevAz = 0; elV = azV = 0; foot = null; };
  me.stop = function () { if (K) { K.J.pelvis.position.x = K.hip.x; K.J.pelvis.position.z = K.hip.z; } };
  me.lost = function () { ph = "lost"; t = 0; }; me.landed = function (at) { ph = "hold"; t = 0; me.from = at.clone(); hasBob = false; };
  Object.defineProperty(me, "phase", { get: function () { return ph; } });

  // one moment of it. line: the line in the water or nothing; hold: his thumb's down; bob: where the float is
  me.step = function (dt, time, line, hold, caught) {
    T = time; t += dt; var now = caught ? "hold" : line ? (line.cast < 1 && line.ph === "wait" ? "cast" : line.ph) : ph === "lost" && t < 2.0 ? "lost" : "idle"; if (now === "reel" && ph !== "reel") { me.hit = 0.42; } if (now !== ph) { ph = now; t = 0; } me.hit = Math.max(0, (me.hit || 0) - dt);
    var n = Math.max(1, Math.ceil(dt * 120)), h = dt / n, i; for (i = 0; i < n; i++) move(h, line, hold); return "angle";
  };
  function move(dt, line, hold) {
    // small things that are never quite still
    var br = sin(T * 1.5), slow = 0.5 * sin(T * 0.43) + 0.5 * sin(T * 0.29 + 1.3), W = 6, Z = 0.85, o = { lean: 2, twist: 0, side: 0, hx: 0, hy: -0.03, hz: 0, el: 40, az: 0, gx: -0.10, gy: 1.04, gz: 0.34, hp: 4, hd: 0, fr: -0.15, fl: 0.13, cr: 0, sh: 0 }, wr = 9, zr = 0.62, p = line ? line.pull : 0, side = 0, below = 0;
    shift[1] -= dt; if (shift[1] < 0) { shift[1] = 3.5 + Math.random() * 5; shift[0] = (Math.random() < 0.5 ? -1 : 1) * (0.03 + Math.random() * 0.03); } look[2] -= dt; if (look[2] < 0) { var away = look[0] === 0; look[2] = away ? 1.2 + Math.random() * 1.6 : 3 + Math.random() * 5; look[0] = away ? (Math.random() * 2 - 1) * 48 : 0; look[1] = away ? -4 : 0; }
    if (line && hasBob) { v1.copy(bobAt); K.root.worldToLocal(v1); side = clamp(Math.atan2(v1.x, Math.max(0.8, v1.z)) / R, -60, 60); below = clamp(Math.atan2(1.6 - v1.y, Math.max(1, v1.z)) / R, 0, 40); }
    if (ph === "idle") { o.el = 60 + 2 * slow; o.gx = -0.15; o.gy = 0.99; o.gz = 0.31; o.hx = shift[0]; o.side = -shift[0] * 60; o.hd = look[0]; o.hp = 2 + look[1]; o.twist = look[0] * 0.16; o.lean = 1; W = 3.2; wr = 6; }
    else if (ph === "cast") {
      if (t < 0.38) { var a = ss(0, 0.3, t); o.el = 128; o.gx = -0.21; o.gy = 1.42; o.gz = 0.08; o.twist = -42; o.lean = -16; o.side = 9; o.hz = -0.14; o.hy = -0.09; o.hd = 30; o.hp = -2; o.fr = -0.24; W = 11; wr = 12 + 3 * a; zr = 0.85; }
      else if (t < 0.66) { o.el = 20; o.gx = -0.03; o.gy = 1.24; o.gz = 0.52; o.twist = 24; o.lean = 23; o.hz = 0.15; o.hy = -0.05; o.hd = -8; o.hp = -8; o.fr = -0.22; W = 15; wr = 21; zr = 0.70; }
      else { o.el = 27; o.gy = 1.15; o.gz = 0.45; o.twist = 9; o.lean = 9; o.hz = 0.09; o.hp = -4; o.fr = -0.19; W = 6; wr = 8; }
    } else if (ph === "wait") {
      twitch -= dt; if (twitch < -0.30) twitch = 3.5 + Math.random() * 5; var tw = twitch < 0 ? sin(-twitch / 0.30 * PI) : 0, ni = line.nib > 0 ? 1 : 0;
      o.el = 36 + 2.5 * slow + 11 * tw - 9 * ni; o.az = side * 0.5 + 3 * sin(T * 0.37); o.gy = 1.03 + 0.03 * tw; o.gz = 0.35 + 0.04 * ni; o.hx = shift[0]; o.side = -shift[0] * 60; o.hd = side * 0.7 + (line.t < 2.4 ? 0 : look[0] * 0.8); o.hp = line.t < 2.4 ? below * 0.6 : 5 + look[1]; o.lean = line.t < 2.4 ? 8 : 3; o.hy = line.t < 2.4 ? -0.07 : -0.03; o.twist = side * 0.12 + 2 * slow; W = ni || line.t < 2.4 ? 6 : 3.2; wr = ni ? 16 : tw ? 13 : 6;
    } else if (ph === "bite") { o.el = 13 + 5 * sin(T * 21); o.az = side * 0.8; o.gy = 1.0; o.gz = 0.47; o.lean = 15; o.hz = 0.08; o.hy = -0.11; o.hp = below * 0.6; o.hd = side * 0.8; W = 12; wr = 17; }
    else if (ph === "reel") {
      var r = line.run > 0;
      if (me.hit > 0) { o.el = 86; o.az = side * 0.3; o.gx = -0.10; o.gy = 1.24; o.gz = 0.20; o.lean = -21; o.hz = -0.16; o.hy = -0.10; o.twist = -10; o.hp = 10; o.fr = -0.34; W = 14; wr = 17; }
      else {
        // he draws the rod up, then winds in what that gave him as he lets it down
        pump += dt * (hold && !r ? 2 * PI * 0.52 : 0); var up = 0.5 - 0.5 * cos(pump), fall = Math.max(0, -sin(pump)), jig = sin(T * 19) * 0.6 + sin(T * 31) * 0.4;
        o.cr = hold ? 1 : 0; o.az = side * 0.75; o.twist = side * 0.45 + (hold ? 3.5 * sin(crank) : 0); o.side = side * 0.22 + (hold ? 1.5 * cos(crank) : 0); o.hx = side * -0.0016; o.hd = side * 0.55; o.hp = 3 + below * 0.45; o.fr = -0.32; o.fl = 0.17; o.sh = r ? 1 : 0;
        if (r && !hold) { o.el = 24 + 5 * jig; o.gy = 1.05; o.gz = 0.47; o.lean = 9 + 1.5 * jig; o.hz = 0.05; o.hy = -0.15; W = 9; wr = 15; }
        else if (r) { o.el = 38 + 6 * jig - 14 * p; o.gy = 1.06; o.gz = 0.38; o.lean = -14 - 12 * p + 2 * jig; o.hz = -0.12 - 0.08 * p; o.hy = -0.16; W = 9; wr = 15; }
        else if (hold) { o.el = 40 + 30 * up - 8 * p; o.gy = 1.03 + 0.09 * up; o.gz = 0.37 - 0.12 * up; o.lean = -4 - 13 * up - 10 * p; o.hz = -0.03 - 0.08 * up - 0.07 * p; o.hy = -0.10 - 0.05 * up; W = 7; wr = 9; crank += dt * (5.5 + 8 * fall) * (1 - 0.45 * p); }
        else { o.el = 44 + 3 * slow; o.gz = 0.36; o.lean = -2 - 5 * p; o.hz = -0.03; o.hy = -0.09; W = 5; wr = 8; }
        if (r && !hold) crank -= dt * 26;
      }
    } else if (ph === "lost") {
      if (t < 0.42) { o.el = 98; o.gy = 1.18; o.gz = 0.24; o.lean = -24; o.hz = -0.17; o.hy = -0.09; o.hp = -4; o.fr = -0.40; W = 13; wr = 15; zr = 0.45; }
      else { o.el = 14; o.gy = 0.93; o.gz = 0.36; o.lean = 13; o.hp = 22; o.hy = -0.05; o.hd = t > 0.9 && t < 1.7 ? 17 * sin((t - 0.9) * 11) : 0; o.fr = -0.20; W = 5; wr = 6; }
    } else if (ph === "hold") { var up9 = ss(0.35, 1.0, t); o.lean = lerp(12, -6, up9) + br; o.hy = lerp(-0.12, -0.02, up9); o.hp = lerp(16, 6, up9); o.hd = 8 * sin(T * 0.9) * up9; o.hx = 0.03 * sin(T * 1.1) * up9; o.side = -1.5 * sin(T * 1.1) * up9; o.el = 60; W = 8; }
    o.lean += 0.9 * br; o.gy += 0.006 * br;
    sp("hx", o.hx, W * 0.8, Z, dt); sp("hy", o.hy, W, Z, dt); sp("hz", o.hz, W, Z, dt); sp("lean", o.lean, W * 0.95, 0.75, dt); sp("twist", o.twist, W * 0.9, 0.75, dt); sp("side", o.side, W * 0.8, Z, dt); sp("hp", o.hp, 6, 0.8, dt); sp("hd", o.hd, 5.5, 0.85, dt);
    sp("gx", o.gx, wr, 0.8, dt); sp("gy", o.gy, wr, 0.8, dt); sp("gz", o.gz, wr, 0.8, dt); sp("el", o.el, wr, zr, dt); sp("az", o.az, wr * 0.6, 0.8, dt); sp("cr", o.cr, 11, 1, dt); sp("fr", o.fr, 9, 1, dt); sp("fl", o.fl, 9, 1, dt); sp("sh", o.sh, 10, 1, dt);
    // the rod: it lags behind his hands, and gives to the pull of the line
    if (!prevEl) { prevEl = g("el"); prevAz = g("az"); } elV = (g("el") - prevEl) / dt; azV = (g("az") - prevAz) / dt; prevEl = g("el"); prevAz = g("az");
    var ten = ph === "reel" ? 0.16 + 0.62 * p + (line.run > 0 ? 0.12 + 0.05 * sin(T * 27) : 0) : ph === "bite" ? 0.30 + 0.08 * sin(T * 21) : ph === "wait" ? (line.nib > 0 ? 0.20 : 0.03) : 0.035, bx = 0, by = -1;
    if (line && hasBob && ph !== "cast") { rod.updateMatrixWorld(true); v1.copy(bobAt); rod.worldToLocal(v1); var bl = Math.sqrt(v1.x * v1.x + v1.y * v1.y) || 1; bx = v1.x / bl; by = v1.y / bl; }
    sp("bx", bx * ten + clamp(azV * -0.0011, -0.3, 0.3), 27, 0.24, dt); sp("by", by * ten + clamp(elV * -0.0011, -0.45, 0.45), 27, 0.24, dt);
    me.turn = sp("turn", ph === "hold" ? 2.6 : 0, 6.5, 0.9, dt);
  }
  // where along the rod a point goes when it's bent
  function bend(x, y, z, out) { var u = clamp((z - 0.35) / (LEN - 0.35), 0, 1), k = u * u * (LEN - 0.35), ox = g("bx") * k, oy = g("by") * k; return out.set(x + ox, y + oy, z - (ox * ox + oy * oy) * 0.42 / (LEN - 0.35) / Math.max(0.35, u)); }

  // the turns of his joints, handed to the knight's own posing
  me.pose = function (put) {
    var l = g("lean"), w = g("twist"), s = g("side"); put("pelvis", l * 0.24, w * 0.28, s * 0.35); put("spine_02", l * 0.42, w * 0.34, -s * 0.55); put("spine_03", l * 0.34, w * 0.38, -s * 0.30); put("Head", g("hp") - l * 0.75, g("hd") - w * 0.8, 0);
  };
  // after the joints have turned: his weight, his feet, the rod, his hands
  me.after = function (dt, held) { step9 = dt;
    var J = K.J, HN = window.HANDS, root = K.root, f = root.rotation.y, i, UP = new V3(0, 1, 0); J.pelvis.position.set(K.hip.x + g("hx"), K.hip.y + g("hy"), K.hip.z + g("hz")); root.updateMatrixWorld(true);
    if (!foot) { foot = {}; ["l", "r"].forEach(function (s) { var p = new V3(), b = J["foot_" + s]; for (; b && b !== root; b = b.parent) p.add(b === J.pelvis ? K.hip : b.position); foot[s] = { x: p.x, y: p.y, z: p.z, at: null }; }); }
    root.getWorldQuaternion(q1); ["l", "r"].forEach(function (s) { var F = foot[s], sg = s === "l" ? 1 : -1, z = F.z + g("f" + s), v = Math.abs(C["f" + s] ? C["f" + s][1] : 0), lift = clamp(v * 0.10, 0, 0.10); v1.set(F.x + sg * 0.055, F.y + lift, z); root.localToWorld(v1); v2.set(sg * 0.28, 0.05, 1).applyQuaternion(q1); HN.reach(J["thigh_" + s], J["calf_" + s], J["foot_" + s], v1.clone(), v2.clone()); J["calf_" + s].getWorldQuaternion(q2).invert(); e1.set(lift * 3, sg * (s === "r" ? 0.42 : 0.14), 0); J["foot_" + s].quaternion.copy(q2).multiply(q1).multiply(new THREE.Quaternion().setFromEuler(e1)); J["foot_" + s].updateMatrixWorld(true); });
    if (held) { rod.visible = false; return; }
    // the rod in his right hand
    var el = g("el") * R, az = g("az") * R; rod.visible = true; rod.position.copy(root.localToWorld(v1.set(g("gx"), g("gy"), g("gz")))); rod.quaternion.copy(q1).multiply(q2.setFromEuler(e1.set(-el, az, 0, "YXZ"))); e1.order = "XYZ";
    var P = rod.geometry.attributes.position, a = P.array; for (i = 0; i < a.length; i += 3) { if (rest[i + 2] <= 0.35) continue; bend(rest[i], rest[i + 1], rest[i + 2], v1); a[i] = v1.x; a[i + 1] = v1.y; a[i + 2] = v1.z; } P.needsUpdate = true; reel.rotation.x = crank; rod.updateMatrixWorld(true);
    var dir = new V3(0, 0, 1).transformDirection(rod.matrixWorld), left = new V3(1, 0, 0).transformDirection(rod.matrixWorld), back = Math.max(0, cos(el + PI));
    // his left hand must come to it too. Where his arm won't stretch that far, the hand goes lower on the grip, and he draws the rod in to him
    var k = clamp(g("cr"), 0, 1), low = 0.36, sz = root.getWorldScale(new V3()).x, arm = (J.lowerarm_l.position.length() + J.hand_l.position.length() + 0.035) * sz, sh = J.upperarm_l.getWorldPosition(new V3()), goal = function () { return rod.localToWorld(new V3(0, 0, low)).lerp(reel.localToWorld(new V3(0.10, 0.07, 0)), k).addScaledVector(left, 0.10 * sin(k * PI)); }, far = goal().sub(sh), ex = far.length() - arm;
    if (ex > 0) { low = 0.36 - Math.min(0.20, ex * 1.3) * (1 - k); far = goal().sub(sh); ex = far.length() - arm; if (ex > 0) { rod.position.addScaledVector(far.normalize(), -Math.min(0.26, ex)); rod.updateMatrixWorld(true); } }
    var po = new V3(-0.75, -0.8 + 0.5 * back, -0.15).applyQuaternion(q1), bk = ss(45, 100, g("el")), pl = new V3(lerp(0.8, 0.2, bk), lerp(-0.7, -0.5, bk), lerp(0, 0.9, bk)).applyQuaternion(q1); take("r", "rod", rod.localToWorld(v1.set(0, 0, 0)).clone(), dir, po, { bend: 1.1 });
    // his left: on the rod above the winder, or turning it
    var on = rod.localToWorld(v2.set(0, 0, low)).clone(), kn = reel.localToWorld(v3.set(0.10, 0.07, 0)).clone(), at = on.lerp(kn, k); at.addScaledVector(left, 0.10 * sin(k * PI)); var d = dir.clone().lerp(left.clone().negate(), k * 0.8).normalize(); take("l", "rod", at, d, pl, { bend: 1.1, close: lerp(1, 0.9, k) - 0.5 * sin(k * PI) });
  };
  // a hand going from one thing to another gets there; it doesn't jump
  var palmAt = {}, off = {}, last = {}; function take(n, what, at, d, pole, o) { var root = K.root, p = root.worldToLocal(at.clone()), f = off[n] = off[n] || new V3(); if (last[n] && last[n] !== what && palmAt[n]) f.copy(palmAt[n]).sub(p); last[n] = what; f.multiplyScalar(Math.exp(-11 * step9)); p.add(f); palmAt[n] = p.clone(); window.HANDS.grab(K.J, n, root.localToWorld(p), d, pole, o); }
  me.tip = function (out) { rod.updateMatrixWorld(true); return rod.localToWorld(bend(0, 0, LEN, out)); };
  // the float hanging from the end of the rod, before it's thrown
  me.hang = function (dt, out) { me.tip(tipV); var n = Math.max(1, Math.ceil(dt * 120)), h = dt / n, i, len; if (!hasBob) { bobAt.copy(tipV); bobAt.y -= 0.62; bobV.set(0, 0, 0); hasBob = true; } len = Math.max(0.62, Math.min(me.len9 || 99, bobAt.distanceTo(tipV)) - 15 * dt); me.len9 = len; for (i = 0; i < n; i++) { bobV.y -= 9.8 * h; bobV.multiplyScalar(1 - 1.1 * h); bobAt.addScaledVector(bobV, h); v1.copy(bobAt).sub(tipV); var l = v1.length() || 1; if (l > len) { v1.multiplyScalar(1 / l); bobAt.copy(tipV).addScaledVector(v1, len); var ou = bobV.dot(v1); if (ou > 0) bobV.addScaledVector(v1, -ou); } } return out.copy(bobAt); };
  me.bob = function (p) { bobAt.copy(p); bobV.set(0, 0, 0); hasBob = true; me.len9 = 0; }; me.LEN = LEN; me.WIND = WIND;
  // the catch: up out of the water to his hands, and how it lies in them
  me.hold = function (held, len) {
    var J = K.J, root = K.root, k = ss(0, 0.62, t), up = ss(0.45, 1.05, t), f = root.rotation.y, half = Math.min(0.34, len * 0.24 + 0.05), fl = 0.32 * Math.exp(-Math.max(0, t - 0.3) * 0.55) * (0.5 + 0.5 * sin(T * 2.3)) + 0.02, wag = sin(T * 17) * fl, y = lerp(0.98, 1.31, up) + 0.012 * sin(T * 1.5), z = lerp(0.42, 0.50, up);
    var to = root.localToWorld(new V3(0, y, z)); held.position.copy(to); if (k < 1 && me.from) { held.position.lerpVectors(me.from, to, k); held.position.y += sin(k * PI) * 1.1; } held.rotation.set(lerp(-1.25, 0, k), f + PI / 2 + wag * 0.8, 0.5 * wag, "YXZ");
    [["l", 1], ["r", -1]].forEach(function (s) { var p = root.localToWorld(new V3(s[1] * half, y - 0.07 + s[1] * wag * -0.05 + (1 - k) * 0.05, z - 0.04 - s[1] * wag * 0.10)); take(s[0], "fish", p, new V3(cos(f), 0, -sin(f)), new V3(s[1] * cos(f), -0.8, -s[1] * sin(f)), { close: 0.35 + 0.35 * k }); }); root.updateMatrixWorld(true);
  };
  window.ANGLER = me;
})();
