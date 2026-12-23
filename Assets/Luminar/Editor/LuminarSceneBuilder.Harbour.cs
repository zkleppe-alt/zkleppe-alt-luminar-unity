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
        f.Put("Quay Paving", new Vector3(0, top + 0.02f, 0), new Vector3(b.w, 0.1f, b.d), vPaving, default, false);
        for (float z = -b.d / 2 + 3f; z < b.d / 2; z += 8f)
        {
            Column(f.root, "Bollard", f.World(new Vector3(x - side * 0.4f, top + 0.3f, z)), 0.4f, 0.6f, vIron);
            f.Put("Mooring Ring", new Vector3(x + side * 0.82f, top - 0.6f, z + 4f), new Vector3(0.05f, 0.4f, 0.4f), vIron, default, false);
        }
        for (int k = 0; k < (int)(top / 0.3f); k++)   // the water steps, down the quay's face to your boat
            f.Put("Water Step", new Vector3(x + side * (1.3f + k * 0.35f), top - 0.15f - k * 0.3f, b.d * 0.15f), new Vector3(0.36f, 0.3f, 2.0f), tStoneDark);
    }

    static void Breakwater(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        Frame f = SeaFrame(parent, b, c);
        float top = GroundAt(terrain, c) - SeaY;
        f.Put("Breakwater Body", new Vector3(0, (top - 5f) / 2, 0), new Vector3(b.w, top + 5f, b.d), tStone, default, true, true);
        f.Put("Breakwater Top", new Vector3(0, top + 0.03f, 0), new Vector3(b.w - 0.6f, 0.1f, b.d), vPaving, default, false);
        f.Put("Parapet", new Vector3(-b.w / 2 + 0.4f, top + 0.6f, 0), new Vector3(0.8f, 1.2f, b.d), tStone);
        for (float z = -b.d / 2 + 2f; z < b.d / 2; z += 3.2f)   // tumbled blocks along the sea side
            f.Put("Armour Stone", new Vector3(-b.w / 2 - 1.0f, 0.2f, z), new Vector3(2.0f, 1.8f, 2.2f), hRock, new Vector3(12, z * 17 % 40, 8), false);
    }

    static void Lighthouse(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        float g = GroundAt(terrain, c);
        var t = new GameObject(b.name).transform; t.SetParent(parent, false); t.position = new Vector3(c.x, g, c.z);
        const float H = 15f;
        Column(t, "Lighthouse Tower", t.position, 4.2f, H, vPlaster);
        var body = Solid("Lighthouse Body", t, t.position + Vector3.up * H / 2, new Vector3(3.6f, H, 3.6f), Quaternion.identity, vPlaster);
        Object.DestroyImmediate(body.GetComponent<Renderer>()); Object.DestroyImmediate(body.GetComponent<MeshFilter>());
        for (int k = 1; k < 4; k++) Column(t, "Red Band", t.position + Vector3.up * (k * 3.8f), 4.3f, 1.2f, vAwningA);
        Column(t, "Gallery", t.position + Vector3.up * H, 5.6f, 0.3f, tStoneDark);
        Column(t, "Lamp Room", t.position + Vector3.up * (H + 0.3f), 2.8f, 2.2f, vLampLit);
        Cone(t, "Lamp Roof", t.position + Vector3.up * (H + 2.5f), 3.4f, 2.0f, vIron, 10);
        var lamp = new GameObject("Lighthouse Lamp").AddComponent<Light>();
        lamp.transform.SetParent(t, false); lamp.transform.localPosition = Vector3.up * (H + 1.4f);
        lamp.type = LightType.Point; lamp.range = 45f; lamp.intensity = 3f; lamp.color = new Color(1f, 0.85f, 0.55f); lamp.shadows = LightShadows.None;
        Solid("Lighthouse Door", t, t.position + new Vector3(0, 1.3f, 2.12f), new Vector3(1.2f, 2.4f, 0.1f), Quaternion.identity, vDoor);
        var place = t.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 10f;
    }

    // A hull: a box amidships, the bow drawn in to a point, a raised stern; masts and sails by rig
    static void Ship(Transform parent, VBuilding b, Vector3 c)
    {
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
            return;
        }
        if (b.kind == "boat")
        {
            for (int k = -1; k <= 1; k++) f.Put("Thwart", new Vector3(0, Hh - draft - 0.1f, k * L * 0.2f), new Vector3(W - 0.2f, 0.08f, 0.3f), vPlank, default, false);
            foreach (int s in new[] { -1, 1 }) f.Put("Oar", new Vector3(s * (W / 2 + 0.2f), Hh - draft, 0), new Vector3(0.08f, 0.06f, 3.0f), vTimber, new Vector3(0, s * 8, 0), false);
            if (b.yours)
            {
                f.Put("Blue Thwart", new Vector3(0, Hh - draft - 0.04f, 0), new Vector3(W - 0.2f, 0.09f, 0.32f), vAwningB, default, false);
                var u = new GameObject("Your Boat").AddComponent<LuminarUsePoint>();
                u.transform.SetParent(f.root, false); u.transform.localPosition = new Vector3(0, Hh - draft, 0);
                u.action = LuminarUsePoint.ActionKind.Talk; u.label = "your boat"; u.verb = "Look at"; u.speaker = "Your boat"; u.reach = 4f;
                u.lines = new[] { "Your boat, the little one with the blue thwart, rocking at the foot of the water steps.", "(Rowing her comes with the Gull Head: Saltmere's sea-stair is built next.)" };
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
        f.Put("Market Floor", new Vector3(0, -0.04f, 0), new Vector3(W, 0.1f, D), vPaving, default, false);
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

    static void Boardwalk(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        float g = Mathf.Max(GroundAt(terrain, c), GroundAt(terrain, c + Quaternion.Euler(0, b.yaw, 0) * new Vector3(0, 0, b.d / 2)), GroundAt(terrain, c - Quaternion.Euler(0, b.yaw, 0) * new Vector3(0, 0, b.d / 2)));
        if (b.stilt) g = Mathf.Max(g, SeaY + 1.35f);   // over the water (Shadowmere's Lamp Walk): above the mere, lamps along it
        var t = new GameObject(b.name).transform; t.SetParent(parent, false);
        t.SetPositionAndRotation(new Vector3(c.x, g + 0.45f, c.z), Quaternion.Euler(0, b.yaw, 0));
        var f = new Frame { root = t, floor = g + 0.45f };
        f.Put("Boardwalk", Vector3.zero, new Vector3(b.w, 0.14f, b.d), vPlank);
        for (float z = -b.d / 2 + 0.5f; z < b.d / 2; z += 2.4f)
            foreach (int s in new[] { -1, 1 }) f.Put("Stilt", new Vector3(s * (b.w / 2 - 0.15f), -2.5f, z), new Vector3(0.18f, 5.0f, 0.18f), vLogDark, default, false);
        if (b.stilt)
        {
            f.Put("Lamp Post", new Vector3(b.w / 2 - 0.1f, 1.2f, 0), new Vector3(0.1f, 2.4f, 0.1f), vLogDark, default, false);
            Lantern(f, new Vector3(b.w / 2 - 0.1f, 2.4f, 0), 8f);
        }
    }

    // The Gull Head: a fist of black rock out in the sea, white with birds, the arch into the grotto under it
    static void Headland(Transform parent, VBuilding b, Vector3 c, List<LuminarUsePoint> points)
    {
        Frame f = SeaFrame(parent, b, c);
        float W = b.w, D = b.d;
        var rnd = new System.Random(17);
        for (int k = 0; k < 14; k++)
        {
            float x = (float)(rnd.NextDouble() - 0.5) * W, z = (float)(rnd.NextDouble() - 0.5) * D, h = 8f + (float)rnd.NextDouble() * 12f;
            if (Mathf.Abs(x) < 4f && z > D * 0.1f) x += Mathf.Sign(x + 0.01f) * 5f;   // keep the arch's way clear
            f.Put("Rock", new Vector3(x, h / 2 - 3f, z), new Vector3(6f + (float)rnd.NextDouble() * 5f, h, 6f + (float)rnd.NextDouble() * 5f), k % 3 == 0 ? hRockDark : hRock,
                new Vector3((float)rnd.NextDouble() * 10f, (float)rnd.NextDouble() * 90f, (float)rnd.NextDouble() * 10f));
            if (k % 2 == 0) f.Put("Guano", new Vector3(x, h - 3f + 0.05f, z), new Vector3(3f, 0.1f, 3f), vPillow, default, false);
        }
        // the arch on the harbour side: two legs, the lintel of rock, the dark grotto behind, the landing and its stair
        foreach (int s in new[] { -1, 1 }) f.Put("Arch Leg", new Vector3(s * 3.2f, 3f, D / 2 - 2f), new Vector3(2.4f, 9f, 4f), hRockDark);
        f.Put("Arch Lintel", new Vector3(0, 7.5f, D / 2 - 2f), new Vector3(9f, 3f, 4f), hRockDark);
        f.Put("Grotto Dark", new Vector3(0, 3f, D / 2 - 8f), new Vector3(4.4f, 6f, 8f), tDark, default, false);
        f.Put("Landing", new Vector3(0, 0.5f, D / 2 - 9f), new Vector3(4f, 0.4f, 3f), tStoneDark, default, false);
        for (int k = 0; k < 5; k++) f.Put("Sea-stair", new Vector3(0, 0.8f + k * 0.3f, D / 2 - 10.5f - k * 0.35f), new Vector3(2f, 0.3f, 0.35f), tStoneDark, default, false);
        var lamp = new GameObject("Grotto Glimmer").AddComponent<Light>();
        lamp.transform.SetParent(f.root, false); lamp.transform.localPosition = new Vector3(0, 2f, D / 2 - 9f);
        lamp.type = LightType.Point; lamp.range = 6f; lamp.intensity = 0.8f; lamp.color = new Color(0.6f, 0.8f, 1f); lamp.shadows = LightShadows.None;
        var place = f.root.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 28f;
    }
}
