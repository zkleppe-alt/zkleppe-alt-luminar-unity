using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

// Menu 6, the villages after Hearthvale (Tools/world/villages/vkit.py and each village's own .py): the pieces a town
// needs that a farming village doesn't. Simple art for now (Zak, Dec 2026: "mock up the others, keep the art simple and
// when done, do the art"): every piece is the right size, in the right place, and walkable; the detail comes later.
//   keep      a square stone keep of `storeys`, battlements and corner turrets, the town's flag on top
//   gate      a gatehouse: twin towers and the arch between, standing in the town wall (small: an arch only; water: over a beck)
//   forge     the smithy: stone walls, an open front on posts, the hearth and its glow, the anvil, a tall chimney
//   smelter   a tapering stone furnace with its glowing mouth and the bellows-house, the wheel in the water beside it
//   mine      an adit cut into the hill: timbered mouth, dark inside, rails running in (sealed: a bent iron grate)
//   headframe two legs and two stays, the sheave wheel turning, the cage over the shaft, the winch-house
//   shed      an open roof on posts over the picking tables, ore bins
//   slag      a heap of slag or spoil; cart, anvil, brazier, rack, barrels: the small things
//   walls     (layout "walls") a stone curtain wall stepping with the ground, crenellated, round towers at its corners
//   rails     (layout "rails") sleepers and two iron rails following the ground
public static partial class LuminarSceneBuilder
{
    [Serializable] class VWall { public float[] points; public int[] towers; public float height; public bool inner; public float[] tops; }
    [Serializable] class VChapel { public int index; public string general; public string[] door, lines; }

    static VillageLayout layNow;
    static string ChapelFlag => layNow != null && layNow.chapel != null && !string.IsNullOrEmpty(layNow.chapel.general) ? $"chapel:{layNow.chapel.index}" : "chapel:0";

    static Material tStone, tStoneDark, tSlate, tSlag, tGlow, tRust, tDark, tOre;
    static void TownMaterials()
    {
        tStone = Matte("Town Stone", new Color(0.56f, 0.56f, 0.58f));
        tStoneDark = Matte("Town Stone Dark", new Color(0.40f, 0.40f, 0.43f));
        tSlate = Matte("Town Slate", new Color(0.27f, 0.29f, 0.33f));
        tSlag = Matte("Town Slag", new Color(0.17f, 0.16f, 0.17f));
        tRust = Matte("Town Rust", new Color(0.48f, 0.29f, 0.18f));
        tDark = Matte("Town Darkness", new Color(0.02f, 0.02f, 0.025f));
        tOre = Matte("Town Ore", new Color(0.42f, 0.33f, 0.28f));
        tGlow = Glow("Town Forge Glow", new Color(1f, 0.55f, 0.2f), 5f);
    }

