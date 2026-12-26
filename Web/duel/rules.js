// The duel: the rules alone (no drawing). Kept in step with Assets/Luminar/Scripts/LuminarDuelRules.cs.
// Two knights, blunted swords, best of three falls. Everything goes by three LINES: 0 low, 1 level, 2 high.
//   CUT     along a line. If his shield is on that line it's turned; on another, or down, it lands. Up to three in a flow.
//   GUARD   hold your shield on the line he's winding up for and the blow is stopped, at some cost in breath.
//   PARRY   raise it there (or move it there) just before the blow lands and it's thrown aside: he's left wide open.
//   STEP    back out of reach. The only answer to a crushing blow, which no shield will stop.
//   BREATH  every cut, block and step costs some. Swing wildly and your blows come slow and soft until you've got it back.
// Being hit doesn't stop a man who's already swinging, so trading blows is a poor bargain. No dice for you, and none hidden:
// only the opponent's mind (which line, when, whether he sees your cut coming) is chance.
(function (root) {
  "use strict";
  var FOES = [
    { id: "godric", name: "Godric, Master-at-Arms", says: "He'll go slowly, and call out every blow. Practice.", hp: 100, dmg: 7, wind: 1.35, next: 1.2, flurry: 1, rest: 1.5, block: 0.25, learn: 0.1, answer: 0.0, feint: 0, crush: 0.12, parry: 0, breath: 1, col: "#6a5a44", second: "#d8c8a0", crest: "cross", gold: 0, xp: 0 },
    { id: "aldous", name: "Squire Aldous", says: "Careful. He hides behind his shield and waits for you to do something silly.", hp: 104, dmg: 17, wind: 1.02, next: 0.9, flurry: 1, rest: 1.0, block: 0.55, learn: 0.16, answer: 0.62, feint: 0, crush: 0, parry: 0, breath: 1, col: "#3a6a7a", second: "#e8e0c8", crest: "chevron", gold: 20, xp: 30 },
    { id: "brannoc", name: "Brannoc the Red", says: "He never stops swinging. But then, he never stops to breathe, either.", hp: 124, dmg: 16, wind: 0.84, next: 0.58, flurry: 4, rest: 0.62, block: 0.4, learn: 0.1, answer: 0.35, feint: 0, crush: 0.16, parry: 0, breath: 0.62, col: "#a8321e", second: "#2a2220", crest: "boar", gold: 40, xp: 50 },
    { id: "isolde", name: "Lady Isolde", says: "Her sword starts one way and arrives another. Trust the second look, not the first.", hp: 130, dmg: 20, wind: 0.76, next: 0.57, flurry: 2, rest: 0.72, block: 0.56, learn: 0.16, answer: 0.55, feint: 0.5, crush: 0.10, parry: 0.10, breath: 1.1, col: "#4a2a7a", second: "#e0d0f0", crest: "star", gold: 70, xp: 70 },
    { id: "lionel", name: "Ser Lionel, the King's Champion", says: "The finest sword in the kingdom, and he's very polite about it.", hp: 148, dmg: 23, wind: 0.69, next: 0.51, flurry: 3, rest: 0.55, block: 0.62, learn: 0.16, answer: 0.65, feint: 0.32, crush: 0.16, parry: 0.18, breath: 1.25, col: "#c8a030", second: "#7a1420", crest: "lion", gold: 150, xp: 120 }
  ];
  // swords: how hard, how quick, how much breath
  var SWORDS = [
    { id: "arming", name: "Arming sword", note: "The yard's own. Straight, honest, and a little dented.", dmg: 1, quick: 1, cost: 1, stars: 0, blade: "#c8d0da", hilt: "#8a6a34" },
    { id: "side", name: "Side-sword", note: "Slim and quick. Lighter blows, but less breath spent on them.", dmg: 0.86, quick: 1.22, cost: 0.8, stars: 2, blade: "#dfe8f0", hilt: "#4a4a58" },
    { id: "falchion", name: "Falchion", note: "Broad and heavy. Slow, tiring, and they remember it.", dmg: 1.28, quick: 0.84, cost: 1.25, stars: 5, blade: "#aab2bc", hilt: "#5a2e1c" },
    { id: "champion", name: "The King's sword", note: "Lent to one knight in a generation. Quick and strong.", dmg: 1.12, quick: 1.12, cost: 0.95, stars: 9, blade: "#f4f0dc", hilt: "#e0b03c" }
  ];
  // crests for the shield: boxes [x, y, wide, high, turn in degrees], in shield-sized units
  var CRESTS = [
    { id: "luminar", name: "The arms of Luminar", stars: 0, arms: 1, d: [[0, 0.04, 0.09, 0.52, 0], [0, 0.12, 0.36, 0.09, 0]] },
    { id: "star", name: "The morning star", stars: 1, d: [[0, 0.06, 0.07, 0.46, 0], [0, 0.06, 0.07, 0.46, 60], [0, 0.06, 0.07, 0.46, 120]] },
    { id: "chevron", name: "The mountain", stars: 3, d: [[-0.10, 0, 0.08, 0.32, -42], [0.10, 0, 0.08, 0.32, 42], [-0.10, 0.16, 0.08, 0.32, -42], [0.10, 0.16, 0.08, 0.32, 42]] },
    { id: "anchor", name: "The anchor of hope", stars: 4, d: [[0, 0.04, 0.07, 0.46, 0], [0, 0.19, 0.26, 0.07, 0], [-0.10, -0.13, 0.07, 0.20, 50], [0.10, -0.13, 0.07, 0.20, -50]] },
    { id: "crown", name: "The crown of life", stars: 7, d: [[0, -0.06, 0.40, 0.10, 0], [-0.16, 0.08, 0.07, 0.24, 14], [0, 0.10, 0.08, 0.28, 0], [0.16, 0.08, 0.07, 0.24, -14]] },
    { id: "lion", name: "The Lion of Judah", stars: 11, d: [[0, 0.10, 0.20, 0.20, 45], [0, 0.10, 0.20, 0.20, 0], [0.02, -0.08, 0.16, 0.22, 0], [-0.05, -0.20, 0.05, 0.14, 0], [0.09, -0.20, 0.05, 0.14, 0], [0.15, -0.02, 0.04, 0.20, -30], [0.20, 0.09, 0.08, 0.08, 45]] },
    { id: "cross", name: "The cross", stars: 0, d: [[0, 0.04, 0.09, 0.52, 0], [0, 0.12, 0.36, 0.09, 0]] },
    { id: "boar", name: "", stars: 99, d: [[0, 0.02, 0.36, 0.18, 0], [0.19, 0.0, 0.14, 0.12, 20], [-0.12, -0.12, 0.05, 0.14, 0], [0.10, -0.12, 0.05, 0.14, 0], [0, 0.13, 0.26, 0.04, 0]] }
  ];
  var RANKS = [[0, "New to the ring"], [2, "Yard fighter"], [4, "Sword of the ring"], [7, "Blade of Stormgate"], [10, "Master of the sword"], [12, "The King's own sword"]];
  var STARS = ["Win the bout", "Win without losing a fall", "Win with five clean parries"];
  var LINES = ["low", "level", "high"], PARRY = 0.26, STEP = 0.46, FALLS = 2;
  function clamp(v, a, b) { return v < a ? a : v > b ? b : v; }
  function rank(n) { var r = RANKS[0][1]; RANKS.forEach(function (q) { if (n >= q[0]) r = q[1]; }); return r; }
  function Man(hp) { this.max = hp; this.fresh(); }
  Man.prototype.fresh = function () { this.hp = this.max; this.breath = 100; this.st = "ready"; this.t = 0; this.dur = 0; this.line = 1; this.w = 0; this.rec = 0; this.hit = false; this.crush = false; this.chain = 0; this.guard = -1; this.gt = 9; this.raised = 9; this.sharp = false; this.idle = 0; this.taken = 0; this.last = -1; this.same = 0; this.soft = false; this.turnTo = -1; };

  function Duel(foe, sword, rnd) { this.f = typeof foe === "object" ? foe : FOES[foe]; this.practice = foe === 0; this.S = SWORDS[sword || 0]; this.r = rnd || Math.random; this.me = new Man(100); this.him = new Man(this.f.hp); this.falls = [0, 0]; this.parries = 0; this.landed = 0; this.over = false; this.won = false; this.log = []; this.teach = 0; this.round = 0;   // teach: in practice, 1 no crushing blows yet, 2 nothing but
     this.begin(); }
  Duel.prototype = {
    begin: function () { this.round++; this.me.fresh(); this.him.fresh(); this.t = 0; this.fell = 0; this.buf = -1; this.bufT = 0; this.left = 0; this.think = 1.6 + this.r() * 0.6; this.swap = 0.8; this.him.guard = 1; this.see = -1; this.seeT = 0; this.quick = false; this.held = -1; },
    say: function (e, o) { o = o || {}; o.e = e; this.log.push(o); },
    spend: function (m, n) { m.breath = Math.max(0, m.breath - n); m.idle = 0; },
    // ── you ──
    cut: function (line) { this.buf = line; this.bufT = 0.32; },
    step: function () { var m = this.me; if (m.st === "open" || m.st === "step" || m.st === "down" || this.fell || (m.st === "cut" && m.t < m.w)) return false; this.spend(m, 12); m.st = "step"; m.t = 0; m.dur = STEP; m.guard = -1; this.say("step"); return true; },
    swing: function (m, line, w, rec, crush) { m.st = "cut"; m.t = 0; m.line = line; m.w = w; m.rec = rec; m.hit = false; m.crush = !!crush; m.turnTo = -1; m.guard = -1; },
    mine: function (dt, guard) {
      var m = this.me, S = this.S, fresh = guard >= 0 && guard !== this.held; this.held = guard; this.bufT -= dt; if (this.bufT <= 0) this.buf = -1;
      if (this.buf >= 0) { var flow = m.st === "cut" && m.hit && m.chain < 3 && m.t > m.w + 0.10; if (m.st === "ready" || flow) { var L = this.buf, cost = 13 * S.cost; this.buf = -1; m.chain = flow ? m.chain + 1 : 1; m.soft = m.breath < cost; m.same = m.last === L ? m.same + 1 : 0; m.last = L; this.spend(m, cost); this.swing(m, L, (flow ? 0.23 : 0.28) / S.quick * (m.soft ? 1.6 : 1), m.chain === 3 ? 0.56 : 0.36, false); this.say("swish", { me: true, line: L }); this.glimpse(L); } }
      if (guard >= 0) { if (m.st === "cut" && ((fresh && m.t < m.w * 0.45) || (m.hit && m.t > m.w + 0.12))) { m.st = "ready"; m.chain = 0; } if (m.st === "ready") this.raise(m, guard, fresh); } else m.guard = -1; },
    raise: function (m, g, fresh) { if (m.guard === g) return; m.sharp = fresh && m.raised > 0.42;   // a shield already held up can't parry: it has to be moved to meet the blow
      m.guard = g; m.gt = 0; m.raised = 0; },
    // ── him ──
    glimpse: function (L) { var h = this.him, f = this.f, p = f.block + f.learn * Math.min(3, this.me.same) + (h.guard === L ? 1 : 0) - (h.breath < 25 ? 0.25 : 0) - (this.me.chain > 1 ? 0.06 : 0); if (h.st === "ready" && this.r() < p) { this.see = L; this.seeT = 0.08 + this.r() * 0.10; this.sharp = this.r() < f.parry; } else this.see = -1; },
    his: function (dt) {
      var h = this.him, m = this.me, f = this.f, r = this.r;
      if (this.see >= 0 && h.st === "ready") { this.seeT -= dt; if (this.seeT <= 0) { h.guard = this.see; h.gt = this.sharp ? 0 : 1; h.sharp = this.sharp; this.see = -1; this.swap = 0.5 + r() * 0.5; } }
      if (h.st === "cut" && h.turnTo >= 0 && h.t > h.w * 0.40) { h.line = h.turnTo; h.turnTo = -1; this.say("turn", { line: h.line }); }
      if (h.st !== "ready") return;
      this.swap -= dt; if (this.swap <= 0 && this.see < 0) { h.guard = Math.floor(r() * 3); h.gt = 1; h.sharp = false; this.swap = 0.8 + r() * 1.1; }
      this.think -= dt; if (this.think > 0 || (m.st === "cut" && !m.hit && this.left <= 0)) return;
      if (h.breath < 14) { this.left = 0; h.st = "open"; h.t = 0; h.dur = 1.7; h.guard = -1; this.say("puffed"); this.think = 0.7; return; }   // blown: he drops his guard to breathe
      var first = this.left <= 0; if (first) this.left = 1 + Math.floor(r() * f.flurry); var crush = this.left === 1 && r() < f.crush, L = Math.floor(r() * 3); if (this.teach) crush = this.teach === 2; var w = (crush ? 1.15 : this.quick ? Math.max(0.5, f.wind * 0.72) : first ? f.wind : f.next) * (0.94 + r() * 0.12); if (this.quick) crush = false; this.quick = false;
      this.swing(h, L, w, crush ? 0.75 : 0.40, crush); if (!crush && first && r() < f.feint) { h.turnTo = L; h.line = (L + 1 + Math.floor(r() * 2)) % 3; } this.spend(h, (crush ? 24 : 15) / f.breath); this.left--; this.think = this.left > 0 ? 0.02 : f.rest * (0.7 + r() * 0.7); this.say("tell", { line: h.line, crush: crush });
    },
    // ── a blow arrives ──
    land: function (a, d, mine) {
      a.hit = true; var L = a.line, dmg = mine ? 7 * this.S.dmg * (a.chain === 3 ? 1.45 : 1) * (a.soft ? 0.35 : 1) : this.f.dmg * (a.crush ? 1.6 : 1), o = { me: mine, line: L, crush: a.crush };
      if (d.st === "step" && d.t < STEP * 0.86) { a.rec += a.crush ? 0.75 : 0.30; this.say("miss", o); return; }
      if (d.st === "ready" && d.guard === L && !a.crush) {
        if (d.sharp && d.gt < PARRY) { a.st = "open"; a.t = 0; a.dur = mine ? 0.75 : 1.35; a.chain = 0; a.guard = -1; d.breath = Math.min(100, d.breath + 16); if (!mine) { this.parries++; this.left = 0; this.think = 0.5 + this.r() * 0.4; } this.say("parry", o); return; }
        this.spend(d, mine ? 6 : 11); a.rec += mine ? 0.24 : 0.10; if (mine) { a.chain = 3; if (this.r() < this.f.answer) { this.left = 0; this.think = 0; this.quick = true; } } if (d.breath <= 0) { d.st = "open"; d.t = 0; d.dur = 0.9; d.guard = -1; this.say("broken", o); return; } this.say("block", o); return; }
      var open = d.st === "open"; if (open) dmg *= 1.45; else if (d.st === "cut" && !d.hit) dmg *= 0.75; if (d.guard >= 0 && a.crush) dmg *= 0.7;
      d.hp = Math.max(0, d.hp - dmg); o.dmg = dmg; o.open = open; if (mine) { this.landed++; d.taken++; if (!open && d.st === "ready" && d.taken >= 2) { d.taken = 0; d.guard = L; d.gt = 1; this.see = -1; this.think = Math.min(this.think, 0.35); } } else { d.chain = 0; if (d.st === "ready") d.guard = -1; if (a.crush && d.st !== "open") { d.st = "open"; d.t = 0; d.dur = 0.7; } }
      this.say("hit", o); if (d.hp <= 0) { d.st = "down"; d.t = 0; d.guard = -1; this.fell = mine ? 1 : 2; this.falls[mine ? 0 : 1]++; this.say("fall", { me: mine }); if (this.practice || this.falls[0] >= FALLS || this.falls[1] >= FALLS) { this.over = true; this.won = mine; } } },
    run: function (m, dt) { m.t += dt; m.gt += dt; m.raised += dt; m.idle += dt; if (m.st === "cut" && m.t >= m.w + m.rec) { m.st = "ready"; m.chain = 0; m.t = 0; m.taken = 0; } if ((m.st === "open" || m.st === "step") && m.t >= m.dur) { m.st = "ready"; m.t = 0; m.taken = 0; if (m === this.him) m.guard = Math.floor(this.r() * 3); } if (m.idle > 0.45 && m.st !== "down") m.breath = Math.min(100, m.breath + (m.guard >= 0 && m === this.me ? 13 : 26) * dt); },
    // guard: -1 shield down, or the line it's held on
    tick: function (dt, guard) {
      if (this.fell) { this.t += dt; this.me.t += dt; this.him.t += dt; return; } this.t += dt; this.run(this.me, dt); this.run(this.him, dt); this.mine(dt, guard); this.his(dt);
      var m = this.me, h = this.him; if (m.st === "cut" && !m.hit && m.t >= m.w) this.land(m, h, true); if (!this.fell && h.st === "cut" && !h.hit && h.t >= h.w) this.land(h, m, false); },
    tell: function () { var h = this.him; return h.st === "cut" && !h.hit ? { line: h.line, u: clamp(h.t / h.w, 0, 1), left: h.w - h.t, crush: h.crush } : null; },
    stars: function () { return this.won && !this.practice ? [true, this.falls[1] === 0, this.parries >= 5] : [false, false, false]; }
  };
  root.DUEL = { FOES: FOES, SWORDS: SWORDS, CRESTS: CRESTS, RANKS: RANKS, STARS: STARS, LINES: LINES, rank: rank, Duel: Duel, PARRY: PARRY, STEP: STEP, FALLS: FALLS, clamp: clamp };
})(typeof window !== "undefined" ? window : module.exports);
