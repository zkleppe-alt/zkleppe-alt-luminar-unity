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
    // ---------- the burnt town, dressed (Zak: finish Ashfield; Dec 2026) ----------
    // Before the chapel is free: smoke still rising out of the old quarter, embers glowing in the ruins, the cracked bell
    // lying where it fell, ash at the chapel door. After (chapel:6): the fires out all at once, like a breath blown out,
    // green coming up in the churchyard and through the ash, the new bell hung in the old tower, the dove over the altar.
    // Always: the scorch over every chapel window, rubble and fallen beams and stumps through the burnt quarter, the new
    // houses standing on the old fire-blackened footings, the builders' sawhorses and shingles and salvaged stone.
    static void Under(Transform holder, GameObject g) => g.transform.SetParent(holder, true);

    static void AshDress(Transform village, VillageLayout lay, Terrain terrain)
    {
        if (aSoot == null) AshMaterials();
        const string Free = "chapel:6";
        Material scorch = Matte("Scorch", new Color(0.06f, 0.05f, 0.05f)), rubble = Matte("Rubble (burnt)", new Color(0.36f, 0.33f, 0.31f));
        Material ember = Glow("Embers in the Ruins", new Color(1f, 0.42f, 0.12f), 1.6f), smoke = SunHaloMat("Smoke Rising", new Color(0.42f, 0.40f, 0.40f), 0.04f);
        Material grass = Matte("New Grass", new Color(0.38f, 0.58f, 0.24f)), grass2 = Matte("New Grass (pale)", new Color(0.52f, 0.66f, 0.30f));
        Material flower = Matte("Fireweed", new Color(0.82f, 0.36f, 0.58f)), white = Matte("Daisy", new Color(0.94f, 0.94f, 0.88f));
        Material bronze = Mat("New Bronze", new Color(0.76f, 0.52f, 0.26f)), oldBronze = Matte("Cracked Bell Bronze", new Color(0.30f, 0.34f, 0.28f));
        Material dove = Matte("Banner Linen", new Color(0.92f, 0.90f, 0.84f)), silver = Mat("Silver Thread", new Color(0.78f, 0.80f, 0.84f));
        Material shavings = Matte("Shavings", new Color(0.86f, 0.74f, 0.52f));

        Transform Shown(Transform parent, string name, bool afterFree)   // a holder that shows its children only before / after
        {
            var h = new GameObject(name).transform; h.SetParent(parent, false);
            var fs = h.gameObject.AddComponent<LuminarFlagShow>(); fs.flag = Free; fs.invert = !afterFree;
            return h;
        }
        Transform before = Shown(village, "Ashfield before (smoke and embers)", false), after = Shown(village, "Ashfield after (green, the new bell)", true);
        GameObject Loose(Transform parent, string name, Vector3 at, Vector3 size, Quaternion rot, Material m)
        { var g = Solid(name, parent, at, size, rot, m); Object.DestroyImmediate(g.GetComponent<Collider>()); return g; }
        void Tuft(Transform parent, Vector3 at, int seed)   // a tuft of new grass, sometimes a flower in it
        {
            for (int k = 0; k < 3; k++) Loose(parent, "New Grass", at + new Vector3((k - 1) * 0.12f, 0.12f, ((k * 7 + seed) % 3 - 1) * 0.1f), new Vector3(0.05f, 0.26f + (k % 2) * 0.1f, 0.05f), Quaternion.Euler((k - 1) * 14f, seed * 31 % 360, 0), k == 1 ? grass2 : grass);
            if (seed % 3 == 0) Loose(parent, seed % 2 == 0 ? "Fireweed" : "Daisy", at + new Vector3(0, 0.36f, 0), new Vector3(0.1f, 0.1f, 0.1f), Quaternion.Euler(0, 45, 0), seed % 2 == 0 ? flower : white);
        }
        void Smoke(Vector3 at, float h)
        {
            for (int k = 0; k < 3; k++) { var s = Loose(before, "Smoke Rising", at + new Vector3(k * 0.3f, h * (0.25f + k * 0.3f), -k * 0.2f), new Vector3(0.8f + k * 0.5f, h * 0.35f, 0.8f + k * 0.5f), Quaternion.Euler(0, k * 40, k * 4), smoke); s.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        }
        void Embers(Vector3 at)
        {
            for (int k = 0; k < 4; k++) Loose(before, "Embers", at + new Vector3(((k * 37) % 5 - 2) * 0.22f, 0.06f, ((k * 53) % 5 - 2) * 0.22f), new Vector3(0.3f, 0.08f, 0.24f), Quaternion.Euler(0, k * 50, 0), ember);
            var l = new GameObject("Ember Glow").AddComponent<Light>(); l.transform.SetParent(before, false); l.transform.position = at + Vector3.up * 0.5f;
            l.type = LightType.Point; l.range = 4f; l.intensity = 1.0f; l.color = new Color(1f, 0.45f, 0.18f); l.shadows = LightShadows.None;
        }

        int n = 0;
        foreach (var b in lay.buildings)
        {
            Transform t = village.Find(b.name); if (t == null) continue;
            var f = new Frame { root = t, floor = t.position.y };
            n++;
            switch (b.kind)
            {
                case "chapel":
                {
                    float W = b.w, D = b.d;
                    foreach (int s in new[] { -1, 1 })
                        for (int i = -2; i <= 2; i++)   // the scorch licked up out of every window, the glass gone smoky
                        {
                            f.Put("Scorch over the Lancet", new Vector3(s * (W / 2 + 0.02f), 5.6f, i * 3.2f), new Vector3(0.03f, 2.0f, 1.3f), scorch, new Vector3(0, 0, 0), false);
                            f.Put("Scorch Tongue", new Vector3(s * (W / 2 + 0.025f), 6.9f, i * 3.2f + 0.2f), new Vector3(0.03f, 1.2f, 0.6f), scorch, new Vector3(8f * s, 0, 0), false);
                        }
                    // ash smoking at the threshold (before); the churchyard greening (after)
                    var a = Loose(before, "Ash at the Threshold", f.World(new Vector3(0, 0.08f, D / 2 + 5.4f)), new Vector3(3.2f, 0.16f, 2.2f), t.rotation, aAsh);
                    Smoke(f.World(new Vector3(0.8f, 0f, D / 2 + 5.2f)), 2.5f);
                    var rnd = new System.Random(77);
                    for (int k = 0; k < 46; k++)
                    {
                        float ang = (float)rnd.NextDouble() * Mathf.PI * 2f, r = Mathf.Max(W, D) * 0.55f + 1.5f + (float)rnd.NextDouble() * 7f;
                        Vector3 w = f.World(new Vector3(Mathf.Cos(ang) * r * 0.8f, 0, Mathf.Sin(ang) * r));
                        w.y = GroundAt(terrain, w);
                        Tuft(after, w, k);
                    }
                    // inside, high over the altar cross: the dove banner back where it hung before the General put up his fire
                    float az = -D / 2 + 0.6f + 0.08f;
                    var dv = new GameObject("The Dove Banner (once Brother Hadad has it back)").transform; dv.SetParent(t, false);
                    var dvs = dv.gameObject.AddComponent<LuminarFlagShow>(); dvs.flag = LuminarErrands.DoneFlag("q6c");
                    var df = new Frame { root = t, floor = t.position.y };
                    Under(dv, df.Put("The Dove Banner", new Vector3(0, 6.6f, az), new Vector3(1.9f, 1.6f, 0.04f), dove, default, false));
                    Under(dv, df.Put("Banner Pole", new Vector3(0, 7.45f, az + 0.02f), new Vector3(2.3f, 0.08f, 0.08f), vTimber, default, false));
                    Under(dv, df.Put("Silver Dove (body)", new Vector3(0, 6.75f, az + 0.03f), new Vector3(0.45f, 0.2f, 0.02f), silver, new Vector3(0, 0, -15), false));
                    foreach (int s in new[] { -1, 1 }) Under(dv, df.Put("Silver Dove (wing)", new Vector3(s * 0.3f, 6.92f, az + 0.03f), new Vector3(0.5f, 0.13f, 0.02f), silver, new Vector3(0, 0, s * 28), false));
                    Under(dv, df.Put("Silver Rays", new Vector3(0, 6.25f, az + 0.03f), new Vector3(0.05f, 0.5f, 0.02f), silver, default, false));
                    break;
                }
                case "ruin":
                {
                    var rnd = new System.Random(b.name.GetHashCode());
                    for (int k = 0; k < 5; k++)   // rubble heaps tumbled out of the walls
                    {
                        float sx = ((float)rnd.NextDouble() - 0.5f) * (b.w + 3f), sz = ((float)rnd.NextDouble() - 0.5f) * (b.d + 3f);
                        if (Mathf.Abs(sx) < b.w / 2 - 0.6f && Mathf.Abs(sz) < b.d / 2 - 0.6f) sx = Mathf.Sign(sx + 0.01f) * (b.w / 2 + 0.9f);
                        for (int q = 0; q < 3; q++) f.Put("Rubble", new Vector3(sx + q * 0.3f, 0.15f + q * 0.1f, sz - q * 0.2f), new Vector3(0.7f - q * 0.15f, 0.3f, 0.5f), q == 0 ? rubble : aSoot, new Vector3(q * 9, k * 47 + q * 20, 0), false);
                    }
                    f.Put("Charred Door Frame", new Vector3(b.w * 0.15f, 1.2f, b.d / 2 - 0.25f), new Vector3(0.25f, 2.4f, 0.3f), aCharred, default, false);
                    f.Put("Charred Lintel", new Vector3(b.w * 0.15f + 0.6f, 2.35f, b.d / 2 - 0.25f), new Vector3(1.4f, 0.25f, 0.3f), aCharred, new Vector3(0, 0, -9), false);
                    for (int k = 0; k < 3; k++)   // joists that burned through, still jutting from the wall heads
                        f.Put("Burnt Joist", new Vector3(-b.w / 2 + 1.2f + k * 1.8f, 2.6f + k * 0.3f, -b.d / 2 + 1.0f), new Vector3(0.22f, 0.22f, 2.0f), aCharred, new Vector3(-18 + k * 6, 0, 0), false);
                    if (n % 2 == 1) { Embers(f.World(new Vector3(0.4f, 0f, 0.3f))); Smoke(f.World(new Vector3(0.4f, 0.4f, 0.3f)), 6f); }
                    for (int k = 0; k < 6; k++) { Vector3 w = f.World(new Vector3(((float)rnd.NextDouble() - 0.5f) * b.w * 0.7f, 0, ((float)rnd.NextDouble() - 0.5f) * b.d * 0.7f)); w.y = GroundAt(terrain, w) + 0.22f; Tuft(after, w, k + n); }
                    break;
                }
                case "chimney":
                    for (int q = 0; q < 4; q++) f.Put("Fallen Brick", new Vector3(0.9f + q * 0.25f, 0.1f, -0.6f + q * 0.35f), new Vector3(0.4f, 0.2f, 0.25f), aSoot, new Vector3(0, q * 37, q * 6), false);
                    f.Put("Pot Crane", new Vector3(0.3f, 1.1f, 0.6f), new Vector3(0.05f, 0.05f, 0.6f), vIron, default, false);
                    f.Put("Iron Pot (left)", new Vector3(0.3f, 0.75f, 0.85f), new Vector3(0.38f, 0.32f, 0.38f), vIron, default, false);
                    Smoke(f.World(new Vector3(0, 7.4f, 0)), 3f);
                    break;
                case "belltower":
                {
                    f.Put("Cracked Bell (fallen)", new Vector3(1.6f, 0.5f, b.d / 2 + 2.2f), new Vector3(1.1f, 1.0f, 1.1f), oldBronze, new Vector3(0, 30, 68), false);
                    // after: the new bell Bellfounder Tirzah cast, hung on a new oak frame at the tower's broken top
                    Vector3 top = f.World(new Vector3(0, 12.2f, 0));
                    var frameNew = Loose(after, "New Bell Frame", top + Vector3.up * 0.9f, new Vector3(b.w - 1.6f, 0.3f, 0.3f), t.rotation, aFresh);
                    foreach (int s in new[] { -1, 1 }) Loose(after, "New Bell Post", top + t.rotation * new Vector3(s * (b.w / 2 - 1.0f), 0f, 0), new Vector3(0.28f, 1.9f, 0.28f), t.rotation, aFresh);
                    var bell = new GameObject("The New Bell").transform; bell.SetParent(after, false); bell.position = top; bell.rotation = t.rotation;
                    Column(bell, "New Bell", top + Vector3.up * 0.1f, 1.0f, 0.7f, bronze);
                    Loose(bell, "New Bell Lip", top + Vector3.up * 0.05f, new Vector3(1.2f, 0.12f, 1.2f), Quaternion.Euler(0, 45, 0), bronze);
                    break;
                }
                case "cottage":
                    if (b.style == "timber")   // built new on the old footing: a course of fire-blackened stone under the fresh oak
                    {
                        // round the outside of the walls, open at the door (in one block it lay 44 cm deep over the floor inside)
                        float ow = b.w / 2 + 0.05f, od = b.d / 2 + 0.05f, dl = b.w * 0.12f - 0.85f, dr = b.w * 0.12f + 0.85f; const string old = "Old Footing (fire-blackened)";
                        foreach (int s in new[] { -1, 1 }) f.Put(old, new Vector3(s * ow, 0.22f, 0), new Vector3(0.2f, 0.44f, b.d + 0.3f), aSoot, default, false);
                        f.Put(old, new Vector3(0, 0.22f, -od), new Vector3(b.w + 0.3f, 0.44f, 0.2f), aSoot, default, false);
                        f.Put(old, new Vector3((dl - ow) / 2, 0.22f, od), new Vector3(dl + ow, 0.44f, 0.2f), aSoot, default, false); f.Put(old, new Vector3((dr + ow) / 2, 0.22f, od), new Vector3(ow - dr, 0.44f, 0.2f), aSoot, default, false);
                        f.Put("Shavings", new Vector3(b.w / 2 + 1.1f, 0.03f, 0.6f), new Vector3(1.3f, 0.06f, 0.9f), shavings, new Vector3(0, 20, 0), false);
                    }
                    else if (b.style == "ash")   // came through the fire: soot run up the walls from every window, and a new door
                        foreach (int s in new[] { -1, 1 }) f.Put("Soot Stain", new Vector3(s * (b.w / 2 + 0.02f), 2.4f, 0), new Vector3(0.03f, 1.8f, b.d * 0.6f), scorch, default, false);
                    break;
                case "frame":
                    foreach (int s in new[] { -1, 1 })
                    {
                        f.Put("Sawhorse Beam", new Vector3(s * 2.6f, 0.8f, -b.d / 2 - 2f), new Vector3(1.4f, 0.14f, 0.14f), aFresh, default, false);
                        foreach (int q in new[] { -1, 1 }) f.Put("Sawhorse Leg", new Vector3(s * 2.6f + q * 0.55f, 0.4f, -b.d / 2 - 2f), new Vector3(0.08f, 0.85f, 0.5f), aFresh, new Vector3(0, 0, q * 12), false);
                    }
                    for (int k = 0; k < 4; k++) f.Put("New Shingles", new Vector3(-b.w / 2 - 1.4f, 0.12f + k * 0.12f, -0.6f), new Vector3(1.0f, 0.1f, 0.7f), vShingle, new Vector3(0, k * 6, 0), false);
                    for (int k = 0; k < 6; k++) f.Put("Salvaged Stone", new Vector3(b.w / 2 + 1.6f + (k % 3) * 0.55f, 0.22f + (k / 3) * 0.4f, -1.0f), new Vector3(0.5f, 0.4f, 0.45f), aSoot, new Vector3(0, k * 13, 0), false);
                    break;
                case "cellar":
                    Smoke(f.World(new Vector3(0.6f, 0.6f, 0.4f)), 4f);
                    break;
            }
        }

        // the burnt quarter itself (north-west of the road): rubble, fallen beams, stumps, drifts of ash; green coming through after
        var quarter = new GameObject("The Burnt Quarter (dressing)").transform; quarter.SetParent(village, false);
        var rq = new System.Random(606);
        int placed = 0;
        for (int tries = 0; tries < 400 && placed < 70; tries++)
        {
            float x = -95f + (float)rq.NextDouble() * 120f, z = 10f + (float)rq.NextDouble() * 105f;
            if (x > 20f || Mathf.Sqrt(x * x + z * z) > 112f) continue;
            bool clash = false;
            foreach (var b in lay.buildings) if (Mathf.Abs(x - b.x) < b.w / 2 + 3f && Mathf.Abs(z - b.z) < b.d / 2 + 3f) { clash = true; break; }
            if (!clash && lay.lanes != null)
                foreach (var ln in lay.lanes)
                    for (int k = 0; k + 3 < ln.points.Length; k += 2)
                    {
                        Vector2 a = new Vector2(ln.points[k], ln.points[k + 1]), c = new Vector2(ln.points[k + 2], ln.points[k + 3]), pp = new Vector2(x, z);
                        float u = Mathf.Clamp01(Vector2.Dot(pp - a, c - a) / Mathf.Max(0.01f, (c - a).sqrMagnitude));
                        if ((a + (c - a) * u - pp).magnitude < 3.2f) { clash = true; break; }
                    }
            if (clash) continue;
            Vector3 w = Centre(x, z); w.y = GroundAt(terrain, w);
            int kind = placed % 5; placed++;
            Quaternion r = Quaternion.Euler(0, (float)rq.NextDouble() * 360f, 0);
            switch (kind)
            {
                case 0: Loose(quarter, "Ash Drift", w + Vector3.up * 0.08f, new Vector3(2.6f, 0.18f, 1.6f), r, aAsh); break;
                case 1: Loose(quarter, "Fallen Beam (charred)", w + Vector3.up * 0.2f, new Vector3(0.3f, 0.3f, 3.6f), r * Quaternion.Euler(4, 0, 6), aCharred); break;
                case 2: for (int q = 0; q < 3; q++) Loose(quarter, "Rubble", w + r * new Vector3(q * 0.35f, 0.15f + q * 0.08f, -q * 0.2f), new Vector3(0.7f - q * 0.15f, 0.3f, 0.5f), r * Quaternion.Euler(q * 9, q * 40, 0), q == 0 ? rubble : aSoot); break;
                case 3: Column(quarter, "Burnt Stump", w, 0.55f, 0.7f, aCharred); break;
                default: Loose(quarter, "Scorched Ground", w + Vector3.up * 0.03f, new Vector3(3.2f, 0.04f, 2.4f), r, scorch); break;
            }
            if (placed % 2 == 0) Tuft(after, w + r * new Vector3(1.2f, 0, 0.4f), placed);
            if (placed % 9 == 4) { Embers(w + r * new Vector3(-0.8f, 0, 0)); Smoke(w, 4f); }
        }
    }
}
