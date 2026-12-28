using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

// Menu 6: the Forest of Disillusionment and the Homestead meadow in it (Tools/world/villages/homestead.py lays it out; the
// generator has already cut its gorges, raised its bluffs and graded its trails). Built here: the meadow's ring of old
// trees with its one gate (the King's key opens it), the bridges, the ford, the fallen logs, the woodcutters' camp, the
// three caves (their insides lie under the ground below their mouths, from the browser's own cave plans), the rockfall
// and the log-pile Miriam's hammer breaks, the gorges round the hidden places with what crosses them (a log, rock
// stacks, a crook cut where you vault), the hermit's bluff and pond, the hammock, the standing stones and seats, the sword
// in the stone, Robby's tree, Eldan's glade, Sir Aldric's falls and his cave behind them, the lost pilgrims, and the fog.
public static partial class LuminarSceneBuilder
{
    static WorldMeta worldNow;                 // set by menu 6 so a bridge can find its river's water
    static Material fBark, fMoss, fRock, fRockDark, fPale, fLeaf, fFalls, fBlack, fCanvas, fCard, fCardRed, fBlueGlow, fCrystalA, fCrystalB, fCrystalC, fMarble, fRope;
    static readonly List<Vector4> fRings = new List<Vector4>();   // gorges: x, z, inner, outer
    static readonly List<float> fRingFall = new List<float>();
    static Terrain fTerrain;
    const string ForestId = "forest";

    static void ForestBegin(Transform root, Terrain terrain, int wallLayer, List<LuminarUsePoint> points)
    {
        fTerrain = terrain;
        fRings.Clear(); fRingFall.Clear();
        cata = root; Cata = ForestId; cPoints = points; cWall = wallLayer;
        cIron = Mat("Village Iron", new Color(0.30f, 0.30f, 0.32f)); cGold = Mat("Knight Gold", new Color(0.83f, 0.66f, 0.29f));
        cStone = Matte("Forest Rock", new Color(0.47f, 0.46f, 0.42f));
        fBark = Matte("Giant Bark", new Color(0.33f, 0.24f, 0.17f));
        fMoss = Matte("Moss", new Color(0.30f, 0.42f, 0.20f));
        fRock = Matte("Forest Rock", new Color(0.47f, 0.46f, 0.42f));
        fRockDark = Matte("Forest Rock Dark", new Color(0.33f, 0.32f, 0.30f));
        fPale = Matte("Worn Stone", new Color(0.72f, 0.70f, 0.64f));
        fLeaf = Matte("Giant Leaves", new Color(0.20f, 0.36f, 0.16f));
        fFalls = Glow("Falling Water", new Color(0.80f, 0.90f, 1.0f), 0.4f);
        fBlack = Matte("Cave Dark", new Color(0.03f, 0.03f, 0.04f));
        fCanvas = Matte("Tent Canvas", new Color(0.78f, 0.72f, 0.58f));
        fCard = Matte("Playing Card", new Color(0.96f, 0.95f, 0.92f));
        fCardRed = Matte("Card Pip Red", new Color(0.75f, 0.12f, 0.12f));
        fBlueGlow = Glow("Sword Blue", new Color(0.45f, 0.75f, 1f), 3f);
        fCrystalA = Glow("Crystal Blue", new Color(0.42f, 0.85f, 0.94f), 2.5f);
        fCrystalB = Glow("Crystal Violet", new Color(0.60f, 0.48f, 0.94f), 2.5f);
        fCrystalC = Glow("Crystal Green", new Color(0.42f, 0.94f, 0.69f), 2.5f);
        fMarble = Matte("Old Temple Stone", new Color(0.78f, 0.76f, 0.70f));
        fRope = Matte("Rope", new Color(0.62f, 0.50f, 0.32f));
    }

    static float FG(Vector3 p) => GroundAt(fTerrain, p);
    static Vector3 OnGround(Vector3 p) { p.y = FG(p); return p; }
    static Vector3 Dir(float yaw) => Quaternion.Euler(0, yaw, 0) * Vector3.forward;
    static float YawTo(Vector3 from, Vector3 to) { Vector3 d = to - from; return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }

