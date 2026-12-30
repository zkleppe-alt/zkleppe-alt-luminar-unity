using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

// Menu 6, the sea-side pieces (Saltmere first; simple art, the right size and place): the quay and breakwaters (the
// terrain generator has already raised their ground to the quay's height), the lighthouse, ships and boats, the treadwheel
// crane, the covered fish market, drying racks, the boatyard slip, the long pier, the Strand's boardwalk, and the Gull Head.
// The sea's surface is the layout's "sea" (metres below the village); everything in the water stands on it.
public static partial class LuminarSceneBuilder
{
    static Material hTar, hBeach, hSail, hRock, hRockDark, hHull, hFish, hRope;
    const string SeaCavesScene = "SaltmereSeaCaves";   // menu 12 builds it; until then the sea-stair only says where it goes
    static float SeaY => villageCentre.y + (layNow != null ? layNow.sea : -1f);

    static void HarbourMaterials()
    {
        hTar = Matte("Harbour Tar", new Color(0.13f, 0.12f, 0.11f));
        hBeach = Matte("Harbour Beach Planks", new Color(0.62f, 0.74f, 0.78f));
        hSail = Matte("Harbour Sail", new Color(0.91f, 0.86f, 0.75f));
        hRock = Matte("Harbour Rock", new Color(0.30f, 0.30f, 0.31f));
        hRockDark = Matte("Harbour Rock Dark", new Color(0.18f, 0.18f, 0.19f));
        hHull = Matte("Harbour Hull", new Color(0.36f, 0.24f, 0.15f));
        hFish = Matte("Harbour Fish", new Color(0.72f, 0.75f, 0.78f));
        hRope = Matte("Harbour Rope", new Color(0.72f, 0.63f, 0.44f));
    }

    // a frame at the sea's surface (for things in the water), turned to the building's yaw
    static Frame SeaFrame(Transform parent, VBuilding b, Vector3 c)
    {
        var t = new GameObject(b.name).transform;
        t.SetParent(parent, false);
        t.SetPositionAndRotation(new Vector3(c.x, SeaY, c.z), Quaternion.Euler(0, b.yaw, 0));
        return new Frame { root = t, floor = SeaY };
    }

    static void Quay(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        Frame f = SeaFrame(parent, b, c);
        float top = GroundAt(terrain, c) - SeaY, side = b.side == 0 ? -1 : b.side;
        float x = side * (b.w / 2);
        f.Put("Quay Wall", new Vector3(x, (top - 4f) / 2, 0), new Vector3(1.6f, top + 4f, b.d), tStone, default, true, true);
        f.Put("Quay Kerb", new Vector3(x, top + 0.15f, 0), new Vector3(1.8f, 0.3f, b.d + 0.2f), tStoneDark);
        f.Put("Quay Paving", new Vector3(0, top + 0.02f, 0), new Vector3(b.w, 0.1f, b.d), vPaving);
        for (float z = -b.d / 2 + 3f; z < b.d / 2; z += 8f)
        {
            Column(f.root, "Bollard", f.World(new Vector3(x - side * 0.4f, top + 0.3f, z)), 0.4f, 0.6f, vIron);
            f.Put("Mooring Ring", new Vector3(x + side * 0.82f, top - 0.6f, z + 4f), new Vector3(0.05f, 0.4f, 0.4f), vIron, default, false);
        }
        for (int k = 0; k < (int)(top / 0.3f); k++)   // the water steps, down the quay's face to your boat
            f.Put("Water Step", new Vector3(x + side * (1.3f + k * 0.35f), top - 0.15f - k * 0.3f, b.d * 0.15f), new Vector3(0.36f, 0.3f, 2.0f), tStoneDark);
    }

    const float MoleTop = 1.8f;   // over the sea, level with the quays (taken from the seabed under its middle, it lay awash at Saltmere and drowned at Stormgate)
    static bool PlankLandsAt(Vector3 at, float within)
    {
        if (layNow?.buildings != null) foreach (var s in layNow.buildings)
            if (s.kind == "ship" && s.gang != null && s.gang.Length == 3) { Vector3 l = Quaternion.Euler(0, -s.yaw, 0) * (at - Centre(s.x, s.z)); if (Mathf.Abs(l.z) < within && l.x * s.gang[0] > 0f && Mathf.Abs(l.x) < s.w / 2 + s.gang[1] + 2.5f) return true; }
        return false;
    }

    static void Breakwater(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        Frame f = SeaFrame(parent, b, c);
        float top = MoleTop;
        f.Put("Breakwater Body", new Vector3(0, (top - 9f) / 2, 0), new Vector3(b.w, top + 9f, b.d), tStone, default, true, true);
        f.Put("Breakwater Top", new Vector3(0, top + 0.03f, 0), new Vector3(b.w - 0.6f, 0.1f, b.d), vPaving);
        foreach (int e in new[] { -1, 1 })   // run on to the quay, where its end stops a little short of one
        {
            Vector3 end = f.World(new Vector3(0, 0, e * b.d / 2)), to = Vector3.zero; float near = 14f; foreach (var q in layNow.buildings) if (q.kind == "quay")
            { Quaternion turn = Quaternion.Euler(0, q.yaw, 0); Vector3 l = Quaternion.Inverse(turn) * (end - Centre(q.x, q.z)); l = new Vector3(Mathf.Clamp(l.x, 1.6f - q.w / 2, q.w / 2 - 1.6f), 0f, Mathf.Clamp(l.z, 2f - q.d / 2, q.d / 2 - 2f)); Vector3 at = Centre(q.x, q.z) + turn * l; at.y = end.y; if ((at - end).magnitude < near) { near = (at - end).magnitude; to = at; } }
            if (near >= 14f || near < 1f) continue; Vector3 way = (to - end) / near, from = end - way * 2.5f; float len = near + 2.5f; Quaternion turned = Quaternion.LookRotation(way); Vector3 mid = from + way * (len / 2f);
            Solid("Mole Landing", f.root, new Vector3(mid.x, SeaY + (top - 9f) / 2 + 0.03f, mid.z), new Vector3(4.4f, top + 9f, len), turned, tStone); Solid("Mole Landing Paving", f.root, new Vector3(mid.x, SeaY + top + 0.05f, mid.z), new Vector3(4.2f, 0.1f, len), turned, vPaving);
        }
        int bits = Mathf.Max(1, Mathf.RoundToInt(b.d / 1.6f)); float bit = b.d / bits; for (int k = 0; k < bits; k++)   // the parapet, open where a ship's gangplank comes in
        {
            Vector3 at = new Vector3(-b.w / 2 + 0.4f, top + 0.6f, -b.d / 2 + (k + 0.5f) * bit); if (!PlankLandsAt(f.World(at), bit / 2 + 0.75f)) f.Put("Parapet", at, new Vector3(0.8f, 1.2f, bit), tStone);
        }
        for (float z = -b.d / 2 + 2f; z < b.d / 2; z += 3.2f)   // tumbled blocks along the sea side
            f.Put("Armour Stone", new Vector3(-b.w / 2 - 1.0f, 0.2f, z), new Vector3(2.0f, 1.8f, 2.2f), hRock, new Vector3(12, z * 17 % 40, 8), false);
    }

