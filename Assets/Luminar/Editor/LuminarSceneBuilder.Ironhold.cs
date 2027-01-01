using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Ironhold painted, from the artist's batches 1 to 6 (Tools/art/valley/iron.py, keep.py and ironrooms.py cut and carve them; what dresses the rooms is in IronRooms.cs). Its cottages, inn and chapel go through the same hands as Hearthvale's (Paint.cs) but in Ironhold's
// clothes: granite without, slate over, iron-strapped doors, small lit windows, and nothing in flower. What only Ironhold has - the keep, the walls and gates, the forge, the smelter, the mine and its
// headframe, the great anvil - is painted here. As there, every block keeps its place and its collider; where his piece is bigger than the block it takes a stop of its own.
public static partial class LuminarSceneBuilder
{
    static bool iron;   // painting Ironhold just now
    static readonly Dictionary<string, string> ironWear = new Dictionary<string, string> { { "stone", "ihkeep" }, { "fieldstone", "ihgranite" }, { "cstone", "ihgranite" }, { "mossy", "ihkeep" }, { "chimstone", "ihkeep" }, { "brick", "ihgranite" }, { "paving", "ihkeep" }, { "shingle", "ihslate" }, { "thatch", "ihslate" }, { "slate", "ihslate" } };

    static void PaintIronhold(Transform village, VillageLayout lay, Terrain terrain)
    {
        iron = true; paintLand = terrain; int n = 0; try
        {
            var kinds = new Dictionary<string, VBuilding>(); foreach (var b in lay.buildings) kinds[b.name] = b; var all = new List<Transform>(); for (int i = 0; i < village.childCount; i++) all.Add(village.GetChild(i));
            foreach (var t in all)
            {
                kinds.TryGetValue(t.name, out VBuilding b); if (b != null && b.kind == "training") continue; if (b == null && t.name != "Town Square" && t.name != "Town Wall" && t.name != "Bailey Wall" && t.name != "Rails") continue; n++;
                if (b == null && t.name == "Town Square" || b != null && (b.kind == "cottage" || b.kind == "inn" || b.kind == "chapel" || b.kind == "well" || b.kind == "garden" || b.kind == "washing" || b.kind == "woodpile" || b.kind == "bridge" || b.kind == "board")) { PaintBuilding(t, b, n); if (b != null && b.kind == "chapel") IronGraves(t); }
                else IronWork(t, b);
            }
            PaintWheels(village); Debug.Log($"Luminar: painted {n} of Ironhold's buildings and works.");
        }
        finally { iron = false; }
    }

    // ---------- his pieces ----------

    static void IronWindow(Brush br, Vector3 at, Vector3 f, float w) { Quaternion q = Quaternion.LookRotation(f); float h = w / Its("ih-window").aspect; Vector3 foot = at + Vector3.down * (h * 0.5f) + f * 0.02f; Cut(br, "ih-window", foot, q, w, h, 0.30f, 0, 1, false); Lit(br, "ih-window", foot, q, w, h, 0.156f, 0.27f, 0.20f, 0.73f, 0.80f); }
    static void IronPane(Brush br, Vector3 at, Vector3 f)
    {   // upstairs at the inn, among the timbers: a plain oak window, no flowers
        Quaternion q = Quaternion.LookRotation(f); br.Tiled("oak", at + f * 0.03f, new Vector3(1.66f, 1.72f, 0.10f), q, 2.6f, 0.45f, true); br.Card("window", at + f * 0.09f, f, 1.36f, 1.52f, null, 0.2355f, 0.176f, 0.7645f, 0.815f); br.Wood("oak", at + f * 0.08f + Vector3.up * 0.90f, new Vector3(1.95f, 0.24f, 0.20f), q); br.Wood("oak", at + f * 0.10f + Vector3.down * 0.88f, new Vector3(1.85f, 0.18f, 0.26f), q); foreach (int e in new[] { -1, 1 }) br.Tiled("cryptiron", at + f * 0.12f + Vector3.up * 0.90f + q * new Vector3(e * 0.8f, 0, 0), new Vector3(0.14f, 0.28f, 0.18f), q, 0.7f, 0.7f, true);
    }
    static void BlueWindow(Brush br, Vector3 foot, Vector3 f, float h, float deep) { Quaternion q = Quaternion.LookRotation(f); float w = h * Its("ih-window-blue").aspect; Cut(br, "ih-window-blue", foot, q, w, h, deep * 2, 0, 1, false); Lit(br, "ih-window-blue", foot, q, w, h, deep + 0.006f, 0.21f, 0.13f, 0.79f, 0.88f); }
    static bool IronRelief(Brush br, string tex, Vector3 foot, Vector3 face, float w, float h)
    {
        if (tex == "cwindow") { BlueWindow(br, foot, face, h, 0.16f); return true; } if (tex.StartsWith("glass", StringComparison.Ordinal)) { BlueWindow(br, foot, face, h, 0.10f); return true; }
        if (tex == "chapelarch") { Cut(br, "ih-chapel-arch", foot, Quaternion.LookRotation(face), w, h, 0.5f); return true; } return false;
    }

    // a thing that's the same on all four sides, from the one side he painted: his picture on each, standing out as far as it's wide at every height
    static void FourSided(Brush br, string name, Vector3 foot, Quaternion q, float w, float h, float y0 = 0f, float y1 = 1f, float glow0 = 2f, float glow1 = 2f)
    {
        Thing t = Its(name); const int N = 40; int a = Mathf.RoundToInt(y0 * N), b = Mathf.RoundToInt(y1 * N); float Half(int i) => (t.rows[i * 2 + 1] - t.rows[i * 2]) / 2; float Mid(int i) => (t.rows[i * 2 + 1] + t.rows[i * 2]) / 2; Vector3 up = q * Vector3.up;
        for (int i = a; i < b; i++) for (int k = 0; k < 4; k++)
            {
                Quaternion s = q * Quaternion.Euler(0, k * 90, 0); Vector3 f = s * Vector3.forward, r = Vector3.Cross(f, up); float r0 = Half(i), r1 = Half(i + 1), v0 = i / (float)N, v1 = (i + 1) / (float)N; if (Mathf.Max(r0, r1) < 0.01f) continue; Vector3 c0 = foot + up * ((v0 - y0) * h), c1 = foot + up * ((v1 - y0) * h);
                Vector3 n = (f * ((v1 - v0) * h) + up * ((r0 - r1) * w)).normalized; string tex = t.sheet + (v0 >= glow0 && v0 < glow1 ? "+" : "");
                br.Quad(tex, c0 + (f - r) * (r0 * w), c1 + (f - r) * (r1 * w), c1 + (f + r) * (r1 * w), c0 + (f + r) * (r0 * w), t.At(Mid(i) - r0 * 0.96f, v0), t.At(Mid(i) - r1 * 0.96f, v1), t.At(Mid(i) + r1 * 0.96f, v1), t.At(Mid(i) + r0 * 0.96f, v0), n);
            }
    }
    static void IronChimney(Brush br, Vector3 foot, float w) => FourSided(br, "ih-chimney", foot, squarely, w, w / Its("ih-chimney").aspect, 0f, 1f, 0.73f, 0.89f);

