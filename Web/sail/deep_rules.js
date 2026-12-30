// What's so under the water: the ground, the gear, the air, and who lives where. No drawing (deep.js draws it), so it can go to Unity line for line.
// Everything is measured from the site's mark on the chart: x to the east, z to the south, y down from the surface at 0.
(function (root) {
  "use strict"; var S = root.SAIL, sin = Math.sin, cos = Math.cos, PI = Math.PI, clamp = S.clamp, lerp = S.lerp, ss = S.ss, hyp = S.hyp, noise = S.noise, hash = S.hash;
  var SLOTS = [["mask", "Mask"], ["air", "Air"], ["fins", "Fins"], ["lamp", "Lamp"]];
  var GEAR = [
    { id: "mask_none", slot: "mask", name: "No Mask", cost: 0, desc: "Salt water and good intentions." },
    { id: "mask_glass", slot: "mask", name: "Pearl Diver's Glass", cost: 120, see: 1, desc: "A round of clear glass in a brass rim. You can't dive without one." },
    { id: "air_lungs", slot: "air", name: "One Good Breath", cost: 0, air: 55, desc: "Fifty-five seconds, if you're calm." },
    { id: "air_skin", slot: "air", name: "Goatskin Air Bag", cost: 240, air: 120, desc: "Two minutes down." },
    { id: "air_flask", slot: "air", name: "Brass Air Flask", cost: 680, air: 240, desc: "Four minutes. Made by the smith at Saltmere, who won't say how." },
    { id: "fins_none", slot: "fins", name: "Bare Boots", cost: 0, pace: 2.3, desc: "He swims like a knight." },
    { id: "fins_palm", slot: "fins", name: "Palmwood Fins", cost: 160, pace: 3.2, desc: "Light and springy." },
    { id: "fins_ray", slot: "fins", name: "Ray Fins", found: "Under the arch in the Coral Gardens", pace: 4.3, desc: "Broad as a manta's wings." },
    { id: "lamp_none", slot: "lamp", name: "No Lamp", cost: 0, desc: "Daylight does for the shallows." },
    { id: "lamp_jar", slot: "lamp", name: "Lamp in a Jar", cost: 180, lamp: 1, desc: "Oil and a wick, sealed in thick glass. The Broken Ship is black inside without it." }
  ], GBY = {}; GEAR.forEach(function (g) { GBY[g.id] = g; }); var FIRST = { mask: "mask_none", air: "air_lungs", fins: "fins_none", lamp: "lamp_none" };
  function kit(eq) { var g = function (s) { return GBY[eq && eq[s]] || GBY[FIRST[s]]; }; return { see: g("mask").see || 0, air: g("air").air, pace: g("fins").pace, lamp: g("lamp").lamp || 0 }; }

  // ── the Coral Gardens ── a sunlit shelf with coral heads on it, sandy lanes between; to the south it breaks and goes down a wall to white sand, with a grotto at the foot
  var GARDEN = {
    id: "coral", name: "The Coral Gardens", r: 88, floor: -27, verse: ["And God created great whales, and every living creature that moveth.", "Genesis 1:21"],
    heads: [[-8, -14, 7, 4.2], [14, -22, 6, 3.6], [-30, -30, 8, 4.6], [34, -8, 7, 4.4], [-22, 4, 5, 3.4], [4, 6, 6, 3.8], [52, -30, 8, 4.0], [-54, -8, 8, 4.8], [-46, -50, 7, 3.6], [10, -52, 8, 4.4], [40, -54, 6, 3.4], [-4, -36, 4.5, 3], [24, 8, 4.5, 3.2], [-40, 16, 5, 3], [62, 0, 6, 3.6], [-66, -34, 6, 3.4]],
    stacks: [[-34, 52, 6, 13], [44, 46, 7, 15], [-4, 66, 5, 8], [66, 34, 6, 12]],   // pillars of rock standing off the wall
    arch: { x: -14, z: 40, a: 0.35, r: 7.2, t: 2.0 }, grotto: { x: 20, z: 47, r: 9.5, e: [0.15, 0.10, 0.98], open: 0.86 },
    vents: [[-18, -20], [22, -36], [46, 6], [-28, 34], [14, 63], [60, 52], [-58, 18]],
    clams: [[-16, -6], [6, -30], [-38, -20], [28, -18], [44, -42], [-52, -34], [-10, 10], [-44, 40], [32, 58], [2, 54], [58, 26]], chest: [-13, 41],
    who: [
      ["clown", "Anemone Fish", "They live among the stinging arms, and the arms don't mind."], ["tang", "Blue Tang", "A cloud of them, all turning on one thought."], ["angel", "Angelfish", "Always in twos."], ["butter", "Butterfly Fish", "Picks its supper out of the coral like a man with a very small fork."], ["parrot", "Parrotfish", "It eats rock and leaves sand. That beach had to come from somewhere."],
      ["horse", "Seahorse", "The father carries the young."], ["eel", "Moray Eel", "He isn't angry. That's how he breathes."], ["octo", "Octopus", "It was a rock a moment ago."], ["turtle", "Sea Turtle", "Older than you, and in less of a hurry."], ["jelly", "Moon Jelly", "Nothing to it but water and light."], ["manta", "Manta Ray", "It came over like a cloak on the wind."], ["shark", "Reef Shark", "She looked, and went on by."]
    ]
  };
  function edge(x) { return 24 + 6 * sin(x * 0.06) + 3 * sin(x * 0.17 + 1); }   // where the shelf breaks
  function lane(x, z) { return ss(0.40, 0.52, noise(x * 0.045 + 7.3, z * 0.045 + 2.1)); }   // 0 in a lane of sand, 1 on the reef
  function reefGround(x, z) {
    var G = GARDEN, h = -9.5 + 1.6 * lane(x, z) + 1.1 * noise(x * 0.09, z * 0.09) - 0.02 * hyp(x, z), i, q, d, k; h += ss(-50, -80, z) * 1.5; for (i = 0; i < G.heads.length; i++) { q = G.heads[i]; d = hyp(x - q[0], z - q[1]) / q[2]; if (d < 1.25) { k = 1 - ss(0.45, 1.2, d + 0.25 * (noise(x * 0.3 + i, z * 0.3) - 0.5)); h += k * q[3] * (0.85 + 0.3 * noise(x * 0.4, z * 0.4 + i)); } }
    var f = G.floor + 1.4 * noise(x * 0.05 + 3, z * 0.05) + 0.12 * sin(x * 1.1 + 2.0 * sin(z * 0.3)) - ss(50, 90, z) * 2.5, e = edge(x) + 5 * (noise(x * 0.12, z * 0.12) - 0.5), u = ss(e - 1, e + 11, z); u = u * u * (3 - 2 * u); h = lerp(h, f, u) + (u > 0 && u < 1 ? 2.2 * (noise(x * 0.22, z * 0.35) - 0.5) * sin(u * PI) : 0);
    for (i = 0; i < G.stacks.length; i++) { q = G.stacks[i]; d = hyp(x - q[0], z - q[1]) / q[2]; if (d < 1.3) h = Math.max(h, h + q[3] * (1 - ss(0.35, 1.1, d + 0.3 * (noise(x * 0.25, z * 0.25 + i) - 0.5)))); } return h;
  }

  // ── the Broken Ship ── the Fair Havens, out of Tarshish. She struck the Teeth, broke her back, and lies in two halves on the sand with every man of hers long since safe home.
  // Each half has its own frame: z toward her bow, y up from her keel, x to her left. The rooms are surfaces in that frame with holes in them
  var WRECK = {
    id: "tarshish", name: "The Broken Ship", r: 74, floor: -33, need: 120, verse: ["Thou breakest the ships of Tarshish with an east wind.", "Psalm 48:7"], heads: [], stacks: [[-44, -30, 8, 14], [46, -20, 9, 17], [38, 40, 8, 12], [-36, 44, 9, 15], [6, -56, 9, 13]], vents: [[-27, 10], [23, 24], [6, -26]], clams: [], clear: [],
    halves: [{ id: "stern", x: -10, z: -4, yaw: 0.5, pitch: -0.03, roll: 0.15, sink: 1.3, z0: -23, z1: -2 }, { id: "bow", x: 1, z: 3, yaw: 0.98, pitch: 0.05, roll: -0.24, sink: 1.5, z0: 2, z1: 22 }],
    decks: [{ h: 0, y: 4.2, z0: -23, z1: -2, holes: [[0.4, -8, 1.9]] }, { h: 0, y: 7.6, z0: -23, z1: -2, holes: [[-1.6, -7, 1.9]] }, { h: 0, y: 11, z0: -23, z1: -13, holes: [[1.8, -16, 1.5]] }, { h: 1, y: 4.2, z0: 2, z1: 21, holes: [[0.5, 6, 1.9]] }, { h: 1, y: 7.6, z0: 2, z1: 21, holes: [[-1.2, 8, 1.9]] }, { h: 1, y: 10.5, z0: 13, z1: 21.5, holes: [] }],
    bulks: [{ h: 0, z: -13, y0: 7.6, y1: 11, holes: [[-1.4, 9.1, 1.55]] }, { h: 0, z: -14, y0: 4.2, y1: 7.6, holes: [[1.8, 5.8, 1.5]] }, { h: 0, z: -15, y0: 0, y1: 4.2, holes: [[0, 2.7, 1.45]], lock: 1 }, { h: 0, z: -23, y0: 0, y1: 11.6, holes: [[0, 9.3, 1.6]] }, { h: 1, z: 13, y0: 7.6, y1: 10.5, holes: [[0.4, 9.0, 1.45]] }, { h: 1, z: 12, y0: 4.2, y1: 7.6, holes: [[-1.2, 5.9, 1.5]] }],
    sides: [{ h: 0, s: 1, y: 2.9, z: -6.5, r: 2.1 }, { h: 0, s: -1, y: 6.0, z: -18.5, r: 1.6 }, { h: 1, s: -1, y: 3.0, z: 15, r: 1.9 }, { h: 1, s: 1, y: 6.0, z: 9, r: 1.6 }],
    key: { h: 0, at: [-2.4, 8.7, -20] }, bell: { h: 1, at: [0, 9.3, 11.4] }, strong: { h: 0, at: [0, 2.0, -20.4] }, pocket: { h: 0, y: 9.7, z0: -22.6, z1: -13.4 },
    pages: [
      { at: [-5, null, 3.4], t: "Nineteen men. Silver, iron and tin out of Tarshish, forty tusks of ivory, and two crates of golden apes that no one aboard can look in the eye." },
      { h: 0, at: [-2.2, 4.75, -18], t: "A chapel on a rock in the southern sea has paid us to carry it a bell. The mate says go the long way round. I say we're late already." },
      { h: 0, at: [2.3, 8.15, -20.6], t: "Came to the place at dusk. No rock. No chapel. Flat black water, turning. And singing, from underneath." },
      { h: 1, at: [0.4, 2.2, 15.5], t: "Wind out of the east. She struck the Teeth at midnight. I told them I'd sooner lose her than any one of them, and found I meant it." },
      { h: 1, at: [0.9, 8.15, 16.8], t: "All nineteen ashore on Lantern Rock. I counted twice. I've locked the bell in the strongroom. It was never ours to sell." }
    ],
    who: [
      ["grouper", "Grouper", "He has the captain's bunk now."], ["barra", "Barracuda", "All teeth and patience."], ["lion", "Lionfish", "Beautiful. Don't."], ["naut", "Nautilus", "He builds himself a new room every year and shuts the door on the old one."],
      ["crab", "Hermit Crab", "He's wearing somebody's cup."], ["lamp", "Lanternfish", "They carry their own light, so nobody has to go down and fetch it."], ["cuttle", "Cuttlefish", "He says things in colours. You'd need another cuttlefish to know what."], ["whale", "Great Whale", "One eye as big as your shield. It looked at you for a while, and wasn't sorry it had come."]
    ]
  };
  var OPEN = { strong: false, inner: false };
  function beam(z) { var u = (z + 23) / 45, k = clamp((u - 0.58) / 0.42, 0, 1); return 5.4 * lerp(0.74, 1, ss(0, 0.28, u)) * (1 - 0.94 * k * k); }
  var RIB = [[0, 0.40], [1.5, 0.72], [3, 0.90], [5, 1], [7.6, 0.95], [12, 0.84]]; function half(z, y) { var i = 0; while (i < RIB.length - 2 && y > RIB[i + 1][0]) i++; var a = RIB[i], b = RIB[i + 1]; return beam(z) * lerp(a[1], b[1], clamp((y - a[0]) / (b[0] - a[0]), 0, 1)); }
  function top(z) { return z < -13 ? 11.8 : z > 13 ? 11.1 : 8.5; }
  function wreckGround(x, z) { var G = WRECK, h = G.floor + 1.3 * noise(x * 0.05 + 11, z * 0.05 + 4) + 0.10 * sin(x * 0.9 + 1.8 * sin(z * 0.27)) + ss(46, 84, hyp(x, z)) * 5, i, q, d; for (i = 0; i < G.stacks.length; i++) { q = G.stacks[i]; d = hyp(x - q[0], z - q[1]) / q[2]; if (d < 1.4) h += q[3] * (1 - ss(0.25, 1.2, d + 0.35 * (noise(x * 0.22, z * 0.22 + i) - 0.5))); } return h; }
  WRECK.halves.forEach(function (h) { h.y = G0(h) - h.sink; h.c = [cos(h.yaw), sin(h.yaw), cos(h.pitch), sin(h.pitch), cos(h.roll), sin(h.roll)]; }); function G0(h) { var m = (h.z0 + h.z1) / 2; return wreckGround(h.x + sin(h.yaw) * m, h.z + cos(h.yaw) * m); }
  function toShip(i, x, y, z) { var h = WRECK.halves[i], c = h.c, a = x - h.x, b = y - h.y, d = z - h.z, X = a * c[0] - d * c[1], Z = a * c[1] + d * c[0], Y = b * c[2] + Z * c[3]; Z = -b * c[3] + Z * c[2]; return [X * c[4] + Y * c[5], -X * c[5] + Y * c[4], Z]; }
  function toSea(i, X, Y, Z) { var h = WRECK.halves[i], c = h.c, a = X * c[4] - Y * c[5], b = X * c[5] + Y * c[4], y = b * c[2] - Z * c[3], d = b * c[3] + Z * c[2]; return [h.x + a * c[0] + d * c[1], h.y + y, h.z - a * c[1] + d * c[0]]; }
  function sand(i, x, z) { var y = 1.3, k, o; for (k = 0; k < 6; k++) { o = toSea(i, x, y, z); y += wreckGround(o[0], o[2]) - o[1]; } return Math.max(0.3, y); }   // where the sand lies in her hold
  function hole(L, a, b, m) { for (var i = 0; i < L.length; i++) if (hyp(a - L[i][0], b - L[i][1]) < L[i][2] - m) return true; return false; }
  function aboard(i, p) { var h = WRECK.halves[i]; return p[2] > h.z0 && p[2] < h.z1 && p[1] > 0 && p[1] < top(p[2]) && Math.abs(p[0]) < half(p[2], p[1]); }
  // keeps him out of her timbers
  function timbers(d) { var me = 0.55; for (var i = 0; i < 2; i++) { var p = toShip(i, d.x, d.y, d.z), h = WRECK.halves[i], q = p.slice(), k, s, e; if (p[2] < h.z0 - 1 || p[2] > h.z1 + 1 || p[1] < -1 || p[1] > 13 || Math.abs(p[0]) > 8) continue;
      WRECK.decks.forEach(function (k) { if (k.h !== i || p[2] < k.z0 || p[2] > k.z1 || Math.abs(p[0]) > half(p[2], k.y)) return; e = p[1] - k.y; if (Math.abs(e) < me && !hole(k.holes, p[0], p[2], 0.35)) p[1] = k.y + (e < 0 ? -me : me); });
      WRECK.bulks.forEach(function (k) { if (k.h !== i || p[1] < k.y0 || p[1] > k.y1 || Math.abs(p[0]) > half(k.z, p[1])) return; e = p[2] - k.z; if (Math.abs(e) < me && ((k.lock && !OPEN.strong) || !hole(k.holes, p[0], p[1], 0.35))) p[2] = k.z + (e < 0 ? -me : me); });
      if (p[2] > h.z0 && p[2] < h.z1 && p[1] < top(p[2]) && p[1] > -0.5) { s = p[0] < 0 ? -1 : 1; k = half(p[2], Math.max(0, p[1])); e = Math.abs(p[0]) - k; var hl = WRECK.sides.some(function (q) { return q.h === i && q.s === s && hyp(p[1] - q.y, p[2] - q.z) < q.r - 0.35; }); if (Math.abs(e) < me && !hl) p[0] = s * (e < 0 ? Math.max(0, k - me) : k + me); }
      if (p[0] !== q[0] || p[1] !== q[1] || p[2] !== q[2]) { var o = toSea(i, p[0], p[1], p[2]); d.x = o[0]; d.y = o[1]; d.z = o[2]; } } }
  // does a line from a to b go through her planks? (for the eye that follows him)
  function planks(a, b) { for (var i = 0; i < 2; i++) { var p = toShip(i, a[0], a[1], a[2]), q = toShip(i, b[0], b[1], b[2]), h = WRECK.halves[i], m = [(p[0] + q[0]) / 2, (p[1] + q[1]) / 2, (p[2] + q[2]) / 2], j, k; if (m[2] < h.z0 - 1 || m[2] > h.z1 + 1 || m[1] > 13) continue; for (j = 0; j < WRECK.decks.length; j++) { k = WRECK.decks[j]; if (k.h === i && (p[1] - k.y) * (q[1] - k.y) < 0 && m[2] > k.z0 && m[2] < k.z1 && Math.abs(m[0]) < half(m[2], k.y) && !hole(k.holes, m[0], m[2], 0)) return true; } for (j = 0; j < WRECK.bulks.length; j++) { k = WRECK.bulks[j]; if (k.h === i && (p[2] - k.z) * (q[2] - k.z) < 0 && m[1] > k.y0 && m[1] < k.y1 && Math.abs(m[0]) < half(k.z, m[1]) && !hole(k.holes, m[0], m[1], 0)) return true; } if (m[2] > h.z0 && m[2] < h.z1 && m[1] > 0 && m[1] < top(m[2]) && (Math.abs(p[0]) - half(p[2], p[1])) * (Math.abs(q[0]) - half(q[2], q[1])) < 0 && !WRECK.sides.some(function (o) { return o.h === i && o.s * m[0] > 0 && hyp(m[1] - o.y, m[2] - o.z) < o.r; })) return true; } return false; }
  function place(q) { if (q.h === undefined) return [q.at[0], q.at[1] === null ? ground(q.at[0], q.at[2]) + 0.25 : q.at[1], q.at[2]]; var o = toSea(q.h, q.at[0], q.at[1], q.at[2]), g = wreckGround(o[0], o[2]) + 0.15; if (o[1] < g) o[1] = g; return o; }

  // ── the Drowned Courts ── under the Dark Eddy: a sunk city's courts, and at the north end a house built after Solomon's (1 Kings 6 and 7). Only the Sea Dragon goes so deep; he rides her the whole way.
  // The prayer, its order and the words are the browser game's (3dlumi, src/engine/deep.js). y is up from Y0, the terrace the house stands on
  var F0 = -66, Y0 = F0 + 1.8, COURTS = {
    id: "eddy", name: "The Drowned Courts", r: 104, floor: F0, ride: 1, heads: [], stacks: [], vents: [[-30, 20], [34, 6], [-6, 62]], clams: [], door: [0, -31], lampY: 3.9,
    solids: [[-9.8, -8.2, 0, 14.5, -84.4, -30], [8.2, 9.8, 0, 14.5, -84.4, -30], [-9.8, -3, 0, 14.5, -31.4, -30], [3, 9.8, 0, 14.5, -31.4, -30], [-3, 3, 8.6, 14.5, -31.4, -30], [-8.2, -2.7, 0, 14.5, -67.2, -66], [2.7, 8.2, 0, 14.5, -67.2, -66], [-2.7, 2.7, 8.6, 14.5, -67.2, -66], [-9.8, 9.8, 0, 14.5, -84.4, -83], [-9.8, 9.8, 14.5, 15.8, -84.4, -30], [-13.8, -9.8, 0, 7.6, -82, -35], [9.8, 13.8, 0, 7.6, -82, -35], [-19.5, -13.5, -2, 1.9, -9, -3]], inner: [-2.7, 2.7, 0, 8.6, -67.2, -66],
    posts: [[-5.8, -26.6, 1.0, 13.6], [5.8, -26.6, 1.0, 13.6], [16.5, -6, 4.1, 3.4], [-4.1, -79.4, 1.1, 8], [4.1, -79.4, 1.1, 8]],
    lamps: [], order: ["L2", "L4", "L5", "L9"], text: { L2: ["Jonah 2:2", "I cried by reason of mine affliction unto the LORD, and he heard me; out of the belly of hell cried I, and thou heardest my voice."], L4: ["Jonah 2:4", "Then I said, I am cast out of thy sight; yet I will look again toward thy holy temple."], L5: ["Jonah 2:5", "The waters compassed me about, even to the soul: the depth closed me round about, the weeds were wrapped about my head."], L9: ["Jonah 2:9", "But I will sacrifice unto thee with the voice of thanksgiving; I will pay that that I have vowed. Salvation is of the LORD."] },
    porch: [11.6, -27.4], micah: [5.4, -70], psalm: [-9, 12], chest: [0, -78], arbor: [9, 20], domes: [],
    who: [["angelf", "Sea Angel", "A thing the size of your thumb, flying."], ["comb", "Comb Jelly", "Every colour there is, and it's only the light getting in."], ["coel", "Coelacanth", "Everyone was sure they were all gone. No one had asked them."], ["angler", "Anglerfish", "She brought a lantern too. Don't thank her for it."], ["oar", "Oarfish", "Sailors who saw one went home and drew dragons. Yours looks unimpressed."], ["squid", "Giant Squid", "It keeps its distance, and its counsel."]]
  };
  (function () { var C = COURTS, i, s; for (i = 0; i < 5; i++) [-1, 1].forEach(function (s) { C.lamps.push({ x: s * 5.9, z: -37 - i * 6, id: s < 0 ? (i === 2 ? "L2" : i === 4 ? "L5" : null) : i === 0 ? "L4" : i === 3 ? "L9" : null }); }); C.lamps.forEach(function (l) { C.posts.push([l.x, l.z, 0.35, 3.4]); }); for (i = 0; i < 8; i++) [-1, 1].forEach(function (s) { C.posts.push([s * 25, -16 + i * 7.6, 0.85, -1.4 + 9.5 * (hash(i * 2 + (s > 0 ? 1 : 0), 3) > 0.35 ? 1 : 0.25 + 0.4 * hash(i, 5)), 1]); }); for (i = 0; i < 26; i++) { var a = i * 2.4 + 0.6, d = 38 + 11 * Math.sqrt(i), x = cos(a) * d, z = sin(a) * d * 0.95 + 4; if (z < -20 && Math.abs(x) < 24 || Math.abs(x) < 12 && z > 0) continue; C.domes.push([x, z, 3 + 2.6 * hash(i, 7), 3 + 4 * hash(i, 8), hash(i, 9)]); } C.domes.forEach(function (q) { C.posts.push([q[0], q[1], q[2] * 1.05, q[3] + q[2] * 0.7, 2]); }); })();
  function courtGround(x, z) { var h = F0 + 1.0 * noise(x * 0.06 + 21, z * 0.06) + 0.10 * sin(x * 0.8 + 1.7 * sin(z * 0.25)) + ss(76, 112, hyp(x, z + 6)) * 30 + ss(84, 110, hyp(x, z + 6)) * 6 * noise(x * 0.12, z * 0.12), t = Math.min(ss(17.5, 15.5, Math.abs(x)), ss(-19, -23.5, z), ss(-89, -86.5, z)); return lerp(h, Y0, t); }
  function housed(x, y, z) { return Math.abs(x) < 8.6 && z < -30.6 && z > -83.4 && y > Y0 - 1 && y < Y0 + 14.6; }
  function stone(d) { var me = 1.05, C = COURTS, L = OPEN.inner ? C.solids : C.solids.concat([C.inner]), i, q, y = d.y - Y0; for (i = 0; i < L.length; i++) { q = L[i]; var nx = clamp(d.x, q[0], q[1]), ny = clamp(y, q[2], q[3]), nz = clamp(d.z, q[4], q[5]), a = d.x - nx, b = y - ny, c = d.z - nz, l = Math.sqrt(a * a + b * b + c * c); if (l >= me) continue; if (l > 1e-4) { d.x = nx + a / l * me; y = ny + b / l * me; d.z = nz + c / l * me; } else { var e = [d.x - q[0], q[1] - d.x, d.z - q[4], q[5] - d.z], k = e.indexOf(Math.min.apply(null, e)); if (k === 0) d.x = q[0] - me; else if (k === 1) d.x = q[1] + me; else if (k === 2) d.z = q[4] - me; else d.z = q[5] + me; } } d.y = y + Y0; for (i = 0; i < C.posts.length; i++) { q = C.posts[i]; a = d.x - q[0]; c = d.z - q[1]; l = hyp(a, c); if (y < q[3] + 0.6 && l < q[2] + me * 0.85 && l > 1e-4) { d.x = q[0] + a / l * (q[2] + me * 0.85); d.z = q[1] + c / l * (q[2] + me * 0.85); } } }
  function blocked(p, q) { if (site === WRECK) return planks(p, q); if (site !== COURTS) return false; var L = OPEN.inner ? COURTS.solids : COURTS.solids.concat([COURTS.inner]), y = q[1] - Y0, m = 0.35; return L.some(function (b) { return q[0] > b[0] - m && q[0] < b[1] + m && y > b[2] - m && y < b[3] + m && q[2] > b[4] - m && q[2] < b[5] + m; }); }

  var SITES = { coral: GARDEN, tarshish: WRECK, eddy: COURTS }, site = GARDEN; function use(id) { return site = SITES[id]; } function ground(x, z) { return site === WRECK ? wreckGround(x, z) : site === COURTS ? courtGround(x, z) : reefGround(x, z); }
  function slope(x, z) { var a = ground(x + 0.8, z) - ground(x - 0.8, z), b = ground(x, z + 0.8) - ground(x, z - 0.8); return hyp(a, b) / 1.6; }
  // the arch as a string of boulders: along it u goes 0..1
  function archAt(u) { var A = GARDEN.arch, y0 = reefGround(A.x, A.z), a = u * PI, w = cos(a) * A.r; return [A.x + cos(A.a) * w, y0 + sin(a) * A.r * 1.05 - 0.6, A.z - sin(A.a) * w, A.t * (0.9 + 0.5 * Math.abs(cos(a)) + 0.25 * sin(u * 23))]; }
  var arch = []; for (var i = 0; i <= 12; i++) arch.push(archAt(i / 12));
  function grotto() { var g = GARDEN.grotto; if (g.y === undefined) g.y = reefGround(g.x, g.z) + 0.5; return g; }
  function inside(x, y, z) { if (site === COURTS) return housed(x, y, z); if (site === WRECK) return aboard(0, toShip(0, x, y, z)) || aboard(1, toShip(1, x, y, z)); var g = grotto(); return hyp(hyp(x - g.x, z - g.z), y - g.y) < g.r - 0.6; }

  // ── a man in the water ──
  function Diver(eq) { this.x = this.z = 0; this.y = -0.6; this.vx = this.vy = this.vz = 0; this.yaw = 0; this.pitch = 0; this.k = kit(eq); this.air = this.k.air; this.v = 0; this.kick = 0; this.wait = 0; this.hit = 0; this.vent = 0; }
  // I: { x, y, z: which way he'd go, 0..1 long }. Returns "air" when he has had to go up for some
  Diver.prototype.tick = function (dt, I) {
    var p = this.ride ? (this.kick > 0 ? 15 : housed(this.x, this.y, this.z) && site === COURTS ? 5 : 7.6) : this.k.pace * (this.kick > 0 ? 2.1 : 1), k = 1 - Math.exp(-dt * (this.kick > 0 ? 4 : 2.4)); this.kick = Math.max(0, this.kick - dt); this.wait = Math.max(0, this.wait - dt); this.vx += (I.x * p - this.vx) * k; this.vy += (I.y * p - this.vy) * k; this.vz += (I.z * p - this.vz) * k; var r = hyp(this.x, this.z), G = site; if (r > G.r - 4) { var o = (r - G.r + 4) * 0.9; this.vx -= this.x / r * o * dt * 6; this.vz -= this.z / r * o * dt * 6; }
    this.x += this.vx * dt; this.y += this.vy * dt; this.z += this.vz * dt; var me = this.ride ? 1.0 : 0.62, g = ground(this.x, this.z) + me, d, i, q, l; this.hit = 0;
    if (this.y < g) { var a = ground(this.x + 0.5, this.z) - ground(this.x - 0.5, this.z), b = ground(this.x, this.z + 0.5) - ground(this.x, this.z - 0.5), st = hyp(a, b); if (st > 1.2) { this.x -= a / st * Math.min(0.12, (g - this.y) * 0.3); this.z -= b / st * Math.min(0.12, (g - this.y) * 0.3); } this.y += (g - this.y) * Math.min(1, dt * 12); if (this.y < g - 0.35) this.y = g - 0.35; if (this.vy < 0) this.vy *= 0.5; this.hit = 1; }
    if (G === COURTS) { stone(this); stone(this); } else if (G === WRECK) { timbers(this); timbers(this); } else { for (i = 0; i < arch.length; i++) { q = arch[i]; var ax = this.x - q[0], ay = this.y - q[1], az = this.z - q[2]; d = Math.sqrt(ax * ax + ay * ay + az * az); l = q[3] + me; if (d < l && d > 0.01) { this.x += ax / d * (l - d); this.y += ay / d * (l - d); this.z += az / d * (l - d); } }
    q = grotto(); var gx = this.x - q.x, gy = this.y - q.y, gz = this.z - q.z; d = Math.sqrt(gx * gx + gy * gy + gz * gz) || 1; if (Math.abs(d - q.r) < 1.5 && (gx * q.e[0] + gy * q.e[1] + gz * q.e[2]) / d < q.open) { l = d < q.r ? q.r - 1.5 : q.r + 1.5; this.x = q.x + gx / d * l; this.y = q.y + gy / d * l; this.z = q.z + gz / d * l; } }
    if (this.y > -0.45) { this.y = -0.45; if (this.vy > 0) this.vy = 0; }
    this.v = Math.sqrt(this.vx * this.vx + this.vy * this.vy + this.vz * this.vz); this.vent = 0; for (i = 0; i < G.vents.length; i++) if (hyp(this.x - G.vents[i][0], this.z - G.vents[i][1]) < 1.9 && this.y - ground(G.vents[i][0], G.vents[i][1]) < 12) this.vent = 1;
    if (G === WRECK) { q = toShip(0, this.x, this.y, this.z); if (q[1] > G.pocket.y && q[1] < 11 && q[2] > G.pocket.z0 && q[2] < G.pocket.z1 && Math.abs(q[0]) < half(q[2], q[1])) this.vent = 2; }
    if (this.ride) this.air = this.k.air; else if (this.y > -1.0 || this.vent) this.air = Math.min(this.k.air, this.air + dt * this.k.air / 3); else this.air -= dt; if (this.air <= 0) { this.air = 0; return "air"; } return null;
  };
  Diver.prototype.dash = function () { if (this.wait > 0) return false; this.kick = 0.55; this.wait = 1.1; return true; };
  function clam(i, t) { var u = (t * 0.11 + hash(i, 9)) % 1; return ss(0.10, 0.22, u) * (1 - ss(0.72, 0.78, u)); }   // how far open: slow to open, quick to shut
  function pearl(i) { return 35 + Math.round(hash(i, 4) * 60); } var REGROW = 1200;
  root.DEEP = { COURTS: COURTS, Y0: Y0, housed: housed, blocked: blocked, WRECK: WRECK, SITES: SITES, use: use, OPEN: OPEN, half: half, beam: beam, top: top, toShip: toShip, toSea: toSea, planks: planks, place: place, aboard: aboard, sand: sand, get site() { return site; }, SLOTS: SLOTS, GEAR: GEAR, GBY: GBY, FIRST: FIRST, kit: kit, GARDEN: GARDEN, ground: ground, slope: slope, lane: lane, edge: edge, arch: arch, grotto: grotto, inside: inside, Diver: Diver, clam: clam, pearl: pearl, REGROW: REGROW };
})(typeof window !== "undefined" ? window : globalThis);
