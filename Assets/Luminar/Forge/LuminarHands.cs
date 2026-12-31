using UnityEngine;

// What the knight has picked up sits in his hands (Zak: "let's make items that are small fit in a hand, like torches etc, and heavier items with two hands"). It used to hang in the air
// before his chest. Now the thing goes where he'd hold it and his arms go to it: a torch or a cross in his right fist, a skull in his palm, a bucket by its handle at his side; a pot between his
// two hands; a crate or a wheel lower, his hands under its edges; the lamb across his forearms. Where an arm can't stretch so far the thing comes in to him. Uses LuminarGrip's own hands, after it
// and LuminarCarry have had their turn, and before the suit is laid on him (LuminarSuit).
[DefaultExecutionOrder(66)]
public sealed class LuminarHands : MonoBehaviour
{
    LuminarKnight knight; LuminarGrip grip; LuminarRig rig; LuminarCarryable was; Bounds box; float turn, t, speed, step; Vector3 fromAt, last; Quaternion fromTurn;
    void Awake() { knight = GetComponent<LuminarKnight>(); grip = GetComponent<LuminarGrip>(); last = transform.position; }

    static float Ss(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
    Vector3 Spot(float x, float y, float z) => transform.TransformPoint(new Vector3(x, y + rig.Lift + rig.HipDrop * 0.7f, z));   // x to his right
    Vector3 Dir(float x, float y, float z) => transform.TransformDirection(new Vector3(x, y, z)).normalized;

    // how big it is, as it stands: in its own axes, its flame and the hidden pieces left out
    static Bounds Measure(LuminarCarryable it)
    {
        bool any = false; var b = new Bounds(Vector3.zero, Vector3.one * 0.3f); Vector3 at = it.transform.position; Quaternion back = Quaternion.Inverse(it.transform.rotation);
        foreach (var f in it.GetComponentsInChildren<MeshFilter>())
        {
            var r = f.GetComponent<Renderer>(); if (f.sharedMesh == null || r == null || !r.enabled) continue; bool fire = false; for (var p = f.transform; p != null && p != it.transform; p = p.parent) if (it.flame != null && p == it.flame.transform) fire = true; if (fire) continue;
            var m = f.sharedMesh.bounds; for (int i = 0; i < 8; i++) { Vector3 c = back * (f.transform.TransformPoint(m.center + Vector3.Scale(m.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1))) - at); if (!any) { b = new Bounds(c, Vector3.zero); any = true; } else b.Encapsulate(c); }
        }
        return b;
    }

    void LateUpdate()
    {
        float dt = Mathf.Max(Time.deltaTime, 1e-4f); Vector3 go = (transform.position - last) / dt; last = transform.position; go.y = 0f; speed = Mathf.Lerp(speed, Mathf.Min(go.magnitude, 8f), 1f - Mathf.Exp(-8f * dt));
        var it = knight.Carried; if (it == null) { was = null; return; } if (rig == null) rig = GetComponentInChildren<LuminarRig>(); if (rig == null || grip == null || !grip.Has) return; var hold = knight.CarryPoint;
        if (it != was) { was = it; t = 0f; fromAt = it.transform.position; fromTurn = it.transform.rotation; box = Measure(it); turn = 0f; if (!it.OneHand && box.extents.z > box.extents.x * 1.3f) { turn = 90f; box = new Bounds(new Vector3(box.center.z, box.center.y, -box.center.x), new Vector3(box.size.z, box.size.y, box.size.x)); } }   // (a long thing, or a thin one, is carried across him)
        t += dt; step += dt * (5f + speed * 1.4f); float run = Mathf.Clamp01(speed / 4f), bob = 0.012f * run * Mathf.Sin(step * 2f), sway = 0.015f * run * Mathf.Sin(step), u = Ss(t / 0.24f); Vector3 up = transform.up; Vector3 e = box.extents, c = box.center;

        if (it.OneHand)
        {
            Vector3 to, along, pole = Dir(0.75f, -0.62f, -0.35f); float close = 1f;
            if (it.kind == "water") { to = Spot(0.35f + sway * 0.5f, 0.83f + bob, 0.05f); along = Dir(0f, 0f, 1f); }
            else if (it.InFist) { to = Spot(0.30f + sway, 1.13f + bob, 0.36f); along = Dir(0.16f, 0.95f, 0.24f); }
            else { to = Spot(0.21f + sway, 1.12f + bob, 0.40f); along = Dir(1f, 0.12f, 0.1f); close = Mathf.Clamp(0.55f - e.x * 1.6f, 0.15f, 0.5f); }
            Vector3 palm = Vector3.Lerp(grip.Palm(true), to, u); grip.Take(true, palm, along, pole, 0.95f, close * u); palm = grip.Palm(true);
            Quaternion q; Vector3 at;
            if (it.kind == "water") { q = Quaternion.LookRotation(Dir(1f, 0f, 0f), up) * Quaternion.AngleAxis(3f * run * Mathf.Sin(step), Vector3.forward); at = palm - q * new Vector3(0f, e.y + c.y - 0.012f, 0f); }   // hanging from its handle
            else if (it.InFist) { q = Quaternion.FromToRotation(up, along) * transform.rotation; at = palm - q * new Vector3(c.x, c.y - e.y * 0.42f, c.z); }   // low on the shaft
            else { q = transform.rotation; at = palm + up * (e.y - c.y - 0.014f) - q * new Vector3(c.x, 0f, c.z); }   // sat in his palm
            hold.SetPositionAndRotation(Vector3.Lerp(fromAt, at, u), Quaternion.Slerp(fromTurn, q, u)); Sit(it); return;
        }

        bool lamb = it.kind == "sheep"; float near = 0.21f, z = near + e.z, y = it.heavy ? 1.00f : lamb ? 1.10f : 1.08f; Quaternion face = transform.rotation * Quaternion.Euler(0f, turn, 0f); Vector3 mid = Spot(sway, y + bob, z);
        Vector3 R = Dir(1f, 0f, 0f), F = Dir(0f, 0f, 1f); if (u < 1f) mid = Vector3.Lerp(fromAt + up * c.y, mid, u);
        float wide = lamb ? 0.17f : e.x, low = lamb ? -e.y * 0.30f : it.heavy ? -e.y * 0.38f : -e.y * 0.06f, deep = lamb ? -e.z * 0.1f : -Mathf.Max(0f, e.z - 0.16f);
        for (int n = 0; n < 4; n++)
        {
            Vector3 off = Vector3.zero;
            foreach (bool his in new[] { true, false })
            {
                float s = his ? 1f : -1f; Vector3 at = mid + R * (s * wide) + up * low + F * deep, along = lamb ? (R * s + up * 0.15f).normalized : it.heavy ? (up * 0.72f + R * (s * 0.62f) + F * 0.25f).normalized : (up + F * 0.18f).normalized;
                Vector3 to = Vector3.Lerp(grip.Palm(his), at, u); grip.Take(his, to, along, Dir(s * 0.7f, -0.72f, -0.3f), 0.95f, (lamb ? 0.22f : it.heavy ? 0.30f : 0.20f) * u); if (u >= 1f) off += (grip.Palm(his) - at) * 0.5f;
            }
            if (off.magnitude < 0.004f) break; mid += off;
        }
        hold.SetPositionAndRotation(mid - transform.rotation * c, u >= 1f ? face : Quaternion.Slerp(fromTurn, face, u)); Sit(it);
    }
    static void Sit(LuminarCarryable it) { it.transform.localPosition = Vector3.zero; it.transform.localRotation = Quaternion.identity; }
}
