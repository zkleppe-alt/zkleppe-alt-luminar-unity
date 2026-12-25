// What the hunt looks like: the animals (the stag and doe from animals.js on their own joints; rabbit, grouse made of simple shapes),
// the trees, brush and grass, the bow and its arrows, and the fire.
(function () {
  "use strict";
  var raw = function (s) { var b = atob(s), u = new Uint8Array(b.length); for (var i = 0; i < b.length; i++) u[i] = b.charCodeAt(i); return u.buffer; };
  function lin(c) { return new THREE.Color(c); }
  // glue simple shapes into one mesh with colours by the point: [geometry, colour, position, rotation, scale]
  function glue(parts) {
    var P = [], N = [], C = [], c = new THREE.Color(), m = new THREE.Matrix4(), q = new THREE.Quaternion(), e = new THREE.Euler();
    parts.forEach(function (p) { var g = p[0].index ? p[0].toNonIndexed() : p[0].clone(), s = p[4] || [1, 1, 1], r = p[3] || [0, 0, 0]; if (typeof s === "number") s = [s, s, s]; q.setFromEuler(e.set(r[0], r[1], r[2])); m.compose(new THREE.Vector3(p[2][0], p[2][1], p[2][2]), q, new THREE.Vector3(s[0], s[1], s[2])); g.applyMatrix4(m); if (p[5]) g.computeVertexNormals();
      var a = g.attributes.position.array, n = g.attributes.normal.array, top = p[6] || 0; for (var i = 0; i < a.length; i++) { P.push(a[i]); N.push(n[i]); } for (i = 0; i < a.length / 3; i++) { c.set(p[1]); if (top) c.multiplyScalar(1 + top * n[i * 3 + 1]); C.push(c.r, c.g, c.b); } });
    var g = new THREE.BufferGeometry(); g.setAttribute("position", new THREE.Float32BufferAttribute(P, 3)); g.setAttribute("normal", new THREE.Float32BufferAttribute(N, 3)); g.setAttribute("color", new THREE.Float32BufferAttribute(C, 3)); return g;
  }
  var mat = new THREE.MeshLambertMaterial({ vertexColors: true }), flatM = new THREE.MeshLambertMaterial({ vertexColors: true });
  function sph(w, h) { return new THREE.SphereGeometry(1, w || 10, h || 8); }

  // ── deer ──
  var shapes = {};
  function deerShape(kind) {
    if (shapes[kind]) return shapes[kind]; var A = window.ANIMALS[kind], P = new Int16Array(raw(A.pos)), C = new Uint8Array(raw(A.col)), J = new Uint8Array(raw(A.ji)), W = new Uint8Array(raw(A.jw)), n = P.length / 3, i;
    var pos = new Float32Array(n * 3), col = new Float32Array(n * 3), pale = new Float32Array(n * 3), ji = new Uint16Array(n * 4), jw = new Float32Array(n * 4);
    for (i = 0; i < n * 3; i++) { pos[i] = P[i] / 32767 * A.lim; col[i] = C[i] / 255; } for (i = 0; i < n * 4; i++) { ji[i] = J[i]; jw[i] = W[i] / 255; }
    for (i = 0; i < n; i++) { var g = (col[i * 3] + col[i * 3 + 1] + col[i * 3 + 2]) / 3, v = g < 0.2 ? g : 0.8 + g * 0.35; pale[i * 3] = v; pale[i * 3 + 1] = v * 0.985; pale[i * 3 + 2] = v * 0.94; }
    var idx = new THREE.BufferAttribute(new Uint16Array(raw(A.idx)), 1), mk = function (c) { var g = new THREE.BufferGeometry(); g.setAttribute("position", new THREE.BufferAttribute(pos, 3)); g.setAttribute("color", new THREE.BufferAttribute(c, 3)); g.setAttribute("skinIndex", new THREE.BufferAttribute(ji, 4)); g.setAttribute("skinWeight", new THREE.BufferAttribute(jw, 4)); g.setIndex(idx); g.computeVertexNormals(); return g; };
    var clips = {}; Object.keys(A.clips).forEach(function (k) { var c = A.clips[k]; clips[k] = { d: c.d, n: c.n, m: new Int16Array(raw(c.m)) }; });
    return shapes[kind] = { g: mk(col), pale: mk(pale), joints: A.joints, clips: clips };
  }
  var skinM = null;
  function Deer(kind) {
    var white = kind === "hart", S = deerShape(kind === "doe" ? "doe" : "stag"), bones = [], i, self = this; skinM = skinM || new THREE.MeshLambertMaterial({ vertexColors: true, skinning: true });
    var m = this.mesh = new THREE.SkinnedMesh(white ? S.pale : S.g, white ? new THREE.MeshLambertMaterial({ vertexColors: true, skinning: true, emissive: 0x5a5e58 }) : skinM); m.frustumCulled = false; for (i = 0; i < S.joints; i++) bones.push(new THREE.Bone());
    var sk = new THREE.Skeleton(bones); m.bindMode = "detached"; m.bind(sk, new THREE.Matrix4()); this.S = S; this.M = sk.boneMatrices; sk.computeBoneTexture && 0; this.a = { c: "idle", t: Math.random() * 3 }; this.b = null; this.w = 1; this.rate = 1;
    sk.update = function () { self.pose(); if (sk.boneTexture) sk.boneTexture.needsUpdate = true; }; this.sk = sk;
  }
  Deer.prototype.play = function (c, rate, once) { this.rate = rate || 1; if (this.a.c === c) return; this.b = this.a; this.a = { c: c, t: once ? 0 : Math.random() * (this.S.clips[c].d - 0.1), once: once }; this.w = 0; };
  Deer.prototype.tick = function (dt) { this.a.t += dt * this.rate; if (this.b) this.b.t += dt; this.w = Math.min(1, this.w + dt * 5); if (this.w >= 1) this.b = null; };
  Deer.prototype.pose = function () {   // blend this clip's joints, and the one before it as it fades
    var out = this.sk.boneMatrices, n = this.S.joints, list = this.b ? [[this.b, 1 - this.w], [this.a, this.w]] : [[this.a, 1]], first = true;
    for (var q = 0; q < list.length; q++) { var A = list[q][0], w = list[q][1], C = this.S.clips[A.c], f = A.once ? Math.min(A.t / C.d, 0.9999) * (C.n - 1) : ((A.t % C.d) / C.d) * (C.n - 1), i = Math.floor(f), u = f - i, m = C.m, s0 = i * n * 12, s1 = Math.min(C.n - 1, i + 1) * n * 12;
      for (var j = 0; j < n; j++) { var o = j * 16, k = j * 12; for (var r = 0; r < 3; r++) for (var c = 0; c < 4; c++) { var v = (m[s0 + k + r * 4 + c] * (1 - u) + m[s1 + k + r * 4 + c] * u) / 1000 * w, t = o + c * 4 + r; out[t] = first ? v : out[t] + v; } if (first) { out[o + 3] = out[o + 7] = out[o + 11] = 0; out[o + 15] = 1; } }
      first = false; } };

  // ── the small ones ── (parts that move are kept apart)
  function Rabbit() {
    var c = ["#9a7f62", "#8a745e", "#a88d6c"][Math.floor(Math.random() * 3)], w = "#efe6d8", g = this.mesh = new THREE.Group();
    var body = new THREE.Mesh(rabbitG[c] = rabbitG[c] || glue([[sph(), c, [0, 0.13, -0.05], 0, [0.092, 0.105, 0.14], 0, 0.15], [sph(), c, [0, 0.13, 0.06], 0, [0.075, 0.085, 0.10], 0, 0.15], [sph(), w, [0, 0.085, 0.03], 0, [0.066, 0.06, 0.13]], [sph(8, 6), w, [0, 0.15, -0.19], 0, 0.042],
      [sph(8, 6), c, [0.062, 0.065, -0.09], 0, [0.036, 0.062, 0.075]], [sph(8, 6), c, [-0.062, 0.065, -0.09], 0, [0.036, 0.062, 0.075]], [sph(6, 5), c, [0.06, 0.02, -0.03], 0, [0.024, 0.02, 0.07]], [sph(6, 5), c, [-0.06, 0.02, -0.03], 0, [0.024, 0.02, 0.07]], [sph(6, 5), c, [0.035, 0.05, 0.12], 0, [0.02, 0.055, 0.022]], [sph(6, 5), c, [-0.035, 0.05, 0.12], 0, [0.02, 0.055, 0.022]]]), mat);
    var head = new THREE.Mesh(rabbitG["h" + c] = rabbitG["h" + c] || glue([[sph(), c, [0, 0.02, 0.03], 0, [0.052, 0.054, 0.072], 0, 0.12], [sph(8, 6), w, [0, 0.0, 0.085], 0, [0.028, 0.024, 0.022]], [sph(6, 4), "#5a3a34", [0, 0.012, 0.106], 0, 0.009], [sph(6, 4), "#16100c", [0.045, 0.035, 0.05], 0, 0.011], [sph(6, 4), "#16100c", [-0.045, 0.035, 0.05], 0, 0.011],
      [sph(8, 6), c, [0.024, 0.115, -0.01], [-0.25, 0, -0.12], [0.017, 0.07, 0.009]], [sph(8, 6), c, [-0.024, 0.115, -0.01], [-0.25, 0, 0.12], [0.017, 0.07, 0.009]], [sph(8, 6), "#d8a898", [0.024, 0.113, -0.003], [-0.25, 0, -0.12], [0.009, 0.055, 0.007]], [sph(8, 6), "#d8a898", [-0.024, 0.113, -0.003], [-0.25, 0, 0.12], [0.009, 0.055, 0.007]]]), mat);
    head.position.set(0, 0.2, 0.12); body.add(head); g.add(body); this.body = body; this.head = head;
  }
  var rabbitG = {};
  function Grouse() {
    var c = "#7a5434", d = "#54371f", w = "#d8c09a", g = this.mesh = new THREE.Group(), body = new THREE.Mesh(rabbitG.gr = rabbitG.gr || glue([[sph(), c, [0, 0.17, 0], [-0.15, 0, 0], [0.085, 0.09, 0.14], 0, 0.2], [sph(), w, [0, 0.145, 0.035], 0, [0.07, 0.07, 0.105]], [sph(8, 6), c, [0, 0.25, 0.115], [0.5, 0, 0], [0.036, 0.075, 0.04]], [sph(8, 6), c, [0, 0.315, 0.135], 0, [0.034, 0.034, 0.042]], [new THREE.ConeGeometry(0.012, 0.035, 5), "#3a3026", [0, 0.31, 0.185], [1.7, 0, 0]],
      [sph(6, 4), "#c23a28", [0.022, 0.338, 0.145], 0, [0.009, 0.008, 0.014]], [sph(6, 4), "#c23a28", [-0.022, 0.338, 0.145], 0, [0.009, 0.008, 0.014]], [sph(6, 4), "#120c08", [0.03, 0.32, 0.15], 0, 0.008], [sph(6, 4), "#120c08", [-0.03, 0.32, 0.15], 0, 0.008],
      [new THREE.CylinderGeometry(0.01, 0.1, 0.17, 7, 1), d, [0, 0.2, -0.17], [1.25, 0, 0], [1, 1, 0.25]], [new THREE.CylinderGeometry(0.007, 0.007, 0.09, 4), "#a08a60", [0.03, 0.045, 0.01], 0], [new THREE.CylinderGeometry(0.007, 0.007, 0.09, 4), "#a08a60", [-0.03, 0.045, 0.01], 0]]), mat); g.add(body); this.body = body; this.wings = [];
    for (var s = -1; s < 2; s += 2) { var wg = new THREE.Mesh(rabbitG["w" + s] = rabbitG["w" + s] || glue([[sph(8, 6), d, [s * 0.1, 0, -0.02], 0, [0.12, 0.012, 0.075], 0, 0.1], [sph(8, 6), c, [s * 0.18, 0, -0.03], 0, [0.09, 0.009, 0.06]]]), mat); wg.position.set(s * 0.05, 0.2, 0.02); body.add(wg); this.wings.push(wg); }
  }
  // one look for one animal, driven by what the rules say it's doing
  function Look(b) { var d = b.kind === "doe" || b.kind === "stag" || b.kind === "hart"; this.b = b; this.v = d ? new Deer(b.kind) : b.kind === "rabbit" ? new Rabbit() : new Grouse(); this.deer = d; this.mesh = this.v.mesh; this.t = Math.random() * 9; this.pitch = 0; }
  Look.prototype.tick = function (dt, W) {
    var b = this.b, m = this.mesh, v = this.v, big = b.kind === "hart" ? 1.1 : 1; this.t += dt; m.position.set(b.x, b.y + b.up, b.z); m.rotation.y = b.h; m.scale.setScalar(big);
    if (this.deer) { if (b.st === "down") v.play("die", 1, true); else if (b.v > 3.2) v.play("run", b.v / (b.kind === "doe" ? 9 : 11)); else if (b.v > 0.15) v.play("walk", b.v / 1.1); else if (b.act === "eat") v.play("eat"); else v.play(b.st === "alert" ? "idle" : "look"); v.tick(dt);
      var gx = W.o.ground(b.x + Math.sin(b.h) * 0.5, b.z + Math.cos(b.h) * 0.5) - W.o.ground(b.x - Math.sin(b.h) * 0.5, b.z - Math.cos(b.h) * 0.5); this.pitch += (Math.atan2(-gx, 1) - this.pitch) * Math.min(1, dt * 6); m.rotation.order = "YXZ"; m.rotation.x = this.pitch; }
    else if (b.kind === "rabbit") { var run = b.st === "flee", hop = b.v > 0.1 ? Math.abs(Math.sin(this.t * (run ? 13 : 7))) : 0, up = b.st === "alert" || b.act === "look"; v.body.position.y = hop * (run ? 0.16 : 0.06); v.body.rotation.x = b.v > 0.1 ? -Math.sin(this.t * (run ? 26 : 14)) * 0.22 : up ? -0.45 : 0; v.head.rotation.x = b.st === "down" ? 0.3 : up ? 0.4 : b.act === "eat" ? 0.45 + Math.sin(this.t * 14) * 0.06 : 0; if (b.st === "down") { v.body.rotation.z = 1.5; v.body.rotation.x = 0; v.body.position.y = 0.05; } }
    else { var f = b.st === "fly"; v.wings.forEach(function (w, i) { w.rotation.z = f ? (i ? -1 : 1) * Math.sin(b.fly * 38) * (b.fly % 2.4 < 1.7 ? 1.0 : 0.15) : (i ? -1 : 1) * 1.35; w.scale.setScalar(f ? 1.5 : 0.8); }); v.body.rotation.x = b.st === "down" ? 0 : b.act === "eat" && !f ? 0.35 + Math.max(0, Math.sin(this.t * 6)) * 0.5 : f ? -0.25 : 0; v.body.rotation.z = b.st === "down" ? 1.6 : 0; v.body.position.y = b.st === "down" ? -0.06 : b.v > 0.1 && !f ? Math.abs(Math.sin(this.t * 10)) * 0.025 : 0; }
  };

  // ── the wood ──
  function treeShapes(rnd) {
    var bark = "#5b4431", oak = function (a, b, c) { var L = [[new THREE.CylinderGeometry(0.24, 0.4, 5.2, 8, 3), bark, [0, 2.5, 0], 0, 1, 0, 0], [new THREE.CylinderGeometry(0.40, 0.62, 0.7, 8), bark, [0, 0.25, 0]], [new THREE.CylinderGeometry(0.07, 0.15, 2.4, 6), bark, [0.75, 4.6, 0.1], [0, 0, -0.85]], [new THREE.CylinderGeometry(0.07, 0.14, 2.2, 6), bark, [-0.6, 4.9, -0.35], [0.5, 0, 0.8]]];
      [[0, 6.9, 0, 2.3, a], [1.7, 5.9, 0.4, 1.6, b], [-1.5, 6.1, -0.6, 1.7, c], [0.3, 6.0, 1.7, 1.45, b], [-0.2, 6.2, -1.7, 1.5, a], [0.5, 8.3, 0.3, 1.5, c]].forEach(function (q) { L.push([new THREE.IcosahedronGeometry(1, 1), q[4], [q[0], q[1], q[2]], [q[0], q[1], 0], [q[3], q[3] * 0.78, q[3]], 0, 0.34]); }); return glue(L); };
    var pine = function () { var L = [[new THREE.CylinderGeometry(0.12, 0.34, 7, 7), "#6a4a34", [0, 3.4, 0]]]; [[3.6, 2.0, 2.3, "#2f5638"], [5.0, 1.7, 2.2, "#35603c"], [6.4, 1.3, 2.0, "#3b6a41"], [7.7, 0.9, 1.8, "#437448"]].forEach(function (q) { L.push([new THREE.ConeGeometry(q[1], q[2], 9), q[3], [0, q[0] + 0.5, 0], [0, q[0], 0], 1, 0, 0.3]); }); return glue(L); };
    var birch = function () { var L = [[new THREE.CylinderGeometry(0.11, 0.2, 6, 7), "#cfc8ba", [0, 3, 0]]]; for (var i = 0; i < 9; i++) L.push([new THREE.CylinderGeometry(0.205 - i * 0.01, 0.207 - i * 0.01, 0.05, 7), "#3d372f", [0, 0.5 + i * 0.6, 0], [0, i * 2, 0.06]]); [[0, 6.4, 0, 1.35, "#9caf4e"], [0.8, 5.5, 0.3, 0.95, "#aab84f"], [-0.7, 5.7, -0.4, 1.0, "#8fa548"], [0.1, 7.5, 0.1, 0.9, "#b2be5a"]].forEach(function (q) { L.push([new THREE.IcosahedronGeometry(1, 1), q[4], [q[0], q[1], q[2]], [q[0], 0, 0], [q[3], q[3] * 1.05, q[3]], 0, 0.3]); }); return glue(L); };
    return [oak("#4f7a35", "#5c8a3a", "#456e32"), pine(), birch(), oak("#a8772c", "#bd8a34", "#96692c")];
  }
  function brushShape() { var L = []; for (var i = 0; i < 9; i++) { var a = i * 2.4, r = 0.25 + (i % 3) * 0.28; L.push([new THREE.IcosahedronGeometry(1, 1), ["#4c7434", "#5a8438", "#3f652f"][i % 3], [Math.cos(a) * r, 0.38 + (i % 4) * 0.08, Math.sin(a) * r], [a, i, 0], [0.42, 0.42, 0.42], 0, 0.35]); } return glue(L); }
  function tuft(tall, a, b) { var P = [], N = [], C = [], ca = lin(a), cb = lin(b); for (var i = 0; i < 8; i++) { var t = i * 2.4 + 0.2, rr = 0.04 + i * 0.016, x = Math.cos(t) * rr, z = Math.sin(t) * rr, w = 0.011, h = tall * (0.7 + (i % 3) * 0.2), lx = Math.cos(t) * tall * 0.35, lz = Math.sin(t) * tall * 0.35; P.push(x - Math.sin(t) * w, -0.02, z + Math.cos(t) * w, x + Math.sin(t) * w, -0.02, z - Math.cos(t) * w, x + lx, h, z + lz); for (var k = 0; k < 3; k++) { N.push(0, 1, 0); var c = k < 2 ? ca : cb; C.push(c.r, c.g, c.b); } } var g = new THREE.BufferGeometry(); g.setAttribute("position", new THREE.Float32BufferAttribute(P, 3)); g.setAttribute("normal", new THREE.Float32BufferAttribute(N, 3)); g.setAttribute("color", new THREE.Float32BufferAttribute(C, 3)); return g; }
  // grass that leans with the wind (the wind you hunt by)
  function windy(u) { var m = new THREE.MeshLambertMaterial({ vertexColors: true, side: THREE.DoubleSide }); m.onBeforeCompile = function (s) { s.uniforms.uW = u.w; s.uniforms.uT = u.t; s.vertexShader = "uniform vec2 uW; uniform float uT;\n" + s.vertexShader.replace("#include <project_vertex>", "vec4 mvPosition = vec4(transformed, 1.0);\n#ifdef USE_INSTANCING\n mvPosition = instanceMatrix * mvPosition;\n#endif\n vec4 wp = modelMatrix * mvPosition; float hh = max(0.0, position.y); float g = 0.55 + 0.45 * sin(uT * 2.1 + wp.x * 0.35 * uW.x + wp.z * 0.35 * uW.y - uT); mvPosition.xz += uW * hh * hh * 0.75 * g; mvPosition = modelViewMatrix * mvPosition; gl_Position = projectionMatrix * mvPosition;"); }; return m; }

  // ── the bow ── its own +z is where it points; the string follows the drawing hand
  function Bow(col) {
    var g = this.g = new THREE.Group(), L = [], prev = null, n = 14; for (var i = 0; i <= n; i++) { var u = i / n * 2 - 1, p = [0, u * 0.74, -0.24 * u * u + (Math.abs(u) > 0.85 ? (Math.abs(u) - 0.85) * 0.5 : 0)]; if (prev) { var dy = p[1] - prev[1], dz = p[2] - prev[2], l = Math.hypot(dy, dz), th = 0.017 * (1.15 - Math.abs(u) * 0.6); L.push([new THREE.CylinderGeometry(th, th, l * 1.08, 6), col || "#7a4e28", [0, (p[1] + prev[1]) / 2, (p[2] + prev[2]) / 2], [Math.atan2(dz, dy), 0, 0], [0.9, 1, 1.5]]); } prev = p; }
    L.push([new THREE.CylinderGeometry(0.022, 0.022, 0.15, 7), "#3a2416", [0, 0, 0.0], 0, [1, 1, 1.4]]); g.add(new THREE.Mesh(glue(L), mat)); this.tip = [0.74, -0.165];
    this.sg = new THREE.BufferGeometry(); this.sg.setAttribute("position", new THREE.BufferAttribute(new Float32Array(9), 3)); this.s = new THREE.Line(this.sg, new THREE.LineBasicMaterial({ color: 0xf0e6d0 })); this.s.frustumCulled = false; g.add(this.s); this.arrow = new THREE.Mesh(arrowG(), mat); g.add(this.arrow); this.set(0, false);
  }
  Bow.prototype.set = function (pull, nocked) { var z = -0.17 - pull * 0.50, a = this.sg.attributes.position.array, t = this.tip, flex = pull * 0.07; a[0] = 0; a[1] = t[0] - flex; a[2] = t[1] - flex; a[3] = 0; a[4] = 0; a[5] = z; a[6] = 0; a[7] = -t[0] + flex; a[8] = t[1] - flex; this.sg.attributes.position.needsUpdate = true; this.arrow.visible = nocked; this.arrow.position.set(0.015, 0, z); this.nock = z; };
  var _ag = null; function arrowG() { return _ag = _ag || glue([[new THREE.CylinderGeometry(0.006, 0.006, 0.78, 5), "#c8a878", [0, 0, 0.39], [Math.PI / 2, 0, 0]], [new THREE.ConeGeometry(0.014, 0.05, 5), "#b8c0c8", [0, 0, 0.80], [Math.PI / 2, 0, 0]], [new THREE.BoxGeometry(0.002, 0.05, 0.12), "#e8e0d0", [0, 0.02, 0.08]], [new THREE.BoxGeometry(0.05, 0.002, 0.12), "#c83a2c", [0.0, 0, 0.08]]]); }

  // ── the fire ── stones, logs, tongues of flame, sparks, smoke and a light
  var puff = null; function puffT() { if (puff) return puff; var c = document.createElement("canvas"); c.width = c.height = 64; var x = c.getContext("2d"), g = x.createRadialGradient(32, 32, 0, 32, 32, 32); g.addColorStop(0, "rgba(255,255,255,1)"); g.addColorStop(0.4, "rgba(255,255,255,.5)"); g.addColorStop(1, "rgba(255,255,255,0)"); x.fillStyle = g; x.fillRect(0, 0, 64, 64); return puff = new THREE.CanvasTexture(c); }
  function Fire() {
    var g = this.g = new THREE.Group(), L = [], i, a; for (i = 0; i < 10; i++) { a = i / 10 * 6.283; L.push([new THREE.IcosahedronGeometry(0.13 + (i % 3) * 0.02, 0), ["#7a766c", "#6c685f", "#8a857a"][i % 3], [Math.cos(a) * 0.5, 0.06, Math.sin(a) * 0.5], [a, a * 2, 0], [1, 0.75, 1]]); } L.push([new THREE.CylinderGeometry(0.44, 0.44, 0.03, 14), "#241d18", [0, 0.012, 0]]);
    for (i = 0; i < 6; i++) { a = i * 1.047; L.push([new THREE.CylinderGeometry(0.045, 0.055, 0.62, 6), i % 2 ? "#4e3421" : "#3a261a", [Math.cos(a) * 0.17, 0.19, Math.sin(a) * 0.17], [Math.sin(a) * 0.95 * -1, 0, Math.cos(a) * 0.95]]); } g.add(new THREE.Mesh(glue(L), flatM)); this.f = []; this.t = 0;
    var mk = function (c, o, add) { return new THREE.Sprite(new THREE.SpriteMaterial({ map: puffT(), color: c, transparent: true, opacity: o, depthWrite: false, blending: add ? THREE.AdditiveBlending : THREE.NormalBlending })); };
    for (i = 0; i < 16; i++) { var s = mk(0xffa030, 0, true); g.add(s); this.f.push({ s: s, t: i / 16, k: i % 4 }); } this.sm = []; for (i = 0; i < 7; i++) { s = mk(0xa8a49c, 0, false); g.add(s); this.sm.push({ s: s, t: i / 7 }); } this.sp = []; for (i = 0; i < 8; i++) { s = mk(0xffd070, 0, true); s.scale.setScalar(0.035); g.add(s); this.sp.push({ s: s, t: Math.random(), a: 0 }); }
    this.light = new THREE.PointLight(0xff8a38, 1, 11, 1.6); this.light.position.y = 0.9; g.add(this.light);
  }
  Fire.prototype.tick = function (dt, night, wx, wz, k) {   // k: 1 burning well, down to 0 cold
    this.t += dt; var T = this.t; this.f.forEach(function (p) { p.t += dt * (1.15 + p.k * 0.2); if (p.t > 1) { p.t -= 1; p.x = (Math.random() - 0.5) * 0.26; p.z = (Math.random() - 0.5) * 0.26; } var u = p.t, sz = (0.5 * (1 - u) + 0.1) * (0.6 + 0.4 * k); p.s.position.set((p.x || 0) * (1 - u) + wx * u * u * 0.25, 0.14 + u * 0.95 * (0.35 + 0.65 * k), (p.z || 0) * (1 - u) + wz * u * u * 0.25); p.s.scale.set(sz * 0.75, sz * 1.35, 1); p.s.material.color.setRGB(1, 0.72 - u * 0.5, 0.26 - u * 0.24); p.s.material.opacity = Math.sin(Math.PI * Math.min(1, u * 1.15 + 0.1)) * 0.75 * k; });
    this.sm.forEach(function (p) { p.t += dt * 0.2; if (p.t > 1) p.t -= 1; var u = p.t; p.s.position.set(wx * u * 1.7 + Math.sin(u * 6 + T) * 0.1, 0.9 + u * 3, wz * u * 1.7); p.s.scale.setScalar(0.3 + u * 1.3); p.s.material.opacity = Math.sin(Math.PI * u) * 0.2 * (0.3 + 0.7 * k); });
    this.sp.forEach(function (p) { p.t += dt * 0.9; if (p.t > 1) { p.t = 0; p.a = Math.random() * 6.28; } p.s.position.set(Math.cos(p.a) * 0.3 * p.t + wx * p.t * 0.5, 0.3 + p.t * 1.7, Math.sin(p.a) * 0.3 * p.t + wz * p.t * 0.5); p.s.material.opacity = (1 - p.t) * k; });
    this.light.intensity = (0.5 + night * 2.1) * k * (0.86 + 0.09 * Math.sin(T * 17) + 0.06 * Math.sin(T * 29)); };
  window.HV = { Look: Look, Bow: Bow, Fire: Fire, glue: glue, mat: mat, flatM: flatM, treeShapes: treeShapes, brushShape: brushShape, tuft: tuft, windy: windy, arrowG: arrowG, puff: puffT, sph: sph };
})();
