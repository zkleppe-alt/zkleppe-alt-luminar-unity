using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// "The look of Hearthvale" (art bible draft 02): one blockout scene to test scale, camera and light
// before locking the rules. 1 unit = 1 m. Everything here is gray-box shapes in the bible's palette.
public static partial class LuminarSceneBuilder
{
    // Palette sampled from Zak's mockup (starting points, not final material values).
    static readonly Color SunlitStone = Hex(0xDA, 0xAA, 0x7F);
    static readonly Color WarmTimber = Hex(0x8A, 0x61, 0x48);
    static readonly Color Terracotta = Hex(0xDC, 0x90, 0x71);
    static readonly Color OpenSky = Hex(0x99, 0xBC, 0xE5);
    static readonly Color Plaster = new Color(0.93f, 0.86f, 0.72f);
    static readonly Color Grass = new Color(0.47f, 0.60f, 0.28f);
    static readonly Color Meadow = Hex(0x8B, 0x8B, 0x35);
    static readonly Color Dirt = new Color(0.62f, 0.47f, 0.32f);
    static readonly Color Water = new Color(0.42f, 0.60f, 0.66f);
    static readonly Color Leaves = new Color(0.36f, 0.55f, 0.22f);
    static readonly Color FarStone = new Color(0.72f, 0.68f, 0.66f);

    static Color Hex(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);

    [MenuItem("Luminar/5. Build Hearthvale Look Test (art bible scale)", priority = 5)]
    public static void BuildLookTest()
    {
        if (!TmpReady()) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        int wallLayer = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        AfternoonLight();

        // Ground and the 4 m lane (bible: leave 4 m of clear walkable lane).
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.localScale = new Vector3(40, 1, 40); // 400 x 400 m
        ground.GetComponent<Renderer>().sharedMaterial = Matte("Look Grass", Grass);
        Flat("Lane", new Vector3(0, 0.01f, 20), new Vector3(4f, 0.02f, 80f), Matte("Look Dirt", Dirt));
        Flat("Meadow Patch", new Vector3(-14, 0.005f, -6), new Vector3(10f, 0.01f, 14f), Matte("Look Meadow", Meadow));

        // Two two-storey houses: 6 m to the ridge, 60 cm eaves, 1.25 x 2.4 m doors facing the lane.
        LookHouse("House West", new Vector3(-8.5f, 0, -2), 7f, 8f, doorOnEast: true, wallLayer);
        LookHouse("House East", new Vector3(8.5f, 0, 1.5f), 7f, 9f, doorOnEast: false, wallLayer);

        // Rocks: three 1.2 m boulders, 0.8 m bank rocks, 0.35-0.6 m path-side rocks.
        Material rock = Matte("Look Stone", SunlitStone);
        Rock("Boulder 1", new Vector3(-4.6f, 0, 6f), new Vector3(1.8f, 1.2f, 1.5f), 20, rock);
        Rock("Boulder 2", new Vector3(5.2f, 0, -6f), new Vector3(1.6f, 1.2f, 1.9f), 70, rock);
        Rock("Boulder 3", new Vector3(-6.5f, 0, 18f), new Vector3(2.0f, 1.2f, 1.6f), 130, rock);
        Rock("Bank Rock 1", new Vector3(-3.2f, 0, 9.4f), new Vector3(1.1f, 0.8f, 1.0f), 10, rock);
        Rock("Bank Rock 2", new Vector3(3.6f, 0, 16.8f), new Vector3(1.0f, 0.8f, 1.2f), 50, rock);
        Rock("Path Rock 1", new Vector3(2.4f, 0, -9f), new Vector3(0.6f, 0.4f, 0.5f), 30, rock);
        Rock("Path Rock 2", new Vector3(-2.5f, 0, 2f), new Vector3(0.7f, 0.5f, 0.6f), 80, rock);
        Rock("Path Rock 3", new Vector3(2.6f, 0, 26f), new Vector3(0.8f, 0.6f, 0.7f), 0, rock);

        // Trees: 7 m tall, crowns widened to about 5.2 m without stretching the trunk.
        Vector3[] trees = { new Vector3(-15, 0, -10), new Vector3(-5.5f, 0, 24), new Vector3(13, 0, -9),
                            new Vector3(15, 0, 22), new Vector3(-17, 0, 20), new Vector3(7, 0, 32), new Vector3(-9, 0, 34) };
        for (int i = 0; i < trees.Length; i++) Tree($"Tree {i + 1}", trees[i]);

        // River: 5.4 m bank to bank at the bridge, widening toward the bend to the west.
        River(wallLayer);

        // Distant landmarks as simple silhouettes: hilltop castle, windmill, waterfall, mountains.
        Landmarks();

        // A villager by the west house door, to test E / Y and the HUD panel.
        LuminarKnight knight = MakeKnight(new Vector3(0, 0, -12));
        Wire(knight, new LuminarClaw[0], wallLayer);
        knight.enemy = null;
        knight.showDebugHud = false;
        var interactor = knight.gameObject.AddComponent<LuminarInteractor>();
        interactor.walls = 1 << wallLayer;
        knight.interactions = interactor;

        GameObject villager = Npc("Hearthvale Villager", new Vector3(-3.6f, 0, -3.4f), Mat("NPC Villager", new Color(0.80f, 0.45f, 0.35f)));
        villager.transform.rotation = Quaternion.Euler(0, 90, 0);
        var talk = new GameObject("Talk");
        talk.transform.SetParent(villager.transform, false);
        var point = talk.AddComponent<LuminarUsePoint>();
        point.action = LuminarUsePoint.ActionKind.Talk;
        point.label = "Villager";
        point.lines = new[] { "Welcome back to Hearthvale, knight.", "The chapel's up the lane, past the bridge. Mind the river." };
        interactor.points = new[] { point };

        // Behind-the-shoulder camera: knight low and a little left of centre, route visible ahead.
        LuminarOrbit orbit = knight.orbit;
        orbit.distance = 4.2f;
        orbit.pivotHeight = 1.55f;
        orbit.shoulder = 0.55f;

        BuildHud(knight, interactor, null, mockupLayout: true, questTitle: "Yea, Hath God Said?", questStep: "Return to Hearthvale");
        Save(scene, "HearthvaleLookTest");
    }

