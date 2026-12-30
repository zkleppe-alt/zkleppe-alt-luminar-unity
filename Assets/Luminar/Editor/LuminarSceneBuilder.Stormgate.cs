using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

// Stormgate, the King's city (Zak, Dec 2026: "the Pinnacle of Luminar: the grandest feature of the kingdom in beauty and
// elegance and prosperity, but also humility and grace"; Temple Mount, Roman and Viking). Its own pieces, for a village
// with the "capital" look (Tools/world/villages/stormgate.py): the Temple court and the Royal Stoa on the summit, the
// King's Hall (a timber great hall on a stone podium behind a Roman portico; the throne room inside), the lords' houses,
// the Royal Mausoleum (the browser's capcity.js temple-tomb) and the King's Balcony behind it over the Grand Courtyard,
// the gardens of graves and the royal gardens, the Fountain of the Ten, the Laver on its twelve oxen, King Ethelred on
// foot with his crown held out, the Royal Arch, the Pinnacle of the Temple, and the ship from over the sea (LuminarVoyage).
// The circle walls are Hellgate's CircleWall in the "royal" style.
public static partial class LuminarSceneBuilder
{
    static Material sgStone, sgStoneDark, sgAshlar, sgMarble, sgBlue, sgGold, sgBronze, sgOak, sgOakDark, sgShingle, sgCrimson, sgPave, sgPaveDark, sgWater, sgHedge, sgCypress, sgFlower, sgCandle;

    static void StormgateMaterials()
    {
        if (sgStone != null) return;
        sgStone = Matte("Stormgate Limestone", new Color(0.86f, 0.83f, 0.76f));
        sgStoneDark = Matte("Stormgate Limestone (shade)", new Color(0.66f, 0.63f, 0.57f));
        sgAshlar = Matte("Temple Ashlar", new Color(0.82f, 0.74f, 0.60f));          // the Temple Wall: honey-gold blocks, like Jerusalem's
        sgMarble = Matte("Stormgate Marble", new Color(0.94f, 0.92f, 0.88f));
        sgBlue = Matte("Royal Blue", new Color(0.17f, 0.27f, 0.56f));
        sgGold = Mat("Stormgate Gold", new Color(0.86f, 0.69f, 0.30f));
        sgBronze = Mat("Stormgate Bronze", new Color(0.46f, 0.34f, 0.18f));
        sgOak = Matte("King's Oak", new Color(0.36f, 0.24f, 0.14f));
        sgOakDark = Matte("King's Oak (tarred)", new Color(0.20f, 0.14f, 0.09f));
        sgShingle = Matte("Oak Shingles", new Color(0.30f, 0.24f, 0.19f));
        sgCrimson = Matte("Crimson Runner", new Color(0.55f, 0.11f, 0.12f));
        sgPave = Matte("Temple Paving", new Color(0.80f, 0.77f, 0.70f));
        sgPaveDark = Matte("Temple Paving (inlay)", new Color(0.56f, 0.50f, 0.42f));
        sgWater = Glow("Fountain Water", new Color(0.35f, 0.60f, 0.72f), 0.25f);
        sgHedge = Matte("Clipped Box", new Color(0.22f, 0.40f, 0.20f));
        sgCypress = Matte("Cypress", new Color(0.18f, 0.32f, 0.20f));
        sgFlower = Matte("Royal Flower Beds", new Color(0.74f, 0.32f, 0.44f));
        sgCandle = Glow("Hall Candle", new Color(1f, 0.82f, 0.5f), 2.0f);
    }

    static bool CapitalPiece(Transform root, VBuilding b, Vector3 c, Terrain terrain, int wallLayer, List<LuminarUsePoint> points)
    {
        StormgateMaterials();
        switch (b.kind)
        {
            case "templecourt": TempleCourt(root, b, terrain); return true;
            case "stoa": Stoa(root, b, terrain, wallLayer); return true;
            case "greathall": KingsHall(root, b, c, terrain, wallLayer, points); return true;
            case "manor": b.style = "noble"; Cottage(root, b, c, terrain, wallLayer, points, out _, out _); return true;
            case "mausoleum": Mausoleum(root, b, c, terrain, wallLayer, points); return true;
            case "balcony": KingsBalcony(root, b, c, wallLayer, points); return true;
            case "statue": HumbleKing(root, b, c, terrain, points); return true;
            case "well":
                if (b.style == "laver") { Laver(root, b, c, terrain, points); return true; }
                if (b.style == "ten") { FountainOfTen(root, b, c, terrain, wallLayer, points); return true; }
                return false;
            case "garden":
                if (b.style == "graves") { GardenOfGraves(root, b, c, terrain); return true; }
                if (b.style == "royal") { RoyalGarden(root, b, c, terrain); return true; }
                return false;
            case "lookout": Pinnacle(root, b, c, terrain, points); return true;
            case "arch": RoyalArch(root, b, c, terrain, wallLayer, points); return true;
            case "ship": if (b.envoy) { EnvoyShip(root, b, c, points); return true; } return false;
            case "market": MarketHall(root, b, c, terrain, wallLayer, points); return true;
            case "shed": Warehouse(root, b, c, terrain, wallLayer, points); return true;
        }
        return false;
    }

    static GameObject Deco2(Transform parent, string name, Vector3 at, Vector3 size, Quaternion rot, Material m)
    { var g = Solid(name, parent, at, size, rot, m); Object.DestroyImmediate(g.GetComponent<Collider>()); return g; }

    static void Cone(Transform parent, string name, Vector3 baseAt, float diameter, float height, int sides, Material m, float yaw = 0f)
    {
        var g = new GameObject(name); g.transform.SetParent(parent, false);
        g.transform.position = baseAt; g.transform.rotation = Quaternion.Euler(0, yaw, 0); g.transform.localScale = new Vector3(diameter, height, diameter);
        g.AddComponent<MeshFilter>().sharedMesh = ConeMesh(sides); g.AddComponent<MeshRenderer>().sharedMaterial = m;
    }

    // a Roman column: a base, the shaft, a capital (and an abacus over it)
    static void RomanColumn(Transform parent, Vector3 foot, float h, float d, Material shaft, Material trim)
    {
        Deco2(parent, "Column Base", foot + Vector3.up * 0.15f, new Vector3(d * 1.45f, 0.3f, d * 1.45f), Quaternion.identity, trim);
        Column(parent, "Column", foot + Vector3.up * 0.3f, d, h - 0.75f, shaft);
        Deco2(parent, "Capital", foot + Vector3.up * (h - 0.32f), new Vector3(d * 1.35f, 0.3f, d * 1.35f), Quaternion.Euler(0, 45, 0), trim);
        Deco2(parent, "Abacus", foot + Vector3.up * (h - 0.1f), new Vector3(d * 1.6f, 0.2f, d * 1.6f), Quaternion.identity, trim);
        var col = Solid("Column (blocks)", parent, foot + Vector3.up * h / 2, new Vector3(d, h, d), Quaternion.identity, shaft); col.GetComponent<Renderer>().enabled = false;
    }

