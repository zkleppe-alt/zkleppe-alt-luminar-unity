using System.Collections.Generic;
using UnityEngine;

// Hearthvale's sheep hill (Zak, Dec 2026: "move the ossuary away from town a little bit in the hill side, and you find it
// through talking to the villagers, like in the 3D game"). The browser's V199 plan: the shepherds were carried up the hill
// to their tomb, and the brothers took them down a stair and laid them under the chapel. The tomb is the way into the
// Ossuary of the Shepherds (menu 8); Amos, with his flock in the pasture below it, is the one who tells you.
public static partial class LuminarSceneBuilder
{
    // The old shepherds' tomb: a stone vault built into the hillside (its pad is cut into the slope, so the bank of the
    // hill stands behind it), turf over its roof, a crook carved over the door, and the door ajar.
    static void ShepherdsTomb(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer, List<LuminarUsePoint> points)
    {
        deckLift = 1f; deckTop = GroundAt(terrain, c + Quaternion.Euler(0, b.yaw, 0) * new Vector3(0, 0, b.d / 2 + 2.2f));   // level with the forecourt cut before its door (LevelSquares), and the hill over the rest of it
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.1f); deckLift = 0f; deckTop = float.NaN;
        float W = b.w, D = b.d, H = 3.2f;
        Material old = Matte("Tomb Stone", new Color(0.52f, 0.50f, 0.46f)), moss = Matte("Tomb Moss", new Color(0.30f, 0.38f, 0.20f));
        Material turf = Matte("Tomb Turf", new Color(0.33f, 0.46f, 0.22f)), dark = Matte("Cata Pitch Dark", new Color(0.005f, 0.005f, 0.005f));
        Material gold = Matte("Look Gold", new Color(0.85f, 0.68f, 0.30f));
        Way(f, new Vector3(0, 0, D / 2 - 0.4f), Vector3.forward, 2.2f, false);
        // the vault: side walls and back wall (the hollow inside is the dark stairwell), the lintel stone over the door
        foreach (int s in new[] { -1, 1 })
            f.Put("Tomb Wall", new Vector3(s * (W / 2 - 0.45f), H / 2, 0), new Vector3(0.9f, H, D), old, default, true, true);
        f.Put("Tomb Back", new Vector3(0, H / 2, -D / 2 + 0.4f), new Vector3(W, H, 0.8f), old, default, true, true);
        f.Put("Tomb Roof", new Vector3(0, H + 0.2f, 0), new Vector3(W + 0.4f, 0.4f, D + 0.3f), old);
        f.Put("Tomb Turf", new Vector3(0, H + 0.75f, -0.6f), new Vector3(W + 1.2f, 0.7f, D - 0.6f), turf);   // the hill grown over it
        f.Put("Tomb Turf Crown", new Vector3(0, H + 1.3f, -1.2f), new Vector3(W - 0.4f, 0.5f, D - 2.4f), turf);
        f.Put("Tomb Floor (dark)", new Vector3(0, 0.02f, 0.4f), new Vector3(W - 1.8f, 0.04f, D - 1.6f), dark, default, false);
        // the stair going down inside, its first steps catching the light
        for (int i = 0; i < 4; i++)
            f.Put("Tomb Stair", new Vector3(0, -0.12f - i * 0.22f, D / 2 - 1.6f - i * 0.5f), new Vector3(W - 2.0f, 0.2f, 0.5f), i == 0 ? old : dark, default, false);
        // the front: two pillars, a pediment with the crook carved in it, the doorway, one leaf of the door standing ajar
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Tomb Pillar", new Vector3(s * (W / 2 - 0.35f), H / 2, D / 2 + 0.1f), new Vector3(0.7f, H, 0.7f), vStone);
            f.Put("Tomb Moss", new Vector3(s * (W / 2 - 0.35f), 0.35f, D / 2 + 0.46f), new Vector3(0.72f, 0.7f, 0.04f), moss, default, false);
        }
        f.Put("Tomb Lintel", new Vector3(0, H - 0.25f, D / 2 + 0.1f), new Vector3(W, 0.5f, 0.8f), vStone);
        f.Put("Tomb Pediment", new Vector3(0, H + 0.55f, D / 2 + 0.05f), new Vector3(W - 0.6f, 0.8f, 0.5f), vStone);
        f.Put("Carved Crook", new Vector3(0.25f, H + 0.45f, D / 2 + 0.31f), new Vector3(0.09f, 0.6f, 0.03f), gold, default, false);
        f.Put("Carved Crook", new Vector3(0.05f, H + 0.78f, D / 2 + 0.31f), new Vector3(0.4f, 0.09f, 0.03f), gold, default, false);
        f.Put("Carved Crook", new Vector3(-0.15f, H + 0.66f, D / 2 + 0.31f), new Vector3(0.09f, 0.25f, 0.03f), gold, default, false);
        f.Put("Tomb Doorway (dark)", new Vector3(0, (H - 0.5f) / 2, D / 2 - 0.1f), new Vector3(W - 2.0f, H - 0.5f, 0.05f), dark, default, false);
        var leaf = f.Put("Tomb Door (ajar)", new Vector3(-(W - 2.0f) / 2 + 0.05f, (H - 0.5f) / 2, D / 2 - 0.25f), new Vector3(0.6f, H - 0.6f, 0.18f), Matte("Tomb Door", new Color(0.24f, 0.22f, 0.20f)));
        leaf.transform.position = f.World(new Vector3(-(W - 2.0f) / 2 + 0.55f, (H - 0.5f) / 2, D / 2 - 0.7f));
        leaf.transform.rotation = f.root.rotation * Quaternion.Euler(0, 62, 0);   // swung in: someone opened it from inside
        f.Put("Tomb Step", new Vector3(0, -0.05f, D / 2 + 0.9f), new Vector3(W - 1.0f, 0.3f, 1.0f), old);
        f.Put("Tomb Step", new Vector3(0, -0.25f, D / 2 + 1.8f), new Vector3(W - 0.6f, 0.3f, 1.0f), old);
        // the oldest graves, out in front: shepherds buried up here before the stair was cut
        float[,] stones = { { -4.3f, 3.9f, -6f }, { 3.4f, 5.0f, 5f }, { 5.6f, 5.4f, 9f }, { -4.9f, 6.4f, -3f } };
        for (int i = 0; i < stones.GetLength(0); i++)
        {
            Vector3 at = new Vector3(stones[i, 0], 0, stones[i, 1]);
            float g = GroundAt(terrain, f.World(at)) - f.floor;
            f.Put("Old Gravestone", at + new Vector3(0, g + 0.45f, 0), new Vector3(0.55f, 1.1f, 0.14f), old, new Vector3(stones[i, 2], (i * 23) % 13 - 6, 0));
        }

        // the way down: into the Ossuary of the Shepherds (menu 8 builds it)
        var down = new GameObject("Down to the Catacombs");
        down.transform.SetParent(f.root, false);
        down.transform.localPosition = new Vector3(0, 0, D / 2 + 0.6f);
        var downPoint = down.AddComponent<LuminarUsePoint>();
        downPoint.action = LuminarUsePoint.ActionKind.Enter; downPoint.label = "the shepherds' tomb (down into the dark)"; downPoint.scene = "HearthvaleCatacombs";
        downPoint.arriveAt = "Catacomb Arrival"; downPoint.reach = 2.4f;
        points.Add(downPoint);
        var arrive = new GameObject("Tomb Arrival");   // where you come out, back up from the catacombs, looking down over the vale
        arrive.transform.SetParent(f.root, false);
        arrive.transform.localPosition = new Vector3(0, 0.2f, D / 2 + 2.6f);
        var place = down.AddComponent<LuminarPlace>();
        place.placeName = b.name; place.radius = 6f;
    }

    // The sheep pasture on the hillside: a post-and-rail fence that follows the slope, a gate at the bottom and the top for
    // the track up to the tomb, a trough, and the flock grazing.
    static void SheepPasture(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        var t = new GameObject(b.name).transform;
        t.SetParent(parent, false);
        t.SetPositionAndRotation(new Vector3(c.x, 0, c.z), Quaternion.Euler(0, b.yaw, 0));
        var f = new Frame { root = t, floor = 0, wallLayer = -1 };   // every piece stands on the ground where it is
        float W = b.w, D = b.d, gate = 1.6f;
        float G(Vector3 local) => GroundAt(terrain, f.World(local));
        void Run(Vector3 p0, Vector3 p1)
        {
            float len = Mathf.Sqrt((p1.x - p0.x) * (p1.x - p0.x) + (p1.z - p0.z) * (p1.z - p0.z));
            int n = Mathf.Max(1, Mathf.CeilToInt(len / 2.4f));
            Vector3 prev = default;
            for (int k = 0; k <= n; k++)
            {
                Vector3 p = Vector3.Lerp(p0, p1, k / (float)n); p.y = G(p);
                f.Put("Fence Post", p + Vector3.up * 0.5f, new Vector3(0.14f, 1.2f, 0.14f), vLogDark);
                if (k > 0)
                {
                    Vector3 d = p - prev;
                    float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, pitch = -Mathf.Atan2(d.y, Mathf.Sqrt(d.x * d.x + d.z * d.z)) * Mathf.Rad2Deg;
                    foreach (float y in new[] { 0.45f, 0.9f })
                        f.Put("Fence Rail", (p + prev) / 2 + Vector3.up * y, new Vector3(0.08f, 0.1f, d.magnitude), vTimber, new Vector3(pitch, yaw, 0));
                }
                prev = p;
            }
        }
        Vector3 bl = new Vector3(-W / 2, 0, -D / 2), br = new Vector3(W / 2, 0, -D / 2), fl = new Vector3(-W / 2, 0, D / 2), fr = new Vector3(W / 2, 0, D / 2);
        Run(bl, fl); Run(br, fr);
        Run(fl, new Vector3(-gate, 0, D / 2)); Run(new Vector3(gate, 0, D / 2), fr);     // the bottom gate, toward the village
        Run(bl, new Vector3(-gate, 0, -D / 2)); Run(new Vector3(gate, 0, -D / 2), br);   // the top gate, toward the tomb
        foreach (float z in new[] { D / 2, -D / 2 })   // the gates stand open, swung back against the fence
        {
            Vector3 hinge = new Vector3(gate, 0, z); hinge.y = G(hinge);
            f.Put("Gate", hinge + new Vector3(0.25f, 0.7f, z > 0 ? -0.8f : 0.8f), new Vector3(0.08f, 1.0f, 1.5f), vTimber);
        }
        // the trough on the flattest bit of it, off the path
        Vector3 trough = new Vector3(W / 2 - 2.5f, 0, -1f); { float flat = 9e9f; for (float x = 3.5f; x <= W / 2 - 1.6f; x += 0.5f) for (float z = 1.8f - D / 2; z <= D / 2 - 1.8f; z += 0.5f) foreach (int e in new[] { -1, 1 }) { float h0 = G(new Vector3(e * x, 0, z)), worst = 0; foreach (var o in new[] { new Vector3(0.4f, 0, 1f), new Vector3(-0.4f, 0, 1f), new Vector3(0.4f, 0, -1f), new Vector3(-0.4f, 0, -1f) }) worst = Mathf.Max(worst, Mathf.Abs(G(new Vector3(e * x, 0, z) + o) - h0)); if (worst < flat - 0.01f) { flat = worst; trough = new Vector3(e * x, 0, z); } } }
        trough.y = G(trough);
        f.Put("Trough", trough + Vector3.up * 0.25f, new Vector3(0.6f, 0.5f, 1.8f), vTimber);

        // the flock, grazing across the slope (heads down), one ewe looking up at the tomb
        Material wool = Matte("Yard Wool", new Color(0.93f, 0.92f, 0.86f)), face = Matte("Yard Lamb Face", new Color(0.22f, 0.18f, 0.16f));
        var rnd = new System.Random(23);
        int count = Mathf.Max(1, b.sheep);
        for (int i = 0; i < count; i++)
        {
            Vector3 at = new Vector3((float)(rnd.NextDouble() - 0.5) * (W - 5f), 0, (float)(rnd.NextDouble() - 0.5) * (D - 4f));
            if (Mathf.Abs(at.x) < 2.2f) at.x += at.x < 0 ? -2.4f : 2.4f;   // off the track
            at.y = G(at);
            float yaw = (float)rnd.NextDouble() * 360f, s = 0.9f + (float)rnd.NextDouble() * 0.25f;
            bool look = i == 0;
            Quaternion q = Quaternion.Euler(0, yaw, 0);
            f.Put("Sheep", at + Vector3.up * 0.62f * s, new Vector3(0.62f, 0.55f, 1.0f) * s, wool, new Vector3(0, yaw, 0));
            f.Put("Sheep Head", at + q * new Vector3(0, look ? 0.95f : 0.42f, 0.62f) * s, new Vector3(0.24f, 0.28f, 0.34f) * s, face, new Vector3(look ? -10 : 40, yaw, 0), false);
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                    f.Put("Sheep Leg", at + q * new Vector3(sx * 0.18f, 0.2f, sz * 0.32f) * s, new Vector3(0.09f, 0.4f, 0.09f) * s, face, new Vector3(0, yaw, 0), false);
        }
    }
}
