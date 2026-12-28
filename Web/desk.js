// On a computer (a mouse and keys, not a thumb): a small key-cap on each button, words that say keys instead of thumbs, and the
// mouse free to work the whole field. On a phone this does nothing at all.
(function () {
  "use strict";
  var mq = window.matchMedia, on = !!mq && mq("(pointer: fine)").matches && !/[?&]touch=1/.test(location.search);
  if (/[?&]desk=1/.test(location.search)) on = true;
  var held = {};
  function caps(map) { if (!on) return; Object.keys(map).forEach(function (q) { var e = document.querySelector(q); if (e) e.setAttribute("data-k9", map[q]); }); }
  if (on) {
    document.documentElement.className += " desk"; var s = document.createElement("style");
    s.textContent = "[data-k9]::after{content:attr(data-k9);position:absolute;right:-4px;top:-9px;background:#f6ecd2;color:#2a1a0a;border:1px solid #8a6a3a;border-bottom-width:3px;border-radius:5px;padding:1px 6px;font:bold 12px/1.25 Georgia,serif;pointer-events:none;white-space:nowrap}.desk #guard>div{position:relative}.desk .b{cursor:pointer}.desk #right{left:0}.desk #knob,.desk #stick{visibility:hidden}";
    document.head.appendChild(s);
  }
  // the mouse taken by the game (it looks round without a button held); Escape gives it back
  function lock(el) { if (!on || !el.requestPointerLock || document.pointerLockElement) return; try { var p = el.requestPointerLock(); if (p && p.catch) p.catch(function () { }); } catch (e) { } }
  function free() { if (document.pointerLockElement && document.exitPointerLock) try { document.exitPointerLock(); } catch (e) { } }
  window.DESK = { on: on, caps: caps, lock: lock, free: free, locked: function () { return !!document.pointerLockElement; }, say: function (phone, desk) { return on ? desk : phone; } };
})();
