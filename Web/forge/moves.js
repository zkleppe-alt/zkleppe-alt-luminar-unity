// How each kind of weapon is carried and swung. Unity has the same numbers (Tools/art/homestead.js writes them to Resources/Forge/moves.json)
// and the same sums (Assets/Luminar/Forge/LuminarSwing.cs).
//   A POSE   where the middle of his right fist is and which way the weapon points from it, in his own space (x his left, y up, z before
//            him, metres), and for two hands how far up the weapon the left one holds: [x, y, z, dx, dy, dz, left].
//   A BLOW   drawn back, landing, and through; turn: the axis its edge swings about; side: which way his body winds (+ his right); deep:
//            how much further he goes down with it (metres).
//   SLIDE    how far down from its middle he holds it (the staff, by its lower third).
//   HEFT     0 light, 1 heavy. What weight does (from how games with weight in them are animated): a light weapon starts at once and is led by
//            the arm; a heavy one takes a long pull back, hangs there, and is led by hips and shoulders, its head trailing the hands; it
//            stops hard on what it strikes, carries on well past, takes his knees with it, and is slow to come back.
(function (root) {
  "use strict";
  var X = [1, 0, 0], Y = [0, 1, 0], YB = [0, -1, 0], D = [0.72, 0.69, 0], M = {
    sword: { heft: 0.15, rest: [-0.33, 0.98, 0.30, 0.10, 0.30, 0.95, 0], blows: {
      cut: { back: [-0.40, 1.36, 0.16, -0.22, 0.80, -0.56, 0.00], land: [-0.17, 1.24, 0.48, 0.06, 0.10, 0.99, 0.00], through: [0.02, 1.06, 0.40, 0.74, -0.38, 0.55, 0.00], turn: D, side: 1 },
      back: { back: [0.04, 1.26, 0.40, 0.76, 0.50, -0.16, 0.00], land: [-0.13, 1.22, 0.50, 0.10, 0.08, 0.99, 0.00], through: [-0.42, 1.10, 0.36, -0.84, -0.20, 0.50, 0.00], turn: YB, side: -0.8 },
      down: { back: [-0.32, 1.58, 0.12, -0.08, 0.72, -0.69, 0.00], land: [-0.17, 1.16, 0.52, 0.03, 0.04, 1.00, 0.00], through: [-0.12, 0.94, 0.46, 0.12, -0.58, 0.80, 0.00], turn: X, side: 0.6 },
      whirl: { back: [-0.42, 1.20, 0.18, -0.72, 0.30, -0.62, 0.00], land: [-0.22, 1.14, 0.50, -0.12, 0.00, 0.99, 0.00], through: [-0.02, 1.10, 0.48, 0.74, -0.06, 0.67, 0.00], turn: Y, side: 0.9, deep: 0.04 } } },
    axe: { heft: 0.3, rest: [-0.33, 0.98, 0.28, -0.04, 0.72, 0.69, 0], blows: {
      chop: { back: [-0.36, 1.46, 0.14, -0.12, 0.76, -0.64, 0], land: [-0.21, 1.20, 0.49, 0.03, 0.16, 0.99, 0], through: [-0.08, 1.02, 0.42, 0.34, -0.48, 0.81, 0], turn: X, side: 0.7 },
      backhand: { back: [0.04, 1.24, 0.40, 0.80, 0.46, -0.10, 0], land: [-0.14, 1.22, 0.50, 0.10, 0.10, 0.99, 0], through: [-0.42, 1.16, 0.36, -0.86, 0.06, 0.42, 0], turn: YB, side: -0.7 },
      hew: { back: [-0.30, 1.62, 0.12, -0.06, 0.70, -0.71, 0], land: [-0.17, 1.12, 0.52, 0.02, 0.02, 1.00, 0], through: [-0.13, 0.88, 0.45, 0.08, -0.66, 0.75, 0], turn: X, side: 0.5, deep: 0.03 },
      split: { back: [-0.28, 1.70, 0.08, -0.05, 0.72, -0.69, 0], land: [-0.15, 1.04, 0.54, 0.00, -0.08, 1.00, 0], through: [-0.14, 0.78, 0.50, 0.05, -0.74, 0.67, 0], turn: X, side: 0.4, deep: 0.12 } } },
    mace: { heft: 0.62, rest: [-0.31, 1.10, 0.29, -0.28, 0.93, -0.06, 0], blows: {
      crush: { back: [-0.35, 1.52, 0.03, -0.10, 0.50, -0.86, 0], land: [-0.20, 1.17, 0.49, 0.02, 0.08, 1.00, 0], through: [-0.09, 0.97, 0.38, 0.22, -0.66, 0.72, 0], turn: X, side: 1 },
      backhand: { back: [0.06, 1.26, 0.40, 0.76, 0.58, -0.20, 0], land: [-0.12, 1.20, 0.50, 0.08, 0.10, 0.99, 0], through: [-0.43, 1.20, 0.33, -0.84, 0.30, 0.36, 0], turn: YB, side: -0.9 },
      knell: { back: [-0.30, 1.68, 0.06, -0.04, 0.60, -0.80, 0], land: [-0.17, 1.10, 0.52, 0.02, 0.00, 1.00, 0], through: [-0.12, 0.86, 0.44, 0.08, -0.68, 0.73, 0], turn: X, side: 0.6, deep: 0.04 },
      ram: { back: [-0.34, 1.64, 0.02, -0.10, 0.62, -0.78, 0], land: [-0.16, 1.14, 0.54, 0.02, 0.02, 1.00, 0], through: [-0.10, 0.86, 0.47, 0.12, -0.70, 0.70, 0], turn: X, side: 0.9, deep: 0.08 } } },
    longsword: { heft: 0.7, rest: [-0.05, 1.10, 0.40, 0.06, 0.80, 0.60, -0.15], blows: {
      sweep: { back: [-0.25, 1.24, 0.40, -0.66, 0.50, -0.56, -0.15], land: [-0.03, 1.18, 0.50, -0.05, 0.02, 1.00, -0.15], through: [0.06, 1.13, 0.50, 0.93, -0.06, 0.20, -0.15], turn: Y, side: 1 },
      "return": { back: [0.10, 1.20, 0.44, 0.82, 0.36, -0.44, -0.15], land: [-0.03, 1.18, 0.50, 0.05, 0.00, 1.00, -0.15], through: [-0.20, 1.12, 0.46, -0.94, -0.12, 0.10, -0.15], turn: YB, side: -1 },
      cleave: { back: [-0.04, 1.63, 0.28, -0.04, 0.58, -0.81, -0.15], land: [0.00, 1.17, 0.50, 0.00, 0.12, 0.99, -0.15], through: [0.00, 1.02, 0.41, 0.04, -0.54, 0.84, -0.15], turn: X, side: 0.4 },
      great: { back: [-0.18, 1.42, 0.38, -0.36, 0.76, -0.54, -0.15], land: [-0.03, 1.18, 0.51, 0.02, 0.02, 1.00, -0.15], through: [0.03, 1.04, 0.46, 0.74, -0.50, 0.44, -0.15], turn: D, side: 1.3 } } },
    hammer: { heft: 1, rest: [-0.11, 1.17, 0.37, -0.44, 0.88, 0.14, -0.24], blows: {
      haymaker: { back: [-0.30, 1.14, 0.34, -0.74, 0.42, -0.52, -0.24], land: [-0.06, 1.04, 0.54, -0.08, 0.02, 1.00, -0.22], through: [0.08, 1.08, 0.56, 0.84, 0.02, 0.54, -0.22], turn: Y, side: 0.85 },
      backswing: { back: [0.15, 1.00, 0.53, 0.82, -0.30, 0.18, -0.22], land: [-0.04, 1.10, 0.54, 0.06, 0.10, 0.99, -0.22], through: [-0.20, 1.36, 0.46, -0.70, 0.68, 0.16, -0.24], turn: [-0.28, -0.95, 0.08], side: -0.9 },
      hammerfall: { back: [-0.05, 1.68, 0.36, -0.10, 0.56, -0.82, -0.22], land: [-0.03, 1.06, 0.56, 0.00, -0.04, 1.00, -0.18], through: [-0.03, 0.86, 0.56, 0.04, -0.58, 0.82, -0.16], turn: X, side: 0.5, deep: 0.05 },
      quake: { back: [-0.04, 1.70, 0.34, -0.04, 0.78, -0.62, -0.22], land: [-0.02, 0.66, 0.60, 0.00, -0.62, 0.78, -0.18], through: [-0.02, 0.63, 0.60, 0.00, -0.66, 0.75, -0.18], turn: X, side: 0.3, deep: 0.22 } } },
    spear: { heft: 0.35, rest: [-0.27, 1.06, 0.20, 0.16, 0.94, 0.28, 0.32], blows: {
      thrust: { back: [-0.30, 1.14, 0.06, 0.44, 0.06, 0.90, 0.36], land: [-0.20, 1.22, 0.44, 0.10, 0.02, 1.00, 0.12], through: [-0.20, 1.21, 0.40, 0.10, 0.01, 1.00, 0.15], turn: X, side: 1.1 },
      low: { back: [-0.32, 1.10, 0.05, 0.42, 0.16, 0.90, 0.36], land: [-0.24, 1.08, 0.46, 0.08, -0.20, 0.97, 0.14], through: [-0.25, 1.06, 0.43, 0.06, -0.22, 0.97, 0.16], turn: X, side: 1.1, deep: 0.04 },
      haft: { back: [-0.16, 1.16, 0.38, 0.86, 0.20, 0.30, 0.32], land: [-0.27, 1.16, 0.44, 0.22, 0.02, 0.97, 0.28], through: [-0.34, 1.14, 0.42, -0.20, -0.05, 0.97, 0.26], turn: YB, side: -0.9 },
      skewer: { back: [-0.34, 1.16, -0.04, 0.34, 0.05, 0.94, 0.38], land: [-0.18, 1.20, 0.52, 0.06, 0.00, 1.00, 0.12], through: [-0.18, 1.18, 0.50, 0.06, -0.02, 1.00, 0.13], turn: X, side: 1.3, deep: 0.08 } } },
    staff: { heft: 0.25, slide: 0.45, rest: [-0.08, 1.12, 0.38, -0.16, 0.86, 0.48, -0.24], blows: {
      strike: { back: [-0.24, 1.24, 0.38, -0.62, 0.52, -0.58, -0.24], land: [-0.12, 1.20, 0.57, -0.06, 0.04, 1.00, -0.24], through: [0.00, 1.16, 0.56, 0.62, -0.08, 0.78, -0.24], turn: Y, side: 1 },
      back: { back: [0.05, 1.20, 0.52, 0.80, 0.34, 0.20, -0.24], land: [-0.15, 1.18, 0.56, 0.14, 0.04, 0.98, -0.24], through: [-0.18, 1.18, 0.56, -0.56, 0.02, 0.82, -0.24], turn: YB, side: -0.8 },
      lift: { back: [-0.14, 1.02, 0.50, 0.24, -0.80, 0.55, -0.24], land: [-0.06, 1.16, 0.56, 0.04, -0.02, 1.00, -0.24], through: [-0.05, 1.38, 0.48, -0.10, 0.88, 0.46, -0.24], turn: [-1, 0, 0], side: -0.4 },
      crack: { back: [-0.05, 1.60, 0.36, -0.06, 0.62, -0.78, -0.24], land: [-0.14, 1.14, 0.57, 0.05, 0.02, 1.00, -0.24], through: [-0.16, 0.94, 0.57, 0.08, -0.48, 0.87, -0.24], turn: X, side: 0.4 },
      legs: { back: [-0.20, 1.02, 0.46, -0.80, -0.02, -0.30, -0.24], land: [-0.05, 0.72, 0.56, -0.08, -0.20, 0.97, -0.24], through: [0.05, 0.74, 0.55, 0.70, -0.14, 0.70, -0.24], turn: Y, side: 0.9, deep: 0.2 } } }
  };
  var WARD = { two: [-0.06, 1.18, 0.45, 0.62, 0.74, 0.20] };
  function clamp(u) { return u < 0 ? 0 : u > 1 ? 1 : u; } function mix(a, b, u, v) { var o = [], i; for (i = 0; i < 7; i++) o.push(a[i] + (b[i] - a[i]) * (i > 2 && i < 6 ? v : u)); return o; }
  function marks(h, hit) { return hit * (0.58 + 0.14 * h); }          // when the pull back is done and the stroke begins
  // the whole turn he makes with some of them, to his left: how far round he is (0..1); the blow lands as he comes back to face it
  function spun(u, hit) { var x = clamp(u / hit); return x * x * (3 - 2 * x); }
  function past(h) { return 0.09 + 0.08 * h; } function stop(h) { return 0.025 + 0.065 * h; }   // carrying on past; and the check when it strikes something
  // where the weapon is u seconds into a blow that lands at `hit`, begun from the pose `from`. struck: it has met something. null: it's over, let it come back
  function pose(b, h, u, hit, from, struck, straight) {
    var t = straight ? 0 : marks(h, hit), x; if (u < t) { x = 1 - Math.pow(1 - u / t, 2 + 1.2 * h); return mix(from, b.back, x, x); }
    if (u < hit) { x = (u - t) / (hit - t); return mix(b.back, b.land, Math.pow(x, 1.4 + 0.9 * h), Math.pow(x, 2 + 2.1 * h)); } u -= hit; if (struck) { if (u < stop(h)) return b.land.slice(); u -= stop(h); }
    if (u < past(h)) { x = 1 - Math.pow(1 - u / past(h), 2); return mix(b.land, b.through, x, x); } return null; }
  // what his body does with it: { twist, hips (degrees, + his right shoulder back), lean (degrees, + forward), drop (metres), step 0..1 }
  function body(b, h, u, hit, swing, held) {
    var t = marks(h, hit), w = held ? 1 : clamp(u / t), s = held ? 0 : clamp((u - t) / (hit - t)), a = held ? 0 : clamp((u - hit - past(h)) / Math.max(0.05, swing - hit - past(h))), e, q; w = 1 - Math.pow(1 - w, 2); a = a * a * (3 - 2 * a); e = Math.pow(s, 1.2); q = Math.pow(s, 0.6);
    return { twist: b.side * (w * (15 + 20 * h) - e * (30 + 34 * h)) * (1 - a), hips: b.side * (w * (4 + 12 * h) - q * (8 + 24 * h)) * (1 - a), lean: (-w * (3 + 9 * h) + e * (11 + 24 * h + 50 * (b.deep || 0))) * (1 - a), drop: (w * 0.02 * h + e * (0.02 + 0.10 * h + (b.deep || 0))) * (1 - a), step: (0.35 * w * h + e * (0.45 + 0.55 * h) * (h > 0 ? 1 : 0)) * (1 - a) }; }
  // his legs under it, both feet on the ground: the left one steps out, the right one goes back on its toes. a, b: thigh and shin (metres).
  // Gives how far his hips come down, and for each leg the thigh, the knee and the ankle (degrees, thigh + back)
  function legs(drop, step, a, b) {
    var R = 57.2958, L = a + b, H = Math.min(L - drop, Math.sqrt(Math.max(0.05, 0.97 * L * L - 0.176 * step * step))); if (step < 0.01 && drop < 0.005) H = L; H = Math.max(0.36, H);
    function leg(f, up, toe) { var h = H - up, d = Math.min(L * 0.9999, Math.sqrt(h * h + f * f)), t = Math.acos(clamp((a * a + d * d - b * b) / (2 * a * d))) * R + Math.atan2(f, h) * R, k = 180 - Math.acos(Math.max(-1, Math.min(1, (a * a + b * b - d * d) / (2 * a * b)))) * R; return [-t, k, t - k + toe]; }
    return { hy: H - L, l: leg(0.42 * step, 0, 0), r: leg(-0.32 * step, 0.05 * step, 24 * step) }; }
  root.FMOVES = { legs: legs, M: M, WARD: WARD, pose: pose, body: body, mix: mix, stop: stop, past: past, spun: spun };
})(typeof window !== "undefined" ? window : global);
