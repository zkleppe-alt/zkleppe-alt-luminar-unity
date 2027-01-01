using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

// The knights' training ground, behind Ironhold's keep (Zak: "there's an empty space behind the keep, maybe we build a training ground for knights"). A sanded ring where two knights spar, a row of straw men to
// strike (one of them being drilled at), three archers' butts at the wall with the lines to shoot from, racks, harness and benches. The Master-at-Arms lends a bow and keeps the score.
public static partial class LuminarSceneBuilder
{
    static void TrainingGround(Transform village, VBuilding b, Vector3 c, Terrain terrain, List<LuminarUsePoint> points)
    {
        var root = new GameObject(b.name).transform; root.SetParent(village, false); root.position = c; Quaternion no = Quaternion.identity; var br = new Brush();   // north is +z: the butts stand at the back wall
        float G(float x, float z) => GroundAt(terrain, c + new Vector3(x, 0, z)) - c.y; Vector3 P(float x, float z, float y = 0) => new Vector3(x, G(x, z) + y, z);
        var place = root.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 20f;

        // ---- the ring: sand, a kerb of stones, posts and a rope with a way in on two sides ----
        Vector3 ring = P(-2.5f, 1f); const float R = 5.6f; const int N = 28;
        for (int i = 0; i < N; i++)
        {
            float a0 = i * Mathf.PI * 2 / N, a1 = (i + 1) * Mathf.PI * 2 / N; Vector3 E(float a, float r) { float x = ring.x + Mathf.Sin(a) * r, z = ring.z + Mathf.Cos(a) * r; return P(x, z, 0.03f); } Vector2 U(Vector3 v) => new Vector2(v.x / 2.4f, v.z / 2.4f);
            for (int k = 0; k < 4; k++) { float r0 = R * k / 4f, r1 = R * (k + 1) / 4f; Vector3 p0 = E(a0, r0), p1 = E(a0, r1), p2 = E(a1, r1), p3 = E(a1, r0); br.Quad("sand", p0, p1, p2, p3, U(p0), U(p1), U(p2), U(p3), Vector3.up); }
            float m = (a0 + a1) / 2; Vector3 kerb = P(ring.x + Mathf.Sin(m) * (R + 0.12f), ring.z + Mathf.Cos(m) * (R + 0.12f)); br.Tiled("ihgranite", kerb + Vector3.up * 0.05f, new Vector3(2 * Mathf.PI * R / N - 0.05f + (i % 3) * 0.02f, 0.20f + (i * 7 % 4) * 0.015f, 0.26f), Quaternion.Euler(0, m * Mathf.Rad2Deg, 0), 1.7f, 1.7f);
        }
        const int posts = 10; for (int i = 0; i < posts; i++)
        {
            float a = (i + 0.5f) * Mathf.PI * 2 / posts, a2 = (i + 1.5f) * Mathf.PI * 2 / posts; Vector3 At(float t, float y) => P(ring.x + Mathf.Sin(t) * (R + 0.5f), ring.z + Mathf.Cos(t) * (R + 0.5f), y); Vector3 f = At(a, 0);
            br.Turned("oak", f + Vector3.down * 0.15f, no, new[] { 0f, 1.12f, 1.18f, 1.24f }, new[] { 0.085f, 0.075f, 0.095f, 0.02f }, 8, 1f); br.Turned("cryptiron", f + Vector3.up * 0.80f, no, new[] { 0f, 0.07f }, new[] { 0.088f, 0.088f }, 8, 1f); Stop(root, "Ring Post", f + Vector3.up * 0.5f, new Vector3(0.18f, 1.1f, 0.18f), no);
            if (i == 4 || i == 9) continue;   // the ways in, north and south
            Vector3 r0 = At(a, 0.86f), r1 = At(a2, 0.86f), was = r0; for (int k = 1; k <= 5; k++) { float t = k / 5f; Vector3 q = Vector3.Lerp(r0, r1, t) + Vector3.down * (Mathf.Sin(t * Mathf.PI) * 0.17f); Pole(br, "sack", was, q, 0.045f); was = q; }
            Stop(root, "Ring Rope", (r0 + r1) / 2 + Vector3.down * 0.36f, new Vector3(0.08f, 1.0f, (r1 - r0).magnitude), Quaternion.LookRotation(new Vector3(r1.x - r0.x, 0, r1.z - r0.z)));
        }

        // ---- the straw men, along the west side, facing the ring ----
        var straw = new List<LuminarStrawMan>(); for (int i = 0; i < 4; i++)
        {
            Vector3 f = P(-17.5f, -9f + i * 5.4f); br.Tiled("ihgranite", f + Vector3.up * 0.02f, new Vector3(1.5f, 0.16f, 1.5f), Quaternion.Euler(0, i * 9f - 8f, 0), 1.6f, 1.6f); f.y += 0.10f;
            var man = new GameObject("Straw man (to strike)"); man.transform.SetParent(root, false); man.transform.localPosition = f; man.transform.localRotation = Quaternion.Euler(0, 90, 0); var body = new GameObject("Straw"); body.transform.SetParent(man.transform, false); var sb = new Brush(); StrawBody(sb, i); sb.Hang(body.transform, 0, false);
            var col = man.AddComponent<CapsuleCollider>(); col.radius = 0.27f; col.height = 1.85f; col.center = new Vector3(0, 0.92f, 0); straw.Add(man.AddComponent<LuminarStrawMan>());
        }

        // ---- the butts, at the back wall: three marks on straw, and a line to shoot from at twenty paces and at thirty ----
        for (int i = 0; i < 3; i++)
        {
            float x = 9.5f + i * 3.3f; Vector3 f = P(x, 15.2f); Quaternion q = Quaternion.Euler(-7f, 180f + (i - 1) * 2f, 0); Vector3 face = q * Vector3.forward, up = q * Vector3.up, side = q * Vector3.right, mid = f + Vector3.up * 1.22f;
            foreach (int e in new[] { -1, 1 }) Pole(br, "oak", f + side * (e * 0.62f) + face * 0.10f + Vector3.down * 0.1f, mid + side * (e * 0.24f) + up * 0.98f - face * 0.12f, 0.10f); Pole(br, "oak", f - face * 1.05f + Vector3.down * 0.1f, mid + up * 0.86f - face * 0.18f, 0.10f); Pole(br, "oak", mid - side * 0.56f - up * 0.70f - face * 0.02f, mid + side * 0.56f - up * 0.70f - face * 0.02f, 0.11f);
            const int S = 24; for (int k = 0; k < S; k++) { float a = k * Mathf.PI * 2 / S, a2 = (k + 1) * Mathf.PI * 2 / S; Vector3 O(float t) => (side * Mathf.Cos(t) + up * Mathf.Sin(t)) * 0.655f; br.Quad("thatch", mid + O(a), mid + O(a) + face * 0.20f, mid + O(a2) + face * 0.20f, mid + O(a2), new Vector2(k / 6f, 0), new Vector2(k / 6f, 0.14f), new Vector2((k + 1) / 6f, 0.14f), new Vector2((k + 1) / 6f, 0), (O(a) + O(a2)).normalized); }
            br.Card("butt", mid + face * 0.203f, face, 1.4f, 1.4f, up, 0, 0, 1, 1, (face + Vector3.up * 0.5f).normalized); br.Disc("thatch", mid, -face, up, 0.655f, S, new Vector2(0.5f, 0.5f), new Vector2(0.4f, 0.4f));
            var butt = new GameObject("Archery mark " + (i + 1)); butt.transform.SetParent(root, false); butt.transform.localPosition = mid + face * 0.10f; butt.transform.localRotation = q; var box = butt.AddComponent<BoxCollider>(); box.size = new Vector3(1.22f, 1.22f, 0.20f); butt.AddComponent<LuminarButt>();
        }
        foreach (float z in new[] { 0f, -7.6f }) { Vector3 a = P(8.2f, z, 0.03f), e = P(17.4f, z, 0.03f); br.Wood("oak", (a + e) / 2, new Vector3((e - a).magnitude, 0.10f, 0.14f), Quaternion.FromToRotation(Vector3.right, (e - a).normalized)); }
        foreach (float x in new[] { 7.6f, 18.0f }) { Vector3 f = P(x, 14.9f); foreach (float dz in new[] { 0f, 1.1f }) Bale(br, root, f + new Vector3(0, 0, dz - 0.4f), 90 + dz * 5f); Bale(br, root, f + new Vector3(0, 0.62f, 0.15f), 96f); }   // straw to stop the wide ones

        // ---- racks, harness, benches, the water ----
        foreach (var (x, z, yaw) in new[] { (-9.5f, -14.6f, 0f), (-6.4f, -14.6f, 0f), (18.6f, -9.5f, -90f) }) { Vector3 f = P(x, z); Quaternion q = Quaternion.Euler(0, yaw, 0); Carved(br, "ih-weapon-rack", f, q, 1.75f); Stop(root, "Weapon Rack", f + Vector3.up * 0.9f, new Vector3(2.2f, 1.8f, 0.7f), q); }
        foreach (float x in new[] { -13.4f, -12.0f }) { Vector3 f = P(x, -14.4f); Carved(br, "ih-armor-stand", f, no, 1.86f); Stop(root, "Armour Stand", f + Vector3.up * 0.9f, new Vector3(0.95f, 1.8f, 0.7f), no); }
        foreach (var (x, z, yaw) in new[] { (-10.4f, 4.2f, 90f), (-10.4f, 0.8f, 90f), (5.6f, 3.2f, -90f), (5.6f, -0.6f, -90f) })
        {
            Vector3 f = P(x, z); Quaternion q = Quaternion.Euler(0, yaw, 0); Carved(br, "ih-bench", f, q, 0, new Vector3(2.0f, 0.47f, 0.46f)); Stop(root, "Bench Body", f + Vector3.up * 0.235f, new Vector3(2.0f, 0.47f, 0.46f), q);
            var u = new GameObject("Sit: the bench").AddComponent<LuminarUsePoint>(); u.transform.SetParent(root, false); u.transform.localPosition = f + Vector3.up * 0.49f; u.action = LuminarUsePoint.ActionKind.Sit; u.label = "the bench"; u.reach = 1.6f; u.seatKind = LuminarSeat.Bench; u.seatYaw = yaw; points.Add(u);
        }
        { Vector3 f = P(2.0f, -14.2f); IronTrough(br, f, no, 2.2f, 0.92f, 1.0f); Stop(root, "Trough", f + Vector3.up * 0.46f, new Vector3(2.2f, 0.92f, 1.0f), no); f = P(5.0f, -14.4f); Carved(br, "ih-crates", f, Quaternion.Euler(0, 8, 0), 1.4f); Stop(root, "Crates", f + Vector3.up * 0.7f, new Vector3(1.7f, 1.4f, 1.2f), Quaternion.Euler(0, 8, 0)); }
        // his banners on poles, either side of the way in from the keep and at the back
        foreach (var (x, z) in new[] { (-12.8f, 15.4f), (4.2f, 15.4f), (-19.5f, -13.6f), (12.4f, -13.8f) })
        {
            Vector3 f = P(x, z); br.Turned("oak", f + Vector3.down * 0.2f, no, new[] { 0f, 4.7f }, new[] { 0.075f, 0.055f }, 8, 1f); br.Turned("cryptiron", f + Vector3.up * 4.48f, no, new[] { 0f, 0.10f, 0.42f }, new[] { 0.10f, 0.08f, 0.005f }, 8, 1f); br.Beam("oak", f + new Vector3(-0.55f, 4.15f, 0), f + new Vector3(0.55f, 4.15f, 0), 0.06f, 0.06f, Vector3.forward);
            IronBanner(br, f + new Vector3(0, 4.13f, -0.09f), Quaternion.Euler(0, 180, 0), 2.3f, x < 0 ? "ih-banner-anvil" : "ih-banner-hammer"); Stop(root, "Banner Pole", f + Vector3.up * 1.2f, new Vector3(0.18f, 2.4f, 0.18f), no);
        }
        br.Hang(root, 0);

        // ---- the knights ----
        LuminarRig Fighter(string name) { var q = Npc(name, Vector3.zero, null, 1f, "knight"); var col = q.GetComponent<Collider>(); if (col != null) Object.DestroyImmediate(col); q.transform.SetParent(root, false); return q.GetComponent<LuminarRig>(); }
        LuminarDrill Drill(string name, Vector3 at, float yaw) { var d = new GameObject(name).AddComponent<LuminarDrill>(); d.transform.SetParent(root, false); d.transform.localPosition = at; d.transform.localRotation = Quaternion.Euler(0, yaw, 0); return d; }
        var spar = Drill("Two knights sparring", ring + Vector3.up * 0.04f, 40f); spar.one = Fighter("A knight at the ring"); spar.two = Fighter("A knight in the ring"); spar.oneWears = "sable"; spar.twoWears = "crimson"; spar.one.transform.localPosition = ring + new Vector3(-0.6f, 0, -0.7f); spar.two.transform.localPosition = ring + new Vector3(0.6f, 0, 0.7f);
        foreach (float s in new[] { -1f, 1f }) { var g = new GameObject("Sparring (keep clear)"); g.transform.SetParent(spar.transform, false); g.transform.localPosition = new Vector3(0, 0.9f, s * 0.9f); var cc = g.AddComponent<CapsuleCollider>(); cc.radius = 0.34f; cc.height = 1.8f; }
        Vector3 to = straw[2].transform.localPosition; var pell = Drill("A squire at the straw man", new Vector3(to.x + 0.80f, to.y - 0.08f, to.z), -90f); pell.one = Fighter("A squire at his drill"); pell.oneWears = "argent"; pell.straw = straw[2]; pell.one.transform.localPosition = to + new Vector3(1.7f, 0, 0);
        { var g = new GameObject("Squire (keep clear)"); g.transform.SetParent(pell.transform, false); g.transform.localPosition = new Vector3(0, 0.9f, -0.9f); var cc = g.AddComponent<CapsuleCollider>(); cc.radius = 0.34f; cc.height = 1.8f; }

        // the Master-at-Arms, by the lines
        var master = new VFolk { name = "Dathan, Master-at-Arms", look = "soldier", at = b.name, lines = new[] { "Mind the ring, knight. Those two won't stop for you.", "Every man on Ironhold's wall learned it here, on this sand. Some of them learned it twice." } }; Vector3 stand = c + P(6.4f, -4.2f); var talk = Person(village, master, stand, 300f, false); var arms = talk.gameObject.AddComponent<LuminarArmsMaster>(); arms.who = master.name; arms.lines = master.lines; talk.custom = arms; points.Add(talk);
    }

