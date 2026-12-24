using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

// Menu 6, the burnt quarter's pieces (Ashfield first; simple art): ruins (broken stone shells, charred beams, ash drifted
// in), chimneys standing alone, the old bell tower (a burnt shell with a stone stair round its outside to its broken top),
// the cellar door half-sunk in the ash, and a house going up in its scaffolding. New houses are cottages in the "timber"
// style (fresh oak and shingles); the "ash" style is a house that came through the fire, smoke-dark.
public static partial class LuminarSceneBuilder
{
    static Material aCharred, aAsh, aFresh, aSoot;
    static void AshMaterials()
    {
        aCharred = Matte("Charred Timber", new Color(0.10f, 0.09f, 0.08f));
        aAsh = Matte("Drifted Ash", new Color(0.45f, 0.44f, 0.43f));
        aFresh = Matte("Fresh Oak", new Color(0.78f, 0.62f, 0.42f));
        aSoot = Matte("Sooted Stone", new Color(0.30f, 0.29f, 0.28f));
    }

    static void Ruin(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.0f);
        float W = b.w, D = b.d, t = 0.5f;
        var rnd = new System.Random(b.name.GetHashCode());
        float H(float max) => 1.2f + (float)rnd.NextDouble() * max;
        // walls broken off at different heights, in short pieces
        for (float x = -W / 2 + 0.6f; x < W / 2; x += 1.2f)
            foreach (int s in new[] { -1, 1 })
            {
                float h = H(3.2f);
                if (rnd.NextDouble() < 0.2) continue;
                f.Put("Ruin Wall", new Vector3(x, h / 2, s * (D / 2 - t / 2)), new Vector3(1.22f, h, t), aSoot, default, true, true);
            }
        for (float z = -D / 2 + 0.6f; z < D / 2; z += 1.2f)
            foreach (int s in new[] { -1, 1 })
            {
                float h = H(3.6f);
                if (rnd.NextDouble() < 0.15) continue;
                f.Put("Ruin Wall", new Vector3(s * (W / 2 - t / 2), h / 2, z), new Vector3(t, h, 1.22f), aSoot, default, true, true);
            }
        for (int k = 0; k < 4; k++)   // fallen beams, ash drifted in
            f.Put("Charred Beam", new Vector3(((float)rnd.NextDouble() - 0.5f) * W * 0.6f, 0.3f + k * 0.1f, ((float)rnd.NextDouble() - 0.5f) * D * 0.6f), new Vector3(0.3f, 0.3f, D * 0.7f), aCharred, new Vector3(8 + k * 5, (float)rnd.NextDouble() * 180, 4), false);
        f.Put("Ash Drift", new Vector3(0, 0.12f, 0), new Vector3(W - 1f, 0.25f, D - 1f), aAsh, default, false);
        f.Put("Chimney Stack", new Vector3(-W / 2 + 0.8f, 3.4f, 0), new Vector3(1.2f, 6.8f, 1.2f), aSoot);
    }

    static void LoneChimney(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, -1, 0.0f);
        f.Put("Lone Chimney", new Vector3(0, 3.6f, 0), new Vector3(1.3f, 7.2f, 1.1f), aSoot);
        f.Put("Hearth Opening", new Vector3(0, 0.7f, 0.56f), new Vector3(0.9f, 1.0f, 0.04f), tDark != null ? tDark : vGlass, default, false);
        f.Put("Ash Drift", new Vector3(0, 0.1f, 0.9f), new Vector3(2.4f, 0.2f, 1.6f), aAsh, default, false);
    }

    // The old bell tower: a burnt shell, its stone stair round the outside to the broken top, a lookout there
    static void BellTower(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.0f);
        float W = b.w, H = 14f, t = 0.7f;
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Tower Wall", new Vector3(s * (W / 2 - t / 2), H / 2, 0), new Vector3(t, s > 0 ? H : H - 2.4f, W), aSoot, default, true, true);
            f.Put("Tower Wall", new Vector3(0, (s > 0 ? H - 1.2f : H) / 2, s * (W / 2 - t / 2)), new Vector3(W, s > 0 ? H - 1.2f : H, t), aSoot, default, true, true);
        }
        f.Put("Broken Bell Frame", new Vector3(0, H - 2.0f, 0), new Vector3(W - 1.6f, 0.3f, 0.3f), aCharred, new Vector3(0, 0, 12), false);
        f.Put("Lookout Floor", new Vector3(0, H - 0.4f, 0.8f), new Vector3(W - 1.4f, 0.2f, W - 3f), vPlank);
        // the stair: up the outside, round three faces, one step every 0.3 m of rise
        int n = Mathf.CeilToInt((H - 0.4f) / 0.3f);
        float per = (W + 2.4f) * 3f / n;
        for (int k = 0; k < n; k++)
        {
            float along = k * per, y = (k + 1) * (H - 0.4f) / n;
            int face = (int)(along / (W + 2.4f));
            float u = along - face * (W + 2.4f) - (W + 2.4f) / 2;
            Vector3 p = face switch
            {
                0 => new Vector3(u, y, W / 2 + 0.6f),
                1 => new Vector3(W / 2 + 0.6f, y, -u),
                _ => new Vector3(-u, y, -W / 2 - 0.6f),
            };
            f.Put("Outside Step", p + Vector3.down * 0.1f, new Vector3(1.2f, 0.2f, 1.2f), tStoneDark);
        }
        var place = f.root.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 8f;
    }

    // The cellar door half-sunk in the ash by the cooper's ruin: the way down into the cellars
    static void CellarDoor(Transform parent, VBuilding b, Vector3 c, Terrain terrain, List<LuminarUsePoint> points)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, -1, 0.0f);
        f.Put("Ash Mound", new Vector3(0, 0.3f, -0.4f), new Vector3(b.w + 2f, 0.6f, b.d + 1.5f), aAsh, new Vector3(-6, 0, 0));
        f.Put("Cellar Door", new Vector3(0, 0.5f, 0.2f), new Vector3(b.w, 0.12f, b.d * 0.8f), aCharred, new Vector3(-24, 0, 0), false);
        f.Put("Door Ring", new Vector3(0, 0.62f, 0.9f), new Vector3(0.24f, 0.05f, 0.24f), vIron, default, false);
        f.Put("Smoke", new Vector3(0.6f, 1.0f, 0.4f), new Vector3(0.8f, 1.2f, 0.8f), Glow("Thin Smoke", new Color(0.6f, 0.6f, 0.62f), 0.15f), default, false);
        var glow = new GameObject("Ember Glow").AddComponent<Light>();
        glow.transform.SetParent(f.root, false); glow.transform.localPosition = new Vector3(0, 0.4f, 0.3f);
        glow.type = LightType.Point; glow.range = 3f; glow.intensity = 0.8f; glow.color = new Color(1f, 0.45f, 0.2f); glow.shadows = LightShadows.None;
        var u = new GameObject("The Cellar Door").AddComponent<LuminarUsePoint>();
        u.transform.SetParent(f.root, false); u.transform.localPosition = new Vector3(0, 0, 1.6f);
        u.action = LuminarUsePoint.ActionKind.Enter; u.label = "the cellar door (down into the cellars)"; u.verb = "Go down through"; u.reach = 2.4f;
        u.scene = AshCellarsScene; u.arriveAt = "Cellar Stair Foot";
        u.lines = b.lines != null && b.lines.Length > 0 ? b.lines : new[] { "A cellar door in the ash." };
        points.Add(u);
        var outside = new GameObject("The Cellar Door (outside)"); outside.transform.SetParent(f.root, false);
        outside.transform.localPosition = new Vector3(0, 0.1f, 3.2f); outside.transform.localRotation = Quaternion.identity;
        var place = f.root.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 6f;
    }

    // A house going up: its frame of fresh oak, half the rafters on, scaffold poles and planks along one side
    static void HouseFrame(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, -1, 0.12f);
        float W = b.w, D = b.d, H = 4.4f;
        f.Put("Sill", new Vector3(0, 0.1f, 0), new Vector3(W, 0.25f, D), aFresh);
        for (float x = -W / 2; x <= W / 2 + 0.01f; x += W / 4)
            foreach (int s in new[] { -1, 1 }) f.Put("Post", new Vector3(x, H / 2, s * D / 2), new Vector3(0.24f, H, 0.24f), aFresh);
        foreach (int s in new[] { -1, 1 }) f.Put("Wall Plate", new Vector3(0, H, s * D / 2), new Vector3(W, 0.24f, 0.24f), aFresh, default, false);
        for (float x = -W / 2; x <= 0.01f; x += W / 4)   // half the rafters on
            foreach (int s in new[] { -1, 1 })
                f.Put("Rafter", new Vector3(x, H + D * 0.22f, s * D / 4), new Vector3(0.16f, 0.16f, D * 0.62f), aFresh, new Vector3(s * 38, 0, 0), false);
        f.Put("Ridge Pole", new Vector3(-W / 4, H + D * 0.42f, 0), new Vector3(W / 2, 0.2f, 0.2f), aFresh, default, false);
        for (float x = -W / 2 - 0.4f; x <= W / 2 + 0.41f; x += W / 3)   // the scaffold along the front
            f.Put("Scaffold Pole", new Vector3(x, (H + 1.4f) / 2, D / 2 + 1.2f), new Vector3(0.14f, H + 1.4f, 0.14f), vLogDark, default, false);
        f.Put("Scaffold Plank", new Vector3(0, 2.4f, D / 2 + 1.2f), new Vector3(W + 1f, 0.08f, 0.8f), vPlank);
        f.Put("Ladder", new Vector3(W / 2 + 0.3f, 1.2f, D / 2 + 1.7f), new Vector3(0.5f, 2.6f, 0.08f), vTimber, new Vector3(-12, 0, 0), false);
    }
}