    static GameObject Box(Transform parent, string name, Vector3 at, Vector3 size, Quaternion rot, Material m, bool collide = true)
    {
        var go = Solid(name, parent, at, size, rot, m);
        if (!collide) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }
    static GameObject Hidden(Transform parent, string name, Vector3 at, Vector3 size, Quaternion rot)
    {
        var go = Solid(name, parent, at, size, rot, fBlack);
        Object.DestroyImmediate(go.GetComponent<MeshRenderer>()); Object.DestroyImmediate(go.GetComponent<MeshFilter>());
        return go;
    }
    // a log lying from a to b (its top through the two points): round to look at, a flat strip on top to walk
    static GameObject Log(Transform parent, string name, Vector3 a, Vector3 b, float dia, Material m, bool walk = true, bool moss = true)
    {
        Vector3 mid = (a + b) / 2 + Vector3.down * dia / 2, run = b - a;
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name; go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(mid, Quaternion.LookRotation(run.normalized) * Quaternion.Euler(90, 0, 0));
        go.transform.localScale = new Vector3(dia, run.magnitude / 2f, dia);
        go.GetComponent<Renderer>().sharedMaterial = m;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.isStatic = true;
        Quaternion along = Quaternion.LookRotation(run.normalized);
        if (walk) Hidden(go.transform.parent, name + " (top)", (a + b) / 2 + Vector3.down * 0.12f, new Vector3(dia * 0.75f, 0.24f, run.magnitude), along);
        if (moss) Box(parent, name + " Moss", (a + b) / 2 + Vector3.up * 0.01f, new Vector3(dia * 0.55f, 0.04f, run.magnitude * 0.8f), along, fMoss, false);
        return go;
    }
    static void Boulder(Transform parent, Vector3 at, float size, int seed, Material m = null, bool collide = true)
    {
        float s = 0.75f + (seed * 37 % 10) * 0.05f;
        Box(parent, "Boulder", at + Vector3.up * size * 0.3f, new Vector3(size, size * 0.7f * s, size * 0.85f), Quaternion.Euler((seed % 5 - 2) * 6, seed * 47 % 360, (seed % 3 - 1) * 8), m ?? fRock, collide);
    }
    static LuminarUsePoint FPoint(Transform parent, string name, Vector3 at, LuminarUsePoint.ActionKind kind, string label, string[] lines, float reach = 2.2f)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = at;
        var p = go.AddComponent<LuminarUsePoint>();
        p.action = kind; p.label = label; p.lines = lines; p.reach = reach;
        cPoints.Add(p);
        return p;
    }
    static Transform FlagHolder(Transform parent, string name, string flag, bool invert)
    {
        var t = new GameObject(name).transform; t.SetParent(parent, false);
        var fs = t.gameObject.AddComponent<LuminarFlagShow>(); fs.flag = flag; fs.invert = invert;
        return t;
    }
    static float RiverWater(Vector3 at, out float halfWidth)
    {
        halfWidth = 3f;
        float best = float.MaxValue, y = float.NaN;
        if (worldNow != null && worldNow.rivers != null)
            foreach (var r in worldNow.rivers)
                for (int i = 0; i + 3 < r.points.Length; i += 4)
                {
                    float d = new Vector2(r.points[i] - at.x, r.points[i + 2] - at.z).sqrMagnitude;
                    if (d < best) { best = d; y = r.points[i + 1]; halfWidth = r.points[i + 3]; }
                }
        return float.IsNaN(y) || best > 30f * 30f ? FG(at) + 0.3f : y;
    }
    static float LakeLevel(string name, float fallback)
    {
        if (worldNow != null && worldNow.lakes != null) foreach (var l in worldNow.lakes) if (l.name == name) return l.level;
        return fallback;
    }
    // walk out from a crossing's middle, both ways along yaw, to the first dry ground above the water
    static void Banks(Vector3 c, float yaw, float water, float maxHalf, out Vector3 a, out Vector3 b)
    {
        Vector3 f = Dir(yaw);
        a = c - f * maxHalf; b = c + f * maxHalf;
        for (float s = 1f; s <= maxHalf; s += 0.25f) { Vector3 p = c - f * s; if (FG(p) > water + 0.6f) { a = p; break; } }
        for (float s = 1f; s <= maxHalf; s += 0.25f) { Vector3 p = c + f * s; if (FG(p) > water + 0.6f) { b = p; break; } }
        a = OnGround(a - f * 1.5f); b = OnGround(b + f * 1.5f);
    }

    static bool ForestPiece(Transform root, VBuilding b, Vector3 c, Terrain terrain, int wallLayer, List<LuminarUsePoint> points)
    {
        switch (b.kind)
        {
            case "gorge": Gorge(root, b, c); return true;
            case "timberbridge": ForestBridge(root, b, c, false); return true;
            case "stonebridge": ForestBridge(root, b, c, true); return true;
            case "ford": Ford(root, b, c); return true;
            case "felled": FelledLog(root, b, c); return true;
            case "ladderbluff": LadderBluff(root, b, c); return true;
            case "chest": { var ch = MakeChest(b.name.Replace(" ", "").ToLowerInvariant(), b.style == "potion" ? LuminarChest.Contents.Potion : LuminarChest.Contents.Gold, c, b.yaw, Mathf.RoundToInt(b.w)); if (b.lines != null && b.lines.Length > 0) ch.lines = b.lines; return true; }
            case "homegate": HomeGate(root, b, c); return true;
            case "aldricfalls": AldricFalls(root, b, c); return true;
            case "camp": Camp(root, b, c, terrain); return true;
            case "cave": ForestCave(root, b, c); return true;
            case "logpile": LogPile(root, b, c); return true;
            case "hammock": Hammock(root, b, c); return true;
            case "verse": case "standing": VerseStone(root, b, c); return true;
            case "seat": SeatStone(root, b, c); return true;
            case "swordstone": SwordStone(root, b, c); return true;
            case "stillpool": StillPool(root, b, c); return true;
            case "axe": LostAxe(root, b, c); return true;
            case "robbytree": RobbyTree(root, b, c); return true;
            case "card": PlayingCard(root, b, c); return true;
            case "eldan": EldanGlade(root, b, c); return true;
            case "pilgrims": Pilgrims(root, b, c); return true;
            case "demon": { var cl = MakeClaw(c + Vector3.up * 0.1f, Mathf.Max(20, Mathf.RoundToInt(b.w)), 4, b.name); cl.transform.SetParent(root, true); return true; }
            case "marker": return true;
        }
        return false;
    }

    // ---------- gorges and what crosses them ----------
    static void Gorge(Transform root, VBuilding b, Vector3 c)
    {
        float r = b.w, half = b.d;
        var t = new GameObject(b.name + " (gorge)").transform; t.SetParent(root, false); t.position = c;
        Vector3 f = Dir(b.yaw);
        Vector3 Out(float rr) => OnGround(new Vector3(c.x, 0, c.z) + f * rr);
        float rimLow = float.MaxValue;
        for (int k = 0; k < 24; k++)
        {
            Vector3 d = Dir(k * 15f);
            rimLow = Mathf.Min(rimLow, FG(c + d * (r + half + 0.6f)), FG(c + d * (r - half - 0.6f)));
        }
        fRings.Add(new Vector4(c.x, c.z, r - half + 0.4f, r + half - 0.4f));
        fRingFall.Add(rimLow - 2.0f);
        Vector3 outer = Out(r + half + 1.2f), inner = Out(r - half - 1.2f);
        float floorY = rimLow - b.h0 - 4f;
        for (int k = 0; k < 6; k++)   // a few stones fallen to the bottom
        {
            Vector3 p = new Vector3(c.x, 0, c.z) + Dir(b.yaw + 40 + k * 55) * (r + (k % 2 - 0.5f) * half * 0.4f);
            Boulder(t, OnGround(p) + Vector3.down * 0.3f, 1.2f + (k % 3) * 0.4f, k + 3, fRockDark, false);
        }
        switch (b.style)
        {
            case "log":
            {
                Vector3 a = outer + Vector3.up * 0.28f, e = inner + Vector3.up * 0.28f;
                Log(t, "Mossy Log", a - f * 1.0f, e + f * 1.0f, 1.0f, fBark);
                Vector3 back = a - f * 1.4f;   // the root plate where it tore out of the bank
                Box(t, "Root Plate", back + Vector3.down * 0.2f, new Vector3(3.2f, 2.6f, 0.6f), Quaternion.LookRotation(f), fRockDark);
                for (int k = 0; k < 3; k++)
                {
                    Vector3 s = Vector3.Lerp(a, e, 0.25f + k * 0.25f) + Quaternion.LookRotation(f) * new Vector3(k % 2 == 0 ? 0.55f : -0.55f, -0.2f, 0);
                    Box(t, "Branch Stub", s, new Vector3(0.18f, 0.18f, 0.9f), Quaternion.LookRotation(f) * Quaternion.Euler(0, k % 2 == 0 ? 70 : -70, 0), fBark, false);
                }
                break;
            }
            case "stacks2": case "stack1":
            {
                float[] at = b.style == "stack1" ? new[] { r } : new[] { r + half / 3f, r - half / 3f };
                float topOut = outer.y, topIn = inner.y, size = b.style == "stack1" ? 1.9f : 1.5f;
                for (int k = 0; k < at.Length; k++)
                {
                    float u = Mathf.InverseLerp(r + half, r - half, at[k]);
                    float top = Mathf.Lerp(topOut, topIn, u) + 0.1f;
                    Vector3 p = new Vector3(c.x, 0, c.z) + f * at[k];
                    Box(t, "Rock Stack", new Vector3(p.x, (top + floorY) / 2, p.z), new Vector3(size, top - floorY, size), Quaternion.Euler(0, b.yaw + 12 * k, 0), fRock);
                    Box(t, "Worn Top", new Vector3(p.x, top + 0.02f, p.z), new Vector3(size * 0.8f, 0.04f, size * 0.8f), Quaternion.Euler(0, b.yaw + 12 * k, 0), fPale, false);
                }
                // pale stones set by the trail mark the way across, the way such ways are marked
                for (int k = 0; k < 3; k++) Box(t, "Pale Marker", OnGround(outer + f * (1.2f + k * 0.6f) + Quaternion.LookRotation(f) * new Vector3(k % 2 == 0 ? 0.4f : -0.4f, 0, 0)) + Vector3.up * 0.05f, new Vector3(0.3f, 0.1f, 0.25f), Quaternion.Euler(0, k * 40, 0), fPale, false);
                break;
            }
            case "crook":
            {
                CrookMark(outer + f * 0.4f, b.yaw + 180f);
                CrookMark(inner - f * 0.4f, b.yaw);
                foreach (Vector3 p in new[] { inner - f * 1.3f, outer + f * 1.3f })   // the old iron rings on posts the woodsmen roped from
                {
                    Column(t, "Ring Post", p + Vector3.down * 0.3f, 0.18f, 2.3f, fBark);
                    for (int k = 0; k < 8; k++)
                    {
                        Quaternion q = Quaternion.LookRotation(f) * Quaternion.Euler(0, 0, k * 45f);
                        Box(t, "Iron Ring", p + Vector3.up * 2.1f + q * new Vector3(0, 0.17f, 0), new Vector3(0.12f, 0.04f, 0.04f), q, cIron, false);
                    }
                }
                break;
            }
        }
        var place = t.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name.Replace(" (inner)", ""); place.radius = r + half + 2f;
    }

    // ---------- the streams ----------
    static void ForestBridge(Transform root, VBuilding b, Vector3 c, bool stone)
    {
        float water = RiverWater(c, out float hw);
        Banks(c, b.yaw, water, Mathf.Max(6f, b.d / 2f), out Vector3 a, out Vector3 e);
        var t = new GameObject(b.name).transform; t.SetParent(root, false); t.position = c;
        float w = b.w;
        Material deck = stone ? fPale : vPlank, side = stone ? fRock : vTimber;
        int n = 10;
        Vector3 P(float u) => Vector3.Lerp(a, e, u) + Vector3.up * (0.25f + Mathf.Max(0f, water + 1.4f - Mathf.Lerp(a.y, e.y, u)) * Mathf.Sin(Mathf.PI * u) + 0.6f * Mathf.Sin(Mathf.PI * u));
        for (int k = 0; k < n; k++)
        {
            Vector3 p0 = P((float)k / n), p1 = P((k + 1f) / n);
            Quaternion q = Quaternion.LookRotation(p1 - p0);
            Box(t, "Deck", (p0 + p1) / 2 + Vector3.down * (stone ? 0.3f : 0.12f), new Vector3(w, stone ? 0.6f : 0.25f, (p1 - p0).magnitude + 0.05f), q, deck);
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 off = q * new Vector3(s * (w / 2 + (stone ? 0.2f : 0.05f)), 0, 0);
                if (stone) Box(t, "Parapet", (p0 + p1) / 2 + off + Vector3.up * 0.45f, new Vector3(0.4f, 0.9f, (p1 - p0).magnitude + 0.05f), q, side);
                else
                {
                    Box(t, "Rail", (p0 + p1) / 2 + off + Vector3.up * 0.95f, new Vector3(0.12f, 0.12f, (p1 - p0).magnitude + 0.05f), q, side);
                    Box(t, "Post", p0 + off + Vector3.up * 0.45f, new Vector3(0.14f, 0.9f, 0.14f), q, side);
                    Box(t, "Side Guard", (p0 + p1) / 2 + off + Vector3.up * 0.5f, new Vector3(0.05f, 1.0f, (p1 - p0).magnitude), q, side).GetComponent<MeshRenderer>().enabled = false;
                }
            }
        }
        Quaternion run = Quaternion.LookRotation(e - a);
        foreach (Vector3 end in new[] { a, e }) Box(t, "Abutment", end + Vector3.down * 0.5f, new Vector3(w + 1.2f, 1.4f, 2f), run, fRock);
        if (stone) Box(t, "Arch Underside", (a + e) / 2 + Vector3.up * (water - (a.y + e.y) / 2 + 0.2f), new Vector3(w * 0.9f, 0.4f, (e - a).magnitude * 0.55f), run, fRockDark, false);
        if (b.lines != null && b.lines.Length > 0)
        {
            var p = FPoint(t, "Bridge Post", a + run * new Vector3(w / 2 + 0.6f, 0, 0.6f), LuminarUsePoint.ActionKind.Talk, "the bridge post", b.lines, 1.8f);
            p.verb = "Look at"; p.speaker = b.name;
        }
    }

    static void Ford(Transform root, VBuilding b, Vector3 c)
    {
        float water = RiverWater(c, out float hw);
        var t = new GameObject(b.name).transform; t.SetParent(root, false); t.position = c;
        Vector3 f = Dir(b.yaw);
        int k = 0;
        for (float s = -b.d / 2; s <= b.d / 2; s += 1.5f, k++)
        {
            Vector3 p = c + f * s + Quaternion.Euler(0, b.yaw, 0) * new Vector3((k % 2 - 0.5f) * 0.5f, 0, 0);
            float g = FG(p);
            if (g > water - 0.05f) continue;   // dry bank: no stone needed
            float top = water + 0.35f;
            Box(t, "Stepping Stone", new Vector3(p.x, (top + g - 1f) / 2, p.z), new Vector3(1.1f, top - g + 1f, 1.0f), Quaternion.Euler(0, k * 29, 0), fRock);
            Box(t, "Stone Moss", new Vector3(p.x, top + 0.01f, p.z), new Vector3(0.6f, 0.03f, 0.5f), Quaternion.Euler(0, k * 29 + 10, 0), fMoss, false);
        }
    }

    static void FelledLog(Transform root, VBuilding b, Vector3 c)
    {
        float water = RiverWater(c, out float hw);
        Banks(c, b.yaw, water, Mathf.Max(6f, b.d / 2f), out Vector3 a, out Vector3 e);
        var t = new GameObject(b.name).transform; t.SetParent(root, false); t.position = c;
        Vector3 f = (e - a).normalized;
        Log(t, "Fallen Trunk", a - f * 0.8f + Vector3.up * 0.3f, e + f * 0.8f + Vector3.up * 0.3f, 1.1f, fBark);
        Box(t, "Root Plate", a - f * 1.4f, new Vector3(3.4f, 2.8f, 0.6f), Quaternion.LookRotation(f), fRockDark);
        if (b.lines != null && b.lines.Length > 0)
        {
            var p = FPoint(t, "The Log", a - f * 0.5f + Quaternion.LookRotation(f) * new Vector3(1.6f, 0, 0), LuminarUsePoint.ActionKind.Talk, "the fallen log", b.lines, 1.8f);
            p.verb = "Look at"; p.speaker = b.name.Replace(" (east)", "").Replace(" (Saltwood)", "");
        }
    }

    // ---------- the hermit's bluff: a rock face at its east end, a ladder up it ----------
    static void LadderBluff(Transform root, VBuilding b, Vector3 c)
    {
        var t = new GameObject(b.name).transform; t.SetParent(root, false); t.position = c;
        Vector3 f = Dir(b.yaw);
        float top = FG(c);
        Vector3 face = c + f * 6.5f; float low = FG(face);
        float bottom = Mathf.Min(low, FG(c + f * 3f)) - 1.5f;
        Quaternion q = Quaternion.LookRotation(f);
        Box(t, "Bluff Face", new Vector3(c.x, 0, c.z) + f * 4.0f + Vector3.up * (top + bottom) / 2, new Vector3(b.w, top - bottom, 5f), q, fRock);
        Box(t, "Bluff Face Shelf", new Vector3(c.x, 0, c.z) + f * 3.5f + Vector3.up * (top + bottom) / 2 + q * new Vector3(b.w * 0.4f, -0.5f, 0), new Vector3(2.6f, top - bottom - 1f, 4.6f), q * Quaternion.Euler(0, 14, 0), fRockDark);
        Box(t, "Mossy Top", new Vector3(c.x, top + 0.03f, c.z) + f * 3.6f, new Vector3(b.w - 0.4f, 0.06f, 4.6f), q, fMoss, false);
        // the ladder, on the face: two rails and rungs, and a thin climbable board behind them
        Vector3 foot = new Vector3(c.x, low, c.z) + f * 6.65f;
        float h = top - low + 1.0f;
        foreach (int s in new[] { -1, 1 }) Box(t, "Ladder Rail", foot + q * new Vector3(s * 0.28f, h / 2, 0), new Vector3(0.08f, h, 0.08f), q, vTimber, false);
        for (float y = 0.3f; y < h; y += 0.35f) Box(t, "Ladder Rung", foot + q * new Vector3(0, y, 0), new Vector3(0.56f, 0.05f, 0.05f), q, vTimber, false);
        var board = Hidden(t, "Ladder (climb)", foot + q * new Vector3(0, h / 2, -0.04f), new Vector3(0.7f, h, 0.08f), q);
        board.AddComponent<LuminarClimbable>().ladder = true;
        board.isStatic = false;
    }

    // ---------- the meadow's gate: two old oaks grown into an arch, a gate between, locked till the King's key ----------
    static void HomesteadRing(Transform root, VRing ring, List<LuminarUsePoint> points)
    {
        var t = new GameObject("The Homestead's Ring (no way through but the gate)").transform; t.SetParent(root, false);
        int n = ring.points.Length / 2;
        for (int i = 0; i < n; i++)
        {
            Vector3 p = Centre(ring.points[2 * i], ring.points[2 * i + 1]);
            int j = (i + 1) % n;
            Vector3 q = Centre(ring.points[2 * j], ring.points[2 * j + 1]);
            Vector3 d = q - p; d.y = 0;
            if (d.magnitude > 8f) continue;   // the gate's gap
            float g0 = Mathf.Min(FG(p), FG(q)), g1 = Mathf.Max(FG(p), FG(q));
            Vector3 mid = (p + q) / 2; mid.y = (g0 - 4f + g1 + 30f) / 2;
            Hidden(t, "Ring Wall", mid, new Vector3(1.2f, g1 + 30f - (g0 - 4f), d.magnitude + 0.6f), Quaternion.LookRotation(d));
        }
    }

    static void HomeGate(Transform root, VBuilding b, Vector3 c)
    {
        var t = new GameObject(b.name).transform; t.SetParent(root, false);
        float outYaw = YawTo(new Vector3(villageCentre.x, 0, villageCentre.z), new Vector3(c.x, 0, c.z));   // facing out, down the lane
        t.SetPositionAndRotation(c, Quaternion.Euler(0, outYaw, 0));
        Quaternion q = t.rotation;
        Vector3 R = q * Vector3.right;
        float g = FG(c);
        foreach (int s in new[] { -1, 1 })
        {
            Vector3 trunk = OnGround(c + R * s * 3.7f);
            Column(t, "Old Oak", trunk + Vector3.down * 0.5f, 2.4f, 13f, fBark);
            Column(t, "Old Oak Roots", trunk + Vector3.down * 0.4f, 3.6f, 1.4f, fBark);
            Box(t, "Old Oak (body)", trunk + Vector3.up * 6f, new Vector3(2.2f, 13f, 2.2f), q, fBark).GetComponent<MeshRenderer>().enabled = false;
            Hidden(t, "Gap Fill", OnGround(c + R * s * 4.9f) + Vector3.up * 8f, new Vector3(1.6f, 20f, 1.6f), q);
            // the great boughs reaching in over the lane, meeting overhead
            for (int k = 0; k < 3; k++)
            {
                Vector3 from = trunk + Vector3.up * (6.5f + k * 1.6f), to = new Vector3(c.x, g + 7.8f + k * 0.9f, c.z) + R * (-s * 0.8f) + q * new Vector3(0, 0, (k - 1) * 0.9f);
                var bough = Box(t, "Bough", (from + to) / 2, new Vector3(0.6f - k * 0.1f, 0.6f - k * 0.1f, (to - from).magnitude + 0.5f), Quaternion.LookRotation(to - from), fBark, false);
            }
            Box(t, "Crown", trunk + Vector3.up * 13.5f + R * (-s * 1.5f), new Vector3(7f, 4.5f, 7f), q * Quaternion.Euler(0, 20 * s, 0), fLeaf, false);
        }
        Box(t, "Crown (over the lane)", new Vector3(c.x, g + 10.5f, c.z), new Vector3(6f, 3.4f, 5f), q, fLeaf, false);
        // the gate: two leaves of silvered oak on iron straps, hung from the trunks, swinging in
        Material oak = Matte("Silvered Oak", new Color(0.62f, 0.60f, 0.55f));
        foreach (int s in new[] { -1, 1 })
        {
            var hinge = new GameObject(s < 0 ? "Gate Hinge W" : "Gate Hinge E").transform;
            hinge.SetParent(t, false); hinge.position = OnGround(c + R * s * 2.45f); hinge.rotation = q;
            hinge.gameObject.isStatic = false;
            for (int k = 0; k < 5; k++)
            {
                var bar = Solid("Gate Bar", hinge, hinge.position + Vector3.up * 1.2f + R * (-s) * (0.25f + k * 0.5f), new Vector3(0.14f, 2.4f, 0.12f), q, oak);
                bar.isStatic = false;
            }
            foreach (float y in new[] { 0.5f, 1.9f })
            {
                var rail = Solid("Gate Rail", hinge, hinge.position + Vector3.up * y + R * (-s) * 1.2f, new Vector3(2.4f, 0.16f, 0.14f), q, oak);
                rail.isStatic = false;
                var strap = Solid("Iron Strap", hinge, hinge.position + Vector3.up * y + R * (-s) * 0.5f + q * new Vector3(0, 0, 0.09f), new Vector3(1.0f, 0.08f, 0.03f), q, cIron);
                strap.isStatic = false; Object.DestroyImmediate(strap.GetComponent<Collider>());
            }
            var sensor = new GameObject("Gate (opens with the key)");
            sensor.transform.SetParent(t, false); sensor.transform.position = c;
            var swing = sensor.AddComponent<LuminarSwingDoor>();
            swing.hinge = hinge; swing.requiredFlag = b.label; swing.openAngle = s < 0 ? 100f : -100f; swing.reach = 3.4f;
        }
        // locked: what you see through the bars (and nothing gets over it: not a climb, not a vault)
        var shut = FlagHolder(t, "The Gate, Locked", b.label, true);
        Hidden(shut, "Locked (no way over)", c + Vector3.up * 4.5f, new Vector3(5.2f, 11f, 0.6f), q);
        var p = FPoint(shut, "The Locked Gate", c + q * new Vector3(0, 0, 1.3f), LuminarUsePoint.ActionKind.Talk, "the gate", new[] {
            "Two old oaks have grown together over the lane here, and between them hangs a gate of silvered oak on iron straps. It is locked fast.",
            "Through the bars: an open meadow, still and green, and the white of a waterfall beyond it. The fog stops at the trees.",
            "(The Homestead's key is King Karl's to give. He gives it to you once the Destroyer has fallen.)" }, 2.6f);
        p.verb = "Look at"; p.speaker = "The Homestead Gate";
        var place = t.gameObject.AddComponent<LuminarPlace>(); place.placeName = "The Homestead"; place.radius = 6f;
    }

    // ---------- Sir Aldric's falls and the cave behind them ----------
    static readonly string[] AldricCave = {
        "##############",
        "###B..R..S####",
        "##..........X#",
        "#D....ww.....#",
        "#....wwww..T.#",
        "#.Q..wwww....#",
        "##....ww....K#",
        "###.........##",
        "#####....#####",
        "######..######",
        "######x.######",
    };

    static void AldricFalls(Transform root, VBuilding b, Vector3 c)
    {
        var t = new GameObject(b.name).transform; t.SetParent(root, false); t.position = c;
        float g = FG(c + Vector3.forward * 4f), pool = LakeLevel("Aldric's Pool", g - 0.8f);
        // the rock face at the foot of the bluff, and the falls coming down it into a plunge basin and on into the pool
        for (int k = 0; k < 6; k++)
        {
            float x = -10f + k * 5.2f, h = 10f + (k % 3) * 1.8f;
            Box(t, "Bluff Face", new Vector3(c.x + x, g + h / 2 - 2f, c.z + 6.2f + (k % 2) * 0.8f), new Vector3(5.6f, h + 4f, 4f), Quaternion.Euler(0, (k % 3 - 1) * 6, 0), k % 2 == 0 ? fRock : fRockDark);
        }
        Box(t, "Falls Lip", new Vector3(c.x, g + 11.2f, c.z + 4.6f), new Vector3(4.4f, 0.6f, 1.6f), Quaternion.identity, fRockDark);
        Box(t, "The Falls", new Vector3(c.x, g + 5.4f, c.z + 4.0f), new Vector3(3.2f, 11.2f, 0.2f), Quaternion.identity, fFalls, false);
        Box(t, "Spray", new Vector3(c.x, g + 0.9f, c.z + 3.0f), new Vector3(4.2f, 1.8f, 2.2f), Quaternion.identity, Glow("Spray", new Color(0.9f, 0.95f, 1f), 0.25f), false);
        float basin = Mathf.Max(pool, FG(c + Vector3.forward * 1.5f) + 0.06f);   // the pool's own water reaches it, or it sits on the meadow
        Box(t, "Plunge Basin", new Vector3(c.x, basin, c.z + 1.5f), new Vector3(6.5f, 0.06f, 6f), Quaternion.identity, vWater, false);
        for (int k = 0; k < 10; k++)
        {
            float a = k * 36f * Mathf.Deg2Rad;
            Vector3 bp = new Vector3(c.x + Mathf.Cos(a) * 3.6f, 0, c.z + 1.5f + Mathf.Sin(a) * 3.3f);
            Boulder(t, OnGround(bp) + Vector3.down * 0.2f, 0.9f, k, fRock, false);
        }
        // the cave mouth to the east of the falls, behind a curtain of spill
        Vector3 mouth = OnGround(c + new Vector3(10.5f, 0, 3.2f));
        Box(t, "Cave Mouth", mouth + new Vector3(0, 1.6f, 0.9f), new Vector3(2.4f, 3.2f, 0.3f), Quaternion.identity, fBlack, false);
        Box(t, "Spill Curtain", mouth + new Vector3(0, 1.9f, 0.2f), new Vector3(2.6f, 3.8f, 0.12f), Quaternion.identity, fFalls, false);
        Box(t, "Mouth Ledge", mouth + new Vector3(0, -0.4f, -0.4f), new Vector3(3.2f, 0.9f, 2.4f), Quaternion.identity, fPale);
        var glow = new GameObject("Cave Glow").AddComponent<Light>(); glow.transform.SetParent(t, false); glow.transform.position = mouth + new Vector3(0, 1.5f, -0.5f);
        glow.type = LightType.Point; glow.range = 6f; glow.intensity = 1.2f; glow.color = new Color(0.55f, 0.8f, 1f); glow.shadows = LightShadows.None;
        // inside: under the meadow, south of the falls
        Vector3 origin = OnGround(c + new Vector3(-10f, 0, -24f)) + Vector3.down * 18f;
        var items = CaveRoom(t, "Sir Aldric's Cave (inside)", origin, AldricCave, fRock, fRockDark, out Vector3 exitAt, out Vector3 arrive);
        Vector3 outside = mouth + new Vector3(0, 0.1f, -2.2f);
        var enter = FPoint(t, "Behind the Falls", mouth + new Vector3(0, 0, -0.6f), LuminarUsePoint.ActionKind.Enter, "the cave behind the falls", new[] { "Behind the falls. The roar dims to a hush, and the cave opens out: still water, a desk, a straw man, a little shrine at the back." }, 2.2f);
        enter.warpTo = Spot(t, "Aldric's Cave Arrival", arrive, 0f);
        var leave = FPoint(t, "Out through the Falls", exitAt, LuminarUsePoint.ActionKind.Enter, "the falls (out)", new[] { "Out through the falls, into the meadow light." }, 1.8f);
        leave.verb = "Go out through"; leave.label = "the falls"; leave.warpTo = Spot(t, "Aldric's Cave Outside", outside, 180f);
        AldricCaveThings(t, items);
        var place = t.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 12f;
    }

    static Transform Spot(Transform parent, string name, Vector3 at, float yaw)
    {
        var s = new GameObject(name).transform; s.SetParent(parent, false); s.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
        return s;
    }

    static void AldricCaveThings(Transform t, Dictionary<char, List<Vector3>> items)
    {
        Vector3 One(char ch) => items.TryGetValue(ch, out var l) && l.Count > 0 ? l[0] : Vector3.zero;
        Material wood = Matte("Cata Chest Wood", new Color(0.42f, 0.27f, 0.15f)), straw = Matte("Village Straw", new Color(0.83f, 0.70f, 0.42f)), paper = Matte("Old Paper", new Color(0.91f, 0.86f, 0.75f));
        if (items.TryGetValue('w', out var water))
            foreach (var w in water)
            {
                var pl = new GameObject("Pool Light").AddComponent<Light>(); pl.transform.SetParent(t, false); pl.transform.position = w + Vector3.down * 0.4f;
                pl.type = LightType.Point; pl.range = 4f; pl.intensity = 0.6f; pl.color = new Color(0.35f, 0.82f, 1f); pl.shadows = LightShadows.None;
                break;
            }
        Vector3 desk = One('D');
        Box(t, "His Desk", desk + Vector3.up * 0.72f, new Vector3(1.1f, 0.08f, 0.7f), Quaternion.identity, wood);
        foreach (var o in new[] { new Vector3(-0.48f, 0, -0.28f), new Vector3(0.48f, 0, -0.28f), new Vector3(-0.48f, 0, 0.28f), new Vector3(0.48f, 0, 0.28f) })
            Box(t, "Desk Leg", desk + o + Vector3.up * 0.36f, new Vector3(0.07f, 0.72f, 0.07f), Quaternion.identity, wood, false);
        Box(t, "Psalter", desk + new Vector3(-0.2f, 0.8f, 0), new Vector3(0.36f, 0.06f, 0.26f), Quaternion.identity, paper, false);
        Box(t, "Book of Hours", desk + new Vector3(0.28f, 0.82f, 0.05f), new Vector3(0.3f, 0.1f, 0.22f), Quaternion.identity, Matte("Book Red", new Color(0.42f, 0.16f, 0.16f)), false);
        var dp = FPoint(t, "His Desk (read)", desk + Vector3.right * 1.1f, LuminarUsePoint.ActionKind.Talk, "his desk", new[] {
            "A psalter, its spine broken in three places from opening. A book of hours. A copybook of Proverbs in a boy's hand that grows, page by page, into a man's.",
            "In the margin, beside “Iron sharpeneth iron” (Proverbs 27:17), he has written: “and the Word sharpeneth the man. Both every day.”" }, 1.6f);
        dp.verb = "Read"; dp.speaker = "Sir Aldric's desk";
        Vector3 sm = One('S');
        Column(t, "Straw Man Post", sm, 0.1f, 1.5f, wood);
        Box(t, "Straw Man", sm + Vector3.up * 1.0f, new Vector3(0.5f, 0.8f, 0.4f), Quaternion.identity, straw);
        Box(t, "Straw Man Head", sm + Vector3.up * 1.55f, new Vector3(0.34f, 0.34f, 0.34f), Quaternion.identity, straw, false);
        var sp = FPoint(t, "His Straw Man", sm + Vector3.back * 1.1f, LuminarUsePoint.ActionKind.Talk, "his straw man", new[] {
            "Patched all over, re-stuffed a hundred times, a crown of bound reeds on its head. The post is worn smooth at the height of a boy's sword arm — and higher up, at a man's.",
            "“Blessed be the Lord my strength, which teacheth my hands to war, and my fingers to fight.” — Psalm 144:1" }, 1.6f);
        sp.verb = "Look at"; sp.speaker = "The straw man";
        Vector3 rack = One('R');
        foreach (float x in new[] { -0.4f, 0.4f }) Box(t, "Rack Post", rack + new Vector3(x, 0.65f, 0.3f), new Vector3(0.07f, 1.3f, 0.07f), Quaternion.identity, wood, false);
        Box(t, "Rack Bar", rack + new Vector3(0, 1.1f, 0.3f), new Vector3(0.9f, 0.06f, 0.08f), Quaternion.identity, wood, false);
        for (int k = 0; k < 3; k++) Box(t, "Wooden Blade", rack + new Vector3(-0.24f + k * 0.24f, 0.65f, 0.36f), new Vector3(0.05f, 1.0f, 0.03f), Quaternion.Euler(0, 0, (k - 1) * 4), k == 1 ? cIron : wood, false);
        Vector3 shelf = One('B');
        Box(t, "Scroll Shelf", shelf + new Vector3(0, 0.8f, 0.4f), new Vector3(0.9f, 1.6f, 0.4f), Quaternion.identity, wood);
        for (int k = 0; k < 3; k++) for (int j = 0; j < 5; j++) Box(t, "Scroll", shelf + new Vector3(-0.32f + j * 0.16f, 0.45f + k * 0.5f, 0.25f), new Vector3(0.09f, 0.09f, 0.3f), Quaternion.identity, paper, false);
        var chest = MakeChest("aldric-chest", LuminarChest.Contents.Gold, One('K'), 270f, 0);
        chest.lines = new[] {
            "Cedar, and a boy's name burnt into the lid with a hot nail: ALDRIC. Inside, wrapped in an oilcloth: a wooden practice sword, the grip bound with leather and worn dark by a small hand.",
            "Under it, a folded page in the same hand:",
            "“I come here when the house is loud. Father says a knight must be strong. Mother says a knight must be still. I think he must be both, so I do both here. — A., aged twelve.”",
            "(Sir Aldric's Wooden Sword — a keepsake for the Homestead.)" };
        Vector3 stone = One('T');
        Box(t, "Scripture Stone", stone + Vector3.up * 0.65f, new Vector3(0.9f, 1.3f, 0.22f), Quaternion.Euler(0, 17, 0), fPale);
        var ss = FPoint(t, "The Scripture Stone", stone + Vector3.back * 1.0f, LuminarUsePoint.ActionKind.Talk, "the stone cut with words", new[] {
            "The letters are cut deep and careful, the way a boy cuts them who has been told it will take all summer and does it anyway:",
            "“This book of the law shall not depart out of thy mouth; but thou shalt meditate therein day and night… for then thou shalt make thy way prosperous, and then thou shalt have good success.” — Joshua 1:8",
            "And under it, smaller, cut later by a man: “Be strong and of a good courage.”" }, 1.6f);
        ss.verb = "Read"; ss.speaker = "The scripture stone";
        Vector3 shrine = One('X');
        Box(t, "Shrine Rock", shrine + new Vector3(0.3f, 0.95f, 0), new Vector3(0.5f, 1.9f, 0.9f), Quaternion.identity, fRockDark);
        Box(t, "Cross (upright)", shrine + new Vector3(0.03f, 1.05f, 0), new Vector3(0.04f, 0.9f, 0.08f), Quaternion.identity, paper, false);
        Box(t, "Cross (arms)", shrine + new Vector3(0.03f, 1.25f, 0), new Vector3(0.04f, 0.08f, 0.5f), Quaternion.identity, paper, false);
        for (int k = 0; k < 3; k++) Box(t, "Candle", shrine + new Vector3(-0.28f, 0.08f + k * 0.03f, -0.25f + k * 0.25f), new Vector3(0.06f, 0.16f + k * 0.05f, 0.06f), Quaternion.identity, Glow("Candle", new Color(1f, 0.85f, 0.6f), 1.5f), false);
        var cl = new GameObject("Candle Light").AddComponent<Light>(); cl.transform.SetParent(t, false); cl.transform.position = shrine + new Vector3(-0.6f, 1f, 0);
        cl.type = LightType.Point; cl.range = 4f; cl.intensity = 0.9f; cl.color = new Color(1f, 0.85f, 0.62f); cl.shadows = LightShadows.None;
        var kneel = FPoint(t, "The Little Shrine", shrine + Vector3.left * 1.2f, LuminarUsePoint.ActionKind.Rest, "the little shrine", new[] {
            "Three candles, a cross cut in the rock, a worn place in the floor where knees have been. You stay a long while and ask nothing, and are given a great deal.",
            "“O the depth of the riches both of the wisdom and knowledge of God! how unsearchable are his judgments, and his ways past finding out!” — Romans 11:33",
            "“And without controversy great is the mystery of godliness: God was manifest in the flesh.” — 1 Timothy 3:16",
            "(Rested: your strength is full.)" }, 1.6f);
        kneel.verb = "Kneel at";
        Vector3 flat = One('Q');
        Box(t, "A Flat Stone", flat + Vector3.up * 0.15f, new Vector3(1.0f, 0.3f, 0.8f), Quaternion.Euler(0, 30, 0), fRock);
        FPoint(t, "By the Still Pool", flat + Vector3.right * 0.9f, LuminarUsePoint.ActionKind.Rest, "the flat stone by the pool", new[] {
            "Not a ripple on it, though the whole spring is pouring down a few paces away. The cave keeps the noise outside.",
            "“He maketh me to lie down in green pastures: he leadeth me beside the still waters. He restoreth my soul.” — Psalm 23:2–3",
            "(Rested: your strength is full.)" }, 1.5f);
    }

    // A room cut in the rock from a plan (the browser's: '#' rock, '.' floor, '~' and 'w' water, '*' a crystal in the wall,
    // 'x' the way out; any other letter is something standing there). Row 0 is the north side. Returns where things go.
    static Dictionary<char, List<Vector3>> CaveRoom(Transform parent, string name, Vector3 origin, string[] rows, Material wall, Material floor, out Vector3 exitAt, out Vector3 arrive)
    {
        const float T = 1.5f, H = 4.2f;
        var t = new GameObject(name).transform; t.SetParent(parent, false); t.position = origin;
        var items = new Dictionary<char, List<Vector3>>();
        exitAt = origin; arrive = origin;
        int R = rows.Length, C = rows[0].Length;
        char At(int r, int c) => r < 0 || r >= R || c < 0 || c >= rows[r].Length ? '#' : rows[r][c];
        Vector3 Cell(int r, int c) => origin + new Vector3(c * T, 0, -r * T);
        bool Wet(char ch) => ch == '~' || ch == 'w';
        for (int r = 0; r < R; r++)
        {
            int c0 = -1;
            for (int c = 0; c <= C; c++)   // floor in runs along each row; water a little lower with its surface over it
            {
                char ch = At(r, c);
                bool solidFloor = c < C && ch != '#' && !Wet(ch);
                if (solidFloor && c0 < 0) c0 = c;
                if (!solidFloor && c0 >= 0)
                {
                    Box(t, "Floor", (Cell(r, c0) + Cell(r, c - 1)) / 2 + Vector3.down * 0.25f, new Vector3((c - c0) * T, 0.5f, T), Quaternion.identity, floor);
                    c0 = -1;
                }
                if (c < C && Wet(ch))
                {
                    Box(t, "Pool Bed", Cell(r, c) + Vector3.down * 0.95f, new Vector3(T, 0.5f, T), Quaternion.identity, fRockDark);
                    Box(t, "Still Water", Cell(r, c) + Vector3.down * 0.12f, new Vector3(T, 0.04f, T), Quaternion.identity, Glow("Cave Pool", new Color(0.10f, 0.30f, 0.36f), 0.6f), false);
                }
            }
            for (int c = 0; c < C; c++)
            {
                char ch = At(r, c);
                if (ch == '#' || ch == '*')
                {
                    bool edge = false;
                    for (int dr = -1; dr <= 1 && !edge; dr++) for (int dc = -1; dc <= 1; dc++) { char n = At(r + dr, c + dc); if (n != '#' && n != '*') { edge = true; break; } }
                    if (!edge) continue;
                    Solid("Rock", t, Cell(r, c) + Vector3.up * (H / 2 - 0.5f), new Vector3(T, H + 1f, T), Quaternion.Euler(0, (r * 7 + c * 13) % 9 - 4, 0), wall, cWall);   // the camera keeps inside
                    if (ch == '*') CaveCrystal(t, Cell(r, c), r, c, rows);
                    continue;
                }
                if (ch == '.' || Wet(ch)) continue;
                if (!items.TryGetValue(ch, out var list)) items[ch] = list = new List<Vector3>();
                list.Add(Cell(r, c));
                if (ch == 'x') { exitAt = Cell(r, c); arrive = Cell(r - 2, c); }
            }
        }
        Solid("Roof", t, origin + new Vector3((C - 1) * T / 2, H + 0.25f, -(R - 1) * T / 2), new Vector3(C * T, 0.5f, R * T), Quaternion.identity, wall, cWall);
        var fill = new GameObject("Cave Air").AddComponent<Light>(); fill.transform.SetParent(t, false);
        fill.transform.position = origin + new Vector3((C - 1) * T / 2, H - 0.6f, -(R - 1) * T / 2);
        fill.type = LightType.Point; fill.range = Mathf.Max(C, R) * T * 0.8f; fill.intensity = 0.5f; fill.color = new Color(0.65f, 0.7f, 0.85f); fill.shadows = LightShadows.None;
        return items;
    }

    static void CaveCrystal(Transform t, Vector3 cell, int r, int c, string[] rows)
    {
        Material[] mats = { fCrystalA, fCrystalB, fCrystalC };
        Vector3 face = Vector3.zero;
        int[,] n = { { -1, 0 }, { 1, 0 }, { 0, -1 }, { 0, 1 } };
        for (int k = 0; k < 4; k++)
        {
            int rr = r + n[k, 0], cc = c + n[k, 1];
            if (rr < 0 || rr >= rows.Length || cc < 0 || cc >= rows[rr].Length) continue;
            if (rows[rr][cc] != '#' && rows[rr][cc] != '*') { face = new Vector3(n[k, 1], 0, -n[k, 0]); break; }
        }
        Vector3 at = cell + face * 0.8f;
        Material m = mats[(r + c) % 3];
        for (int k = 0; k < 3; k++)
            Box(t, "Crystal", at + new Vector3((k - 1) * 0.25f, 0.9f + k * 0.45f, 0), new Vector3(0.14f, 0.5f + k * 0.15f, 0.14f), Quaternion.Euler((k - 1) * 20, k * 40, (k - 1) * 25), m, false);
        var l = new GameObject("Crystal Light").AddComponent<Light>(); l.transform.SetParent(t, false); l.transform.position = at + Vector3.up * 1.2f + face * 0.4f;
        l.type = LightType.Point; l.range = 4.5f; l.intensity = 0.9f; l.color = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.cyan; l.shadows = LightShadows.None;
    }

    // ---------- the three caves ----------
    static readonly string[] CaveA = {
        "########################", "########################", "#############*##########", "##############.##...####", "#############.......####",
        "#############...C...####", "######.....##.......####", "#####..........d....####", "#####..C......#....#####", "####*#....d...#...######",
        "#######........#.#######", "#######........#########", "#####*#........#########", "#######........#########", "#########.......########",
        "########........########", "########........########", "########........########", "#########..#....########", "############x###########" };
    static readonly string[] CaveB = {
        "##########################", "##########################", "######..#####*#####..#####", "######...##...##*#....####", "#####..C..#....###..C..###",
        "#####...........##......##", "####............##......##", "#####................#.###", "######.##....C......######", "########....~~~....####*##",
        "##*#####...~~~~~....######", "########.d.~~~~~.d..######", "########...~~~~~....######", "########....~~~.....######", "####*###...........###*###",
        "########..........########", "##########.......#########", "#########........#########", "#########.........########", "##########........########",
        "##########....#..#########", "#############x############" };
    static readonly string[] CaveC = {
        "####################", "####################", "####################", "########.##...######", "#######...C...######",
        "#######.......#*####", "#####*#.......######", "#######..d....######", "#########.....######", "#######.......######",
        "######........######", "######.......#######", "#######......#######", "#########....#######", "#########....#######", "##########x#########" };

    static void ForestCave(Transform root, VBuilding b, Vector3 c)
    {
        Frame f = MakeFrame(root, b.name, c, b.yaw, b.w, b.d, fTerrain, -1, 0f);
        Transform t = f.root;
        // the outcrop: a heap of grey rock behind the mouth (front is +z)
        float hh = 5.5f;
        f.Put("Outcrop", new Vector3(0, hh / 2 - 3.5f, -b.d / 2), new Vector3(b.w, hh + 7f, b.d), fRock, new Vector3(0, 0, 0));
        f.Put("Outcrop Shoulder W", new Vector3(-b.w * 0.42f, hh * 0.35f - 3.5f, -b.d * 0.3f), new Vector3(b.w * 0.5f, hh * 0.7f + 7f, b.d * 0.8f), fRockDark, new Vector3(0, 18, 4));
        f.Put("Outcrop Shoulder E", new Vector3(b.w * 0.40f, hh * 0.3f - 3.5f, -b.d * 0.35f), new Vector3(b.w * 0.45f, hh * 0.6f + 7f, b.d * 0.7f), fRock, new Vector3(0, -15, -5));
        f.Put("Outcrop Top", new Vector3(0.6f, hh + 0.2f, -b.d * 0.55f), new Vector3(b.w * 0.6f, 1.6f, b.d * 0.6f), fRockDark, new Vector3(4, 25, 0), false);
        f.Put("Moss Cap", new Vector3(0, hh + 0.05f - 0.0f, -b.d / 2), new Vector3(b.w * 0.8f, 0.1f, b.d * 0.6f), fMoss, default, false);
        f.Put("Cave Mouth", new Vector3(0, 1.5f, 0.03f), new Vector3(2.6f, 3.0f, 0.1f), fBlack, default, false);
        f.Put("Lintel Rock", new Vector3(0, 3.3f, 0.3f), new Vector3(3.6f, 0.9f, 0.9f), fRockDark, new Vector3(0, 0, 3));
        string[] plan = b.style == "A" ? CaveA : b.style == "B" ? CaveB : CaveC;
        int C = plan[0].Length, R = plan.Length;
        Vector3 under = f.World(new Vector3(0, 0, -b.d / 2));   // the room lies under the outcrop, its plan's middle below it
        Vector3 origin = new Vector3(under.x - (C - 1) * 1.5f / 2, f.floor - 18f, under.z + (R - 1) * 1.5f / 2);
        var items = CaveRoom(t, b.name + " (inside)", origin, plan, fRock, fRockDark, out Vector3 exitAt, out Vector3 arrive);
        Vector3 front = f.World(new Vector3(0, 0, 2.2f)); front.y = FG(front) + 0.1f;
        // the way in (behind the rockfall, for the first cave, until the hammer breaks it)
        Transform inside = new GameObject("The Way In").transform; inside.SetParent(t, false);
        var enter = FPoint(inside, "Into the Cave", f.World(new Vector3(0, 0, 0.8f)), LuminarUsePoint.ActionKind.Enter, b.name.ToLowerInvariant(), new[] { b.style == "B" ? "Into the dark. Water drips somewhere, and the roof is alive with tiny lights." : "Into the dark under the rock." }, 2.0f);
        enter.warpTo = Spot(t, b.name + " Arrival", arrive + Vector3.up * 0.1f, 0f);
        var leave = FPoint(t, "Back Out", exitAt, LuminarUsePoint.ActionKind.Enter, "the forest", new[] { "Back out into the fog and the trees." }, 1.8f);
        leave.verb = "Go back out to"; leave.warpTo = Spot(t, b.name + " Outside", front, b.yaw);
        int chestN = 0;
        if (items.TryGetValue('C', out var chests))
            foreach (var p in chests)
            {
                int[] golds = b.style == "A" ? new[] { 60, 40 } : b.style == "B" ? new[] { 50, 70, 40 } : new[] { 90 };
                bool potion = (b.style == "A" && chestN == 1) || (b.style == "B" && chestN == 2);
                MakeChest("cave" + b.style + "-" + chestN, potion ? LuminarChest.Contents.Potion : LuminarChest.Contents.Gold, p, 180f, golds[Mathf.Min(chestN, golds.Length - 1)]);
                chestN++;
            }
        if (items.TryGetValue('d', out var demons))
            foreach (var p in demons) { var cl = MakeClaw(p + Vector3.up * 0.1f, 45, 4, "A Cave Demon"); cl.transform.SetParent(t, true); }
        if (b.label == "rockfall")
        {
            var rocks = new List<GameObject>();
            var heap = new GameObject("The Rockfall").transform; heap.SetParent(t, false);
            for (int k = 0; k < 7; k++)
            {
                Vector3 p = f.World(new Vector3((k % 4 - 1.5f) * 0.9f, 0, 0.9f + (k / 4) * 0.8f));
                p.y = FG(p);
                Boulder(heap, p + Vector3.up * (k / 4) * 0.8f, 1.3f + (k % 3) * 0.3f, k + 11, fRock);
            }
            Hidden(heap, "Rockfall (blocks the mouth)", f.World(new Vector3(0, 2f, 1.2f)), new Vector3(4.4f, 4.5f, 2.6f), t.rotation);
            rocks.Add(heap.gameObject);
            var gate = ToolGate("rockfall", "hammer", "A rockfall", f.World(new Vector3(0, 0, 3.2f)), rocks.ToArray(), new[] { inside.gameObject }, b.lines,
                new[] { "You set your feet and swing Miriam's hammer. The rock splits and tumbles off the track.", "Behind it: the dark mouth of a cave." });
        }
        var place = t.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 10f;
    }

    static void LogPile(Transform root, VBuilding b, Vector3 c)
    {
        var t = new GameObject(b.name).transform; t.SetParent(root, false); t.position = c;
        var pile = new GameObject("The Log-Pile").transform; pile.SetParent(t, false);
        Quaternion q = Quaternion.Euler(0, b.yaw, 0);
        Vector3 R = q * Vector3.right;
        for (int k = 0; k < 7; k++)
        {
            float y = 0.35f + (k / 3) * 0.7f + (k % 2) * 0.2f, len = 7.5f - (k / 3) * 1.6f;
            Vector3 mid = OnGround(c + q * new Vector3(((k % 3) - 1) * 0.6f, 0, ((k % 3) - 1) * 0.45f)) + Vector3.up * y;
            Vector3 along = Quaternion.Euler(0, (k % 3 - 1) * 9f, 0) * R;
            Log(pile, "Fallen Trunk", mid - along * len / 2 + Vector3.up * 0.35f, mid + along * len / 2 + Vector3.up * 0.35f, 0.7f, fBark, false, k > 3);
        }
        Hidden(pile, "Log-Pile (blocks the cleft)", c + Vector3.up * 3.2f, new Vector3(b.w, 7f, 3f), q);
        var gate = ToolGate("logpile", "hammer", "A pile of fallen logs", c + q * new Vector3(0, 0, -2.8f), new[] { pile.gameObject }, null, b.lines,
            new[] { "You brace and bring the hammer down. The logs crack apart and roll clear.", "The cleft is open: the short way south past Old Man Mario's hut." });
        var north = FPoint(t, "Log-Pile (north side)", c + q * new Vector3(0, 0, 2.8f), LuminarUsePoint.ActionKind.Gate, "the pile of fallen logs", null, 2.2f);
        north.gate = gate;
    }

    // ---------- the woodcutters' camp ----------
    static void Camp(Transform root, VBuilding b, Vector3 c, Terrain terrain)
    {
        FireRing(root, new VBuilding { name = "The Woodcutters' Fire", w = 6f, d = 6f, yaw = 0f }, c, terrain);
        var t = new GameObject(b.name).transform; t.SetParent(root, false); t.position = c;
        foreach (var o in new[] { new Vector3(-5.5f, 0, 4.5f), new Vector3(0, 0, 6.5f), new Vector3(5.5f, 0, 4.5f) })
        {
            Vector3 p = OnGround(c + o); float yaw = YawTo(p, c);
            Quaternion q = Quaternion.Euler(0, yaw, 0);
            foreach (int s in new[] { -1, 1 })
                Box(t, "Tent Side", p + q * new Vector3(s * 0.75f, 0.9f, 0), new Vector3(0.06f, 2.1f, 2.6f), q * Quaternion.Euler(0, 0, s * 35f), fCanvas);
            Box(t, "Tent Ridge", p + Vector3.up * 1.78f, new Vector3(0.08f, 0.08f, 2.9f), q, vTimber, false);
            Box(t, "Tent Dark", p + q * new Vector3(0, 0.7f, 1.2f), new Vector3(1.0f, 1.2f, 0.02f), q, fBlack, false);
        }
        // the woodpile, the sawbuck with a log on it, the chopping block
        Vector3 wp = OnGround(c + new Vector3(7.5f, 0, 2.5f));
        for (int k = 0; k < 9; k++) Log(t, "Cordwood", wp + new Vector3(-1.2f, 0.25f + (k / 3) * 0.45f, (k % 3) * 0.45f - 0.45f), wp + new Vector3(1.2f, 0.25f + (k / 3) * 0.45f, (k % 3) * 0.45f - 0.45f), 0.42f, fBark, false, false);
        Box(t, "Woodpile (solid)", wp + new Vector3(0, 0.7f, 0), new Vector3(2.4f, 1.4f, 1.4f), Quaternion.identity, fBark).GetComponent<MeshRenderer>().enabled = false;
        Vector3 sb = OnGround(c + new Vector3(6.9f, 0, -1.0f));
        foreach (int s in new[] { -1, 1 })
        {
            Box(t, "Sawbuck X", sb + new Vector3(0, 0.55f, s * 0.7f), new Vector3(0.1f, 1.2f, 0.1f), Quaternion.Euler(30, 0, 0), vTimber, false);
            Box(t, "Sawbuck X", sb + new Vector3(0, 0.55f, s * 0.7f), new Vector3(0.1f, 1.2f, 0.1f), Quaternion.Euler(-30, 0, 0), vTimber, false);
        }
        Log(t, "Log on the Sawbuck", sb + new Vector3(0, 1.2f, -1.6f), sb + new Vector3(0, 1.2f, 1.6f), 0.4f, fBark, false, false);
        Box(t, "Sawbuck (solid)", sb + new Vector3(0, 0.6f, 0), new Vector3(0.9f, 1.2f, 2.0f), Quaternion.identity, vTimber).GetComponent<MeshRenderer>().enabled = false;
        Vector3 cb = OnGround(c + new Vector3(-6f, 0, -2.5f));
        Column(t, "Chopping Block", cb, 0.8f, 0.6f, fBark);
        Box(t, "Axe in the Block", cb + new Vector3(0.1f, 0.85f, 0), new Vector3(0.06f, 0.6f, 0.06f), Quaternion.Euler(0, 0, 25), vTimber, false);
        FPoint(t, "A Bed by the Fire", OnGround(c + new Vector3(-2.2f, 0, 2.4f)), LuminarUsePoint.ActionKind.Rest, "the woodcutters' fire", new[] { "You sit by the woodcutters' fire. Bram throws on another log and nobody says much, and that is good.", "(Rested: your strength is full.)" }, 1.8f);
        var place = t.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 12f;
    }

    // ---------- the hidden places' things ----------
    static void Hammock(Transform root, VBuilding b, Vector3 c)
    {
        var t = new GameObject(b.name).transform; t.SetParent(root, false); t.position = c;
        Quaternion q = Quaternion.Euler(0, b.yaw, 0);
        Vector3 f = q * Vector3.forward;
        foreach (int s in new[] { -1, 1 })
        {
            Vector3 trunk = OnGround(c + f * s * 2.6f);
            Column(t, "Grove Tree", trunk + Vector3.down * 0.3f, 0.7f, 11f, fBark);
            Box(t, "Grove Crown", trunk + Vector3.up * 10.5f, new Vector3(5f, 3.5f, 5f), Quaternion.Euler(0, s * 30, 0), fLeaf, false);
            Box(t, "Hammock Rope", trunk + Vector3.up * 1.25f - f * s * 0.6f, new Vector3(0.04f, 0.04f, 1.3f), q * Quaternion.Euler(s * 18, 0, 0), fRope, false);
        }
        float g = FG(c);
        foreach (int s in new[] { -1, 1 })
            Box(t, "Hammock", new Vector3(c.x, g + 0.75f, c.z) + f * s * 0.85f, new Vector3(0.95f, 0.08f, 1.8f), q * Quaternion.Euler(-s * 10f, 0, 0), vCloth);
        var p = FPoint(t, "The Hammock", new Vector3(c.x, g, c.z) + q * new Vector3(1.0f, 0, 0), LuminarUsePoint.ActionKind.Rest, "the hammock", new[] {
            "You climb into the hammock. It sways. Somewhere above, a bird.",
            "You sleep — properly, deeply, the way you slept as a child at the homestead — and wake with leaf-light moving on your face and nothing at all to fear.",
            "“I will both lay me down in peace, and sleep: for thou, LORD, only makest me dwell in safety.” — Psalm 4:8",
            "(Rested: your strength is full.)" }, 1.8f);
        var place = t.gameObject.AddComponent<LuminarPlace>(); place.placeName = "The Hammock Grove"; place.radius = 10f;
    }

    static void VerseStone(Transform root, VBuilding b, Vector3 c)
    {
        var t = new GameObject(b.name).transform; t.SetParent(root, false); t.position = c;
        Quaternion q = Quaternion.Euler(-6, b.yaw, 3);
        Box(t, "Standing Stone", c + Vector3.up * 0.85f, new Vector3(0.9f, 2.0f, 0.38f), q, Matte("Old Stone", new Color(0.52f, 0.53f, 0.50f)));
        Box(t, "Moss", c + Vector3.up * 0.05f, new Vector3(1.6f, 0.08f, 1.2f), Quaternion.Euler(0, b.yaw + 20, 0), fMoss, false);
        var p = FPoint(t, "Read the Stone", c + Quaternion.Euler(0, b.yaw, 0) * new Vector3(0, 0, 1.0f), LuminarUsePoint.ActionKind.Talk, "the standing stone", b.lines, 1.8f);
        p.verb = "Read"; p.speaker = "A standing stone";
    }

    static void SeatStone(Transform root, VBuilding b, Vector3 c)
    {
        var t = new GameObject(b.name).transform; t.SetParent(root, false); t.position = c;
        Box(t, "Mossy Stone", c + Vector3.up * 0.2f, new Vector3(1.0f, 0.45f, 0.8f), Quaternion.Euler(0, b.yaw, 0), fRock);
        Box(t, "Moss", c + Vector3.up * 0.43f, new Vector3(0.7f, 0.04f, 0.5f), Quaternion.Euler(0, b.yaw, 0), fMoss, false);
        string label = b.name.EndsWith(" Seat") ? "the mossy stone" : char.ToLowerInvariant(b.name[0]) + b.name.Substring(1);
        var rest = FPoint(t, "Rest Here", c + Quaternion.Euler(0, b.yaw, 0) * new Vector3(0, 0, 0.9f), LuminarUsePoint.ActionKind.Rest, label, b.lines, 1.6f);
        if (!string.IsNullOrEmpty(b.label)) rest.setFlag = b.label;   // (the hermit notices if you sat)
        if (b.name == "A Flat Stone by the Water")   // Old Abiel's pond: a line in the water (Eldan's Golden Fish swims here)
        {
            var fp = FPoint(t, "Fish Here", c + Quaternion.Euler(0, b.yaw, 0) * new Vector3(0.9f, 0, 1.4f), LuminarUsePoint.ActionKind.Talk, "Old Abiel's pond", new[] { "The water is still." }, 1.8f);
            fp.verb = "Fish in"; fp.speaker = "Old Abiel's pond";
            var fish = fp.gameObject.AddComponent<LuminarFishing>(); fish.place = "Old Abiel's pond"; fp.fishing = fish;
        }
    }

    static void SwordStone(Transform root, VBuilding b, Vector3 c)
    {
        var t = new GameObject(b.name).transform; t.SetParent(root, false); t.position = c;
        Box(t, "The Stone", c + Vector3.up * 0.45f, new Vector3(1.5f, 0.95f, 1.1f), Quaternion.Euler(0, b.yaw, 0), Matte("Old Stone", new Color(0.52f, 0.53f, 0.50f)));
        Box(t, "Blade", c + Vector3.up * 1.45f, new Vector3(0.08f, 1.1f, 0.025f), Quaternion.Euler(0, b.yaw, 0), fBlueGlow, false);
        Box(t, "Guard", c + Vector3.up * 2.02f, new Vector3(0.5f, 0.07f, 0.08f), Quaternion.Euler(0, b.yaw, 0), cGold, false);
        Box(t, "Grip", c + Vector3.up * 2.2f, new Vector3(0.06f, 0.3f, 0.06f), Quaternion.Euler(0, b.yaw, 0), cGold, false);
        Box(t, "Pommel Jewel", c + Vector3.up * 2.38f, new Vector3(0.1f, 0.1f, 0.1f), Quaternion.Euler(45, b.yaw, 45), Glow("Jewel", new Color(0.9f, 0.2f, 0.25f), 2f), false);
        var l = new GameObject("Sword Light").AddComponent<Light>(); l.transform.SetParent(t, false); l.transform.position = c + Vector3.up * 1.7f;
        l.type = LightType.Point; l.range = 7f; l.intensity = 1.6f; l.color = new Color(0.5f, 0.75f, 1f); l.shadows = LightShadows.None;
        var p = FPoint(t, "The Sword in the Stone", c + Quaternion.Euler(0, b.yaw, 0) * new Vector3(0, 0, 1.3f), LuminarUsePoint.ActionKind.Talk, "the sword in the stone", new[] {
            "A sword stands in the rock, point down, a hand deep. The blade is blue as deep ice and it glows, though no sun reaches it here. The hilt is gold, set with jewels.",
            "Cut into the stone beneath it: “And take … the sword of the Spirit, which is the word of God.” — Ephesians 6:17",
            "You set both hands to the hilt and pull. It does not move.",
            "(It will not come free while the Word goes unpreached. Come back when Stormgate is cleansed.)" }, 1.8f);
        p.verb = "Look at"; p.speaker = "A sword in the stone";
        p.afterFlag = "chapel:7";
        p.linesAfter = new[] { "Light comes down through the leaves and lies on the stone. The blade glows blue in it, and the jewels in the hilt are bright.",
            "Cut into the stone: “And take … the sword of the Spirit, which is the word of God.” — Ephesians 6:17",
            "(Stormgate is free. Drawing the sword comes with the armour of God, in a later build.)" };
        var place = t.gameObject.AddComponent<LuminarPlace>(); place.placeName = "The Sword Glade"; place.radius = 10f;
    }

    static void StillPool(Transform root, VBuilding b, Vector3 c)
    {
        var t = new GameObject(b.name).transform; t.SetParent(root, false); t.position = c;
        var w = Dome(t, "Still Water", c + Vector3.up * 0.04f, 1f, 0.02f, vWater);
        w.transform.localScale = new Vector3(b.w, 0.04f, b.d);
        for (int k = 0; k < 12; k++)
        {
            float a = k * Mathf.PI * 2 / 12;
            Boulder(t, OnGround(c + new Vector3(Mathf.Cos(a) * b.w / 2, 0, Mathf.Sin(a) * b.d / 2)), 0.45f, k, fRock, false);
        }
    }

    static void LostAxe(Transform root, VBuilding b, Vector3 c)
    {
        float water = RiverWater(c, out float hw);
        var holder = FlagHolder(root, "Wynn's Axe (until found)", "forest:axe:found", true);
        Vector3 at = new Vector3(c.x, Mathf.Max(water + 0.35f, FG(c)) + 0.02f, c.z);
        Box(holder, "Stone Under the Axe", new Vector3(at.x, (at.y + FG(c) - 1f) / 2, at.z), new Vector3(1.0f, at.y - FG(c) + 1f, 0.9f), Quaternion.Euler(0, 20, 0), fRock);
        Quaternion q = Quaternion.Euler(0, b.yaw, 0);
        Box(holder, "Axe Haft", at + Vector3.up * 0.05f, new Vector3(0.06f, 0.06f, 0.8f), q, vTimber, false);
        Box(holder, "Axe Head", at + Vector3.up * 0.05f + q * new Vector3(0, 0, 0.36f), new Vector3(0.24f, 0.16f, 0.05f), q, cIron, false);
        var p = FPoint(holder, "Wynn's Axe", at, LuminarUsePoint.ActionKind.Talk, "the axe on the stones", new[] { "A woodcutter's axe, wedged between the stepping stones. Someone will want this back." }, 1.5f);
        p.verb = "Take"; p.speaker = "An axe on the stones"; p.setFlag = "forest:axe:found";
    }

    static void RobbyTree(Transform root, VBuilding b, Vector3 c)
    {
        var t = new GameObject(b.name).transform; t.SetParent(root, false); t.position = c;
        float D = b.w;
        Column(t, "Great Trunk", c + Vector3.down * 0.5f, D, 24f, fBark);
        Column(t, "Root Flare", c + Vector3.down * 0.5f, D * 1.6f, 2.2f, fBark);
        Box(t, "Trunk (solid)", c + Vector3.up * 11f, new Vector3(D * 0.8f, 24f, D * 0.8f), Quaternion.identity, fBark).GetComponent<MeshRenderer>().enabled = false;
        for (int k = 0; k < 6; k++)
        {
            Quaternion q = Quaternion.Euler(0, k * 60 + 10, 0);
            Box(t, "Crown", c + Vector3.up * (21f + (k % 2) * 2.5f) + q * new Vector3(0, 0, 4f), new Vector3(6f, 4f, 6f), q, fLeaf, false);
        }
        Quaternion fq = Quaternion.Euler(0, b.yaw, 0);
        Vector3 door = c + fq * new Vector3(0, 0, D / 2 + 0.02f);
        Box(t, "Door in the Bark", door + Vector3.up * 1.1f, new Vector3(1.0f, 2.1f, 0.1f), fq, vDoor, false);
        Box(t, "Ace of Spades", door + Vector3.up * 1.6f + fq * new Vector3(0, 0, 0.07f), new Vector3(0.22f, 0.32f, 0.01f), fq, fCard, false);
        Box(t, "Spade", door + Vector3.up * 1.6f + fq * new Vector3(0, 0, 0.08f), new Vector3(0.08f, 0.09f, 0.01f), fq * Quaternion.Euler(0, 0, 45), fBlack, false);
        var p = FPoint(t, "Knock", door + fq * new Vector3(0, 0, 1.1f), LuminarUsePoint.ActionKind.Talk, "the tree with the ace of spades nailed to it", b.lines, 2.0f);
        p.verb = "Knock at"; p.speaker = "Robby's tree";
        var place = t.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 8f;
    }

    static void PlayingCard(Transform root, VBuilding b, Vector3 c)
    {
        Box(root, b.name, c + Vector3.up * 0.02f, new Vector3(0.5f, 0.015f, 0.7f), Quaternion.Euler(0, b.yaw, 0), fCard, false);
        Box(root, "Pip", c + Vector3.up * 0.03f, new Vector3(0.12f, 0.01f, 0.12f), Quaternion.Euler(0, b.yaw + 45, 0), (int)b.yaw % 2 == 0 ? fCardRed : fBlack, false);
    }

    // ---------- Eldan's glade: a ring of rock, an old temple porch the only way in, a rotunda, a pool and a fall of water ----------
    static void EldanGlade(Transform root, VBuilding b, Vector3 c)
    {
        var t = new GameObject(b.name).transform; t.SetParent(root, false); t.position = c;
        float R = b.w, g = FG(c);
        for (int k = 0; k < 28; k++)
        {
            float a = k * 360f / 28f;
            if (Mathf.Abs(Mathf.DeltaAngle(a, b.yaw)) < 8f) continue;   // the porch
            Vector3 p = OnGround(c + Dir(a) * (R + 1.2f));
            float h = 8f + (k % 3) * 1.4f;
            Box(t, "Rock Wall", p + Vector3.up * (h / 2 - 2f), new Vector3(3.9f, h + 4f, 3.2f), Quaternion.Euler(0, a + (k % 2) * 6, (k % 3 - 1) * 3), k % 2 == 0 ? fRock : fRockDark);
        }
        // the porch: four columns, a pediment furred with moss, a doorway that breathes green light
        Quaternion pq = Quaternion.Euler(0, b.yaw, 0);
        Vector3 porch = OnGround(c + Dir(b.yaw) * (R + 1.0f));
        Box(t, "Porch Step", porch + Vector3.up * 0.15f + pq * new Vector3(0, 0, 0.8f), new Vector3(6.4f, 0.3f, 3.0f), pq, fMarble);
        foreach (float x in new[] { -2.6f, -1.3f, 1.3f, 2.6f }) Column(t, "Porch Column", porch + pq * new Vector3(x, 0.3f, 1.6f), 0.6f, 4.6f, fMarble);
        Box(t, "Architrave", porch + pq * new Vector3(0, 5.1f, 1.6f), new Vector3(6.6f, 0.6f, 1.0f), pq, fMarble);
        Box(t, "Pediment", porch + pq * new Vector3(0, 5.8f, 1.6f), new Vector3(6.2f, 0.9f, 0.9f), pq, fMarble);
        Box(t, "Pediment Moss", porch + pq * new Vector3(0, 6.3f, 1.6f), new Vector3(5.4f, 0.2f, 1.0f), pq, fMoss, false);
        foreach (int s in new[] { -1, 1 }) Box(t, "Porch Wall", porch + pq * new Vector3(s * 3.1f, 2.8f, -0.4f), new Vector3(1.4f, 5.6f, 3.2f), pq, fRock);
        Box(t, "Porch Lintel", porch + pq * new Vector3(0, 4.3f, -0.4f), new Vector3(5f, 1.0f, 3.2f), pq, fRock);
        var gl = new GameObject("Green Light").AddComponent<Light>(); gl.transform.SetParent(t, false); gl.transform.position = porch + Vector3.up * 2f + pq * new Vector3(0, 0, -1.5f);
        gl.type = LightType.Point; gl.range = 8f; gl.intensity = 1.4f; gl.color = new Color(0.55f, 0.95f, 0.55f); gl.shadows = LightShadows.None;
        // the rotunda: a stone floor, ten columns (two broken, one drum fallen), lintels, Eldan's altar
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder); floor.name = "Rotunda Floor"; floor.transform.SetParent(t, false);
        floor.transform.position = new Vector3(c.x, g + 0.05f, c.z); floor.transform.localScale = new Vector3(9.5f, 0.1f, 9.5f);
        floor.GetComponent<Renderer>().sharedMaterial = fMarble; Object.DestroyImmediate(floor.GetComponent<Collider>());
        Vector3 prev = Vector3.zero;
        for (int k = 0; k <= 10; k++)
        {
            float a = k * 36f + 18f;
            Vector3 p = new Vector3(c.x, g, c.z) + Dir(a) * 4.2f;
            bool broken = k == 3 || k == 7;
            if (k < 10)
            {
                Column(t, broken ? "Broken Column" : "Column", p, 0.55f, broken ? 1.6f : 4.2f, fMarble);
                Box(t, "Column (solid)", p + Vector3.up * 1f, new Vector3(0.5f, 2f, 0.5f), Quaternion.identity, fMarble).GetComponent<MeshRenderer>().enabled = false;
            }
            if (k > 0 && k - 1 != 3 && k - 1 != 7 && k != 3 && k != 7 && k <= 10)
            {
                Vector3 q0 = prev + Vector3.up * 4.4f, q1 = (k < 10 ? p : new Vector3(c.x, g, c.z) + Dir(18f) * 4.2f) + Vector3.up * 4.4f;
                Box(t, "Lintel", (q0 + q1) / 2, new Vector3(0.5f, 0.4f, (q1 - q0).magnitude + 0.3f), Quaternion.LookRotation(q1 - q0), fMarble, false);
            }
            prev = p;
        }
        Vector3 drum = new Vector3(c.x, g, c.z) + Dir(3 * 36f + 18f) * 5.6f;
        Log(t, "Fallen Drum", drum + Vector3.up * 0.55f + Dir(90) * 0.6f, drum + Vector3.up * 0.55f - Dir(90) * 0.6f, 0.55f, fMarble, false, true);
        Box(t, "Eldan's Altar", new Vector3(c.x, g + 0.5f, c.z) + Dir(b.yaw + 180f) * 1.6f, new Vector3(1.4f, 1.0f, 0.8f), Quaternion.Euler(0, b.yaw, 0), fMarble);
        // the pool under a fall of water on the far side of the glade
        Vector3 pool = OnGround(c + Dir(b.yaw + 180f) * (R - 5.5f) + Dir(b.yaw + 90f) * 3.5f);
        var w = Dome(t, "Glade Pool", pool + Vector3.up * 0.04f, 1f, 0.02f, vWater); w.transform.localScale = new Vector3(5f, 0.04f, 4f);
        for (int k = 0; k < 12; k++) { float a = k * 30f; Boulder(t, OnGround(pool + Dir(a) * 2.4f), 0.55f, k, fRock, false); }
        Vector3 fall = OnGround(c + Dir(b.yaw + 180f) * (R - 1.6f) + Dir(b.yaw + 90f) * 3.5f);
        Box(t, "Glade Falls", fall + Vector3.up * 4.2f, new Vector3(1.6f, 8.4f, 0.15f), Quaternion.Euler(0, b.yaw, 0), fFalls, false);
        var sun = new GameObject("Light Through the Leaves").AddComponent<Light>(); sun.transform.SetParent(t, false); sun.transform.position = new Vector3(c.x, g + 7f, c.z);
        sun.type = LightType.Point; sun.range = 18f; sun.intensity = 1.2f; sun.color = new Color(1f, 0.93f, 0.72f); sun.shadows = LightShadows.None;
        var place = t.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = R;
    }

    // ---------- the lost pilgrims ----------
    static void Pilgrims(Transform root, VBuilding b, Vector3 c)
    {
        var t = new GameObject(b.name).transform; t.SetParent(root, false); t.position = c;
        var people = new List<Transform>();
        var joel = Person(t, new VFolk { name = "Joel the pilgrim", look = "peasant", lines = new[] { "Lead on — we're right behind you." } }, OnGround(c), b.yaw, false);
        var hannah = Person(t, new VFolk { name = "Hannah", look = "peasant", lines = new[] { "Every tree looks like the last tree. Thank you for stopping." } }, OnGround(c + Quaternion.Euler(0, b.yaw, 0) * new Vector3(1.4f, 0, -0.6f)), b.yaw - 20f, false);
        var pip = Person(t, new VFolk { name = "Little Pip", look = "child", lines = new[] { "I've been very brave. Have you got a sword? Is it a real one?" } }, OnGround(c + Quaternion.Euler(0, b.yaw, 0) * new Vector3(-1.1f, 0, -0.9f)), b.yaw + 15f, false);
        foreach (var p in new[] { joel, hannah, pip }) { cPoints.Add(p); people.Add(p.transform.parent); }
        var ft = joel.gameObject.AddComponent<LuminarFlagTalk>();
        ft.stages = new[] {
            new LuminarTalkStage { need = new[] { "!forest:pilgrims:lead", "!forest:pilgrims:home" }, lines = new[] {
                "Oh — thank God. Someone. We've been walking in circles since yesterday. Every tree looks like the last tree.",
                "We're going to Saltmere — my wife's sister is to be married. Pip has been very brave, haven't you, Pip.",
                "Could you… would you lead us to the Saltmere road? We'll keep close behind you." },
                set = "forest:pilgrims:lead", toast = "The pilgrims follow you. Lead them south to the Saltmere road." } };
        joel.flagTalk = ft;
        var lead = t.gameObject.AddComponent<LuminarFollowers>();
        lead.people = people.ToArray();
        lead.target = b.wheel != null && b.wheel.Length == 2 ? Centre(b.wheel[0], b.wheel[1]) : c;
        lead.thanks = new[] {
            "The road! Look, Pip — the road, and the arch, and the sea-wind coming up it!",
            "We'll never forget you, knight. Here — eighty gold; it was for the wedding gift, but the bride will understand.",
            "(“I will bring the blind by a way that they knew not; I will lead them in paths that they have not known: I will make darkness light before them.” — Isaiah 42:16)" };
        Box(t, "Pilgrims' Packs", OnGround(c + Quaternion.Euler(0, b.yaw, 0) * new Vector3(0.3f, 0, 1.4f)) + Vector3.up * 0.25f, new Vector3(0.9f, 0.5f, 0.5f), Quaternion.Euler(0, b.yaw + 20, 0), fCanvas, false);
    }

    // ---------- after the pieces: the fall-catch for the gorges, and the fog ----------
    static void ForestFinish(Transform root, VillageLayout lay)
    {
        if (fRings.Count > 0)
        {
            var z = new GameObject("The Gorges (a fall puts you back)").AddComponent<LuminarFallZone>();
            z.transform.SetParent(root, false);
            z.centres = new Vector3[fRings.Count]; z.inner = new float[fRings.Count]; z.outer = new float[fRings.Count]; z.fallY = fRingFall.ToArray();
            for (int i = 0; i < fRings.Count; i++) { z.centres[i] = new Vector3(fRings[i].x, 0, fRings[i].y); z.inner[i] = fRings[i].z; z.outer[i] = fRings[i].w; }
        }
        if (lay.forest != null && lay.forest.poly != null)
        {
            var fog = new GameObject("The Fog of the Forest").AddComponent<LuminarFogZone>();
            fog.transform.SetParent(root, false);
            int n = lay.forest.poly.Length / 2;
            fog.poly = new Vector2[n];
            for (int i = 0; i < n; i++) { Vector3 p = Centre(lay.forest.poly[2 * i], lay.forest.poly[2 * i + 1]); fog.poly[i] = new Vector2(p.x, p.z); }
            if (lay.forest.clear != null)
            {
                fog.clear = new Vector3[lay.forest.clear.Length / 3];
                for (int i = 0; i < fog.clear.Length; i++) { Vector3 p = Centre(lay.forest.clear[3 * i], lay.forest.clear[3 * i + 1]); fog.clear[i] = new Vector3(p.x, p.z, lay.forest.clear[3 * i + 2]); }
            }
        }
    }
}
