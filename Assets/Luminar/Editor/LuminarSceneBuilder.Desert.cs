using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

// Menu 6, the desert pieces (Dusthaven first; simple art): the domed Caravan Bazaar, the souk under its awnings, a nomad's
// tent, the spring pool, date palms, the caravanserai's walled yard and its camels. Adobe houses are cottages in the
// "adobe" style (mud plaster, flat roofs with a parapet, turquoise doors); the dry well is a well with "dry".
public static partial class LuminarSceneBuilder
{
    static Material dAdobe, dAdobeDark, dTurq, dPalm, dFrond, dCamel, dAwnA, dAwnB;
    static void DesertMaterials()
    {
        dAdobe = Matte("Desert Adobe", new Color(0.86f, 0.74f, 0.55f));
        dAdobeDark = Matte("Desert Adobe Shade", new Color(0.77f, 0.64f, 0.45f));
        dTurq = Matte("Desert Turquoise", new Color(0.16f, 0.60f, 0.60f));
        dPalm = Matte("Palm Trunk", new Color(0.48f, 0.38f, 0.26f));
        dFrond = Matte("Palm Frond", new Color(0.30f, 0.48f, 0.20f));
        dCamel = Matte("Camel", new Color(0.72f, 0.58f, 0.40f));
        dAwnA = Matte("Souk Awning Saffron", new Color(0.91f, 0.72f, 0.29f));
        dAwnB = Matte("Souk Awning Plum", new Color(0.54f, 0.23f, 0.42f));
    }