    static void Pole(Brush br, string tex, Vector3 a, Vector3 b, float w) { Vector3 d = (b - a).normalized, n = Vector3.Cross(d, Mathf.Abs(d.y) > 0.8f ? Vector3.right : Vector3.up).normalized; br.Beam(tex, a, b + d * (w * 0.2f), w, w, n); }   // square to its own length, whichever way it leans

    static void Bale(Brush br, Transform root, Vector3 foot, float yaw) { Quaternion q = Quaternion.Euler(0, yaw, 0); br.Tiled("thatch", foot + Vector3.up * 0.31f, new Vector3(1.2f, 0.62f, 0.66f), q, 1.5f, 1.5f); foreach (float x in new[] { -0.32f, 0.32f }) br.Tiled("sack", foot + Vector3.up * 0.31f + q * new Vector3(x, 0, 0), new Vector3(0.04f, 0.64f, 0.68f), q, 1f, 1f); Stop(root, "Straw Bale", foot + Vector3.up * 0.31f, new Vector3(1.2f, 0.62f, 0.66f), q); }

    // a straw man: a post and a cross-bar, a stuffed sack body bound with rope, a sack head with an old kettle hat, a battered shield on one arm. He looks along +z
    static void StrawBody(Brush br, int which)
    {
        Quaternion no = Quaternion.identity; br.Turned("oak", Vector3.zero, no, new[] { 0f, 1.5f }, new[] { 0.06f, 0.05f }, 8, 1f); br.Beam("oak", new Vector3(-0.62f, 1.33f, 0), new Vector3(0.62f, 1.33f, 0), 0.08f, 0.08f, Vector3.forward);
        br.Turned("sack", new Vector3(0, 0.62f, 0), no, new[] { 0f, 0.05f, 0.16f, 0.34f, 0.40f, 0.58f, 0.74f, 0.84f, 0.88f }, new[] { 0.07f, 0.17f, 0.21f, 0.19f, 0.185f, 0.23f, 0.23f, 0.13f, 0.05f }, 14, 2f); foreach (float y in new[] { 0.98f, 1.03f }) br.Turned("oak", new Vector3(0, y, 0), no, new[] { 0f, 0.035f }, new[] { 0.198f, 0.198f }, 14, 1f);
        br.Turned("thatch", new Vector3(0, 0.40f, 0), no, new[] { 0f, 0.27f }, new[] { 0.20f, 0.10f }, 12, 1f); foreach (int e in new[] { -1, 1 }) { br.Turned("sack", new Vector3(e * 0.20f, 1.33f, 0), Quaternion.Euler(0, 0, -90 * e), new[] { 0f, 0.06f, 0.22f, 0.34f }, new[] { 0.09f, 0.10f, 0.085f, 0.06f }, 10, 1f); br.Turned("thatch", new Vector3(e * 0.52f, 1.33f, 0), Quaternion.Euler(0, 0, -90 * e), new[] { 0f, 0.14f }, new[] { 0.055f, 0.085f }, 9, 1f); }
        br.Turned("sack", new Vector3(0, 1.50f, 0), no, new[] { 0f, 0.04f, 0.13f, 0.22f, 0.29f, 0.32f }, new[] { 0.05f, 0.10f, 0.135f, 0.13f, 0.08f, 0.01f }, 12, 1.4f); if (which % 2 == 0) br.Turned("cryptiron", new Vector3(0, 1.69f, 0), Quaternion.Euler(4, 0, 6), new[] { 0f, 0.015f, 0.03f, 0.10f, 0.17f, 0.19f }, new[] { 0.21f, 0.215f, 0.15f, 0.14f, 0.07f, 0.005f }, 14, 1.4f);
        if (which != 2) { Vector3 at = new Vector3(-0.46f, 1.10f, 0.13f); br.Turned("oak", at, Quaternion.Euler(90, 0, 0), new[] { 0f, 0.03f, 0.045f }, new[] { 0.27f, 0.27f, 0.25f }, 18, 2f); br.Disc("board", at + Vector3.forward * 0.046f, Vector3.forward, Vector3.up, 0.25f, 18, new Vector2(0.5f, 0.5f), new Vector2(0.3f, 0.3f)); br.Turned("cryptiron", at + Vector3.forward * 0.04f, Quaternion.Euler(90, 0, 0), new[] { 0f, 0.03f, 0.07f }, new[] { 0.09f, 0.075f, 0.01f }, 12, 1f); }
    }
}
