// The hunt, the fire and the pan: the rules alone (no drawing). Kept in step with Assets/Luminar/Scripts/LuminarHuntRules.cs.
// Metres and seconds; a heading h looks along (sin h, cos h). The wood itself is handed in: ground(x,z), trunks [{x,z,r,h}],
// brush [{x,z,r}] and a half-size.
//   SENSES: every animal watches, listens and smells. What it makes of you is one number, its wariness (0..1):
//     at 0.4 it lifts its head and looks your way; at 1 it goes. Hold still and it settles again.
//   ARROWS: a shaft is swept along its whole path each step against the animal's real shape, so it can't pass through one
//     between frames and can't sail over one it was plainly aimed at (what spoiled the hunt in the browser game).
(function (root) {
  "use strict";
  var K = {
    //        body: height of its middle, half length, thickness; the head; how far it sees; how fast it goes; meat
    doe:    { y: 0.80, L: 0.44, r: 0.21, hy: 1.16, hz: 0.60, hr: 0.14, sight: 48, run: 10.5, walk: 1.1, meat: "venison", n: 2, name: "doe" },
    stag:   { y: 1.02, L: 0.56, r: 0.27, hy: 1.50, hz: 0.76, hr: 0.18, sight: 54, run: 11.5, walk: 1.2, meat: "venison", n: 3, name: "stag" },
    rabbit: { y: 0.15, L: 0.13, r: 0.12, hy: 0.26, hz: 0.18, hr: 0.09, sight: 26, run: 8.0, walk: 0.9, meat: "rabbitMeat", n: 1, name: "rabbit" },
    grouse: { y: 0.18, L: 0.12, r: 0.13, hy: 0.30, hz: 0.15, hr: 0.07, sight: 22, run: 9.0, walk: 0.5, meat: "fowl", n: 1, name: "grouse", bird: 1 },
    // the pond's ducks; and what goes over: geese high in their arrowhead, ducks lower and fast, wood pigeons just above the trees. pad: a little room given to a moving mark
    duck:   { y: 0.12, L: 0.16, r: 0.13, hy: 0.26, hz: 0.22, hr: 0.07, sight: 30, run: 11.5, walk: 0.45, meat: "fowl", n: 1, name: "duck", bird: 1, pad: 0.10 },
    goose:  { y: 0.0, L: 0.28, r: 0.17, hy: 0.06, hz: 0.52, hr: 0.08, sight: 0, run: 12, walk: 0, meat: "fowl", n: 2, name: "goose", bird: 1, pad: 0.16 },
    pigeon: { y: 0.0, L: 0.12, r: 0.10, hy: 0.03, hz: 0.17, hr: 0.05, sight: 0, run: 13, walk: 0, meat: "fowl", n: 1, name: "wood pigeon", bird: 1, pad: 0.14 },
    hart:   { y: 1.02, L: 0.56, r: 0.27, hy: 1.50, hz: 0.76, hr: 0.18, sight: 60, run: 12.0, walk: 1.0, meat: null, n: 0, name: "White Hart" },
    fox:    { y: 0.33, L: 0.25, r: 0.13, hy: 0.44, hz: 0.40, hr: 0.10, sight: 34, run: 8.8, walk: 0.85, meat: null, n: 0, name: "fox", skin: "fox", skins: 1 },
    // the two that turn on you. hp: a clean shaft takes 2, one further back 1. reach: how close they bite from; hurts: what it costs you
    wolf:   { y: 0.62, L: 0.44, r: 0.20, hy: 0.80, hz: 0.76, hr: 0.16, sight: 52, run: 8.0, walk: 1.25, meat: null, n: 0, name: "wolf", skin: "wolf", skins: 1, wild: 1, hp: 2, reach: 1.25, hurts: 13 },
    bear:   { y: 1.00, L: 0.62, r: 0.50, hy: 1.20, hz: 1.05, hr: 0.27, sight: 34, run: 7.6, walk: 1.3, meat: null, n: 0, name: "bear", skin: "bear", skins: 2, wild: 1, hp: 7, reach: 1.6, hurts: 32 }
  };
  var G = 9.8, ALERT = 0.4, FULL = 0.9;   // FULL: seconds to a full draw
  function clamp(v, a, b) { return v < a ? a : v > b ? b : v; }
  function wrap(a) { while (a > Math.PI) a -= 2 * Math.PI; while (a < -Math.PI) a += 2 * Math.PI; return a; }
  function turn(h, to, by) { return h + clamp(wrap(to - h), -by, by); }

  function Wood(o, rnd) { this.o = o; this.rnd = rnd || Math.random; this.beasts = []; this.arrows = []; this.wind = { a: this.rnd() * 6.283, s: 0.7, to: this.rnd() * 6.283 }; this.t = 0; this.log = []; this.next = 1; }
  Wood.prototype = {
    // ── the wood ──
    trunkAt: function (x, z, pad) { var T = this.near(x, z), i; for (i = 0; i < T.length; i++) { var q = T[i]; if ((x - q.x) * (x - q.x) + (z - q.z) * (z - q.z) < (q.r + pad) * (q.r + pad)) return q; } return null; },
    near: function (x, z) {   // trunks by 8 m squares, so nobody looks through them all
      if (!this.grid) { this.grid = {}; for (var i = 0; i < this.o.trunks.length; i++) { var q = this.o.trunks[i]; for (var a = -1; a < 2; a++) for (var b = -1; b < 2; b++) { var k = (Math.floor(q.x / 8) + a) + "," + (Math.floor(q.z / 8) + b); (this.grid[k] = this.grid[k] || []).push(q); } } }
      return this.grid[Math.floor(x / 8) + "," + Math.floor(z / 8)] || [];
    },
    inBrush: function (x, z) { var B = this.o.brush; for (var i = 0; i < B.length; i++) if ((x - B[i].x) * (x - B[i].x) + (z - B[i].z) * (z - B[i].z) < B[i].r * B[i].r) return true; return false; },
    screened: function (ax, az, bx, bz) {   // a trunk between them hides one from the other
      var dx = bx - ax, dz = bz - az, d = Math.sqrt(dx * dx + dz * dz), n = Math.ceil(d / 0.8); for (var i = 1; i < n; i++) { var u = i / n; if (u * d > 1 && (1 - u) * d > 1 && this.trunkAt(ax + dx * u, az + dz * u, 0.0)) return true; } return false; },

    // ── the animals ──
    add: function (kind, x, z) { var b = { id: this.next++, kind: kind, k: K[kind], x: x, z: z, y: this.o.ground(x, z), up: 0, h: this.rnd() * 6.283, hx: x, hz: z, st: "graze", act: "eat", t: 2 + this.rnd() * 6, w: 0, v: 0, seen: 0, gone: 0, hp: K[kind].hp || 1 }; this.beasts.push(b); return b; },
    place: function (kind, n, P, far) {   // a few together, well away from him, where there's room
      for (var t = 0; t < 80; t++) { var a = this.rnd() * 6.283, d = (far || 38) + this.rnd() * 34, x = P.x + Math.sin(a) * d, z = P.z + Math.cos(a) * d; if (Math.abs(x) > this.o.half - 8 || Math.abs(z) > this.o.half - 8 || this.trunkAt(x, z, 1.4)) continue; if (this.o.keep && this.o.keep(x, z)) continue;
        var got = []; for (var i = 0; i < n; i++) { var bx = x + (i ? (this.rnd() - 0.5) * 9 : 0), bz = z + (i ? (this.rnd() - 0.5) * 9 : 0); if (this.trunkAt(bx, bz, 0.8)) continue; got.push(this.add(kind === "deer" ? (i ? "doe" : "stag") : kind, bx, bz)); } return got; }
      return [];
    },
    // ducks on the pond; and a flight going over, from beyond the trees on one side to beyond them on the other
    ducks: function (n) { var p = this.o.pond, a = this.rnd() * 6.283, r = 1 + this.rnd() * (p.r - 4), got = []; for (var i = 0; i < n; i++) { var b = this.add("duck", p.x + Math.sin(a) * r + (this.rnd() - 0.5) * 3, p.z + Math.cos(a) * r + (this.rnd() - 0.5) * 3); b.swim = true; b.y = p.y; b.hen = i % 2 === 1; got.push(b); } return got; },
    flight: function (kind, n, P) { var h = this.rnd() * 6.283, off = (this.rnd() - 0.5) * 26, sx = Math.sin(h), cx = Math.cos(h), x0 = P.x - sx * 78 + cx * off, z0 = P.z - cx * 78 - sx * off, band = this.next, got = [], base = this.o.ground(P.x, P.z) + (kind === "goose" ? 15 + this.rnd() * 5 : kind === "duck" ? 12 + this.rnd() * 3 : 10.5 + this.rnd() * 2), fast = kind === "goose" ? 11 : kind === "duck" ? 14 : 12;
      for (var i = 0; i < n; i++) { var side = i % 2 ? 1 : -1, k = Math.ceil(i / 2), back = kind === "goose" ? k * 1.7 : kind === "duck" ? k * 1.3 + this.rnd() : this.rnd() * 5, wide = kind === "goose" ? side * k * 1.5 : kind === "duck" ? side * k * 1.1 : (this.rnd() - 0.5) * 5, b = this.add(kind, x0 - sx * back + cx * wide, z0 - cx * back - sx * wide); b.st = "pass"; b.act = "fly"; b.h = h; b.v = b.fast = fast; b.high = base + (kind === "goose" ? 0 : (this.rnd() - 0.5) * 1.6); b.up = b.high; b.y = 0; b.fly = this.rnd() * 0.4; b.band = band; b.hen = i % 2 === 1; got.push(b); } this.log.push({ e: "over", kind: kind, n: n, b: got[0] }); return got; },
    // the bird in the sky nearest to where he's pointing (within a hand's breadth), and where to aim so the shaft meets it
    aloft: function (o, d, sp, keep) { var best = null, bd = 0.42; for (var i = 0; i < this.beasts.length; i++) { var b = this.beasts[i]; if (b.up < 1 || b.st === "drop" || b.st === "down") continue; var x = b.x - o.x, y = b.y + b.up - o.y, z = b.z - o.z, l = Math.sqrt(x * x + y * y + z * z), a = Math.acos(clamp((x * d.x + y * d.y + z * d.z) / l, -1, 1)); if (b === keep && a < 0.55) a *= 0.25; if (l < 62 && a < bd) { bd = a; best = { b: b, d: l }; } } if (!best) return null; var q = best.b, t = best.d / sp; for (i = 0; i < 3; i++) { var X = q.x + Math.sin(q.h) * q.v * t, Z = q.z + Math.cos(q.h) * q.v * t, Y = q.y + q.up + (q.k.y || 0); t = Math.sqrt((X - o.x) * (X - o.x) + (Y - o.y) * (Y - o.y) + (Z - o.z) * (Z - o.z)) / (sp * 0.97); } best.x = X; best.y = Y; best.z = Z; best.d = t * sp; return best; },
    // what one animal makes of him this instant: how fast its wariness climbs (0 = nothing)
    sense: function (b, P) {
      var dx = P.x - b.x, dz = P.z - b.z, d = Math.sqrt(dx * dx + dz * dz) + 0.01, k = b.k, rate = 0;
      var stance = P.crouch ? 0.42 : 1, move = P.speed < 0.15 ? 0.3 : P.speed < 1.7 ? 0.6 : P.speed < 3.6 ? 1 : 1.6, cover = P.brush ? (P.crouch ? 0.22 : 0.6) : 1;
      if (d < k.sight) { var off = Math.abs(wrap(Math.atan2(dx, dz) - b.h)), cone = off < 1.2 ? 1 : off < 2.35 ? 0.65 : 0.12, head = b.act === "eat" ? 0.4 : 1, near = 1 - d / k.sight;
        if (!this.screened(P.x, P.z, b.x, b.z)) rate += 1.9 * stance * move * cover * cone * head * near * near; }
      var noise = P.speed < 0.15 ? 0 : P.crouch ? 3.2 : P.speed < 1.7 ? 6 : P.speed < 3.6 ? 14 : 30; if (P.brush) noise *= 1.35; if (d < noise) rate += 1.4 * (1 - d / noise);
      var down = (-(dx / d) * Math.sin(this.wind.a) - (dz / d) * Math.cos(this.wind.a)); if (down > 0.6 && d < 42) rate += 0.2 * this.wind.s * (down - 0.6) / 0.4 * (1 - d / 42);   // his scent on the wind
      if (d < 3.5) rate += 1.2; return rate;
    },
    bolt: function (b, P, why) { if (b.st === "flee" || b.st === "fly" || b.st === "down") return; if (b.st === "pass" || b.st === "drop") return; if (b.k.wild) { this.rouse(b, why); return; } b.st = b.k.bird ? "fly" : "flee"; b.act = "run"; b.w = 1; b.h0 = Math.atan2(b.x - P.x, b.z - P.z) + (this.rnd() - 0.5) * 0.8; b.t = b.kind === "rabbit" ? 3 + this.rnd() * 1.5 : 5 + this.rnd() * 2; b.fly = 0; this.log.push({ e: "bolt", b: b, why: why });
      for (var i = 0; i < this.beasts.length; i++) { var c = this.beasts[i]; if (c !== b && c.k.meat && c.k.meat === b.k.meat && (c.st === "graze" || c.st === "alert") && Math.hypot(c.x - b.x, c.z - b.z) < 16) { c.w = Math.max(c.w, 0.99); c.st = "alert"; c.t = 0.25 + this.rnd() * 0.5; c.scared = true; } } },
    // ── wolves and bears ── when one has had enough of you it doesn't run. A bear stands and warns you first: back away and it lets you go. Then it comes, straight
    // and fast, and can't turn once it's close: step aside, and shoot while it gathers itself. Wolves go round you, and come in one at a time. None will come near a fire.
    rouse: function (b, why) { if (b.st === "wild" || b.st === "down") return; var self = this; (b.kind === "wolf" ? this.beasts.filter(function (c) { return c.kind === "wolf" && c.st !== "down" && c.st !== "flee" && Math.hypot(c.x - b.x, c.z - b.z) < 45; }) : [b]).forEach(function (c, i) { c.st = "wild"; c.w = 1; c.scared = false; c.mode = "warn"; c.angry = why !== "seen"; c.t = c.kind === "bear" ? (c.angry ? 0.5 : 2.6) : 0.9 + i * 0.35; c.act = "growl"; c.side9 = i % 2 ? -1 : 1; c.slot = i; }); this.nextGo = this.t + 2.2; this.log.push({ e: "wild", b: b, why: why }); },
    calm: function (b) { b.st = "graze"; b.act = "look"; b.t = 5; b.w = 0.25; b.mode = null; b.hx = b.x; b.hz = b.z; },
    pack: function () { return this.beasts.filter(function (b) { return b.kind === "wolf" && b.st === "wild"; }); },
    stepWild: function (b, P, dt) { var k = b.k, dx = P.x - b.x, dz = P.z - b.z, d = Math.hypot(dx, dz), to = Math.atan2(dx, dz), r = this.rnd, F = this.o.fire && this.o.fire(), hot = F && Math.hypot(F.x - P.x, F.z - P.z) < 7, off = Math.abs(wrap(to - b.h)); b.t -= dt; if (b.flinch > 0) { b.flinch -= dt; b.act = "flinch"; return 0; }
      if (d > 62 || P.down) { this.calm(b); return 0; }
      if (b.mode === "warn") { b.act = "growl"; b.h = turn(b.h, to, 3 * dt); if (b.kind === "bear" && !b.angry && d > 21) { this.calm(b); this.log.push({ e: "let", b: b }); return 0; } if (b.t <= 0) { if (b.kind === "bear") { b.mode = "charge"; this.log.push({ e: "charge", b: b }); } else b.mode = "ring"; b.t = 6; } return 0; }
      if (b.mode === "ring") { b.act = "run"; var R = hot ? 11 : 8.5, me = Math.atan2(-dx, -dz), w = me + b.side9 * 0.55, gx = P.x + Math.sin(w) * R, gz = P.z + Math.cos(w) * R; if (r() < dt * 0.12) b.side9 = -b.side9; this.pack().forEach(function (c) { if (c !== b && c.mode === "ring" && Math.hypot(c.x - b.x, c.z - b.z) < 3.4) b.side9 = wrap(Math.atan2(b.x - P.x, b.z - P.z) - Math.atan2(c.x - P.x, c.z - P.z)) > 0 ? 1 : -1; });
        b.h = turn(b.h, Math.atan2(gx - b.x, gz - b.z), 5 * dt); if (!hot && this.t > (this.nextGo || 0) && d < 15) { this.nextGo = this.t + 2.0 + r() * 1.6; b.mode = "charge"; b.t = 3; this.log.push({ e: "charge", b: b }); } return d > R + 5 ? k.run : 4.4; }
      if (b.mode === "charge") { b.act = "run"; if (hot && d < 9) { b.mode = b.kind === "bear" ? "warn" : "away"; b.t = b.kind === "bear" ? 2.5 : 1.2; b.angry = true; b.h0 = b.h + Math.PI; return 0; } var near = b.kind === "bear" ? 7.0 : 4.0; b.h = turn(b.h, to, (d > near ? 3.2 : 0.22) * dt); b.close = d < near || b.close;
        if (d < k.reach && off < 0.8) { b.mode = "bite"; b.t = b.kind === "bear" ? 0.95 : 0.6; b.act = "bite"; b.close = false; this.log.push({ e: "bite", b: b, n: k.hurts }); return 0; } if (b.close && off > 1.3 && d > 1.2 || b.t < -3) { b.mode = "past"; b.t = b.kind === "bear" ? 1.7 : 0.7; b.close = false; return k.run * 0.4; } return k.run; }
      if (b.mode === "bite") { b.act = "bite"; if (b.t <= 0) { b.mode = b.kind === "bear" ? "past" : "away"; b.t = b.kind === "bear" ? 1.5 : 1.1; b.h0 = to + Math.PI + (r() - 0.5); } return 0; }
      if (b.mode === "past") { b.act = b.v > 1 ? "run" : "growl"; if (b.v < 2.5) b.h = turn(b.h, to, 2.4 * dt); if (b.t <= 0) { b.mode = b.kind === "bear" ? "charge" : "away"; b.t = b.kind === "bear" ? 6 : 1; b.h0 = to + Math.PI + (r() - 0.5); if (b.kind === "bear") this.log.push({ e: "charge", b: b }); } return 0; }
      b.act = "run"; b.h = turn(b.h, b.h0, 6 * dt); if (b.t <= 0 || d > 11) { b.mode = "ring"; b.t = 5; } return k.run * 0.85; },
    stepBeast: function (b, P, dt) {
      if (b.st === "down") { b.gone += dt; return; }
      if (b.st === "drop") { b.vy -= G * dt; b.up += b.vy * dt; b.v *= Math.exp(-0.9 * dt); var hf = this.o.half - 4, ny0 = b.y; b.x = clamp(b.x + Math.sin(b.h) * b.v * dt, -hf, hf); b.z = clamp(b.z + Math.cos(b.h) * b.v * dt, -hf, hf); b.y = this.floor(b); b.up += ny0 - b.y; b.spin = (b.spin || 0) + dt; if (b.up <= 0) this.lie(b); return; }
      if (b.st === "pass") { b.fly += dt; b.v += (b.fast - b.v) * Math.min(1, dt); if (b.off) b.off(b, dt); b.x += Math.sin(b.h) * b.v * dt; b.z += Math.cos(b.h) * b.v * dt; b.up += (b.high + 0.35 * Math.sin(b.fly * 1.3 + b.id) - b.up) * Math.min(1, dt * 0.8); b.y = 0; if (b.fly > 8 && Math.hypot(b.x - P.x, b.z - P.z) > 105 || b.fly > 40) b.out = true; return; }
      var k = b.k, d = Math.hypot(P.x - b.x, P.z - b.z), r = this.rnd, want = 0;
      if (b.st === "graze" || b.st === "alert") {
        var s = this.sense(b, P); b.w = clamp(b.w + (s - (b.st === "alert" ? 0.10 : 0.12)) * dt, 0, 1); b.seen = s;
        if (P.night && b.kind === "wolf" && d < 46) b.w = Math.min(1, b.w + 0.2 * dt); if (b.w >= 1) { this.bolt(b, P, "seen"); return; }
        if (b.st === "graze" && b.w > ALERT) { b.st = "alert"; b.act = "look"; b.t = 3 + r() * 2; this.log.push({ e: "alert", b: b }); }
        if (b.st === "alert") { b.t -= dt; if (b.scared && b.t <= 0) { b.scared = false; this.bolt(b, P, "herd"); return; } if (!b.k.bird) b.h = turn(b.h, Math.atan2(P.x - b.x, P.z - b.z), 1.6 * dt); if (!b.scared && b.w < 0.18 && b.t <= 0) { b.st = "graze"; b.act = "eat"; b.t = 3 + r() * 4; } }
        else { b.t -= dt;
          if (b.t <= 0) { var q = r(); b.act = b.act === "eat" ? (q < 0.55 ? "look" : "walk") : "eat"; b.t = b.act === "eat" ? 4 + r() * 6 : b.act === "look" ? 1.4 + r() * 1.8 : 2.5 + r() * 4; if (b.act === "walk") b.to = Math.hypot(b.x - b.hx, b.z - b.hz) > 11 ? Math.atan2(b.hx - b.x, b.hz - b.z) : b.h + (r() - 0.5) * 2.4; }
          if (b.act === "walk" || b.swim) { if (b.swim) { var pd = this.o.pond, out = Math.hypot(b.x - pd.x, b.z - pd.z) > pd.r - 2; if (out) b.to = Math.atan2(pd.x - b.x, pd.z - b.z); if (b.to === undefined) b.to = b.h; } b.h = turn(b.h, b.to, 1.5 * dt); want = k.walk * (b.act === "walk" ? 1 : 0.35); } }
      } else if (b.st === "wild") { want = this.stepWild(b, P, dt); if (b.act === "bite" || b.act === "flinch") b.v *= Math.exp(-8 * dt); else if (want === 0) b.v *= Math.exp(-2.2 * dt);
      } else if (b.st === "flee") { b.t -= dt; want = k.run * (b.hurt ? 0.62 : 1); if (b.kind === "rabbit") { b.zig = (b.zig || 0) - dt; if (b.zig <= 0) { b.zig = 0.35 + r() * 0.4; b.zag = (r() - 0.5) * 1.9; } }
        var to = b.h0 + (b.zag || 0); b.h = turn(b.h, to, (b.kind === "rabbit" ? 9 : 5) * dt);
        if (b.hurt) { b.hurt -= dt; if (b.hurt <= 0) { this.lie(b); return; } b.track = (b.track || 0) + k.run * 0.62 * dt; if (b.track > 1.5) { b.track = 0; this.log.push({ e: "track", x: b.x, z: b.z, h: b.h, b: b }); } }
        else if (b.t <= 0 && d > 30) { b.st = "graze"; b.act = "look"; b.t = 4; b.w = 0.35; b.hx = b.x; b.hz = b.z; }
      } else if (b.st === "fly") { b.fly += dt; b.v += (k.run - b.v) * Math.min(1, dt * 4); b.h = turn(b.h, b.h0, 3 * dt); b.x += Math.sin(b.h) * b.v * dt; b.z += Math.cos(b.h) * b.v * dt; if (b.kind === "duck") { if (b.fly < 7) b.h0 += (b.turn = b.turn || (this.rnd() < 0.5 ? -1 : 1)) * 0.33 * dt; b.up += (b.fly < 2.2 ? 3.6 : b.fly < 4 ? 1.4 : 0.3) * dt; } else b.up += (b.fly < 0.9 ? 5.2 : b.fly < 3 ? 1.5 : 0.6) * dt; var y9 = this.floor(b); b.up = Math.max(0.2, b.up + (b.y - y9) * 0.7); b.y = y9; if (b.fly > (b.kind === "duck" ? 11 : 6)) b.out = true; return; }
      b.v += (want - b.v) * Math.min(1, dt * (want > 3 ? 5 : 3)); if (b.v < 0.03) { b.v = 0; b.y = this.floor(b); return; }
      var a, nx, nz, ok = false, sign = b.side || 1;   // round the trunks, and never out of the wood
      for (var i = 0; i < 7 && !ok; i++) { a = b.h + (i ? Math.ceil(i / 2) * 0.42 * (i % 2 ? sign : -sign) : 0); var look = 0.5 + b.v * 0.22; nx = b.x + Math.sin(a) * look; nz = b.z + Math.cos(a) * look; ok = !this.trunkAt(nx, nz, k.r + 0.12) && Math.abs(nx) < this.o.half - 2 && Math.abs(nz) < this.o.half - 2; if (ok && i) b.side = i % 2 ? sign : -sign; }
      if (!ok) { b.h0 = (b.h0 === undefined ? b.h : b.h0) + 1.7; a = b.h + 1.7; if (b.act === "walk") b.t = 0; }
      if (ok) { b.h = turn(b.h, a, 7 * dt); if (i > 1 && b.st === "flee") b.h0 += (a - b.h) * 0.2; b.x += Math.sin(a) * b.v * dt; b.z += Math.cos(a) * b.v * dt; }
      if (b.st === "flee" && (Math.abs(b.x) > this.o.half - 7 || Math.abs(b.z) > this.o.half - 7) && !b.hurt) { if (d > 34) b.out = true; else b.h0 = Math.atan2(-b.x, -b.z) + (r() - 0.5); }
      b.y = this.floor(b);
    },
    floor: function (b) { var g = this.o.ground(b.x, b.z), p = this.o.pond; return p && b.k.bird && Math.hypot(b.x - p.x, b.z - p.z) < p.r ? Math.max(g, p.y) : g; },
    lie: function (b) { b.st = "down"; b.act = "die"; b.v = 0; b.up = 0; b.hurt = 0; b.gone = 0; b.y = this.floor(b); this.log.push({ e: "down", b: b }); },

    // ── the bow ── (draw 0..1; the shaft goes where the mark is: the lob for that distance is worked out for him)
    speed: function (draw, bow) { return (24 + 26 * clamp(draw, 0, 1)) * (bow || 1); },
    loose: function (from, mark, draw, bow, P) {
      var sp = this.speed(draw, bow), dx = mark.x - from.x, dy = mark.y - from.y, dz = mark.z - from.z, hd = Math.sqrt(dx * dx + dz * dz) + 1e-4, s2 = sp * sp, D = s2 * s2 - G * (G * hd * hd + 2 * dy * s2);
      var tan = D > 0 ? (s2 - Math.sqrt(D)) / (G * hd) : 1, c = 1 / Math.sqrt(1 + tan * tan); if (D <= 0) c = 0.7071;
      var a = { x: from.x, y: from.y, z: from.z, vx: dx / hd * c * sp, vy: tan * c * sp, vz: dz / hd * c * sp, t: 0, d: 0, x0: from.x, z0: from.z, on: true }; this.arrows.push(a);
      for (var i = 0; i < this.beasts.length; i++) { var b = this.beasts[i], q = Math.hypot(b.x - from.x, b.z - from.z); if (q < 14 && (b.st === "graze" || b.st === "alert")) b.w = Math.min(0.97, b.w + 0.22 * (1 - q / 14)); } return a;
    },
    shape: function (b) { var s = Math.sin(b.h), c = Math.cos(b.h), k = b.k, y = b.y + b.up, low = b.act === "eat" && b.st === "graze"; return { ax: b.x - s * k.L, az: b.z - c * k.L, bx: b.x + s * k.L, bz: b.z + c * k.L, y: y + k.y, hx: b.x + s * k.hz, hy: y + (low ? k.y * 0.45 : k.hy), hz: b.z + c * k.hz }; },
    // does the shaft's path p→q touch this animal? "clean" through the forequarters or head, "body" further back
    hit: function (b, p, q, pad) {
      if (b.st === "down" || b.st === "drop") return null; if (b.up > 0.5) pad += b.k.pad || 0; var m = (Math.abs(p.x - b.x) + Math.abs(p.z - b.z)); if (m > 6) return null; var S = this.shape(b), k = b.k;
      if (segPoint(p, q, S.hx, S.hy, S.hz) < k.hr + pad) return "clean";
      var g = segSeg(p.x, p.y, p.z, q.x, q.y, q.z, S.ax, S.y, S.az, S.bx, S.y, S.bz); if (g.d >= k.r + pad) return null; if (k.L < 0.2 || k.bird) return "clean";
      var ux = q.x - p.x, uy = q.y - p.y, uz = q.z - p.z, l = 0.9 / (Math.sqrt(ux * ux + uy * uy + uz * uz) + 1e-9);   // where it would pass through him, not where it first touches
      g = segSeg(p.x, p.y, p.z, p.x + ux * l, p.y + uy * l, p.z + uz * l, S.ax, S.y, S.az, S.bx, S.y, S.bz); return g.v > 0.46 ? "clean" : "body";
    },
    stepArrow: function (a, dt, P) {
      if (!a.on) return; var left = dt; while (left > 1e-6 && a.on) { var h = Math.min(left, 1 / 90); left -= h; a.t += h; var p = { x: a.x, y: a.y, z: a.z }; a.vy -= G * h; var q = { x: a.x + a.vx * h, y: a.y + a.vy * h, z: a.z + a.vz * h };
        var got = null, how = null; for (var i = 0; i < this.beasts.length; i++) { var b = this.beasts[i]; if (b.kind === "hart") continue; how = this.hit(b, p, q, 0.06 + 0.0025 * a.d); if (how) { got = b; break; } }
        a.d += Math.hypot(q.x - p.x, q.z - p.z); a.x = q.x; a.y = q.y; a.z = q.z;
        if (got) { a.on = false; a.gone = true; this.struck(got, how, a, P); return; }
        var gy = this.o.ground(q.x, q.z), T = this.trunkAt(q.x, q.z, 0); if (q.y <= gy || (T && q.y < gy + T.h)) { a.on = false; a.wood = !!T; if (!T) a.y = gy + 0.02; this.log.push({ e: "stuck", a: a, wood: !!T }); this.fright(q.x, q.z, P); } if (a.t > 6) { a.on = false; a.gone = true; } } },
    fright: function (x, z, P) { for (var i = 0; i < this.beasts.length; i++) { var b = this.beasts[i]; if (b.st !== "graze" && b.st !== "alert") continue; var d = Math.hypot(b.x - x, b.z - z); if (d < 5) this.bolt(b, { x: x, z: z }, "shaft"); else if (d < 14) b.w = Math.min(0.97, b.w + 0.35); } },
    struck: function (b, how, a, P) {
      var d = Math.hypot(b.x - a.x0, b.z - a.z0), was = b.st, shot = { e: "hit", b: b, how: how, d: d, left: b.hp, wing: was === "fly" || was === "pass", pass: was === "pass", run: was === "flee", unseen: was === "graze" }; b.clean = how === "clean"; b.shot = shot; if (b.k.wild) { b.hp -= how === "clean" ? (was === "graze" ? 3 : 2) : 1; shot.left = Math.max(0, b.hp); shot.fight = was === "wild"; if (b.hp <= 0) { this.lie(b); var rest = this.beasts.filter(function (c) { return b.kind === "wolf" && c.kind === "wolf" && c.st !== "down" && c.st !== "flee" && Math.hypot(c.x - b.x, c.z - b.z) < 45; }); if (rest.length === 1) { rest[0].st = "flee"; rest[0].act = "run"; rest[0].h0 = Math.atan2(rest[0].x - (P ? P.x : a.x0), rest[0].z - (P ? P.z : a.z0)); rest[0].t = 6; this.log.push({ e: "broken", b: rest[0] }); } else if (rest.length) this.rouse(rest[0], "struck"); } else { this.rouse(b, "struck"); b.angry = true; b.flinch = 0.45; if (b.mode === "charge" && b.kind === "wolf") { b.mode = "away"; b.t = 1; b.h0 = b.h + Math.PI; } } return; } this.log.push(shot);
      if (how === "clean" && b.up > 0.6) { b.st = "drop"; b.act = "die"; b.vy = 1.2; for (var j = 0; j < this.beasts.length; j++) { var f = this.beasts[j]; if (f.st === "pass" && f.band === b.band) { f.high += 3 + this.rnd() * 3; f.fast *= 1.25; f.h += (this.rnd() - 0.5) * 0.5; } } } else if (how === "clean") this.lie(b); else { this.bolt(b, P || { x: a.x0, z: a.z0 }, "struck"); b.st = "flee"; b.act = "run"; b.hurt = 2.6 + this.rnd() * 2.2; }
      for (var i = 0; i < this.beasts.length; i++) { var c = this.beasts[i]; if (c !== b && (c.st === "graze" || c.st === "alert") && Math.hypot(c.x - b.x, c.z - b.z) < 18) { c.st = "alert"; c.scared = true; c.w = 0.99; c.t = 0.3 + this.rnd() * 0.6; } } },
    // where the crosshair's ray first meets something: an animal, a trunk or the ground
    mark: function (ox, oy, oz, dx, dy, dz, far) {
      var s = 0.6, p = { x: ox, y: oy, z: oz }; for (var t = s; t < far; t += s) { var q = { x: ox + dx * t, y: oy + dy * t, z: oz + dz * t };
        for (var i = 0; i < this.beasts.length; i++) { var b = this.beasts[i]; if (this.hit(b, p, q, 0.05 + 0.002 * t)) { return { x: q.x - dx * s / 2, y: q.y - dy * s / 2, z: q.z - dz * s / 2, d: t, b: b }; } }
        var gy = this.o.ground(q.x, q.z), T = this.trunkAt(q.x, q.z, 0); if (q.y < gy || (T && q.y < gy + T.h && t > 2.5)) return { x: q.x, y: Math.max(q.y, gy), z: q.z, d: t, b: null }; p = q; }
      return { x: ox + dx * far, y: oy + dy * far, z: oz + dz * far, d: far, b: null }; },
    // take it up: one more share for a clean shot
    gather: function (b) { var i = this.beasts.indexOf(b); if (i < 0 || b.st !== "down") return null; this.beasts.splice(i, 1); var big = b.k.n > 1 && !b.k.bird; if (b.k.skin) return { meat: null, n: 0, hide: 0, skin: b.k.skin, skins: b.k.skins, clean: b.clean }; return { meat: b.k.meat, n: b.k.n + (b.clean && big ? 1 : 0), hide: big ? 1 : 0, clean: b.clean }; },
    // the most wary animal near him (for the eye at the top of the screen)
    eye: function (P) { var w = 0; for (var i = 0; i < this.beasts.length; i++) { var b = this.beasts[i]; if ((b.st === "graze" || b.st === "alert" || b.st === "wild") && Math.hypot(b.x - P.x, b.z - P.z) < 60) w = Math.max(w, b.w); } return w; },
    step: function (dt, P) { this.t += dt; var W = this.wind; if (this.rnd() < dt / 25) W.to = W.a + (this.rnd() - 0.5) * 1.6; W.a += clamp(wrap(W.to - W.a), -0.05 * dt, 0.05 * dt); W.s = 0.7 + 0.3 * Math.sin(this.t * 0.21);
      for (var i = this.beasts.length - 1; i >= 0; i--) { this.stepBeast(this.beasts[i], P, dt); if (this.beasts[i].out) this.beasts.splice(i, 1); } for (i = 0; i < this.arrows.length; i++) this.stepArrow(this.arrows[i], dt, P); this.arrows = this.arrows.filter(function (a) { return !a.gone; }); }
  };
  function segPoint(p, q, x, y, z) { var dx = q.x - p.x, dy = q.y - p.y, dz = q.z - p.z, L = dx * dx + dy * dy + dz * dz + 1e-9, u = clamp(((x - p.x) * dx + (y - p.y) * dy + (z - p.z) * dz) / L, 0, 1); return Math.sqrt(Math.pow(p.x + dx * u - x, 2) + Math.pow(p.y + dy * u - y, 2) + Math.pow(p.z + dz * u - z, 2)); }
  function segSeg(ax, ay, az, bx, by, bz, cx, cy, cz, dx, dy, dz) {   // the closest two segments come; v: how far along the second
    var ux = bx - ax, uy = by - ay, uz = bz - az, vx = dx - cx, vy = dy - cy, vz = dz - cz, wx = ax - cx, wy = ay - cy, wz = az - cz, a = ux * ux + uy * uy + uz * uz + 1e-9, e = vx * vx + vy * vy + vz * vz + 1e-9, f = vx * wx + vy * wy + vz * wz, c = ux * wx + uy * wy + uz * wz, b = ux * vx + uy * vy + uz * vz, D = a * e - b * b, s = D > 1e-9 ? clamp((b * f - c * e) / D, 0, 1) : 0, t = (b * s + f) / e;
    if (t < 0) { t = 0; s = clamp(-c / a, 0, 1); } else if (t > 1) { t = 1; s = clamp((b - c) / a, 0, 1); } var X = wx + ux * s - vx * t, Y = wy + uy * s - vy * t, Z = wz + uz * s - vz * t; return { d: Math.sqrt(X * X + Y * Y + Z * Z), v: t }; }

  // ── the pan ── up to three things; a known match is a named dish, anything else a plain, honest meal (the browser's hearth.js)
  var FISH = ["perch", "trout", "oasisCarp", "seabass", "kingfish"];
  var ING = { perch: "Pond Perch", trout: "Forest Trout", oasisCarp: "Oasis Carp", seabass: "Sea Bass", kingfish: "Kingfish", venison: "Venison", rabbitMeat: "Rabbit", fowl: "Wild Fowl", wheat: "Wheat", barley: "Barley", grapes: "Grapes", mustard: "Mustard", salt: "Salt", spices: "Spices", bread: "Bread" };
  var DISH = {   // heal, blessing, minutes: swift = lighter feet, might = +25% attack, iron = +25% defence, eagle = +15% crit
    grilledFish: ["Grilled Fish", 35, "swift", 3], venisonSteak: ["Venison Steak", 70, "might", 4], rabbitStew: ["Rabbit Stew", 50, "iron", 4], roastFowl: ["Roast Fowl", 40, "eagle", 4],
    saltFish: ["Salt-Baked Fish", 65, "swift", 6], loavesFishes: ["Loaves and Fishes", 110, "might", 6], fishermansBread: ["Fisherman's Bread", 75, "eagle", 5], spicedVenison: ["Spiced Venison", 110, "might", 8], huntersStew: ["Hunter's Stew", 130, "iron", 8],
    rabbitPie: ["Rabbit Pie", 95, "iron", 7], glazedFowl: ["Grape-Glazed Fowl", 85, "eagle", 7], raisinCake: ["Raisin Cake", 50, "swift", 5], barleyPorridge: ["Barley Porridge", 30, "", 0], flatbread: ["Flatbread", 25, "", 0],
    pilgrimsBroth: ["Pilgrim's Broth", 90, "swift", 8], harvestBread: ["Harvest Bread", 80, "iron", 6], feastPlatter: ["Feast Platter", 999, "might", 10], plainMeal: ["A Plain Meal", 40, "", 0]
  };
  var RECIPES = { "fish": "grilledFish", "venison": "venisonSteak", "rabbitMeat": "rabbitStew", "fowl": "roastFowl", "fish+salt": "saltFish", "bread+fish": "loavesFishes", "fish+wheat": "fishermansBread", "spices+venison": "spicedVenison", "barley+salt+venison": "huntersStew",
    "mustard+rabbitMeat+wheat": "rabbitPie", "fowl+grapes": "glazedFowl", "grapes+wheat": "raisinCake", "barley": "barleyPorridge", "wheat": "flatbread", "barley+fowl+mustard": "pilgrimsBroth", "barley+grapes+wheat": "harvestBread", "fowl+grapes+venison": "feastPlatter" };
  function recipe(picks) { return RECIPES[picks.map(function (k) { return FISH.indexOf(k) >= 0 ? "fish" : k; }).sort().join("+")] || "plainMeal"; }
  // cooking it: two sides. Each browns from 0 to 1; golden is 0.62 to 0.80, and past 0.92 it's burning. Turn it, then take it off.
  function Pan(id, rnd) { this.id = id; this.side = 0; this.b = 0; this.done = [0, 0]; this.pace = 0.13 + (rnd || Math.random)() * 0.05; this.over = false; }
  Pan.prototype.step = function (dt) { if (this.over) return; this.b += this.pace * (0.75 + this.b * 0.6) * dt; if (this.b >= 1.12) this.press(); };
  Pan.prototype.press = function () { if (this.over || this.b < 0.12) return null; var b = this.b, g = b >= 0.62 && b <= 0.80 ? 2 : b >= 0.42 && b <= 0.92 ? 1 : 0; this.done[this.side] = g; this.last = b < 0.42 ? "underdone" : b > 0.92 ? "burnt" : g === 2 ? "golden" : b < 0.62 ? "a little pale" : "a little dark"; if (this.side === 0) { this.side = 1; this.b = 0; } else this.over = true; return this.last; };
  Pan.prototype.meal = function () { var s = this.done[0] + this.done[1], q = s === 4 ? 2 : s >= 2 ? 1 : 0, D = DISH[this.id], m = q === 2 ? 1.5 : q === 1 ? 1 : 0.5; return { id: this.id, q: q, name: (q === 2 ? "Perfect " : q === 0 ? "Scorched " : "") + D[0].replace(/^A /, ""), heal: Math.round(D[1] * (q === 2 ? 1.25 : q === 1 ? 1 : 0.5)), fx: D[2], secs: Math.round(D[3] * 60 * m) }; };

  // ── Hunter Esau's marks ── (the lodge at Thornwood)
  var MARKS = [["small", "Bring home a rabbit or a grouse"], ["deer", "A clean shot on a deer"], ["far", "A clean shot from thirty paces (25 m)"], ["wing", "A bird on the wing"], ["duck", "A duck from the pond"], ["high", "A bird out of a flight going over"], ["stag", "The great stag, with one shaft"], ["wolf", "Stand your ground against the wolves"], ["bear", "Bring down the bear"], ["hart", "Watch the White Hart, unseen, for ten breaths"]];
  function marksFor(shot) { var k = shot.b.kind, o = [], c = shot.how === "clean"; if (k === "rabbit" || k === "grouse") o.push("small"); if (c && (k === "doe" || k === "stag")) o.push("deer"); if (c && shot.d >= 25) o.push("far"); if (shot.wing) o.push("wing"); if (k === "duck" && !shot.pass) o.push("duck"); if (shot.pass) o.push("high"); if (c && k === "stag") o.push("stag"); if (k === "wolf" && !shot.left && shot.fight) o.push("wolf"); if (k === "bear" && !shot.left) o.push("bear"); return o; }

  root.HUNT = { K: K, Wood: Wood, ALERT: ALERT, FULL: FULL, ING: ING, DISH: DISH, FISH: FISH, recipe: recipe, Pan: Pan, MARKS: MARKS, marksFor: marksFor, clamp: clamp, wrap: wrap };
})(typeof window !== "undefined" ? window : module.exports);
