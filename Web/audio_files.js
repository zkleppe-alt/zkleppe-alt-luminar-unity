// Sound files for the phone tests. The pages he plays from hand a .mp3 over as a download, not to the game, so each one also comes as a script (Tools/audio/as_scripts.py).
//   SOUNDFILE("audio/tap.mp3")  ->  a promise of its bytes, ready for decodeAudioData. Falls back on the .mp3 itself
(function () {
  "use strict"; var A = window.SND9 = window.SND9 || {}; try { if (navigator.audioSession) navigator.audioSession.type = "playback"; } catch (e) { }   // (so an iPhone's silent switch doesn't mute the game)
  window.SOUNDFILE = function (url) {
    var base = url.replace(/\.mp3.*$/, ""), p = new URL(base, location.href).pathname.split("/"), key = p[p.length - 3] + "/" + p[p.length - 1];
    function go(n) { return new Promise(function (yes, no) { var e = document.createElement("script"); e.onload = e.onerror = function () { e.remove(); var t = A[key]; if (!t) { if (n < 2) setTimeout(function () { go(n + 1).then(yes, no); }, 400 + 800 * n); else no(); return; } delete A[key]; var s = atob(t), b = new Uint8Array(s.length); for (var i = 0; i < s.length; i++) b[i] = s.charCodeAt(i); yes(b.buffer); }; e.src = base + ".js?v=1" + (n ? "&t=" + n : ""); document.head.appendChild(e); }); }
    return go(0).catch(function () { return fetch(url).then(function (r) { if (!r.ok) throw 0; return r.arrayBuffer(); }); });
  };
})();
