// The tournament's own memory, and the way from it to the joust, the duel and the melee and back. Each of those pages loads this:
// TOUR.at("joust") is the day's match if the tournament has sent you there, and null if you've come by yourself.
(function () {
  "use strict";
  var X = window.TOURNEY, KEY = "luminar.tourney", S = { stars: {}, run: null, crowns: 0 }; try { var o = JSON.parse(localStorage.getItem(KEY) || "null"); if (o && o.stars) S = Object.assign(S, o); } catch (e) { }
  function save() { try { localStorage.setItem(KEY, JSON.stringify(S)); } catch (e) { } }
  function event(T) { return T.day === 0 ? "joust" : T.day === 1 ? "duel" : T.day === 2 ? "melee" : T.last || ""; }
  function foe(T) { var k = event(T), i = T.opp - 1; return k === "joust" ? X.jouster(i, T.cup) : k === "duel" ? X.swordsman(i, T.cup) : k === "melee" ? X.company(i, T.cup) : null; }
  var sent = /[?&]cup\b/.test(location.search);
  window.TOUR = { S: S, save: save, event: event,
    at: function (k) { var T = S.run; if (!sent || !T || T.done || event(T) !== k) return null; return { foe: foe(T), day: T.day, title: X.CUPS[T.cup].name + ": " + X.DAYS[T.day].toLowerCase(), final: T.day === 3 }; },
    // the match is over: put it on the table
    settle: function (won, extra) { var T = S.run, had, st; X.settle(T, won, extra, Math.random); if (T.done) { had = S.stars[X.CUPS[T.cup].id] || [false, false, false]; T.had = had.slice(); st = X.stars(T); S.stars[X.CUPS[T.cup].id] = had.map(function (h, i) { return h || st[i]; }); if (st[0]) S.crowns++; } save(); return T.mine[T.mine.length - 1]; },
    go: function () { location.href = "../tourney/index.html"; },
    // the page before the match and after it
    before: function (tr, verb) { return "<h1>" + tr.title + "</h1><p style='font-size:17px'>Against <b>" + tr.foe.name + "</b>. " + tr.foe.says + (tr.final ? " The King is watching." : "") + "</p><p><button class='go' data-f='9'>" + verb + "</button><button class='go q' data-a='tour'>Back to the tournament</button></p>"; },
    after: function (tr, won, pts, txt) { return "<h1>" + (won ? "Victory!" : "Bested") + "</h1><p style='font-size:17px'>" + txt + "</p><p style='color:#ffe27a;font-size:17px'>" + (tr.final ? (won ? "You've won it. The King is on his feet!" : "Second in the whole field.") : pts + (pts === 1 ? " point" : " points") + (won ? (pts === 4 ? ", with one for style" : "") : pts ? " for a good showing" : "")) + "</p><p><button class='go' data-a='tour'>" + (tr.final ? "To the King's box" : "See the table") + "</button></p>"; } };
})();
