using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Menu 6, villages: each village is built from its layout (Tools/world/villages/<name>.py -> World/Villages/<name>.json).
// Hearthvale first: the browser's V374 hillside village re-laid in its new plot, round a town square.
// Every building is made in its own frame: +z is the way its front door faces.
// Scale (Zak: bigger, "a more realistic scale of human to house"): beside the 1.8 m knight, 4.4 m ground floors,
// 2.8 m doors and 1.45 m windows; footprints from the layout are already x1.6 the browser's.
public static partial class LuminarSceneBuilder
{
    [Serializable] class VillageLayout { public string village, look; public float[] centre; public VSquare square; public VMarket market; public VBuilding[] buildings; public VLane[] lanes, rails; public VWall[] walls; public VPalisade palisade; public VFolk[] folk; public VChapel chapel; public float sea; public VRing ring; public VForest forest; }
    [Serializable] class VRing { public float[] points, gate; public string flag; }   // the Homestead meadow's ring of trees, and its one gate
    [Serializable] class VForest { public float[] poly, clear; }                     // the forest round it: its edge (for the fog), and clear places (x, z, r)
    [Serializable] class VSquare { public float x, z, w, d, yaw; }
    [Serializable] class VBuilding { public string kind, name, resident; public float x, z, yaw, w, d; public int storeys, sheep, row; public bool balcony, @sealed, water, small, yours, head, smoke, dry, hot, stilt, punt; public float side, deck, deckH, deckR, h0, h1; public string town, style, label, rig, flag, hi, h3; public float[] wheel, gang, ferry; public bool wc, rugs, roofTent, porch; public float[] cuts; public float fx, fz, r, t, gate; public float[] arc, stairs, towers; public bool level_gate, broken, fallen, dark; public float[] gaps; public bool envoy, ashlar; public string kind2, paving; public float level; public string[] lines, signs; public VHome home; public VFolk[] folk; }
    [Serializable] class VHome { public string id, trade; public string[] bedrooms; public VHomeFolk[] folk; public VHomeFind find; }
    [Serializable] class VHomeFolk { public string name, look, at; public string[] lines; public LuminarTalkStage[] talk; }
    [Serializable] class VHomeFind { public string kind, who, give, journal, at; public string[] lines; }
    [Serializable] class VLane { public float[] points; }
    [Serializable] class VMarket { public int weekday; public VMarketStall[] stalls; public VMarketGame[] games; public VMarketFolk[] folk; public string[] notice; }
    [Serializable] class VMarketStall { public string goods; public VFolk seller; public VMarketBuy buy; }
    [Serializable] class VMarketBuy { public string label; public int price; public string[] lines; }
    [Serializable] class VMarketGame { public string kind, name; public float x, z; }
    [Serializable] class VMarketFolk { public string name, look; public float x, z; public string[] lines; }
    [Serializable] class VPalisade { public float radius, from_deg, to_deg, gate_deg, gate_width; }
    [Serializable] class VFolk { public string name, look, at; public bool sit, work, top, night; public string[] lines, after; public float[] offset; public float face = -1f; public float deck; public string flag; public bool wall; public LuminarTalkStage[] talk; }

    // the look of Hearthvale: warm timber, terracotta and plaster in the valley, dark logs and shingles on the hill
    static Material vLog, vLogDark, vShingle, vPlaster, vTimber, vTerracotta, vStone, vDarkStone, vShutter, vFlowers, vGlass, vDoor,
                    vPlank, vStraw, vCloth, vGreen, vSoil, vIron, vLampLit, vPaving, vAwningA, vAwningB, vWater,
                    vDaylight, vFloorboard, vCeiling, vRugA, vRugB, vBlanket, vPillow, vFire, vHearthStone, vBook;

    static void VillageMaterials()
    {
        vLog = Matte("Village Log", new Color(0.50f, 0.34f, 0.22f));
        vLogDark = Matte("Village Log Shadow", new Color(0.30f, 0.20f, 0.13f));
        vShingle = Matte("Village Shingle", new Color(0.36f, 0.29f, 0.25f));
        vPlaster = Matte("Look Plaster", Plaster);
        vTimber = Matte("Look Timber", WarmTimber);
        vTerracotta = Matte("Look Roof", Terracotta);
        vStone = Matte("Look Stone", SunlitStone);
        vDarkStone = Matte("Village Fieldstone", new Color(0.55f, 0.52f, 0.48f));
        vShutter = Matte("Village Red Shutter", new Color(0.62f, 0.20f, 0.16f));
        vFlowers = Matte("Village Flowers", new Color(0.86f, 0.42f, 0.55f));
        vGlass = Matte("Look Window", new Color(0.16f, 0.17f, 0.22f));
        vDoor = Matte("Village Door", new Color(0.34f, 0.22f, 0.14f));
        vPlank = Matte("Village Plank", new Color(0.62f, 0.47f, 0.32f));
        vStraw = Matte("Village Straw", new Color(0.83f, 0.70f, 0.42f));
        vCloth = Matte("Village Linen", new Color(0.93f, 0.91f, 0.84f));
        vGreen = Matte("Village Crops", new Color(0.36f, 0.56f, 0.22f));
        vSoil = Matte("Village Soil", new Color(0.40f, 0.29f, 0.20f));
        vIron = Matte("Ledge Iron", new Color(0.18f, 0.18f, 0.20f));
        vLampLit = Glow("Village Lamp", new Color(1f, 0.74f, 0.40f), 2.5f);
        vPaving = Matte("Village Paving", new Color(0.72f, 0.66f, 0.56f));
        vAwningA = Matte("Village Awning Red", new Color(0.72f, 0.26f, 0.20f));
        vAwningB = Matte("Village Awning Blue", new Color(0.26f, 0.40f, 0.62f));
        vWater = PaintedWater("Painted Well", Color.white, 2.5f, 0.06f, false) ?? Matte("Look Water", Water);
        vDaylight = Glow("Interior Daylight", new Color(0.78f, 0.86f, 0.95f), 0.9f);
        vFloorboard = Matte("Interior Floorboards", new Color(0.56f, 0.40f, 0.26f));
        vCeiling = Matte("Interior Ceiling", new Color(0.44f, 0.31f, 0.20f));
        vRugA = Matte("Interior Rug Red", new Color(0.62f, 0.26f, 0.22f));
        vRugB = Matte("Interior Rug Blue", new Color(0.28f, 0.38f, 0.56f));
        vBlanket = Matte("Interior Blanket", new Color(0.44f, 0.52f, 0.34f));
        vPillow = Matte("Interior Pillow", new Color(0.95f, 0.93f, 0.86f));
        vFire = Glow("Interior Fire", new Color(1f, 0.52f, 0.18f), 4f);
        vHearthStone = Matte("Interior Hearth Stone", new Color(0.50f, 0.47f, 0.44f));
        vBook = Matte("Interior Book", new Color(0.36f, 0.16f, 0.12f));
    }

    // A building's frame. Put() places a box in it; positions are local metres with y up from the floor.
    sealed class Frame
    {
        public Transform root;
        public float floor;          // world height of the floor
        public float innerPane;      // > 0: windows get a daylit pane on the inside face, this far in
        public int wallLayer;
        public GameObject Put(string name, Vector3 local, Vector3 size, Material m, Vector3 euler = default, bool collide = true, bool wall = false)
        {
            GameObject go = Solid(name, root, root.TransformPoint(local), size, root.rotation * Quaternion.Euler(euler), m, wall ? wallLayer : -1);
            if (!collide) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }
        public Vector3 World(Vector3 local) => root.TransformPoint(local);
    }

    static float GroundAt(Terrain terrain, Vector3 p) => terrain.SampleHeight(p) + terrain.GetPosition().y;