    static void IronTrough(Brush br, Vector3 foot, Quaternion q, float w, float h, float d)
    {   // his quench trough: a box, his picture of each side on that side and the water on its top
        Vector3 P(float x, float y, float z) => foot + q * new Vector3(x, y, z); Thing f = Its("ih-trough-front"), s = Its("ih-trough-side"), t = Its("ih-trough-top"); const float fv = 0.655f, sv = 0.70f;
        foreach (int e in new[] { 1, -1 })
        {
            br.Quad(f.sheet, P(e * w / 2, 0, e * d / 2), P(e * w / 2, h, e * d / 2), P(-e * w / 2, h, e * d / 2), P(-e * w / 2, 0, e * d / 2), f.At(0.015f, 0), f.At(0.015f, fv), f.At(0.985f, fv), f.At(0.985f, 0), q * Vector3.forward * e);
            br.Quad(s.sheet, P(e * w / 2, 0, -e * d / 2), P(e * w / 2, h, -e * d / 2), P(e * w / 2, h, e * d / 2), P(e * w / 2, 0, e * d / 2), s.At(0.03f, 0), s.At(0.03f, sv), s.At(0.97f, sv), s.At(0.97f, 0), q * Vector3.right * e);
        }
        br.Quad(t.sheet, P(w / 2, h, d / 2), P(w / 2, h, -d / 2), P(-w / 2, h, -d / 2), P(-w / 2, h, d / 2), t.At(0.01f, 0.01f), t.At(0.01f, 0.99f), t.At(0.99f, 0.99f), t.At(0.99f, 0.01f), q * Vector3.up);
    }

    static void IronAnvil(Brush br, Vector3 foot, Quaternion q) => Carved(br, "ih-smith-anvil", foot, q, 1.02f);   // a smith's own, on its block
    static void IronFire(Brush br, Vector3 foot, float h) { float w = h * Its("brazier").aspect; br.Turned("cryptiron", foot, squarely, new[] { 0f, 0.05f, h * 0.32f }, new[] { 0.2f, 0.06f, 0.06f }, 8, 1f); foreach (float a in new[] { 0f, 90f }) { Quaternion t = Quaternion.Euler(0, a + 45, 0); Cut(br, "brazier", foot + Vector3.up * h * 0.30f, t, w, h, 0f); Lit(br, "brazier", foot + Vector3.up * h * 0.30f, t, w, h, 0.004f, 0f, 0f, 1f, 1f, true); } }
    static void IronBanner(Brush br, Vector3 top, Quaternion q, float h, string which = "ih-banner") => Cut(br, which, top + Vector3.down * h, q, h * Its(which).aspect, h, 0.05f);

