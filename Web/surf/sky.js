// The sky over each break, painted once into a picture wrapped round the world: its hour, its sun and its clouds. The same
// numbers and the same clouds as Assets/Luminar/Scripts/LuminarSurfSky.cs (keep the two in step).
(function (root) {
  // zen/hor: overhead and at the horizon; sun [x along the beach, up, out to sea], its colour; cover: how much cloud (0..1), lit and
  // shade its two sides; low: a bank along the horizon; light/amb: how strong the sun and the sky's light are; glit: sun on the water
  var HOURS = {
    thornwood: { name: "a misty morning", zen: 0x6fa3d8, hor: 0xf3e3cf, sun: [-0.55, 0.34, 0.76], sunCol: 0xffe2b0, cover: 0.42, lit: 0xfff6ea, shade: 0xb9c3d6, low: 0.5, light: 0.7, amb: 0.72, glit: 0.8 },
    saltmere: { name: "a bright afternoon", zen: 0x2f79cf, hor: 0xcfe8fa, sun: [0.42, 0.62, 0.66], sunCol: 0xfff4d6, cover: 0.46, lit: 0xffffff, shade: 0xa9bdd8, low: 0.35, light: 0.76, amb: 0.7, glit: 1 },
    sunfall: { name: "the golden hour", zen: 0x4a6fb4, hor: 0xffc98a, sun: [0.36, 0.15, 0.92], sunCol: 0xffc070, cover: 0.44, lit: 0xffd9a8, shade: 0xa0708e, low: 0.45, light: 0.82, amb: 0.62, glit: 1.7 },
    mistral: { name: "a storm rolling in", zen: 0x5c7186, hor: 0xc9d3d8, sun: [-0.45, 0.3, 0.84], sunCol: 0xfff0cc, cover: 0.72, lit: 0xe4e8ea, shade: 0x55636f, low: 0.8, light: 0.6, amb: 0.68, glit: 0.9 },
    elimpoint: { name: "high noon among the palms", zen: 0x1f74d4, hor: 0xc4f0f6, sun: [-0.3, 0.78, 0.55], sunCol: 0xfffbe6, cover: 0.34, lit: 0xffffff, shade: 0xb4cce4, low: 0.25, light: 0.84, amb: 0.74, glit: 1.2 },
    outerbank: { name: "first light on the open sea", zen: 0x3a5aa0, hor: 0xffc4a4, sun: [-0.62, 0.20, 0.76], sunCol: 0xffd0a0, cover: 0.5, lit: 0xffe0cc, shade: 0x7a7aa4, low: 0.6, light: 0.8, amb: 0.64, glit: 1.6 }
  };
  function hash(x, y) { var h = (Math.imul(x, 374761393) + Math.imul(y, 668265263)) | 0; h = Math.imul(h ^ (h >>> 13), 1274126177); return ((h ^ (h >>> 16)) >>> 0) / 4294967295; }
  function noise(x, y) { var i = Math.floor(x), j = Math.floor(y), u = x - i, v = y - j; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); var a = hash(i, j), b = hash(i + 1, j), c = hash(i, j + 1), d = hash(i + 1, j + 1); return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v; }
  function fbm(x, y, n) { var s = 0, a = 0.5, k = 0; for (; k < n; k++) { s += a * noise(x, y); x = x * 2.03 + 17.1; y = y * 2.03 + 9.2; a *= 0.5; } return s / (1 - Math.pow(0.5, n)); }
  function c01(v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
  function ss(a, b, v) { v = c01((v - a) / (b - a)); return v * v * (3 - 2 * v); }
  function rgb(h) { return [(h >> 16 & 255) / 255, (h >> 8 & 255) / 255, (h & 255) / 255]; }
  function mix(a, b, k) { return [a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k, a[2] + (b[2] - a[2]) * k]; }
  // W×H: once round (from +x toward out to sea), from the horizon (row 0) to straight up (last row)
  function paint(key, W, H) {
    var q = HOURS[key] || HOURS.saltmere, d = new Uint8Array(W * H * 4), zen = rgb(q.zen), hor = rgb(q.hor), sc = rgb(q.sunCol), lit = rgb(q.lit), sh = rgb(q.shade), L = Math.sqrt(q.sun[0] * q.sun[0] + q.sun[1] * q.sun[1] + q.sun[2] * q.sun[2]), S = [q.sun[0] / L, q.sun[1] / L, q.sun[2] / L];
    for (var y = 0; y < H; y++) for (var x = 0; x < W; x++) {
      var az = x / W * Math.PI * 2, el = Math.pow(y / (H - 1), 1.6) * Math.PI / 2, ce = Math.cos(el), dx = Math.cos(az) * ce, dy = Math.sin(el), dz = Math.sin(az) * ce, near = dx * S[0] + dy * S[1] + dz * S[2], a = Math.max(0, near);
      var c = mix(hor, zen, Math.pow(c01(dy * 1.25), 0.55)); c = mix(c, sc, Math.pow(a, 9) * 0.55 * (1 - 0.6 * dy) + Math.pow(a, 60) * 0.35);
      // the clouds lie on a flat ceiling, so they crowd together toward the horizon
      var px = dx / (dy + 0.13), pz = dz / (dy + 0.13), n = fbm(px * 0.85 + 3.7, pz * 0.85 + 11.3, 5), k = ss(1 - q.cover - 0.13, 1 - q.cover + 0.2, n) * ss(0.015, 0.12, dy);
      var toSun = fbm(px * 0.85 + 3.7 + S[0] * 0.28, pz * 0.85 + 11.3 + S[2] * 0.28, 4), thick = c01((n - (1 - q.cover)) * 2.6), light = c01(0.62 + (n - toSun) * 3.2 - thick * 0.42), cc = mix(sh, lit, light); cc = mix(cc, sc, Math.pow(a, 5) * 0.5 * (1 - thick * 0.6));
      c = mix(c, cc, k * 0.94);
      // the bank along the horizon, heaped up
      var hb = 0.045 + 0.13 * q.low * fbm(az * 3.1 + 40, 2.5, 4) + 0.03 * fbm(az * 13 + 7, 5.5, 3), b = ss(hb + 0.012, hb - 0.012, dy) * ss(-0.01, 0.03, dy) * q.low; c = mix(c, mix(mix(sh, hor, 0.45), lit, ss(hb * 0.3, hb, dy) * 0.75 + 0.2 * Math.pow(a, 4)), b * 0.85);
      c = mix(c, hor, 0.75 * Math.exp(-dy * 26)); if (near > 0.9993) c = mix(c, [1, 1, 0.94], ss(0.9993, 0.9997, near) * (1 - k * 0.8));
      var i = (y * W + x) * 4; d[i] = 255 * c01(c[0]); d[i + 1] = 255 * c01(c[1]); d[i + 2] = 255 * c01(c[2]); d[i + 3] = 255;
    }
    return d;
  }
  root.SurfSky = { HOURS: HOURS, paint: paint, noise: noise, fbm: fbm };
})(typeof window !== "undefined" ? window : global);
