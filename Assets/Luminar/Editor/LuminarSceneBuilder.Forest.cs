using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

// Menu 6, the wood-side pieces (Thornwood first; simple art): giant trees with a deck of planks round the trunk and a stair
// winding up to it (the houses on the decks are built with deckLift: their floor is the deck), rope bridges deck to deck
// that sag in the middle, the fire-ring, the saw-pit, and the Old Stones round their sunken well.
public static partial class LuminarSceneBuilder
{
    static float deckTop = float.NaN;   // the top of that deck
    static float deckLift;   // > 0 while building something up on a tree's deck

    // does a rope bridge land on this tree's deck within the 45 degrees of rail centred on this bearing?
    static bool BridgeLandsAt(Vector3 trunk, float R, float bearing)
    {
        if (layNow == null || layNow.buildings == null) return false;
        foreach (var rb in layNow.buildings)
        {
            if (rb.kind != "ropebridge") continue;
            Vector3 mid = villageCentre + new Vector3(rb.x, 0, rb.z), along = Quaternion.Euler(0, rb.yaw, 0) * Vector3.forward;
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 end = mid + along * (s * rb.d / 2f); Vector3 d = end - trunk; d.y = 0;
                if (d.magnitude > R + 2.5f) continue;
                float a = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                if (Mathf.Abs(Mathf.DeltaAngle(a, bearing)) <= 30f) return true;
            }
        }
        return false;
    }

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
        // the stair comes up through a well in the deck, on the far side of the trunk from the house
        int n = Mathf.CeilToInt((H + 0.1f) / 0.27f); float lastStep = HouseBearing(b) + 180f + 52f, well = D / 2 + 1.9f;
        for (int k = 0; k < 24; k++)
        {
            float a = k * 15f, back = Mathf.Repeat(lastStep + 6f - a, 360f); Quaternion q = Quaternion.Euler(0, a, 0);
            if (back < 118f) Solid("Well Rail", t, t.position + Vector3.up * (H + 0.55f) + q * new Vector3(0, 0, well), new Vector3(2f * well * Mathf.Tan(7.5f * Mathf.Deg2Rad), 0.9f, 0.08f), q, vTimber);
            else { float inner = D / 2 - 0.2f; Solid("Deck", t, t.position + Vector3.up * H + q * new Vector3(0, 0, (inner + well) / 2), new Vector3(2f * well * Mathf.Tan(7.5f * Mathf.Deg2Rad) + 0.05f, 0.2f, well - inner + 0.1f), q, vPlank); }
        }
        // the deck: a ring of planks in eight pieces, beams under it, a rail round the edge (gaps where bridges land are fine: low rail)
        for (int k = 0; k < 8; k++)
        {
            Quaternion q = Quaternion.Euler(0, k * 45, 0);
            float inner = well, wd = R - inner;
            Solid("Deck", t, t.position + Vector3.up * H + q * new Vector3(0, 0, inner + wd / 2), new Vector3(2f * R * Mathf.Tan(22.5f * Mathf.Deg2Rad) + 0.1f, 0.2f, wd), q, vPlank);
            var beam = Solid("Deck Beam", t, t.position + Vector3.up * (H - 0.4f) + q * new Vector3(0, 0, inner + wd / 2), new Vector3(0.3f, 0.5f, wd), q, vLogDark);
            Object.DestroyImmediate(beam.GetComponent<Collider>());
            var brace = Solid("Brace", t, t.position + Vector3.up * (H - 2.0f) + q * new Vector3(0, 0, inner + wd * 0.35f), new Vector3(0.24f, 0.24f, wd * 0.9f), q * Quaternion.Euler(-35, 0, 0), vLogDark);
            Object.DestroyImmediate(brace.GetComponent<Collider>());
            for (int j = -2; j <= 2; j++)   // the rail, in fifths: open where a bridge comes in or a house stands; solid elsewhere, so no one walks off the deck
            {
                float wide = 2f * R * Mathf.Tan(22.5f * Mathf.Deg2Rad) / 5f; Vector3 at = t.position + q * new Vector3(j * wide, 0, R - 0.1f);
                if (!BridgeLandsAt(t.position, R, Mathf.Atan2(at.x - t.position.x, at.z - t.position.z) * Mathf.Rad2Deg) && !HouseOver(b, at, 0.5f)) Solid("Deck Rail", t, at + Vector3.up * (H + 0.55f), new Vector3(wide, 0.9f, 0.08f), q, vTimber);
            }
            Lantern(new Frame { root = t, floor = g }, Vector3.up * (H + 1.2f) + q * new Vector3(0, 0, R - 0.2f), 6f);
        }
        // the stair winding up the trunk: one step every 0.27 m of rise, 0.9 m out from the bark
        float rS = D / 2 + 0.6f;
        for (int k = 0; k < n; k++)
        {
            float a = lastStep - (n - 1 - k) * 12f, y = (k + 1) * (H + 0.1f) / n;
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
        // from the top of the one tree's deck to the top of the other's
        VBuilding from = TreeNear(a0, 20f), to = TreeNear(a1, 20f); float y0 = from != null ? DeckTop(from, terrain) - 0.06f : GroundAt(terrain, a0 - fwd * 3f) + b.h0, y1 = to != null ? DeckTop(to, terrain) - 0.06f : GroundAt(terrain, a1 + fwd * 3f) + b.h1;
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

    // The Old Stones (Zak's Skyrim reference, Morthal's barrow): a drum of old stone sunk in the forest floor, a carved band
    // round its outer face, a round court three metres down inside it open to the sky, a stair curving down its inner wall,
    // dark niches round the court, and in the west wall the woodsmen's door into the root-crypts. The standing stones of the
    // ring stand round it in the clearing; the blue light Benji sees at night glows up out of the court.
    static void OldStones(Transform parent, VBuilding b, Vector3 c, Terrain terrain, List<LuminarUsePoint> points)
    {
        var t = new GameObject(b.name).transform; t.SetParent(parent, false);
        float g0 = 0f;   // the forest floor round the drum (the court itself is dug out of it)
        for (int k = 0; k < 4; k++) g0 += GroundAt(terrain, c + Quaternion.Euler(0, k * 90f + 45f, 0) * Vector3.forward * 10f) / 4f;
        t.SetPositionAndRotation(new Vector3(c.x, g0, c.z), Quaternion.Euler(0, b.yaw, 0));
        var f = new Frame { root = t, floor = g0, wallLayer = EnsureLayer(WallLayerName) };
        Material grey = Matte("Old Stone", new Color(0.52f, 0.53f, 0.50f)), carved = Matte("Old Stone Carved", new Color(0.40f, 0.41f, 0.39f)),
                 moss = Matte("Moss", new Color(0.30f, 0.42f, 0.20f)), paving = Matte("Old Stone Paving", new Color(0.44f, 0.44f, 0.41f)), root = Matte("Root", new Color(0.29f, 0.21f, 0.13f));
        const float Ro = 8f, Ri = 6f, Rim = 0.6f, Court = -3f, Rs = 12.5f;
        const int Seg = 28;
        // the court floor, three metres down, and the drum round it (its rim walkable, a carved band round its outer face)
        f.Put("Court Paving", new Vector3(0, Court - 0.25f, 0), new Vector3(Ri * 2f + 1f, 0.5f, Ri * 2f + 1f), paving, default, true);
        float aw = 360f / Seg;
        for (int i = 0; i < Seg; i++)
        {
            float a = (i + 0.5f) * aw; Quaternion q = Quaternion.Euler(0, a, 0);
            float wOut = 2f * Mathf.PI * Ro / Seg + 0.1f;
            f.Put("Drum", q * new Vector3(0, (Court - 0.6f + Rim) / 2f, (Ro + Ri) / 2f), new Vector3(wOut, Rim - Court + 0.6f, Ro - Ri), grey, new Vector3(0, a, 0), true, true);
            f.Put("Carved Band", q * new Vector3(0, 0.25f, Ro + 0.02f), new Vector3(wOut, 0.32f, 0.08f), carved, new Vector3(0, a, 0), false);
            if (i % 2 == 0) f.Put("Carved Knot", q * new Vector3(0, 0.25f, Ro + 0.06f), new Vector3(0.4f, 0.4f, 0.06f), grey, new Vector3(0, a, 45), false);
            f.Put("Rim Cap", q * new Vector3(0, Rim + 0.05f, (Ro + Ri) / 2f), new Vector3(wOut + 0.05f, 0.1f, Ro - Ri + 0.2f), carved, new Vector3(0, a, 0), false);
            if (i % 3 == 1) f.Put("Moss on the Rim", q * new Vector3(0.3f, Rim + 0.11f, Ro - 0.6f), new Vector3(1.2f, 0.05f, 0.9f), moss, new Vector3(0, a + 20, 0), false);
            // the niches round the court: dark arches in the inner wall (none where the stair runs, nor at the door)
            bool stairSide = a > 20f && a < 110f, door = Mathf.Abs(Mathf.DeltaAngle(a, 180f)) < aw;
            if (!stairSide && !door && i % 2 == 0)
            {
                f.Put("Niche", q * new Vector3(0, Court + 1.2f, Ri - 0.02f), new Vector3(0.9f, 1.6f, 0.06f), tDark, new Vector3(0, a, 0), false);
                f.Put("Niche Arch", q * new Vector3(0, Court + 2.05f, Ri - 0.05f), new Vector3(1.2f, 0.18f, 0.1f), carved, new Vector3(0, a, 0), false);
            }
        }
        // two steps up onto the rim from the path (east, the way in from the village)
        for (int k = 0; k < 2; k++) f.Put("Rim Step", new Vector3(0, (k + 1) * 0.2f - 0.25f, Ro + 0.9f - k * 0.6f), new Vector3(2.6f, 0.5f, 0.6f), grey);
        // the stair down: curving along the inside of the wall, from the rim to the court floor
        int steps = Mathf.CeilToInt((Rim - Court) / 0.22f); float rise = (Rim - Court) / steps, rs = Ri - 0.65f;
        float a0 = 15f, da = Mathf.Rad2Deg * 0.42f / rs;
        for (int k = 0; k < steps; k++)
        {
            float a = a0 + k * da, top = Rim - (k + 1) * rise; Quaternion q = Quaternion.Euler(0, a, 0);
            f.Put("Court Stair", q * new Vector3(0, (top + Court - 0.3f) / 2f, rs), new Vector3(0.5f, top - Court + 0.3f, 1.3f), grey, new Vector3(0, a, 0));
        }
        // the woodsmen's door, west, in the court's inner wall: jambs, lintel, the dark door with roots over its frame
        Vector3 dc = new Vector3(0, Court, -(Ri - 0.1f));
        foreach (int s in new[] { -1, 1 }) f.Put("Door Jamb", dc + new Vector3(s * 1.0f, 1.3f, 0.15f), new Vector3(0.45f, 2.6f, 0.5f), carved);
        f.Put("Door Lintel", dc + new Vector3(0, 2.75f, 0.15f), new Vector3(2.6f, 0.5f, 0.55f), carved);
        f.Put("Woodsmen's Door", dc + new Vector3(0, 1.2f, 0.02f), new Vector3(1.6f, 2.4f, 0.12f), tDark, default, false);
        foreach (float y in new[] { 0.6f, 1.8f }) f.Put("Door Band", dc + new Vector3(0, y, 0.1f), new Vector3(1.62f, 0.1f, 0.04f), vIron, default, false);
        for (int k = 0; k < 5; k++)
            f.Put("Root over the Door", dc + new Vector3(-1.2f + k * 0.6f, 2.4f + (k % 2) * 0.3f, 0.35f), new Vector3(0.16f, 1.6f, 0.16f), root, new Vector3(0, 0, 30f * (k - 2)), false);
        var arrive = new GameObject("Old Stones Court"); arrive.transform.SetParent(t, false);
        arrive.transform.localPosition = dc + new Vector3(0, 0.05f, 2.2f); arrive.transform.localRotation = Quaternion.Euler(0, 0, 0);
        var u = new GameObject("The Woodsmen's Door").AddComponent<LuminarUsePoint>();
        u.transform.SetParent(t, false); u.transform.localPosition = dc + new Vector3(0, 0, 1.3f);
        u.action = LuminarUsePoint.ActionKind.Enter; u.label = "the woodsmen's door (down into the root-crypts)"; u.scene = RootCryptsScene; u.arriveAt = "Crypt Stair Foot"; u.reach = 2.2f;
        points.Add(u);
        var look = new GameObject("The Old Stones (read)").AddComponent<LuminarUsePoint>();
        look.transform.SetParent(t, false); look.transform.localPosition = new Vector3(0, 0, Ro + 2.6f);
        look.action = LuminarUsePoint.ActionKind.Talk; look.label = b.name; look.verb = "Look at"; look.speaker = b.name; look.reach = 2.4f;
        look.lines = b.lines; points.Add(look);
        // the standing stones of the ring, round the drum in the clearing
        for (int k = 0; k < 11; k++)
        {
            Quaternion q = Quaternion.Euler(0, k * 360f / 11f + 16.4f, 0);   // a gap in the ring where the path comes in
            float h = 3.2f + (k * 7 % 5) * 0.4f;
            Vector3 at = q * new Vector3(0, 0, Rs);
            float gy = GroundAt(terrain, f.World(at)) - f.floor;
            f.Put("Standing Stone", at + new Vector3(0, gy + h / 2 - 0.3f, 0), new Vector3(1.2f, h, 0.7f), grey, new Vector3(-8, k * 360f / 11f, (k % 3 - 1) * 4));
            f.Put("Moss", at + new Vector3(0, gy + 0.1f, 0), new Vector3(1.8f, 0.15f, 1.4f), moss, new Vector3(0, k * 33, 0), false);
        }
        var glow = new GameObject("Blue Light").AddComponent<Light>();
        glow.transform.SetParent(t, false); glow.transform.localPosition = new Vector3(0, Court + 1.2f, -2f);
        glow.type = LightType.Point; glow.range = 9f; glow.intensity = 1.4f; glow.color = new Color(0.45f, 0.6f, 1f); glow.shadows = LightShadows.None;
        var place = t.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = Rs + 4f;
    }
}

