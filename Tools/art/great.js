// The eight great weapons and the Sword of the Spirit (Web/forge/masters.js) for Unity: their meshes to Assets/Luminar/Resources/Forge/great.bytes
// (laid out as homestead.js has it), and what glows, turns, burns and falls from them, and their names, to greatarms.json.
//   THREE_JS=<path to three r128's three.min.js> node Tools/art/great.js
const fs = require("fs"), path = require("path"), root = path.join(__dirname, "../..");
global.window = global; global.THREE = require(process.env.THREE_JS || "three"); global.document = { createElement: () => ({ getContext: () => new Proxy({}, { get: () => () => ({ addColorStop() { }, data: [] }) }) }) };
const load = f => (0, eval)(fs.readFileSync(path.join(root, f), "utf8")); ["Web/homestead/rules.js", "Web/hunt/beasts.js", "Web/homestead/look.js", "Web/forge/rules.js", "Web/forge/arms.js", "Web/forge/masters.js"].forEach(load);
const MA = global.MASTERS, meshes = [], info = { arms: [] };
function put(name, g) {
  const p = g.attributes.position.array, n = g.attributes.normal.array, c = g.attributes.color.array, ix = g.index ? Array.from(g.index.array) : Array.from({ length: p.length / 3 }, (_, i) => i), seen = new Map(), P = [], N = [], C = [], T = []; let lim = 0.01; for (const v of p) lim = Math.max(lim, Math.abs(v));
  const q = v => Math.round(v / lim * 32767), b = v => Math.max(-127, Math.min(127, Math.round(v * 127))), u = v => Math.max(0, Math.min(255, Math.round(v * 255)));
  for (const i of ix) { const a = [q(p[i * 3]), q(p[i * 3 + 1]), q(-p[i * 3 + 2])], m = [b(n[i * 3]), b(n[i * 3 + 1]), b(-n[i * 3 + 2])], k = [u(c[i * 3]), u(c[i * 3 + 1]), u(c[i * 3 + 2])], id = a.concat(m, k).join(); let at = seen.get(id); if (at === undefined) { at = P.length / 3; seen.set(id, at); P.push(...a); N.push(...m); C.push(...k); } T.push(at); }
  for (let i = 0; i < T.length; i += 3) { const t = T[i + 1]; T[i + 1] = T[i + 2]; T[i + 2] = t; }
  if (P.length / 3 > 65535) throw new Error(name + " is too big"); meshes.push({ name, lim, P, N, C, T }); return P.length / 3;
}
const role = m => m.type === "MeshBasicMaterial" ? (m.map ? null : m.opacity < 0.5 ? "veil" : "glow") : m.type === "MeshLambertMaterial" ? (m.side === THREE.DoubleSide ? "wood" : "rock") : { 0x2a1a04: "gold", 0x4a4436: "down" }[m.emissive.getHex()] || "metal";
const r4 = v => Math.round(v * 1e4) / 1e4, hex = c => c.getHex();
for (const id of Object.keys(MA.LIST).concat("spirit")) {
  const G = MA.make(id, 3), L = id === "spirit" ? MA.SPIRIT : MA.LIST[id], o = { id, node: L.node || "", name: L.name, line: L.line, verse: L.verse, reference: L.ref, gift: L.gift[0], does: L.gift[1], trail: L.trail, parts: [], halos: [], moves: [], fires: [], arcs: 0 }; let pts = 0; G.updateMatrixWorld(true);
  for (const c of G.children) {
    if (c.isSprite) { if (c.p !== undefined) { if (Math.abs(c.p % 0.21) < 1e-6 || o.fires.length === 0) o.fires.push(0, r4(c.y0), r4(-c.z0)); continue; } const q = c.material.color.getHex(); o.halos.push({ at: [r4(c.position.x), r4(c.position.y), r4(-c.position.z)], size: c.size, alpha: c.base, colour: q }); continue; }
    if (c.isLine) { o.arcs++; continue; }
    if (c.isMesh) { const w = role(c.material); if (!w || (c === G.children[0] && w === "wood")) continue; pts += put(`${id}:${w}`, c.geometry); o.parts.push(w); continue; }
    if (c.isGroup) { const m = c.children[0]; G.tick(1, 0); const spin = m.rotation.y, bob = m.position.y / Math.sin(1.7), i = o.moves.length, w = role(m.material), q = c.quaternion; pts += put(`${id}:move${i}`, m.geometry); o.moves.push({ part: w, at: [r4(c.position.x), r4(c.position.y), r4(-c.position.z)], turn: [r4(-q.x), r4(-q.y), r4(q.z), r4(q.w)], spin: r4(-spin * 180 / Math.PI), bob: r4(bob) }); }
  }
  const a = G.aura; o.aura = { kind: a.kind, colour: a.col, lo: a.y[0], hi: a.y[1], z: -(a.z || 0), both: !!a.both }; info.arms.push(o); console.log(id, pts, "points", o.parts.join(" "), "halos", o.halos.length, "moves", o.moves.length, "fires", o.fires.length / 3, "arcs", o.arcs);
}
const out = [], num = (n, f) => v => { const b = Buffer.alloc(n); b[f](v); out.push(b); }, u32 = num(4, "writeUInt32LE"), u16 = num(2, "writeUInt16LE"), f32 = num(4, "writeFloatLE"); out.push(Buffer.from("HOM1")); u32(meshes.length);
for (const m of meshes) { const n = Buffer.from(m.name, "ascii"); u16(n.length); out.push(n); u32(m.P.length / 3); u32(m.T.length); f32(m.lim); out.push(Buffer.from(Int16Array.from(m.P).buffer), Buffer.from(Int8Array.from(m.N).buffer), Buffer.from(Uint8Array.from(m.C).buffer), Buffer.from(Uint16Array.from(m.T).buffer)); }
const j = Buffer.from(JSON.stringify({ pieces: [], beasts: [] })); u32(j.length); out.push(j); const all = Buffer.concat(out); fs.writeFileSync(path.join(root, "Assets/Luminar/Resources/Forge/great.bytes"), all); fs.writeFileSync(path.join(root, "Assets/Luminar/Resources/Forge/greatarms.json"), JSON.stringify(info, null, 1)); console.log("great.bytes", all.length);