    // ---------------- the Temple court: the summit paved edge to edge, a great cross inlaid in the forecourt ----------------
    static void TempleCourt(Transform parent, VBuilding b, Terrain terrain)
    {
        var root = new GameObject(b.name).transform; root.SetParent(parent, false);
        Vector3 F = Centre(0, 0); float y = VY(b.level == 0 ? 30f : b.level) + 0.03f, R = 46f - 3.2f - 0.2f;
        for (float r = 1.5f; r < R; r += 3f)
        {
            int n = Mathf.Max(6, Mathf.RoundToInt(2 * Mathf.PI * r / 3.2f));
            float rr = Mathf.Min(r, R - 1.5f), ring = Mathf.Min(3f, R - (r - 1.5f));
            for (int k = 0; k < n; k++)
            {
                float a = k * 360f / n;
                bool inlay = Mathf.RoundToInt(r) % 9 == 7;   // a darker ring every few courses
                Deco2(root, "Paving", Arc(F, rr, a, y), new Vector3(2 * Mathf.PI * rr / n + 0.08f, 0.06f, ring + 0.05f), Quaternion.Euler(0, a, 0), inlay ? sgPaveDark : sgPave);
            }
        }
        // the great cross inlaid in the forecourt, between the cathedral's door and the Laver
        Vector3 cc = Centre(0, -24f); cc.y = y + 0.02f;
        Deco2(root, "Inlaid Cross", cc + new Vector3(0, 0, 3f), new Vector3(1.6f, 0.04f, 22f), Quaternion.identity, sgPaveDark);
        Deco2(root, "Inlaid Cross Arm", cc + new Vector3(0, 0, 7f), new Vector3(12f, 0.04f, 1.6f), Quaternion.identity, sgPaveDark);
        Deco2(root, "Inlaid Cross (gold)", cc + new Vector3(0, 0.01f, 3f), new Vector3(0.3f, 0.04f, 21f), Quaternion.identity, sgGold);
        Deco2(root, "Inlaid Cross Arm (gold)", cc + new Vector3(0, 0.01f, 7f), new Vector3(11f, 0.04f, 0.3f), Quaternion.identity, sgGold);
        var place = root.gameObject.AddComponent<LuminarPlace>(); place.placeName = "The Temple Mount"; place.radius = 38f;
    }

    // ---------------- a colonnade along a circle: two rows of Roman columns, an oak roof over them ----------------
    static void Stoa(Transform parent, VBuilding b, Terrain terrain, int wallLayer)
    {
        var root = new GameObject(b.name).transform; root.SetParent(parent, false);
        Vector3 F = Centre(b.fx, b.fz);
        float a0 = b.arc[0], a1 = b.arc[1], Rout = b.r, Rin = b.r - 4.6f, H = 5.2f;
        float y = GroundAt(terrain, Arc(F, b.r - 2.3f, (a0 + a1) / 2, 0));
        float stepOut = Mathf.Rad2Deg * 3.6f / Rout;
        int n = Mathf.Max(2, Mathf.RoundToInt((a1 - a0) / stepOut));
        for (int k = 0; k <= n; k++)
        {
            float a = a0 + (a1 - a0) * k / n;
            RomanColumn(root, Arc(F, Rout, a, y), H, 0.62f, sgMarble, sgStone);
            RomanColumn(root, Arc(F, Rin, a, y), H, 0.62f, sgMarble, sgStone);
            if (k == n) break;
            float am = a + (a1 - a0) / n / 2, lenO = (a1 - a0) / n * Mathf.Deg2Rad * Rout + 0.1f, lenI = (a1 - a0) / n * Mathf.Deg2Rad * Rin + 0.1f;
            Deco2(root, "Stylobate", Arc(F, b.r - 2.3f, am, y + 0.1f), new Vector3((lenO + lenI) / 2, 0.2f, 6.0f), Quaternion.Euler(0, am, 0), sgStoneDark);
            Deco2(root, "Architrave", Arc(F, Rout, am, y + H + 0.25f), new Vector3(lenO, 0.5f, 0.8f), Quaternion.Euler(0, am, 0), sgStone);
            Deco2(root, "Architrave", Arc(F, Rin, am, y + H + 0.25f), new Vector3(lenI, 0.5f, 0.8f), Quaternion.Euler(0, am, 0), sgStone);
            Deco2(root, "Frieze (blue)", Arc(F, Rout + 0.41f, am, y + H + 0.25f), new Vector3(lenO, 0.3f, 0.02f), Quaternion.Euler(0, am, 0), sgBlue);
            // the roof: oak, steep, shingled, its rafters' ends carved, as the north builds (Roman stone under a Norse roof)
            foreach (int s in new[] { -1, 1 })
                Deco2(root, "Shingle Roof", Arc(F, b.r - 2.3f + s * 1.25f, am, y + H + 1.35f), new Vector3((lenO + lenI) / 2 + 0.1f, 0.18f, 3.2f), Quaternion.Euler(s * -34f, am, 0), sgShingle);
            Deco2(root, "Roof Ridge", Arc(F, b.r - 2.3f, am, y + H + 2.2f), new Vector3((lenO + lenI) / 2 + 0.1f, 0.3f, 0.3f), Quaternion.Euler(0, am, 0), sgOakDark);
            Deco2(root, "Ceiling", Arc(F, b.r - 2.3f, am, y + H + 0.55f), new Vector3((lenO + lenI) / 2, 0.08f, 4.6f), Quaternion.Euler(0, am, 0), sgOak);
        }
        foreach (float a in new[] { a0, a1 })   // the gable ends: a carved dragon-post at each end of the ridge
        {
            Deco2(root, "Gable Post", Arc(F, b.r - 2.3f, a, y + H + 2.9f), new Vector3(0.24f, 1.6f, 0.24f), Quaternion.Euler(0, a, 0), sgOakDark);
            Deco2(root, "Gable Post (carved head)", Arc(F, b.r - 2.3f, a, y + H + 3.7f) + Quaternion.Euler(0, a + 90, 0) * Vector3.forward * 0.25f, new Vector3(0.28f, 0.34f, 0.7f), Quaternion.Euler(-20, a + 90, 0), sgGold);
        }
        var place = root.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 10f;
    }

