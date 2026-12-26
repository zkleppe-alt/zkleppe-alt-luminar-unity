// The Homestead's pieces for Unity: every building, tree, crop and animal the phone's game draws (Web/homestead/look.js), written
// as plain meshes to Assets/Luminar/Resources/Homestead/pieces.bytes. Run after changing look.js:
//   THREE_JS=<path to three r128's three.min.js> node Tools/art/homestead.js
// Layout (little-endian): "HOM1", mesh count; each: name (u16 length, ascii), points u32, corners u32, scale f32, then points as
// i16 x3 (x, y, z in Unity's sense: z north, so three's -z), normals i8 x3, colours u8 x3, corners u16. Then a text of json: what each
// piece has besides its mesh (lights, where the sails turn, the animals' joints).
const fs = require("fs"), path = require("path"), root = path.join(__dirname, "../..");
global.window = global; global.THREE = require(process.env.THREE_JS || "three"); global.document = { createElement: () => ({ getContext: () => new Proxy({}, { get: () => () => ({ addColorStop() { }, data: [] }) }) }) };
const load = f => (0, eval)(fs.readFileSync(path.join(root, f), "utf8")); load("Web/homestead/rules.js"); load("Web/hunt/beasts.js"); load("Web/homestead/look.js"); load("Web/homestead/home.js"); load("Web/homestead/rooms.js"); load("Web/forge/rules.js"); load("Web/forge/arms.js"); load("Web/forge/moves.js");
const AR = global.ARMS; const H = global.HOMESTEAD, L = global.HL, V = global.HV, meshes = [], info = { pieces: [], beasts: [] };
function put(name, g) {
  if (!g.attributes) g = V.glue(g); const p = g.attributes.position.array, n = g.attributes.normal.array, c = g.attributes.color.array, ix = g.index ? Array.from(g.index.array) : Array.from({ length: p.length / 3 }, (_, i) => i), seen = new Map(), P = [], N = [], C = [], T = []; let lim = 0.01; for (const v of p) lim = Math.max(lim, Math.abs(v));
  const q = v => Math.round(v / lim * 32767), b = v => Math.max(-127, Math.min(127, Math.round(v * 127))), u = v => Math.max(0, Math.min(255, Math.round(v * 255)));
  for (const i of ix) { const a = [q(p[i * 3]), q(p[i * 3 + 1]), q(-p[i * 3 + 2])], m = [b(n[i * 3]), b(n[i * 3 + 1]), b(-n[i * 3 + 2])], k = [u(c[i * 3]), u(c[i * 3 + 1]), u(c[i * 3 + 2])], id = a.concat(m, k).join(); let at = seen.get(id); if (at === undefined) { at = P.length / 3; seen.set(id, at); P.push(...a); N.push(...m); C.push(...k); } T.push(at); }
  for (let i = 0; i < T.length; i += 3) { const t = T[i + 1]; T[i + 1] = T[i + 2]; T[i + 2] = t; }   // mirrored, so wound the other way
  if (P.length / 3 > 65535) throw new Error(name + " is too big"); meshes.push({ name, lim, P, N, C, T });
}
let seed = 20261225; const trees = V.treeShapes(() => (seed = (seed * 16807) % 2147483647) / 2147483647), flip = a => a ? [a[0], a[1], -a[2]] : null;
for (const k of Object.keys(L.M)) {
  const d = L.M[k](), o = { id: k }; if (d.tree !== undefined) { const s = trees[d.tree].clone(); s.scale(d.s, d.s, d.s); put(k, s); } else put(k, d.m); if (d.g && d.g.length) { put(k + ":glow", d.g); o.glow = true; } if (d.glass) { put(k + ":glass", d.glass); o.glass = true; }
  if (d.spin) { put(k + ":spin", d.spin.p); o.spin = flip(d.spin.at); } if (d.swing) { put(k + ":swing", d.swing.p); o.swing = flip(d.swing.at); } if (d.flame) o.flame = flip(d.flame); if (d.smoke) o.smoke = flip(d.smoke); o.lights = [].concat(...(d.lights || []).map(l => [l[0], l[1], -l[2], l[3]])); info.pieces.push(o);
}
put("soil", L.soil(false)); put("soil:wet", L.soil(true)); for (const c of H.ORDER) for (let s = 0; s < 5; s++) put(`crop:${c}:${s}`, L.crop(c, s)); for (const k of ["apple", "pear", "vine"]) { for (let s = 0; s < 4; s++) put(`fruit:${k}:${s}`, L.fruit(k, s / 3, 0)); put(`fruit:${k}:4`, L.fruit(k, 1, 1)); }
const rnd = Math.random; for (const [k, v] of [["hen", 4], ["duck", 1], ["sheep", 1], ["cow", 2], ["dog", 1], ["dove", 1]]) for (let i = 0; i < v; i++) {
  Math.random = () => (i + 0.5) / v; const b = new L.Beast(k), id = `beast:${k}:${i}`, o = { id: k, kind: i, speed: b.sp, dip: b.dip || 0, legs: [], head: flip(b.head.position.toArray()) }; let n = 0; if (b.hm) put(id + ":head", b.hm.geometry); b.legs.forEach((l, j) => { put(`${id}:leg${j}`, l.geometry); o.legs.push(l.position.x, l.position.y, -l.position.z); }); (b.wings || []).forEach((w, j) => put(`${id}:wing${j}`, w.geometry)); o.wings = (b.wings || []).length;
  const body = b.g.children.filter(c => c.isMesh && !b.legs.includes(c) && !(b.wings || []).includes(c) && c !== b.tail); if (b.tail) { put(id + ":tail", b.tail.geometry); o.tail = flip(b.tail.position.toArray()); } body.forEach(c => { if (n++) throw new Error("two bodies: " + k); put(id, c.geometry); }); info.beasts.push(o);
} Math.random = rnd;
put("smithy:patterns", AR.rack()); put("straw", AR.straw());
// the houses' floors, each one mesh (and its embers and candles, and its panes of daylight), and home.json: the plans, who's where, and what they say
const HL = global.HOMELIFE, HR = global.HR, home = { houses: [], places: [], outs: [], says: [], grace: [], books: HL.BOOKS.map(l => ({ lines: l })), bible: HL.BIBLE.map(l => ({ lines: l })), names: HL.ORDER.map(k => ({ id: k, name: HL.NAME[k] })), work: Object.keys(HL.WORK) };
for (const k in HL.HOUSES) { const fl = HL.HOUSES[k].map((F, n) => { const f = HR.floor(k, n); put(`home:${k}:${n}`, f.m); if (f.g) put(`home:${k}:${n}:glow`, f.g); put(`home:${k}:${n}:day`, f.d); return { name: F.name, w: F.w, d: F.d, h: f.h, door: F.door ? F.door[0] : 999, items: F.items.map(q => { const z = HL.KIND[q[0]], t = q[3] % 2; return { k: q[0], x: q[1], z: q[2], r: q[3], w: t ? z[1] : z[0], d: t ? z[0] : z[1], tall: z[2] }; }), walls: F.walls.map(q => ({ x: q[0], z: q[1], w: q[3] ? q[2] : 0.24, d: q[3] ? 0.24 : q[2] })), flames: [].concat(...f.flames.map(q => [q[0], q[1], -q[2]])), use: F.use.map(q => ({ k: q[0], x: q[1], z: q[2], r: q[3] || 0 })) }; }); home.houses.push({ id: k, floors: fl });
  for (const w in HL.PLACE[k]) for (const t in HL.PLACE[k][w]) { const q = HL.PLACE[k][w][t]; home.places.push({ house: k, who: w, when: t, fl: q[0], x: q[1], z: q[2], face: q[3], pose: q[4] }); } }