    // what the houses, the inn and the chapel have that Hearthvale's haven't
    static bool IronHome(Brush br, string kind, Transform k, float W, float D, HashSet<string> once)
    {
        Vector3 c = k.localPosition, s = k.localScale; switch (k.name)
        {
            case "Flower Tub": case "Flower Box": return true;
            case "Corner Post": return kind == "cottage";   // (its corners are stone)
            case "Flowers": return s.x > 0.3f;
            case "Chimney" when kind == "cottage": { float top = c.y + s.y / 2, low = Mathf.Max(4.2f, c.y - s.y / 2); br.Tiled("ihkeep", new Vector3(c.x, (low + top - 0.9f) / 2, c.z), new Vector3(s.x + 0.06f, top - 0.9f - low, s.z + 0.06f), squarely, 2.0f, 2.0f); IronChimney(br, new Vector3(c.x, top - 1.15f, c.z), Mathf.Max(s.x, s.z) * 1.55f); } return true;
        }
        return false;
    }
    static void IronPorch(Brush br, float D)
    {   // the Anvil Rest's door: his arch and its little roof standing out from the wall on two stone cheeks
        const float w = 3.5f, h = 4.55f, z = 0.78f; float zf = D / 2 + z; Quaternion no = squarely; foreach (int e in new[] { -1, 1 }) br.Tiled("ihgranite", new Vector3(e * 1.17f, 1.35f, D / 2 + z / 2), new Vector3(0.62f, 2.7f, z), no, 2.0f, 2.0f);
        foreach (int e in new[] { -1, 1 }) { Vector3 a = new Vector3(e * 1.72f, 2.85f, 0), b = new Vector3(0, 4.42f, 0), d = (a - b).normalized; br.Slope("ihslate", new Vector3((a.x + b.x) / 2, (a.y + b.y) / 2 - 0.05f, D / 2 + z / 2 - 0.02f), Vector3.forward, d, z, (a - b).magnitude + 0.1f, 0.05f, 0.4f, 0.03f, 2.9f, 2.9f); }
        Cut(br, "ih-inn-arch", new Vector3(-0.085f, -0.02f, zf), no, w, h, 0.20f); Lit(br, "ih-inn-arch", new Vector3(-0.085f, -0.02f, zf), no, w, h, 0.105f, 0.80f, 0.34f, 0.99f, 0.50f);
        br.Tiled("ihgranite", new Vector3(0, -0.02f, D / 2 + 0.75f), new Vector3(3.4f, 0.1f, 1.6f), no, 2.4f, 2.4f);
    }
    static void IronChapelFront(Brush br, float front, float tw)
    {   // the banners either side of the door, and the fires on their stone plinths by the steps
        foreach (int e in new[] { -1, 1 }) { IronBanner(br, new Vector3(e * 2.02f, 4.75f, front + 0.10f), squarely, 1.75f); Vector3 p = new Vector3(e * 2.95f, -0.3f, front + 1.0f); br.Tiled("ihgranite", p + Vector3.up * 0.55f, new Vector3(0.85f, 1.1f, 0.85f), squarely, 1.8f, 1.8f); br.Tiled("ihkeep", p + Vector3.up * 1.14f, new Vector3(1.02f, 0.14f, 1.02f), squarely, 1.8f, 1.8f, true); IronFire(br, p + Vector3.up * 1.2f, 0.95f); }
    }
    static void IronGraves(Transform root)
    {   // his iron railing round the graves, open toward the front
        float x0 = 99, x1 = -99, z0 = 99, z1 = -99; for (int i = 0; i < root.childCount; i++) { var k = root.GetChild(i); if (k.name != "Gravestone") continue; Vector3 p = k.localPosition; x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); z0 = Mathf.Min(z0, p.z); z1 = Mathf.Max(z1, p.z); }
        if (x1 < x0) return; x0 -= 1.5f; x1 += 1.5f; z0 -= 1.5f; z1 += 1.9f; var br = new Brush(); float asp = Its("ih-railing").aspect; const float h = 1.35f; Debug.Log($"Luminar: Ironhold's graves lie {x0:0.0}..{x1:0.0} by {z0:0.0}..{z1:0.0}.");
        void Side(Vector3 a, Vector3 b) { Vector3 d = (b - a).normalized; float L = (b - a).magnitude; int k = Mathf.Max(1, Mathf.RoundToInt(L / (h * asp))); float w = L / k; Quaternion q = Quaternion.LookRotation(Vector3.Cross(d, Vector3.up)); for (int i = 0; i < k; i++) { Vector3 m = a + d * (w * (i + 0.5f)); if (paintLand != null) { Vector3 g = root.TransformPoint(m); g.y = GroundAt(paintLand, g); m.y = root.InverseTransformPoint(g).y - 0.06f; } Cut(br, "ih-railing", m, q, w * 1.06f, h, 0.14f); Stop(root, "Grave Railing", m + Vector3.up * 0.6f, new Vector3(w, 1.2f, 0.16f), q); } }
        float mid = (x0 + x1) / 2; Side(new Vector3(x0, 0, z0), new Vector3(x1, 0, z0)); Side(new Vector3(x0, 0, z1), new Vector3(x0, 0, z0)); Side(new Vector3(x1, 0, z0), new Vector3(x1, 0, z1)); Side(new Vector3(x1, 0, z1), new Vector3(mid + 1.2f, 0, z1)); Side(new Vector3(mid - 1.2f, 0, z1), new Vector3(x0, 0, z1)); br.Hang(root, 0);
    }
    static void IronPiers(Transform wheel)
    {   // the wheel's axle on its two stone piers, as he painted it
        if (wheel.parent == null) return; var br = new Brush(); foreach (int e in new[] { -1, 1 }) { Vector3 at = wheel.localPosition + wheel.localRotation * new Vector3(0, 0, e * 1.32f); for (int i = 0; i < 4; i++) br.Tiled("ihgranite", new Vector3(at.x, at.y - 0.95f - i * 1.15f, at.z), new Vector3(1.5f + i * 0.28f, 1.15f, 0.72f + i * 0.14f), wheel.localRotation, 2.0f, 2.0f); br.Tiled("cryptiron", at + Vector3.down * 0.18f, new Vector3(0.95f, 0.5f, 0.5f), wheel.localRotation, 0.7f, 0.7f, true); }
        br.Hang(wheel.parent, 0);
    }

    // ---------- within: his furniture for the keep and the houses ----------

    // the keep's hearth. wall: the floor at the foot of the wall behind it; q: the way it faces; roof: how high its chimney goes on
    static void GreatHearth(Brush br, Vector3 wall, Quaternion q, float w, float h, float deep, float roof)
    {
        Vector3 P(float x, float y, float d) => wall + q * new Vector3(x, y, deep * (1 - d)); Carved(br, "ih-fireplace", P(0, 0, 0.5f), q, 0, new Vector3(w, h, deep)); br.Wood("oak", P(0, h * 0.752f, 0.27f), new Vector3(w * 0.985f, 0.05f, deep * 0.43f), q);
        Flames(br, P(0, h * 0.15f, 0.60f), q, h * 0.25f); if (roof > h) br.Tiled("ihkeep", wall + q * new Vector3(0, (h + roof) / 2 - 0.02f, deep * 0.26f), new Vector3(w * 0.335f, roof - h + 0.04f, deep * 0.52f), q, 2.2f, 2.2f);
    }
    static void Flames(Brush br, Vector3 foot, Quaternion q, float h) { var t = Its("hearth-fire"); foreach (float a in new[] { -14f, 14f }) br.Card("bits+", foot + Vector3.up * (h / 2), q * Quaternion.Euler(0, a, 0) * Vector3.forward, h * t.aspect, h, null, t.u0, t.v0, t.u1, t.v1); }
    // the houses' hearth, the pot hung in it
    static void HomeHearth(Brush br, Vector3 wall, Quaternion q, float w, float h, float deep, float roof)
    {
        Vector3 P(float x, float y, float d) => wall + q * new Vector3(x, y, deep * (1 - d)); Carved(br, "ih-hearth-home", P(0, 0, 0.5f), q, 0, new Vector3(w, h, deep)); br.Wood("oak", P(0, h * 0.965f, 0.55f), new Vector3(w * 0.97f, 0.05f, deep * 0.72f), q);
        Flames(br, P(0, h * 0.205f, 0.66f), q, h * 0.30f); float r = w * 0.115f; Vector3 pot = P(0, h * 0.33f, 0.52f);
        br.Turned("cryptiron", pot, q, new[] { 0f, r * 0.25f, r * 0.8f, r * 1.25f, r * 1.45f, r * 1.50f, r * 1.62f, r * 1.62f }, new[] { r * 0.25f, r * 0.75f, r, r * 0.95f, r * 0.80f, r * 0.94f, r * 0.94f, r * 0.80f }, 14, 1f); br.Disc("cryptdark", pot + Vector3.up * (r * 1.52f), Vector3.up, Vector3.forward, r * 0.80f, 14, new Vector2(0.5f, 0.5f), new Vector2(0.2f, 0.2f));
        float top = h * 0.79f; Vector3 ring = pot + Vector3.up * (r * 2.7f), side = q * Vector3.right * (r * 0.92f); foreach (int e in new[] { -1, 1 }) br.Beam("cryptiron", pot + Vector3.up * (r * 1.55f) + side * e, ring, 0.028f, 0.028f, q * Vector3.forward); br.Beam("cryptiron", ring, new Vector3(ring.x, wall.y + top, ring.z), 0.035f, 0.035f, q * Vector3.forward);
        if (roof > h) br.Tiled("ihgranite", wall + q * new Vector3(0, (h + roof) / 2 - 0.02f, deep * 0.24f), new Vector3(w * 0.62f, roof - h + 0.04f, deep * 0.48f), q, 2.2f, 2.2f);
    }
    static void IronArms(Brush br, Transform root, Vector3 foot, Quaternion q) { Carved(br, "ih-armor-stand", foot, q, 1.86f); Stop(root, "Armour Stand", foot + Vector3.up * 0.9f, new Vector3(0.95f, 1.8f, 0.7f), q); }

    static bool IronThing(Brush br, string nm, Vector3 c0, Vector3 s, Quaternion q, Vector3 foot, Transform root, bool home, bool inn)
    {
        switch (nm)
        {
            case "Hearth Surround" when home:
                {
                    Vector3 wall = new Vector3(c0.x, 0.01f, c0.z - 0.87f); float roof = 4.4f; Transform bt = root.Find("Hearth Breast"); if (bt != null) roof = bt.localPosition.y + bt.localScale.y / 2; float back = wall.z, deep = 1.1f; bool within = false;
                    for (int i = 0; i < root.childCount; i++) { var x = root.GetChild(i); if (x.name.StartsWith("Inner Wall", StringComparison.Ordinal) && x.localScale.x > x.localScale.z && Mathf.Abs(x.localPosition.z - back - 0.45f) < 0.15f) within = true; }
                    if (within) { wall.z = back + 0.55f; deep = 0.86f; Stop(root, "Hearth Foot", wall + new Vector3(0, 0.18f, 0.43f), new Vector3(2.25f, 0.36f, 0.84f), squarely); br.Tiled("ihgranite", new Vector3(c0.x, roof / 2, back + 0.28f), new Vector3(1.74f, roof, 0.55f), squarely, 2.2f, 2.2f); }   // it stands against the wall between two rooms: its back is a plain breast in the other
                    if (root.name == "The Soldiers' Quarters") { GreatHearth(br, wall, squarely, 2.3f, 2.4f, 1.15f, roof); IronShield(br, wall + new Vector3(0, 1.98f, 0.66f), squarely, 0.62f); return true; }
                    HomeHearth(br, wall, squarely, 2.3f, 1.78f, deep, roof); Cut(br, "ivy-left", wall + new Vector3(1.0f, 0.95f, deep * 0.98f), squarely, 0.92f * Its("ivy-left").aspect, 0.92f, 0.03f); Cut(br, "ih-pan", wall + new Vector3(-0.72f, 0.72f, deep * 0.51f), squarely, 0.62f * Its("ih-pan").aspect, 0.62f, 0.05f); LogBucket(br, wall + new Vector3(-1.45f, 0, 0.32f)); Stop(root, "Log Bucket", wall + new Vector3(-1.45f, 0.27f, 0.32f), new Vector3(0.44f, 0.55f, 0.44f), squarely); Turn(br, "table-candle", wall + new Vector3(-0.85f, 1.76f, deep * 0.56f), squarely, 0.34f); Turn(br, "jug", wall + new Vector3(0.85f, 1.76f, deep * 0.56f), squarely, 0.32f); Cut(br, "wall-cross", wall + new Vector3(0, 2.05f, deep * 0.48f + 0.03f), squarely, 0.8f * Its("wall-cross").aspect, 0.8f, 0.07f); Cut(br, "broom", wall + new Vector3(1.42f, 0f, 0.16f), Quaternion.Euler(-6, 0, 4), 1.35f * Its("broom").aspect, 1.35f, 0.07f);
                }
                return true;
            case "Bed Frame" when home || inn: Carved(br, "ih-bed", foot, q, 0, new Vector3(s.x + 0.14f, 1.03f, s.z + 0.12f)); return true;
            case "Chair Seat" when inn || home && Mathf.Abs(Mathf.DeltaAngle(q.eulerAngles.y, 225f)) > 1f: Carved(br, "ih-chair", c0 + Vector3.down * 0.47f, q, 0, new Vector3(0.60f, 1.02f, 0.58f)); return true;
            case "Table Top": { bool turn = s.z > s.x * 1.1f; Carved(br, root.name == "The Soldiers' Quarters" ? "ih-long-table" : "ih-table", new Vector3(c0.x, c0.y + s.y / 2 - 0.9f, c0.z), turn ? q * Quaternion.Euler(0, 90, 0) : q, 0, new Vector3((turn ? s.z : s.x) + 0.04f, 0.9f, (turn ? s.x : s.z) + 0.04f)); Vector3 top = new Vector3(c0.x, c0.y + s.y / 2 + 0.004f, c0.z); if (root.name == "The Soldiers' Quarters") IronRunner(br, top, q * Quaternion.Euler(0, turn ? 0 : 90, 0), Mathf.Max(s.x, s.z) + 0.04f, 0.42f); else Drape(br, "ih-runner", top, q * Quaternion.Euler(0, turn ? 0 : 90, 0), Mathf.Max(s.x, s.z) + 0.04f, 0.46f, 0.30f); } return true;
            case "Sitting Table": Carved(br, "ih-table", foot, q, 0, new Vector3(s.x + 0.02f, s.y, s.z + 0.02f)); return true;
            case "Armour Stand": IronArms(br, root, foot, q); return true;
            case "Mail Shirt": return true;
            case "Hearth Rug": case "Sitting Rug": Laid(br, "ih-rug-house", c0 + Vector3.up * (s.y / 2 + 0.004f), q * Quaternion.Euler(0, 180, 0), s.x, s.z); return true;
            case "Anvil Block": IronAnvil(br, foot, q); return true;
            case "Anvil": case "Hammer": case "Pick Head": return true;   // (with the block, on the board, with its pick)
            case "Pick": Carved(br, "ih-pick", c0 + Vector3.down * 0.5f, q, 1.0f); return true;
            case "Lamp": IronLamp(br, foot + Vector3.down * 0.12f, q, 0.5f); return true;
            case "Coal Scuttle": Carved(br, "ih-bin-iron", foot, q, 0, new Vector3(s.x * 1.1f, s.y * 1.25f, s.z * 1.1f)); return true;
            case "Armourer's Bench": Carved(br, "ih-long-table", foot, q, 0, new Vector3(s.x + 0.06f, s.y, s.z + 0.06f)); return true;
        }
        return false;
    }

    // ---------- the works ----------

    // the walls are long: what's painted is kept by where it is, so that what's out of sight isn't drawn
    sealed class Yard9 { readonly Dictionary<(int, int), Brush> at = new Dictionary<(int, int), Brush>(); readonly float cell; public Yard9(float cell) { this.cell = cell; } public Brush At(Vector3 p) { var k = (Mathf.FloorToInt(p.x / cell), Mathf.FloorToInt(p.z / cell)); if (!at.TryGetValue(k, out var b)) at[k] = b = new Brush(); return b; } public void Hang(Transform root) { foreach (var b in at.Values) b.Hang(root, 0); } }

    static void IronWork(Transform root, VBuilding b)
    {
        var land = new Yard9(b == null ? 26f : 400f); string kind = b == null ? root.name : b.kind; float W = b == null ? 0 : b.w, D = b == null ? 0 : b.d; var once = new HashSet<string>(); bool First(string s) => once.Add(s); Quaternion no = squarely;
        keepWithin = new Brush(); var kids = new List<Transform>(); for (int i = 0; i < root.childCount; i++) kids.Add(root.GetChild(i));
        foreach (var k in kids)
        {
            if (k == null) continue; if (k.name == "Door Hinge") { for (int i = 0; i < k.childCount; i++) { var c = k.GetChild(i); if (c.name == "Door") PaintLeaf(k, c, "ihdoor"); else if (c.name == "Door Ring") c.GetComponent<MeshRenderer>().enabled = false; } continue; }
            if (kind == "gate" && k.name == "Flag of Luminar") { k.localPosition += new Vector3(0, 1.55f, 0.05f); continue; }   // (clear of the arch)
            if (kind == "banner" && k.name == "Flag of Luminar") { IronBanner(land.At(k.localPosition), k.localPosition + Vector3.up * 0.12f, k.localRotation, 2.1f); Object.DestroyImmediate(k.gameObject); continue; }
            if (k.name == "Sheave Wheel") { Object.DestroyImmediate(k.gameObject); continue; }
            var r = k.GetComponent<MeshRenderer>(); if (r == null || r.sharedMaterial == null || k.GetComponent<MonoBehaviour>() != null) continue;
            string nm = k.name, mat = r.sharedMaterial.name; Vector3 c0 = k.localPosition, s = k.localScale; Quaternion q = k.localRotation; var br = kind == "keep" && keepThings.Contains(nm) ? keepWithin : land.At(c0); if (mat.StartsWith("Town Forge Glow", StringComparison.Ordinal) && nm != "Coals" && nm != "Furnace Mouth" && nm != "Brazier Fire") continue;
            if (!IronPiece(br, root, kind, k, nm, mat, c0, s, q, W, D, First) && !IronBlock(br, kind, nm, mat, c0, s, q)) continue;
            if (k == null) continue; Object.DestroyImmediate(k.GetComponent<MeshRenderer>()); var m = k.GetComponent<MeshFilter>(); if (m != null) Object.DestroyImmediate(m);
        }
        land.Hang(root); if (kind == "keep") keepWithin.Hang(root, 0, true, "Inside ");
    }
    static Brush keepWithin; static readonly HashSet<string> keepThings = new HashSet<string> { "High Table", "Hearth", "Armour Rack", "Spear Rack", "Bunk", "Armour Stand", "Bench Seat", "Store Crate", "Foot Chest", "Counter", "Stairwell Rail", "Long Table", "Barracks Table", "Map Table" };   // what stands in the keep is drawn only when he's by it, as in the houses

    // a plain block, by what it's made of
    static bool IronBlock(Brush br, string kind, string nm, string mat, Vector3 c0, Vector3 s, Quaternion q)
    {
        switch (mat)
        {
            case "Town Stone": br.Tiled(kind == "forge" || nm == "Winch House" ? "ihgranite" : "ihkeep", c0, s, q, 2.8f, 2.8f, nm.StartsWith("Over", StringComparison.Ordinal) || nm.Contains("Over Door")); return true;
            case "Town Stone Dark": br.Tiled("ihgranite", c0, s, q, 2.8f, 2.8f, true); return true;
            case "Village Fieldstone": br.Tiled("ihgranite", c0, s, q, 2.8f, 2.8f, true); return true;
            case "Town Slate": br.Tiled("ihslate", c0, s, q, 2.9f, 2.9f, true); return true;
            case "Look Timber": case "Village Log Shadow": case "Village Log": case "Village Plank": br.Wood("oak", c0, s, q); return true;
            case "Village Door": br.Wood("oak", c0, s, q); return true;
            case "Ledge Iron": case "Town Rust": br.Tiled("cryptiron", c0, s, q, 0.7f, 0.7f, true); return true;
            case "Interior Floorboards": br.Tiled("floor2", c0, s, q, 2.4f, 2.4f, true); return true;
            case "Interior Ceiling": br.Tiled("beam", c0, s, q, 2.6f, 0.36f, true); return true;
            case "Interior Hearth Stone": br.Tiled("ihgranite", c0, s, q, 2.4f, 2.4f); return true;
            case "Village Paving": br.Tiled("ihkeep", c0, s, q, 3.4f, 3.4f); return true;
            case "Look Window": br.Tiled("cryptdark", c0, s, q, 1f, 1f); return true;
        }
        return false;   // a cup, a lamp, a flame: as it was
    }

    static bool IronPiece(Brush br, Transform root, string kind, Transform k, string nm, string mat, Vector3 c0, Vector3 s, Quaternion q, float W, float D, Func<string, bool> First)
    {
        Quaternion no = squarely; Vector3 foot = c0 + Vector3.down * (s.y / 2), front = q * Vector3.forward; void NoStop() { var c = k.GetComponent<Collider>(); if (c != null) Object.DestroyImmediate(c); }
        switch (nm)
        {
            // ---- roofs, round towers ----
            case "Roof" when kind != "keep": case "Bellows Roof": case "Winch Roof":
                { Vector3 x = q * Vector3.right, z = q * Vector3.forward; bool dx = Mathf.Abs(x.y) > Mathf.Abs(z.y); Vector3 dn = dx ? x : z, rg = dx ? z : x; if (dn.y > 0) dn = -dn; br.Slope("ihslate", c0 - q * Vector3.up * (s.y / 2), rg, dn, dx ? s.z : s.x, (dx ? s.x : s.z) + 0.1f, 0.16f, 0.45f, 0.05f, 2.9f, 2.9f); } return true;
            case "Roof": br.Tiled("ihgranite", c0, s, q, 3.2f, 3.2f, true); return true;   // the keep's, to walk on
            case "Turret": case "Gate Turret": case "Wall Tower": { float R = s.x / 2, H = s.y * 2, y = c0.y - s.y; br.Turned("ihkeep", new Vector3(c0.x, y, c0.z), no, new[] { 0f, H - 0.55f, H - 0.35f, H }, new[] { R, R, R * 1.07f, R * 1.07f }, 18, Mathf.Max(2, Mathf.Round(2 * Mathf.PI * R / 2.8f)), 1 / 2.8f); br.Disc("ihgranite", new Vector3(c0.x, y + H, c0.z), Vector3.up, Vector3.forward, R * 1.07f, 18, new Vector2(0.5f, 0.5f), new Vector2(R / 2.8f, R / 2.8f)); br.Disc("ihgranite", new Vector3(c0.x, y, c0.z), Vector3.down, Vector3.forward, R, 18, new Vector2(0.5f, 0.5f), new Vector2(R / 2.8f, R / 2.8f)); } return true;
            case "Turret Batter": case "Gate Turret Batter": case "Batter":
                { float R = s.x / 2, H = s.y * 2, y = c0.y - s.y, body = R / 1.15f; bool hung = nm != "Batter"; if (hung) br.Turned("ihgranite", new Vector3(c0.x, y - 1.3f, c0.z), no, new[] { 0f, 0.7f, 1.3f, 1.55f, 1.56f }, new[] { body * 0.35f, body * 0.75f, body * 1.12f, body * 1.12f, body }, 18, Mathf.Max(2, Mathf.Round(2 * Mathf.PI * R / 2.8f)), 1 / 2.8f); else br.Turned("ihgranite", new Vector3(c0.x, y, c0.z), no, new[] { 0f, H * 0.7f, H }, new[] { R * 1.03f, R, body }, 18, Mathf.Max(2, Mathf.Round(2 * Mathf.PI * R / 2.8f)), 1 / 2.8f); } return true;   // (a turret hung on a corner comes out of it on corbels)
            case "Platform Rim": br.Turned("ihgranite", new Vector3(c0.x, c0.y - s.y, c0.z), no, new[] { 0f, s.y * 2, s.y * 2 + 0.001f }, new[] { s.x / 2, s.x / 2, 0.01f }, 18, 6f, 1 / 2.8f); return true;
            case "Turret Roof": case "Gate Turret Roof": case "Tower Roof":
                { float R = s.x / 2, H = s.y; const int N = 8; float times = Mathf.Max(3, Mathf.Round(2 * Mathf.PI * R / 2.9f)); for (int i = 0; i < N; i++) { float a = i / (float)N, b = (i + 1) / (float)N, w = Mathf.Max(1f, Mathf.Round(times * (1 - a * 0.8f))); br.Turned("ihslate", c0, no, new[] { a * H - 0.05f, b * H }, new[] { R * (1 - a) + 0.05f, Mathf.Max(0.02f, R * (1 - b)) }, 18, w, 0.5f); } br.Turned("cryptiron", c0 + Vector3.up * (H - 0.25f), no, new[] { 0f, 0.3f, 0.45f, 0.6f, 1.3f }, new[] { 0.16f, 0.07f, 0.13f, 0.06f, 0.005f }, 8, 1f); br.Disc("oak", c0, Vector3.down, Vector3.forward, R, 18, new Vector2(0.5f, 0.5f), new Vector2(1f, 1f)); } return true;
            case "Gables": { var gb = br; Vector3[] v = k.GetComponent<MeshFilter>().sharedMesh.vertices; PaintGables(gb, k, kind == "forge" ? "ihgranite" : "ihkeep", W, D, true, false); } return true;
            case "Arrow Slit": { bool side = s.x < s.z && Mathf.Abs(c0.x) > W / 2 - 0.5f; Vector3 f = side ? new Vector3(Mathf.Sign(c0.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(c0.z)), a = Vector3.Cross(f, Vector3.up); Quaternion t = Quaternion.LookRotation(f); br.Tiled("cryptdark", c0, new Vector3(0.26f, 1.5f, 0.06f), t, 1f, 1f); foreach (int e in new[] { -1, 1 }) { br.Tiled("ihgranite", c0 + a * (e * 0.28f) + f * 0.05f, new Vector3(0.30f, 1.7f, 0.16f), t, 1.7f, 1.7f, true); br.Tiled("ihgranite", c0 + Vector3.up * (e * 0.90f) + f * 0.05f, new Vector3(0.86f, 0.26f, 0.18f), t, 1.7f, 1.7f, true); } } return true;
            case "Window": { bool side = s.x < s.z; IronWindow(br, c0, side ? new Vector3(Mathf.Sign(c0.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(c0.z)), 1.75f); } return true;

            // ---- the walls and gates ----
            case "Gate Tower": br.Tiled("ihkeep", c0, s, q, 2.8f, 2.8f); if (s.x > 2f) foreach (int e in new[] { 1, -1 }) { float z = c0.z + e * (s.z / 2 + 0.04f), y = c0.y + s.y / 2 - 0.55f; Cut(br, "ih-plate", new Vector3(c0.x, y - 2.3f, z), Quaternion.Euler(0, e > 0 ? 0 : 180, 0), 0.72f, 2.3f, 0.10f); } return true;
            case "Arch Ring":
                {   // his arch on both faces of the way through, and the portcullis drawn up in it
                    float G = s.x - 0.4f, top = c0.y + 0.15f; foreach (int e in new[] { 1, -1 }) Cut(br, "ih-gate-arch", new Vector3(0, -0.1f, e * (D / 2 + 0.03f)), Quaternion.Euler(0, e > 0 ? 0 : 180, 0), G / 0.735f, (top + 0.12f) / 0.845f, 0.34f);
                    if (G > 3.4f || kind == "gate" && G > 4f) { for (float x = -G / 2 + 0.45f; x < G / 2 - 0.2f; x += 0.62f) { float hang = 1.55f; br.Tiled("cryptiron", new Vector3(x, top - hang / 2 + 0.6f, 0), new Vector3(0.15f, hang, 0.09f), no, 0.7f, 0.7f, true); br.Turned("cryptiron", new Vector3(x, top - hang + 0.62f, 0), Quaternion.Euler(180, 0, 0), new[] { 0f, 0.26f }, new[] { 0.10f, 0.004f }, 4, 1f); } foreach (float y in new[] { -0.55f, 0.05f }) br.Tiled("cryptiron", new Vector3(0, top + y, 0.05f), new Vector3(G - 0.1f, 0.15f, 0.08f), no, 0.7f, 0.7f, true); }
                }
                return true;
            case "Portcullis": return true;
            case "Gate Leaf": br.Wood("oak", c0, s, q, 2.6f, 0.4f); foreach (float y in new[] { 0.18f, 0.5f, 0.82f }) br.Tiled("cryptiron", foot + Vector3.up * (s.y * y), new Vector3(s.x + 0.07f, 0.20f, s.z + 0.02f), q, 0.7f, 0.7f, true); return true;

            // ---- the keep ----
            case "Door Lintel": if (kind != "keep") return false; br.Tiled("ihgranite", c0, s, q, 2.4f, 2.4f, true); Cut(br, "ih-arch", new Vector3(0, -0.02f, D / 2 + 0.70f), no, 2.2f / 0.601f, 4.06f, 0.22f); foreach (int e in new[] { -1, 1 }) { IronBanner(br, new Vector3(e * 3.35f, 5.7f, D / 2 + 0.10f), no, 3.0f); Cut(br, "ih-plate", new Vector3(e * W / 2, 9.4f, D / 2 + 0.95f), no, 0.85f, 2.7f, 0.10f); } return true;
            case "Hearth" when kind == "keep": GreatHearth(br, new Vector3(c0.x + s.x / 2, 0.01f, c0.z), Quaternion.Euler(0, 270, 0), 3.1f, 3.15f, 1.35f, 4.72f); Stop(root, "Great Hearth", new Vector3(c0.x + s.x / 2 - 0.68f, 1.5f, c0.z), new Vector3(1.35f, 3.0f, 3.0f), no); return true;
            case "Hearth Fire": return true;
            case "High Table": Carved(br, "ih-high-table", new Vector3(c0.x, 0.30f, c0.z), Quaternion.Euler(0, 90, 0), 0, new Vector3(3.7f, 0.88f, 1.15f)); return true;
            case "High Table Trestle": case "Racked Blade": return true;
            case "Hall Floor": br.Tiled("ihgranite", c0, s, q, 2.8f, 2.8f, true); IronHall(keepWithin, root, W, D); foreach (float z in new[] { -3.6f, 4.4f }) IronArms(keepWithin, root, new Vector3(-W / 2 + 1.65f, 0.01f, z), Quaternion.Euler(0, 90, 0)); return true;   // (his harness stands either side of the high table)
            case "Armour Rack": Carved(br, "ih-weapon-rack", new Vector3(c0.x, foot.y, c0.z - 0.12f), Quaternion.Euler(0, 180, 0), 1.55f); return true;
            case "Spear Rack": Carved(br, "ih-weapon-rack", new Vector3(c0.x, foot.y, c0.z - 0.2f), Quaternion.Euler(0, 180, 0), 2.05f); return true;
            case "Bunk": if (First("bunk" + Mathf.RoundToInt(c0.z * 10))) Carved(br, "ih-bunk", new Vector3(c0.x + 0.5f - 0.60f, c0.y - 0.45f, c0.z), Quaternion.Euler(0, 270, 0), 0, new Vector3(2.2f, 2.08f, 1.2f)); return true;   // (the lower of the two comes first)
            case "Bunk Post": case "Blanket": return kind == "keep";
            case "Armour Stand": NoStop(); IronArms(br, root, foot, Quaternion.Euler(0, 180, 0)); return true;
            case "Bench Seat" when kind == "keep": { float h = s.y / 2 + 0.42f; int many = Mathf.Max(1, Mathf.RoundToInt(s.x / 2.0f)); float w = s.x / many; for (int i = 0; i < many; i++) Carved(br, "ih-bench", c0 + Vector3.down * 0.42f + q * new Vector3((i + 0.5f) * w - s.x / 2, 0, 0), q, 0, new Vector3(w - 0.03f, h, 0.46f)); } return true;
            case "Store Crate":
                if (First("store")) { Vector3 a = new Vector3(3.0f, foot.y, -3.05f), b2 = new Vector3(W / 2 - 1.95f, foot.y, 1.6f); Carved(br, "ih-crates", a, no, 1.72f); Stop(root, "Crates", a + Vector3.up * 0.85f, new Vector3(1.9f, 1.7f, 1.4f), no); Quaternion t = Quaternion.Euler(0, 270, 0); Carved(br, "ih-crates", b2, t, 1.72f); Stop(root, "Crates", b2 + Vector3.up * 0.85f, new Vector3(1.9f, 1.7f, 1.4f), t); IronArms(br, root, new Vector3(W / 2 - 1.7f, foot.y, 4.2f), t); }
                return true;
            case "Counter" when kind == "keep": Carved(br, "ih-long-table", foot, q, 0, new Vector3(s.x + 0.1f, s.y, s.z + 0.12f)); return true;
            case "Stairwell Rail": { bool z = s.z > s.x; Vector3 h = (z ? Vector3.forward * s.z : Vector3.right * s.x) / 2; Railing(br, foot - h, foot + h, s.y); } return true;
            case "Foot Chest": PaintChest(br, foot, Quaternion.Euler(0, -90, 0), s.z, s.y * 1.1f, s.x); return true;
            case "Long Table": case "Barracks Table": case "Map Table": { float h = nm == "Map Table" ? 0.89f : 0.845f; int many = Mathf.Max(1, Mathf.RoundToInt(s.x / 2.4f)); float w = s.x / many; Vector3 f = c0 + Vector3.up * (s.y / 2 - h); for (int i = 0; i < many; i++) Carved(br, "ih-long-table", f + q * new Vector3((i + 0.5f) * w - s.x / 2, 0, 0), q, 0, new Vector3(many > 1 ? w - 0.02f : w + 0.1f, h, s.z + 0.08f)); } return true;
            case "Bench Leg": return kind == "keep";

            // ---- the forge ----
            case "Hearth" when kind == "forge":
                { Vector3 f = new Vector3(0, 0.01f, -D / 2 + 2.15f); Carved(br, "ih-hearth", f, no, 4.0f); foreach (float x in new[] { -0.42f, 0f, 0.42f }) Flames(br, f + new Vector3(x, 1.22f, 0.85f - Mathf.Abs(x) * 0.3f), Quaternion.Euler(0, x * 50, 0), x == 0f ? 0.70f : 0.55f); Stop(root, "Great Hearth", f + Vector3.up * 1.2f, new Vector3(3.4f, 2.4f, 2.5f), no); } return true;
            case "Coals": case "Hood": case "Tongs": return true;
            case "Chimney" when kind == "forge": { float top = c0.y + s.y / 2; br.Tiled("ihkeep", new Vector3(0, (3.75f + top - 1.6f) / 2, -D / 2 + 1.9f), new Vector3(1.55f, top - 1.6f - 3.75f, 1.45f), no, 2.4f, 2.4f, true); IronChimney(br, new Vector3(0, top - 2.6f, -D / 2 + 1.9f), 2.9f); } return true;
            case "Bellows": NoStop(); { Vector3 f = new Vector3(-3.55f, 0.01f, -D / 2 + 1.95f); Carved(br, "ih-bellows", f, Quaternion.Euler(0, 78, 0), 1.75f); Stop(root, "Great Bellows", f + Vector3.up * 0.8f, new Vector3(1.9f, 1.6f, 1.7f), no); } return true;
            case "Tool Rack": Carved(br, "ih-tool-rack", new Vector3(-W / 2 + 1.05f, 0.01f, c0.z + 0.9f), Quaternion.Euler(0, 90, 0), 1.95f); Stop(root, "Tool Rack", new Vector3(-W / 2 + 1.05f, 0.9f, c0.z + 0.9f), new Vector3(0.9f, 1.8f, 2.2f), no); return true;
            case "Floor" when kind == "forge": br.Tiled("ihkeep", c0, s, q, 3.0f, 3.0f); IronSmithy(br, root, W, D); return true;
            case "Bar Stock": case "Ore Bin": case "Sorted Ore" when kind == "shed": case "Picking Table": return IronStock(br, nm, c0, s, q, foot, W);
            case "Quench Trough": IronTrough(br, new Vector3(c0.x, 0.01f, c0.z), Quaternion.Euler(0, 90, 0), 2.2f, 0.92f, 1.15f); return true;
            case "Quench Water": return true;
            case "Anvil Block": IronAnvil(br, foot, no); return true;
            case "Anvil": case "Anvil Horn": return true;
            case "Lintel" when kind == "forge": br.Wood("oak", c0, s, q); foreach (float x in new[] { -3.4f, 3.3f }) { float h = 1.5f; Cut(br, "ih-chains", new Vector3(x, c0.y - 0.2f - h, c0.z), Quaternion.Euler(0, x > 0 ? 180 : 0, 0), h * Its("ih-chains").aspect, h, 0.10f); } return true;
            case "Front Post": Post9(br, foot, 0.50f, s.y, no, false); Band(br, foot + Vector3.up * 0.5f, 0.58f, no); Band(br, foot + Vector3.up * (s.y - 0.9f), 0.58f, no); return true;

            // ---- the smelter ----
            case "Furnace": br.Tiled("ihkeep", c0, s + new Vector3(0, 0.02f, 0), q, 2.6f, 2.6f, true); foreach (float y in new[] { -0.5f }) br.Tiled("cryptiron", c0 + Vector3.up * (s.y * 0.5f - 0.1f), new Vector3(s.x + 0.10f, 0.20f, s.z + 0.10f), q, 0.7f, 0.7f, true); if (s.x < W * 0.6f * 0.52f) { float w = s.x * 1.08f / 0.615f; float h = w / Its("ih-chimney").aspect; FourSided(br, "ih-chimney", c0 + Vector3.up * s.y / 2, no, w, h, 0.60f, 1f, 0.73f, 0.89f); } return true;
            case "Furnace Mouth": br.Card("fire", c0 + new Vector3(0, 0.28f, 0.03f), Vector3.forward, 2.0f, 1.9f); Cut(br, "ih-gate-arch", new Vector3(c0.x, -0.05f, c0.z + 0.06f), no, 2.7f, 2.65f, 0.36f); return true;
            case "Ore Heap": Carved(br, "ih-slag", foot, q, 0, new Vector3(2.4f, 1.15f, 2.0f)); return true;
            case "Charcoal Heap": Carved(br, "ih-slag", foot, q, 0, new Vector3(2.0f, 0.95f, 1.8f)); return true;
            case "Bellows House": br.Tiled("ihgranite", c0, s, q, 2.6f, 2.6f); IronWindow(br, new Vector3(c0.x, 1.9f, c0.z + s.z / 2), Vector3.forward, 1.3f); return true;

            // ---- the mine ----
            case "Rock Face": NoStop(); IronMouth(br, root, root.Find("Grate Bar") != null); return true;
            case "Adit Post": case "Adit Cap": return true;   // (his timbers stand where they did)
            case "Ore Cart": case "Cart Body": NoStop(); Carved(br, "ih-cart", new Vector3(c0.x, 0.20f, c0.z), q, 1.62f); Stop(root, "Ore Cart Body", new Vector3(c0.x, 0.75f, c0.z), new Vector3(1.4f, 1.5f, 1.8f), q); return true;
            case "Cart Ore": case "Cart Wheel": return true;
            case "Ore" when kind == "mine": return true;
            case "Sleeper": br.Wood("oak", c0, s + new Vector3(0.15f, 0.04f, 0.04f), q); foreach (int e in new[] { -1, 1 }) br.Tiled("cryptiron", c0 + q * new Vector3(e * 0.55f, s.y / 2 + 0.03f, 0), new Vector3(0.24f, 0.05f, 0.17f), q, 0.7f, 0.7f); return true;
            case "Rail" when kind == "Rails" || kind == "mine": br.Tiled("cryptiron", c0, new Vector3(0.11f, 0.12f, s.z), q, 0.7f, 0.7f); return true;
            case "Darkness": br.Tiled("cryptdark", c0, s, q, 3f, 3f); return true;

            // ---- the headframe ----
            case "Shaft Collar": NoStop(); Carved(br, "ih-headframe", Vector3.down * 0.05f, no, 0, new Vector3(7.4f, 9.2f, 5.0f)); Stop(root, "Headframe Foot", new Vector3(0, 0.8f, 0), new Vector3(7.0f, 1.6f, 4.6f), no); br.Tiled("cryptdark", new Vector3(0, 0.75f, -0.2f), new Vector3(3.6f, 0.04f, 2.4f), no, 3f, 3f); foreach (int e in new[] { -1, 1 }) { float h = 1.9f; Cut(br, "ih-chains", new Vector3(e * 2.1f, 8.1f - h, 0.75f), Quaternion.Euler(0, e > 0 ? 180 : 0, 0), h * Its("ih-chains").aspect, h, 0.10f); } return true;
            case "Leg" when kind == "headframe": NoStop(); return true;
            case "Shaft": case "Stay": case "Brace": case "Cage": return kind == "headframe";
            case "Rope": return kind == "headframe";
            case "Rope to Wheel": br.Beam("sack", new Vector3(0, 8.7f, -0.5f), new Vector3(0, 3.0f, -D / 2 - 0.4f), 0.07f, 0.07f, Vector3.up); return true;
            case "Winch House": br.Tiled("ihgranite", c0, s, q, 2.6f, 2.6f); foreach (int e in new[] { -1, 1 }) IronWindow(br, c0 + new Vector3(e * s.x / 2, 0.2f, 0), new Vector3(e, 0, 0), 1.3f); return true;

            // ---- the small things ----
            case "Ore": case "Sorted Ore": Carved(br, "ih-slag", foot + Vector3.down * 0.02f, no, 0, new Vector3(s.x * 1.02f, nm == "Ore" ? 0.55f : 0.5f, s.z * 1.02f)); return true;
            case "Heap": { float w = s.x * 1.15f; Carved(br, "ih-slag", c0 + Vector3.up * 0.15f, Quaternion.Euler(0, c0.x * 40, 0), 0, new Vector3(w, s.y * 1.25f, w * 0.9f)); } return true;
            case "Plinth" when kind == "anvil": Carved(br, "ih-anvil", new Vector3(0, -0.05f, 0), no, 4.1f); Stop(root, "Great Anvil Stand", new Vector3(0, 1.7f, 0), new Vector3(2.4f, 2.4f, 1.9f), no); return true;
            case "Plinth Top": case "Great Anvil": case "Great Anvil Horn": case "Great Anvil Waist": case "Hammer": return kind == "anvil";
            case "Brazier Stand": IronFire(br, foot, 1.35f); return true;
            case "Brazier": IronFire(br, foot, 1.15f); return true;
            case "Brazier Bowl": case "Brazier Fire": return true;
            case "Lantern": if (kind == "brazier" || kind == "mine") return true; foreach (float a in new[] { 0f, 90f }) br.Card("lantern", c0, Quaternion.Euler(0, a, 0) * Vector3.forward, 0.44f, 0.72f, null, 0.345f, 0f, 1f, 0.8f); return true;
            case "Rack Post": if (First("rack")) Carved(br, "ih-weapon-rack", new Vector3(0, 0.0f, 0), no, 2.4f); return true;
            case "Rack Bar": case "Spear": return kind == "rack";
            case "Barrel": br.Turned("barrel", new Vector3(c0.x, foot.y, c0.z), no, new[] { 0f, 0.15f, 0.45f, 0.75f, 0.9f }, new[] { 0.29f, 0.34f, 0.38f, 0.34f, 0.29f }, 14, 4f, 0f, true); br.Disc("floor2", new Vector3(c0.x, c0.y + s.y / 2 - 0.03f, c0.z), Vector3.up, Vector3.forward, 0.29f, 14, new Vector2(0.4f, 0.4f), new Vector2(0.15f, 0.15f)); return true;
            case "Barrel Hoop": return true;
            case "Banner Finial": br.Turned("gold", c0 + Vector3.down * 0.1f, no, new[] { 0f, 0.05f, 0.12f, 0.19f, 0.22f }, new[] { 0.02f, 0.09f, 0.11f, 0.06f, 0.005f }, 10, 1f); return true;
        }
        return false;
    }
}
