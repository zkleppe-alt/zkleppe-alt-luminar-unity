using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

// Hellgate (chapter 10), the fallen fortress city, built into the volcano's south-west shoulder (Tools/world/villages/hellgate.py).
// Zak, Dec 2026: use the browser's Hellgate as inspiration, "but adjust and make it fit the mountain more naturally and
// effectively". The circles are terraces cut into the slope (build_world.py, plan.TERRACED): each wall here is a retaining
// wall, its walk flush with the circle above, its face dropping to the circle below, its ends run on into the mountain's
// rock. The Great Stair climbs each wall's face in a flight along the arc to a gate on the axis.
public static partial class LuminarSceneBuilder
{
    static Material hgAshlar, hgAshlarDark, hgRock, hgBronze, hgViolet, hgRag;
    static void HellgateMaterials()
    {
        if (hgAshlar != null) return;
        if (tStone == null) TownMaterials();
        hgAshlar = Matte("Hellgate Ashlar", new Color(0.55f, 0.52f, 0.47f));
        hgAshlarDark = Matte("Hellgate Ashlar Dark", new Color(0.38f, 0.36f, 0.33f));
        hgRock = Matte("Hellgate Cut Rock", new Color(0.27f, 0.25f, 0.24f));
        hgBronze = Mat("Hellgate Bronze", new Color(0.36f, 0.27f, 0.17f));
        hgViolet = Glow("Abaddon's Violet", new Color(0.62f, 0.25f, 0.95f), 3.5f);
        hgRag = Matte("Outcasts' Rags", new Color(0.40f, 0.33f, 0.27f));
    }
    static float VY(float rel) => villageCentre.y + rel;   // a level in the layout (metres above the village's floor) as world height
    static Vector3 Arc(Vector3 focus, float r, float bearing, float y) { float a = bearing * Mathf.Deg2Rad; return new Vector3(focus.x + r * Mathf.Sin(a), y, focus.z + r * Mathf.Cos(a)); }