    static GameObject Dome(Transform parent, string name, Vector3 centre, float diameter, float height, Material m)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = name; go.transform.SetParent(parent, false);
        go.transform.position = centre; go.transform.localScale = new Vector3(diameter, height * 2f, diameter);
        go.GetComponent<Renderer>().sharedMaterial = m;
        return go;
    }

    static void Bazaar(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer, List<LuminarUsePoint> points)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.15f);
        float W = b.w, D = b.d, H = 6f, t = 0.6f;
        f.Put("Wall Back", new Vector3(0, H / 2, -D / 2 + t / 2), new Vector3(W, H, t), dAdobe, default, true, true);
        foreach (int s in new[] { -1, 1 }) f.Put("Wall Side", new Vector3(s * (W / 2 - t / 2), H / 2, 0), new Vector3(t, H, D), dAdobe, default, true, true);
        foreach (int s in new[] { -1, 1 }) f.Put("Wall Front", new Vector3(s * (W / 4 + 1.0f), H / 2, D / 2 - t / 2), new Vector3(W / 2 - 2.0f, H, t), dAdobe, default, true, true);
        f.Put("Over the Arch", new Vector3(0, H - 1.0f, D / 2 - t / 2), new Vector3(4.0f, 2.0f, t), dAdobe, default, true, true);
        f.Put("Arch Frame", new Vector3(0, 4.1f, D / 2 + 0.02f), new Vector3(4.4f, 0.3f, 0.1f), dTurq, default, false);
        f.Put("Flat Roof", new Vector3(0, H + 0.1f, 0), new Vector3(W, 0.2f, D), dAdobeDark, default, true, true);
        Dome(f.root, "Dome", f.World(new Vector3(0, H, 0)), Mathf.Min(W, D) * 0.8f, Mathf.Min(W, D) * 0.4f, dAdobe);
        f.Put("Dome Finial", new Vector3(0, H + Mathf.Min(W, D) * 0.4f + 0.3f, 0), new Vector3(0.3f, 0.6f, 0.3f), Matte("Look Gold", new Color(0.85f, 0.68f, 0.30f)), default, false);
        for (int k = -1; k <= 1; k++)   // counters of goods inside
        {
            f.Put("Bazaar Counter", new Vector3(k * W * 0.28f, 0.5f, -D * 0.2f), new Vector3(W * 0.2f, 1.0f, 1.4f), vPlank);
            f.Put("Goods", new Vector3(k * W * 0.28f, 1.1f, -D * 0.2f), new Vector3(W * 0.16f, 0.2f, 1.0f), k == 0 ? dAwnB : dAwnA, default, false);
        }
        f.Put("Rug", new Vector3(0, 0.02f, 0.5f), new Vector3(W * 0.5f, 0.03f, D * 0.4f), vRugA, default, false);
        RoomLight(f, new Vector3(0, 4.2f, 0), 12f, 1.2f);
        var dp = DoorPoint(f, new Vector3(0, 0, D / 2 + 0.9f), b.resident, b.lines);
        if (dp != null) { dp.verb = "Talk to"; points.Add(dp); }
        var place = f.root.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 12f;
    }

    static void Souk(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        var t = new GameObject(b.name).transform; t.SetParent(parent, false); t.SetPositionAndRotation(c, Quaternion.Euler(0, b.yaw, 0));
        for (float z = -b.d / 2; z <= b.d / 2 + 0.01f; z += 4f)
        {
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 p = t.TransformPoint(new Vector3(s * (b.w / 2 + 0.3f), 0, z)); p.y = GroundAt(terrain, p);
                Solid("Souk Post", t, p + Vector3.up * 1.7f, new Vector3(0.18f, 3.4f, 0.18f), t.rotation, vTimber);
            }
            if (z < b.d / 2 - 0.1f)
            {
                Vector3 m = t.TransformPoint(new Vector3(0, 0, z + 2f)); m.y = GroundAt(terrain, m);
                var aw = Solid("Awning", t, m + Vector3.up * 3.35f, new Vector3(b.w + 1.2f, 0.05f, 3.9f), t.rotation * Quaternion.Euler(0, 0, (z / 4f) % 2 == 0 ? 3 : -3), ((int)(z / 4f)) % 2 == 0 ? dAwnA : dAwnB);
                Object.DestroyImmediate(aw.GetComponent<Collider>());
                foreach (int s in new[] { -1, 1 })   // goods along the sides
                {
                    Vector3 g = t.TransformPoint(new Vector3(s * (b.w / 2 - 0.4f), 0, z + 2f)); g.y = GroundAt(terrain, g);
                    Solid("Souk Goods", t, g + Vector3.up * 0.4f, new Vector3(0.8f, 0.8f, 2.6f), t.rotation, s > 0 ? vStraw : vCloth);
                }
            }
        }
    }

    static void Tent(Transform parent, VBuilding b, Vector3 c, Terrain terrain, List<LuminarUsePoint> points)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, -1, 0.02f);
        foreach (int s in new[] { -1, 1 })
            f.Put("Tent Side", new Vector3(s * b.w / 4, 1.2f, 0), new Vector3(0.06f, b.w * 0.62f, b.d), Matte("Tent Cloth", new Color(0.36f, 0.26f, 0.20f)), new Vector3(0, 0, -s * 52), true);
        f.Put("Tent Pole", new Vector3(0, 1.3f, 0), new Vector3(0.12f, 2.6f, 0.12f), vTimber);
        f.Put("Tent Rug", new Vector3(0, 0.02f, 0), new Vector3(b.w * 0.6f, 0.03f, b.d - 0.4f), vRugA, default, false);
        var dp = DoorPoint(f, new Vector3(0, 0, b.d / 2 + 0.8f), b.resident, b.lines);
        if (dp != null) { dp.verb = "Call at"; points.Add(dp); }
    }

    static void Pool(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, -1, 0.0f);
        var water = Dome(f.root, "Pool Water", f.World(new Vector3(0, 0.05f, 0)), 1f, 0.02f, vWater);
        water.transform.localScale = new Vector3(b.w, 0.04f, b.d);
        for (int k = 0; k < 16; k++)
        {
            float a = k * Mathf.PI * 2 / 16;
            Vector3 p = new Vector3(Mathf.Cos(a) * b.w / 2, 0.15f, Mathf.Sin(a) * b.d / 2);
            f.Put("Pool Stone", p, new Vector3(1.4f, 0.3f, 0.8f), dAdobeDark, new Vector3(0, -a * Mathf.Rad2Deg + 90, 0), false);
            if (k % 3 == 0 && !b.hot) f.Put("Reeds", p * 0.92f + Vector3.up * 0.5f, new Vector3(0.6f, 1.0f, 0.6f), vGreen, default, false);
        }
        if (b.porch)   // a colonnade round the pool (Bethesda's porches): marble columns, a shaded walk under a stone roof
        {
            CityMaterials();
            float PW = 3.2f, H = 4.2f;
            foreach (int s in new[] { -1, 1 })
            {
                for (float x = -b.w / 2 - PW; x <= b.w / 2 + PW + 0.01f; x += 3.0f)
                {
                    f.Put("Portico Column", new Vector3(x, H / 2, s * (b.d / 2 + 1.0f)), new Vector3(0.5f, H, 0.5f), dMarble);
                }
                for (float z = -b.d / 2 + 1.0f; z <= b.d / 2 - 0.9f; z += 3.0f)
                    f.Put("Portico Column", new Vector3(s * (b.w / 2 + 1.0f), H / 2, z), new Vector3(0.5f, H, 0.5f), dMarble);
                f.Put("Portico Roof", new Vector3(0, H + 0.15f, s * (b.d / 2 + 1.0f + PW / 2)), new Vector3(b.w + 2 * PW + 2.0f, 0.3f, PW + 0.6f), dLimeDark, default, true, true);
                f.Put("Portico Roof", new Vector3(s * (b.w / 2 + 1.0f + PW / 2), H + 0.15f, 0), new Vector3(PW + 0.6f, 0.3f, b.d + 2.0f), dLimeDark, default, true, true);
                f.Put("Portico Walk", new Vector3(0, 0.03f, s * (b.d / 2 + 1.0f + PW / 2)), new Vector3(b.w + 2 * PW + 2.0f, 0.06f, PW), dLimeDark, default, false);
            }
            f.Put("Middle Porch", new Vector3(0, H + 0.15f, 0), new Vector3(1.2f, 0.3f, b.d + 2.0f), dLimeDark, default, false);   // the fifth porch, across the middle
            for (float z = -b.d / 2 + 1.0f; z <= b.d / 2 - 0.9f; z += 3.0f) f.Put("Middle Column", new Vector3(0, H / 2, z), new Vector3(0.45f, H, 0.45f), dMarble);
            var place = f.root.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = Mathf.Max(b.w, b.d);
        }
        if (b.hot)   // the hot spring: steam over the water, a granite arcade along one side
        {
            for (int k = 0; k < 5; k++)
                f.Put("Steam", new Vector3((k - 2) * b.w * 0.15f, 0.8f + (k % 2) * 0.6f, (k % 3 - 1) * b.d * 0.15f), new Vector3(2.4f, 1.2f, 2.4f), Glow("Steam", new Color(0.95f, 0.97f, 1f), 0.2f), default, false);
            for (float x = -b.w / 2; x <= b.w / 2 + 0.01f; x += b.w / 4)
                f.Put("Arcade Pillar", new Vector3(x, 1.6f, -b.d / 2 - 1.2f), new Vector3(0.6f, 3.2f, 0.6f), tStone);
            f.Put("Arcade Roof", new Vector3(0, 3.3f, -b.d / 2 - 1.2f), new Vector3(b.w + 1f, 0.3f, 2.4f), tSlate);
            var place = f.root.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 10f;
        }
    }

    static void Palm(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        float g = GroundAt(terrain, c), h = 8f + (b.name.Length % 4);
        var t = new GameObject(b.name).transform; t.SetParent(parent, false); t.SetPositionAndRotation(new Vector3(c.x, g, c.z), Quaternion.Euler(0, b.yaw, 0));
        for (int k = 0; k < 8; k++)   // a trunk that leans a little as it goes up
        {
            var seg = Solid("Palm Trunk", t, t.position + new Vector3(0, (k + 0.5f) * h / 8, 0) + t.rotation * new Vector3(0, 0, k * k * 0.03f), new Vector3(0.45f - k * 0.02f, h / 8 + 0.05f, 0.45f - k * 0.02f), t.rotation * Quaternion.Euler(k * 1.2f, 0, 0), dPalm);
            if (k > 0) Object.DestroyImmediate(seg.GetComponent<Collider>());
        }
        Vector3 top = t.position + Vector3.up * h + t.rotation * new Vector3(0, 0, 1.9f);
        for (int k = 0; k < 8; k++)
        {
            Quaternion q = t.rotation * Quaternion.Euler(0, k * 45, 0);
            var frond = Solid("Frond", t, top + q * new Vector3(0, -0.4f, 1.6f), new Vector3(0.7f, 0.06f, 3.4f), q * Quaternion.Euler(22, 0, 0), dFrond);
            Object.DestroyImmediate(frond.GetComponent<Collider>());
        }
        var dates = Solid("Dates", t, top + Vector3.down * 0.5f, new Vector3(0.6f, 0.5f, 0.6f), t.rotation, Matte("Dates", new Color(0.45f, 0.20f, 0.12f)));
        Object.DestroyImmediate(dates.GetComponent<Collider>());
    }

    static void Caravanserai(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.05f);
        float W = b.w, D = b.d, H = 3.2f;
        f.Put("Yard Wall", new Vector3(0, H / 2, -D / 2), new Vector3(W, H, 0.6f), dAdobe, default, true, true);
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Yard Wall", new Vector3(s * W / 2, H / 2, 0), new Vector3(0.6f, H, D), dAdobe, default, true, true);
            f.Put("Yard Wall", new Vector3(s * (W / 4 + 1.6f), H / 2, D / 2), new Vector3(W / 2 - 3.2f, H, 0.6f), dAdobe, default, true, true);
            f.Put("Gate Pier", new Vector3(s * 3.0f, H / 2 + 0.6f, D / 2), new Vector3(1.0f, H + 1.2f, 1.0f), dAdobeDark);
        }
        f.Put("Gate Arch", new Vector3(0, H + 0.9f, D / 2), new Vector3(7.0f, 0.6f, 1.0f), dAdobeDark, default, false);
        for (float x = -W / 2 + 2f; x < W / 2 - 1f; x += 3.2f)   // the arcade along the back: shade for the drivers
            f.Put("Arcade Post", new Vector3(x, H / 2, -D / 2 + 3.0f), new Vector3(0.4f, H, 0.4f), dAdobeDark);
        f.Put("Arcade Roof", new Vector3(0, H, -D / 2 + 1.6f), new Vector3(W - 1f, 0.25f, 3.4f), dAdobeDark);
        f.Put("Trough", new Vector3(W / 4, 0.4f, 0), new Vector3(4f, 0.8f, 1.0f), dAdobeDark);
        f.Put("Trough Water", new Vector3(W / 4, 0.78f, 0), new Vector3(3.6f, 0.04f, 0.7f), vWater, default, false);
        for (int k = 0; k < 4; k++) f.Put("Saddle Bags", new Vector3(-W / 2 + 2f + k * 1.4f, 0.3f, -D / 2 + 1.5f), new Vector3(1.0f, 0.6f, 0.7f), k % 2 == 0 ? dAwnA : vCloth, default, false);
    }

    static void Camel(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, 1f, 2.6f, terrain, -1, 0.0f);
        // kneeling: the body low on its folded legs, the hump, the long neck up and the head
        f.Put("Camel Body", new Vector3(0, 0.6f, 0), new Vector3(0.9f, 0.8f, 2.0f), dCamel);
        f.Put("Hump", new Vector3(0, 1.15f, -0.1f), new Vector3(0.7f, 0.5f, 0.8f), dCamel, default, false);
        f.Put("Neck", new Vector3(0, 1.3f, 1.15f), new Vector3(0.3f, 1.2f, 0.35f), dCamel, new Vector3(25, 0, 0), false);
        f.Put("Head", new Vector3(0, 1.85f, 1.55f), new Vector3(0.3f, 0.3f, 0.6f), dCamel, default, false);
        f.Put("Saddle Cloth", new Vector3(0, 1.02f, 0.4f), new Vector3(1.0f, 0.06f, 0.8f), dAwnB, default, false);
    }

    // ---------- Dusthaven's houses (the browser's V369): mud plaster, one to three storeys, each stepped back from the one
    // below so its roof is a terrace you can walk; a ladder up the side wall from the street, another up to the next roof;
    // parapets with a gap where the ladder comes up; wind-catchers; rugs airing on a line; a canvas over a roof; a cloth
    // awning over the turquoise door and a mud bench along the front. Homes keep their rooms (the ground floor). ----------
    static Material dTurqDark, dClay, dVent;
    static void LadderUp(Frame f, Vector3 foot, float yaw, float h)
    {
        Quaternion r = Quaternion.Euler(0, yaw, 0);
        foreach (int s in new[] { -1, 1 }) f.Put("Ladder Rail", foot + r * new Vector3(s * 0.28f, h / 2, 0), new Vector3(0.08f, h, 0.08f), vLogDark, new Vector3(0, yaw, 0), false);
        for (float y = 0.3f; y < h - 0.1f; y += 0.35f) f.Put("Ladder Rung", foot + r * new Vector3(0, y, 0), new Vector3(0.56f, 0.05f, 0.05f), vTimber, new Vector3(0, yaw, 0), false);
        var board = f.Put("Ladder (climb)", foot + r * new Vector3(0, h / 2, 0.07f), new Vector3(0.7f, h, 0.06f), vTimber, new Vector3(0, yaw, 0), true);
        Object.DestroyImmediate(board.GetComponent<MeshRenderer>()); board.isStatic = false;
        board.AddComponent<LuminarClimbable>().ladder = true;
    }

    // a flat roof with a parapet round it (a gap in it: gapSide 'F' front / 'L' / 'R', centred at gapAt along that side)
    static void FlatTop(Frame f, string name, Vector3 centre, float W, float D, char gapSide, float gapAt, Material wallM)
    {
        f.Put(name + " Roof", centre + new Vector3(0, 0.1f, 0), new Vector3(W, 0.2f, D), dAdobeDark, default, true, true);
        float ph = 0.75f, y = centre.y + 0.2f + ph / 2;
        void Run(string side, Vector3 a, Vector3 b, float gap)   // a parapet from a to b (local), split round gap (distance from a)
        {
            Vector3 d = b - a; float L = d.magnitude; Vector3 u = d / L; bool alongX = Mathf.Abs(u.x) > 0.5f;
            var spans = new List<(float, float)>();
            if (gap < 0) spans.Add((0, L)); else { spans.Add((0, Mathf.Max(0, gap - 0.7f))); spans.Add((Mathf.Min(L, gap + 0.7f), L)); }
            foreach (var (s0, s1) in spans)
            {
                if (s1 - s0 < 0.15f) continue;
                Vector3 m = a + u * ((s0 + s1) / 2); m.y = y;
                f.Put("Parapet", m, alongX ? new Vector3(s1 - s0, ph, 0.3f) : new Vector3(0.3f, ph, s1 - s0), wallM, default, true, false);
            }
        }
        float x0 = centre.x - W / 2 + 0.15f, x1 = centre.x + W / 2 - 0.15f, z0 = centre.z - D / 2 + 0.15f, z1 = centre.z + D / 2 - 0.15f;
        Run("F", new Vector3(x0, 0, z1), new Vector3(x1, 0, z1), gapSide == 'F' ? gapAt - x0 : -1);
        Run("B", new Vector3(x0, 0, z0), new Vector3(x1, 0, z0), -1);
        Run("L", new Vector3(x0, 0, z0), new Vector3(x0, 0, z1), gapSide == 'L' ? gapAt - z0 : -1);
        Run("R", new Vector3(x1, 0, z0), new Vector3(x1, 0, z1), gapSide == 'R' ? gapAt - z0 : -1);
        for (int k = 0; k < Mathf.Max(2, Mathf.RoundToInt(W / 1.4f)); k++)   // the ends of the roof beams (vigas) through the front
            f.Put("Viga", new Vector3(centre.x - W / 2 + W * (k + 0.5f) / Mathf.Max(2, Mathf.RoundToInt(W / 1.4f)), centre.y - 0.35f, centre.z + D / 2 + 0.22f), new Vector3(0.2f, 0.2f, 0.45f), vLogDark, default, false);
    }

    static void WindCatcher(Frame f, Vector3 roofCorner)
    {
        float h = 2.8f;
        f.Put("Wind-catcher", roofCorner + new Vector3(0, 0.2f + h / 2, 0), new Vector3(1.3f, h, 1.3f), dAdobe, default, true, false);
        foreach (var (dx, dz) in new[] { (0f, 1f), (1f, 0f), (0f, -1f), (-1f, 0f) })
            for (int k = -1; k <= 1; k++)
                f.Put("Wind Vent", roofCorner + new Vector3(dx * 0.66f + (dz != 0 ? k * 0.32f : 0), 0.2f + h - 0.75f, dz * 0.66f + (dx != 0 ? k * 0.32f : 0)), new Vector3(dz != 0 ? 0.16f : 0.04f, 0.9f, dx != 0 ? 0.16f : 0.04f), dVent, default, false);
        f.Put("Wind-catcher Cap", roofCorner + new Vector3(0, 0.2f + h + 0.1f, 0), new Vector3(1.5f, 0.2f, 1.5f), dAdobeDark, default, false);
    }

    static Transform AdobeHouse(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer, List<LuminarUsePoint> points, out Vector3 porchSeat, out Vector3 door)
    {
        if (dAdobe == null) DesertMaterials();
        if (tStone == null) TownMaterials();
        if (dTurqDark == null) { dTurqDark = Matte("Desert Turquoise Dark", new Color(0.10f, 0.45f, 0.46f)); dClay = Matte("Desert Clay Pot", new Color(0.70f, 0.40f, 0.24f)); dVent = Matte("Wind Vent Dark", new Color(0.18f, 0.13f, 0.09f)); }
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w + 1.4f, b.d + 3f, terrain, wallLayer);
        float W = b.w, D = b.d, H = 4.4f, t = 0.45f, R = H + 0.2f;
        Material wallM = b.name.Length % 3 == 0 ? dAdobe : b.name.Length % 3 == 1 ? Matte("Desert Adobe Pale", new Color(0.90f, 0.80f, 0.62f)) : Matte("Desert Adobe Rose", new Color(0.84f, 0.68f, 0.52f));
        bool inside = b.home != null && b.home.bedrooms != null && b.home.bedrooms.Length > 0;
        float doorX = W * 0.12f;
        const float doorW = 1.5f, doorH = 2.8f;
        f.innerPane = inside ? t + 0.02f : 0f;
        f.Put("Plinth", new Vector3(0, -0.15f, 0), new Vector3(W + 0.3f, 0.5f, D + 0.3f), dAdobeDark);
        f.Put("Wall Back", new Vector3(0, H / 2, -D / 2 + t / 2), new Vector3(W, H, t), wallM, default, true, true);
        if (inside)
        {
            float left = doorX - doorW / 2 + W / 2, right = W / 2 - (doorX + doorW / 2);
            f.Put("Wall Front", new Vector3(-W / 2 + left / 2, H / 2, D / 2 - t / 2), new Vector3(left, H, t), wallM, default, true, true);
            f.Put("Wall Front", new Vector3(W / 2 - right / 2, H / 2, D / 2 - t / 2), new Vector3(right, H, t), wallM, default, true, true);
            f.Put("Wall Over Door", new Vector3(doorX, (doorH + H) / 2, D / 2 - t / 2), new Vector3(doorW, H - doorH, t), wallM, default, true, true);
        }
        else f.Put("Wall Front", new Vector3(0, H / 2, D / 2 - t / 2), new Vector3(W, H, t), wallM, default, true, true);
        foreach (int s in new[] { -1, 1 }) f.Put("Wall Side", new Vector3(s * (W / 2 - t / 2), H / 2, 0), new Vector3(t, H, D), wallM, default, true, true);
        foreach (int s in new[] { -1, 1 }) f.Put("Wall Foot", new Vector3(0, 0.3f, s * (D / 2 + 0.03f)), new Vector3(W + 0.1f, 0.6f, 0.08f), dAdobeDark, default, false);   // the darker band where the sand splashes

        // the storeys above, stepped back so each roof below is a terrace
        int st = Mathf.Clamp(b.storeys, 1, 3);
        string hi = string.IsNullOrEmpty(b.hi) ? "back" : b.hi;
        int ls = b.side > 0 ? 1 : b.side < 0 ? -1 : (b.name.Length % 2 == 0 ? 1 : -1);   // the side the street ladder goes up
        float W2 = hi == "back" ? W : W * 0.6f, D2 = hi == "back" ? D * 0.55f : D;
        Vector3 c2 = new Vector3(hi == "left" ? -W / 2 + W2 / 2 : hi == "right" ? W / 2 - W2 / 2 : 0, R, hi == "back" ? -D / 2 + D2 / 2 : 0);
        if (hi != "back") ls = hi == "left" ? 1 : -1;   // the ladder comes up on the open side
        // the first roof (the terrace), the ladder up to it from the street on the side wall, near the front
        float ladZ = D / 2 - 0.9f;
        FlatTop(f, "Terrace", new Vector3(0, H, 0), W, D, ls < 0 ? 'L' : 'R', ladZ, wallM);
        LadderUp(f, new Vector3(ls * (W / 2 + 0.12f), 0, ladZ), ls > 0 ? 270f : 90f, R + 0.95f);
        Vector3 topCentre = new Vector3(0, R, 0); float topW = W, topD = D;
        if (st >= 2)
        {
            float H2 = 3.2f;
            f.Put("Upper Storey", new Vector3(c2.x, R + H2 / 2, c2.z), new Vector3(W2 - 0.3f, H2, D2 - 0.3f), wallM, default, true, true);
            Vector3 face2 = hi == "back" ? new Vector3(c2.x, R + 1.7f, c2.z + D2 / 2 - 0.15f) : new Vector3(c2.x + (hi == "left" ? W2 / 2 - 0.15f : -W2 / 2 + 0.15f), R + 1.7f, c2.z);
            float faceYaw = hi == "back" ? 0f : hi == "left" ? 90f : -90f;
            Window(f, face2 + (hi == "back" ? new Vector3(-W2 * 0.2f, 0, 0) : new Vector3(0, 0, D2 * 0.25f)), faceYaw, true, false);
            f.Put("Upper Door (painted)", face2 + (hi == "back" ? new Vector3(W2 * 0.18f, -0.55f, 0.03f) : new Vector3(0, -0.55f, -D2 * 0.2f)), hi == "back" ? new Vector3(0.9f, 2.0f, 0.06f) : new Vector3(0.06f, 2.0f, 0.9f), dTurq, default, false);
            float R2 = R + H2 + 0.05f;
            // a ladder up its face from the terrace
            Vector3 lad2 = hi == "back" ? new Vector3(c2.x - W2 / 2 + 0.9f, R, c2.z + D2 / 2 - 0.05f) : new Vector3(c2.x + (hi == "left" ? W2 / 2 - 0.05f : -W2 / 2 + 0.05f), R, c2.z + D2 / 2 - 0.9f);
            LadderUp(f, lad2 + (hi == "back" ? new Vector3(0, 0, 0.14f) : new Vector3(hi == "left" ? 0.14f : -0.14f, 0, 0)), hi == "back" ? 180f : hi == "left" ? 270f : 90f, H2 + 1.0f);
            FlatTop(f, "Upper", new Vector3(c2.x, R2 - 0.2f, c2.z), W2 - 0.3f, D2 - 0.3f, hi == "back" ? 'F' : hi == "left" ? 'R' : 'L', hi == "back" ? lad2.x : lad2.z, wallM);
            topCentre = new Vector3(c2.x, R2, c2.z); topW = W2 - 0.3f; topD = D2 - 0.3f;
            if (st >= 3)
            {
                float H3 = 3.0f, W3 = topW * 0.55f, D3 = topD;
                bool east = b.h3 != "W";
                Vector3 c3 = new Vector3(topCentre.x + (east ? topW / 2 - W3 / 2 : -topW / 2 + W3 / 2), R2, topCentre.z);
                f.Put("Top Storey", new Vector3(c3.x, R2 + H3 / 2, c3.z), new Vector3(W3 - 0.3f, H3, D3 - 0.3f), wallM, default, true, true);
                Window(f, new Vector3(c3.x, R2 + 1.6f, c3.z + (D3 - 0.3f) / 2), 0, true, false);
                FlatTop(f, "Top", new Vector3(c3.x, R2 + H3 - 0.15f, c3.z), W3 - 0.3f, D3 - 0.3f, 'X', 0, wallM);
                topCentre = new Vector3(c3.x, R2 + H3 + 0.05f, c3.z); topW = W3 - 0.3f; topD = D3 - 0.3f;
            }
        }
        if (b.wc) WindCatcher(f, new Vector3(topCentre.x + (topW / 2 - 0.9f) * (ls > 0 ? -1 : 1), topCentre.y - 0.2f, topCentre.z - topD / 2 + 0.9f));
        // the terrace: rugs airing on a line, or a canvas against the sun, and a few pots
        float tz = hi == "back" ? (D / 2 + (-D / 2 + D2)) / 2 : 0f, tx = hi == "left" ? W / 2 - (W - W2) / 2 : hi == "right" ? -W / 2 + (W - W2) / 2 : 0f;
        if (b.rugs)
        {
            foreach (int s in new[] { -1, 1 }) f.Put("Line Pole", new Vector3(tx + s * 1.6f, R + 0.9f, tz), new Vector3(0.08f, 1.8f, 0.08f), vTimber, default, false);
            f.Put("Line", new Vector3(tx, R + 1.75f, tz), new Vector3(3.2f, 0.03f, 0.03f), vTimber, default, false);
            f.Put("Rug", new Vector3(tx - 0.7f, R + 1.15f, tz), new Vector3(1.2f, 1.2f, 0.04f), vRugA, default, false);
            f.Put("Rug", new Vector3(tx + 0.7f, R + 1.2f, tz), new Vector3(1.1f, 1.1f, 0.04f), dAwnB, default, false);
        }
        if (b.roofTent)
        {
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) f.Put("Canopy Pole", new Vector3(tx + sx * 1.3f, R + 1.1f, tz + sz * 0.9f), new Vector3(0.08f, 2.2f, 0.08f), vTimber, default, false);
            f.Put("Canopy", new Vector3(tx, R + 2.2f, tz), new Vector3(2.9f, 0.06f, 2.1f), Matte("Tent Cloth", new Color(0.36f, 0.26f, 0.20f)), new Vector3(0, 0, 4), false);
        }
        f.Put("Roof Pot", new Vector3(tx + 1.0f * -ls, R + 0.3f, tz + 0.3f), new Vector3(0.45f, 0.6f, 0.45f), dClay, default, false);
        // the front: a cloth awning on two poles over the turquoise door, a mud bench, clay pots
        Material awn = b.name.Length % 2 == 0 ? dAwnA : dAwnB;
        f.Put("Door Awning", new Vector3(doorX, 3.15f, D / 2 + 0.9f), new Vector3(2.6f, 0.06f, 1.8f), awn, new Vector3(-12, 0, 0), false);
        foreach (int s in new[] { -1, 1 }) f.Put("Awning Pole", new Vector3(doorX + s * 1.2f, 1.45f, D / 2 + 1.7f), new Vector3(0.08f, 2.9f, 0.08f), vTimber, default, false);
        f.Put("Door Frame", new Vector3(doorX, doorH + 0.12f, D / 2 + 0.03f), new Vector3(doorW + 0.3f, 0.2f, 0.1f), dTurq, default, false);
        float benchX = -ls * (W * 0.3f);
        f.Put("Mud Bench", new Vector3(benchX, 0.22f, D / 2 + 0.35f), new Vector3(1.8f, 0.45f, 0.6f), dAdobeDark);
        f.Put("Doorstep", new Vector3(doorX, -0.05f, D / 2 + 0.8f), new Vector3(2.2f, 0.12f, 1.4f), dAdobeDark);
        foreach (var (px, ps) in new[] { (doorX - 1.3f * ls, 0.5f), (doorX - 1.65f * ls, 0.38f) })
            f.Put("Clay Pot", new Vector3(px, ps / 2, D / 2 + 1.0f), new Vector3(ps, ps, ps), dClay, default, false);
        if (inside) SwingDoor(f, new Vector3(doorX, 0, D / 2 - t / 2), doorW, doorH, t);
        else f.Put("Door", new Vector3(doorX, 1.4f, D / 2 + 0.03f), new Vector3(1.45f, 2.8f, 0.08f), dTurq, default, false);
        Window(f, new Vector3(-W * 0.28f, 2.1f, D / 2), 0, true, false);
        if (W > 5.4f) Window(f, new Vector3(W * 0.38f, 2.3f, D / 2), 0, true, false);
        Window(f, new Vector3(0, 2.1f, -D / 2), 180, false, false);
        Window(f, new Vector3(-ls * W / 2, 2.1f, 0), -ls * 90, true, false);
        porchSeat = f.World(new Vector3(benchX, 0.47f, D / 2 + 0.35f));
        door = f.World(new Vector3(doorX, 0, D / 2 + 0.9f));
        if (inside) Interior(f, b, W, D, H, t, 4.17f, points, doorX);
        else { var dp = DoorPoint(f, new Vector3(doorX, 0, D / 2 + 1.0f), b.resident, b.lines); if (dp != null) points.Add(dp); }
        return f.root;
    }

    // a courtyard beside a house: mud walls with a gate in the front, a palm, a little well, jars in the shade
    static void Court(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer)
    {
        if (dAdobe == null) DesertMaterials();
        if (dClay == null) { dTurqDark = Matte("Desert Turquoise Dark", new Color(0.10f, 0.45f, 0.46f)); dClay = Matte("Desert Clay Pot", new Color(0.70f, 0.40f, 0.24f)); dVent = Matte("Wind Vent Dark", new Color(0.18f, 0.13f, 0.09f)); }
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.04f);
        float W = b.w, D = b.d, H = 2.3f, g = 2.2f;
        f.Put("Court Wall", new Vector3(0, H / 2, -D / 2), new Vector3(W, H, 0.4f), dAdobe, default, true, true);
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Court Wall", new Vector3(s * W / 2, H / 2, 0), new Vector3(0.4f, H, D), dAdobe, default, true, true);
            f.Put("Court Wall", new Vector3(s * (W / 4 + g / 4), H / 2, D / 2), new Vector3(W / 2 - g / 2, H, 0.4f), dAdobe, default, true, true);
            f.Put("Gate Pier", new Vector3(s * (g / 2 + 0.2f), H / 2 + 0.3f, D / 2), new Vector3(0.5f, H + 0.6f, 0.55f), dAdobeDark);
            f.Put("Gate Leaf (open)", new Vector3(s * (g / 2 - 0.1f), 1.0f, D / 2 - 0.55f), new Vector3(0.08f, 2.0f, 1.0f), dTurq, default, false);
        }
        f.Put("Gate Lintel", new Vector3(0, H + 0.45f, D / 2), new Vector3(g + 1.0f, 0.3f, 0.55f), dAdobeDark, default, false);
        f.Put("Court Floor", new Vector3(0, 0.02f, 0), new Vector3(W - 0.6f, 0.04f, D - 0.6f), dAdobeDark, default, false);
        for (int k = 0; k < 8; k++)   // the little well
        { float a = k * 45f; f.Put("Well Stone", Quaternion.Euler(0, a, 0) * new Vector3(0, 0.35f, 0.65f) + new Vector3(W * 0.22f, 0, -D * 0.1f), new Vector3(0.55f, 0.7f, 0.22f), dAdobeDark, new Vector3(0, a, 0)); }
        f.Put("Well Water", new Vector3(W * 0.22f, 0.5f, -D * 0.1f), new Vector3(1.1f, 0.04f, 1.1f), vWater, default, false);
        for (int k = 0; k < 3; k++) f.Put("Water Jar", new Vector3(-W / 2 + 0.7f + k * 0.55f, 0.35f, -D / 2 + 0.6f), new Vector3(0.45f, 0.7f, 0.45f), dClay);
        var palm = new VBuilding { name = b.name + " Palm", yaw = b.yaw + 40f };
        Palm(f.root, palm, f.World(new Vector3(-W * 0.22f, 0, D * 0.05f)), terrain);
    }

    // an arch over the street: two thick piers, a walk over the top with a crenellated parapet, a band of blue tile
    static void TownArch(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer)
    {
        if (dAdobe == null) DesertMaterials();
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.0f);
        float W = b.w, D = Mathf.Max(1.6f, b.d), H = 5.2f, P = 1.8f;
        foreach (int s in new[] { -1, 1 })
            f.Put("Arch Pier", new Vector3(s * (W / 2 - P / 2), H / 2, 0), new Vector3(P, H, D), dAdobe, default, true, true);
        f.Put("Arch Span", new Vector3(0, H + 0.6f, 0), new Vector3(W, 1.2f, D), dAdobe, default, true, true);
        for (int k = 0; k < 4; k++)   // the curve of the arch: stepped haunches out from each pier
            foreach (int s in new[] { -1, 1 })
            { float w = 1.6f - k * 0.4f; f.Put("Arch Haunch", new Vector3(s * (W / 2 - P - w / 2), H - 0.15f - k * 0.3f, 0), new Vector3(w, 0.3f, D), dAdobe, default, false); }
        f.Put("Tile Band", new Vector3(0, H + 0.6f, D / 2 + 0.02f), new Vector3(W - 0.4f, 0.3f, 0.04f), Matte("Blue Tile", new Color(0.18f, 0.40f, 0.52f)), default, false);
        for (float x = -W / 2 + 0.3f; x <= W / 2 - 0.2f; x += 0.9f)
            foreach (int s in new[] { -1, 1 }) f.Put("Merlon", new Vector3(x, H + 1.45f, s * (D / 2 - 0.15f)), new Vector3(0.45f, 0.5f, 0.3f), dAdobe, default, false);
        Lantern(f, new Vector3(0, H - 1.0f, D / 2 + 0.2f));
    }

    static void Cactus(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, 1f, 1f, terrain, -1, 0.0f);
        Material m = Matte("Cactus", new Color(0.33f, 0.50f, 0.30f));
        float h = 1.4f + (b.name.Length % 3) * 0.4f;
        f.Put("Cactus", new Vector3(0, h / 2, 0), new Vector3(0.4f, h, 0.4f), m);
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Cactus Arm", new Vector3(s * 0.38f, h * 0.45f, 0), new Vector3(0.45f, 0.22f, 0.22f), m, default, false);
            f.Put("Cactus Arm", new Vector3(s * 0.55f, h * 0.45f + 0.35f * (s > 0 ? 1.2f : 0.8f), 0), new Vector3(0.22f, 0.7f, 0.22f), m, default, false);
        }
    }

    static void Jugs(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        if (dClay == null) { dTurqDark = Matte("Desert Turquoise Dark", new Color(0.10f, 0.45f, 0.46f)); dClay = Matte("Desert Clay Pot", new Color(0.70f, 0.40f, 0.24f)); dVent = Matte("Wind Vent Dark", new Color(0.18f, 0.13f, 0.09f)); }
        Frame f = MakeFrame(parent, b.name, c, b.yaw, 1.2f, 1.2f, terrain, -1, 0.0f);
        for (int k = 0; k < 4; k++)
        {
            Vector3 p = Quaternion.Euler(0, k * 90 + 20, 0) * new Vector3(0, 0, 0.35f + (k % 2) * 0.12f);
            float h = 0.8f - (k % 2) * 0.25f;
            f.Put("Water Jug", p + Vector3.up * h / 2, new Vector3(0.42f, h, 0.42f), dClay, default, k == 0);
            f.Put("Jug Neck", p + Vector3.up * (h + 0.07f), new Vector3(0.18f, 0.14f, 0.18f), dClay, default, false);
        }
    }

    // ---------- the walled city (Zak, Dec 2026: "a walled bazaar market city, the desert fortress filled with trade and goods",
    // after Jerusalem and Constantinople under Christian rule) ----------
    static Material dLime, dLimeDark, dMarble, dSpice;
    static void CityMaterials()
    {
        if (dAdobe == null) DesertMaterials();
        if (dClay == null) { dTurqDark = Matte("Desert Turquoise Dark", new Color(0.10f, 0.45f, 0.46f)); dClay = Matte("Desert Clay Pot", new Color(0.70f, 0.40f, 0.24f)); dVent = Matte("Wind Vent Dark", new Color(0.18f, 0.13f, 0.09f)); }
        if (dLime != null) return;
        dLime = Matte("Jerusalem Stone", new Color(0.86f, 0.75f, 0.56f));
        dLimeDark = Matte("Jerusalem Stone Shade", new Color(0.70f, 0.59f, 0.43f));
        dMarble = Matte("Column Marble", new Color(0.90f, 0.88f, 0.82f));
    }
    static bool InCut(VBuilding b, float z, float half = 3.2f)
    {
        if (b.cuts == null) return false;
        foreach (float c in b.cuts) if (Mathf.Abs(z - c) < half) return true;
        return false;
    }

    // a shopfront in a wall: a dark opening, a shutter propped up over it, goods out in front on a mat
    static void Shopfront(Frame f, Vector3 at, float yaw, int seed)
    {
        Quaternion q = Quaternion.Euler(0, yaw, 0);
        f.Put("Shop Opening", at + q * new Vector3(0, 1.3f, 0.02f), new Vector3(2.0f, 2.4f, 0.06f), dVent, new Vector3(0, yaw, 0), false);
        f.Put("Shop Shutter", at + q * new Vector3(0, 2.75f, 0.45f), new Vector3(2.2f, 0.06f, 1.0f), seed % 3 == 0 ? dTurq : seed % 3 == 1 ? dAwnA : dAwnB, new Vector3(-20, yaw, 0), false);
        f.Put("Shop Mat", at + q * new Vector3(0, 0.02f, 1.0f), new Vector3(2.0f, 0.03f, 1.2f), vRugA, new Vector3(0, yaw, 0), false);
        switch (seed % 4)
        {
            case 0: for (int k = 0; k < 3; k++) f.Put("Sack of Grain", at + q * new Vector3(-0.6f + k * 0.6f, 0.28f, 1.0f), new Vector3(0.5f, 0.55f, 0.45f), vCloth, new Vector3(0, yaw + k * 20, 0), false); break;
            case 1: for (int k = 0; k < 3; k++) f.Put("Jar", at + q * new Vector3(-0.6f + k * 0.6f, 0.35f, 1.0f), new Vector3(0.4f, 0.7f, 0.4f), dClay, new Vector3(0, yaw, 0), false); break;
            case 2: f.Put("Bolts of Cloth", at + q * new Vector3(0, 0.3f, 1.0f), new Vector3(1.6f, 0.6f, 0.6f), seed % 2 == 0 ? dAwnB : dTurq, new Vector3(0, yaw, 0), false); break;
            default: f.Put("Copper Pots", at + q * new Vector3(0, 0.25f, 1.0f), new Vector3(1.2f, 0.5f, 0.6f), Matte("Copper", new Color(0.72f, 0.42f, 0.24f)), new Vector3(0, yaw, 0), false); break;
        }
    }

    // the Cardo: a colonnaded street (Jerusalem's, Constantinople's Mese): marble columns down both sides carrying a
    // portico roof, and behind it the shops, a door to every bay; gaps where the cross-streets come in
    static void Cardo(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer)
    {
        CityMaterials();
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.02f);
        float W = b.w, L = b.d, P = 3.2f, H = 4.6f, bay = 3.4f;
        int n = Mathf.Max(2, Mathf.RoundToInt(L / bay)); bay = L / n;
        foreach (int s in new[] { -1, 1 })
        {
            float xc = s * (W / 2 - P), xw = s * (W / 2 - 0.3f);
            for (int k = 0; k <= n; k++)
            {
                float z = -L / 2 + k * bay;
                if (InCut(b, z, 2.6f)) continue;
                f.Put("Column", new Vector3(xc, H / 2, z), new Vector3(0.55f, H, 0.55f), dMarble);
                f.Put("Column Base", new Vector3(xc, 0.15f, z), new Vector3(0.8f, 0.3f, 0.8f), dLimeDark, default, false);
                f.Put("Capital", new Vector3(xc, H - 0.15f, z), new Vector3(0.8f, 0.3f, 0.8f), dLimeDark, default, false);
            }
            for (int k = 0; k < n; k++)
            {
                float z = -L / 2 + (k + 0.5f) * bay;
                if (InCut(b, z)) continue;
                f.Put("Portico Roof", new Vector3(s * (W / 2 - P / 2), H + 0.15f, z), new Vector3(P + 0.6f, 0.3f, bay + 0.02f), dLimeDark, default, true, true);
                f.Put("Architrave", new Vector3(xc, H + 0.45f, z), new Vector3(0.7f, 0.5f, bay + 0.02f), dLime, default, false);
                f.Put("Shop Wall", new Vector3(xw, (H + 1.4f) / 2, z), new Vector3(0.6f, H + 1.4f, bay + 0.02f), dLime, default, true, true);
                Shopfront(f, new Vector3(xw - s * 0.31f, 0, z), s > 0 ? -90f : 90f, k + (s > 0 ? 7 : 0) + b.name.Length);
                f.Put("Portico Floor", new Vector3(s * (W / 2 - P / 2), 0.02f, z), new Vector3(P, 0.04f, bay), dLimeDark, default, false);
            }
        }
        for (float z = -L / 2 + 4f; z < L / 2; z += 9f) Lantern(f, new Vector3(-(W / 2 - P) + 0.35f, H - 0.9f, z));
        var place = f.root.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = Mathf.Max(W, L) / 2;
    }

    // the covered bazaar (Constantinople's Grand Bazaar): a vaulted street under a row of little domes, shops in niches down
    // both sides, light falling through the crown of each dome, lamps on chains; open at both ends and where streets cross
    static void Arcade(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer)
    {
        CityMaterials();
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.04f);
        float W = b.w, L = b.d, H = 6.2f, bay = W;
        int n = Mathf.Max(1, Mathf.RoundToInt(L / bay)); bay = L / n;
        for (int k = 0; k < n; k++)
        {
            float z = -L / 2 + (k + 0.5f) * bay;
            bool cut = InCut(b, z, bay / 2);
            foreach (int s in new[] { -1, 1 })
            {
                if (!cut)
                {
                    f.Put("Bazaar Wall", new Vector3(s * (W / 2 - 0.35f), H / 2, z), new Vector3(0.7f, H, bay + 0.02f), dLime, default, true, true);
                    Shopfront(f, new Vector3(s * (W / 2 - 0.71f), 0, z), s > 0 ? -90f : 90f, k * 2 + (s > 0 ? 1 : 0));
                }
                f.Put("Arch Pier", new Vector3(s * (W / 2 - 0.45f), H / 2, z - bay / 2), new Vector3(0.9f, H, 0.9f), dLimeDark);
            }
            f.Put("Transverse Arch", new Vector3(0, H - 0.3f, z - bay / 2), new Vector3(W, 0.6f, 0.9f), dLimeDark, default, false);
            f.Put("Vault", new Vector3(0, H + 0.15f, z), new Vector3(W, 0.3f, bay + 0.02f), dLime, default, true, true);
            Dome(f.root, "Bazaar Dome", f.World(new Vector3(0, H + 0.25f, z)), W * 0.72f, W * 0.3f, dLime);
            var eye = f.Put("Light from the Dome", new Vector3(0, H + 0.2f, z), new Vector3(0.8f, 0.05f, 0.8f), Glow("Window Sun", new Color(1f, 0.86f, 0.55f), 1.4f), default, false);
            f.Put("Lamp Chain", new Vector3(0, H - 1.0f, z), new Vector3(0.04f, 2.0f, 0.04f), vIron, default, false);
            var lamp = Flame(f.root, Vector3.zero, 0.12f, 9f); lamp.transform.position = f.World(new Vector3(0, H - 2.1f, z));
        }
        f.Put("End Arch", new Vector3(0, H - 0.3f, L / 2), new Vector3(W, 0.6f, 0.9f), dLimeDark, default, false);
        foreach (int s in new[] { -1, 1 }) f.Put("Arch Pier", new Vector3(s * (W / 2 - 0.45f), H / 2, L / 2), new Vector3(0.9f, H, 0.9f), dLimeDark);
        f.Put("Bazaar Floor", new Vector3(0, 0.02f, 0), new Vector3(W - 1.4f, 0.04f, L), dLimeDark, default, false);
        var place = f.root.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = Mathf.Max(W, L) / 2;
    }

    // the citadel by the west gate (Jerusalem's Tower of David): a square keep of great blocks, a batter at its foot, arrow
    // slits, crenels, a smaller tower on top with a bell and the cross; the captain at its door
    static void Citadel(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer, List<LuminarUsePoint> points)
    {
        CityMaterials();
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.1f);
        float W = b.w, D = b.d, H = 17f;
        f.Put("Citadel", new Vector3(0, H / 2, 0), new Vector3(W, H, D), dLime, default, true, true);
        f.Put("Batter", new Vector3(0, 1.2f, 0), new Vector3(W + 1.2f, 2.4f, D + 1.2f), dLimeDark, new Vector3(0, 0, 0), true, true);
        f.Put("Citadel Band", new Vector3(0, H - 1.0f, 0), new Vector3(W + 0.3f, 0.35f, D + 0.3f), dLimeDark, default, false);
        foreach (int s in new[] { -1, 1 })
        {
            for (float x = -W / 2 + 0.6f; x < W / 2 - 0.3f; x += 1.6f)
            {
                f.Put("Merlon", new Vector3(x, H + 0.6f, s * (D / 2 - 0.25f)), new Vector3(0.8f, 1.2f, 0.5f), dLime, default, false);
                f.Put("Merlon", new Vector3(s * (W / 2 - 0.25f), H + 0.6f, x * D / W), new Vector3(0.5f, 1.2f, 0.8f), dLime, default, false);
            }
            for (float y = 5f; y < H - 2f; y += 4f)
            {
                f.Put("Arrow Slit", new Vector3(s * W * 0.25f, y, D / 2 + 0.02f), new Vector3(0.2f, 1.4f, 0.06f), dVent, default, false);
                f.Put("Arrow Slit", new Vector3(s * (W / 2 + 0.02f), y, 0), new Vector3(0.06f, 1.4f, 0.2f), dVent, default, false);
            }
        }
        float w2 = W * 0.42f;
        f.Put("Upper Tower", new Vector3(W * 0.18f, H + 3.5f, -D * 0.18f), new Vector3(w2, 7f, w2), dLime, default, true, true);
        foreach (var (dx, dz) in new[] { (0f, 1f), (1f, 0f), (0f, -1f), (-1f, 0f) })
            f.Put("Belfry", new Vector3(W * 0.18f + dx * (w2 / 2 + 0.02f), H + 5.4f, -D * 0.18f + dz * (w2 / 2 + 0.02f)), new Vector3(dz != 0 ? 1.2f : 0.06f, 1.8f, dx != 0 ? 1.2f : 0.06f), dVent, default, false);
        Dome(f.root, "Tower Dome", f.World(new Vector3(W * 0.18f, H + 7f, -D * 0.18f)), w2 * 0.9f, w2 * 0.45f, dLime);
        Material gold = Matte("Look Gold", new Color(0.85f, 0.68f, 0.30f));
        f.Put("Cross Upright", new Vector3(W * 0.18f, H + 7f + w2 * 0.45f + 0.8f, -D * 0.18f), new Vector3(0.16f, 1.6f, 0.16f), gold, default, false);
        f.Put("Cross Arm", new Vector3(W * 0.18f, H + 7f + w2 * 0.45f + 1.0f, -D * 0.18f), new Vector3(0.9f, 0.16f, 0.16f), gold, default, false);
        f.Put("Citadel Door", new Vector3(0, 1.8f, D / 2 + 0.62f), new Vector3(2.4f, 3.6f, 0.1f), vDoor, default, false);
        f.Put("Door Arch", new Vector3(0, 3.8f, D / 2 + 0.66f), new Vector3(3.0f, 0.4f, 0.14f), dLimeDark, default, false);
        ArmsCloth(f.root, new Vector3(0, 8f, D / 2 + 0.7f), Quaternion.identity, 2.2f, 3.2f, villageNow, 6f);
        var dp = DoorPoint(f, new Vector3(0, 0, D / 2 + 1.8f), b.resident, b.lines);
        if (dp != null) { dp.verb = "Knock at"; points.Add(dp); }
        var place = f.root.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = Mathf.Max(W, D);
    }

    // a spice-seller's table: cones of spice heaped up, saffron and paprika and cumin and turmeric, sacks behind
    static void Spices(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        CityMaterials();
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, -1, 0.04f);
        f.Put("Spice Table", new Vector3(0, 0.4f, 0), new Vector3(b.w, 0.8f, b.d), vPlank);
        Color[] cols = { new Color(0.93f, 0.62f, 0.12f), new Color(0.72f, 0.18f, 0.10f), new Color(0.55f, 0.36f, 0.18f), new Color(0.95f, 0.80f, 0.18f), new Color(0.38f, 0.50f, 0.22f), new Color(0.40f, 0.20f, 0.30f) };
        int n = Mathf.Max(3, Mathf.RoundToInt(b.w / 0.55f));
        for (int k = 0; k < n; k++)
        {
            Material m = Matte("Spice " + (k % cols.Length), cols[(k + b.name.Length) % cols.Length]);
            Dome(f.root, "Spice Heap", f.World(new Vector3(-b.w / 2 + (k + 0.5f) * b.w / n, 0.8f, 0.1f)), 0.45f, 0.35f, m);
        }
        for (int k = 0; k < 3; k++) f.Put("Spice Sack", new Vector3(-b.w / 3 + k * b.w / 3, 0.3f, -b.d / 2 - 0.4f), new Vector3(0.5f, 0.6f, 0.45f), vCloth, new Vector3(0, k * 25, 0), false);
        foreach (int s in new[] { -1, 1 }) f.Put("Shade Pole", new Vector3(s * b.w / 2, 1.3f, -b.d / 2 - 0.2f), new Vector3(0.08f, 2.6f, 0.08f), vTimber, default, false);
        f.Put("Shade", new Vector3(0, 2.55f, 0.1f), new Vector3(b.w + 0.6f, 0.05f, b.d + 1.2f), b.name.Length % 2 == 0 ? dAwnA : dAwnB, new Vector3(-10, 0, 0), false);
    }

    // a rug-seller's rack: rugs hung over a bar, more in a stack
    static void RugRack(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        CityMaterials();
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, -1, 0.04f);
        foreach (int s in new[] { -1, 1 }) f.Put("Rack Post", new Vector3(s * b.w / 2, 1.3f, 0), new Vector3(0.12f, 2.6f, 0.12f), vTimber);
        f.Put("Rack Bar", new Vector3(0, 2.5f, 0), new Vector3(b.w + 0.2f, 0.1f, 0.1f), vTimber, default, false);
        Material[] rugs = { vRugA, dAwnB, dTurq, dAwnA };
        int n = Mathf.Max(2, Mathf.RoundToInt(b.w / 1.3f));
        for (int k = 0; k < n; k++)
        {
            float x = -b.w / 2 + (k + 0.5f) * b.w / n;
            f.Put("Hanging Rug", new Vector3(x, 1.5f, 0.05f), new Vector3(b.w / n - 0.12f, 1.9f, 0.04f), rugs[(k + b.name.Length) % rugs.Length], default, false);
            f.Put("Rug Border", new Vector3(x, 1.5f, 0.08f), new Vector3(b.w / n - 0.5f, 1.4f, 0.02f), rugs[(k + b.name.Length + 2) % rugs.Length], default, false);
        }
        for (int k = 0; k < 4; k++) f.Put("Rolled Rug", new Vector3(-b.w / 4, 0.15f + k * 0.18f, 0.9f), new Vector3(b.w * 0.45f, 0.16f, 1.6f - k * 0.2f), rugs[k % rugs.Length], default, false);
    }
}
