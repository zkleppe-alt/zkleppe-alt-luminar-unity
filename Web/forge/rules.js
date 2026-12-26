// The forge's rules, apart from anything on screen (Zak's plan, Dec 2026). Kept in step with Assets/Luminar/Forge.
//   HIT     a weapon's kind gives the base; its material multiplies only that; then +3 a level and what he has learned.
//   MATERIAL  timber, scrap iron, iron, steel, and light stone, which falls from the sky. The step up is small on purpose: he matters more than the metal.
//   KIND    each has its own blows, speed and reach, and a power that multiplies the whole of a blow, his strength and skill with it: a
//           slow weapon must earn its time, or it would fall behind as he grows. The longsword has a chain of three and a held cut.
//   STYLE   guard, wrap and pommel are looks alone, and changing them is free. So is its shape: three to each kind, all one in a fight.
// Speeds sit about where Skyrim puts them: with a sword at 1, axe 0.9, mace 0.7 (0.8 there), longsword 0.7, hammer 0.5 (0.6).
// Sword to Bow are the plan's draft numbers (but the axe, made the light one and the mace the heavy one, as Zak asked); Hammer, Mace and Staff are added after them (saves keep a kind by its place here).
(function (root) {
  "use strict";
  var TIER = [["Wood", 0.60, 5, "timber", "Timber"], ["Rusty", 0.92, 6, "scrap_iron", "Scrap iron"], ["Iron", 1.00, 9, "iron", "Iron"], ["Steel", 1.08, 16, "steel", "Steel"], ["Light stone", 1.16, 48, "forge_peak", "Light stone"]];
  // kind: base hit, units, reach (tiles), half arc (degrees), when it lands and how long it takes (s), what its material makes, its three looks
  var KINDS = [
    { id: "sword", power: 1, shapes: ["Sword", "Falchion", "Leaf sword"], name: "Sword", base: 13, units: 2, reach: 2.4, arc: 86.4, hit: 11 / 60, swing: 24 / 60, slot: "Blade", note: "Quick and sure. A shield goes with it. Hold to cut all the way round." },
    { id: "longsword", power: 1.35, shapes: ["Longsword", "Flamberge", "Claymore"], name: "Longsword", base: 16, units: 3, reach: 2.7, arc: 90, hit: 0.23, swing: 0.58, slot: "Blade", two: 1, note: "Two hands, three cuts in a row. Hold for a great cut." },
    { id: "spear", power: 1.25, shapes: ["Spear", "Partisan", "Trident"], name: "Spear", base: 14, units: 3, reach: 3.1, arc: 28, hit: 0.20, swing: 0.52, slot: "Spearhead", two: 1, note: "The longest reach. Thrust, low thrust, haft sweep. Hold to run them through." },
    { id: "axe", power: 1.14, shapes: ["Axe", "Double axe", "Crescent axe"], name: "Axe", base: 15, units: 3, reach: 2.2, arc: 68, hit: 0.20, swing: 0.45, slot: "Axe head", note: "Light and quick. Chop, backhand, hew. Hold, and he springs at them." },
    { id: "bow", power: 2.4, shapes: ["Bow", "Longbow", "Horn bow"], name: "Bow", base: 12, units: 2, reach: 24, arc: 4, hit: 0.75, swing: 1.05, slot: "Bow stave", two: 1, ranged: 1, note: "Draw, breathe, let go." },
    { id: "hammer", power: 1.95, shapes: ["Hammer", "Barrel maul", "Beaked hammer"], name: "Hammer", base: 18, units: 4, reach: 2.3, arc: 60, hit: 0.36, swing: 0.80, slot: "Hammer head", two: 1, note: "The hardest blows there are, and the slowest. Haymaker, backswing, hammerfall. Hold to break the earth." },
    { id: "mace", power: 1.5, shapes: ["Mace", "Morning star", "Knobbed mace"], name: "Mace", base: 17, units: 3, reach: 2.1, arc: 70, hit: 0.29, swing: 0.60, slot: "Mace head", note: "Heavy, for one hand. Crush, backhand, knell. Hold to break through a guard." },
    { id: "staff", power: 1.05, shapes: ["Bo staff", "Knobbed staff", "Shepherd's crook"], name: "Bo staff", base: 12, units: 2, reach: 2.9, arc: 110, hit: 0.17, swing: 0.42, slot: "Staff caps", two: 1, note: "Four quick blows, and it sweeps wide. Hold to take their legs from under them." }];
  // the blows of a kind that has its own: in order, one after another while he keeps on; and the held one. when it lands and how long it
  // takes (s), reach (tiles), half arc (degrees), power
  var CHAIN = { sword: [{ id: "cut", name: "Cut", hit: 11 / 60, swing: 24 / 60, reach: 2.4, arc: 86.4, power: 1 }, { id: "back", name: "Back cut", hit: 11 / 60, swing: 24 / 60, reach: 2.4, arc: 86.4, power: 1 }, { id: "thrust", name: "Thrust", hit: 11 / 60, swing: 24 / 60, reach: 2.4, arc: 86.4, power: 1 }],
    spear: [{ id: "thrust", name: "Thrust", hit: 0.18, swing: 0.46, reach: 3.1, arc: 26, power: 1.15 }, { id: "low", name: "Low thrust", hit: 0.18, swing: 0.46, reach: 3.1, arc: 26, power: 1.15 }, { id: "haft", name: "Haft sweep", hit: 0.27, swing: 0.66, reach: 2.9, arc: 85, power: 1.7 }],
    staff: [{ id: "strike", name: "Strike", hit: 0.17, swing: 0.42, reach: 2.9, arc: 100, power: 1.05 }, { id: "back", name: "Back strike", hit: 0.16, swing: 0.40, reach: 2.9, arc: 100, power: 1.05 }, { id: "lift", name: "Lift", hit: 0.16, swing: 0.38, reach: 2.7, arc: 45, power: 1 }, { id: "crack", name: "Crack", hit: 0.24, swing: 0.56, reach: 2.9, arc: 40, power: 1.6 }],
    longsword: [{ id: "sweep", name: "Sweep", hit: 0.23, swing: 0.58, reach: 2.7, arc: 90, power: 1.35 }, { id: "return", name: "Return", hit: 0.20, swing: 0.52, reach: 2.7, arc: 90, power: 1.35 }, { id: "cleave", name: "Cleave", hit: 0.32, swing: 0.80, reach: 2.8, arc: 42, power: 1.9 }],
    hammer: [{ id: "haymaker", name: "Haymaker", hit: 0.34, swing: 0.76, reach: 2.5, arc: 80, power: 1.7 }, { id: "backswing", name: "Backswing", hit: 0.33, swing: 0.76, reach: 2.5, arc: 80, power: 1.7 }, { id: "hammerfall", name: "Hammerfall", hit: 0.46, swing: 1.10, reach: 2.4, arc: 40, power: 3.0, reel: 1 }],
    axe: [{ id: "chop", name: "Chop", hit: 0.17, swing: 0.40, reach: 2.2, arc: 60, power: 1 }, { id: "backhand", name: "Backhand", hit: 0.16, swing: 0.38, reach: 2.2, arc: 75, power: 1 }, { id: "hew", name: "Hew", hit: 0.24, swing: 0.56, reach: 2.3, arc: 40, power: 1.4 }],
    mace: [{ id: "crush", name: "Crush", hit: 0.28, swing: 0.58, reach: 2.1, arc: 65, power: 1.35 }, { id: "backhand", name: "Backhand", hit: 0.26, swing: 0.56, reach: 2.1, arc: 75, power: 1.35 }, { id: "knell", name: "Knell", hit: 0.36, swing: 0.80, reach: 2.2, arc: 40, power: 2.2, crush: 1 }] };
  // reel: what it strikes reels, always. crush: it goes through a guard
  var HELD = { sword: { id: "whirl", name: "Whirling cut", hit: 0.30, swing: 0.66, reach: 2.6, arc: 180, power: 1.4, full: 2.8, least: 0.15, most: 0.80, spin: 1 },
    spear: { id: "skewer", name: "Skewer", hit: 0.24, swing: 0.68, reach: 3.7, arc: 16, power: 1.5, full: 3.4, least: 0.15, most: 0.85, leap: 1.6 },
    staff: { id: "legs", name: "Leg sweep", hit: 0.32, swing: 0.76, reach: 3.0, arc: 180, power: 1.2, full: 2.4, least: 0.14, most: 0.75, spin: 1, reel: 1 },
    longsword: { id: "great", name: "Great cut", hit: 0.13, swing: 0.62, reach: 3.0, arc: 100, power: 1.6, full: 3.4, least: 0.18, most: 0.95 },
    hammer: { id: "quake", name: "Earthbreaker", hit: 0.22, swing: 0.95, reach: 3.2, arc: 180, power: 2.2, full: 4.9, least: 0.24, most: 1.30, ring: 1 },
    axe: { id: "split", name: "Splitter", hit: 0.28, swing: 0.62, reach: 2.4, arc: 45, power: 1.5, full: 3.2, least: 0.14, most: 0.80, leap: 2.2, hop: 0.30 },
    mace: { id: "ram", name: "Doorbreaker", hit: 0.18, swing: 0.78, reach: 2.3, arc: 50, power: 1.9, full: 4.0, least: 0.18, most: 1.05, crush: 1 } };   // least: held this long, it's raised; most: as strong as it gets, and what it strikes reels
  // ring: it goes into the ground, and everything about him within reach feels it. leap: he springs this far forward with it (metres); hop: and up. spin: he turns right round
  var TAP = 0.34;   // let go sooner than this and it was only a tap: the ordinary blow falls, however soon the arm was drawn back
  var CHAIN_GAP = 0.35;   // rest longer than this between blows and he begins again
  function blow(k, n) { var q = KINDS[k], c = CHAIN[q.id]; return c ? c[n % c.length] : q; } function held(k) { return HELD[KINDS[k].id] || null; }
  function charge(h, t) { return h.power + (h.full - h.power) * Math.max(0, Math.min(1, (t - h.least) / (h.most - h.least))); }
  var START = [2, 2, 2, 0, 0], STALL = [6, 4, 4, 2, 0], PEAK = 4;
  function clamp2(n) { return Math.max(-2, Math.min(2, n)); }
  function hit(base, tier, level, skill) { return base * TIER[tier][1] + (Math.max(1, level) - 1) * 3 + Math.max(0, skill); }
  function crit(player, spirit) { return Math.max(0, Math.min(0.75, player + (spirit ? 0.12 : 0))); }
  function quote(t, aff, civic) { return Math.max(2, TIER[t][2] - clamp2(aff) - clamp2(civic)); } function sale(t) { return Math.max(1, Math.floor((TIER[t][2] - 4) / 2)); } function open(aff, civic) { return aff > -2 && civic > -2; }
  // what he has: purse is {gold} (his own, shared with everything else); S is what's kept
  function Stock(purse, saved) { this.purse = purse; this.S = saved || { bag: START.slice(), stall: STALL.slice(), own: [], n: 1, held: 0 }; }
  Stock.prototype = {
    count: function (t) { return this.S.bag[t]; }, get: function (i) { return this.S.own.filter(function (w) { return w.i === i; })[0] || null; }, held: function () { return this.get(this.S.held); },
    cost: function (k, t, refit) { return refit && refit.t === t ? 0 : Math.max(1, KINDS[k].units); },
    trade: function (t, buy, shown, aff, civic) {
      if (!open(aff, civic)) return "This stall is closed to you."; if (buy && t === PEAK) return "Light stone is never sold. Look where a star has come down, or deep in a mine."; var p = buy ? quote(t, aff, civic) : sale(t); if (shown !== p) return "The quote changed. Review the new price.";
      if (buy) { if (!this.S.stall[t] || this.purse.gold < p) return "Sold out or not enough gold."; this.S.stall[t]--; this.purse.gold -= p; this.S.bag[t]++; return "Bought one unit."; } if (!this.S.bag[t]) return "No units to sell."; this.S.bag[t]--; this.purse.gold += p; if (t !== PEAK) this.S.stall[t]++; return "Sold one unit."; },
    // make one, or (refit) make one over. look: 1 guard, 2 wrap, 4 pommel, and which shape times 8. free: the dream, where nothing costs. → {w} or {why}
    commit: function (k, t, look, refit, free) { if (refit && (!this.get(refit.i) || refit.u || refit.k !== k)) return { why: "Only a regular weapon you own can be refitted in its own class." }; var c = free ? 0 : this.cost(k, t, refit); if (this.S.bag[t] < c) return { why: "Not enough material. Nothing spent." }; this.S.bag[t] -= c; var w = refit ? this.get(refit.i) : { i: this.S.n++, k: k }; w.t = t; w.l = look; if (!refit) this.S.own.push(w); return { w: w, paid: c }; },
    grant: function (t, n) { if (n > 0) this.S.bag[t] += n; }, spirit: function () { if (this.S.own.some(function (w) { return w.u === "sword_spirit"; })) return null; var w = { i: this.S.n++, k: 0, t: PEAK, l: 0, u: "sword_spirit" }; this.S.own.push(w); return w; },
    restock: function () { for (var t = 0; t < 5; t++) this.S.stall[t] = Math.max(this.S.stall[t], STALL[t]); }   // each morning the stall fills again
  };
  var GREAT = { sword: "Daystar", longsword: "Lionsong", spear: "Stormreach", axe: "The Unconsumed", bow: "Seraph's Wing", hammer: "Mountainmover", mace: "Starfall", staff: "The Budding Rod" };   // the fourth shape, for a master of the weapon (masters.js); looks alone
  function name(w) { return w.u ? "Sword of the Spirit" : (w.l >> 3 & 3) === 3 ? GREAT[KINDS[w.k].id] + ", in " + TIER[w.t][4].toLowerCase() : TIER[w.t][0] + " " + KINDS[w.k].shapes[w.l >> 3 & 3].toLowerCase(); }
  root.FORGE = { TIER: TIER, KINDS: KINDS, PEAK: PEAK, STALL: STALL, hit: hit, crit: crit, quote: quote, sale: sale, open: open, blow: blow, held: held, count: function (k) { return (CHAIN[KINDS[k].id] || [0]).length; }, charge: charge, GAP: CHAIN_GAP, TAP: TAP, Stock: Stock, name: name }; if (typeof module !== "undefined") module.exports = { FORGE: root.FORGE };
})(typeof window !== "undefined" ? window : global);
