using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

// Menu 6, the wood-side pieces (Thornwood first; simple art): giant trees with a deck of planks round the trunk and a stair
// winding up to it (the houses on the decks are built with deckLift: their floor is the deck), rope bridges deck to deck
// that sag in the middle, the fire-ring, the saw-pit, and the Old Stones round their sunken well.
public static partial class LuminarSceneBuilder
{
    static float deckLift;   // > 0 while building something up on a tree's deck

    static void BigTree(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        float g = GroundAt(terrain, c), D = Mathf.Max(2f, b.w), H = b.deckH > 0 ? b.deckH : 10f, R = b.deckR > 0 ? b.deckR : 6f;
        var t = new GameObject(b.name).transform; t.SetParent(parent, false); t.position = new Vector3(c.x, g, c.z);
        Material bark = Matte("Giant Bark", new Color(0.33f, 0.24f, 0.17f)), leaves = Matte("Giant Leaves", new Color(0.20f, 0.36f, 0.16f));
        float trunkH = H + 14f;
        Column(t, "Trunk", t.position + Vector3.down * 0.5f, D, trunkH, bark);
        Column(t, "Root Flare", t.position + Vector3.down * 0.5f, D * 1.6f, 2.4f, bark);
        var body = Solid("Trunk Body", t, t.position + Vector3.up * trunkH / 2, new Vector3(D * 0.8f, trunkH, D * 0.8f), Quaternion.identity, bark);
        Object.DestroyImmediate(body.GetComponent<Renderer>()); Object.DestroyImmediate(body.GetComponent<MeshFilter>());
        for (int k = 0; k < 6; k++)   // the crown: great limbs and clumps of leaves above the deck
        {
            Quaternion q = Quaternion.Euler(0, k * 60 + 15, 0);
            Vector3 lp = t.position + Vector3.up * (H + 7f + (k % 2) * 3f) + q * new Vector3(0, 0, R * 0.6f);
            var limb = Solid("Limb", t, (t.position + Vector3.up * (H + 4f) + lp) / 2, new Vector3(0.8f, 0.8f, R * 0.7f), Quaternion.LookRotation(lp - (t.position + Vector3.up * (H + 4f))), bark);
            Object.DestroyImmediate(limb.GetComponent<Collider>());
            var clump = Solid("Leaves", t, lp + Vector3.up * 1.5f, new Vector3(R * 0.9f, 4.5f, R * 0.9f), q, leaves);
            Object.DestroyImmediate(clump.GetComponent<Collider>());
        }
        var top = Solid("Crown", t, t.position + Vector3.up * (trunkH + 1f), new Vector3(R * 1.3f, 6f, R * 1.3f), Quaternion.Euler(0, 22, 0), leaves);
        Object.DestroyImmediate(top.GetComponent<Collider>());
        // the deck: a ring of planks in eight pieces, beams under it, a rail round the edge (gaps where bridges land are fine: low rail)
        for (int k = 0; k < 8; k++)
        {
            Quaternion q = Quaternion.Euler(0, k * 45, 0);
            float inner = D / 2 - 0.2f, wd = R - inner;
            Solid("Deck", t, t.position + Vector3.up * H + q * new Vector3(0, 0, inner + wd / 2), new Vector3(2f * R * Mathf.Tan(22.5f * Mathf.Deg2Rad) + 0.1f, 0.2f, wd), q, vPlank);
            var beam = Solid("Deck Beam", t, t.position + Vector3.up * (H - 0.4f) + q * new Vector3(0, 0, inner + wd / 2), new Vector3(0.3f, 0.5f, wd), q, vLogDark);
            Object.DestroyImmediate(beam.GetComponent<Collider>());
            var brace = Solid("Brace", t, t.position + Vector3.up * (H - 2.0f) + q * new Vector3(0, 0, inner + wd * 0.35f), new Vector3(0.24f, 0.24f, wd * 0.9f), q * Quaternion.Euler(-35, 0, 0), vLogDark);
            Object.DestroyImmediate(brace.GetComponent<Collider>());
            var rail = Solid("Deck Rail", t, t.position + Vector3.up * (H + 0.55f) + q * new Vector3(0, 0, R - 0.1f), new Vector3(2f * R * Mathf.Tan(22.5f * Mathf.Deg2Rad), 0.9f, 0.08f), q, vTimber);
            Object.DestroyImmediate(rail.GetComponent<Collider>());
            Lantern(new Frame { root = t, floor = g }, Vector3.up * (H + 1.2f) + q * new Vector3(0, 0, R - 0.2f), 6f);
        }
        // the stair winding up the trunk: one step every 0.3 m of rise, 0.9 m out from the bark
        float rS = D / 2 + 0.6f;
        int n = Mathf.CeilToInt(H / 0.3f);
        for (int k = 0; k < n; k++)
        {
            float a = 180f + k * 12f, y = (k + 1) * H / n;
            Quaternion q = Quaternion.Euler(0, a, 0);
            Solid("Tree Step", t, t.position + Vector3.up * (y - 0.1f) + q * new Vector3(0, 0, rS + 0.5f), new Vector3(1.2f, 0.2f, 1.2f), q, vPlank);
            if (k % 3 == 0)
            {
                var post = Solid("Step Post", t, t.position + Vector3.up * (y + 0.45f) + q * new Vector3(0, 0, rS + 1.05f), new Vector3(0.08f, 0.9f, 0.08f), q, vTimber);
                Object.DestroyImmediate(post.GetComponent<Collider>());
            }
        }
        var place = t.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = R + 4f;
    }

