// The demons for Unity: the browser game's own rigged hides (Web/arena/hides.js, copied out of 3dlumi) written to
// Assets/Luminar/Resources/Demons/demons.bytes.   node Tools/art/demons.js
// Layout (little-endian): "DEM1", how many; each: name (u16 length, ascii); joints u8, each: name, parent i8, at f32 x3; points u32, corners u32,
// scale f32; points i16 x3, normals i8 x3, colours u8 x3, joints u8 x4, weights u8 x4, corners u16; head f32 x3; then lists, each with its count u8:
// eyes (at x3, r, joint u8); glowing spots (at x3, r, colour u32, joint u8); drips (at x3, length, colour u32, joint u8, lit u8); wing: 0 or 1, and
// at y, z, size, joint u8. Everything is in Unity's sense: x turned over, corners wound the other way.
const fs = require("fs"), path = require("path"), root = path.join(__dirname, "../..");
const D2 = new Function(fs.readFileSync(path.join(root, "Web/arena/hides.js"), "utf8") + ";return DEMON2_DATA")(), out = [];
const u8 = v => out.push(Buffer.from([v & 255])), num = (n, f) => v => { const b = Buffer.alloc(n); b[f](v); out.push(b); }, u16 = num(2, "writeUInt16LE"), i16 = num(2, "writeInt16LE"), u32 = num(4, "writeUInt32LE"), f32 = num(4, "writeFloatLE"), str = s => { u16(s.length); out.push(Buffer.from(s, "ascii")); };
const bin = (s, T) => { const b = Buffer.from(s, "base64"); return new T(Uint8Array.from(b).buffer); }, at = p => { f32(-p[0]); f32(p[1]); f32(p[2]); };
out.push(Buffer.from("DEM1")); u32(Object.keys(D2).length);
for (const k of Object.keys(D2)) {
  const D = D2[k], J = D.bones.map(b => b[0]), j = n => Math.max(0, J.indexOf(n)), P = bin(D.p, Int16Array), Q = bin(D.q, Int8Array), C = bin(D.c, Uint8Array), I = D.i32 ? bin(D.i, Uint32Array) : bin(D.i, Uint16Array), JI = bin(D.j, Uint8Array), W = bin(D.w, Uint8Array); if (P.length / 3 > 65535) throw Error("too big");
  str(k); u8(J.length); for (const [n, p, a] of D.bones) { str(n); u8(p ? j(p) : -1); at(a); } u32(P.length / 3); u32(I.length); f32(D.s);
  for (let i = 0; i < P.length; i += 3) { i16(-P[i]); i16(P[i + 1]); i16(P[i + 2]); } for (let i = 0; i < Q.length; i += 3) { u8(-Q[i]); u8(Q[i + 1]); u8(Q[i + 2]); } out.push(Buffer.from(C), Buffer.from(JI), Buffer.from(W)); for (let i = 0; i < I.length; i += 3) { u16(I[i]); u16(I[i + 2]); u16(I[i + 1]); }
  at(D.head); u8(D.eyes.length); for (const e of D.eyes) { at(e); f32(e[3]); u8(j(e[4] || "head")); } u8(D.glows.length); for (const e of D.glows) { at(e); f32(e[3]); u32(e[4]); u8(j(e[5] || "head")); }
  u8(D.drips.length); for (const e of D.drips) { at(e); f32(e[3]); u32(e[4]); u8(j(e[5] || "head")); u8(e[6] ? 1 : 0); } u8(D.wings ? 1 : 0); if (D.wings) { f32(D.wings.y); f32(D.wings.z); f32(D.wings.s); u8(j(D.wings.bone || "chest")); }
}
const b = Buffer.concat(out), f = path.join(root, "Assets/Luminar/Resources/Demons/demons.bytes"); fs.mkdirSync(path.dirname(f), { recursive: true }); fs.writeFileSync(f, b); console.log("demons.bytes", b.length);
