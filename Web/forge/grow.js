// How a man's body grows: lean when he leaves Tobias's house, and a little more like the path he follows with every skill point he spends. Looks only: nothing here
// touches damage, speed or health. The points are the skill page's own (localStorage luminar.skills); a build is a number for WRAPS (below 0 a slim lad, 0 lean, 1 mighty, 2.3 huge).
//   GROW.build({ guardian: 12, striker: 3 })   ->  his build        GROW.mine()  ->  { by, n, k, path }, from the skills he has learned on this phone
// SHELVED (Zak, 26 Dec 2026): a skinny start may put off players in their first hour. ON false: everyone wears the strong build, STEADY, and nothing about growing shows.
(function () {
  "use strict"; var START = -0.8, FULL = 50, KEY = "luminar.skills", PATHS = [["psalmist", "Psalmist", 0], ["striker", "Striker", 0.55], ["arms", "Weapons", 1.1], ["guardian", "Guardian", 2.3]];
  function build(by) { var n = 0, t = 0; PATHS.forEach(function (p) { var c = by[p[0]] || 0; n += c; t += c * p[2]; }); if (!n) return START; var x = Math.min(1, n / FULL); return START + (t / n - START) * (1 - Math.pow(1 - x, 1.35)); }   // a skill in each path pulls him that way; the first few show the most
  function sum(has, trees) { var by = {}, n = 0, best = null; (trees || window.SKILLS || []).forEach(function (w) { by[w.key] = 0; w.nodes.forEach(function (q) { if (has[q.id]) { by[w.key] += q.cost; n += q.cost; } }); }); PATHS.forEach(function (p) { if (by[p[0]] > (best ? by[best[0]] : 0)) best = p; }); return { by: by, n: n, k: build(by), path: best }; }
  function mine() { var has = {}; try { has = (JSON.parse(localStorage.getItem(KEY) || "{}") || {}).has || {}; } catch (e) { } return sum(has); }
  function say(n, path) { return !n ? "Leaving Tobias's house" : n < 10 ? "First steps on the road" : n < 24 ? "Finding his way" : n < FULL ? "Growing into a " + path : "A full-grown " + path; }
  window.GROW = { ON: false, STEADY: 1.0, START: START, FULL: FULL, PATHS: PATHS, build: build, sum: sum, mine: mine, say: function (n, p) { return say(n, p && p[1] === "Weapons" ? "Master-at-Arms" : p ? p[1] : "hero"); } };
})();