    // A rope bridge between two decks (h0 at its start, h1 at its end above the ground at the trees): planks that sag
    static void RopeBridge(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        Quaternion q = Quaternion.Euler(0, b.yaw, 0);
        Vector3 fwd = q * Vector3.forward;
        Vector3 a0 = c - fwd * b.d / 2, a1 = c + fwd * b.d / 2;
        // the decks stand on the ground at their trunks: measure from there
        float y0 = GroundAt(terrain, a0 - fwd * 3f) + b.h0, y1 = GroundAt(terrain, a1 + fwd * 3f) + b.h1;
        var t = new GameObject(b.name).transform; t.SetParent(parent, false);
        int n = Mathf.Max(4, Mathf.RoundToInt(b.d / 0.6f));
        float sag = Mathf.Min(1.4f, b.d * 0.05f);
        Vector3 Pt(float u) => Vector3.Lerp(new Vector3(a0.x, y0, a0.z), new Vector3(a1.x, y1, a1.z), u) + Vector3.down * sag * 4f * u * (1 - u);
        for (int k = 0; k < n; k++)
        {
            Vector3 p = Pt((k + 0.5f) / n), p0 = Pt((float)k / n), p1 = Pt((k + 1f) / n);
            Solid("Bridge Plank", t, p, new Vector3(b.w, 0.1f, (p1 - p0).magnitude * 0.92f), Quaternion.LookRotation(p1 - p0), vPlank);
        }
        for (int s = -1; s <= 1; s += 2)
            for (int k = 0; k < n; k++)
            {
                Vector3 p0 = Pt((float)k / n), p1 = Pt((k + 1f) / n), off = q * new Vector3(s * (b.w / 2 + 0.05f), 0, 0);
                var rope = Solid("Hand Rope", t, (p0 + p1) / 2 + off + Vector3.up * 1.0f, new Vector3(0.06f, 0.06f, (p1 - p0).magnitude), Quaternion.LookRotation(p1 - p0), hRope != null ? hRope : vStraw);
                Object.DestroyImmediate(rope.GetComponent<Collider>());
                if (k % 3 == 0)
                {
                    var hang = Solid("Hanger", t, p0 + off + Vector3.up * 0.5f, new Vector3(0.04f, 1.0f, 0.04f), Quaternion.identity, hRope != null ? hRope : vStraw);
                    Object.DestroyImmediate(hang.GetComponent<Collider>());
                }
                // a low side net so the knight can't step off
                var net = Solid("Side Net", t, (p0 + p1) / 2 + off + Vector3.up * 0.5f, new Vector3(0.04f, 1.0f, (p1 - p0).magnitude), Quaternion.LookRotation(p1 - p0), vStraw);
                Object.DestroyImmediate(net.GetComponent<Renderer>()); Object.DestroyImmediate(net.GetComponent<MeshFilter>());
            }
    }

