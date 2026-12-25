// The joust: the rules alone (no drawing). Kept in step with Assets/Luminar/Scripts/LuminarJoustRules.cs.
// A bout is three passes. In a pass the left hand rides and guards, the right hand has the lance:
//   SPUR   while the horses gather, a beat comes round every 0.62 s. Spur on it and he runs faster: a harder blow.
//   LANCE  hold to lower it, move to aim, let go to drive it home. Let go as the horses' heads meet for the best blow. Hold on
//          and it still lands, only weaker. Held down too long, the arm tires and the point wanders.
//   GUARD  his lance comes in high, level or low. Put your shield where it's going and it glances off.
// Every blow has a strength from 0 to about 1: where it struck x when you drove it x how fast you rode. It earns points (1 on the
// shield, 2 a good blow, 3 a broken lance) and shakes him in the saddle. Shake him right out and the bout is yours at once;
// otherwise the points decide. No dice for you, and none hidden: what you see is what you get.
(function (root) {
  "use strict";
  var FOES = [
    { id: "quintain", name: "The quintain", says: "A shield on a post, for practice. It won't hit back.", seat: 9, sway: 0, lo: 0, hi: 0, read: 60, feint: 0, turn: 0, shift: 0, helm: false, col: "#b08850", gold: 0, xp: 0 },
    { id: "bart", name: "Squire Bartholomew", says: "Brave, keen, and a little afraid of his own horse.", seat: 0.92, sway: 0.03, lo: 0.28, hi: 0.72, read: 46, feint: 0, turn: 0, shift: 0, helm: false, col: "#4a7a3a", gold: 20, xp: 30 },
    { id: "percival", name: "Ser Percival", says: "Steady in the saddle. He lands what he aims at, mostly.", seat: 1.15, sway: 0.05, lo: 0.62, hi: 1.10, read: 36, feint: 0, turn: 0, shift: 0.55, helm: true, col: "#2a4a9a", gold: 40, xp: 50 },
    { id: "cordelia", name: "Dame Cordelia", says: "The quickest lance in Stormgate. Watch her point: she changes her mind.", seat: 1.24, sway: 0.08, lo: 0.88, hi: 1.26, read: 30, feint: 0.5, turn: 15, shift: 0.8, helm: true, col: "#7a2a6a", gold: 70, xp: 70 },
    { id: "champion", name: "The Grand Champion", says: "Undefeated these five summers. They say no one has ever put him in the sand.", seat: 1.4, sway: 0.09, lo: 1.06, hi: 1.40, read: 26, feint: 0.6, turn: 12, shift: 0.9, helm: true, col: "#c8a030", gold: 150, xp: 120 }
  ];
  // lances: how hard they strike, how fast they come down, how steady
  var LANCES = [
    { id: "ash", name: "Ash lance", note: "The herald's own. Sound and honest.", power: 1, quick: 1, steady: 1, stars: 0 },
    { id: "pine", name: "Pine lance", note: "Light. Comes down fast and holds steady, but strikes softer.", power: 0.94, quick: 1.5, steady: 0.6, stars: 2 },
    { id: "oak", name: "Oak lance", note: "Heavy. Slow to lower and tiring to hold, but it lands like a gate.", power: 1.1, quick: 0.7, steady: 1.35, stars: 5 },
    { id: "gilded", name: "The Champion's lance", note: "Gilded cedar. Strong, quick and true.", power: 1.06, quick: 1.2, steady: 0.8, stars: 9 }
  ];
  var CLOTHS = [
    { id: "blue", name: "Knight's blue", a: "#24489a", b: "#e0b040", stars: 0 }, { id: "red", name: "Red and white", a: "#a82424", b: "#f0ece0", stars: 1 }, { id: "green", name: "Forest green", a: "#2e6a38", b: "#e8dcb0", stars: 3 },
    { id: "black", name: "Black and gold", a: "#22222a", b: "#e0b040", stars: 6 }, { id: "white", name: "White and crimson cross", a: "#f2efe6", b: "#b01c28", stars: 8 }, { id: "royal", name: "Royal purple", a: "#5a2a82", b: "#ffd860", stars: 11 }
  ];
  var RANKS = [[0, "Newcomer to the lists"], [2, "Squire of the lists"], [4, "Knight of the lists"], [7, "Lance of Stormgate"], [10, "Terror of the tilt"], [12, "Champion of champions"]];
  var STARS = ["Win the bout", "Put them in the sand", "Win, breaking two lances in the bout"];

  var RUN = 104, BEAT = 0.62, SLOWAT = 30, SLOW = 0.36, BOSS = 0.15, SHIELD = 0.42, HELM = 0.16, HELMY = 0.62, SPURTO = 44;
  var GOLD = [0.9, 4.6], GREEN = [0.2, 9.0];
  function clamp(v, a, b) { return v < a ? a : v > b ? b : v; }
  function rank(n) { var r = RANKS[0][1]; RANKS.forEach(function (q) { if (n >= q[0]) r = q[1]; }); return r; }

  function Bout(foe, lance, rnd) { this.f = typeof foe === "object" ? foe : FOES[foe]; this.practice = foe === 0; this.L = LANCES[lance || 0]; this.r = rnd || Math.random; this.pass = 0; this.mine = this.his = 0; this.mySeat = this.foeSeat = 100; this.turned = 0; this.broke = 0; this.over = false; this.won = false; this.log = []; this.next(); }
  Bout.prototype = {
    next: function () {
      var r = this.r, f = this.f; this.pass++; this.gap = this.practice ? RUN / 2 : RUN; this.t = 0; this.v = 0; this.hv = 0; this.cap = 9.5; this.good = 0; this.low = 0; this.held = 0; this.ax = r() < 0.5 ? -0.55 : 0.55; this.ay = -0.35; this.guard = 1; this.let = null; this.met = false; this.lastSpur = -9; this.bob = 0;
      if (this.pass > 1) { this.mySeat = Math.min(100, this.mySeat + 12); this.foeSeat = Math.min(100, this.foeSeat + 12); }
      this.aim = Math.floor(r() * 3); this.show = this.aim; if (r() < f.feint) this.show = (this.aim + 1 + Math.floor(r() * 2)) % 3;   // a feint: the point shows one way, then turns
      this.shieldTo = r() < f.shift ? (r() < 0.5 ? 0 : 2) : 1; this.shiftAt = 26 - r() * 10; this.sh = 0; this.force = f.lo + (f.hi - f.lo) * r(); this.ph = r() * 6;
    },
    // where his shield is just now, about the middle of his chest
    shield: function () { var s = this.f.sway; return { x: Math.sin(this.t * 1.7 + this.ph) * s, y: Math.sin(this.t * 1.2 + this.ph * 2) * s * 0.6 + this.sh }; },
    tell: function () { return this.practice || this.gap > this.f.read ? null : this.gap < this.f.turn || this.show === this.aim ? this.aim : this.show; },   // what his point shows: 0 low, 1 level, 2 high
    pace: function () { return this.gap < SLOWAT && !this.met ? SLOW + (1 - SLOW) * clamp((this.gap - 22) / 8, 0, 1) : 1; },
    beat: function () { return (this.t / BEAT) % 1; },
    canSpur: function () { return this.gap > SPURTO * (this.practice ? 0.5 : 1); },
    spur: function () {   // how near the beat: 2 on it, 1 near, 0 off
      if (!this.canSpur() || this.t - this.lastSpur < 0.25) return -1; this.lastSpur = this.t; var b = this.beat(), off = Math.min(b, 1 - b) * BEAT, q = off < 0.10 ? 2 : off < 0.18 ? 1 : 0; this.cap = clamp(this.cap + (q === 2 ? 0.95 : q === 1 ? 0.5 : -0.3), 8.5, 14); if (q === 2) this.good++; return q; },
    // in: hold (the lance is down), dx dy (how far the point is moved, metres), guard (0 low, 1 level, 2 high)
    step: function (real, inp) {
      if (this.met) return; var dt = real * this.pace(), f = this.f; this.t += dt; this.v += clamp(this.cap - this.v, -4 * dt, 5 * dt); if (!this.practice) this.hv += clamp(10.5 - this.hv, -4 * dt, 5 * dt); this.guard = inp.guard;
      if (inp.hold && !this.let) { this.low = Math.min(1, this.low + real * 1.5 * this.L.quick); this.held += real; } else if (!this.let) { this.low = Math.max(0, this.low - real * 2); this.held = Math.max(0, this.held - real * 1.5); }
      var tire = clamp(this.held - 4.5, 0, 3) / 3 * 0.12 * this.L.steady, T = this.t; this.wx = Math.sin(T * 2.3) * tire; this.wy = Math.sin(T * 3.1 + 1) * tire;
      if (!this.let) { this.ax = clamp(this.ax + (inp.dx || 0), -0.7, 0.7); this.ay = clamp(this.ay + (inp.dy || 0), -0.6, 0.95); }
      var S0 = this.shield(), ox = S0.x - this.ax, oy = S0.y - this.ay;   // near his shield, a still hand settles toward its middle (and only then: the point never wanders off by itself)
      if (!this.let && inp.hold && ox * ox + oy * oy < 0.12 && Math.abs(inp.dx || 0) + Math.abs(inp.dy || 0) < 0.25 * real) { var st = 1 - Math.exp(-1.5 * real); this.ax += ox * st; this.ay += oy * st; }
      if (this.gap < this.shiftAt) this.sh += clamp((this.shieldTo - 1) * 0.24 - this.sh, -0.35 * dt * 2, 0.35 * dt * 2);
      this.gap -= (this.v + this.hv) * dt; if (this.gap <= 0) this.meet();
    },
    where: function () { var s = this.shield(), x = this.ax + this.wx, y = this.ay + this.wy, m = Math.sqrt((x - s.x) * (x - s.x) + (y - s.y) * (y - s.y)), h = Math.sqrt(x * x + (y - HELMY) * (y - HELMY)); return this.f.helm && h < HELM ? "helm" : m < BOSS ? "boss" : m < SHIELD ? "shield" : "miss"; },
    strike: function () {   // he lets go: how well timed
      if (this.let || this.met || this.low < 0.6) return null; if (this.gap > GREEN[1]) { this.low = 0.3; return "early"; } var g = this.gap; this.let = { when: g >= GOLD[0] && g <= GOLD[1] ? "gold" : g >= GREEN[0] ? "green" : "late", at: this.where(), gap: g }; return this.let.when; },
    meet: function () {
      this.met = true; this.gap = 0; var L = this.let || { when: this.low > 0.75 ? "held" : "none", at: this.where() }, place = { boss: 1, helm: 1.12, shield: 0.62, miss: 0 }[L.at], when = { gold: 1, green: 0.82, late: 0.6, held: 0.62, none: 0 }[L.when], pace = 0.76 + 0.24 * clamp((this.v - 8.5) / 5, 0, 1), P = place * when * pace * this.L.power;
      var pts = P >= 0.88 ? 3 : P >= 0.55 ? 2 : P > 0 ? 1 : 0, good = this.guard === this.aim, H = this.practice ? 0 : this.force * (good ? 0.42 : this.guard === 1 || this.aim === 1 ? 0.85 : 1), hp = H >= 0.80 ? 3 : H >= 0.52 ? 2 : H >= 0.17 ? 1 : 0;
      if (good && !this.practice) this.turned++; if (pts === 3) this.broke++; this.mine += pts; this.his += hp; this.foeSeat = Math.max(0, this.foeSeat - 58 * P / this.f.seat); this.mySeat = Math.max(0, this.mySeat - 47 * H);
      this.last = { P: P, pts: pts, at: L.at, when: L.when, H: H, hp: hp, turned: good && !this.practice, foeFell: this.foeSeat <= 0, iFell: this.mySeat <= 0 };
      if (this.practice) { this.over = true; this.won = pts > 0; } else if (this.last.foeFell || this.last.iFell) { this.over = true; this.won = this.last.foeFell && (!this.last.iFell || P >= H); if (this.last.foeFell && this.last.iFell) { if (this.won) this.last.iFell = false; else this.last.foeFell = false; } } else if (this.pass >= 3 && this.mine !== this.his || this.pass >= 6) { this.over = true; this.won = this.mine > this.his; }
    },
    stars: function () { return this.won && !this.practice ? [true, this.last.foeFell, this.broke >= 2] : [false, false, false]; }
  };
  root.JOUST = { FOES: FOES, LANCES: LANCES, CLOTHS: CLOTHS, RANKS: RANKS, STARS: STARS, rank: rank, Bout: Bout, BEAT: BEAT, RUN: RUN, GOLD: GOLD, GREEN: GREEN, HELMY: HELMY, HELM: HELM, SHIELD: SHIELD, BOSS: BOSS, clamp: clamp };
})(typeof window !== "undefined" ? window : module.exports);
