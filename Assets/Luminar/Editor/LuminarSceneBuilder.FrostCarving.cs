using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// The look of Crystalpeak's crypts (Zak, Dec 2026: "a long cave with caverns behind the waterfall, then a beautifully carved
// underground ossuary. The monks took great pride in their work and craftsmanship"). Two hands at work: the mountain's
// (the caves: rough rock bulging from the walls, stalactites and stalagmites, frost) and the brothers' (every wall dressed
// to true courses, pilasters, carved niches with arched heads for their dead, a frieze of rosettes, a cornice; columns with
// fluted shafts; an inlaid floor; the charnel chapel's bones laid in patterns; the carved portal where the cave ends).
public static partial class LuminarSceneBuilder
{
    static GameObject Deco(string name, Vector3 at, Vector3 size, Quaternion r, Material m)
    {
        var g = Solid(name, cata, at, size, r, m); Object.DestroyImmediate(g.GetComponent<Collider>()); g.isStatic = true; return g;
    }
    static void Ball(string name, Vector3 at, float d, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); g.name = name; g.transform.SetParent(cata, false);
        g.transform.position = at; g.transform.localScale = new Vector3(d, d * 0.92f, d);
        Object.DestroyImmediate(g.GetComponent<Collider>()); g.GetComponent<Renderer>().sharedMaterial = m; g.isStatic = true;
    }
    static bool InZone(List<(string s, Rect r)> zones, string kind, Vector3 p) => zones.Any(z => z.s == kind && z.r.Contains(new Vector2(p.x, p.z)));
    static float Hash(float x, float z) { float s = Mathf.Sin(x * 12.9898f + z * 78.233f) * 43758.5453f; return s - Mathf.Floor(s); }

    // one face of the brothers' carving: a 1.5 m stretch of wall, dressed and carved, facing into the room (yaw); h = its height
    static void CarvedFace(Vector3 p, float yaw, float h, int n, bool charnel)
    {
        Quaternion r = Quaternion.Euler(0, yaw, 0);
        Vector3 L(float x, float y, float z) => p + r * new Vector3(x, y, z);
        float top = Mathf.Min(h - 0.2f, 9.5f);
        Material skull = cBone, bone = Matte("Old Bone", new Color(0.78f, 0.73f, 0.62f)), shroud = Matte("Frosted Shroud", new Color(0.82f, 0.84f, 0.86f));
        Deco("Dressed Facing", L(0, top / 2, 0.03f), new Vector3(1.52f, top, 0.06f), r, fCarve);
        for (float y = 0.6f; y < Mathf.Min(top, 4f); y += 0.6f) Deco("Course Joint", L(0, y, 0.065f), new Vector3(1.5f, 0.025f, 0.02f), r, fCarveDark);
        // a pilaster at every other joint: base, shaft, capital
        if (n % 2 == 0)
        {
            float ph = Mathf.Min(top, 8.4f);
            Deco("Pilaster Base", L(-0.75f, 0.2f, 0.14f), new Vector3(0.5f, 0.4f, 0.28f), r, fCarveDark);
            Deco("Pilaster", L(-0.75f, ph / 2, 0.1f), new Vector3(0.32f, ph, 0.2f), r, fCarve);
            Deco("Pilaster Capital", L(-0.75f, ph - 0.15f, 0.15f), new Vector3(0.5f, 0.3f, 0.3f), r, fCarveDark);
        }
        if (charnel)
        {
            // the bones laid in patterns: rows of skulls, crossed long-bones between, a cross of skulls at the middle
            for (int row = 0; row < 3; row++)
            {
                float y = 0.55f + row * 0.95f;
                for (int k = 0; k < 5; k++) Ball("Skull", L(-0.5f + k * 0.25f, y, 0.12f), 0.2f, skull);
                for (int k = 0; k < 2; k++)
                {
                    Deco("Long-bone", L(-0.3f + k * 0.6f, y + 0.45f, 0.1f), new Vector3(0.05f, 0.05f, 0.62f), r * Quaternion.Euler(0, 90, 35), bone);
                    Deco("Long-bone", L(-0.3f + k * 0.6f, y + 0.45f, 0.1f), new Vector3(0.05f, 0.05f, 0.62f), r * Quaternion.Euler(0, 90, -35), bone);
                }
            }
            if (n % 3 == 0)
                for (int k = -2; k <= 2; k++) { Ball("Skull (the cross)", L(0, 3.6f + k * 0.22f, 0.1f), 0.17f, skull); if (k != 0) Ball("Skull (the cross)", L(k * 0.22f, 3.6f, 0.1f), 0.17f, skull); }
            return;
        }
        // the niches: three tiers, each cut with an arched head, a sill, a brother laid in his shroud
        int tiers = Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(top, 4.2f) - 0.4f) / 1.05f), 1, 3);
        for (int k = 0; k < tiers; k++)
        {
            float y = 0.5f + k * 1.05f;
            Deco("Niche", L(0, y + 0.33f, 0.07f), new Vector3(1.0f, 0.62f, 0.02f), r, cDark);
            Deco("Niche Sill", L(0, y, 0.12f), new Vector3(1.18f, 0.07f, 0.16f), r, fCarveDark);
            foreach (int s in new[] { -1, 1 })
            {
                Deco("Niche Jamb", L(s * 0.54f, y + 0.3f, 0.11f), new Vector3(0.07f, 0.6f, 0.08f), r, fCarveDark);
                Deco("Niche Arch", L(s * 0.36f, y + 0.68f, 0.11f), new Vector3(0.38f, 0.07f, 0.08f), r * Quaternion.Euler(0, 0, -s * 22f), fCarveDark);
            }
            Deco("Keystone", L(0, y + 0.76f, 0.12f), new Vector3(0.12f, 0.14f, 0.1f), r, fCarve);
            if ((n + k) % 4 != 3) Deco("A Brother (in his shroud)", L(0, y + 0.16f, 0.1f), new Vector3(0.94f, 0.22f, 0.12f), r, shroud);
            Deco("Name Plaque", L(0, y - 0.12f, 0.1f), new Vector3(0.42f, 0.1f, 0.03f), r, fCarve);
        }
        if (top < 4.6f) { Deco("Cornice", L(0, top - 0.1f, 0.14f), new Vector3(1.5f, 0.2f, 0.28f), r, fCarveDark); return; }
        // the frieze: a band of rosettes over dentils; a relief panel above (a cross, a Chi-Rho, a star in turn); the cornice
        Deco("Dentil Course", L(0, 3.72f, 0.1f), new Vector3(1.5f, 0.06f, 0.1f), r, fCarveDark);
        for (int k = 0; k < 5; k++) Deco("Dentil", L(-0.6f + k * 0.3f, 3.82f, 0.12f), new Vector3(0.14f, 0.12f, 0.1f), r, fCarve);
        Deco("Frieze", L(0, 4.1f, 0.1f), new Vector3(1.5f, 0.4f, 0.12f), r, fCarveDark);
        Deco("Rosette", L(0, 4.1f, 0.17f), new Vector3(0.24f, 0.24f, 0.04f), r * Quaternion.Euler(0, 0, 45), fCarve);
        Deco("Rosette Heart", L(0, 4.1f, 0.19f), new Vector3(0.1f, 0.1f, 0.03f), r, fCarveDark);
        if (top > 7.5f)
        {
            Deco("Relief Panel", L(0, 5.9f, 0.08f), new Vector3(1.0f, 1.6f, 0.06f), r, fCarveDark);
            Deco("Panel Moulding", L(0, 6.75f, 0.11f), new Vector3(1.1f, 0.08f, 0.08f), r, fCarve);
            Deco("Panel Moulding", L(0, 5.05f, 0.11f), new Vector3(1.1f, 0.08f, 0.08f), r, fCarve);
            switch (n % 3)
            {
                case 0: Deco("Carved Cross", L(0, 5.95f, 0.13f), new Vector3(0.1f, 1.0f, 0.05f), r, fCarve); Deco("Carved Cross Arm", L(0, 6.2f, 0.13f), new Vector3(0.6f, 0.1f, 0.05f), r, fCarve); break;
                case 1:   // the Chi-Rho
                    Deco("Chi", L(0, 5.9f, 0.13f), new Vector3(0.08f, 1.0f, 0.05f), r * Quaternion.Euler(0, 0, 32), fCarve);
                    Deco("Chi", L(0, 5.9f, 0.13f), new Vector3(0.08f, 1.0f, 0.05f), r * Quaternion.Euler(0, 0, -32), fCarve);
                    Deco("Rho", L(0, 5.9f, 0.14f), new Vector3(0.08f, 1.2f, 0.05f), r, fCarve);
                    Deco("Rho Bowl", L(0.1f, 6.35f, 0.14f), new Vector3(0.22f, 0.26f, 0.05f), r, fCarve); break;
                default:  // a star of frost, eight points
                    for (int k = 0; k < 4; k++) Deco("Frost-star", L(0, 5.9f, 0.13f), new Vector3(0.07f, 0.9f, 0.05f), r * Quaternion.Euler(0, 0, k * 45), fCarve); break;
            }
        }
        float c = Mathf.Min(top - 0.25f, 8.6f);
        Deco("Cornice", L(0, c, 0.16f), new Vector3(1.52f, 0.3f, 0.32f), r, fCarveDark);
        Deco("Cornice Crown", L(0, c + 0.22f, 0.2f), new Vector3(1.52f, 0.14f, 0.42f), r, fCarve);
        // a candle kept in every few niches, still burning (the brothers come down to trim them)
        if (Hash(p.x, p.z) < 0.14f)
        {
            Deco("Votive Candle", L(0.3f, 0.62f, 0.2f), new Vector3(0.06f, 0.16f, 0.06f), r, Glow("Votive Flame", new Color(1f, 0.8f, 0.45f), 2.4f));
            var l = new GameObject("Votive Light").AddComponent<Light>(); l.transform.SetParent(cata, false); l.transform.position = L(0.3f, 0.9f, 0.5f);
            l.type = LightType.Point; l.range = 4f; l.intensity = 0.9f; l.color = new Color(1f, 0.78f, 0.5f); l.shadows = LightShadows.None;
        }
    }

    // a column of the brothers' hall: a stepped plinth, a moulded base, an octagonal fluted shaft, a carved capital, the abacus
    static void CarvedColumn(Vector3 p, float h)
    {
        float H = Mathf.Min(h, 13f);
        CB("Column Shaft", p.x - 0.42f, p.y, p.z - 0.42f, p.x + 0.42f, p.y + H, p.z + 0.42f, fCarve);
        Deco("Column Shaft (octagon)", p + Vector3.up * H / 2, new Vector3(0.84f, H, 0.84f), Quaternion.Euler(0, 45, 0), fCarve);
        Deco("Plinth", p + Vector3.up * 0.2f, new Vector3(1.4f, 0.4f, 1.4f), Quaternion.identity, fCarveDark);
        Deco("Base Moulding", p + Vector3.up * 0.52f, new Vector3(1.12f, 0.24f, 1.12f), Quaternion.Euler(0, 45, 0), fCarve);
        for (int k = 0; k < 8; k++)
        {
            Quaternion q = Quaternion.Euler(0, k * 45f + 22.5f, 0);
            Deco("Flute", p + q * new Vector3(0, H / 2, 0.42f), new Vector3(0.07f, H - 2.2f, 0.03f), q, fCarveDark);
        }
        Deco("Mid Band", p + Vector3.up * (H * 0.45f), new Vector3(0.98f, 0.2f, 0.98f), Quaternion.Euler(0, 45, 0), fCarveDark);
        Deco("Capital", p + Vector3.up * (H - 0.75f), new Vector3(1.08f, 0.45f, 1.08f), Quaternion.Euler(0, 45, 0), fCarve);
        Deco("Capital Leaves", p + Vector3.up * (H - 0.95f), new Vector3(0.96f, 0.3f, 0.96f), Quaternion.identity, fCarveDark);
        Deco("Abacus", p + Vector3.up * (H - 0.3f), new Vector3(1.4f, 0.3f, 1.4f), Quaternion.identity, fCarve);
        Deco("Frost on the Abacus", p + Vector3.up * (H - 0.13f), new Vector3(1.36f, 0.05f, 1.36f), Quaternion.identity, fFrost);
    }

    // in the caves: a stalagmite standing from the floor, its stalactite hanging over it
    static void Stalagmite(Vector3 p, float h)
    {
        float H = Mathf.Min(2.8f, h * 0.45f);
        CB("Stalagmite (blocks)", p.x - 0.45f, p.y, p.z - 0.45f, p.x + 0.45f, p.y + H, p.z + 0.45f, fCaveRock);
        for (int k = 0; k < 3; k++) Deco("Stalagmite", p + Vector3.up * (H + k * 0.45f), new Vector3(0.7f - k * 0.2f, 0.6f, 0.7f - k * 0.2f), Quaternion.Euler(k * 4, k * 37, k * 3), fCaveRock);
        for (int k = 0; k < 3; k++) Deco("Stalactite", p + Vector3.up * (h - 0.3f - k * 0.5f), new Vector3(0.6f - k * 0.17f, 0.55f, 0.6f - k * 0.17f), Quaternion.Euler(0, k * 29, 0), fCaveRock);
        Deco("Frost on it", p + Vector3.up * (H + 1.1f), new Vector3(0.3f, 0.12f, 0.3f), Quaternion.Euler(0, 20, 0), fFrost);
    }

    // where the river froze: a pillar of ice from floor to roof
    static void IcePillar(Vector3 p, float h)
    {
        CB("Ice Pillar (blocks)", p.x - 0.5f, p.y, p.z - 0.5f, p.x + 0.5f, p.y + h, p.z + 0.5f, fIce);
        for (int k = 0; k < 3; k++) Deco("Ice", p + new Vector3((k - 1) * 0.22f, h * (0.3f + k * 0.2f), (k % 2) * 0.2f - 0.1f), new Vector3(0.75f, h * 0.5f, 0.75f), Quaternion.Euler((k - 1) * 4, k * 40, (k - 1) * 3), fIce);
    }

    // after the rock and the things: the caves dressed (rock bulging from the walls, stalactites, frost on the floor), the
    // hall's inlaid floor, and the carved portal where the cave ends
    static void DressCrypts(CSPlan plan, List<(string s, Rect r)> zones)
    {
        if (plan.beam == null) return;
        var rows = plan.beam.rows; float ox = plan.beam.ox, zy = plan.beam.zy;
        var floors = plan.boxes.Where(b => b.k == "floor" || b.k == "step").ToArray();
        var roofs = plan.boxes.Where(b => b.k == "roof").ToArray();
        float FloorAt(float x, float z) { float best = float.MinValue; foreach (var b in floors) if (x >= b.a[0] && x <= b.a[3] && z >= b.a[2] && z <= b.a[5]) best = Mathf.Max(best, b.a[4]); return best; }
        float RoofAt(float x, float z) { float best = float.MaxValue; foreach (var b in roofs) if (x >= b.a[0] && x <= b.a[3] && z >= b.a[2] && z <= b.a[5]) best = Mathf.Min(best, b.a[1]); return best; }
        bool Open(int gx, int gy) => gy >= 0 && gy < rows.Length && gx >= 0 && gx < rows[gy].Length && rows[gy][gx] != '#';
        var holder = new GameObject("The Caves (dressing)").transform; holder.SetParent(cata, false);
        var keep = cata; cata = holder;
        for (int gy = 0; gy < rows.Length; gy++)
            for (int gx = 0; gx < rows[gy].Length; gx++)
            {
                float x = (gx + ox) * 1.5f, z = (zy - gy) * 1.5f;
                if (!InZone(zones, "cave", new Vector3(x, 0, z))) continue;
                float hsh = Hash(x, z);
                if (Open(gx, gy))
                {
                    float f = FloorAt(x, z), c = RoofAt(x, z);
                    if (f == float.MinValue || c == float.MaxValue) continue;
                    if (hsh < 0.2f && c - f > 3.6f)   // a stalactite, or a cluster of icicles
                    {
                        bool icy = hsh < 0.08f; float len = 0.6f + hsh * 5f;
                        for (int k = 0; k < 3; k++) Deco(icy ? "Icicle" : "Stalactite", new Vector3(x + (k - 1) * 0.3f, c - len * (0.5f - k * 0.12f), z + (k % 2) * 0.25f), new Vector3(0.16f - k * 0.03f, len * (1f - k * 0.25f), 0.16f - k * 0.03f), Quaternion.Euler(0, 45 + k * 20, 0), icy ? fIce : fCaveRock);
                    }
                    else if (hsh > 0.86f) Deco("Frost on the Floor", new Vector3(x, f + 0.02f, z), new Vector3(1.2f, 0.03f, 0.9f), Quaternion.Euler(0, hsh * 360f, 0), fFrost);
                    continue;
                }
                // rock bulging from a cave wall, where the wall faces open floor
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    if (!Open(gx + dx, gy + dy)) continue;
                    float nx = (gx + dx + ox) * 1.5f, nz = (zy - gy - dy) * 1.5f;
                    float f = FloorAt(nx, nz), c = RoofAt(nx, nz);
                    if (f == float.MinValue || c == float.MaxValue) continue;
                    Vector3 face = new Vector3(x + dx * 0.75f, 0, z - dy * 0.75f), outv = new Vector3(dx, 0, -dy);
                    float h2 = Hash(face.x, face.z);
                    for (int k = 0; k < 2; k++)
                    {
                        float hh = (c - f) * (0.35f + 0.3f * Hash(face.x + k, face.z));
                        float y = f + (k == 0 ? hh / 2 : (c - f) - hh / 2);
                        Deco("Rock", face + outv * (0.15f + 0.2f * h2) + Vector3.up * y + Vector3.Cross(outv, Vector3.up) * ((k - 0.5f) * 0.4f),
                             new Vector3(1.1f, hh, 0.7f), Quaternion.LookRotation(outv) * Quaternion.Euler(h2 * 16f - 8f, h2 * 30f - 15f, k * 9f), fCaveRock);
                    }
                    if (h2 < 0.3f) Deco("Frost on the Rock", face + outv * 0.5f + Vector3.up * (f + 1.6f), new Vector3(0.8f, 0.5f, 0.1f), Quaternion.LookRotation(outv), fFrost);
                }
            }
        cata = keep;

        // the hall's floor, inlaid: a border of serpentine and marble round the walls, a great cross down the middle, a star at the crossing
        var hall = plan.rooms.FirstOrDefault(r => r.name == "The Hall of the Brothers");
        if (hall != null)
        {
            float y = hall.y + 0.012f, x0 = hall.x0 + 1.2f, x1 = hall.x1 - 1.2f, z0 = hall.z0 + 1.2f, z1 = hall.z1 - 1.2f, cx = (hall.x0 + hall.x1) / 2, cz = (hall.z0 + hall.z1) / 2;
            foreach (var (a, b, w, d) in new[] { ((x0 + x1) / 2, z0, x1 - x0, 0.3f), ((x0 + x1) / 2, z1, x1 - x0, 0.3f), (x0, (z0 + z1) / 2, 0.3f, z1 - z0), (x1, (z0 + z1) / 2, 0.3f, z1 - z0) })
            { Deco("Inlaid Border", new Vector3(a, y, b), new Vector3(w, 0.02f, d), Quaternion.identity, fInlay); }
            foreach (var (a, b, w, d) in new[] { ((x0 + x1) / 2, z0 + 0.5f, x1 - x0 - 0.8f, 0.12f), ((x0 + x1) / 2, z1 - 0.5f, x1 - x0 - 0.8f, 0.12f), (x0 + 0.5f, (z0 + z1) / 2, 0.12f, z1 - z0 - 0.8f), (x1 - 0.5f, (z0 + z1) / 2, 0.12f, z1 - z0 - 0.8f) })
            { Deco("Inlaid Line", new Vector3(a, y, b), new Vector3(w, 0.02f, d), Quaternion.identity, fInlay2); }
            Deco("Inlaid Cross (the long arm)", new Vector3(cx, y, cz), new Vector3(0.9f, 0.02f, z1 - z0 - 6f), Quaternion.identity, fInlay);
            Deco("Inlaid Cross (the arms)", new Vector3(cx, y, cz + (z1 - z0) * 0.12f), new Vector3((x1 - x0) * 0.4f, 0.02f, 0.9f), Quaternion.identity, fInlay);
            for (int k = 0; k < 4; k++) Deco("Inlaid Star", new Vector3(cx, y + 0.004f, cz + (z1 - z0) * 0.12f), new Vector3(0.24f, 0.02f, 3.2f), Quaternion.Euler(0, k * 45f, 0), fInlay2);
            // the vault ribs: transverse arches springing from the cornice line, every 7.5 m down the hall
            float spring = hall.y + 9.4f, crown = RoofAt(cx, cz) - 0.3f;
            if (crown > spring + 1f)
                for (float x = hall.x0 + 3.75f; x < hall.x1 - 1f; x += 7.5f)
                {
                    int segs = 14; float half = (hall.z1 - hall.z0) / 2;
                    for (int k = 0; k < segs; k++)
                    {
                        float a0 = Mathf.PI * k / segs, a1 = Mathf.PI * (k + 1) / segs;
                        Vector3 p0 = new Vector3(x, spring + Mathf.Sin(a0) * (crown - spring), cz - Mathf.Cos(a0) * half);
                        Vector3 p1 = new Vector3(x, spring + Mathf.Sin(a1) * (crown - spring), cz - Mathf.Cos(a1) * half);
                        Vector3 d = p1 - p0;
                        Deco("Vault Rib", (p0 + p1) / 2, new Vector3(0.5f, 0.45f, d.magnitude + 0.06f), Quaternion.LookRotation(d), k % 2 == 0 ? fCarve : fCarveDark);
                    }
                    Deco("Vault Boss", new Vector3(x, crown - 0.1f, cz), new Vector3(0.7f, 0.5f, 0.7f), Quaternion.Euler(0, 45, 0), cGold);
                }
            var l = new GameObject("Hall Glow").AddComponent<Light>(); l.transform.SetParent(cata, false); l.transform.position = new Vector3(cx, hall.y + 7f, cz);
            l.type = LightType.Point; l.range = 30f; l.intensity = 0.7f; l.color = new Color(1f, 0.86f, 0.66f); l.shadows = LightShadows.None;
        }
        // the carved portal at the end of the long cave, over the head of the broad stair down
        var stair = plan.rooms.FirstOrDefault(r => r.name == "The Carved Stair");
        if (stair != null)
        {
            float x = stair.x0 + 0.15f, f = FloorAt(stair.x0 + 0.75f, (stair.z0 + stair.z1) / 2), zc = (stair.z0 + stair.z1) / 2, half = (stair.z1 - stair.z0) / 2 - 0.35f;
            Quaternion q = Quaternion.Euler(0, 270, 0);   // facing back up the cave, west
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 j = new Vector3(x, f, zc + s * half);
                CB("Portal Jamb", j.x - 0.3f, f, j.z - 0.35f, j.x + 0.3f, f + 3.8f, j.z + 0.35f, fCarve);
                for (int k = 0; k < 2; k++) Deco("Colonnette", j + new Vector3(-0.38f, 1.9f, -s * (0.12f + k * 0.22f)), new Vector3(0.16f, 3.6f, 0.16f), q, fCarveDark);
                Deco("Jamb Capital", j + new Vector3(-0.2f, 3.85f, 0), new Vector3(0.8f, 0.25f, 0.9f), q, fCarveDark);
                Deco("Newel Post (the stair)", new Vector3(stair.x0 + 1.0f, f + 0.6f, zc + s * (half + 0.1f)), new Vector3(0.4f, 1.2f, 0.4f), q, fCarve);
                Deco("Newel Cap", new Vector3(stair.x0 + 1.0f, f + 1.25f, zc + s * (half + 0.1f)), new Vector3(0.5f, 0.12f, 0.5f), q, fCarveDark);
            }
            int nv = 9;
            for (int k = 0; k < nv; k++)
            {
                float t = (k + 0.5f) / nv, a = Mathf.PI * t;
                Vector3 at = new Vector3(x - 0.1f, f + 3.9f + Mathf.Sin(a) * 0.75f, zc - Mathf.Cos(a) * half);
                Deco(k == nv / 2 ? "Keystone" : "Voussoir", at, new Vector3(0.7f, 0.45f, 2f * half / nv + 0.05f), Quaternion.Euler(Mathf.Cos(a) * -28f, 0, 0), k % 2 == 0 ? fCarve : fCarveDark);
            }
            Deco("Carved Cross on the Keystone", new Vector3(x - 0.48f, f + 4.75f, zc), new Vector3(0.05f, 0.4f, 0.1f), Quaternion.identity, cGold);
            Deco("Carved Cross on the Keystone", new Vector3(x - 0.48f, f + 4.82f, zc), new Vector3(0.05f, 0.1f, 0.3f), Quaternion.identity, cGold);
            var pl = new GameObject("Portal Lamp").AddComponent<Light>(); pl.transform.SetParent(cata, false); pl.transform.position = new Vector3(x - 1.2f, f + 2.6f, zc);
            pl.type = LightType.Point; pl.range = 9f; pl.intensity = 1.2f; pl.color = new Color(1f, 0.82f, 0.55f); pl.shadows = LightShadows.None;
        }
    }
}
