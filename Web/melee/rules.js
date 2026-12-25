// The melee: the rules alone (no drawing). Kept in step with Assets/Luminar/Scripts/LuminarMeleeRules.cs.
// You and your friends against a company, all in the ring at once, until one side is down. The swordplay is the duel's (three
// lines: 0 low, 1 level, 2 high; cut, guard, parry, step, breath). What's new:
//   YOUR MARK    you face one foe at a time and your cuts go at him. NEXT turns you to another.
//   YOUR GUARD   meets whoever is about to strike you, from any side: you turn to him as you raise it.
//   BEHIND       a man busy with someone else can't see you coming: no guard, and half as much again.
//   RALLY        parries, blows and men put down fill it. Spend it: friends heal, the fallen get up, foes near you reel.
//   DOWN         the first time you fall, a friend who's still standing pulls you up. Not the second time.
(function (root) {
  "use strict";
  var D = root.DUEL || require("../duel/rules.js").DUEL, PARRY = D.PARRY, STEP = D.STEP, GAP = 1.75, REACH = 2.35, RING = 6.3;
  function kind(hp, dmg, wind, next, flurry, rest, block, answer, feint, crush, breath) { return { hp: hp, dmg: dmg, wind: wind, next: next, flurry: flurry, rest: rest, block: block, answer: answer, feint: feint, crush: crush, breath: breath }; }
  var SIDES = [
    { id: "yard", name: "The Barracks Yard", says: "Two of Godric's lads, going gently. Practice.", col: "#6a5a44", second: "#d8c8a0", crest: "cross", captain: "", men: 2, press: 1, gold: 0, xp: 0, man: kind(48, 5, 1.35, 1.2, 1, 1.8, 0.2, 0, 0, 0.1, 1) },
    { id: "apprentices", name: "The Apprentices", says: "Keen, loud, and forever getting in each other's way.", col: "#3a6a7a", second: "#e8e0c8", crest: "chevron", captain: "", men: 3, press: 2, gold: 30, xp: 40, man: kind(80, 12, 1.05, 0.9, 1, 1.2, 0.34, 0.35, 0, 0.06, 1) },
    { id: "red", name: "The Red Company", says: "Brannoc's own. They all swing at once, and none of them stops to think.", col: "#a8321e", second: "#2a2220", crest: "boar", captain: "Brannoc the Red", men: 4, press: 2, gold: 60, xp: 70, man: kind(80, 12, 0.92, 0.68, 2, 1.1, 0.32, 0.4, 0, 0.14, 0.75), cap: kind(140, 15, 0.84, 0.6, 3, 0.8, 0.42, 0.45, 0, 0.2, 0.75) },
    { id: "violet", name: "The Violet Order", says: "Lady Isolde drills them daily. Don't believe the first thing you see.", col: "#4a2a7a", second: "#e0d0f0", crest: "star", captain: "Lady Isolde", men: 4, press: 2, gold: 100, xp: 100, man: kind(88, 14.5, 0.88, 0.68, 2, 1.0, 0.46, 0.5, 0.35, 0.1, 1), cap: kind(155, 18, 0.78, 0.58, 2, 0.7, 0.56, 0.6, 0.5, 0.12, 1.1) },
    { id: "guard", name: "The King's Guard", says: "Ser Lionel and the four best swords in the palace. The crowd has come for this.", col: "#c8a030", second: "#7a1420", crest: "lion", captain: "Ser Lionel", men: 5, press: 3, gold: 200, xp: 160, man: kind(86, 15, 0.84, 0.62, 2, 1.0, 0.5, 0.55, 0.25, 0.14, 1.1), cap: kind(165, 19, 0.73, 0.54, 3, 0.65, 0.6, 0.65, 0.35, 0.18, 1.2) }
  ];
  var FRIENDS = [
    { id: "tobin", name: "Tobin", note: "Broad as a door. Foes go for him first, and he doesn't mind.", stars: 0, draw: 1.6, mend: 0, man: kind(120, 8, 1.1, 0.9, 1, 1.5, 0.66, 0.2, 0, 0, 1) },
    { id: "wynn", name: "Wynn", note: "Quick on her feet, quick with a blade, and never quiet.", stars: 0, draw: 0.8, mend: 0, man: kind(82, 9, 0.75, 0.55, 3, 1.0, 0.42, 0.2, 0.2, 0, 1.2) },
    { id: "osric", name: "Osric", note: "A blacksmith. Slow to swing, and nobody asks for a second.", stars: 3, draw: 1, mend: 0, man: kind(100, 17, 1.25, 1.1, 1, 1.4, 0.34, 0.1, 0, 0.5, 0.9) },
    { id: "anselm", name: "Brother Anselm", note: "A hospitaller. While he stands, everyone's hurts slowly mend.", stars: 6, draw: 0.9, mend: 1.5, man: kind(90, 8, 1.0, 0.85, 1, 1.6, 0.55, 0.2, 0, 0, 1) }
  ];
  var BANNERS = [{ name: "Your own colours", stars: 0, a: "", b: "" }, { name: "The lily", stars: 1, a: "#e8e4da", b: "#3a6ab0" }, { name: "The oak", stars: 4, a: "#2e5a34", b: "#e8c860" }, { name: "The ember", stars: 8, a: "#2a2428", b: "#f07830" }, { name: "The dawn", stars: 11, a: "#e8b448", b: "#fff6e0" }];
  var RANKS = [[0, "New to the melee"], [2, "One of the lads"], [4, "Shield-brother"], [7, "Captain of the ring"], [10, "Lion of the melee"], [12, "First of the King's companions"]];
  var STARS = ["Win the melee", "Win without being knocked down", "Win without calling a rally"];
  function clamp(v, a, b) { return v < a ? a : v > b ? b : v; }
  function rank(n) { var r = RANKS[0][1]; RANKS.forEach(function (q) { if (n >= q[0]) r = q[1]; }); return r; }
  function wrap(a) { while (a > Math.PI) a -= 2 * Math.PI; while (a < -Math.PI) a += 2 * Math.PI; return a; }

  function Man(i, team, name, K, hp) { this.i = i; this.team = team; this.name = name; this.K = K; this.max = hp; this.hp = hp; this.draw = 1; this.mend = 0; this.cap = false; this.x = this.z = this.yaw = this.vx = this.vz = 0; this.tgt = -1; this.re = 0; this.fresh(); }
  Man.prototype.fresh = function () { this.breath = 100; this.st = "ready"; this.t = 0; this.dur = 0; this.line = 1; this.w = 0; this.rec = 0; this.hit = false; this.crush = false; this.chain = 0; this.guard = -1; this.gt = 9; this.raised = 9; this.sharp = false; this.idle = 0; this.taken = 0; this.last = -1; this.same = 0; this.soft = false; this.turnTo = -1; this.left = 0; this.think = 0; this.swap = 0.8; this.see = -1; this.seeT = 0; this.quick = false; this.at = -1; };

  function Melee(side, sword, friends, rnd) {
    var s = this.f = typeof side === "object" ? side : SIDES[side], n, a; this.practice = side === 0; this.S = D.SWORDS[sword || 0]; this.r = rnd || Math.random; this.men = [new Man(0, 0, "You", null, 100)]; this.t = 0; this.log = []; this.over = this.won = false; this.parries = this.downs = this.falls = this.calls = 0; this.rally = 0; this.buf = -1; this.bufT = 0; this.held = -1;
    for (n = 0; n < 2; n++) { var q = FRIENDS[friends[n]], m = new Man(n + 1, 0, q.name, q.man, q.man.hp); m.draw = q.draw; m.mend = q.mend; this.men.push(m); }
    for (n = 0; n < s.men; n++) { var c = n === 0 && s.cap, k = c ? s.cap : s.man, e = new Man(3 + n, 1, c ? s.captain : "", k, k.hp); e.cap = !!c; this.men.push(e); }
    for (n = 0; n < this.men.length; n++) { m = this.men[n]; var many = m.team ? s.men : 3, j = m.team ? n - 3 : n === 0 ? 1 : n === 1 ? 0 : 2; m.x = (j - (many - 1) / 2) * 1.9; m.z = m.team ? 3.2 + (j % 2) * 0.7 : -3.2 - (j % 2) * 0.4; m.yaw = m.team ? Math.PI : 0; m.think = 1.2 + this.r() * 1.4; m.guard = m.i ? 1 : -1; }
    for (n = 0; n < this.men.length; n++) this.choose(this.men[n]);
  }
  Melee.prototype = {
    say: function (e, a, d, o) { o = o || {}; o.e = e; o.a = a ? a.i : -1; o.d = d ? d.i : -1; this.log.push(o); },
    spend: function (m, n) { m.breath = Math.max(0, m.breath - n); m.idle = 0; },
    dist: function (a, b) { var x = a.x - b.x, z = a.z - b.z; return Math.sqrt(x * x + z * z); },
    up: function (team) { var n = 0; this.men.forEach(function (m) { if (m.team === team && m.st !== "down") n++; }); return n; },
    load: function (i, but) { var n = 0; this.men.forEach(function (m) { if (m.tgt === i && m.i !== but && m.st !== "down") n++; }); return n; },
    // who he goes for: near, not already mobbed, and never more on you than the company's allowed
    choose: function (m) { var best = -1, bs = 1e9, k; for (k = 0; k < this.men.length; k++) { var q = this.men[k]; if (q.team === m.team || q.st === "down") continue; var l = this.load(q.i, m.i), s = this.dist(m, q) + l * 2.4 - (q.draw - 1) * 3; if (q.i === 0 && l >= this.f.press) s += 20; if (m.i === 0) s = this.dist(m, q) - (q.tgt === 0 ? 1.5 : 0); if (s < bs) { bs = s; best = q.i; } } m.tgt = best; m.re = 4 + this.r() * 4; },
    // ── you ──
    cut: function (line) { this.buf = line; this.bufT = 0.32; },
    step: function () { var m = this.men[0]; if (this.over || m.st === "open" || m.st === "step" || m.st === "down" || (m.st === "cut" && m.t < m.w)) return false; this.spend(m, 12); m.st = "step"; m.t = 0; m.dur = STEP; m.guard = -1; this.say("step", m); return true; },
    next: function () { var m = this.men[0], a0 = m.yaw, best = -1, ba = 9, k; if (m.tgt >= 0) { var c = this.men[m.tgt]; a0 = Math.atan2(c.x - m.x, c.z - m.z); } for (k = 3; k < this.men.length; k++) { var q = this.men[k]; if (q.st === "down" || k === m.tgt) continue; var a = wrap(a0 - Math.atan2(q.x - m.x, q.z - m.z)); if (a <= 0) a += 2 * Math.PI; if (a < ba) { ba = a; best = k; } } if (best >= 0) { m.tgt = best; this.say("mark", m, this.men[best]); } return best >= 0; },
    call: function () { var me = this.men[0], self = this; if (this.rally < 100 || me.st === "down" || this.over) return false; this.rally = 0; this.calls++; me.breath = 100; me.hp = Math.min(me.max, me.hp + 25); this.say("rally", me); this.men.forEach(function (m) { if (m.i === 0) return; if (m.team === 0) { if (m.st === "down") { m.fresh(); m.hp = m.max * 0.5; m.think = 0.8; m.guard = 1; self.choose(m); self.say("rise", me, m); } else { m.hp = Math.min(m.max, m.hp + m.max * 0.45); m.breath = 100; } } else if (m.st !== "down" && self.dist(me, m) < 3.4) { m.st = "open"; m.t = 0; m.dur = 1.3; m.guard = -1; m.left = 0; } }); return true; },
    fill: function (n) { var was = this.rally; this.rally = Math.min(100, this.rally + n); if (was < 100 && this.rally >= 100) this.say("ready"); },
    swing: function (m, line, w, rec, crush, at) { m.st = "cut"; m.t = 0; m.line = line; m.w = w; m.rec = rec; m.hit = false; m.crush = !!crush; m.turnTo = -1; m.guard = -1; m.at = at; },
    mine: function (dt, guard) {
      var m = this.men[0], S = this.S, fresh = guard >= 0 && guard !== this.held; this.held = guard; this.bufT -= dt; if (this.bufT <= 0) this.buf = -1; if (m.st === "down") return;
      if (this.buf >= 0 && m.tgt >= 0) { var flow = m.st === "cut" && m.hit && m.chain < 3 && m.t > m.w + 0.10; if (m.st === "ready" || flow) { var L = this.buf, cost = 11 * S.cost; this.buf = -1; m.chain = flow ? m.chain + 1 : 1; m.soft = m.breath < cost; m.same = m.last === L ? m.same + 1 : 0; m.last = L; this.spend(m, cost); this.swing(m, L, (flow ? 0.23 : 0.28) / S.quick * (m.soft ? 1.6 : 1), m.chain === 3 ? 0.52 : 0.34, false, m.tgt); this.say("swish", m, this.men[m.tgt], { line: L }); this.glimpse(this.men[m.tgt], m, L); } }
      if (guard >= 0) { if (m.st === "cut" && ((fresh && m.t < m.w * 0.45) || (m.hit && m.t > m.w + 0.12))) { m.st = "ready"; m.chain = 0; } if (m.st === "ready" && m.guard !== guard) { m.sharp = fresh && m.raised > 0.42; m.guard = guard; m.gt = 0; m.raised = 0; } } else m.guard = -1; },
    // whether the man struck at sees it in time to put his shield there
    glimpse: function (d, a, L) { if (d.i === 0 || d.st !== "ready") return; if (d.tgt !== a.i) { d.see = -1; return; } var p = d.K.block + (a.i === 0 ? 0.13 * Math.min(3, a.same) + (d.guard === L ? 1 : 0) - (a.chain > 1 ? 0.06 : 0) : 0) - (d.breath < 25 ? 0.25 : 0); if (this.r() < p) { d.see = L; d.seeT = 0.08 + this.r() * 0.10; } else { d.see = -1; if (a.i !== 0 && d.guard === L) d.guard = (L + 1) % 3; } },
    // the next blow that will reach you, and whose
    threat: function () { var b = null; this.men.forEach(function (m) { if (m.team === 1 && m.st === "cut" && !m.hit && m.at === 0 && (!b || m.w - m.t < b.w - b.t)) b = m; }); return b; },
    clear: function (land) { var ok = true; this.men.forEach(function (m) { if (m.team === 1 && m.st === "cut" && !m.hit && m.at === 0 && Math.abs(m.w - m.t - land) < 0.55) ok = false; }); return ok; },   // blows at you never come two at the same instant
    // ── everyone else ──
    his: function (h, dt) {
      var r = this.r, f = h.K, d; if (h.st === "down") return; h.re -= dt; if (h.tgt < 0 || this.men[h.tgt].st === "down" || (h.re <= 0 && h.st === "ready" && h.left <= 0)) this.choose(h); if (h.tgt < 0) return; d = this.men[h.tgt];
      if (h.see >= 0 && h.st === "ready") { h.seeT -= dt; if (h.seeT <= 0) { h.guard = h.see; h.gt = 1; h.see = -1; h.swap = 0.5 + r() * 0.5; } }
      if (h.st === "cut" && h.turnTo >= 0 && h.t > h.w * 0.40) { h.line = h.turnTo; h.turnTo = -1; this.say("turn", h, null, { line: h.line }); }
      if (h.st !== "ready") return; h.swap -= dt; if (h.swap <= 0 && h.see < 0) { h.guard = Math.floor(r() * 3); h.swap = 0.8 + r() * 1.1; }
      h.think -= dt; if (h.think > 0 || this.dist(h, d) > REACH || d.st === "down") return;
      if (h.breath < 14) { h.left = 0; h.st = "open"; h.t = 0; h.dur = 1.5; h.guard = -1; this.say("puffed", h); h.think = 0.7; return; }
      var first = h.left <= 0; if (first) h.left = 1 + Math.floor(r() * f.flurry); var crush = h.left === 1 && r() < f.crush, L = Math.floor(r() * 3), w = (crush ? 1.15 : h.quick ? Math.max(0.55, f.wind * 0.75) : first ? f.wind : f.next) * (0.94 + r() * 0.12); if (h.quick) crush = false; h.quick = false; if (d.i === 0 && !this.clear(w)) { h.think = 0.18; h.left = 0; return; }
      this.swing(h, L, w, crush ? 0.75 : 0.40, crush, d.i); if (d.i === 0 && !crush && first && r() < f.feint) { h.turnTo = L; h.line = (L + 1 + Math.floor(r() * 2)) % 3; } this.spend(h, (crush ? 24 : 15) / f.breath); h.left--; h.think = h.left > 0 ? 0.02 : f.rest * (0.7 + r() * 0.8); if (d.i === 0) this.say("tell", h, d, { line: h.line, crush: crush }); else this.glimpse(d, h, h.line);
    },
    land: function (a) {
      a.hit = true; var d = this.men[a.at], mine = a.i === 0, me = d.i === 0, L = a.line, o = { line: L, crush: a.crush }; if (d.st === "down" || this.dist(a, d) > REACH + 0.45) { a.rec += 0.1; this.say("miss", a, d, o); return; }
      var dmg = mine ? 5.2 * this.S.dmg * (a.chain === 3 ? 1.45 : 1) * (a.soft ? 0.35 : 1) : a.K.dmg * (a.crush ? 1.6 : 1) * (me ? 1 : a.team ? 0.8 : 0.45); if (d.st === "step" && d.t < STEP * 0.86) { a.rec += a.crush ? 0.75 : 0.30; this.say("miss", a, d, o); return; }
      var behind = !me && d.tgt !== a.i && d.st !== "open"; if (d.st === "ready" && d.guard === L && !a.crush && !behind) {
        if (me && d.sharp && d.gt < PARRY) { a.st = "open"; a.t = 0; a.dur = 1.5; a.left = 0; a.think = 0.6; a.guard = -1; d.breath = Math.min(100, d.breath + 16); d.tgt = a.i; this.parries++; this.fill(20); this.say("parry", a, d, o); return; }
        this.spend(d, me ? 10 : 6); a.rec += mine ? 0.24 : 0.10; if (mine) { a.chain = 3; if (this.r() < d.K.answer) { d.left = 0; d.think = 0; d.quick = true; } } if (d.breath <= 0) { d.st = "open"; d.t = 0; d.dur = 0.9; d.guard = -1; this.say("broken", a, d, o); return; } this.say("block", a, d, o); return; }
      var open = d.st === "open"; if (open) dmg *= 1.45; else if (behind) dmg *= 1.5; else if (d.st === "cut" && !d.hit) dmg *= 0.75; if (d.guard >= 0 && a.crush) dmg *= 0.7; d.hp = Math.max(0, d.hp - dmg); o.dmg = dmg; o.open = open; o.behind = behind;
      if (mine) { this.fill(3); d.taken++; if (behind) { d.tgt = 0; d.re = 4; } else if (!open && d.st === "ready" && d.taken >= 2) { d.taken = 0; d.guard = L; d.see = -1; d.think = Math.min(d.think, 0.35); } } else { d.chain = 0; if (d.st === "ready" && me) d.guard = -1; if (a.crush && d.st !== "open") { d.st = "open"; d.t = 0; d.dur = 0.7; } }
      this.say("hit", a, d, o); if (d.hp <= 0) this.fell(a, d); },
    fell: function (a, d) { d.st = "down"; d.t = 0; d.guard = -1; d.left = 0; d.vx = d.vz = 0; this.say("fall", a, d); if (a.i === 0) { this.downs++; this.fill(20); } if (d.i === 0) this.falls++; if (this.men[0].tgt === d.i) this.choose(this.men[0]); if (this.up(1) === 0) { this.over = true; this.won = true; } else if (d.i === 0 && (this.falls > 1 || this.up(0) === 0)) this.over = true; },
    run: function (m, dt) { m.t += dt; m.gt += dt; m.raised += dt; m.idle += dt; if (m.st === "cut" && m.t >= m.w + m.rec) { m.st = "ready"; m.chain = 0; m.t = 0; m.taken = 0; } if ((m.st === "open" || m.st === "step") && m.t >= m.dur) { m.st = "ready"; m.t = 0; m.taken = 0; if (m.i) m.guard = Math.floor(this.r() * 3); } if (m.idle > 0.45 && m.st !== "down") m.breath = Math.min(100, m.breath + (m.guard >= 0 && m.i === 0 ? 14 : 28) * dt);
      if (m.i === 0 && m.st === "down" && m.t > 2.2 && !this.over) { var h = null, k; for (k = 1; k < 3; k++) if (this.men[k].st !== "down") h = this.men[k]; if (!h) { this.over = true; return; } m.fresh(); m.hp = m.max * 0.6; this.choose(m); this.say("rise", h, m); this.men.forEach(function (q) { if (q.team === 1) { q.think = Math.max(q.think, 1.2); if (q.st === "cut" && q.at === 0) { q.st = "ready"; q.t = 0; q.left = 0; q.guard = 1; } } }); } },
    // feet: up to your man, not on top of anyone, inside the ring
    walk: function (m, dt) {
      if (m.st === "down") return; var th = m.i === 0 && m.guard >= 0 ? this.threat() : null, d = th || (m.tgt >= 0 ? this.men[m.tgt] : null), vx = 0, vz = 0, k, sp = m.i === 0 ? 3.6 : 2.5;
      if (d) { var dx = d.x - m.x, dz = d.z - m.z, L = Math.sqrt(dx * dx + dz * dz) || 0.01, face = Math.atan2(dx, dz), turn = wrap(face - m.yaw), lim = (m.i === 0 ? 13 : 8) * dt; m.yaw = wrap(m.yaw + clamp(turn, -lim, lim)); dx /= L; dz /= L;
        if (m.st === "step") { vx = -dx * 3.0; vz = -dz * 3.0; } else if (m.st !== "open" && !th) { var want = L - GAP, go = clamp(want * 3, -1, 1) * sp; if (Math.abs(want) < 0.12) go = 0; if (m.st === "cut") go *= m.i === 0 ? 1 : 0.35; vx = dx * go; vz = dz * go;
          var y = this.men[0]; if (m.team === 1 && m.tgt === 0 && y.tgt >= 0 && y.tgt !== m.i && L < 3.2) { var c = this.men[y.tgt], off = wrap(Math.atan2(-dx, -dz) - Math.atan2(c.x - y.x, c.z - y.z)); if (Math.abs(off) > 0.95) { var g = (off > 0 ? -1 : 1) * 2.0; vx += -dz * g; vz += dx * g; } } } }   // he circles round to where you can see him
      for (k = 0; k < this.men.length; k++) { var q = this.men[k]; if (q === m) continue; var x = m.x - q.x, z = m.z - q.z, l = Math.sqrt(x * x + z * z) || 0.01, near = q.st === "down" ? 0.8 : 1.45; if (l < near) { var p = (near - l) * 3.2; vx += x / l * p; vz += z / l * p; } }
      var e = 1 - Math.exp(-10 * dt); m.vx += (vx - m.vx) * e; m.vz += (vz - m.vz) * e; m.x += m.vx * dt; m.z += m.vz * dt; var R = Math.sqrt(m.x * m.x + m.z * m.z); if (R > RING) { m.x *= RING / R; m.z *= RING / R; } },
    tick: function (dt, guard) {
      var k, n = this.men.length, heal = 0; this.t += dt; if (this.over) { for (k = 0; k < n; k++) this.men[k].t += dt; return; }
      for (k = 0; k < n; k++) this.run(this.men[k], dt); if (this.over) return; for (k = 1; k < 3; k++) if (this.men[k].st !== "down") heal += this.men[k].mend; if (heal) for (k = 0; k < 3; k++) { var q = this.men[k]; if (q.st !== "down") q.hp = Math.min(q.max, q.hp + heal * dt); }
      if (this.men[0].tgt < 0 || this.men[this.men[0].tgt].st === "down") this.choose(this.men[0]); this.mine(dt, guard); for (k = 1; k < n; k++) this.his(this.men[k], dt); for (k = 0; k < n; k++) this.walk(this.men[k], dt);
      for (k = 0; k < n && !this.over; k++) { var m = this.men[k]; if (m.st === "cut" && !m.hit && m.t >= m.w) this.land(m); } },
    stars: function () { return this.won && !this.practice ? [true, this.falls === 0, this.calls === 0] : [false, false, false]; }
  };
  root.MELEE = { SIDES: SIDES, FRIENDS: FRIENDS, BANNERS: BANNERS, RANKS: RANKS, STARS: STARS, rank: rank, Melee: Melee, PARRY: PARRY, GAP: GAP, RING: RING, clamp: clamp, wrap: wrap };
})(typeof window !== "undefined" ? window : module.exports);
