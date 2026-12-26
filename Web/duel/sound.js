// The duel's sounds: its own (Tools/audio/duel.py) and the joust's crowd and trumpets, played through one AudioContext.
(function () {
  "use strict"; var A = null, out, buf = {}, on = true, loops = {}, last = {}, JO = "../joust/audio/";
  var ONE = { fanfare: JO, ready: JO, win: JO, lose: JO, cheer: JO, gasp: JO, fall: JO }, LOOP = { "steel-and-courtesy": ["", 0], murmur: [JO, 0.25] }, MANY = { clash: 3, shield: 2, hit: 2, swish: 3, step: 2 }; ["clash1", "clash2", "clash3", "parry", "shield1", "shield2", "hit1", "hit2", "swish1", "swish2", "swish3", "step1", "step2", "crush", "breath"].forEach(function (k) { ONE[k] = ""; });
  function get(k, dir) { window.SOUNDFILE((dir || "audio/") + k + ".mp3").then(function (b) { return new Promise(function (y, n) { A.decodeAudioData(b, y, n); }); }).then(function (b) { buf[k] = b; if (LOOP[k]) bed(k); }).catch(function () { }); }
  function start() { if (A) { if (A.state !== "running") A.resume(); return; } var C = window.AudioContext || window.webkitAudioContext; if (!C) return; A = new C(); out = A.createGain(); out.gain.value = on ? 0.9 : 0; out.connect(A.destination); Object.keys(ONE).forEach(function (k) { get(k, ONE[k]); }); Object.keys(LOOP).forEach(function (k) { get(k, LOOP[k][0]); }); }
  function bed(k) { var s = A.createBufferSource(), g = A.createGain(), p = LOOP[k][1]; s.buffer = buf[k]; s.loop = true; if (p) { s.loopStart = p; s.loopEnd = p + 7; } g.gain.value = 0; s.connect(g); g.connect(out); s.start(0, p); loops[k] = g; }
  function play(k, v, rate) { if (MANY[k]) { var n = last[k] = ((last[k] || 0) + 1 + Math.floor(Math.random() * (MANY[k] - 1))) % MANY[k]; k += n + 1; rate = (rate || 1) * (0.95 + Math.random() * 0.1); } if (!A || !buf[k]) return; var s = A.createBufferSource(), g = A.createGain(); s.buffer = buf[k]; s.playbackRate.value = rate || 1; g.gain.value = v === undefined ? 0.8 : v; s.connect(g); g.connect(out); s.start(); }
  function level(k, v, t) { if (loops[k]) loops[k].gain.setTargetAtTime(v, A.currentTime, t || 0.3); }
  window.DS = { start: start, play: play, level: level, mute: function () { on = !on; if (A) out.gain.value = on ? 0.9 : 0; return on; } };
})();
