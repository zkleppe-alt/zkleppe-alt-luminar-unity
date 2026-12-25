// The Homestead: the rules alone (no drawing). To be kept in step with Assets/Luminar/Scripts/LuminarHomesteadRules.cs.
// The hidden meadow of Unity's world (Tools/world/villages/homestead.py), measured the same: metres from its middle, x east,
// z north. Old trees all round it, one gate in the south-west, Aldric's bluff and falls to the north, a rill from his pool to
// the pond. Everything else is yours to place, turn, move and put away again.
//   FIELDS   sow, water, gather. A dry field still grows, slowly.
//   HOMES    hens, sheep, cows, bees and doves come with their houses, and give something each morning.
//   NEIGHBOURS  where you put things matters: a well waters the fields near it; a scarecrow saves the crows' share; bees near
//            blossom make more honey and set more fruit; a mill near your grain makes it worth more.
//   COMFORT  every different thing you place makes the place more a home, and opens more to place.
(function (root) {
  "use strict";
  var DAY = 480, RING = 74, BULGE = 18, EDGE = 8, GATE = [-52.3, -52.3], LANE = [[-52.3, -52.3], [-36.5, -34.2], [-20.5, -18.2], [-6.8, -4.5]],
    POOL = { x: 0, z: 59.3, rx: 11.4, rz: 6.8 }, POND = { x: 36.5, z: -27.4, rx: 13.7, rz: 9.1 }, RILL = [[8, 54.5], [15, 42], [20, 27], [21, 11], [26, -5], [31, -19]], BLUFF = 65, FALLS = { x: 0, z: 67.5 };
  function clamp(v, a, b) { return v < a ? a : v > b ? b : v; } function hyp(x, z) { return Math.sqrt(x * x + z * z); }
  function ringR(x, z) { var r = hyp(x, z), c = r < 0.01 ? 0 : Math.max(0, z / r); return RING + BULGE * c * c * c; }
  function seg(x, z, P) { var b = 1e9; for (var i = 0; i < P.length - 1; i++) { var ax = P[i][0], az = P[i][1], vx = P[i + 1][0] - ax, vz = P[i + 1][1] - az, t = clamp(((x - ax) * vx + (z - az) * vz) / (vx * vx + vz * vz), 0, 1); b = Math.min(b, hyp(x - ax - vx * t, z - az - vz * t)); } return b; }
  function pool(p, x, z, m) { var a = (x - p.x) / (p.rx + m), b = (z - p.z) / (p.rz + m); return a * a + b * b < 1; }

  // what can be placed: w along its front, d deep, metres. rank: how much of a home it has to be first. solid: you walk round it
  var CATS = ["Buildings", "Farm", "Animals", "Garden", "Paths", "Keepsakes"];
  var K = {}; function add(cat, id, name, w, d, cost, rank, note, o) { K[id] = Object.assign({ id: id, cat: cat, name: name, w: w, d: d, cost: cost, rank: rank, note: note || "", solid: true, most: 0 }, o || {}); }
  add(0, "cottage", "The family cottage", 9, 7, 0, 0, "Whitewash, thatch, and a light in the window.", { most: 1, home: 1 });
  add(0, "farmhouse", "The farmhouse", 12, 9, 600, 2, "Two floors and a porch. Room for everyone.", { most: 1, home: 1 });
  add(0, "manor", "The old manor", 16, 11, 2200, 4, "Stone below, timber above, and a balcony over the fields.", { most: 1, home: 1 });
  add(0, "barn", "The barn", 10, 8, 180, 0, "Big red doors. Your harvest sells for a tenth more.", { most: 2 });
  add(0, "stand", "Farm stand", 3, 2, 40, 0, "Sell what you've grown.", { most: 2 });
  add(0, "mill", "Windmill", 6, 6, 420, 2, "Wheat and barley gathered within 30 m are worth half as much again.", { most: 2, near: 30 });
  add(0, "stable", "Stable", 9, 6, 260, 1, "Your white charger lives here.", { most: 1 });
  add(0, "smithy", "Smithy", 8, 6, 300, 1, "Walk in and forge your own weapons. A straw man stands ready.", { most: 1 }); add(0, "chapel", "Little chapel", 6, 9, 500, 3, "One bell, six pews, and a door that's never locked.", { most: 1 });
  add(0, "glasshouse", "Glasshouse", 6, 4, 380, 3, "Everything in the fields within 15 m grows a quarter faster.", { near: 15 });
  add(1, "field", "Field", 5, 5, 15, 0, "Sow it, water it, gather it.", { solid: false, field: 1 });
  add(1, "well", "Well", 2, 2, 60, 0, "Waters every field within 14 m.", { near: 14 }); add(1, "scarecrow", "Scarecrow", 1, 1, 20, 0, "Fields within 14 m give one more. No share for the crows.", { near: 14 });
  add(1, "apple", "Apple tree", 3, 3, 30, 0, "Apples every morning, once it's grown.", { fruit: "apple", grow: 2, many: 3 }); add(1, "pear", "Pear tree", 3, 3, 45, 1, "Slower than the apples, and sweeter.", { fruit: "pear", grow: 3, many: 3 }); add(1, "vine", "Vine row", 5, 1, 35, 1, "Grapes, once it's climbed its wires.", { fruit: "grape", grow: 2, many: 4 });
  add(1, "haycart", "Hay cart", 3, 2, 25, 0); add(1, "stook", "Wheat stooks", 2, 2, 10, 0); add(1, "trough", "Trough", 2, 1, 15, 0); add(1, "barrels", "Barrels", 2, 1, 15, 0);
  add(2, "coop", "Henhouse", 3, 3, 70, 0, "Four hens. Eggs every morning.", { beast: "hen", herd: 4, gives: "egg", every: 1, many: 4 }); add(2, "fold", "Sheepfold", 5, 4, 120, 1, "Three sheep. Wool every other day.", { beast: "sheep", herd: 3, gives: "wool", every: 2, many: 3 });
  add(2, "byre", "Cow byre", 6, 5, 200, 1, "Two cows. Milk every morning.", { beast: "cow", herd: 2, gives: "milk", every: 1, many: 2 }); add(2, "hive", "Beehive", 1, 1, 55, 1, "Honey every other day; twice as much with blossom within 14 m.", { gives: "honey", every: 2, many: 1, near: 14 });
  add(2, "dovecote", "Dovecote", 2, 2, 90, 2, "White doves, morning and evening.", { beast: "dove", herd: 5 }); add(2, "kennel", "Dog kennel", 2, 2, 60, 1, "He'll be glad you're home.", { most: 1, beast: "dog", herd: 1 });
  add(3, "flowers", "Flowerbed", 2, 1, 8, 0, "Bees like it.", { solid: false, bloom: 1 }); add(3, "lavender", "Lavender", 2, 1, 10, 0, "Bees love it.", { solid: false, bloom: 1 }); add(3, "roses", "Rose arch", 3, 1, 35, 1, "Walk through it.", { solid: false, bloom: 1 });
  add(3, "oak", "Young oak", 3, 3, 20, 0); add(3, "birch", "Birch", 2, 2, 20, 0); add(3, "willow", "Willow", 4, 4, 60, 2, "It likes to lean over water."); add(3, "bench", "Bench", 2, 1, 12, 0, "Sit a while.", { sit: 1 }); add(3, "swing", "Tree swing", 4, 3, 70, 1, "Somebody has to push."); add(3, "fire", "Fire circle", 3, 3, 30, 0, "Stories get told here.", { sit: 1 });
  add(3, "lamp", "Lamp post", 1, 1, 18, 0, "Lit at dusk."); add(3, "fountain", "Stone fountain", 4, 4, 160, 2); add(3, "pergola", "Vine pergola", 5, 4, 120, 2, "Supper outside, all summer.", { sit: 1, solid: false }); add(3, "table", "Long table", 4, 2, 45, 1, "Ten can sit at it."); add(3, "pumpkins", "Pumpkin patch", 2, 2, 12, 0);
  add(4, "dirt", "Dirt path", 2, 2, 1, 0, "", { path: 1, solid: false }); add(4, "stone", "Stone path", 2, 2, 3, 0, "", { path: 1, solid: false }); add(4, "fence", "Fence", 2, 0.5, 3, 0); add(4, "gate", "Fence gate", 2, 0.5, 6, 0, "Open, always.", { solid: false }); add(4, "wall", "Dry-stone wall", 2, 0.5, 5, 0); add(4, "hedge", "Hedge", 2, 1, 5, 0);
  add(4, "bridge", "Footbridge", 3, 4, 40, 0, "Goes over the rill.", { solid: false, over: 1 }); add(4, "steps", "Stepping stones", 2, 4, 10, 0, "Goes over the rill.", { solid: false, over: 1 }); add(4, "lantern", "Path lantern", 0.5, 0.5, 8, 0, "Lit at dusk.");
  add(5, "banner", "Kingdom banner", 1, 1, 25, 0); add(5, "angel", "Angel statue", 2, 2, 140, 2); add(5, "sundial", "Sundial", 1, 1, 40, 1); add(5, "scripture", "Scripture stone", 1, 1, 30, 0, "“As for me and my house, we will serve the LORD.” Joshua 24:15");
  add(5, "woodsword", "Father's wooden sword", 1, 1, 0, 0, "From his cave behind the falls.", { most: 1, need: "cave" }); add(5, "cup0", "The Townsman's Cup", 1, 1, 0, 0, "Win it at the Grand Tournament.", { most: 1, need: "cup0" }); add(5, "cup1", "The Knights' Cup", 1, 1, 0, 0, "Win it at the Grand Tournament.", { most: 1, need: "cup1" }); add(5, "cup2", "The King's Cup", 1, 1, 0, 0, "Win it at the Grand Tournament.", { most: 1, need: "cup2" });
  // crops: days to ripen (watered), how many a field gives, what each fetches, what the seed costs
  var CROPS = { wheat: { name: "Wheat", days: 0.8, many: 6, seed: 4, grain: 1, col: "#e0b848", verse: "“Except a corn of wheat fall into the ground and die, it abideth alone.” John 12:24" }, barley: { name: "Barley", days: 0.55, many: 5, seed: 3, grain: 1, col: "#cdb469", verse: "“There is a lad here, which hath five barley loaves.” John 6:9" }, mustard: { name: "Mustard", days: 0.35, many: 4, seed: 2, col: "#ecd21e", verse: "“The least of all seeds: but when it is grown, it is the greatest among herbs.” Matthew 13:32" }, flax: { name: "Flax", days: 1.0, many: 5, seed: 6, col: "#7a98e0", verse: "“She seeketh wool, and flax, and worketh willingly with her hands.” Proverbs 31:13" }, carrot: { name: "Carrots", days: 0.7, many: 6, seed: 5, col: "#e87a28", verse: "“And God said, Behold, I have given you every herb bearing seed.” Genesis 1:29" }, pumpkin: { name: "Pumpkins", days: 1.6, many: 3, seed: 10, col: "#e07818", verse: "“To every thing there is a season.” Ecclesiastes 3:1" } };
  var ORDER = ["wheat", "barley", "mustard", "flax", "carrot", "pumpkin"], PRICE = { wheat: 3, barley: 3, mustard: 3, flax: 5, carrot: 4, pumpkin: 15, apple: 3, pear: 4, grape: 4, egg: 3, wool: 9, milk: 7, honey: 14, fish: 6 }, NAME = { wheat: "Wheat", barley: "Barley", mustard: "Mustard", flax: "Flax", carrot: "Carrots", pumpkin: "Pumpkins", apple: "Apples", pear: "Pears", grape: "Grapes", egg: "Eggs", wool: "Wool", milk: "Milk", honey: "Honey", fish: "Fish" };
  var RANKS = [[0, "A clearing in the woods"], [8, "A smallholding"], [18, "A farm"], [30, "The Homestead"], [44, "A little Eden"]];
  // Father's list: one thing after another, till you don't need one
  var GOALS = [["sow", "Sow a field", 30, function (F) { return F.S.did.sow > 0; }], ["water", "Water it", 20, function (F) { return F.S.did.water > 0; }], ["gather", "Gather your first harvest", 40, function (F) { return F.S.did.gather > 0; }], ["stand", "Put up a farm stand, and sell something", 60, function (F) { return F.S.did.sell > 0; }], ["hens", "Give some hens a home", 50, function (F) { return F.count("coop") > 0; }], ["cave", "Find what your father left behind the falls", 60, function (F) { return !!F.S.did.cave; }], ["path", "Lay ten pieces of path", 40, function (F) { return F.count("dirt") + F.count("stone") >= 10; }], ["orchard", "Plant an orchard: five fruit trees", 80, function (F) { return F.count("apple") + F.count("pear") >= 5; }], ["bees", "Keep bees, with blossom near them", 80, function (F) { return F.S.items.some(function (i) { return i.k === "hive" && F.blossom(i); }); }], ["house", "Raise the farmhouse", 150, function (F) { return F.count("farmhouse") + F.count("manor") > 0; }], ["supper", "Sit down to supper with your family", 60, function (F) { return F.S.did.sup > 0; }], ["rest", "Sit somewhere, and do nothing", 50, function (F) { return F.S.did.sit > 0; }], ["eden", "Make it a little Eden", 300, function (F) { return F.rank() >= 4; }]];

  function fresh() { return { v: 1, gold: 260, clock: DAY * 0.32, day: 1, n: 3, dream: false, items: [{ i: 1, k: "cottage", x: -8, z: 10, r: 0 }, { i: 2, k: "field", x: 7, z: -9, r: 0, c: "", g: 0, w: 0 }], bag: {}, goals: {}, did: { sow: 0, water: 0, gather: 0, sell: 0, sit: 0 }, rain: 0, has: {} }; }
  function Farm(S, rnd) { this.S = S || fresh(); this.r = rnd || Math.random; this.log = []; }
  Farm.prototype = {
    say: function (e, o) { o = o || {}; o.e = e; this.log.push(o); },
    size: function (k, r) { var q = K[k]; return r % 2 ? [q.d, q.w] : [q.w, q.d]; }, count: function (k) { var n = 0; this.S.items.forEach(function (i) { if (i.k === k) n++; }); return n; }, get: function (id) { return this.S.items.filter(function (i) { return i.i === id; })[0]; },
    kinds: function () { var o = {}; this.S.items.forEach(function (i) { o[i.k] = 1; }); return Object.keys(o).length; },
    comfort: function () { var t = 0, o = {}; this.S.items.forEach(function (i) { o[i.k] = (o[i.k] || 0) + 1; }); Object.keys(o).forEach(function (k) { t += K[k].home ? { cottage: 1, farmhouse: 3, manor: 6 }[k] : 1; if (o[k] >= 4) t += 0.5; }); return t; },
    rank: function () { var c = this.comfort(), r = 0; RANKS.forEach(function (q, i) { if (c >= q[0]) r = i; }); return r; },
    open: function (k) { var q = K[k]; if (q.need) return !!this.S.has[q.need]; return this.S.dream || q.rank <= Math.max(this.rank(), this.S.top || 0); }, cost: function (k) { return this.S.dream ? 0 : K[k].cost; },
    // can it stand there? null, or why not. but: the piece being moved
    why: function (k, x, z, r, but) {
      var q = K[k], s = this.size(k, r), hw = s[0] / 2, hd = s[1] / 2, i, a, b, c = [[0, 0], [-hw, -hd], [hw, -hd], [-hw, hd], [hw, hd], [0, -hd], [0, hd], [-hw, 0], [hw, 0]], wet = 0;
      for (i = 0; i < c.length; i++) { a = x + c[i][0]; b = z + c[i][1]; if (hyp(a, b) > ringR(a, b) - EDGE) return "Too near the old trees"; if (b > BLUFF) return "The bluff's in the way"; if (pool(POOL, a, b, 0.6) || pool(POND, a, b, 0.6)) return "That's water"; if (seg(a, b, RILL) < 0.9) wet++; if (!q.path && q.solid && seg(a, b, LANE) < 1.5) return "Keep the lane clear"; }
      if (q.over) { if (seg(x, z, RILL) > 0.8) return "It goes over the rill"; } else if (wet && !q.path) return "The rill runs there"; else if (wet) return "Use a footbridge there";
      for (i = 0; i < this.S.items.length; i++) { var o = this.S.items[i]; if (but && o.i === but.i) continue; var p = K[o.k]; if (!!p.path !== !!q.path) { if (q.path ? !p.solid && !p.field : !q.solid && !q.field) continue; } s = this.size(o.k, o.r); if (Math.abs(o.x - x) < hw + s[0] / 2 - 0.05 && Math.abs(o.z - z) < hd + s[1] / 2 - 0.05) return "Something's there already"; }
      return null; },
    place: function (k, x, z, r) { var q = K[k], o; if (!this.open(k) || this.why(k, x, z, r) || this.S.gold < this.cost(k) || (q.most && this.count(k) >= q.most)) return null; this.S.gold -= this.cost(k); o = { i: this.S.n++, k: k, x: x, z: z, r: r }; if (q.field) { o.c = ""; o.g = 0; o.w = 0; } if (q.fruit) { o.g = 0; o.n = 0; } if (q.gives) { o.n = 0; o.d = this.S.day; } this.S.items.push(o); this.grown(); return o; },
    move: function (o, x, z, r) { if (this.why(o.k, x, z, r, o)) return false; o.x = x; o.z = z; o.r = r; return true; },
    away: function (o) { var S = this.S; if (K[o.k].home) return false; S.items = S.items.filter(function (i) { return i.i !== o.i; }); S.gold += this.cost(o.k); return true; },   // put away: what you paid comes back
    // a new house takes the old one's place, and what you paid for the old one is kept in it
    rebuild: function (k) { var old = this.S.items.filter(function (i) { return K[i.k].home; })[0], q = K[k]; if (!old || old.k === k || !this.open(k) || this.S.gold < this.cost(k)) return "no"; var y = this.why(k, old.x, old.z, old.r, old); if (y) return y; this.S.gold -= this.cost(k); old.k = k; this.grown(); return null; },
    grown: function () { var t = this.rank(); if (t > (this.S.top || 0)) { this.S.top = t; this.say("rank", { r: t }); } },
    by: function (o, k) { var m = K[k].near; return this.S.items.some(function (i) { return i.k === k && hyp(i.x - o.x, i.z - o.z) <= m; }); },
    blossom: function (o) { return this.S.items.some(function (i) { var q = K[i.k]; return (q.bloom || (q.fruit && q.fruit !== "grape" && i.g >= q.grow)) && hyp(i.x - o.x, i.z - o.z) <= 14; }); },
    // ── the work ──
    ripe: function (o) { return !!(o.c && o.g >= CROPS[o.c].days); },
    sow: function (o, c) { var q = CROPS[c]; if (o.c || (!this.S.dream && this.S.gold < q.seed)) return false; if (!this.S.dream) this.S.gold -= q.seed; o.c = c; o.g = 0; o.w = this.S.rain > 0 ? 0.5 : 0; this.S.did.sow++; return true; },
    water: function (o) { if (!o.c || o.w > 0.45) return false; o.w = 0.6; this.S.did.water++; return true; },
    gather: function (o) { if (!this.ripe(o)) return null; var q = CROPS[o.c], n = q.many + (this.by(o, "scarecrow") ? 1 : 0), what = o.c, k = q.grain && this.by(o, "mill") ? what + "+" : what; this.S.bag[k] = (this.S.bag[k] || 0) + n; o.c = ""; o.g = 0; o.w = 0; this.S.did.gather++; return { what: what, n: n }; },
    pick: function (o) { var q = K[o.k], w = q.fruit || q.gives; if (!w || !o.n) return null; var n = o.n; o.n = 0; this.S.bag[w] = (this.S.bag[w] || 0) + n; return { what: w, n: n }; },
    price: function (k) { var b = k.replace("+", ""); return PRICE[b] * (k !== b ? 1.5 : 1) * (this.count("barn") ? 1.1 : 1); }, worth: function () { var t = 0, self = this, B = this.S.bag; Object.keys(B).forEach(function (k) { t += B[k] * self.price(k); }); return Math.floor(t + 0.500001); },
    sell: function () { var g = this.worth(); if (!g) return 0; this.S.gold += g; this.S.bag = {}; this.S.did.sell++; return g; },
    // ── time ── one day is eight minutes. dt in seconds
    tick: function (dt) {
      var S = this.S, self = this, d = dt / DAY; S.clock += dt; if (S.rain > 0) S.rain -= dt; S.items.forEach(function (o) { var q = K[o.k]; if (q.field && o.c) { if (S.rain > 0 || self.by(o, "well")) o.w = Math.max(o.w, 0.12); var was = self.ripe(o), wet = Math.min(d, o.w); o.g += (wet + (d - wet) * 0.35) * (self.by(o, "glasshouse") ? 1.25 : 1); o.w = Math.max(0, o.w - d); if (!was && self.ripe(o)) self.say("ripe", { i: o.i }); } if (q.fruit && o.g < q.grow) { o.g = Math.min(q.grow, o.g + d); if (o.g >= q.grow) { o.n = q.many; self.say("ripe", { i: o.i }); } } });
      while (S.clock >= DAY) { S.clock -= DAY; this.dawn(); } GOALS.forEach(function (g) { if (!S.goals[g[0]] && g[3](self)) { S.goals[g[0]] = 1; S.gold += g[2]; self.say("goal", { name: g[1], gold: g[2] }); } }); },
    dawn: function () { var S = this.S, self = this; S.day++; S.items.forEach(function (o) { var q = K[o.k], n; if (q.fruit && o.g >= q.grow) o.n = Math.min(q.many * 2, o.n + q.many + (self.by2(o, "hive", 14) ? 1 : 0)); if (q.gives && S.day - o.d >= q.every) { o.d = S.day; n = q.many * (o.k === "hive" && self.blossom(o) ? 2 : 1); o.n = Math.min(n * 3, o.n + n); } }); S.rain = this.r() < 0.18 ? DAY * (0.12 + this.r() * 0.15) : 0; this.say("dawn", { rain: S.rain > 0 }); },
    by2: function (o, k, m) { return this.S.items.some(function (i) { return i.k === k && hyp(i.x - o.x, i.z - o.z) <= m; }); },
    // while you were away: things go on growing, up to three days of it
    away4: function (sec) { var t = Math.min(sec, DAY * 3); while (t > 0) { var s = Math.min(20, t); this.tick(s); t -= s; } this.log.length = 0; }
  };
  root.HOMESTEAD = { K: K, CATS: CATS, CROPS: CROPS, ORDER: ORDER, PRICE: PRICE, NAME: NAME, RANKS: RANKS, GOALS: GOALS, Farm: Farm, fresh: fresh, DAY: DAY, RING: RING, EDGE: EDGE, BLUFF: BLUFF, GATE: GATE, LANE: LANE, POOL: POOL, POND: POND, RILL: RILL, FALLS: FALLS, ringR: ringR, seg: seg, inPool: pool, clamp: clamp, hyp: hyp };
})(typeof window !== "undefined" ? window : module.exports);
