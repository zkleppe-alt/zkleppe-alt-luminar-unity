using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

// Stormgate dressed (Zak, Dec 2026: "We can do a dress pass"). The general builders put up the cathedral, the gatehouses,
// the inn, the townhouses, the guild buildings and the harbour; here the whole city is brought into one look with the
// Temple Mount's: pale limestone, warm lime-white plaster, royal-blue roofs and shutters, gilt crosses, and the detail a
// king's city keeps. Called after the walls and gates for a village with the "capital" look.
//  - one palette: every Stormgate renderer that uses a village, town or monastery material is moved onto Stormgate's own
//    (the shared materials themselves are not touched, so the other towns keep theirs);
//  - the cathedral: the brothers' courses, hood-moulds, pinnacles and rose window (MonasteryDress) in Stormgate stone, gilt
//    crosses on its gables and tower;
//  - the gatehouses: blue caps on their towers, the royal arms over the arch, banners either side;
//  - the townhouses and guild buildings: quoins, a cornice under the eaves, a door-case with a pediment, window boxes, a
//    trade sign; banners on the Guildhall, the barracks and the Harbourmaster's;
//  - the Gilded Gate Inn: its gilt gate on a bracket, lanterns by the door;
//  - the streets: iron lamp-posts along the Ring Street and the Royal Way, banner poles down the Processional Way, four
//    tall flagpoles round the Grand Courtyard for the parades, lamps round the Temple court, bollards and lamps on the quay.
public static partial class LuminarSceneBuilder
{
    static void CapitalDress(Transform village, VillageLayout lay, Terrain terrain, List<LuminarUsePoint> points)
    {
        StormgateMaterials();
        if (tStone == null) TownMaterials();
        if (mGranite == null) MonasteryMaterials();
        Material plaster = Matte("Stormgate Lime-white", new Color(0.93f, 0.90f, 0.83f));
        Material iron = Mat("Stormgate Iron", new Color(0.16f, 0.17f, 0.20f)), lamp = Glow("Stormgate Lamp", new Color(1f, 0.80f, 0.48f), 2.6f);
        Material flowers = Matte("Window-box Flowers", new Color(0.86f, 0.40f, 0.50f)), leaves = Matte("Window-box Leaves", new Color(0.26f, 0.46f, 0.22f));

        // ---------- the cathedral first, so its courses come out in Stormgate stone too ----------
        var chapels = new List<VBuilding>();
        foreach (var b in lay.buildings) if (b.kind == "chapel") chapels.Add(b);
        MonasteryDress(village, chapels.ToArray());

        // ---------- one palette for the whole city ----------
        var remap = new Dictionary<Material, Material>();
        void Map(Material from, Material to) { if (from != null && to != null && from != to) remap[from] = to; }
        Map(vPlaster, plaster); Map(vStone, sgStone); Map(vDarkStone, sgStoneDark); Map(vTerracotta, sgBlue); Map(vShingle, sgBlue);
        Map(vTimber, sgOak); Map(vLogDark, sgOakDark); Map(vLog, sgOak); Map(vShutter, sgBlue); Map(vDoor, sgOak); Map(vPaving, sgPave); Map(vAwningA, sgBlue);
        Map(tStone, sgStone); Map(tStoneDark, sgStoneDark); Map(tSlate, sgBlue);
        Map(mGranite, sgStone); Map(mGraniteDark, sgStoneDark);
        foreach (var r in village.GetComponentsInChildren<Renderer>(true))
        {
            if (r.GetComponentInParent<LuminarRig>() != null) continue;   // folk keep their own clothes
            var ms = r.sharedMaterials; bool changed = false;
            for (int i = 0; i < ms.Length; i++)
            {
                if (ms[i] == null) continue;
                if (remap.TryGetValue(ms[i], out var to)) { ms[i] = to; changed = true; }
                else if (ms[i].name == "Capital Roof Blue") { ms[i] = sgBlue; changed = true; }
            }
            if (changed) r.sharedMaterials = ms;
        }

        Vector3 Ground(float x, float z) { Vector3 p = Centre(x, z); p.y = GroundAt(terrain, p); return p; }
        bool Clear(float x, float z, float pad)
        {
            foreach (var b in lay.buildings)
            {
                if (b.kind == "circlewall" || b.kind == "templecourt" || b.kind == "stoa") continue;
                float yr = -b.yaw * Mathf.Deg2Rad, dx = x - b.x, dz = z - b.z;
                float lx = dx * Mathf.Cos(yr) - dz * Mathf.Sin(yr), lz = dx * Mathf.Sin(yr) + dz * Mathf.Cos(yr);
                if (Mathf.Abs(lx) < b.w / 2 + pad && Mathf.Abs(lz) < b.d / 2 + pad + (b.kind == "cottage" ? 1.5f : 0f)) return false;
            }
            return true;
        }
        var streets = new GameObject("Stormgate's Streets (dressing)").transform; streets.SetParent(village, false);
        int lights = 0;
        void LampPost(Vector3 at)
        {
            Column(streets, "Lamp-post", at, 0.16f, 3.3f, iron);
            Deco2(streets, "Lamp-post Foot", at + Vector3.up * 0.2f, new Vector3(0.36f, 0.4f, 0.36f), Quaternion.identity, iron);
            Deco2(streets, "Lantern", at + Vector3.up * 3.5f, new Vector3(0.34f, 0.44f, 0.34f), Quaternion.Euler(0, 45, 0), lamp);
            Deco2(streets, "Lantern Cap", at + Vector3.up * 3.8f, new Vector3(0.46f, 0.12f, 0.46f), Quaternion.Euler(0, 45, 0), iron);
            if (lights++ % 3 != 0) return;   // a light on every third (the rest glow)
            var l = new GameObject("Street Light").AddComponent<Light>(); l.transform.SetParent(streets, false); l.transform.position = at + Vector3.up * 3.4f;
            l.type = LightType.Point; l.range = 9f; l.intensity = 0.9f; l.color = new Color(1f, 0.82f, 0.55f); l.shadows = LightShadows.None;
        }
        void BannerPole(Vector3 at, float h, float yaw)
        {
            Column(streets, "Banner Pole", at, 0.14f, h, sgOakDark);
            Deco2(streets, "Pole Finial (gilt)", at + Vector3.up * (h + 0.15f), new Vector3(0.22f, 0.3f, 0.22f), Quaternion.Euler(0, 45, 0), sgGold);
            Quaternion r = Quaternion.Euler(0, yaw, 0);
            Deco2(streets, "Banner Bar", at + Vector3.up * (h - 0.2f) + r * new Vector3(0.6f, 0, 0), new Vector3(1.3f, 0.06f, 0.06f), r, sgGold);
            Deco2(streets, "Banner", at + Vector3.up * (h - 1.7f) + r * new Vector3(0.6f, 0, 0), new Vector3(1.1f, 2.8f, 0.04f), r, sgBlue);
            Deco2(streets, "Banner Cross", at + Vector3.up * (h - 1.5f) + r * new Vector3(0.6f, 0, -0.03f), new Vector3(0.16f, 1.4f, 0.02f), r, sgGold);
            Deco2(streets, "Banner Cross Arm", at + Vector3.up * (h - 1.2f) + r * new Vector3(0.6f, 0, -0.03f), new Vector3(0.7f, 0.16f, 0.02f), r, sgGold);
        }
        // along the lanes: lamps on the Ring Street (0) and the Royal Way (5, 6), banner poles down the Processional Way (1)
        if (lay.lanes != null)
            for (int li = 0; li < lay.lanes.Length; li++)
            {
                bool lamps = li == 0 || li == 5 || li == 6, banners = li == 1;
                if (!lamps && !banners) continue;
                var pts = lay.lanes[li].points; float carry = 0f; int side = 1;
                for (int k = 0; k + 3 < pts.Length; k += 2)
                {
                    Vector2 a = new Vector2(pts[k], pts[k + 1]), c = new Vector2(pts[k + 2], pts[k + 3]);
                    float seg = (c - a).magnitude; Vector2 dir = (c - a) * (1f / Mathf.Max(0.01f, seg)), nrm = new Vector2(-dir.y, dir.x);
                    float step = banners ? 12f : 15f;
                    for (float s = step - carry; s < seg; s += step)
                    {
                        Vector2 q = a + dir * s + nrm * side * 3.4f;
                        side = -side;
                        if (!Clear(q.x, q.y, 0.8f)) continue;
                        if (banners) BannerPole(Ground(q.x, q.y), 5.5f, Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg + 90f);
                        else LampPost(Ground(q.x, q.y));
                    }
                    carry = (carry + seg) % step;
                }
            }
        // the Grand Courtyard: four tall flagpoles at its corners, for the parades
        if (lay.square != null && lay.square.w > 0)
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
                {
                    Vector3 at = Ground(lay.square.x + sx * (lay.square.w / 2 - 1.5f), lay.square.z + sz * (lay.square.d / 2 - 1.5f));
                    Column(streets, "Flagpole Base", at, 1.2f, 0.8f, sgStone);
                    BannerPole(at + Vector3.up * 0.8f, 11f, 0f);
                    Deco2(streets, "Long Pennant", at + Vector3.up * 10.2f + new Vector3(1.6f, 0, 0), new Vector3(3.0f, 0.5f, 0.03f), Quaternion.identity, sgGold);
                }
        // the Temple court: a ring of bronze lamps round the forecourt
        for (int k = 0; k < 8; k++)
        {
            float a = 110f + k * 20f;
            Vector3 at = Ground(Mathf.Sin(a * Mathf.Deg2Rad) * 33f, Mathf.Cos(a * Mathf.Deg2Rad) * 33f);
            Column(streets, "Temple Lamp", at, 0.24f, 2.4f, sgBronze);
            Column(streets, "Lamp Bowl", at + Vector3.up * 2.4f, 0.7f, 0.25f, sgBronze);
            var fl = Flame(streets, Vector3.zero, 0.16f, k % 2 == 0 ? 8f : 0f); fl.transform.position = at + Vector3.up * 2.75f;
        }

        // ---------- the buildings ----------
        string[] trades = { "baker", "weaver", "cooper", "beekeeper", "carpenter", "smith", "sailor", "watch" };
        foreach (var b in lay.buildings)
        {
            Transform t = village.Find(b.name); if (t == null) continue;
            var f = new Frame { root = t, floor = t.position.y };
            switch (b.kind)
            {
                case "chapel":
                {
                    float W = b.w, D = b.d, H = 8f;
                    f.Put("West Front Cross (gilt)", new Vector3(0, H + W * 0.75f + 1.1f, D / 2 + 0.1f), new Vector3(0.16f, 1.8f, 0.16f), sgGold, default, false);
                    f.Put("West Front Cross Arm (gilt)", new Vector3(0, H + W * 0.75f + 1.4f, D / 2 + 0.1f), new Vector3(0.9f, 0.16f, 0.16f), sgGold, default, false);
                    f.Put("East Cross (gilt)", new Vector3(0, H + W * 0.75f + 2.3f, -D / 2 - 0.1f), new Vector3(0.18f, 0.3f, 0.18f), sgGold, default, false);
                    foreach (int s in new[] { -1, 1 }) f.Put("Blue Frieze", new Vector3(s * (W / 2 + 0.06f), H - 0.6f, 0), new Vector3(0.04f, 0.3f, D), sgBlue, default, false);
                    break;
                }
                case "gate":
                {
                    float G = b.w, D = b.d, T = 3.4f, top = 9f;
                    foreach (int s in new[] { -1, 1 })
                    {
                        Cone(f.root, "Gate Tower Roof", f.World(new Vector3(s * (G / 2 + T / 2), top + 1.1f, 0)), T * 1.4f, 4.2f, 4, sgBlue, 45f);
                        f.Put("Tower Banner", new Vector3(s * (G / 2 + T / 2), top - 3.2f, D / 2 + 0.66f), new Vector3(1.4f, 3.8f, 0.04f), sgBlue, default, false);
                        f.Put("Tower Banner Cross", new Vector3(s * (G / 2 + T / 2), top - 2.8f, D / 2 + 0.69f), new Vector3(0.2f, 1.7f, 0.02f), sgGold, default, false);
                        f.Put("Tower Banner Cross Arm", new Vector3(s * (G / 2 + T / 2), top - 2.4f, D / 2 + 0.69f), new Vector3(0.9f, 0.2f, 0.02f), sgGold, default, false);
                    }
                    f.Put("The Royal Arms", new Vector3(0, 6.4f, D / 2 + 0.12f), new Vector3(1.8f, 2.0f, 0.1f), sgBlue, default, false);
                    f.Put("The Royal Arms (cross)", new Vector3(0, 6.5f, D / 2 + 0.18f), new Vector3(0.28f, 1.5f, 0.04f), sgGold, default, false);
                    f.Put("The Royal Arms (cross arm)", new Vector3(0, 6.8f, D / 2 + 0.18f), new Vector3(1.1f, 0.28f, 0.04f), sgGold, default, false);
                    break;
                }
                case "inn":
                {
                    float W = b.w, D = b.d;
                    f.Put("Sign Bracket", new Vector3(W * 0.12f + 1.5f, 3.9f, D / 2 + 0.8f), new Vector3(0.08f, 0.08f, 1.6f), iron, default, false);
                    f.Put("The Gilded Gate (sign)", new Vector3(W * 0.12f + 1.5f, 3.2f, D / 2 + 1.4f), new Vector3(0.08f, 1.0f, 1.1f), sgGold, default, false);
                    for (int k = 0; k < 4; k++) f.Put("Sign Gate Bar", new Vector3(W * 0.12f + 1.45f, 3.2f, D / 2 + 1.0f + k * 0.27f), new Vector3(0.04f, 0.8f, 0.05f), sgOakDark, default, false);
                    foreach (int s in new[] { -1, 1 }) Lantern(f, new Vector3(W * 0.12f + s * 1.3f, 2.6f, D / 2 + 0.25f), 6f);
                    foreach (int s in new[] { -1, 1 }) f.Put("Window Box", new Vector3(s * W * 0.32f, 1.1f, D / 2 + 0.2f), new Vector3(1.3f, 0.24f, 0.3f), sgOak, default, false);
                    foreach (int s in new[] { -1, 1 }) f.Put("Window Flowers", new Vector3(s * W * 0.32f, 1.3f, D / 2 + 0.2f), new Vector3(1.2f, 0.16f, 0.24f), flowers, default, false);
                    break;
                }
                case "cottage":
                {
                    if (b.style != "town" && b.style != "stone" && b.style != "noble") break;
                    bool inside = b.home != null && b.home.bedrooms != null && b.home.bedrooms.Length > 0;
                    float W = b.w, D = b.d, H = 4.4f + (!inside && b.storeys > 1 ? (b.storeys - 1) * 3.4f : 0f), dx = W * 0.12f;
                    for (float y = 0.3f, k = 0; y < H - 0.3f; y += 0.45f, k++)   // quoins, long and short by turns
                        foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
                            {
                                bool lng = k % 2 == 0;
                                f.Put("Quoin", new Vector3(sx * (W / 2 + 0.03f), y, sz * (D / 2 - (lng ? 0.3f : 0.18f))), new Vector3(0.07f, 0.4f, lng ? 0.6f : 0.36f), sgStone, default, false);
                                f.Put("Quoin", new Vector3(sx * (W / 2 - (lng ? 0.18f : 0.3f)), y, sz * (D / 2 + 0.03f)), new Vector3(lng ? 0.36f : 0.6f, 0.4f, 0.07f), sgStone, default, false);
                            }
                    foreach (int sz in new[] { -1, 1 }) f.Put("Cornice", new Vector3(0, H - 0.15f, sz * (D / 2 + 0.1f)), new Vector3(W + 0.3f, 0.24f, 0.2f), sgStone, default, false);
                    foreach (int sx in new[] { -1, 1 }) f.Put("Cornice", new Vector3(sx * (W / 2 + 0.1f), H - 0.15f, 0), new Vector3(0.2f, 0.24f, D + 0.3f), sgStone, default, false);
                    // the door-case: pilasters either side, a little pediment over it
                    foreach (int s in new[] { -1, 1 }) f.Put("Door Pilaster", new Vector3(dx + s * 0.95f, 1.5f, D / 2 + 0.08f), new Vector3(0.24f, 3.0f, 0.14f), sgStone, default, false);
                    for (int k = 0; k < 3; k++) f.Put("Door Pediment", new Vector3(dx + (k - 1) * 0.62f, 3.25f + (k == 1 ? 0.18f : 0f), D / 2 + 0.12f), new Vector3(0.72f, 0.18f, 0.24f), sgStone, new Vector3(0, 0, (1 - k) * -16f), false);
                    // window boxes under the front windows (both sides of the door), blooming
                    foreach (int s in new[] { -1, 1 })
                    {
                        float wx = s < 0 ? -W * 0.3f : W * 0.3f + 0.4f;
                        if (Mathf.Abs(wx - dx) < 1.4f) continue;
                        f.Put("Window Box", new Vector3(wx, 1.15f, D / 2 + 0.18f), new Vector3(1.1f, 0.22f, 0.26f), sgOak, default, false);
                        f.Put("Window Flowers", new Vector3(wx, 1.34f, D / 2 + 0.18f), new Vector3(1.0f, 0.16f, 0.2f), (b.name.Length + s) % 2 == 0 ? flowers : leaves, default, false);
                    }
                    // a sign by the door: the trade, if it has one; a banner on the city's own buildings
                    string tr = b.home != null ? b.home.trade : null;
                    if (tr != null && System.Array.IndexOf(trades, tr) >= 0)
                    {
                        f.Put("Sign Bracket", new Vector3(dx - 1.4f, 3.1f, D / 2 + 0.45f), new Vector3(0.06f, 0.06f, 0.9f), iron, default, false);
                        f.Put("Trade Sign", new Vector3(dx - 1.4f, 2.6f, D / 2 + 0.8f), new Vector3(0.06f, 0.6f, 0.7f), sgBlue, default, false);
                        f.Put("Trade Sign (gilt edge)", new Vector3(dx - 1.43f, 2.6f, D / 2 + 0.8f), new Vector3(0.03f, 0.5f, 0.6f), sgGold, default, false);
                    }
                    if (b.name == "The Guildhall" || b.name == "The Guard Barracks" || b.name == "The Harbourmaster's House" || b.name == "The Royal Stables" || b.style == "noble")
                        foreach (int s in new[] { -1, 1 })
                        {
                            f.Put("Hanging Banner", new Vector3(s * W * 0.32f, H - 1.8f, D / 2 + 0.12f), new Vector3(1.1f, 2.6f, 0.04f), sgBlue, default, false);
                            f.Put("Banner Cross", new Vector3(s * W * 0.32f, H - 1.6f, D / 2 + 0.15f), new Vector3(0.16f, 1.2f, 0.02f), sgGold, default, false);
                            f.Put("Banner Cross Arm", new Vector3(s * W * 0.32f, H - 1.3f, D / 2 + 0.15f), new Vector3(0.6f, 0.16f, 0.02f), sgGold, default, false);
                        }
                    break;
                }
                case "quay":
                {
                    // bollards and lamps along the quay's edge, crates and coiled rope by the warehouses
                    float L = b.d, sideZ = -(b.w / 2 - 0.5f);
                    for (float u = -L / 2 + 3f; u < L / 2 - 2f; u += 6f)
                    {
                        Vector3 bp = f.World(new Vector3(sideZ, 0, u));
                        Column(streets, "Bollard", bp, 0.42f, 0.7f, iron);
                        Column(streets, "Bollard Cap", bp + Vector3.up * 0.7f, 0.54f, 0.12f, iron);
                        if (((int)(u / 6f)) % 3 == 0) LampPost(f.World(new Vector3(b.w / 2 - 1.2f, 0, u + 3f)));
                    }
                    for (int k = 0; k < 6; k++)
                    {
                        Vector3 cp = f.World(new Vector3(b.w / 2 - 2.2f, 0, -L / 2 + 10f + k * 15f));
                        Deco2(streets, "Crate", cp + Vector3.up * 0.4f, new Vector3(0.9f, 0.8f, 0.9f), Quaternion.Euler(0, k * 23, 0), sgOak);
                        Deco2(streets, "Crate", cp + new Vector3(0.6f, 1.15f, 0.2f), new Vector3(0.7f, 0.7f, 0.7f), Quaternion.Euler(0, k * 41, 0), sgOakDark);
                        Column(streets, "Coiled Rope", cp + new Vector3(-1.2f, 0, 0.4f), 0.8f, 0.25f, Matte("Rope", new Color(0.66f, 0.55f, 0.36f)));
                    }
                    break;
                }
            }
        }
    }

