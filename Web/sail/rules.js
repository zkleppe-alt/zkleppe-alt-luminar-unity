// The sailing's rules: the ship and what she's made of, the wind, the swell, the weather, the islands of the southern sea, and the fishing.
// Nothing here draws. (The phone tries them out first; LuminarSail.cs is to be a line-for-line port, so keep it plain.)
// Metres and seconds. x is east, z is south (minus Unity's z), y is up from the sea's level. Headings: 0 is south (+z), a quarter turn is east (+x).
(function (root) {
  "use strict";
  var sin = Math.sin, cos = Math.cos, PI = Math.PI, hyp = function (a, b) { return Math.sqrt(a * a + b * b); };
  function clamp(v, a, b) { return v < a ? a : v > b ? b : v; } function lerp(a, b, k) { return a + (b - a) * k; } function ss(a, b, v) { v = clamp((v - a) / (b - a), 0, 1); return v * v * (3 - 2 * v); } function wrap(a) { return Math.atan2(sin(a), cos(a)); }
  var seed = 7; function rnd() { seed = (seed * 1664525 + 1013904223) >>> 0; return seed / 4294967296; } function setSeed(s) { seed = s >>> 0; }
  function hash(x, y) { var h = (Math.imul(x, 374761393) + Math.imul(y, 668265263)) | 0; h = Math.imul(h ^ (h >>> 13), 1274126177); return ((h ^ (h >>> 16)) >>> 0) / 4294967295; }
  function noise(x, y) { var i = Math.floor(x), j = Math.floor(y), u = x - i, v = y - j; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); var a = hash(i, j), b = hash(i + 1, j), c = hash(i, j + 1), d = hash(i + 1, j + 1); return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v; }

  // ── the shipwright ── after the browser game's: hull, sail, figurehead, rig, keel. speed and accel are in his old points; handling turns her
  var SLOTS = [["hull", "Hull"], ["engine", "Rig"], ["sail", "Sail"], ["figure", "Figurehead"], ["keel", "Keel"]];
  var PARTS = [
    { id: "hull_oak", slot: "hull", name: "Oak Hull", cost: 0, color: 0x8a5a34, trim: 0xd8a24a, desc: "Standard fisher's hull." },
    { id: "hull_pitch", slot: "hull", name: "Pitch-Black Hull", cost: 220, color: 0x33323a, trim: 0xc8a050, handling: 0.1, desc: "Tarred and trim." },
    { id: "hull_ivory", slot: "hull", name: "Ivory Hull", cost: 480, color: 0xe8dcba, trim: 0x3a62a8, handling: 0.2, desc: "Carved bone-white planking." },
    { id: "hull_crimson", slot: "hull", name: "Crimson Reaver", found: "In the broken ship at the Teeth", color: 0x9a2c28, trim: 0xe0b050, handling: 0.25, desc: "Won, not bought." },
    { id: "hull_pearl", slot: "hull", name: "Deepwater Pearl", found: "For bringing light back to a house in the deep", color: 0xbfdce2, trim: 0xe6c670, handling: 0.35, speed: 4, desc: "Shines like the inside of a shell." },
    { id: "sail_plain", slot: "sail", name: "Plain Canvas", cost: 0, color: 0xf4ead2, mark: "", desc: "Honest linen." },
    { id: "sail_cross", slot: "sail", name: "Crusader Cross", cost: 180, color: 0xf8f2e2, mark: "cross", speed: 4, desc: "A red cross on white." },
    { id: "sail_gold", slot: "sail", name: "Gilded Sail", cost: 520, color: 0xf0d284, mark: "sun", speed: 9, desc: "Threaded with gold." },
    { id: "sail_storm", slot: "sail", name: "Stormcaller", found: "On the Outer Cay", color: 0x44587c, mark: "bolt", speed: 14, desc: "Catches wind others can't." },
    { id: "sail_fish", slot: "sail", name: "Ichthus Sail", found: "For a full reef book from the Coral Gardens", color: 0x3f9a9c, mark: "fish", speed: 12, desc: "The old sign, scratched on many a wall." },
    { id: "sail_wave", slot: "sail", name: "The Rolling Swell", found: "Earn 30 stars on the Surfer's Road", color: 0xf6e8cc, mark: "wave", speed: 15, desc: "The mark of a rider who sails to his waves." },
    { id: "fig_none", slot: "figure", name: "No Figurehead", cost: 0, desc: "Bare prow." },
    { id: "fig_lamb", slot: "figure", name: "Lamb of Light", cost: 260, accel: 8, desc: "Carved white lamb." },
    { id: "fig_dove", slot: "figure", name: "Descending Dove", found: "On Mistral Isle", accel: 13, handling: 0.15, desc: "White wings over the bow." },
    { id: "fig_lion", slot: "figure", name: "Lion of Judah", found: "On Emberhead", accel: 16, desc: "Roaring gilded lion." },
    { id: "fig_whale", slot: "figure", name: "Jonah's Whale", found: "For a full book from the Broken Ship", accel: 18, handling: 0.1, desc: "Mouth open. Come on in." },
    { id: "eng_oar", slot: "engine", name: "Single Mast", cost: 0, desc: "One mast, one sail, and oars for a calm." },
    { id: "eng_lateen", slot: "engine", name: "Lateen Rig", cost: 340, speed: 10, accel: 10, desc: "A foresail with her main. She goes better toward the wind.", close: 0.12 },
    { id: "eng_double", slot: "engine", name: "Double Mast", cost: 700, speed: 22, accel: 14, desc: "Twice the canvas." },
    { id: "eng_galley", slot: "engine", name: "Pilgrim Galley", found: "On Mount Tabor", speed: 26, accel: 20, desc: "Two masts and a bank of oars.", close: 0.1 },
    { id: "keel_flat", slot: "keel", name: "Flat Keel", cost: 0, desc: "Steady, and slow to turn." },
    { id: "keel_fin", slot: "keel", name: "Fin Keel", cost: 300, handling: 0.45, desc: "Bites the water." },
    { id: "keel_blade", slot: "keel", name: "Bladed Keel", found: "On the Whale's Back", handling: 0.7, desc: "Turns on a coin." }
  ], BY = {}; PARTS.forEach(function (p) { BY[p.id] = p; });
  var START = { hull: "hull_oak", sail: "sail_plain", figure: "fig_none", engine: "eng_oar", keel: "keel_flat" };
  // ── her body ── the New Testament has four words for a boat, and the shipwright builds each of them. Learn the word and he'll build it.
  // ln: half her length; b: beam; h: how high her ends stand; steady: how much of a swell she feels; hold: what her catch fetches
  var BODIES = [
    { id: "skaphe", g: "ΣΚΑΦΗ", t: "skáphē", m: "a skiff", cost: 250, ln: 4.7, b: 0.92, h: 0.8, speed: -5, accel: 14, handling: 0.45, steady: 1.15, hold: 1, rigs: ["eng_oar", "eng_lateen"], desc: "Small and quick. Turns on a thought, and carries one sail.", verse: ["We had much work to come by the boat.", "Acts 27:16"] },
    { id: "ploiarion", g: "ΠΛΟΙΑΡΙΟΝ", t: "ploiárion", m: "a little ship", cost: 250, ln: 5.6, b: 1, h: 1, steady: 1, hold: 1, desc: "A fisherman's boat, like the ones on Galilee. Good at everything.", verse: ["And the other disciples came in a little ship.", "John 21:8"] },
    { id: "ploion", g: "ΠΛΟΙΟΝ", t: "ploîon", m: "a ship", cost: 700, ln: 6.3, b: 1.22, h: 1.2, speed: -2, accel: -4, handling: -0.1, steady: 0.55, hold: 1.25, from: "Ask Zebulun, at his Haven", desc: "Broad and steady in any sea. Her deep hold keeps fish fresh, so they sell for a quarter more.", verse: ["And they immediately left the ship and their father, and followed him.", "Matthew 4:22"] },
    { id: "naus", g: "ΝΑΥΣ", t: "naûs", m: "a great ship", cost: 1200, ln: 7.4, b: 1.02, h: 1.3, speed: 18, accel: 4, handling: -0.15, steady: 0.75, hold: 1, from: "Ask the keeper on Lantern Rock", desc: "Long, lean and fast. The whole New Testament uses this word once, for the ship Paul was wrecked in.", verse: ["They ran the ship aground.", "Acts 27:41"] }
  ], BODY = {}; BODIES.forEach(function (b) { BODY[b.id] = b; });
  // a word to keep from every place in the sea, and a good name for a ship. (In Unity these are Old Man Mario's lessons.)
  var WORDS = { mistral: ["ΠΝΕΥΜΑ", "pneûma", "spirit, or wind"], tabor: ["ΔΟΞΑ", "dóxa", "glory"], sunfall: ["ΖΩΗ", "zōḗ", "life"], gullrocks: ["ΕΙΡΗΝΗ", "eirḗnē", "peace"], elim: ["ΥΔΩΡ", "hýdōr", "water"], lantern: ["ΦΩΣ", "phôs", "light"], teeth: ["ΣΩΤΗΡΙΑ", "sōtēría", "salvation"], whaleback: ["ΧΑΡΑ", "chará", "joy"], ember: ["ΠΥΡ", "pŷr", "fire"], hermit: ["ΧΑΡΙΣ", "cháris", "grace"], outer: ["ΕΛΠΙΣ", "elpís", "hope"], haven: ["ΑΓΑΠΗ", "agápē", "love"], coral: ["ΙΧΘΥΣ", "ichthŷs", "fish"], tarshish: ["ΑΛΗΘΕΙΑ", "alḗtheia", "truth"], eddy: ["ΛΟΓΟΣ", "lógos", "word"], bank: ["ΠΙΣΤΙΣ", "pístis", "faith"], elimpoint: ["ΟΔΟΣ", "hodós", "the way"] };
  function stats(eq) { var o = BODY[eq && eq.body] || BODY.ploiarion, s = { speed: o.speed || 0, accel: o.accel || 0, handling: o.handling || 0, close: 0, steady: o.steady, hold: o.hold }; for (var k in START) { var p = BY[eq && eq[k]] || BY[START[k]]; s.speed += p.speed || 0; s.accel += p.accel || 0; s.handling += p.handling || 0; s.close += p.close || 0; } s.top = 9 * (1 + s.speed / 80); s.pick = Math.max(0.6, 1 + s.accel / 40); s.turn = 0.30 * (1 + s.handling * 0.6); return s; }

  // ── the southern sea ── kind: what shape it is and what grows there. The first three are the realm's own isles, off the real land
  var BOX = { x0: -900, x1: 3100, z0: -1250, z1: 2750 }, FLOOR = -30;
  var ISLES = [
    { id: "mistral", name: "Mistral Isle", x: 356, z: -264, r: 130, real: 1, line: "Wind and gulls, and a chest under the bluff.", part: "fig_dove" },
    { id: "tabor", name: "Mount Tabor", x: 1012, z: -219, r: 205, real: 1, line: "The great hill in the sea.", part: "eng_galley" },
    { id: "sunfall", name: "Sunfall Atoll", x: 1642, z: -262, r: 120, real: 1, line: "A ring of sand with the sky in the middle.", gold: 200 },
    { id: "gullrocks", name: "Gull Rocks", x: 690, z: 330, r: 60, h: 13, kind: "rocks", line: "Nobody lives here but the gulls, and they'd like you to know it.", gold: 40 },
    { id: "elim", name: "Elim Cay", x: 130, z: 760, r: 150, h: 7, kind: "cay", line: "Twelve springs, and threescore and ten palm trees.", verse: ["And they came to Elim, where were twelve wells of water, and threescore and ten palm trees: and they encamped there by the waters.", "Exodus 15:27"], gold: 120 },
    { id: "lantern", name: "Lantern Rock", x: 1370, z: 600, r: 62, h: 17, kind: "rock", line: "A light, a keeper, and a great deal of weather.", who: "keeper", verse: ["Thy word is a lamp unto my feet, and a light unto my path.", "Psalm 119:105"] },
    { id: "teeth", name: "The Teeth", x: 2230, z: 470, r: 190, h: 21, kind: "teeth", line: "Rocks like a jaw, and a ship in it.", verse: ["For the ships were broken at Ezion-geber.", "1 Kings 22:48"], part: "hull_crimson" },
    { id: "whaleback", name: "The Whale's Back", x: 880, z: 1290, r: 125, h: 15, kind: "hump", line: "A long green hump. Whales pass close by.", verse: ["There go the ships: there is that leviathan, whom thou hast made to play therein.", "Psalm 104:26"], part: "keel_blade" },
    { id: "ember", name: "Emberhead", x: 1900, z: 1290, r: 215, h: 96, kind: "fire", line: "It smokes, and grumbles, and has done so as long as anyone remembers.", verse: ["He toucheth the hills, and they smoke.", "Psalm 104:32"], part: "fig_lion" },
    { id: "hermit", name: "The Hermit's Stone", x: 300, z: 1660, r: 70, h: 34, kind: "stone", line: "One man, one bell, one garden.", who: "hermit", verse: ["Be still, and know that I am God.", "Psalm 46:10"], gold: 77 },
    { id: "outer", name: "The Outer Cay", x: 1130, z: 2110, r: 95, h: 5, kind: "cay", line: "The last of the palms. The big swells break just south of here.", part: "sail_storm" },
    { id: "haven", name: "Zebulun's Haven", x: 2160, z: 2130, r: 165, h: 24, kind: "haven", line: "A far-off harbour that buys fish and sells ship's parts.", who: "zebulun", shop: 1, verse: ["Zebulun shall dwell at the haven of the sea; and he shall be for an haven of ships.", "Genesis 49:13"] }
  ];
  // things to come out here, already marked: where a diver will go down, where the swell stands up for a board, and the eddy no gear will reach
  var MARKS = [
    { id: "coral", name: "The Coral Gardens", x: 590, z: 1010, r: 90, kind: "dive", note: "Clear water over a reef. Slow down over it, and dive." },
    { id: "tarshish", name: "The Broken Ship", x: 2290, z: 610, r: 60, kind: "dive", note: "A ship of Tarshish, a long way down. Bring an air bag and a lamp, slow down, and dive." },
    { id: "eddy", name: "The Dark Eddy", x: 2660, z: 1690, r: 70, kind: "eddy", note: "The water turns, and goes down, and down. No diving gear goes this deep. Something that was born to it might." },
    { id: "bank", name: "The Outer Bank", x: 1180, z: 2370, r: 110, kind: "surf", note: "Open-ocean swell, standing up on a bank no one has surfed. Slow down in the channel, and paddle out." },
    { id: "elimpoint", name: "Elim Point", x: 20, z: 890, r: 60, kind: "surf", note: "A long, gentle wave wraps round the cay. Slow down in the channel, and paddle out." }
  ];
  var HARBOURS = [{ id: "saltmere", name: "Saltmere", x: 354, z: -852, face: 0, r: 60 }, { id: "havenpier", name: "Zebulun's Haven", x: 2160, z: 1932, face: -PI / 2, r: 60 }];

  // ── the ground, above water and below ──
  var land = null; function setLand(f) { land = f; }   // f(x, z): the realm's own land, or null where it hasn't any
  function isle(q, x, z) {
    var dx = x - q.x, dz = z - q.z, d = hyp(dx, dz); if (d > q.r * 2.6 + 60) return -99; var a = Math.atan2(dz, dx), w = 0.80 + 0.42 * noise(cos(a) * 1.5 + q.x * 0.013 + 9, sin(a) * 1.5 + q.z * 0.017 + 9), t = 1 - d / (q.r * w), k = q.kind, n = noise(x * 0.055 + 31, z * 0.055 + 17), h;
    if (k === "teeth" || k === "rocks") {   // a scatter of stacks on a shoal
      var c = k === "teeth" ? 38 : 26, i = Math.floor(x / c), j = Math.floor(z / c), best = -99; for (var u = -1; u <= 1; u++) for (var v = -1; v <= 1; v++) { var hx = (i + u + 0.25 + 0.5 * hash(i + u, j + v + 91)) * c, hz = (j + v + 0.25 + 0.5 * hash(i + u + 57, j + v)) * c, g = hyp(hx - q.x, hz - q.z) / q.r; if (g > 0.95 || hash(i + u + 5, j + v + 5) < (k === "teeth" ? 0.42 : 0.3) || (k === "teeth" && Math.abs(hx - q.x - 10) < 26)) continue; var rr = c * (0.22 + 0.16 * hash(i + u + 3, j + v + 8)), e = 1 - hyp(x - hx, z - hz) / rr; best = Math.max(best, e > 0 ? q.h * (0.45 + 0.55 * hash(i + u, j + v)) * Math.pow(e, 0.55) - 0.4 : e * 9 - 0.4); }
      return Math.max(best, t > 0 ? -7 - 4 * (1 - t) : -11 + t * q.r * 0.22);
    }
    if (t < 0) return Math.max(-99, t * q.r * (k === "cay" || k === "hump" ? 0.085 : 0.2) - 0.05);
    if (k === "cay") h = 2.1 * ss(0, 0.22, t) + (q.h - 2) * ss(0.25, 0.85, t) * (0.5 + 0.7 * n);
    else if (k === "hump") { var ax = Math.abs(dx * 0.8 + dz * 0.6) / q.r; h = 1.8 * ss(0, 0.1, t) + q.h * ss(0.08, 0.62, t) * (1 - 0.4 * ax * ax) + n * 0.8 * ss(0.1, 0.4, t); }
    else if (k === "fire") { h = 2 * ss(0, 0.07, t) + (q.h - 2) * Math.pow(ss(0.05, 1.05, t), 1.25) * (0.92 + 0.16 * n); var cr = ss(0.80, 0.93, t); h -= cr * 26; }
    else if (k === "stone") h = 2 * ss(0, 0.09, t) + (q.h - 2) * (0.35 * ss(0.12, 0.30, t) + 0.65 * ss(0.42, 0.66, t)) + n * 0.7 * ss(0.1, 0.3, t);
    else if (k === "rock") h = 1.4 * ss(0, 0.08, t) + (q.h - 1.4) * ss(0.12, 0.55, t) + n * 1.2 * ss(0.08, 0.3, t) * (1 - ss(0.55, 0.7, t));
    else { h = 2.0 * ss(0, 0.12, t) + (q.h - 2) * ss(0.34, 0.95, t) * (0.7 + 0.5 * n); var bx = (x - q.x) / 40, bz = (z - (q.z - q.r * 0.86)) / 52, b = 1 - hyp(bx, bz); if (b > 0) h = Math.min(h, lerp(h, -4.5, ss(0, 0.35, b))); }   // the haven: a hill behind, a bay bitten out of the north side
    return h;
  }
  function sea(x, z) {   // the sea's floor away from everything
    var h = FLOOR + 5 * noise(x * 0.006, z * 0.006), m, d; for (var i = 0; i < MARKS.length; i++) { m = MARKS[i]; d = hyp(x - m.x, z - m.z) / m.r; if (d > 2.2) continue; if (m.id === "coral") h = lerp(h, -5.5 + 2.2 * noise(x * 0.09, z * 0.09), 1 - ss(0.7, 2, d)); else if (m.id === "bank") h = lerp(h, -3.6, 1 - ss(0.35, 1.8, d)); else if (m.kind === "eddy") h = d < 0.62 ? -30 : Math.max(h, lerp(-9, h, ss(0, 0.6, Math.abs(d - 1)))); }
    return h;
  }
  function height(x, z) {
    var h = sea(x, z), i, v; for (i = 3; i < ISLES.length; i++) { v = isle(ISLES[i], x, z); if (v > h) h = v; }
    v = hyp((x - 2240) * 1.5, z - 460); if (v < 34) h = Math.max(h, 0.5 - v * 0.03 - Math.max(0, v - 15) * 0.4 + 0.5 * noise(x * 0.3, z * 0.3));   // the reef the broken ship lies on
    if (land && z < 60) { v = land(x, z); if (v !== null) { var e = Math.min(ss(60, -40, z), ss(-40, 40, x), ss(2320, 2240, x)); h = Math.max(h, lerp(h, v, e)); if (e > 0.99) h = Math.max(v, h > -7 ? h : v); } }
    return h;
  }

  // ── the swell ── four long waves, one on another. Shoals take it down
  var WAVES = [[0.30, -0.954, 74, 0.42, 0], [-0.31, -0.951, 43, 0.28, 1.7], [0.82, -0.572, 25, 0.19, 4.1], [-0.88, -0.475, 14, 0.11, 2.6]];   // which way, how long, how much of it, where it starts
  WAVES.forEach(function (w) { w.k = 2 * PI / w[2]; w.om = Math.sqrt(9.81 * w.k) * 0.82; });
  function damp(h) { return clamp(-h / 9, 0.06, 1); }
  function chop(x, z, t, amp) { var y = 0; for (var i = 0; i < 4; i++) { var w = WAVES[i]; y += w[3] * sin((w[0] * x + w[1] * z) * w.k - w.om * t + w[4]); } return y * amp; }
  // the two breaks: where each one's waves roll (x, z), which way (dx, dz), how high, half as wide, and how far they run. Three waves at a time. game.js draws them from this same shape, so what's seen is what lifts her
  var BREAKS = [{ id: "bank", dx: 0, dz: -1, h: 7.0, w: 95, r: 40, side: 1 }, { id: "elimpoint", dx: 0.5524, dz: -0.8336, h: 3.3, w: 80, r: 30, side: 1 }], ROLL = 21; BREAKS.forEach(function (b) { var m = MARKS.filter(function (q) { return q.id === b.id; })[0], d = b.w + 42; b.x = m.x + (b.id === "bank" ? 1 : -b.dz) * d; b.z = m.z + (b.id === "bank" ? 0 : b.dx) * d; });
  function pulse(s) { return Math.exp(-s * s * (s > 0 ? 1.35 : 0.75)); }
  function rise(x, z, t) { var y = 0, i, k, b, a, d, u, p, h, run, zz, pr, le; for (i = 0; i < 2; i++) { b = BREAKS[i]; a = x - b.x; d = z - b.z; if (a > 260 || a < -260 || d > 260 || d < -260) continue; u = (a * b.dz - d * b.dx) / b.w; d = a * b.dx + d * b.dz; if (u <= -1 || u >= 1) continue; for (k = 0; k < 3; k++) { p = t / ROLL + k / 3; p -= Math.floor(p); h = b.h * ss(0.02, 0.42, p) * (1 - ss(0.80, 0.98, p)) * Math.pow(1 - u * u, 0.7); if (h < 0.02) continue; h *= lerp(1, 0.42, (p > 0.40 ? ss(0, 0.10, (p - 0.40) * 2.6 - Math.abs(-u - 0.08)) : 0) * ss(0.42, 0.75, p)); run = lerp(-b.r * 2.2, b.r * 1.6, p); if (Math.abs(d - run) > b.r) continue; le = 0; for (var n = 0; n < 3; n++) { zz = (d - run - le) / (b.r * 0.62); pr = pulse(zz * 3 + 0.25); le = h * pr * pr * 0.30; } y = Math.max(y, h * pr); } } return y; }
  function swell(x, z, t, amp) { return chop(x, z, t, amp) + rise(x, z, t); }

  // ── the sky and the wind ── a day lasts ten minutes; the weather turns over by itself, and never for the worse for long
  var DAY = 600, WEATHER = { calm: { amp: 0.45, wind: 0.62, cloud: 0.15, fog: 0, name: "Light airs" }, fair: { amp: 0.85, wind: 0.85, cloud: 0.34, fog: 0, name: "Fair wind" }, fresh: { amp: 1.35, wind: 1.08, cloud: 0.5, fog: 0, name: "Fresh breeze" }, mist: { amp: 0.4, wind: 0.62, cloud: 0.6, fog: 1, name: "Sea mist" }, storm: { amp: 2.5, wind: 1.3, cloud: 1, fog: 0.3, name: "A blow" } };
  function Sky() { this.hour = 9; this.kind = "fair"; this.left = 120; this.amp = 0.85; this.wind = 0.85; this.cloud = 0.34; this.fog = 0; this.dir = 0.5; this.to = 0.5; this.t = 0; this.held = false; }
  Sky.prototype.tick = function (dt) {
    this.t += dt; this.hour = (this.hour + dt * 24 / DAY) % 24; this.left -= dt;
    if (this.left <= 0 && !this.held) { var r = rnd(), h = this.hour, was = this.kind; this.kind = was === "storm" ? "fair" : h > 4.5 && h < 8 && r < 0.4 ? "mist" : r < 0.25 ? "calm" : r < 0.62 ? "fair" : r < 0.9 ? "fresh" : "storm"; this.left = this.kind === "storm" ? 80 : this.kind === "mist" ? 75 : 110 + rnd() * 90; this.to = wrap(this.to + (rnd() - 0.5) * 1.6); }
    var w = WEATHER[this.kind], k = 1 - Math.exp(-dt / 9); this.amp += (w.amp - this.amp) * k; this.wind += (w.wind - this.wind) * k; this.cloud += (w.cloud - this.cloud) * k; this.fog += (w.fog - this.fog) * k; this.dir = wrap(this.dir + wrap(this.to - this.dir) * (1 - Math.exp(-dt / 14)));   // dir: the way it blows toward
  };

  // ── the gusts ── cat's-paws crossing the water, where the wind comes down hardest. Sail into one and she leaps
  function Gusts() { this.l = [{ s: 0 }, { s: 0 }, { s: 0 }]; this.next = 3; }
  Gusts.prototype.tick = function (dt, B, sky) {
    var i, g; for (i = 0; i < 3; i++) { g = this.l[i]; if (!g.on) continue; g.t -= dt; g.x += sin(sky.dir) * 5 * dt; g.z += cos(sky.dir) * 5 * dt; g.s += ((g.t > 0 ? 1 : 0) - g.s) * Math.min(1, dt * 1.2); if ((g.t < -4) || hyp(g.x - B.x, g.z - B.z) > 420) { g.on = false; g.s = 0; } }
    this.next -= dt; if (this.next < 0) { this.next = 6 + rnd() * 7; for (i = 0; i < 3; i++) if (!this.l[i].on) { var a = B.yaw + (rnd() - 0.5) * 1.3, d = 90 + rnd() * 110; g = this.l[i]; g.x = B.x + sin(a) * d; g.z = B.z + cos(a) * d; if (height(g.x, g.z) > -3) break; g.r = 22 + rnd() * 14; g.t = 26; g.s = 0; g.on = true; break; } }
    for (i = 0; i < 3; i++) { g = this.l[i]; if (g.on && g.s > 0.35 && hyp(g.x - B.x, g.z - B.z) < g.r) return i; } return -1;
  };

  // ── the ship ──
  var LEN = 5.2, BEAM = 1.55, DRAFT = 1.1;
  function Boat(x, z, yaw) { this.x = x; this.z = z; this.y = 0; this.yaw = yaw || 0; this.v = 0; this.side = 0; this.r = 0; this.sail = 0; this.pitch = 0; this.roll = 0; this.vy = 0; this.vp = 0; this.vr = 0; this.heel = 0; this.helm = 0; this.boost = 0; this.surf = 0; this.touch = 0; this.anchor = false; this.gone = 0; this.edge = 0; this.point = 1; this.S = stats(START); }
  // how well she goes on this heading: c is 1 straight before the wind, 0 with it on the beam, -1 dead into it. It never stops her
  function point(c, close) { return c >= 0 ? lerp(1.12, 1.0, c) : lerp(1.12, 0.66 + (close || 0), Math.pow(-c, 1.4)); }
  // hands: { helm: -1..1 (right is +), sail: -1..1 (more canvas, less), hold: keep her as she goes }
  Boat.prototype.tick = function (dt, I, sky, gusts) {
    var S = this.S, t = sky.t, amp = sky.amp, helm = clamp(I.helm || 0, -1, 1); this.helm += (helm - this.helm) * Math.min(1, dt * 5); this.ev = null;
    if (I.sail) { this.sail = clamp(this.sail + I.sail * dt * 0.75, 0, 1); if (this.sail > 0.02 && I.sail > 0) this.anchor = false; } if (this.anchor) this.sail = Math.max(0, this.sail - dt * 0.8);
    var c = cos(wrap(this.yaw - sky.dir)), sd = sin(wrap(sky.dir - this.yaw)); this.point = point(c, S.close);
    var in9 = gusts ? gusts.tick(dt, this, sky) : -1; if (in9 >= 0 && this.sail > 0.3) { if (this.boost <= 0) this.ev = "gust"; this.boost = Math.min(5, this.boost + dt * 5); } this.boost = Math.max(0, this.boost - dt);
    var bo = Math.min(1, this.boost / 1.2), want = this.sail * S.top * this.point * (0.55 + 0.45 * sky.wind) * (1 + 0.42 * bo); if (this.sail < 0.03 && !this.anchor) want = I.sail < 0 ? -1.4 : Math.abs(helm) > 0.2 ? 1.1 : 0;   // no canvas: the oars
    this.v += (want - this.v) * (1 - Math.exp(-dt / (want > this.v ? 3.6 / S.pick / (1 + bo) : this.anchor ? 1.6 : 4.5)));
    // down the face of a swell she runs, up the back of it she labours
    var fx = sin(this.yaw), fz = cos(this.yaw), hb = height(this.x, this.z), k = damp(hb), A = amp * k, qb = rise(this.x + fx * LEN, this.z + fz * LEN, t), qs = rise(this.x - fx * LEN, this.z - fz * LEN, t), yb = chop(this.x + fx * LEN, this.z + fz * LEN, t, A), ys = chop(this.x - fx * LEN, this.z - fz * LEN, t, A), slope = (yb - ys) / (2 * LEN), before = this.v; if (this.sail > 0.1) this.v -= (slope + clamp((qb - qs) / (2 * LEN), -0.35, 0.35) * 0.8) * 7.5 * dt * (this.v > S.top * 1.5 && slope < 0 ? 0 : 1); this.surf += ((slope < -0.045 && this.v > 5 ? 1 : 0) - this.surf) * Math.min(1, dt * 2);
    // the helm bites better with way on her, and she can always be turned
    var bite = 0.42 + 0.58 * ss(0.5, 6, Math.abs(this.v)), wr = -this.helm * S.turn * bite * (this.anchor ? 0.15 : 1); this.r += (wr - this.r) * (1 - Math.exp(-dt * 2.0)); this.yaw = wrap(this.yaw + this.r * dt);
    var lee = -this.r * this.v * 0.45 + sd * this.sail * 0.35 * sky.wind; this.side += (lee - this.side) * (1 - Math.exp(-dt * 1.3)); if (this.anchor) this.side *= 1 - Math.min(1, dt * 2);
    var rx = fz, rz = -fx; this.x += (fx * this.v + rx * this.side) * dt; this.z += (fz * this.v + rz * this.side) * dt; this.gone += Math.abs(this.v) * dt;   // (rx, rz): off her left hand, as three.js has +x
    // the shallows: she slides off, unhurt
    var hit = false, P = [[LEN, 0], [LEN * 0.4, BEAM], [LEN * 0.4, -BEAM], [-LEN * 0.8, 0]], i, e = 1.5; for (i = 0; i < 4; i++) { var px = this.x + fx * P[i][0] + rx * P[i][1], pz = this.z + fz * P[i][0] + rz * P[i][1], g = height(px, pz); if (g > -DRAFT) { var gx = height(px + e, pz) - height(px - e, pz), gz = height(px, pz + e) - height(px, pz - e), l = hyp(gx, gz) || 1, push = Math.min(1.2, 0.15 + (g + DRAFT) * 0.3); this.x -= gx / l * push * Math.min(1, dt * 9); this.z -= gz / l * push * Math.min(1, dt * 9); hit = true; if (i === 0) { var tn = fx * -gz / l + fz * gx / l, turn = (tn >= 0 ? 1 : -1), ax = -gz / l * turn, az = gx / l * turn; this.yaw = wrap(this.yaw + clamp(wrap(Math.atan2(ax, az) - this.yaw), -1, 1) * Math.min(1, dt * 1.1)); } } }
    if (hit) { if (this.touch <= 0 && this.v > 2) this.ev = "touch"; this.touch = 1.5; this.v -= this.v * Math.min(1, dt * 1.6); } else this.touch = Math.max(0, this.touch - dt);
    // the edge of the chart: the current brings her round
    var m = 90, ex = this.x < BOX.x0 + m ? 1 : this.x > BOX.x1 - m ? -1 : 0, ez = this.z > BOX.z1 - m ? -1 : 0; this.edge = ex || ez ? 1 : 0; if (this.edge) { this.yaw = wrap(this.yaw + clamp(wrap(Math.atan2(ex, ez) - this.yaw), -1, 1) * dt * 0.9); this.x = clamp(this.x, BOX.x0 + 20, BOX.x1 - 20); this.z = Math.min(this.z, BOX.z1 - 20); }
    // how she sits: heavy, a little behind the water, leaning from the wind and out of her turns
    var yl = chop(this.x + rx * BEAM, this.z + rz * BEAM, t, A), yr = chop(this.x - rx * BEAM, this.z - rz * BEAM, t, A), ql = rise(this.x + rx * BEAM * 1.3, this.z + rz * BEAM * 1.3, t), qr = rise(this.x - rx * BEAM * 1.3, this.z - rz * BEAM * 1.3, t), qm = rise(this.x, this.z, t), qa = (qb + qs + ql + qr + qm) / 5, qt = Math.max(qb, qs, ql, qr, qm), big = qt > 0.15 ? 1 : 0, y0 = (yb + ys + yl + yr) / 4, cut = lerp(1, 0.42, ss(5, 14, Math.abs(this.v))) * (S.steady || 1), hw = sd * this.sail * sky.wind * 0.17 * (1 + 0.5 * bo) - this.r * this.v * 0.035; this.heel += (hw - this.heel) * (1 - Math.exp(-dt * 1.5));   // heel: + is over to her right... the sail side away from the wind
    this.cut = (this.cut === undefined ? cut : this.cut + (cut - this.cut) * Math.min(1, dt * 0.8)); y0 *= lerp(1, this.cut, 0.75); y0 += lerp(qa, qt, 0.78); this.vy += ((y0 - this.y) * (big ? 60 : 15) - this.vy * (big ? 12 : 5.2)) * dt; this.y += this.vy * dt; var pt = Math.atan(slope) * 0.95 * this.cut + clamp(Math.atan((qb - qs) / (2 * LEN)) * 1.12, -0.6, 0.6) + Math.min(0.05, this.v * 0.0035) + bo * 0.02, rt = Math.atan((yl - yr) / (2 * BEAM)) * 0.6 * lerp(1, this.cut, 0.6) + clamp(Math.atan((ql - qr) / (2.6 * BEAM)) * 0.7, -0.42, 0.42); this.vp += ((pt - this.pitch) * 13 - this.vp * 5) * dt; this.pitch += this.vp * dt; this.vr += ((rt - this.roll) * 11 - this.vr * 3.6) * dt; this.roll += this.vr * dt;
    return this.ev;
  };
  // on her own, while he's off the wheel: she holds her heading, and stands away from anything shallow
  Boat.prototype.keep = function (dt, sky, gusts, way) { var f = 0, i, a, w = way === undefined ? this.yaw : way; for (i = 1; i <= 5; i++) { a = this.yaw; if (height(this.x + sin(a) * i * 14, this.z + cos(a) * i * 14) > -2.2) { var l = 0, r = 0, j; for (j = 1; j <= 5; j++) { l += height(this.x + sin(a + 0.6) * j * 13, this.z + cos(a + 0.6) * j * 13) > -2.2 ? 1 : 0; r += height(this.x + sin(a - 0.6) * j * 13, this.z + cos(a - 0.6) * j * 13) > -2.2 ? 1 : 0; } f = l < r ? -1 : 1; break; } } if (!f && way !== undefined) f = clamp(-wrap(w - this.yaw) * 2, -1, 1); return this.tick(dt, { helm: f, sail: 0 }, sky, gusts); };

  // ── the fishing ── kg: how small, how big; gold a kilo; how hard it fights; where it lives; how common
  var FISH = [
    { id: "perch", name: "Sea Perch", kg: [0.3, 1.4], gold: 5, fight: 0.10, w: 30, at: ["shore", "sea"], col: [0x8a9a5a, 0xe8dca8] },
    { id: "bass", name: "Sea Bass", kg: [0.8, 5], gold: 6, fight: 0.24, w: 26, at: ["shore", "sea"], col: [0x7a8ea0, 0xeef2ee] },
    { id: "mackerel", name: "Mackerel", kg: [0.4, 1.8], gold: 7, fight: 0.30, w: 24, at: ["sea", "deep"], col: [0x2e6a8e, 0xe4eef0] },
    { id: "parrot", name: "Parrotfish", kg: [1, 6], gold: 9, fight: 0.28, w: 22, at: ["reef"], col: [0x2aa89a, 0xf08a6a] },
    { id: "snapper", name: "Red Snapper", kg: [1.5, 9], gold: 9, fight: 0.42, w: 20, at: ["reef", "shore"], col: [0xc84a3a, 0xf4c4b0] },
    { id: "kingfish", name: "Kingfish", kg: [4, 22], gold: 8, fight: 0.58, w: 14, at: ["sea", "deep"], col: [0x4a6a8a, 0xf0e0a0] },
    { id: "tuna", name: "Bluefin Tuna", kg: [20, 160], gold: 3.2, fight: 0.76, w: 9, at: ["deep"], col: [0x1e3a6a, 0xd8e2ea] },
    { id: "lantern", name: "Lanternfish", kg: [0.2, 0.9], gold: 60, fight: 0.2, w: 16, at: ["deep", "sea"], night: 1, col: [0x2a2a4a, 0x8af0e0] },
    { id: "marlin", name: "Marlin", kg: [60, 320], gold: 2.4, fight: 0.94, w: 3.5, at: ["deep"], col: [0x22407a, 0xb8c8d8] }
  ], FBY = {}; FISH.forEach(function (f) { FBY[f.id] = f; });
  function water(x, z) { var h = height(x, z), m = MARKS[0]; return hyp(x - m.x, z - m.z) < m.r * 1.5 ? "reef" : h > -9 ? "shore" : z > 950 ? "deep" : "sea"; }
  function pick(where, night, shoal) { var l = FISH.filter(function (f) { return f.at.indexOf(where) >= 0 && (!f.night || night); }), s = 0, w = function (f) { return shoal && f.w < 15 ? f.w * 2.2 : f.w; }; l.forEach(function (f) { s += w(f); }); var r = rnd() * s; for (var i = 0; i < l.length; i++) { r -= w(l[i]); if (r <= 0) return l[i]; } return l[0]; }
  // one line in the water. wait → bite (strike in time) → reel (hold to wind, let go when it runs) → landed or lost
  function Line(where, night, shoal) { this.f = pick(where, night, shoal); var k = Math.pow(rnd(), 1.8); this.kg = Math.round(lerp(this.f.kg[0], this.f.kg[1], k) * 10) / 10; this.big = k; this.ph = "wait"; this.t = (shoal ? 1.5 : 2.5) + rnd() * (shoal ? 3 : 6); this.nib = 0; this.out = 11 + rnd() * 5 + this.f.fight * 8; this.full = this.out; this.pull = 0.3; this.run = 0; this.next = 1.6; this.slack = 0; this.over = 0; }
  Line.prototype.tick = function (dt, hold, tapped) {
    this.ev = null; if (this.ph === "wait") { this.t -= dt; if (this.nib > 0) this.nib -= dt; else if (this.t < 2.2 && this.t > 0.6 && rnd() < dt * 0.9) { this.nib = 0.3; this.ev = "nibble"; } if (tapped && this.t < 2.2 && this.nib > 0) { this.ph = "lost"; this.why = "Too soon. It only nibbled."; } if (this.t <= 0) { this.ph = "bite"; this.t = 1.7; this.ev = "bite"; } return this.ev; }
    if (this.ph === "bite") { this.t -= dt; if (tapped || hold) { this.ph = "reel"; this.ev = "hooked"; } else if (this.t <= 0) { this.ph = "lost"; this.why = "It took the bait and went."; } return this.ev; }
    if (this.ph !== "reel") return null; this.tired = (this.tired || 0) + dt; var F = this.f.fight * (0.8 + 0.35 * this.big) * Math.max(0.42, 1 - this.tired / 48);   // it tires
    this.next -= dt; if (this.run > 0) this.run -= dt; else if (this.next <= 0) { this.run = 0.7 + F * 1.5 * rnd() + 0.3; this.next = this.run + 1.5 + rnd() * 2.4 * (1.2 - F); this.ev = "run"; }
    var r = this.run > 0; this.pull = clamp(this.pull + (hold ? (r ? 0.10 + 0.95 * F : 0.03 + 0.22 * F) : (r ? -0.20 : -0.55)) * dt, 0, 1.05);
    if (hold) this.out -= (r ? 0.5 : 3.1 - 1.5 * F) * dt; else this.out = Math.min(this.full + 8, this.out + (r ? 0.8 + 2.6 * F : 0.1) * dt);
    if (this.pull >= 1) { this.over += dt; if (this.over > 0.45) { this.ph = "lost"; this.why = "The line parted. Let go when it runs."; } } else this.over = 0; if (this.pull <= 0.02) { this.slack += dt; if (this.slack > 3) { this.ph = "lost"; this.why = "The line went slack and it slipped the hook."; } } else this.slack = 0;
    if (this.out <= 0) { this.ph = "landed"; this.ev = "landed"; } return this.ev;
  };
  function worth(id, kg) { return Math.max(1, Math.round(FBY[id].gold * kg * 0.55)); }

  root.SAIL = { BREAKS: BREAKS, ROLL: ROLL, rise: rise, chop: chop, BODIES: BODIES, BODY: BODY, WORDS: WORDS, SLOTS: SLOTS, PARTS: PARTS, BY: BY, START: START, stats: stats, BOX: BOX, FLOOR: FLOOR, ISLES: ISLES, MARKS: MARKS, HARBOURS: HARBOURS, setLand: setLand, height: height, isle: isle, WAVES: WAVES, damp: damp, swell: swell, DAY: DAY, WEATHER: WEATHER, Sky: Sky, Gusts: Gusts, Boat: Boat, point: point, FISH: FISH, FBY: FBY, water: water, Line: Line, worth: worth, LEN: LEN, BEAM: BEAM, clamp: clamp, lerp: lerp, ss: ss, wrap: wrap, hyp: hyp, noise: noise, hash: hash, rnd: rnd, seed: setSeed };
})(typeof window !== "undefined" ? window : globalThis);
