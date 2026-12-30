using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

// Menu 6, the mountain pieces (Crystalpeak first; simple art): a raised platform with its retaining wall and steps (the
// terrain generator has raised the ground), terraces of crops behind their dry-stone walls, and the falls: snowmelt off
// the cliff into a pool, a cave behind the falling water. Granite houses are cottages in the "granite" style; the
// cathedral is the chapel in the "cathedral" style (a taller tower); a pool with "hot" steams.
public static partial class LuminarSceneBuilder
{
    static void Platform(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        float top = GroundAt(terrain, c);
        var t = new GameObject(b.name).transform; t.SetParent(parent, false); t.SetPositionAndRotation(new Vector3(c.x, top, c.z), Quaternion.Euler(0, b.yaw, 0));
        var f = new Frame { root = t, floor = top };
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Retaining Wall", new Vector3(s * b.w / 2, -1.2f, 0), new Vector3(0.8f, 3.0f, b.d), tStone);
            f.Put("Retaining Wall", new Vector3(0, -1.2f, s * b.d / 2), new Vector3(b.w, 3.0f, 0.8f), tStone);
            f.Put("Coping", new Vector3(s * b.w / 2, 0.35f, 0), new Vector3(1.0f, 0.3f, b.d), tStoneDark, default, false);
        }
        for (int k = 0; k < 8; k++)   // the steps up from the plaza, out of its front
            f.Put("Platform Step", new Vector3(0, -0.15f - k * 0.28f, b.d / 2 + 0.4f + k * 0.4f), new Vector3(6f, 0.3f, 0.5f), tStoneDark);
    }

    static void Terrace(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        float top = GroundAt(terrain, c);
        var t = new GameObject(b.name).transform; t.SetParent(parent, false); t.SetPositionAndRotation(new Vector3(c.x, top, c.z), Quaternion.Euler(0, b.yaw, 0));
        var f = new Frame { root = t, floor = top };
        f.Put("Terrace Wall", new Vector3(0, -1.6f, b.d / 2), new Vector3(b.w, 3.6f, 0.7f), tStoneDark);   // its downhill face
        for (float x = -b.w / 2 + 0.8f; x < b.w / 2; x += 1.1f)
            f.Put(b.name.EndsWith("1") || b.name.EndsWith("2") ? "Potatoes" : "Barley", new Vector3(x, 0.25f, 0), new Vector3(0.5f, 0.45f, b.d - 1.6f),
                b.name.EndsWith("1") || b.name.EndsWith("2") ? vGreen : vStraw, default, false);
    }

    static void Falls(Transform parent, VBuilding b, Vector3 c, Terrain terrain, List<LuminarUsePoint> points)
    {
        float g = GroundAt(terrain, c);
        var t = new GameObject(b.name).transform; t.SetParent(parent, false); t.SetPositionAndRotation(new Vector3(c.x, g, c.z), Quaternion.Euler(0, b.yaw, 0));
        var f = new Frame { root = t, floor = g };
        Material fall = Glow("Falling Water", new Color(0.80f, 0.90f, 1.0f), 0.4f);
        const float H = 18f;
        f.Put("Cliff", new Vector3(0, H / 2 - 1f, -3.5f), new Vector3(b.w + 10f, H + 2f, 3f), Matte("Mountain Rock", new Color(0.46f, 0.47f, 0.50f)));
        f.Put("Cave Mouth", new Vector3(0, 1.8f, -1.9f), new Vector3(3.2f, 3.6f, 0.2f), tDark != null ? tDark : vGlass, default, false);
        f.Put("Cave Floor", new Vector3(0, 0.05f, -1.2f), new Vector3(3.2f, 0.1f, 1.8f), tStoneDark);
        var sheet = Solid("Falling Water", t, f.World(new Vector3(0, H / 2, 0.4f)), new Vector3(b.w * 0.6f, H, 0.15f), t.rotation, fall);
        Object.DestroyImmediate(sheet.GetComponent<Collider>());   // you walk in under it
        f.Put("Falls Pool", new Vector3(0, 0.03f, 2.6f), new Vector3(b.w, 0.06f, 4f), vWater, default, false);
        f.Put("Spray", new Vector3(0, 0.6f, 1.4f), new Vector3(b.w * 0.7f, 1.2f, 1.6f), Glow("Spray", new Color(0.9f, 0.95f, 1f), 0.25f), default, false);
        var glow = new GameObject("Blue Light").AddComponent<Light>();
        glow.transform.SetParent(t, false); glow.transform.localPosition = new Vector3(0, 1.6f, -2.6f);
        glow.type = LightType.Point; glow.range = 6f; glow.intensity = 1.4f; glow.color = new Color(0.5f, 0.75f, 1f); glow.shadows = LightShadows.None;
        var u = new GameObject("The Cave").AddComponent<LuminarUsePoint>();
        u.transform.SetParent(t, false); u.transform.localPosition = new Vector3(0, 0, -0.6f);
        // in under the falling water and down into the frost-crypts (menu 19); back out to here
        u.action = LuminarUsePoint.ActionKind.Enter; u.label = "the cave behind the falls (down into the crypts)"; u.verb = "Go in under the falls to"; u.reach = 2.6f;
        u.scene = FrostCryptsScene; u.arriveAt = "Falls Stair Foot";
        u.lines = b.lines != null && b.lines.Length > 0 ? b.lines : new[] { "A cave behind the falling water." };
        points.Add(u);
        var outside = new GameObject("Behind the Falls (outside)"); outside.transform.SetParent(t, false);
        outside.transform.localPosition = new Vector3(0, 0.1f, 4.9f); outside.transform.localRotation = Quaternion.identity;
        var place = t.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 10f;
    }
}