    // The lighthouse (browser V373): a hollow tower in white and red you can go into. A door off the breakwater, a stair
    // winding up the inside wall two and a half turns to the lamp floor, the lamp in its glass lantern, a railed gallery
    // round the top. Dark since the autumn storms: the keeper's errand (oil, a wick, a flint) lights it (sm:lh:lit).
    static void Lighthouse(Transform parent, VBuilding b, Vector3 c, Terrain terrain, List<LuminarUsePoint> points)
    {
        float g = GroundAt(terrain, c);
        foreach (var m in layNow.buildings) if (m.kind == "breakwater") { Vector3 l = Quaternion.Euler(0, -m.yaw, 0) * (c - Centre(m.x, m.z)); if (Mathf.Abs(l.x) < m.w / 2 + 3f && Mathf.Abs(l.z) < m.d / 2 + 4f) g = Mathf.Max(g, SeaY + MoleTop + 0.06f); }   // level with the mole it stands on
        var t = new GameObject(b.name).transform; t.SetParent(parent, false); t.SetPositionAndRotation(new Vector3(c.x, g, c.z), Quaternion.Euler(0, b.yaw, 0));
        var f = new Frame { root = t, floor = g, wallLayer = EnsureLayer(WallLayerName) };
        const float H = 13.5f, R = 2.75f, T = 0.35f, Rin = R - T;   // the lamp floor's height; the wall's outer radius and thickness
        const int Seg = 24;
        f.Put("Lighthouse Floor", new Vector3(0, -0.1f, 0), new Vector3(R * 2f, 0.3f, R * 2f), tStoneDark);
        f.Put("Door Sill", new Vector3(0, -0.1f, R + 0.3f), new Vector3(1.8f, 0.3f, 0.8f), tStoneDark);
        // the wall: a ring of slabs, the door gap facing +z (back along the breakwater); a red band every few metres
        for (int i = 0; i < Seg; i++)
        {
            float a = (i + 0.5f) * 360f / Seg; bool door = Mathf.Abs(Mathf.DeltaAngle(a, 0f)) < 360f / Seg;
            Vector3 dir = Quaternion.Euler(0, a, 0) * Vector3.forward; float wSeg = 2f * Mathf.PI * R / Seg + 0.08f;
            float y0 = door ? 2.5f : 0f;
            f.Put("Tower Wall", dir * (R - T / 2) + Vector3.up * (y0 + (H - y0) / 2), new Vector3(wSeg, H - y0, T), vPlaster, new Vector3(0, a, 0), true, true);
            for (int k = 1; k <= 3; k++)
                if (!(door && k * 3.6f < 2.6f)) f.Put("Red Band", dir * (R + 0.01f) + Vector3.up * (k * 3.6f), new Vector3(wSeg, 1.1f, 0.06f), vAwningA, new Vector3(0, a, 0), false);
            if (i % 6 == 3) f.Put("Slit Window", dir * (R + 0.02f) + Vector3.up * (2.5f + i * 0.4f), new Vector3(0.3f, 0.9f, 0.05f), vGlass, new Vector3(0, a, 0), false);
        }
        f.Put("Lighthouse Door (open)", new Vector3(-0.55f, 1.25f, R + 0.05f), new Vector3(0.08f, 2.4f, 1.1f), vDoor, new Vector3(0, 70, 0), false);
        f.Put("Door Lintel", new Vector3(0, 2.6f, R - T / 2), new Vector3(1.6f, 0.25f, T + 0.05f), tStoneDark);
        // the stair: 0.25 m risers round the inside wall, from beside the door, two and a half turns to the lamp floor
        int steps = Mathf.RoundToInt(H / 0.25f); float turn = 2.5f * 360f / steps, a0 = 40f;
        Column(t, "Stair Newel", t.position, 0.7f, H, tStoneDark);
        for (int k = 0; k < steps; k++)
        {
            float a = a0 + k * turn, top = (k + 1) * (H / steps);
            Vector3 dir = Quaternion.Euler(0, b.yaw + a, 0) * Vector3.forward;
            Solid("Stair Step", t, t.position + dir * ((Rin + 0.35f) / 2f) + Vector3.up * (top - 0.12f), new Vector3(0.62f, 0.24f, Rin - 0.35f), Quaternion.Euler(0, b.yaw + a, 0), tStone);
        }
        // the lamp floor: wedges over the whole tower and the gallery out to the rail, open over the last steps (the hatch)
        float aTop = a0 + (steps - 1) * turn;
        for (int i = 0; i < 36; i++)
        {
            float a = (i + 0.5f) * 10f;
            float back = Mathf.DeltaAngle(a, aTop);   // the hatch: the last 150 degrees of stair (2.25 m of rise) under the floor, for headroom
            bool hatch = back > -5f && back < 150f;
            Vector3 dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
            if (hatch) f.Put("Gallery Floor", dir * ((R + 1.2f + Rin) / 2f) + Vector3.up * (H - 0.1f), new Vector3(2f * Mathf.PI * (R + 1.2f) / 36f + 0.1f, 0.2f, R + 1.2f - Rin), tStoneDark, new Vector3(0, a, 0));
            else f.Put("Lamp Floor", dir * ((R + 1.2f) / 2f) + Vector3.up * (H - 0.1f), new Vector3(2f * Mathf.PI * (R + 1.2f) / 36f + 0.1f, 0.2f, R + 1.2f), tStoneDark, new Vector3(0, a, 0));
            f.Put("Gallery Rail", dir * (R + 1.15f) + Vector3.up * (H + 0.55f), new Vector3(2f * Mathf.PI * (R + 1.2f) / 36f + 0.05f, 1.1f, 0.08f), vIron, new Vector3(0, a, 0));
        }
        // the lantern: the lamp on its plinth inside a ring of glass (no walls to walk into but the plinth), the cap over it
        f.Put("Lamp Plinth", new Vector3(0, H + 0.45f, 0), new Vector3(1.0f, 0.9f, 1.0f), tStoneDark);
        for (int i = 0; i < 8; i++)
        {
            float a = i * 45f; Vector3 dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
            f.Put("Lantern Glass", dir * 1.9f + Vector3.up * (H + 1.5f), new Vector3(1.55f, 2.6f, 0.04f), vGlass, new Vector3(0, a, 0), false);
            f.Put("Lantern Mullion", Quaternion.Euler(0, a + 22.5f, 0) * Vector3.forward * 2.0f + Vector3.up * (H + 1.5f), new Vector3(0.08f, 2.6f, 0.08f), vIron, default, false);
        }
        Cone(t, "Lamp Roof", t.position + Vector3.up * (H + 2.8f), 4.6f, 2.2f, vIron, 12);
        Column(t, "Lamp", t.position + Vector3.up * (H + 0.9f), 0.7f, 0.9f, vGlass);
        var lit = new GameObject("The Light (once lit)").transform; lit.SetParent(t, false);
        lit.gameObject.AddComponent<LuminarFlagShow>().flag = "sm:lh:lit";
        var flame = new GameObject("Lit"); flame.transform.SetParent(lit, false);
        Column(flame.transform, "Lamp Flame", t.position + Vector3.up * (H + 0.95f), 0.75f, 0.95f, vLampLit);
        var lamp = new GameObject("Lighthouse Lamp").AddComponent<Light>();
        lamp.transform.SetParent(flame.transform, false); lamp.transform.position = t.position + Vector3.up * (H + 1.4f);
        lamp.type = LightType.Point; lamp.range = 60f; lamp.intensity = 4f; lamp.color = new Color(1f, 0.85f, 0.55f); lamp.shadows = LightShadows.None;
        var inner = new GameObject("Lighthouse Inside Light").AddComponent<Light>();
        inner.transform.SetParent(t, false); inner.transform.localPosition = Vector3.up * (H * 0.5f);
        inner.type = LightType.Point; inner.range = 9f; inner.intensity = 0.9f; inner.color = new Color(1f, 0.9f, 0.75f); inner.shadows = LightShadows.None;
        // the lamp, lit with the keeper's oil, wick and flint
        var lightGo = new GameObject("Light the Lamp"); lightGo.transform.SetParent(t, false);
        lightGo.transform.position = t.position + Quaternion.Euler(0, b.yaw + aTop + 150f, 0) * Vector3.forward * 1.25f + Vector3.up * H;
        var lp = lightGo.AddComponent<LuminarUsePoint>(); lp.action = LuminarUsePoint.ActionKind.Talk; lp.verb = "Look at"; lp.label = "the great lamp"; lp.speaker = "The great lamp"; lp.reach = 1.8f;
        lp.lines = new[] { "The great lamp of Saltmere, behind its glass. It burns, and far out on the water the ships steer by it." };
        var ft = lightGo.AddComponent<LuminarFlagTalk>(); ft.place = "Saltmere"; lp.flagTalk = ft;
        ft.stages = new[] {
            new LuminarTalkStage { need = new[] { "!sm:lh:lit", "sm:lh:oil", "sm:lh:wick", "sm:lh:flint" }, set = "sm:lh:lit", gold = 60,
                toast = "The Saltmere light burns again.  +60 gold from the harbour",
                journal = "I lit the Saltmere lighthouse again. The keeper says the ships from the far lands will come in now.",
                lines = new[] { "You fill the lamp, trim the new wick, and strike the flint. The wick takes the spark, the oil catches, and the great lamp blooms behind its glass.",
                                "Far out on the water, a sail turns toward the light.",
                                "“Ye are the light of the world. A city that is set on an hill cannot be hid.” (Matthew 5:14)" } },
            new LuminarTalkStage { need = new[] { "!sm:lh:lit" }, lines = new[] { "The lamp is cold, the glass grey with salt. You'll need oil, a wick and a flint: the keeper below will tell you where." } } };
        points.Add(lp);
        var look = new GameObject("Look Out"); look.transform.SetParent(t, false);
        look.transform.position = t.position + Quaternion.Euler(0, b.yaw + 180f, 0) * Vector3.forward * (R + 0.6f) + Vector3.up * H;
        var lo = look.AddComponent<LuminarUsePoint>(); lo.action = LuminarUsePoint.ActionKind.Talk; lo.verb = "Look out from"; lo.label = "the gallery"; lo.speaker = "The Saltmere light"; lo.reach = 1.6f;
        lo.lines = new[] { "The whole coast at your feet: the harbour and its fleet, the long pier and the ships from far countries, the sea running out to meet the sky." };
        points.Add(lo);
        var place = t.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 10f;
    }