for (const w in HL.OUT) HL.OUT[w].forEach((q, i) => home.outs.push({ who: w, when: i ? "pm" : "am", kinds: q })); for (const w in HL.SAY) for (const k in HL.SAY[w]) for (const l of HL.SAY[w][k]) home.says.push({ who: w, key: k, lines: l }); for (const g of HL.GRACE) home.grace.push({ lines: g.map(q => typeof q === "string" ? { who: "", text: q } : { who: q[0], text: q[1] }) });
fs.writeFileSync(path.join(root, "Assets/Luminar/Resources/Homestead/home.json"), JSON.stringify(home));
function write(file, info) { const out = [Buffer.from("HOM1")], u32 = v => { const b = Buffer.alloc(4); b.writeUInt32LE(v); return b; }; out.push(u32(meshes.length));
for (const m of meshes) { const nm = Buffer.from(m.name, "ascii"), h = Buffer.alloc(2), f = Buffer.alloc(4); h.writeUInt16LE(nm.length); f.writeFloatLE(m.lim); out.push(h, nm, u32(m.P.length / 3), u32(m.T.length), f, Buffer.from(new Int16Array(m.P).buffer), Buffer.from(new Int8Array(m.N).buffer), Buffer.from(new Uint8Array(m.C).buffer), Buffer.from(new Uint16Array(m.T).buffer)); }
const js = Buffer.from(JSON.stringify(info)); out.push(u32(js.length), js); const all = Buffer.concat(out); fs.mkdirSync(path.dirname(path.join(root, file)), { recursive: true }); fs.writeFileSync(path.join(root, file), all); let c = new Set(); meshes.forEach(m => { for (let i = 0; i < m.C.length; i += 3) c.add((m.C[i] * 31 / 255 + .5 | 0) + "," + (m.C[i + 1] * 31 / 255 + .5 | 0) + "," + (m.C[i + 2] * 31 / 255 + .5 | 0)); });
console.log(file, meshes.length, "meshes", all.length, "bytes", c.size, "colours"); meshes.length = 0; }
write("Assets/Luminar/Resources/Homestead/pieces.bytes", info);
// the forge's weapons (Web/forge/arms.js): arm:<kind>:<b blade or head, g guard, w wrap, p pommel>:<shape>:<metal, or plain 0 / decorated 1>
for (const k of global.FORGE.KINDS) for (let s = 0; s < 3; s++) for (const [w, m] of [["b", 5], ["g", 2], ["w", 2], ["p", 2]]) { if (w === "w" && s) continue; for (let v = 0; v < m; v++) put(`arm:${k.id}:${w}:${s}:${v}`, AR.part(k.id, w, v, s)); }
write("Assets/Luminar/Resources/Forge/arms.bytes", { pieces: [], beasts: [] });
// and how each kind is carried and swung (Web/forge/moves.js)
{ const M = global.FMOVES, seven = a => a.concat(Array(7 - a.length).fill(0)); fs.writeFileSync(path.join(root, "Assets/Luminar/Resources/Forge/moves.json"), JSON.stringify({ kinds: Object.keys(M.M).map(k => { const m = M.M[k]; return { id: k, heft: m.heft, slide: m.slide || 0, rest: m.rest, blows: Object.keys(m.blows).map(b => Object.assign({ id: b }, m.blows[b])) }; }), ward: seven(M.WARD.two) }, null, 1)); }