public static partial class LuminarSceneBuilder
{
    // A flight of stone steps from h0 at its back to h1 at its front (heights above the village), down a cliff or a bank
    static void Stairs(Transform parent, VBuilding b, Vector3 c)
    {
        var t = new GameObject(b.name).transform; t.SetParent(parent, false);
        t.SetPositionAndRotation(new Vector3(c.x, villageCentre.y, c.z), Quaternion.Euler(0, b.yaw, 0));
        var f = new Frame { root = t, floor = villageCentre.y };
        float drop = b.h0 - b.h1;
        int n = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(drop) / 0.3f));
        float run = b.d / n;
        for (int k = 0; k < n; k++)
        {
            float y = b.h0 - (k + 1) * drop / n, z = -b.d / 2 + (k + 0.5f) * run;
            f.Put("Step", new Vector3(0, y - 0.15f - 0.6f, z), new Vector3(b.w, 0.3f + 1.2f, run + 0.02f), tStoneDark);
            if (k % 4 == 0)
                foreach (int s in new[] { -1, 1 })
                    f.Put("Stair Wall", new Vector3(s * (b.w / 2 + 0.25f), y + 0.3f, z), new Vector3(0.5f, 1.6f, run * 4f), tStone, default, true);
        }
    }

    // ---------- the monastery on the mountain (Zak, Dec 2026: "lightly fortified, but more monastic and quiet, a serene
    // mountaintop village"; after Sinai, Athos, Rila and Meteora) ----------
    static Material mGranite, mGraniteDark, mSnow, mWhite, mStripe, mStraw;
    static void MonasteryMaterials()
    {
        if (tStone == null) TownMaterials();
        if (mGranite != null) return;
        mGranite = Matte("Monastery Granite", new Color(0.60f, 0.59f, 0.57f));
        mGraniteDark = Matte("Monastery Granite Dark", new Color(0.44f, 0.43f, 0.42f));
        mSnow = Matte("Snow", new Color(0.95f, 0.97f, 0.99f));
        mWhite = Matte("Monastery Whitewash", new Color(0.90f, 0.88f, 0.84f));
        mStripe = Matte("Arch Stripe Red", new Color(0.55f, 0.25f, 0.18f));
        mStraw = Matte("Skep Straw", new Color(0.76f, 0.62f, 0.34f));
    }

    // the Pilgrims' Gate (and the Lake Gate): one arch in a low granite wall, a bell under a little roof, a bell-rope; no towers,
    // no battlements (Sinai's way: a wall and a door, and the cliff for the rest)
    static void PilgrimGate(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer, List<LuminarUsePoint> points)
    {
        MonasteryMaterials();
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w + 14f, b.d, terrain, wallLayer, 0.05f);
        float G = b.w, H = 4.6f, P = 1.4f;
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Gate Pier", new Vector3(s * (G / 2 + P / 2), H / 2, 0), new Vector3(P, H, b.d), mGranite, default, true, true);
            f.Put("Low Wall", new Vector3(s * (G / 2 + P + 3.5f), 1.3f, 0), new Vector3(7.0f, 2.6f, 0.9f), mGranite, default, true, true);
            f.Put("Wall Coping", new Vector3(s * (G / 2 + P + 3.5f), 2.65f, 0), new Vector3(7.2f, 0.12f, 1.1f), mSnow, default, false);
            for (int k = 0; k < 3; k++) f.Put("Arch Voussoir", new Vector3(s * (G / 2 - 0.3f - k * 0.5f), H - 0.6f + k * 0.25f, 0), new Vector3(0.7f, 0.4f, b.d), k % 2 == 0 ? mGraniteDark : mGranite, default, false);
        }
        f.Put("Over the Arch", new Vector3(0, H + 0.5f, 0), new Vector3(G + 2 * P, 1.0f, b.d), mGranite, default, true, true);
        foreach (int s in new[] { -1, 1 })
            foreach (int e in new[] { -1, 1 })
            {
                f.Put("Jamb Colonnette", new Vector3(s * (G / 2 + 0.08f), (H - 0.6f) / 2, e * (b.d / 2 - 0.25f)), new Vector3(0.18f, H - 0.6f, 0.18f), mGraniteDark, default, false);
                f.Put("Colonnette Capital", new Vector3(s * (G / 2 + 0.08f), H - 0.55f, e * (b.d / 2 - 0.25f)), new Vector3(0.3f, 0.18f, 0.3f), mGranite, default, false);
            }
        f.Put("Icon Niche", new Vector3(0, H + 0.5f, b.d / 2 + 0.01f), new Vector3(0.7f, 0.85f, 0.04f), mGraniteDark, default, false);
        f.Put("The Icon (gilt)", new Vector3(0, H + 0.5f, b.d / 2 + 0.03f), new Vector3(0.48f, 0.62f, 0.03f), Matte("Look Gold", new Color(0.85f, 0.68f, 0.30f)), default, false);
        f.Put("Niche Hood", new Vector3(0, H + 1.0f, b.d / 2 + 0.08f), new Vector3(0.9f, 0.12f, 0.16f), mGranite, default, false);
        // the bell-cote: two little piers, the bell, a slate roof with snow on it, and the cross
        foreach (int s in new[] { -1, 1 }) f.Put("Bell-cote Pier", new Vector3(s * 0.8f, H + 1.6f, 0), new Vector3(0.35f, 1.4f, 0.6f), mGranite, default, false);
        f.Put("Bell", new Vector3(0, H + 1.6f, 0), new Vector3(0.6f, 0.7f, 0.6f), Mat("Bell Bronze", new Color(0.62f, 0.48f, 0.24f)), default, false);
        f.Put("Bell-cote Roof", new Vector3(0, H + 2.45f, 0), new Vector3(2.4f, 0.2f, 1.2f), tSlate, default, false);
        f.Put("Bell-cote Snow", new Vector3(0, H + 2.58f, 0), new Vector3(2.3f, 0.08f, 1.1f), mSnow, default, false);
        f.Put("Cross", new Vector3(0, H + 3.1f, 0), new Vector3(0.1f, 0.9f, 0.1f), vIron, default, false);
        f.Put("Cross Arm", new Vector3(0, H + 3.25f, 0), new Vector3(0.5f, 0.1f, 0.1f), vIron, default, false);
        f.Put("Bell-rope", new Vector3(G / 2 - 0.3f, (H + 1.2f) / 2, b.d / 2 + 0.1f), new Vector3(0.05f, H - 1.2f, 0.05f), vStraw, default, false);
        f.Put("Porter's Bench", new Vector3(-(G / 2 + P + 1.6f), 0.25f, -1.2f), new Vector3(2.0f, 0.5f, 0.5f), mGraniteDark);
        Lantern(f, new Vector3(-(G / 2 + 0.2f), 3.0f, b.d / 2 + 0.25f));
        f.Put("Gate Floor", new Vector3(0, -0.04f, 0), new Vector3(G, 0.1f, b.d), mGraniteDark, default, false);
        if (b.lines != null && b.lines.Length > 0)
        {
            var dp = DoorPoint(f, new Vector3(G / 2 - 0.3f, 0, b.d / 2 + 0.8f), b.name, b.lines);
            if (dp != null) { dp.verb = "Ring the bell at"; points.Add(dp); }
        }
    }

    // the cloister round the cathedral (Rila's): three ranges of cells two storeys high, an arcade of striped arches on the
    // courtyard side, a wooden gallery over it with a rail, a stair up to the gallery, slate roofs under snow; the fourth
    // side a low wall with the gate in it, out to the plaza
    static void Cloister(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer)
    {
        MonasteryMaterials();
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.0f);
        float W = b.w, D = b.d, R = 6.0f, H1 = 3.4f, H2 = 3.0f, walk = 2.6f, bay = 3.0f;
        // a range along a side: 'along' is its length (local axis), 'inward' the way into the courtyard
        void Range(Vector3 mid, Vector3 along, Vector3 inward, float len, bool stairHere)
        {
            Quaternion q = Quaternion.LookRotation(inward, Vector3.up);   // local z = inward, x = along (or minus)
            Vector3 eul = new Vector3(0, q.eulerAngles.y, 0);
            Vector3 P(float a, float y, float i) => mid + along * a + inward * i + Vector3.up * y;
            float half = len / 2;
            f.Put("Outer Wall", P(0, (H1 + H2) / 2, -R / 2 + 0.25f), new Vector3(len, H1 + H2, 0.5f), mWhite, eul, true, true);
            f.Put("Wall Foot", P(0, 0.45f, -R / 2 + 0.2f), new Vector3(len + 0.1f, 0.9f, 0.62f), mGraniteDark, eul, false);
            // the cells: a partition wall behind the walk, cell doors along it, both floors
            float pz = R / 2 - walk;
            f.Put("Cell Wall", P(0, (H1 + H2) / 2, pz - 0.15f), new Vector3(len - 0.2f, H1 + H2, 0.3f), mWhite, eul, true, true);
            for (float a = -half + bay / 2; a < half; a += bay)
            {
                f.Put("Cell Door", P(a, 1.05f, pz + 0.02f), new Vector3(0.9f, 2.1f, 0.06f), vDoor, eul, false);
                f.Put("Cell Door (above)", P(a, H1 + 1.05f, pz + 0.02f), new Vector3(0.9f, 2.1f, 0.06f), vDoor, eul, false);
                f.Put("Cell Window", P(a, H1 + H2 - 1.0f, -R / 2 - 0.01f), new Vector3(0.5f, 0.8f, 0.04f), vGlass, eul, false);
            }
            // the arcade: columns and striped arches carrying the gallery
            for (float a = -half; a <= half + 0.01f; a += bay)
            {
                f.Put("Arcade Column", P(a, H1 / 2, R / 2 - 0.25f), new Vector3(0.45f, H1, 0.45f), mGranite, eul, true, false);
                f.Put("Column Base", P(a, 0.15f, R / 2 - 0.25f), new Vector3(0.62f, 0.3f, 0.62f), mGraniteDark, eul, false);
                f.Put("Carved Capital", P(a, H1 - 0.62f, R / 2 - 0.25f), new Vector3(0.6f, 0.3f, 0.6f), mGranite, new Vector3(0, eul.y + 45, 0), false);
                f.Put("Capital Abacus", P(a, H1 - 0.42f, R / 2 - 0.25f), new Vector3(0.7f, 0.12f, 0.7f), mGraniteDark, eul, false);
                if (a + bay <= half + 0.01f)
                    for (int k = 0; k < 4; k++)
                        f.Put("Striped Arch", P(a + bay * (k + 0.5f) / 4f, H1 - 0.35f + Mathf.Sin((k + 0.5f) / 4f * Mathf.PI) * 0.12f - 0.12f, R / 2 - 0.25f), new Vector3(bay / 4f + 0.02f, 0.45f, 0.4f), k % 2 == 0 ? mStripe : mWhite, eul, false);
            }
            f.Put("Walk Floor", P(0, 0.03f, R / 2 - walk / 2), new Vector3(len, 0.06f, walk), mGraniteDark, eul, false);
            f.Put("Walk Border (inlaid)", P(0, 0.065f, R / 2 - 0.55f), new Vector3(len, 0.02f, 0.18f), mStripe, eul, false);
            f.Put("String Course", P(0, H1 + 0.18f, -R / 2 - 0.02f), new Vector3(len, 0.22f, 0.14f), mGranite, eul, false);
            for (float a = -half + 0.4f; a < half; a += 0.9f)
            {
                f.Put("Eave Corbel", P(a, H1 + H2 - 0.15f, -R / 2 - 0.12f), new Vector3(0.22f, 0.3f, 0.28f), mGranite, eul, false);
                f.Put("Eave Corbel", P(a, H1 + H2 - 0.15f, R / 2 + 0.05f), new Vector3(0.18f, 0.24f, 0.22f), vTimber, eul, false);
            }
            // the gallery: the upper floor over the walk, a timber rail along its edge (a gap at the stair's head)
            f.Put("Gallery Floor", P(0, H1 - 0.1f, R / 2 - walk / 2), new Vector3(len, 0.2f, walk), vFloorboard, eul, true, false);
            for (float a = -half + 0.2f; a < half; a += 0.6f)
            {
                if (stairHere && a < -half + 2.2f) continue;
                f.Put("Gallery Baluster", P(a, H1 + 0.45f, R / 2 - 0.1f), new Vector3(0.06f, 0.9f, 0.06f), vTimber, eul, false);
            }
            f.Put("Gallery Rail", P(stairHere ? 1.1f : 0, H1 + 0.95f, R / 2 - 0.1f), new Vector3(stairHere ? len - 2.2f : len, 0.1f, 0.12f), vTimber, eul, true, false);
            for (float a = -half; a <= half + 0.01f; a += bay)
                f.Put("Gallery Post", P(a, H1 + H2 / 2, R / 2 - 0.15f), new Vector3(0.2f, H2, 0.2f), vTimber, eul, false);
            // the roof: slate, leaning in to the courtyard, snow along it; the eaves over the gallery
            f.Put("Ceiling", P(0, H1 + H2 + 0.05f, 0), new Vector3(len, 0.1f, R), vCeiling, eul, true, false);
            f.Put("Roof", P(0, H1 + H2 + 0.55f, 0.2f), new Vector3(len + 0.4f, 0.18f, R + 1.0f), tSlate, new Vector3(-9f, eul.y, 0), false);
            f.Put("Roof Snow", P(0, H1 + H2 + 0.68f, 0.1f), new Vector3(len + 0.2f, 0.1f, R + 0.6f), mSnow, new Vector3(-9f, eul.y, 0), false);
            if (stairHere)   // the stair up to the gallery, in the courtyard against the arcade, rising along it
                for (int k = 0; k < 16; k++)
                {
                    float top = (k + 1) * H1 / 16f;
                    f.Put("Gallery Stair", P(-half + 1.1f + (15 - k) * 0.3f, top / 2, R / 2 + 0.7f), new Vector3(0.32f, top, 1.2f), mGranite, eul, true, false);
                }
        }
        Range(new Vector3(-W / 2 + R / 2, 0, -R / 2), Vector3.back, Vector3.right, D - R, true);     // west (local -x)
        Range(new Vector3(W / 2 - R / 2, 0, -R / 2), Vector3.forward, Vector3.left, D - R, false);   // east
        Range(new Vector3(0, 0, -D / 2 + R / 2), Vector3.right, Vector3.forward, W, false);           // the back (north)
        // the front: a low wall, the gate arch in its middle
        const float gw = 4.4f;
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Cloister Wall", new Vector3(s * (gw / 2 + (W / 2 - gw / 2) / 2), 1.4f, D / 2 - 0.3f), new Vector3(W / 2 - gw / 2, 2.8f, 0.6f), mWhite, default, true, true);
            f.Put("Wall Coping", new Vector3(s * (gw / 2 + (W / 2 - gw / 2) / 2), 2.86f, D / 2 - 0.3f), new Vector3(W / 2 - gw / 2, 0.12f, 0.8f), mSnow, default, false);
            f.Put("Gate Pier", new Vector3(s * (gw / 2 + 0.4f), 2.2f, D / 2 - 0.3f), new Vector3(0.8f, 4.4f, 0.9f), mGranite, default, true, true);
        }
        for (int k = 0; k < 6; k++) f.Put("Gate Arch", new Vector3(-gw / 2 + (k + 0.5f) * gw / 6, 3.9f + Mathf.Sin((k + 0.5f) / 6 * Mathf.PI) * 0.4f, D / 2 - 0.3f), new Vector3(gw / 6 + 0.02f, 0.5f, 0.9f), k % 2 == 0 ? mStripe : mWhite);
        f.Put("Gate Cross", new Vector3(0, 5.1f, D / 2 - 0.3f), new Vector3(0.12f, 0.9f, 0.12f), vIron, default, false);
        f.Put("Gate Cross Arm", new Vector3(0, 5.25f, D / 2 - 0.3f), new Vector3(0.5f, 0.1f, 0.12f), vIron, default, false);
        f.Put("Courtyard Paving", new Vector3(0, 0.02f, 0), new Vector3(W - 2 * R, 0.04f, D - R), mGraniteDark, default, false);
        // the fountain of the courtyard, in front of the cathedral steps
        Column(f.root, "Courtyard Fountain", f.World(new Vector3(-W / 2 + R + 3.0f, 0, D / 2 - 4.0f)), 2.4f, 0.8f, mGranite);
        var place = f.root.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = Mathf.Max(W, D) / 2;
    }

    // the refuge tower (Rila's Hrelyo): plain and square, seven storeys, its door a storey up a ladder, the bell at the top
    static void RefugeTower(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer, List<LuminarUsePoint> points)
    {
        MonasteryMaterials();
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.05f);
        float W = b.w, H = 21f;
        f.Put("Tower", new Vector3(0, H / 2, 0), new Vector3(W, H, W), mGranite, default, true, true);
        for (float y = 3.2f; y < H; y += 3.0f) f.Put("Storey Band", new Vector3(0, y, 0), new Vector3(W + 0.12f, 0.15f, W + 0.12f), mGraniteDark, default, false);
        for (float y = 6f; y < H - 3f; y += 3.0f)
            foreach (var (dx, dz) in new[] { (0f, 1f), (1f, 0f), (0f, -1f), (-1f, 0f) })
                f.Put("Slit Window", new Vector3(dx * (W / 2 + 0.02f), y, dz * (W / 2 + 0.02f)), new Vector3(dz != 0 ? 0.25f : 0.04f, 1.0f, dx != 0 ? 0.25f : 0.04f), vGlass, default, false);
        f.Put("High Door", new Vector3(0, 4.5f, W / 2 + 0.03f), new Vector3(1.0f, 2.0f, 0.06f), vDoor, default, false);
        f.Put("Door Ladder", new Vector3(0, 1.8f, W / 2 + 0.45f), new Vector3(0.7f, 3.6f, 0.1f), vTimber, new Vector3(-12, 0, 0), false);
        // the belfry: open arches on four piers, the bell, a pyramid of slate with snow on it, the cross
        foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
            f.Put("Belfry Pier", new Vector3(sx * (W / 2 - 0.5f), H + 1.5f, sz * (W / 2 - 0.5f)), new Vector3(1.0f, 3.0f, 1.0f), mGranite);
        f.Put("Belfry Floor", new Vector3(0, H + 0.05f, 0), new Vector3(W, 0.1f, W), mGraniteDark, default, false);
        for (float y = 0.3f, k = 0; y < H - 1f; y += 0.55f, k++)   // quoins, long and short by turns, up every corner
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
                    f.Put("Quoin", new Vector3(sx * (W / 2 - (k % 2 == 0 ? 0.35f : 0.2f) + 0.03f), y, sz * (W / 2 + 0.03f)), new Vector3(k % 2 == 0 ? 0.7f : 0.4f, 0.48f, 0.08f), mGraniteDark, default, false);
        foreach (var (dx, dz) in new[] { (0f, 1f), (1f, 0f), (0f, -1f), (-1f, 0f) })
        {
            Vector3 along = new Vector3(dz, 0, dx);
            for (float o = -W / 2 + 0.35f; o < W / 2; o += 0.7f)
                f.Put("Corbel", new Vector3(dx * (W / 2 + 0.15f), H - 0.55f, dz * (W / 2 + 0.15f)) + along * o, new Vector3(dz != 0 ? 0.3f : 0.3f, 0.5f, 0.3f), mGranite, default, false);
            f.Put("Corbelled Band", new Vector3(dx * (W / 2 + 0.2f), H - 0.15f, dz * (W / 2 + 0.2f)), new Vector3(dz != 0 ? W + 0.8f : 0.4f, 0.3f, dx != 0 ? W + 0.8f : 0.4f), mGraniteDark, default, false);
        }
        f.Put("The Bell", new Vector3(0, H + 1.8f, 0), new Vector3(1.4f, 1.6f, 1.4f), Mat("Bell Bronze", new Color(0.62f, 0.48f, 0.24f)), default, false);
        f.Put("Bell Beam", new Vector3(0, H + 2.75f, 0), new Vector3(W - 1.0f, 0.3f, 0.3f), vLogDark, default, false);
        f.Put("Belfry Cap", new Vector3(0, H + 3.15f, 0), new Vector3(W + 0.4f, 0.3f, W + 0.4f), mGranite, default, false);
        var spire = new GameObject("Tower Roof"); spire.transform.SetParent(f.root, false); spire.transform.localPosition = new Vector3(0, H + 3.3f, 0); spire.transform.localRotation = Quaternion.Euler(0, 45, 0);
        spire.transform.localScale = new Vector3(W * 1.35f, 3.4f, W * 1.35f);
        spire.AddComponent<MeshFilter>().sharedMesh = ConeMesh(4); spire.AddComponent<MeshRenderer>().sharedMaterial = tSlate;
        f.Put("Cross", new Vector3(0, H + 7.2f, 0), new Vector3(0.14f, 1.3f, 0.14f), vIron, default, false);
        f.Put("Cross Arm", new Vector3(0, H + 7.4f, 0), new Vector3(0.7f, 0.12f, 0.14f), vIron, default, false);
        var dp = DoorPoint(f, new Vector3(0, 0, W / 2 + 1.4f), b.resident, b.lines);
        if (dp != null) { dp.verb = "Call up to"; points.Add(dp); }
    }

    // a cell cut into the cliff (Athos), or a hermit's cave high on the rock (Meteora): a granite front in the rock with an
    // arched door, a timber balcony hung out over the drop on struts, a rail, a lamp, a cross cut above; a ladder down
    // from the balcony to the slope below
    static void Hermitage(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer, List<LuminarUsePoint> points)
    {
        MonasteryMaterials();
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.05f);
        float W = b.w, D = b.d, H = b.small ? 2.8f : 3.4f;
        f.Put("Rock Behind", new Vector3(0, H / 2 + 0.6f, -D / 2 - 0.6f), new Vector3(W + 3.0f, H + 3.4f, 3.0f), mGraniteDark, new Vector3(0, 0, 3), true, true);
        if (!b.small)
        {
            foreach (int s in new[] { -1, 1 }) f.Put("Cell Wall", new Vector3(s * (W / 2 - 0.25f), H / 2, 0), new Vector3(0.5f, H, D), mGranite, default, true, true);
            f.Put("Cell Roof", new Vector3(0, H + 0.15f, 0), new Vector3(W + 0.4f, 0.3f, D + 0.4f), tSlate, default, true, false);
            f.Put("Roof Snow", new Vector3(0, H + 0.33f, 0), new Vector3(W + 0.3f, 0.08f, D + 0.3f), mSnow, default, false);
        }
        else
            foreach (int s in new[] { -1, 1 }) f.Put("Cave Rock", new Vector3(s * (W / 2 + 0.6f), H / 2, D * 0.1f), new Vector3(1.6f, H + 1.4f, D * 1.2f), mGraniteDark, new Vector3(0, s * 8, 0), true, true);
        float doorW = 1.0f, doorH = 2.2f;
        foreach (int s in new[] { -1, 1 }) f.Put("Front", new Vector3(s * (doorW / 2 + (W - doorW) / 4), H / 2, D / 2 - 0.25f), new Vector3((W - doorW) / 2, H, 0.5f), b.small ? mGraniteDark : mGranite, default, true, true);
        f.Put("Over the Door", new Vector3(0, (doorH + H) / 2, D / 2 - 0.25f), new Vector3(doorW, H - doorH, 0.5f), b.small ? mGraniteDark : mGranite, default, true, true);
        f.Put("Door (open)", new Vector3(-doorW / 2 + 0.05f, doorH / 2, D / 2 + 0.2f), new Vector3(0.06f, doorH, doorW - 0.1f), vDoor, new Vector3(0, 70, 0), false);
        for (int k = 0; k < 5; k++) { float a = (k + 0.5f) / 5f * Mathf.PI; f.Put("Door Arch Stone", new Vector3(-Mathf.Cos(a) * (doorW / 2 + 0.12f), doorH + Mathf.Sin(a) * 0.35f, D / 2 + 0.03f), new Vector3(0.3f, 0.22f, 0.1f), mGranite, new Vector3(0, 0, Mathf.Cos(a) * 50f), false); }
        foreach (int s in new[] { -1, 1 }) f.Put("Door Jamb Stone", new Vector3(s * (doorW / 2 + 0.12f), doorH / 2, D / 2 + 0.03f), new Vector3(0.2f, doorH, 0.1f), mGranite, default, false);
        f.Put("Little Window", new Vector3(W * 0.3f, 1.7f, D / 2 + 0.02f), new Vector3(0.4f, 0.5f, 0.04f), Glow("Candle Window", new Color(1f, 0.82f, 0.45f), 0.8f), default, false);
        f.Put("Cell Floor", new Vector3(0, 0.02f, 0), new Vector3(W - 0.6f, 0.04f, D - 0.6f), vFloorboard, default, false);
        f.Put("Pallet", new Vector3(-W * 0.2f, 0.18f, -D * 0.15f), new Vector3(0.9f, 0.3f, 1.9f), vCloth, default, false);
        f.Put("Cut Cross", new Vector3(0, H + 1.4f, D / 2 - 0.9f), new Vector3(0.18f, 1.1f, 0.06f), Matte("Look Gold", new Color(0.85f, 0.68f, 0.30f)), default, false);
        f.Put("Cut Cross Arm", new Vector3(0, H + 1.65f, D / 2 - 0.9f), new Vector3(0.7f, 0.16f, 0.06f), Matte("Look Gold", new Color(0.85f, 0.68f, 0.30f)), default, false);
        // the balcony
        float bd = 1.9f;
        f.Put("Balcony", new Vector3(0, -0.05f, D / 2 + bd / 2), new Vector3(W + 0.8f, 0.15f, bd), vFloorboard, default, true, false);
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Balcony Strut", new Vector3(s * (W / 2), -0.9f, D / 2 + bd * 0.55f), new Vector3(0.14f, 1.8f, 0.14f), vLogDark, new Vector3(-38, 0, 0), false);
            f.Put("Side Rail", new Vector3(s * (W / 2 + 0.35f), 0.5f, D / 2 + bd / 2), new Vector3(0.08f, 0.08f, bd), vTimber, default, true, false);
        }
        // the ladder down from the balcony's front edge to the slope, if there is a drop there
        Vector3 foot = f.World(new Vector3(W * 0.25f, 0, D / 2 + bd + 0.15f));
        float drop = f.floor - GroundAt(terrain, foot);
        if (drop > 0.6f)
        {
            f.Put("Front Rail", new Vector3(-W * 0.2f, 0.5f, D / 2 + bd - 0.05f), new Vector3(W * 0.6f, 0.08f, 0.08f), vTimber, default, true, false);
            float h = drop + 1.0f;
            foreach (int s in new[] { -1, 1 }) f.Put("Ladder Rail", new Vector3(W * 0.25f + s * 0.28f, 1.0f - h / 2, D / 2 + bd + 0.12f), new Vector3(0.07f, h, 0.07f), vLogDark, default, false);
            for (float y = 0.9f; y > 1.0f - h; y -= 0.35f) f.Put("Ladder Rung", new Vector3(W * 0.25f, y, D / 2 + bd + 0.12f), new Vector3(0.56f, 0.05f, 0.05f), vTimber, default, false);
            var board = f.Put("Ladder (climb)", new Vector3(W * 0.25f, 1.0f - h / 2, D / 2 + bd + 0.05f), new Vector3(0.7f, h, 0.06f), vTimber, default, true, false);
            Object.DestroyImmediate(board.GetComponent<MeshRenderer>()); board.isStatic = false;
            board.AddComponent<LuminarClimbable>().ladder = true;
        }
        else f.Put("Front Rail", new Vector3(0, 0.5f, D / 2 + bd - 0.05f), new Vector3(W + 0.8f, 0.08f, 0.08f), vTimber, default, true, false);
        Lantern(f, new Vector3(W / 2 - 0.2f, 2.2f, D / 2 + 0.1f), 6f);
    }

    // the brothers' crystal mine: a timbered adit in the cliff, rails running in, an ore cart, a lantern on a nail, blue light
    // far in; the way in goes down into the mine (its own scene, menu 18)
    public const string CrystalMineScene = "CrystalpeakMine";
    static void Adit(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer, List<LuminarUsePoint> points)
    {
        MonasteryMaterials();
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.0f);
        float G = 3.0f, H = 3.2f;
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Adit Post", new Vector3(s * (G / 2 + 0.15f), H / 2, b.d / 2 - 0.2f), new Vector3(0.3f, H, 0.3f), vLogDark);
            f.Put("Rock Shoulder", new Vector3(s * (G / 2 + 2.0f), H / 2 + 0.5f, -0.5f), new Vector3(3.4f, H + 3f, b.d + 1f), mGraniteDark, new Vector3(0, s * 10, 0), true, true);
        }
        f.Put("Adit Lintel", new Vector3(0, H + 0.15f, b.d / 2 - 0.2f), new Vector3(G + 0.8f, 0.3f, 0.35f), vLogDark);
        f.Put("Rock Over", new Vector3(0, H + 2.0f, -0.5f), new Vector3(G + 4f, 3.4f, b.d + 1f), mGraniteDark, default, true, true);
        f.Put("Adit Dark", new Vector3(0, H / 2, -b.d / 2 + 0.2f), new Vector3(G, H, 0.1f), Matte("Adit Dark", new Color(0.05f, 0.06f, 0.08f)), default, true, true);
        f.Put("Crystal Glow (far in)", new Vector3(0.4f, 1.2f, -b.d / 2 + 0.3f), new Vector3(0.5f, 0.3f, 0.05f), Glow("Crystal Blue", new Color(0.55f, 0.85f, 1f), 2.0f), default, false);
        foreach (int s in new[] { -1, 1 }) f.Put("Rail", new Vector3(s * 0.45f, 0.06f, b.d / 2 + 1.5f), new Vector3(0.08f, 0.08f, b.d + 3f), vIron, default, false);
        for (float z = -b.d / 2; z < b.d / 2 + 3f; z += 0.8f) f.Put("Sleeper", new Vector3(0, 0.03f, z), new Vector3(1.4f, 0.06f, 0.24f), vLogDark, default, false);
        f.Put("Ore Cart", new Vector3(0, 0.55f, b.d / 2 + 2.6f), new Vector3(1.0f, 0.7f, 1.4f), vLogDark);
        f.Put("Crystal in the Cart", new Vector3(0, 0.95f, b.d / 2 + 2.6f), new Vector3(0.7f, 0.25f, 1.0f), Glow("Crystal Blue", new Color(0.55f, 0.85f, 1f), 1.2f), default, false);
        Lantern(f, new Vector3(G / 2 + 0.35f, 2.4f, b.d / 2 + 0.1f), 6f);
        var mouth = new GameObject("Crystal Mine Mouth"); mouth.transform.SetParent(f.root, false); mouth.transform.localPosition = new Vector3(0, 0.1f, b.d / 2 + 4.5f); mouth.transform.localRotation = Quaternion.identity;
        var go = new GameObject("Into the Mine"); go.transform.SetParent(f.root, false); go.transform.localPosition = new Vector3(0, 0, b.d / 2 + 0.6f);
        var up = go.AddComponent<LuminarUsePoint>(); up.action = LuminarUsePoint.ActionKind.Enter; up.label = b.name; up.scene = CrystalMineScene; up.arriveAt = "Mine Adit Foot"; up.reach = 2.0f;
        up.lines = b.lines;
        points.Add(up);
    }

    // a station of the way of the cross along the path to the lookout: a stone cross on its plinth, a candle in a niche
    static readonly string[][] Stations = {
        new[] { "The first station: in the garden", "“Not my will, but thine, be done.” (Luke 22:42)" },
        new[] { "The second station: betrayed", "“Judas, betrayest thou the Son of man with a kiss?” (Luke 22:48)" },
        new[] { "The third station: condemned", "“What shall I do then with Jesus which is called Christ?” (Matthew 27:22)" },
        new[] { "The fourth station: he takes up the cross", "“And he bearing his cross went forth.” (John 19:17)" },
        new[] { "The fifth station: Simon carries it", "“Him they compelled to bear his cross.” (Matthew 27:32)" },
        new[] { "The sixth station: crucified", "“Father, forgive them; for they know not what they do.” (Luke 23:34)" },
        new[] { "The seventh station: laid in the tomb", "“And he rolled a great stone to the door of the sepulchre.” (Matthew 27:60)" } };
    static void Wayside(Transform parent, VBuilding b, Vector3 c, Terrain terrain, List<LuminarUsePoint> points)
    {
        MonasteryMaterials();
        Frame f = MakeFrame(parent, b.name, c, b.yaw, 1f, 1f, terrain, -1, 0.0f);
        f.Put("Plinth", new Vector3(0, 0.45f, 0), new Vector3(0.9f, 0.9f, 0.9f), mGranite);
        f.Put("Candle Niche", new Vector3(0, 0.55f, 0.46f), new Vector3(0.3f, 0.35f, 0.04f), Glow("Candle Window", new Color(1f, 0.82f, 0.45f), 0.8f), default, false);
        f.Put("Station Cross", new Vector3(0, 1.75f, 0), new Vector3(0.18f, 1.7f, 0.18f), mGraniteDark);
        f.Put("Station Cross Arm", new Vector3(0, 2.15f, 0), new Vector3(0.9f, 0.18f, 0.18f), mGraniteDark, default, false);
        for (int k = 0; k < 8; k++) { float a = k * 45f + 22.5f; f.Put("Cross Ring", new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * 0.3f, 2.15f + Mathf.Cos(a * Mathf.Deg2Rad) * 0.3f, 0), new Vector3(0.24f, 0.07f, 0.12f), mGraniteDark, new Vector3(0, 0, -a + 90f), false); }
        f.Put("Relief Panel", new Vector3(0, 0.62f, -0.46f), new Vector3(0.6f, 0.5f, 0.03f), mGraniteDark, default, false);
        f.Put("Relief (a figure carrying the cross)", new Vector3(-0.05f, 0.6f, -0.48f), new Vector3(0.1f, 0.34f, 0.03f), mGranite, new Vector3(0, 0, 12), false);
        f.Put("Relief (the cross)", new Vector3(0.12f, 0.66f, -0.48f), new Vector3(0.04f, 0.4f, 0.03f), mGranite, new Vector3(0, 0, -30), false);
        f.Put("Snow on the Plinth", new Vector3(0, 0.93f, 0), new Vector3(0.85f, 0.06f, 0.85f), mSnow, default, false);
        int n = Mathf.Clamp(b.row, 1, Stations.Length) - 1;
        var dp = DoorPoint(f, new Vector3(0, 0, 1.2f), b.name, Stations[n]);
        if (dp != null) { dp.verb = "Pause at"; points.Add(dp); }
    }

    // the lookout over the lake: a low parapet at the edge, a stone bench, a great plain cross
    static void Lookout(Transform parent, VBuilding b, Vector3 c, Terrain terrain, List<LuminarUsePoint> points)
    {
        MonasteryMaterials();
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d + 1.6f, terrain, -1, 0.05f);   // (level with the hill behind it, where you come on to it)
        f.Put("Lookout Floor", new Vector3(0, -0.02f, 0), new Vector3(b.w, 0.1f, b.d), mGraniteDark, default, false);
        f.Put("Parapet", new Vector3(0, 0.5f, b.d / 2), new Vector3(b.w, 1.0f, 0.5f), mGranite);
        foreach (int s in new[] { -1, 1 }) f.Put("Parapet", new Vector3(s * b.w / 2, 0.5f, 0), new Vector3(0.5f, 1.0f, b.d), mGranite);
        f.Put("Stone Bench", new Vector3(-b.w * 0.2f, 0.25f, 0), new Vector3(2.2f, 0.5f, 0.6f), mGranite);
        f.Put("Great Cross", new Vector3(b.w * 0.3f, 2.4f, b.d * 0.3f), new Vector3(0.35f, 4.8f, 0.35f), mGranite);
        f.Put("Great Cross Arm", new Vector3(b.w * 0.3f, 3.6f, b.d * 0.3f), new Vector3(1.9f, 0.35f, 0.35f), mGranite, default, false);
        for (int k = 0; k < 12; k++) { float a = k * 30f + 15f; f.Put("Cross Ring", new Vector3(b.w * 0.3f + Mathf.Sin(a * Mathf.Deg2Rad) * 0.62f, 3.6f + Mathf.Cos(a * Mathf.Deg2Rad) * 0.62f, b.d * 0.3f), new Vector3(0.34f, 0.14f, 0.3f), mGranite, new Vector3(0, 0, -a + 90f), false); }
        f.Put("Cross Boss", new Vector3(b.w * 0.3f, 3.6f, b.d * 0.3f + 0.2f), new Vector3(0.3f, 0.3f, 0.1f), mGraniteDark, new Vector3(0, 0, 45), false);
        var dp = DoorPoint(f, new Vector3(-b.w * 0.2f, 0, -0.9f), b.name, b.lines);
        if (dp != null) { dp.verb = "Look out from"; points.Add(dp); }
    }

    // the brothers' beehives: straw skeps on a stone bench under a little roof
    static void Hives(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        MonasteryMaterials();
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, -1, 0.0f);
        f.Put("Hive Bench", new Vector3(0, 0.35f, 0), new Vector3(b.w, 0.7f, b.d), mGranite);
        for (int k = 0; k < 3; k++) Dome(f.root, "Skep", f.World(new Vector3(-b.w / 3 + k * b.w / 3, 0.7f, 0)), 0.6f, 0.55f, mStraw);
        f.Put("Hive Roof", new Vector3(0, 1.7f, 0), new Vector3(b.w + 0.3f, 0.1f, b.d + 0.4f), tSlate, new Vector3(-8, 0, 0), false);
        foreach (int s in new[] { -1, 1 }) f.Put("Roof Post", new Vector3(s * b.w / 2, 1.2f, -b.d / 2), new Vector3(0.1f, 1.1f, 0.1f), vTimber, default, false);
    }

    // Crystalpeak (Zak, Dec 2026: "intricate work and precision to detail should match their monastic lifestyle"): the
    // general builders put up the cathedral and the granite houses; here the brothers' carving goes on them.
    static void MonasteryDress(Transform village, VBuilding[] buildings)
    {
        MonasteryMaterials();
        Material gold = Matte("Look Gold", new Color(0.85f, 0.68f, 0.30f)), rose = Glow("Rose Window", new Color(0.62f, 0.70f, 1f), 1.0f);
        foreach (var b in buildings)
        {
            Transform t = village.Find(b.name); if (t == null) continue;
            var f = new Frame { root = t, floor = t.position.y };
            if (b.kind == "chapel")
            {
                float W = b.w, D = b.d, H = 8f;
                foreach (int s in new[] { -1, 1 })
                {
                    f.Put("Plinth Course", new Vector3(s * (W / 2 + 0.06f), 0.35f, 0), new Vector3(0.14f, 0.7f, D + 0.1f), mGraniteDark, default, false);
                    f.Put("Sill Course", new Vector3(s * (W / 2 + 0.05f), 2.1f, 0), new Vector3(0.1f, 0.14f, D), mGranite, default, false);
                    f.Put("String Course", new Vector3(s * (W / 2 + 0.05f), 5.3f, 0), new Vector3(0.1f, 0.18f, D), mGranite, default, false);
                    for (int i = -2; i <= 2; i++)   // a hood-mould over every lancet, a carved stop at each end
                    {
                        for (int k = 0; k < 3; k++) f.Put("Hood Mould", new Vector3(s * (W / 2 + 0.06f), 5.05f + (k == 1 ? 0.2f : 0f), i * 3.2f + (k - 1) * 0.42f), new Vector3(0.1f, 0.12f, 0.46f), mGranite, new Vector3((k - 1) * 28f, 0, 0), false);
                        f.Put("Label Stop", new Vector3(s * (W / 2 + 0.08f), 4.85f, i * 3.2f - 0.66f), new Vector3(0.12f, 0.2f, 0.16f), mGraniteDark, default, false);
                        f.Put("Label Stop", new Vector3(s * (W / 2 + 0.08f), 4.85f, i * 3.2f + 0.66f), new Vector3(0.12f, 0.2f, 0.16f), mGraniteDark, default, false);
                    }
                    for (float z = -D / 2 + 0.4f; z < D / 2; z += 0.8f) f.Put("Eave Corbel", new Vector3(s * (W / 2 + 0.1f), H - 0.25f, z), new Vector3(0.22f, 0.32f, 0.26f), mGranite, default, false);
                    for (int i = -3; i <= 3; i += 2)   // a pinnacle on every buttress, a little cross on each
                    {
                        Vector3 at = new Vector3(s * (W / 2 + 0.3f), 4.4f, i * 2.7f);
                        f.Put("Buttress Set-off", at + new Vector3(0, 0.15f, 0), new Vector3(0.7f, 0.3f, 1.0f), mGraniteDark, new Vector3(0, 0, s * 20f), false);
                        f.Put("Pinnacle", at + new Vector3(0, 0.9f, 0), new Vector3(0.36f, 1.3f, 0.36f), mGranite, new Vector3(0, 45, 0), false);
                        f.Put("Pinnacle Cross", at + new Vector3(0, 1.75f, 0), new Vector3(0.05f, 0.4f, 0.05f), gold, default, false);
                        f.Put("Pinnacle Cross Arm", at + new Vector3(0, 1.82f, 0), new Vector3(0.22f, 0.05f, 0.05f), gold, default, false);
                    }
                }
                // the rose window in the east end: a ring of eight petals round a quatrefoil, tracery between
                Vector3 rc = new Vector3(0, H * 0.62f, -D / 2 - 0.04f);
                f.Put("Rose Window", rc, new Vector3(2.6f, 2.6f, 0.04f), rose, new Vector3(0, 0, 45), false);
                f.Put("Rose Window", rc, new Vector3(2.6f, 2.6f, 0.04f), rose, default, false);
                for (int k = 0; k < 8; k++)
                {
                    float a = k * 45f;
                    f.Put("Tracery Spoke", rc + new Vector3(0, 0, -0.03f), new Vector3(0.08f, 3.3f, 0.06f), mGranite, new Vector3(0, 0, a), false);
                    f.Put("Rose Rim", rc + new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * 1.75f, Mathf.Cos(a * Mathf.Deg2Rad) * 1.75f, -0.04f), new Vector3(1.4f, 0.2f, 0.12f), mGranite, new Vector3(0, 0, -a + 90f), false);
                }
                f.Put("Rose Boss", rc + new Vector3(0, 0, -0.06f), new Vector3(0.4f, 0.4f, 0.08f), gold, new Vector3(0, 0, 45), false);
                f.Put("Gable Cross", new Vector3(0, H + W * 0.75f + 0.8f, -D / 2 - 0.1f), new Vector3(0.14f, 1.4f, 0.14f), mGranite, default, false);
                f.Put("Gable Cross Arm", new Vector3(0, H + W * 0.75f + 1.0f, -D / 2 - 0.1f), new Vector3(0.7f, 0.14f, 0.14f), mGranite, default, false);
            }
            else if (b.kind == "cottage" && b.style == "granite")
            {
                float W = b.w, D = b.d, H = 4.4f, doorX = W * 0.12f;
                bool inside = b.home != null && b.home.bedrooms != null && b.home.bedrooms.Length > 0;
                for (float y = 0.25f, k = 0; y < H - 0.2f; y += 0.42f, k++)   // quoins at every corner, long and short by turns
                    foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
                        {
                            bool lng = k % 2 == 0;
                            f.Put("Quoin", new Vector3(sx * (W / 2 + 0.03f), y, sz * (D / 2 - (lng ? 0.3f : 0.18f))), new Vector3(0.08f, 0.38f, lng ? 0.6f : 0.36f), mGranite, default, false);
                            f.Put("Quoin", new Vector3(sx * (W / 2 - (lng ? 0.18f : 0.3f)), y, sz * (D / 2 + 0.03f)), new Vector3(lng ? 0.36f : 0.6f, 0.38f, 0.08f), mGranite, default, false);
                        }
                // the door: dressed jambs, a carved lintel with a cross in a roundel, a step worn hollow
                float dx = doorX;
                foreach (int s in new[] { -1, 1 }) f.Put("Door Jamb", new Vector3(dx + s * 0.86f, 1.45f, D / 2 + 0.05f), new Vector3(0.22f, 2.9f, 0.14f), mGranite, default, false);
                f.Put("Carved Lintel", new Vector3(dx, 3.0f, D / 2 + 0.06f), new Vector3(2.0f, 0.34f, 0.16f), mGranite, default, false);
                f.Put("Lintel Roundel", new Vector3(dx, 3.0f, D / 2 + 0.15f), new Vector3(0.3f, 0.3f, 0.03f), mGraniteDark, new Vector3(0, 0, 45), false);
                f.Put("Roundel Cross", new Vector3(dx, 3.0f, D / 2 + 0.17f), new Vector3(0.04f, 0.22f, 0.02f), gold, default, false);
                f.Put("Roundel Cross Arm", new Vector3(dx, 3.04f, D / 2 + 0.17f), new Vector3(0.16f, 0.04f, 0.02f), gold, default, false);
                f.Put("Door Step", new Vector3(dx, 0.08f, D / 2 + 0.35f), new Vector3(1.9f, 0.16f, 0.5f), mGraniteDark, default, false);
                foreach (int s in new[] { -1, 1 })
                    for (float x = -W / 2 + 0.35f; x < W / 2; x += 0.7f)
                        f.Put("Eave Corbel", new Vector3(x, H - 0.12f, s * (D / 2 + 0.08f)), new Vector3(0.16f, 0.24f, 0.18f), mGranite, default, false);
                f.Put("Plinth Course", new Vector3(0, 0.22f, D / 2 + 0.04f), new Vector3(W + 0.1f, 0.3f, 0.08f), mGraniteDark, default, false);
            }
        }
    }
}
