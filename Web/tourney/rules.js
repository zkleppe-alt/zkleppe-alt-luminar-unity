// The Grand Tournament: who enters, the table, the days, and how strong each rival is at each cup. Kept in step with
// Assets/Luminar/Scripts/LuminarTourneyRules.cs. Eight knights. Day one the joust, day two the sword, day three the melee (each
// lord against another's company); the top two on the table meet before the King, on horse or on foot as you choose.
//   A win is 3 points, and 1 more for winning in style (unhorsed him; lost no fall; never knocked down).
//   A loss is nothing, or 1 for a good showing (broke a lance; took a fall; put two down).
(function (root) {
  "use strict";
  var J = root.JOUST || require("../joust/rules.js").JOUST, D = root.DUEL || require("../duel/rules.js").DUEL, M = root.MELEE || require("../melee/rules.js").MELEE;
  // j, d: how good he is on horse and on foot, on the scale of the career's opponents (1 the first, 4 the champion)
  var RIVALS = [
    { id: "bart", name: "Squire Bartholomew", town: "Sunfall", j: 1.3, d: 1.0, way: "", coat: 0, col: "#4a7a3a", second: "#f0e4b8", crest: "chevron" },
    { id: "aldous", name: "Squire Aldous", town: "Crystalpeak", j: 1.2, d: 1.6, way: "careful", coat: 0, col: "#3a6a7a", second: "#e8e0c8", crest: "chevron" },
    { id: "brannoc", name: "Brannoc the Red", town: "Ironhold", j: 2.0, d: 2.4, way: "wild", coat: 3, col: "#a8321e", second: "#2a2220", crest: "boar" },
    { id: "percival", name: "Ser Percival", town: "Thornwood", j: 2.5, d: 2.0, way: "", coat: 2, col: "#2a4a9a", second: "#f0f0f0", crest: "cross" },
    { id: "isolde", name: "Lady Isolde", town: "Shadowmere", j: 2.3, d: 3.1, way: "sly", coat: 4, col: "#4a2a7a", second: "#e0d0f0", crest: "star", her: true },
    { id: "cordelia", name: "Dame Cordelia", town: "Saltmere", j: 3.1, d: 2.4, way: "sly", coat: 3, col: "#7a2a6a", second: "#f0c8d8", crest: "anchor", her: true },
    { id: "lionel", name: "Ser Lionel", town: "Stormgate", j: 3.5, d: 3.8, way: "", coat: 4, col: "#c8a030", second: "#7a1420", crest: "lion" }
  ];
  var CUPS = [
    { id: "town", name: "The Townsman's Cup", says: "Open to any knight with a horse and a name. Bronze, and proud of it.", shift: -0.8, side: 1.2, men: 3, press: 2, metal: "bronze", gold: 100, xp: 100 },
    { id: "knight", name: "The Knights' Cup", says: "Silver, and three hundred years old. The names on it go all the way round.", shift: -0.1, side: 2.2, men: 4, press: 2, metal: "silver", gold: 250, xp: 200 },
    { id: "king", name: "The King's Cup", says: "Gold. The King hands it over himself, and he remembers who he gave it to.", shift: 0.5, side: 3.4, men: 5, press: 3, metal: "gold", gold: 600, xp: 400 }
  ];
  var DAYS = ["The joust", "The sword", "The melee", "The final"], STARS = ["Win the cup", "Win on every day", "Win every day in style"], RANKS = [[0, "Unknown at court"], [1, "A name on a cup"], [3, "Tournament knight"], [5, "Pride of Hearthvale"], [7, "The King's favourite"], [9, "Knight of the age"]];
  function clamp(v, a, b) { return v < a ? a : v > b ? b : v; } function mix(a, b, u) { return a + (b - a) * u; }
  function rank(n) { var r = RANKS[0][1]; RANKS.forEach(function (q) { if (n >= q[0]) r = q[1]; }); return r; }
  function between(v) { v = clamp(v, 1, 4.4); var a = Math.min(3, Math.floor(v)); return [a, v - a]; }
  // the rival, made up for the event at this cup
  function jouster(i, cup) { var q = RIVALS[i], b = between(q.j + CUPS[cup].shift), x = J.FOES[b[0]], y = J.FOES[b[0] + 1], u = b[1], f = { id: q.id, name: q.name, says: "For " + q.town + ".", col: q.col, second: q.second, coat: q.coat, her: !!q.her, gold: 0, xp: 0 }; ["seat", "sway", "lo", "hi", "read", "feint", "shift"].forEach(function (k) { f[k] = mix(x[k], y[k], u); }); f.turn = f.feint > 0 ? 13 : 0; f.helm = b[0] + u >= 2; return f; }
  function swordsman(i, cup) { var q = RIVALS[i], b = between(q.d + CUPS[cup].shift), x = D.FOES[b[0]], y = D.FOES[b[0] + 1], u = b[1], f = { id: q.id, name: q.name, says: "For " + q.town + ".", col: q.col, second: q.second, crest: q.crest, her: !!q.her, gold: 0, xp: 0 }; ["hp", "dmg", "wind", "next", "rest", "block", "learn", "answer", "feint", "crush", "parry", "breath"].forEach(function (k) { f[k] = mix(x[k], y[k], u); }); f.flurry = Math.floor(mix(x.flurry, y.flurry, u) + 0.5); if (q.way === "wild") { f.flurry += 1; f.breath *= 0.75; } if (q.way === "sly") f.feint = Math.min(0.6, f.feint + 0.2); if (q.way === "careful") f.block = Math.min(0.7, f.block + 0.1); return f; }
  function company(i, cup) { var q = RIVALS[i], c = CUPS[cup], b = between(c.side), x = M.SIDES[b[0]], y = M.SIDES[b[0] + 1], u = b[1], K = ["hp", "dmg", "wind", "next", "rest", "block", "answer", "feint", "crush", "breath"], man = {}, cap = {}, xc = x.cap || { hp: 110, dmg: 13, wind: 0.95, next: 0.75, flurry: 2, rest: 1.0, block: 0.4, answer: 0.4, feint: 0, crush: 0.1, breath: 1 }; K.forEach(function (k) { man[k] = mix(x.man[k], y.man[k], u); cap[k] = mix(xc[k], y.cap[k], u); }); man.flurry = Math.floor(mix(x.man.flurry, y.man.flurry, u) + 0.5); cap.flurry = Math.floor(mix(xc.flurry, y.cap.flurry, u) + 0.5); return { id: q.id, name: q.name + "'s company", says: "For " + q.town + ".", col: q.col, second: q.second, crest: q.crest, captain: q.name, men: c.men, press: c.press, gold: 0, xp: 0, man: man, cap: cap, her: !!q.her }; }
  // the tournament itself. Place 0 on the table is you; 1..7 the rivals
  function start(cup, r) { var T = { cup: cup, day: 0, pts: [0, 0, 0, 0, 0, 0, 0, 0], wins: [0, 0, 0, 0, 0, 0, 0, 0], opp: 0, mine: [], news: [], done: false, place: 0, champ: 0 }; T.opp = 1 + Math.floor(r() * 4); T.met = T.opp; return T; }
  function better(T, a, b) { return T.pts[a] !== T.pts[b] ? T.pts[a] > T.pts[b] : T.wins[a] !== T.wins[b] ? T.wins[a] > T.wins[b] : a < b; }   // level on points and wins, the King looks to you first
  function table(T) { var o = [0, 1, 2, 3, 4, 5, 6, 7], i, k; for (i = 1; i < 8; i++) for (k = i; k > 0 && better(T, o[k], o[k - 1]); k--) { var t = o[k]; o[k] = o[k - 1]; o[k - 1] = t; } return o; }
  function skill(i, day) { var q = RIVALS[i - 1]; return day === 0 ? q.j : day === 1 ? q.d : (q.j + q.d) / 2; }
  function award(T, w, l, r) { T.pts[w] += 3 + (r() < 0.4 ? 1 : 0); T.wins[w]++; T.pts[l] += r() < 0.3 ? 1 : 0; T.news.push([w, l]); }
  // the day's done: won, and whether in style (or, losing, whether it was a good showing)
  function settle(T, won, extra, r) {
    var i, a, b, rest = []; T.news = []; T.mine.push(won ? (extra ? 4 : 3) : extra ? 1 : 0); if (T.day === 3) { T.done = true; T.place = won ? 1 : 2; T.champ = won ? 0 : T.opp; return T; }
    T.pts[0] += T.mine[T.day]; if (won) { T.wins[0]++; T.pts[T.opp] += r() < 0.3 ? 1 : 0; } else { T.pts[T.opp] += 3 + (r() < 0.4 ? 1 : 0); T.wins[T.opp]++; }
    for (i = 1; i < 8; i++) if (i !== T.opp) rest.push(i); for (i = 5; i > 0; i--) { a = Math.floor(r() * (i + 1)); b = rest[i]; rest[i] = rest[a]; rest[a] = b; }
    for (i = 0; i < 6; i += 2) { a = rest[i]; b = rest[i + 1]; if (r() < 1 / (1 + Math.exp((skill(b, T.day) - skill(a, T.day)) * 1.5))) award(T, a, b, r); else award(T, b, a, r); }
    T.day++; var o = table(T); if (T.day === 1) { do { T.opp = 2 + Math.floor(r() * 5); } while (T.opp === T.met); } else if (T.day === 2) T.opp = o[0] === 0 ? o[1] : o[0]; else if (o[0] === 0 || o[1] === 0) T.opp = o[0] === 0 ? o[1] : o[0]; else { T.done = true; for (i = 0; i < 8; i++) if (o[i] === 0) T.place = i + 1; T.champ = r() < 1 / (1 + Math.exp((skill(o[1], 2) - skill(o[0], 2)) * 1.5)) ? o[0] : o[1]; }
    return T; }
  function stars(T) { var w = T.done && T.place === 1, all = w, style = w; T.mine.forEach(function (p) { if (p < 3) all = false; if (p < 4) style = false; }); return [w, all, style]; }
  root.TOURNEY = { RIVALS: RIVALS, CUPS: CUPS, DAYS: DAYS, STARS: STARS, RANKS: RANKS, rank: rank, jouster: jouster, swordsman: swordsman, company: company, start: start, settle: settle, table: table, stars: stars };
})(typeof window !== "undefined" ? window : module.exports);