    static void FireRing(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, -1, 0.0f);
        for (int k = 0; k < 12; k++)
        {
            Quaternion q = Quaternion.Euler(0, k * 30, 0);
            f.Put("Ring Stone", q * new Vector3(0, 0.2f, 1.2f), new Vector3(0.5f, 0.4f, 0.4f), tStoneDark, new Vector3(0, k * 30, 0), false);
        }
        f.Put("Embers", new Vector3(0, 0.12f, 0), new Vector3(1.4f, 0.12f, 1.4f), tGlow, default, false);
        for (int k = 0; k < 3; k++) f.Put("Fire Log", new Vector3(0, 0.3f, 0), new Vector3(0.22f, 0.22f, 1.4f), vLogDark, new Vector3(18, k * 60, 0), false);
        Lantern(f, new Vector3(0, 0.8f, 0), 9f);
        for (int k = 0; k < 4; k++)   // log benches round it
        {
            Quaternion q = Quaternion.Euler(0, k * 90 + 45, 0);
            f.Put("Log Bench", q * new Vector3(0, 0.25f, 3.0f), new Vector3(2.2f, 0.5f, 0.5f), vLog, new Vector3(0, k * 90 + 45, 0));
        }
    }

    static void SawPit(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, -1, 0.0f);
        f.Put("Pit", new Vector3(0, -0.6f, 0), new Vector3(b.w - 1f, 0.1f, b.d - 0.8f), vSoil, default, false);
        foreach (int s in new[] { -1, 1 })
            f.Put("Trestle", new Vector3(s * (b.w / 2 - 0.4f), 0.5f, 0), new Vector3(0.3f, 1.0f, b.d), vLogDark);
        f.Put("Log on the Pit", new Vector3(0, 1.25f, 0), new Vector3(b.w + 1f, 0.7f, 0.7f), vLog);
        f.Put("Pit Saw", new Vector3(0.4f, 0.8f, 0.4f), new Vector3(0.05f, 2.2f, 0.25f), vIron, new Vector3(0, 0, 4), false);
    }

    // The Old Stones: a ring of grey stones leaning in, older than the village, round a sunken well with a stair down
    static void OldStones(Transform parent, VBuilding b, Vector3 c, Terrain terrain, List<LuminarUsePoint> points)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, 4f, 4f, terrain, -1, 0.0f);
        float R = b.w / 2;
        Material grey = Matte("Old Stone", new Color(0.52f, 0.53f, 0.50f)), moss = Matte("Moss", new Color(0.30f, 0.42f, 0.20f));
        for (int k = 0; k < 11; k++)
        {
            Quaternion q = Quaternion.Euler(0, k * 360f / 11f, 0);
            float h = 3.2f + (k * 7 % 5) * 0.4f;
            Vector3 at = q * new Vector3(0, 0, R);
            float gy = GroundAt(terrain, f.World(at)) - f.floor;
            f.Put("Standing Stone", at + new Vector3(0, gy + h / 2 - 0.3f, 0), new Vector3(1.2f, h, 0.7f), grey, new Vector3(-8, k * 360f / 11f, (k % 3 - 1) * 4));
            f.Put("Moss", at + new Vector3(0, gy + 0.1f, 0), new Vector3(1.8f, 0.15f, 1.4f), moss, new Vector3(0, k * 33, 0), false);
        }
        for (int k = 0; k < 8; k++)   // the well's lip, sunk in the moss
        {
            Quaternion q = Quaternion.Euler(0, k * 45, 0);
            f.Put("Well Stone", q * new Vector3(0, 0.25f, 1.5f), new Vector3(1.2f, 0.5f, 0.4f), grey, new Vector3(0, k * 45, 0));
        }
        f.Put("Well Dark", new Vector3(0, -0.02f, 0), new Vector3(2.4f, 0.04f, 2.4f), tDark, default, false);
        for (int k = 0; k < 4; k++) f.Put("Well Stair", new Vector3(0.6f - k * 0.3f, -0.1f - k * 0.25f, -0.6f + k * 0.35f), new Vector3(0.9f, 0.2f, 0.5f), grey, new Vector3(0, 30, 0), false);
        var glow = new GameObject("Blue Light").AddComponent<Light>();
        glow.transform.SetParent(f.root, false); glow.transform.localPosition = new Vector3(0, -0.5f, 0);
        glow.type = LightType.Point; glow.range = 5f; glow.intensity = 1.2f; glow.color = new Color(0.45f, 0.6f, 1f); glow.shadows = LightShadows.None;
        var u = new GameObject("The Well").AddComponent<LuminarUsePoint>();
        u.transform.SetParent(f.root, false); u.transform.localPosition = new Vector3(0, 0, 2.6f);
        u.action = LuminarUsePoint.ActionKind.Talk; u.label = b.name; u.verb = "Look at"; u.speaker = b.name; u.reach = 2.6f;
        u.lines = b.lines != null && b.lines.Length > 0 ? b.lines : new[] { "A stair goes down the well into the dark.", "(The root-crypts are built next.)" };
        points.Add(u);
        var place = f.root.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = R + 6f;
    }
}

