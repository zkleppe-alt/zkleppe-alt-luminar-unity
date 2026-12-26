// Where he keeps a weapon he isn't using: a sword in its scabbard on his left hip, an axe or a mace through a ring on his right, and
// anything for two hands across his back (under the shield, when he has one there too). J: his joints; all in the world's space, three's sense.
(function () {
  "use strict";
  var V3 = THREE.Vector3, PI = Math.PI, HV = window.HV, q0 = new THREE.Quaternion(), M = new THREE.Matrix4();
  // bone; where the middle of the grip is; which way the weapon points; which way its flat faces (all in that bone's own space)
  var AT = {
    sword: ["pelvis", [0.235, 0.075, 0.105], [0.10, -0.84, -0.53], [1, 0, 0]],
    axe: ["pelvis", [-0.235, -0.42, -0.02], [-0.05, 0.99, -0.12], [-1, 0, 0]],
    mace: ["pelvis", [-0.250, -0.40, -0.02], [-0.03, 0.99, -0.12], [-1, 0, 0]],
    longsword: ["spine_03", [-0.255, 0.305, -0.235], [0.46, -0.885, -0.03], [0, 0, -1]],
    hammer: ["spine_03", [0.145, -0.335, -0.270], [-0.44, 0.895, 0.02], [0, 0, -1]],
    spear: ["spine_03", [0.045, -0.23, -0.245], [-0.32, 0.945, 0.0], [0, 0, -1]],
    staff: ["spine_03", [-0.01, -0.09, -0.245], [-0.38, 0.925, 0.0], [0, 0, -1]],
    bow: ["spine_03", [0.0, -0.05, -0.245], [-0.50, 0.866, 0.0], [0, 0, -1]] };
  function at(J, id) { var a = AT[id], b = J[a[0]], d = new V3().fromArray(a[2]).normalize(), x = new V3().fromArray(a[3]), z; x.addScaledVector(d, -x.dot(d)).normalize(); z = new V3().crossVectors(x, d); M.makeBasis(x, d, z); var q = new THREE.Quaternion().setFromRotationMatrix(M); return { p: b.localToWorld(new V3().fromArray(a[1])), q: b.getWorldQuaternion(q0).clone().multiply(q) }; }
  // between his hand (a) and there (b): over his shoulder, or round in front of his hip
  function swing(g, a, b, u, J, id) { u = u * u * (3 - 2 * u); g.position.lerpVectors(a.p, b.p, u); g.quaternion.copy(a.q).slerp(b.q, u); var k = Math.sin(u * PI), hip = AT[id][0] === "pelvis"; g.position.add(new V3(hip ? id === "sword" ? 0 : -0.16 : -0.30, hip ? 0.10 : 0.26, hip ? 0.16 : 0.10).multiplyScalar(k).applyQuaternion(J.pelvis.getWorldQuaternion(q0))); }
  // the scabbard and its belt, or the ring: always on him while he owns that kind
  var made = {}; function hanger(id) { if (AT[id][0] !== "pelvis") return null; var B = function (w, h, d) { return new THREE.BoxGeometry(w, h, d); }, L; if (id === "sword") L = [[B(0.030, 0.80, 0.082), "#3a2418", [0, 0.55, 0]], [B(0.034, 0.05, 0.088), "#d8b24a", [0, 0.155, 0]], [B(0.034, 0.035, 0.087), "#d8b24a", [0, 0.40, 0]], [B(0.034, 0.10, 0.080), "#d8b24a", [0, 0.94, 0]], [HV.sph(6, 5), "#d8b24a", [0, 1.0, 0], 0, [0.016, 0.02, 0.026]], [B(0.012, 0.16, 0.03), "#4a2e1c", [-0.02, 0.15, 0.07], [0.7, 0, 0]]]; else L = [[new THREE.TorusGeometry(0.036, 0.008, 6, 14), "#8a929c", [0, 0.40, 0], [PI / 2, 0, 0]], [B(0.012, 0.10, 0.03), "#4a2e1c", [0.035, 0.44, 0]]]; return new THREE.Mesh(made[id] = made[id] || HV.glue(L), HV.mat); }
  window.CARRY = { at: at, swing: swing, hanger: hanger, back: function (id) { return AT[id][0] === "spine_03"; } };
})();