    // ---------- a circle's wall, its towers, its gate and its stair ----------
    static void CircleWall(Transform parent, VBuilding b, Terrain terrain, int wallLayer, List<LuminarUsePoint> points)
    {
        HellgateMaterials();
        bool royal = b.style == "royal";   // Stormgate's: pale limestone, royal blue, the gates whole and standing open
        Material keepA = hgAshlar, keepD = hgAshlarDark, keepB = hgBronze;
        if (royal) { StormgateMaterials(); hgAshlar = b.ashlar ? sgAshlar : sgStone; hgAshlarDark = sgStoneDark; hgBronze = sgBronze; }
        var root = new GameObject(b.name).transform; root.SetParent(parent, false);
        Vector3 F = Centre(b.fx, b.fz);
        float R = b.r, T = b.t > 0 ? b.t : 3.2f, hiY = VY(b.h1), loY = VY(b.h0);
        float a0 = b.arc[0], a1 = b.arc[1], gate = b.gate;
        var rnd = new System.Random(b.name.GetHashCode());
        float gateHalf = Mathf.Rad2Deg * (b.level_gate ? 3.2f : 2.3f) / R;   // the gap at the gate: the stair's head, or the road
        GameObject Box(string name, Vector3 at, Vector3 size, float yaw, Material m, bool wall = true)
            => Solid(name, root, at, size, Quaternion.Euler(0, yaw, 0), m, wall ? wallLayer : -1);
        // the wall, in short straight lengths round the arc
        float step = Mathf.Rad2Deg * 3.0f / R;
        for (float a = a0; a < a1 - 0.01f; a += step)
        {
            float am = Mathf.Min(a + step / 2, a1), len = (Mathf.Min(a + step, a1) - a) * Mathf.Deg2Rad * R + 0.06f;
            bool atGate = Mathf.Abs(Mathf.DeltaAngle(am, gate)) < gateHalf;
            float outside = GroundAt(terrain, Arc(F, R + 1.2f, am, 0)), inside = GroundAt(terrain, Arc(F, R - T - 1.0f, am, 0));
            float top = b.broken ? hiY + 0.4f + (float)rnd.NextDouble() * 1.6f : hiY;
            float bottom = Mathf.Min(Mathf.Min(loY, outside), inside) - 1.5f;
            if (b.level_gate && atGate) continue;   // the Outer Gate: the road runs through on the ground
            bool inGap = b.gaps != null && System.Array.Exists(b.gaps, gp => Mathf.Abs(Mathf.DeltaAngle(am, gp)) < Mathf.Rad2Deg * (b.level_gate ? 3.8f : 6.2f) / R);
            if (inGap && b.level_gate) continue;   // another gate's gatehouse stands here
            Box("Wall", Arc(F, R - T / 2, am, (top + bottom) / 2), new Vector3(len, top - bottom, T), am, hgAshlar);
            // a battered foot, and a string course under the parapet
            float foot = Mathf.Min(loY + 2.2f, top - 1.0f);
            if (foot > bottom + 0.5f) Box("Wall Foot", Arc(F, R + 0.35f, am, (foot + bottom) / 2), new Vector3(len, foot - bottom, 0.7f), am, hgAshlarDark, false);
            Box("String Course", Arc(F, R + 0.12f, am, hiY - 0.35f), new Vector3(len, 0.25f, 0.3f), am, hgAshlarDark, false);
            // the parapet on the outer edge, merlons on it; none at the stair's head
            if (atGate && !b.level_gate) continue;
            if (inGap) continue;   // a retaining wall's opening in its parapet (Stormgate's King's Balcony)
            if (b.broken && rnd.NextDouble() < 0.3) continue;
            Box("Parapet", Arc(F, R - 0.3f, am, top + 0.5f), new Vector3(len, 1.0f, 0.6f), am, hgAshlar);
            int merl = Mathf.Max(1, Mathf.RoundToInt(len / 1.5f));
            for (int m = 0; m < merl; m += 2)
            {
                float am2 = a + (m + 0.5f) / merl * (Mathf.Min(a + step, a1) - a);
                Box("Merlon", Arc(F, R - 0.3f, am2, top + 1.35f), new Vector3(len / merl, 0.7f, 0.6f), am2, hgAshlar, false);
            }
            // and a kerb on the inner edge of the walk
            Box("Walk Kerb", Arc(F, R - T + 0.15f, am, hiY + 0.15f), new Vector3(len, 0.3f, 0.3f), am, hgAshlarDark, false);
        }
        // the towers: square, standing out from the face, from the ground below to above the walk
        foreach (float tb in b.towers ?? new float[0])
        {
            float g = GroundAt(terrain, Arc(F, R + 2.5f, tb, 0));
            float bottom = Mathf.Min(g, loY) - 1.0f, top = hiY + (b.broken ? 2.5f : 4.5f) + (float)rnd.NextDouble() * 1.2f;
            bool ruined = !royal && rnd.NextDouble() < 0.35;
            if (ruined) top -= 2.5f;
            Box("Tower", Arc(F, R + 0.4f, tb, (top + bottom) / 2), new Vector3(6.0f, top - bottom, 6.2f), tb, hgAshlar);
            Box("Tower Cap", Arc(F, R + 0.4f, tb, top + 0.15f), new Vector3(6.4f, 0.3f, 6.6f), tb, hgAshlarDark, false);
            for (int i = 0; i < 4; i++)
                foreach (int s in new[] { -1, 1 })
                {
                    if (ruined && i % 2 == 1) continue;
                    float off = (i - 1.5f) * 1.6f;
                    Vector3 p = Arc(F, R + 0.4f + s * 2.95f, tb, top + 0.75f) + Quaternion.Euler(0, tb, 0) * new Vector3(off, 0, 0);
                    Box("Tower Merlon", p, new Vector3(0.8f, 0.9f, 0.4f), tb, hgAshlar, false);
                }
            Box("Tower Slit", Arc(F, R + 3.52f, tb, hiY - 2.0f), new Vector3(0.3f, 1.4f, 0.04f), tb, vGlass, false);
            if (royal)   // a blue cap and a banner on every tower of the capital
            {
                var cap = new GameObject("Tower Roof"); cap.transform.SetParent(root, false); cap.transform.position = Arc(F, R + 0.4f, tb, top + 1.2f);
                cap.transform.rotation = Quaternion.Euler(0, tb + 45f, 0); cap.transform.localScale = new Vector3(6.2f, 4.2f, 6.2f);
                cap.AddComponent<MeshFilter>().sharedMesh = ConeMesh(4); cap.AddComponent<MeshRenderer>().sharedMaterial = sgBlue;
                Box("Tower Banner", Arc(F, R + 3.56f, tb, hiY - 4.4f), new Vector3(1.4f, 3.6f, 0.05f), tb, sgBlue, false);
                Box("Banner Cross", Arc(F, R + 3.6f, tb, hiY - 4.0f), new Vector3(0.18f, 1.6f, 0.03f), tb, sgGold, false);
                Box("Banner Cross Arm", Arc(F, R + 3.6f, tb, hiY - 3.7f), new Vector3(0.8f, 0.18f, 0.03f), tb, sgGold, false);
            }
        }
        // the gate: at a stair's head, two piers and an arch over the gap in the parapet; at ground level (the Outer Gate),
        // two gate towers, the arch, one leaf of the gate fallen
        float gx = Mathf.Rad2Deg * (b.level_gate ? 3.6f : 2.6f) / R;
        if (b.level_gate)
        {
            float g0 = GroundAt(terrain, Arc(F, R - T / 2, gate, 0));
            foreach (int s in new[] { -1, 1 })
            {
                float tb = gate + s * (gx + Mathf.Rad2Deg * 3.2f / R);
                float bottom = Mathf.Min(GroundAt(terrain, Arc(F, R + 1f, tb, 0)), g0) - 1.5f, top = hiY + 9f;
                Box("Gate Tower", Arc(F, R - 1.0f, tb, (top + bottom) / 2), new Vector3(6.0f, top - bottom, 7.0f), tb, hgAshlar);
                for (int i = 0; i < 3; i++) Box("Gate Tower Merlon", Arc(F, R + 2.2f, tb, top + 0.45f) + Quaternion.Euler(0, tb, 0) * new Vector3((i - 1) * 2.0f, 0, 0), new Vector3(0.9f, 0.9f, 0.5f), tb, hgAshlar, false);
            }
            for (int k = 0; k < 7; k++)
            {
                float t = (k + 0.5f) / 7f, ab = gate - gx + 2 * gx * t;
                Box("Gate Arch", Arc(F, R - T / 2, ab, hiY + 5.6f + Mathf.Sin(t * Mathf.PI) * 0.8f + 1.2f), new Vector3(Mathf.Deg2Rad * 2 * gx * R / 7f + 0.05f, 1.2f + (1 - Mathf.Sin(t * Mathf.PI)) * 1.0f, T + 0.6f), ab, k % 2 == 0 ? hgAshlar : hgAshlarDark, false);
            }
            Box("Over the Gate", Arc(F, R - T / 2, gate, hiY + 8.2f), new Vector3(Mathf.Deg2Rad * 2 * gx * R + 1f, 2.2f, T + 0.6f), gate, hgAshlar);
            if (royal)   // the Great Gate's leaves, whole, standing open against the passage walls; the royal arms over the arch
            {
                foreach (int s in new[] { -1, 1 }) Box("Gate Leaf (open)", Arc(F, R - T + 0.2f, gate + s * gx * 0.92f, g0 + 3.0f), new Vector3(0.35f, 6.0f, 3.4f), gate + s * 80f, hgBronze, false);
                Box("The Royal Arms", Arc(F, R + 0.35f, gate, hiY + 7.2f), new Vector3(2.4f, 2.8f, 0.12f), gate, sgBlue, false);
                Box("The Royal Arms (cross)", Arc(F, R + 0.42f, gate, hiY + 7.3f), new Vector3(0.36f, 2.0f, 0.06f), gate, sgGold, false);
                Box("The Royal Arms (cross arm)", Arc(F, R + 0.42f, gate, hiY + 7.7f), new Vector3(1.4f, 0.36f, 0.06f), gate, sgGold, false);
            }
            else
            {
                Box("The Fallen Leaf", Arc(F, R + 1.8f, gate + gx * 0.5f, g0 + 0.25f), new Vector3(3.0f, 0.4f, 5.0f), gate + 20f, hgBronze);
                Box("The Hanging Leaf", Arc(F, R - T + 0.6f, gate - gx * 0.75f, g0 + 2.8f), new Vector3(0.35f, 5.6f, 3.2f), gate + 60f, hgBronze, false);
            }
            var mark = new GameObject(royal ? b.name + " Great Gate (outside)" : "Hellgate Outer Gate (outside)"); mark.transform.SetParent(root, false); mark.transform.position = Arc(F, R + 8f, gate, g0);
        }
        else
        {
            foreach (int s in new[] { -1, 1 })
                Box("Gate Pier", Arc(F, R - 0.5f, gate + s * gx, hiY + 2.4f), new Vector3(1.2f, 4.8f, 1.2f), gate, hgAshlar);
            for (int k = 0; k < 5; k++)
            {
                float t = (k + 0.5f) / 5f, ab = gate - gx + 2 * gx * t;
                Box("Gate Arch", Arc(F, R - 0.5f, ab, hiY + 4.0f + Mathf.Sin(t * Mathf.PI) * 0.6f), new Vector3(Mathf.Deg2Rad * 2 * gx * R / 5f + 0.05f, 0.7f, 1.2f), ab, k % 2 == 0 ? hgAshlar : hgAshlarDark, false);
            }
            Box("Gate Crown", Arc(F, R - 0.5f, gate, hiY + 5.2f), new Vector3(Mathf.Deg2Rad * 2 * gx * R + 1.4f, 0.6f, 1.4f), gate, hgAshlarDark, false);
            Box("Stair Head", Arc(F, R + 1.95f, gate, hiY - 0.25f), new Vector3(Mathf.Deg2Rad * 2 * gx * R + 2.0f, 0.5f, 3.9f), gate, hgAshlarDark);
        }
        // the Great Stair's flights: along the face from the circle below, up to the gate
        foreach (float foot in b.stairs ?? new float[0])
        {
            float footGround = GroundAt(terrain, Arc(F, R + 2.1f, foot, 0));
            float y0 = Mathf.Min(loY, footGround), H = hiY - y0;
            int n = Mathf.Max(4, Mathf.CeilToInt(H / 0.18f));
            float span = Mathf.DeltaAngle(foot, gate);
            float endGap = Mathf.Sign(span) * gx;   // stop at the gate's pier
            float tread = Mathf.Abs(span - endGap) * Mathf.Deg2Rad * (R + 2.1f) / n;
            for (int k = 0; k < n; k++)
            {
                float t = (k + 0.5f) / n, ab = foot + (span - endGap) * t, stepTop = y0 + (k + 1) * H / n;
                float below = Mathf.Min(GroundAt(terrain, Arc(F, R + 2.1f, ab, 0)), y0) - 0.6f;
                Box("Stair", Arc(F, R + 2.1f, ab, (stepTop + below) / 2), new Vector3(tread + 0.04f, stepTop - below, 3.6f), ab, hgAshlar);
                if (k % 2 == 0)
                    Box("Stair Balustrade", Arc(F, R + 4.1f, ab, (stepTop + 0.9f + below) / 2), new Vector3(tread * 2 + 0.05f, stepTop + 0.9f - below, 0.4f), ab, hgAshlarDark);
            }
            Box("Stair Foot", Arc(F, R + 2.1f, foot - Mathf.Sign(span) * 0.8f * Mathf.Rad2Deg / R, y0 - 0.1f), new Vector3(1.6f, 0.4f, 4.0f), foot, hgAshlarDark, false);
        }
        var place = root.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 6f;
        root.position = root.position;   // (the pieces are placed in world space)
        if (royal) { hgAshlar = keepA; hgAshlarDark = keepD; hgBronze = keepB; }
    }

