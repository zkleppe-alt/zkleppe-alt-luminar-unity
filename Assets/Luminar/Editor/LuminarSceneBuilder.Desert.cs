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
}