    // ---------------- the King's Hall: the palace and its throne room ----------------
    // A great timber hall (the north's: staves of tarred oak, a steep shingle roof, carved beasts' heads at the gable ends)
    // set on a stone podium behind a Roman portico of eight columns. Inside, a nave between two ranks of oak pillars, the
    // ten villages' shields on them, a crimson runner to the dais, the throne under its canopy, iron wheels of candles.
    // Before the cathedral is free the throne stands empty and the Lord Chancellor keeps the hall; after, King Karl.
    static void KingsHall(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer, List<LuminarUsePoint> points)
    {
        float W = b.w, D = b.d, P = 1.4f, H = 7.5f, t = 0.5f;
        Frame f = MakeFrame(parent, b.name, c, b.yaw, W + 4f, D + 7f, terrain, wallLayer, 0.0f);
        f.innerPane = 0.6f;
        // the podium, with broad steps up to the portico
        f.Put("Podium", new Vector3(0, P / 2, -1.0f), new Vector3(W + 3f, P, D + 4f), sgStoneDark, default, true, true);
        f.Put("Podium Cornice", new Vector3(0, P - 0.1f, -1.0f), new Vector3(W + 3.3f, 0.2f, D + 4.3f), sgStone, default, false);
        f.Put("Portico Floor", new Vector3(0, P / 2, D / 2 + 1.7f), new Vector3(W * 0.78f, P, 1.5f), sgStone);
        for (int k = 0; k < 6; k++) f.Put("Portico Step", new Vector3(0, P * (k + 1) / 14f, D / 2 + 2.45f + (5.5f - k) * 0.34f), new Vector3(W * 0.7f, P * (k + 1) / 7f, 0.36f), sgStone);   // low enough to walk up
        // the portico: eight marble columns, a pediment over them, the royal arms in it
        float pz = D / 2 + 2.0f;
        for (int k = 0; k < 8; k++) RomanColumn(f.root, f.World(new Vector3(-W * 0.35f + k * W * 0.1f, P, pz)), 6.4f, 0.7f, sgMarble, sgStone);
        f.Put("Portico Architrave", new Vector3(0, P + 6.7f, pz), new Vector3(W * 0.76f, 0.6f, 1.0f), sgStone, default, false);
        f.Put("Portico Frieze", new Vector3(0, P + 7.25f, pz + 0.48f), new Vector3(W * 0.76f, 0.5f, 0.04f), sgBlue, default, false);
        for (int k = 0; k < 9; k++)
        {
            float u = (k + 0.5f) / 9f;
            f.Put("Pediment", new Vector3(-W * 0.38f + W * 0.76f * u, P + 7.8f + (1 - Mathf.Abs(2 * u - 1)) * 1.8f, pz), new Vector3(W * 0.76f / 9f + 0.05f, 1.0f, 0.9f), sgStone, default, false);
        }
        f.Put("Royal Arms", new Vector3(0, P + 8.6f, pz + 0.48f), new Vector3(1.4f, 1.2f, 0.06f), sgGold, default, false);
        f.Put("Portico Ceiling", new Vector3(0, P + 6.45f, pz - 0.8f), new Vector3(W * 0.76f, 0.15f, 3.0f), sgOak, default, false);
        // the hall: walls of oak staves on a stone sill, the door in the middle of the long front
        Material wallM = sgOakDark;
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Hall End Wall", new Vector3(s * (W / 2 - t / 2), P + H / 2, 0), new Vector3(t, H, D), wallM, default, true, true);
            f.Put("Sill", new Vector3(s * (W / 2 - t / 2), P + 0.4f, 0), new Vector3(t + 0.2f, 0.8f, D + 0.2f), sgStone, default, false);
        }
        f.Put("Hall Back Wall", new Vector3(0, P + H / 2, -D / 2 + t / 2), new Vector3(W, H, t), wallM, default, true, true);
        const float doorW = 3.4f, doorH = 5.0f;
        foreach (int s in new[] { -1, 1 })
            f.Put("Hall Front Wall", new Vector3(s * (doorW / 2 + (W - doorW) / 4), P + H / 2, D / 2 - t / 2), new Vector3((W - doorW) / 2, H, t), wallM, default, true, true);
        f.Put("Over the Door", new Vector3(0, P + (doorH + H) / 2, D / 2 - t / 2), new Vector3(doorW, H - doorH, t), wallM, default, true, true);
        f.Put("Door Frame (carved)", new Vector3(0, P + doorH + 0.25f, D / 2 + 0.05f), new Vector3(doorW + 0.8f, 0.5f, 0.2f), sgGold, default, false);
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Door Post (carved)", new Vector3(s * (doorW / 2 + 0.2f), P + doorH / 2, D / 2 + 0.05f), new Vector3(0.4f, doorH, 0.2f), sgOak, default, false);
            f.Put("Door Leaf (open)", new Vector3(s * (doorW / 2 - 0.1f), P + doorH / 2, D / 2 - t - 0.8f), new Vector3(0.12f, doorH, 1.6f), sgOak, default, false);
        }
        for (float x = -W / 2 + 0.8f; x < W / 2; x += 0.8f)   // the staves, picked out down the long walls outside
            foreach (int s in new[] { -1, 1 })
                if (s < 0 || Mathf.Abs(x) > doorW / 2 + 0.4f) f.Put("Stave", new Vector3(x, P + H / 2, s * (D / 2 + 0.03f)), new Vector3(0.12f, H, 0.06f), sgOak, default, false);
        for (int i = -4; i <= 4; i++)   // the high windows, two rows of them
        {
            if (i == 0) continue;
            Window(f, new Vector3(i * W / 10f, P + H - 1.8f, D / 2), 0f, false, false);
            Window(f, new Vector3(i * W / 10f, P + H - 1.8f, -D / 2), 180f, false, false);
        }
        // the roof: steep, shingled, the ridge along the hall, a carved beast's head rising at each gable's peak
        float rise = D * 0.62f;
        Gable(f, "Gables", P + H, W, rise, D, wallM, false);
        Roof(f, P + H, rise, W, D, 0.8f, sgShingle, false);
        foreach (int s in new[] { -1, 1 })
        {
            Vector3 peak = new Vector3(s * (W / 2 + 0.6f), P + H + rise + 0.3f, 0);
            f.Put("Crossed Bargeboard", peak + new Vector3(0, 0.6f, 0.45f), new Vector3(0.22f, 2.2f, 0.22f), sgOakDark, new Vector3(28, 0, 0), false);
            f.Put("Crossed Bargeboard", peak + new Vector3(0, 0.6f, -0.45f), new Vector3(0.22f, 2.2f, 0.22f), sgOakDark, new Vector3(-28, 0, 0), false);
            f.Put("Beast's Head (gilt)", peak + new Vector3(s * 0.4f, 1.7f, 0), new Vector3(0.9f, 0.42f, 0.34f), sgGold, new Vector3(0, 0, s * 18), false);
        }
        for (int i = -2; i <= 2; i++) f.Put("Roof Cross", new Vector3(i * W / 5f, P + H + rise + 0.9f, 0), i == 0 ? new Vector3(0.18f, 1.4f, 0.18f) : new Vector3(0.1f, 0.6f, 0.1f), sgGold, default, false);
        // inside: the floor, the runner, the pillars and their shields, the dais and the throne
        f.Put("Hall Floor", new Vector3(0, P + 0.02f, 0), new Vector3(W - 2 * t, 0.05f, D - 2 * t), sgPave, default, false);
        f.Put("Crimson Runner", new Vector3(0, P + 0.06f, 1.4f), new Vector3(2.2f, 0.03f, D - 4.8f), sgCrimson, default, false);
        string[] towns = { "Hearthvale", "Ironhold", "Saltmere", "Thornwood", "Dusthaven", "Crystalpeak", "Ashfield", "Stormgate", "Shadowmere", "Hellgate" };
        Color[] shield = { new Color(0.30f, 0.50f, 0.25f), new Color(0.42f, 0.30f, 0.26f), new Color(0.20f, 0.42f, 0.55f), new Color(0.18f, 0.34f, 0.16f), new Color(0.80f, 0.64f, 0.34f),
                           new Color(0.70f, 0.80f, 0.90f), new Color(0.40f, 0.38f, 0.36f), new Color(0.17f, 0.27f, 0.56f), new Color(0.22f, 0.22f, 0.30f), new Color(0.45f, 0.14f, 0.14f) };
        int si = 0;
        for (int k = 0; k < 5; k++)
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 at = new Vector3(-W / 2 + 3.4f + k * (W - 6.8f) / 4f, P, s * (D / 2 - 3.6f));
                f.Put("Oak Pillar", at + Vector3.up * H / 2, new Vector3(0.6f, H, 0.6f), sgOak, default, true, true);
                f.Put("Pillar Bracket", at + Vector3.up * (H - 0.5f), new Vector3(0.7f, 0.5f, 2.4f), sgOakDark, default, false);
                if (si < 10)
                {
                    f.Put($"Shield of {towns[si]}", at + new Vector3(0, 3.2f, -s * 0.33f), new Vector3(1.0f, 1.2f, 0.06f), Matte($"Shield ({towns[si]})", shield[si]), default, false);
                    f.Put("Shield Boss", at + new Vector3(0, 3.2f, -s * 0.37f), new Vector3(0.24f, 0.24f, 0.05f), sgGold, default, false);
                    si++;
                }
            }
        for (int k = -1; k <= 1; k += 2)   // iron wheels of candles, hung from the tie-beams
        {
            Vector3 wc = new Vector3(k * W / 4f, P + H - 1.4f, 0);
            for (int q = 0; q < 8; q++) f.Put("Candle Wheel", wc + Quaternion.Euler(0, q * 45f, 0) * new Vector3(0, 0, 1.0f), new Vector3(0.7f, 0.06f, 0.08f), cIron != null ? cIron : vIron, new Vector3(0, q * 45f + 90f, 0), false);
            for (int q = 0; q < 8; q++) f.Put("Candle", wc + Quaternion.Euler(0, q * 45f, 0) * new Vector3(0, 0.12f, 1.05f), new Vector3(0.06f, 0.2f, 0.06f), sgCandle, default, false);
            RoomLight(f, wc + Vector3.down * 0.4f, 12f, 1.4f);
        }
        for (float x = -W / 2 + 2f; x < W / 2 - 1f; x += 4f) f.Put("Tie-beam", new Vector3(x, P + H - 0.2f, 0), new Vector3(0.35f, 0.4f, D - 2 * t), sgOak, default, false);
        // the dais against the back wall, three steps, the throne under its canopy, the tapestries either side
        float bz = -D / 2 + t;
        for (int k = 0; k < 3; k++) f.Put("Dais Step", new Vector3(0, P + 0.15f + k * 0.3f, bz + 2.4f - k * 0.55f), new Vector3(7f - k * 1.2f, 0.3f + k * 0.3f * 0 , 1.6f + k * 0.0f), k == 2 ? sgMarble : sgStone);
        f.Put("Dais", new Vector3(0, P + 0.45f, bz + 1.1f), new Vector3(4.6f, 0.9f, 2.2f), sgMarble);
        Vector3 th = new Vector3(0, P + 0.9f, bz + 1.0f);
        f.Put("Throne Seat", th + new Vector3(0, 0.45f, 0), new Vector3(1.2f, 0.9f, 1.0f), sgOak);
        f.Put("Throne Back", th + new Vector3(0, 1.5f, -0.42f), new Vector3(1.3f, 2.2f, 0.18f), sgOak, default, false);
        f.Put("Throne Back (blue)", th + new Vector3(0, 1.4f, -0.32f), new Vector3(0.9f, 1.4f, 0.04f), sgBlue, default, false);
        foreach (int s in new[] { -1, 1 }) f.Put("Throne Arm (gilt)", th + new Vector3(s * 0.62f, 0.95f, 0.05f), new Vector3(0.14f, 0.14f, 1.0f), sgGold, default, false);
        f.Put("Throne Cross", th + new Vector3(0, 2.85f, -0.42f), new Vector3(0.12f, 0.6f, 0.12f), sgGold, default, false);
        f.Put("Canopy", th + new Vector3(0, 3.6f, 0.2f), new Vector3(3.2f, 0.25f, 2.2f), sgBlue, default, false);
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Canopy Post", th + new Vector3(s * 1.5f, 1.75f, 1.2f), new Vector3(0.16f, 3.6f, 0.16f), sgGold, default, false);
            f.Put("Tapestry", new Vector3(s * 5.5f, P + 3.6f, bz + 0.06f), new Vector3(3.6f, 4.8f, 0.05f), s < 0 ? sgBlue : sgCrimson, default, false);
            f.Put("Tapestry Cross", new Vector3(s * 5.5f, P + 4.0f, bz + 0.1f), new Vector3(0.3f, 2.6f, 0.03f), sgGold, default, false);
            f.Put("Tapestry Cross Arm", new Vector3(s * 5.5f, P + 4.6f, bz + 0.1f), new Vector3(1.6f, 0.3f, 0.03f), sgGold, default, false);
            Lantern(f, new Vector3(s * 2.8f, P + 2.6f, bz + 0.4f), 7f);
        }
        f.Put("Text over the Throne", new Vector3(0, P + 6.2f, bz + 0.06f), new Vector3(7.5f, 0.6f, 0.04f), sgGold, default, false);
        // who is in it: the Chancellor and the guard until the cathedral is free; then the King on his throne
        string flag = ChapelFlag;
        var before = new GameObject("The Hall before (the throne empty)").transform; before.SetParent(f.root, false);
        var bs = before.gameObject.AddComponent<LuminarFlagShow>(); bs.flag = flag; bs.invert = true;
        var after = new GameObject("The Hall after (the King)").transform; after.SetParent(f.root, false);
        after.gameObject.AddComponent<LuminarFlagShow>().flag = flag;
        points.Add(Person(before, new VFolk { name = "The Lord Chancellor", look = "elder", lines = new[] {
            "The King has kept to his chambers since the bells stopped, knight. He does not sleep. At night he goes down to the cathedral doors and stands there, and the air round him crackles like a storm coming.",
            "I keep the hall. I hear the petitions in his name. But the throne is empty, and the people know it.",
            "If you would help him, the royal guard at the mausoleum may know the way. They hear things under there." } },
            f.World(new Vector3(-2.0f, P + 0.05f, bz + 4.2f)), f.root.eulerAngles.y, false));
        points.Add(Person(after, new VFolk { name = "King Karl", look = "soldier", lines = new[] {
            "Knight. Come up, come up; no kneeling on my account, I have had enough of men kneeling to me and nobody kneeling to God.",
            "I had the storm in me. I kept the walls and the treasury and the fleet, and I let the cathedral go quiet, and the dark came in by the door I left open. You and General Ruth turned it out.",
            "This hall is open to any subject who wants to be heard. That was my father's rule; it is mine again. And the balcony over the courtyard: I speak from it once a month now, and I do not shout.",
            "Go with God, knight. The realm is in your debt, and so am I." } },
            f.World(new Vector3(0f, P + 0.9f, bz + 1.0f)), f.root.eulerAngles.y, true));
        {   // after the finale: the royal grant (the Homestead's key), as the browser's pastimes.json finale.king
            var karlPoint = points[points.Count - 1];
            var ft = karlPoint.gameObject.AddComponent<LuminarFlagTalk>(); ft.place = "Stormgate"; karlPoint.flagTalk = ft;
            ft.stages = new[] { new LuminarTalkStage { need = new[] { "chapel:10", "!homestead:key" }, set = "homestead:key", gold = 500,
                toast = "By royal grant: the Homestead, its fields and its farmhouse, are yours and your father's. (+500 gold)",
                journal = "King Karl received me in his hall at Stormgate after Abaddon fell, and gave me by royal grant the old family homestead, its fields and its farmhouse, mine and my father's. “Blessed be the LORD my strength, which teacheth my hands to war.” (Psalm 144:1)",
                lines = new[] {
                    "Rise, knight of Luminar. You have done what no other could: Abaddon is cast down, and the long night is broken.",
                    "As the psalm sings: “Blessed be the LORD my strength, which teacheth my hands to war, and my fingers to fight.” (Psalm 144:1) It was His strength in your arm that day.",
                    "The realm owes you a debt beyond repaying. Take this by royal grant: the old family homestead, its fields, its farmhouse, is yours, and your father's.",
                    "Yet the work is not finished. Though their king has fallen, his demons still scatter across the roads. “The LORD is my light and my salvation; whom shall I fear?” (Psalm 27:1) Go now, and fear nothing.",
                    "Go home with your father to the Homestead. He will tell you what must be done." } } };
        }
        foreach (int s in new[] { -1, 1 })
            points.Add(Person(f.root, new VFolk { name = "A royal guard", look = "soldier", lines = new[] { "The King's Hall is open to every subject, knight. Mind your sword in the nave." } },
                f.World(new Vector3(s * 3.0f, P + 0.05f, D / 2 + 1.0f)), f.root.eulerAngles.y, false));
        var dp = DoorPoint(f, new Vector3(0, P, D / 2 + 3.0f), b.name, b.lines);
        if (dp != null) { dp.verb = "Look at"; points.Add(dp); }
        var place = f.root.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 18f;
    }

    // ---------------- the Royal Mausoleum: the browser's marble temple-tomb, its stair going down to the royal crypt ----------------
    static void Mausoleum(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer, List<LuminarUsePoint> points)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w + 1f, b.d + 1f, terrain, wallLayer, 0.0f);
        float W = b.w, D = b.d;
        for (int k = 0; k < 6; k++) f.Put("Plinth Step", new Vector3(0, 0.1f + k * 0.2f, 0), new Vector3(W + 2.4f - k * 0.6f, 0.2f, D + 2.4f - k * 0.6f), k % 2 == 0 ? sgStoneDark : sgMarble);
        float T = 1.2f, Hc = 5.4f, cw = W * 0.52f, cd = D * 0.5f;
        // the cella: marble walls, the bronze doors open on the stair going down
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Cella Side", new Vector3(s * (cw / 2 - 0.25f), T + Hc / 2, 0), new Vector3(0.5f, Hc, cd), sgMarble, default, true, true);
            f.Put("Cella Front", new Vector3(s * (cw / 4 + 0.6f), T + Hc / 2, cd / 2 - 0.25f), new Vector3(cw / 2 - 1.2f, Hc, 0.5f), sgMarble, default, true, true);
            f.Put("Bronze Door (open)", new Vector3(s * 1.35f, T + 1.75f, cd / 2 + 0.55f), new Vector3(0.1f, 3.5f, 1.15f), sgBronze, new Vector3(0, s * 55f, 0), false);
            f.Put("Candle Stand", new Vector3(s * 2.0f, T + 0.6f, cd / 2 + 1.4f), new Vector3(0.14f, 1.2f, 0.14f), sgBronze, default, false);
            var fl = Flame(f.root, Vector3.zero, 0.1f, 4f); fl.transform.position = f.World(new Vector3(s * 2.0f, T + 1.3f, cd / 2 + 1.4f));
        }
        f.Put("Cella Back", new Vector3(0, T + Hc / 2, -cd / 2 + 0.25f), new Vector3(cw, Hc, 0.5f), sgMarble, default, true, true);
        f.Put("Over the Door", new Vector3(0, T + Hc - 0.9f, cd / 2 - 0.25f), new Vector3(2.4f, 1.8f, 0.5f), sgMarble, default, true, true);
        f.Put("The Dark Within", new Vector3(0, T + 1.8f, cd / 2 - 0.3f), new Vector3(2.3f, 3.6f, 0.06f), Matte("Mausoleum Dark", new Color(0.03f, 0.03f, 0.04f)), default, false);
        f.Put("Inscription", new Vector3(0, T + Hc + 0.35f, D / 2 - 0.5f), new Vector3(5.0f, 0.6f, 0.06f), sgGold, default, false);
        // the colonnade all round, its entablature and cornice, a pediment over the door
        float RX = W / 2 - 1.0f, RZ = D / 2 - 1.0f;
        for (int i = 0; i <= 7; i++) foreach (int s in new[] { -1, 1 }) { float x = -RX + i * RX * 2 / 7; if (s > 0 && Mathf.Abs(x) < 1.4f) continue; RomanColumn(f.root, f.World(new Vector3(x, T, s * RZ)), Hc, 0.5f, sgMarble, sgStone); }
        for (int j = 1; j < 5; j++) foreach (int s in new[] { -1, 1 }) RomanColumn(f.root, f.World(new Vector3(s * RX, T, -RZ + j * RZ * 2 / 5)), Hc, 0.5f, sgMarble, sgStone);
        f.Put("Entablature", new Vector3(0, T + Hc + 0.3f, 0), new Vector3(2 * RX + 1.2f, 0.6f, 2 * RZ + 1.2f), sgMarble, default, false);
        f.Put("Cornice", new Vector3(0, T + Hc + 0.68f, 0), new Vector3(2 * RX + 1.5f, 0.16f, 2 * RZ + 1.5f), sgStone, default, false);
        for (int k = 0; k < 7; k++) { float u = (k + 0.5f) / 7f; f.Put("Pediment", new Vector3(-RX - 0.6f + (2 * RX + 1.2f) * u, T + Hc + 1.1f + (1 - Mathf.Abs(2 * u - 1)) * 1.1f, RZ + 0.4f), new Vector3((2 * RX + 1.2f) / 7f + 0.05f, 0.7f, 0.5f), sgMarble, default, false); }
        // the drum, the dome, the lantern and the gilt cross
        Column(f.root, "Drum", f.World(new Vector3(0, T + Hc + 0.76f, 0)), cw * 0.8f, 2.0f, sgMarble);
        Column(f.root, "Drum Cornice", f.World(new Vector3(0, T + Hc + 2.76f, 0)), cw * 0.86f, 0.2f, sgStone);
        Dome(f.root, "Dome", f.World(new Vector3(0, T + Hc + 2.96f, 0)), cw * 0.8f, cw * 0.42f, Matte("Mausoleum Lead", new Color(0.60f, 0.64f, 0.70f)));
        Column(f.root, "Lantern", f.World(new Vector3(0, T + Hc + 2.9f + cw * 0.42f, 0)), 0.9f, 1.0f, sgMarble);
        f.Put("Cross", new Vector3(0, T + Hc + 4.7f + cw * 0.42f, 0), new Vector3(0.16f, 1.4f, 0.16f), sgGold, default, false);
        f.Put("Cross Arm", new Vector3(0, T + Hc + 4.95f + cw * 0.42f, 0), new Vector3(0.8f, 0.16f, 0.16f), sgGold, default, false);
        // the stair down to the royal crypt (chapter 8's way in; the crypt is built next)
        var go = new GameObject("The Stair Down (the royal crypt)"); go.transform.SetParent(f.root, false); go.transform.localPosition = new Vector3(0, T, cd / 2 + 0.9f);
        var u2 = go.AddComponent<LuminarUsePoint>(); u2.action = LuminarUsePoint.ActionKind.Enter; u2.verb = "Go down"; u2.label = "the stair into the royal crypt"; u2.reach = 2.4f;
        u2.scene = RoyalCryptScene; u2.arriveAt = "Mausoleum Stair Foot";
        u2.lines = new[] { "Inside the bronze doors a stair goes down into the dark, under the Royal Circle: the crypt of the kings of Stormgate, and their guard, and their people.",
                           "A hum comes up it, like a storm about to break, and under that, faintly, singing." };
        points.Add(u2);
        var outside = new GameObject("The Royal Mausoleum (outside)"); outside.transform.SetParent(f.root, false);
        outside.transform.localPosition = new Vector3(0, T, D / 2 + 2.6f); outside.transform.localRotation = Quaternion.identity;
        var dp = DoorPoint(f, new Vector3(-2.6f, T, D / 2 + 0.6f), b.name, b.lines);
        if (dp != null) { dp.verb = "Look at"; points.Add(dp); }
        var place = f.root.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 10f;
    }

    // ---------------- the King's Balcony, out over the Royal Wall above the Grand Courtyard ----------------
    static void KingsBalcony(Transform parent, VBuilding b, Vector3 c, int wallLayer, List<LuminarUsePoint> points)
    {
        var t = new GameObject(b.name).transform; t.SetParent(parent, false);
        t.SetPositionAndRotation(new Vector3(c.x, VY(b.level) + 0.05f, c.z), Quaternion.Euler(0, b.yaw, 0));
        var f = new Frame { root = t, floor = t.position.y, wallLayer = wallLayer };
        float W = b.w, D = b.d;   // local +z: out over the courtyard
        f.Put("Balcony Floor", new Vector3(0, -0.15f, 0.6f), new Vector3(W, 0.3f, D + 1.2f), sgMarble);
        for (int k = 0; k < 4; k++)   // corbels stepping out of the wall face beneath it
            f.Put("Corbel", new Vector3(0, -0.6f - k * 0.55f, 1.4f - k * 0.7f), new Vector3(W - 0.6f - k * 0.8f, 0.55f, 2.6f - k * 0.4f), k % 2 == 0 ? sgStone : sgStoneDark, default, false);
        // the balustrade round the front and the ends
        float fz = D / 2 + 1.1f;
        f.Put("Balustrade Rail", new Vector3(0, 1.05f, fz), new Vector3(W, 0.16f, 0.3f), sgStone);
        f.Put("Balustrade Base", new Vector3(0, 0.1f, fz), new Vector3(W, 0.2f, 0.34f), sgStone);
        for (float x = -W / 2 + 0.3f; x < W / 2; x += 0.42f) f.Put("Baluster", new Vector3(x, 0.55f, fz), new Vector3(0.16f, 0.8f, 0.16f), sgMarble, default, false);
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Balustrade Rail", new Vector3(s * W / 2, 1.05f, 0.9f), new Vector3(0.3f, 0.16f, D + 0.4f), sgStone);
            f.Put("Balustrade Base", new Vector3(s * W / 2, 0.1f, 0.9f), new Vector3(0.34f, 0.2f, D + 0.4f), sgStone);
            f.Put("Balustrade (blocks)", new Vector3(s * W / 2, 0.6f, 0.9f), new Vector3(0.3f, 1.2f, D + 0.4f), sgStone).GetComponent<Renderer>().enabled = false;
        }
        f.Put("Balustrade (blocks)", new Vector3(0, 0.6f, fz), new Vector3(W, 1.2f, 0.3f), sgStone).GetComponent<Renderer>().enabled = false;
        // the canopy on four columns, blue and gold, a cross over it
        foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
            RomanColumn(t, f.World(new Vector3(sx * (W / 2 - 1.6f), 0, 0.9f + sz * 1.6f)), 4.0f, 0.4f, sgMarble, sgGold);
        f.Put("Canopy", new Vector3(0, 4.2f, 0.9f), new Vector3(W - 2.4f, 0.3f, 4.4f), sgBlue, default, false);
        f.Put("Canopy Fringe (gold)", new Vector3(0, 3.95f, 3.12f), new Vector3(W - 2.4f, 0.22f, 0.04f), sgGold, default, false);
        Dome(t, "Canopy Dome", f.World(new Vector3(0, 4.35f, 0.9f)), 3.4f, 1.3f, sgBlue);
        f.Put("Canopy Cross", new Vector3(0, 6.2f, 0.9f), new Vector3(0.14f, 1.0f, 0.14f), sgGold, default, false);
        f.Put("Canopy Cross Arm", new Vector3(0, 6.35f, 0.9f), new Vector3(0.6f, 0.14f, 0.14f), sgGold, default, false);
        // the royal banners hanging down the wall face under it, toward the courtyard
        for (int k = -1; k <= 1; k++)
        {
            float x = k * (W / 2 - 1.2f);
            f.Put("Royal Banner", new Vector3(x, -5.6f, D / 2 + 1.32f), new Vector3(1.6f, 9.0f, 0.04f), sgBlue, default, false);
            f.Put("Banner Cross", new Vector3(x, -3.2f, D / 2 + 1.36f), new Vector3(0.24f, 2.6f, 0.03f), sgGold, default, false);
            f.Put("Banner Cross Arm", new Vector3(x, -2.6f, D / 2 + 1.36f), new Vector3(1.1f, 0.24f, 0.03f), sgGold, default, false);
            f.Put("Banner Pole", new Vector3(x, -1.0f, D / 2 + 1.36f), new Vector3(1.9f, 0.1f, 0.1f), sgGold, default, false);
        }
        var dp = DoorPoint(f, new Vector3(0, 0, 1.6f), b.name, b.lines);
        if (dp != null) { dp.verb = "Look out from"; points.Add(dp); }
        var place = t.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 7f;
    }

    // ---------------- King Ethelred on foot, bareheaded, his crown held out before him ----------------
    static void HumbleKing(Transform parent, VBuilding b, Vector3 c, Terrain terrain, List<LuminarUsePoint> points)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, -1, 0.0f);
        Material br = sgBronze;
        f.Put("Plinth", new Vector3(0, 0.9f, 0), new Vector3(2.2f, 1.8f, 2.2f), sgStone);
        f.Put("Plinth Cornice", new Vector3(0, 1.85f, 0), new Vector3(2.5f, 0.15f, 2.5f), sgStoneDark, default, false);
        f.Put("King (robe)", new Vector3(0, 3.25f, 0), new Vector3(0.95f, 2.6f, 0.7f), br);
        f.Put("King (shoulders)", new Vector3(0, 4.6f, 0), new Vector3(1.2f, 0.35f, 0.7f), br, default, false);
        f.Put("King (head, bare)", new Vector3(0, 5.05f, 0.02f), new Vector3(0.48f, 0.56f, 0.5f), br, default, false);
        foreach (int s in new[] { -1, 1 }) f.Put("King (arm, held out)", new Vector3(s * 0.32f, 4.15f, 0.45f), new Vector3(0.22f, 0.22f, 0.95f), br, new Vector3(-12, 0, 0), false);
        f.Put("The Crown, held out", new Vector3(0, 4.25f, 1.0f), new Vector3(0.62f, 0.3f, 0.62f), sgGold, default, false);
        for (int k = 0; k < 5; k++) f.Put("Crown Point", new Vector3((k - 2) * 0.13f, 4.48f, 1.0f + ((k % 2) - 0.5f) * 0.2f), new Vector3(0.06f, 0.18f, 0.06f), sgGold, default, false);
        var dp = DoorPoint(f, new Vector3(0, 0, 1.8f), b.name, b.lines);
        if (dp != null) { dp.verb = "Look at"; points.Add(dp); }
    }

    // ---------------- the Laver: a bronze sea on twelve oxen, three to each quarter (1 Kings 7:23-25) ----------------
    static void Laver(Transform parent, VBuilding b, Vector3 c, Terrain terrain, List<LuminarUsePoint> points)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, 6f, 6f, terrain, -1, 0.02f);
        for (int q = 0; q < 4; q++)
            for (int k = -1; k <= 1; k++)
            {
                Quaternion r = Quaternion.Euler(0, q * 90f + k * 24f, 0);
                Vector3 at = r * new Vector3(0, 0, 1.6f);
                f.Put("Ox", at + Vector3.up * 0.55f, new Vector3(0.5f, 0.7f, 1.1f), sgBronze, new Vector3(0, q * 90f + k * 24f, 0), true);
                f.Put("Ox Head", at + r * new Vector3(0, 0.25f, 0.65f) + Vector3.up * 0.55f, new Vector3(0.36f, 0.38f, 0.4f), sgBronze, new Vector3(0, q * 90f + k * 24f, 0), false);
            }
        Column(f.root, "The Bronze Sea", f.World(new Vector3(0, 0.95f, 0)), 4.4f, 1.3f, sgBronze);
        Column(f.root, "Its Brim", f.World(new Vector3(0, 2.2f, 0)), 4.8f, 0.14f, sgGold);
        Column(f.root, "The Water", f.World(new Vector3(0, 2.18f, 0)), 4.1f, 0.06f, sgWater);
        var dp = DoorPoint(f, new Vector3(0, 0, 3.0f), b.name, new[] {
            "A great basin of bronze on twelve bronze oxen, three to each quarter of the sky, their faces turned outward: the priests washed here before they went in to the altar.",
            "“And he made a molten sea… it stood upon twelve oxen, three looking toward the north, and three toward the west, and three toward the south, and three toward the east.” — 1 Kings 7:23-25",
            "(You wash your hands in it. The water is very cold, and very clear.)" });
        if (dp != null) { dp.verb = "Look at"; points.Add(dp); }
    }

    // ---------------- the Fountain of the Ten, in the Grand Courtyard: an octagon, the ten villages' shields round it ----------------
    static void FountainOfTen(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer, List<LuminarUsePoint> points)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w + 1f, b.d + 1f, terrain, wallLayer, 0.02f);
        float R = b.w / 2;
        for (int k = 0; k < 8; k++)
        {
            float a = k * 45f + 22.5f; Quaternion r = Quaternion.Euler(0, a, 0);
            f.Put("Basin Wall", r * new Vector3(0, 0.4f, R * 0.92f), new Vector3(2 * R * Mathf.Tan(Mathf.PI / 8) + 0.1f, 0.8f, 0.45f), sgStone, new Vector3(0, a, 0), true);
        }
        Column(f.root, "Basin Water", f.World(new Vector3(0, 0.05f, 0)), 2 * R * 0.88f, 0.6f, sgWater);
        Column(f.root, "Centre Column", f.World(new Vector3(0, 0.6f, 0)), 0.7f, 3.4f, sgMarble);
        Column(f.root, "Upper Bowl", f.World(new Vector3(0, 2.6f, 0)), 2.0f, 0.3f, sgStone);
        f.Put("Cross", new Vector3(0, 4.6f, 0), new Vector3(0.16f, 1.2f, 0.16f), sgGold, default, false);
        f.Put("Cross Arm", new Vector3(0, 4.8f, 0), new Vector3(0.7f, 0.16f, 0.16f), sgGold, default, false);
        string[] towns = { "Hearthvale", "Ironhold", "Saltmere", "Thornwood", "Dusthaven", "Crystalpeak", "Ashfield", "Stormgate", "Shadowmere", "Hellgate" };
        for (int k = 0; k < 10; k++)   // the ten shields on the upper column, all the same size
        {
            Quaternion r = Quaternion.Euler(0, k * 36f, 0);
            f.Put($"Shield of {towns[k]}", r * new Vector3(0, 1.8f, 0.38f), new Vector3(0.34f, 0.42f, 0.04f), k == 7 ? sgBlue : sgGold, new Vector3(0, k * 36f, 0), false);
        }
        var dp = DoorPoint(f, new Vector3(0, 0, R + 1.0f), b.name, new[] {
            "Ten shields round the column, one for every town of the realm, Stormgate's among them and no larger than Highmeadow's would be. Hearthvale's lamb faces Hellgate's broken gate.",
            "Cut round the basin: “There is neither Jew nor Greek… for ye are all one in Christ Jesus.” — Galatians 3:28" });
        if (dp != null) { dp.verb = "Look at"; points.Add(dp); }
    }

    // ---------------- gardens: the gardens of graves (cypresses, tombs in rows), and the royal gardens (box, topiary, beds) ----------------
    static void GardenOfGraves(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, -1, 0.02f);
        f.Put("Lawn", new Vector3(0, 0.02f, 0), new Vector3(b.w, 0.05f, b.d), Matte("Graveyard Lawn", new Color(0.34f, 0.50f, 0.26f)), default, false);
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Low Wall", new Vector3(0, 0.35f, s * b.d / 2), new Vector3(b.w, 0.7f, 0.4f), sgStone);
            f.Put("Low Wall", new Vector3(s * b.w / 2, 0.35f, 0), new Vector3(0.4f, 0.7f, b.d), sgStone);
        }
        for (float x = -b.w / 2 + 2f; x < b.w / 2 - 1f; x += 2.6f)
            for (float z = -b.d / 2 + 2.2f; z < b.d / 2 - 1.5f; z += 3.2f)
            {
                f.Put("Tomb", new Vector3(x, 0.32f, z), new Vector3(0.9f, 0.55f, 1.6f), sgMarble);
                f.Put("Tomb Lid", new Vector3(x, 0.63f, z), new Vector3(1.0f, 0.1f, 1.7f), sgStoneDark, default, false);
                f.Put("Tomb Cross", new Vector3(x, 1.0f, z - 0.6f), new Vector3(0.08f, 0.7f, 0.08f), sgStoneDark, default, false);
                f.Put("Tomb Cross Arm", new Vector3(x, 1.15f, z - 0.6f), new Vector3(0.36f, 0.08f, 0.08f), sgStoneDark, default, false);
            }
        foreach (int s in new[] { -1, 1 })
            for (float z = -b.d / 2 + 1.0f; z < b.d / 2; z += 3.2f)
            {
                Vector3 at = f.World(new Vector3(s * (b.w / 2 - 0.9f), 0, z));
                Column(f.root, "Cypress Trunk", at, 0.2f, 0.5f, sgOakDark);
                Cone(f.root, "Cypress", at + Vector3.up * 0.4f, 1.1f, 5.6f, 8, sgCypress);
            }
    }

    static void RoyalGarden(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, -1, 0.02f);
        f.Put("Gravel", new Vector3(0, 0.02f, 0), new Vector3(b.w, 0.05f, b.d), Matte("Garden Gravel", new Color(0.82f, 0.78f, 0.68f)), default, false);
        foreach (int s in new[] { -1, 1 })   // four beds bordered in box, round a little fountain
            foreach (int q in new[] { -1, 1 })
            {
                Vector3 bc = new Vector3(s * b.w / 4f, 0, q * b.d / 4f);
                f.Put("Box Border", bc + new Vector3(0, 0.3f, 0), new Vector3(b.w / 2 - 1.6f, 0.6f, b.d / 2 - 1.6f), sgHedge);
                f.Put("Flower Bed", bc + new Vector3(0, 0.62f, 0), new Vector3(b.w / 2 - 2.4f, 0.06f, b.d / 2 - 2.4f), sgFlower, default, false);
                Vector3 tc = f.World(bc + new Vector3(s * (b.w / 4f - 0.9f), 0, q * (b.d / 4f - 0.9f)));
                Column(f.root, "Topiary Tub", tc, 0.6f, 0.4f, sgStone);
                Dome(f.root, "Topiary", tc + Vector3.up * 0.4f, 1.1f, 1.3f, sgHedge);
            }
        Column(f.root, "Garden Fountain", f.World(new Vector3(0, 0, 0)), 1.8f, 0.6f, sgStone);
        Column(f.root, "Garden Fountain Water", f.World(new Vector3(0, 0.55f, 0)), 1.5f, 0.06f, sgWater);
        Column(f.root, "Garden Fountain Spout", f.World(new Vector3(0, 0.6f, 0)), 0.25f, 1.2f, sgMarble);
        foreach (int s in new[] { -1, 1 }) f.Put("Garden Bench", new Vector3(s * (b.w / 2 - 0.6f), 0.45f, 0), new Vector3(0.5f, 0.12f, 1.8f), sgStone);
    }

    // ---------------- the Pinnacle of the Temple: a platform out at the summit's south-east corner, a slender spire beside it ----------------
    static void Pinnacle(Transform parent, VBuilding b, Vector3 c, Terrain terrain, List<LuminarUsePoint> points)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, -1, 0.05f);
        f.Put("Pinnacle Floor", new Vector3(0, -0.02f, 0.8f), new Vector3(b.w, 0.1f, b.d + 1.6f), sgPaveDark, default, false);
        f.Put("Parapet", new Vector3(0, 0.55f, b.d / 2 + 1.6f), new Vector3(b.w, 1.1f, 0.5f), sgAshlar);
        foreach (int s in new[] { -1, 1 }) f.Put("Parapet", new Vector3(s * b.w / 2, 0.55f, 0.8f), new Vector3(0.5f, 1.1f, b.d + 1.6f), sgAshlar);
        Vector3 sp = new Vector3(-b.w / 2 + 0.6f, 0, -b.d / 2 + 0.6f);
        f.Put("Spire Shaft", sp + Vector3.up * 5f, new Vector3(1.2f, 10f, 1.2f), sgAshlar);
        Cone(f.root, "Spire", f.World(sp + Vector3.up * 10f), 1.8f, 4.5f, 8, sgBlue);
        f.Put("Spire Cross", sp + Vector3.up * 15.2f, new Vector3(0.12f, 1.0f, 0.12f), sgGold, default, false);
        f.Put("Spire Cross Arm", sp + Vector3.up * 15.4f, new Vector3(0.6f, 0.12f, 0.12f), sgGold, default, false);
        var dp = DoorPoint(f, new Vector3(0, 0, 1.0f), b.name, b.lines);
        if (dp != null) { dp.verb = "Look out from"; points.Add(dp); }
        var place = f.root.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 6f;
    }

    // ---------------- the Royal Arch at the foot of the Royal Stair: the ten shields along its attic, Micah 6:8 ----------------
    static void RoyalArch(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer, List<LuminarUsePoint> points)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w + 4f, b.d + 1f, terrain, wallLayer, 0.0f);
        float span = b.w, H = 6.0f, pier = 2.0f;
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Arch Pier", new Vector3(s * (span / 2 + pier / 2), H / 2, 0), new Vector3(pier, H, b.d + 0.4f), sgStone, default, true, true);
            RomanColumn(f.root, f.World(new Vector3(s * (span / 2 + pier / 2), 0, b.d / 2 + 0.55f)), H, 0.5f, sgMarble, sgStone);
        }
        for (int k = 0; k < 9; k++)
        {
            float u = (k + 0.5f) / 9f, a = u * Mathf.PI;
            f.Put("Arch Voussoir", new Vector3(-Mathf.Cos(a) * span / 2, H + Mathf.Sin(a) * span * 0.42f, 0), new Vector3(span / 9f + 0.12f, 0.7f, b.d + 0.4f), k == 4 ? sgGold : sgStone, new Vector3(0, 0, -(a * Mathf.Rad2Deg - 90f)), false);
        }
        f.Put("Attic", new Vector3(0, H + span * 0.42f + 1.3f, 0), new Vector3(span + 2 * pier, 2.0f, b.d + 0.4f), sgStone);
        f.Put("Inscription", new Vector3(0, H + span * 0.42f + 1.3f, b.d / 2 + 0.22f), new Vector3(span + 1.0f, 0.7f, 0.04f), sgGold, default, false);
        for (int k = 0; k < 10; k++)
            f.Put("Shield", new Vector3(-span / 2 - pier + 0.5f + k * (span + 2 * pier - 1f) / 9f, H + span * 0.42f + 2.6f, b.d / 2 + 0.22f), new Vector3(0.5f, 0.6f, 0.05f), k == 7 ? sgBlue : sgGold, default, false);
        var dp = DoorPoint(f, new Vector3(0, 0, b.d / 2 + 1.4f), b.name, b.lines);
        if (dp != null) { dp.verb = "Look at"; points.Add(dp); }
    }

    // ---------------- a ship from over the sea: in to the Envoys' Pier, a while there, out again (LuminarVoyage) ----------------
    static void EnvoyShip(Transform parent, VBuilding b, Vector3 c, List<LuminarUsePoint> points)
    {
        var holder = new GameObject("A Ship from Over the Sea (comes and goes)").transform; holder.SetParent(parent, false);
        holder.position = new Vector3(c.x, SeaY, c.z);
        var keep = b.envoy; b.envoy = false; b.yaw = 0f;
        var boatsBefore = boatPoints.Count;
        Ship(holder, b, new Vector3(c.x, 0, c.z));
        b.envoy = keep;
        var hull = holder.Find(b.name);
        var voy = holder.gameObject.AddComponent<LuminarVoyage>();
        voy.ship = hull;
        // the course: from far out at sea, in through the harbour mouth between the moles, to the pier
        Vector3 berth = new Vector3(c.x, SeaY, c.z);
        voy.course = new[] { Centre(-10f, -620f), Centre(-6f, -300f), Centre(-12f, -256f), Centre(b.x + 6f, b.z - 20f), berth };
        for (int i = 0; i < voy.course.Length; i++) voy.course[i].y = SeaY;
        var sails = new List<Renderer>();
        foreach (var r in hull.GetComponentsInChildren<Renderer>()) if (r.name.Contains("Sail")) sails.Add(r);
        voy.sails = sails.ToArray();
        var flag = Solid("Foreign Flag", hull, hull.TransformPoint(new Vector3(0, 3.2f + b.d * 0.62f, 0)), new Vector3(0.05f, 1.2f, 2.2f), hull.rotation, Matte("Foreign Colours", Color.red));
        Object.DestroyImmediate(flag.GetComponent<Collider>()); flag.isStatic = false;
        voy.flags = new[] { flag.GetComponent<Renderer>() };
        foreach (var tr in hull.GetComponentsInChildren<Transform>()) tr.gameObject.isStatic = false;
        // the envoys on the pier, shown only while she's in
        var party = new GameObject("The Envoys (while she's in)").transform; party.SetParent(parent, false);
        Vector3 pierAt = Centre(b.x + 6f, b.z + 6f); pierAt.y = SeaY + 1.9f;
        var lead = Person(party, new VFolk { name = "An envoy", look = "elder", lines = new[] { "Greetings from over the sea." } }, pierAt, 180f, false);
        points.Add(lead);
        for (int k = 0; k < 3; k++)
        {
            var a = Npc(k == 1 ? "A retainer" : "A guard of the embassy", pierAt + new Vector3(-1.4f + k * 1.4f, 0, 1.6f), null, 1f, k == 1 ? "peasant" : "soldier");
            a.transform.SetParent(party, true); a.transform.rotation = Quaternion.Euler(0, 180f, 0);
        }
        var hm = Npc("A herald of Stormgate", pierAt + new Vector3(1.8f, 0, -1.2f), null, 1f, "soldier"); hm.transform.SetParent(party, true); hm.transform.rotation = Quaternion.Euler(0, 0, 0);
        voy.party = party.gameObject; voy.envoyTalk = lead;
        var pl = hull.gameObject.AddComponent<LuminarPlace>(); pl.radius = 14f; voy.place = pl;
        voy.embassies = new[] {
            new LuminarVoyage.Embassy { name = "The Sun of Sheba", sail = new Color(0.92f, 0.74f, 0.36f), flag = new Color(0.62f, 0.16f, 0.12f), envoy = "The Ambassador of Sheba", lines = new[] {
                "My queen sent me to see if what they say of Stormgate is true: the king who keeps his hall open to the poor, the city that builds its highest place for God and not for itself.",
                "I have walked up through all three circles. “Behold, the half was not told me.” — 1 Kings 10:7. She said that once, of another king. I shall tell her she may say it again." } },
            new LuminarVoyage.Embassy { name = "The Wind of Tarshish", sail = new Color(0.86f, 0.86f, 0.90f), flag = new Color(0.20f, 0.36f, 0.30f), envoy = "The Envoy of Tarshish", lines = new[] {
                "Silver, iron, tin and lead, from the far west of the sea. We trade fair, and we sail the long way round.",
                "Our sailors tell a story of a man who took ship for Tarshish to get away from God. The sea found him. We do not take passengers running from Him; it is bad for the weather." } },
            new LuminarVoyage.Embassy { name = "The Ophir Queen", sail = new Color(0.94f, 0.88f, 0.70f), flag = new Color(0.86f, 0.69f, 0.30f), envoy = "The Lord Admiral of Ophir", lines = new[] {
                "Gold of Ophir, knight, as much as the hold will carry. And your king asked us, before he asked anything about the gold, how the poor of our harbours are fed.",
                "I did not have an answer ready. I have been thinking about it since." } },
            new LuminarVoyage.Embassy { name = "The Dove of Mistral", sail = new Color(0.96f, 0.96f, 0.94f), flag = new Color(0.30f, 0.50f, 0.72f), envoy = "The Elders of Mistral Isle", lines = new[] {
                "From Mistral Isle, out over the water to the south-west. Wool, cheese, and the Psalms sung in our own way.",
                "We come every spring to bring the King our tithe. He sends half of it back with us for the island's widows. Every spring we argue about it. Every spring he wins." } } };
    }
}