    // ---------------- the Market Hall: a Roman market basilica, open arcades, a blue roof, the stalls inside ----------------
    static void MarketHall(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer, List<LuminarUsePoint> points)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w + 1f, b.d + 1f, terrain, wallLayer, 0.15f);
        float W = b.w, D = b.d, H = 6.2f;
        f.Put("Market Floor", new Vector3(0, 0.02f, 0), new Vector3(W, 0.06f, D), sgPave, default, false);
        int nx = Mathf.Max(3, Mathf.RoundToInt(W / 3.6f)), nz = Mathf.Max(2, Mathf.RoundToInt(D / 3.6f));
        for (int i = 0; i <= nx; i++) foreach (int s in new[] { -1, 1 }) RomanColumn(f.root, f.World(new Vector3(-W / 2 + i * W / nx, 0, s * D / 2)), H, 0.6f, sgStone, sgStoneDark);
        for (int j = 1; j < nz; j++) foreach (int s in new[] { -1, 1 }) RomanColumn(f.root, f.World(new Vector3(s * W / 2, 0, -D / 2 + j * D / nz)), H, 0.6f, sgStone, sgStoneDark);
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Architrave", new Vector3(0, H + 0.3f, s * D / 2), new Vector3(W + 0.8f, 0.6f, 0.8f), sgStone, default, false);
            f.Put("Architrave", new Vector3(s * W / 2, H + 0.3f, 0), new Vector3(0.8f, 0.6f, D + 0.8f), sgStone, default, false);
            f.Put("Frieze (blue)", new Vector3(0, H + 0.3f, s * (D / 2 + 0.41f)), new Vector3(W + 0.8f, 0.3f, 0.02f), sgBlue, default, false);
        }
        f.Put("Ceiling", new Vector3(0, H + 0.62f, 0), new Vector3(W + 0.6f, 0.1f, D + 0.6f), sgOak, default, false);
        Roof(f, H + 0.6f, D * 0.32f, W + 1.0f, D + 1.0f, 0.6f, sgBlue, false);
        Gable(f, "Gables", H + 0.6f, W + 1.0f, D * 0.32f, D + 1.0f, sgStone, false);
        // the stalls inside, a long counter down each side, wares on them
        Material[] wares = { Matte("Wool Bales", new Color(0.88f, 0.85f, 0.76f)), Matte("Iron Wares", new Color(0.36f, 0.36f, 0.38f)), Matte("Herring Baskets", new Color(0.62f, 0.66f, 0.70f)),
                             Matte("Dates and Spice", new Color(0.62f, 0.34f, 0.16f)), Matte("Crystal and Glass", new Color(0.72f, 0.86f, 0.96f)), sgFlower };
        for (int k = 0; k < 6; k++)
        {
            float x = -W / 2 + 2.2f + k * (W - 4.4f) / 5f, z = (k % 2 == 0 ? -1 : 1) * (D / 2 - 2.0f);
            f.Put("Stall Counter", new Vector3(x, 0.5f, z), new Vector3(2.0f, 1.0f, 0.9f), sgOak);
            f.Put("Wares", new Vector3(x, 1.12f, z), new Vector3(1.7f, 0.24f, 0.7f), wares[k], default, false);
            f.Put("Stall Awning", new Vector3(x, 2.6f, z + (z < 0 ? 0.2f : -0.2f)), new Vector3(2.2f, 0.06f, 1.4f), k % 2 == 0 ? sgBlue : Matte("Awning White", new Color(0.94f, 0.92f, 0.86f)), new Vector3(z < 0 ? 10f : -10f, 0, 0), false);
        }
        if (!string.IsNullOrEmpty(b.resident))
            points.Add(Person(f.root, new VFolk { name = b.resident, look = "peasant", lines = b.lines }, f.World(new Vector3(0, 0.05f, 0)), f.root.eulerAngles.y, false));
        var place = f.root.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 10f;
    }

    // ---------------- a harbour warehouse or the Customs House: stone, a crane beam, great doors ----------------
    static void Warehouse(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer, List<LuminarUsePoint> points)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d + 2f, terrain, wallLayer);
        float W = b.w, D = b.d, H = 6.4f, t = 0.5f;
        bool customs = b.name.Contains("Customs");
        f.Put("Plinth", new Vector3(0, -0.15f, 0), new Vector3(W + 0.3f, 0.5f, D + 0.3f), sgStoneDark);
        f.Put("Wall Back", new Vector3(0, H / 2, -D / 2 + t / 2), new Vector3(W, H, t), sgStone, default, true, true);
        foreach (int s in new[] { -1, 1 }) f.Put("Wall End", new Vector3(s * (W / 2 - t / 2), H / 2, 0), new Vector3(t, H, D), sgStone, default, true, true);
        float doorW = customs ? 2.0f : 3.6f, doorH = customs ? 3.0f : 4.2f;
        foreach (int s in new[] { -1, 1 }) f.Put("Wall Front", new Vector3(s * (doorW / 2 + (W - doorW) / 4), H / 2, D / 2 - t / 2), new Vector3((W - doorW) / 2, H, t), sgStone, default, true, true);
        f.Put("Over the Door", new Vector3(0, (doorH + H) / 2, D / 2 - t / 2), new Vector3(doorW, H - doorH, t), sgStone, default, true, true);
        f.Put("Door (shut)", new Vector3(0, doorH / 2, D / 2 - t / 2), new Vector3(doorW, doorH, t * 0.6f), sgBlue, default, true, true);
        f.Put("Door Arch", new Vector3(0, doorH + 0.2f, D / 2 + 0.05f), new Vector3(doorW + 0.6f, 0.4f, 0.16f), sgStoneDark, default, false);
        for (int i = -2; i <= 2; i++) if (i != 0) Window(f, new Vector3(i * W / 5.5f, H - 1.6f, D / 2), 0f, false, false);
        Roof(f, H, D * 0.36f, W, D, 0.5f, sgBlue, false);
        Gable(f, "Gables", H, W, D * 0.36f, D, sgStone, false);
        if (!customs)
        {
            f.Put("Crane Beam", new Vector3(0, H + 0.4f, D / 2 + 0.9f), new Vector3(0.3f, 0.3f, 2.0f), sgOakDark, default, false);
            f.Put("Crane Rope", new Vector3(0, H - 1.2f, D / 2 + 1.7f), new Vector3(0.04f, 3.0f, 0.04f), Matte("Rope", new Color(0.66f, 0.55f, 0.36f)), default, false);
            f.Put("Crane Hook Bale", new Vector3(0, H - 2.9f, D / 2 + 1.7f), new Vector3(0.7f, 0.5f, 0.6f), Matte("Wool Bales", new Color(0.88f, 0.85f, 0.76f)), default, false);
            for (int k = 0; k < 5; k++) f.Put("Crate", new Vector3(-W / 2 + 1.0f + k * 0.95f, 0.4f + (k % 2) * 0.0f, D / 2 + 1.0f), new Vector3(0.85f, 0.8f, 0.85f), k % 2 == 0 ? sgOak : sgOakDark, new Vector3(0, k * 13, 0), true);
        }
        else
        {
            f.Put("The Royal Arms", new Vector3(0, H - 1.0f, D / 2 + 0.06f), new Vector3(1.4f, 1.6f, 0.08f), sgBlue, default, false);
            f.Put("The Royal Arms (cross)", new Vector3(0, H - 0.95f, D / 2 + 0.11f), new Vector3(0.22f, 1.2f, 0.03f), sgGold, default, false);
            f.Put("The Royal Arms (cross arm)", new Vector3(0, H - 0.7f, D / 2 + 0.11f), new Vector3(0.9f, 0.22f, 0.03f), sgGold, default, false);
            f.Put("Customs Table", new Vector3(1.8f, 0.45f, D / 2 + 1.4f), new Vector3(1.8f, 0.9f, 0.8f), sgOak);
            f.Put("Ledger", new Vector3(1.8f, 0.93f, D / 2 + 1.4f), new Vector3(0.5f, 0.06f, 0.36f), vBook);
            f.Put("Scales", new Vector3(2.4f, 1.05f, D / 2 + 1.4f), new Vector3(0.5f, 0.3f, 0.1f), sgBronze, default, false);
        }
        if (!string.IsNullOrEmpty(b.resident))
            points.Add(Person(f.root, new VFolk { name = b.resident, look = "peasant", lines = b.lines }, f.World(new Vector3(1.8f, 0.05f, D / 2 + 2.3f)), f.root.eulerAngles.y + 180f, false));
        var place = f.root.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 8f;
    }
}
