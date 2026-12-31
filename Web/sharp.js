// How sharp the picture is, kept as high as the phone can carry. SHARP(start, most, least, set) gives a function to call each frame
// with the milliseconds since the last. A phone saving its battery holds every page to 30 a second however little there is to draw,
// so softening the picture is only a trial: if it didn't make things quicker, the sharpness comes straight back. And when there's
// room again it climbs back up.
(function () {
  window.SHARP = function (start, most, least, set) {
    var now = Math.min(start, most), a = [], n = 0, best = 99, trial = null, up = false, good = 0, hold = 0, top = most, fail = 0; least = Math.min(least, now);
    function go(v) { now = v; set(v); a = []; n = -12; }   // a few frames to settle after each change
    var tick = function (ms) {
      if (!(ms > 0) || ms > 250) return; if (hold > 0) hold -= ms; if (++n <= 0) return; a.push(ms); if (a.length < 90) return;
      a.sort(function (x, y) { return x - y; }); var m = a[45]; a = []; best = Math.min(best, m); var slow = m > (best < 21 ? 27 : 38);
      if (trial) { var t = trial; trial = null; if (m > t.m * 0.90) { best = m; hold = 60000; go(t.v); return; } }
      if (up) { up = false; if (slow) { top = Math.max(least, now / 1.18); hold = 60000 * Math.pow(3, Math.min(4, fail++)); go(top); return; } }
      if (slow) { good = 0; if (now > least + 0.01 && hold <= 0) { trial = { m: m, v: now }; go(Math.max(least, now * Math.max(0.6, Math.min(0.82, Math.sqrt(30 / m))))); } return; }
      good++; if (good >= 3 && now < most - 0.01 && (now < top - 0.01 || hold <= 0)) { good = 0; if (hold <= 0) top = most; up = true; go(Math.min(top, now * 1.18)); }
    };
    tick.at = function () { return now; }; return tick;
  };
})();