public static partial class LuminarSceneBuilder
{
    static float stiltFloor = float.NaN;   // set while building a house on stilts over the water

    // The knights' tomb on its isle: a long barrow of turf over stone, the door a slab with a sword cut in it, the watch-bell
    // on its frame beside it. "They say it opens to a bell": ring the Tide Bell (Caleb's) at the frame and the slab grinds
    // aside on the barrow stair, down into the Barrow of the Fallen Knights (chapter 9's dungeon, menu 25).
    static void Barrow(Transform parent, VBuilding b, Vector3 c, Terrain terrain, List<LuminarUsePoint> points)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, -1, 0.0f);
        Material turf = Matte("Barrow Turf", new Color(0.26f, 0.36f, 0.20f));
        f.Put("Barrow", new Vector3(0, 1.2f, -0.8f), new Vector3(b.w, 2.6f, b.d), turf, new Vector3(0, 0, 0));
        var top = Dome(f.root, "Barrow Top", f.World(new Vector3(0, 2.4f, -0.8f)), b.w, 1.4f, turf);
        top.transform.localScale = new Vector3(b.w, 2.8f, b.d);
        f.Put("Door Stones", new Vector3(0, 1.3f, b.d / 2 - 0.6f), new Vector3(3.0f, 2.8f, 0.8f), tStoneDark);
        f.Put("Doorway (dark)", new Vector3(0, 1.1f, b.d / 2 - 0.2f), new Vector3(1.5f, 2.1f, 0.1f), vGlass != null ? Matte("Barrow Doorway Dark", new Color(0.03f, 0.03f, 0.03f)) : tStoneDark, default, false);
        var sealedDoor = new GameObject("The Door Slab (until the bell)"); sealedDoor.transform.SetParent(f.root, false);
        foreach (var go in new[] {
            f.Put("Door Slab", new Vector3(0, 1.1f, b.d / 2 - 0.15f), new Vector3(1.6f, 2.2f, 0.2f), tStone),
            f.Put("Cut Sword", new Vector3(0, 1.2f, b.d / 2 - 0.04f), new Vector3(0.12f, 1.5f, 0.02f), tDark != null ? tDark : vGlass, default, false),
            f.Put("Cut Sword Guard", new Vector3(0, 1.7f, b.d / 2 - 0.04f), new Vector3(0.6f, 0.1f, 0.02f), tDark != null ? tDark : vGlass, default, false) })
            go.transform.SetParent(sealedDoor.transform, true);
        var openSlab = f.Put("Door Slab (rolled aside)", new Vector3(1.4f, 1.1f, b.d / 2 + 0.1f), new Vector3(1.6f, 2.2f, 0.2f), tStone, new Vector3(0, -12, 0));
        foreach (int s in new[] { -1, 1 }) f.Put("Bell Frame", new Vector3(2.6f + s * 0.5f, 1.2f, b.d / 2 + 0.4f), new Vector3(0.14f, 2.4f, 0.14f), vLogDark);
        f.Put("Bell Beam", new Vector3(2.6f, 2.4f, b.d / 2 + 0.4f), new Vector3(1.2f, 0.12f, 0.12f), vLogDark, default, false);
        f.Put("Watch-Bell", new Vector3(2.6f, 2.05f, b.d / 2 + 0.4f), new Vector3(0.36f, 0.4f, 0.36f), Matte("Look Gold", new Color(0.85f, 0.68f, 0.30f)), default, false);
        var sealedLook = new GameObject("The Tomb Door").AddComponent<LuminarUsePoint>();
        sealedLook.transform.SetParent(sealedDoor.transform, false); sealedLook.transform.position = f.World(new Vector3(0, 0, b.d / 2 + 1.4f));
        sealedLook.action = LuminarUsePoint.ActionKind.Talk; sealedLook.label = b.name; sealedLook.verb = "Look at"; sealedLook.speaker = b.name; sealedLook.reach = 2.6f;
        sealedLook.lines = b.lines != null && b.lines.Length > 0 ? b.lines : new[] { "A sealed tomb." };
        points.Add(sealedLook);
        // the way in, once the bell is rung
        var wayIn = new GameObject("The Barrow Stair (open)"); wayIn.transform.SetParent(f.root, false);
        openSlab.transform.SetParent(wayIn.transform, true);
        var enter = new GameObject("Down the Barrow Stair").AddComponent<LuminarUsePoint>();
        enter.transform.SetParent(wayIn.transform, false); enter.transform.position = f.World(new Vector3(0, 0, b.d / 2 + 1.0f));
        enter.action = LuminarUsePoint.ActionKind.Enter; enter.label = "the barrow stair (down to the knights)"; enter.reach = 2.4f;
        enter.scene = ShadowBarrowScene; enter.arriveAt = "Barrow Stair Foot";
        enter.lines = new[] { "Behind the slab a stair goes down into the barrow, cold stone, black and polished. Somewhere below, water drips.", "The knights of Shadowmere are down there, rank on rank of them. And under the mere, the way to the chapel." };
        points.Add(enter);
        var gateGo = new GameObject("The Watch-Bell (ring the Tide Bell here)"); gateGo.transform.SetParent(f.root, false);
        gateGo.transform.position = f.World(new Vector3(2.6f, 0, b.d / 2 + 1.6f));
        var tg = gateGo.AddComponent<LuminarToolGate>();
        tg.dungeon = "cata8"; tg.id = "barrow-door"; tg.tool = "bell"; tg.title = "The knights' watch-bell";
        tg.blockers = new[] { sealedDoor }; tg.reveal = new[] { wayIn };
        tg.hint = new[] { "A little bronze bell on a frame beside the tomb door, green with age. You strike it: it gives a dead, flat note, and the slab does not stir.",
                          "“They say it opens to a bell,” Asa said. Not to this one, it seems. A bell that turns the tide, maybe." };
        tg.opened = new[] { "You ring the Tide Bell beside the old watch-bell. The two notes meet over the water, and the watch-bell answers by itself: one stroke, clear.",
                            "Under your feet something heavy turns, and the door slab grinds aside on the barrow stair." };
        var gp = gateGo.AddComponent<LuminarUsePoint>(); gp.action = LuminarUsePoint.ActionKind.Gate; gp.label = "the knights' watch-bell"; gp.gate = tg; gp.reach = 2.2f;
        points.Add(gp);
        var outside = new GameObject("The Knights' Tomb (outside)"); outside.transform.SetParent(f.root, false);
        outside.transform.localPosition = new Vector3(0, 0.1f, b.d / 2 + 2.6f); outside.transform.localRotation = Quaternion.identity;
        var place = f.root.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 10f;
    }
}
