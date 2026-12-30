// What's so under the water: the ground, the gear, the air, and who lives where. No drawing (deep.js draws it), so it can go to Unity line for line.
// Everything is measured from the site's mark on the chart: x to the east, z to the south, y down from the surface at 0.
(function (root) {
  "use strict"; var S = root.SAIL, sin = Math.sin, cos = Math.cos, PI = Math.PI, clamp = S.clamp, lerp = S.lerp, ss = S.ss, hyp = S.hyp, noise = S.noise, hash = S.hash;
  var SLOTS = [["mask", "Mask"], ["air", "Air"], ["fins", "Fins"]];
  var GEAR = [
    { id: "mask_none", slot: "mask", name: "No Mask", cost: 0, desc: "Salt water and good intentions." },
    { id: "mask_glass", slot: "mask", name: "Pearl Diver's Glass", cost: 120, see: 1, desc: "A round of clear glass in a brass rim. You can't dive without one." },
    { id: "air_lungs", slot: "air", name: "One Good Breath", cost: 0, air: 55, desc: "Fifty-five seconds, if you're calm." },
    { id: "air_skin", slot: "air", name: "Goatskin Air Bag", cost: 240, air: 120, desc: "Two minutes down." },
    { id: "air_flask", slot: "air", name: "Brass Air Flask", cost: 680, air: 240, desc: "Four minutes. Made by the smith at Saltmere, who won't say how." },
    { id: "fins_none", slot: "fins", name: "Bare Boots", cost: 0, pace: 2.3, desc: "He swims like a knight." },
    { id: "fins_palm", slot: "fins", name: "Palmwood Fins", cost: 160, pace: 3.2, desc: "Light and springy." },
    { id: "fins_ray", slot: "fins", name: "Ray Fins", found: "Under the arch in the Coral Gardens", pace: 4.3, desc: "Broad as a manta's wings." }
  ], GBY = {}; GEAR.forEach(function (g) { GBY[g.id] = g; }); var FIRST = { mask: "mask_none", air: "air_lungs", fins: "fins_none" };
  function kit(eq) { var g = function (s) { return GBY[eq && eq[s]] || GBY[FIRST[s]]; }; return { see: g("mask").see || 0, air: g("air").air, pace: g("fins").pace }; }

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
  function ground(x, z) {
    var G = GARDEN, h = -9.5 + 1.6 * lane(x, z) + 1.1 * noise(x * 0.09, z * 0.09) - 0.02 * hyp(x, z), i, q, d, k; h += ss(-50, -80, z) * 1.5; for (i = 0; i < G.heads.length; i++) { q = G.heads[i]; d = hyp(x - q[0], z - q[1]) / q[2]; if (d < 1.25) { k = 1 - ss(0.45, 1.2, d + 0.25 * (noise(x * 0.3 + i, z * 0.3) - 0.5)); h += k * q[3] * (0.85 + 0.3 * noise(x * 0.4, z * 0.4 + i)); } }
    var f = G.floor + 1.4 * noise(x * 0.05 + 3, z * 0.05) + 0.12 * sin(x * 1.1 + 2.0 * sin(z * 0.3)) - ss(50, 90, z) * 2.5, e = edge(x) + 5 * (noise(x * 0.12, z * 0.12) - 0.5), u = ss(e - 1, e + 11, z); u = u * u * (3 - 2 * u); h = lerp(h, f, u) + (u > 0 && u < 1 ? 2.2 * (noise(x * 0.22, z * 0.35) - 0.5) * sin(u * PI) : 0);
    for (i = 0; i < G.stacks.length; i++) { q = G.stacks[i]; d = hyp(x - q[0], z - q[1]) / q[2]; if (d < 1.3) h = Math.max(h, h + q[3] * (1 - ss(0.35, 1.1, d + 0.3 * (noise(x * 0.25, z * 0.25 + i) - 0.5)))); } return h;
  }
  function slope(x, z) { var a = ground(x + 0.8, z) - ground(x - 0.8, z), b = ground(x, z + 0.8) - ground(x, z - 0.8); return hyp(a, b) / 1.6; }
  // the arch as a string of boulders: along it u goes 0..1
  function archAt(u) { var A = GARDEN.arch, y0 = ground(A.x, A.z), a = u * PI, w = cos(a) * A.r; return [A.x + cos(A.a) * w, y0 + sin(a) * A.r * 1.05 - 0.6, A.z - sin(A.a) * w, A.t * (0.9 + 0.5 * Math.abs(cos(a)) + 0.25 * sin(u * 23))]; }
  var arch = []; for (var i = 0; i <= 12; i++) arch.push(archAt(i / 12));
  function grotto() { var g = GARDEN.grotto; if (g.y === undefined) g.y = ground(g.x, g.z) + 0.5; return g; }
  function inside(x, y, z) { var g = grotto(); return hyp(hyp(x - g.x, z - g.z), y - g.y) < g.r - 0.6; }

  // ── a man in the water ──
  function Diver(eq) { this.x = this.z = 0; this.y = -0.6; this.vx = this.vy = this.vz = 0; this.yaw = 0; this.pitch = 0; this.k = kit(eq); this.air = this.k.air; this.v = 0; this.kick = 0; this.wait = 0; this.hit = 0; this.vent = 0; }
  // I: { x, y, z: which way he'd go, 0..1 long }. Returns "air" when he has had to go up for some
  Diver.prototype.tick = function (dt, I) {
    var p = this.k.pace * (this.kick > 0 ? 2.1 : 1), k = 1 - Math.exp(-dt * (this.kick > 0 ? 4 : 2.4)); this.kick = Math.max(0, this.kick - dt); this.wait = Math.max(0, this.wait - dt); this.vx += (I.x * p - this.vx) * k; this.vy += (I.y * p - this.vy) * k; this.vz += (I.z * p - this.vz) * k; var r = hyp(this.x, this.z), G = GARDEN; if (r > G.r - 4) { var o = (r - G.r + 4) * 0.9; this.vx -= this.x / r * o * dt * 6; this.vz -= this.z / r * o * dt * 6; }
    this.x += this.vx * dt; this.y += this.vy * dt; this.z += this.vz * dt; var me = 0.62, g = ground(this.x, this.z) + me, d, i, q, l; this.hit = 0;
    if (this.y < g) { var a = ground(this.x + 0.5, this.z) - ground(this.x - 0.5, this.z), b = ground(this.x, this.z + 0.5) - ground(this.x, this.z - 0.5), st = hyp(a, b); if (st > 1.2) { this.x -= a / st * Math.min(0.12, (g - this.y) * 0.3); this.z -= b / st * Math.min(0.12, (g - this.y) * 0.3); } this.y += (g - this.y) * Math.min(1, dt * 12); if (this.y < g - 0.35) this.y = g - 0.35; if (this.vy < 0) this.vy *= 0.5; this.hit = 1; }
    for (i = 0; i < arch.length; i++) { q = arch[i]; var ax = this.x - q[0], ay = this.y - q[1], az = this.z - q[2]; d = Math.sqrt(ax * ax + ay * ay + az * az); l = q[3] + me; if (d < l && d > 0.01) { this.x += ax / d * (l - d); this.y += ay / d * (l - d); this.z += az / d * (l - d); } }
    q = grotto(); var gx = this.x - q.x, gy = this.y - q.y, gz = this.z - q.z; d = Math.sqrt(gx * gx + gy * gy + gz * gz) || 1; if (Math.abs(d - q.r) < 1.5 && (gx * q.e[0] + gy * q.e[1] + gz * q.e[2]) / d < q.open) { l = d < q.r ? q.r - 1.5 : q.r + 1.5; this.x = q.x + gx / d * l; this.y = q.y + gy / d * l; this.z = q.z + gz / d * l; }
    if (this.y > -0.45) { this.y = -0.45; if (this.vy > 0) this.vy = 0; }
    this.v = Math.sqrt(this.vx * this.vx + this.vy * this.vy + this.vz * this.vz); this.vent = 0; for (i = 0; i < G.vents.length; i++) if (hyp(this.x - G.vents[i][0], this.z - G.vents[i][1]) < 1.9 && this.y - ground(G.vents[i][0], G.vents[i][1]) < 12) this.vent = 1;
    if (this.y > -1.0 || this.vent) this.air = Math.min(this.k.air, this.air + dt * this.k.air / 3); else this.air -= dt; if (this.air <= 0) { this.air = 0; return "air"; } return null;
  };
  Diver.prototype.dash = function () { if (this.wait > 0) return false; this.kick = 0.55; this.wait = 1.1; return true; };
  function clam(i, t) { var u = (t * 0.11 + hash(i, 9)) % 1; return ss(0.10, 0.22, u) * (1 - ss(0.72, 0.78, u)); }   // how far open: slow to open, quick to shut
  function pearl(i) { return 35 + Math.round(hash(i, 4) * 60); } var REGROW = 1200;
  root.DEEP = { SLOTS: SLOTS, GEAR: GEAR, GBY: GBY, FIRST: FIRST, kit: kit, GARDEN: GARDEN, ground: ground, slope: slope, lane: lane, edge: edge, arch: arch, grotto: grotto, inside: inside, Diver: Diver, clam: clam, pearl: pearl, REGROW: REGROW };
})(typeof window !== "undefined" ? window : globalThis);