    // ---------- the old kings: standing on their plinths, or thrown down beside them ----------
    static void KingStatue(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        HellgateMaterials();
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, -1, 0.0f);
        f.Put("Plinth", new Vector3(0, 0.7f, 0), new Vector3(1.8f, 1.4f, 1.8f), hgAshlarDark);
        Material st = hgAshlar;
        if (!b.fallen)
        {
            f.Put("King (robe)", new Vector3(0, 2.9f, 0), new Vector3(1.1f, 3.0f, 0.8f), st);
            f.Put("King (shoulders)", new Vector3(0, 4.5f, 0), new Vector3(1.4f, 0.4f, 0.8f), st, default, false);
            f.Put("King (head)", new Vector3(0, 5.0f, 0), new Vector3(0.6f, 0.7f, 0.6f), st, default, false);
            f.Put("King (crown)", new Vector3(0, 5.5f, 0), new Vector3(0.7f, 0.3f, 0.7f), st, default, false);
            f.Put("King (sword, point down)", new Vector3(0, 2.6f, 0.5f), new Vector3(0.14f, 2.6f, 0.1f), st, default, false);
            f.Put("King (sword hilt)", new Vector3(0, 3.9f, 0.5f), new Vector3(0.7f, 0.14f, 0.12f), st, default, false);
        }
        else
        {
            f.Put("King (thrown down)", new Vector3(0.4f, 0.45f, 2.6f), new Vector3(1.1f, 0.8f, 3.0f), st, new Vector3(0, 12, 6));
            f.Put("King (head, rolled away)", new Vector3(-0.9f, 0.32f, 4.7f), new Vector3(0.6f, 0.62f, 0.7f), st, new Vector3(20, 40, 75), false);
            f.Put("King (feet, still on the plinth)", new Vector3(0, 1.75f, 0), new Vector3(1.0f, 0.7f, 0.7f), st, default, false);
        }
    }

    // ---------- the throne hall's doors, carved in the cliff under the crater, between two colossal kings ----------
    static void ThroneHall(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer, List<LuminarUsePoint> points)
    {
        HellgateMaterials();
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.0f);
        // low down where the cliff is (the frame stands on the forecourt; the carved face is let into the rock behind)
        float g = GroundAt(terrain, c); f.root.position = new Vector3(c.x, Mathf.Min(g, VY(42f)) + 0.05f, c.z); f.floor = f.root.position.y;
        float W = 30f, H = 34f;
        var shutParts = new List<GameObject>();
        f.Put("Cut Face", new Vector3(0, H / 2 - 2f, -4.0f), new Vector3(W, H, 8f), hgRock, default, true, true);
        f.Put("Steps 1", new Vector3(0, 0.2f, 3.2f), new Vector3(14f, 0.4f, 3.0f), hgAshlarDark);
        f.Put("Steps 2", new Vector3(0, 0.6f, 2.1f), new Vector3(12f, 0.4f, 2.2f), hgAshlarDark);
        f.Put("Steps 3", new Vector3(0, 1.0f, 1.0f), new Vector3(10f, 0.4f, 2.0f), hgAshlarDark);
        f.Put("Threshold", new Vector3(0, 1.0f, -0.4f), new Vector3(8f, 0.4f, 1.2f), hgAshlarDark);
        // the doorway: pilasters, a lintel, a pediment, and the doors of bronze, shut, a seam of violet light between them
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Pilaster", new Vector3(s * 4.4f, 7.0f, -0.2f), new Vector3(1.4f, 12f, 0.8f), hgAshlar);
            var leaf = f.Put("Door Leaf", new Vector3(s * 1.55f, 5.7f, -0.55f), new Vector3(3.0f, 9.4f, 0.3f), hgBronze, default, true, true);
            shutParts.Add(leaf);
            for (int i = 0; i < 4; i++) shutParts.Add(f.Put("Door Boss", new Vector3(s * 1.55f, 2.6f + i * 2.2f, -0.35f), new Vector3(1.6f, 0.18f, 0.12f), hgBronze, default, false));
        }
        shutParts.Add(f.Put("The Seam", new Vector3(0, 5.7f, -0.5f), new Vector3(0.12f, 9.4f, 0.32f), hgViolet, default, false));
        // the doors open once all ten chapels are free (LuminarAllChapels): then the way in to the finale (menu 30)
        var shut = new GameObject("The Bronze Doors (shut, until all ten chapels are free)"); shut.transform.SetParent(f.root, false);
        foreach (var sp in shutParts) sp.transform.SetParent(shut.transform, true);
        var shutShow = shut.AddComponent<LuminarFlagShow>(); shutShow.flag = LuminarAllChapels.Flag; shutShow.invert = true;
        var open = new GameObject("The Bronze Doors (open)"); open.transform.SetParent(f.root, false);
        open.AddComponent<LuminarFlagShow>().flag = LuminarAllChapels.Flag;
        var openHolder = new GameObject("Open"); openHolder.transform.SetParent(open.transform, false);
        foreach (int s2 in new[] { -1, 1 }) f.Put("Door Leaf (swung in)", new Vector3(s2 * 2.9f, 5.7f, -2.0f), new Vector3(0.3f, 9.4f, 3.0f), hgBronze).transform.SetParent(openHolder.transform, true);
        f.Put("The Dark Within (violet)", new Vector3(0, 5.7f, -1.2f), new Vector3(5.6f, 9.4f, 0.1f), Matte("Throne Hall Dark", new Color(0.05f, 0.02f, 0.07f)), default, false).transform.SetParent(openHolder.transform, true);
        var inside = new GameObject("Into the Throne Hall").AddComponent<LuminarUsePoint>(); inside.transform.SetParent(openHolder.transform, false);
        inside.transform.position = f.World(new Vector3(0, 1.2f, 0.6f));
        inside.action = LuminarUsePoint.ActionKind.Enter; inside.label = "the throne hall"; inside.scene = HellThroneScene; inside.arriveAt = "Throne Hall Doors (inside)"; inside.reach = 2.6f;
        inside.lines = new[] { "The bronze doors stand open. Beyond them a long dark hall goes into the mountain, and far down it ten lamps are burning." };
        points.Add(inside);
        var outsideM = new GameObject("The Throne Hall (outside)"); outsideM.transform.SetParent(f.root, false);
        outsideM.transform.localPosition = new Vector3(0, 1.3f, 3.0f); outsideM.transform.localRotation = Quaternion.identity;
        f.root.gameObject.AddComponent<LuminarAllChapels>();
        f.Put("Lintel", new Vector3(0, 13.4f, -0.1f), new Vector3(11f, 1.2f, 1.0f), hgAshlar, default, false);
        for (int k = 0; k < 6; k++)
        {
            float t = (k + 0.5f) / 6f;
            f.Put("Pediment", new Vector3(-5f + 10f * t, 14.2f + (1 - Mathf.Abs(2 * t - 1)) * 2.2f, -0.1f), new Vector3(10f / 6f + 0.05f, 1.2f, 0.9f), hgAshlar, default, false);
        }
        // the two colossal kings, cut from the living rock, crowned, hands on their swords
        foreach (int s in new[] { -1, 1 })
        {
            float x = s * 10.5f;
            f.Put("Colossus Base", new Vector3(x, 1.5f, 0.2f), new Vector3(6f, 3f, 5f), hgRock);
            f.Put("Colossus (robe)", new Vector3(x, 9.0f, -0.6f), new Vector3(4.6f, 12f, 3.4f), hgRock, default, true, true);
            f.Put("Colossus (shoulders)", new Vector3(x, 15.6f, -0.6f), new Vector3(6.2f, 1.4f, 3.4f), hgRock, default, false);
            f.Put("Colossus (head)", new Vector3(x, 17.6f, -0.4f), new Vector3(2.4f, 2.8f, 2.4f), hgRock, default, false);
            f.Put("Colossus (crown)", new Vector3(x, 19.4f, -0.4f), new Vector3(2.8f, 1.0f, 2.8f), hgRock, default, false);
            f.Put("Colossus (sword)", new Vector3(x, 8.0f, 1.3f), new Vector3(0.6f, 10f, 0.4f), hgRock, default, false);
            f.Put("Colossus (hilt)", new Vector3(x, 13.2f, 1.3f), new Vector3(3.0f, 0.6f, 0.5f), hgRock, default, false);
        }
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Door Brazier", new Vector3(s * 6.2f, 1.9f, 2.0f), new Vector3(0.9f, 0.3f, 0.9f), vIron, default, false);
            f.Put("Door Brazier Fire", new Vector3(s * 6.2f, 2.15f, 2.0f), new Vector3(0.6f, 0.3f, 0.6f), hgViolet, default, false);
            var l = new GameObject("Violet Light").AddComponent<Light>(); l.transform.SetParent(f.root, false); l.transform.localPosition = new Vector3(s * 6.2f, 3.0f, 2.0f);
            l.type = LightType.Point; l.range = 12f; l.intensity = 1.6f; l.color = new Color(0.65f, 0.35f, 1f); l.shadows = LightShadows.None;
        }
        var dp = DoorPoint(f, new Vector3(0, 1.2f, 1.4f), b.name, b.lines);
        if (dp != null) { dp.verb = "Look up at"; points.Add(dp); }
        var place = f.root.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 14f;
    }

    // ---------- the two vaults under the Third Circle: a stair going down into the dark ----------
    static void VaultStair(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer, List<LuminarUsePoint> points)
    {
        HellgateMaterials();
        if (b.style == "ossuary") { PilgrimOssuary(parent, b, c, terrain, wallLayer, points); return; }
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.0f);
        float W = b.w, D = b.d;
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Stairwell Side", new Vector3(s * (W / 2 - 0.3f), 0.45f, 0), new Vector3(0.6f, 0.9f, D), hgAshlar, default, true, true);
            f.Put("Carved Crown", new Vector3(s * (W / 2 - 0.3f), 1.15f, D / 2 - 0.3f), new Vector3(0.7f, 0.5f, 0.5f), hgAshlarDark, default, false);
        }
        f.Put("Stairwell Back", new Vector3(0, 0.45f, -D / 2 + 0.3f), new Vector3(W, 0.9f, 0.6f), hgAshlar, default, true, true);
        for (int i = 0; i < 5; i++)
            f.Put("Step Down", new Vector3(0, -0.2f - i * 0.4f, D / 2 - 0.6f - i * 0.45f), new Vector3(W - 1.2f, 0.12f, 0.45f), hgAshlarDark, default, false);
        f.Put("The Dark Below", new Vector3(0, -1.2f, 0), new Vector3(W - 1.2f, 0.05f, D - 1.2f), Matte("Cata Pitch Dark", new Color(0.005f, 0.005f, 0.005f)), default, false);
        f.Put("Iron Door (far down)", new Vector3(0, -1.0f, -D / 2 + 0.65f), new Vector3(W - 1.6f, 1.8f, 0.1f), vIron, default, false);
        var dp = DoorPoint(f, new Vector3(-1.2f, 0, D / 2 + 0.9f), b.name, b.lines);
        if (dp != null) { dp.verb = "Look down"; points.Add(dp); }
        string scene = b.name == "The Undercroft of the Kings" ? HellUndercroftScene : b.name == "The Deep Archive" ? HellArchiveScene : null;
        if (scene != null)   // its own little scene (menu 29)
        {
            var down = new GameObject("Down the Stair").AddComponent<LuminarUsePoint>(); down.transform.SetParent(f.root, false);
            down.transform.position = f.World(new Vector3(0, 0, D / 2 + 0.4f));
            down.action = LuminarUsePoint.ActionKind.Enter; down.label = b.name + " (down the stair)"; down.scene = scene; down.arriveAt = b.name + " Stair Foot"; down.reach = 2.0f;
            points.Add(down);
            var outside = new GameObject(b.name + " (outside)"); outside.transform.SetParent(f.root, false);
            outside.transform.localPosition = new Vector3(0, 0.1f, D / 2 + 2.2f); outside.transform.localRotation = Quaternion.identity;
        }
    }

    // ---------- a broken bastion: two towers, ladders up, a plank walk between their tops ----------
    static void Bastion(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer)
    {
        HellgateMaterials();
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.05f);
        float TW = 4.6f, H = 11f, x0 = b.w / 2 - TW / 2;
        foreach (int s in new[] { -1, 1 })
        {
            float h = s < 0 ? H : H - 1.6f;   // one of them broken lower
            f.Put("Bastion Tower", new Vector3(s * x0, h / 2, 0), new Vector3(TW, h, TW), hgAshlar, default, true, true);
            f.Put("Tower Top", new Vector3(s * x0, h + 0.1f, 0), new Vector3(TW + 0.3f, 0.2f, TW + 0.3f), hgAshlarDark);
            for (int i = 0; i < 3; i++) foreach (int e in new[] { -1, 1 })
                    if (!(s > 0 && i == 2)) f.Put("Merlon", new Vector3(s * x0 + (i - 1) * 1.6f, h + 0.65f, e * (TW / 2)), new Vector3(0.8f, 0.9f, 0.4f), hgAshlar, default, false);
            // the ladder up its front
            foreach (int e in new[] { -1, 1 }) f.Put("Ladder Rail", new Vector3(s * x0 + e * 0.3f, h / 2, TW / 2 + 0.12f), new Vector3(0.07f, h, 0.07f), vLogDark, default, false);
            for (float y = 0.35f; y < h; y += 0.35f) f.Put("Ladder Rung", new Vector3(s * x0, y, TW / 2 + 0.12f), new Vector3(0.6f, 0.05f, 0.05f), vTimber, default, false);
            var board = f.Put("Ladder (climb)", new Vector3(s * x0, h / 2, TW / 2 + 0.06f), new Vector3(0.7f, h, 0.06f), vTimber, default, true, false);
            Object.DestroyImmediate(board.GetComponent<MeshRenderer>()); board.isStatic = false;
            board.AddComponent<LuminarClimbable>().ladder = true;
        }
        // the plank walk between them, at the lower tower's height
        float wy = H - 1.6f;
        float gap = 2 * x0 - TW;
        f.Put("Plank Walk", new Vector3(0, wy - 0.05f, 0), new Vector3(gap + 0.4f, 0.12f, 1.2f), vPlank);
        foreach (int e in new[] { -1, 1 }) f.Put("Walk Rope", new Vector3(0, wy + 0.9f, e * 0.6f), new Vector3(gap, 0.05f, 0.05f), vStraw, default, false);
        f.Put("Walk Step (up to the high tower)", new Vector3(-x0 + TW / 2 + 0.3f, wy + 0.4f, 0), new Vector3(0.6f, 0.8f, 1.2f), vPlank);
    }

    // ---------- the old kings' tombs: an enclosure open to the sky, ten tomb-chests, the last lid never carved ----------
    static void KingsTombs(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer, List<LuminarUsePoint> points)
    {
        HellgateMaterials();
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.05f);
        float W = b.w, D = b.d;
        f.Put("Enclosure Back", new Vector3(0, 1.0f, -D / 2 + 0.2f), new Vector3(W, 2.0f, 0.4f), hgAshlar, default, true, true);
        foreach (int s in new[] { -1, 1 }) f.Put("Enclosure Side", new Vector3(s * (W / 2 - 0.2f), 1.0f, 0), new Vector3(0.4f, 2.0f, D), hgAshlar, default, true, true);
        f.Put("Tomb Floor", new Vector3(0, 0.02f, 0), new Vector3(W - 0.4f, 0.04f, D - 0.4f), hgAshlarDark, default, false);
        for (int i = 0; i < 10; i++)
        {
            float x = -W / 2 + 0.9f + (i % 5) * (W - 1.8f) / 4f, z = i < 5 ? -D / 4 : D / 6;
            f.Put("Tomb Chest", new Vector3(x, 0.45f, z), new Vector3(0.9f, 0.9f, 1.9f), hgAshlar);
            if (i < 9)
            {
                f.Put("Effigy", new Vector3(x, 1.0f, z + 0.1f), new Vector3(0.5f, 0.2f, 1.5f), hgAshlarDark, default, false);
                f.Put("Carved Cross", new Vector3(x, 1.05f, z - 0.75f), new Vector3(0.08f, 0.1f, 0.35f), cGoldOr(), default, false);
                f.Put("Laid-down Crown", new Vector3(x, 1.12f, z - 0.55f), new Vector3(0.3f, 0.1f, 0.2f), cGoldOr(), default, false);
            }
        }
        var dp = DoorPoint(f, new Vector3(0, 0, D / 2 + 0.8f), b.name, b.lines);
        if (dp != null) { dp.verb = "Look at"; points.Add(dp); }
    }
    static Material cGoldOr() => Matte("Look Gold", new Color(0.85f, 0.68f, 0.30f));

    // ---------- the Court of the Fallen Kings: a paved court, a colonnade round it, the old kings in a ring, most thrown down ----------
    static void KingsCourt(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer)
    {
        HellgateMaterials();
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.05f);
        float W = b.w, D = b.d;
        f.Put("Court Paving", new Vector3(0, 0.02f, 0), new Vector3(W, 0.04f, D), hgAshlarDark, default, false);
        for (float x = -W / 2; x <= W / 2 + 0.01f; x += W / 6)
            foreach (int s in new[] { -1, 1 })
            {
                if ((int)(x * 7 + s * 3) % 3 == 0) { f.Put("Fallen Column", new Vector3(x + 1.0f, 0.35f, s * (D / 2 - 0.3f) - s * 1.2f), new Vector3(0.6f, 0.6f, 3.0f), hgAshlar, new Vector3(0, 30 * s, 0)); continue; }
                f.Put("Column", new Vector3(x, 2.0f, s * (D / 2 - 0.3f)), new Vector3(0.6f, 4.0f, 0.6f), hgAshlar);
            }
        f.Put("Dry Fountain", new Vector3(0, 0.4f, 0), new Vector3(3.0f, 0.8f, 3.0f), hgAshlar);
        f.Put("Dry Fountain Basin", new Vector3(0, 0.78f, 0), new Vector3(2.4f, 0.05f, 2.4f), hgRock, default, false);
        var rnd = new System.Random(5);
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI / 4f, x = Mathf.Sin(a) * W * 0.32f, z = Mathf.Cos(a) * D * 0.32f;
            bool down = i % 3 != 1;
            f.Put("King's Plinth", new Vector3(x, 0.5f, z), new Vector3(1.4f, 1.0f, 1.4f), hgAshlarDark);
            if (down) f.Put("Fallen King", new Vector3(x * 0.8f, 0.4f, z * 0.8f), new Vector3(0.9f, 0.7f, 2.6f), hgAshlar, new Vector3(0, i * 45 + 20, 8), true);
            else f.Put("Standing King", new Vector3(x, 2.5f, z), new Vector3(0.9f, 3.0f, 0.7f), hgAshlar);
        }
    }

    // a ruin's dressing, by its style: the Hall of Records' shelves and spilled books, the barracks' cots and spear-racks
    static void RuinDressing(Transform parent, VBuilding b, Vector3 c, Terrain terrain, List<LuminarUsePoint> points)
    {
        if (string.IsNullOrEmpty(b.style) && (b.lines == null || b.lines.Length == 0)) return;
        Frame f = MakeFrame(parent, b.name + " (inside)", c, b.yaw, b.w, b.d, terrain, -1, 0.02f);
        if (b.style == "library")
            for (int i = 0; i < 5; i++)
            {
                float x = -b.w / 2 + 1.5f + i * (b.w - 3f) / 4f;
                f.Put("Shelf", new Vector3(x, 1.1f, -b.d / 2 + 0.8f), new Vector3(1.6f, 2.2f, 0.5f), vLogDark);
                f.Put("Rotting Books", new Vector3(x, 1.5f, -b.d / 2 + 0.75f), new Vector3(1.4f, 0.3f, 0.35f), vBook, default, false);
                f.Put("Spilled Books", new Vector3(x + 0.3f, 0.1f, -b.d / 2 + 1.6f), new Vector3(0.9f, 0.2f, 0.6f), vBook, new Vector3(0, 25 * i, 0), false);
            }
        if (b.style == "barracks")
            for (int i = 0; i < 5; i++)
            {
                float x = -b.w / 2 + 1.5f + i * (b.w - 3f) / 4f;
                f.Put("Broken Cot", new Vector3(x, 0.25f, -b.d / 2 + 1.6f), new Vector3(0.9f, 0.5f, 2.0f), vLogDark, new Vector3(0, 0, i % 2 == 0 ? 0 : 8));
                f.Put("Spear Rack", new Vector3(x, 1.0f, b.d / 2 - 1.0f), new Vector3(1.2f, 2.0f, 0.2f), vIron, default, false);
            }
        var dp = DoorPoint(f, new Vector3(0, 0, 0), b.name, b.lines);
        if (dp != null) { dp.verb = "Look round"; points.Add(dp); }
    }

    // the Desecrated Cathedral: the cathedral blackened, violet light in its windows
    static void Desecrate(Transform village, string name)
    {
        HellgateMaterials();
        Transform t = village.Find(name);
        if (t == null) return;
        var black = Matte("Desecrated Stone", new Color(0.22f, 0.20f, 0.21f));
        var blackDark = Matte("Desecrated Stone Dark", new Color(0.14f, 0.13f, 0.14f));
        foreach (var r in t.GetComponentsInChildren<MeshRenderer>())
        {
            var m = r.sharedMaterial; if (m == null) continue;
            if (m == vStone || m == tStone || m == vPlaster) r.sharedMaterial = black;
            else if (m == vDarkStone || m == tStoneDark) r.sharedMaterial = blackDark;
            else if (m == vGlass) r.sharedMaterial = hgViolet;
        }
    }
}
