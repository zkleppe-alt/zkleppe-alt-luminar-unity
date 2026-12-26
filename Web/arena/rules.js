// The arena's rules: the knight with any of his weapons and his shield, against demons that fight back. No pictures here; metres and seconds,
// yaw = atan2(x, z). His blows are the forge's (forge/rules.js); his guard, parry and blocks are Unity's (LuminarKnight: 0.20 s to parry, 0.24
// with both hands on the weapon; a block lets 10% through, 22% with a weapon). The demons' numbers are drafts, to be settled here first.
(function (root) {
  "use strict";
  var F = root.FORGE || require("../forge/rules.js").FORGE, M = root.FMOVES || (require("../forge/moves.js"), global.FMOVES), sin = Math.sin, cos = Math.cos, PI = Math.PI, R = 10.4;
  function clamp(v, a, b) { return v < a ? a : v > b ? b : v; } function wrap(a) { return Math.atan2(sin(a), cos(a)); } function hyp(x, z) { return Math.sqrt(x * x + z * z); }
  var ME = { hp: 100, speed: 4.3, guardMul: 0.55, parry: 0.20, parry2: 0.24, block: 0.10, block2: 0.22, roll: 0.42, rollFar: 3.1, rollRest: 0.12, after: 26 / 60, level: 4 };
  // hp; r: how thick; speed; range: where it starts its blow; wind: its warning; beats: when in the blow it can strike; act: how long the blow takes; rest: after it;
  // dash: how far it comes with it; far: how far it reaches; dmg; poise: a blow of less than this doesn't break its own (and struck three times running, it stops flinching and comes on); red: can't be parried or blocked, only rolled
  var KIND = {
    raker: { name: "Raker", model: "claw", hp: 90, r: 0.45, speed: 2.9, range: 2.1, wind: 0.62, beats: [0.08, 0.30], act: 0.50, rest: 0.75, dash: 0.8, far: 1.9, dmg: 11, poise: 0, cool: 1.0 },
    hound: { name: "Hound", model: "pounce", hp: 52, r: 0.5, speed: 4.4, range: 3.6, wind: 0.55, beats: [0.16, 0.26], act: 0.36, rest: 0.85, dash: 3.4, far: 1.25, dmg: 13, poise: 0, cool: 1.2, once: 1 },
    warder: { name: "Shield-bearer", model: "claw", hp: 105, r: 0.5, speed: 2.4, range: 2.1, wind: 0.70, beats: [0.08, 0.30], act: 0.50, rest: 0.80, dash: 0.9, far: 1.95, dmg: 14, poise: 26, cool: 1.3, shield: 90 },
    gorger: { name: "Gorger", model: "spit", hp: 58, r: 0.45, speed: 2.2, range: 8, keep: 5.5, wind: 0.85, beats: [0.10], act: 0.40, rest: 0.9, dash: 0, far: 0, dmg: 12, poise: 0, cool: 1.7, spit: 8.5 },
    ogre: { name: "Ogre", model: "brute", hp: 330, r: 0.85, speed: 1.7, range: 2.6, wind: 1.05, beats: [0.14], act: 0.55, rest: 1.35, dash: 0.6, far: 2.7, dmg: 36, poise: 48, cool: 1.0, red: 1 } };
  var FIGHTS = [
    { id: "raker", name: "One Raker", note: "Learn its two rakes. Guard them, or guard just as they land and it reels.", waves: [["raker"]] },
    { id: "shield", name: "The Shield-bearer", note: "Nothing gets past his shield from the front. Break it, go round it, or make him drop it.", waves: [["warder"]] },
    { id: "pack", name: "The Pack", note: "Three Hounds. They circle, then they leap.", waves: [["hound", "hound", "hound"]] },
    { id: "ogre", name: "The Ogre", note: "When the ring's red, don't guard. Roll.", waves: [["ogre"]] },
    { id: "all", name: "The Gauntlet", note: "Five waves, everything they have.", waves: [["raker", "raker"], ["hound", "hound", "hound"], ["warder", "raker"], ["gorger", "gorger", "hound"], ["ogre", "warder"]] }];

  // how hard: their health, their blows, their warning, their rest between blows, how many come at once, how often one waits a beat before it falls
  // (so a parry must be seen, not counted), and how often one blow is followed straight by another
  var HARD = [{ name: "Squire", hp: 1, dmg: 1, wind: 1, cool: 1, many: 1, wait: 0, again: 0 }, { name: "Knight", hp: 1.3, dmg: 1.5, wind: 0.88, cool: 0.6, many: 2, wait: 0.28, again: 0.3 }, { name: "Champion", hp: 1.6, dmg: 2.1, wind: 0.76, cool: 0.35, many: 3, wait: 0.35, again: 0.5 }];
  function Fight(id, weapon, o) {
    o = o || {}; this.def = FIGHTS.filter(function (f) { return f.id === id; })[0]; this.rnd = o.rnd || Math.random; this.safe = !!o.safe; this.hard = HARD[o.hard === undefined ? 1 : o.hard]; this.tier = o.tier === undefined ? 3 : o.tier; this.ev = []; this.foes = []; this.balls = []; this.wave = -1; this.t = 0; this.gap = 1.2; this.over = null; this.stats = { parries: 0, blocks: 0, rolls: 0, dealt: 0, taken: 0, best: 0, broke: 0 };
    this.me = { x: 0, z: -4, yaw: 0, hp: ME.hp, max: ME.hp, guard: false, since: -9, blow: null, chain: 0, last: -9, want: false, hold: false, roll: null, rest: 0, stun: 0, safe: 0, v: 0, mx: 0, mz: 0, kx: 0, kz: 0 }; this.arm(weapon); }
  var P = Fight.prototype;
  P.say = function (e, q) { q = q || {}; q.e = e; this.ev.push(q); };
  P.arm = function (k) { this.weapon = k; this.q = F.KINDS[k]; this.heft = M.M[this.q.id].heft; this.two = !!this.q.two; this.me.blow = null; this.me.chain = 0; this.me.want = false; };
  P.spawn = function () { var w = this.def.waves[++this.wave], self = this; w.forEach(function (k, i) { var hp = Math.round(KIND[k].hp * self.hard.hp), a = (i - (w.length - 1) / 2) * 0.62, q = KIND[k], x = sin(a) * 7.6, z = cos(a) * 7.6; if (hyp(x - self.me.x, z - self.me.z) < 4) { x = -x; z = -z; } self.foes.push({ id: self.n = (self.n || 0) + 1, k: k, q: q, x: x, z: z, yaw: Math.atan2(self.me.x - x, self.me.z - z), hp: hp, max: hp, y: 0, vy: 0, fell: 0, st: "come", t: 0, cool: 0.6 + i * 0.7, side: self.rnd() < 0.5 ? 1 : -1, kx: 0, kz: 0, hurt: 0, sh: (q.shield || 0) * self.hard.hp, v: 0, hit: 0, born: 0.7 }); }); this.say("wave", { n: this.wave + 1, of: this.def.waves.length, who: w }); };
  P.live = function () { return this.foes.filter(function (f) { return f.st !== "dead"; }); };
  // the one he means: near, and before him
  // ── his eyes on one of them ── lock: that demon. When it falls he looks to the next, and between waves he waits for one (keep)
  P.fix = function (f) { if (f && f.st === "dead") f = null; if (f === this.lock) return; this.lock = f || null; this.say(f ? "fix" : "free", { f: f }); };
  P.near = function (yaw) { var me = this.me, self = this, best = null, bs = 1e9; this.live().forEach(function (f) { var d = hyp(f.x - me.x, f.z - me.z), a = yaw === undefined ? 0 : Math.abs(wrap(Math.atan2(f.x - me.x, f.z - me.z) - yaw)), s = d + a * 3.2 - (f.st === "wind" || f.st === "act" ? 2.5 : 0); if (s < bs) { bs = s; best = f; } }); return best; };
  P.toggle = function (yaw) { if (this.lock || this.keep) { this.keep = false; this.fix(null); return; } this.keep = true; this.fix(this.near(yaw)); };
  // the next one that way (+1: to the right, as you see it); past the last, round to the first
  P.flick = function (s) { var me = this.me, L = this.lock; if (!L) return; var b = Math.atan2(L.x - me.x, L.z - me.z), best = null, bs = 9; this.live().forEach(function (f) { if (f === L) return; var a = wrap(b - Math.atan2(f.x - me.x, f.z - me.z)) * s; if (a <= 0) a += 2 * PI; if (a < bs) { bs = a; best = f; } }); if (best) this.fix(best); };
  P.watch = function () { if (this.lock && this.lock.st === "dead") { var n = this.near(); this.lock = null; if (n) this.fix(n); else this.say("free", {}); } else if (!this.lock && this.keep) { var m = this.near(); if (m && m.born < 0.35) this.fix(m); } };
  P.target = function (far) { if (this.lock) return this.lock; var me = this.me, best = null, bs = 1e9, want = me.mx || me.mz ? Math.atan2(me.mx, me.mz) : me.yaw; this.live().forEach(function (f) { var d = hyp(f.x - me.x, f.z - me.z), a = Math.abs(wrap(Math.atan2(f.x - me.x, f.z - me.z) - want)), s = d + a * 1.1; if (d < far && s < bs) { bs = s; best = f; } }); return best; };

  // ── his hands ──
  P.press = function () { var me = this.me; me.hold = true; me.at = this.t; if (me.blow) me.blow.tap = true;   // (a new press is for the next blow, never to hold back this one)
    if (me.roll || me.stun > 0 || this.over) { me.want = !this.over; return; } if (me.blow) { me.want = me.want || me.blow.t > me.blow.k.hit * 0.5; return; } this.strike(); };
  P.release = function () { this.me.hold = false; };
  P.strike = function () { var me = this.me, k; if (this.t - me.last > F.GAP) me.chain = 0; k = Object.assign({ kind: this.q.id }, F.blow(this.weapon, me.chain++)); var g = this.target((F.held(this.weapon).leap ? 5 : 0) + k.reach + 1.8); if (g) me.yaw = Math.atan2(g.x - me.x, g.z - me.z); else if (me.mx || me.mz) me.yaw = Math.atan2(me.mx, me.mz); me.want = false; me.blow = { k: k, t: 0, held: 0, hit: false, met: false, g: g }; this.say("swing", { k: k }); };
  P.roll = function () { var me = this.me; if (me.roll || me.rest > 0 || me.stun > 0 || this.over) return false; if (me.blow && me.blow.hit === false && me.blow.t > me.blow.k.hit * 0.6 && !(me.blow.held && !me.blow.k.full)) return false; var a = me.mx || me.mz ? Math.atan2(me.mx, me.mz) : me.yaw + PI; me.roll = { t: 0, a: a, back: !(me.mx || me.mz) }; if (this.lock && Math.abs(wrap(a - Math.atan2(this.lock.x - me.x, this.lock.z - me.z))) > 2.1) { me.roll.back = true; me.yaw = wrap(a + PI); } if (!me.roll.back) me.yaw = a; me.blow = null; me.want = false; me.chain = 0; this.stats.rolls++; this.say("roll"); return true; };
  // a blow at him. Gives what came of it
  P.receive = function (dmg, from, red) {
    var me = this.me, s = this.stats, a = Math.atan2(from.x - me.x, from.z - me.z), facing = Math.abs(wrap(a - me.yaw)) < 1.75; if (me.hp <= 0) return "none"; if (me.roll && me.roll.t < ME.roll * 0.85) { this.say("dodge"); me.safe = Math.max(me.safe, 0.1); return "dodge"; } if (me.safe > 0) return "none";
    if (me.guard && facing && !red && this.t - me.since < (this.two ? ME.parry2 : ME.parry)) { me.safe = 16 / 60; s.parries++; this.say("parry", { x: me.x + sin(a) * 0.7, z: me.z + cos(a) * 0.7 }); return "parry"; }
    var bl = me.guard && facing, n = red && bl ? dmg * 0.5 : bl ? Math.ceil(dmg * (this.two ? ME.block2 : ME.block)) : dmg; n = Math.max(1, Math.round(n)); me.safe = ME.after; if (!this.safe) me.hp = Math.max(0, me.hp - n); s.taken += n; var kb = red ? 6 : bl ? 2.4 : 3.6; me.kx -= sin(a) * kb; me.kz -= cos(a) * kb;
    if (bl && !red) { s.blocks++; this.say("block", { n: n, x: me.x + sin(a) * 0.6, z: me.z + cos(a) * 0.6 }); return "block"; }
    // a light weapon's blow is knocked out of his hands; a heavy one, once it's going, goes on
    if (me.blow && (this.heft < 0.6 || red)) { me.blow = null; me.chain = 0; } me.stun = red ? 0.65 : me.blow ? 0 : 0.24; if (red) me.guard = false; this.say("hurt", { n: n, red: red }); if (me.hp <= 0) { me.blow = me.roll = null; this.end(false); } return "hit"; };
  P.end = function (won) { if (this.over) return; this.over = { won: won, t: this.t }; this.say(won ? "won" : "lost"); };

  // his blow lands: everyone in reach of it, before him or all round
  P.land = function (b) {
    var self = this, me = this.me, k = b.k, n = 0; this.live().forEach(function (f) {
      var d = hyp(f.x - me.x, f.z - me.z), a = Math.abs(wrap(Math.atan2(f.x - me.x, f.z - me.z) - me.yaw)); if (d > k.reach + f.q.r * 0.6 || (k.arc < 180 && a > Math.max(k.arc * PI / 180, Math.asin(Math.min(0.99, f.q.r / Math.max(d, 0.01)))))) return; n++;
      var full = k.full && k.power >= k.full * 0.98, reel = full || k.reel, dmg = (F.hit(self.q.base, self.tier, ME.level, 0) + Math.floor(self.rnd() * 5) - 2) * k.power, big = self.rnd() < F.crit(0.06, false), open = f.st === "reel", at = { x: f.x - sin(me.yaw) * f.q.r, z: f.z - cos(me.yaw) * f.q.r, f: f }; if (big) dmg *= 1.8; if (open) dmg *= 1.5; dmg = Math.max(1, Math.round(dmg));
      var far = Math.min(3.6, 0.22 + self.heft * k.power * 0.72) * (f.q.red ? 0.3 : 1), th = k.ring || k.spin ? Math.atan2(f.x - me.x, f.z - me.z) : me.yaw, sent = !f.q.red && far > 1.75; at.far = far;
      function send(u) { f.kx = sin(th) * far * 7 * u; f.kz = cos(th) * far * 7 * u; if (sent && u === 1) { f.vy = 2.2 + far * 0.55; f.fell = 1; f.walled = false; } }
      if (self.shielded(f)) { f.sh -= dmg * (0.7 + self.heft);  if (k.crush || f.sh <= 0) { f.sh = 0; send(0.7); self.stats.broke++; self.to(f, "reel", 1.9); self.say("broke", at); } else { send(0.45); if (reel) self.to(f, "reel", 0.95); at.wide = !!reel; self.say("onshield", at); } return; }
      send(1); f.hp -= dmg; f.hurt = 0.32; f.from = th; self.stats.dealt += dmg; self.stats.best = Math.max(self.stats.best, dmg); at.n = dmg; at.big = big; at.k = k; at.open = open; at.reel = reel; self.say("struck", at);
      if (f.hp <= 0) { f.st = "dead"; f.t = 0; self.say("down", at); return; }
      if (sent) { f.sore = 0; self.to(f, "reel", 1.5 + (reel ? 0.35 : 0)); } else if (reel) self.to(f, "reel", f.k === "ogre" ? 1.1 : 1.3); else if ((f.st === "wind" || f.st === "act") && dmg >= f.q.poise && !f.mad) { f.cool = 50 / 60; self.to(f, "flinch", 0.35); } if (!reel && !sent) { f.sore = (f.sore || 0) + 1; if (f.sore >= 3 && f.st !== "wind" && f.st !== "act") { f.sore = 0; f.mad = true; f.cool = 0; if (f.st !== "come") self.to(f, "come"); self.say("mad", at); } } });
    if (n) b.met = true; if (k.ring) b.met = true; this.say("landed", { k: k, n: n, heft: this.heft }); };
  P.shielded = function (f) { var me = this.me; return f.sh > 0 && (f.st === "come" || f.st === "flinch") && Math.abs(wrap(Math.atan2(me.x - f.x, me.z - f.z) - f.yaw)) < 1.2; };
  P.to = function (f, st, t) { f.st = st; f.t = 0; f.dur = t || 0; f.hit = 0; };

  P.stepMe = function (dt, IN) {
    var me = this.me, h = F.held(this.weapon), b = me.blow, mx = IN.x || 0, mz = IN.z || 0, l = hyp(mx, mz), mul = 1, vx = 0, vz = 0; if (l > 1) { mx /= l; mz /= l; l = 1; } me.mx = l > 0.15 ? mx : 0; me.mz = l > 0.15 ? mz : 0; ["safe", "rest", "stun"].forEach(function (k) { me[k] = Math.max(0, me[k] - dt); }); if (me.hp <= 0) { me.guard = false; me.v = 0; return; }
    // the guard: it lets a held blow down, and cuts short the end of one that's landed
    var can = !me.roll && me.stun <= 0, on = !!IN.guard && can; if (on && b) { if (b.held && !b.k.full) b = me.blow = null; else if (b.hit && b.t > b.k.hit + M.past(this.heft) + 0.04) { b = me.blow = null; me.last = this.t; } else on = false; } if (on && !me.guard) { me.since = this.t; this.say("guard"); } me.guard = on;
    if (me.roll) { var r = me.roll, u0 = r.t / ME.roll, u1 = Math.min(1, (r.t += dt) / ME.roll), e = function (u) { return 1 - Math.pow(1 - u, 1.7); }, s = (e(u1) - e(u0)) * ME.rollFar; me.x += sin(r.a) * s; me.z += cos(r.a) * s; me.v = ME.speed; if (u1 >= 1) { me.roll = null; me.rest = ME.rollRest; if (me.want) { me.want = false; this.strike(); } } }
    else if (b) {
      b.t += dt; if (me.hold && !b.hit && !b.k.full && !b.held && !b.tap && (b.t >= h.least || b.t >= b.k.hit)) { b.held = 0.0001; this.say("raise"); }
      if (b.held && !b.k.full) { b.held += dt; mul = 0.45; var g = this.target(7); if (g) turn(me, Math.atan2(g.x - me.x, g.z - me.z), dt * 7); if (!b.ripe && b.held >= h.most - h.least) { b.ripe = true; this.say("ripe"); } b.up = this.t - me.at >= F.TAP; if (!me.hold && !b.up) { b.held = 0; b.tap = true; b.t = Math.min(b.t, b.k.hit * 0.6); } else if (!me.hold || b.held > 4) { b.k = Object.assign({ kind: this.q.id }, h, { power: F.charge(h, b.held + h.least) }); b.t = 0; b.loose = true; me.chain = 0; b.g = g; if (g) me.yaw = Math.atan2(g.x - me.x, g.z - me.z); this.say("swing", { k: b.k }); } }
      else { mul = b.t < b.k.hit * 1.4 ? 0.2 : 0.55; if (!b.hit) { // he steps into it: the leapers a long way, the rest a short one
          var q = b.g && b.g.st !== "dead" ? b.g : null, d = q ? hyp(q.x - me.x, q.z - me.z) : 99, go = b.k.leap || Math.max(0.75, Math.min(1.7, d - b.k.reach * 0.75)), room = q ? Math.max(0, d - q.q.r - Math.min(1.0, b.k.reach - 1.2)) : b.k.leap || 0.25; if (q) turn(me, Math.atan2(q.x - me.x, q.z - me.z), dt * 6); var st = Math.min(go * dt / b.k.hit, room); me.x += sin(me.yaw) * st; me.z += cos(me.yaw) * st; }
        if (!b.hit && b.t >= b.k.hit) { b.hit = true; this.land(b); } if (b.t >= b.k.swing) { me.blow = null; me.last = this.t; if ((me.want || me.hold && b.tap) && !me.guard) { me.want = false; this.strike(); } } } }
    else if (me.want && me.stun <= 0 && !me.guard) { me.want = false; this.strike(); }
    if (!me.roll) { if (me.guard) mul = ME.guardMul; if (me.stun > 0) mul = 0; if (this.lock && l > 0.15) { var al = Math.abs(wrap(Math.atan2(mx, mz) - me.yaw)); mul *= al > 2 ? 0.78 : al > 0.9 ? 0.9 : 1; } vx = me.mx * ME.speed * mul; vz = me.mz * ME.speed * mul; me.x += vx * dt; me.z += vz * dt; me.v = hyp(vx, vz); if (!me.blow && me.stun <= 0) { var t = this.lock || (me.guard ? this.threat() : null); if (t) turn(me, Math.atan2(t.x - me.x, t.z - me.z), dt * 14); else if (l > 0.15) turn(me, Math.atan2(mx, mz), dt * 12); } }
    me.x += me.kx * dt; me.z += me.kz * dt; var kd = Math.exp(-9 * dt); me.kx *= kd; me.kz *= kd; inside(me, 0.4); };
  P.threat = function () { var me = this.me, best = null, bs = 1e9; this.live().forEach(function (f) { var s = hyp(f.x - me.x, f.z - me.z) - (f.st === "wind" || f.st === "act" ? 5 : 0); if (s < bs) { bs = s; best = f; } }); this.balls.forEach(function (b) { if (!b.back) { var s = hyp(b.x - me.x, b.z - me.z) - 5; if (s < bs) { bs = s; best = b; } } }); return best; };
  function turn(o, a, u) { var d = wrap(a - o.yaw); o.yaw = wrap(o.yaw + clamp(d, -u, u)); } function inside(o, r) { var d = hyp(o.x, o.z), m = R - r; if (d > m) { o.x *= m / d; o.z *= m / d; } }

  P.stepFoe = function (f, dt) {
    var me = this.me, q = f.q, dx = me.x - f.x, dz = me.z - f.z, d = hyp(dx, dz) || 0.01, a = Math.atan2(dx, dz), vx = 0, vz = 0, self = this; f.t += dt; f.hurt = Math.max(0, f.hurt - dt); f.born = Math.max(0, f.born - dt); f.x += f.kx * dt; f.z += f.kz * dt; if (f.vy || f.y > 0) { f.vy -= 15 * dt; f.y = Math.max(0, f.y + f.vy * dt); if (f.y === 0) { f.vy = 0; this.say("thump", { f: f, x: f.x, z: f.z }); } }
    var fs = hyp(f.kx, f.kz), fd = hyp(f.x, f.z); if (fd > R - q.r - 0.05 && fs > 5 && (f.kx * f.x + f.kz * f.z) / fd > 4 && !f.walled) { f.walled = true; f.kx *= -0.25; f.kz *= -0.25; if (f.st !== "dead") { var w = Math.round(6 + fs); f.hp -= w; f.hurt = 0.32; this.stats.dealt += w; this.say("wall", { f: f, x: f.x, z: f.z, n: w }); if (f.hp <= 0) { f.st = "dead"; f.t = 0; this.say("down", { f: f, x: f.x, z: f.z }); } else this.to(f, "reel", 1.7); } }
    var kd = Math.exp(-7 * dt); f.kx *= kd; f.kz *= kd; if (f.fell && (f.st !== "reel" && f.st !== "dead" || f.st === "reel" && f.dur - f.t < 0.35)) f.fell = 0; if (f.st === "dead") { f.v = 0; return; }
    if (f.st === "come") { turn(f, a, dt * 6); f.cool -= dt; var busy = this.foes.filter(function (o) { return o !== f && (o.st === "wind" || o.st === "act"); }).length, may = f.cool <= 0 && busy < Math.max(this.live().length > 2 ? 2 : 1, Math.min(this.hard.many, this.live().length)) && !this.over && f.born <= 0 && me.hp > 0, want = q.keep || (may ? q.range * 0.8 : Math.max(3.3, q.range)), gap = d - want;
      if (may && (q.keep ? d < q.range : d <= q.range)) { this.wind(f, 1); } else { if (Math.abs(gap) > 0.25) { var s = clamp(gap * 2, -0.6, 1) * q.speed; vx += dx / d * s; vz += dz / d * s; } if (!may || q.keep) { if (self.rnd() < dt * 0.35) f.side = -f.side; vx += dz / d * f.side * q.speed * 0.42; vz += -dx / d * f.side * q.speed * 0.42; } } }
    else if (f.st === "wind") { if (f.t < f.wind - 0.12) turn(f, a, dt * 5); if (f.t >= f.wind) { this.to(f, "act"); this.say("act", { f: f }); } }
    else if (f.st === "act") { var u = Math.min(dt, Math.max(0, q.act * 0.7 - (f.t - dt))) / (q.act * 0.7), go = Math.min(q.dash * u, Math.max(0, d - q.r - 0.45)); f.x += sin(f.yaw) * go; f.z += cos(f.yaw) * go;
      q.beats.forEach(function (b, i) { if (f.st !== "act" || f.t < b || f.t - dt >= b || (q.once && f.hit)) return; if (q.spit) { self.balls.push({ x: f.x + sin(f.yaw) * 0.7, z: f.z + cos(f.yaw) * 0.7, y: 0.75, yaw: a, v: q.spit, t: 0, f: f, dmg: q.dmg * self.hard.dmg }); self.say("spit", { f: f }); return; }
        var dd = hyp(me.x - f.x, me.z - f.z); if (q.red) self.say("slam", { x: f.x + sin(f.yaw) * 1.4, z: f.z + cos(f.yaw) * 1.4 }); if (dd > q.far + 0.25 || Math.abs(wrap(Math.atan2(me.x - f.x, me.z - f.z) - f.yaw)) > 1.25) return; var r = self.receive(q.dmg * self.hard.dmg, f, q.red); if (r !== "none") f.hit = 1; if (r === "parry") { f.kx -= sin(a) * 3; f.kz -= cos(a) * 3; self.to(f, "reel", 72 / 60 + 0.25); } });
      if (f.st === "act" && f.t >= q.act) if (!q.red && !q.spit && !f.twice && d < q.range + 0.8 && this.rnd() < this.hard.again) { f.twice = true; this.wind(f, 0.62); } else { f.twice = false; this.to(f, "rest"); f.mad = false; f.sore = 0; } }
    else if (f.st === "rest") { if (f.t >= q.rest) { f.cool = q.cool * this.hard.cool * (0.7 + 0.6 * this.rnd()); this.to(f, "come"); } }
    else if (f.t >= f.dur) { f.cool = Math.max(f.cool, 0.35); this.to(f, "come"); }
    // no two in one place, nor on top of him
    this.foes.forEach(function (o) { if (o === f || o.st === "dead") return; var x = f.x - o.x, z = f.z - o.z, l = hyp(x, z) || 0.01, m = q.r + o.q.r + 0.25; if (l < m) { f.x += x / l * (m - l) * 0.5; f.z += z / l * (m - l) * 0.5; } }); var m = q.r + 0.42; d = hyp(f.x - me.x, f.z - me.z) || 0.01; if (d < m && !me.roll) { f.x += (f.x - me.x) / d * (m - d); f.z += (f.z - me.z) / d * (m - d); }
    f.x += vx * dt; f.z += vz * dt; f.v = hyp(vx, vz); inside(f, q.r); };
  P.wind = function (f, u) { this.to(f, "wind"); f.wind = f.q.wind * this.hard.wind * u + (this.rnd() < this.hard.wait ? 0.22 + 0.2 * this.rnd() : 0); this.say("wind", { f: f }); };
  P.stepBalls = function (dt) { var self = this, me = this.me; this.balls = this.balls.filter(function (b) { b.t += dt; b.x += sin(b.yaw) * b.v * dt; b.z += cos(b.yaw) * b.v * dt; if (b.t > 3 || hyp(b.x, b.z) > R + 1) { self.say("splat", { x: b.x, z: b.z }); return false; }
      if (b.back) { var hit = self.live().filter(function (f) { return hyp(f.x - b.x, f.z - b.z) < f.q.r + 0.4; })[0]; if (!hit) return true; hit.hp -= 30; hit.hurt = 0.32; self.stats.dealt += 30; self.say("struck", { x: hit.x, z: hit.z, f: hit, n: 30, k: { power: 2 } }); if (hit.hp <= 0) { hit.st = "dead"; hit.t = 0; self.say("down", { f: hit, x: hit.x, z: hit.z }); } else self.to(hit, "reel", 1.2); return false; }
      if (hyp(b.x - me.x, b.z - me.z) > 0.6 || me.hp <= 0) return true; var r = self.receive(b.dmg, { x: b.x - sin(b.yaw), z: b.z - cos(b.yaw) }); if (r === "dodge" || r === "none") return true; if (r === "parry") { b.back = true; b.t = 0; b.v *= 1.6; b.yaw = Math.atan2(b.f.x - b.x, b.f.z - b.z); return true; } self.say("splat", { x: b.x, z: b.z }); return false; }); };
  P.step = function (dt, IN) { this.t += dt; this.watch(); this.stepMe(dt, IN || {}); var self = this; this.foes.forEach(function (f) { self.stepFoe(f, dt); }); this.stepBalls(dt); this.foes = this.foes.filter(function (f) { return f.st !== "dead" || f.t < 2.2; });
    if (!this.over && !this.live().length) { this.gap -= dt; if (this.gap <= 0) { if (this.wave + 1 < this.def.waves.length) { if (this.wave >= 0) this.me.hp = Math.min(this.me.max, this.me.hp + 25); this.gap = 1.6; this.spawn(); } else this.end(true); } } };
  root.ARENA = { ME: ME, KIND: KIND, HARD: HARD, FIGHTS: FIGHTS, Fight: Fight, R: R, wrap: wrap }; if (typeof module !== "undefined") module.exports = root.ARENA;
})(typeof window !== "undefined" ? window : global);
