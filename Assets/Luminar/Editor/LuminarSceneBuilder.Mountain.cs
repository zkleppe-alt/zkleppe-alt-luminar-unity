using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

// Menu 6, the mountain pieces (Crystalpeak first; simple art): a raised platform with its retaining wall and steps (the
// terrain generator has raised the ground), terraces of crops behind their dry-stone walls, and the falls: snowmelt off
// the cliff into a pool, a cave behind the falling water. Granite houses are cottages in the "granite" style; the
// cathedral is the chapel in the "cathedral" style (a taller tower); a pool with "hot" steams.
public static partial class LuminarSceneBuilder
{
    static void Platform(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        float top = GroundAt(terrain, c);
        var t = new GameObject(b.name).transform; t.SetParent(parent, false); t.SetPositionAndRotation(new Vector3(c.x, top, c.z), Quaternion.Euler(0, b.yaw, 0));
        var f = new Frame { root = t, floor = top };
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Retaining Wall", new Vector3(s * b.w / 2, -1.2f, 0), new Vector3(0.8f, 3.0f, b.d), tStone);
            f.Put("Retaining Wall", new Vector3(0, -1.2f, s * b.d / 2), new Vector3(b.w, 3.0f, 0.8f), tStone);
            f.Put("Coping", new Vector3(s * b.w / 2, 0.35f, 0), new Vector3(1.0f, 0.3f, b.d), tStoneDark, default, false);
        }
        float below = top - GroundAt(terrain, t.TransformPoint(new Vector3(0, 0, b.d / 2 + 8f)));   // how far down the steps must go
        int steps = Mathf.Clamp(Mathf.CeilToInt(below / 0.28f), 3, 40);
        for (int k = 0; k < steps; k++)   // the steps up from the plaza, out of its front
            f.Put("Platform Step", new Vector3(0, -0.15f - k * 0.28f - 0.6f, b.d / 2 + 0.4f + k * 0.4f), new Vector3(6f, 1.5f, 0.5f), tStoneDark);
    }

    static void Terrace(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        float top = GroundAt(terrain, c);
        var t = new GameObject(b.name).transform; t.SetParent(parent, false); t.SetPositionAndRotation(new Vector3(c.x, top, c.z), Quaternion.Euler(0, b.yaw, 0));
        var f = new Frame { root = t, floor = top };
        f.Put("Terrace Wall", new Vector3(0, -1.6f, b.d / 2), new Vector3(b.w, 3.6f, 0.7f), tStoneDark);   // its downhill face
        for (float x = -b.w / 2 + 0.8f; x < b.w / 2; x += 1.1f)
            f.Put(b.name.EndsWith("1") || b.name.EndsWith("2") ? "Potatoes" : "Barley", new Vector3(x, 0.25f, 0), new Vector3(0.5f, 0.45f, b.d - 1.6f),
                b.name.EndsWith("1") || b.name.EndsWith("2") ? vGreen : vStraw, default, false);
    }

    static void Falls(Transform parent, VBuilding b, Vector3 c, Terrain terrain, List<LuminarUsePoint> points)
    {
        float g = GroundAt(terrain, c);
        var t = new GameObject(b.name).transform; t.SetParent(parent, false); t.SetPositionAndRotation(new Vector3(c.x, g, c.z), Quaternion.Euler(0, b.yaw, 0));
        var f = new Frame { root = t, floor = g };
        Material fall = Glow("Falling Water", new Color(0.80f, 0.90f, 1.0f), 0.4f);
        const float H = 18f;
        f.Put("Cliff", new Vector3(0, H / 2 - 1f, -3.5f), new Vector3(b.w + 10f, H + 2f, 3f), Matte("Mountain Rock", new Color(0.46f, 0.47f, 0.50f)));
        f.Put("Cave Mouth", new Vector3(0, 1.8f, -1.9f), new Vector3(3.2f, 3.6f, 0.2f), tDark != null ? tDark : vGlass, default, false);
        f.Put("Cave Floor", new Vector3(0, 0.05f, -1.2f), new Vector3(3.2f, 0.1f, 1.8f), tStoneDark);
        var sheet = Solid("Falling Water", t, f.World(new Vector3(0, H / 2, 0.4f)), new Vector3(b.w * 0.6f, H, 0.15f), t.rotation, fall);
        Object.DestroyImmediate(sheet.GetComponent<Collider>());   // you walk in under it
        f.Put("Falls Pool", new Vector3(0, 0.03f, 2.6f), new Vector3(b.w, 0.06f, 4f), vWater, default, false);
        f.Put("Spray", new Vector3(0, 0.6f, 1.4f), new Vector3(b.w * 0.7f, 1.2f, 1.6f), Glow("Spray", new Color(0.9f, 0.95f, 1f), 0.25f), default, false);
        var glow = new GameObject("Blue Light").AddComponent<Light>();
        glow.transform.SetParent(t, false); glow.transform.localPosition = new Vector3(0, 1.6f, -2.6f);
        glow.type = LightType.Point; glow.range = 6f; glow.intensity = 1.4f; glow.color = new Color(0.5f, 0.75f, 1f); glow.shadows = LightShadows.None;
        var u = new GameObject("The Cave").AddComponent<LuminarUsePoint>();
        u.transform.SetParent(t, false); u.transform.localPosition = new Vector3(0, 0, -0.6f);
        u.action = LuminarUsePoint.ActionKind.Talk; u.label = b.name; u.verb = "Look into"; u.speaker = b.name; u.reach = 2.6f;
        u.lines = b.lines != null && b.lines.Length > 0 ? b.lines : new[] { "A cave behind the falling water." };
        points.Add(u);
        var place = t.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 10f;
    }
}

public static partial class LuminarSceneBuilder
{
    // A flight of stone steps from h0 at its back to h1 at its front (heights above the village), down a cliff or a bank
    static void Stairs(Transform parent, VBuilding b, Vector3 c)
    {
        var t = new GameObject(b.name).transform; t.SetParent(parent, false);
        t.SetPositionAndRotation(new Vector3(c.x, villageCentre.y, c.z), Quaternion.Euler(0, b.yaw, 0));
        var f = new Frame { root = t, floor = villageCentre.y };
        float drop = b.h0 - b.h1;
        int n = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(drop) / 0.3f));
        float run = b.d / n;
        for (int k = 0; k < n; k++)
        {
            float y = b.h0 - (k + 1) * drop / n, z = -b.d / 2 + (k + 0.5f) * run;
            f.Put("Step", new Vector3(0, y - 0.15f - 0.6f, z), new Vector3(b.w, 0.3f + 1.2f, run + 0.02f), tStoneDark);
            if (k % 4 == 0)
                foreach (int s in new[] { -1, 1 })
                    f.Put("Stair Wall", new Vector3(s * (b.w / 2 + 0.25f), y + 0.3f, z), new Vector3(0.5f, 1.6f, run * 4f), tStone, default, true);
        }
    }
}
