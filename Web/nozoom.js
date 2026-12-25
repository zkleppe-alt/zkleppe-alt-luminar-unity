// Keeps the page from zooming on an iPhone. Safari ignores "user-scalable=no", so two thumbs at work can be read as a pinch and
// quick taps as a double-tap zoom. This refuses both, and if the page does end up zoomed, puts it back.
(function () {
  "use strict";
  var V = window.visualViewport, meta = document.querySelector("meta[name=viewport]"), plain = meta ? meta.content.replace("initial-scale=1,", "initial-scale=1, minimum-scale=1,") : "", tries = 0, hard = { passive: false, capture: true }, last = 0, lx = 0, ly = 0;
  if (meta) meta.content = plain;
  function zoomed() { return !!V && V.scale > 1.02; }
  function stuck() { return zoomed() && tries > 3; }   // it wouldn't go back by itself: then let him pinch it back
  function no(e) { if (!stuck() && e.cancelable) e.preventDefault(); }
  ["gesturestart", "gesturechange", "gestureend", "dblclick"].forEach(function (n) { document.addEventListener(n, no, hard); });
  document.addEventListener("touchstart", function (e) { if (e.touches.length > 1) no(e); }, hard);
  document.addEventListener("touchmove", function (e) { if (e.touches.length > 1) no(e); }, hard);
  // a second quick tap in the same place: refuse the zoom, but still press what was tapped
  document.addEventListener("touchend", function (e) { var t = e.changedTouches[0], now = Date.now(), near = Math.abs(t.clientX - lx) < 40 && Math.abs(t.clientY - ly) < 40; if (now - last < 400 && near && e.cancelable && !stuck()) { e.preventDefault(); if (e.target.click) e.target.click(); } last = now; lx = t.clientX; ly = t.clientY; }, hard);
  function back() { if (!meta) return; if (!zoomed()) { tries = 0; return; } if (tries++ > 3) return; meta.content = plain.replace("initial-scale=1,", "initial-scale=1.001,").replace("maximum-scale=1,", "maximum-scale=1.001,"); setTimeout(function () { meta.content = plain; }, 60); }
  setInterval(back, 700); addEventListener("orientationchange", function () { tries = 0; setTimeout(back, 300); });
})();