    // A hull: a box amidships, the bow drawn in to a point, a raised stern; masts and sails by rig
    static void Ship(Transform parent, VBuilding b, Vector3 c)
    {
        if (b.kind == "boat" && b.yours) { RowingBoat(parent, b, c); return; }
        if (!string.IsNullOrEmpty(b.flag))   // a ship that only comes in once the story says so (the far lands' ships, once the light burns)
        {
            var holder = new GameObject(b.name + " (once " + b.flag + ")").transform; holder.SetParent(parent, false);
            holder.gameObject.AddComponent<LuminarFlagShow>().flag = b.flag;
            parent = holder;
        }
        Frame f = SeaFrame(parent, b, c);
        float W = b.w, L = b.d, Hh = b.kind == "boat" ? 0.9f : 3.2f, draft = b.kind == "boat" ? 0.3f : 1.6f;
        f.Put("Hull", new Vector3(0, Hh / 2 - draft, -L * 0.08f), new Vector3(W, Hh, L * 0.72f), hHull);
        foreach (int s in new[] { -1, 1 })
            f.Put("Bow", new Vector3(s * W * 0.2f, Hh / 2 - draft, L * 0.34f), new Vector3(W * 0.62f, Hh, L * 0.3f), hHull, new Vector3(0, -s * 22, 0));
        f.Put("Deck", new Vector3(0, Hh - draft + 0.02f, -L * 0.08f), new Vector3(W - 0.3f, 0.06f, L * 0.7f), vPlank, default, false);
        f.Put("Waterline", new Vector3(0, 0.04f, -L * 0.08f), new Vector3(W + 0.05f, 0.12f, L * 0.72f), hTar, default, false);
        if (b.punt)
        {
            f.Put("Punt", new Vector3(0, 0.15f, 0), new Vector3(W, 0.5f, L), hTar);
            f.Put("Punt Floor", new Vector3(0, 0.41f, 0), new Vector3(W - 0.2f, 0.04f, L - 0.3f), vPlank, default, false);
            f.Put("Pole", new Vector3(W / 2 - 0.2f, 1.2f, L * 0.3f), new Vector3(0.07f, 4.6f, 0.07f), vTimber, new Vector3(-20, 0, 0), false);
            Lantern(f, new Vector3(0, 1.1f, L / 2 - 0.4f), 6f);
            if (b.ferry != null && b.ferry.Length == 6) PuntFerry(parent, b);
            return;
        }
        if (b.kind == "boat")
        {
            for (int k = -1; k <= 1; k++) f.Put("Thwart", new Vector3(0, Hh - draft - 0.1f, k * L * 0.2f), new Vector3(W - 0.2f, 0.08f, 0.3f), vPlank, default, false);
            foreach (int s in new[] { -1, 1 }) f.Put("Oar", new Vector3(s * (W / 2 + 0.2f), Hh - draft, 0), new Vector3(0.08f, 0.06f, 3.0f), vTimber, new Vector3(0, s * 8, 0), false);
            return;
        }
        if (b.gang != null && b.gang.Length == 3)   // the gangplank down (or up) to her berth on the quay or the breakwater
        {
            float side = b.gang[0], len = b.gang[1], berth = villageCentre.y + b.gang[2] - SeaY, deckTop = Hh - draft;
            float ang = Mathf.Atan2(berth - deckTop, len) * Mathf.Rad2Deg;
            f.Put("Gangplank", new Vector3(side * (W / 2 + len / 2 - 0.2f), (deckTop + berth) / 2 + 0.06f, 0), new Vector3(len + 0.6f, 0.12f, 1.1f), vPlank, new Vector3(0, 0, side * ang));
            foreach (int s2 in new[] { -1, 1 })
                f.Put("Gangplank Rope", new Vector3(side * (W / 2 + len / 2 - 0.2f), (deckTop + berth) / 2 + 0.95f, s2 * 0.55f), new Vector3(len + 0.6f, 0.04f, 0.04f), hRope, new Vector3(0, 0, side * ang), false);
        }
        if (b.rig == "longship")   // low and clinker-built: a dragon at the prow, shields down the sides, one striped square sail
        {
            f.Put("Dragon Neck", new Vector3(0, Hh - draft + 1.2f, L * 0.47f), new Vector3(0.35f, 2.4f, 0.35f), hHull, new Vector3(18, 0, 0));
            f.Put("Dragon Head", new Vector3(0, Hh - draft + 2.4f, L * 0.52f), new Vector3(0.45f, 0.5f, 0.9f), hHull);
            for (float z = -L * 0.32f; z < L * 0.3f; z += 1.2f)
                foreach (int s2 in new[] { -1, 1 })
                    f.Put("Shield", new Vector3(s2 * (W / 2 + 0.02f), Hh - draft + 0.25f, z), new Vector3(0.06f, 0.75f, 0.75f), (Mathf.RoundToInt(z) & 1) == 0 ? vAwningA : hSail, default, false);
            float mh = L * 0.55f;
            f.Put("Mast", new Vector3(0, Hh - draft + mh / 2, 0), new Vector3(0.3f, mh, 0.3f), vTimber);
            f.Put("Yard", new Vector3(0, Hh - draft + mh * 0.9f, 0), new Vector3(W * 1.8f, 0.14f, 0.14f), vTimber, default, false);
            for (int k = 0; k < 5; k++)
                f.Put("Striped Sail", new Vector3(-W * 0.85f + k * W * 0.34f + W * 0.17f, Hh - draft + mh * 0.62f, 0.15f), new Vector3(W * 0.34f, mh * 0.52f, 0.06f), (k & 1) == 0 ? vAwningA : hSail, default, false);
            return;
        }
        if (b.rig == "junk")   // a red hull with a high square stern, three masts of battened sails
        {
            f.Put("Red Strake", new Vector3(0, Hh - draft - 0.3f, -L * 0.08f), new Vector3(W + 0.04f, 0.5f, L * 0.72f), vAwningA, default, false);
            f.Put("High Stern", new Vector3(0, Hh - draft + 1.5f, -L * 0.38f), new Vector3(W - 0.2f, 3.0f, L * 0.16f), hHull);
            foreach (var (mz, scale) in new[] { (-0.18f, 0.8f), (0.06f, 1.0f), (0.3f, 0.7f) })
            {
                float mh = L * 0.62f * scale, y0 = Hh - draft;
                f.Put("Mast", new Vector3(0, y0 + mh / 2, mz * L), new Vector3(0.28f, mh, 0.28f), vTimber);
                f.Put("Battened Sail", new Vector3(0, y0 + mh * 0.58f, mz * L + 0.2f), new Vector3(W * 1.3f * scale, mh * 0.7f, 0.06f), vCloth, default, false);
                for (int k = 0; k < 6; k++) f.Put("Batten", new Vector3(0, y0 + mh * (0.26f + k * 0.12f), mz * L + 0.25f), new Vector3(W * 1.35f * scale, 0.07f, 0.07f), vTimber, default, false);
            }
            return;
        }
        f.Put("Stern Castle", new Vector3(0, Hh - draft + 1.1f, -L * 0.36f), new Vector3(W - 0.4f, 2.2f, L * 0.18f), hHull);
        if (b.rig == "carrack")
            f.Put("Fore Castle", new Vector3(0, Hh - draft + 0.8f, L * 0.28f), new Vector3(W * 0.6f, 1.6f, L * 0.12f), hHull);
        float[] masts = b.rig == "dhow" ? new[] { 0.1f } : b.rig == "carrack" ? new[] { -0.22f, 0.04f, 0.28f } : new[] { 0f };
        for (int k = 0; k < masts.Length; k++)
        {
            float mz = masts[k] * L, mh = (b.rig == "carrack" && k == 1 ? 1.0f : 0.8f) * L * 0.7f;
            f.Put("Mast", new Vector3(0, Hh - draft + mh / 2, mz), new Vector3(0.3f, mh, 0.3f), vTimber);
            if (b.rig == "dhow")   // a lateen sail on a long slanting yard
            {
                f.Put("Yard", new Vector3(0, Hh - draft + mh * 0.75f, mz), new Vector3(0.14f, 0.14f, L * 0.8f), vTimber, new Vector3(-28, 0, 0), false);
                f.Put("Lateen Sail", new Vector3(0.12f, Hh - draft + mh * 0.5f, mz + 0.5f), new Vector3(0.04f, mh * 0.6f, L * 0.55f), hSail, new Vector3(-28, 0, 0), false);
            }
            else
                for (int s = 0; s < 2; s++)   // square sails, the lower one fuller
                {
                    float y = Hh - draft + mh * (0.45f + s * 0.33f), sw = W * (1.7f - s * 0.4f);
                    f.Put("Yard", new Vector3(0, y + mh * 0.13f, mz), new Vector3(sw + 0.6f, 0.14f, 0.14f), vTimber, default, false);
                    f.Put("Square Sail", new Vector3(0, y, mz + 0.15f), new Vector3(sw, mh * 0.26f, 0.08f), hSail, new Vector3(-6, 0, 0), false);
                }
        }
        f.Put("Stay", new Vector3(0, Hh - draft + L * 0.3f, L * 0.25f), new Vector3(0.05f, 0.05f, L * 0.8f), hRope, new Vector3(-40, 0, 0), false);
        ArmsCloth(f.root, new Vector3(0, Hh - draft + 3.6f, -L * 0.44f), Quaternion.Euler(0, 90, 0), 1.2f, 0.9f, b.rig == "carrack" ? "stormgate" : villageNow, 14f);
    }

