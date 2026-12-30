// The Surfer's Road: five things to do at each break and its contest to win, a star for each (the last two breaks are out in the southern sea, and only in this browser build so far); ranks, and what the stars earn.
// It only watches the game. The same list as Assets/Luminar/Scripts/LuminarSurfRoad.cs (keep the two in step).
(function (root) {
  // need: all of these on one wave. pts, tube (s), barrels, mult, rode (to the end), flow (bottom turn, snap and cutback), hang,
  // airs, spin (half turns), both (a grab and a flip in one air), section, dragon, sig, kinds (different moves), knights (its height)
  var GOALS = {
    thornwood: [["rode", "Ride a wave all the way to the end", { rode: 1 }], ["flow", "Bottom turn, snap and cutback on one wave", { flow: 1 }], ["hang", "Hang five: hold TRICK on the face", { hang: 1 }], ["air", "Land an air off the lip", { airs: 1 }], ["pts", "1,500 grace on one wave", { pts: 1500 }]],
    saltmere: [["tube", "2.5 seconds in the barrel, and out", { tube: 2.5 }], ["section", "Float a falling section, or outrun it", { section: 1 }], ["spin", "Land a 360 off the lip", { spin: 2 }], ["mult", "Build a ×3 combo", { mult: 3 }], ["pts", "3,500 grace on one wave", { pts: 3500 }]],
    sunfall: [["tube", "4 seconds in the barrel, and out", { tube: 4 }], ["dragon", "Slay the Barrel Dragon", { dragon: 1 }], ["two", "Two barrels on one wave", { barrels: 2 }], ["both", "A grab and a flip in the same air", { both: 1 }], ["pts", "5,000 grace on one wave", { pts: 5000 }]],
    mistral: [["giant", "Ride a five-knight wave to the end", { rode: 1, knights: 5 }], ["sig", "Throw your board's own move", { sig: 1 }], ["spin", "Land a 540 off the lip", { spin: 3 }], ["kinds", "Ten different moves on one wave", { kinds: 10 }], ["pts", "8,000 grace on one wave", { pts: 8000 }]],
    elimpoint: [["secs", "Stay up for fifty seconds", { secs: 50 }], ["far", "Ride one to the very end, four hundred metres", { rode: 1, metres: 400 }], ["hang", "Hang five or ten off the nose", { hang: 1 }], ["kinds", "Eight different moves on one wave", { kinds: 8 }], ["pts", "4,000 grace on one wave", { pts: 4000 }]],
    outerbank: [["giant", "Ride a six-knight wave to the end", { rode: 1, knights: 6 }], ["air", "Land an air on a five-knight wave", { airs: 1, knights: 5 }], ["tube", "3 seconds in a giant's barrel, and out", { tube: 3, knights: 5 }], ["both", "A grab and a flip in the same air", { both: 1 }], ["pts", "10,000 grace on one wave", { pts: 10000 }]]
  };
  var RANKS = [[0, "Page of the Beach"], [4, "Squire of the Surf"], [9, "Knight of the Waves"], [15, "Captain of the Swell"], [24, "Legend of the Four Breaks"], [30, "Rider of the Far Swells"], [36, "Friend of Every Wave"]];
  var GIFTS = [[4, "a board design: Ichthys"], [9, "a board design: Tongues of Fire"], [15, "a board design: The Crown"], [24, "a wetsuit: The King's Guard"], [30, "a sail for your ship: The Rolling Swell"]];
  var TOTAL = 36;
  function rank(n) { var r = RANKS[0][1]; RANKS.forEach(function (q) { if (n >= q[0]) r = q[1]; }); return r; }
  function nextGift(n) { for (var i = 0; i < GIFTS.length; i++) if (n < GIFTS[i][0]) return GIFTS[i]; return null; }
  // the watcher: feed it the game each frame; it calls back with each goal as it's done
  function Watch(has, done) { this.has = has; this.done = done; this.w = null; this.S = null; this.n = 0; this.tube = 0; this.wave = 0; }
  Watch.prototype.tick = function (S) {
    if (S !== this.S) { this.S = S; this.w = null; this.wave = 0; }
    var w = this.w, me = this; if (S.phase === "ride" && S.wavesRidden !== this.wave) { this.wave = S.wavesRidden; this.n = 0; w = this.w = { from: S.score, seen: {}, pts: 0, tube: 0, barrels: 0, mult: 0, rode: 0, flow: 0, hang: 0, airs: 0, spin: 0, both: 0, section: 0, dragon: 0, sig: 0, kinds: 0, secs: 0, metres: 0, t0: S.sessionT, x0: S.W.curlX(), knights: Math.round(S.W.A0 / 1.8 * 2) / 2 }; this.bar0 = S.barrelsMade; this.tube = 0; }
    if (!w || !S.spot) return; if (S.phase !== "ride" && S.phase !== "kick") { this.w = null; return; }
    if (S.combo.length < this.n) this.n = 0;
    for (; this.n < S.combo.length; this.n++) {
      var c = S.combo[this.n], k = c.kind; if (!w.seen[c.key]) { w.seen[c.key] = 1; if (k !== "drop" && k !== "land") w.kinds++; }
      if (k === "nose") w.hang = 1; if (k === "air") { w.airs++; w.spin = Math.max(w.spin, +c.key.slice(3) || 0); } if (k === "section" || k === "outran") w.section = 1; if (c.key === "dragon") w.dragon = 1; if (c.key === "sig") w.sig = 1;
      if (k === "barrel") w.tube = Math.max(w.tube, this.tube);
    }
    if (S.air) this.air = S.air.grabName && S.air.flip ? 1 : 0; else { if (this.air && S.phase === "ride") w.both = 1; this.air = 0; }
    if (w.seen.bottom && w.seen.snap && w.seen.cutback) w.flow = 1; if (S.tube > 0) this.tube = S.tube; w.secs = S.sessionT - w.t0; if (S.W) w.metres = Math.max(w.metres, Math.abs(S.W.curlX() - w.x0)); w.barrels = S.barrelsMade - this.bar0; w.mult = Math.max(w.mult, S.mult()); w.pts = Math.max(w.pts, S.score + S.pending() - w.from); if (S.phase === "kick") w.rode = 1;
    GOALS[S.spot.key].forEach(function (g) { if (me.has(S.spot.key, g[0])) return; for (var q in g[2]) if (w[q] < g[2][q]) return; me.done(S.spot.key, g); });
  };
  root.SurfRoad = { GOALS: GOALS, RANKS: RANKS, GIFTS: GIFTS, TOTAL: TOTAL, rank: rank, nextGift: nextGift, Watch: Watch };
})(typeof window !== "undefined" ? window : global);
