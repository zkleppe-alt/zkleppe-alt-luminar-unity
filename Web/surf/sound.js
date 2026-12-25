// The surf's sound: the sea's loops, the splashes, and the minstrels' jukebox. It only watches the game (tick) and never touches
// the rules. The same mix as Assets/Luminar/Scripts/LuminarSurfSound.cs; every sound is made by Tools/audio/songs.py.
(function (root) {
  var V = "?v=1", ctx = null, out, fxBus, musBus, musLow, musGain, buf = {}, loops = {}, now = null, want = null, tunes = {}, order = [], prev = {}, lastMix = 0, gullT = 6, plip = 0, listeners = [];
  var TUNES = [["storm-the-breakers", "Storm the Breakers"], ["three-chords-and-a-drawbridge", "Three Chords and a Drawbridge"], ["slow-tide-abbey", "Slow Tide Abbey"], ["siege-engine", "Siege Engine"], ["the-skanking-friar", "The Skanking Friar"], ["vespers-at-the-point", "Vespers at the Point"]];
  var LOOPS = { sea: 9, roar: 6.5, tube: 5.5, wind: 5.5, carve: 4 }, SHOTS = ["splash", "crash", "spray", "land", "whoosh", "under", "sword", "whale", "gull", "ready", "sig", "win", "bank", "tap"];
  var set = { music: true, sound: true };
  try { var k0 = JSON.parse(localStorage.getItem("surf:sound") || "null"); if (k0) set = k0; } catch (e) { }
  function keep() { try { localStorage.setItem("surf:sound", JSON.stringify(set)); } catch (e) { } }
  function load(name, done) {
    fetch("audio/" + name + ".mp3" + V).then(function (r) { if (!r.ok) throw 0; return r.arrayBuffer(); }).then(function (a) { ctx.decodeAudioData(a, done, function () { }); }).catch(function () { });
  }
  function gain(v, to) { var g = ctx.createGain(); g.gain.value = v; g.connect(to); return g; }
  function pan(to) { if (!ctx.createStereoPanner) return null; var p = ctx.createStereoPanner(); p.connect(to); return p; }
  function init() {
    if (ctx) return; var A = window.AudioContext || window.webkitAudioContext; if (!A) return; ctx = new A();
    var comp = ctx.createDynamicsCompressor(); comp.threshold.value = -14; comp.ratio.value = 4; comp.release.value = 0.2; comp.connect(ctx.destination); out = gain(0.9, comp);
    fxBus = gain(set.sound ? 1 : 0, out); musBus = gain(set.music ? 0.62 : 0, out); musGain = gain(0.0, musBus); musLow = ctx.createBiquadFilter(); musLow.type = "lowpass"; musLow.frequency.value = 18000; musLow.Q.value = 0.5; musLow.connect(musGain);
    Object.keys(LOOPS).forEach(function (n) { load(n, function (b) { var s = ctx.createBufferSource(), p = pan(fxBus), g = gain(0, p || fxBus); s.buffer = b; s.loop = true; s.loopStart = 0.12; s.loopEnd = 0.12 + LOOPS[n]; s.connect(g); s.start(0, 0.12 + Math.random() * 3); loops[n] = { g: g, p: p, s: s }; }); });
    SHOTS.forEach(function (n) { load(n, function (b) { buf[n] = b; }); });
    play("vespers-at-the-point");
  }
  function shot(n, v, rate, side, wait) {
    if (!ctx || !buf[n] || !set.sound || ctx.state !== "running") return; var s = ctx.createBufferSource(), p = side ? pan(fxBus) : null, g = gain(v === undefined ? 1 : v, p || fxBus); if (p) p.pan.value = side; s.buffer = buf[n]; s.playbackRate.value = rate || 1; s.connect(g); s.start(ctx.currentTime + (wait || 0));
  }
  function title(k) { for (var i = 0; i < TUNES.length; i++) if (TUNES[i][0] === k) return TUNES[i][1]; return ""; }
  function play(key) {   // the last tune fades, this one starts when it's ready; only two are ever kept, to go easy on a phone
    want = key; if (!ctx || !set.music) return;
    var go = function (b) {
      if (want !== key) return; if (now) { var o = now; o.g.gain.setTargetAtTime(0, ctx.currentTime, 0.35); o.over = true; try { o.s.stop(ctx.currentTime + 1.6); } catch (e) { } }
      var s = ctx.createBufferSource(), g = gain(1, musLow), me = { s: s, g: g, key: key, over: false }; s.buffer = b; s.connect(g); s.onended = function () { if (!me.over && now === me) { now = null; next(); } }; s.start(ctx.currentTime + 0.1); now = me; listeners.forEach(function (f) { f(title(key)); });
    };
    if (tunes[key]) { go(tunes[key]); return; }
    load(key, function (b) { var ks = Object.keys(tunes); if (ks.length > 1) ks.forEach(function (k) { if (!now || k !== now.key) delete tunes[k]; }); tunes[key] = b; go(b); });
  }
  function next() {
    if (!order.length) { order = TUNES.map(function (q) { return q[0]; }).filter(function (k) { return k !== want; }); for (var i = order.length - 1; i > 0; i--) { var j = Math.floor(Math.random() * (i + 1)), t = order[i]; order[i] = order[j]; order[j] = t; } }
    play(order.shift());
  }
  function ride() { if (want === "vespers-at-the-point") next(); }   // paddling out: something livelier
  function to(param, v, t) { param.setTargetAtTime(v, ctx.currentTime, t); }
  // where: "menu" (and the house and the shack) or "game"
  function tick(S, dt, where, camX) {
    if (!ctx || ctx.state !== "running") return;
    var g = where === "game" && S, ph = g ? S.phase : "menu", w = g ? S.W : null, on = ph === "ride", c01 = function (v) { return Math.max(0, Math.min(1, v)); };
    if (g) events(S, dt); else prev = {};
    gullT -= dt; if (gullT < 0) { gullT = 9 + Math.random() * 20; if (ph === "menu" || ph === "paddle" || ph === "results") shot("gull", 0.1 + Math.random() * 0.12, 0.9 + Math.random() * 0.25, Math.random() * 1.6 - 0.8); }
    lastMix += dt; if (lastMix < 0.08) return; lastMix = 0;
    var L = { sea: where === "house" ? 0.12 : 0.42, roar: 0, tube: 0, wind: 0, carve: 0 }, side = 0;
    if (g) {
      S.waves.forEach(function (q) { if (!q.broken || q.dead) return; var d = Math.max(0, Math.abs((w ? w.curlX() + w.dir * S.x : S.px) - q.curlX()) - 4) + Math.abs((w ? w.crestZ : S.pz) - q.crestZ) * 0.7, a = Math.exp(-d / 20) * Math.min(1.25, 0.55 + q.A0 / 11) * q.fade * (1 - q.hush) * Math.min(1, q.tb); if (a > L.roar) { L.roar = a; side = w === q ? -q.dir * 0.55 : 0; } });
      var v = on ? c01(S.v / 16) : 0; L.wind = on ? 0.1 + 0.55 * v * v + (S.air ? 0.35 : 0) : 0.06; L.carve = on && !S.air ? (0.1 + 0.85 * Math.abs(S.rail)) * v : 0; if (on && S.tube > 0) { L.tube = 0.95; L.roar *= 0.55; L.wind *= 0.4; side = 0; } if (ph === "wipe") { L.sea = 0.1; L.roar *= 0.3; L.wind = 0; }
    }
    for (var n in loops) { to(loops[n].g.gain, L[n], n === "carve" ? 0.05 : 0.16); if (n === "roar" && loops[n].p) to(loops[n].p.pan, side, 0.3); }
    // the band: far off while you wait, right there when you ride, all round you in the barrel, and gone under with you
    var m = !g || ph === "results" ? [18000, 0.85] : ph === "paddle" ? [S.commit ? 4200 : 1500, 0.6] : ph === "pop" ? [9000, 0.85] : ph === "wipe" ? [320, 0.75] : S.tube > 0 ? [900, 1.0] : [18000, 1.0];
    to(musLow.frequency, m[0], ph === "wipe" || S && S.tube > 0 ? 0.08 : 0.25); to(musLow.Q, S && S.tube > 0 && g ? 2.5 : 0.5, 0.2); to(musGain.gain, m[1], 0.25);
  }
  function events(S, dt) {
    var p = prev, q = { ph: S.phase, air: !!S.air, meter: S.meter, sig: S.sigOn(), dragon: S.dragon && S.Covered, ex: S.exitT > 0, n: S.combo.length, score: S.score, slams: S.slams, commit: !!S.commit, sigT: S.sigOn() ? (p.sigT || 0) + dt : 0, airT: S.air ? S.air.t : 0, key: S.bd.key, whale: p.whale || 0 };
    if (p.ph) {
      var last = S.combo[S.combo.length - 1], side = S.W ? S.W.dir * 0.3 : 0;
      if (q.commit && !p.commit) shot("splash", 0.25, 1.2); if (q.ph === "pop" && p.ph !== "pop") shot("whoosh", 0.7);
      if (q.ph === "ride" && p.ph === "pop") shot("spray", 0.4, 0.9);
      if (q.ph === "wipe" && p.ph !== "wipe") { shot("crash", 0.9); shot("under", 0.9, 1, 0, 0.18); }
      if (q.ph === "ride") {
        if (q.air && !p.air) { shot("spray", 0.6, 1.1); if (!S.air.small) shot("whoosh", 0.45, 1.3); }
        if (!q.air && p.air) { shot("land", Math.min(1, 0.35 + p.airT * 0.5)); shot("splash", Math.min(0.8, 0.2 + p.airT * 0.4)); }
        if (q.n > p.n && last && /snap|cutback|floater|lip|section|railgrab/.test(last.kind)) shot("spray", 0.75, 0.85 + Math.random() * 0.3, -side);
        if (q.meter >= 1 && p.meter < 1) shot("ready", 0.55);
        if (q.sig && !p.sig) { shot("sig", 0.7); if (q.key === "pilgrim" || q.key === "squire" || q.key === "goliath") shot("sword", 0.5, 1, 0, 0.1); if (q.key === "jonah") { shot("whale", 0.85, 1, 0, 0.15); shot("crash", 0.7, 0.8, -side * 2, 0.95); shot("crash", 0.95, 0.75, side * 2, 3.1); } }
        if (q.dragon && !p.dragon) shot("sword", 0.7); if (q.ex && !p.ex) { shot("crash", 0.5, 1.25); shot("spray", 0.7, 0.8); }
        if (q.sig && q.key === "loaves" && (plip -= dt) < 0) { plip = 0.12 + Math.random() * 0.16; shot("splash", 0.16 + Math.random() * 0.14, 1.5 + Math.random() * 0.7, Math.random() * 1.4 - 0.7); }
        if (q.slams > p.slams && q.key === "goliath") { shot("crash", 1, 0.75); shot("land", 1, 0.7); }
      }
      if (q.n < p.n && q.n === 0 && q.score - p.score > 300) shot("bank", Math.min(0.75, 0.35 + (q.score - p.score) / 8000));
      if (q.ph === "results" && p.ph !== "results" && !S.free) shot(S.heat ? S.advances() || S.champion() ? "win" : "bank" : S.score >= 3500 ? "win" : "bank", 0.85, 1, 0, 0.5);
    }
    prev = q;
  }
  function wake() { init(); if (ctx && ctx.state !== "running") ctx.resume(); }
  ["touchend", "mousedown", "keydown"].forEach(function (e) { window.addEventListener(e, wake, true); });
  document.addEventListener("visibilitychange", function () { if (!ctx) return; if (document.hidden) ctx.suspend(); else ctx.resume(); });
  document.addEventListener("click", function (e) { if (e.target.closest && e.target.closest(".opt,.go,.it,.bd,.sw,.tabs div,#pause")) shot("tap", 0.35, 0.95 + Math.random() * 0.1); });
  root.SurfSound = { shot: shot, tick: tick, ride: ride, next: next, set: set, title: function () { return want ? title(want) : ""; }, onTune: function (f) { listeners.push(f); }, ctx: function () { return ctx; }, state: function () { var o = {}; for (var n in loops) o[n] = +loops[n].g.gain.value.toFixed(2); return { ctx: ctx && ctx.state, loops: o, shots: Object.keys(buf).length, tune: now && now.key, low: musLow && Math.round(musLow.frequency.value) }; }, _out: function () { return out; },
    toggle: function (k) { set[k] = !set[k]; keep(); wake(); if (!ctx) return; if (k === "sound") to(fxBus.gain, set.sound ? 1 : 0, 0.05); else { to(musBus.gain, set.music ? 0.62 : 0, 0.05); if (set.music) play(want || "vespers-at-the-point"); else if (now) { now.over = true; now.s.stop(ctx.currentTime + 0.4); now = null; } } } };
})(window);