    static void Crane(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, -1, 0.05f);
        foreach (int s in new[] { -1, 1 })
            f.Put("Crane Frame", new Vector3(s * 1.4f, 2.6f, 0), new Vector3(0.3f, 5.2f, 0.3f), vLogDark);
        var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.DestroyImmediate(wheel.GetComponent<Collider>()); wheel.name = "Treadwheel";
        wheel.transform.SetParent(f.root, false); wheel.transform.localPosition = new Vector3(0, 2.4f, -0.6f);
        wheel.transform.localRotation = Quaternion.Euler(0, 0, 90); wheel.transform.localScale = new Vector3(4.4f, 1.0f, 4.4f);
        wheel.GetComponent<Renderer>().sharedMaterial = vPlank;
        f.Put("Jib", new Vector3(0, 6.2f, 2.6f), new Vector3(0.3f, 0.3f, 7.0f), vLogDark, new Vector3(-24, 0, 0), false);
        f.Put("Crane Post", new Vector3(0, 3.0f, 0.2f), new Vector3(0.5f, 6.0f, 0.5f), vLogDark);
        f.Put("Hoist Rope", new Vector3(0, 5.0f, 5.8f), new Vector3(0.05f, 4.0f, 0.05f), hRope, default, false);
        f.Put("Cargo Net", new Vector3(0, 2.9f, 5.8f), new Vector3(1.2f, 1.0f, 1.2f), vStraw, default, false);
    }

    static void FishMarket(Transform parent, VBuilding b, Vector3 c, Terrain terrain, List<LuminarUsePoint> points)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, -1, 0.1f);
        float W = b.w, D = b.d;
        for (int i = -2; i <= 2; i++)
            foreach (int s in new[] { -1, 1 })
                f.Put("Market Post", new Vector3(i * (W / 2 - 0.3f) / 2, 1.9f, s * (D / 2 - 0.3f)), new Vector3(0.35f, 3.8f, 0.35f), vLogDark);
        Roof(f, 3.8f, 1.8f, W, D, 0.6f, vTerracotta, false);
        f.Put("Market Floor", new Vector3(0, -0.04f, 0), new Vector3(W, 0.1f, D), vPaving);
        for (int k = -1; k <= 1; k++)
        {
            f.Put("Fish Slab", new Vector3(k * W * 0.3f, 0.5f, 0), new Vector3(W * 0.24f, 1.0f, 1.4f), tStone);
            for (int n = 0; n < 4; n++) f.Put("Fish", new Vector3(k * W * 0.3f - 0.6f + n * 0.4f, 1.06f, (n % 2) * 0.3f - 0.15f), new Vector3(0.14f, 0.08f, 0.55f), hFish, new Vector3(0, n * 20, 0), false);
        }
        for (int k = 0; k < 3; k++) f.Put("Fish Basket", new Vector3(-W / 2 + 1 + k * 0.8f, 0.25f, D / 2 + 0.5f), new Vector3(0.6f, 0.5f, 0.6f), vStraw);
        var dp = DoorPoint(f, new Vector3(0, 0, D / 2 + 0.8f), b.resident, b.lines);
        if (dp != null) { dp.verb = "Talk to"; points.Add(dp); }
    }

    static void Racks(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, -1, 0.0f);
        for (float x = -b.w / 2; x <= b.w / 2 + 0.01f; x += b.w / 3)
            f.Put("Rack Post", new Vector3(x, 1.0f, 0), new Vector3(0.12f, 2.0f, 0.12f), vLogDark);
        foreach (float y in new[] { 1.2f, 1.8f })
        {
            f.Put("Rack Rail", new Vector3(0, y, 0), new Vector3(b.w, 0.08f, 0.08f), vTimber, default, false);
            for (float x = -b.w / 2 + 0.3f; x < b.w / 2; x += 0.35f)
                f.Put("Drying Fish", new Vector3(x, y - 0.25f, 0), new Vector3(0.12f, 0.45f, 0.05f), hFish, default, false);
        }
    }

    static void Slip(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        Frame f = SeaFrame(parent, b, c);
        float rise = Mathf.Max(0.5f, GroundAt(terrain, f.World(new Vector3(0, 0, -b.d / 2))) - SeaY);
        float slope = Mathf.Atan2(rise + 1f, b.d) * Mathf.Rad2Deg;
        f.Put("Slipway", new Vector3(0, rise / 2 - 0.5f, 0), new Vector3(b.w, 0.3f, b.d + 1f), vPlank, new Vector3(-slope, 0, 0));
        for (int k = 0; k < 7; k++)   // the half-built hull: its keel and ribs
        {
            float z = -b.d * 0.3f + k * 1.1f, y = rise * 0.6f - k * 0.15f;
            f.Put("Rib", new Vector3(0, y + 1.0f, z), new Vector3(2.6f - Mathf.Abs(k - 3) * 0.2f, 0.16f, 0.16f), vTimber, new Vector3(0, 0, 0), false);
            foreach (int s in new[] { -1, 1 }) f.Put("Rib Side", new Vector3(s * 1.2f, y + 0.4f, z), new Vector3(0.14f, 1.4f, 0.14f), vTimber, new Vector3(0, 0, s * 18), false);
        }
        f.Put("Keel", new Vector3(0, rise * 0.45f + 0.1f, -b.d * 0.3f + 3.3f), new Vector3(0.24f, 0.3f, 8f), vLogDark, new Vector3(-slope, 0, 0), false);
    }

    static void Pier(Transform parent, VBuilding b, Vector3 c)
    {
        Frame f = SeaFrame(parent, b, c);
        float deck = 2.0f, W = b.w, L = b.d;
        f.Put("Pier Deck", new Vector3(0, deck, 0), new Vector3(W, 0.18f, L), vPlank, default, true, true);
        Way(f, new Vector3(0, deck + 0.09f, -L / 2 + 0.8f), Vector3.back, W - 0.6f, true);   // the ramp up from the shore
        for (float z = -L / 2 + 1; z < L / 2; z += 4f)
            foreach (int s in new[] { -1, 1 })
            {
                f.Put("Pile", new Vector3(s * (W / 2 - 0.15f), deck / 2 - 1.5f, z), new Vector3(0.3f, deck + 3f, 0.3f), vLogDark, default, false);
                f.Put("Rail Post", new Vector3(s * (W / 2 - 0.1f), deck + 0.55f, z), new Vector3(0.1f, 1.0f, 0.1f), vTimber, default, false);
            }
        foreach (int s in new[] { -1, 1 }) f.Put("Pier Rail", new Vector3(s * (W / 2 - 0.1f), deck + 1.0f, 0), new Vector3(0.08f, 0.08f, L), vTimber);
        if (b.head)
        {
            f.Put("T-Head", new Vector3(0, deck, L / 2 + 2.5f), new Vector3(14f, 0.18f, 5f), vPlank, default, true, true);
            for (float x = -6.5f; x <= 6.5f; x += 3.25f) f.Put("Pile", new Vector3(x, deck / 2 - 1.5f, L / 2 + 4.7f), new Vector3(0.3f, deck + 3f, 0.3f), vLogDark, default, false);
            Lantern(f, new Vector3(-6.5f, deck + 1.6f, L / 2 + 4.8f), 10f); Lantern(f, new Vector3(6.5f, deck + 1.6f, L / 2 + 4.8f), 10f);
        }
    }

    static float BoardEnd(VBuilding b, Vector3 p, Terrain terrain) { float h = b.stilt ? SeaY + 1.8f : -1e9f; h = Mathf.Max(h, GroundAt(terrain, p) + 0.03f); for (int k = 0; k < 8; k++) h = Mathf.Max(h, GroundAt(terrain, p + Quaternion.Euler(0, k * 45f, 0) * Vector3.forward * (b.w * 0.55f)) + 0.03f); return h; }
    // how high the boardwalk runs past a house on stilts: its floor is level with it
    static float BoardsBy(VBuilding house, Terrain terrain)
    {
        float h = float.MinValue; Vector3 front = Centre(house.x, house.z) + Quaternion.Euler(0, house.yaw, 0) * new Vector3(house.w * 0.12f, 0, house.d / 2 + 1.5f); foreach (var b in layNow.buildings) if (b.kind == "boardwalk" && b.stilt)
        {
            Vector3 c = Centre(b.x, b.z), fwd = Quaternion.Euler(0, b.yaw, 0) * Vector3.forward, d = front - c; float u = Vector3.Dot(d, fwd); if (Mathf.Abs(u) > b.d / 2 + 0.5f || (d - fwd * u).magnitude > b.w / 2 + 3f) continue;
            h = Mathf.Max(h, Mathf.Lerp(BoardEnd(b, c - fwd * b.d / 2, terrain), BoardEnd(b, c + fwd * b.d / 2, terrain), u / b.d + 0.5f), GroundAt(terrain, c));
        }
        return h;
    }
    static void Boardwalk(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        // each end lies just over the highest ground about it, so that one length runs on into the next and nobody has to climb onto it
        Vector3 fwd = Quaternion.Euler(0, b.yaw, 0) * Vector3.forward; const float half = 0.07f;
        float e0 = BoardEnd(b, c - fwd * b.d / 2, terrain), e1 = BoardEnd(b, c + fwd * b.d / 2, terrain), over = GroundAt(terrain, c) + 0.03f - (e0 + e1) / 2; if (over > 0f) { e0 += over; e1 += over; } float g = (e0 + e1) / 2 - 0.45f, tilt = Mathf.Atan2(e0 - e1, b.d) * Mathf.Rad2Deg;
        var t = new GameObject(b.name).transform; t.SetParent(parent, false);
        t.SetPositionAndRotation(new Vector3(c.x, g + 0.45f, c.z), Quaternion.Euler(0, b.yaw, 0));
        var f = new Frame { root = t, floor = g + 0.45f };
        f.Put("Boardwalk", Vector3.zero, new Vector3(b.w, half * 2, b.d / Mathf.Cos(tilt * Mathf.Deg2Rad) + 0.1f), vPlank, new Vector3(tilt, 0, 0));
        foreach (int s in new[] { -1, 1 })   // and a ramp down off its ends, where no other length joins on (WaysIn.cs)
        {
            Vector3 on = c + fwd * (s * (b.d / 2 - 0.7f)); on.y = Mathf.Lerp(e0, e1, s < 0 ? 0.7f / b.d : 1f - 0.7f / b.d) + half; waysIn.Add(new WayIn { root = t, at = on, way = fwd * s, width = b.w - 0.4f, ramp = true });
        }
        for (float z = -b.d / 2 + 0.5f; z < b.d / 2; z += 2.4f)
            foreach (int s in new[] { -1, 1 }) f.Put("Stilt", new Vector3(s * (b.w / 2 - 0.15f), -2.5f, z), new Vector3(0.18f, 5.0f, 0.18f), vLogDark, default, false);
        if (b.stilt)
        {
            f.Put("Lamp Post", new Vector3(b.w / 2 - 0.1f, 1.2f, 0), new Vector3(0.1f, 2.4f, 0.1f), vLogDark, default, false);
            Lantern(f, new Vector3(b.w / 2 - 0.1f, 2.4f, 0), 8f);
        }
    }

    // Your boat (the blue thwart): a rowing boat you get into at the water steps and row anywhere in the bay (LuminarSteed, boat)
    static readonly List<LuminarUsePoint> boatPoints = new List<LuminarUsePoint>();

    // Old Asa's punt (Shadowmere): he poles you across to the knights' isle and waits there to bring you back.
    // ferry: the isle's landing x, z, height, then the jetty's end x, z, height (village-local; heights over the village).
    static void PuntFerry(Transform parent, VBuilding b)
    {
        Vector3 isle = Centre(b.ferry[0], b.ferry[1]); isle.y = villageCentre.y + b.ferry[2];
        Vector3 jetty = Centre(b.ferry[3], b.ferry[4]); jetty.y = villageCentre.y + b.ferry[5];
        Vector3 across = isle - jetty; across.y = 0f;
        Quaternion toIsle = Quaternion.LookRotation(across.sqrMagnitude > 0.01f ? across : Vector3.forward), toJetty = Quaternion.LookRotation(-across);
        var land = new GameObject("Asa's Landing (the knights' isle)").transform; land.SetParent(parent, false); land.SetPositionAndRotation(isle + Vector3.up * 0.1f, toIsle);
        var back = new GameObject("Asa's Landing (the jetty)").transform; back.SetParent(parent, false); back.SetPositionAndRotation(jetty + Vector3.up * 0.1f, toJetty);
        var over = new GameObject("Be Poled Across").AddComponent<LuminarUsePoint>(); over.transform.SetParent(parent, false); over.transform.position = jetty;
        over.action = LuminarUsePoint.ActionKind.Enter; over.label = "Asa's punt (across to the knights' isle)"; over.verb = "Step aboard"; over.warpTo = land; over.reach = 2.4f;
        over.lines = new[] { "Old Asa looks at you a long moment, then at the isle. “Fifteen years,” he says. “Step in, then. Sit in the middle.”",
                             "He poles you out across the black water without a word, the lantern swinging at the bow, the mist closing behind you. The isle comes up out of it, grey turf and a long barrow.",
                             "“I'll wait,” he says. “I waited for the last of them, too.”" };
        boatPoints.Add(over);
        // his punt drawn up at the isle, and the way back
        var punt2 = new GameObject("Asa's Punt (at the isle)").transform; punt2.SetParent(parent, false); punt2.SetPositionAndRotation(isle - across.normalized * 2.2f + Vector3.down * 0.5f, toIsle);
        var hull = GameObject.CreatePrimitive(PrimitiveType.Cube); hull.name = "Punt"; hull.transform.SetParent(punt2, false); hull.transform.localPosition = new Vector3(0, 0.15f, 0); hull.transform.localScale = new Vector3(1.8f, 0.5f, 5.5f);
        hull.GetComponent<Renderer>().sharedMaterial = hTar; Object.DestroyImmediate(hull.GetComponent<Collider>());
        var ret = new GameObject("Be Poled Back").AddComponent<LuminarUsePoint>(); ret.transform.SetParent(parent, false); ret.transform.position = isle;
        ret.action = LuminarUsePoint.ActionKind.Enter; ret.label = "Asa's punt (back to the jetty)"; ret.verb = "Step aboard"; ret.warpTo = back; ret.reach = 2.4f;
        ret.lines = new[] { "Asa is where he said he'd be, leaning on his pole. He takes you back across without asking what you found." };
        boatPoints.Add(ret);
    }
    static void RowingBoat(Transform parent, VBuilding b, Vector3 c)
    {
        float W = b.w, L = b.d, Hh = 0.9f, draft = 0.3f;
        Terrain ground = Terrain.activeTerrain;
        if (ground != null && GroundAt(ground, c) > SeaY - 0.35f)   // moored where there's water under her: the nearest such spot to the steps
        {
            Vector3 best = c; float bestD = float.MaxValue;
            for (float r = 1f; r <= 14f; r += 1f)
                for (int k = 0; k < 24; k++)
                {
                    Vector3 p = c + Quaternion.Euler(0, k * 15f, 0) * Vector3.forward * r;
                    if (GroundAt(ground, p) < SeaY - 0.45f && r < bestD) { bestD = r; best = p; }
                }
            c = best;
        }
        var root = new GameObject("Your Boat (rowable)").transform;
        root.SetParent(parent, false);
        root.SetPositionAndRotation(new Vector3(c.x, SeaY - draft, c.z), Quaternion.Euler(0, b.yaw, 0));
        var f = new Frame { root = root, floor = SeaY - draft };
        f.Put("Hull", new Vector3(0, Hh / 2, -L * 0.08f), new Vector3(W, Hh, L * 0.72f), hHull, default, false);
        foreach (int s in new[] { -1, 1 })
            f.Put("Bow", new Vector3(s * W * 0.2f, Hh / 2, L * 0.34f), new Vector3(W * 0.62f, Hh, L * 0.3f), hHull, new Vector3(0, -s * 22, 0), false);
        f.Put("Waterline", new Vector3(0, draft + 0.04f, -L * 0.08f), new Vector3(W + 0.05f, 0.12f, L * 0.72f), hTar, default, false);
        f.Put("Bottom Boards", new Vector3(0, 0.35f, -L * 0.08f), new Vector3(W - 0.3f, 0.05f, L * 0.68f), vPlank, default, false);
        for (int k = -1; k <= 1; k += 2) f.Put("Thwart", new Vector3(0, Hh - 0.1f, k * L * 0.25f), new Vector3(W - 0.2f, 0.08f, 0.3f), vPlank, default, false);
        f.Put("Blue Thwart", new Vector3(0, Hh - 0.06f, 0), new Vector3(W - 0.2f, 0.09f, 0.34f), vAwningB, default, false);
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Oar", new Vector3(s * (W / 2 + 0.9f), Hh - 0.05f, 0.1f), new Vector3(2.4f, 0.06f, 0.08f), vTimber, new Vector3(0, 0, s * -12), false);
            f.Put("Oar Blade", new Vector3(s * (W / 2 + 2.0f), Hh - 0.3f, 0.1f), new Vector3(0.5f, 0.03f, 0.18f), vTimber, new Vector3(0, 0, s * -12), false);
            f.Put("Rowlock", new Vector3(s * (W / 2 - 0.05f), Hh + 0.05f, 0.1f), new Vector3(0.08f, 0.12f, 0.08f), vIron, default, false);
        }
        var cc = root.gameObject.AddComponent<CharacterController>();
        cc.radius = Mathf.Min(W, L) * 0.45f; cc.height = Mathf.Max(cc.radius * 2f + 0.1f, 1.4f); cc.center = new Vector3(0, cc.height / 2f + draft + 0.05f, 0); cc.stepOffset = 0.05f; cc.slopeLimit = 10f;   // (her bottom rides at the waterline: shoals stop her, not the CC)
        var seat = new GameObject("Seat (the blue thwart)").transform; seat.SetParent(root, false); seat.localPosition = new Vector3(0, Hh - 0.55f, -0.15f);
        var boat = root.gameObject.AddComponent<LuminarSteed>();
        boat.steedName = "your boat"; boat.boat = true; boat.draft = draft; boat.saddle = seat;
        boat.walk = 1.6f; boat.trot = 2.6f; boat.gallop = 4.2f; boat.turnRate = 70f; boat.jumpHeight = 0f;
        var get = new GameObject("Get In").AddComponent<LuminarUsePoint>();
        get.transform.SetParent(root, false); get.transform.localPosition = new Vector3(0, Hh, 0);
        get.action = LuminarUsePoint.ActionKind.Mount; get.label = "your boat"; get.steed = boat; get.reach = 3.4f;
        boatPoints.Add(get);
        // the harbour lads: they row her back round to the steps if you've left her somewhere you can't walk to
        var lads = new GameObject("The Harbour Lads").AddComponent<LuminarUsePoint>();
        lads.transform.SetParent(parent, false); lads.transform.position = new Vector3(c.x, SeaY + 0.5f, c.z);
        lads.action = LuminarUsePoint.ActionKind.Talk; lads.label = "the harbour lads"; lads.verb = "Call"; lads.speaker = "A harbour lad"; lads.reach = 5f;
        lads.recall = boat;
        lads.lines = new[] { "Your boat, sir knight? Leave it to us.", "(If she isn't here at the steps already, the lads row her round from wherever you left her.)" };
        boatPoints.Add(lads);
    }

    // The Gull Head: a fist of black rock out in the sea, white with birds, the arch into the grotto under it
    static void Headland(Transform parent, VBuilding b, Vector3 c, List<LuminarUsePoint> points)
    {
        Frame f = SeaFrame(parent, b, c);
        f.wallLayer = EnsureLayer(WallLayerName);
        float W = b.w, D = b.d, front = D / 2;
        // the hollow inside: a channel in from the arch, opening into a sea-pool chamber with a landing (local +z is the arch)
        float chX = 2.8f, chZ0 = front - 11f, cX = 6.5f, cZ0 = -5f;
        bool InHollow(float x, float z, float hx, float hz) => x + hx > -cX - 1.5f && x - hx < cX + 1.5f && z + hz > cZ0 - 1.5f && z - hz < front + 1f;
        var rnd = new System.Random(17);
        // the fist of rock: great blocks all round the hollow (none in it), and more piled on its roof to the crown
        for (int k = 0; k < 30; k++)
        {
            float a = k * 12f * Mathf.Deg2Rad;
            float x = Mathf.Sin(a) * W * 0.5f, z = -1.5f + Mathf.Cos(a) * D * 0.5f;
            if (Mathf.Abs(x) < 6.5f && z > front - 4f) continue;   // the arch's face stays open
            float h = 10f + (float)rnd.NextDouble() * 12f, sx = 6f + (float)rnd.NextDouble() * 5f, sz = 6f + (float)rnd.NextDouble() * 5f;
            float m = Mathf.Max(sx, sz) * 0.75f;
            for (int tries = 0; tries < 6 && InHollow(x, z, m, m); tries++) { x *= 1.15f; z = -1.5f + (z + 1.5f) * 1.15f; }   // pushed out until clear of the hollow
            f.Put("Rock", new Vector3(x, h / 2 - 4.5f, z), new Vector3(sx, h + 3f, sz), k % 3 == 0 ? hRockDark : hRock,
                new Vector3((float)rnd.NextDouble() * 8f, (float)rnd.NextDouble() * 90f, (float)rnd.NextDouble() * 8f));
            if (k % 2 == 0) f.Put("Guano", new Vector3(x, h - 3f + 0.05f, z), new Vector3(3f, 0.1f, 3f), vPillow, default, false);
        }
        for (int k = 0; k < 7; k++)
        {
            float x = (float)(rnd.NextDouble() - 0.5) * W * 0.6f, z = (float)(rnd.NextDouble() - 0.5) * D * 0.55f - 1f, h = 4f + (float)rnd.NextDouble() * 7f;
            f.Put("Crown Rock", new Vector3(x, 9.4f + h / 2 - 0.5f, z), new Vector3(6f + (float)rnd.NextDouble() * 4f, h, 6f + (float)rnd.NextDouble() * 4f), k % 2 == 0 ? hRock : hRockDark,
                new Vector3((float)rnd.NextDouble() * 10f, (float)rnd.NextDouble() * 90f, (float)rnd.NextDouble() * 10f));
            f.Put("Guano", new Vector3(x, 9.4f + h - 0.45f, z), new Vector3(3f, 0.1f, 3f), vPillow, default, false);
        }
        // the hollow's walls and roof (the camera stays in), the arch on the harbour side
        float wallTop = 9f, wallBot = -6f, wh = wallTop - wallBot, wy = (wallTop + wallBot) / 2;
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Channel Wall", new Vector3(s * (chX + 1.5f), wy, (chZ0 + front - 1f) / 2), new Vector3(3f, wh, front - 1f - chZ0), hRockDark, default, true, true);
            f.Put("Chamber Wall", new Vector3(s * (cX + 1.5f), wy, (cZ0 + chZ0) / 2), new Vector3(3f, wh, chZ0 - cZ0 + 3f), hRock, default, true, true);
            f.Put("Chamber Front", new Vector3(s * (chX + cX + 3f) / 2, wy, chZ0 + 1.5f), new Vector3(cX + 3f - chX, wh, 3f), hRock, default, true, true);
            f.Put("Arch Leg", new Vector3(s * 3.4f, 3f, front - 2f), new Vector3(2.4f, 9f, 4f), hRockDark);
        }
        f.Put("Chamber Back", new Vector3(0, wy, cZ0 - 1.5f), new Vector3(2f * cX + 6f, wh, 3f), hRock, default, true, true);
        f.Put("Grotto Roof", new Vector3(0, wallTop - 0.8f, (cZ0 + front) / 2 - 0.5f), new Vector3(2f * cX + 6f, 2.4f, front - cZ0 + 2f), hRockDark, default, true, true);
        f.Put("Arch Lintel", new Vector3(0, 7.5f, front - 2f), new Vector3(9.2f, 3f, 4f), hRockDark);
        // the landing on the chamber's east side, and the sea-stair going down into the rock from its back corner
        f.Put("Landing", new Vector3(cX - 2.2f, -1.15f, (cZ0 + chZ0) / 2 - 0.5f), new Vector3(4.4f, 3.7f, chZ0 - cZ0 - 1f), tStoneDark);
        f.Put("Landing Weed", new Vector3(cX - 4.3f, 0.72f, (cZ0 + chZ0) / 2 - 0.5f), new Vector3(0.3f, 0.04f, chZ0 - cZ0 - 1.4f), Matte("Weed", new Color(0.22f, 0.34f, 0.20f)), default, false);
        f.Put("Mooring Post", new Vector3(cX - 4.1f, 1.2f, chZ0 - 1.2f), new Vector3(0.25f, 1.6f, 0.25f), vLogDark);
        f.Put("Sea-stair Mouth", new Vector3(cX - 1.6f, 1.9f, cZ0 + 0.05f), new Vector3(1.8f, 2.6f, 0.1f), tDark, default, false);
        for (int k = 0; k < 3; k++) f.Put("Sea-stair Step", new Vector3(cX - 1.6f, 0.65f - k * 0.0f + 0.12f * k, cZ0 + 0.5f + k * 0.4f), new Vector3(1.8f, 0.12f, 0.4f), tStoneDark, default, false);
        var lamp = new GameObject("Grotto Glimmer").AddComponent<Light>();
        lamp.transform.SetParent(f.root, false); lamp.transform.localPosition = new Vector3(0, 3f, (cZ0 + chZ0) / 2);
        lamp.type = LightType.Point; lamp.range = 14f; lamp.intensity = 1.1f; lamp.color = new Color(0.55f, 0.8f, 1f); lamp.shadows = LightShadows.None;
        var torch = new GameObject("Brothers' Lamp").AddComponent<Light>();
        torch.transform.SetParent(f.root, false); torch.transform.localPosition = new Vector3(cX - 1.6f, 2.8f, cZ0 + 1.2f);
        torch.type = LightType.Point; torch.range = 6f; torch.intensity = 1.2f; torch.color = new Color(1f, 0.78f, 0.45f); torch.shadows = LightShadows.None;
        f.Put("Brothers' Lamp", new Vector3(cX - 0.6f, 2.6f, cZ0 + 0.3f), new Vector3(0.22f, 0.32f, 0.22f), vLampLit, default, false);
        var stair = new GameObject("The Sea-stair").AddComponent<LuminarUsePoint>();
        stair.transform.SetParent(f.root, false); stair.transform.localPosition = new Vector3(cX - 1.6f, 0.75f, cZ0 + 1.4f);
        stair.action = LuminarUsePoint.ActionKind.Enter; stair.label = "the sea-stair"; stair.reach = 2.2f;
        stair.scene = SeaCavesScene; stair.arriveAt = "Sea-stair Foot";
        stair.lines = new[] { "Steps go down into the rock, wet and green, and the sound of the sea comes up them." };
        points.Add(stair);
        var arrive = new GameObject("Grotto Landing").transform;   // where you come back up from the sea-caves
        arrive.SetParent(f.root, false); arrive.localPosition = new Vector3(cX - 2.2f, 0.8f, cZ0 + 3f); arrive.localRotation = Quaternion.Euler(0, 0, 0);
        var swell = new GameObject("The Swell (no swimming here)").AddComponent<LuminarNoSwimZone>();
        swell.transform.SetParent(f.root, false); swell.radius = Mathf.Max(W, D) + 2f;
        var place = f.root.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 28f;
    }
}