public static partial class LuminarSceneBuilder
{
    static float stiltFloor = float.NaN;   // set while building a house on stilts over the water

    // The knights' tomb on its isle: a long barrow of turf over stone, the door a slab with a sword cut in it, the watch-bell
    static void Barrow(Transform parent, VBuilding b, Vector3 c, Terrain terrain, List<LuminarUsePoint> points)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, -1, 0.0f);
        Material turf = Matte("Barrow Turf", new Color(0.26f, 0.36f, 0.20f));
        f.Put("Barrow", new Vector3(0, 1.2f, -0.8f), new Vector3(b.w, 2.6f, b.d), turf, new Vector3(0, 0, 0));
        var top = Dome(f.root, "Barrow Top", f.World(new Vector3(0, 2.4f, -0.8f)), b.w, 1.4f, turf);
        top.transform.localScale = new Vector3(b.w, 2.8f, b.d);
        f.Put("Door Stones", new Vector3(0, 1.3f, b.d / 2 - 0.6f), new Vector3(3.0f, 2.8f, 0.8f), tStoneDark);
        f.Put("Door Slab", new Vector3(0, 1.1f, b.d / 2 - 0.15f), new Vector3(1.6f, 2.2f, 0.2f), tStone);
        f.Put("Cut Sword", new Vector3(0, 1.2f, b.d / 2 - 0.04f), new Vector3(0.12f, 1.5f, 0.02f), tDark != null ? tDark : vGlass, default, false);
        f.Put("Cut Sword Guard", new Vector3(0, 1.7f, b.d / 2 - 0.04f), new Vector3(0.6f, 0.1f, 0.02f), tDark != null ? tDark : vGlass, default, false);
        foreach (int s in new[] { -1, 1 }) f.Put("Bell Frame", new Vector3(2.6f + s * 0.5f, 1.2f, b.d / 2 + 0.4f), new Vector3(0.14f, 2.4f, 0.14f), vLogDark);
        f.Put("Bell Beam", new Vector3(2.6f, 2.4f, b.d / 2 + 0.4f), new Vector3(1.2f, 0.12f, 0.12f), vLogDark, default, false);
        f.Put("Watch-Bell", new Vector3(2.6f, 2.05f, b.d / 2 + 0.4f), new Vector3(0.36f, 0.4f, 0.36f), Matte("Look Gold", new Color(0.85f, 0.68f, 0.30f)), default, false);
        var u = new GameObject("The Tomb Door").AddComponent<LuminarUsePoint>();
        u.transform.SetParent(f.root, false); u.transform.localPosition = new Vector3(0, 0, b.d / 2 + 1.4f);
        u.action = LuminarUsePoint.ActionKind.Talk; u.label = b.name; u.verb = "Look at"; u.speaker = b.name; u.reach = 2.6f;
        u.lines = b.lines != null && b.lines.Length > 0 ? b.lines : new[] { "A sealed tomb." };
        points.Add(u);
        var place = f.root.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 10f;
    }
}
