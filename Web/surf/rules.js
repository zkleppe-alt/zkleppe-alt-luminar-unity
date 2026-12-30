// The surf's rules, ported line for line from Assets/Luminar/Scripts/LuminarSurfRules.cs (keep the two in step).
// Scene frame as in Unity: X along the beach, Z out to sea (break line Z = 0, beach toward -Z), y up.
(function (root) {
  var PI = Math.PI, TAU = PI * 2;
  function clamp(v, a, b) { return v < a ? a : v > b ? b : v; }
  function clamp01(v) { return clamp(v, 0, 1); }
  function angD(a) { a = (a + PI) % TAU; if (a < 0) a += TAU; return a - PI; }
  function sign(v) { return v > 0 ? 1 : v < 0 ? -1 : 0; }

  var KNIGHT = 1.8;   // the game's knight, to the top of his helm (LuminarScale.KnightHeight): every wave is sized in knights
  function knights(w) { var n = Math.round(w.A0 / KNIGHT * 2) / 2; return n + (n === 1 ? " KNIGHT" : " KNIGHTS"); }
  var SPOTS = [
    { key: "thornwood", name: "Thornwood Rivermouth", feel: "soft sandbar peaks, lefts and rights, a good place to learn",
      dir: 0, steep: 0.4, a0Min: 1.3 * KNIGHT, a0Max: 1.9 * KNIGHT, fMin: 6.6, fMax: 7.6, hollow: 0.2, peelMin: 5.6, peelMax: 6.6, durMin: 14, durMax: 19, approach: 6, lull: 20, gap: 9, jitter: 14, purse: 0.6, long: 0.25, sections: 1.2, waveK: 0.65, setMin: 3, setMax: 5 },
    { key: "saltmere", name: "Saltmere Point", feel: "a long left peeling off the Gull Head, hollow on the bigger sets",
      dir: 1, steep: 0.7, a0Min: 2.1 * KNIGHT, a0Max: 3.1 * KNIGHT, fMin: 8, fMax: 9.6, hollow: 0.6, peelMin: 6.5, peelMax: 8, durMin: 19, durMax: 26, approach: 6, lull: 24, gap: 10, jitter: 4, purse: 1, long: 0.45, sections: 1, waveK: 1, setMin: 3, setMax: 5 },
    { key: "sunfall", name: "Sunfall Reef", feel: "a fast, hollow right over the atoll's coral pass",
      dir: -1, steep: 0.95, a0Min: 2.6 * KNIGHT, a0Max: 3.5 * KNIGHT, fMin: 7.8, fMax: 9, hollow: 0.9, peelMin: 7.4, peelMax: 8.6, durMin: 16, durMax: 22, approach: 6, lull: 24, gap: 10, jitter: 3, purse: 1.5, long: 0.35, sections: 0.5, waveK: 1.15, setMin: 3, setMax: 5 },
    { key: "mistral", name: "Mistral Bluffs", feel: "the big-wave point under Mistral's cliffs",
      dir: 1, steep: 0.75, a0Min: 4.2 * KNIGHT, a0Max: 5.8 * KNIGHT, fMin: 14.5, fMax: 17.5, hollow: 0.45, peelMin: 6.6, peelMax: 7.6, durMin: 22, durMax: 30, approach: 7, lull: 34, gap: 13, jitter: 8, purse: 1.8, long: 0.45, sections: 1.6, waveK: 1.35, setMin: 3, setMax: 5 },
    // far out in the southern sea: you sail to these (Web/sail)
    { key: "elimpoint", name: "Elim Point", sea: 1, feel: "a long, gentle left that wraps right round the cay and goes on, and on",
      dir: 1, steep: 0.5, a0Min: 1.7 * KNIGHT, a0Max: 2.4 * KNIGHT, fMin: 7.6, fMax: 8.8, hollow: 0.15, peelMin: 5.6, peelMax: 6.4, durMin: 32, durMax: 42, approach: 6, lull: 22, gap: 10, jitter: 4, purse: 1.1, long: 0.4, sections: 1.4, waveK: 0.85, setMin: 3, setMax: 5 },
    { key: "outerbank", name: "The Outer Bank", sea: 1, feel: "open-ocean giants standing up on a sunken bank, with no beach behind you",
      dir: 0, steep: 0.8, a0Min: 5.4 * KNIGHT, a0Max: 6.9 * KNIGHT, fMin: 17, fMax: 20, hollow: 0.6, peelMin: 7, peelMax: 8, durMin: 22, durMax: 30, approach: 7, lull: 34, gap: 13, jitter: 9, purse: 2.4, long: 0.45, sections: 1.2, waveK: 1.5, setMin: 3, setMax: 5 }
  ];
  function spotFor(k) { for (var i = 0; i < SPOTS.length; i++) if (SPOTS[i].key === k) return SPOTS[i]; return SPOTS[1]; }
  // How much of a giant a wave is, 0 (up to about two knights) .. 1 (five and a half). A giant's a bigger place to surf, not just a
  // bigger picture: its face is as far to cross as it looks, he goes faster down it, and it gives him more room out on the shoulder.
  function giant(w) { return clamp01((w.A0 - 3.6) / 6.4); }
  var SET_SIZE = [0.88, 0.94, 1.06, 0.97, 0.92];
  var TIERS = [
    { min: 25000, name: "✝ THE NARROW WAY", gold: 400, sp: 1, xp: 120, col: "#8ef0ff", line: "You walked where few dare ride." },
    { min: 11000, name: "🏆 GOLDEN BARREL", gold: 250, sp: 1, xp: 80, col: "#ffe04a", line: "The sea itself applauds." },
    { min: 3500, name: "🥈 SILVER CURL", gold: 120, sp: 0, xp: 50, col: "#cfd8e6", line: "A rider of real grace." },
    { min: 1000, name: "🥉 BRONZE CONCH", gold: 60, sp: 0, xp: 30, col: "#d89a5e", line: "The fishermen nod approvingly." },
    { min: 0, name: "🪵 DRIFTWOOD", gold: 25, sp: 0, xp: 12, col: "#9a8a78", line: "Even falling is practice." }
  ];
  function tierFor(s) { for (var i = 0; i < TIERS.length; i++) if (s >= TIERS[i].min) return TIERS[i]; return TIERS[TIERS.length - 1]; }
  var TR = { drop: "DROP OF FAITH", cutback: "TURN OF REPENTANCE", air: "ASCENSION AIR", land: "STEADFAST LANDING", barrel: "THE NARROW WAY", missLip: "SEEK THE HEIGHTS" };
  var RIVALS = {
    thornwood: [["Ezra the river-boy", 4.0], ["Hannah of Thornwood", 3.7], ["Tom the miller's son", 3.3], ["Little Joanna", 3.5]],
    sunfall: [["Kai of Sunfall", 5.2], ["Leilani", 4.8], ["Old Makoa", 4.5], ["Pua the net-diver", 4.7]],
    mistral: [["Old Bran of the Bluffs", 5.6], ["Rhiannon of the Cliffs", 5.3], ["Gareth Stormbreak", 5.0], ["Idris the Gull", 5.1]],
    elimpoint: [["Miriam of the Springs", 4.9], ["Old Tamar", 4.5], ["Joash the palm-climber", 4.3], ["Little Dinah", 4.4]],
    outerbank: [["Ithai the Unafraid", 6.0], ["Selah of the Deep Water", 5.8], ["Captain Harod", 5.4], ["Shiphrah", 5.6]],
    saltmere: [["Surfer Zeb", 4.6], ["Netmender Dara", 4.2], ["Jonah of the Strand", 3.9], ["Ruth, Fisher Abner's girl", 4.0]]
  };
  var PLAIN = { small: 1, big: 1, turn: 1, air: 1, hang: 1, ease: 1 };   // how a board rides (boards.js); this one, like the Pilgrim, changes nothing
  // each board's own signature: for the whole special bar, one button. Those with "dur" are ridden on the face, untouchable while they
  // last; those with "up" go into the air (how hard he goes up, the pull going up and coming down, full turns)
  var SIGS = {
    pilgrim: { name: "✝ THE PILGRIM'S PRAYER", button: "PRAYER", pts: 300, dur: 2.8 },
    squire: { name: "⚔ THE ACCOLADE", button: "ACCOLADE", pts: 330, up: 8.5, g: 9, fall: 9, turns: 2 },
    loaves: { name: "✝ THE MIRACULOUS CATCH", button: "CATCH", pts: 300, dur: 2.8 },
    jonah: { name: "✝ THE GREAT FISH", button: "WHALE", pts: 360, dur: 3.8 },
    goliath: { name: "⚔ THE GIANT FALLS", button: "GIANT", pts: 340, up: 9.5, g: 9, fall: 24, turns: 0 }
  };
  // Surfers name a wave from the water, facing the beach: one that runs to the right of your screen is a left.
  function goingName(d) { return d > 0 ? "GOING LEFT ▶" : "◀ GOING RIGHT"; }
  function roundName(r) { return r === 0 ? "Round 1" : r === 1 ? "the Semifinal" : "the Final"; }
  var LINEUP = 5, X1 = 88, HEAT_TIME = 300, POP_TIME = 1.3, WAVES = 5, SESSION_TIME = 480;

  // a wave
  function Wave(o) { for (var k in o) this[k] = o[k]; this.tb = 0; this.lp = 0; this.hush = 0; this.fade = 1; this.g = 0; this.broken = false; this.dead = false; this.jump = 0; this.jumpT = -9; this.rise = 0; this.jump2 = 0; this.left = 0; this.left2 = 0; this.sections2 = []; this.better = true; this.sections = []; }
  // A wave breaks at its peak and runs off both ways. "dir" is the side being ridden (or the better one, until someone picks);
  // the other side has its own speed, length, steepness and barrel (peel2, dur2, st2, hollow2). flip() swaps the two over.
  // (it opens gently: for the first second and a half the two curls are only gathering speed, so there's time to choose a side)
  Wave.prototype.run = function () { return this.tb < 1.6 ? this.tb * this.tb / 3.2 : this.tb - 0.8; };
  Wave.prototype.brokenLen = function () { return this.peel * this.run() + this.jump; };
  Wave.prototype.span = function () { return this.broken ? this.brokenLen() + this.peel2 * this.run() + this.jump2 : 0; };   // curl to curl
  Wave.prototype.curlX = function () { return this.peakX + this.dir * (this.broken ? this.brokenLen() : 0); };
  Wave.prototype.curlSpeed = function () { return this.broken ? this.peel * Math.min(1, this.tb / 1.6) : 0; };
  Wave.prototype.grow = function () { return (this.broken ? 1 : 0.3 + 0.7 * Math.pow(this.g, 1.4)) * this.rise; };
  Wave.prototype.flip = function () {
    var me = this; [["peel", "peel2"], ["dur", "dur2"], ["st", "st2"], ["hollow", "hollow2"], ["jump", "jump2"], ["left", "left2"], ["sections", "sections2"]].forEach(function (q) { var v = me[q[0]]; me[q[0]] = me[q[1]]; me[q[1]] = v; });
    this.dir = -this.dir; this.better = !this.better;
  };
  // ── the wave's shape ──  (x: along the wave from the ridden curl, + down the line; past the middle of the whitewater it's
  // the other shoulder's, measured from its own curl)
  function side(w, x) { return clamp01((x + w.span() / 2) / 7 + 0.5); }   // 1 on the ridden side, 0 on the other, blended in the foam between
  function lipOpen1(w, hollow) { return hollow && w.broken ? clamp01(0.55 + 0.45 * Math.sin(w.lp * 0.45)) * clamp01(w.tb / 1.5) * w.fade : 0; }
  function lipOpenOf(w, other) { return lipOpen1(w, other ? w.hollow2 : w.hollow); }
  function tubeLen(w, other) { return Math.min(9 * lipOpenOf(w, other), w.span() / 2); }   // the face stands this far back behind the curl while the lip's thrown: the barrel
  // how hollow the face stands (0 a soft slope .. 1 a wall curling to vertical at the lip): steepest in the pocket, easing off
  // down the shoulder, breathing as the wave runs over shallow and deep
  function steep1(w, st, x) {
    var pocket = x > 2 ? Math.exp(-(x - 2) / 15) : 1, breathe = 0.87 + 0.13 * Math.sin(w.tb * 0.6 + w.peakX);
    return clamp01(st * (0.5 + 0.5 * clamp01(w.tb / 1.2)) * (0.3 + 0.7 * pocket) * breathe);
  }
  function steepAt(w, x) {
    var k = side(w, x);
    if (!w.broken) return (w.st * k + w.st2 * (1 - k)) * 0.5 * clamp01((w.g - 0.7) / 0.3);
    return (k > 0 ? steep1(w, w.st, x) * k : 0) + (k < 1 ? steep1(w, w.st2, -x - w.span()) * (1 - k) : 0);
  }
  // across the wave, z from the lip's line (0) to the trough (F): a soft slope blended into a quarter-round hollow
  function faceP(w, z, x) {
    if (z < 0) return Math.exp(-(z / 7) * (z / 7));
    if (z >= w.F) return 0;
    var q = 1 - z / w.F, st = steepAt(w, x), pow = w.broken ? 1.6 : 2.6 - 1.0 * w.g;
    return Math.pow(q, pow) * (1 - st) + (1 - Math.sqrt(Math.max(0, 1 - q * q))) * st;
  }
  // where on the face s is (0 trough .. 1 lip), out from the lip's line
  function zFace(w, s, x) { var st = steepAt(w, x); return w.F * ((1 - s) * (1 - st) + (1 - Math.sin(clamp01(s) * PI / 2)) * st); }
  // behind the curl the broken wave rolls down gradually, the taller the longer, and stays a good wall of white water
  function slump(d, A0) { d /= Math.max(3.2, A0); return 0.46 + 0.54 * Math.exp(-d * d); }
  function ax1(x, L, reach, A0) { return x >= 0 ? (0.32 + 0.68 * Math.exp(-x / reach)) * clamp01((X1 - x) / 30) : x >= -L ? 1 : slump(x + L, A0); }
  function axBroken(w, x) {
    var k = side(w, x);
    return w.A0 * ((k > 0 ? ax1(x, tubeLen(w), w.reach, w.A0) * k : 0) + (k < 1 ? ax1(-x - w.span(), tubeLen(w, true), w.reach, w.A0) * (1 - k) : 0)) * clamp01((x + 108) / 14);
  }
  function axSwell(w, x) { return w.A0 * (0.35 + 0.65 * Math.exp(-(x / 22) * (x / 22))) * clamp01((70 - Math.abs(x)) / 30); }
  function height(w, x, z) {
    var b = w.broken ? clamp01(w.tb / 1.2) : 0, ax = b < 1 ? axSwell(w, x + (w.broken ? w.brokenLen() : 0)) * (1 - b) : 0;
    if (b > 0) ax += axBroken(w, x) * b;
    return ax < 1e-4 ? 0 : ax * faceP(w, z, x) * w.grow() * w.fade * (1 - w.hush);
  }
  function amp(w, x) { return height(w, x, 0); }
  function lipROf(w, xx) { var k = clamp01((2.4 - xx) / 2.2); return k * k * (3 - 2 * k) * w.F * 0.64; }
  function grabName(sx, sy) { if (Math.abs(sx) < 0.35 && Math.abs(sy) < 0.35) return "TAIL GRAB"; if (Math.abs(sy) >= Math.abs(sx)) return sy > 0 ? "INDY GRAB" : "STALEFISH"; return sx > 0 ? "MUTE GRAB" : "LIEN"; }
  function flipName(sx, sy) { if (Math.abs(sx) < 0.35 && Math.abs(sy) < 0.35) return "KICK FLIP"; if (Math.abs(sy) >= Math.abs(sx)) return sy > 0 ? "ALLEY-OOP" : "RODEO FLIP"; return sx > 0 ? "SUPERMAN" : "FRONTSIDE FLIP"; }
  function flipPts(f) { return f === "RODEO FLIP" ? 280 : f === "ALLEY-OOP" ? 240 : f === "FRONTSIDE FLIP" ? 260 : f === "SUPERMAN" ? 210 : 180; }
  function lipName(sx, sy) { if (Math.abs(sx) < 0.35 && Math.abs(sy) < 0.35) return "OFF THE LIP"; if (Math.abs(sy) >= Math.abs(sx)) return sy > 0 ? "FINS-FREE SNAP" : "REENTRY"; return sx < 0 ? "TAIL SLIDE" : "LIP SLASH"; }
  function lipPts(t) { return t === "FINS-FREE SNAP" ? 150 : t === "TAIL SLIDE" ? 140 : t === "REENTRY" ? 120 : t === "LIP SLASH" ? 110 : 100; }
  function mark(pts) { return 10 * (1 - Math.exp(-Math.max(0, pts) / 6600)); }
  function bestTwo(w) { var l = w.slice().sort(function (a, b) { return b - a; }); return [l.length > 0 ? l[0] : 0, l.length > 1 ? l[1] : 0]; }

  function Surf(seed) {
    var s = seed || (Math.random() * 1e9) | 0;
    this.rnd = function () { s = (s * 1103515245 + 12345) & 0x7fffffff; return s / 0x7fffffff; };
    this.waves = []; this.combo = []; this.rivals = []; this.myWaves = []; this.standings = [];
    this.lastCall = ""; this.lastCallCol = "#f4f8ff"; this.callSerial = 0; this.spray = null; this.dragon = false; this.exitT = 0; this.sigT = 0; this.slams = 0; this.stopGlide();
  }
  var P = Surf.prototype;
  P.R = function () { return this.rnd(); };
  P.Rr = function (a, b) { return a + (b - a) * this.R(); };
  P.gauss = function () { var u = Math.max(1e-6, this.R()), v = this.R(); return Math.sqrt(-2 * Math.log(u)) * Math.cos(2 * PI * v); };
  P.call = function (t, c) { this.lastCall = t; this.lastCallCol = c || "#f4f8ff"; this.callSerial++; };
  P.sprayAt = function (a, b, c, n) { if (this.spray) this.spray(a, b, c, n); };
  P.seaHeight = function (X, Z) { var h = 0; for (var i = 0; i < this.waves.length; i++) { var w = this.waves[i]; if (!w.dead) h += height(w, w.dir * (X - w.curlX()), w.crestZ - Z); } return h; };
  P.Ax = function (xx) { return amp(this.W, xx); };
  P.HAt = function (xx, z) { return height(this.W, xx, z); };
  P.ZOf = function (ss) { return zFace(this.W, ss, this.x); };
  P.knights = function () { return this.W ? knights(this.W) : ""; };
  P.feet = function () { return this.W ? Math.round(this.W.A0 * 3.28) : 0; };
  P.LipR = function (xx) { return lipROf(this.W, xx); };
  P.LipOpen = function () { return this.partT > 0 ? 1 : lipOpenOf(this.W); };
  P.RiderY = function () { return this.HAt(this.x, this.ZOf(this.s)) + 0.02; };
  P.SceneX = function (xx) { return this.W.curlX() + this.W.dir * xx; };
  P.SceneZ = function (z) { return this.W.crestZ - z; };
  P.mult = function () { var k = {}, n = 0; for (var i = 0; i < this.combo.length; i++) if (!k[this.combo[i].kind]) { k[this.combo[i].kind] = 1; n++; } return Math.min(5, 1 + Math.floor(Math.max(0, n - 1) / 3) + (n >= 8 ? 1 : 0)); };
  P.pending = function () { var p = 0; for (var i = 0; i < this.combo.length; i++) p += this.combo[i].pts; return Math.round(p * this.mult() * (this.spot ? this.spot.waveK : 1)); };
  P.trickAdd = function (name, pts, kind, key) {
    kind = kind || name; key = key || kind; var seen = 0;
    for (var i = 0; i < this.combo.length; i++) if (this.combo[i].key === key) seen++;
    if (seen > 0) pts = Math.round(pts / Math.pow(3, seen));
    if (pts < 5) { this.comboT = 2.6; return; }
    this.combo.push({ name: name, pts: pts, kind: kind, key: key }); this.comboT = 2.6; this.bestTrick = Math.max(this.bestTrick, pts);
    if (kind !== "special") { var was = this.meter >= 1; this.meter = Math.min(1, this.meter + pts / 1100); if (!was && this.meter >= 1) { this.call("⚔ SPECIAL READY!", "#ffd75a"); return; } }
    this.call(name + " +" + pts + (this.combo.length > 1 ? " ×" + this.mult() : ""), "#fff2c8");
  };
  P.bank = function (why) { var p = this.pending(); if (p > 0) { this.score += p; if (why) this.call(why + " +" + p, "#bff5c4"); } this.combo = []; this.comboT = 0; };

  // heatRound: -2 just surf (no score, no clock, as long as you like), -1 a scored session, 0..2 a contest heat
  P.begin = function (spotKey, heatRound) {
    if (heatRound === undefined) heatRound = -1;
    this.heat = heatRound >= 0; this.free = heatRound === -2; this.sens = this.sens || 1; this.bd = this.bd || PLAIN; this.dragons = 0; this.round = Math.max(0, heatRound); this.myWaves = []; this.interfered = false; this.standings = []; this.place = 0; this.rivals = [];
    this.spot = spotFor(spotKey); this.waves = []; this.W = null;
    this.score = 0; this.wavesRidden = 0; this.bestTrick = 0; this.barrelsMade = 0; this.t = 0; this.sessionT = 0; this.tier = null; this.gold = 0; this.meter = 0;
    this.px = this.spot.dir * 5; this.pz = LINEUP; this.commit = null; this.offer = null; this.taken = null; this.backT = 9; this.returns = 0; this.heading = 0; this.pspeed = 0; this.inHold = 0;
    this.phase = "paddle"; this.setLeft = 0; this.nextSet = 2; this.air = null; this.combo = []; this.comboT = 0;
    this.rail = 0; this.pumpT = 9; this.pumpPulse = 0; this.floatT = 0; this.bogT = 0; this.lipTrickT = 0; this.hangT = 0; this.walkT = 0; this.partT = 0; this.partWas = false;
    this.x = 0; this.s = 0; this.th = 0; this.v = 0; this.tube = 0; this.tubeBank = 0; this.Covered = false; this.stall = false;
    this.spawnSet(); this.waves[0].crestZ = 55;
    this.call("🏄 " + this.spot.name + " — sit back and watch for a swell", "#fff2c8");
    if (this.heat) {
      var list = RIVALS[this.spot.key], bonus = this.round * 0.45;
      for (var i = 0; i < 3; i++) {
        var e = list[(i + (this.round === 2 ? 0 : this.round)) % list.length], nm = e[0], rate = e[1];
        if (this.round === 2 && i === 0) { nm = list[0][0]; rate = list[0][1]; }
        var hx = (i - 1) * 9 + (this.spot.dir === 0 ? 0 : this.spot.dir * 6);
        this.rivals.push({ name: nm, rating: rate + bonus, px: hx, hx: hx, pz: 4 + i * 2, cool: 3 + i * 4, state: 0, waves: [], x: 0, s: 0, th: 0, t: 0, w: null });
      }
      this.call("🏆 " + this.spot.name + " — " + roundName(this.round) + ": five minutes, your best two waves count", "#ffd75a");
    }
  };
  P.spawnSet = function () { this.setLeft = this.spot.setMin + Math.floor(this.R() * (this.spot.setMax - this.spot.setMin + 1)); this.setIdx = 0; this.setGapT = 0; this.spawn(); };
  P.spawn = function () {
    var sp = this.spot, k = SET_SIZE[Math.min(this.setIdx, SET_SIZE.length - 1)] * (1 + 0.04 * Math.min(5, this.wavesRidden));
    var d = sp.dir !== 0 ? sp.dir : (this.R() < 0.5 ? -1 : 1);
    var nw = new Wave({ A0: this.Rr(sp.a0Min, sp.a0Max) * k, F: this.Rr(sp.fMin, sp.fMax), peel: this.Rr(sp.peelMin, sp.peelMax), dur: this.Rr(sp.durMin, sp.durMax),
      hollow: this.R() < sp.hollow || (this.setIdx === 2 && sp.hollow >= 0.5), dir: d, peakX: this.Rr(-sp.jitter, sp.jitter), crestZ: 120 });
    // now and then a long one: it runs half as far again and more, with a longer open wall, and stays further out while it does
    var dur0 = nw.dur; nw.long = this.R() < sp.long; nw.reach = (nw.long ? 42 : 30) * (1 + 0.45 * giant(nw)); if (nw.long) nw.dur *= this.Rr(1.45, 1.75);
    nw.drift = Math.min(1.2, 36 / nw.dur);   // (it stands up well out, so there's open water all along in front of it)
    // the other shoulder: quicker to close, shorter, not so steep, seldom hollow
    nw.peel2 = nw.peel * this.Rr(1.08, 1.25); nw.dur2 = dur0 * this.Rr(0.45, 0.65); nw.hollow2 = nw.hollow && this.R() < 0.3; nw.st2 = clamp01(sp.steep * 0.75 + this.Rr(-0.1, 0.1));
    nw.st = clamp01(sp.steep + this.Rr(-0.15, 0.15)); if (nw.hollow) nw.st = Math.max(nw.st, 0.85);   // a hollow wave stands up straight
    this.waves.push(nw);
    var n = 0, want = sp.sections * (0.6 + 0.8 * this.R()) * (nw.long ? 1.4 : 1);
    while (want >= 1 || this.R() < want) { n++; want -= 1; if (n >= 3 || want <= 0) break; }
    for (var i = 0; i < n; i++) nw.sections.push([this.Rr(4.5, Math.max(5, nw.dur - 4)), this.Rr(7, 13), 0]);
    nw.sections.sort(function (a, b) { return a[0] - b[0]; });
    this.setIdx++; this.setLeft--;
  };
  P.swells = function (dt) {
    var sp = this.spot;
    if (this.setLeft > 0) { this.setGapT += dt; if (this.setGapT >= sp.gap) { this.setGapT = 0; this.spawn(); if (this.setLeft === 0) this.nextSet = sp.lull + this.Rr(-4, 6); } }
    else { this.nextSet -= dt; if (this.nextSet <= 0) this.spawnSet(); }
    for (var i = 0; i < this.waves.length; i++) {
      var w = this.waves[i]; if (w.dead) continue;
      // your wave has the sea to itself: while you're on it the others lie down, so nothing rolls through your ride
      w.hush = clamp01(w.hush + (w !== this.W && this.W && this.phase !== "paddle" && this.phase !== "results" ? dt / 0.9 : -dt / 2.2));
      w.rise = Math.min(1, w.rise + dt / 2.5);
      if (!w.broken) { w.crestZ -= sp.approach * dt; w.g = clamp01(1 - w.crestZ / 110); if (w.crestZ <= 0) { w.broken = true; w.tb = 0; w.g = 1; } }
      else {
        w.tb += dt; w.lp += this.lipClock(w, dt); w.crestZ -= w.drift * dt; if (w.left > 0) this.runSection(w, dt);
        for (var j = 0; j < w.sections.length; j++) {
          var sec = w.sections[j];
          if (w === this.W && this.phase === "ride" && sec[2] < 2 && (this.tube > 0 || this.exitT > 0 || this.sigOn()) && w.tb >= sec[0] - 1.7) { sec[0] += dt; continue; }   // (never on top of a man in the barrel)
          if (sec[2] === 0 && w.tb >= sec[0] - 1.6) { sec[2] = 1; if (w === this.W && this.phase === "ride") this.call("SECTION AHEAD! — outrun it or float it", "#ffd27a"); }
          if (sec[2] === 1 && w.tb >= sec[0]) { sec[2] = 2; this.section(w, sec[1]); }
        }
        var riding = w === this.W && (this.phase === "ride" || this.phase === "pop");
        if (!riding && w.tb > w.dur) w.fade -= dt / 4;
        if (w.crestZ < -62) w.fade -= dt / 2;
        if (w.fade <= 0) { w.fade = 0; w.dead = true; }
      }
    }
    var me = this; this.waves = this.waves.filter(function (w) { return !(w.dead && w !== me.W); });
  };
  // the lip opens and shuts on its own clock, but it waits for a rider who's run on ahead: open when he turns back for it
  P.lipClock = function (w, dt) {
    if (w !== this.W || this.phase !== "ride" || !w.hollow) return dt;
    var s = Math.sin(w.lp * 0.45), up = Math.cos(w.lp * 0.45) > 0;
    // (waiting, it's never still: it heaves a little wider and a little closer, over and over)
    if (this.exitT > 0 || (this.x >= 3.5 && s > 0.82)) { if (!up || s > 0.99) w.heave = -1; else if (s < 0.84) w.heave = 1; return s > 0.7 ? dt * (w.heave || 1) : 0; }
    w.heave = 1; if (this.x < 3.5) return dt;
    return this.x > 6 && !up && s < 0.5 ? dt * 2.5 : dt;
  };
  // a section throws: a stretch of the wave ahead goes over in about half a second (never a jump), and the curl runs on with it
  P.section = function (w, len) { w.left += len; w.secRate = len / 0.6; w.jumpT = w.tb; };
  P.runSection = function (w, dt) {
    var d = Math.min(w.left, w.secRate * dt); w.left -= d; w.jump += d;
    if (w !== this.W || (this.phase !== "ride" && this.phase !== "pop")) return;
    this.x = Math.max(this.x - d, this.phase === "pop" ? 3 : -1);
    if (w.left > 0 || this.phase !== "ride" || this.air) return;
    if (this.floatT > 0 || this.s > 0.82) {
      this.floatT = 0; this.x = Math.max(this.x, 0.8); this.s = 0.78; this.th = -0.7; this.v = Math.max(this.v, 8);
      this.trickAdd("FLOAT THE SECTION", 120, "section"); this.sprayAt(0.8, this.RiderY() + 0.4, this.ZOf(this.s), 18);
    } else if (this.x > 0.5) this.trickAdd("OUTRAN THE SECTION", 90, "outran");
    else {   // caught in it: it carries you through, on your feet (in a contest it costs you the combo)
      this.x = 1.2; this.s = clamp(this.s, 0.14, 0.6); this.v = Math.max(this.v, 7.5); if (this.heat) { this.combo = []; this.comboT = 0; }
      this.call("THROUGH THE WHITEWATER", "#bfe8ff");
    }
  };
  // ── which way ── the other shoulder, while the wave's young enough to choose
  P.goOther = function () {
    var w = this.W || this.commit; if (!w) return; this.chose = true; this.pickOk = false; this.pickT = 0;
    var sp = w.span(); w.flip();
    if (this.W) { this.x = -this.x - sp; this.th = angD(PI - this.th); this.rail = -this.rail; this.turnSign = 0; if (this.phase === "ride") this.x = Math.max(this.x, 1); }
    this.call(goingName(w.dir) + (w.better ? "" : " — the short side"), "#bff5c4");
  };
  P.tick = function (dt, p) {
    dt = Math.min(dt, 0.05); this.t += dt;
    if (this.phase === "results") { this.resT += dt; this.swells(dt); return this.resT > 1 && (p.ride || p.stall); }
    this.sessionT += dt;
    this.swells(dt);
    var W = this.W;
    if (this.phase === "paddle") this.paddle(dt, p);
    else if (this.phase === "pop") {
      // he stands up by himself; a tap in the green is only a bonus
      this.popT += dt; var r = 1 - this.popT / POP_TIME; this.popRing = r;
      var ease = Math.min(1, dt * 5);
      this.x += (clamp(W.dir * (this.popX - W.curlX()), 2 + 2 * clamp01(W.tb / 1.2), 14) - this.x) * ease; this.s += (0.85 - this.s) * ease;
      if (Math.abs(p.x) < 0.25) this.pickOk = true;
      if (this.pickOk && p.x > 0.45) this.chose = true;
      if (this.pickOk && p.x < -0.45 && W.tb < 1.6) this.goOther();
      if ((p.ride && this.popT > 0.25) || r <= 0) {
        var q = r > 0 && Math.abs(r - 0.2) < 0.14 * this.bd.ease ? 2 : 1;
        this.phase = "ride"; this.load = 0; this.loading = false; this.lipTurn = 0; this.turnSign = 0; this.rebound = false; this.foamT = 0; this.exitT = 0; this.sigT = 0; this.farT = 0; this.slowT = 0; this.dragon = false; this.stopGlide(); this.pickT = 0; this.th = -1.0; this.v = q === 2 ? 10 : 8.5;
        this.air = null; this.tube = 0; this.tubeBank = 0; this.rail = 0; this.pumpT = 9; this.floatT = 0; this.bogT = 0; this.lipTrickT = 0; this.hangT = 0; this.walkT = 0; this.partT = 0; this.railGrabbed = false; this.barrelGrab = false;
        this.turnBottom = this.turnTop = this.turnBack = false; this.speedPts = 0; this.lipT = 0; this.combo = []; this.comboT = 0;
        this.trickAdd(TR.drop, q === 2 ? 80 : 40, "drop");
      }
    }
    else if (this.phase === "ride") { this.ride(dt, p); this.glide(dt); }
    else if (this.phase === "wipe") {
      this.wipe -= dt; this.fallVy -= 10 * dt; this.fallY += this.fallVy * dt; this.fallX -= W.curlSpeed() * dt * 0.2; this.fallZ += dt * 2;
      if (this.wipe <= 0) this.backToPaddle();
    }
    else if (this.phase === "kick") { this.kickT -= dt; if (this.kickT <= 0) this.backToPaddle(); }
    if (this.heat) this.rivalsTick(dt);
    if (this.phase === "paddle" && !this.free && (this.heat ? this.sessionT >= HEAT_TIME : (this.wavesRidden >= WAVES || this.sessionT >= SESSION_TIME))) this.results();
    return false;
  };
  // back out to the line-up, with a soft fade (no long paddle, no whitewater to fight): the next swell's on its way
  P.backToPaddle = function () {
    for (var i = 0; i < this.waves.length; i++) if (this.waves[i] !== this.W && this.waves[i].broken && this.waves[i].hush > 0.5 && !this.riderOn(this.waves[i])) this.waves[i].dead = true;   // (what broke behind your back has gone)
    if (this.heat && this.W) this.judge(this.score - this.rideStart);
    this.px = this.spot.dir * 5; this.pz = LINEUP; this.heading = 0; this.pspeed = 0; this.W = null; this.phase = "paddle"; this.commit = null; this.offer = null; this.backT = 0; this.returns++;
  };
  P.results = function () {
    if (this.heat) { this.heatResults(); return; }
    this.phase = "results"; this.resT = 0; if (this.free) { this.tier = null; this.gold = 0; this.call("A GOOD SESSION", "#fff2c8"); return; }
    this.tier = tierFor(this.score); this.gold = Math.round(this.tier.gold * this.spot.purse);
    this.call(this.wavesRidden >= WAVES ? "SESSION OVER" : this.sessionT >= SESSION_TIME ? "THE TIDE'S TURNED" : "YOU PADDLE IN", "#fff2c8");
  };
  // ── the line-up: easy and unhurried ──
  // Left alone you drift to the right spot by yourself. When a swell's coming that you can have, it's offered (this.offer):
  // one tap of RIDE and you're on it. He turns, paddles, slides across to the peak and stands up. Miss it and it rolls
  // under you; another is never far behind. You can still paddle about with the stick, and catch one by hand.
  P.riderOn = function (w) { for (var j = 0; j < this.rivals.length; j++) if (this.rivals[j].state === 1 && this.rivals[j].w === w) return this.rivals[j]; return null; };
  P.take = function (w) {
    if (!this.commit) this.chose = false;
    this.W = w; this.popX = this.px; this.x = w.dir * (this.px - w.curlX()); this.s = clamp(1 - (w.crestZ - this.pz) / w.F, 0.1, 0.95);
    this.commit = null; this.offer = null; this.Covered = false; this.warned = false; this.phase = "pop"; this.popT = 0; this.popRing = 1; this.wavesRidden++; this.rideStart = this.score;
    this.call(Math.round(w.A0 * 3.28) + " FT, " + knights(w) + " HIGH" + (w.long && w.better ? ", A LONG ONE" : "") + (w.hollow ? ", AND HOLLOW" : ""), "#fff2c8");
    var rv = this.riderOn(w); if (!rv) return;
    if (rv.t < 1.2) { rv.state = 2; rv.px = w.curlX() + w.dir * rv.x; rv.pz = w.crestZ - w.F * 0.4; rv.w = null; this.call(rv.name + " pulls back: your wave", "#cfe0ff"); }
    else if (!this.interfered) { this.interfered = true; this.call("INTERFERENCE! — " + rv.name + " was on it. Your second-best wave counts half", "#e0563a"); }
  };
  P.paddle = function (dt, p) {
    var i, w, d;
    this.backT += dt;
    if (p.stallHeld) { this.inHold += dt; if (this.inHold > 1.5) { this.results(); return; } } else this.inHold = 0;
    // never a long wait: if nothing's coming, a swell is
    this.nearest = null; var nd = 1e9;
    for (i = 0; i < this.waves.length; i++) { w = this.waves[i]; if (w.dead || w.broken) continue; d = w.crestZ - this.pz; if (d > 0.5 && d < nd) { nd = d; this.nearest = w; } }
    if (!this.nearest) {
      if (this.setLeft > 0) this.spawn(); else this.spawnSet();
      if (this.setLeft <= 0) this.nextSet = this.spot.lull; this.setGapT = 0;
      this.nearest = this.waves[this.waves.length - 1]; this.nearest.crestZ = 70;
    }
    if (this.commit && (this.commit.dead || this.commit.broken || p.stall)) this.commit = null;
    if (this.commit) {
      if (Math.abs(p.x) < 0.25) this.pickOk = true;   // (a thumb still on the stick from paddling isn't a choice: it counts once it's been let go and pushed again)
      if (this.pickOk && Math.abs(p.x) > 0.45 && sign(p.x) !== this.commit.dir) this.goOther();   // lean the way you want to go
      w = this.commit; d = w.crestZ - this.pz;
      var left = Math.max(0.3, (d - w.F * 0.6) / this.spot.approach), tx = w.peakX + w.dir * 1.5;
      this.heading = angD(this.heading + clamp(angD(PI - this.heading), -2.6 * dt, 2.6 * dt));
      this.pspeed += (3.2 - this.pspeed) * 2 * dt;
      this.px += clamp((tx - this.px) / left, -9, 9) * dt; this.pz += clamp((LINEUP - this.pz) / left, -5, 5) * dt;
      if (w.crestZ - this.pz < w.F * 0.7 && w.g > 0.8) this.take(w);
      return;
    }
    // is this one yours?
    w = this.nearest; d = w.crestZ - this.pz; this.taken = this.riderOn(w);
    this.offer = d < 34 && this.pz > -9 && Math.abs(w.peakX - this.px) < 30 && !this.taken ? w : null;
    if (this.offer && p.ride) { this.commit = w; this.chose = false; this.pickOk = Math.abs(p.x) < 0.25; this.call("GOING…", "#bff5c4"); return; }

    var mag = Math.sqrt(p.x * p.x + p.y * p.y), cruise = 0;
    if (mag > 0.3) { this.heading = angD(this.heading + clamp(angD(Math.atan2(p.x, p.y) - this.heading), -2.4 * dt, 2.4 * dt)); cruise = 2.2 * Math.min(1, mag); }
    else {   // left alone: he faces the swells and drifts to the spot
      this.heading = angD(this.heading + clamp(angD(0 - this.heading), -1.2 * dt, 1.2 * dt));
      this.px += clamp((w.peakX + w.dir * 1.5 - this.px) * 0.5, -1.6, 1.6) * dt; this.pz += clamp((LINEUP - this.pz) * 0.5, -2.5, 2.5) * dt;
    }
    if (p.ride) this.pspeed = Math.min(4.4, this.pspeed + 1.0);
    this.pspeed += (cruise - this.pspeed) * (this.pspeed > cruise ? 0.7 : 1.5) * dt;
    this.px = clamp(this.px + Math.sin(this.heading) * this.pspeed * dt, -70, 70); this.pz = clamp(this.pz + Math.cos(this.heading) * this.pspeed * dt, -58, 18);
    for (i = 0; i < this.waves.length; i++) {
      w = this.waves[i]; if (w.dead || w.fade < 0.5) continue;
      var relX = w.dir * (this.px - w.curlX()), z = w.crestZ - this.pz;
      if (z < 0 || z > w.F) continue;
      if (w.broken && relX < -1.5 && relX > -w.span() + 1.5) { this.pz = Math.max(-58, this.pz - 1.2 * dt); continue; }   // whitewater: it only rocks you
      if (w.g > 0.8 && relX > -4 && relX < 18 && !this.riderOn(w) && z < w.F * 0.8 && Math.cos(this.heading) < -0.3 && this.pspeed > 1.2) { this.take(w); return; }   // caught by hand
    }
  };
  // the soft fade between a ride and the line-up (0..1)
  P.veil = function () { return this.phase === "kick" ? clamp01(1 - this.kickT / 0.4) : this.phase === "wipe" ? clamp01(1 - this.wipe / 0.4) : this.phase === "paddle" ? clamp01(1 - this.backT / 0.8) : 0; };
  P.judge = function (pts) {
    var m = mark(pts / this.spot.waveK), j = [];
    for (var i = 0; i < 5; i++) j.push(Math.round(clamp(m + this.gauss() * 0.25, 0.1, 10) * 10) / 10);
    j.sort(function (a, b) { return a - b; });
    var avg = Math.round((j[1] + j[2] + j[3]) / 3 * 100) / 100;
    this.myWaves.push(avg);
    this.call(avg.toFixed(2) + " — the judges: " + j.map(function (q) { return q.toFixed(1); }).join("  "), avg >= 8 ? "#8ef0ff" : avg >= 5 ? "#bff5c4" : "#f4f8ff");
  };
  P.rivalMark = function (rv) { return rv.wiped ? this.Rr(0.5, 2.5) : clamp(rv.rating + this.gauss() * 0.9, 0.8, 9.8); };
  P.rivalsTick = function (dt) {
    for (var i = 0; i < this.rivals.length; i++) {
      var rv = this.rivals[i]; rv.cool -= dt;
      if (rv.state === 0) {
        if (this.sessionT >= HEAT_TIME) continue;
        rv.px += (rv.hx - rv.px) * 0.2 * dt;
        if (rv.cool > 0) continue;
        for (var k = 0; k < this.waves.length; k++) {
          var w = this.waves[k];
          if (w.dead || w.broken || w.g < 0.85 || w === this.W || w === this.commit) continue;
          var z = w.crestZ - rv.pz, relX = w.dir * (rv.px - w.curlX());
          if (z < w.F * 0.3 || z > w.F * 0.7 || Math.abs(relX) > 14) continue;
          var taken = false; for (var o = 0; o < this.rivals.length; o++) if (this.rivals[o] !== rv && this.rivals[o].state === 1 && this.rivals[o].w === w) taken = true;
          if (taken || this.R() > 0.55) { rv.cool = 2.5; break; }
          rv.state = 1; rv.w = w; rv.t = 0; rv.x = clamp(relX, 3, 10); rv.s = 0.85; rv.th = -1;
          rv.rideDur = this.Rr(8, 18); rv.wiped = this.R() < 0.13; rv.wipeAt = rv.wiped ? this.Rr(1.5, rv.rideDur) : 99;
          break;
        }
      } else if (rv.state === 1) {
        rv.t += dt; var ph = rv.t * 2.2;
        rv.s = 0.5 + 0.38 * Math.sin(ph); rv.th = 0.9 * Math.cos(ph); rv.x = 2.6 + 1.6 * Math.sin(rv.t * 0.6);
        if (rv.t >= rv.rideDur || rv.t >= rv.wipeAt || rv.w.dead || rv.w.fade < 0.6 || this.sessionT >= HEAT_TIME) {
          var m = this.rivalMark(rv); rv.waves.push(Math.round(m * 100) / 100);
          if (rv.t >= rv.wipeAt) this.call(rv.name + " wipes out", "#cfe0ff"); else if (m >= 7.5) this.call(rv.name + ": " + m.toFixed(2) + "!", "#cfe0ff");
          rv.px = rv.w.curlX() + rv.w.dir * rv.x; rv.pz = rv.w.crestZ - rv.w.F * (1 - rv.s); rv.state = 2; rv.w = null;
        }
      } else {
        var dx = rv.hx - rv.px, dz = 4 - rv.pz, d = Math.sqrt(dx * dx + dz * dz);
        if (d < 1) { rv.state = 0; rv.cool = this.Rr(10, 22); } else { rv.px += dx / d * 1.9 * dt; rv.pz += dz / d * 1.9 * dt; }
      }
    }
  };
  P.heatResults = function () {
    this.phase = "results"; this.resT = 0; this.tier = null;
    var left = Math.max(0, HEAT_TIME - this.sessionT), i;
    for (i = 0; i < this.rivals.length; i++) {
      var rv = this.rivals[i];
      if (rv.state === 1) { rv.waves.push(Math.round(this.rivalMark(rv) * 100) / 100); rv.state = 2; rv.w = null; }
      for (var tt = left; tt > 30; tt -= this.Rr(40, 70)) { rv.wiped = this.R() < 0.13; rv.waves.push(Math.round(this.rivalMark(rv) * 100) / 100); }
    }
    this.standings = [];
    var mb = bestTwo(this.myWaves); if (this.interfered) mb[1] *= 0.5;
    this.standings.push({ name: "You", a: mb[0], b: mb[1], total: mb[0] + mb[1], you: true });
    for (i = 0; i < this.rivals.length; i++) { var b2 = bestTwo(this.rivals[i].waves); this.standings.push({ name: this.rivals[i].name, a: b2[0], b: b2[1], total: b2[0] + b2[1] }); }
    this.standings.sort(function (x1, x2) { return x2.total - x1.total; });
    for (i = 0; i < this.standings.length; i++) if (this.standings[i].you) this.place = i + 1;
    var purse = [150, 80, 40, 15]; this.gold = Math.round(purse[this.place - 1] * this.spot.purse * (1 + this.round));
    var pl = this.place, rd = this.round;
    this.call(pl === 1 && rd === 2 ? "🏆 CHAMPION OF " + this.spot.name.toUpperCase() + "!" : pl <= 2 && rd < 2 ? "THROUGH TO " + roundName(rd + 1).toUpperCase() + "!" : "THE HORN — " + ["1st", "2nd", "3rd", "4th"][pl - 1], "#ffd75a");
  };
  P.advances = function () { return this.heat && this.place > 0 && this.place <= 2 && this.round < 2; };
  P.champion = function () { return this.heat && this.place === 1 && this.round === 2; };

  P.wipeout = function (why) {
    if (this.phase !== "ride") return;
    this.dragon = false; var lost = this.pending(); this.combo = []; this.comboT = 0; this.tubeBank = 0; this.tube = 0; this.air = null; this.meter = 0; this.lipTrickT = this.hangT = this.walkT = this.partT = this.sigT = 0;
    this.phase = "wipe"; this.wipe = 1.6; this.fallX = this.x; this.fallY = this.RiderY(); this.fallZ = this.ZOf(this.s); this.fallVy = 2;
    this.call(why + (lost > 0 ? " — lost " + lost : ""), "#e0563a"); this.sprayAt(this.x, this.RiderY() + 0.5, this.ZOf(this.s), 24);
  };
  // ── the signatures ──
  P.sig = function () { return this.bd && SIGS[this.bd.key] || null; };
  P.sigOn = function () { return this.sigT > 0 || !!(this.air && this.air.sig); };
  P.sigP = function () { var q = this.sig(); return !q ? 0 : this.sigT > 0 ? 1 - this.sigT / q.dur : 0; };   // how far through one on the face, 0..1
  P.farOut = function () { return !!this.W && this.W.broken && this.x > 17 * (1 + 0.6 * giant(this.W)); };
  P.sigReady = function () {
    var q = this.sig(), W = this.W, a = this.air;
    if (!q || this.phase !== "ride" || this.meter < 1 || !W || !W.broken || W.left > 0 || this.sigOn()) return false;
    if (this.Covered || this.tube > 0 || this.exitT > 0 || this.floatT > 0 || this.lipTrickT > 0 || this.walkT > 0 || this.partT > 0) return false;
    if (W.dur - W.tb < (q.dur || 2.4) + 0.4 || W.crestZ < -45) return false;   // (no time left on the wave)
    return !a || (!!q.up && !a.special && !a.flip && !a.grabName && a.spinT - a.spin < 0.1);
  };
  P.sigGo = function () {
    var q = this.sig(), W = this.W, a = this.air; this.meter = 0; this.hangT = 0; this.loading = false; this.load = 0; this.rebound = false; this.turnSign = 0; this.lipTurn = 0; this.rail = 0;
    this.v = Math.max(this.v, W.curlSpeed() + 1); if (Math.cos(this.th) < 0.3) this.th = 0.2;
    if (q.up) {
      if (!a) { this.s = Math.max(this.s, 0.35); a = this.air = { t: 0, y: this.RiderY() + 0.05, vy: 0, spin: 0, spinT: 0, grab: 0, grab2: 0, flipP: 0, grabName: null, flip: null, special: false, small: false }; this.sprayAt(this.x, this.RiderY() + 0.2, this.ZOf(this.s), 14); }
      a.vy = Math.max(a.vy, 0) * 0.3 + q.up; a.spinT = a.spin + TAU * q.turns; a.small = false; a.sig = true; a.t = 0;
    } else this.sigT = q.dur;
    this.call(q.name, "#ffd75a");
  };
  P.sigTick = function (dt, peel) {
    var q = this.sig(), W = this.W, a = this.air; if (this.comboT > 0) this.comboT = 2.6;
    if (a) {
      a.t += dt; a.vy -= (a.vy > 0 ? q.g : q.fall) * dt; a.y += a.vy * dt; this.x = clamp(this.x + clamp(this.v * Math.cos(this.th) - peel, this.x < 3 ? 0 : -3, this.x > 14 ? 0 : 5) * dt, 0.8, 32);
      a.spin += clamp(a.spinT - a.spin, 0, dt * PI * 2.7);
      if (!q.turns && a.vy < 0) this.s += (0.3 - this.s) * Math.min(1, 3 * dt);   // (the giant comes down the whole face)
      if (a.vy < 0 && a.y <= this.HAt(this.x, this.ZOf(this.s))) {
        this.air = null; this.slams++; this.s = Math.min(this.s, 0.82); this.th = q.turns ? -0.4 : 0.15; this.v = Math.max(this.v, peel + (q.turns ? 2 : 5));
        this.trickAdd(q.name, q.pts, "special", "sig"); this.sprayAt(this.x, this.RiderY() + 0.4, this.ZOf(this.s), q.turns ? 16 : 40);
      }
      return;
    }
    // on the face: easy down the line, out in front of the curl, and nothing can touch him
    this.sigT -= dt; this.th = angD(this.th + clamp(angD(0 - this.th), -2 * dt, 2 * dt)); this.rail = 0;
    this.v += (peel + clamp((6 - this.x) * 0.6, -4, 4) - this.v) * 2.5 * dt; this.s += (0.5 - this.s) * 1.5 * dt; this.x = Math.max(0.8, this.x + (this.v * Math.cos(this.th) - peel) * dt);
    var over = W.tb > W.dur || W.crestZ < -50;
    if (this.sigT <= 0 || over) { this.sigT = 0; this.trickAdd(q.name, q.pts, "special", "sig"); this.sprayAt(this.x, this.RiderY() + 0.4, this.ZOf(this.s), 16); }
    if (over) this.endWave();
  };
  P.leap = function () {
    var load = Math.min(1, this.load / 0.9), up = this.v * Math.sin(this.th), high = this.s > 0.68 && this.th > 0.1 && Math.cos(this.th) > -0.3; this.load = 0;
    this.air = { t: 0, y: 0, vy: high ? clamp(up * 0.8 + 3.2 + 2.6 * load, 5, 10.5) * this.bd.air : 2.4 + 1.5 * load, spin: 0, spinT: 0, grab: 0, grab2: 0, flipP: 0, grabName: null, flip: null, special: false, small: !high };
    if (high) { this.s = 1; this.call("AIR! tap to spin", "#bfe8ff"); this.sprayAt(this.x, this.RiderY() + 0.2, this.ZOf(1), 12); }
    this.air.y = this.RiderY() + 0.05; this.rail = 0; this.lipTurn = 0;
  };
  // ── no jumps ── The rules put him where he ought to be (out in front of a section, up on the lip for an air, back on the
  // face after one). Whatever they moved him all at once is kept as "off", and glides away: where he's drawn is never a jump.
  P.glide = function (dt) {
    var W = this.W, g = this.gl; if (!W || dt <= 0) return;
    var z = this.ZOf(this.s), q = [W.curlX() + W.dir * this.x, this.air ? this.air.y : this.RiderY(), W.crestZ - z], i;
    if (g.on && this.phase === "ride") {
      var j = [0, 0, 0], big = 0; for (i = 0; i < 3; i++) { j[i] = q[i] - g.p[i] - g.v[i] * dt; big += j[i] * j[i]; }
      var jump = Math.sqrt(big) > 0.06 + 3.2 * dt;
      if (jump && (!g.hop || big > 1200 * dt * dt)) { for (i = 0; i < 3; i++) this.off[i] -= j[i]; g.hop = true; }      // a jump: keep it back, and let it glide
      else { for (i = 0; i < 3; i++) { var nv = (q[i] - g.p[i]) / dt; if (jump || g.hop) g.o[i] += g.v[i] - nv; g.v[i] = nv; } g.hop = false; }   // a new speed: ease into that too
    } else { g.v = [W.dir * W.curlSpeed(), 0, 0]; }
    g.p = q; g.on = this.phase === "ride";
    for (i = 0; i < 3; i++) { var n = Math.max(1, Math.ceil(dt * 60)), h = dt / n; for (var k = 0; k < n; k++) { g.o[i] += (-64 * this.off[i] - 16 * g.o[i]) * h; this.off[i] += g.o[i] * h; } }
  };
  P.stopGlide = function () { this.off = [0, 0, 0]; this.gl = { on: false, hop: false, p: [0, 0, 0], v: [0, 0, 0], o: [0, 0, 0] }; };
  P.endWave = function () { this.bank("RODE IT OUT"); this.phase = "kick"; this.kickT = 1.2; };
  P.ride = function (dt, p) {
    var W = this.W, A = this.Ax(this.x) / W.A0, F = W.F, G = giant(W), room = 1 + 0.6 * G, face = Math.sqrt(F * F + W.A0 * W.A0) * 0.9 * (1 + 0.38 * G), peel = W.curlSpeed();   // (face: how far it is up the face, so a big wave takes longer to climb)
    if (p.sig && this.sigReady()) this.sigGo();
    if (this.sigOn()) { this.sigTick(dt, peel); return; }
    var specialGo = this.meter >= 1 && ((p.grab && (p.trick || p.trickHeld)) || (p.trick && p.grabHeld));
    var a = this.air;
    if (a) {
      a.t += dt; a.vy -= (a.special ? 9 : 16) * dt; a.y += a.vy * dt; this.x += (this.x < 3 ? Math.max(0, this.v * Math.cos(this.th) - peel) : this.v * Math.cos(this.th) - peel) * dt;   // (the wave carries him along with it: he never comes down behind the curl)
      if (specialGo && !a.special) { a.special = true; this.meter = 0; a.vy = Math.max(a.vy, 0) + 5; a.spinT = a.spin + TAU * 2; a.flip = null; a.grabName = null; this.call("✝ ON WINGS OF EAGLES", "#ffd75a"); }
      if (p.ride && !a.special) {   // a spin only starts if there's time left in the air to finish it
        var up0 = Math.max(0, a.y - this.HAt(this.x, this.ZOf(this.s))), airLeft = (a.vy + Math.sqrt(Math.max(0, a.vy * a.vy + 32 * up0))) / 16;
        if (airLeft > (a.spinT + PI - a.spin) / (PI * 3.2) - 0.1) a.spinT += PI;
      }
      a.spin += clamp(a.spinT - a.spin, 0, dt * PI * (a.special ? 4.5 : 3.2));
      if (p.stallHeld) a.grab += dt;
      if (p.grab && !a.grabName && !a.special) a.grabName = grabName(p.x, p.y);
      if (p.grabHeld && a.grabName) a.grab2 += dt;
      if (p.trick && !p.grab && !a.flip && !a.special && a.vy > -3) { a.flip = flipName(p.x, p.y); a.flipP = 0; this.call(a.flip + "!", "#bfe8ff"); }
      if (a.flip && a.flipP < 1) a.flipP = Math.min(1, a.flipP + dt / 0.55);
      var ground = this.HAt(this.x, this.ZOf(this.s));
      if (a.y <= ground && a.vy < 0) {
        if (a.special || a.spinT - a.spin < 1.6) a.spin = a.spinT;   // (the last of a spin finishes itself as he lands)
        var off = Math.abs(angD(a.spin % TAU));
        var clean = off < 0.6 || (Math.abs(off - PI) < 0.5 && a.spin >= PI - 0.1);
        if (a.spinT - a.spin > 0.3 || !clean) { this.air = null; this.wipeout("OVER-ROTATED"); return; }
        if (a.flip && a.flipP < 0.75) { this.air = null; this.wipeout("BAILED THE " + a.flip); return; }
        var turns = Math.round(a.spin / PI), pts = 120 + turns * 90 + Math.round(Math.min(1.2, a.grab) * 80);
        var small = a.small; this.air = null; this.loading = false; this.load = 0;
        if (small) { this.v *= 0.97; if (turns > 0 || a.grabName || a.flip) this.trickAdd((turns > 0 ? turns * 180 + " " : "") + "HOP", 30 + turns * 70, "hop", "hop" + turns); }
        else { this.s = 0.82; this.th = -0.5; this.v *= 0.94; }
        if (a.special) { this.trickAdd("✝ ON WINGS OF EAGLES (720)", 560, "special", "eagles"); this.sprayAt(this.x, this.RiderY() + 0.4, this.ZOf(this.s), 30); }
        else if (!small) this.trickAdd((turns > 0 ? turns * 180 + " " : "") + TR.air + (a.grab > 0.25 ? " · GRAB" : ""), pts, "air", "air" + turns);
        if (a.grabName) this.trickAdd(a.grabName, 60 + Math.round(Math.min(1.2, a.grab2) * 100), "grab", a.grabName);
        if (a.flip) this.trickAdd(a.flip, flipPts(a.flip), "flip", a.flip);
        if (!small) this.trickAdd(TR.land, 40, "land");
      }
      return;
    }
    if (specialGo && this.floatT <= 0 && this.lipTrickT <= 0 && this.walkT <= 0 && this.partT <= 0) {
      this.meter = 0; this.hangT = 0;
      if (W.hollow && W.broken && this.x < 3 && this.s < 0.9) { this.partT = 4; this.tube = Math.max(this.tube, 0.01); this.call("✝ THE RED SEA PARTS", "#ffd75a"); }
      else { this.walkT = 3; this.call("✝ WALKING ON WATER", "#ffd75a"); }
    }
    if (this.walkT > 0) {
      this.walkT -= dt; this.th = angD(this.th + clamp(angD(-0.15 - this.th), -2 * dt, 2 * dt)); this.rail = 0;
      this.v += (12 - this.v) * 2 * dt; this.s += (0.45 - this.s) * 1.5 * dt; this.x = Math.max(0.8, this.x + (this.v * Math.cos(this.th) - peel) * dt);
      if (this.walkT <= 0) this.trickAdd("✝ WALKING ON WATER", 460, "special", "walk");
      if (this.comboT > 0) this.comboT = 2.6;
      if (W.tb > W.dur || W.crestZ < -50) this.endWave();
      return;
    }
    if (this.partT > 0) { this.partT -= dt; if (this.partT <= 0 && this.tube <= 0) this.trickAdd("✝ THE RED SEA PARTS", 300, "special", "redsea"); }
    if (this.floatT > 0) {
      this.floatT += dt; this.s = 1; this.th = 0; this.v = Math.max(3, this.v - dt * 1.5); this.x += (this.v - peel) * dt;
      var wantDown = Math.atan2(p.y, p.x);
      if ((Math.sqrt(p.x * p.x + p.y * p.y) > 0.3 && Math.sin(wantDown) < -0.3) || this.floatT > 1.9 || this.x < -1.2) {   // (or he comes down by himself)
        this.x = Math.max(this.x, 0.5);
        var fp = 45 + Math.round(Math.min(1.6, this.floatT) * 55); this.floatT = 0; this.s = 0.84; this.th = -0.7; this.v += 1.5;
        this.trickAdd("FLOATER", fp, "floater"); this.sprayAt(this.x, this.RiderY() + 0.3, this.ZOf(this.s), 12);
      }
      if (this.comboT > 0) this.comboT = 2.6;
      return;
    }
    if (this.lipTrickT > 0) {
      this.lipTrickT -= dt; this.s = Math.min(1, this.s + dt); this.v = Math.max(3, this.v - 2 * dt); this.x += (this.v * 0.6 - peel) * dt;
      if (this.lipTrickT <= 0) { this.th = -0.8; this.s = 0.85; this.v += 1; this.trickAdd(this.lipTrick, lipPts(this.lipTrick), "lip", this.lipTrick); this.sprayAt(this.x, this.RiderY() + 0.3, this.ZOf(this.s), 16); }
      else if (this.x < -1.6) { this.lipTrickT = 0; this.wipeout("CAUGHT BY THE WHITEWATER"); return; }
      if (this.comboT > 0) this.comboT = 2.6;
      return;
    }
    if (p.trick && !p.grab && this.s > 0.86 && this.x < 6 && this.x > -1) { this.lipTrick = lipName(p.x, p.y); this.lipTrickT = 0.6; this.hangT = 0; this.call(this.lipTrick + "!", "#bfe8ff"); return; }
    if (p.trickHeld && this.s < 0.75 && Math.abs(this.rail) < 0.45 && !p.grabHeld) {
      this.hangT += dt; this.rail *= 0.8; this.v += (9 - this.v) * 0.8 * dt; this.th = angD(this.th + clamp(angD(-0.1 - this.th), -0.8 * dt, 0.8 * dt));
      this.s += this.v * Math.sin(this.th) / F * dt; this.x += (this.v * Math.cos(this.th) - peel) * dt;
      if (this.hangT > 3.5 * this.bd.hang) { this.hangT = 0; this.wipeout("NOSE-DIVED"); return; }
      if (this.x < -1.6 && W.broken) { this.hangT = 0; this.wipeout("CAUGHT BY THE WHITEWATER"); return; }
      if (this.comboT > 0) this.comboT = 2.6;
      return;
    }
    if (this.hangT > 0) { if (this.hangT > 0.5) this.trickAdd(this.hangT > 1.4 ? "HANG TEN" : "HANG FIVE", 40 + Math.round(Math.min(3 * this.bd.hang, this.hangT) * 70 * Math.min(1.5, this.bd.hang)), "nose", this.hangT > 1.4 ? "hang10" : "hang5"); this.hangT = 0; }
    if (p.grab && Math.abs(this.rail) > 0.6 && !this.railGrabbed && this.tube <= 0) { this.railGrabbed = true; this.trickAdd("RAIL GRAB", 60 + Math.round(this.v * 3), "railgrab", "railgrab"); }
    if (Math.abs(this.rail) < 0.3) this.railGrabbed = false;
    if (p.grab && this.tube > 0 && !this.barrelGrab) { this.barrelGrab = true; this.call("GRABBING THE RAIL", "#8ef0ff"); }
    // steer through the rail
    // The stick: how far you push is how hard he leans. A nudge draws a long easy line, all the way over buries the rail.
    // Straight up or down still runs a little down the line, so a turn always flows on into the next.
    var open = this.LipOpen(), canTube = W.hollow && open > (this.Covered ? 0.45 : 0.65) && (this.Covered || open > 0.8 || Math.cos(W.lp * 0.45) > 0);   // (never into a barrel that's shutting)
    var mag = Math.min(1, Math.sqrt(p.x * p.x + p.y * p.y)), hands = mag > 0.14, push = hands ? Math.pow((mag - 0.14) / 0.86, 1.35) : 0, want;
    // the first moments, while the wave's just breaking: hold the stick the other way and you take the other shoulder
    if (Math.abs(p.x) < 0.25) this.pickOk = true;
    this.pickT = this.pickOk && p.x < -0.6 && W.tb < 1.6 && -this.x - W.span() > -10 ? this.pickT + dt : 0;
    if (this.pickT > 0.12) { this.pickT = 0; this.goOther(); return; }
    if (hands) {
      want = Math.atan2(p.y, p.x + (p.x > -0.3 * mag ? 0.28 * mag : 0));
      if (Math.cos(want) >= 0) want = Math.max(want, -1.33 * clamp01(this.s / 0.28));   // at the bottom he runs out flat instead of digging in
    } else want = clamp(((this.Covered || (p.stallHeld && canTube) ? 0.6 : 0.5 + 0.17 * Math.sin(W.tb * 1.15)) - this.s) * 1.5, -0.6, 0.6);   // hands off: he trims along, drawing easy lines up and down the face
    // the barrel: STALL, or just pulling the stick back by an open one, lets it come over him and sits him deeper. Pushing on
    // down the line (or JUMP) drives him out; left alone he drifts slowly toward the light. Up and down still move him on the face.
    var drive = this.Covered && (p.x > 0.35 || this.loading), slot = !drive && (p.stallHeld || (canTube && this.x < 3 && p.x < -0.35 && Math.cos(this.th) > 0.3 && !this.rebound));
    if ((this.Covered && !this.rebound) || (slot && canTube && this.x < 3 && p.x < 0.3 && Math.cos(this.th) > 0.3)) { want = clamp((0.52 + 0.16 * p.y - this.s) * 1.6, -0.7, 0.7); hands = false; }
    if (this.exitT > 0) { want = clamp((0.45 - this.s) * 1.2, -0.4, 0.4); hands = false; this.rebound = false; }
    if (this.lipTurn > 0) { this.lipTurn -= dt; want = -1.0; hands = true; push = 1; }   // off the top: the lip turns him back down
    // a cutback runs back to the foam and rebounds off it by itself
    if (Math.cos(this.th) < 0.2 && this.x < 1.4 + 0.26 * (peel - this.v * Math.cos(this.th)) ) this.rebound = true;
    if (this.rebound) { if (Math.cos(this.th) > 0.6) this.rebound = false; else { want = this.s < 0.3 ? 0.3 : 0; hands = true; push = 1; } }
    // turning right round, he goes one way about it and sticks to it: over the shoulder you lean on, else down the face from high, up it from low
    var err = angD(want - this.th);
    if (Math.abs(err) > 1.9) {
      if (!this.turnSign) { var viaDown = this.s > 0.22 && (Math.abs(p.y) > 0.3 && !this.rebound ? p.y < 0 : this.s > 0.45); this.turnSign = (Math.cos(this.th) >= 0) === viaDown ? -1 : 1; }
      err = Math.abs(err) * this.turnSign;
    } else this.turnSign = 0;
    var leanT = hands ? clamp(err * 1.9, -1, 1) * (0.35 + 0.65 * push) : clamp(err * 1.2, -0.6, 0.6);
    this.rail += (leanT - this.rail) * (1 - Math.exp(-(hands ? 8.5 : 6) * this.sens * dt));   // the weight goes over smoothly, never in a jerk
    // how the board suits the wave: some come alive on small ones, some need a giant
    var fit = clamp01((W.A0 - 2.5) / 6), zip = this.bd.small + (this.bd.big - this.bd.small) * fit;
    var turnK = (1.5 + 2.7 * clamp01(this.v / 12)) * (0.6 + 0.4 * this.sens) * this.bd.turn, d = this.rail * turnK * dt;
    if (sign(d) === sign(err) && Math.abs(d) > Math.abs(err)) d = err;
    this.th = angD(this.th + d);
    // JUMP: hold it and he crouches, which picks up speed (most of it going down the face, and only for a second or so);
    // let go and he jumps. High on the face that's an air, low down a hop.
    if (p.ride) { this.loading = true; this.load = 0; }
    if (this.loading && p.rideHeld) {
      this.load += dt; var fresh = this.load < 1.4 ? 1 : 0.25, down = Math.sin(this.th) < 0.1 ? 1 : 0.35;
      this.v += 6.5 * zip * fresh * down * Math.max(0, 1 - this.v / (17 + 6 * G)) * dt;
    }
    this.pumpPulse = this.loading ? Math.min(1, this.load / 0.5) : Math.max(0, this.pumpPulse - dt * 4);
    if (this.loading && !p.rideHeld) { this.loading = false; if (!this.Covered) { this.leap(); return; } }
    this.stall = slot && this.exitT <= 0; var st = steepAt(W, this.x), big = clamp(Math.sqrt(W.A0 / 4.5), 0.85, 1.35), steep = A * (0.8 + 0.55 * st * this.s) * big, near = Math.exp(-Math.max(0, this.x) / 10);
    this.v += (-Math.sin(this.th) * 9.5 * steep * (Math.sin(this.th) < 0 ? zip * (1 + 0.15 * G) : 1 - 0.42 * G) + 3.2 * zip * near * A - (this.v - 4) * 0.35 - (this.stall && !this.Covered ? 6 : 0) - this.rail * this.rail * Math.max(0, this.v - 3) * 0.3) * dt;
    // the wave looks after you: hands off, he keeps pace just ahead of the curl; steering, a push if it's about to catch you
    // (STALL in the barrel: he sits deep and stays there; let go and he comes out)
    if (peel > 0) {
      if (this.stall && this.Covered) this.v += (peel + (-3.5 - this.x) * 0.7 - this.v) * 2.5 * dt;
      else if (this.Covered) this.v += (peel + (drive ? 5 : 1.6) - this.v * Math.cos(this.th)) * 3 * dt;
      else if (this.exitT <= 0 && !hands && !this.stall && !this.loading) this.v += (Math.max(W.tb < 2 ? 5 : 0, peel + (4.5 + 2 * Math.sin(W.tb * 0.6) - this.x) * 0.7) - this.v) * 2.5 * dt;
      var edge = this.stall ? (canTube ? -99 : 2.2) : 2;
      if (this.x < edge && !this.Covered && this.exitT <= 0 && Math.cos(this.th) > -0.2) { this.v += 7 * (edge - this.x) * dt; this.x += Math.min(1, edge - this.x) * (1.6 + 0.9 * Math.max(0, peel - this.v * Math.cos(this.th))) * dt; }
    }
    // out ahead of the wave the shoulder goes flat: it lets him run on a way, then holds him to its own pace
    if (peel > 0 && this.x > 19 * room && this.v * Math.cos(this.th) > peel) this.v -= Math.min((this.x - 19 * room) * 0.9, 12) * dt;
    this.v = clamp(this.v, 1.5, 17 * clamp(zip, 0.92, 1.12) * (1 + 0.38 * G));
    if (Math.abs(this.rail) > 0.85 && this.v < 3.2) { this.bogT += dt; if (this.bogT > 0.6) { this.bogT = 0; this.rail = 0; this.v = 4.5; this.call("A WOBBLE", "#f0a050"); } } else this.bogT = Math.max(0, this.bogT - dt);
    this.s += this.v * Math.sin(this.th) / face * dt; this.x += (this.v * Math.cos(this.th) - peel) * dt; if (W.broken) this.x = Math.min(this.x, 32 * room);
    // run too far out in front and the wave goes flat under him; stall too long and she runs him over. Both give fair warning.
    if (peel > 0 && this.x > 17 * room && W.tb > 2.5 && this.exitT <= 0) { if (this.farT <= 0) this.call("TOO FAR OUT — back to the curl!", "#ffd27a"); this.farT += dt; if (this.farT > 2.6) { this.wipeout("LOST THE WAVE"); return; } } else this.farT = Math.max(0, this.farT - 2 * dt);
    if (p.stallHeld && this.stall && !this.Covered && !canTube && W.tb > 1.5) { var was = this.slowT; this.slowT += dt; if (was < 1.3 && this.slowT >= 1.3) this.call("TOO SLOW — let go of STALL!", "#ffd27a"); if (this.slowT > 2.8) { this.wipeout("STALLED OUT"); return; } } else this.slowT = Math.max(0, this.slowT - 2 * dt);
    if (this.s < 0) { this.s = 0; if (Math.sin(this.th) < 0 && !this.turnSign) this.th = angD(this.th + angD((Math.cos(this.th) >= 0 ? 0 : PI) - this.th) * Math.min(1, dt * 9)); }
    if (this.s >= 1) {
      var up = this.v * Math.sin(this.th); this.s = 1;
      if (this.loading && up > 2.5 && !this.Covered) { this.loading = false; this.leap(); return; }   // hit the lip loaded and you fly
      if (W.broken && this.x < 4 && this.x > -1 && up > 1.2 && hands && p.y > 0.3) { this.floatT = 0.001; this.rail = 0; this.loading = false; this.call("ON THE LIP — steer down to land it", "#bfe8ff"); return; }
      if (up > 0.5 && this.lipTurn <= 0) this.lipTurn = 0.4;
    }
    var sn = Math.sin(this.th), cs = Math.cos(this.th);
    if (this.s < 0.3 && sn < -0.3) this.turnBottom = true;
    if (this.turnBottom && sn > 0.35) { this.turnBottom = false; if (this.v > 6) this.trickAdd("BOTTOM TURN", 30 + Math.round(this.v * 2), "bottom"); }
    if (this.s > 0.72 && sn > 0.3) this.turnTop = true;
    if (this.turnTop && sn < -0.25 && this.s > 0.6) { this.turnTop = false; this.trickAdd("SNAP OFF THE LIP", 50 + Math.round(this.v * 5), "snap"); this.sprayAt(this.x, this.RiderY() + 0.3, this.ZOf(this.s), 14); }
    if (this.s < 0.3 && sn > 0) this.turnTop = false;
    if (cs < -0.45 && this.x > 2) this.turnBack = true;
    if (this.turnBack && cs > 0.45) { this.turnBack = false; this.trickAdd(TR.cutback, 90 + Math.round(this.v * 4), "cutback"); }
    var pinch = open < 0.72 && Math.cos(W.lp * 0.45) < 0 && this.partT <= 0, covered = !pinch && this.exitT <= 0 && open > 0.32 && this.x < 1.2 && this.x > -8 && this.s > 0.15 && this.s < 0.85 && this.ZOf(this.s) < this.LipR(this.x) * open * 0.95;
    this.Covered = covered;
    if (covered && open < 0.9 && Math.cos(W.lp * 0.45) < 0 && this.partT <= 0 && !this.warned) { this.warned = true; this.call("SHE'S CLOSING — drive for the light!", "#ffd27a"); }
    if (!covered) this.warned = false;
    if (covered) { if (this.tube <= 0) { this.dragon = this.meter >= 0.5; this.call(this.dragon ? "⚔ SLAYING THE BARREL DRAGON" : "COVERED! — hold your line", this.dragon ? "#ffd75a" : "#8ef0ff"); } this.tube += dt; this.tubeBank += dt * (80 + 35 * Math.max(0, -this.x)) * (this.barrelGrab ? 1.3 : 1) * (this.partT > 0 ? 2 : 1); }
    if (this.tube > 0 && (!covered || W.tb > W.dur || W.crestZ < -50)) {   // (the wave dying under him lets him out too)
      // on his way out as she closes: the barrel spits him out the end in a blast of spray
      var late = this.stall && W.tb <= W.dur && W.crestZ >= -50, spat = this.x < 0.8, slipped = spat && W.tb <= W.dur && W.crestZ >= -50 && !pinch;   // (held on till she shut: half the points; slid off his line: out he comes, but no barrel)
      if (late && spat && pinch && this.tube > 0.4) { this.wipeout("SHE SHUT ON YOU"); return; }   // (still digging in deep when she closed)
      if (this.tube > 0.4 || spat) { this.exitT = 1.6; this.loading = false; this.sprayAt(0.5, this.RiderY() + 0.6, this.ZOf(this.s), 30); }
      if (this.tube > 0.4 && !slipped) {
        var bp = Math.round((this.tubeBank + 60) * (spat && late ? 0.5 : 1)); this.barrelsMade++; this.trickAdd(TR.barrel + " " + this.tube.toFixed(1) + "s" + (this.barrelGrab ? " · RAIL GRAB" : ""), bp, "barrel");
        if (this.dragon) this.dragons++;
        if (this.dragon) this.trickAdd("⚔ SLAYING THE BARREL DRAGON", 130 + Math.round(60 * Math.min(6, this.tube)), "special", "dragon");
        if (this.partT > 0 || this.partWas) this.trickAdd("✝ THE RED SEA PARTS", 300, "special", "redsea");
        this.call((spat ? late ? "SHE SHUT — SPAT OUT! " : "SPAT OUT! " : "MADE IT OUT! ") + (this.dragon ? "⚔ THE DRAGON IS SLAIN" : TR.barrel), this.dragon ? "#ffd75a" : "#8ef0ff");
      }
      this.tube = 0; this.tubeBank = 0; this.barrelGrab = false; this.partWas = false; this.dragon = false;
    }
    // out he comes: the barrel spits, and it blows him clear of the lip onto the open face with all that speed
    if (this.exitT > 0) { this.exitT -= dt; this.x += clamp((8 - this.x) * 2.2, 0, 7.5) * dt; this.v = Math.max(this.v, peel + 1.5); this.v += (peel + 3.5 - this.v) * 3 * dt; this.foamT = 0; if (this.x > 7.2) this.exitT = 0; }
    if (this.partT > 0) { this.partWas = true; if (this.x < -6) this.x = -6; }
    if (this.rebound && this.x < -1) this.x = -1;
    // in the foam and not in the barrel: it's never left at that, it carries him back out in front
    if (W.broken && W.left <= 0 && !covered && this.tube <= 0 && this.x < 0.6 && !(canTube && this.stall && this.s > 0.15)) this.foamT += dt; else this.foamT = Math.max(0, this.foamT - dt * 3);
    if (this.foamT > 0.5) { this.foamT = 0; this.rebound = false; this.turnSign = 0; this.x = Math.max(this.x, 0.8); this.s = Math.max(this.s, 0.14); this.th = 0.2; this.rail = 0; this.v = Math.max(this.v, peel + 4); this.sprayAt(0.5, this.RiderY() + 0.4, this.ZOf(this.s), 18); this.call("THROUGH THE WHITEWATER", "#bfe8ff"); }
    if (W.broken && W.left <= 0 && this.exitT <= 0 && this.x < (covered ? -8 : -1.6)) { this.wipeout(covered ? "THE BARREL CLOSED ON YOU" : "CAUGHT BY THE WHITEWATER"); return; }
    if (this.x > -1 && this.x < 7 && this.v > 7) { this.speedPts += dt * 5 * (this.v / 10); if (this.speedPts >= 1) { var kk = Math.floor(this.speedPts); this.score += kk; this.speedPts -= kk; } }
    if (this.comboT > 0) { this.comboT -= dt; if (this.comboT <= 0) this.bank(this.combo.length > 1 ? "COMBO ×" + this.mult() : ""); }
    if (W.tb > W.dur || W.crestZ < -50) this.endWave();
  };

  root.SurfRules = { Surf: Surf, SIGS: SIGS, SPOTS: SPOTS, TIERS: TIERS, spotFor: spotFor, height: height, zFace: zFace, steepAt: steepAt, tubeLen: tubeLen, amp: amp, lipROf: lipROf, lipOpenOf: lipOpenOf, side: side, roundName: roundName, bestTwo: bestTwo, POP_TIME: POP_TIME, HEAT_TIME: HEAT_TIME, SESSION_TIME: SESSION_TIME, WAVES: WAVES };
})(typeof window !== "undefined" ? window : global);