    static Frame MakeFrame(Transform parent, string name, Vector3 centre, float yaw, float w, float d, Terrain terrain, int wallLayer, float raise = 0.12f)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.rotation = Quaternion.Euler(0, yaw, 0);
        // stand on the highest ground under the footprint, so no corner floats or sinks
        float top = float.MinValue, low = float.MaxValue;
        for (int i = -1; i <= 1; i++)
            for (int j = -1; j <= 1; j++)
            {
                Vector3 p = centre + t.rotation * new Vector3(i * w * 0.5f, 0, j * d * 0.5f);
                float g = GroundAt(terrain, p);
                top = Mathf.Max(top, g); low = Mathf.Min(low, g);
            }
        bool plinths = Mathf.Abs(raise - 0.2f) < 0.001f && top - low <= 0.05f;   // (a keep and its gates, raised 0.2 on level ground, have plinths of their own)
        for (int i = -3; i <= 3; i++) for (int j = -3; j <= 3; j++) low = Mathf.Min(low, GroundAt(terrain, centre + t.rotation * new Vector3(i * w / 6f, 0, j * d / 6f)));   // (the dips between, so its footing reaches them)
        if (deckLift > 0f) { top = float.IsNaN(deckTop) ? top + deckLift : deckTop; low = top; }   // up on a tree's deck (Thornwood): the deck is its ground
        bool onStilts = !float.IsNaN(stiltFloor);
        if (onStilts) { top = stiltFloor; }                   // out over the water on stilts (Shadowmere)
        t.position = new Vector3(centre.x, top + raise, centre.z);
        var f = new Frame { root = t, floor = top + raise, wallLayer = wallLayer };
        if (deckLift > 0f && !float.IsNaN(deckTop) && layNow != null && System.Array.Exists(layNow.buildings, x => x.kind == "cottage" && x.name == name))
        {
            f.Put("House Deck", new Vector3(0, -raise - 0.12f, -0.4f), new Vector3(w + 1.4f, 0.2f, d + 1.4f), vPlank);   // its own piece of deck, propped off the trunk
            foreach (int s in new[] { -1, 1 }) f.Put("Brace", new Vector3(s * w * 0.35f, -raise - 2.4f, 0.4f), new Vector3(0.3f, 0.3f, d + 2.6f), vLogDark, new Vector3(-32f, 0, 0), false);
        }
        if (onStilts)
        {
            for (float sx = -w / 2; sx <= w / 2 + 0.01f; sx += w / 3)
                for (float sz = -d / 2; sz <= d / 2 + 0.01f; sz += d / 2)
                    f.Put("Stilt", new Vector3(sx, -(top + raise - low) / 2 - 0.5f, sz), new Vector3(0.3f, top + raise - low + 1.0f, 0.3f), vLogDark, default, false);
            f.Put("Stilt Deck", new Vector3(0, -0.1f, d / 2 + 1.2f), new Vector3(w * 0.6f, 0.15f, 2.6f), vPlank);
        }
        else if (!plinths && (top - low > 0.05f || raise > (deckLift > 0f ? 0.2f : 0.05f)))   // a footing down to the lowest ground
            f.Put("Footing", new Vector3(0, -(top + raise - low) * 0.5f - 0.33f, 0), new Vector3(w + 0.3f, top + raise - low + 0.54f, d + 0.3f), vDarkStone);   // (its top 6 cm down: level with the porch boards, the two flickered through each other)
        return f;
    }

    // a footing under a part that stands out beyond the house's own (a tower, a porch, a step): from its underside down to the lowest ground beneath it
    static void Underpin(Frame f, Vector3 under, float w, float d, Terrain terrain, Material m = null)
    {
        float low = float.MaxValue; for (int i = -2; i <= 2; i++) for (int j = -2; j <= 2; j++) low = Mathf.Min(low, GroundAt(terrain, f.World(under + new Vector3(i * w * 0.25f, 0, j * d * 0.25f))));
        float drop = f.World(under).y - low; if (drop < 0.03f || drop > 6f) return; f.Put("Footing", under + Vector3.down * (drop + 0.35f) * 0.5f, new Vector3(w, drop + 0.35f, d), m ?? vDarkStone);
    }

    // ---------- the pieces ----------

    static void Gable(Frame f, string name, float y, float w, float rise, float d, Material m, bool alongZ)
    {
        var g = new GameObject(name);
        g.transform.SetParent(f.root, false);
        g.transform.localPosition = new Vector3(0, y, 0);
        g.transform.localRotation = alongZ ? Quaternion.identity : Quaternion.Euler(0, 90, 0);
        g.AddComponent<MeshFilter>().sharedMesh = PrismMesh(alongZ ? w : d, rise, alongZ ? d : w);
        g.AddComponent<MeshRenderer>().sharedMaterial = m;
        g.isStatic = true;
    }

    // Two roof slabs meeting at a ridge. alongZ: the ridge runs front to back (gable over the door).
    static void Roof(Frame f, float eaves, float rise, float w, float d, float overhang, Material m, bool alongZ)
    {
        float span = alongZ ? w : d, length = (alongZ ? d : w) + 2 * overhang;
        float run = span / 2f + overhang, pitch = Mathf.Atan2(rise, span / 2f);
        float slab = run / Mathf.Cos(pitch), drop = run * Mathf.Tan(pitch);
        foreach (int s in new[] { 1, -1 })
        {
            float off = s * run / 2f, y = eaves + rise - drop / 2f + 0.12f;
            if (alongZ)
                f.Put("Roof", new Vector3(off, y, 0), new Vector3(slab, 0.2f, length), m, new Vector3(0, 0, -s * pitch * Mathf.Rad2Deg), true, true);
            else
                f.Put("Roof", new Vector3(0, y, off), new Vector3(length, 0.2f, slab), m, new Vector3(s * pitch * Mathf.Rad2Deg, 0, 0), true, true);
        }
        f.Put("Ridge", new Vector3(0, eaves + rise + 0.14f, 0), alongZ ? new Vector3(0.28f, 0.28f, length) : new Vector3(length, 0.28f, 0.28f), vLogDark, default, false);
    }

    static void Window(Frame f, Vector3 at, float facingYaw, bool shutters, bool flowers)
    {
        Vector3 fwd = Quaternion.Euler(0, facingYaw, 0) * Vector3.forward, right = Quaternion.Euler(0, facingYaw, 0) * Vector3.right;
        Vector3 e = new Vector3(0, facingYaw, 0);
        f.Put("Window", at + fwd * 0.04f, new Vector3(1.2f, 1.45f, 0.06f), vGlass, e, false);
        f.Put("Window Frame", at + fwd * 0.06f + Vector3.down * 0.78f, new Vector3(1.45f, 0.12f, 0.12f), vTimber, e, false);
        if (f.innerPane > 0)
            f.Put("Window Inside", at - fwd * f.innerPane, new Vector3(1.2f, 1.45f, 0.04f), vDaylight, e, false);
        if (shutters)
            foreach (int s in new[] { -1, 1 })
                f.Put("Shutter", at + fwd * 0.06f + right * s * 0.92f, new Vector3(0.62f, 1.5f, 0.05f), vShutter, e, false);
        if (flowers)
        {
            f.Put("Flower Box", at + fwd * 0.22f + Vector3.down * 0.9f, new Vector3(1.3f, 0.22f, 0.34f), vTimber, e, false);
            f.Put("Flowers", at + fwd * 0.22f + Vector3.down * 0.72f, new Vector3(1.2f, 0.18f, 0.26f), vFlowers, e, false);
        }
    }

    static void Lantern(Frame f, Vector3 at, float range = 7f)
    {
        f.Put("Lantern", at, new Vector3(0.22f, 0.32f, 0.22f), vLampLit, default, false);
        var lg = new GameObject("Lantern Light").AddComponent<Light>();
        lg.transform.SetParent(f.root, false);
        lg.transform.localPosition = at;
        lg.type = LightType.Point; lg.range = range; lg.intensity = 1.4f; lg.color = new Color(1f, 0.74f, 0.42f); lg.shadows = LightShadows.None;
        lg.gameObject.AddComponent<LuminarNightLight>();
    }

    // where someone sits who doesn't take up the middle of their bench
    static Vector3 OneEnd(Transform root, Vector3 seat, Vector3 at)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == "Bench Seat" && t.lossyScale.x >= 1.5f && (t.position - seat).sqrMagnitude < 0.36f) return at - t.right * (t.lossyScale.x / 2 - 0.4f);
        return at;
    }

    static void Bench(Frame f, Vector3 at, float yaw, float length = 1.6f)
    {
        Vector3 e = new Vector3(0, yaw, 0);
        f.Put("Bench Seat", at + Vector3.up * 0.42f, new Vector3(length, 0.08f, 0.4f), vPlank, e);
        Quaternion r = Quaternion.Euler(e);
        foreach (int s in new[] { -1, 1 })
            f.Put("Bench Leg", at + r * new Vector3(s * (length / 2 - 0.15f), 0.2f, 0), new Vector3(0.1f, 0.4f, 0.34f), vTimber, e, false);
    }

    static void Barrel(Frame f, Vector3 at)
    {
        f.Put("Barrel", at + Vector3.up * 0.45f, new Vector3(0.6f, 0.9f, 0.6f), vTimber, new Vector3(0, 45, 0));
        f.Put("Barrel Hoop", at + Vector3.up * 0.7f, new Vector3(0.64f, 0.06f, 0.64f), vIron, new Vector3(0, 45, 0), false);
    }

    static LuminarUsePoint DoorPoint(Frame f, Vector3 local, string who, string[] lines)
    {
        if (string.IsNullOrEmpty(who) || lines == null || lines.Length == 0) return null;
        var go = new GameObject("Door (" + who + ")");
        go.transform.SetParent(f.root, false);
        go.transform.localPosition = local;
        var u = go.AddComponent<LuminarUsePoint>();
        u.action = LuminarUsePoint.ActionKind.Talk;
        u.label = f.root.name; u.verb = "Knock at"; u.speaker = who; u.lines = lines; u.reach = 2.2f;
        ShopFor(u, who);
        if (u.shop != null) u.verb = "Trade at";
        return u;
    }

    // ---------- buildings ----------

    // The hill houses (V374): notched logs, a steep shingled gable over the door, crossed horns, a stone chimney,
    // red shutters and flower boxes, and a deep porch with a bench, a lantern and a barrel.
    // Two-storey houses have a balcony over the porch and a stair up the side.
    static Transform LogHouse(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer, List<LuminarUsePoint> points, out Vector3 porchSeat, out Vector3 door)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d + 5.4f, terrain, wallLayer);
        f.root.position += f.root.rotation * Vector3.back * 0f;
        float W = b.w, D = b.d, H = b.storeys >= 2 ? 8.2f : 4.4f, t = 0.45f;
        bool inside = b.home != null && b.home.bedrooms != null && b.home.bedrooms.Length > 0;
        const float doorW = 1.5f, doorH = 2.8f, balconyY = 4.1f, upperY = balconyY + 0.07f;
        bool upperDoor = inside && b.balcony && b.storeys >= 2;
        f.innerPane = inside ? t + 0.02f : 0f;
        // walls (logs: solid walls with darker seams every 38 cm); a home's front wall is open at the door (and the balcony door)
        f.Put("Wall Back", new Vector3(0, H / 2, -D / 2 + t / 2), new Vector3(W, H, t), vLog, default, true, true);
        if (inside)
        {
            float side = (W - doorW) / 2;
            foreach (int s in new[] { -1, 1 })
                f.Put("Wall Front", new Vector3(s * (doorW / 2 + side / 2), H / 2, D / 2 - t / 2), new Vector3(side, H, t), vLog, default, true, true);
            float top = upperDoor ? upperY : H;
            f.Put("Wall Front Over Door", new Vector3(0, (doorH + top) / 2, D / 2 - t / 2), new Vector3(doorW, top - doorH, t), vLog, default, true, true);
            if (upperDoor)
                f.Put("Wall Front Over Balcony Door", new Vector3(0, (upperY + 2.7f + H) / 2, D / 2 - t / 2), new Vector3(doorW, H - upperY - 2.7f, t), vLog, default, true, true);
        }
        else f.Put("Wall Front", new Vector3(0, H / 2, D / 2 - t / 2), new Vector3(W, H, t), vLog, default, true, true);
        foreach (int s in new[] { -1, 1 })
            f.Put("Wall Side", new Vector3(s * (W / 2 - t / 2), H / 2, 0), new Vector3(t, H, D), vLog, default, true, true);
        for (float y = 0.38f; y < H - 0.1f; y += 0.38f)
        {
            bool cut = inside && (y < doorH || (upperDoor && y > upperY && y < upperY + 2.7f));
            if (cut)
                foreach (int s in new[] { -1, 1 })
                    f.Put("Log Seam", new Vector3(s * (W / 4 + doorW / 4), y, D / 2 + 0.005f), new Vector3(W / 2 - doorW / 2, 0.05f, 0.03f), vLogDark, default, false);
            else
                f.Put("Log Seam", new Vector3(0, y, D / 2 + 0.005f), new Vector3(W, 0.05f, 0.03f), vLogDark, default, false);
            f.Put("Log Seam", new Vector3(0, y, -D / 2 - 0.005f), new Vector3(W, 0.05f, 0.03f), vLogDark, default, false);
            foreach (int s in new[] { -1, 1 })
                f.Put("Log Seam", new Vector3(s * (W / 2 + 0.005f), y, 0), new Vector3(0.03f, 0.05f, D), vLogDark, default, false);
        }
        foreach (int sx in new[] { -1, 1 })   // notched corners: log ends crossing
            foreach (int sz in new[] { -1, 1 })
                for (float y = 0.19f; y < H; y += 0.76f)
                    f.Put("Log End", new Vector3(sx * (W / 2 + 0.06f), y, sz * (D / 2 + 0.06f)), new Vector3(0.7f, 0.34f, 0.7f), vLog, new Vector3(0, 45, 0), false);
        // the steep gable over the door, ridge front to back
        float rise = W * 0.62f;
        Gable(f, "Gables", H, W, rise, D, vLog, true);
        Roof(f, H, rise, W, D, 0.7f, vShingle, true);
        foreach (int s in new[] { -1, 1 })   // crossed horns at the gable peaks
        {
            float z = s * (D / 2 + 0.7f);
            f.Put("Horn", new Vector3(-0.3f, H + rise + 0.45f, z), new Vector3(0.14f, 1.2f, 0.14f), vLogDark, new Vector3(0, 0, -35), false);
            f.Put("Horn", new Vector3(0.3f, H + rise + 0.45f, z), new Vector3(0.14f, 1.2f, 0.14f), vLogDark, new Vector3(0, 0, 35), false);
        }
        if (inside && b.storeys < 2)
        {
            // the hearth is on the wall between the hall and the bedrooms: its chimney comes up through the ridge
            float zMid = -0.1f * (D - 2 * t);
            f.Put("Chimney", new Vector3(0, (H + H + rise + 1.4f) / 2, zMid), new Vector3(1.2f, rise + 1.4f, 1.2f), vDarkStone);
            f.Put("Chimney Cap", new Vector3(0, H + rise + 1.45f, zMid), new Vector3(1.45f, 0.18f, 1.45f), vStone, default, false);
        }
        else
        {
            float chimneyX = inside ? 0f : W / 2 - 0.9f;
            f.Put("Chimney", new Vector3(chimneyX, (H + rise + 1.2f) / 2, -D / 2 + 0.55f), new Vector3(1.1f, H + rise + 1.2f, 1.1f), vDarkStone);
        }
        // door, windows
        if (inside) SwingDoor(f, new Vector3(0, 0, D / 2 - t / 2), doorW, doorH, t);
        else f.Put("Door", new Vector3(0, 1.4f, D / 2 + 0.03f), new Vector3(1.5f, 2.8f, 0.08f), vDoor, default, false);
        f.Put("Door Frame", new Vector3(0, 2.9f, D / 2 + 0.06f), new Vector3(1.9f, 0.2f, 0.14f), vLogDark, default, false);
        foreach (int s in new[] { -1, 1 })
        {
            Window(f, new Vector3(s * W * 0.3f, 2.1f, D / 2), 0, true, true);
            Window(f, new Vector3(s * (W / 2), 2.1f, 0), s * 90, true, false);
            if (b.storeys >= 2) { Window(f, new Vector3(s * W * 0.3f, 6.1f, D / 2), 0, true, s < 0); Window(f, new Vector3(s * (W / 2), 6.1f, 0), s * 90, true, false); }
        }
        // the porch: a deck the width of the house, on short stilts, its roof (or the balcony) on posts
        const float porchDepth = 3.6f;
        float pz = D / 2 + porchDepth / 2;
        f.Put("Porch Deck", new Vector3(0, -0.06f, pz), new Vector3(W + 0.4f, 0.12f, porchDepth), vPlank); Underpin(f, new Vector3(0, -0.12f, pz), W + 0.24f, porchDepth - 0.10f, terrain);
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Porch Post", new Vector3(s * (W / 2 - 0.05f), 2.0f, D / 2 + porchDepth - 0.15f), new Vector3(0.3f, 4.0f, 0.3f), vLogDark);
            f.Put("Stilt", new Vector3(s * (W / 2 - 0.05f), -0.5f, D / 2 + porchDepth - 0.15f), new Vector3(0.22f, 0.9f, 0.22f), vLogDark, default, false);
        }
        if (b.balcony && b.storeys >= 2)
        {
            // the balcony over the porch, railed; reached by a stair up the right-hand side
            float by = 4.1f;
            f.Put("Balcony", new Vector3(0.6f, by, pz), new Vector3(W + 1.6f, 0.14f, porchDepth), vPlank);
            f.Put("Balcony Rail Front", new Vector3(0, by + 0.55f, D / 2 + porchDepth - 0.1f), new Vector3(W + 0.4f, 0.08f, 0.08f), vLogDark);
            f.Put("Balcony Rail Left", new Vector3(-W / 2 - 0.1f, by + 0.55f, pz), new Vector3(0.08f, 0.08f, porchDepth), vLogDark);
            for (float x = -W / 2; x <= W / 2 + 0.01f; x += 0.6f)
                f.Put("Baluster", new Vector3(x, by + 0.3f, D / 2 + porchDepth - 0.1f), new Vector3(0.06f, 0.5f, 0.06f), vLogDark, default, false);
            if (!upperDoor) f.Put("Upper Door", new Vector3(0, by + 1.35f, D / 2 + 0.03f), new Vector3(1.4f, 2.7f, 0.08f), vDoor, default, false);
            // stair: 18 cm risers along the right side, climbing toward the front, landing beside the balcony
            int steps = Mathf.CeilToInt(by / 0.18f);
            float rise1 = by / steps, tread = 0.3f, sx = W / 2 + 0.75f;
            for (int i = 0; i < steps; i++)
            {
                float top = (i + 1) * rise1, z = D / 2 + porchDepth * 0.5f - (steps - 1 - i) * tread - 0.4f;
                f.Put("Stair Step", new Vector3(sx, top / 2 - 0.05f, z), new Vector3(1.0f, top + 0.1f, tread + 0.02f), vPlank);
            }
            Underpin(f, new Vector3(sx, -0.09f, D / 2 + porchDepth * 0.5f - (steps - 1) * tread * 0.5f - 0.4f), 0.96f, steps * tread, terrain);
            f.Put("Stair Rail", new Vector3(sx + 0.5f, by * 0.5f + 0.9f, D / 2 + porchDepth * 0.5f - steps * tread * 0.5f), new Vector3(0.07f, 0.07f, steps * tread + 0.4f), vLogDark,
                  new Vector3(-Mathf.Atan2(by, steps * tread) * Mathf.Rad2Deg, 0, 0), false);
        }
        else
        {
            float py = 3.9f;
            f.Put("Porch Roof", new Vector3(0, py + 0.55f, pz + 0.1f), new Vector3(W + 0.8f, 0.14f, porchDepth + 0.6f), vShingle, new Vector3(12, 0, 0));
            f.Put("Porch Beam", new Vector3(0, py, D / 2 + porchDepth - 0.15f), new Vector3(W, 0.2f, 0.2f), vLogDark, default, false);
        }
        Bench(f, new Vector3(-W * 0.28f, 0, D / 2 + 0.45f), 0);
        Lantern(f, new Vector3(W / 2 - 0.15f, 3.0f, D / 2 + porchDepth - 0.15f));
        Barrel(f, new Vector3(W / 2 - 0.55f, 0, D / 2 + 0.55f));
        porchSeat = f.World(new Vector3(-W * 0.28f, 0.42f, D / 2 + 0.45f));
        door = f.World(new Vector3(0, 0, D / 2 + 0.9f));
        if (inside) Interior(f, b, W, D, H, t, upperY, points);
        else
        {
            var dp = DoorPoint(f, new Vector3(0, 0, D / 2 + 1.0f), b.resident, b.lines);
            if (dp != null) points.Add(dp);
        }
        return f.root;
    }

    // ---------- inside the homes (browser V379 grid rooms, laid into the real house) ----------

    // a door on a hinge at the left jamb, swinging in as the knight comes near
    static void SwingDoor(Frame f, Vector3 doorway, float w, float h, float t, string requiredFlag = null)
    {
        var hinge = new GameObject("Door Hinge").transform;
        hinge.SetParent(f.root, false);
        hinge.localPosition = doorway + new Vector3(-w / 2 + 0.05f, 0, 0);
        GameObject leaf = Solid("Door", hinge, f.World(doorway + new Vector3(0, h / 2, 0)), new Vector3(w - 0.1f, h - 0.04f, 0.1f), f.root.rotation, vDoor);
        leaf.isStatic = false; hinge.gameObject.isStatic = false;
        GameObject ring = Solid("Door Ring", hinge, f.World(doorway + new Vector3(w * 0.32f, h * 0.45f, 0.07f)), new Vector3(0.12f, 0.12f, 0.04f), f.root.rotation, vIron);
        Object.DestroyImmediate(ring.GetComponent<Collider>()); ring.isStatic = false;
        var sensor = new GameObject("Door Sensor");
        sensor.transform.SetParent(f.root, false);
        sensor.transform.localPosition = doorway;
        var swing = sensor.AddComponent<LuminarSwingDoor>();
        swing.hinge = hinge;
        swing.requiredFlag = requiredFlag;
        f.Put("Threshold", doorway + new Vector3(0, -0.02f, 0), new Vector3(w, 0.06f, t + 0.1f), vLogDark, default, false);
    }

    // A wall inside the house, along x (at z) or along z (at x), with doorways cut in it; on the wall layer for the camera.
    static void Partition(Frame f, bool alongX, float at, float from, float to, float y0, float height, float[] doors, float doorW = 1.2f, float doorH = 2.5f)
    {
        var cuts = new List<float> { from };
        foreach (float d in doors) { cuts.Add(d - doorW / 2); cuts.Add(d + doorW / 2); }
        cuts.Add(to);
        cuts.Sort();
        for (int k = 0; k + 1 < cuts.Count; k += 2)
        {
            float a = cuts[k], c = cuts[k + 1];
            if (c - a < 0.05f) continue;
            Vector3 mid = alongX ? new Vector3((a + c) / 2, y0 + height / 2, at) : new Vector3(at, y0 + height / 2, (a + c) / 2);
            Vector3 size = alongX ? new Vector3(c - a, height, 0.2f) : new Vector3(0.2f, height, c - a);
            f.Put("Inner Wall", mid, size, vPlaster, default, true, true);
        }
        foreach (float d in doors)   // the lintel over each doorway, and its frame
        {
            Vector3 over = alongX ? new Vector3(d, y0 + (doorH + height) / 2, at) : new Vector3(at, y0 + (doorH + height) / 2, d);
            Vector3 overSize = alongX ? new Vector3(doorW, height - doorH, 0.2f) : new Vector3(0.2f, height - doorH, doorW);
            f.Put("Inner Wall Over Door", over, overSize, vPlaster, default, true, true);
            Vector3 lintel = alongX ? new Vector3(d, y0 + doorH + 0.08f, at) : new Vector3(at, y0 + doorH + 0.08f, d);
            f.Put("Door Lintel", lintel, alongX ? new Vector3(doorW + 0.3f, 0.16f, 0.26f) : new Vector3(0.26f, 0.16f, doorW + 0.3f), vTimber, default, false);
        }
    }

    static void RoomLight(Frame f, Vector3 at, float range, float intensity = 1.0f)
    {
        var lg = new GameObject("Room Light").AddComponent<Light>();
        lg.transform.SetParent(f.root, false);
        lg.transform.localPosition = at;
        lg.type = LightType.Point; lg.range = range; lg.intensity = intensity; lg.color = new Color(1f, 0.88f, 0.72f); lg.shadows = LightShadows.None;
    }

    // A bedroom: beds against the back wall, a chest at the foot, a bedside table with a candle, a rug, a peg rail.
    // Returns the spot by the bed (where a find or a sleeper goes).
    static Vector3 Bedroom(Frame f, string kind, float x0, float x1, float z0, float z1, float y0, bool windowBack, float wallBackZ)
    {
        float cxm = (x0 + x1) / 2, w = x1 - x0;
        Vector3 spot;
        if (kind == "study")
        {
            Box(f, "Desk", new Vector3(cxm, y0, z0 + 0.45f), new Vector3(1.6f, 0.66f, 0.8f), 0, vTimber, 0f);
            Chair(f, new Vector3(cxm, y0, z0 + 1.25f), 180);
            Shelf(f, new Vector3(x0 + 0.3f, y0, (z0 + z1) / 2), 90);
            Box(f, "Spear Rack", new Vector3(x1 - 0.25f, y0, (z0 + z1) / 2), new Vector3(0.3f, 1.8f, 1.4f), 0, vLogDark, 0f);
            f.Put("Map", new Vector3(cxm, y0 + 1.9f, z0 + 0.03f), new Vector3(1.2f, 0.8f, 0.02f), vCloth, default, false);
            f.Put("Candle", new Vector3(cxm + 0.6f, y0 + 0.76f, z0 + 0.5f), new Vector3(0.07f, 0.16f, 0.07f), vLampLit, default, false);
            spot = new Vector3(cxm - 0.2f, y0, z0 + 0.45f);
        }
        else if (z1 - z0 < 4.2f)
        {
            // a shallow room: the beds lie along it, heads to the outside wall, so the doorway stays clear
            bool leftOuter = x0 < 0, two = kind == "twin";
            float wallX = leftOuter ? x0 : x1, dir = leftOuter ? 1f : -1f, yaw = leftOuter ? 90f : 270f, zc = (z0 + z1) / 2;
            Quaternion q = Quaternion.Euler(0, yaw, 0);
            float[] beds = two ? new[] { zc - 0.85f, zc + 0.85f } : new[] { zc };
            foreach (float bz in beds)
            {
                Vector3 head = new Vector3(wallX + dir * 0.55f, y0, bz);
                if (kind == "double")
                {
                    f.Put("Bed Frame", head + q * new Vector3(0, 0.25f, 0.6f), new Vector3(1.7f, 0.5f, 2.2f), vTimber, new Vector3(0, yaw, 0));
                    f.Put("Blanket", head + q * new Vector3(0, 0.54f, 0.85f), new Vector3(1.72f, 0.1f, 1.6f), vBlanket, new Vector3(0, yaw, 0), false);
                    foreach (int s2 in new[] { -1, 1 }) f.Put("Pillow", head + q * new Vector3(s2 * 0.4f, 0.56f, -0.2f), new Vector3(0.65f, 0.14f, 0.38f), vPillow, new Vector3(0, yaw, 0), false);
                    f.Put("Headboard", head + q * new Vector3(0, 0.65f, -0.5f), new Vector3(1.75f, 1.3f, 0.1f), vLogDark, new Vector3(0, yaw, 0));
                }
                else Bed(f, head, yaw, 0);
            }
            float bedHalf = kind == "double" ? 0.9f : 0.65f;
            float sideZ = two ? z1 - 0.35f : zc + bedHalf + 0.4f;
            if (sideZ + 0.25f > z1) sideZ = zc - bedHalf - 0.4f;
            Box(f, "Bedside Table", new Vector3(wallX + dir * 0.35f, y0, sideZ), new Vector3(0.5f, 0.62f, 0.5f), 0, vTimber, 0f);
            f.Put("Candle", new Vector3(wallX + dir * 0.35f, y0 + 0.72f, sideZ), new Vector3(0.07f, 0.16f, 0.07f), vLampLit, default, false);
            f.Put("Bedroom Rug", new Vector3(wallX + dir * 2.9f, y0 + 0.03f, zc), new Vector3(1.3f, 0.03f, Mathf.Min(z1 - z0 - 0.6f, 2.4f)), vRugB, default, false);
            f.Put("Cloak", new Vector3(cxm, y0 + 1.25f, z0 + 0.1f), new Vector3(0.5f, 0.9f, 0.08f), vAwningA, default, false);
            spot = new Vector3(wallX + dir * 0.35f, y0, sideZ);
        }
        else
        {
            bool two = kind == "twin";
            float[] beds = two ? new[] { cxm - w * 0.25f, cxm + w * 0.25f } : new[] { cxm };
            foreach (float bx in beds)
            {
                Vector3 head = new Vector3(bx, y0, z0 + 0.55f);
                if (kind == "double")
                {
                    f.Put("Bed Frame", head + new Vector3(0, 0.25f, 0.6f), new Vector3(1.7f, 0.5f, 2.2f), vTimber);
                    f.Put("Blanket", head + new Vector3(0, 0.54f, 0.85f), new Vector3(1.72f, 0.1f, 1.6f), vBlanket, default, false);
                    foreach (int s in new[] { -1, 1 }) f.Put("Pillow", head + new Vector3(s * 0.4f, 0.56f, -0.2f), new Vector3(0.65f, 0.14f, 0.38f), vPillow, default, false);
                    f.Put("Headboard", head + new Vector3(0, 0.65f, -0.5f), new Vector3(1.75f, 1.3f, 0.1f), vLogDark);
                }
                else Bed(f, head, 0, 0);
                f.Put("Foot Chest", head + new Vector3(0, 0.3f, 2.05f), new Vector3(two ? 0.9f : 1.1f, 0.6f, 0.55f), vTimber);
            }
            float side = two ? cxm : (x1 - 0.55f);
            Box(f, "Bedside Table", new Vector3(side, y0, z0 + 0.4f), new Vector3(0.55f, 0.62f, 0.5f), 0, vTimber, 0f);
            f.Put("Candle", new Vector3(side, y0 + 0.72f, z0 + 0.4f), new Vector3(0.07f, 0.16f, 0.07f), vLampLit, default, false);
            f.Put("Bedroom Rug", new Vector3(cxm, y0 + 0.03f, z0 + 2.9f), new Vector3(Mathf.Min(w - 0.8f, 2.6f), 0.03f, 1.4f), vRugB, default, false);
            f.Put("Peg Rail", new Vector3(x0 + 0.06f, y0 + 1.7f, (z0 + z1) / 2), new Vector3(0.06f, 0.1f, 1.6f), vLogDark, default, false);
            f.Put("Cloak", new Vector3(x0 + 0.12f, y0 + 1.25f, (z0 + z1) / 2 + 0.3f), new Vector3(0.08f, 0.9f, 0.5f), vAwningA, default, false);
            if (kind == "twin") { f.Put("Toy Horse", new Vector3(cxm, y0 + 0.2f, z0 + 2.9f), new Vector3(0.18f, 0.3f, 0.4f), vPlank, default, false); }
            spot = new Vector3(side, y0, z0 + 0.4f);
        }
        if (windowBack) Window(f, new Vector3(cxm, y0 + 2.1f, wallBackZ), 180, true, false);
        RoomLight(f, new Vector3(cxm, y0 + 2.6f, (z0 + z1) / 2), Mathf.Max(w, z1 - z0) * 1.1f, 0.9f);
        return spot;
    }

    // The trade's corner of the hall: what the family does, by the front wall
    static Vector3 TradeCorner(Frame f, string trade, Vector3 c, float yaw)
    {
        Quaternion q = Quaternion.Euler(0, yaw, 0);
        Vector3 P(float x, float z) => c + q * new Vector3(x, 0, z);
        Vector3 e = new Vector3(0, yaw, 0);
        switch (trade)
        {
            case "carver":
                Box(f, "Carving Bench", P(0, 0), new Vector3(1.8f, 0.9f, 0.7f), yaw, vPlank, 0f);
                for (int k = 0; k < 4; k++) f.Put("Carved Bird", P(-0.6f + k * 0.35f, 0.1f) + Vector3.up * 0.98f, new Vector3(0.1f, 0.1f, 0.18f), vPillow, e, false);
                f.Put("Shavings", P(0.5f, 0.7f) + Vector3.up * 0.04f, new Vector3(0.9f, 0.06f, 0.6f), vStraw, e, false);
                break;
            case "cooper":
                Box(f, "Shaving Horse", P(0, 0.1f), new Vector3(0.5f, 0.75f, 1.6f), yaw + 90, vPlank, 0f);
                for (int k = 0; k < 3; k++) Barrel(f, P(-1.2f + k * 0.75f, -0.1f));
                for (int k = 0; k < 6; k++) f.Put("Stave", P(1.1f + k * 0.09f, -0.3f) + Vector3.up * 0.55f, new Vector3(0.08f, 1.1f, 0.03f), vTimber, e + new Vector3(0, 0, 8), false);
                f.Put("Hoops", P(0.9f, 0.4f) + Vector3.up * 0.35f, new Vector3(0.7f, 0.7f, 0.05f), vIron, e, false);
                break;
            case "dairy":
                Column(f.root, "Churn", f.World(P(-0.7f, 0)), 0.45f, 0.9f, vTimber);
                f.Put("Dasher", P(-0.7f, 0) + Vector3.up * 1.15f, new Vector3(0.05f, 0.6f, 0.05f), vPlank, e, false);
                Box(f, "Dairy Table", P(0.5f, 0), new Vector3(1.3f, 0.85f, 0.7f), yaw, vPlank, 0f);
                for (int k = 0; k < 3; k++) f.Put("Crock", P(0.1f + k * 0.38f, 0) + Vector3.up * 1.0f, new Vector3(0.26f, 0.3f, 0.26f), vCloth, e, false);
                f.Put("Cheese Wheel", P(0.5f, 0.15f) + Vector3.up * 0.95f, new Vector3(0.36f, 0.12f, 0.36f), vStraw, e, false);
                break;
            case "trapper":
                for (int k = 0; k < 3; k++) f.Put("Pelt", P(-0.9f + k * 0.9f, -0.32f) + Vector3.up * 1.6f, new Vector3(0.7f, 1.0f, 0.04f), k == 1 ? vCloth : vDoor, e, false);
                Box(f, "Trap Bench", P(0, 0.1f), new Vector3(1.6f, 0.75f, 0.6f), yaw, vPlank, 0f);
                f.Put("Trap", P(0.3f, 0.1f) + Vector3.up * 0.82f, new Vector3(0.4f, 0.06f, 0.3f), vIron, e, false);
                f.Put("Snowshoes", P(1.2f, -0.3f) + Vector3.up * 0.7f, new Vector3(0.4f, 0.9f, 0.04f), vStraw, e, false);
                break;
            case "watch":
                Box(f, "Weapon Rack", P(0, -0.15f), new Vector3(1.6f, 1.8f, 0.35f), yaw, vLogDark, 0f);
                for (int k = 0; k < 3; k++) f.Put("Spear", P(-0.5f + k * 0.5f, 0) + Vector3.up * 1.2f, new Vector3(0.05f, 2.2f, 0.05f), vTimber, e, false);
                f.Put("Horn", P(0.9f, 0.1f) + Vector3.up * 1.4f, new Vector3(0.2f, 0.12f, 0.5f), vCloth, e, false);
                break;
            case "sailor":
                f.Put("Net", P(0, -0.32f) + Vector3.up * 1.5f, new Vector3(2.2f, 1.4f, 0.03f), vStraw, e, false);
                for (int k = 0; k < 2; k++) f.Put("Oar", P(-0.9f + k * 1.8f, -0.25f) + Vector3.up * 1.2f, new Vector3(0.12f, 2.3f, 0.05f), vPlank, e + new Vector3(0, 0, k == 0 ? 8 : -8), false);
                Column(f.root, "Rope Coil", f.World(P(0.3f, 0.3f)), 0.6f, 0.25f, vStraw);
                break;
            case "family":
                Box(f, "Toy Chest", P(0, 0), new Vector3(1.0f, 0.55f, 0.6f), yaw, vAwningB, 0f);
                f.Put("Ball", P(0.8f, 0.6f) + Vector3.up * 0.12f, new Vector3(0.24f, 0.24f, 0.24f), vAwningA, e, false);
                Bench(f, P(-1.4f, 0.2f), yaw, 1.6f);
                break;
            case "baker":   // the bread oven: a stone dome with its fire, the peel, loaves on the rack
                f.Put("Oven", P(0, -0.2f) + Vector3.up * 0.9f, new Vector3(2.0f, 1.8f, 1.4f), vStone, e);
                f.Put("Oven Mouth", P(0, 0.52f) + Vector3.up * 0.8f, new Vector3(0.8f, 0.6f, 0.04f), vFire, e, false);
                f.Put("Oven Dome", P(0, -0.2f) + Vector3.up * 2.0f, new Vector3(1.6f, 0.5f, 1.2f), vStone, e, false);
                f.Put("Peel", P(1.3f, 0.2f) + Vector3.up * 1.1f, new Vector3(0.3f, 2.2f, 0.05f), vPlank, e + new Vector3(0, 0, 10), false);
                for (int k = 0; k < 6; k++) f.Put("Loaf", P(-1.6f, 0.4f) + new Vector3(0, 0.5f + (k / 3) * 0.45f, 0) + q * new Vector3(0, 0, (k % 3) * 0.3f - 0.3f), new Vector3(0.3f, 0.16f, 0.22f), vStraw, e, false);
                Box(f, "Loaf Rack", P(-1.6f, 0.4f), new Vector3(0.6f, 1.2f, 1.0f), yaw, vTimber, 0f);
                break;
            case "weaver":   // the loom, with blue cloth on it, and baskets of yarn
                foreach (int sx in new[] { -1, 1 }) f.Put("Loom Post", P(sx * 0.9f, 0) + Vector3.up * 0.95f, new Vector3(0.12f, 1.9f, 0.12f), vTimber, e);
                f.Put("Loom Beam", P(0, 0) + Vector3.up * 1.85f, new Vector3(2.0f, 0.12f, 0.12f), vTimber, e, false);
                f.Put("Cloth", P(0, 0.05f) + Vector3.up * 1.2f, new Vector3(1.6f, 1.0f, 0.03f), vAwningB, e, false);
                f.Put("Loom Bench", P(0, 0.7f) + Vector3.up * 0.25f, new Vector3(1.2f, 0.5f, 0.35f), vPlank, e);
                for (int k = 0; k < 2; k++) f.Put("Yarn Basket", P(1.5f, 0.2f + k * 0.6f) + Vector3.up * 0.2f, new Vector3(0.5f, 0.4f, 0.5f), k == 0 ? vAwningA : vCloth, e, false);
                break;
            case "carpenter":
                Box(f, "Workbench", P(0, 0), new Vector3(2.0f, 0.9f, 0.8f), yaw, vPlank, 0f);
                f.Put("Saw", P(-0.5f, -0.35f) + Vector3.up * 1.7f, new Vector3(0.7f, 0.18f, 0.02f), vIron, e, false);
                f.Put("Plane", P(0.4f, 0) + Vector3.up * 0.98f, new Vector3(0.3f, 0.1f, 0.1f), vTimber, e, false);
                for (int k = 0; k < 4; k++) f.Put("Plank", P(1.4f, -0.2f) + Vector3.up * (1.0f), new Vector3(0.25f, 2.0f, 0.04f), vPlank, e + new Vector3(0, 0, 6 + k * 2), false);
                f.Put("Cradle", P(-1.4f, 0.4f) + Vector3.up * 0.3f, new Vector3(0.6f, 0.45f, 1.0f), vPlank, e);
                break;
            case "farmer":
                for (int k = 0; k < 3; k++) f.Put("Grain Sack", P(-0.8f + k * 0.6f, 0) + Vector3.up * 0.4f, new Vector3(0.5f, 0.8f, 0.45f), vCloth, e + new Vector3(0, k * 15, 0));
                f.Put("Hoe", P(1.0f, -0.3f) + Vector3.up * 0.9f, new Vector3(0.05f, 1.8f, 0.05f), vTimber, e + new Vector3(0, 0, 8), false);
                f.Put("Rake", P(1.3f, -0.3f) + Vector3.up * 0.9f, new Vector3(0.05f, 1.8f, 0.05f), vTimber, e + new Vector3(0, 0, -6), false);
                f.Put("Vegetable Basket", P(0.4f, 0.6f) + Vector3.up * 0.2f, new Vector3(0.55f, 0.4f, 0.55f), vStraw, e);
                f.Put("Vegetables", P(0.4f, 0.6f) + Vector3.up * 0.44f, new Vector3(0.45f, 0.1f, 0.45f), vGreen, e, false);
                break;
            case "widow":   // a spinning wheel and her yarn
                Column(f.root, "Spinning Wheel", f.World(P(0, 0) + Vector3.up * 0.3f), 1.0f, 0.08f, vTimber);
                f.Put("Wheel Stand", P(0, 0) + Vector3.up * 0.4f, new Vector3(0.15f, 0.8f, 0.7f), vTimber, e);
                f.Put("Yarn Basket", P(0.9f, 0.3f) + Vector3.up * 0.2f, new Vector3(0.5f, 0.4f, 0.5f), vCloth, e, false);
                Chair(f, P(-0.9f, 0.6f), yaw + 180);
                break;
            case "shepherd":
                for (int k = 0; k < 3; k++) f.Put("Fleece", P(-0.8f + k * 0.8f, -0.3f) + Vector3.up * (0.12f + k * 0.12f), new Vector3(0.9f, 0.12f, 0.7f), vPillow, e, false);
                f.Put("Crook Rack", P(1.2f, -0.3f) + Vector3.up * 1.6f, new Vector3(0.8f, 0.08f, 0.1f), vLogDark, e, false);
                f.Put("Milk Pail", P(-1.2f, 0.4f) + Vector3.up * 0.2f, new Vector3(0.35f, 0.4f, 0.35f), vTimber, e);
                break;
            case "beekeeper":
                Box(f, "Honey Bench", P(0, 0), new Vector3(1.8f, 0.85f, 0.7f), yaw, vPlank, 0f);
                for (int k = 0; k < 5; k++) f.Put("Honey Jar", P(-0.7f + k * 0.35f, 0) + Vector3.up * 1.0f, new Vector3(0.18f, 0.24f, 0.18f), vFire, e, false);
                f.Put("Smoker", P(1.2f, 0.3f) + Vector3.up * 0.25f, new Vector3(0.25f, 0.5f, 0.25f), vIron, e);
                f.Put("Hive Frames", P(-1.3f, 0.2f) + Vector3.up * 0.4f, new Vector3(0.5f, 0.8f, 0.4f), vStraw, e);
                break;
            case "miller":
                for (int k = 0; k < 4; k++) f.Put("Flour Sack", P(-1.0f + k * 0.55f, -0.1f) + Vector3.up * 0.4f, new Vector3(0.5f, 0.8f, 0.45f), vPillow, e + new Vector3(0, k * 12, 0));
                Box(f, "Scales Bench", P(1.1f, 0.1f), new Vector3(1.0f, 0.85f, 0.6f), yaw, vPlank, 0f);
                f.Put("Scales", P(1.1f, 0.1f) + Vector3.up * 1.1f, new Vector3(0.6f, 0.3f, 0.06f), vIron, e, false);
                break;
            case "smith":   // a little home forge: an anvil on its block, a tool wall, a quench bucket
                f.Put("Anvil Block", P(0, 0) + Vector3.up * 0.35f, new Vector3(0.55f, 0.7f, 0.55f), vLogDark, e);
                f.Put("Anvil", P(0, 0) + Vector3.up * 0.8f, new Vector3(0.8f, 0.22f, 0.35f), vIron, e, false);
                f.Put("Tool Board", P(0, -0.32f) + Vector3.up * 1.6f, new Vector3(1.8f, 1.0f, 0.04f), vPlank, e, false);
                for (int k = 0; k < 5; k++) f.Put("Hammer", P(-0.7f + k * 0.35f, -0.28f) + Vector3.up * 1.5f, new Vector3(0.06f, 0.6f, 0.06f), vIron, e, false);
                f.Put("Quench Bucket", P(1.1f, 0.3f) + Vector3.up * 0.25f, new Vector3(0.4f, 0.5f, 0.4f), vTimber, e);
                break;
            case "miner":   // picks and lamps on pegs, a coal scuttle, boots by the door
                for (int k = 0; k < 3; k++) f.Put("Pick", P(-0.8f + k * 0.6f, -0.3f) + Vector3.up * 1.2f, new Vector3(0.06f, 1.3f, 0.06f), vTimber, e + new Vector3(0, 0, 10 - k * 10), false);
                for (int k = 0; k < 2; k++) f.Put("Pick Head", P(-0.8f + k * 0.6f, -0.3f) + Vector3.up * 1.82f, new Vector3(0.6f, 0.08f, 0.08f), vIron, e, false);
                f.Put("Lamp", P(1.0f, -0.3f) + Vector3.up * 1.6f, new Vector3(0.18f, 0.26f, 0.18f), vLampLit, e, false);
                f.Put("Coal Scuttle", P(0.9f, 0.4f) + Vector3.up * 0.25f, new Vector3(0.5f, 0.5f, 0.4f), vIron, e);
                f.Put("Boots", P(-1.2f, 0.5f) + Vector3.up * 0.15f, new Vector3(0.4f, 0.3f, 0.35f), vDoor, e, false);
                break;
            case "armourer":   // a stand with mail on it, a bench of plates and rivets
                f.Put("Armour Stand", P(-0.9f, 0) + Vector3.up * 0.8f, new Vector3(0.12f, 1.6f, 0.12f), vTimber, e);
                f.Put("Mail Shirt", P(-0.9f, 0) + Vector3.up * 1.25f, new Vector3(0.6f, 0.75f, 0.3f), vIron, e, false);
                Box(f, "Armourer's Bench", P(0.6f, 0), new Vector3(1.6f, 0.85f, 0.7f), yaw, vPlank, 0f);
                for (int k = 0; k < 3; k++) f.Put("Plate", P(0.2f + k * 0.4f, 0) + Vector3.up * 0.9f, new Vector3(0.34f, 0.04f, 0.4f), vIron, e + new Vector3(0, k * 12, 0), false);
                break;
            default:   // builder: a tool wall and a rocking chair
                f.Put("Tool Board", P(0, -0.32f) + Vector3.up * 1.5f, new Vector3(1.8f, 1.0f, 0.04f), vPlank, e, false);
                for (int k = 0; k < 4; k++) f.Put("Tool", P(-0.6f + k * 0.4f, -0.28f) + Vector3.up * 1.5f, new Vector3(0.07f, 0.7f, 0.04f), vIron, e, false);
                Chair(f, P(0.8f, 0.6f), yaw + 200);
                break;
        }
        return P(0, 0.6f);
    }

    // Inside a home: the hall, the bedrooms, the stair (two storeys), the folk at home and the one find
    // Which plan a one-storey home gets: bedrooms behind the hall when it's deep enough, else one bedroom beside it
    static bool SideBedroom(float D, float t) => D - 2 * t < 8.0f;
    static float SideSplit(float W, float t) { float wi = W - 2 * t; return -wi / 2 + Mathf.Max(3.4f, 0.4f * wi); }

    static void Interior(Frame f, VBuilding b, float W, float D, float H, float t, float upperY, List<LuminarUsePoint> points, float doorX = 0f)
    {
        VHome home = b.home;
        float wi = W - 2 * t, di = D - 2 * t, xL = -wi / 2, xR = wi / 2, zB = -di / 2, zF = di / 2;
        bool two = b.storeys >= 2;
        var spots = new Dictionary<string, Vector3>();
        string bedL = home.bedrooms.Length > 0 ? home.bedrooms[0] : "double", bedR = home.bedrooms.Length > 1 ? home.bedrooms[1] : "single";

        f.Put("Floorboards", new Vector3(0, -0.03f, 0), new Vector3(wi, 0.1f, di), vFloorboard);
        float hallBack, hallCeil;
        if (!two && SideBedroom(D, t))
        {
            // a small home: one bedroom on the left, through a doorway at the back of the hall; the hearth on the hall's back wall
            float xP = SideSplit(W, t), hx0 = xP + 0.1f, hxC = (hx0 + xR) / 2;
            bool tight = xR - hx0 < 5.0f;   // a hall this narrow: a small table against the wall, or nobody could get past it; and the bedroom's doorway clear of the bed's foot
            Partition(f, false, xP, zB, zF, 0, H, new[] { tight ? (zB + zF) / 2 + 0.25f : zB + 1.4f });
            spots["left"] = spots["right"] = Bedroom(f, bedL, xL, xP - 0.1f, zB, zF, 0, false, -D / 2);
            spots["leftMid"] = spots["rightMid"] = new Vector3((xL + xP) / 2, 0, zF - 1.2f);
            spots["chest"] = new Vector3((xL + xP) / 2, 0.62f, zB + 2.6f);
            Hearth(f, new Vector3(hxC, 0, zB), H, true);
            Vector3 tbl = tight ? new Vector3(xR - 0.5f, 0, zF - 1.7f) : new Vector3(hxC, 0, zF - 2.3f);
            if (tight) { Table(f, tbl, 0.9f, 0.9f); Chair(f, tbl + new Vector3(-0.75f, 0, 0), 90); }
            else
            {
                Table(f, tbl, 1.6f, 1.4f);
                Chair(f, tbl + new Vector3(0, 0, -1.0f), 0); Chair(f, tbl + new Vector3(0, 0, 1.0f), 180);
                Chair(f, tbl + new Vector3(-1.15f, 0, 0), 90); Chair(f, tbl + new Vector3(1.15f, 0, 0), 270);
            }
            spots["table"] = tight ? tbl + new Vector3(-1.4f, 0, -0.9f) : tbl + new Vector3(0.8f, 0, -1.3f);
            spots["trade"] = TradeCorner(f, home.trade, new Vector3(xR - 0.6f, 0, (zB + zF) / 2 + (tight ? -0.5f : 0.4f)), 270);
            Vector3 sh = new Vector3(hx0 + 0.3f, 0, zF - 1.2f);
            Shelf(f, sh, 90);
            spots["shelf"] = sh + new Vector3(0.25f, 1.12f, 0);
            f.Put("Hearth Rug", new Vector3(hxC, 0.03f, zB + 2.2f), new Vector3(2.2f, 0.03f, 1.4f), vRugA, default, false);
            Chair(f, new Vector3(hxC + 1.4f, 0, zB + 1.9f), 225);
            spots["hearth"] = new Vector3(hxC - 1.3f, 0, zB + 1.9f);
            Barrel(f, new Vector3(xR - 0.5f, 0, zF - 0.5f));
            RoomLight(f, new Vector3(hxC, H - 0.6f, 0), Mathf.Max(xR - hx0, di) * 0.9f, 1.1f);
            f.Put("Ceiling", new Vector3(0, H + 0.06f, 0), new Vector3(wi, 0.12f, di), vCeiling, default, true, true);
            for (float bz = zB + 1.4f; bz < zF - 0.5f; bz += 2.4f)
                f.Put("Ceiling Beam", new Vector3(0, H - 0.12f, bz), new Vector3(wi, 0.24f, 0.24f), vLogDark, default, false);
            PlaceFolkAndFind(f, home, spots, tbl, upperY, false, points);
            return;
        }
        if (!two)
        {
            // one storey: the hall in front, the hearth on the middle wall, the bedrooms behind it either side of the chimney
            float zM = -0.1f * di;
            hallBack = zM; hallCeil = H;
            Hearth(f, new Vector3(0, 0, zM - 0.45f), H, true);
            Partition(f, true, zM, xL, -0.85f, 0, H, new[] { xL / 2 - 0.2f });
            Partition(f, true, zM, 0.85f, xR, 0, H, new[] { xR / 2 + 0.2f });
            Partition(f, false, 0, zB, zM - 0.5f, 0, H, new float[0]);   // between the bedrooms, into the chimney breast
            spots["left"] = Bedroom(f, bedL, xL, -0.1f, zB, zM - 0.1f, 0, true, -D / 2);
            spots["right"] = Bedroom(f, bedR, 0.1f, xR, zB, zM - 0.1f, 0, true, -D / 2);
            spots["leftMid"] = new Vector3(xL / 2 - 0.4f, 0, zM - 0.6f);
            spots["rightMid"] = new Vector3(xR / 2 + 0.4f, 0, zM - 0.6f);
            f.Put("Ceiling", new Vector3(0, H + 0.06f, 0), new Vector3(wi, 0.12f, di), vCeiling, default, true, true);
            for (float bx = xL + 1.6f; bx < xR - 0.5f; bx += 2.4f)
                f.Put("Ceiling Beam", new Vector3(bx, H - 0.12f, 0), new Vector3(0.24f, 0.24f, di), vLogDark, default, false);
        }
        else
        {
            // two storeys: the hall and the stair below (up the right wall, rising toward the front);
            // above, a sitting room at the front onto the balcony and two bedrooms at the back
            const float stairW = 1.25f, tread = 0.28f;
            int steps = Mathf.CeilToInt(upperY / 0.2f);
            float rise = upperY / steps, run = steps * tread, stairX = xR - stairW / 2;
            float stairTop = zF - 1.3f, stairFoot = stairTop - run;
            hallBack = zB; hallCeil = upperY - 0.25f;
            Hearth(f, new Vector3(0, 0, zB), upperY - 0.25f, true);
            for (int i = 0; i < steps; i++)
            {
                float top = (i + 1) * rise, z = stairFoot + (i + 0.5f) * tread;
                f.Put("Stair", new Vector3(stairX, top / 2, z), new Vector3(stairW, top, tread + 0.02f), vPlank);
            }
            f.Put("Stair Rail", new Vector3(stairX - stairW / 2 + 0.04f, upperY * 0.5f + 0.95f, (stairFoot + stairTop) / 2), new Vector3(0.07f, 0.07f, run + 0.2f), vLogDark,
                  new Vector3(-Mathf.Atan2(upperY, run) * Mathf.Rad2Deg, 0, 0), false);
            for (float bx = xL + 1.6f; bx < xR - stairW - 0.4f; bx += 2.4f)
                f.Put("Ceiling Beam", new Vector3(bx, hallCeil - 0.12f, 0), new Vector3(0.24f, 0.24f, di), vLogDark, default, false);
            // the upper floor, open over the stair
            float holeX = xR - stairW - 0.05f;
            f.Put("Upper Floor", new Vector3((xL + holeX) / 2, upperY - 0.125f, 0), new Vector3(holeX - xL, 0.25f, di), vFloorboard, default, true, true);
            f.Put("Upper Floor Back", new Vector3(stairX, upperY - 0.125f, (zB + stairFoot) / 2), new Vector3(stairW + 0.1f, 0.25f, stairFoot - zB), vFloorboard, default, true, true);
            f.Put("Upper Floor Landing", new Vector3(stairX, upperY - 0.125f, (stairTop + zF) / 2), new Vector3(stairW + 0.1f, 0.25f, zF - stairTop), vFloorboard, default, true, true);
            f.Put("Stairwell Rail", new Vector3(holeX - 0.05f, upperY + 0.5f, (stairFoot + stairTop) / 2 - 0.4f), new Vector3(0.08f, 1.0f, run - 0.8f), vLogDark);
            f.Put("Stairwell Rail Back", new Vector3(stairX, upperY + 0.5f, stairFoot - 0.05f), new Vector3(stairW, 1.0f, 0.08f), vLogDark);
            // upstairs rooms
            float zU = stairFoot - 0.25f;
            Partition(f, true, zU, xL, xR, upperY, H - upperY, new[] { xL / 2, xR / 2 - 0.3f });
            Partition(f, false, 0, zB, zU - 0.1f, upperY, H - upperY, new float[0]);
            spots["left"] = Bedroom(f, bedL, xL, -0.1f, zB, zU - 0.1f, upperY, true, -D / 2);
            spots["right"] = Bedroom(f, bedR, 0.1f, xR, zB, zU - 0.1f, upperY, true, -D / 2);
            spots["leftMid"] = new Vector3(xL / 2, upperY, zU - 0.7f);
            spots["rightMid"] = new Vector3(xR / 2 - 0.3f, upperY, zU - 0.7f);
            // the sitting room: a settle, a chest, a table by the balcony door
            Bench(f, new Vector3(xL + 0.6f, upperY, (zU + zF) / 2), 90, 2.0f);
            Box(f, "Sitting Table", new Vector3(xL + 1.6f, upperY, (zU + zF) / 2), new Vector3(0.9f, 0.6f, 0.9f), 0, vTimber, 0f);
            Box(f, "Linen Chest", new Vector3(0.6f, upperY, zU + 0.5f), new Vector3(1.2f, 0.6f, 0.6f), 0, vTimber, 0f);
            f.Put("Sitting Rug", new Vector3(xL + 2.0f, upperY + 0.03f, (zU + zF) / 2), new Vector3(2.6f, 0.03f, 2.0f), vRugA, default, false);
            spots["sitting"] = new Vector3(xL + 2.4f, upperY, (zU + zF) / 2);
            RoomLight(f, new Vector3(-1f, upperY + 2.6f, (zU + zF) / 2), 7f, 0.9f);
            f.Put("Ceiling", new Vector3(0, H + 0.06f, 0), new Vector3(wi, 0.12f, di), vCeiling, default, true, true);
        }

        // the hall: table and chairs on the left, the trade's corner by the front wall on the right (left, past the stair), a shelf,
        // a cupboard, a rug before the hearth and a chair by it
        float hallMidZ = (hallBack + zF) / 2;
        Vector3 table = new Vector3(xL + 2.4f, 0, hallMidZ + 0.4f);
        Table(f, table, 1.8f, 1.6f);
        Chair(f, table + new Vector3(0, 0, -1.0f), 0);
        Chair(f, table + new Vector3(0, 0, 1.0f), 180);
        Chair(f, table + new Vector3(-1.2f, 0, 0), 90);
        Chair(f, table + new Vector3(1.2f, 0, 0), 270);
        spots["table"] = table + new Vector3(0.9f, 0, -1.3f);
        float tradeX = two ? xL + 2.6f : xR - 1.5f;   // never in front of the door
        bool tradeOnSide = !two && Mathf.Abs(tradeX - doorX) < 2.0f;
        spots["trade"] = tradeOnSide ? TradeCorner(f, home.trade, new Vector3(xR - 0.6f, 0, zF - 2.2f), 270)
                                     : TradeCorner(f, home.trade, new Vector3(tradeX, 0, zF - 0.6f), 180);
        bool shelfLeft = two || tradeOnSide;
        Vector3 shelfAt = two ? new Vector3(xL + 0.3f, 0, hallBack + 1.4f) : shelfLeft ? new Vector3(xL + 0.3f, 0, hallMidZ) : new Vector3(xR - 0.3f, 0, hallMidZ);
        Shelf(f, shelfAt, shelfLeft ? 90 : 270);
        spots["shelf"] = shelfAt + new Vector3(shelfLeft ? 0.25f : -0.25f, 1.12f, 0);
        Box(f, "Cupboard", new Vector3(xL + 0.35f, 0, zF - 1.2f), new Vector3(0.6f, 1.9f, 1.0f), 90, vTimber, 0f);
        Vector3 chest = new Vector3(two ? xL + 0.5f : xR - 0.5f, 0, two ? hallMidZ - 0.6f : hallBack + 1.0f);
        Box(f, "Chest", chest, new Vector3(1.1f, 0.6f, 0.65f), two ? 90 : 270, vTimber, 0f);
        spots["chest"] = chest + Vector3.up * 0.62f;
        float hz = two ? zB + 1.0f : hallBack + 1.0f;
        f.Put("Hearth Rug", new Vector3(0, 0.03f, hz + 1.2f), new Vector3(2.6f, 0.03f, 1.6f), vRugA, default, false);
        Chair(f, new Vector3(1.4f, 0, hz + 0.9f), 225);
        spots["hearth"] = new Vector3(-1.3f, 0, hz + 0.9f);
        Barrel(f, two ? new Vector3(xR - 1.9f, 0, zF - 0.5f) : new Vector3(xL + 1.4f, 0, zF - 0.5f));
        RoomLight(f, new Vector3(xL + 2.4f, hallCeil - 0.6f, hallMidZ), Mathf.Max(wi, zF - hallBack) * 0.9f, 1.1f);

        PlaceFolkAndFind(f, home, spots, table, upperY, two, points);
    }

    static void PlaceFolkAndFind(Frame f, VHome home, Dictionary<string, Vector3> spots, Vector3? tableAt, float upperY, bool two, List<LuminarUsePoint> points)
    {
        Vector3 table = tableAt ?? (spots.ContainsKey("table") ? spots["table"] + new Vector3(-0.8f, 0, 1.3f) : Vector3.zero);
        // the folk at home
        if (home.folk != null)
            foreach (VHomeFolk who in home.folk)
            {
                if (!spots.TryGetValue(who.at ?? "hearth", out Vector3 p)) p = spots["hearth"];
                if ((who.at == "left" || who.at == "right") && spots.TryGetValue(who.at + "Mid", out Vector3 mid)) p = mid;   // standing in the room, just inside the door
                var folk = new VFolk { name = who.name, look = who.look, lines = who.lines, talk = who.talk };
                float fy = who.at == "left" || who.at == "right" || who.at == "sitting" ? p.y : 0f;   // the floor they stand on
                var person = Person(f.root, folk, f.World(new Vector3(p.x, fy, p.z)), f.root.eulerAngles.y, false);
                if (who.talk != null && who.talk.Length > 0)   // what they say depends on what has happened (Farmer Eli's wheat for Eldan's trial)
                { var ft = person.gameObject.AddComponent<LuminarFlagTalk>(); ft.stages = who.talk; ft.place = villageNow; person.flagTalk = ft; }
                points.Add(person);
            }

        // the one thing worth a look, where it was left
        VHomeFind fd = home.find;
        if (fd != null && fd.lines != null && fd.lines.Length > 0)
        {
            if (!spots.TryGetValue(fd.at ?? "shelf", out Vector3 p)) p = spots["shelf"];
            bool onSomething = fd.at == "shelf" || fd.at == "chest";
            float floorY = p.y > upperY * 0.5f && fd.at != "shelf" && fd.at != "chest" ? upperY : 0f;
            Vector3 top;
            if (onSomething) top = p;
            else if (fd.at == "left" || fd.at == "right") top = new Vector3(p.x, floorY + 0.68f, p.z);      // on the bedside table / desk
            else if (fd.at == "table") top = table + Vector3.up * 0.9f + new Vector3(0.4f, 0, 0.2f);
            else
            {
                f.Put("Find Stand", new Vector3(p.x, floorY + 0.4f, p.z), new Vector3(0.6f, 0.8f, 0.5f), vTimber);
                top = new Vector3(p.x, floorY + 0.8f, p.z);
            }
            FindItem(f, fd.kind, top);
            var go = new GameObject("Find: " + fd.who);
            go.transform.SetParent(f.root, false);
            go.transform.localPosition = new Vector3(top.x, two && top.y >= upperY - 0.01f ? upperY : 0f, top.z) + new Vector3(0, 0, 0.7f);
            var find = go.AddComponent<LuminarFind>();
            find.id = "hv:" + home.id; find.who = fd.who; find.lines = fd.lines; find.journal = fd.journal; find.give = fd.give;
            var use = go.AddComponent<LuminarUsePoint>();
            use.action = LuminarUsePoint.ActionKind.Find; use.label = fd.who; use.find = find; use.reach = 2.0f;
            points.Add(use);
        }
    }

    static void Box(Frame f, string name, Vector3 at, Vector3 size, float yaw, Material m, float lift)
        => f.Put(name, at + Vector3.up * (size.y / 2 + lift), size, m, new Vector3(0, yaw, 0));

    static void Table(Frame f, Vector3 p, float cx, float cz)
    {
        float w = Mathf.Min(cx * 1.02f, 1.8f), d = Mathf.Min(cz * 0.75f, 1.1f);
        f.Put("Table Top", p + Vector3.up * 0.86f, new Vector3(w, 0.08f, d), vTimber);
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
                f.Put("Table Leg", p + new Vector3(sx * (w / 2 - 0.1f), 0.41f, sz * (d / 2 - 0.1f)), new Vector3(0.09f, 0.82f, 0.09f), vLogDark, default, false);
        f.Put("Bread", p + Vector3.up * 0.97f, new Vector3(0.3f, 0.14f, 0.2f), vStraw, new Vector3(0, 20, 0), false);
    }

    static void Chair(Frame f, Vector3 p, float yaw)
    {
        Quaternion q = Quaternion.Euler(0, yaw, 0);
        f.Put("Chair Seat", p + Vector3.up * 0.47f, new Vector3(0.48f, 0.06f, 0.48f), vPlank, new Vector3(0, yaw, 0));
        f.Put("Chair Back", p + q * new Vector3(0, 0.85f, -0.22f), new Vector3(0.48f, 0.7f, 0.06f), vPlank, new Vector3(0, yaw, 0), false);
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
                f.Put("Chair Leg", p + q * new Vector3(sx * 0.2f, 0.22f, sz * 0.2f), new Vector3(0.05f, 0.44f, 0.05f), vLogDark, new Vector3(0, yaw, 0), false);
    }

    static void Bed(Frame f, Vector3 head, float yaw, float cz)
    {
        Quaternion q = Quaternion.Euler(0, yaw, 0);
        float len = 2.15f;
        Vector3 mid = head + q * new Vector3(0, 0, len / 2 - 0.45f);
        f.Put("Bed Frame", mid + Vector3.up * 0.25f, new Vector3(1.2f, 0.5f, len), vTimber, new Vector3(0, yaw, 0));
        f.Put("Blanket", mid + q * new Vector3(0, 0.54f, 0.25f), new Vector3(1.22f, 0.1f, len - 0.6f), vBlanket, new Vector3(0, yaw, 0), false);
        f.Put("Pillow", head + q * new Vector3(0, 0.56f, -0.2f), new Vector3(0.8f, 0.14f, 0.38f), vPillow, new Vector3(0, yaw, 0), false);
        f.Put("Headboard", head + q * new Vector3(0, 0.6f, -0.47f), new Vector3(1.25f, 1.2f, 0.1f), vLogDark, new Vector3(0, yaw, 0));
    }

    static void Shelf(Frame f, Vector3 p, float yaw)
    {
        Quaternion q = Quaternion.Euler(0, yaw, 0);
        f.Put("Shelf", p + Vector3.up * 1.0f, new Vector3(1.2f, 2.0f, 0.4f), vTimber, new Vector3(0, yaw, 0));
        for (int k = 0; k < 3; k++)
        {
            float y = 0.55f + k * 0.55f;
            f.Put("Shelf Board", p + q * new Vector3(0, y, 0.12f), new Vector3(1.1f, 0.04f, 0.3f), vLogDark, new Vector3(0, yaw, 0), false);
            f.Put(k == 1 ? "Jars" : "Books", p + q * new Vector3(-0.2f + k * 0.15f, y + 0.15f, 0.12f), new Vector3(0.5f, 0.26f, 0.22f), k == 1 ? vCloth : vBook, new Vector3(0, yaw, 0), false);
        }
    }

    // a stone fireplace against the back wall, the fire lit; the chimney breast runs up through the room
    static void Hearth(Frame f, Vector3 back, float roomH, bool fire)
    {
        Vector3 c = back + new Vector3(0, 0, 0.45f);
        f.Put("Hearth Breast", c + new Vector3(0, roomH / 2, -0.05f), new Vector3(1.5f, roomH, 0.8f), vHearthStone);
        if (!fire) return;
        f.Put("Hearth Surround", c + new Vector3(0, 0.75f, 0.42f), new Vector3(2.2f, 1.5f, 0.3f), vHearthStone);
        f.Put("Firebox", c + new Vector3(0, 0.5f, 0.58f), new Vector3(1.1f, 0.9f, 0.04f), vGlass, default, false);
        f.Put("Mantel", c + new Vector3(0, 1.55f, 0.5f), new Vector3(2.4f, 0.12f, 0.45f), vTimber);
        f.Put("Hearthstone", c + new Vector3(0, 0.03f, 1.0f), new Vector3(2.2f, 0.06f, 0.9f), vHearthStone, default, false);
        f.Put("Fire", c + new Vector3(0, 0.32f, 0.62f), new Vector3(0.6f, 0.4f, 0.25f), vFire, default, false);
        var lg = new GameObject("Hearth Fire").AddComponent<Light>();
        lg.transform.SetParent(f.root, false);
        lg.transform.localPosition = c + new Vector3(0, 0.6f, 1.1f);
        lg.type = LightType.Point; lg.range = 7f; lg.intensity = 1.8f; lg.color = new Color(1f, 0.6f, 0.3f); lg.shadows = LightShadows.None;
    }

    // the find on its stand (browser findProp)
    static void FindItem(Frame f, string kind, Vector3 top)
    {
        switch (kind)
        {
            case "dove": f.Put("Dove", top + Vector3.up * 0.1f, new Vector3(0.14f, 0.14f, 0.3f), vPillow, default, false); f.Put("Dove Head", top + new Vector3(0, 0.2f, 0.12f), new Vector3(0.1f, 0.1f, 0.1f), vPillow, default, false); break;
            case "stave": f.Put("Stave", top + Vector3.up * 0.03f, new Vector3(0.14f, 0.04f, 0.7f), vPlank, new Vector3(0, 20, 0), false); break;
            case "book": case "log": f.Put("Book", top + Vector3.up * 0.04f, new Vector3(0.34f, 0.07f, 0.26f), kind == "book" ? vBook : vAwningB, default, false); f.Put("Pages", top + Vector3.up * 0.09f, new Vector3(0.3f, 0.02f, 0.24f), vPillow, default, false); break;
            case "basket": f.Put("Basket", top + Vector3.up * 0.12f, new Vector3(0.4f, 0.24f, 0.4f), vStraw, default, false); f.Put("Basket Cloth", top + Vector3.up * 0.25f, new Vector3(0.36f, 0.03f, 0.36f), vCloth, default, false); break;
            case "slate": f.Put("Slate", top + Vector3.up * 0.02f, new Vector3(0.44f, 0.03f, 0.32f), vGlass, default, false); break;
            case "pouch": f.Put("Pouch", top + Vector3.up * 0.1f, new Vector3(0.2f, 0.2f, 0.2f), vDoor, default, false); break;
            case "crock": f.Put("Crock", top + Vector3.up * 0.13f, new Vector3(0.3f, 0.26f, 0.3f), vCloth, default, false); f.Put("Flask", top + new Vector3(0.24f, 0.1f, 0), new Vector3(0.08f, 0.2f, 0.08f), vDaylight, default, false); break;
            case "boat": f.Put("Model Boat", top + Vector3.up * 0.05f, new Vector3(0.12f, 0.08f, 0.4f), vDoor, default, false); f.Put("Sail", top + new Vector3(0, 0.22f, 0.02f), new Vector3(0.02f, 0.3f, 0.18f), vCloth, default, false); break;
            case "loaf": f.Put("Loaf", top + Vector3.up * 0.09f, new Vector3(0.36f, 0.18f, 0.36f), vStraw, default, false); f.Put("Loaf Cloth", top + Vector3.up * 0.01f, new Vector3(0.5f, 0.02f, 0.5f), vCloth, default, false); break;
            case "cloth": f.Put("Folded Cloth", top + Vector3.up * 0.06f, new Vector3(0.4f, 0.12f, 0.3f), vAwningB, default, false); break;
            case "cradle": f.Put("Toy Rocker", top + Vector3.up * 0.08f, new Vector3(0.4f, 0.16f, 0.2f), vPlank, default, false); break;
            case "seed": f.Put("Seed Bag", top + Vector3.up * 0.12f, new Vector3(0.26f, 0.24f, 0.22f), vCloth, default, false); break;
            case "chair": f.Put("Carved Cup", top + Vector3.up * 0.08f, new Vector3(0.12f, 0.16f, 0.12f), vTimber, default, false); break;
            case "crook": f.Put("Crook", top + Vector3.up * 0.04f, new Vector3(0.06f, 0.06f, 0.6f), vTimber, default, false); f.Put("Oil Flask", top + new Vector3(0.15f, 0.1f, 0), new Vector3(0.08f, 0.18f, 0.08f), vDaylight, default, false); break;
            case "honey": f.Put("Honey Jar", top + Vector3.up * 0.12f, new Vector3(0.2f, 0.24f, 0.2f), vFire, default, false); break;
            case "hammer": f.Put("Hammer Head", top + Vector3.up * 0.05f, new Vector3(0.22f, 0.09f, 0.09f), vIron, default, false); f.Put("Hammer Handle", top + new Vector3(0, 0.04f, 0.2f), new Vector3(0.05f, 0.05f, 0.4f), vTimber, default, false); break;
            case "lamp": f.Put("Collier's Lamp", top + Vector3.up * 0.13f, new Vector3(0.16f, 0.26f, 0.16f), vLampLit, default, false); break;
            case "ingot": f.Put("Iron Bar", top + Vector3.up * 0.05f, new Vector3(0.5f, 0.08f, 0.12f), vIron, default, false); f.Put("Oiled Cloth", top + Vector3.up * 0.01f, new Vector3(0.6f, 0.02f, 0.3f), vCloth, default, false); break;
            case "bellows": f.Put("Hand Bellows", top + Vector3.up * 0.06f, new Vector3(0.26f, 0.1f, 0.5f), vDoor, default, false); break;
            case "helm": f.Put("Breastplate", top + Vector3.up * 0.14f, new Vector3(0.44f, 0.28f, 0.2f), vIron, default, false); break;
            case "pick": f.Put("Pick", top + Vector3.up * 0.04f, new Vector3(0.06f, 0.06f, 0.8f), vTimber, default, false); f.Put("Pick Head", top + new Vector3(0, 0.05f, 0.4f), new Vector3(0.5f, 0.07f, 0.07f), vIron, default, false); break;
            case "net": f.Put("Folded Net", top + Vector3.up * 0.07f, new Vector3(0.5f, 0.14f, 0.4f), vStraw, default, false); f.Put("Float", top + new Vector3(0.2f, 0.17f, 0), new Vector3(0.12f, 0.12f, 0.12f), vAwningA, default, false); break;
            case "rope": f.Put("Rope Coil", top + Vector3.up * 0.08f, new Vector3(0.44f, 0.16f, 0.44f), vStraw, default, false); f.Put("Cork Ring", top + new Vector3(0, 0.2f, 0), new Vector3(0.3f, 0.06f, 0.3f), vAwningA, default, false); break;
            case "wheat": f.Put("Wheat Sheaf", top + Vector3.up * 0.2f, new Vector3(0.14f, 0.4f, 0.14f), vStraw, default, false); break;
            default: f.Put("Keepsake", top + Vector3.up * 0.06f, new Vector3(0.2f, 0.12f, 0.2f), vTimber, default, false); break;
        }
    }

    // ---------- the Hearth & Home Inn (browser V293) ----------
    // Half-timbered over a fieldstone ground floor, the upper storey jettied out front and back, a steep side-gabled roof,
    // the inglenook's chimney up the left gable. Downstairs: the common room (inglenook, trestle tables, the panelled bar
    // with its barrels, herbs hung from the beams); upstairs: three guest rooms over the river, the middle one yours to rest in.
    // Behind, a terrace on posts over the riverbank. +z faces the square; -z the river.
    static void Inn(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer, List<LuminarUsePoint> points)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.15f);
        float W = b.w, D = b.d, t = 0.5f, up = 4.17f, H = 8.2f, jetty = 0.6f, tu = 0.3f;
        float wi = W - 2 * t, di = D - 2 * t, xL = -wi / 2, xR = wi / 2, zB = -di / 2, zF = di / 2;
        const float doorW = 1.6f, doorH = 2.9f;
        bool desert = b.style == "adobe";   // the Oasis Rest: mud plaster, no jetty timbers, a flat roof you could sit out on, a wind-catcher
        if (desert && dAdobe == null) DesertMaterials();
        Material stone = desert ? dAdobe : vStone, frameM = vLogDark, vPlaster = desert ? dAdobe : LuminarSceneBuilder.vPlaster;
        f.innerPane = t + 0.02f;

        // ground floor: fieldstone, open at the front door and the terrace door
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Wall Side", new Vector3(s * (W / 2 - t / 2), up / 2, 0), new Vector3(t, up, D), stone, default, true, true);
            float side = (W - doorW) / 2;
            foreach (float z in new[] { D / 2 - t / 2, -D / 2 + t / 2 })
                f.Put("Wall", new Vector3(s * (doorW / 2 + side / 2), up / 2, z), new Vector3(side, up, t), stone, default, true, true);
        }
        foreach (float z in new[] { D / 2 - t / 2, -D / 2 + t / 2 })
            f.Put("Wall Over Door", new Vector3(0, (doorH + up) / 2, z), new Vector3(doorW, up - doorH, t), stone, default, true, true);
        f.Put("Floor", new Vector3(0, -0.03f, 0), new Vector3(wi, 0.1f, di), vFloorboard);
        SwingDoor(f, new Vector3(0, 0, D / 2 - t / 2), doorW, doorH, t);
        // the terrace door stands open (summer)
        f.Put("Terrace Door", new Vector3(-doorW / 2 + 0.1f, doorH / 2, -D / 2 - 0.65f), new Vector3(0.08f, doorH - 0.05f, doorW - 0.1f), vDoor, default, false);
        Window(f, new Vector3(-4.6f, 2.0f, D / 2), 0, true, true);
        Window(f, new Vector3(-4.6f, 2.0f, -D / 2), 180, true, false);
        Window(f, new Vector3(4.6f, 2.0f, -D / 2), 180, true, false);
        Window(f, new Vector3(W / 2, 2.0f, -2.0f), 90, true, false);

        // upper storey: plaster between dark timbers, jettied out front and back
        float Du = D + 2 * jetty, upH = H - up;
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Jetty Soffit", new Vector3(0, up - 0.12f, s * (D / 2 + jetty / 2)), new Vector3(W, 0.24f, jetty), vFloorboard, default, true, true);
            f.Put("Upper Side", new Vector3(s * (W / 2 - tu / 2), up + upH / 2, 0), new Vector3(tu, upH, Du), vPlaster, default, true, true);
            f.Put("Upper Wall", new Vector3(0, up + upH / 2, s * (Du / 2 - tu / 2)), new Vector3(W, upH, tu), vPlaster, default, true, true);
            f.Put("Jetty Beam", new Vector3(0, up - 0.2f, s * (Du / 2 - 0.1f)), new Vector3(W + 0.2f, 0.3f, 0.3f), frameM, default, false);
            for (int k = 0; k < 4; k++)   // brackets under the jetty
                f.Put("Jetty Bracket", new Vector3(-W / 2 + 1.5f + k * (W - 3f) / 3f, up - 0.55f, s * (D / 2 + 0.25f)), new Vector3(0.18f, 0.6f, 0.5f), frameM, new Vector3(s * 30, 0, 0), false);
        }
        // the timber frame: posts, rails, braces on the long walls; posts on the gables
        foreach (int s in new[] { -1, 1 })
        {
            if (desert) { for (float x = -4.6f; x <= 4.7f; x += 4.6f) Window(f, new Vector3(x, up + 2.0f, s * (D / 2 + jetty)), s > 0 ? 0 : 180, true, false); continue; }
            float z = s * (Du / 2 + 0.01f);
            for (float x = -W / 2; x <= W / 2 + 0.01f; x += W / 6f)
                f.Put("Post", new Vector3(x, up + upH / 2, z), new Vector3(0.22f, upH, 0.06f), frameM, default, false);
            foreach (float y in new[] { up + 0.15f, up + upH * 0.5f, H - 0.15f })
                f.Put("Rail", new Vector3(0, y, z), new Vector3(W, 0.18f, 0.06f), frameM, default, false);
            foreach (int e in new[] { -1, 1 })
                f.Put("Brace", new Vector3(e * (W / 2 - W / 12f), up + upH * 0.25f, z), new Vector3(0.16f, upH * 0.62f, 0.05f), frameM, new Vector3(0, 0, e * 35), false);
            for (float x = -4.6f; x <= 4.7f; x += 4.6f) Window(f, new Vector3(x, up + 2.0f, s * Du / 2), s > 0 ? 0 : 180, true, s > 0);
        }
        if (!desert) foreach (int s in new[] { -1, 1 })
            for (float zz = -Du / 2; zz <= Du / 2 + 0.01f; zz += Du / 4f)
                f.Put("Gable Post", new Vector3(s * (W / 2 + 0.01f), up + upH / 2, zz), new Vector3(0.06f, upH, 0.22f), frameM, default, false);

        // roof: side-gabled, the ridge along the inn, shingled; the chimney up the left gable
        float rise = Du * 0.55f;
        if (desert)
        {
            f.Put("Flat Roof", new Vector3(0, H + 0.1f, 0), new Vector3(W, 0.2f, Du), dAdobeDark, default, true, true);
            foreach (int s in new[] { -1, 1 })
            {
                f.Put("Parapet", new Vector3(0, H + 0.55f, s * (Du / 2 - 0.15f)), new Vector3(W, 0.7f, 0.3f), dAdobe);
                f.Put("Parapet", new Vector3(s * (W / 2 - 0.15f), H + 0.55f, 0), new Vector3(0.3f, 0.7f, Du), dAdobe);
            }
            if (dVent == null) { dTurqDark = Matte("Desert Turquoise Dark", new Color(0.10f, 0.45f, 0.46f)); dClay = Matte("Desert Clay Pot", new Color(0.70f, 0.40f, 0.24f)); dVent = Matte("Wind Vent Dark", new Color(0.18f, 0.13f, 0.09f)); }
            WindCatcher(f, new Vector3(-W / 2 + 1.2f, H, -Du / 2 + 1.2f));
            for (int k = 0; k < 6; k++) f.Put("Viga", new Vector3(-W / 2 + W * (k + 0.5f) / 6, H - 0.35f, Du / 2 + 0.22f), new Vector3(0.2f, 0.2f, 0.45f), vLogDark, default, false);
            f.Put("Roof Canopy", new Vector3(W * 0.15f, H + 2.3f, 0.6f), new Vector3(4.2f, 0.06f, 3.0f), dAwnA, new Vector3(0, 0, 3), false);
            foreach (int cpx in new[] { -1, 1 }) foreach (int cpz in new[] { -1, 1 }) f.Put("Canopy Pole", new Vector3(W * 0.15f + cpx * 1.9f, H + 1.2f, 0.6f + cpz * 1.3f), new Vector3(0.08f, 2.2f, 0.08f), vTimber, default, false);
        }
        else {
        Gable(f, "Gables", H, W, rise, Du, vPlaster, false);
        Roof(f, H, rise, W, Du, 0.7f, vShingle, false);
        f.Put("Chimney", new Vector3(-W / 2 - 0.55f, (H + rise + 1.6f) / 2, 0), new Vector3(1.6f, H + rise + 1.6f, 2.2f), vDarkStone);
        // dormers over the front
        foreach (int s in new[] { -1, 1 })
        {
            Vector3 dp = new Vector3(s * 3.4f, H + rise * 0.35f, Du / 2 - rise * 0.35f / Mathf.Tan(Mathf.Atan2(rise, Du / 2)) + 0.6f);
            f.Put("Dormer", dp, new Vector3(1.8f, 1.6f, 1.6f), vPlaster, default, false);
            f.Put("Dormer Roof", dp + new Vector3(0, 1.0f, 0), new Vector3(2.2f, 0.16f, 1.9f), vShingle, new Vector3(-8, 0, 0), false);
            f.Put("Dormer Window", dp + new Vector3(0, 0, 0.81f), new Vector3(0.9f, 0.9f, 0.04f), vGlass, default, false);
        }
        }

        // the front: benches either side of the door, lanterns, the hanging sign on its bracket
        foreach (int s in new[] { -1, 1 })
        {
            Bench(f, new Vector3(s * 3.0f, 0, D / 2 + 0.6f), 0, 2.0f);
            Lantern(f, new Vector3(s * (doorW / 2 + 0.35f), 2.7f, D / 2 + 0.15f));
        }
        f.Put("Sign Bracket", new Vector3(-W / 2 + 1.0f, up + 0.5f, Du / 2 + 0.7f), new Vector3(0.1f, 0.1f, 1.4f), vIron, default, false);
        f.Put("Sign", new Vector3(-W / 2 + 1.0f, up - 0.1f, Du / 2 + 1.2f), new Vector3(0.06f, 0.9f, 1.1f), vPlank, default, false);
        f.Put("Sign Flame", new Vector3(-W / 2 + 0.96f, up - 0.1f, Du / 2 + 1.2f), new Vector3(0.04f, 0.35f, 0.22f), vFire, default, false);
        f.Put("Sign Roof", new Vector3(-W / 2 + 0.9f, up - 0.2f, Du / 2 + 1.2f), new Vector3(0.05f, 0.3f, 0.6f), vTerracotta, new Vector3(45, 0, 0), false);

        // the terrace over the riverbank, on posts
        float tz0 = -D / 2, tz1 = -D / 2 - 4.0f;
        f.Put("Terrace", new Vector3(0, -0.07f, (tz0 + tz1) / 2), new Vector3(W, 0.14f, tz0 - tz1), vPlank);
        for (float x = -W / 2 + 0.3f; x <= W / 2; x += W / 5f)
            foreach (float z in new[] { tz0 - 1.5f, tz1 + 0.2f })
                f.Put("Terrace Post", new Vector3(x, -1.8f, z), new Vector3(0.28f, 3.4f, 0.28f), vLogDark, default, false);
        f.Put("Terrace Rail", new Vector3(0, 1.0f, tz1 + 0.08f), new Vector3(W, 0.1f, 0.1f), vLogDark);
        foreach (int s in new[] { -1, 1 })
            f.Put("Terrace Rail", new Vector3(s * (W / 2 - 0.05f), 1.0f, (tz0 + tz1) / 2), new Vector3(0.1f, 0.1f, tz0 - tz1), vLogDark);
        for (float x = -W / 2 + 0.1f; x <= W / 2; x += 1.2f)
            f.Put("Baluster", new Vector3(x, 0.5f, tz1 + 0.08f), new Vector3(0.07f, 1.0f, 0.07f), vLogDark, default, false);
        foreach (int s in new[] { -1, 1 })
        {
            Vector3 tb = new Vector3(s * 4.2f, 0, (tz0 + tz1) / 2 - 0.2f);
            Table(f, tb, 1.6f, 1.2f);
            Bench(f, tb + new Vector3(0, 0, 0.85f), 180, 1.6f);
            Bench(f, tb + new Vector3(0, 0, -0.85f), 0, 1.6f);
            f.Put("Terrace Lamp Post", new Vector3(s * (W / 2 - 0.3f), 1.2f, tz1 + 0.3f), new Vector3(0.14f, 2.4f, 0.14f), vIron);
            Lantern(f, new Vector3(s * (W / 2 - 0.3f), 2.5f, tz1 + 0.3f));
        }

        // ---- inside: the common room ----
        // the inglenook on the left wall: a deep stone hearth, a crane and cauldron, a mantel of pewter, settles either side
        float ix = xL + 0.7f;
        f.Put("Inglenook", new Vector3(xL + 0.25f, up / 2, 0), new Vector3(0.9f, up, 3.6f), vHearthStone);
        f.Put("Inglenook Arch", new Vector3(ix + 0.35f, 2.4f, 0), new Vector3(0.5f, 0.5f, 3.4f), vHearthStone);
        f.Put("Mantel", new Vector3(ix + 0.55f, 2.75f, 0), new Vector3(0.5f, 0.12f, 3.8f), vTimber);
        for (int k = 0; k < 5; k++) f.Put("Pewter", new Vector3(ix + 0.6f, 2.95f, -1.4f + k * 0.7f), new Vector3(0.18f, 0.26f, 0.18f), Matte("Interior Pewter", new Color(0.62f, 0.63f, 0.66f)), default, false);
        f.Put("Inglenook Fire", new Vector3(ix + 0.2f, 0.35f, 0), new Vector3(0.6f, 0.5f, 1.0f), vFire, default, false);
        f.Put("Cauldron", new Vector3(ix + 0.35f, 0.8f, 0.5f), new Vector3(0.6f, 0.5f, 0.6f), vIron, default, false);
        f.Put("Crane", new Vector3(ix + 0.35f, 1.4f, 0.5f), new Vector3(0.06f, 0.06f, 0.9f), vIron, default, false);
        f.Put("Hearthstone", new Vector3(ix + 1.2f, 0.03f, 0), new Vector3(1.4f, 0.06f, 3.6f), vHearthStone, default, false);
        var fire = new GameObject("Inglenook Light").AddComponent<Light>();
        fire.transform.SetParent(f.root, false); fire.transform.localPosition = new Vector3(ix + 1.2f, 1.0f, 0);
        fire.type = LightType.Point; fire.range = 9f; fire.intensity = 2.2f; fire.color = new Color(1f, 0.58f, 0.28f); fire.shadows = LightShadows.None;
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Settle", new Vector3(ix + 1.8f, 0.45f, s * 2.4f), new Vector3(1.6f, 0.9f, 0.5f), vTimber, new Vector3(0, 0, 0));
            f.Put("Settle Back", new Vector3(ix + 1.8f, 1.1f, s * 2.65f), new Vector3(1.6f, 1.4f, 0.08f), vTimber);
        }
        // trestle tables down the middle, with benches
        foreach (float tzz in new[] { -2.0f, 1.4f })
        {
            Vector3 tp = new Vector3(-1.2f, 0, tzz);
            f.Put("Trestle Top", tp + Vector3.up * 0.82f, new Vector3(3.6f, 0.09f, 1.0f), vTimber);
            foreach (int s in new[] { -1, 1 })
            {
                f.Put("Trestle", tp + new Vector3(s * 1.4f, 0.4f, 0), new Vector3(0.12f, 0.8f, 0.8f), vLogDark, default, false);
                Bench(f, tp + new Vector3(0, 0, s * 0.8f), s > 0 ? 180 : 0, 3.4f);
            }
            for (int k = 0; k < 3; k++) f.Put("Tankard", tp + new Vector3(-1.0f + k * 1.0f, 0.95f, (k % 2) * 0.2f), new Vector3(0.12f, 0.18f, 0.12f), Matte("Interior Pewter", new Color(0.62f, 0.63f, 0.66f)), default, false);
        }
        // a small table in the back corner by the window: the stranger's
        Vector3 corner = new Vector3(xL + 2.6f, 0, zB + 0.9f);
        Box(f, "Corner Table", corner, new Vector3(0.9f, 0.75f, 0.9f), 0, vTimber, 0f);
        Chair(f, corner + new Vector3(0.8f, 0, 0), 270);
        f.Put("Candle", corner + new Vector3(0, 0.85f, 0), new Vector3(0.07f, 0.16f, 0.07f), vLampLit, default, false);
        // the panelled bar along the right wall, barrels on their rack behind, mugs on the shelf
        float barX = xR - 2.1f, barZ0 = zB + 0.8f, barZ1 = Mathf.Min(2.4f, zF - 2.6f);   // room to walk between its end and the stair
        f.Put("Bar", new Vector3(barX, 0.55f, (barZ0 + barZ1) / 2), new Vector3(0.6f, 1.1f, barZ1 - barZ0), vTimber);
        f.Put("Bar Top", new Vector3(barX, 1.13f, (barZ0 + barZ1) / 2), new Vector3(0.8f, 0.07f, barZ1 - barZ0 + 0.2f), vLogDark);
        for (float z = barZ0 + 1.0f; z < barZ1 - 0.3f; z += 1.35f)   // stools along it: sit up at the bar with a drink
        {
            f.Put("Stool", new Vector3(barX - 0.72f, 0.58f, z), new Vector3(0.36f, 0.07f, 0.36f), vPlank, new Vector3(0, 90, 0), false);
            foreach (int lx in new[] { -1, 1 }) foreach (int lz in new[] { -1, 1 }) f.Put("Stool Leg", new Vector3(barX - 0.72f + lx * 0.12f, 0.275f, z + lz * 0.12f), new Vector3(0.05f, 0.55f, 0.05f), vTimber, default, false);
        }
        for (float z = barZ0 + 0.4f; z < barZ1; z += 0.8f)
        {
            f.Put("Barrel Rack", new Vector3(xR - 0.45f, 0.35f, z), new Vector3(0.8f, 0.7f, 0.7f), vTimber, new Vector3(0, 0, 0), false);
            f.Put("Cask", new Vector3(xR - 0.45f, 1.05f, z), new Vector3(0.7f, 0.65f, 0.65f), vTimber, new Vector3(0, 0, 90), false);
            f.Put("Tap", new Vector3(xR - 0.85f, 1.0f, z), new Vector3(0.1f, 0.1f, 0.06f), vIron, default, false);
        }
        f.Put("Mug Shelf", new Vector3(xR - 0.2f, 2.1f, (barZ0 + barZ1) / 2), new Vector3(0.3f, 0.05f, barZ1 - barZ0), vLogDark, default, false);
        // herbs and hops hung from the beams, and the beams themselves
        for (float bx = xL + 2.0f; bx < xR - 0.5f; bx += 2.6f)
        {
            float short9 = bx > 0.7f ? 1.3f : 0f;   // (none across the stairwell, where he'd walk into it)
            f.Put("Beam", new Vector3(bx, up - 0.36f, -short9 / 2), new Vector3(0.26f, 0.26f, di - short9), vLogDark, default, false);
            for (float z = zB + 1.2f; z < zF - 1f; z += 2.2f)
                f.Put("Herb Bundle", new Vector3(bx + 0.2f, up - 0.75f, z), new Vector3(0.18f, 0.5f, 0.18f), vGreen, default, false);
        }
        RoomLight(f, new Vector3(0, up - 0.8f, 0), 11f, 1.1f);

        // the stair: along the front wall from the right corner up toward the door, to the landing above
        // (at its foot a little landing two steps up, reached from the room; over the door the steps are only planks, clear of his head)
        const float stairW = 1.25f, land = 1.2f; int steps = Mathf.CeilToInt(up / 0.2f), low = 0; float rise1 = up / steps, sz = zF - stairW / 2, sx0 = xR - land; for (int i = 2; i < steps; i++) if ((i + 1) * rise1 < 3.2f) low++;
        float tread = Mathf.Min(0.28f, (sx0 - doorW / 2 - 0.12f) / low), run = (steps - 2) * tread, sx1 = sx0 - run;
        f.Put("Stair", new Vector3(xR - land / 2, rise1 / 2, sz - stairW / 2 - 0.17f), new Vector3(land, rise1, 0.36f), vPlank);
        f.Put("Stair", new Vector3(xR - land / 2, rise1, sz), new Vector3(land, rise1 * 2, stairW), vPlank);
        for (int i = 2; i < steps; i++)
        {
            float top = (i + 1) * rise1, x = sx0 - (i - 1.5f) * tread, deep = top < 3.2f ? top : 0.24f;
            f.Put("Stair", new Vector3(x, top - deep / 2, sz), new Vector3(tread + 0.02f, deep, stairW), vPlank);
        }
        f.Put("Stair Rail", new Vector3((sx0 + sx1) / 2, (up + rise1 * 2) * 0.5f + 0.95f, sz - stairW / 2 + 0.04f), new Vector3(run + 0.2f, 0.07f, 0.07f), vLogDark,
              new Vector3(0, 0, -Mathf.Atan2(up - rise1 * 2, run) * Mathf.Rad2Deg), false);

        // ---- upstairs: a passage along the front, three guest rooms behind it over the river ----
        float uzB = -Du / 2 + tu, uzF = Du / 2 - tu;
        // the floor up here, open over the stair; the passage runs along in front of the stairwell
        float holeZ = zF - stairW - 0.05f, passage = holeZ - 1.4f;
        f.Put("Upper Floor", new Vector3(0, up - 0.12f, (uzB + holeZ) / 2), new Vector3(wi, 0.24f, holeZ - uzB), vFloorboard, default, true, true);
        f.Put("Upper Floor Front", new Vector3((xL + sx1) / 2, up - 0.12f, (holeZ + uzF) / 2), new Vector3(sx1 - xL, 0.24f, uzF - holeZ), vFloorboard, default, true, true);
        f.Put("Upper Floor Corner", new Vector3((sx0 + xR) / 2, up - 0.12f, (holeZ + uzF) / 2), new Vector3(xR - sx0 + 0.02f, 0.24f, uzF - holeZ), vFloorboard, default, true, true);
        f.Put("Stairwell Rail", new Vector3((sx0 + sx1) / 2 + 0.4f, up + 0.5f, holeZ - 0.05f), new Vector3(run - 0.8f, 1.0f, 0.08f), vLogDark);
        float roomW = wi / 3f;
        Partition(f, true, passage, xL, xR, up, upH, new[] { xL + roomW / 2, 0f, xR - roomW / 2 });
        foreach (float px in new[] { xL + roomW, xR - roomW })
            Partition(f, false, px, uzB, passage - 0.1f, up, upH, new float[0]);
        Vector3 guestSpot = Vector3.zero, restBed = Vector3.zero;
        for (int r = 0; r < 3; r++)
        {
            float rx0 = xL + r * roomW + 0.1f, rx1 = rx0 + roomW - 0.2f, rc = (rx0 + rx1) / 2;
            Vector3 spot = Bedroom(f, r == 1 ? "double" : "single", rx0, rx1, uzB, passage - 0.1f, up, false, -Du / 2);
            Box(f, "Washstand", new Vector3(rx0 + 0.45f, up, passage - 0.8f), new Vector3(0.6f, 0.8f, 0.5f), 90, vTimber, 0f);
            f.Put("Basin", new Vector3(rx0 + 0.45f, up + 0.86f, passage - 0.8f), new Vector3(0.4f, 0.1f, 0.4f), vCloth, default, false);
            if (r == 0) guestSpot = new Vector3(rc + 0.8f, up, passage - 1.4f);
            if (r == 1) restBed = new Vector3(rc, up, uzB + 2.4f);
        }
        f.Put("Passage Runner", new Vector3(0, up + 0.03f, passage + 1.1f), new Vector3(wi - 3f, 0.03f, 1.0f), vRugA, default, false);
        RoomLight(f, new Vector3(-2f, up + 2.6f, passage + 1.2f), 8f, 0.9f);
        f.Put("Ceiling", new Vector3(0, H + 0.06f, 0), new Vector3(W - 2 * tu, 0.12f, Du - 2 * tu), vCeiling, default, true, true);

        var rest = new GameObject("Rest");
        rest.transform.SetParent(f.root, false);
        rest.transform.localPosition = restBed;
        var restUse = rest.AddComponent<LuminarUsePoint>();
        restUse.action = LuminarUsePoint.ActionKind.Rest; restUse.label = "the inn"; restUse.reach = 2.0f;
        if (villageNow != "Hearthvale") restUse.lines = new[] { "You sleep a hard bed's honest sleep, and wake to the ring of hammers from the Great Forge." };
        points.Add(restUse);

        // the folk of the inn
        var spots = new Dictionary<string, Vector3>
        {
            ["bar"] = new Vector3(xR - 1.2f, 0, (barZ0 + barZ1) / 2),
            ["table"] = new Vector3(-0.2f, 0, -0.65f),
            ["floor"] = new Vector3(0.9f, 0, -0.3f),
            ["corner"] = corner + new Vector3(0.8f, 0, 0),
            ["guest"] = guestSpot,
        };
        if (b.folk != null)
            foreach (VFolk who in b.folk)
            {
                if (!spots.TryGetValue(who.at ?? "table", out Vector3 p)) p = spots["table"];
                float yaw = f.root.eulerAngles.y + (who.at == "bar" ? 270 : who.at == "corner" ? 270 : who.at == "guest" ? 0 : 180);
                points.Add(Person(f.root, who, f.World(p), yaw, false));
            }
        // the bard on the hearthstone, between the fire and the room: ask him for a hymn (LuminarBard)
        {
            var bardFolk = new VFolk { name = "The bard", look = "peasant", lines = new[] { "A song?" } };
            var bp = Person(f.root, bardFolk, f.World(new Vector3(ix + 1.6f, 0, -0.4f)), f.root.eulerAngles.y + 90f, false);
            var bard = bp.gameObject.AddComponent<LuminarBard>(); bard.who = "The bard"; bp.bard = bard; bp.verb = "Ask";
            points.Add(bp);
        }
    }

    // The valley cottages: a fieldstone plinth, plaster and timber walls, a terracotta roof along the front,
    // and a little lean-to over the door with a bench, a lantern and flowers.
    static Transform Cottage(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer, List<LuminarUsePoint> points, out Vector3 porchSeat, out Vector3 door)
    {
        if (b.style == "adobe") return AdobeHouse(parent, b, c, terrain, wallLayer, points, out porchSeat, out door);   // Dusthaven's own (Desert.cs)
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d + 3f, terrain, wallLayer);
        float W = b.w, D = b.d, H = 4.4f, t = 0.4f;
        if (tStone == null) TownMaterials();
        if (hTar == null) HarbourMaterials();
        if (dAdobe == null) DesertMaterials();
        if (aFresh == null) AshMaterials();
        bool flat = b.style == "adobe";   // Dusthaven: mud plaster, a flat roof you could walk, a parapet, turquoise doors
        // the look by the town (style): stone (Ironhold's miners' houses: grey stone, slate), harbour (whitewash and tile),
        // beach (the Strand: pale blue planks, shingles), tar (net lofts and the smokehouse: tarred boards, slate)
        Material wallM = b.style switch { "stone" => tStone, "granite" => tStoneDark, "beach" => hBeach, "tar" => hTar, "tree" => vLog, "adobe" => dAdobe, "timber" => aFresh, "ash" => aSoot, "marsh" => vLogDark, "town" => vPlaster, "noble" => (sgStone ?? vPlaster), _ => vPlaster };
        Material roofM = b.style switch { "stone" => tSlate, "granite" => tSlate, "beach" => vShingle, "tar" => tSlate, "tree" => vShingle, "timber" => vShingle, "ash" => aCharred, "marsh" => vStraw, "town" => Matte("Capital Roof Blue", new Color(0.20f, 0.30f, 0.56f)), "noble" => (sgBlue ?? vTerracotta), _ => vTerracotta };
        bool inside = b.home != null && b.home.bedrooms != null && b.home.bedrooms.Length > 0;
        if (!inside && b.storeys > 1) H += (b.storeys - 1) * 3.4f;   // the tall net lofts
        float doorX = W * 0.12f;
        const float doorW = 1.5f, doorH = 2.8f;
        f.innerPane = inside ? t + 0.02f : 0f;
        f.Put("Plinth", new Vector3(0, -0.25f, 0), new Vector3(W + 0.3f, 0.5f, D + 0.3f), vDarkStone);
        f.Put("Wall Back", new Vector3(0, H / 2, -D / 2 + t / 2), new Vector3(W, H, t), wallM, default, true, true);
        if (inside)
        {
            float left = doorX - doorW / 2 + W / 2, right = W / 2 - (doorX + doorW / 2);
            f.Put("Wall Front", new Vector3(-W / 2 + left / 2, H / 2, D / 2 - t / 2), new Vector3(left, H, t), wallM, default, true, true);
            f.Put("Wall Front", new Vector3(W / 2 - right / 2, H / 2, D / 2 - t / 2), new Vector3(right, H, t), wallM, default, true, true);
            f.Put("Wall Over Door", new Vector3(doorX, (doorH + H) / 2, D / 2 - t / 2), new Vector3(doorW, H - doorH, t), wallM, default, true, true);
        }
        else f.Put("Wall Front", new Vector3(0, H / 2, D / 2 - t / 2), new Vector3(W, H, t), wallM, default, true, true);
        foreach (int s in new[] { -1, 1 })
            f.Put("Wall Side", new Vector3(s * (W / 2 - t / 2), H / 2, 0), new Vector3(t, H, D), wallM, default, true, true);
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
                f.Put("Corner Post", new Vector3(sx * W / 2, H / 2, sz * D / 2), new Vector3(0.3f, H, 0.3f), vTimber, default, false);
        f.Put("Beam Front", new Vector3(0, 3.4f, D / 2 + 0.02f), new Vector3(W, 0.24f, 0.12f), vTimber, default, false);
        f.Put("Beam Back", new Vector3(0, 3.4f, -D / 2 - 0.02f), new Vector3(W, 0.24f, 0.12f), vTimber, default, false);
        // side-gabled: the ridge runs along the front (adobe: a flat roof and a parapet instead)
        float rise = flat ? 0.6f : D * 0.45f;
        if (flat)
        {
            f.Put("Flat Roof", new Vector3(0, H + 0.1f, 0), new Vector3(W, 0.2f, D), dAdobeDark, default, true, true);
            foreach (int s in new[] { -1, 1 })
            {
                f.Put("Parapet", new Vector3(0, H + 0.5f, s * (D / 2 - 0.15f)), new Vector3(W, 0.7f, 0.3f), wallM, default, false);
                f.Put("Parapet", new Vector3(s * (W / 2 - 0.15f), H + 0.5f, 0), new Vector3(0.3f, 0.7f, D), wallM, default, false);
            }
            for (int k = 0; k < 4; k++) f.Put("Viga", new Vector3(-W / 2 + W * (k + 0.5f) / 4, H - 0.3f, D / 2 + 0.25f), new Vector3(0.22f, 0.22f, 0.5f), vLogDark, default, false);
        }
        else
        {
            Gable(f, "Gables", H, W, rise, D, wallM, false);
            Roof(f, H, rise, W, D, 0.55f, roofM, false);
        }
        if (!inside)
            f.Put("Chimney", new Vector3(-W / 2 + 0.8f, (H + rise + 1.0f) / 2, -0.2f), new Vector3(0.7f, H + rise + 1.0f, 0.7f), vStone);
        else if (SideBedroom(D, t))
        {
            // the hearth is on the hall's back wall: the chimney goes up the back
            float hxC = (SideSplit(W, t) + 0.1f + (W / 2 - t)) / 2;
            f.Put("Chimney", new Vector3(hxC, (H + rise + 1.0f) / 2, -D / 2 + 0.45f), new Vector3(1.0f, H + rise + 1.0f, 0.9f), vStone);
        }
        else
        {
            float zMid = -0.1f * (D - 2 * t);   // on the wall between hall and bedrooms: up through the roof by the ridge
            f.Put("Chimney", new Vector3(0, (H + H + rise + 1.4f) / 2, zMid), new Vector3(1.1f, rise + 1.4f, 1.1f), vStone);
        }
        if (inside) SwingDoor(f, new Vector3(doorX, 0, D / 2 - t / 2), doorW, doorH, t);
        else f.Put("Door", new Vector3(W * 0.12f, 1.4f, D / 2 + 0.03f), new Vector3(1.45f, 2.8f, 0.08f), vDoor, default, false);
        Window(f, new Vector3(-W * 0.25f, 2.1f, D / 2), 0, true, true);
        Window(f, new Vector3(W * 0.38f, 2.1f, D / 2), 0, true, true);
        Window(f, new Vector3(0, 2.1f, -D / 2), 180, false, false);
        foreach (int s in new[] { -1, 1 }) Window(f, new Vector3(s * W / 2, 2.1f, 0), s * 90, true, false);
        // lean-to over the door
        f.Put("Lean-to", new Vector3(W * 0.12f, 3.55f, D / 2 + 1.05f), new Vector3(3.2f, 0.14f, 2.3f), roofM, new Vector3(18, 0, 0));
        foreach (int s in new[] { -1, 1 })
            f.Put("Lean-to Post", new Vector3(W * 0.12f + s * 1.45f, 1.6f, D / 2 + 2.0f), new Vector3(0.2f, 3.2f, 0.2f), vTimber);
        f.Put("Doorstep", new Vector3(W * 0.12f, -0.05f, D / 2 + 1.0f), new Vector3(2.8f, 0.12f, 2.0f), vDarkStone);
        Bench(f, new Vector3(-W * 0.3f, 0, D / 2 + 0.6f), 0, 1.6f);
        Lantern(f, new Vector3(W * 0.12f + 1.45f, 2.8f, D / 2 + 2.0f));
        f.Put("Flower Tub", new Vector3(W * 0.12f - 1.4f, 0.25f, D / 2 + 1.2f), new Vector3(0.5f, 0.5f, 0.5f), vTimber);
        f.Put("Flowers", new Vector3(W * 0.12f - 1.4f, 0.58f, D / 2 + 1.2f), new Vector3(0.44f, 0.2f, 0.44f), vFlowers, default, false);
        porchSeat = f.World(new Vector3(-W * 0.3f, 0.42f, D / 2 + 0.6f));
        door = f.World(new Vector3(W * 0.12f, 0, D / 2 + 0.9f));
        for (int k = 1; k < b.row; k++)   // a terrace (the Miners' Row): the neighbours' doors and chimneys
        {
            float x = -W / 2 + W * (k + 0.5f) / b.row - W / (2f * b.row);
            if (Mathf.Abs(x - doorX) < 2f) continue;
            f.Put("Neighbour Door", new Vector3(x, 1.4f, D / 2 + 0.03f), new Vector3(1.4f, 2.8f, 0.08f), vDoor, default, false);
            f.Put("Neighbour Chimney", new Vector3(x, H + rise * 0.6f + 0.8f, -D * 0.1f), new Vector3(0.8f, rise + 1.6f, 0.8f), wallM);
        }
        if (inside) Interior(f, b, W, D, H, t, 4.17f, points, doorX);
        else
        {
            var dp = DoorPoint(f, new Vector3(W * 0.12f, 0, D / 2 + 1.0f), b.resident, b.lines);
            if (dp != null) points.Add(dp);
        }
        return f.root;
    }

    // The chapel: before it's cleansed its door opens the sanctum scene (menu 3), where the Shadow Imp holds General Aiden;
    // after, the door swings open on the chapel itself: the nave, pews either side of the aisle, the altar and its cross,
    // the lectern with the book open on it, and the general keeping it.
    static void Chapel(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer, List<LuminarUsePoint> points)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w + 1, b.d + 1, terrain, wallLayer, 0.25f);
        float W = b.w, D = b.d, H = 8.0f, t = 0.6f, wi = W - 2 * t, di = D - 2 * t;
        f.innerPane = 0f;
        Material gold = Matte("Look Gold", new Color(0.85f, 0.68f, 0.30f));
        Material flag = Matte("Chapel Flagstones", new Color(0.62f, 0.58f, 0.52f));
        Material stained = Glow("Chapel Stained Glass", new Color(0.55f, 0.65f, 0.95f), 0.9f);
        bool desert = b.style == "adobe";   // Dusthaven's: mud plaster, a flat roof and a parapet, a square tower with a little dome
        if (desert && dAdobe == null) DesertMaterials();
        Material vStone = desert ? dAdobe : LuminarSceneBuilder.vStone;
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Wall Side", new Vector3(s * (W / 2 - t / 2), H / 2, 0), new Vector3(t, H, D), b.style == "scorched" ? (aSoot ?? vStone) : vStone, default, true, true);
            for (int i = -2; i <= 2; i++)
            {
                f.Put("Lancet", new Vector3(s * (W / 2 - 0.02f), 3.6f, i * 3.2f), new Vector3(0.06f, 2.8f, 1.0f), vGlass, default, false);
                f.Put("Lancet Inside", new Vector3(s * (W / 2 - t - 0.02f), 3.6f, i * 3.2f), new Vector3(0.04f, 2.8f, 1.0f), stained, default, false);
            }
            for (int i = -5; i <= 5; i += 2)   // between the windows
                f.Put("Buttress", new Vector3(s * (W / 2 + 0.3f), 2.2f, i * 1.6f), new Vector3(0.6f, 4.4f, 0.9f), vStone);
        }
        f.Put("Wall Back", new Vector3(0, H / 2, -D / 2 + t / 2), new Vector3(W, H, t), vStone, default, true, true);
        // the front wall, open into the tower
        const float archW = 2.4f, archH = 3.6f;
        foreach (int s in new[] { -1, 1 })
            f.Put("Wall Front", new Vector3(s * (archW / 2 + (W - archW) / 4), H / 2, D / 2 - t / 2), new Vector3((W - archW) / 2, H, t), vStone, default, true, true);
        f.Put("Wall Over Arch", new Vector3(0, (archH + H) / 2, D / 2 - t / 2), new Vector3(archW, H - archH, t), vStone, default, true, true);
        float rise = W * 0.75f;
        if (desert)
        {
            f.Put("Flat Roof", new Vector3(0, H + 0.15f, 0), new Vector3(W, 0.3f, D), dAdobeDark, default, true, true);
            foreach (int s in new[] { -1, 1 })
            {
                f.Put("Parapet", new Vector3(0, H + 0.75f, s * (D / 2 - 0.2f)), new Vector3(W, 0.9f, 0.4f), vStone);
                f.Put("Parapet", new Vector3(s * (W / 2 - 0.2f), H + 0.75f, 0), new Vector3(0.4f, 0.9f, D), vStone);
            }
            for (float x = -W / 2 + 0.3f; x <= W / 2 - 0.2f; x += 0.9f) f.Put("Merlon", new Vector3(x, H + 1.45f, -D / 2 + 0.2f), new Vector3(0.45f, 0.5f, 0.4f), vStone, default, false);
            f.Put("Tile Band", new Vector3(0, H - 0.6f, -D / 2 - 0.03f), new Vector3(W - 0.4f, 0.4f, 0.05f), Matte("Blue Tile", new Color(0.18f, 0.40f, 0.52f)), default, false);
            for (int k = 0; k < 5; k++) f.Put("Viga", new Vector3(-W / 2 + W * (k + 0.5f) / 5, H - 0.4f, -D / 2 - 0.22f), new Vector3(0.22f, 0.22f, 0.45f), vLogDark, default, false);
            // the great dome on its drum, ringed with little windows (Hagia Sophia's, the Holy Sepulchre's), the cross on it
            float dd = Mathf.Min(W, D) * 0.78f;
            Column(f.root, "Dome Drum", f.World(new Vector3(0, H + 0.3f, -D * 0.05f)), dd, 1.8f, vStone);
            for (int k = 0; k < 12; k++) { Quaternion q = Quaternion.Euler(0, k * 30f, 0); var wdw = Solid("Drum Window", f.root, f.World(new Vector3(0, H + 1.3f, -D * 0.05f)) + f.root.rotation * (q * new Vector3(0, 0, dd / 2)), new Vector3(0.4f, 0.8f, 0.06f), f.root.rotation * q, vGlass); Object.DestroyImmediate(wdw.GetComponent<Collider>()); }
            Dome(f.root, "Great Dome", f.World(new Vector3(0, H + 2.1f, -D * 0.05f)), dd, dd * 0.5f, Matte("Dome Lead", new Color(0.55f, 0.58f, 0.60f)));
            f.Put("Dome Cross Upright", new Vector3(0, H + 2.1f + dd * 0.5f + 0.8f, -D * 0.05f), new Vector3(0.14f, 1.4f, 0.14f), gold, default, false);
            f.Put("Dome Cross Arm", new Vector3(0, H + 2.1f + dd * 0.5f + 1.0f, -D * 0.05f), new Vector3(0.8f, 0.14f, 0.14f), gold, default, false);
        }
        else
        {
            Gable(f, "Gables", H, W, rise, D, vStone, true);
            Roof(f, H, rise, W, D, 0.5f, vShingle, true);
        }

        // the bell tower over the door: hollow at its foot (a porch into the nave), its spire on top
        float tz = D / 2 + 2.2f, TH = b.style == "cathedral" ? 24f : desert ? 13f : 17f, tw = b.style == "cathedral" ? 6.0f : 4.8f, tt = 0.6f;
        foreach (int s in new[] { -1, 1 })
            f.Put("Tower Side", new Vector3(s * (tw / 2 - tt / 2), TH / 2, tz), new Vector3(tt, TH, tw), vStone, default, true, true);
        foreach (int s in new[] { -1, 1 })
            f.Put("Tower Front", new Vector3(s * (1.0f + (tw - 2.0f) / 4), TH / 2, tz + tw / 2 - tt / 2), new Vector3((tw - 2.0f) / 2, TH, tt), vStone, default, true, true);
        f.Put("Tower Over Door", new Vector3(0, (3.4f + TH) / 2, tz + tw / 2 - tt / 2), new Vector3(2.0f, TH - 3.4f, tt), vStone, default, true, true);
        f.Put("Tower Ceiling", new Vector3(0, 5.2f, tz), new Vector3(tw - 2 * tt, 0.2f, tw), vCeiling, default, true, true);
        f.Put("Tower Floor", new Vector3(0, -0.03f, tz), new Vector3(tw - 2 * tt, 0.1f, tw), flag);
        f.Put("Bell Rope", new Vector3(0.9f, 3.0f, tz - 0.6f), new Vector3(0.05f, 4.4f, 0.05f), vStraw, default, false);
        foreach (int s in new[] { -1, 1 })
            f.Put("Belfry Opening", new Vector3(s * 2.41f, TH - 2.2f, tz), new Vector3(0.04f, 2.2f, 1.4f), vGlass, default, false);
        f.Put("Belfry Opening", new Vector3(0, TH - 2.2f, tz + 2.41f), new Vector3(1.4f, 2.2f, 0.04f), vGlass, default, false);
        if (desert)   // a little dome on the tower, the cross on it, and the town's blue tile round the belfry
        {
            Dome(f.root, "Tower Dome", f.World(new Vector3(0, TH, tz)), tw * 0.85f, tw * 0.55f, dAdobe);
            f.Put("Belfry Tile", new Vector3(0, TH - 0.5f, tz + tw / 2 + 0.03f), new Vector3(tw - 0.2f, 0.35f, 0.05f), Matte("Blue Tile", new Color(0.18f, 0.40f, 0.52f)), default, false);
            f.Put("Cross Upright", new Vector3(0, TH + tw * 0.55f + 0.8f, tz), new Vector3(0.14f, 1.4f, 0.14f), gold, default, false);
            f.Put("Cross Arm", new Vector3(0, TH + tw * 0.55f + 1.0f, tz), new Vector3(0.8f, 0.14f, 0.14f), gold, default, false);
        }
        var spire = new GameObject("Spire");
        spire.transform.SetParent(f.root, false);
        spire.transform.localPosition = new Vector3(0, TH, tz);
        spire.transform.localRotation = Quaternion.Euler(0, 45, 0);
        spire.transform.localScale = new Vector3(3.2f, 8.5f, 3.2f);
        spire.AddComponent<MeshFilter>().sharedMesh = ConeMesh(4);
        spire.AddComponent<MeshRenderer>().sharedMaterial = vShingle;
        if (desert) Object.DestroyImmediate(spire);
        else
        {
            f.Put("Cross Upright", new Vector3(0, TH + 9.2f, tz), new Vector3(0.14f, 1.4f, 0.14f), gold, default, false);
            f.Put("Cross Arm", new Vector3(0, TH + 9.4f, tz), new Vector3(0.8f, 0.14f, 0.14f), gold, default, false);
        }
        SwingDoor(f, new Vector3(0, 0, tz + tw / 2 - tt / 2), 2.0f, 3.4f, tt, ChapelFlag);   // shut fast until the chapel is free
        f.Put("Door Arch", new Vector3(0, 3.55f, tz + tw / 2 + 0.05f), new Vector3(2.6f, 0.36f, 0.16f), vDarkStone, default, false);
        f.Put("Chapel Steps", new Vector3(0, -0.12f, tz + tw / 2 + 0.9f), new Vector3(4.4f, 0.24f, 1.8f), vDarkStone);
        Underpin(f, new Vector3(0, -0.01f, tz), tw + 0.2f, tw + 0.2f, terrain); Underpin(f, new Vector3(0, -0.24f, tz + tw / 2 + 0.86f), 4.3f, 1.7f, terrain);   // the tower and its step stand out past the nave's footing

        // ---- the nave ----
        f.Put("Nave Floor", new Vector3(0, -0.03f, 0), new Vector3(wi, 0.1f, di), flag);
        f.Put("Ceiling", new Vector3(0, H + 0.06f, 0), new Vector3(wi, 0.12f, di), vCeiling, default, true, true);
        for (float z = -di / 2 + 1.5f; z < di / 2; z += 3.0f)
            f.Put("Tie Beam", new Vector3(0, H - 0.3f, z), new Vector3(wi, 0.32f, 0.32f), vLogDark, default, false);
        f.Put("Aisle Runner", new Vector3(0, 0.03f, 0.8f), new Vector3(1.4f, 0.03f, di - 6f), vAwningA, default, false);
        // pews either side of the aisle
        for (float z = di / 2 - 3.2f; z > -di / 2 + 5.2f; z -= 1.6f)
            foreach (int s in new[] { -1, 1 })
            {
                float px = s * (1.2f + (wi / 2 - 1.6f) / 2);
                float pw = wi / 2 - 1.8f;
                f.Put("Pew Seat", new Vector3(px, 0.46f, z), new Vector3(pw, 0.08f, 0.5f), vTimber);
                f.Put("Pew Back", new Vector3(px, 0.85f, z + 0.27f), new Vector3(pw, 0.8f, 0.08f), vTimber, default, false);
                foreach (int e in new[] { -1, 1 }) f.Put("Pew End", new Vector3(px + e * pw / 2, 0.5f, z), new Vector3(0.08f, 1.0f, 0.6f), vLogDark, default, false);
            }
        // the sanctuary: a step up, the altar and its cloth, the cross, candles, the lectern and the open book
        float az = -di / 2 + 1.8f;
        f.Put("Sanctuary Step", new Vector3(0, 0.12f, -di / 2 + 2.0f), new Vector3(wi, 0.24f, 4.0f), flag);
        f.Put("Altar", new Vector3(0, 0.24f + 0.5f, az - 0.6f), new Vector3(2.4f, 1.0f, 1.0f), vStone);
        f.Put("Altar Cloth", new Vector3(0, 0.24f + 1.02f, az - 0.6f), new Vector3(2.5f, 0.04f, 1.1f), vPillow, default, false);
        f.Put("Altar Frontal", new Vector3(0, 0.24f + 0.7f, az - 0.04f), new Vector3(1.0f, 0.6f, 0.02f), vAwningA, default, false);
        f.Put("Wall Cross Upright", new Vector3(0, 4.2f, -di / 2 + 0.04f), new Vector3(0.24f, 2.8f, 0.08f), gold, default, false);
        f.Put("Wall Cross Arm", new Vector3(0, 4.8f, -di / 2 + 0.04f), new Vector3(1.4f, 0.24f, 0.08f), gold, default, false);
        f.Put("East Window", new Vector3(0, 4.4f, -di / 2 + 0.02f), new Vector3(2.0f, 3.6f, 0.02f), stained, default, false);
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Candlestick", new Vector3(s * 0.9f, 0.24f + 1.2f, az - 0.6f), new Vector3(0.08f, 0.36f, 0.08f), gold, default, false);
            f.Put("Candle", new Vector3(s * 0.9f, 0.24f + 1.45f, az - 0.6f), new Vector3(0.07f, 0.16f, 0.07f), vLampLit, default, false);
        }
        Vector3 lectern = new Vector3(-2.6f, 0.24f, az + 1.0f);
        f.Put("Lectern", lectern + Vector3.up * 0.6f, new Vector3(0.5f, 1.2f, 0.5f), vTimber);
        f.Put("Lectern Top", lectern + new Vector3(0, 1.25f, 0.05f), new Vector3(0.7f, 0.06f, 0.55f), vTimber, new Vector3(-20, 0, 0), false);
        f.Put("Open Book", lectern + new Vector3(0, 1.31f, 0.06f), new Vector3(0.6f, 0.04f, 0.42f), vPillow, new Vector3(-20, 0, 0), false);
        f.Put("Font", new Vector3(2.8f, 0.5f, di / 2 - 1.4f), new Vector3(0.9f, 1.0f, 0.9f), vStone);
        f.Put("Font Water", new Vector3(2.8f, 1.02f, di / 2 - 1.4f), new Vector3(0.7f, 0.02f, 0.7f), vWater, default, false);
        // light: the candles, lamps down the nave, and the daylight through the glass
        for (float z = di / 2 - 4f; z > -di / 2 + 2f; z -= 5.5f)
        {
            f.Put("Hanging Lamp", new Vector3(0, H - 1.6f, z), new Vector3(0.4f, 0.4f, 0.4f), vLampLit, default, false);
            RoomLight(f, new Vector3(0, H - 2.0f, z), 9f, 1.1f);
        }
        var altarLight = new GameObject("Altar Light").AddComponent<Light>();
        altarLight.transform.SetParent(f.root, false); altarLight.transform.localPosition = new Vector3(0, 2.4f, az);
        altarLight.type = LightType.Point; altarLight.range = 7f; altarLight.intensity = 1.6f; altarLight.color = new Color(1f, 0.85f, 0.55f); altarLight.shadows = LightShadows.None;

        // General Aiden, keeping the chapel again
        var aiden = new VFolk { name = "Lumin Aiden", look = "soldier", lines = new[] {
            "Welcome, knight. You found me with my book shut and my head full of the memory of it. Never again.",
            "It lies open on the lectern now, where anyone can read it — and I read it first, every morning, before the door opens.",
            "“All scripture is given by inspiration of God, and is profitable for doctrine, for reproof, for correction, for instruction in righteousness.” Not the words of men, knight. The breath of God.",
            "Nine more chapels, nine more Lumins. Go carefully — and take the Word with you, not just the memory of it." } };
        VChapel ch = layNow != null ? layNow.chapel : null;
        if (ch != null && !string.IsNullOrEmpty(ch.general) && ch.general != "Lumin Aiden")
            aiden = new VFolk { name = ch.general, look = "soldier", lines = ch.lines != null && ch.lines.Length > 0 ? ch.lines : new[] { "God keep you, knight." } };
        var keeper = Person(f.root, aiden, f.World(new Vector3(2.2f, 0.24f, az + 1.2f)), f.root.eulerAngles.y, false); points.Add(keeper); int which = ch != null && !string.IsNullOrEmpty(ch.general) ? ch.index : 0; string here9 = layNow != null && !string.IsNullOrEmpty(layNow.village) ? layNow.village : "Hearthvale";
        CleanChapel(f, which, here9, keeper, wi, di, az, points);   // who's in it once it's clean, and what's there for him

        // the door: into the sanctum scene until the chapel is cleansed (then the prompt goes and the door simply opens)
        var door = new GameObject("Chapel Door");
        door.transform.SetParent(f.root, false);
        door.transform.localPosition = new Vector3(0, 0, tz + tw / 2 + 0.9f);
        var enter = door.AddComponent<LuminarUsePoint>();
        enter.action = LuminarUsePoint.ActionKind.Enter; enter.label = b.name; enter.scene = ""; enter.reach = 2.6f;   // barred: the way in is the catacombs
        enter.lines = ch != null && ch.door != null && ch.door.Length > 0 ? ch.door
            : new[] { "The doors are barred from inside, and the bell rope hangs still. A cold draught breathes out from under them.", "There must be another way in. Somebody in the village will have heard something." };
        enter.afterFlag = ChapelFlag;
        enter.insideSpot = "Chapel Nave";
        points.Add(enter);
        var nave = new GameObject("Chapel Nave");   // just inside, facing the altar
        nave.transform.SetParent(f.root, false);
        nave.transform.localPosition = new Vector3(0, 0.2f, di / 2 - 1.4f);
        nave.transform.localRotation = Quaternion.Euler(0, 180, 0);
        var arrive = new GameObject(ch != null && ch.index > 0 ? $"Chapel Arrival {ch.index}" : "Chapel Arrival");   // where you come out, back from the sanctum (one per chapel)
        arrive.transform.SetParent(f.root, false);
        arrive.transform.localPosition = new Vector3(0, 0.2f, tz + tw / 2 + 2.6f);
        arrive.transform.localRotation = Quaternion.identity;
        // the bell rope, in the porch
        var pull = new GameObject("The Bell Rope"); pull.transform.SetParent(f.root, false); pull.transform.localPosition = new Vector3(0.9f, 0.05f, tz - 0.6f); var bell = pull.AddComponent<LuminarBell>(); bell.chapel = which; bell.town = here9; bell.high = TH - 0.85f;
        var tug = pull.AddComponent<LuminarUsePoint>(); tug.action = LuminarUsePoint.ActionKind.Talk; tug.label = "the bell rope"; tug.verb = "Pull"; tug.reach = 1.5f; tug.custom = bell; points.Add(tug);
        var step = arrive.AddComponent<LuminarChapelStep>(); step.chapel = which; step.town = here9; step.lumin = aiden.name; step.door = door.transform; step.high = TH;   // the bell, and the doors, when he's just made it clean
        var place = f.root.gameObject.AddComponent<LuminarPlace>();
        place.placeName = b.name; place.radius = 16f;

        // ---- the churchyard: gravestones (the way down into the catacombs is the shepherds' tomb, up on the sheep hill) ----
        Material grave = Matte("Look Stone", SunlitStone);
        float[,] stones = { { 8.5f, -8f }, { 10f, -9.5f }, { 12.5f, -8.5f }, { 14f, -10f }, { 9f, 2f }, { 11f, 3.5f }, { 13.5f, 2.5f }, { 15f, 4f }, { 9.5f, 6f }, { 12f, 7f } };
        for (int i = 0; i < stones.GetLength(0) && deckLift <= 0f; i++)
        {
            Vector3 at = new Vector3(stones[i, 0], 0, stones[i, 1]);
            float g = GroundAt(terrain, f.World(at)) - f.floor;   // the churchyard runs off the chapel's level ground
            f.Put("Gravestone", at + new Vector3(0, g + 0.55f, 0), new Vector3(0.6f, 1.5f, 0.14f), grave, new Vector3(0, (i * 13) % 9 - 4, 0));
        }
    }

    // A water wheel turning in the river, its axle running into the building
    static void WaterWheel(Transform parent, Vector3 wheelAt, Vector3 building, Terrain terrain, float stop = 0f)
    {
        Vector3 axis = building - wheelAt; axis.y = 0; axis.Normalize();
        var wheel = new GameObject("Water Wheel").transform;
        wheel.SetParent(parent, false);
        float water = villageCentre.y - 1.0f;                       // the river runs about a metre under the village
        wheel.position = new Vector3(wheelAt.x, water + 2.9f, wheelAt.z);   // the lowest paddles dip under the surface
        wheel.rotation = Quaternion.LookRotation(axis, Vector3.up);    // local z = the axle
        const float R = 3.8f;
        for (int k = 0; k < 12; k++)
        {
            Quaternion a = Quaternion.Euler(0, 0, k * 30);
            foreach (float z in new[] { -0.6f, 0.6f })
            {
                GameObject spoke = Solid("Spoke", wheel, wheel.TransformPoint(a * new Vector3(0, R / 2, z)), new Vector3(0.12f, R, 0.12f), wheel.rotation * a, vLogDark);
                Object.DestroyImmediate(spoke.GetComponent<Collider>()); spoke.isStatic = false;
            }
            GameObject paddle = Solid("Paddle", wheel, wheel.TransformPoint(a * new Vector3(0, R, 0)), new Vector3(0.12f, 0.7f, 1.5f), wheel.rotation * a, vPlank);
            Object.DestroyImmediate(paddle.GetComponent<Collider>()); paddle.isStatic = false;
            GameObject rim = Solid("Rim", wheel, wheel.TransformPoint(a * Quaternion.Euler(0, 0, 15) * new Vector3(0, R * 0.97f, 0)), new Vector3(1.5f, 0.12f, 1.55f), wheel.rotation * a * Quaternion.Euler(0, 0, 15), vTimber);
            Object.DestroyImmediate(rim.GetComponent<Collider>()); rim.isStatic = false;
        }
        GameObject hub = Solid("Hub", wheel, wheel.position, new Vector3(0.6f, 0.6f, 1.6f), wheel.rotation, vIron);
        Object.DestroyImmediate(hub.GetComponent<Collider>()); hub.isStatic = false;
        wheel.gameObject.AddComponent<LuminarSpin>().degreesPerSecond = new Vector3(0, 0, -24f);
        float reach = Vector3.Distance(new Vector3(wheelAt.x, 0, wheelAt.z), new Vector3(building.x, 0, building.z)) - stop;
        Solid("Axle", parent, wheel.position + axis * reach * 0.5f, new Vector3(0.24f, 0.24f, reach), wheel.rotation, vLogDark);
    }

    static void Mill(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer, bool saw, List<LuminarUsePoint> points)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.3f);
        float W = b.w, D = b.d;
        if (!saw)
        {
            // the corn mill: a stone ground floor, a timber upper floor, a steep roof
            foreach (int s in new[] { -1, 1 })
                f.Put("Wall Side", new Vector3(s * (W / 2 - 0.3f), 2.2f, 0), new Vector3(0.6f, 4.4f, D), vDarkStone, default, true, true);
            f.Put("Wall Back", new Vector3(0, 2.2f, -D / 2 + 0.3f), new Vector3(W, 4.4f, 0.6f), vDarkStone, default, true, true);
            float dx = W * 0.2f; const float dw = 1.9f, dh = 2.9f; f.Put("Wall Front", new Vector3((-W / 2 + dx - dw / 2) / 2, 2.2f, D / 2 - 0.3f), new Vector3(dx - dw / 2 + W / 2, 4.4f, 0.6f), vDarkStone, default, true, true); f.Put("Wall Front", new Vector3((W / 2 + dx + dw / 2) / 2, 2.2f, D / 2 - 0.3f), new Vector3(W / 2 - dx - dw / 2, 4.4f, 0.6f), vDarkStone, default, true, true); f.Put("Wall Over Door", new Vector3(dx, (4.4f + dh) / 2, D / 2 - 0.3f), new Vector3(dw, 4.4f - dh, 0.6f), vDarkStone, default, true, true); SwingDoor(f, new Vector3(dx, 0, D / 2 - 0.3f), dw, dh, 0.6f); Way(f, new Vector3(dx, 0, D / 2 - 0.6f), Vector3.forward, 2.1f, false);
            // within: the stones in their case with the grain above them, the pit wheel on the axle, the bin the flour falls to, a hoist for the sacks and a ladder to the loft
            f.Put("Mill Floor", new Vector3(0, -0.03f, 0), new Vector3(W - 1.2f, 0.1f, D - 1.2f), vPlank); for (int i = -1; i <= 1; i++) f.Put("Mill Beam", new Vector3(i * W * 0.28f, 4.26f, 0), new Vector3(0.26f, 0.28f, D - 1.2f), vLogDark, default, false);
            f.Put("Millstones", new Vector3(-W * 0.2f, 0.6f, -D * 0.12f), new Vector3(2.3f, 1.2f, 1.5f), vPlank); f.Put("Cogwheel", new Vector3(0.15f, 1.75f, D / 2 - 1.05f), new Vector3(0.2f, 2.3f, 0.2f), vTimber, default, false); f.Put("Flour Bin", new Vector3(W * 0.22f, 0.6f, -D / 2 + 1.2f), new Vector3(1.5f, 1.2f, 1.0f), vPlank); f.Put("Sack Hoist", new Vector3(W / 2 - 1.5f, 1.2f, -0.4f), new Vector3(0.4f, 2.4f, 0.4f), vTimber, new Vector3(0, -90, 0));
            f.Put("Mill Ladder", new Vector3(-W / 2 + 1.0f, 2.15f, -D / 2 + 1.1f), new Vector3(1.0f, 4.3f, 0.5f), vTimber); f.Put("Mill Bench", new Vector3(-W / 2 + 1.0f, 0.4f, 1.6f), new Vector3(1.6f, 0.8f, 0.5f), vPlank, new Vector3(0, 90, 0)); for (int i = 0; i < 4; i++) f.Put("Flour Sack", new Vector3(W * 0.02f + i * 0.62f - (i > 2 ? 1.5f : 0f), 0.4f, -D / 2 + (i > 2 ? 1.65f : 1.0f)), new Vector3(0.5f, 0.8f, 0.45f), vPillow, new Vector3(0, i * 25, 0));
            f.Put("Upper Floor", new Vector3(0, 6.4f, 0), new Vector3(W + 0.4f, 4.0f, D + 0.4f), vPlank, default, true, true);
            Roof(f, 8.4f, W * 0.5f, W + 0.4f, D + 0.4f, 0.6f, vShingle, false);
            Gable(f, "Gables", 8.4f, W + 0.4f, W * 0.5f, D + 0.4f, vPlank, false);
            Window(f, new Vector3(-W * 0.25f, 6.4f, D / 2 + 0.2f), 0, true, false);
            f.Put("Sacks", new Vector3(-W * 0.3f, 0.35f, D / 2 + 0.8f), new Vector3(1.4f, 0.7f, 0.8f), vCloth, default, true);
        }
        else
        {
            // the sawmill: an open shed on a raised deck, the frame saw and a log on its carriage, planks stacked
            f.Put("Deck", new Vector3(0, -0.1f, 0), new Vector3(W, 0.4f, D), vPlank);
            Way(f, new Vector3(-W / 4f, 0.1f, D / 2 - 0.6f), Vector3.forward, 2.2f, false); Way(f, new Vector3(W / 4f, 0.1f, D / 2 - 0.6f), Vector3.forward, 2.2f, false);
            for (int i = -1; i <= 1; i++)
                foreach (int s in new[] { -1, 1 })
                    f.Put("Shed Post", new Vector3(s * (W / 2 - 0.2f), 2.3f, i * (D / 2 - 0.2f)), new Vector3(0.34f, 4.6f, 0.34f), vLogDark);
            Roof(f, 4.6f, 2.2f, W, D, 0.7f, vShingle, true);
            f.Put("Back Wall", new Vector3(0, 2.3f, -D / 2 + 0.15f), new Vector3(W, 4.6f, 0.3f), vPlank, default, true, true);
            f.Put("Saw Frame L", new Vector3(-0.7f, 1.6f, 0), new Vector3(0.22f, 3.2f, 0.22f), vLogDark);
            f.Put("Saw Frame R", new Vector3(0.7f, 1.6f, 0), new Vector3(0.22f, 3.2f, 0.22f), vLogDark);
            f.Put("Saw Head", new Vector3(0, 3.1f, 0), new Vector3(1.6f, 0.24f, 0.24f), vLogDark, default, false);
            f.Put("Saw Blade", new Vector3(0, 1.9f, 0), new Vector3(0.04f, 2.2f, 0.18f), vIron, default, false);
            f.Put("Carriage", new Vector3(0, 0.55f, 0), new Vector3(1.0f, 0.2f, D - 1.2f), vTimber);
            f.Put("Log", new Vector3(0, 0.95f, 1.2f), new Vector3(0.62f, 0.62f, 3.6f), vLog);
            for (int i = 0; i < 5; i++)
                f.Put("Planks", new Vector3(W / 2 - 1.2f, 0.18f + i * 0.12f, -0.5f), new Vector3(1.2f, 0.1f, 3.4f), vPlank, new Vector3(0, i * 2, 0));
            f.Put("Sawdust", new Vector3(-W / 2 + 1.3f, 0.2f, 1.6f), new Vector3(1.6f, 0.4f, 1.3f), vStraw, new Vector3(0, 20, 0), false);
        }
        if (b.wheel != null && b.wheel.Length == 2)
        {
            Vector3 wc = Centre(b.wheel[0], b.wheel[1]);
            WaterWheel(f.root, wc, f.root.position, terrain, saw ? 0f : D / 2 - 1.3f);   // (into the corn mill only as far as the pit wheel)
        }
        var dp = DoorPoint(f, new Vector3(0, 0, D / 2 + 1.0f), b.resident, b.lines);
        if (dp != null) points.Add(dp);
    }

    static Vector3 villageCentre;
    static Vector3 Centre(float x, float z) => new Vector3(villageCentre.x + x, villageCentre.y, villageCentre.z + z);

    // A plank bridge with a gentle hump, railed both sides, on piles in the river
    static void PlankBridge(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        var root = new GameObject(b.name).transform;
        root.SetParent(parent, false);
        Quaternion r = Quaternion.Euler(0, b.yaw, 0);
        Vector3 a = c - r * Vector3.forward * (b.d / 2), e = c + r * Vector3.forward * (b.d / 2);
        a.y = GroundAt(terrain, a); e.y = GroundAt(terrain, e);
        const int pieces = 9;
        float hump = 0.9f, W = b.w;
        Vector3 Pt(float u) => Vector3.Lerp(a, e, u) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * hump + 0.02f);
        for (int i = 0; i < pieces; i++)
        {
            Vector3 p0 = Pt(i / (float)pieces), p1 = Pt((i + 1) / (float)pieces);
            Quaternion q = Quaternion.LookRotation(p1 - p0, Vector3.up);
            Vector3 m = (p0 + p1) / 2;
            Solid("Deck", root, m + q * Vector3.down * 0.08f, new Vector3(W, 0.16f, (p1 - p0).magnitude + 0.05f), q, vPlank);
            foreach (int s in new[] { -1, 1 })
            {
                GameObject rail = Solid("Rail", root, m + q * new Vector3(s * (W / 2 - 0.05f), 1.0f, 0), new Vector3(0.1f, 0.1f, (p1 - p0).magnitude + 0.05f), q, vLogDark);
                Object.DestroyImmediate(rail.GetComponent<Collider>());
                Solid("Rail Post", root, p0 + q * new Vector3(s * (W / 2 - 0.05f), 0.5f, 0), new Vector3(0.12f, 1.0f, 0.12f), q, vLogDark);
                if (i > 0 && i < pieces && i % 2 == 0)
                {
                    float waterY = Mathf.Min(a.y, e.y) - 2.5f;
                    Vector3 pile = p0 + q * new Vector3(s * (W / 2 - 0.2f), 0, 0);
                    GameObject pl = Solid("Pile", root, new Vector3(pile.x, (pile.y + waterY) / 2, pile.z), new Vector3(0.3f, pile.y - waterY, 0.3f), Quaternion.identity, vLogDark);
                    Object.DestroyImmediate(pl.GetComponent<Collider>());
                }
            }
        }
    }

    static void Barn(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer);
        float W = b.w, D = b.d, H = 6.8f, t = 0.26f;
        f.Put("Wall Back", new Vector3(0, H / 2, -D / 2), new Vector3(W, H, t), vPlank, default, true, true);
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Wall Side", new Vector3(s * W / 2, H / 2, 0), new Vector3(t, H, D), vPlank, default, true, true);
            f.Put("Wall Front", new Vector3(s * (W / 4 + 1.15f), H / 2, D / 2), new Vector3(W / 2 - 2.3f, H, t), vPlank, default, true, true);
            // the big doors stand open
            f.Put("Barn Door", new Vector3(s * 3.9f, 2.2f, D / 2 + 1.2f), new Vector3(0.14f, 4.4f, 2.3f), vTimber, new Vector3(0, s * 10, 0));
        }
        Way(f, new Vector3(0, 0, D / 2 - 0.5f), Vector3.forward, 4.2f, true);
        f.Put("Door Head", new Vector3(0, 5.2f, D / 2), new Vector3(4.6f, 1.6f, t), vPlank, default, true, true);
        for (float x = -W / 2; x <= W / 2; x += 0.5f)
            f.Put("Board Seam", new Vector3(x, H / 2, -D / 2 - 0.11f), new Vector3(0.04f, H, 0.02f), vLogDark, default, false);
        float rise = W * 0.5f;
        Gable(f, "Gables", H, W, rise, D, vPlank, true);
        Roof(f, H, rise, W, D, 0.5f, vShingle, true);
        f.Put("Loft Door", new Vector3(0, H + 1.2f, D / 2 + 0.03f), new Vector3(1.6f, 1.6f, 0.06f), vGlass, default, false);
        f.Put("Hay", new Vector3(0, H + 0.9f, D / 2 - 0.3f), new Vector3(1.4f, 0.8f, 0.5f), vStraw, default, false);
        f.Put("Hoist Beam", new Vector3(0, H + 2.4f, D / 2 + 0.9f), new Vector3(0.22f, 0.22f, 2.0f), vLogDark, default, false);
        for (int i = 0; i < 3; i++)
            f.Put("Hay Bale", new Vector3(-2.4f + i * 1.3f, 0.4f, D / 2 - 1.6f), new Vector3(1.2f, 0.8f, 0.8f), vStraw);
    }

    static void Pen(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, -1, 0.02f);
        float W = b.w, D = b.d;
        void FenceRun(Vector3 p0, Vector3 p1)
        {
            Vector3 run = p1 - p0; float len = run.magnitude;
            float yaw = Mathf.Atan2(run.x, run.z) * Mathf.Rad2Deg;
            for (int k = 0; k <= Mathf.CeilToInt(len / 2f); k++)
                f.Put("Fence Post", Vector3.Lerp(p0, p1, k / Mathf.Max(1f, Mathf.Ceil(len / 2f))) + Vector3.up * 0.55f, new Vector3(0.14f, 1.1f, 0.14f), vLogDark);
            foreach (float y in new[] { 0.45f, 0.9f })
                f.Put("Fence Rail", (p0 + p1) / 2 + Vector3.up * y, new Vector3(0.08f, 0.1f, len), vTimber, new Vector3(0, yaw, 0));
        }
        Vector3 bl = new Vector3(-W / 2, 0, -D / 2), br = new Vector3(W / 2, 0, -D / 2), fl = new Vector3(-W / 2, 0, D / 2), fr = new Vector3(W / 2, 0, D / 2);
        FenceRun(bl, br); FenceRun(bl, fl); FenceRun(br, fr);
        FenceRun(fl, new Vector3(-0.8f, 0, D / 2)); FenceRun(new Vector3(0.8f, 0, D / 2), fr);   // a gap for the gate
        f.Put("Trough", new Vector3(W / 2 - 1.2f, 0.25f, -D / 2 + 0.8f), new Vector3(1.6f, 0.5f, 0.5f), vTimber);
        var goats = new[] { new Vector3(-2.5f, 0, -1.5f), new Vector3(1.0f, 0, -2.2f), new Vector3(2.6f, 0, 0.8f), new Vector3(-1.2f, 0, 1.6f) };
        for (int i = 0; i < goats.Length; i++)
        {
            Material coat = i == 0 ? vCloth : Matte("Village Goat", new Color(0.55f, 0.45f, 0.36f));   // Abigail is the little white one
            float s = i == 0 ? 0.75f : 1f, yaw = i * 77f;
            Quaternion q = Quaternion.Euler(0, yaw, 0);
            Vector3 g = goats[i];
            f.Put(i == 0 ? "Abigail" : "Goat", g + Vector3.up * 0.55f * s, new Vector3(0.4f, 0.4f, 0.9f) * s, coat, new Vector3(0, yaw, 0));
            f.Put("Goat Head", g + q * new Vector3(0, 0.85f, 0.5f) * s, new Vector3(0.24f, 0.3f, 0.34f) * s, coat, new Vector3(-20, yaw, 0), false);
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                    f.Put("Goat Leg", g + q * new Vector3(sx * 0.14f, 0.18f, sz * 0.32f) * s, new Vector3(0.08f, 0.36f, 0.08f) * s, vLogDark, new Vector3(0, yaw, 0), false);
        }
    }

    static void Watchtower(Transform parent, VBuilding b, Vector3 c, Terrain terrain, out Vector3 top)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, -1, 0.02f);
        float W = b.w, H = 10f;
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
            {
                f.Put("Leg", new Vector3(sx * W / 2, (H + 3.2f) / 2, sz * W / 2), new Vector3(0.3f, H + 3.2f, 0.3f), vLogDark);
                f.Put("Brace", new Vector3(sx * W / 2, H * 0.45f, 0), new Vector3(0.14f, H * 0.95f, 0.14f), vLog, new Vector3(sz * 38, 0, 0), false);
            }
        f.Put("Platform", new Vector3(0, H, 0), new Vector3(W + 0.6f, 0.2f, W + 0.6f), vPlank);
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Parapet", new Vector3(s * (W / 2 + 0.25f), H + 0.55f, 0), new Vector3(0.1f, 0.9f, W + 0.6f), vPlank);
            if (s < 0) f.Put("Parapet", new Vector3(0, H + 0.55f, s * (W / 2 + 0.25f)), new Vector3(W + 0.6f, 0.9f, 0.1f), vPlank);
            else foreach (int q in new[] { -1, 1 }) f.Put("Parapet", new Vector3(q * (W / 4 + 0.5f), H + 0.55f, W / 2 + 0.25f), new Vector3(W / 2 - 0.4f, 0.9f, 0.1f), vPlank);
        }
        f.Put("Tower Roof", new Vector3(0, H + 3.4f, 0), new Vector3(W + 1.4f, 0.2f, W + 1.4f), vShingle);
        f.Put("Brazier", new Vector3(W / 2 - 0.4f, H + 0.5f, -W / 2 + 0.4f), new Vector3(0.6f, 0.4f, 0.6f), vIron);
        Lantern(f, new Vector3(W / 2 - 0.4f, H + 0.85f, -W / 2 + 0.4f), 14f);
        // the ladder up the front, and a gap in the parapet to climb in at
        var climb = f.Put("Tower Ladder", new Vector3(0, H / 2 + 0.055f, W / 2 + 0.38f), new Vector3(0.8f, H + 0.11f, 0.12f), vTimber); climb.GetComponent<Renderer>().enabled = false; climb.AddComponent<LuminarClimbable>().ladder = true;
        f.Put("Ladder Rail L", new Vector3(-0.35f, H / 2, W / 2 + 0.25f), new Vector3(0.08f, H, 0.08f), vTimber, new Vector3(-6, 0, 0), false);
        f.Put("Ladder Rail R", new Vector3(0.35f, H / 2, W / 2 + 0.25f), new Vector3(0.08f, H, 0.08f), vTimber, new Vector3(-6, 0, 0), false);
        for (float y = 0.3f; y < H; y += 0.35f)
            f.Put("Rung", new Vector3(0, y, W / 2 + 0.25f + (H / 2 - y) * 0.1f), new Vector3(0.7f, 0.05f, 0.05f), vTimber, default, false);
        // the flag of Luminar in the village's colours, from a staff on the roof
        f.Put("Flag Staff", new Vector3(-W / 2, H + 4.6f, -W / 2), new Vector3(0.08f, 2.6f, 0.08f), vTimber);
        f.Put("Flag Arm", new Vector3(-W / 2 + 0.55f, H + 5.82f, -W / 2), new Vector3(1.15f, 0.06f, 0.06f), vTimber, default, false);
        ArmsCloth(f.root, new Vector3(-W / 2 + 0.55f, H + 5.8f, -W / 2), Quaternion.Euler(0, 90f, 0), 1.0f, 1.25f, villageNow, 12f);
        top = f.World(new Vector3(0.4f, H + 0.1f, 0.3f));
    }

    static void Palisade(Transform parent, VPalisade p, Terrain terrain, out Vector3 gateInside)
    {
        var root = new GameObject("Palisade").transform;
        root.SetParent(parent, false);
        float step = 0.48f / p.radius * Mathf.Rad2Deg, gateHalf = p.gate_width / 2f / p.radius * Mathf.Rad2Deg;
        int n = 0;
        for (float a = p.from_deg; a <= p.to_deg; a += step)
        {
            if (Mathf.Abs(Mathf.DeltaAngle(a, p.gate_deg)) < gateHalf) continue;
            Vector3 at = Centre(Mathf.Cos(a * Mathf.Deg2Rad) * p.radius, Mathf.Sin(a * Mathf.Deg2Rad) * p.radius);
            float g = GroundAt(terrain, at), h = 3.2f + ((n * 7) % 5) * 0.12f;
            Solid("Stake", root, new Vector3(at.x, g + h / 2 - 0.3f, at.z), new Vector3(0.44f, h, 0.44f), Quaternion.Euler(0, -a, 0), vLog);
            GameObject tip = Solid("Stake Point", root, new Vector3(at.x, g + h - 0.3f, at.z), new Vector3(0.3f, 0.3f, 0.3f), Quaternion.Euler(45, -a, 45), vLog);
            Object.DestroyImmediate(tip.GetComponent<Collider>());
            n++;
        }
        // the gate: tall posts, a lintel with the village's name board, the leaves standing open, lanterns
        float ga = p.gate_deg * Mathf.Deg2Rad;
        Vector3 gc = Centre(Mathf.Cos(ga) * p.radius, Mathf.Sin(ga) * p.radius);
        Vector3 outward = new Vector3(Mathf.Cos(ga), 0, Mathf.Sin(ga));
        Quaternion gr = Quaternion.LookRotation(outward, Vector3.up);
        float gy = GroundAt(terrain, gc);
        var gate = new GameObject("East Gate").transform;
        gate.SetParent(root, false); gate.SetPositionAndRotation(new Vector3(gc.x, gy, gc.z), gr);
        var f = new Frame { root = gate, floor = gy };
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Gate Post", new Vector3(s * (p.gate_width / 2 + 0.2f), 2.3f, 0), new Vector3(0.6f, 4.6f, 0.6f), vLogDark);
            f.Put("Gate Leaf", new Vector3(s * (p.gate_width / 2 + 0.1f), 1.5f, -1.2f), new Vector3(0.14f, 2.9f, 2.2f), vLog, new Vector3(0, s * 8, 0));
            Lantern(f, new Vector3(s * (p.gate_width / 2 + 0.2f), 3.4f, 0.45f));
        }
        f.Put("Gate Lintel", new Vector3(0, 4.4f, 0), new Vector3(p.gate_width + 1.6f, 0.5f, 0.6f), vLogDark);
        f.Put("Name Board", new Vector3(0, 3.75f, 0.35f), new Vector3(2.6f, 0.6f, 0.08f), vPlank, default, false);
        gateInside = gate.TransformPoint(new Vector3(1.2f, 0, -2.0f));
    }

    // The town square: paving, the well in the middle, market stalls, a stage, the oak, benches, lamp posts and a notice board
    static void TownSquare(Transform parent, VSquare s, Terrain terrain, int wallLayer)
    {
        Vector3 c = Centre(s.x, s.z);
        Frame f = MakeFrame(parent, "Town Square", c, s.yaw, s.w, s.d, terrain, -1, 0.04f);
        f.Put("Paving", new Vector3(0, -0.06f, 0), new Vector3(s.w, 0.14f, s.d), vPaving);
        for (float x = -s.w / 2 + 2; x < s.w / 2; x += 2)   // the setts' joints
            f.Put("Sett Joint", new Vector3(x, 0.012f, 0), new Vector3(0.05f, 0.01f, s.d), vDarkStone, default, false);
        for (float z = -s.d / 2 + 2; z < s.d / 2; z += 2)
            f.Put("Sett Joint", new Vector3(0, 0.012f, z), new Vector3(s.w, 0.01f, 0.05f), vDarkStone, default, false);
        foreach (int k in new[] { -1, 1 })   // kerbs
        {
            f.Put("Kerb", new Vector3(k * s.w / 2, 0.02f, 0), new Vector3(0.3f, 0.2f, s.d + 0.3f), vDarkStone, default, false);
            f.Put("Kerb", new Vector3(0, 0.02f, k * s.d / 2), new Vector3(s.w + 0.3f, 0.2f, 0.3f), vDarkStone, default, false);
        }
        foreach (int sx in new[] { -1, 1 })   // lamp posts and benches at the corners
            foreach (int sz in new[] { -1, 1 })
            {
                Vector3 corner = new Vector3(sx * (s.w / 2 - 1.2f), 0, sz * (s.d / 2 - 1.2f));
                f.Put("Lamp Post", corner + Vector3.up * 1.6f, new Vector3(0.16f, 3.2f, 0.16f), vIron);
                Lantern(f, corner + Vector3.up * 3.3f, 10f);
                Bench(f, corner + new Vector3(-sx * 2.2f, 0, 0), 90);
            }
    }

    static readonly List<LuminarUsePoint> wellPoints = new List<LuminarUsePoint>();
    static void Well(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, -1, 0.04f);
        for (int k = 0; k < 8; k++)   // an octagonal stone ring
        {
            Quaternion q = Quaternion.Euler(0, k * 45, 0);
            f.Put("Well Stone", q * new Vector3(0, 0.45f, 1.0f), new Vector3(0.9f, 0.9f, 0.3f), vStone, new Vector3(0, k * 45, 0));
        }
        if (b.dry)   // Dusthaven's old town well: no water, dark down the shaft, a rope ladder pegged to its lip
        {
            f.Put("Well Dark", new Vector3(0, 0.2f, 0), new Vector3(1.7f, 0.05f, 1.7f), tDark != null ? tDark : vGlass, default, false);
            f.Put("Rope Ladder", new Vector3(0, 0.2f, 0.75f), new Vector3(0.5f, 1.6f, 0.04f), vStraw, new Vector3(-15, 0, 0), false);
            var u = new GameObject("The Well").AddComponent<LuminarUsePoint>();
            u.transform.SetParent(f.root, false); u.transform.localPosition = new Vector3(0, 0, -1.9f);
            u.action = LuminarUsePoint.ActionKind.Talk; u.label = b.name; u.verb = "Look down"; u.speaker = b.name; u.reach = 2.4f;
            u.lines = b.lines != null && b.lines.Length > 0 ? b.lines : new[] { "The well is dry." };
            wellPoints.Add(u);
            // and the way down: the rope ladder into the cisterns (menu 16 builds them); you come back up here
            var down = new GameObject("Down the Rope Ladder").AddComponent<LuminarUsePoint>();
            down.transform.SetParent(f.root, false); down.transform.localPosition = new Vector3(0, 0, 1.5f);
            down.action = LuminarUsePoint.ActionKind.Enter; down.label = "the rope ladder (down into the cisterns)"; down.scene = CisternsScene; down.arriveAt = "Well Ladder Foot"; down.reach = 1.8f;
            down.lines = new[] { "You swing over the lip and climb down the rope ladder, a long way, into dry cool air." };
            wellPoints.Add(down);
            var lip = new GameObject("Dry Well Lip"); lip.transform.SetParent(f.root, false); lip.transform.localPosition = new Vector3(0, 0.1f, 2.6f); lip.transform.localRotation = Quaternion.identity;
            var place = f.root.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 6f;
        }
        else
        {
            f.Put("Well Water", new Vector3(0, 0.2f, 0), new Vector3(1.7f, 0.05f, 1.7f), vWater, default, false);
            if (b.name != "The Cistern by the Great Gate")   // (Hellgate's has its own story) a dipper on the rim: a drink of cold water
            {
                var u = new GameObject("The Dipper").AddComponent<LuminarUsePoint>(); u.transform.SetParent(f.root, false); u.transform.localPosition = new Vector3(0, 0, 1.6f);
                u.action = LuminarUsePoint.ActionKind.Talk; u.verb = "Drink from"; u.label = char.ToLower(b.name[0]) + b.name.Substring(1); u.reach = 1.9f; u.custom = u.gameObject.AddComponent<LuminarWellDrink>(); wellPoints.Add(u);
            }
        }
        foreach (int s in new[] { -1, 1 })
            f.Put("Well Post", new Vector3(s * 1.05f, 1.3f, 0), new Vector3(0.16f, 2.6f, 0.16f), vTimber);
        f.Put("Well Roof", new Vector3(0, 2.75f, 0), new Vector3(2.8f, 0.14f, 2.4f), vTerracotta, new Vector3(0, 0, 0), false);
        f.Put("Windlass", new Vector3(0, 1.9f, 0), new Vector3(2.0f, 0.14f, 0.14f), vLogDark, default, false);
        f.Put("Bucket", new Vector3(0.3f, 1.4f, 0), new Vector3(0.3f, 0.3f, 0.3f), vTimber, default, false);
    }

    static Frame Stall(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int index)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, -1, 0.06f);
        float W = b.w, D = b.d;
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
                f.Put("Stall Post", new Vector3(sx * (W / 2 - 0.1f), sz > 0 ? 1.35f : 1.6f, sz * (D / 2 - 0.1f)), new Vector3(0.14f, sz > 0 ? 2.7f : 3.2f, 0.14f), vTimber);
        f.Put("Counter", new Vector3(0, 0.5f, D / 2 - 0.3f), new Vector3(W, 1.0f, 0.5f), vPlank);
        f.Put("Awning", new Vector3(0, 3.0f, 0.1f), new Vector3(W + 0.4f, 0.06f, D + 0.6f), index % 2 == 0 ? vAwningA : vAwningB, new Vector3(12, 0, 0), false);
        f.Put("Crate", new Vector3(-W / 2 + 0.5f, 0.25f, -D / 2 + 0.5f), new Vector3(0.6f, 0.5f, 0.6f), vTimber);
        return f;   // market day (browser V309) fills it
    }

    static void Stage(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, -1, 0.06f);
        float W = b.w, D = b.d, top = 0.28f;   // low enough to step straight up (the knight steps 30 cm)
        f.Put("Stage Boards", new Vector3(0, top / 2 - 0.05f, 0), new Vector3(W, top + 0.1f, D), vPlank);
        foreach (int s in new[] { -1, 1 })
            f.Put("Stage Post", new Vector3(s * (W / 2 - 0.15f), 1.7f, -D / 2 + 0.15f), new Vector3(0.18f, 3.4f, 0.18f), vTimber);
        f.Put("Stage Beam", new Vector3(0, 3.35f, -D / 2 + 0.15f), new Vector3(W, 0.18f, 0.18f), vTimber, default, false);
        for (int k = 0; k < 7; k++)   // bunting
            f.Put("Bunting", new Vector3(-W / 2 + 0.5f + k * (W - 1f) / 6f, 3.05f, -D / 2 + 0.2f), new Vector3(0.35f, 0.4f, 0.02f), k % 2 == 0 ? vAwningA : vAwningB, new Vector3(0, 0, 45), false);
    }

    static void Garden(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, -1, 0.02f);
        f.Put("Bed", new Vector3(0, 0.02f, 0), new Vector3(b.w, 0.08f, b.d), vSoil, default, false);
        for (float x = -b.w / 2 + 0.6f; x < b.w / 2; x += 0.9f)
            f.Put("Crop Row", new Vector3(x, 0.22f, 0), new Vector3(0.35f, 0.35f, b.d - 0.6f), vGreen, default, false);
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Garden Rail", new Vector3(0, 0.5f, s * b.d / 2), new Vector3(b.w, 0.08f, 0.08f), vTimber);
            f.Put("Garden Rail", new Vector3(s * b.w / 2, 0.5f, 0), new Vector3(0.08f, 0.08f, b.d), vTimber);
        }
    }

    static void Yard(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, -1, 0.02f);
        switch (b.kind)
        {
            case "hives":
                for (int k = 0; k < 4; k++)
                {
                    Column(f.root, "Skep", f.World(new Vector3(-1.8f + k * 1.2f, 0, 0)), 0.7f, 0.5f, vStraw);
                    Column(f.root, "Skep Top", f.World(new Vector3(-1.8f + k * 1.2f, 0.5f, 0)), 0.45f, 0.3f, vStraw);
                }
                break;
            case "woodpile":
                for (int row = 0; row < 3; row++)
                    for (int k = 0; k < 6 - row; k++)
                        f.Put("Firewood", new Vector3(-1.2f + k * 0.48f + row * 0.24f, 0.2f + row * 0.36f, 0), new Vector3(0.38f, 0.38f, 1.0f), vLog);
                f.Put("Chopping Block", new Vector3(2.0f, 0.3f, 0.6f), new Vector3(0.5f, 0.6f, 0.5f), vLogDark);
                break;
            case "washing":
                foreach (int s in new[] { -1, 1 })
                    f.Put("Line Post", new Vector3(s * b.w / 2, 1.0f, 0), new Vector3(0.1f, 2.0f, 0.1f), vTimber);
                f.Put("Line", new Vector3(0, 1.9f, 0), new Vector3(b.w, 0.02f, 0.02f), vCloth, default, false);
                for (int k = 0; k < 4; k++)
                    f.Put("Washing", new Vector3(-b.w / 2 + 0.9f + k * 1.4f, 1.5f, 0), new Vector3(0.9f, 0.75f, 0.03f), k % 2 == 0 ? vCloth : vAwningB, default, false);
                break;
            case "henhouse":
                f.Put("Hen House", new Vector3(0, 0.7f, 0), new Vector3(b.w, 1.0f, b.d), vPlank);
                f.Put("Hen Roof", new Vector3(0, 1.3f, 0), new Vector3(b.w + 0.3f, 0.1f, b.d + 0.4f), vShingle, new Vector3(-10, 0, 0));
                f.Put("Hen Ramp", new Vector3(0, 0.25f, b.d / 2 + 0.4f), new Vector3(0.4f, 0.04f, 1.0f), vPlank, new Vector3(25, 0, 0), false);
                break;
            case "board":
                foreach (int s in new[] { -1, 1 })
                    f.Put("Board Post", new Vector3(s * 0.8f, 1.0f, 0), new Vector3(0.12f, 2.0f, 0.12f), vTimber);
                f.Put("Notice Board", new Vector3(0, 1.45f, 0), new Vector3(1.8f, 0.9f, 0.08f), vPlank);
                for (int k = 0; k < 3; k++)
                    f.Put("Notice", new Vector3(-0.5f + k * 0.5f, 1.45f + (k % 2) * 0.1f, 0.05f), new Vector3(0.36f, 0.48f, 0.01f), vCloth, default, false);
                f.Put("Board Roof", new Vector3(0, 2.05f, 0), new Vector3(2.1f, 0.08f, 0.5f), vShingle, default, false);
                break;
            case "tree":
                if (villageNow == "Hearthvale") PaintedOak(f.root); else Tree(b.name, f.root.position);
                break;
        }
    }

    // ---------- market day ----------

    static readonly (VFolk who, Vector3 at, float turn)[][] Neighbours =
    {
        new[] { (new VFolk { name = "A neighbor with news", look = "peasant", lines = new[] { "Quiet, isn't it? You should see this square of a Monday.", "Every stall open, and Miriam's honey cakes gone by noon." } }, new Vector3(-0.8f, 0f, 3.4f), 90f),
                (new VFolk { name = "The cooper's wife", look = "peasantF", lines = new[] { "We were just saying how long it's been since the chapel bell rang.", "I still wake at the hour and listen for it." } }, new Vector3(0.5f, 0f, 3.5f), 270f) },
        new[] { (new VFolk { name = "An old shepherd", look = "elder", lines = new[] { "I come down for the company. The sheep don't say much.", "The Lord is my shepherd, lad. I only borrowed the trade." } }, new Vector3(1.4f, 0f, 2.9f), 20f) },
        new (VFolk, Vector3, float)[0],
        new[] { (new VFolk { name = "A girl with an apple", look = "child", lines = new[] { "Are you a real knight? Is that a real sword?", "Mama says market's on Monday and I'm to stop asking." } }, new Vector3(-1.6f, 0f, 3.0f), 200f) },
        new[] { (new VFolk { name = "A traveler from Ironhold", look = "peasant", lines = new[] { "Three days on the road, and I miss the market.", "No matter. The inn's warm, and I'm told the bard is good." } }, new Vector3(0.9f, 0f, 3.2f), 160f) },
    };

    static void MarketDay(Transform root, VillageLayout lay, List<Frame> stalls, Dictionary<string, Vector3> places, Terrain terrain, List<LuminarUsePoint> points)
    {
        VMarket mk = lay.market;
        var marketGo = new GameObject("Market Day");
        marketGo.transform.SetParent(root, false);
        var market = marketGo.AddComponent<LuminarMarket>();
        market.weekday = mk.weekday; market.village = lay.village;
        int i9 = 0; var opens = new List<GameObject>(); var shuts = new List<GameObject>();
        Frame Sub(Frame parent, string name, List<GameObject> list)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent.root, false);
            list.Add(t.gameObject);
            return new Frame { root = t, floor = parent.floor, wallLayer = parent.wallLayer };
        }
        Material[] wares = { vStraw, vCloth, vAwningB, Matte("Market Fish", new Color(0.62f, 0.66f, 0.70f)), vGreen, vFire };
        for (int i = 0; i < stalls.Count && i < mk.stalls.Length; i++)
        {
            Frame st = stalls[i];
            VMarketStall data = mk.stalls[i];
            Frame open = Sub(st, "Open", opens), shut = Sub(st, "Shut", shuts);
            // the counter's front edge is at local z ~ +D/2 - 0.3 (Stall builds it there); goods on top, more on crates beside
            float W = 5.4f, cz = 1.35f;
            switch (data.goods)
            {
                case "cakes":
                    for (int k = 0; k < 8; k++) open.Put("Honey Cake", new Vector3(-1.6f + (k % 4) * 0.5f, 1.08f, cz + (k / 4) * 0.25f - 0.12f), new Vector3(0.3f, 0.12f, 0.3f), vStraw, default, false);
                    open.Put("Honey Pot", new Vector3(1.4f, 1.18f, cz), new Vector3(0.3f, 0.32f, 0.3f), vFire, default, false);
                    break;
                case "cheese":
                    for (int k = 0; k < 5; k++) open.Put("Cheese Wheel", new Vector3(-1.6f + k * 0.75f, 1.1f, cz), new Vector3(0.5f, 0.18f, 0.5f), k % 2 == 0 ? vStraw : vPillow, default, false);
                    break;
                case "cloth":
                    for (int k = 0; k < 4; k++) open.Put("Bolt of Cloth", new Vector3(-1.5f + k * 1.0f, 1.12f, cz), new Vector3(0.8f, 0.22f, 0.3f), k % 2 == 0 ? vAwningB : Matte("Market Purple", new Color(0.45f, 0.22f, 0.50f)), default, false);
                    open.Put("Hanging Cloth", new Vector3(0, 2.0f, -0.8f), new Vector3(3.0f, 1.2f, 0.03f), vAwningA, default, false);
                    break;
                case "fish":
                    for (int k = 0; k < 7; k++) open.Put("Fish", new Vector3(-1.6f + k * 0.5f, 1.06f, cz), new Vector3(0.12f, 0.07f, 0.45f), wares[3], new Vector3(0, 10 * (k % 3), 0), false);
                    open.Put("Ice Tub", new Vector3(1.9f, 0.4f, cz + 0.6f), new Vector3(0.8f, 0.6f, 0.6f), vTimber);
                    break;
                case "veg":
                    for (int k = 0; k < 4; k++)
                    {
                        open.Put("Basket", new Vector3(-1.5f + k * 1.0f, 1.12f, cz), new Vector3(0.6f, 0.25f, 0.4f), vStraw, default, false);
                        open.Put("Produce", new Vector3(-1.5f + k * 1.0f, 1.28f, cz), new Vector3(0.5f, 0.12f, 0.32f), k == 3 ? vAwningA : vGreen, default, false);
                    }
                    break;
                default:   // the pedlar's cart of odds and ends
                    open.Put("Pedlar Cart", new Vector3(0, 0.6f, -0.3f), new Vector3(2.4f, 0.6f, 1.2f), vPlank);
                    foreach (int s in new[] { -1, 1 }) Column(open.root, "Cart Wheel", open.World(new Vector3(s * 1.3f, 0, -0.3f)), 0.9f, 0.12f, vLogDark);
                    for (int k = 0; k < 6; k++) open.Put("Trinket", new Vector3(-1.5f + k * 0.6f, 1.12f, cz), new Vector3(0.18f, 0.18f, 0.18f), wares[k % wares.Length], new Vector3(0, k * 20, 0), false);
                    open.Put("Ribbons", new Vector3(0, 2.2f, cz - 0.2f), new Vector3(2.6f, 0.5f, 0.02f), vAwningA, default, false);
                    break;
            }
            // shut the rest of the week: boards across the counter
            shut.Put("Shutter", new Vector3(0, 1.4f, cz + 0.1f), new Vector3(W - 0.4f, 0.8f, 0.06f), vPlank, default, false);
            shut.Put("Shutter Bar", new Vector3(0, 1.4f, cz + 0.15f), new Vector3(W - 0.2f, 0.1f, 0.06f), vLogDark, default, false);
            // and on those days a few neighbours about the square, passing the time of day (Hearthvale)
            if (lay.village == "Hearthvale" && i9 < Neighbours.Length) foreach (var folk9 in Neighbours[i9]) points.Add(Person(shut.root, folk9.who, shut.World(folk9.at), shut.root.eulerAngles.y + folk9.turn, false));
            i9++;
            // the seller behind the counter, and (for the speciality) something to buy
            if (data.seller != null && !string.IsNullOrEmpty(data.seller.name))
            {
                LuminarUsePoint talk = Person(open.root, data.seller, open.World(new Vector3(0.6f, 0, -0.4f)), open.root.eulerAngles.y, false);
                points.Add(talk);
            }
            if (data.buy != null && data.buy.price > 0)
            {
                var go = new GameObject("Buy: " + data.buy.label);
                go.transform.SetParent(open.root, false);
                go.transform.localPosition = new Vector3(-1.2f, 0, cz + 0.9f);
                var buy = go.AddComponent<LuminarUsePoint>();
                buy.action = LuminarUsePoint.ActionKind.Buy; buy.label = data.buy.label; buy.price = data.buy.price; buy.lines = data.buy.lines;
                buy.speaker = data.seller != null ? data.seller.name : null; buy.give = "potion"; buy.reach = 1.8f;
                points.Add(buy);
            }
        }

        // the fair games and the folk who come to look: market day only
        var fair = new GameObject("Fair");
        fair.transform.SetParent(marketGo.transform, false);
        opens.Add(fair);
        if (mk.games != null)
            foreach (VMarketGame g in mk.games)
            {
                Vector3 c = Centre(g.x, g.z); c.y = GroundAt(terrain, c);
                Frame gf = MakeFrame(fair.transform, g.name, c, 0, 2.4f, 2.4f, terrain, -1, 0.04f);
                var game = gf.root.gameObject.AddComponent<LuminarFairGame>();
                if (g.kind == "strength")
                {
                    game.kind = LuminarFairGame.Kind.Strength;
                    gf.Put("Striker Base", new Vector3(0, 0.15f, 0), new Vector3(1.4f, 0.3f, 1.4f), vPlank);
                    gf.Put("Striker Post", new Vector3(0, 2.6f, -0.4f), new Vector3(0.3f, 5.0f, 0.2f), vAwningA);
                    for (int k = 1; k < 10; k++) gf.Put("Mark", new Vector3(0, 0.3f + k * 0.48f, -0.29f), new Vector3(0.34f, 0.04f, 0.02f), vPillow, default, false);
                    var bell = new GameObject("Bell").transform; bell.SetParent(gf.root, false); bell.localPosition = new Vector3(0, 5.25f, -0.4f);
                    GameObject bellBody = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    bellBody.transform.SetParent(bell, false); bellBody.transform.localPosition = new Vector3(0, -0.15f, 0); bellBody.transform.localScale = new Vector3(0.45f, 0.4f, 0.45f);
                    bellBody.GetComponent<Renderer>().sharedMaterial = Matte("Lift Bell", new Color(0.70f, 0.52f, 0.22f));
                    Object.DestroyImmediate(bellBody.GetComponent<Collider>());
                    GameObject puck = gf.Put("Puck", new Vector3(0, 0.5f, -0.22f), new Vector3(0.24f, 0.14f, 0.14f), vIron, default, false);
                    puck.isStatic = false; bell.gameObject.isStatic = false; bellBody.isStatic = false;
                    game.bell = bell; game.puck = puck.transform; game.postHeight = 4.4f;
                    gf.Put("Pad", new Vector3(0, 0.32f, 0.35f), new Vector3(0.5f, 0.05f, 0.5f), vDoor, default, false);
                    gf.Put("Mallet", new Vector3(0.9f, 0.6f, 0.4f), new Vector3(0.08f, 1.2f, 0.08f), vTimber, new Vector3(0, 0, 15), false);
                    gf.Put("Mallet Head", new Vector3(1.05f, 1.2f, 0.4f), new Vector3(0.25f, 0.25f, 0.45f), vTimber, default, false);
                }
                else
                {
                    game.kind = LuminarFairGame.Kind.Rings;
                    gf.Put("Peg Board", new Vector3(0, 0.6f, -0.6f), new Vector3(2.2f, 0.1f, 0.9f), vPlank);
                    for (int k = 0; k < 5; k++) gf.Put("Peg", new Vector3(-0.88f + k * 0.44f, 0.82f, -0.6f), new Vector3(0.06f, 0.36f, 0.06f), vAwningA, default, false);
                    foreach (int s2 in new[] { -1, 1 }) gf.Put("Board Leg", new Vector3(s2 * 1.0f, 0.3f, -0.6f), new Vector3(0.1f, 0.6f, 0.8f), vLogDark, default, false);
                    gf.Put("Throw Line", new Vector3(0, 0.02f, 1.2f), new Vector3(2.0f, 0.02f, 0.08f), vPillow, default, false);
                    for (int k = 0; k < 6; k++) gf.Put("Ring", new Vector3(-0.6f + (k % 3) * 0.2f, 0.92f + (k / 3) * 0.04f, 1.6f), new Vector3(0.22f, 0.03f, 0.22f), vStraw, default, false);
                    Box(gf, "Ring Table", new Vector3(-0.4f, 0, 1.6f), new Vector3(0.9f, 0.88f, 0.6f), 0, vTimber, 0f);
                }
                var use = new GameObject("Play");
                use.transform.SetParent(gf.root, false);
                use.transform.localPosition = new Vector3(0, 0, g.kind == "strength" ? 0.9f : 1.4f);
                var up = use.AddComponent<LuminarUsePoint>();
                up.action = LuminarUsePoint.ActionKind.Game; up.label = g.name; up.game = game; up.reach = 2.0f;
                points.Add(up);
            }
        if (mk.folk != null)
            foreach (VMarketFolk fk in mk.folk)
            {
                Vector3 c = Centre(fk.x, fk.z); c.y = GroundAt(terrain, c) + 0.04f;
                points.Add(Person(fair.transform, new VFolk { name = fk.name, look = fk.look, lines = fk.lines }, c, 160f, false));
            }
        // bunting across the square between the corner lamps
        if (lay.square != null)
        {
            VSquare sq = lay.square;
            Vector3 sc = Centre(sq.x, sq.z); sc.y = GroundAt(terrain, sc);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 a = sc + new Vector3(-sq.w / 2 + 1.2f, 3.4f, side * (sq.d / 2 - 1.2f)), b = sc + new Vector3(sq.w / 2 - 1.2f, 3.4f, side * (sq.d / 2 - 1.2f));
                int n = 24;
                for (int k = 0; k <= n; k++)
                {
                    float u = k / (float)n;
                    Vector3 p = Vector3.Lerp(a, b, u) + Vector3.down * Mathf.Sin(u * Mathf.PI) * 0.9f;
                    GameObject flag = Solid("Bunting", fair.transform, p, new Vector3(0.35f, 0.4f, 0.02f), Quaternion.Euler(0, 0, 45), k % 3 == 0 ? vAwningA : k % 3 == 1 ? vAwningB : vStraw);
                    Object.DestroyImmediate(flag.GetComponent<Collider>());
                }
            }
        }
        // the notice board tells you when
        if (mk.notice != null && places.TryGetValue("The Notice Board", out Vector3 nb))
        {
            var go = new GameObject("Read: the notice board");
            go.transform.SetParent(root, false);
            go.transform.position = nb + Vector3.up * 0.04f;
            var u = go.AddComponent<LuminarUsePoint>();
            u.action = LuminarUsePoint.ActionKind.Talk; u.label = "the notice board"; u.verb = "Read"; u.speaker = "The notice board"; u.lines = mk.notice; u.reach = 2.2f;
            points.Add(u);
        }
        market.open = opens.ToArray();
        market.shut = shuts.ToArray();
        foreach (var g in opens) g.SetActive(false);   // the clock decides at play
    }

    // ---------- folk ----------

    static Color LookColor(string look) => look switch
    {
        "peasantF" => new Color(0.66f, 0.36f, 0.30f),
        "elder" => new Color(0.52f, 0.50f, 0.56f),
        "child" => new Color(0.42f, 0.62f, 0.78f),
        "soldier" => new Color(0.50f, 0.54f, 0.62f),
        _ => new Color(0.46f, 0.52f, 0.30f),
    };

    // A villager: a coloured body and a head, standing (or sitting) where they belong, with something to say
    // the side quest this villager gives, if any: the giver's own name in the browser data (Widow Hannah, Martha the baker,
    // Brother Silas) against the villager's (Hannah the goatherd, Martha, Old Silas), in the village being built
    static string villageNow;
    static string ErrandFor(string folkName)
    {
        if (string.IsNullOrEmpty(folkName) || LuminarStory.Story.sideQuests == null) return null;
        foreach (var q in LuminarStory.Story.sideQuests)
        {
            if (q.town != villageNow || string.IsNullOrEmpty(q.giver)) continue;
            string giver = q.giver == "Martha the baker" ? "Martha" : q.giver;   // the baker is Martha of the Sawyer's House
            if (folkName == giver) return q.id;
        }
        return null;
    }

    static LuminarUsePoint Person(Transform parent, VFolk who, Vector3 at, float yaw, bool sitting)
    {
        float scale = who.look == "child" ? 0.72f : who.look == "elder" ? 0.95f : 1f;
        GameObject actor = Npc(who.name, at, null, scale, who.look ?? "peasant");
        actor.transform.SetParent(parent, true);
        actor.transform.rotation = Quaternion.Euler(0, yaw, 0);
        if (sitting)   // sat on the bench: the rig sits them; a shorter collider
        {
            actor.GetComponent<LuminarRig>().pose = LuminarRig.Pose.Sit;
            var col = actor.GetComponent<CapsuleCollider>();
            col.height *= 0.7f; col.center = new Vector3(0, col.height / 2f, 0);
        }
        var talk = new GameObject("Talk");
        talk.transform.SetParent(actor.transform, false);
        var point = talk.AddComponent<LuminarUsePoint>();
        point.action = LuminarUsePoint.ActionKind.Talk;
        point.label = who.name;
        point.lines = who.lines;
        point.reach = 2.4f;
        if (who.after != null && who.after.Length > 0) { point.afterFlag = ChapelFlag; point.linesAfter = who.after; }   // once the village's chapel is free
        point.errand = ErrandFor(who.name);
        ShopFor(point, who.name);
        GamesFor(point, who.name, who.lines);
        if (who.name.StartsWith("Dame Elspeth"))   // the Marshal of the Lists: out to the tiltyard (the joust), and back to her
        {
            var ms = talk.AddComponent<LuminarListsMarshal>(); ms.who = "Dame Elspeth"; point.custom = ms; point.verb = "Talk to";
            var gate = new GameObject(ListsGateWorld); gate.transform.SetParent(parent, true);
            gate.transform.SetPositionAndRotation(at + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0.05f, 1.6f), Quaternion.Euler(0, yaw + 180f, 0));
        }
        string raceKey = (who.name, villageNow) switch   // the towns' horse-masters: out to their racecourses (the steeplechase), and back to them
        {
            ("The Stablemaster", "Stormgate") => "stormgate", ("Seth the horse-breeder", "Hearthvale") => "hearthvale",
            ("Horsemaster Joab", "Ironhold") => "ironhold", ("Zerah the horse-dealer", "Dusthaven") => "dusthaven", _ => null
        };
        if (raceKey != null)
        {
            var ms = talk.AddComponent<LuminarListsMarshal>(); ms.who = who.name; ms.racecourse = true; ms.course = raceKey; ms.scene = RaceScene; ms.arriveAt = "The Racecourse (arrival)"; point.custom = ms;
            var gate = new GameObject(LuminarRaceRules.Def(raceKey).gate); gate.transform.SetParent(parent, true);
            gate.transform.SetPositionAndRotation(at + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0.05f, 1.6f), Quaternion.Euler(0, yaw + 180f, 0));
        }
        if (who.name == "Hunter Esau")   // he lends a bow and sets the marks (LuminarHuntMaster)
        {
            var hm = talk.AddComponent<LuminarHuntMaster>(); hm.who = who.name; hm.lines = point.lines; hm.after = point.linesAfter; hm.afterFlag = point.afterFlag; point.custom = hm; point.verb = "Talk to";
        }
        if (who.name == "Surfer Zeb" && villageNow == "Saltmere")   // out to Saltmere Point (the surf breaks), and back to him on the Long Pier
        {
            var sf = talk.AddComponent<LuminarSurfer>(); sf.who = who.name; sf.scene = SurfScene; sf.arriveAt = SurfArrive; sf.spot = "saltmere"; point.custom = sf; point.verb = "Talk to";
            var gate = new GameObject(SurfPierWorld); gate.transform.SetParent(parent, true);
            gate.transform.SetPositionAndRotation(at + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0.05f, 1.6f), Quaternion.Euler(0, yaw + 180f, 0));
        }
        if (who.name == "Eldan the Sage")   // his trials, and the companions he keeps in his glade (LuminarEldan)
        {
            EldanDress(actor.transform);
            var el = talk.AddComponent<LuminarEldan>(); el.who = who.name; el.idle = who.lines; point.eldan = el;
        }
        if (point.games != null) point.verb = "Sit with";
        return point;
    }

    // the keepers: an inn's keeper makes up a bed and sells from the kitchen; the general stores; the forges (LuminarShop)
    static readonly (string village, string who, string kind, string title, string greet)[] Keepers = {
        ("Hearthvale", "Bess the innkeeper", "inn", "Hearth & Home Inn", "A bed and a hot supper, knight. What'll it be?"),
        ("Ironhold", "The innkeeper", "inn", "The Anvil Rest Inn", "Beds upstairs, stew on the fire. Mind the smiths, they snore."),
        ("Ironhold", "The Master Smith", "smith", "The Great Forge", "Steel from the Deepcut's own iron. Every blade proved on the anvil."),
        ("Saltmere", "The innkeeper", "inn", "The Salty Anchor", "Room with a view of the harbour, and the gulls for free."),
        ("Thornwood", "The innkeeper", "inn", "The Hollow Log Inn", "Rest under the old oak, knight. The beds smell of pine."),
        ("Thornwood", "The trader", "store", "The Woodcutter's Trade", "Leather and draughts for the road through the wood."),
        ("Dusthaven", "The innkeeper", "inn", "The Oasis Rest", "Cool water and a cool bed, out of the sun."),
        ("Crystalpeak", "Hannah of the Warm Hearth", "inn", "The Warm Hearth", "Come in out of the cold. The brothers' bread is still warm."),
        ("Ashfield", "The innkeeper", "inn", "The Cinder Rest", "The roof's new and the beds are dry. That's more than most of Ashfield."),
        ("Ashfield", "The Emberforge master", "smith", "The Emberforge", "The forge-fire never went out, even when the town did. What do you need?"),
        ("Stormgate", "The innkeeper", "inn", "The Gilded Gate Inn", "The finest beds in the realm, knight, and the king's own ale."),
        ("Stormgate", "A merchant", "store", "The Market Hall", "Wares from every corner of the realm!"),
        ("Shadowmere", "The innkeeper", "inn", "The Lantern Rest", "Lantern stays lit all night here. Rest easy."),
        ("Shadowmere", "A hooded trader", "store", "The Mistmarket", "Wares for those who walk in shadow.") };
    static void ShopFor(LuminarUsePoint point, string who)
    {
        foreach (var k in Keepers)
        {
            if (k.village != villageNow || k.who != who) continue;
            var shop = point.gameObject.AddComponent<LuminarShop>();
            shop.kind = k.kind; shop.title = k.title; shop.keeper = who; shop.greet = new[] { k.greet };
            point.shop = shop;
            return;
        }
    }

    // Tobias the miller's house: where a new knight wakes (LuminarGame finds the start by name), and outside its door the
    // hooded stranger who offers him a companion (LuminarCompanionMeet)
    static void TobiasDoor(Transform root, Dictionary<string, Vector3> places, Dictionary<string, Vector3> doors, VillageLayout lay, Terrain terrain)
    {
        const string house = "The Miller's House";
        if (!places.TryGetValue(house, out Vector3 c) || !doors.TryGetValue(house, out Vector3 d)) return;
        Vector3 o = d - c; o.y = 0f; if (o.sqrMagnitude < 0.01f) return; o.Normalize();
        float yaw = Quaternion.LookRotation(o).eulerAngles.y;
        var start = new GameObject(LuminarGame.NewGameStart);
        start.transform.SetParent(root, true);
        start.transform.SetPositionAndRotation(d - o * 2.4f + Vector3.up * 1.0f, Quaternion.Euler(0, yaw, 0));   // in the hall, facing the door
        var mark = new GameObject("Tobias's Door (the stranger)");
        mark.transform.SetParent(root, true);
        mark.transform.position = d;
        var meet = mark.AddComponent<LuminarCompanionMeet>();
        meet.door = mark.transform; meet.outward = o;
        float nearest = 30f; if (lay.lanes != null) foreach (var ln in lay.lanes)   // the lane that passes nearest his door
            {
                var at = new List<Vector3>(); for (int i = 0; i + 1 < ln.points.Length; i += 2) { Vector3 p = Centre(ln.points[i], ln.points[i + 1]); p.y = GroundAt(terrain, p); at.Add(p); }
                for (int i = 0; i + 1 < at.Count; i++) { Vector3 a = at[i], b = at[i + 1], q = d; a.y = b.y = q.y = 0f; Vector3 ab = b - a; float off = (a + ab * Mathf.Clamp01(Vector3.Dot(q - a, ab) / Mathf.Max(0.01f, ab.sqrMagnitude)) - q).magnitude; if (off < nearest) { nearest = off; meet.lane = at.ToArray(); } }
            }
        var who = MakeFolk("elder", "A green-hooded traveller", mark.transform, 7);
        if (who != null)
        {
            who.transform.position = d + o * 4f;
            EldanDress(who.transform);   // (it is Eldan, though he doesn't say so)
            meet.stranger = who;
        }
    }

    // Eldan's look (the browser's sage): a green hood and robe, a long white beard, and his staff with its lit head. The same
    // on the hooded stranger outside Tobias's door, and on the sage in his glade.
    static void EldanDress(Transform who)
    {
        if (who.Find("Eldan's staff") != null) return;   // (he's as the artist painted him, his staff in his hand: LuminarSceneBuilder.Painted)
        Material green = Matte("Eldan Robe", new Color(0.16f, 0.32f, 0.18f)), beard = Matte("Eldan Beard", new Color(0.93f, 0.92f, 0.88f)), wood = Matte("Eldan Staff", new Color(0.36f, 0.24f, 0.14f));
        GameObject Part(PrimitiveType k, string n, Vector3 at, Vector3 size, Material m, Vector3 rot = default)
        {
            var go = GameObject.CreatePrimitive(k); go.name = n; Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(who, false); go.transform.localPosition = at; go.transform.localScale = size; go.transform.localEulerAngles = rot;
            go.GetComponent<Renderer>().sharedMaterial = m; return go;
        }
        Part(PrimitiveType.Cylinder, "Robe", new Vector3(0, 0.7f, -0.02f), new Vector3(0.5f, 0.62f, 0.4f), green);
        Part(PrimitiveType.Cylinder, "Robe Hem", new Vector3(0, 0.16f, -0.02f), new Vector3(0.6f, 0.08f, 0.5f), green);
        Part(PrimitiveType.Sphere, "Hood", new Vector3(0, 1.68f, -0.07f), new Vector3(0.3f, 0.32f, 0.32f), green);
        Part(PrimitiveType.Capsule, "Beard", new Vector3(0, 1.38f, 0.11f), new Vector3(0.14f, 0.16f, 0.08f), beard, new Vector3(-8, 0, 0));
        Part(PrimitiveType.Cylinder, "Staff", new Vector3(0.34f, 0.95f, 0.12f), new Vector3(0.04f, 0.95f, 0.04f), wood);
        Part(PrimitiveType.Sphere, "Staff Light", new Vector3(0.34f, 1.95f, 0.12f), Vector3.one * 0.12f, Glow("Eldan's Staff Light", new Color(0.7f, 1f, 0.6f), 3f));
    }

    // the patron at each inn's table plays dice, draughts and Lumenfyre (LuminarInnGames)
    static void GamesFor(LuminarUsePoint point, string who, string[] lines)
    {
        if (who != "A patron") return;
        string inn = "the inn";
        foreach (var k in Keepers) if (k.village == villageNow && k.kind == "inn") { inn = k.title; break; }
        var g = point.gameObject.AddComponent<LuminarInnGames>();
        g.village = villageNow; g.inn = inn; g.who = who; g.lines = lines;
        point.games = g;
    }

    // ---------- the whole village ----------

    static void BuildVillages(Terrain terrain, int wallLayer, LuminarVillageClock clock, List<LuminarUsePoint> points)
    {
        string dir = $"{WorldDir}/Villages";
        if (!Directory.Exists(dir)) return;
        VillageMaterials();
        foreach (string file in Directory.GetFiles(dir, "*.json"))
        {
            var lay = JsonUtility.FromJson<VillageLayout>(File.ReadAllText(file));
            if (lay == null || lay.buildings == null || lay.centre == null) continue;
            if (quickVillage != null && lay.village != quickVillage) continue;   // testing one village by itself
            villageCentre = new Vector3(lay.centre[0], lay.centre[1], lay.centre[2]);
            villageNow = lay.village; layNow = lay;
            TownMaterials(); HarbourMaterials(); DesertMaterials(); AshMaterials();
            Transform root = new GameObject(lay.village + " (village)").transform;
            if (lay.forest != null) ForestBegin(root, terrain, wallLayer, points);
            var seats = new Dictionary<string, Vector3>();
            var doors = new Dictionary<string, Vector3>();
            var places = new Dictionary<string, Vector3>();
            Vector3 towerTop = Vector3.zero, gateInside = Vector3.zero;
            if (lay.square != null && lay.square.w > 0) TownSquare(root, lay.square, terrain, wallLayer);
            int stalls = 0;
            var stallFrames = new List<Frame>();
            var gates = new List<VBuilding>();
            foreach (VBuilding b in lay.buildings)
            {
                ClearOfTrunk(b);
                Vector3 c = Centre(b.x, b.z);
                c.y = GroundAt(terrain, c);
                places[b.name] = c;
                deckLift = b.deck; var tree = b.deck > 0f && b.kind != "ropebridge" ? TreeNear(c, 14f) : null; deckTop = tree != null ? DeckTop(tree, terrain) : float.NaN;
                stiltFloor = b.stilt && b.kind != "boardwalk" ? SeaY + 1.8f : float.NaN; if (!float.IsNaN(stiltFloor)) for (int i = -1; i <= 1; i++) for (int k = -1; k <= 1; k++) stiltFloor = Mathf.Max(stiltFloor, GroundAt(terrain, c + Quaternion.Euler(0, b.yaw, 0) * new Vector3(i * b.w / 2, 0, k * b.d / 2)) + 0.05f); if (!float.IsNaN(stiltFloor)) stiltFloor = Mathf.Max(stiltFloor, BoardsBy(b, terrain) - 0.05f);
                if (lay.forest != null && ForestPiece(root, b, c, terrain, wallLayer, points)) continue;   // the Forest of Disillusionment's own pieces
                if (lay.look == "capital" && CapitalPiece(root, b, c, terrain, wallLayer, points)) continue;   // Stormgate's own pieces (Stormgate.cs)
                switch (b.kind)
                {
                    case "log": { LogHouse(root, b, c, terrain, wallLayer, points, out Vector3 seat, out Vector3 door); seats[b.name] = seat; doors[b.name] = door; break; }
                    case "cottage": { Cottage(root, b, c, terrain, wallLayer, points, out Vector3 seat, out Vector3 door); seats[b.name] = seat; doors[b.name] = door; break; }
                    case "chapel": Chapel(root, b, c, terrain, wallLayer, points); if (b.dark) Desecrate(root, b.name); break;
                    case "inn": Inn(root, b, c, terrain, wallLayer, points); break;
                    case "mill": Mill(root, b, c, terrain, wallLayer, false, points); break;
                    case "sawmill": Mill(root, b, c, terrain, wallLayer, true, points); break;
                    case "bridge": PlankBridge(root, b, c, terrain); break;
                    case "barn": Barn(root, b, c, terrain, wallLayer); break;
                    case "pen": Pen(root, b, c, terrain); break;
                    case "watchtower": Watchtower(root, b, c, terrain, out towerTop); break;
                    case "well": Well(root, b, c, terrain); if (b.name == "The Cistern by the Great Gate") wellPoints.Add(CisternPoint(root, c)); points.AddRange(wellPoints); wellPoints.Clear(); break;
                    case "stall": stallFrames.Add(Stall(root, b, c, terrain, stalls++)); break;
                    case "stage": Stage(root, b, c, terrain); break;
                    case "garden": Garden(root, b, c, terrain); break;
                    case "tomb": ShepherdsTomb(root, b, c, terrain, wallLayer, points); break;
                    case "pasture": SheepPasture(root, b, c, terrain); break;
                    case "banner": BannerPole(root, b, c, terrain, string.IsNullOrEmpty(b.town) ? lay.village : b.town); break;
                    case "keep": Keep(root, b, c, terrain, wallLayer, points); break;
                    case "gate": gates.Add(b); break;
                    case "forge": Forge(root, b, c, terrain, wallLayer, points); break;
                    case "smelter": Smelter(root, b, c, terrain, wallLayer, points); break;
                    case "mine": Mine(root, b, c, terrain, points); break;
                    case "headframe": Headframe(root, b, c, terrain, wallLayer); break;
                    case "shed": SortingShed(root, b, c, terrain, wallLayer); break;
                    case "slag": SlagHeap(root, b, c, terrain); break;
                    case "anvil": case "brazier": case "rack": case "barrels": case "cart": TownSmall(root, b, c, terrain); break;
                    case "training": TrainingGround(root, b, c, terrain, points); break;   // (Training.cs)
                    case "yard": case "apron": break;   // level ground only (the terrain generator's)
                    case "quay": Quay(root, b, c, terrain); break;
                    case "breakwater": Breakwater(root, b, c, terrain); break;
                    case "lighthouse": Lighthouse(root, b, c, terrain, points); break;
                    case "ship": case "boat": Ship(root, b, c); points.AddRange(boatPoints); boatPoints.Clear(); break;
                    case "crane": Crane(root, b, c, terrain); break;
                    case "market": FishMarket(root, b, c, terrain, points); break;
                    case "racks": Racks(root, b, c, terrain); break;
                    case "slip": Slip(root, b, c, terrain); break;
                    case "pier": Pier(root, b, c); break;
                    case "boardwalk": Boardwalk(root, b, c, terrain); break;
                    case "grotto": Headland(root, b, c, points); break;
                    case "bigtree": BigTree(root, b, c, terrain); break;
                    case "ropebridge": RopeBridge(root, b, c, terrain); break;
                    case "stones": OldStones(root, b, c, terrain, points); break;
                    case "firering": FireRing(root, b, c, terrain); break;
                    case "sawpit": SawPit(root, b, c, terrain); break;
                    case "bazaar": Bazaar(root, b, c, terrain, wallLayer, points); break;
                    case "souk": Souk(root, b, c, terrain); break;
                    case "tent": Tent(root, b, c, terrain, points); break;
                    case "pool": Pool(root, b, c, terrain); break;
                    case "palm": Palm(root, b, c, terrain); break;
                    case "serai": Caravanserai(root, b, c, terrain, wallLayer); break;
                    case "camel": Camel(root, b, c, terrain); break;
                    case "court": Court(root, b, c, terrain, wallLayer); break;
                    case "arch": TownArch(root, b, c, terrain, wallLayer); break;
                    case "cactus": Cactus(root, b, c, terrain); break;
                    case "jugs": Jugs(root, b, c, terrain); break;
                    case "cardo": Cardo(root, b, c, terrain, wallLayer); break;
                    case "pgate": PilgrimGate(root, b, c, terrain, wallLayer, points); break;
                    case "cloister": Cloister(root, b, c, terrain, wallLayer); break;
                    case "refugetower": RefugeTower(root, b, c, terrain, wallLayer, points); break;
                    case "hermitage": Hermitage(root, b, c, terrain, wallLayer, points); break;
                    case "adit": Adit(root, b, c, terrain, wallLayer, points); break;
                    case "wayside": Wayside(root, b, c, terrain, points); break;
                    case "lookout": Lookout(root, b, c, terrain, points); break;
                    case "hives": Hives(root, b, c, terrain); break;
                    case "arcade": Arcade(root, b, c, terrain, wallLayer); break;
                    case "citadel": Citadel(root, b, c, terrain, wallLayer, points); break;
                    case "spices": Spices(root, b, c, terrain); break;
                    case "rugrack": RugRack(root, b, c, terrain); break;
                    case "platform": Platform(root, b, c, terrain); break;
                    case "terrace": Terrace(root, b, c, terrain); break;
                    case "falls": Falls(root, b, c, terrain, points); break;
                    case "ruin": Ruin(root, b, c, terrain, wallLayer); RuinDressing(root, b, c, terrain, points); break;
                    case "circlewall": CircleWall(root, b, terrain, wallLayer, points); break;
                    case "statue": KingStatue(root, b, c, terrain); break;
                    case "throne": ThroneHall(root, b, c, terrain, wallLayer, points); break;
                    case "vault": VaultStair(root, b, c, terrain, wallLayer, points); break;
                    case "bastion": Bastion(root, b, c, terrain, wallLayer); break;
                    case "kingstombs": KingsTombs(root, b, c, terrain, wallLayer, points); break;
                    case "kingscourt": KingsCourt(root, b, c, terrain, wallLayer); break;
                    case "chimney": LoneChimney(root, b, c, terrain); break;
                    case "belltower": BellTower(root, b, c, terrain, wallLayer); break;
                    case "cellar": CellarDoor(root, b, c, terrain, points); break;
                    case "frame": HouseFrame(root, b, c, terrain); break;
                    case "barrow": Barrow(root, b, c, terrain, points); break;
                    case "stairs": Stairs(root, b, c); break;
                    default: Yard(root, b, c, terrain); break;
                }
            }
            if (lay.village == "Hearthvale") TobiasDoor(root, places, doors, lay, terrain);   // a new game wakes here; out of the door, the stranger with the companions
            // the town walls (the gates stand in them), and the rails
            float wallH = 7f;
            walkTops.Clear();
            // Dusthaven's walls are golden limestone with square towers (Jerusalem's, Constantinople's)
            if (lay.look == "mountain") MonasteryDress(root, lay.buildings);   // Crystalpeak: the brothers' carving on everything they built
            if (lay.look == "ash") AshDress(root, lay, terrain);              // Ashfield: the burnt town, and how it greens once the chapel is free
            bool desertWalls = lay.look == "desert" && lay.walls != null && lay.walls.Length > 0;
            if (tStone == null) TownMaterials();
            Material keepS = tStone, keepD = tStoneDark;
            if (desertWalls) { tStone = Matte("Jerusalem Stone", new Color(0.86f, 0.75f, 0.56f)); tStoneDark = Matte("Jerusalem Stone Shade", new Color(0.70f, 0.59f, 0.43f)); squareTowers = true; }
            if (lay.walls != null)
                foreach (VWall w in lay.walls) { TownWall(root, w, gates, terrain); if (!w.inner && w.height > 0) wallH = w.height; }
            if (lay.look == "capital") wallH = 9f;   // Stormgate's gatehouses stand as tall as its curtain's walk
            foreach (VBuilding g in gates)
            {
                Vector3 gc = Centre(g.x, g.z); gc.y = GroundAt(terrain, gc);
                Gatehouse(root, g, gc, terrain, wallH);
            }
            if (desertWalls) { tStone = keepS; tStoneDark = keepD; squareTowers = false; }
            if (lay.look == "capital") CapitalDress(root, lay, terrain, points);   // Stormgate: one look for the whole city (StormgateDress.cs)
            if (lay.rails != null) foreach (VLane r in lay.rails) Rails(root, r, terrain);
            if (lay.ring != null && lay.ring.points != null && lay.ring.points.Length >= 6)
            {
                HomesteadRing(root, lay.ring, points);
                var farm = new GameObject("The Homestead (his to build and farm)").AddComponent<LuminarHomestead>(); farm.transform.SetParent(root, false); farm.transform.position = Centre(0, 0); farm.water = vWater; farm.kin = Household(farm.transform);
            }
            if (lay.forest != null) ForestFinish(root, lay);
            deckLift = 0f; deckTop = stiltFloor = float.NaN;
            if (lay.palisade != null && lay.palisade.radius > 0) Palisade(root, lay.palisade, terrain, out gateInside);
            if (lay.market != null && lay.market.stalls != null)
                MarketDay(root, lay, stallFrames, places, terrain, points);

            MakeWaysIn(root, terrain);   // steps down from every door that stands above the ground outside it (WaysIn.cs)

            // folk: porch-sitters go in at dusk and come out at dawn (their routine walks them to the door); workers keep their posts
            int n = 0;
            if (lay.folk != null)
                foreach (VFolk who in lay.folk)
                {
                    Vector3 at; float yaw;
                    if (who.sit && seats.TryGetValue(who.at, out Vector3 seat))
                    {
                        at = seat + Vector3.down * 0.42f; yaw = Quaternion.LookRotation(doors[who.at] - seat).eulerAngles.y + 180f;
                        at = OneEnd(root, seat, at);   // toward one end of the bench: there's room for the knight beside them
                    }
                    else if (who.top && towerTop != Vector3.zero) { at = towerTop; yaw = 160f; }
                    else if (who.at == "gate" && gateInside != Vector3.zero) { at = gateInside; yaw = 0f; }
                    else if (who.wall && who.offset != null && who.offset.Length == 2 && places.TryGetValue(who.at, out Vector3 wnear) && walkTops.Count > 0)   // on the wall-walk
                    { at = WalkSpotNear(wnear + new Vector3(who.offset[0], 0, who.offset[1])); yaw = who.face >= 0f ? who.face : 0f; }
                    else if (who.offset != null && who.offset.Length == 2 && places.TryGetValue(who.at, out Vector3 near))   // a set spot near a building
                    { at = near + new Vector3(who.offset[0], 0, who.offset[1]); at.y = GroundAt(terrain, at) + who.deck; yaw = who.face >= 0f ? who.face : 200f; }
                    else if (places.TryGetValue(who.at, out Vector3 p)) { at = p + new Vector3(1.8f, 0, 2.4f); at.y = GroundAt(terrain, at); yaw = 200f; }
                    else continue;
                    LuminarUsePoint talk = Person(root, who, at, yaw, who.sit);
                    points.Add(talk);
                    if (who.talk != null && who.talk.Length > 0)   // what they say depends on what has happened
                    {
                        var ft = talk.gameObject.AddComponent<LuminarFlagTalk>(); ft.stages = who.talk; ft.place = lay.village == "Homestead" ? "Forest of Disillusionment" : lay.village;
                        talk.flagTalk = ft;
                    }
                    if (!string.IsNullOrEmpty(who.flag))   // only there once the story says so (Brother Tubal, out of his cage)
                    {
                        var holder = new GameObject(who.name + " (once " + who.flag + ")").transform;
                        holder.SetParent(root, false);
                        talk.transform.parent.SetParent(holder, true);
                        holder.gameObject.AddComponent<LuminarFlagShow>().flag = who.flag;
                    }
                    if (who.sit && doors.TryGetValue(who.at, out Vector3 door) && clock != null)
                    {
                        Transform post = Marker($"Post {who.name}", at);
                        post.rotation = Quaternion.Euler(0, yaw, 0);
                        Transform doorMark = Marker($"Door {who.name}", door);
                        var routine = new GameObject($"Routine - {who.name}").AddComponent<LuminarNpcRoutine>();
                        routine.transform.SetParent(root, false);
                        routine.role = LuminarNpcRoutine.Role.Adult;
                        routine.scheduleKey = $"v:{lay.village.ToLowerInvariant()}:{who.name.ToLowerInvariant()}";
                        routine.clock = clock;
                        routine.actor = talk.transform.parent;
                        routine.post = post; routine.door = doorMark;
                        routine.pathToDoor = new Transform[0];
                    }
                    n++;
                }
            SetOnFloors(root, terrain);   // nobody in a floor, or in the furniture
            if (lay.village == "Ironhold") PaintIronhold(root, lay, terrain);   // and his Ironhold (Ironhold.cs)
            if (lay.village == "Hearthvale") { AddChores(root, points); PaintValley(root, lay, terrain); Signpost(root, lay, points); }   // the artist's paint over all of it (Paint.cs)
            Debug.Log($"Luminar: built {lay.village} — {lay.buildings.Length} buildings and yards, {n} villagers.");
        }
    }
}
