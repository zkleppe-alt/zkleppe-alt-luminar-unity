// The boards: shapes, how each rides, colours and designs. The same numbers as Assets/Luminar/Scripts/LuminarSurfBoards.cs
// (keep the two in step). A design is a formula over the deck in metres (x across, z toward the nose), so it's the same
// everywhere and never stretched.
(function (root) {
  function c01(v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
  // len/N: length and how much of it is ahead of his feet; hw half width, wp where it's widest; np, nq the nose's curve;
  // tr how wide the tail ends, tp its curve; notch a swallow tail; rock the nose's lift; fins [x, z from the tail, size]
  var SHAPES = [
    { key: "pilgrim", name: "The Pilgrim", kind: "all-rounder, 7'6\"", line: "Does everything well, on any wave.", sig: "He kneels over his planted sword and lets the wave carry him.", len: 2.30, N: 1.18, hw: 0.300, wp: 0.00, np: 2.3, nq: 0.75, tr: 0.50, tp: 2.6, notch: 0, rock: 0.13, fins: [[0, 0.17, 1], [0.16, 0.34, 1], [-0.16, 0.34, 1]],
      small: 1, big: 1, turn: 1, air: 1, hang: 1, ease: 1 },
    { key: "squire", name: "The Squire", kind: "shortboard, 6'2\"", line: "Quick as a page boy. Snappy turns, the highest airs.", sig: "Sword held high, two full turns, like a knight at his dubbing.", len: 1.88, N: 0.98, hw: 0.245, wp: 0.02, np: 2.0, nq: 0.85, tr: 0.46, tp: 2.4, notch: 0, rock: 0.15, fins: [[0, 0.10, 0.9], [0.13, 0.26, 0.9], [-0.13, 0.26, 0.9]],
      small: 0.96, big: 1, turn: 1.2, air: 1.15, hang: 0.7, ease: 0.9 },
    { key: "loaves", name: "Loaves & Fish", kind: "fish, 5'8\"", line: "Makes a feast of small waves. Skittish on the giants.", sig: "Three quick spins, and the sea gives up its fish all round you.", len: 1.73, N: 0.88, hw: 0.275, wp: 0.06, np: 2.6, nq: 0.62, tr: 0.66, tp: 2.2, notch: 0.17, rock: 0.08, fins: [[0.13, 0.22, 1.25], [-0.13, 0.22, 1.25]],
      small: 1.18, big: 0.88, turn: 1.1, air: 1.05, hang: 0.8, ease: 1 },
    { key: "jonah", name: "The Jonah", kind: "longboard, 9'4\"", line: "Big, calm and patient. Made for hanging ten.", sig: "He hangs ten, and something very big jumps over him.", len: 2.84, N: 1.56, hw: 0.300, wp: 0.05, np: 3.4, nq: 0.50, tr: 0.60, tp: 3.0, notch: 0, rock: 0.09, fins: [[0, 0.26, 1.7]],
      small: 1.08, big: 0.92, turn: 0.78, air: 0.82, hang: 1.8, ease: 1.6 },
    { key: "goliath", name: "The Goliath", kind: "big-wave gun, 9'8\"", line: "For facing giants. Fast and sure at Mistral, slow on ripples.", sig: "He leaps, and comes down on the wave like the giant falling.", len: 2.95, N: 1.55, hw: 0.262, wp: 0.12, np: 1.8, nq: 0.95, tr: 0.13, tp: 1.9, notch: 0, rock: 0.17, fins: [[0, 0.24, 1.15], [0.12, 0.46, 1.05], [-0.12, 0.46, 1.05]],
      small: 0.84, big: 1.2, turn: 0.86, air: 0.95, hang: 1, ease: 1.2 }
  ];
  var COLORS = [["cream", "Cream", 0xf6e6b4], ["white", "White", 0xf6f8fa], ["royal", "Royal blue", 0x24448c], ["crimson", "Crimson", 0xb23a2c], ["gold", "Gold", 0xe0a934], ["forest", "Forest", 0x2f6b45], ["sea", "Sea", 0x33a6b0], ["violet", "Violet", 0x6a4596], ["sunset", "Sunset", 0xe87b3e], ["night", "Night", 0x1c2230]];
  // lock: a flag that opens it
  var DESIGNS = [["cross", "Pilgrim's Cross"], ["plain", "Plain"], ["crusade", "Crusader"], ["stripes", "Pinstripes"], ["halves", "Halves"], ["chevrons", "Chevrons"], ["sunrise", "Sunrise"], ["swell", "Rolling Swell"],
    ["scales", "Dragon Scales", "surf:dragon", "slay the Barrel Dragon"], ["shield", "Champion's Shield", "surf:champ", "win a contest Final"],
    ["ichthys", "Ichthys", "surf:road:4", "earn 4 stars"], ["fire", "Tongues of Fire", "surf:road:9", "earn 9 stars"], ["crown", "The Crown", "surf:road:15", "earn 15 stars"]];
  function shape(k) { for (var i = 0; i < SHAPES.length; i++) if (SHAPES[i].key === k) return SHAPES[i]; return SHAPES[0]; }
  function color(k) { for (var i = 0; i < COLORS.length; i++) if (COLORS[i][0] === k) return COLORS[i][2]; return COLORS[0][2]; }
  function half(b, z) {   // half the width at z
    var T = b.len - b.N, q;
    if (z > b.wp) { q = (z - b.wp) / (b.N - b.wp); return b.hw * Math.pow(Math.max(0, 1 - Math.pow(c01(q), b.np)), b.nq) + 0.006; }
    q = c01((b.wp - z) / (T + b.wp)); return b.hw * (1 - (1 - b.tr) * Math.pow(q, b.tp));
  }
  function rock(b, z) { var T = b.len - b.N; return b.rock * Math.pow(Math.max(0, z - 0.25 * b.N) / (0.75 * b.N), 2) + 0.035 * Math.pow(Math.max(0, -z - 0.45 * T) / (0.55 * T), 2); }
  function band(d, w) { return c01((w - Math.abs(d)) / 0.006 + 0.5); }        // 1 within w of a line, soft at the edge
  function bar(x, z, cx, cz, hx, hz) { return Math.min(band(x - cx, hx), band(z - cz, hz)); }
  function cross(x, z, cx, cz, r, w) { return Math.max(bar(x, z, cx, cz, w, r), bar(x, z, cx, cz, r, w)); }
  function ink(design, b, x, z) {   // how much of the second colour lies here, 0..1
    var T = b.len - b.N, h = half(b, z), k = 0, a = Math.abs(x), i, q;
    if (design === "cross") return Math.max(bar(x, z, 0, -0.18 * b.len + 0.12, 0.022, b.len * 0.26), bar(x, z, 0, b.N * 0.55, 0.026, 0.17), bar(x, z, 0, b.N * 0.55 + 0.06, 0.115, 0.026));
    if (design === "crusade") {
      q = b.N * 0.42; k = Math.max(band(x, 0.036), band(z - q, 0.036));
      for (i = 0; i < 4; i++) k = Math.max(k, cross(x, z, (i & 1 ? 1 : -1) * b.hw * 0.5, q + (i & 2 ? 1 : -1) * 0.2, 0.062, 0.017)); return k;
    }
    if (design === "stripes") return Math.max(band(a - (h - 0.035), 0.007), band(a - (h - 0.06), 0.003), band(x, 0.006));
    if (design === "halves") return c01(x / 0.006 + 0.5);
    if (design === "chevrons") { q = z + a * 0.9; for (i = 0; i < 4; i++) k = Math.max(k, band(q - (b.N * 0.62 - i * 0.19), 0.05 - i * 0.008)); return k; }
    if (design === "sunrise") {   // rays from the rising sun at the tail
      var dx = x, dz = z + T - 0.12 * b.len, r = Math.sqrt(dx * dx + dz * dz); if (r < 0.15) return c01((0.13 - r) / 0.006 + 0.5); if (r < 0.17) return 0;
      q = Math.atan2(dx, dz) / (Math.PI / 9); return c01((0.25 - Math.abs(q - Math.round(q))) * r * 0.35 / 0.006 + 0.5);
    }
    if (design === "swell") { for (i = 0; i < 4; i++) { q = z + T - (0.2 + i * 0.13) * b.len - 0.045 * Math.sin(x * 15 + i * 1.7); k = Math.max(k, i === 0 ? c01(-q / 0.006 + 0.5) : band(q, 0.036 - i * 0.008)); } return k; }
    if (design === "scales") {   // rows of scales, each with a dark rim and a lit heart
      var S = 0.115, row = Math.floor(z / (S * 0.62)), best = 9, rr, oz, ox; for (i = 1; i >= 0; i--) { rr = row + i; oz = rr * S * 0.62; ox = (rr & 1 ? S * 0.5 : 0); q = x - ox; q -= Math.round(q / S) * S; r = Math.sqrt(q * q + (z - oz) * (z - oz) * 0.9); if (r < S * 0.6) { best = r; break; } }
      return best > 8 ? 1 : c01((best - S * 0.47) / 0.006 + 0.5);
    }
    if (design === "ichthys") {   // the old sign of the fish, swimming up the board
      for (i = 0; i < 3; i++) { q = (z - (b.N * 0.72 - i * b.len * 0.29) + b.len * 0.25) / (b.len * 0.25); if (q < 0 || q > 1) continue; k = Math.max(k, band(a - b.hw * 0.36 * Math.abs(Math.sin(Math.PI * Math.pow(q, 0.8) * 1.24 - 0.76)), 0.0105)); } return k;
    }
    if (design === "fire") {   // tongues of flame up from the tail, a second row burning inside the first
      q = (z + T) / b.len; var f1 = 0.30 + 0.17 * Math.pow(Math.abs(Math.cos(x * 15.5)), 1.6) + 0.05 * Math.cos(x * 31 + 0.6), f2 = f1 * 0.6 - 0.02; return Math.min(1, Math.max(0, Math.min((f1 - q) / 0.004 + 0.5, 1) - c01((f2 - q) / 0.004 + 0.5) + c01((f2 * 0.52 - q) / 0.004 + 0.5)));
    }
    if (design === "crown") {   // a crown with three points and its jewels, and a border
      q = z - b.N * 0.34; var top = 0.035 + 0.115 * Math.pow(Math.abs(Math.cos(x / 0.135 * Math.PI)), 1.7); k = a < 0.135 && q > -0.06 ? c01((top - q) / 0.006 + 0.5) * c01((q + 0.06) / 0.006 + 0.5) * c01((0.135 - a) / 0.006 + 0.5) : 0;
      for (i = -1; i < 2; i++) { var jx = x - i * 0.085, jz = q + 0.018; k = Math.min(k, 1 - c01((0.015 - Math.sqrt(jx * jx + jz * jz)) / 0.006 + 0.5)); var bx = x - i * 0.135, bz = q - 0.168; k = Math.max(k, c01((0.017 - Math.sqrt(bx * bx + bz * bz)) / 0.006 + 0.5)); }
      return Math.max(k, band(a - (h - 0.022), 0.012), band(a - (h - 0.044), 0.004));
    }
    if (design === "shield") {   // his shield amidships, a cross on it, and a border
      q = (z - b.N * 0.2) / 1.45; a /= 1.45; x /= 1.45; h /= 1.45; var w = q > 0 ? 0.15 : 0.15 * Math.sqrt(Math.max(0, 1 - Math.pow(-q / 0.24, 2.2))), inS = q < 0.15 && q > -0.24 ? c01((w - a) / 0.006 + 0.5) : 0, inn = q < 0.127 && q > -0.215 ? c01((w - 0.024 - a) / 0.006 + 0.5) : 0;
      return Math.max(inS - inn, inn * Math.max(band(x, 0.017), band(q - 0.02, 0.017)), band(a - (h - 0.022), 0.012));
    }
    return 0;
  }
  // a picture of the deck, nose up; clip: see-through outside the board (for the menu)
  function paint(cfg, w, h, clip) {
    var b = shape(cfg.shape), cv = document.createElement("canvas"); cv.width = w; cv.height = h; var x2 = cv.getContext("2d"), im = x2.createImageData(w, h), d = im.data, A = color(cfg.base), B = color(cfg.second), T = b.len - b.N;
    var sc = clip ? b.len / (h - 4) : 0;
    for (var j = 0; j < h; j++) for (var i = 0; i < w; i++) {
      var x = clip ? (i + 0.5 - w / 2) * sc : ((i + 0.5) / w - 0.5) * 2 * b.hw, z = clip ? b.N - (j - 1.5) * sc : b.N - (j + 0.5) / h * b.len, f = ink(cfg.design, b, x, z), k = (j * w + i) * 4;
      for (var c = 0; c < 3; c++) { var s = 16 - c * 8; d[k + c] = ((A >> s) & 255) * (1 - f) + ((B >> s) & 255) * f; }
      var al = 1; if (clip) { var hh = half(b, z); al = z > b.N || z < -T ? 0 : c01((hh - Math.abs(x)) / sc + 0.5); if (b.notch && z < -T + b.notch * (1 - Math.abs(x) / Math.max(0.01, hh))) al = 0; if (al > 0 && hh - Math.abs(x) < sc * 1.6) for (c = 0; c < 3; c++) d[k + c] *= 0.72; }
      d[k + 3] = 255 * al;
    }
    x2.putImageData(im, 0, 0); return cv;
  }
  root.SurfBoards = { SHAPES: SHAPES, COLORS: COLORS, DESIGNS: DESIGNS, shape: shape, color: color, half: half, rock: rock, ink: ink, paint: paint };
})(typeof window !== "undefined" ? window : global);