    static void Cone(Transform parent, string name, Vector3 at, float diameter, float height, Material m, int sides = 8)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = at;
        go.transform.localScale = new Vector3(diameter, height, diameter);
        go.AddComponent<MeshFilter>().sharedMesh = ConeMesh(sides);
        go.AddComponent<MeshRenderer>().sharedMaterial = m;
        go.isStatic = true;
    }

    // A round tower: a solid drum (box collider), its crenels, a conical roof or a brazier
    static void RoundTower(Transform parent, string name, Vector3 at, float d, float h, bool roof)
    {
        Column(parent, name, at, d, h, tStone);
        var col = Solid(name + " Body", parent, at + Vector3.up * h / 2, new Vector3(d * 0.86f, h, d * 0.86f), Quaternion.identity, tStone);
        Object.DestroyImmediate(col.GetComponent<Renderer>()); Object.DestroyImmediate(col.GetComponent<MeshFilter>());
        Column(parent, name + " Batter", at + Vector3.down * 0.5f, d * 1.15f, 2.0f, tStoneDark);
        for (int k = 0; k < 10; k++)
        {
            Quaternion q = Quaternion.Euler(0, k * 36, 0);
            GameObject m = Solid("Merlon", parent, at + Vector3.up * (h + 0.45f) + q * new Vector3(0, 0, d / 2 - 0.25f), new Vector3(0.7f, 0.9f, 0.45f), q, tStone);
            Object.DestroyImmediate(m.GetComponent<Collider>());
        }
        if (roof) Cone(parent, name + " Roof", at + Vector3.up * (h + 0.2f), d * 1.15f, d * 1.1f, tSlate, 10);
    }

    // ---------- the keep ----------
    // Three storeys you can go into (Zak, Dec 2026: Ironhold's missing people): the great hall on the ground floor (the
    // Warden at the high table, Sir Joshua by the hearth, the Armorer among his racks), the barracks above (bunks, Sir
    // Brannoc on the lumpy third one), the armoury store above that, and a ladder through a hatch to the roof, where
    // the watch captain looks out over the valley behind a parapet you can't fall off. Stone stairs between the floors.
    // Ironhold Keep's war table (Zak: Lumenfyre in place of Vanquish, and a plainer board than Stormgate's): an old oak board
    // with the five rings and twelve spokes cut in with a knife, two little castles of grey stone at its gates, and the
    // pieces whittled from spear-shafts, dark and pale, standing where a game begins. Sit down and play the keep's captains.
    static void WarTable(Frame f, Vector3 top, Vector3 stand, List<LuminarUsePoint> points)
    {
        Material oak = Matte("War Table Oak", new Color(0.50f, 0.36f, 0.21f)), cut = Matte("War Table Cut", new Color(0.24f, 0.16f, 0.08f)),
                 pale = Matte("War Piece Pale", new Color(0.86f, 0.78f, 0.62f)), dark = Matte("War Piece Dark", new Color(0.22f, 0.13f, 0.07f)), stone = Matte("War Castle Stone", new Color(0.55f, 0.55f, 0.53f));
        var board = new GameObject("War Table Board").transform; board.SetParent(f.root, false); board.localPosition = top;
        GameObject Disc(string n, float r, float h, float y, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder); go.name = n; Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(board, false); go.transform.localPosition = new Vector3(0, y, 0); go.transform.localScale = new Vector3(r * 2, h / 2, r * 2);
            go.GetComponent<Renderer>().sharedMaterial = m; return go;
        }
        const float R = 0.62f, r0 = 0.12f;
        Disc("Board", R, 0.04f, 0.02f, oak);
        float step = (R - 0.06f - r0) / (Lumenfyre.RINGS - 1);
        for (int k = Lumenfyre.RINGS - 1; k >= 0; k--)   // each ring a knife-cut groove: a dark band, the oak again just inside it
        {
            float rr = r0 + k * step;
            float ly = 0.041f + (Lumenfyre.RINGS - 1 - k) * 0.0016f;   // each smaller disc a hair above the last
            Disc("Ring Cut", rr + 0.006f, 0.002f, ly, cut);
            Disc("Ring Oak", rr - 0.006f, 0.002f, ly + 0.0008f, oak);
        }
        for (int sp = 0; sp < Lumenfyre.SP; sp++)   // the spokes
        {
            float a = sp * 360f / Lumenfyre.SP; var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = "Spoke Cut"; Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(board, false); go.transform.localRotation = Quaternion.Euler(0, a, 0);
            go.transform.localPosition = Quaternion.Euler(0, a, 0) * new Vector3(0, 0.0495f, (r0 + R - 0.06f) / 2f); go.transform.localScale = new Vector3(0.008f, 0.002f, R - 0.06f - r0);
            go.GetComponent<Renderer>().sharedMaterial = cut;
        }
        Vector3 Node(int ring, int p) { float rr = r0 + (ring - 1) * step, a = p * Mathf.PI * 2f / Lumenfyre.SP; return new Vector3(Mathf.Sin(a) * rr, 0.05f, Mathf.Cos(a) * rr); }
        foreach (int o in new[] { 0, 1 })
        {
            var castle = GameObject.CreatePrimitive(PrimitiveType.Cube); castle.name = o == 0 ? "North Castle" : "South Castle"; Object.DestroyImmediate(castle.GetComponent<Collider>());
            castle.transform.SetParent(board, false); castle.transform.localPosition = Node(Lumenfyre.RINGS, o * 6) * 1.06f + new Vector3(0, 0.05f, 0); castle.transform.localScale = new Vector3(0.07f, 0.08f, 0.07f);
            castle.GetComponent<Renderer>().sharedMaterial = stone;
            // the seven pieces where a game begins (the rules' own roster)
            var rost = new[] { (4, 0, 0.055f), (4, -1, 0.04f), (4, 1, 0.04f), (5, -1, 0.045f), (5, 1, 0.05f), (5, -2, 0.035f), (5, 2, 0.035f) };
            foreach (var (ring, off, h) in rost)
            {
                var pc = GameObject.CreatePrimitive(PrimitiveType.Cylinder); pc.name = "Piece"; Object.DestroyImmediate(pc.GetComponent<Collider>());
                pc.transform.SetParent(board, false); pc.transform.localPosition = Node(ring, o * 6 + off) + new Vector3(0, h / 2f, 0); pc.transform.localScale = new Vector3(0.035f, h / 2f, 0.035f);
                pc.GetComponent<Renderer>().sharedMaterial = o == 0 ? dark : pale;
            }
        }
        var use = new GameObject("War Table").transform; use.SetParent(f.root, false); use.localPosition = stand;
        var p = use.gameObject.AddComponent<LuminarUsePoint>();
        p.action = LuminarUsePoint.ActionKind.Talk; p.label = "the war table"; p.speaker = "The war table"; p.verb = "Play at"; p.reach = 2.4f;
        p.lines = new[] { "An old oak board for Lumenfyre, the rings cut in with a knife." };
        var g = use.gameObject.AddComponent<LuminarInnGames>(); g.warTable = true; g.village = villageNow; g.inn = "Ironhold Keep"; g.who = "The war table";
        p.games = g;
        points.Add(p);
    }

    static void Keep(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer, List<LuminarUsePoint> points)
    {
        b.w = Mathf.Max(b.w, 12.8f); b.d = Mathf.Max(b.d, 9.6f);   // room for its stairs and its tables (Shadowmere's Watch Tower was 4.8 m square, with nowhere to set foot in it)
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.2f);
        int storeys = Mathf.Max(3, b.storeys);
        const float S = 5.0f, t = 1.0f, slab = 0.3f, doorW = 2.2f, doorH = 3.4f;
        float W = b.w, D = b.d, H = storeys * S;
        float xL = -W / 2 + t, xR = W / 2 - t, zB = -D / 2 + t, zF = D / 2 - t, wi = xR - xL, di = zF - zB;
        f.innerPane = t + 0.02f;
        // the walls (the front with the door in it)
        foreach (int sx in new[] { -1, 1 }) f.Put("Keep Wall Side", new Vector3(sx * (W / 2 - t / 2), H / 2, 0), new Vector3(t, H, D), tStone, default, true, true);
        f.Put("Keep Wall Back", new Vector3(0, H / 2, -D / 2 + t / 2), new Vector3(W - 2 * t, H, t), tStone, default, true, true);
        float side = (W - 2 * t - doorW) / 2;
        foreach (int sx in new[] { -1, 1 }) f.Put("Keep Wall Front", new Vector3(sx * (doorW / 2 + side / 2), H / 2, D / 2 - t / 2), new Vector3(side, H, t), tStone, default, true, true);
        f.Put("Keep Wall Over Door", new Vector3(0, (doorH + H) / 2, D / 2 - t / 2), new Vector3(doorW, H - doorH, t), tStone, default, true, true);
        SwingDoor(f, new Vector3(0, 0, D / 2 - t / 2), doorW, doorH, t);
        // outside: the plinth as a skirt, buttresses, string courses, battlements, turrets, the flag
        f.Put("Plinth", new Vector3(0, 0.6f, -(D / 2 + 0.25f)), new Vector3(W + 1.0f, 1.6f, 0.5f), tStoneDark);
        foreach (int sx in new[] { -1, 1 }) { float wide = (W + 1.0f - doorW) / 2; f.Put("Plinth", new Vector3(sx * (doorW + wide) / 2, 0.6f, D / 2 + 0.25f), new Vector3(wide, 1.6f, 0.5f), tStoneDark); }   // open at the door
        f.Put("Door Sill", new Vector3(0, -0.15f, D / 2 + 0.3f), new Vector3(doorW, 0.3f, 0.7f), tStoneDark);
        foreach (int sx in new[] { -1, 1 }) f.Put("Plinth", new Vector3(sx * (W / 2 + 0.25f), 0.6f, 0), new Vector3(0.5f, 1.6f, D), tStoneDark);
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
                f.Put("Buttress", new Vector3(sx * (W / 2 + 0.2f), H / 2, sz * (D / 2 + 0.2f)), new Vector3(1.4f, H, 1.4f), tStone);
        for (int k = 1; k < storeys; k++)
        {
            foreach (int sz in new[] { -1, 1 }) f.Put("String Course", new Vector3(0, k * S, sz * (D / 2 + 0.08f)), new Vector3(W + 0.3f, 0.3f, 0.16f), tStoneDark, default, false);
            foreach (int sx in new[] { -1, 1 }) f.Put("String Course", new Vector3(sx * (W / 2 + 0.08f), k * S, 0), new Vector3(0.16f, 0.3f, D), tStoneDark, default, false);
        }
        // the roof: a walkable lead roof, a hatch, a parapet all round with merlons (all solid: nobody walks off it)
        float hx0 = xR - 1.3f, hx1 = xR, hz0 = zB, hz1 = zB + 1.1f;
        f.Put("Roof", new Vector3((xL + hx0) / 2, H - slab / 2, 0), new Vector3(hx0 - xL, slab, di), tSlate, default, true, true);
        f.Put("Roof", new Vector3((hx0 + hx1) / 2, H - slab / 2, (hz1 + zF) / 2), new Vector3(hx1 - hx0, slab, zF - hz1), tSlate, default, true, true);
        f.Put("Hatch Rim", new Vector3((hx0 + hx1) / 2, H + 0.05f, hz1 + 0.05f), new Vector3(hx1 - hx0, 0.1f, 0.1f), vLogDark, default, false);
        foreach (int sz in new[] { -1, 1 }) f.Put("Parapet", new Vector3(0, H + 0.5f, sz * (D / 2 - 0.3f)), new Vector3(W, 1.0f, 0.6f), tStone, default, true, true);
        foreach (int sx in new[] { -1, 1 }) f.Put("Parapet", new Vector3(sx * (W / 2 - 0.3f), H + 0.5f, 0), new Vector3(0.6f, 1.0f, D), tStone, default, true, true);
        for (float x = -W / 2 + 0.5f; x <= W / 2 - 0.4f; x += 1.4f)
            foreach (int sz in new[] { -1, 1 }) f.Put("Merlon", new Vector3(x, H + 1.45f, sz * (D / 2 - 0.3f)), new Vector3(0.8f, 0.9f, 0.6f), tStone, default, true);
        for (float z = -D / 2 + 1.2f; z <= D / 2 - 1.1f; z += 1.4f)
            foreach (int sx in new[] { -1, 1 }) f.Put("Merlon", new Vector3(sx * (W / 2 - 0.3f), H + 1.45f, z), new Vector3(0.6f, 0.9f, 0.8f), tStone, default, true);
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
                RoundTower(f.root, "Turret", f.World(new Vector3(sx * W / 2, H - 2.5f, sz * D / 2)), 2.6f, 4.0f, true);
        f.Put("Flag Staff", new Vector3(0, H + 3.0f, 0), new Vector3(0.14f, 6.0f, 0.14f), vTimber);
        f.Put("Flag Arm", new Vector3(0.8f, H + 5.8f, 0), new Vector3(1.6f, 0.08f, 0.08f), vTimber, default, false);
        ArmsCloth(f.root, new Vector3(0.8f, H + 5.78f, 0), Quaternion.Euler(0, 90f, 0), 1.5f, 2.0f, villageNow, 12f);
        // the door's deep surround (jambs and a lintel), studs, the arms over it; arrow slits low, lit windows high
        foreach (int sx in new[] { -1, 1 }) f.Put("Door Jamb", new Vector3(sx * (doorW / 2 + 0.35f), 2.2f, D / 2 + 0.35f), new Vector3(0.7f, 4.4f, 0.7f), tStoneDark);
        f.Put("Door Lintel", new Vector3(0, doorH + 0.5f, D / 2 + 0.35f), new Vector3(doorW + 1.4f, 1.0f, 0.7f), tStoneDark);
        ArmsCloth(f.root, new Vector3(0, 6.3f, D / 2 + 0.05f), Quaternion.identity, 1.4f, 1.8f, villageNow, 0f);
        for (int k = 0; k < storeys; k++)
            for (int j = -1; j <= 1; j++)
            {
                if (k == 0 && j == 0) continue;
                f.Put(k == 0 ? "Arrow Slit" : "Window", new Vector3(j * W * 0.3f, 2.6f + k * S, D / 2 + 0.02f), k == 0 ? new Vector3(0.25f, 1.5f, 0.05f) : new Vector3(0.9f, 1.6f, 0.05f), k == 0 ? vGlass : vLampLit, default, false);
                foreach (int sx in new[] { -1, 1 })
                    f.Put(k == 0 ? "Arrow Slit" : "Window", new Vector3(sx * (W / 2 + 0.02f), 2.6f + k * S, j * D * 0.3f), k == 0 ? new Vector3(0.05f, 1.5f, 0.25f) : new Vector3(0.05f, 1.6f, 0.9f), k == 0 ? vGlass : vLampLit, default, false);
            }
        f.Put("Steps", new Vector3(0, -0.05f, D / 2 + 1.6f), new Vector3(4.4f, 0.3f, 2.0f), tStoneDark);
        Lantern(f, new Vector3(-2.2f, 3.2f, D / 2 + 0.9f)); Lantern(f, new Vector3(2.2f, 3.2f, D / 2 + 0.9f));

        // ---- inside ----
        f.Put("Hall Floor", new Vector3(0, -0.05f, 0), new Vector3(wi, 0.12f, di), tStoneDark, default, true, true);
        const int steps = 25; const float rise = S / steps, tread = 0.28f, stW = 1.3f;
        float run = (steps - 2) * tread; const float land = 1.1f;   // each stair starts from a little landing two steps up, reached from the room: against the wall there was no room to set foot on the first step
        // stair A, ground to the barracks: up the back wall, right to left; its well in the floor above
        float aX0 = xR - land, aZ = zB + stW / 2;
        f.Put("Stair", new Vector3(xR - land / 2, rise / 2, aZ + stW / 2 + 0.17f), new Vector3(land, rise, 0.36f), tStoneDark, default, true, true); f.Put("Stair", new Vector3(xR - land / 2, rise, aZ), new Vector3(land, rise * 2, stW), tStoneDark, default, true, true);
        for (int i = 2; i < steps; i++) { float top = (i + 1) * rise; f.Put("Stair", new Vector3(aX0 - (i - 1.5f) * tread, top / 2, aZ), new Vector3(tread + 0.02f, top, stW), tStoneDark, default, true, true); }
        float aX1 = aX0 - run;   // its top end (about x = 0.7)
        // stair B, barracks to the store: up the left wall, front to back; its well in the floor above
        float bX = xL + stW / 2, bZ0 = zF - land, bt = D < 11f ? 0.24f : tread;
        f.Put("Stair", new Vector3(bX + stW / 2 + 0.17f, S + rise / 2, zF - land / 2), new Vector3(0.36f, rise, land), tStoneDark, default, true, true); f.Put("Stair", new Vector3(bX, S + rise, zF - land / 2), new Vector3(stW, rise * 2, land), tStoneDark, default, true, true);
        for (int i = 2; i < steps; i++) { float top = (i + 1) * rise; f.Put("Stair", new Vector3(bX, S + top / 2, bZ0 - (i - 1.5f) * bt), new Vector3(stW, top, bt + 0.02f), tStoneDark, default, true, true); }
        float bZ1 = bZ0 - (steps - 2) * bt;
        // the floors: the barracks (a well over stair A), the store (a well over stair B)
        float wellA0 = aX1 + 0.05f;   // the floor meets the top step
        f.Put("Barracks Floor", new Vector3((xL + wellA0) / 2, S - slab / 2, 0), new Vector3(wellA0 - xL, slab, di), vFloorboard, default, true, true);
        f.Put("Barracks Floor", new Vector3((wellA0 + xR) / 2, S - slab / 2, (zB + stW + 0.1f + zF) / 2), new Vector3(xR - wellA0, slab, zF - zB - stW - 0.1f), vFloorboard, default, true, true);
        f.Put("Stairwell Rail", new Vector3((wellA0 + xR) / 2, S + 0.5f, zB + stW + 0.15f), new Vector3(xR - wellA0 - 0.2f, 1.0f, 0.1f), vLogDark);
        float wellB1 = bZ1 + 0.05f;
        f.Put("Store Floor", new Vector3((xL + stW + 0.1f + xR) / 2, 2 * S - slab / 2, 0), new Vector3(xR - xL - stW - 0.1f, slab, di), vFloorboard, default, true, true);
        f.Put("Store Floor", new Vector3(xL + (stW + 0.1f) / 2, 2 * S - slab / 2, (zB + wellB1) / 2), new Vector3(stW + 0.1f, slab, wellB1 - zB), vFloorboard, default, true, true);
        f.Put("Stairwell Rail", new Vector3(xL + stW + 0.15f, 2 * S + 0.5f, (wellB1 + zF) / 2), new Vector3(0.1f, 1.0f, zF - wellB1 - 0.2f), vLogDark);
        f.Put("Store Ceiling", new Vector3(0, H - slab - 0.06f, 0), new Vector3(wi, 0.04f, di), vCeiling, default, false);
        // the ladder to the roof hatch (back right corner of the store)
        var ladder = f.Put("Roof Ladder", new Vector3((hx0 + hx1) / 2, 2 * S + S / 2, zB + 0.08f), new Vector3(0.8f, S, 0.12f), vLogDark, default, true, true);
        ladder.AddComponent<LuminarClimbable>().ladder = true;
        for (float y = 2 * S + 0.3f; y < H; y += 0.35f) f.Put("Rung", new Vector3((hx0 + hx1) / 2, y, zB + 0.2f), new Vector3(0.8f, 0.05f, 0.05f), vTimber, default, false);

        // the great hall: the high table on its dais at the left, the hearth on the right wall, the Armorer's racks by the door
        f.Put("Dais", new Vector3(xL + 1.4f, 0.15f, 0.4f), new Vector3(2.8f, 0.3f, 6.0f), tStoneDark);
        f.Put("High Table", new Vector3(xL + 1.9f, 1.1f, 0.4f), new Vector3(0.9f, 0.1f, 3.6f), vTimber);
        foreach (int sz in new[] { -1, 1 }) f.Put("High Table Trestle", new Vector3(xL + 1.9f, 0.7f, 0.4f + sz * 1.4f), new Vector3(0.7f, 0.8f, 0.1f), vLogDark, default, false);
        ArmsCloth(f.root, new Vector3(xL + 0.05f, 3.1f, 0.4f), Quaternion.Euler(0, 90f, 0), 1.4f, 2.2f, villageNow, 0f);
        f.Put("Hearth", new Vector3(xR - 0.4f, 1.2f, 2.0f), new Vector3(0.8f, 2.4f, 2.6f), vHearthStone);
        f.Put("Hearth Fire", new Vector3(xR - 0.75f, 0.35f, 2.0f), new Vector3(0.5f, 0.5f, 1.2f), vFire, default, false);
        var fire = new GameObject("Hall Fire").AddComponent<Light>();
        fire.transform.SetParent(f.root, false); fire.transform.localPosition = new Vector3(xR - 1.5f, 1.2f, 2.0f);
        fire.type = LightType.Point; fire.range = 9f; fire.intensity = 2.0f; fire.color = new Color(1f, 0.58f, 0.28f); fire.shadows = LightShadows.None;
        f.Put("Long Table", new Vector3(-0.8f, 0.8f, 0.6f), new Vector3(4.6f, 0.09f, 1.0f), vTimber);
        foreach (int sz in new[] { -1, 1 }) Bench(f, new Vector3(-0.8f, 0, 0.6f + sz * 0.85f), sz > 0 ? 180 : 0, 4.2f);
        for (int k = 0; k < 3; k++)   // the Armorer's racks along the front wall, right of the door, and his counter
        {
            float rx = 2.6f + k * 1.5f;
            f.Put("Armour Rack", new Vector3(rx, 1.0f, zF - 0.3f), new Vector3(1.2f, 2.0f, 0.3f), vLogDark);
            for (int j = 0; j < 3; j++) f.Put("Racked Blade", new Vector3(rx - 0.4f + j * 0.4f, 1.3f, zF - 0.5f), new Vector3(0.06f, 1.4f, 0.04f), vIron, default, false);
        }
        f.Put("Armour Stand", new Vector3(xR - 0.8f, 0.9f, zF - 1.0f), new Vector3(0.6f, 1.8f, 0.4f), vIron);
        f.Put("Counter", new Vector3(4.1f, 0.5f, zF - 1.7f), new Vector3(3.2f, 1.0f, 0.6f), vTimber);
        RoomLight(f, new Vector3(0, S - 1.0f, 0), 12f, 1.1f);
        // the barracks: bunks along the right, a chest at each foot, a table; pegs with cloaks
        for (int k = 0; k < 3; k++)
        {
            float bz = -2.4f + k * 2.4f;
            foreach (float y in new[] { S + 0.45f, S + 1.75f }) f.Put("Bunk", new Vector3(xR - 0.5f, y, bz), new Vector3(0.95f, 0.18f, 2.0f), vTimber);
            foreach (float y in new[] { S + 0.6f, S + 1.9f }) f.Put("Blanket", new Vector3(xR - 0.5f, y, bz), new Vector3(0.9f, 0.12f, 1.8f), vCloth, default, false);
            foreach (int sz in new[] { -1, 1 }) f.Put("Bunk Post", new Vector3(xR - 0.95f, S + 1.1f, bz + sz * 0.95f), new Vector3(0.1f, 2.2f, 0.1f), vLogDark, default, false);
            f.Put("Foot Chest", new Vector3(xR - 1.6f, S + 0.3f, bz), new Vector3(0.5f, 0.6f, 0.9f), vDoor);
        }
        f.Put("Barracks Table", new Vector3(-1.5f, S + 0.8f, 0.8f), new Vector3(1.6f, 0.08f, 1.0f), vTimber);
        RoomLight(f, new Vector3(0, 2 * S - 1.0f, 0), 11f, 0.9f);
        // the store: racks of spears, crates, the map table
        for (int k = 0; k < 4; k++) f.Put("Spear Rack", new Vector3(-3f + k * 2.2f, 2 * S + 1.0f, zF - 0.3f), new Vector3(1.6f, 2.0f, 0.3f), vLogDark);
        foreach (var (x, z) in new[] { (2.5f, -3.5f), (3.5f, -3.5f), (2.5f, -2.5f) }) f.Put("Store Crate", new Vector3(x, 2 * S + 0.45f, z), new Vector3(0.9f, 0.9f, 0.9f), vPlank);
        f.Put("Map Table", new Vector3(0f, 2 * S + 0.85f, 0.4f), new Vector3(2.4f, 0.08f, 1.5f), vTimber);
        WarTable(f, new Vector3(0f, 2 * S + 0.89f, 0.4f), new Vector3(0f, 2 * S, 1.55f), points);   // Lumenfyre on a plain oak board (in place of the browser's Vanquish)
        RoomLight(f, new Vector3(0, H - 1.3f, 0), 11f, 0.9f);

        // the people of the keep (the layout's folk, by where they stand)
        var spots = new Dictionary<string, (Vector3 p, float yaw)>
        {
            ["high table"] = (new Vector3(xL + 1.0f, 0.3f, 0.4f), 90f),
            ["hearth"] = (new Vector3(xR - 1.8f, 0f, 3.4f), 225f),
            ["armoury"] = (new Vector3(4.1f, 0f, zF - 1.0f), 180f),
            ["bunk"] = (new Vector3(xR - 1.8f, S, 3.8f), 270f),
            ["store"] = (new Vector3(0.8f, 2 * S, -1.2f), 0f),
            ["roof"] = (new Vector3(xR - 2.5f, H, zF - 1.6f), 0f),
        };
        if (b.folk != null)
            foreach (VFolk who in b.folk)
            {
                if (!spots.TryGetValue(who.at ?? "hearth", out var sp)) sp = spots["hearth"];
                points.Add(Person(f.root, who, f.World(sp.p), f.root.eulerAngles.y + sp.yaw, false));
            }
        var place = f.root.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 18f;
    }

    // ---------- the walls you can walk (Zak, Dec 2026: "like real keep walls... so soldiers can defend from the walls") ----------
    // Every town wall is a wall-walk: a stone deck along its top, wide enough for two soldiers to pass, a parapet on the
    // outer side with merlons and the gaps between them (crenels) for the archers, stone stairs up the inner face from the
    // streets, and towers whose tops are platforms the walk runs across. Gatehouses are flat-topped at the walk's height,
    // so the walk carries on over every gate. Nothing on the walk is higher than a step (0.3 m), and its slopes are ramps.
    const float WalkT = 3.4f, BaileyT = 2.8f, ParapetH = 1.1f, MerlonH = 0.9f;
    static readonly List<Vector4> walkTops = new List<Vector4>();   // (x, z, top, 0) along every wall: what height the walk is at, where

    static Vector3 WalkSpotNear(Vector3 p)   // the nearest point on a wall-walk (a sentry's post)
    {
        float best = 1e9f; Vector3 at = p;
        foreach (Vector4 s in walkTops) { float d = (s.x - p.x) * (s.x - p.x) + (s.y - p.z) * (s.y - p.z); if (d < best) { best = d; at = new Vector3(s.x, s.z, s.y); } }
        return at;
    }

    static float WalkTopNear(Vector3 p, float fallback)
    {
        float best = 1e9f, top = fallback;
        foreach (Vector4 s in walkTops) { float d = (s.x - p.x) * (s.x - p.x) + (s.y - p.z) * (s.y - p.z); if (d < best) { best = d; top = s.z; } }
        return best < 40f * 40f ? top : fallback;
    }

    // A wall tower: a drum of stone up to the wall-walk, its top a platform the walk crosses, crenellated round its rim
    // except where the walls come in; corner towers have a conical roof on posts over the platform, the others a brazier
    static bool squareTowers;   // Dusthaven's: square towers, a little stone cupola on the corner ones
    static void WallTower(Transform parent, Vector3 baseAt, float top, float d, bool roof, List<float> wallYaws)
    {
        float h = top - baseAt.y;
        if (squareTowers) { SquareTower(parent, baseAt, top, d * 1.05f, roof, wallYaws); return; }
        Column(parent, "Wall Tower", baseAt, d, h, tStone);
        var body = Solid("Wall Tower Body", parent, new Vector3(baseAt.x, baseAt.y + h / 2 - 0.1f, baseAt.z), new Vector3(d * 0.86f, h - 0.2f, d * 0.86f), Quaternion.identity, tStone);
        Object.DestroyImmediate(body.GetComponent<Renderer>()); Object.DestroyImmediate(body.GetComponent<MeshFilter>());
        Column(parent, "Batter", baseAt + Vector3.down * 0.5f, d * 1.15f, 2.0f, tStoneDark);
        // the platform: a flat round deck at the walk's height (its own collider, flush with the walk)
        var deck = Solid("Tower Platform", parent, new Vector3(baseAt.x, top - 0.15f, baseAt.z), new Vector3(d * 0.86f, 0.3f, d * 0.86f), Quaternion.identity, tStoneDark);
        Column(parent, "Platform Rim", new Vector3(baseAt.x, top - 0.02f, baseAt.z), d * 0.98f, 0.04f, tStoneDark);
        for (int k = 0; k < 14; k++)
        {
            float a = k * 360f / 14f;
            bool doorway = false;
            foreach (float wy in wallYaws) if (Mathf.Abs(Mathf.DeltaAngle(a, wy)) < 32f) doorway = true;
            if (doorway) continue;
            Quaternion q = Quaternion.Euler(0, a, 0);
            Solid("Tower Parapet", parent, new Vector3(baseAt.x, top + ParapetH / 2, baseAt.z) + q * new Vector3(0, 0, d / 2 - 0.25f), new Vector3(d * 0.24f, ParapetH, 0.5f), q, tStone);
            if (k % 2 == 0) Solid("Merlon", parent, new Vector3(baseAt.x, top + ParapetH + MerlonH / 2, baseAt.z) + q * new Vector3(0, 0, d / 2 - 0.25f), new Vector3(d * 0.22f, MerlonH, 0.5f), q, tStone);
        }
        if (roof)
        {
            for (int k = 0; k < 4; k++)
            {
                Quaternion q = Quaternion.Euler(0, 45 + k * 90, 0);
                Solid("Roof Post", parent, new Vector3(baseAt.x, top + 1.6f, baseAt.z) + q * new Vector3(0, 0, d / 2 - 0.55f), new Vector3(0.3f, 3.2f, 0.3f), q, vLogDark);
            }
            Cone(parent, "Tower Roof", new Vector3(baseAt.x, top + 3.2f, baseAt.z), d * 1.15f, d * 1.0f, tSlate, 10);
        }
        else
        {
            Vector3 b = new Vector3(baseAt.x, top + 0.25f, baseAt.z);
            Solid("Brazier", parent, b, new Vector3(0.7f, 0.5f, 0.7f), Quaternion.identity, vIron);
            var fire = Solid("Brazier Fire", parent, b + Vector3.up * 0.35f, new Vector3(0.5f, 0.3f, 0.5f), Quaternion.identity, tGlow);
            Object.DestroyImmediate(fire.GetComponent<Collider>());
        }
    }

    static void SquareTower(Transform parent, Vector3 baseAt, float top, float d, bool roof, List<float> wallYaws)
    {
        float h = top - baseAt.y, yaw0 = wallYaws.Count > 0 ? wallYaws[0] : 0f;
        Quaternion r = Quaternion.Euler(0, yaw0, 0);
        Solid("Wall Tower", parent, new Vector3(baseAt.x, baseAt.y + h / 2 - 0.1f, baseAt.z), new Vector3(d, h - 0.2f, d), r, tStone);
        var bat = Solid("Batter", parent, new Vector3(baseAt.x, baseAt.y + 0.5f, baseAt.z), new Vector3(d * 1.12f, 2.0f, d * 1.12f), r, tStoneDark); Object.DestroyImmediate(bat.GetComponent<Collider>());
        Solid("Tower Platform", parent, new Vector3(baseAt.x, top - 0.15f, baseAt.z), new Vector3(d, 0.3f, d), r, tStoneDark);
        Solid("Tower Band", parent, new Vector3(baseAt.x, top - 0.9f, baseAt.z), new Vector3(d + 0.2f, 0.25f, d + 0.2f), r, tStoneDark);
        for (int side = 0; side < 4; side++)
        {
            float a = yaw0 + side * 90f;
            bool doorway = false;
            foreach (float wy in wallYaws) if (Mathf.Abs(Mathf.DeltaAngle(a, wy)) < 40f) doorway = true;
            if (doorway) continue;
            Quaternion q = Quaternion.Euler(0, a, 0);
            Solid("Tower Parapet", parent, new Vector3(baseAt.x, top + ParapetH / 2, baseAt.z) + q * new Vector3(0, 0, d / 2 - 0.25f), new Vector3(d, ParapetH, 0.5f), q, tStone);
            for (float x = -d / 2 + 0.5f; x < d / 2 - 0.2f; x += 1.6f)
                Solid("Merlon", parent, new Vector3(baseAt.x, top + ParapetH + MerlonH / 2, baseAt.z) + q * new Vector3(x, 0, d / 2 - 0.25f), new Vector3(0.8f, MerlonH, 0.5f), q, tStone);
            var slit = Solid("Arrow Slit", parent, new Vector3(baseAt.x, top - 2.6f, baseAt.z) + q * new Vector3(0, 0, d / 2 + 0.02f), new Vector3(0.18f, 1.2f, 0.06f), q, tDark ?? tStoneDark); Object.DestroyImmediate(slit.GetComponent<Collider>());
        }
        if (roof)   // a little stone cupola on four posts over the corner towers, a cross on it
        {
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
                Solid("Cupola Post", parent, new Vector3(baseAt.x, top + 1.3f, baseAt.z) + r * new Vector3(sx * (d / 2 - 1.0f), 0, sz * (d / 2 - 1.0f)), new Vector3(0.45f, 2.6f, 0.45f), r, tStone);
            var slab = Solid("Cupola Base", parent, new Vector3(baseAt.x, top + 2.7f, baseAt.z), new Vector3(d - 1.4f, 0.3f, d - 1.4f), r, tStoneDark); Object.DestroyImmediate(slab.GetComponent<Collider>());
            Dome(parent, "Cupola", new Vector3(baseAt.x, top + 2.85f, baseAt.z), d - 1.8f, (d - 1.8f) * 0.5f, tStone);
            var cu = Solid("Cupola Cross", parent, new Vector3(baseAt.x, top + 2.85f + (d - 1.8f) * 0.5f + 0.5f, baseAt.z), new Vector3(0.12f, 1.0f, 0.12f), r, Matte("Look Gold", new Color(0.85f, 0.68f, 0.30f))); Object.DestroyImmediate(cu.GetComponent<Collider>());
        }
        else
        {
            Vector3 b = new Vector3(baseAt.x, top + 0.25f, baseAt.z);
            Solid("Brazier", parent, b, new Vector3(0.7f, 0.5f, 0.7f), Quaternion.identity, vIron);
            var fire = Solid("Brazier Fire", parent, b + Vector3.up * 0.35f, new Vector3(0.5f, 0.3f, 0.5f), Quaternion.identity, tGlow);
            Object.DestroyImmediate(fire.GetComponent<Collider>());
        }
    }

    // ---------- the gatehouse: flat-topped at the wall-walk, so the walk carries on over the gate ----------
    static void Gatehouse(Transform parent, VBuilding b, Vector3 c, Terrain terrain, float wallH)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w + 6f, b.d, terrain, -1, 0.0f);
        float G = b.w, D = b.d, T = b.small ? 1.6f : 3.4f;
        float top = WalkTopNear(f.root.position, f.floor + wallH) - f.floor;   // the walk's height here, from the floor
        float archY = b.water ? 2.2f : (b.small ? 3.0f : 4.6f);
        archY = Mathf.Min(archY, top - 1.2f);
        float WW = G + 2 * T;
        foreach (int s in new[] { -1, 1 })
            f.Put("Gate Tower", new Vector3(s * (G / 2 + T / 2), top / 2 - 0.5f, 0), new Vector3(T, top + 1f - 0.3f, D + (b.small ? 0 : 1.2f)), tStone, default, true, true);
        foreach (int s in new[] { -1, 1 }) Underpin(f, new Vector3(s * (G / 2 + T / 2), -0.84f, 0), T, D + (b.small ? 0 : 1.2f), terrain, tStone);
        f.Put("Over the Arch", new Vector3(0, (archY + top - 0.3f) / 2, 0), new Vector3(G + 0.2f, top - 0.3f - archY, D), tStone, default, true, true);
        f.Put("Gate Walk", new Vector3(0, top - 0.15f, 0), new Vector3(WW, 0.3f, D + (b.small ? 0 : 1.2f)), tStoneDark, default, true, true);
        f.Put("Arch Ring", new Vector3(0, archY - 0.15f, D / 2 + 0.05f), new Vector3(G + 0.4f, 0.4f, 0.2f), tStoneDark, default, false);
        // the parapets: along the outer face (+z, out of the town) with merlons; a low one on the inner face
        float od = D / 2 + (b.small ? 0 : 0.6f);
        f.Put("Gate Parapet", new Vector3(0, top + ParapetH / 2, od - 0.25f), new Vector3(WW, ParapetH, 0.5f), tStone, default, true, true);
        for (float x = -WW / 2 + 0.5f; x < WW / 2 - 0.3f; x += 2.0f)
            f.Put("Merlon", new Vector3(x, top + ParapetH + MerlonH / 2, od - 0.25f), new Vector3(1.0f, MerlonH, 0.5f), tStone, default, true);
        if (!b.small)
        {
            f.Put("Gate Parapet (inner)", new Vector3(0, top + 0.5f, -od + 0.2f), new Vector3(G, 1.0f, 0.4f), tStone, default, true);
            foreach (int s in new[] { -1, 1 })   // turrets on the outer corners, clear of the walk (Dusthaven's square, domed)
                if (!squareTowers) RoundTower(f.root, "Gate Turret", f.World(new Vector3(s * (WW / 2 + 0.4f), top - 1.5f, od + 0.4f)), 2.4f, 3.6f, true);
                else
                {
                    f.Put("Gate Turret", new Vector3(s * (WW / 2 + 0.4f), top + 0.3f, od + 0.4f), new Vector3(2.4f, 3.6f, 2.4f), tStone);
                    Dome(f.root, "Turret Dome", f.World(new Vector3(s * (WW / 2 + 0.4f), top + 2.1f, od + 0.4f)), 2.2f, 1.1f, tStone);
                }
        }
        if (b.water)
        {
            for (float x = -G / 2 + 0.3f; x < G / 2; x += 0.45f)   // a grille down into the water
                f.Put("Water Grille", new Vector3(x, archY / 2 - 1.2f, 0), new Vector3(0.08f, archY + 2.4f, 0.08f), vIron, default, false);
            return;
        }
        if (!b.small)
        {
            for (float x = -G / 2 + 0.3f; x < G / 2; x += 0.5f)   // the portcullis, raised: its teeth just showing
                f.Put("Portcullis", new Vector3(x, archY + 0.2f, 0), new Vector3(0.1f, 0.6f, 0.1f), vIron, default, false);
            foreach (int s in new[] { -1, 1 })   // the gates, swung open against the passage walls
                f.Put("Gate Leaf", new Vector3(s * (G / 2 - 0.1f), archY / 2 - 0.2f, -D / 2 + G / 4 + 0.2f), new Vector3(0.18f, archY - 0.4f, G / 2), vDoor, default, true);
            ArmsCloth(f.root, new Vector3(0, top - 0.6f, D / 2 + 0.7f), Quaternion.identity, 1.4f, 1.9f, villageNow, 4f);
            Lantern(f, new Vector3(-G / 2 - 0.4f, archY - 0.6f, D / 2 + 0.4f)); Lantern(f, new Vector3(G / 2 + 0.4f, archY - 0.6f, D / 2 + 0.4f));
        }
        Way(f, new Vector3(0, 0, D / 2 - 0.6f), Vector3.forward, G - 0.3f, true); Way(f, new Vector3(0, 0, -D / 2 + 0.6f), Vector3.back, G - 0.3f, true);
        f.Put("Gate Floor", new Vector3(0, -0.05f, 0), new Vector3(G, 0.12f, D), vPaving, default, false);
    }

    // ---------- the curtain wall: its body steps with the ground; its walk, parapet and merlons run smooth along the top ----------
    static void TownWall(Transform parent, VWall w, List<VBuilding> gates, Terrain terrain)
    {
        var root = new GameObject(w.inner ? "Bailey Wall" : "Town Wall").transform;
        root.SetParent(parent, false);
        float H = w.height > 0 ? w.height : 7f, T = w.inner ? BaileyT : WalkT;
        var pts = new List<Vector3>();
        for (int i = 0; i + 1 < w.points.Length; i += 2) pts.Add(Centre(w.points[i], w.points[i + 1]));
        Vector3 mid = Vector3.zero; foreach (Vector3 p in pts) mid += p; mid /= pts.Count;   // the side away from here is "out"
        bool InGate(Vector3 p)
        {
            foreach (VBuilding g in gates)
            {
                Vector3 gc = Centre(g.x, g.z), d = p - gc; d.y = 0;
                Vector3 l = Quaternion.Inverse(Quaternion.Euler(0, g.yaw, 0)) * d;
                if (Mathf.Abs(l.x) < g.w / 2 + (g.small ? 1.6f : 3.4f) - 0.2f && Mathf.Abs(l.z) < g.d / 2 + 2.0f) return true;
            }
            return false;
        }
        // the wall's top: from the layout's tops (heights above the village at each corner), else the ground plus the height
        bool hasTops = w.tops != null && w.tops.Length == pts.Count;
        float Level(int seg, float u) { Vector3 run = pts[Mathf.Min(seg + 1, pts.Count - 1)] - pts[seg]; run.y = 0; float L = run.magnitude; const float flat = 3.6f; return L < flat * 3f ? u : Mathf.Clamp01((u * L - flat) / (L - flat * 2f)); }   // level where it crosses a tower's platform, climbing between
        float TopAt(int seg, float u, float ground) => hasTops
            ? Mathf.Max(villageCentre.y + Mathf.Lerp(w.tops[seg], w.tops[Mathf.Min(seg + 1, pts.Count - 1)], Level(seg, u)), ground + H * 0.6f)
            : ground + H;
        var towerYaws = new Dictionary<int, List<float>>();
        void YawAt(int i, float yaw) { if (!towerYaws.ContainsKey(i)) towerYaws[i] = new List<float>(); towerYaws[i].Add(yaw); }
        float sinceStair = 30f;
        for (int i = 0; i + 1 < pts.Count; i++)
        {
            Vector3 a = pts[i], bb = pts[i + 1], dir = bb - a; dir.y = 0;
            float len = dir.magnitude; dir /= len;
            Quaternion q = Quaternion.LookRotation(dir, Vector3.up);
            YawAt(i, q.eulerAngles.y); YawAt(i + 1, q.eulerAngles.y + 180f);
            Vector3 side = q * Vector3.right;
            float outSign = Vector3.Dot(side, ((a + bb) / 2 - mid).normalized) > 0 ? 1f : -1f;   // +1: the wall's right is outside
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 2.0f));
            float pl = len / n;
            for (int k = 0; k < n; k++)
            {
                Vector3 p = a + dir * ((k + 0.5f) * pl), p0 = a + dir * (k * pl), p1 = a + dir * ((k + 1) * pl);
                if (InGate(p)) continue;
                float g = GroundAt(terrain, p);
                if (g < villageCentre.y - 2.2f && InGate(p + dir * 4f)) continue;   // the river runs under the water gate
                float t0 = TopAt(i, (float)k / n, GroundAt(terrain, p0)), t1 = TopAt(i, (k + 1f) / n, GroundAt(terrain, p1)), top = (t0 + t1) / 2;
                walkTops.Add(new Vector4(p.x, p.z, top, 0));
                float lo = Mathf.Min(g, GroundAt(terrain, p0), GroundAt(terrain, p1)), bodyTop = Mathf.Min(t0, t1) - 0.3f, h = bodyTop - lo + 1.0f;
                Solid("Wall", root, new Vector3(p.x, lo - 1.0f + h / 2, p.z), new Vector3(T, h, pl + 0.05f), q, tStone);
                // the walk: a ramp from one end of the piece to the other, its top surface at the wall's top
                Vector3 w0 = new Vector3(p0.x, t0, p0.z), w1 = new Vector3(p1.x, t1, p1.z);
                Quaternion rq = Quaternion.LookRotation(w1 - w0, Vector3.up); float lift = Mathf.Abs(t1 - t0);
                if (lift > 0.05f) Solid("Wall", root, (w0 + w1) / 2 + Vector3.down * (0.28f + lift * 0.75f), new Vector3(T - 0.02f, lift * 1.5f, (w1 - w0).magnitude + 0.04f), rq, tStone);   // up a slope: the body steps, and this fills the steps, so the wall's sides run straight up under the walk
                Solid("Wall-walk", root, (w0 + w1) / 2 + Vector3.down * 0.15f, new Vector3(T + 0.1f, 0.3f, (w1 - w0).magnitude + 0.06f), rq, tStoneDark);
                // the parapet on the outer edge, merlons on it with crenels between for the archers
                Vector3 po = side * outSign * (T / 2 - 0.25f);
                Solid("Parapet", root, (w0 + w1) / 2 + po + Vector3.up * ParapetH / 2, new Vector3(0.5f, ParapetH, (w1 - w0).magnitude + 0.06f), rq, tStone);
                Solid("Merlon", root, (w0 + w1) / 2 + po + Vector3.up * (ParapetH + MerlonH / 2), new Vector3(0.5f, MerlonH + lift * 0.5f, pl * 0.5f), q, tStone);   // (upright, whatever the slope)
                // stone stairs up the inner face, now and then (never by a gate): you climb along the wall to the walk
                sinceStair += pl;
                float rise = top - g;
                int steps = Mathf.CeilToInt(rise / 0.28f);
                float run = steps * 0.34f;
                if ((!w.inner && sinceStair > 70f || w.inner && len > 60f && sinceStair > 45f) && rise > 1.5f && (len - (k + 1) * pl) > run + 2f && !InGate(p + dir * (run + 4f)))
                {
                    sinceStair = 0f;
                    Vector3 inward = -side * outSign * (T / 2 + 0.8f);
                    for (int st = 0; st < steps; st++)   // climbing toward the far end of this stretch, the top step at the walk
                    {
                        Vector3 sp = p0 + dir * (pl + run - (st + 0.5f) * 0.34f) + inward;
                        float sy = top - st * 0.28f, sg = GroundAt(terrain, sp), sh = sy - sg + 0.6f;
                        Solid("Wall Stair", root, new Vector3(sp.x, sg - 0.6f + sh / 2, sp.z), new Vector3(1.6f, sh, 0.36f), q, tStoneDark);
                    }
                    var post = new GameObject("Stair to the Wall"); post.transform.SetParent(root, false); post.transform.position = p0 + inward;
                }
            }
        }
        if (w.towers != null)
            foreach (int ti in w.towers)
            {
                if (ti < 0 || ti >= pts.Count || InGate(pts[ti])) continue;
                Vector3 p = pts[ti]; float g = GroundAt(terrain, p);
                bool corner = ti == 0 || ti == pts.Count - 1 || ti % 3 == 0;
                float top = TopAt(Mathf.Min(ti, pts.Count - 2), ti == pts.Count - 1 ? 1f : 0f, g);
                WallTower(root, new Vector3(p.x, g - 1.0f, p.z), top, w.inner ? 5.0f : 6.4f, corner, towerYaws.ContainsKey(ti) ? towerYaws[ti] : new List<float>());
            }
    }

    // ---------- rails ----------
    static void Rails(Transform parent, VLane r, Terrain terrain)
    {
        var root = new GameObject("Rails").transform;
        root.SetParent(parent, false);
        var pts = new List<Vector3>();
        for (int i = 0; i + 1 < r.points.Length; i += 2) pts.Add(Centre(r.points[i], r.points[i + 1]));
        for (int i = 0; i + 1 < pts.Count; i++)
        {
            Vector3 a = pts[i], b = pts[i + 1], dir = b - a; dir.y = 0;
            float len = dir.magnitude; dir /= len;
            for (float s = 0.3f; s < len; s += 0.8f)   // sleepers, each on its own ground
            {
                Vector3 p = a + dir * s; p.y = GroundAt(terrain, p);
                GameObject sl = Solid("Sleeper", root, p + Vector3.up * 0.06f, new Vector3(1.6f, 0.12f, 0.24f), Quaternion.LookRotation(dir), vLogDark);
                Object.DestroyImmediate(sl.GetComponent<Collider>());
            }
            const float step = 1.6f;
            for (float s = 0; s < len; s += step)   // the two rails, in short lengths that follow the ground
            {
                float e = Mathf.Min(len, s + step);
                Vector3 p0 = a + dir * s, p1 = a + dir * e; p0.y = GroundAt(terrain, p0) + 0.2f; p1.y = GroundAt(terrain, p1) + 0.2f;
                Quaternion q = Quaternion.LookRotation(p1 - p0, Vector3.up);
                foreach (int side in new[] { -1, 1 })
                {
                    Vector3 off = Quaternion.LookRotation(dir) * new Vector3(side * 0.55f, 0, 0);
                    GameObject rail = Solid("Rail", root, (p0 + p1) / 2 + off, new Vector3(0.08f, 0.1f, (p1 - p0).magnitude + 0.02f), q, vIron);
                    Object.DestroyImmediate(rail.GetComponent<Collider>());
                }
            }
        }
    }

    // ---------- the forge ----------
    static void Forge(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer, List<LuminarUsePoint> points)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.15f);
        float W = b.w, D = b.d, H = 5.2f, t = 0.6f;
        f.Put("Floor", new Vector3(0, -0.05f, 0), new Vector3(W, 0.12f, D), vHearthStone);
        f.Put("Wall Back", new Vector3(0, H / 2, -D / 2 + t / 2), new Vector3(W, H, t), tStone, default, true, true);
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Wall Side", new Vector3(s * (W / 2 - t / 2), H / 2, -D * 0.15f), new Vector3(t, H, D * 0.7f), tStone, default, true, true);
            f.Put("Front Post", new Vector3(s * (W / 2 - 0.3f), H / 2, D / 2 - 0.3f), new Vector3(0.5f, H, 0.5f), vLogDark);
        }
        f.Put("Front Post", new Vector3(0, H / 2, D / 2 - 0.3f), new Vector3(0.5f, H, 0.5f), vLogDark);
        f.Put("Lintel", new Vector3(0, H - 0.25f, D / 2 - 0.3f), new Vector3(W, 0.5f, 0.5f), vLogDark, default, false);
        float rise = D * 0.4f;
        Gable(f, "Gables", H, W, rise, D, tStone, true);
        Roof(f, H, rise, W, D, 0.6f, tSlate, true);
        // the great hearth on the back wall, its chimney up through the roof, the glow
        f.Put("Hearth", new Vector3(0, 0.6f, -D / 2 + 1.6f), new Vector3(3.2f, 1.2f, 2.2f), vHearthStone);
        f.Put("Coals", new Vector3(0, 1.25f, -D / 2 + 1.6f), new Vector3(2.4f, 0.12f, 1.4f), tGlow, default, false);
        f.Put("Hood", new Vector3(0, 3.4f, -D / 2 + 1.3f), new Vector3(3.0f, 1.6f, 1.6f), tStoneDark, default, false);
        f.Put("Chimney", new Vector3(0, (H + rise + 3f) / 2 + 1.5f, -D / 2 + 0.9f), new Vector3(2.0f, H + rise, 1.6f), tStone);
        var glow = new GameObject("Forge Light").AddComponent<Light>();
        glow.transform.SetParent(f.root, false); glow.transform.localPosition = new Vector3(0, 2.0f, -D / 2 + 2.6f);
        glow.type = LightType.Point; glow.range = 11f; glow.intensity = 2.4f; glow.color = new Color(1f, 0.55f, 0.25f); glow.shadows = LightShadows.None;
        // the anvil, the quench trough, the bellows, tools and stock
        Anvil(f, new Vector3(-1.0f, 0, 0.6f), 1f);
        f.Put("Quench Trough", new Vector3(W / 2 - 1.4f, 0.45f, 0.2f), new Vector3(0.9f, 0.9f, 2.0f), vTimber);
        f.Put("Quench Water", new Vector3(W / 2 - 1.4f, 0.88f, 0.2f), new Vector3(0.7f, 0.04f, 1.8f), vWater, default, false);
        f.Put("Bellows", new Vector3(-2.4f, 1.0f, -D / 2 + 1.6f), new Vector3(1.4f, 0.6f, 1.0f), vDoor, new Vector3(0, 0, 12));
        f.Put("Tool Rack", new Vector3(-W / 2 + 0.4f, 2.0f, -0.6f), new Vector3(0.1f, 1.4f, 2.4f), vPlank, default, false);
        for (int k = 0; k < 5; k++) f.Put("Tongs", new Vector3(-W / 2 + 0.5f, 2.0f, -1.4f + k * 0.4f), new Vector3(0.06f, 1.0f, 0.06f), vIron, default, false);
        for (int k = 0; k < 4; k++) f.Put("Bar Stock", new Vector3(W / 2 - 1.0f, 0.15f + k * 0.12f, -D / 2 + 1.5f), new Vector3(1.4f, 0.1f, 0.1f), tRust, new Vector3(0, k * 8, 0), false);
        Barrel(f, new Vector3(W / 2 - 0.8f, 0, D / 2 + 0.6f)); Barrel(f, new Vector3(-W / 2 + 0.8f, 0, D / 2 + 0.8f));
        if (!string.IsNullOrEmpty(b.resident) && b.lines != null && b.lines.Length > 0)   // the Master Smith himself, at his anvil
            points.Add(Person(f.root, new VFolk { name = b.resident, look = "peasant", lines = b.lines }, f.World(new Vector3(-1.0f, 0, -0.3f)), f.root.eulerAngles.y, false));
        var place = f.root.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 12f;
    }

    static void Anvil(Frame f, Vector3 at, float s)
    {
        f.Put("Anvil Block", at + Vector3.up * 0.35f * s, new Vector3(0.6f, 0.7f, 0.6f) * s, vLogDark);
        f.Put("Anvil", at + Vector3.up * 0.82f * s, new Vector3(0.9f, 0.26f, 0.4f) * s, vIron);
        f.Put("Anvil Horn", at + new Vector3(0.6f, 0.85f, 0) * s, new Vector3(0.36f, 0.16f, 0.2f) * s, vIron, new Vector3(0, 0, -8), false);
    }

    // ---------- the smelter ----------
    static void Smelter(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer, List<LuminarUsePoint> points)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.15f);
        float W = b.w * 0.6f;
        for (int k = 0; k < 6; k++)   // a tapering stack
        {
            float s = W * (1f - k * 0.1f);
            f.Put("Furnace", new Vector3(-b.w * 0.15f, 0.9f + k * 1.6f, 0), new Vector3(s, 1.7f, s), k % 2 == 0 ? tStone : tStoneDark);
        }
        f.Put("Furnace Mouth", new Vector3(-b.w * 0.15f, 0.9f, W / 2 + 0.03f), new Vector3(1.2f, 1.0f, 0.06f), tGlow, default, false);
        f.Put("Tap Channel", new Vector3(-b.w * 0.15f, 0.08f, W / 2 + 1.2f), new Vector3(0.5f, 0.1f, 2.0f), tGlow, default, false);
        var glow = new GameObject("Furnace Light").AddComponent<Light>();
        glow.transform.SetParent(f.root, false); glow.transform.localPosition = new Vector3(-b.w * 0.15f, 1.2f, W / 2 + 1.4f);
        glow.type = LightType.Point; glow.range = 9f; glow.intensity = 2f; glow.color = new Color(1f, 0.5f, 0.2f); glow.shadows = LightShadows.None;
        // the bellows-house on the water side, its roof sloping off the furnace
        f.Put("Bellows House", new Vector3(b.w * 0.28f, 1.6f, 0), new Vector3(b.w * 0.4f, 3.2f, b.d * 0.7f), vPlank, default, true, true);
        f.Put("Bellows Roof", new Vector3(b.w * 0.28f, 3.4f, 0), new Vector3(b.w * 0.46f, 0.18f, b.d * 0.8f), tSlate, new Vector3(0, 0, 14));
        f.Put("Ore Heap", new Vector3(-b.w * 0.4f, 0.4f, b.d * 0.4f), new Vector3(1.8f, 0.8f, 1.4f), tOre, new Vector3(0, 25, 0));
        f.Put("Charcoal Heap", new Vector3(b.w * 0.05f, 0.35f, b.d * 0.45f), new Vector3(1.4f, 0.7f, 1.2f), tSlag, new Vector3(0, -15, 0));
        if (b.wheel != null && b.wheel.Length == 2) WaterWheel(f.root, Centre(b.wheel[0], b.wheel[1]), f.World(new Vector3(b.w * 0.28f, 0, 0)), terrain);
        var place = f.root.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 10f;
    }

    // ---------- the mine: an adit into the hill ----------
    static void Mine(Transform parent, VBuilding b, Vector3 c, Terrain terrain, List<LuminarUsePoint> points)
    {
        // stands on the ground in front of the mouth; the hill rises behind it
        Vector3 front = c + Quaternion.Euler(0, b.yaw, 0) * new Vector3(0, 0, b.d / 2);
        front.y = GroundAt(terrain, front);
        var t = new GameObject(b.name).transform;
        t.SetParent(parent, false); t.SetPositionAndRotation(front, Quaternion.Euler(0, b.yaw, 0));
        var f = new Frame { root = t, floor = front.y };
        float G = 3.4f, Hh = 3.6f, L = 9f;
        // the passage running into the hill: dark walls, a floor, a roof (the hill covers it)
        f.Put("Adit Floor", new Vector3(0, -0.05f, -L / 2), new Vector3(G + 1.0f, 0.2f, L), tStoneDark);
        foreach (int s in new[] { -1, 1 }) f.Put("Adit Wall", new Vector3(s * (G / 2 + 0.6f), Hh / 2, -L / 2), new Vector3(1.2f, Hh + 0.4f, L), tStoneDark, default, true, true);
        f.Put("Adit Roof", new Vector3(0, Hh + 0.6f, -L / 2), new Vector3(G + 2.4f, 1.2f, L), tStoneDark, default, true, true);
        f.Put("Darkness", new Vector3(0, Hh / 2, -L + 0.2f), new Vector3(G, Hh, 0.2f), tDark, default, true, true);
        f.Put("Rock Face", new Vector3(0, Hh + 2.0f, -0.6f), new Vector3(G + 6f, 4.5f, 2.0f), tStoneDark, new Vector3(-12, 0, 0));
        // the timbered mouth
        foreach (int s in new[] { -1, 1 }) f.Put("Adit Post", new Vector3(s * (G / 2 + 0.15f), Hh / 2, 0.1f), new Vector3(0.4f, Hh, 0.4f), vLogDark);
        f.Put("Adit Cap", new Vector3(0, Hh + 0.2f, 0.1f), new Vector3(G + 1.2f, 0.45f, 0.5f), vLogDark);
        for (float z = -1.5f; z > -L + 1; z -= 2.2f)
        {
            foreach (int s in new[] { -1, 1 }) f.Put("Set Post", new Vector3(s * (G / 2 - 0.15f), Hh / 2, z), new Vector3(0.25f, Hh, 0.25f), vLogDark, default, false);
            f.Put("Set Cap", new Vector3(0, Hh - 0.15f, z), new Vector3(G, 0.3f, 0.3f), vLogDark, default, false);
        }
        for (float z = 0.5f; z > -L + 0.6f; z -= 0.8f)   // the rails run in
        {
            f.Put("Sleeper", new Vector3(0, 0.07f, z), new Vector3(1.6f, 0.12f, 0.24f), vLogDark, default, false);
            foreach (int s in new[] { -1, 1 }) f.Put("Rail", new Vector3(s * 0.55f, 0.18f, z), new Vector3(0.08f, 0.1f, 0.82f), vIron, default, false);
        }
        var lamp = new GameObject("Lamp Light").AddComponent<Light>();
        lamp.transform.SetParent(t, false); lamp.transform.localPosition = new Vector3(0, 2.6f, -L + 1.4f);
        lamp.type = LightType.Point; lamp.range = 5f; lamp.intensity = 1.2f; lamp.color = new Color(1f, 0.7f, 0.4f); lamp.shadows = LightShadows.None;
        f.Put("Far Lamp", new Vector3(0, 2.6f, -L + 1.2f), new Vector3(0.2f, 0.25f, 0.2f), vLampLit, default, false);
        if (b.@sealed)
        {
            // the grate across the mouth, bent outward at the middle; the board and its words
            for (float x = -G / 2 + 0.2f; x < G / 2; x += 0.32f)
            {
                float bow = Mathf.Max(0, 1f - Mathf.Abs(x) / (G / 2)) * 0.5f;
                f.Put("Grate Bar", new Vector3(x, Hh / 2, 0.15f + bow * 0.5f), new Vector3(0.07f, Hh, 0.07f), vIron, new Vector3(-bow * 10f, 0, 0));
            }
            for (int k = 0; k < 3; k++) f.Put("Grate Rail", new Vector3(0, 0.6f + k * 1.2f, 0.25f + (k == 1 ? 0.25f : 0.1f)), new Vector3(G, 0.08f, 0.08f), vIron, default, false);
            f.Put("Sign Post", new Vector3(G / 2 + 1.4f, 0.9f, 1.4f), new Vector3(0.14f, 1.8f, 0.14f), vTimber);
            f.Put("Sign Board", new Vector3(G / 2 + 1.4f, 1.6f, 1.47f), new Vector3(1.4f, 0.7f, 0.06f), vPlank, default, false);
            var u = new GameObject("The Grate").AddComponent<LuminarUsePoint>();
            u.transform.SetParent(t, false); u.transform.localPosition = new Vector3(0, 0, 1.4f);
            u.action = LuminarUsePoint.ActionKind.Talk; u.label = b.name; u.verb = "Look at"; u.speaker = b.name; u.reach = 2.6f;
            u.lines = b.lines;
            points.Add(u);
            if (b.name == "The Deepcut")   // bent out of its frame at one side: room to squeeze through, and the way down
            {
                var down = new GameObject("Into the Deepcut").AddComponent<LuminarUsePoint>();
                down.transform.SetParent(t, false); down.transform.localPosition = new Vector3(G / 2 - 0.6f, 0, 0.9f);
                down.action = LuminarUsePoint.ActionKind.Enter; down.label = "the Deepcut (squeeze past the bent grate)"; down.scene = "IronholdDeepcut"; down.reach = 1.8f;
                points.Add(down);
                var back = new GameObject("Deepcut Arrival"); back.transform.SetParent(t, false);   // where you come back up
                back.transform.localPosition = new Vector3(0.8f, 0.1f, 3.2f); back.transform.localRotation = Quaternion.identity;
            }
        }
        else
        {
            Lantern(f, new Vector3(G / 2 + 0.3f, Hh - 0.4f, 0.4f));
            f.Put("Ore Cart", new Vector3(0, 0.75f, 1.6f), new Vector3(1.2f, 0.8f, 1.6f), tRust);
            f.Put("Ore", new Vector3(0, 1.2f, 1.6f), new Vector3(1.0f, 0.3f, 1.4f), tOre, default, false);
        }
        var place = t.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 12f;
    }

    // ---------- the headframe over the shaft, and its winch-house ----------
    static void Headframe(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.1f);
        float H = 12f;
        f.Put("Shaft Collar", new Vector3(0, 0.3f, 0), new Vector3(3.6f, 0.6f, 3.6f), vLogDark);
        f.Put("Shaft", new Vector3(0, 0.62f, 0), new Vector3(2.6f, 0.04f, 2.6f), tDark, default, false);
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Leg", new Vector3(s * 1.6f, H / 2, 0), new Vector3(0.4f, H, 0.4f), vLog, new Vector3(0, 0, -s * 4));
            f.Put("Stay", new Vector3(s * 1.4f, H * 0.45f, -3.2f), new Vector3(0.34f, H * 0.95f, 0.34f), vLog, new Vector3(-30, 0, 0), false);
        }
        for (float y = 3f; y < H; y += 3f) f.Put("Brace", new Vector3(0, y, 0), new Vector3(3.4f - y * 0.04f, 0.24f, 0.24f), vLogDark, default, false);
        var wheel = new GameObject("Sheave Wheel").transform;
        wheel.SetParent(f.root, false); wheel.localPosition = new Vector3(0, H + 0.4f, 0); wheel.localRotation = Quaternion.Euler(0, 90, 90);
        var sheave = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.DestroyImmediate(sheave.GetComponent<Collider>());
        sheave.name = "Sheave"; sheave.transform.SetParent(wheel, false); sheave.transform.localScale = new Vector3(2.2f, 0.1f, 2.2f);
        sheave.GetComponent<Renderer>().sharedMaterial = vIron;
        wheel.gameObject.isStatic = false;
        wheel.gameObject.AddComponent<LuminarSpin>().degreesPerSecond = new Vector3(0, 40f, 0);
        f.Put("Rope", new Vector3(0, H / 2 + 0.6f, 0.9f), new Vector3(0.05f, H - 1.2f, 0.05f), vStraw, default, false);
        f.Put("Cage", new Vector3(0, 1.8f, 0), new Vector3(1.6f, 2.2f, 1.6f), vIron, default, false);
        // the winch-house behind
        f.Put("Winch House", new Vector3(0, 1.6f, -b.d / 2 - 1.0f), new Vector3(3.6f, 3.2f, 3.0f), tStone, default, true, true);
        f.Put("Winch Roof", new Vector3(0, 3.35f, -b.d / 2 - 1.0f), new Vector3(4.0f, 0.2f, 3.4f), tSlate, new Vector3(10, 0, 0));
        f.Put("Rope to Wheel", new Vector3(0, H * 0.55f, -b.d / 4 - 0.5f), new Vector3(0.05f, 0.05f, Mathf.Sqrt(H * H + 25f)), vStraw, new Vector3(-62, 0, 0), false);
    }

    // ---------- the sorting shed, slag heaps, and the small things ----------
    static void SortingShed(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.1f);
        float W = b.w, D = b.d;
        for (int i = -1; i <= 1; i++)
            foreach (int s in new[] { -1, 1 })
                f.Put("Shed Post", new Vector3(i * (W / 2 - 0.2f), 1.8f, s * (D / 2 - 0.2f)), new Vector3(0.3f, 3.6f, 0.3f), vLogDark);
        Roof(f, 3.6f, 1.4f, W, D, 0.5f, tSlate, false);
        for (int k = 0; k < 2; k++)
        {
            f.Put("Picking Table", new Vector3((k - 0.5f) * W * 0.45f, 0.45f, 0), new Vector3(W * 0.38f, 0.9f, 1.2f), vPlank);
            f.Put("Ore", new Vector3((k - 0.5f) * W * 0.45f, 0.95f, 0), new Vector3(W * 0.3f, 0.1f, 0.9f), tOre, default, false);
        }
        Material[] bins = { Matte("Ore Copper", new Color(0.30f, 0.52f, 0.42f)), Matte("Ore Iron", new Color(0.56f, 0.26f, 0.18f)), Matte("Ore Galena", new Color(0.46f, 0.47f, 0.50f)) };
        for (int k = 0; k < 3; k++)
        {
            f.Put("Ore Bin", new Vector3(-W / 2 + 1.2f + k * 1.8f, 0.5f, D / 2 + 1.2f), new Vector3(1.5f, 1.0f, 1.2f), vPlank);
            f.Put("Sorted Ore", new Vector3(-W / 2 + 1.2f + k * 1.8f, 1.02f, D / 2 + 1.2f), new Vector3(1.3f, 0.12f, 1.0f), bins[k], default, false);
        }
    }

    static void SlagHeap(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        float g = GroundAt(terrain, c);
        var t = new GameObject(b.name).transform; t.SetParent(parent, false); t.position = new Vector3(c.x, g, c.z);
        Cone(t, "Heap", new Vector3(c.x, g - 0.4f, c.z), Mathf.Max(b.w, b.d), Mathf.Min(b.w, b.d) * 0.45f, b.name.Contains("Spoil") ? tOre : tSlag, 9);
        var col = Solid("Heap Body", t, new Vector3(c.x, g + 0.6f, c.z), new Vector3(b.w * 0.55f, 1.6f, b.d * 0.55f), Quaternion.Euler(0, b.yaw, 0), tSlag);
        Object.DestroyImmediate(col.GetComponent<Renderer>()); Object.DestroyImmediate(col.GetComponent<MeshFilter>());
    }

    static void TownSmall(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, -1, 0.02f);
        switch (b.kind)
        {
            case "anvil":   // the town's monument: the great anvil on its plinth, hammers crossed on the steps
                f.Put("Plinth", new Vector3(0, 0.4f, 0), new Vector3(b.w + 1.2f, 0.8f, b.d + 1.2f), tStone);
                f.Put("Plinth Top", new Vector3(0, 1.0f, 0), new Vector3(b.w, 0.4f, b.d), tStoneDark);
                f.Put("Great Anvil", new Vector3(0, 1.7f, 0), new Vector3(b.w * 0.8f, 1.0f, b.d * 0.5f), vIron);
                f.Put("Great Anvil Horn", new Vector3(b.w * 0.55f, 1.85f, 0), new Vector3(b.w * 0.35f, 0.45f, b.d * 0.3f), vIron, new Vector3(0, 0, -10), false);
                f.Put("Great Anvil Waist", new Vector3(0, 1.3f, 0), new Vector3(b.w * 0.45f, 0.4f, b.d * 0.35f), vIron, default, false);
                foreach (int s in new[] { -1, 1 }) f.Put("Hammer", new Vector3(s * 0.4f, 0.86f, b.d / 2 + 0.4f), new Vector3(0.12f, 0.06f, 1.4f), vTimber, new Vector3(0, s * 35, 0), false);
                break;
            case "brazier" when b.style == "cookfire":   // the outcasts' cookfires (Hellgate): a ring of stones, a pot on a tripod
                for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; f.Put("Fire Stone", new Vector3(Mathf.Sin(a) * 0.55f, 0.1f, Mathf.Cos(a) * 0.55f), new Vector3(0.25f, 0.2f, 0.25f), vDarkStone, default, false); }
                f.Put("Embers", new Vector3(0, 0.06f, 0), new Vector3(0.6f, 0.1f, 0.6f), tGlow, default, false);
                f.Put("Cookpot", new Vector3(0, 0.55f, 0), new Vector3(0.45f, 0.35f, 0.45f), vIron, default, false);
                foreach (int k in new[] { 0, 1, 2 }) f.Put("Tripod Leg", new Vector3(Mathf.Sin(k * 2.1f) * 0.4f, 0.6f, Mathf.Cos(k * 2.1f) * 0.4f), new Vector3(0.05f, 1.3f, 0.05f), vLogDark, new Vector3(Mathf.Cos(k * 2.1f) * 18, 0, -Mathf.Sin(k * 2.1f) * 18), false);
                Lantern(f, new Vector3(0, 0.6f, 0), 6f);
                break;
            case "brazier" when b.style == "violet":   // Hellgate's braziers, burning violet while Abaddon holds the city
                HellgateMaterials();
                f.Put("Brazier Stand", new Vector3(0, 0.6f, 0), new Vector3(0.18f, 1.2f, 0.18f), vIron);
                f.Put("Brazier Bowl", new Vector3(0, 1.3f, 0), new Vector3(0.8f, 0.3f, 0.8f), vIron, default, false);
                f.Put("Brazier Fire", new Vector3(0, 1.5f, 0), new Vector3(0.55f, 0.3f, 0.55f), hgViolet, default, false);
                { var l = new GameObject("Violet Light").AddComponent<Light>(); l.transform.SetParent(f.root, false); l.transform.localPosition = new Vector3(0, 1.9f, 0);
                  l.type = LightType.Point; l.range = 8f; l.intensity = 1.4f; l.color = new Color(0.65f, 0.35f, 1f); l.shadows = LightShadows.None; }
                break;
            case "brazier":
                f.Put("Brazier Stand", new Vector3(0, 0.6f, 0), new Vector3(0.18f, 1.2f, 0.18f), vIron);
                f.Put("Brazier Bowl", new Vector3(0, 1.3f, 0), new Vector3(0.8f, 0.3f, 0.8f), vIron, default, false);
                f.Put("Brazier Fire", new Vector3(0, 1.5f, 0), new Vector3(0.55f, 0.3f, 0.55f), tGlow, default, false);
                Lantern(f, new Vector3(0, 1.7f, 0), 8f);
                break;
            case "rack":
                foreach (int s in new[] { -1, 1 }) f.Put("Rack Post", new Vector3(s * b.w / 2, 0.9f, 0), new Vector3(0.12f, 1.8f, 0.12f), vLogDark);
                f.Put("Rack Bar", new Vector3(0, 1.5f, 0), new Vector3(b.w, 0.1f, 0.1f), vLogDark, default, false);
                for (int k = 0; k < 5; k++) f.Put("Spear", new Vector3(-b.w / 2 + 0.3f + k * (b.w - 0.6f) / 4, 1.1f, 0.08f), new Vector3(0.05f, 2.2f, 0.05f), vTimber, new Vector3(-6, 0, 0), false);
                break;
            case "barrels":
                Barrel(f, new Vector3(-0.4f, 0, 0)); Barrel(f, new Vector3(0.4f, 0, 0.2f)); Barrel(f, new Vector3(0, 0, -0.5f));
                break;
            case "cart":
                f.Put("Cart Body", new Vector3(0, 0.75f, 0), new Vector3(1.2f, 0.8f, 1.6f), tRust);
                f.Put("Cart Ore", new Vector3(0, 1.2f, 0), new Vector3(1.0f, 0.3f, 1.4f), tOre, default, false);
                foreach (int s in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 })
                        f.Put("Cart Wheel", new Vector3(s * 0.62f, 0.25f, e * 0.55f), new Vector3(0.08f, 0.5f, 0.5f), vIron, default, false);
                break;
        }
    }
}
