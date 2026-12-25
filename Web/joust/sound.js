// The joust's sounds: files made by Tools/audio/joust.py, played through one AudioContext.
(function () {
  "use strict"; var A = null, out, buf = {}, on = true, loops = {}, hoof = 0, song = null;
  var ONE = ["fanfare", "ready", "win", "lose", "cheer", "gasp", "hoof1", "hoof2", "hoof3", "shatter", "blow", "glance", "fall"], LOOP = { "lances-at-noon": 0, murmur: 0.25 };
  function start() { if (A) { if (A.state !== "running") A.resume(); return; } var C = window.AudioContext || window.webkitAudioContext; if (!C) return; A = new C(); out = A.createGain(); out.gain.value = on ? 0.9 : 0; out.connect(A.destination); ONE.concat(Object.keys(LOOP)).forEach(function (k) { fetch((window.SND_DIR || "audio/") + k + ".mp3").then(function (r) { return r.arrayBuffer(); }).then(function (b) { return new Promise(function (y, n) { A.decodeAudioData(b, y, n); }); }).then(function (b) { buf[k] = b; if (k in LOOP) bed(k); }).catch(function () { }); }); }
  function bed(k) { var s = A.createBufferSource(), g = A.createGain(), p = LOOP[k]; s.buffer = buf[k]; s.loop = true; if (p) { s.loopStart = p; s.loopEnd = p + 7; } g.gain.value = 0; s.connect(g); g.connect(out); s.start(0, p); loops[k] = g; }
  function play(k, v, rate) { if (!A || !buf[k]) return; var s = A.createBufferSource(), g = A.createGain(); s.buffer = buf[k]; s.playbackRate.value = rate || 1; g.gain.value = v === undefined ? 0.8 : v; s.connect(g); g.connect(out); s.start(); }
  function level(k, v, t) { if (loops[k]) loops[k].gain.setTargetAtTime(v, A.currentTime, t || 0.3); }
  window.JS = { start: start, play: play, level: level, hoof: function (v, slow) { play("hoof" + (1 + hoof++ % 3), v, (0.92 + Math.random() * 0.16) * (slow ? 0.8 : 1)); }, mute: function () { on = !on; if (A) out.gain.value = on ? 0.9 : 0; return on; } };
})();