    // ---------- light ----------

    static void AfternoonLight()
    {
        Light sun = Object.FindFirstObjectByType<Light>();
        if (sun != null)
        {
            sun.color = new Color(1f, 0.86f, 0.68f);  // warm afternoon
            sun.intensity = 1.4f;
            sun.transform.rotation = Quaternion.Euler(32f, 35f, 0f); // low, from behind the camera's left
            sun.shadows = LightShadows.Soft;
        }
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.86f);  // cooler sky fill
        RenderSettings.ambientEquatorColor = new Color(0.66f, 0.62f, 0.54f);
        RenderSettings.ambientGroundColor = new Color(0.34f, 0.30f, 0.22f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = Color.Lerp(OpenSky, Color.white, 0.35f);
        RenderSettings.fogStartDistance = 70f;
        RenderSettings.fogEndDistance = 380f;
    }

    // the sky over the open realm: its horizon is the haze's own colour, so the far hills melt into it (Shaders/LuminarSky)
    static void OpenAir()
    {
        var shader = Shader.Find("Luminar/Sky"); if (shader == null) return; string path = $"{Root}/Materials/Open Sky.mat"; EnsureFolder($"{Root}/Materials"); var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); } m.shader = shader; m.SetColor("_Horizon", RenderSettings.fogColor); EditorUtility.SetDirty(m); RenderSettings.skybox = m;
    }

    // ---------- pieces ----------

    static Material Matte(string name, Color c)
    {
        Material m = Mat(name, c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.08f); // flat, painterly; cel shader comes later
        return m;
    }

    static GameObject Flat(string name, Vector3 at, Vector3 size, Material m)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.position = at;
        go.transform.localScale = size;
        Object.DestroyImmediate(go.GetComponent<BoxCollider>());
        go.GetComponent<Renderer>().sharedMaterial = m;
        return go;
    }

    static GameObject Solid(string name, Transform parent, Vector3 at, Vector3 size, Quaternion rot, Material m, int layer = -1)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(at, rot);
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = m;
        if (layer >= 0) go.layer = layer;
        go.isStatic = true;
        return go;
    }

    // Walls 4.2 m to the eaves, gable roof to 6 m, 0.3 m walls, a walk-in doorway on the lane side.
    static void LookHouse(string name, Vector3 c, float w, float d, bool doorOnEast, int wallLayer)
    {
        const float eaves = 4.2f, ridge = 6f, t = 0.3f, doorW = 1.25f, doorH = 2.4f, overhang = 0.6f;
        Transform root = new GameObject(name).transform;
        Material plaster = Matte("Look Plaster", Plaster);
        Material timber = Matte("Look Timber", WarmTimber);
        Material roof = Matte("Look Roof", Terracotta);
        Material glass = Matte("Look Window", new Color(0.16f, 0.17f, 0.22f));
        Quaternion none = Quaternion.identity;

        float x0 = c.x - w / 2f, x1 = c.x + w / 2f, z0 = c.z - d / 2f, z1 = c.z + d / 2f;
        // North and south walls (full)
        Solid("Wall N", root, new Vector3(c.x, eaves / 2f, z1 - t / 2f), new Vector3(w, eaves, t), none, plaster, wallLayer);
        Solid("Wall S", root, new Vector3(c.x, eaves / 2f, z0 + t / 2f), new Vector3(w, eaves, t), none, plaster, wallLayer);
        // East and west walls; the lane side gets the doorway
        foreach (bool east in new[] { true, false })
        {
            float wx = east ? x1 - t / 2f : x0 + t / 2f;
            string side = east ? "E" : "W";
            if (east == doorOnEast)
            {
                float leftLen = d / 2f - doorW / 2f;
                Solid($"Wall {side} a", root, new Vector3(wx, eaves / 2f, z0 + leftLen / 2f), new Vector3(t, eaves, leftLen), none, plaster, wallLayer);
                Solid($"Wall {side} b", root, new Vector3(wx, eaves / 2f, z1 - leftLen / 2f), new Vector3(t, eaves, leftLen), none, plaster, wallLayer);
                Solid($"Lintel {side}", root, new Vector3(wx, doorH + (eaves - doorH) / 2f, c.z), new Vector3(t, eaves - doorH, doorW), none, plaster, wallLayer);
                // door frame in timber, and two upper windows facing the lane
                float fx = east ? wx + t / 2f + 0.04f : wx - t / 2f - 0.04f;
                Solid($"Door Post L", root, new Vector3(fx, doorH / 2f, c.z - doorW / 2f - 0.08f), new Vector3(0.08f, doorH, 0.16f), none, timber);
                Solid($"Door Post R", root, new Vector3(fx, doorH / 2f, c.z + doorW / 2f + 0.08f), new Vector3(0.08f, doorH, 0.16f), none, timber);
                Solid($"Door Head", root, new Vector3(fx, doorH + 0.08f, c.z), new Vector3(0.08f, 0.16f, doorW + 0.32f), none, timber);
                foreach (float wz in new[] { c.z - d / 4f, c.z + d / 4f })
                    Solid("Window", root, new Vector3(fx, 3.3f, wz), new Vector3(0.05f, 0.9f, 0.8f), none, glass);
            }
            else Solid($"Wall {side}", root, new Vector3(wx, eaves / 2f, c.z), new Vector3(t, eaves, d), none, plaster, wallLayer);
        }
        // Timber frame: corner posts and a first-floor beam band
        foreach (float px in new[] { x0, x1 })
            foreach (float pz in new[] { z0, z1 })
                Solid("Corner Post", root, new Vector3(px, eaves / 2f, pz), new Vector3(0.36f, eaves, 0.36f), none, timber);
        Solid("Beam N", root, new Vector3(c.x, 2.7f, z1 + 0.02f), new Vector3(w, 0.22f, t + 0.08f), none, timber);
        Solid("Beam S", root, new Vector3(c.x, 2.7f, z0 - 0.02f), new Vector3(w, 0.22f, t + 0.08f), none, timber);

        // Gable ends: a triangular prism between eaves and ridge (saved as a mesh asset so the scene keeps it)
        var gable = new GameObject("Gables");
        gable.transform.SetParent(root, false);
        gable.transform.position = new Vector3(c.x, eaves, c.z);
        gable.AddComponent<MeshFilter>().sharedMesh = PrismMesh(w, ridge - eaves, d);
        gable.AddComponent<MeshRenderer>().sharedMaterial = plaster;

        // Roof slabs along the ridge (north-south), pushing 60 cm past the walls
        float run = w / 2f + overhang;
        float pitch = Mathf.Atan2(ridge - eaves, w / 2f);
        float length = run / Mathf.Cos(pitch);
        float drop = run * Mathf.Tan(pitch);
        foreach (int s in new[] { 1, -1 })
        {
            var at = new Vector3(c.x + s * run / 2f, ridge - drop / 2f + 0.1f, c.z);
            var rot = Quaternion.Euler(0, 0, -s * pitch * Mathf.Rad2Deg);
            Solid(s > 0 ? "Roof E" : "Roof W", root, at, new Vector3(length, 0.22f, d + 2 * overhang), rot, roof, wallLayer);
        }
        Solid("Ridge Beam", root, new Vector3(c.x, ridge + 0.1f, c.z), new Vector3(0.3f, 0.3f, d + 2 * overhang), none, timber);
    }

    static Mesh PrismMesh(float w, float rise, float d)
    {
        EnsureFolder($"{Root}/Meshes");
        string path = $"{Root}/Meshes/Gable_{w:0.##}x{rise:0.##}x{d:0.##}.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) return existing;
        float hw = w / 2f, hd = d / 2f;
        // two triangles (north and south ends), duplicated per face for flat normals
        var v = new[]
        {
            new Vector3(-hw, 0, -hd), new Vector3(0, rise, -hd), new Vector3(hw, 0, -hd),   // south (faces -z)
            new Vector3(hw, 0, hd), new Vector3(0, rise, hd), new Vector3(-hw, 0, hd),      // north (faces +z)
        };
        var mesh = new Mesh { name = "Gable", vertices = v, triangles = new[] { 0, 1, 2, 3, 4, 5 } };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    static void Rock(string name, Vector3 at, Vector3 size, float yaw, Material m)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.transform.SetPositionAndRotation(at + Vector3.up * (size.y * 0.42f), Quaternion.Euler(0, yaw, 0));
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = m;
        go.isStatic = true;
    }

    static void Tree(string name, Vector3 at)
    {
        Transform root = new GameObject(name).transform;
        root.position = at;
        GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunk.name = "Trunk";
        trunk.transform.SetParent(root, false);
        trunk.transform.localPosition = new Vector3(0, 1.9f, 0);
        trunk.transform.localScale = new Vector3(0.55f, 1.9f, 0.55f); // 3.8 m
        trunk.GetComponent<Renderer>().sharedMaterial = Matte("Look Bark", new Color(0.42f, 0.30f, 0.22f));
        Material leaves = Matte("Look Leaves", Leaves);
        // a few big leaf clusters: about 5.2 m across, topping out near 7 m
        (Vector3 pos, Vector3 size)[] clusters =
        {
            (new Vector3(0, 5.0f, 0), new Vector3(4.4f, 3.2f, 4.4f)),
            (new Vector3(1.2f, 4.6f, 0.5f), new Vector3(2.8f, 2.4f, 2.8f)),
            (new Vector3(-1.1f, 4.7f, -0.6f), new Vector3(2.9f, 2.5f, 2.9f)),
            (new Vector3(0.2f, 6.0f, -0.2f), new Vector3(2.6f, 2.0f, 2.6f)),
        };
        foreach (var (pos, size) in clusters)
        {
            GameObject c = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            c.name = "Crown";
            c.transform.SetParent(root, false);
            c.transform.localPosition = pos;
            c.transform.localScale = size;
            Object.DestroyImmediate(c.GetComponent<SphereCollider>());
            c.GetComponent<Renderer>().sharedMaterial = leaves;
        }
        root.gameObject.isStatic = true;
    }

    // River: a wide western reach that bends into a 5.4 m reach under the footbridge.
    // Water is a flat band with tall invisible blockers either side of the bridge, so you cross by the bridge.
    static void River(int wallLayer)
    {
        Transform root = new GameObject("River").transform;
        Material water = Matte("Look Water", Water);
        Material foam = Matte("Look Foam", new Color(0.88f, 0.94f, 0.95f));
        var bend = new Vector3(-12, 0, 12);
        var west = new Vector3(-45, 0, 7);
        var east = new Vector3(45, 0, 16);
        float wideW = 7.5f, bridgeW = 5.4f;

        WaterReach(root, "Reach West", west, bend, wideW, water);
        WaterReach(root, "Reach East", bend, east, bridgeW, water);
        GameObject pool = GameObject.CreatePrimitive(PrimitiveType.Cylinder); // rounds the bend
        pool.name = "Bend";
        pool.transform.SetParent(root, false);
        pool.transform.position = bend + Vector3.up * 0.03f;
        pool.transform.localScale = new Vector3(wideW, 0.015f, wideW);
        Object.DestroyImmediate(pool.GetComponent<CapsuleCollider>());
        pool.GetComponent<Renderer>().sharedMaterial = water;

        // Where the east reach crosses the lane (x = 0)
        float zAt(float x) => bend.z + (east.z - bend.z) * (x - bend.x) / (east.x - bend.x);
        float zc = zAt(0f);

        // Blockers: the whole west reach + bend, and the east reach on both sides of the bridge.
        Blocker(root, west, bend, wideW + 0.4f);
        GameObject bendBlock = new GameObject("Blocker Bend");
        bendBlock.transform.SetParent(root, false);
        bendBlock.transform.position = bend + Vector3.up * 1.5f;
        var cap = bendBlock.AddComponent<CapsuleCollider>();
        cap.radius = wideW / 2f; cap.height = 3f;
        Blocker(root, bend, new Vector3(-1.4f, 0, zAt(-1.4f)), bridgeW + 0.4f);
        Blocker(root, new Vector3(1.4f, 0, zAt(1.4f)), east, bridgeW + 0.4f);

        // Foam: a light pass under the bridge and around the bank rocks
        Flat("Foam Bridge", new Vector3(0, 0.04f, zc), new Vector3(3.2f, 0.01f, 1.0f), foam).transform.SetParent(root, true);
        Flat("Foam Rock", new Vector3(3.4f, 0.04f, 16.2f), new Vector3(1.6f, 0.01f, 0.6f), foam).transform.SetParent(root, true);

        Footbridge(root, zc, wallLayer);
    }

    static void WaterReach(Transform root, string name, Vector3 a, Vector3 b, float width, Material m)
    {
        Vector3 mid = (a + b) / 2f, dir = b - a;
        GameObject go = Flat(name, mid + Vector3.up * 0.03f, new Vector3(width, 0.015f, dir.magnitude), m);
        go.transform.rotation = Quaternion.LookRotation(dir);
        go.transform.SetParent(root, true);
    }

    static void Blocker(Transform root, Vector3 a, Vector3 b, float width)
    {
        Vector3 mid = (a + b) / 2f, dir = b - a;
        var go = new GameObject("Blocker");
        go.transform.SetParent(root, false);
        go.transform.SetPositionAndRotation(mid + Vector3.up * 1.5f, Quaternion.LookRotation(dir));
        go.AddComponent<BoxCollider>().size = new Vector3(width, 3f, dir.magnitude);
    }

    // 2 m clear deck, 0.6 m above the water, ramps at both ends, rails for the camera test.
    static void Footbridge(Transform river, float zc, int wallLayer)
    {
        Transform root = new GameObject("Footbridge").transform;
        root.SetParent(river, false);
        Material stone = Matte("Look Stone", SunlitStone);
        Material timber = Matte("Look Timber", WarmTimber);
        const float deckTop = 0.6f, deckHalf = 4f, rampLen = 3.5f, clear = 2f;
        Quaternion none = Quaternion.identity;

        Solid("Deck", root, new Vector3(0, deckTop - 0.1f, zc), new Vector3(clear, 0.2f, deckHalf * 2f), none, stone);
        float slope = Mathf.Atan2(deckTop, rampLen) * Mathf.Rad2Deg;
        float slant = Mathf.Sqrt(rampLen * rampLen + deckTop * deckTop);
        foreach (int s in new[] { 1, -1 })
        {
            var at = new Vector3(0, deckTop / 2f - 0.1f, zc + s * (deckHalf + rampLen / 2f));
            Solid(s > 0 ? "Ramp N" : "Ramp S", root, at, new Vector3(clear, 0.2f, slant), Quaternion.Euler(s * slope, 0, 0), stone);
        }
        // Rails: posts every 2 m and a top rail, 1 m high
        foreach (float x in new[] { -clear / 2f - 0.08f, clear / 2f + 0.08f })
        {
            for (float z = -deckHalf; z <= deckHalf + 0.01f; z += 2f)
                Solid("Rail Post", root, new Vector3(x, deckTop + 0.5f, zc + z), new Vector3(0.16f, 1f, 0.16f), none, timber, wallLayer);
            Solid("Rail", root, new Vector3(x, deckTop + 1f, zc), new Vector3(0.12f, 0.12f, deckHalf * 2f), none, timber, wallLayer);
        }
    }

    static void Landmarks()
    {
        Transform root = new GameObject("Landmarks (silhouettes)").transform;
        Material far = Matte("Look Far Stone", FarStone);
        Material roof = Matte("Look Roof", Terracotta);
        Material hill = Matte("Look Hill", new Color(0.42f, 0.54f, 0.30f));
        Material mountain = Matte("Look Mountain", new Color(0.55f, 0.60f, 0.70f));
        Material falls = Matte("Look Falls", new Color(0.85f, 0.93f, 0.97f));
        Material water = Matte("Look Water", Water);
        Quaternion none = Quaternion.identity;

        // Hilltop castle up the lane: the route's destination
        Blob(root, "Castle Hill", new Vector3(0, 0, 150), new Vector3(90, 44, 70), hill);
        var c = new Vector3(0, 19f, 150);
        Solid("Castle Hall", root, c + new Vector3(0, 7, 0), new Vector3(22, 14, 14), none, far);
        Solid("Castle Keep", root, c + new Vector3(0, 14, 2), new Vector3(8, 28, 8), none, far);
        foreach (var off in new[] { new Vector3(-12, 0, -8), new Vector3(12, 0, -8), new Vector3(-12, 0, 8), new Vector3(12, 0, 8) })
        {
            Column(root, "Castle Tower", c + off, 5f, 22f, far);
            Column(root, "Tower Cap", c + off + Vector3.up * 22f, 6f, 1.5f, roof);
        }

        // Windmill to the north-east, sails turning
        Blob(root, "Mill Knoll", new Vector3(42, 0, 78), new Vector3(30, 8, 26), hill);
        var m = new Vector3(42, 3.5f, 78);
        Column(root, "Windmill Tower", m, 5f, 12f, far);
        Solid("Windmill Cap", root, m + new Vector3(0, 13f, 0), new Vector3(5.5f, 2.5f, 5.5f), none, roof);
        var hub = new GameObject("Windmill Sails");
        hub.transform.SetParent(root, false);
        hub.transform.position = m + new Vector3(0, 12.5f, -3.2f);
        hub.AddComponent<LuminarSpin>().degreesPerSecond = new Vector3(0, 0, 25f);
        for (int i = 0; i < 4; i++)
        {
            var arm = new GameObject("Sail Arm");
            arm.transform.SetParent(hub.transform, false);
            arm.transform.localRotation = Quaternion.Euler(0, 0, i * 90f);
            GameObject sail = Solid("Sail", arm.transform, Vector3.zero, new Vector3(1.4f, 8f, 0.15f), none, Matte("Look Sail", new Color(0.92f, 0.88f, 0.80f)));
            sail.transform.localPosition = new Vector3(0, 4.4f, 0);
            sail.isStatic = false; // it turns
            Object.DestroyImmediate(sail.GetComponent<BoxCollider>());
        }

        // Waterfall to the north-west, feeding the river
        Solid("Falls Cliff", root, new Vector3(-48, 13, 66), new Vector3(34, 26, 14), none, Matte("Look Cliff", new Color(0.55f, 0.50f, 0.46f)));
        Solid("Waterfall", root, new Vector3(-48, 12.5f, 58.7f), new Vector3(6, 25, 0.6f), none, falls);
        GameObject poolGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        poolGo.name = "Falls Pool";
        poolGo.transform.SetParent(root, false);
        poolGo.transform.position = new Vector3(-48, 0.03f, 55);
        poolGo.transform.localScale = new Vector3(14, 0.015f, 9);
        poolGo.GetComponent<Renderer>().sharedMaterial = water;
        Object.DestroyImmediate(poolGo.GetComponent<CapsuleCollider>());

        // Far mountains, softened by the fog
        Blob(root, "Mountain W", new Vector3(-150, -20, 290), new Vector3(220, 150, 120), mountain);
        Blob(root, "Mountain E", new Vector3(170, -20, 310), new Vector3(240, 170, 130), mountain);
        Blob(root, "Mountain N", new Vector3(20, -30, 360), new Vector3(260, 140, 120), mountain);
    }

    static void Blob(Transform root, string name, Vector3 at, Vector3 size, Material m)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.transform.SetParent(root, false);
        go.transform.position = at;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = m;
        Object.DestroyImmediate(go.GetComponent<SphereCollider>());
        go.isStatic = true;
    }

    static void Column(Transform root, string name, Vector3 baseAt, float diameter, float height, Material m)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.transform.SetParent(root, false);
        go.transform.position = baseAt + Vector3.up * (height / 2f);
        go.transform.localScale = new Vector3(diameter, height / 2f, diameter);
        go.GetComponent<Renderer>().sharedMaterial = m;
        Object.DestroyImmediate(go.GetComponent<CapsuleCollider>());
        go.isStatic = true;
    }
}
