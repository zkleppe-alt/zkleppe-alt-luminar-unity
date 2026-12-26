// A knight's hands: his fist on a grip, and the arm bent to bring it there. Every game with a knight in it uses these (the forge, the
// joust, the duel, the melee, the hunt, the surf). All points and directions are the world's. s: 1 his left hand, -1 his right.
(function () {
  "use strict";
  var V3 = THREE.Vector3, OFF = [0.032, -0.074, 0.022];   // from the wrist to the middle of the fist: inward, down the hand, toward the thumb
  var M = new THREE.Matrix4(), hq = new THREE.Quaternion(), pq = new THREE.Quaternion(), sh = new V3(), fo = new V3(), f1 = new V3(), z1 = new V3(), y1 = new V3(), x1 = new V3(), wr = new V3(), va = new V3(), vb = new V3(), UP = new V3(0, 1, 0);
  function aim(b, child, dir) { b.parent.getWorldQuaternion(pq).invert(); vb.copy(dir).applyQuaternion(pq).normalize(); b.quaternion.setFromUnitVectors(va.copy(child.position).normalize(), vb); b.updateMatrixWorld(true); }
  // bend a limb so its end comes to a point, the elbow out toward the pole
  function reach(up, low, hand, to, pole) { up.updateWorldMatrix(true, false); var s = up.getWorldPosition(new V3()), a = low.position.length(), b = hand.position.length(), d = to.clone().sub(s), L = Math.max(0.05, Math.min((a + b) * 0.998, d.length())); d.normalize(); var c = Math.max(-1, Math.min(1, (a * a + L * L - b * b) / (2 * a * L))), h = a * Math.sqrt(1 - c * c), pp = pole.clone().addScaledVector(d, -pole.dot(d)).normalize(), e = s.clone().addScaledVector(d, a * c).addScaledVector(pp, h); aim(up, low, e.clone().sub(s)); aim(low, hand, s.clone().addScaledVector(d, L).sub(e)); }
  // the fingers: open 0, closed on a grip 1
  function fist(J, n, u) { if (!J["fing_" + n]) return; var s = n === "l" ? 1 : -1; J["fing_" + n].rotation.set(0, 0, -s * 1.30 * u); J["tip_" + n].rotation.set(0, 0, -s * 1.75 * u); J["thumb_" + n].rotation.set(0.62 * u, 0, s * 0.42 * u); }
  // the middle of his fist
  function palm(J, n) { return J["hand_" + n].localToWorld(new V3(OFF[0] * (n === "l" ? -1 : 1), OFF[1], OFF[2])); }
  // one hand on it: the middle of the fist to `at`, the thing held lying through it along d, thumb toward its head. o: up (his own up), bend
  // (how far his wrist will turn, radians), close (0..1). Gives back where the fist came to, which is short of `at` when his arm is.
  function grab(J, n, at, d, pole, o) {
    o = o || {}; var s = n === "l" ? 1 : -1, up = J["upperarm_" + n], low = J["lowerarm_" + n], h = J["hand_" + n], bend = o.bend || 0.95, i, a; up.updateWorldMatrix(true, false); up.getWorldPosition(sh); fo.copy(at).sub(sh).normalize();
    for (i = 0; i < 3; i++) {
      f1.copy(fo).addScaledVector(o.up || UP, -0.18); f1.addScaledVector(d, -f1.dot(d)).normalize(); a = fo.angleTo(f1); if (a > 0.0001) f1.lerpVectors(fo, f1, Math.min(1, bend / a)).normalize(); z1.copy(d).addScaledVector(f1, -d.dot(f1)).normalize(); y1.copy(f1).negate(); x1.crossVectors(y1, z1); M.makeBasis(x1, y1, z1); hq.setFromRotationMatrix(M);
      wr.set(OFF[0] * -s, OFF[1], OFF[2]).applyQuaternion(hq).negate().add(at); reach(up, low, h, wr, pole); fo.copy(h.getWorldPosition(x1)).sub(low.getWorldPosition(y1)).normalize(); }
    h.parent.getWorldQuaternion(pq).invert(); h.quaternion.copy(pq).multiply(hq); fist(J, n, o.close === undefined ? 1 : o.close); h.updateMatrixWorld(true); return palm(J, n);
  }
  window.HANDS = { OFF: OFF, reach: reach, fist: fist, palm: palm, grab: grab };
})();
