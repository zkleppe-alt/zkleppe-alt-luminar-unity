using System.Collections.Generic;
using System;
using System.IO;
using System.IO.Compression;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Menu 6: the whole realm as Unity terrain, from the files Tools/world/build_world.py writes.
// Mountains, valleys, rivers, lakes, sea, painted biomes and a flat plot for every village.
public static partial class LuminarSceneBuilder
{
    const string WorldDir = Root + "/World";

    [Serializable] class WorldMeta
    { public WorldRun[] roads;   // (x and z, turn about)
       
        public float[] size; public int heightRes; public int alphaRes; public float seaLevel; public int splats;
        public WorldLayer[] layers; public WorldVillage[] villages; public WorldLandmark[] landmarks; public WorldRiver[] rivers; public WorldLake[] lakes; public WorldBridge[] bridges; public WorldStairs[] stairs; public WorldPeakTrail peakTrail; public WorldLift lift;
    }
    [Serializable] class WorldBridge { public float[] ends; }
    [Serializable] class WorldStairs { public float[] points; }
    [Serializable] class WorldRun { public float[] points; }
    [Serializable] class WorldPeakTrail { public string name; public WorldRun[] tunnels; public WorldRun[] ledges; }
    [Serializable] class WorldLift { public string name; public float[] head, foot, toward; public float jib; }
    [Serializable] class WorldLayer { public string name; public float[] color; }
    [Serializable] class WorldVillage { public string name; public int chapter; public float x, y, z; public float radius; public float[] spawn; }
    [Serializable] class WorldLandmark { public string name, kind; public float x, y, z, radius, facing; public float[] spawn; }
    [Serializable] class WorldRiver { public string name; public float[] points; }   // x, water y, z, half-width repeating
    [Serializable] class WorldLake { public string name; public float x, z, rx, rz, level; }

    [MenuItem("Luminar/6. Build World Terrain (2x plan)", priority = 6)]
    public static void BuildWorld() { if (!File.Exists($"{Root}/Scenes/{SurfScene}.unity")) BuildSurfBreaks(); quickVillage = null; RaiseWorld(); }   // (the surfers' beaches lead to a scene of its own: made the first time, if it isn't there)

    static void RaiseWorld()
    {
        if (!TmpReady()) return;
        string dir = Path.Combine(Application.dataPath, "Luminar", "World");
        string metaPath = Path.Combine(dir, "world.json");
        if (!File.Exists(metaPath))
        {
            EditorUtility.DisplayDialog("Luminar", "Assets/Luminar/World/world.json is missing. Run Tools/world/build_world.py first.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var meta = JsonUtility.FromJson<WorldMeta>(File.ReadAllText(metaPath));
        int wallLayer = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        AfternoonLight();
        RenderSettings.fogStartDistance = 250f;   // see across the realm, softened by distance
        RenderSettings.fogEndDistance = 2600f;
        OpenAir();

        EditorUtility.DisplayProgressBar("Luminar world", "Reading heights", 0.1f);
        try
        {
            TerrainData data = MakeTerrainData(meta, dir);
            GameObject terrainGo = Terrain.CreateTerrainGameObject(data);
            terrainGo.name = "Luminar Terrain";
            terrainGo.layer = wallLayer;   // the camera pulls in against hillsides instead of going through them
            terrainGo.isStatic = true;
            Terrain terrain = terrainGo.GetComponent<Terrain>();
            terrain.heightmapPixelError = 7;   // ground far off in larger steps
            terrain.basemapDistance = 500;
            terrain.drawInstanced = true;
            EditorUtility.DisplayProgressBar("Luminar world", "Planting trees", 0.7f);
            PlantTrees(data, terrain, dir);
            Shader terrainShader = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            if (terrainShader != null)
            {
                string mp = $"{WorldDir}/Generated/Terrain Lit.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(mp);
                if (mat == null) { mat = new Material(terrainShader); AssetDatabase.CreateAsset(mat, mp); }
                terrain.materialTemplate = mat;
            }

            EditorUtility.DisplayProgressBar("Luminar world", "Water", 0.8f);
            BuildWater(meta, terrain);
            EditorUtility.DisplayProgressBar("Luminar world", "Village plots", 0.9f);
            Transform[] villagePlots = VillagePlots(meta, terrain);
            Bridges(meta);
            Stairs(meta);
            Tunnels(meta, terrain);
            Ledges(meta, terrain);
            LuminarUsePoint[] liftStops = Lift(meta);
            Transform[] places = Landmarks(meta);
            Transform[] plots = new Transform[villagePlots.Length + places.Length];
            villagePlots.CopyTo(plots, 0);
            places.CopyTo(plots, villagePlots.Length);

            if (quickVillage != null)   // testing one village: only its own place to stand
            {
                int q = Array.FindIndex(meta.villages, v => v.name == quickVillage); if (q >= 0) plots = new[] { plots[q] };
            }
            // The knight starts on the Hearthvale plot; T / Shift+T jump between plots for testing.
            LuminarKnight knight = MakeKnight(plots[0].position + Vector3.up * 0.2f);
            Wire(knight, new LuminarClaw[0], wallLayer);
            knight.enemy = null;
            knight.showDebugHud = false;
            var interactor = knight.gameObject.AddComponent<LuminarInteractor>();
            interactor.walls = 1 << wallLayer;
            knight.interactions = interactor;
            // the village clock (folk go home at dusk, lanterns light), then the villages themselves
            var clock = new GameObject("Village Clock").AddComponent<LuminarVillageClock>();
            clock.interactions = interactor;
            clock.dayFraction = 0.42f;
            clock.testKeys = true;
            GameObject sunGo = GameObject.Find("Directional Light");   // the new scene's sun
            if (sunGo != null) clock.sun = sunGo.GetComponent<Light>();
            var usePoints = new System.Collections.Generic.List<LuminarUsePoint>(liftStops);
            usePoints.AddRange(landmarkPoints);   // the forgotten monk at the Hermit's Cell
            EditorUtility.DisplayProgressBar("Luminar world", "Villages", 0.95f);
            worldNow = meta;
            BuildVillages(terrain, wallLayer, clock, usePoints);
            Roads(meta, terrain, usePoints);   // from town to town, with signposts (Roads.cs)
            if (quickVillage == null || quickVillage == "Saltmere") SouthSea(meta, terrain, wallLayer, usePoints);   // the swell, the isles and your ship (SouthSea.cs)
            {   // the demons the villages and the forest put about (its caves, its fog): they know the knight
                var claws = Object.FindObjectsByType<LuminarClaw>(FindObjectsSortMode.None);
                foreach (LuminarClaw c in claws) { c.player = knight; c.walls = 1 << wallLayer; }
            }
            foreach (GameObject v in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                if (v.name.EndsWith("(village)")) AddSeats(v.transform, usePoints);
            {   // a horse to ride, a little way from where the knight starts
                Vector3 h = plots[0].position + new Vector3(4.5f, 0, 3f);
                h.y = terrain.SampleHeight(h) + terrain.GetPosition().y + 0.05f;
                MakeSteed(h, 200f, "Bramble", new Color(0.45f, 0.30f, 0.18f), usePoints);
            }
            // the save and the story (LuminarGame carries the knight to the chapel and back)
            new GameObject("Luminar Game (save)").AddComponent<LuminarGame>();
            if (System.IO.File.Exists($"{Root}/Scenes/HearthvaleSanctum.unity"))
            {
                var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
                if (!list.Exists(s => s.path == $"{Root}/Scenes/HearthvaleSanctum.unity")) list.Add(new EditorBuildSettingsScene($"{Root}/Scenes/HearthvaleSanctum.unity", true));
                EditorBuildSettings.scenes = list.ToArray();
            }
            else Debug.LogWarning("Luminar: run menu 3 (Hearthvale Sanctum) once, so the catacombs' stair to the nave has a scene to open.");
            if (System.IO.File.Exists($"{Root}/Scenes/HearthvaleCatacombs.unity"))
            {
                var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
                if (!list.Exists(s => s.path == $"{Root}/Scenes/HearthvaleCatacombs.unity")) list.Add(new EditorBuildSettingsScene($"{Root}/Scenes/HearthvaleCatacombs.unity", true));
                EditorBuildSettings.scenes = list.ToArray();
            }
            else Debug.LogWarning("Luminar: run menu 8 (the catacombs) once, so the shepherds' tomb has a scene to go down into.");
            if (System.IO.File.Exists($"{Root}/Scenes/IronholdDeepcut.unity"))
            {
                var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
                if (!list.Exists(s => s.path == $"{Root}/Scenes/IronholdDeepcut.unity")) list.Add(new EditorBuildSettingsScene($"{Root}/Scenes/IronholdDeepcut.unity", true));
                EditorBuildSettings.scenes = list.ToArray();
            }
            else Debug.LogWarning("Luminar: run menu 10 (the Deepcut) once, so Ironhold's old mine has a scene to go down into.");
            if (System.IO.File.Exists($"{Root}/Scenes/SaltmereSeaCaves.unity"))
            {
                var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
                if (!list.Exists(s => s.path == $"{Root}/Scenes/SaltmereSeaCaves.unity")) list.Add(new EditorBuildSettingsScene($"{Root}/Scenes/SaltmereSeaCaves.unity", true));
                EditorBuildSettings.scenes = list.ToArray();
            }
            else Debug.LogWarning("Luminar: run menu 12 (Saltmere's sea-caves) once, so the sea-stair under the Gull Head has caves to go down into.");
            if (System.IO.File.Exists($"{Root}/Scenes/IronholdSanctum.unity"))
            {
                var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
                if (!list.Exists(s => s.path == $"{Root}/Scenes/IronholdSanctum.unity")) list.Add(new EditorBuildSettingsScene($"{Root}/Scenes/IronholdSanctum.unity", true));
                EditorBuildSettings.scenes = list.ToArray();
            }
            else Debug.LogWarning("Luminar: run menu 11 (Ironhold's sanctum) once, so the Deepcut's stair has a nave to climb into.");
            if (System.IO.File.Exists($"{Root}/Scenes/SaltmereSanctum.unity"))
            {
                var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
                if (!list.Exists(s => s.path == $"{Root}/Scenes/SaltmereSanctum.unity")) list.Add(new EditorBuildSettingsScene($"{Root}/Scenes/SaltmereSanctum.unity", true));
                EditorBuildSettings.scenes = list.ToArray();
            }
            else Debug.LogWarning("Luminar: run menu 13 (Saltmere's sanctum) once, so the sea-caves' stair has a nave to climb into.");
            interactor.points = usePoints.ToArray();
            knight.gameObject.AddComponent<LuminarFallGuard>();   // if you ever drop out of the world, back to solid ground
            var travel = knight.gameObject.AddComponent<LuminarTravelKeys>();
            travel.stops = plots;
            var stopNames = new System.Collections.Generic.List<string>(Array.ConvertAll(meta.villages, v => v.name));
            if (meta.landmarks != null) stopNames.AddRange(Array.ConvertAll(meta.landmarks, l => l.name));
            travel.names = quickVillage != null ? new[] { quickVillage } : stopNames.ToArray();
            knight.orbit.distance = 4.2f;
            knight.orbit.pivotHeight = 1.55f;
            knight.orbit.shoulder = 0.55f;
            Camera cam = knight.orbit.GetComponent<Camera>();
            cam.farClipPlane = 4000f;
            var fly = cam.gameObject.AddComponent<LuminarFlyCam>();   // F to fly over the realm and look
            fly.knight = knight;
            fly.orbit = knight.orbit;
            // face north-east, toward Crystal Peak, from the start
            knight.orbit.yawStart = 35f;
            knight.transform.rotation = Quaternion.Euler(0, 35f, 0);

            BuildHud(knight, interactor, null, mockupLayout: true, questTitle: "The new Luminar", questStep: "Explore Hearthvale: E to talk, look, rest. N dusk or dawn, M market day. F fly, T travel.");
            EditorUtility.DisplayProgressBar("Luminar world", "Joining up what never moves, so it runs smoothly", 0.98f);
            Smooth(quickVillage != null ? "Quick" : "World");
        }
        finally { EditorUtility.ClearProgressBar(); }
        Save(scene, quickVillage != null ? LuminarGame.QuickWorld : LuminarGame.World); LuminarLightView.Apply();
    }

    // The ground under each village's square is made level (at the height most of it already has), and the land about it cut back to meet it. Otherwise the paving,
    // laid level with its highest corner, stood over the folk and the stalls on it: 80 cm at Hearthvale. Banks are only ever lowered beyond the paving, so no river is filled in.
    static void LevelSquares(WorldMeta meta, string dir, float[,] heights)
    {
        string villages = Path.Combine(dir, "Villages"); if (!Directory.Exists(villages)) return; int n = meta.heightRes; float cx = meta.size[0] / (n - 1), cz = meta.size[2] / (n - 1), tall = meta.size[1]; const float brim = 1.8f, bank = 6f;
        foreach (string file in Directory.GetFiles(villages, "*.json"))
        {
            var lay = JsonUtility.FromJson<VillageLayout>(File.ReadAllText(file)); if (lay?.centre == null) continue; var beds = new List<(float x, float z, float yaw, float w, float d)>(); if (lay.square != null && lay.square.w > 0) beds.Add((lay.square.x, lay.square.z, lay.square.yaw, lay.square.w, lay.square.d));
            // and a forecourt cut into the hillside before a tomb's door: it stood on the hill's crown with its doorstep seven metres in the air
            if (lay.buildings != null) foreach (var b in lay.buildings) if (b.kind == "tomb") { Vector3 to = Quaternion.Euler(0, b.yaw, 0) * new Vector3(0, 0, b.d / 2 + 2.2f); beds.Add((b.x + to.x, b.z + to.z, b.yaw, b.w + 3f, 5.4f)); }
            foreach (var s in beds)
            {
            float mx = lay.centre[0] + s.x, mz = lay.centre[2] + s.z, a = s.yaw * Mathf.Deg2Rad, sin = Mathf.Sin(a), cos = Mathf.Cos(a), far = (s.w + s.d) / 2 + bank + 2f;
            int x0 = Mathf.Max(0, (int)((mx - far) / cx)), x1 = Mathf.Min(n - 1, (int)((mx + far) / cx) + 1), z0 = Mathf.Max(0, (int)((mz - far) / cz)), z1 = Mathf.Min(n - 1, (int)((mz + far) / cz) + 1);
            float Out(int x, int z) { float dx = x * cx - mx, dz = z * cz - mz, u = Mathf.Abs(dx * cos - dz * sin) - s.w / 2, v = Mathf.Abs(dx * sin + dz * cos) - s.d / 2; return u <= 0f && v <= 0f ? 0f : new Vector2(Mathf.Max(0f, u), Mathf.Max(0f, v)).magnitude; }   // metres beyond the paving's edge
            var under = new List<float>(); for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) if (Out(x, z) <= 0f) under.Add(heights[z, x]); if (under.Count == 0) continue; under.Sort(); float level = under[under.Count / 2];
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++)
                { float o = Out(x, z), h = heights[z, x]; if (o <= 0f) heights[z, x] = level; else if (o <= brim) heights[z, x] = h > level || h > level - 0.6f / tall ? level : h; else if (o < bank && h > level) heights[z, x] = Mathf.Lerp(level, h, Mathf.SmoothStep(0f, 1f, (o - brim) / (bank - brim))); }
            }
        }
    }

    static TerrainData MakeTerrainData(WorldMeta meta, string dir)
    {
        EnsureFolder($"{WorldDir}/Generated");
        int n = meta.heightRes;
        var data = new TerrainData();
        data.heightmapResolution = n;                                   // resolution first, then size
        data.size = new Vector3(meta.size[0], meta.size[1], meta.size[2]);

        byte[] raw;
        using (var file = File.OpenRead(Path.Combine(dir, "heights.r16.gz")))
        using (var gz = new GZipStream(file, CompressionMode.Decompress))
        using (var mem = new MemoryStream()) { gz.CopyTo(mem); raw = mem.ToArray(); }
        if (raw.Length != n * n * 2) throw new InvalidDataException($"heights.r16.gz holds {raw.Length} bytes, expected {n * n * 2}");
        var heights = new float[n, n];
        for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                int i = (z * n + x) * 2;
                heights[z, x] = (raw[i] | (raw[i + 1] << 8)) / 65535f;
            }
        LevelSquares(meta, dir, heights);
        data.SetHeights(0, 0, heights);

        // Ground paint: one flat-coloured layer per biome, weights from the splat images
        var layers = new TerrainLayer[meta.layers.Length];
        for (int l = 0; l < layers.Length; l++)
        {
            WorldLayer wl = meta.layers[l];
            var c = new Color(wl.color[0], wl.color[1], wl.color[2]);
            string safe = wl.name.Replace(' ', '_');
            string texPath = $"{WorldDir}/Generated/Ground_{safe}.asset";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            var painted = PaintedGround(wl.name); if (painted != null) tex = painted;
            if (tex == null)
            {
                tex = new Texture2D(32, 32, TextureFormat.RGBA32, true) { name = "Ground " + wl.name };
                var rand = new System.Random(l * 97 + 13);
                var px = new Color[32 * 32];
                for (int i = 0; i < px.Length; i++) { float j = 0.94f + 0.12f * (float)rand.NextDouble(); px[i] = new Color(c.r * j, c.g * j, c.b * j, 0); }   // no shine: the land takes its gloss from here
                tex.SetPixels(px); tex.Apply();
                AssetDatabase.CreateAsset(tex, texPath);
            }
            string layerPath = $"{WorldDir}/Generated/Ground_{safe}.terrainlayer";
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);
            if (layer == null)
            {
                layer = new TerrainLayer { diffuseTexture = tex, tileSize = new Vector2(6, 6), smoothness = 0.05f };
                AssetDatabase.CreateAsset(layer, layerPath);
            }
            layer.diffuseTexture = tex; layer.tileSize = painted != null ? new Vector2(5.5f, 5.5f) : new Vector2(6, 6); if (painted != null) layer.smoothness = 0f; EditorUtility.SetDirty(layer);
            layers[l] = layer;
        }
        data.terrainLayers = layers;

        int res = meta.alphaRes;
        data.alphamapResolution = res;
        var maps = new float[res, res, layers.Length];
        for (int k = 0; k < meta.splats; k++)
        {
            var img = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            img.LoadImage(File.ReadAllBytes(Path.Combine(dir, $"splat{k}.png")));   // row 0 of the pixels = south edge
            if (img.width != res || img.height != res) throw new InvalidDataException($"splat{k}.png is {img.width}x{img.height}, expected {res}");
            Color32[] p = img.GetPixels32();
            for (int y = 0; y < res; y++)
                for (int x = 0; x < res; x++)
                {
                    Color32 c = p[y * res + x];
                    int b = k * 4;
                    if (b < layers.Length) maps[y, x, b] = c.r / 255f;
                    if (b + 1 < layers.Length) maps[y, x, b + 1] = c.g / 255f;
                    if (b + 2 < layers.Length) maps[y, x, b + 2] = c.b / 255f;
                    if (b + 3 < layers.Length) maps[y, x, b + 3] = c.a / 255f;
                }
            Object.DestroyImmediate(img);
        }
        for (int y = 0; y < res; y++)                                    // weights must add up to 1
            for (int x = 0; x < res; x++)
            {
                float sum = 0;
                for (int l = 0; l < layers.Length; l++) sum += maps[y, x, l];
                if (sum <= 0.0001f) { maps[y, x, 0] = 1; continue; }
                for (int l = 0; l < layers.Length; l++) maps[y, x, l] /= sum;
            }
        data.SetAlphamaps(0, 0, maps);

        string dataPath = $"{WorldDir}/Generated/{(quickVillage != null ? "LuminarQuickTerrain" : "LuminarTerrain")}.asset";   // each scene keeps its own land
        AssetDatabase.DeleteAsset(dataPath);
        AssetDatabase.CreateAsset(data, dataPath);
        return data;
    }

    // The ground's and the water's paintings: Art/Ground/<name>.png or .jpg (meadow, road_dirt, water...), seamless. Read straight from the file, so a new picture only needs dropping in and the scene building
    // again; kept with no alpha to it, since the land takes its shine from there.
    static Texture2D PaintedGround(string name)
    {
        string safe = name.ToLowerInvariant().Replace(' ', '_'), file = null; foreach (string e in new[] { ".png", ".jpg" }) if (File.Exists($"{Root}/Art/Ground/{safe}{e}")) { file = $"{Root}/Art/Ground/{safe}{e}"; break; }
        if (file == null) return null; string path = $"{WorldDir}/Generated/Painted_{safe}.asset"; var had = AssetDatabase.LoadAssetAtPath<Texture2D>(path); if (had != null && File.GetLastWriteTimeUtc(path) > File.GetLastWriteTimeUtc(file)) return had;
        var pic = new Texture2D(2, 2, TextureFormat.RGBA32, false); pic.LoadImage(File.ReadAllBytes(file)); var px = pic.GetPixels32(); for (int i = 0; i < px.Length; i++) px[i].a = 0;
        var tex = new Texture2D(pic.width, pic.height, TextureFormat.RGBA32, true) { name = "Painted " + name, wrapMode = TextureWrapMode.Repeat, anisoLevel = 4 }; tex.SetPixels32(px); tex.Apply(true); Object.DestroyImmediate(pic);
        if (had != null) AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(tex, path); return tex;
    }

    static Material PaintedWater(string name, Color tint, float tile, float drift, bool river)
    {
        var tex = PaintedGround("water"); var shader = AssetDatabase.LoadAssetAtPath<Shader>($"{Root}/Shaders/LuminarPaintedWater.shader"); if (tex == null || shader == null || !shader.isSupported) return null;
        string path = $"{WorldDir}/Generated/{name}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        m.shader = shader; m.SetTexture("_MainTex", tex); m.SetColor("_BaseColor", tint); m.SetFloat("_Tile", tile); m.SetFloat("_Drift", drift); m.SetFloat("_Flow", river ? 1f : 0f); EditorUtility.SetDirty(m); return m;
    }

    static void BuildWater(WorldMeta meta, Terrain terrain)
    {
        Transform root = new GameObject("Water").transform;
        Material sea = PaintedWater("Painted Sea", new Color(0.80f, 0.90f, 1.0f), 16f, 0.5f, false) ?? WaterMat("Look Sea", new Color(0.17f, 0.43f, 0.54f));
        Material fresh = PaintedWater("Painted Lake", new Color(1f, 1f, 1f), 9f, 0.18f, false) ?? WaterMat("Look Fresh Water", new Color(0.25f, 0.56f, 0.71f));
        Material running = PaintedWater("Painted River", new Color(1f, 1f, 1f), 7f, 0.35f, true) ?? fresh;

        // Sea: one wide sheet at sea level, reaching past the horizon fog
        GameObject s = GameObject.CreatePrimitive(PrimitiveType.Plane);
        s.name = "Sea";
        s.transform.SetParent(root, false);
        s.transform.position = new Vector3(meta.size[0] / 2f, meta.seaLevel, meta.size[2] / 2f);
        s.transform.localScale = new Vector3(900, 1, 900);  // 9 km
        Object.DestroyImmediate(s.GetComponent<MeshCollider>());
        s.GetComponent<Renderer>().sharedMaterial = sea;
        var seaWater = s.AddComponent<LuminarWaterBody>(); seaWater.kind = LuminarWaterBody.Kind.Sea; seaWater.level = meta.seaLevel;

        foreach (WorldLake lake in meta.lakes)
        {
            if (Mathf.Abs(lake.level - meta.seaLevel) < 0.05f) continue;   // the lagoon is the sea itself
            GameObject l = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            l.name = lake.name;
            l.transform.SetParent(root, false);
            l.transform.position = new Vector3(lake.x, lake.level, lake.z);
            l.transform.localScale = new Vector3(lake.rx * 2.1f, 0.02f, lake.rz * 2.1f);
            Object.DestroyImmediate(l.GetComponent<CapsuleCollider>());
            l.GetComponent<Renderer>().sharedMaterial = fresh;
            var lw = l.AddComponent<LuminarWaterBody>(); lw.kind = LuminarWaterBody.Kind.Lake; lw.level = lake.level; lw.rx = lake.rx; lw.rz = lake.rz;
        }

        foreach (WorldRiver river in meta.rivers)
        {
            var go = new GameObject(river.name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = RiverMesh(river, terrain);
            go.AddComponent<MeshRenderer>().sharedMaterial = running;
            var rw = go.AddComponent<LuminarWaterBody>(); rw.kind = LuminarWaterBody.Kind.River; rw.ribbon = river.points;
        }
    }

    static Material WaterMat(string name, Color c)
    {
        Material m = Mat(name, c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.75f);
        return m;
    }

    // how far to one side the ground comes up out of the water, if it does so by a few metres past the ribbon's edge (otherwise -1)
    static float Shore(Terrain terrain, Vector3 c, Vector3 side, float w) { for (float o = w * 0.5f; o <= w + 5f; o += 0.1f) if (GroundAt(terrain, c + side * o) > c.y + 0.01f) return o; return -1f; }

    // A flat ribbon along the river at its water height, saved as a mesh asset so the scene keeps it.
    // Its sides reach out to where the bank comes up out of it (the ribbon itself, that he swims in, keeps to the deeper middle).
    static Mesh RiverMesh(WorldRiver river, Terrain terrain)
    {
        var fine = new List<float>(); float[] whole = river.points; for (int i = 0; i + 7 < whole.Length; i += 4) { int steps = Mathf.Max(1, Mathf.CeilToInt(new Vector2(whole[i + 4] - whole[i], whole[i + 6] - whole[i + 2]).magnitude / 2.5f)); for (int k = 0; k < steps; k++) for (int c = 0; c < 4; c++) fine.Add(Mathf.Lerp(whole[i + c], whole[i + 4 + c], k / (float)steps)); }
        for (int c = 0; c < 4; c++) fine.Add(whole[whole.Length - 4 + c]); float[] p = fine.ToArray(); int count = p.Length / 4;
        var reach = new float[2, count]; for (int e = 0; e < 2; e++)
        {
            for (int i = 0; i < count; i++) { int a = Mathf.Max(0, i - 1), b = Mathf.Min(count - 1, i + 1); Vector3 along9 = new Vector3(p[b * 4] - p[a * 4], 0, p[b * 4 + 2] - p[a * 4 + 2]).normalized; float w = p[i * 4 + 3], s = Shore(terrain, new Vector3(p[i * 4], p[i * 4 + 1], p[i * 4 + 2]), new Vector3(along9.z, 0, -along9.x) * (e == 0 ? -1f : 1f), w); reach[e, i] = s < 0 ? 0f : Mathf.Max(0f, s + 0.35f - w); }
            for (int i = 1; i < count; i++) reach[e, i] = Mathf.Min(reach[e, i], reach[e, i - 1] + 0.9f); for (int i = count - 2; i >= 0; i--) reach[e, i] = Mathf.Min(reach[e, i], reach[e, i + 1] + 0.9f);   // no sudden corners where a bank begins
        }
        var verts = new Vector3[count * 2]; var uv = new Vector2[count * 2]; var uv2 = new Vector2[count * 2]; float along = 0f;   // uv: metres across and along; uv2: bank to bank
        var tris = new int[(count - 1) * 6];
        for (int i = 0; i < count; i++)
        {
            Vector3 at = new Vector3(p[i * 4], p[i * 4 + 1], p[i * 4 + 2]);
            int a = Mathf.Max(0, i - 1), b = Mathf.Min(count - 1, i + 1);
            Vector3 dir = new Vector3(p[b * 4] - p[a * 4], 0, p[b * 4 + 2] - p[a * 4 + 2]).normalized;
            Vector3 side = new Vector3(dir.z, 0, -dir.x);   // to the right of the flow
            float w9 = p[i * 4 + 3] + reach[0, i], w8 = p[i * 4 + 3] + reach[1, i]; verts[i * 2] = at - side * w9;
            verts[i * 2 + 1] = at + side * w8; if (i > 0) along += Vector3.Distance(at, new Vector3(p[i * 4 - 4], p[i * 4 - 3], p[i * 4 - 2]));
            uv[i * 2] = new Vector2(-w9, along); uv[i * 2 + 1] = new Vector2(w8, along); uv2[i * 2 + 1] = new Vector2(1f, 0f);
        }
        for (int i = 0; i < count - 1; i++)
        {
            int v = i * 2, t = i * 6;
            tris[t] = v; tris[t + 1] = v + 2; tris[t + 2] = v + 1;
            tris[t + 3] = v + 1; tris[t + 4] = v + 2; tris[t + 5] = v + 3;
        }
        var mesh = new Mesh { name = river.name, vertices = verts, triangles = tris, uv = uv, uv2 = uv2 };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        string path = $"{WorldDir}/Generated/{(quickVillage != null ? "Quick_" : "")}River_{river.name.Replace(' ', '_')}.asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    // Each village gets a flat plot (already levelled in the terrain), a ring showing its edge, and a banner.
    static Material Glow(string name, Color c, float strength)
    {
        Material m = Matte(name, c);
        if (m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * strength);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(m);
        }
        return m;
    }

    static List<Vector3> Points(float[] flat)
    {
        var list = new List<Vector3>();
        if (flat != null) for (int k = 0; k + 2 < flat.Length; k += 3) list.Add(new Vector3(flat[k], flat[k + 1], flat[k + 2]));
        return list;
    }

    // Walkways cut through the rock: holes in the terrain at the mouths, a stone-lined bore inside, lamps and crystal veins
    static void Tunnels(WorldMeta meta, Terrain terrain)
    {
        if (meta.peakTrail == null || meta.peakTrail.tunnels == null || meta.peakTrail.tunnels.Length == 0) return;
        TerrainData data = terrain.terrainData;
        Vector3 origin = terrain.GetPosition();
        int res = data.holesResolution;
        bool[,] solid = data.GetHoles(0, 0, res, res);
        float cellX = data.size.x / res, cellZ = data.size.z / res;
        const float clear = 4.2f, half = 1.8f, wall = 0.6f;

        Transform root = new GameObject(meta.peakTrail.name + " Tunnels").transform;
        Material rock = Matte("Tunnel Rock", new Color(0.34f, 0.33f, 0.36f));
        Material floorM = Matte("Tunnel Floor", new Color(0.46f, 0.43f, 0.40f));
        Material dressed = Matte("Tunnel Portal Stone", new Color(0.70f, 0.67f, 0.61f));
        Material lamp = Glow("Tunnel Lamp", new Color(1f, 0.72f, 0.38f), 3f);
        Material crystal = Glow("Tunnel Crystal", new Color(0.55f, 0.85f, 1f), 2.2f);
        int holes = 0, tn = 0;

        foreach (WorldRun run in meta.peakTrail.tunnels)
        {
            List<Vector3> p = Points(run.points);
            if (p.Count < 2) continue;
            Transform t = new GameObject($"Tunnel {++tn}").transform;
            t.SetParent(root, false);

            // 1. open the mountain where the rock over the floor is thinner than the bore.
            //    Only over the bore itself: not past its ends (the cutting stays solid ground) and not wider than its walls.
            for (int j = 0; j + 1 < p.Count; j++)   // the whole bore, mouths included (the aprons carry the floor on past them)
            {
                Vector3 a = p[j] - origin, b = p[j + 1] - origin;
                int x0 = Mathf.Max(0, (int)((Mathf.Min(a.x, b.x) - 4) / cellX)), x1 = Mathf.Min(res - 1, (int)((Mathf.Max(a.x, b.x) + 4) / cellX));
                int z0 = Mathf.Max(0, (int)((Mathf.Min(a.z, b.z) - 4) / cellZ)), z1 = Mathf.Min(res - 1, (int)((Mathf.Max(a.z, b.z) + 4) / cellZ));
                for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                    {
                        var c = new Vector3((x + 0.5f) * cellX, 0, (z + 0.5f) * cellZ);
                        Vector3 ab = new Vector3(b.x - a.x, 0, b.z - a.z);
                        float u = Vector3.Dot(new Vector3(c.x - a.x, 0, c.z - a.z), ab) / Mathf.Max(1e-4f, ab.sqrMagnitude);
                        if (u < 0f || u > 1f) continue;
                        Vector3 near = new Vector3(a.x, 0, a.z) + ab * u;
                        if ((c - near).magnitude > half + wall * 0.5f) continue;
                        float floorY = Mathf.Lerp(a.y, b.y, u) + origin.y;
                        float ground = terrain.SampleHeight(c + origin) + origin.y;
                        if (ground < floorY + clear + 1.2f && solid[z, x]) { solid[z, x] = false; holes++; }
                    }
            }

            // 2. the bore: floor, walls, chamfered roof, in short straight pieces
            for (int j = 0; j + 1 < p.Count; j += 2)
            {
                Vector3 a = p[j], b = p[Mathf.Min(j + 2, p.Count - 1)];
                Vector3 run3 = b - a;
                if (run3.sqrMagnitude < 0.01f) continue;
                Quaternion r = Quaternion.LookRotation(run3.normalized, Vector3.up);
                Vector3 mid = (a + b) * 0.5f;
                float len = run3.magnitude + 0.25f;
                Solid("Floor", t, mid + r * new Vector3(0, -0.25f, 0), new Vector3(half * 2 + wall * 2, 0.5f, len), r, floorM);
                foreach (int side in new[] { -1, 1 })
                {
                    Solid("Wall", t, mid + r * new Vector3(side * (half + wall * 0.5f), clear * 0.5f, 0), new Vector3(wall, clear + 0.6f, len), r, rock);
                    Solid("Haunch", t, mid + r * new Vector3(side * (half - 0.35f), clear - 0.35f, 0), new Vector3(1.2f, 0.5f, len),
                          r * Quaternion.Euler(0, 0, side * -40f), rock);
                }
                Solid("Roof", t, mid + r * new Vector3(0, clear + 0.3f, 0), new Vector3(half * 2 + wall * 2, 0.6f, len), r, rock);

                int k = j / 2;
                if (k % 7 == 3)   // a lamp in a niche, sides taking turns
                {
                    int side = (k / 7) % 2 == 0 ? -1 : 1;
                    Vector3 at = mid + r * new Vector3(side * (half - 0.15f), 2.4f, 0);
                    GameObject l = Solid("Lamp", t, at, new Vector3(0.25f, 0.35f, 0.25f), r, lamp);
                    Object.DestroyImmediate(l.GetComponent<BoxCollider>());
                    var light = new GameObject("Lamp Light").AddComponent<Light>();
                    light.transform.SetParent(l.transform, false);
                    light.type = LightType.Point; light.range = 11f; light.intensity = 2.2f; light.color = new Color(1f, 0.75f, 0.45f);
                    light.shadows = LightShadows.None;
                }
                if (k % 4 == 1)   // a crystal vein catching the light
                {
                    int side = k % 8 == 1 ? 1 : -1;
                    for (int c = 0; c < 3; c++)
                    {
                        Vector3 at = mid + r * new Vector3(side * (half - 0.05f), 1.2f + c * 0.45f, -0.6f + c * 0.5f);
                        GameObject g = Solid("Crystal", t, at, new Vector3(0.18f, 0.5f - c * 0.1f, 0.18f), r * Quaternion.Euler(20 * c, 45, side * 25), crystal);
                        Object.DestroyImmediate(g.GetComponent<BoxCollider>());
                    }
                }
            }

            // the floor carries on into each cutting, so there is never a gap at the mouth
            foreach (bool start in new[] { true, false })
            {
                Vector3 m0 = start ? p[0] : p[p.Count - 1];
                Vector3 outward = start ? p[0] - p[Mathf.Min(2, p.Count - 1)] : p[p.Count - 1] - p[Mathf.Max(0, p.Count - 3)];
                if (outward.sqrMagnitude < 0.01f) continue;
                outward.y = 0; outward.Normalize();
                // a ramp from the bore's floor to the ground 4.5 m out, so the step at the mouth is never too tall
                Vector3 far = m0 + outward * 4.5f;
                far.y = terrain.SampleHeight(far) + origin.y;
                Vector3 slope = far - m0;
                Quaternion ro = Quaternion.LookRotation(slope.normalized, Vector3.up);
                Solid("Mouth Ramp", t, (m0 + far) * 0.5f + ro * new Vector3(0, -0.3f, -0.4f), new Vector3(half * 2 + wall * 2, 0.6f, slope.magnitude + 1.2f), ro, floorM);
            }

            // 3. dressed-stone portals at both mouths
            foreach (bool start in new[] { true, false })
            {
                Vector3 m0 = start ? p[0] : p[p.Count - 1];
                Vector3 inward = start ? p[Mathf.Min(2, p.Count - 1)] - p[0] : p[Mathf.Max(0, p.Count - 3)] - p[p.Count - 1];
                inward.y = 0;
                Quaternion r = Quaternion.LookRotation(inward.normalized, Vector3.up);
                foreach (int side in new[] { -1, 1 })
                    Solid("Portal Jamb", t, m0 + r * new Vector3(side * (half + 1.1f), 2.6f, 0), new Vector3(2.2f, 5.6f, 1.2f), r, dressed);
                Solid("Portal Lintel", t, m0 + r * new Vector3(0, clear + 1.0f, 0), new Vector3(half * 2 + 4.4f, 2.0f, 1.3f), r, dressed);
                Solid("Keystone", t, m0 + r * new Vector3(0, clear + 0.55f, -0.7f), new Vector3(0.8f, 1.1f, 0.3f), r, dressed);
            }
        }
        data.SetHoles(0, 0, solid);
        Debug.Log($"Luminar: {tn} tunnels on {meta.peakTrail.name}, {holes} terrain cells opened at their mouths.");
    }

    // The sketchy cliff shelves: timber walkways bolted out over the drop, and a rope rail with posts missing
    static void Ledges(WorldMeta meta, Terrain terrain)
    {
        if (meta.peakTrail == null || meta.peakTrail.ledges == null) return;
        Transform root = new GameObject(meta.peakTrail.name + " Ledges").transform;
        Material plank = Matte("Ledge Plank", new Color(0.50f, 0.37f, 0.25f));
        Material weathered = Matte("Ledge Weathered Plank", new Color(0.58f, 0.50f, 0.40f));
        Material iron = Matte("Ledge Iron", new Color(0.18f, 0.18f, 0.20f));
        Material ropeM = Matte("Ledge Rope", new Color(0.72f, 0.62f, 0.44f));
        float Ground(Vector3 v) => terrain.SampleHeight(v) + terrain.GetPosition().y;
        int n = 0;
        foreach (WorldRun run in meta.peakTrail.ledges)
        {
            List<Vector3> p = Points(run.points);
            if (p.Count < 3) continue;
            Transform t = new GameObject("Ledge").transform;
            t.SetParent(root, false);
            Vector3 lastPost = Vector3.zero; bool havePost = false;
            float walked = 0, nextPlank = 0, nextPost = 0;
            for (int j = 1; j < p.Count; j++)
            {
                Vector3 a = p[j - 1], b = p[j];
                Vector3 dir = Flat(b) - Flat(a);
                float step = dir.magnitude;
                if (step < 0.01f) continue;
                dir /= step;
                walked += step;
                Vector3 side = new Vector3(dir.z, 0, -dir.x);
                float dropR = b.y - Ground(b + side * 3.5f), dropL = b.y - Ground(b - side * 3.5f);
                Vector3 outward = dropR > dropL ? side : -side;     // the drop side
                float drop = Mathf.Max(dropR, dropL);
                Quaternion r = Quaternion.LookRotation(dir, Vector3.up);
                if (drop > 3f && walked >= nextPlank)              // planks bolted out over the drop
                {
                    nextPlank = walked + 0.6f;                         // planks overlap: no gaps to catch a foot
                    float top = Mathf.Max(b.y, Ground(b)) + 0.05f;      // flush with the shelf, never sunk into it
                    Solid("Plank", t, new Vector3(b.x, top - 0.05f, b.z) + outward * 0.9f,
                        new Vector3(1.9f, 0.1f, 0.8f), r * Quaternion.Euler(0, (n % 5 - 2) * 1.5f, 0), n % 4 == 0 ? weathered : plank);
                    if (n % 3 == 0)
                    {
                        GameObject br = Solid("Bracket", t, b + outward * 1.6f + Vector3.up * -0.6f, new Vector3(0.1f, 1.1f, 0.1f), r * Quaternion.AngleAxis(38f, dir), iron);
                        Object.DestroyImmediate(br.GetComponent<BoxCollider>());
                    }
                    n++;
                }
                if (walked >= nextPost)                            // a rope rail, a few posts long gone
                {
                    nextPost = walked + 3.2f;
                    int k = (int)(walked / 3.2f);
                    if (k % 4 == 3) { havePost = false; continue; }
                    Vector3 post = b + outward * 1.95f;   // at the walkway's outer edge
                    post.y = Ground(b) + 0.04f;
                    Solid("Post", t, post + Vector3.up * 0.55f, new Vector3(0.12f, 1.1f, 0.12f), r * Quaternion.Euler(0, 0, (k % 3 - 1) * 6f), plank);
                    Vector3 tie = post + Vector3.up * 1.0f;
                    if (havePost)
                    {
                        Vector3 span = tie - lastPost;
                        GameObject rope = Solid("Rope", t, (tie + lastPost) * 0.5f + Vector3.down * 0.12f, new Vector3(0.04f, 0.04f, span.magnitude),
                            Quaternion.LookRotation(span.normalized, Vector3.up), ropeM);
                        Object.DestroyImmediate(rope.GetComponent<BoxCollider>());   // it won't hold you
                    }
                    lastPost = tie; havePost = true;
                }
            }
        }
        Debug.Log($"Luminar: {n} walkway planks on the cliff ledges.");
    }

    // The basket lift (browser V378): deck, gantry and jib at the top, a bell frame at the foot, a working basket
    static LuminarUsePoint[] Lift(WorldMeta meta)
    {
        WorldLift L = meta.lift;
        if (L == null || L.head == null || L.head.Length != 3) return new LuminarUsePoint[0];
        var head = new Vector3(L.head[0], L.head[1], L.head[2]);
        var foot = new Vector3(L.foot[0], L.foot[1], L.foot[2]);
        var toward = new Vector3(L.toward[0], 0, L.toward[2]).normalized;   // from the head out over the town
        Quaternion r = Quaternion.LookRotation(toward, Vector3.up);
        Vector3 tip = head + toward * L.jib;
        Material timber = Matte("Lift Timber", new Color(0.48f, 0.34f, 0.22f));
        Material dark = Matte("Lift Dark Timber", new Color(0.30f, 0.21f, 0.14f));
        Material iron = Matte("Ledge Iron", new Color(0.18f, 0.18f, 0.20f));
        Material wicker = Matte("Lift Wicker", new Color(0.70f, 0.56f, 0.34f));
        Material ropeM = Matte("Ledge Rope", new Color(0.72f, 0.62f, 0.44f));
        Material bronze = Matte("Lift Bell", new Color(0.70f, 0.52f, 0.22f));
        Transform root = new GameObject(L.name).transform;
        Vector3 P(Vector3 at, float x, float y, float z) => at + r * new Vector3(x, y, z);

        // the top: a deck reaching out over the edge, two posts, a crossbeam and the jib to the pulley
        Solid("Deck", root, P(head, 0, 0.1f, (L.jib - 2.15f) * 0.5f), new Vector3(3.4f, 0.25f, L.jib + 0.25f), r, timber);   // reaches out over the edge to the basket
        foreach (int s in new[] { -1, 1 })
        {
            Solid("Gantry Post", root, P(head, s * 1.6f, 3.0f, 0.4f), new Vector3(0.3f, 6f, 0.3f), r, dark);
            Solid("Deck Rail", root, P(head, s * 1.65f, 1.05f, (L.jib + 0.6f) * 0.5f), new Vector3(0.1f, 0.1f, L.jib - 3.6f), r, timber);   // only over the drop
            Solid("Rail Post", root, P(head, s * 1.65f, 0.6f, L.jib - 1.6f), new Vector3(0.12f, 1.0f, 0.12f), r, timber);
            Solid("Deck Strut", root, P(head, s * 1.4f, -1.6f, L.jib - 2.6f), new Vector3(0.2f, 0.2f, 4.2f), r * Quaternion.Euler(40, 0, 0), timber);
        }
        Solid("Crossbeam", root, P(head, 0, 5.9f, 0.4f), new Vector3(3.6f, 0.3f, 0.35f), r, dark);
        Solid("Jib", root, P(head, 0, 6.2f, (L.jib + 0.4f) * 0.5f), new Vector3(0.32f, 0.32f, L.jib + 1.2f), r, dark);
        Solid("Jib Brace", root, P(head, 0, 4.9f, 1.8f), new Vector3(0.22f, 0.22f, 3.4f), r * Quaternion.Euler(-35, 0, 0), dark);
        GameObject wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        wheel.name = "Pulley"; wheel.transform.SetParent(root, false);
        wheel.transform.SetPositionAndRotation(tip + Vector3.up * 5.85f, r * Quaternion.Euler(0, 0, 90));
        wheel.transform.localScale = new Vector3(0.8f, 0.08f, 0.8f);
        wheel.GetComponent<Renderer>().sharedMaterial = iron;
        Object.DestroyImmediate(wheel.GetComponent<Collider>());
        GameObject drum = GameObject.CreatePrimitive(PrimitiveType.Cylinder);   // the winch, with capstan spokes
        drum.name = "Winch Drum"; drum.transform.SetParent(root, false);
        drum.transform.SetPositionAndRotation(P(head, -2.6f, 0.9f, 0.4f), r * Quaternion.Euler(90, 0, 0));   // beside the deck, out of the way
        drum.transform.localScale = new Vector3(0.7f, 0.6f, 0.7f);
        drum.GetComponent<Renderer>().sharedMaterial = dark;
        for (int k = 0; k < 4; k++)
            Solid("Capstan Spoke", root, P(head, -2.6f, 0.9f, -0.35f), new Vector3(0.08f, 1.6f, 0.08f), r * Quaternion.Euler(0, 0, k * 45), timber);

        // the foot: a frame with the bell, on the town side of where the basket lands
        foreach (int s in new[] { -1, 1 })
            Solid("Bell Frame Post", root, P(foot, s * 1.6f, 1.4f, 1.8f), new Vector3(0.22f, 2.8f, 0.22f), r, dark);
        Solid("Bell Beam", root, P(foot, 0, 2.85f, 1.8f), new Vector3(3.6f, 0.22f, 0.25f), r, dark);
        GameObject bell = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bell.name = "Bell"; bell.transform.SetParent(root, false);
        bell.transform.SetPositionAndRotation(P(foot, 0, 2.45f, 1.8f), r);
        bell.transform.localScale = new Vector3(0.45f, 0.55f, 0.45f);
        bell.GetComponent<Renderer>().sharedMaterial = bronze;
        Object.DestroyImmediate(bell.GetComponent<Collider>());

        // the basket: a wicker cage, open front and back so you walk in from the deck or the street
        Transform basket = new GameObject("Basket").transform;
        basket.SetParent(root, false);
        basket.SetPositionAndRotation(new Vector3(tip.x, foot.y + 0.05f, tip.z), r);
        Solid("Basket Floor", basket, basket.position + Vector3.up * 0.06f, new Vector3(1.9f, 0.12f, 1.9f), r, timber);
        foreach (int s in new[] { -1, 1 })
        {
            Solid("Basket Side", basket, basket.position + r * new Vector3(s * 0.92f, 0.6f, 0), new Vector3(0.08f, 1.1f, 1.9f), r, wicker);
            foreach (int f in new[] { -1, 1 })
                Solid("Basket Post", basket, basket.position + r * new Vector3(s * 0.92f, 1.2f, f * 0.92f), new Vector3(0.1f, 2.4f, 0.1f), r, dark);
        }
        Solid("Basket Hoop", basket, basket.position + Vector3.up * 2.35f, new Vector3(1.95f, 0.1f, 1.95f), r, dark);
        GameObject rope = Solid("Lift Rope", root, tip + Vector3.up * 3f, new Vector3(0.06f, 1f, 0.06f), Quaternion.identity, ropeM);
        Object.DestroyImmediate(rope.GetComponent<BoxCollider>());

        // Solid() marks pieces static, and static pieces are baked in place: the basket and rope must stay movable
        foreach (Transform piece in basket.GetComponentsInChildren<Transform>(true)) piece.gameObject.isStatic = false;
        rope.isStatic = false;

        var lift = root.gameObject.AddComponent<LuminarLift>();
        lift.basket = basket; lift.rope = rope.transform;
        lift.pulley = tip + Vector3.up * 5.85f;
        lift.footY = foot.y + 0.05f;
        lift.headY = head.y + 0.1f;                          // flush with the deck
        lift.headLanding = P(head, 0, 0.35f, -0.4f);   // off the back of the deck, onto the ledge path
        lift.footLanding = foot + toward * 2.6f + Vector3.up * 0.3f;

        var stops = new LuminarUsePoint[2];
        for (int e = 0; e < 2; e++)
        {
            var go = new GameObject(e == 0 ? "Lift Foot Landing" : "Lift Head Landing");
            go.transform.SetParent(root, false);
            go.transform.position = e == 0 ? new Vector3(tip.x, foot.y + 0.3f, tip.z) + toward * 1.4f : P(head, 0, 0.35f, L.jib - 2.4f);
            var use = go.AddComponent<LuminarUsePoint>();
            use.action = LuminarUsePoint.ActionKind.Ride;
            use.label = L.name; use.lift = lift; use.liftTop = e == 1;
            use.reach = 2.6f;
            stops[e] = use;
        }
        Debug.Log($"Luminar: {L.name}, a {head.y - foot.y:0} m ride.");
        return stops;
    }

    // Stone steps on the hairpin turns: even 16 cm risers (the knight steps up to 30 cm), treads follow the bend
    static void Stairs(WorldMeta meta)
    {
        if (meta.stairs == null || meta.stairs.Length == 0) return;
        Transform root = new GameObject("Stone Steps").transform;
        Material[] stones =
        {
            Matte("Step Stone A", new Color(0.64f, 0.61f, 0.55f)),
            Matte("Step Stone B", new Color(0.58f, 0.56f, 0.51f)),
            Matte("Step Stone C", new Color(0.69f, 0.65f, 0.58f)),
        };
        const float riser = 0.16f, maxTread = 2.2f, width = 2.3f;
        int n = 0;
        foreach (WorldStairs st in meta.stairs)
        {
            if (st.points == null || st.points.Length < 6) continue;
            var pts = new List<Vector3>();
            var raw = new List<Vector3>();
            for (int k = 0; k + 2 < st.points.Length; k += 3) raw.Add(new Vector3(st.points[k], st.points[k + 1], st.points[k + 2]));
            if (raw[raw.Count - 1].y < raw[0].y) raw.Reverse();   // always build climbing
            for (int k = 0; k + 1 < raw.Count; k++)                 // every 7 cm, so no riser is ever taller than one step
                for (int s = 0; s < 10; s++) pts.Add(Vector3.Lerp(raw[k], raw[k + 1], s / 10f));
            pts.Add(raw[raw.Count - 1]);
            var flight = new GameObject("Hairpin Steps").transform;
            flight.SetParent(root, false);

            float level = pts[0].y;
            int start = 0;
            for (int k = 1; k < pts.Count; k++)
            {
                bool rise = pts[k].y - level >= riser;
                bool last = k == pts.Count - 1;
                float span = Vector3.Distance(Flat(pts[start]), Flat(pts[k]));
                if (!rise && !last && span < maxTread) continue;
                // one tread from pts[start] to pts[k], its top just above the ground it covers
                Vector3 a = pts[start], b = pts[k];
                Vector3 dir = Flat(b) - Flat(a);
                if (dir.sqrMagnitude < 0.01f) dir = Flat(pts[Mathf.Min(k + 1, pts.Count - 1)]) - Flat(a);
                Quaternion rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
                float depth = Mathf.Max(0.5f, dir.magnitude) + 0.12f;
                float top = level + riser;
                Vector3 mid = (Flat(a) + Flat(b)) * 0.5f;
                Solid("Step", flight, new Vector3(mid.x, top - 0.6f, mid.z), new Vector3(width + 0.1f * (n % 3), 1.2f, depth), rot, stones[n % 3]);
                n++;
                if (rise) level += riser;
                start = k;
            }
        }
        Debug.Log($"Luminar: laid {n} stone steps on the hairpin turns.");
    }

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);

    // Timber footbridges where a trail crosses a river
    static void Bridges(WorldMeta meta)
    {
        if (meta.bridges == null || meta.bridges.Length == 0) return;
        Transform root = new GameObject("Footbridges").transform;
        Material timber = Matte("Bridge Timber", new Color(0.55f, 0.40f, 0.26f));
        Material stone = Matte("Bridge Stone", new Color(0.66f, 0.63f, 0.57f));
        foreach (WorldBridge b in meta.bridges)
        {
            if (b.ends == null || b.ends.Length != 6) continue;
            var a = new Vector3(b.ends[0], b.ends[1], b.ends[2]);
            var c = new Vector3(b.ends[3], b.ends[4], b.ends[5]);
            Vector3 run = c - a;
            float length = run.magnitude + 3f;   // reaches a little onto each bank
            Quaternion rot = Quaternion.LookRotation(run.normalized, Vector3.up);
            Vector3 mid = (a + c) * 0.5f + Vector3.up * 0.25f;
            var t = new GameObject("Footbridge").transform;
            t.SetParent(root, false);
            Solid("Deck", t, mid, new Vector3(2.4f, 0.25f, length), rot, timber);
            foreach (int side in new[] { -1, 1 })
            {
                Vector3 off = rot * new Vector3(side * 1.15f, 0, 0);
                Solid("Rail", t, mid + off + Vector3.up * 0.95f, new Vector3(0.12f, 0.12f, length), rot, timber);
                for (int p = 0; p <= 6; p++)
                {
                    Vector3 at = Vector3.Lerp(a, c, p / 6f) + off + Vector3.up * 0.25f;
                    Solid("Post", t, at + Vector3.up * 0.45f, new Vector3(0.14f, 0.9f, 0.14f), rot, timber);
                }
            }
            foreach (Vector3 end in new[] { a, c })
                Solid("Abutment", t, end + Vector3.up * -0.4f, new Vector3(3f, 1.2f, 1.6f), rot, stone);
        }
    }

    static Vector3 Spawn(float[] s, float x, float y, float z) =>
        s != null && s.Length == 3 ? new Vector3(s[0], s[1], s[2]) : new Vector3(x, y, z);

    static Transform[] VillagePlots(WorldMeta meta, Terrain terrain)
    {
        Transform root = new GameObject("Village Plots").transform;
        Material ring = Matte("Plot Ring", new Color(0.62f, 0.47f, 0.32f));
        Material pole = Matte("Look Timber", WarmTimber);
        Material chapterFlag = Matte("Plot Flag Chapter", new Color(0.95f, 0.76f, 0.30f));
        Material plainFlag = Matte("Plot Flag", new Color(0.92f, 0.90f, 0.84f));
        var plots = new Transform[meta.villages.Length];
        for (int i = 0; i < meta.villages.Length; i++)
        {
            WorldVillage v = meta.villages[i];
            var plot = new GameObject($"{v.chapter:00} {v.name}").transform;
            plot.SetParent(root, false);
            plot.position = Spawn(v.spawn, v.x, v.y, v.z);   // a dry spot: a river may run through the village
            plots[i] = plot;
            var place = plot.gameObject.AddComponent<LuminarPlace>();
            place.placeName = v.name; place.radius = v.radius;

            // a village that has been laid out (Tools/world/villages) has its own walls, gates and banners: no stakes or plot flag
            if (System.IO.File.Exists($"{WorldDir}/Villages/{v.name.ToLowerInvariant()}.json")) continue;
            // Short stakes mark the edge of the levelled plot; each sits on the real ground
            var centre = new Vector3(v.x, v.y, v.z);
            for (int s = 0; s < 20; s++)
            {
                float a = s * Mathf.PI * 2f / 20f;
                Vector3 at = centre + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * v.radius;
                at.y = terrain.SampleHeight(at) + terrain.GetPosition().y;
                if (at.y < meta.seaLevel + 0.3f) continue;
                Column(plot, "Plot Stake", at, 0.25f, 1.1f, ring);
            }

            Column(plot, "Banner Pole", plot.position + new Vector3(4, 0, 4), 0.3f, 9f, pole);
            GameObject flag = Solid("Banner", plot, plot.position + new Vector3(4.9f, 7.6f, 4), new Vector3(1.6f, 2.4f, 0.06f), Quaternion.identity,
                v.chapter > 0 ? chapterFlag : plainFlag);
            Object.DestroyImmediate(flag.GetComponent<BoxCollider>());

            var labelGo = new GameObject("Name");
            labelGo.transform.SetParent(plot, false);
            labelGo.transform.position = plot.position + new Vector3(4, 11f, 4);
            var label = labelGo.AddComponent<TextMeshPro>();
            label.text = v.chapter > 0 ? $"{v.name}\n<size=60%>Chapter {v.chapter}</size>" : v.name;
            label.fontSize = 28;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.outlineWidth = 0.2f;
            label.rectTransform.sizeDelta = new Vector2(30, 8);
            labelGo.AddComponent<LuminarFaceCamera>();
        }
        return plots;
    }

    // ---------- landmarks: the seminary, its gate, the forest arches, the huts, the ruin and the cave ----------

    static readonly System.Collections.Generic.List<LuminarUsePoint> landmarkPoints = new System.Collections.Generic.List<LuminarUsePoint>();

    // Brother Anselm, the forgotten monk (the browser's hermit in the deep wood, here up past the Scholar's Way): his little fire
    // at the cell door, "an old flame waiting". Eldan's second trial ends with him: the sacred scroll and three measures of wheat.
    static void HermitMonk(Transform t, System.Func<float, float, float, Vector3> P, Quaternion r)
    {
        Material ash = Matte("Hermit Fire Stones", new Color(0.30f, 0.29f, 0.28f));
        for (int k = 0; k < 7; k++)
        {
            var st = GameObject.CreatePrimitive(PrimitiveType.Sphere); st.name = "Hearth Stone"; Object.DestroyImmediate(st.GetComponent<Collider>());
            st.transform.SetParent(t, false); st.transform.position = P(1.6f + Mathf.Cos(k * 0.9f) * 0.45f, 0.08f, -2.9f + Mathf.Sin(k * 0.9f) * 0.45f); st.transform.localScale = new Vector3(0.22f, 0.15f, 0.2f);
            st.GetComponent<Renderer>().sharedMaterial = ash;
        }
        var fire = GameObject.CreatePrimitive(PrimitiveType.Sphere); fire.name = "The Old Flame"; Object.DestroyImmediate(fire.GetComponent<Collider>());
        fire.transform.SetParent(t, false); fire.transform.position = P(1.6f, 0.22f, -2.9f); fire.transform.localScale = new Vector3(0.35f, 0.4f, 0.35f);
        fire.GetComponent<Renderer>().sharedMaterial = Glow("Hermit's Fire", new Color(1f, 0.55f, 0.2f), 3.5f);
        var l = new GameObject("Fire Light").AddComponent<Light>(); l.transform.SetParent(t, false); l.transform.position = P(1.6f, 0.9f, -2.9f);
        l.type = LightType.Point; l.range = 8f; l.intensity = 1.8f; l.color = new Color(1f, 0.62f, 0.3f); l.shadows = LightShadows.None;
        GameObject monk = Npc("Brother Anselm", P(0.5f, 0f, -2.6f), null, 0.92f, "monk");
        monk.transform.SetParent(t, true);
        monk.transform.rotation = Quaternion.LookRotation(P(0.5f, 0, -5f) - P(0.5f, 0, -2.6f));   // looking down the road for friends
        var talk = new GameObject("Talk"); talk.transform.SetParent(monk.transform, false);
        var p = talk.AddComponent<LuminarUsePoint>();
        p.action = LuminarUsePoint.ActionKind.Talk; p.label = "Brother Anselm"; p.reach = 2.6f;
        p.lines = new[] { "Oh... a visitor? It has been so long. I keep the fire lit for friends who went down to the citadel and never came back.",
                          "Sit a while, knight. The road outside is cold." };
        var ft = talk.AddComponent<LuminarFlagTalk>(); ft.place = "The Hermit's Cell";
        ft.stages = new[] {
            new LuminarTalkStage { need = new[] { "eldan:kind:on", "has:wheat", "!eldan:kind:done" }, set = "eldan:kind:done", toast = "Kindness carried. Go back to Eldan.",
                journal = "I carried Eldan's scroll and Farmer Eli's wheat up to Brother Anselm at the Hermit's Cell. He wept. He had begun to think himself forgotten.",
                lines = new[] { "...A scroll? And bread, warm from the world below? For me?",
                                "(The old monk's eyes shine. He holds the scroll to the firelight, reading the seal, and laughs like a boy.)",
                                "Eldan's hand. Of course it is. He never forgets anyone, that one. I had begun to believe I was forgotten.",
                                "You have carried more than provisions, knight. You have carried kindness up a cold hill. Bless you. Go back to the sage." } },
            new LuminarTalkStage { need = new[] { "eldan:kind:on", "!eldan:kind:done" },
                lines = new[] { "You carry the sage's scroll, I see it. But an old man cannot live on words. Have you any bread?",
                                "Three measures of wheat would see me through the winter. Farmer Eli down in Hearthvale used to send some up, once." } },
            new LuminarTalkStage { need = new[] { "eldan:kind:done" },
                lines = new[] { "You are the one who came. The bread is long eaten, the scroll read by firelight, but the kindness stays warm.", "Go with God, knight." } } };
        p.flagTalk = ft;
        landmarkPoints.Add(p);
    }

    // the surfers at the breaks round the coast (Saltmere Point's is Zeb, on the pier: Village.cs)
    static void SurfShack(Transform t, System.Func<float, float, float, Vector3> P, Quaternion r, string name)
    {
        (string key, string who, string look, string[] intro) = name switch
        {
            "Thornwood Rivermouth" => ("thornwood", "Ezra the river-boy", "child", new[] { "The river brings the sand down and the sea piles it into bars. Peaks everywhere, lefts and rights, and nothing too big.",
                "Best place there is to learn. Sit out past the bars and wait. When one's yours, go, and it'll do the rest." }),
            "Sunfall Reef" => ("sunfall", "Kai of Sunfall", "peasant", new[] { "Out at the pass the reef throws a left so hollow you could stand up in it. Fast, though. And the coral's shallow if you fall.",
                "Get in early, stay low, and don't look at the bottom." }),
            _ => ("mistral", "Old Bran of the Bluffs", "elder", new[] { "You've come for the big ones. Under these cliffs the swell stands up like a wall of the sea itself.",
                "Long paddles, long waits, long drops. Commit to the drop, or don't go at all. I've seen braver men than you sit and watch." }),
        };
        var sp = LuminarSurfRules.SpotFor(key);
        Material boardM = Matte("Surf Shack Board", new Color(0.96f, 0.86f, 0.60f)), stripe = Matte("Surfboard Stripe", new Color(0.70f, 0.20f, 0.16f));
        var b = GameObject.CreatePrimitive(PrimitiveType.Capsule); b.name = "Surfboard (in the sand)"; Object.DestroyImmediate(b.GetComponent<Collider>());
        b.transform.SetParent(t, false); b.transform.position = P(1.4f, 1.0f, -0.6f); b.transform.rotation = r * Quaternion.Euler(0, 0, 8f); b.transform.localScale = new Vector3(0.55f, 1.1f, 0.1f);
        b.GetComponent<Renderer>().sharedMaterial = boardM;
        var s = GameObject.CreatePrimitive(PrimitiveType.Cube); s.name = "Stripe"; Object.DestroyImmediate(s.GetComponent<Collider>());
        s.transform.SetParent(b.transform, false); s.transform.localPosition = new Vector3(0, 0, -0.55f); s.transform.localScale = new Vector3(0.1f, 0.9f, 0.05f); s.GetComponent<Renderer>().sharedMaterial = stripe;
        GameObject surfer = Npc(who, P(0f, 0f, -1f), null, look == "child" ? 0.8f : 1f, look);
        surfer.transform.SetParent(t, true);
        surfer.transform.rotation = Quaternion.LookRotation(P(0, 0, 5f) - P(0, 0, -1f));   // watching the sets
        var talk = new GameObject("Talk"); talk.transform.SetParent(surfer.transform, false);
        var p = talk.AddComponent<LuminarUsePoint>();
        p.action = LuminarUsePoint.ActionKind.Talk; p.label = who; p.reach = 2.6f; p.verb = "Talk to"; p.lines = intro;
        var sf = talk.AddComponent<LuminarSurfer>(); sf.who = who; sf.spot = key; sf.scene = SurfScene; sf.arriveAt = SurfArrive; sf.intro = intro; p.custom = sf;
        var gate = new GameObject(sp.gate); gate.transform.SetParent(t, true);
        gate.transform.SetPositionAndRotation(P(0f, 0.05f, -2.8f), Quaternion.LookRotation(P(0, 0, -1f) - P(0, 0, -2.8f)));
        landmarkPoints.Add(p);
    }

    static Transform[] Landmarks(WorldMeta meta)
    {
        landmarkPoints.Clear();
        if (meta.landmarks == null) return new Transform[0];
        Transform root = new GameObject("Landmarks").transform;
        Material stone = Matte("Look Stone", SunlitStone);
        Material grey = Matte("Landmark Grey Stone", new Color(0.62f, 0.60f, 0.58f));
        Material timber = Matte("Look Timber", WarmTimber);
        Material roof = Matte("Look Roof", Terracotta);
        Material slate = Matte("Landmark Slate", new Color(0.30f, 0.33f, 0.40f));
        Material dark = Matte("Landmark Shadow", new Color(0.08f, 0.08f, 0.10f));
        Material falls = Matte("Look Falls", new Color(0.85f, 0.93f, 0.97f));
        Material forestSign = Matte("Landmark Forest Green", new Color(0.16f, 0.29f, 0.16f));
        var stops = new Transform[meta.landmarks.Length];
        for (int i = 0; i < meta.landmarks.Length; i++)
        {
            WorldLandmark l = meta.landmarks[i];
            var at = new Vector3(l.x, l.y, l.z);
            Transform t = new GameObject(l.name).transform;
            t.SetParent(root, false);
            t.SetPositionAndRotation(at, Quaternion.Euler(0, l.facing, 0));
            Quaternion r = t.rotation;
            Vector3 P(float x, float y, float z) => at + r * new Vector3(x, y, z);
            float labelY = 8f;
            switch (l.kind)
            {
                case "arch":   // two pillars and a lintel across the road, the name carved on a board
                {
                    bool forest = l.name.StartsWith("Forest");
                    Material m = forest ? timber : stone;
                    Solid("Pillar W", t, P(-2.8f, 2.6f, 0), new Vector3(1.1f, 5.2f, 1.1f), r, m);
                    Solid("Pillar E", t, P(2.8f, 2.6f, 0), new Vector3(1.1f, 5.2f, 1.1f), r, m);
                    Solid("Lintel", t, P(0, 5.6f, 0), new Vector3(7.4f, 0.9f, 1.3f), r, m);
                    GameObject board = Solid("Name Board", t, P(0, 4.5f, -0.7f), new Vector3(4.6f, 0.9f, 0.12f), r, forest ? forestSign : timber);
                    Object.DestroyImmediate(board.GetComponent<BoxCollider>());
                    labelY = 7.5f;
                    break;
                }
                case "tower":  // the seminary: a round tower with a hall beside it
                    Column(t, "Tower", at, 9f, 24f, grey);
                    Column(t, "Tower Parapet", at + Vector3.up * 24f, 10.4f, 1.4f, grey);
                    Column(t, "Tower Roof", at + Vector3.up * 25.4f, 7.5f, 3.5f, slate);
                    Solid("Tower Door", t, P(0, 1.3f, -4.45f), new Vector3(1.4f, 2.6f, 0.2f), r, dark);
                    for (int w = 0; w < 4; w++)
                    {
                        Quaternion wr = r * Quaternion.Euler(0, w * 90 + 45, 0);
                        GameObject win = Solid("Window", t, at + wr * new Vector3(0, 14f + (w % 2) * 4f, -4.52f), new Vector3(0.8f, 1.4f, 0.1f), wr, dark);
                        Object.DestroyImmediate(win.GetComponent<BoxCollider>());
                    }
                    Solid("Lecture Hall", t, P(9.5f, 2.5f, 0), new Vector3(9f, 5f, 7f), r, grey);
                    Solid("Hall Roof", t, P(9.5f, 5.6f, 0), new Vector3(9.6f, 1.2f, 7.6f), r, slate);
                    labelY = 32f;
                    break;
                case "lookout":   // the summit dais: a low octagon, a parapet open to the trail, a beacon and a spyglass
                {
                    Solid("Dais", t, P(0, 0.12f, 0), new Vector3(7f, 0.24f, 7f), r, grey);
                    Solid("Dais Corners", t, P(0, 0.12f, 0), new Vector3(7f, 0.24f, 7f), r * Quaternion.Euler(0, 45, 0), grey);
                    for (int k = 0; k < 8; k++)
                    {
                        if (k == 4) continue;   // the gap where the trail arrives
                        Quaternion kr = r * Quaternion.Euler(0, k * 45f, 0);
                        Solid("Parapet", t, at + kr * new Vector3(0, 0.65f, 3.75f), new Vector3(2.9f, 0.9f, 0.45f), kr, stone);
                    }
                    Column(t, "Beacon Plinth", P(0, 0.24f, 1.8f), 1.1f, 1.2f, grey);
                    GameObject fire = Solid("Beacon", t, P(0, 1.65f, 1.8f), new Vector3(0.7f, 0.4f, 0.7f), r, Glow("Beacon Fire", new Color(1f, 0.55f, 0.2f), 4f));
                    Object.DestroyImmediate(fire.GetComponent<BoxCollider>());
                    var beam = new GameObject("Beacon Light").AddComponent<Light>();
                    beam.transform.SetParent(fire.transform, false);
                    beam.type = LightType.Point; beam.range = 16f; beam.intensity = 2.5f; beam.color = new Color(1f, 0.65f, 0.35f); beam.shadows = LightShadows.None;
                    Solid("Spyglass Post", t, P(-2.2f, 0.8f, 2.6f), new Vector3(0.15f, 1.1f, 0.15f), r, timber);
                    Solid("Spyglass", t, P(-2.2f, 1.42f, 2.75f), new Vector3(0.12f, 0.12f, 0.8f), r * Quaternion.Euler(-12, 20, 0), slate);
                    Solid("Bench", t, P(2.0f, 0.5f, -0.4f), new Vector3(0.6f, 0.2f, 2.2f), r, timber);
                    labelY = 6f;
                    break;
                }
                case "ruin":   // broken walls of the old chapel
                    Solid("Wall N", t, P(0, 1.8f, 4f), new Vector3(8f, 3.6f, 0.7f), r, grey);
                    Solid("Wall W", t, P(-4f, 1.1f, 0.5f), new Vector3(0.7f, 2.2f, 7f), r, grey);
                    Solid("Wall E stub", t, P(4f, 2.6f, 2f), new Vector3(0.7f, 5.2f, 3f), r, grey);
                    Solid("Fallen Block", t, P(1.5f, 0.35f, -2f), new Vector3(1.6f, 0.7f, 1f), r * Quaternion.Euler(0, 25, 0), grey);
                    Solid("Fallen Block 2", t, P(-1.8f, 0.3f, -3f), new Vector3(1.2f, 0.6f, 0.9f), r * Quaternion.Euler(0, -40, 0), grey);
                    labelY = 8f;
                    break;
                case "cell":   // the hermit's stone cell
                    Solid("Cell", t, P(0, 1.3f, 0), new Vector3(3.4f, 2.6f, 3.4f), r, grey);
                    Solid("Cell Roof", t, P(0, 2.8f, 0), new Vector3(3.9f, 0.4f, 3.9f), r, slate);
                    Solid("Cell Door", t, P(0, 0.9f, -1.72f), new Vector3(0.9f, 1.8f, 0.1f), r, dark);
                    HermitMonk(t, P, r);   // the forgotten monk of Eldan's second trial, by his fire at the door
                    labelY = 6f;
                    break;
                case "hut":    // Old Man Mario's hut at the wood's edge
                    Solid("Hut", t, P(0, 1.5f, 0), new Vector3(4.5f, 3f, 4f), r, timber);
                    Solid("Hut Roof W", t, P(-1.2f, 3.5f, 0), new Vector3(3f, 0.25f, 4.8f), r * Quaternion.Euler(0, 0, 32), roof);
                    Solid("Hut Roof E", t, P(1.2f, 3.5f, 0), new Vector3(3f, 0.25f, 4.8f), r * Quaternion.Euler(0, 0, -32), roof);
                    Solid("Hut Door", t, P(0, 1f, -2.02f), new Vector3(1f, 2f, 0.1f), r, dark);
                    labelY = 7f;
                    break;
                case "surf":   // a surf break's beach: its surfer, his board stood in the sand, the way back from the SurfBreaks scene
                    SurfShack(t, P, r, l.name);
                    labelY = 6f;
                    break;
                case "cave":   // Sir Aldric's cave behind a waterfall in the bluff
                {
                    GameObject rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    rock.name = "Bluff Rock";
                    rock.transform.SetParent(t, false);
                    rock.transform.position = P(0, 4f, 4f);
                    rock.transform.localScale = new Vector3(16f, 12f, 9f);
                    rock.GetComponent<Renderer>().sharedMaterial = grey;
                    Solid("Cave Mouth", t, P(0, 1.6f, -0.3f), new Vector3(2.6f, 3.2f, 0.2f), r, dark);
                    GameObject fall = Solid("Waterfall", t, P(0, 4.5f, -0.6f), new Vector3(3.2f, 9f, 0.25f), r, falls);
                    Object.DestroyImmediate(fall.GetComponent<BoxCollider>());   // walk through the falls into the cave
                    labelY = 12f;
                    break;
                }
            }
            var labelGo = new GameObject("Name");
            labelGo.transform.SetParent(t, false);
            labelGo.transform.position = at + Vector3.up * labelY;
            var label = labelGo.AddComponent<TextMeshPro>();
            label.text = l.name;
            label.fontSize = 20;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(1f, 0.93f, 0.75f);
            label.outlineWidth = 0.2f;
            label.rectTransform.sizeDelta = new Vector2(30, 6);
            labelGo.AddComponent<LuminarFaceCamera>();
            // T brings you to a spot in front of the place, never inside it
            float front = l.kind == "tower" ? 8f : l.kind == "ruin" ? 7f : l.kind == "arch" || l.kind == "isle" ? 0f : 5f;
            var stand = new GameObject("Stand").transform;
            stand.SetParent(t, false);
            stand.position = Spawn(l.spawn, l.x, l.y, l.z) + r * new Vector3(0, 0, -front);
            stops[i] = stand;
            var lp = t.gameObject.AddComponent<LuminarPlace>();
            lp.placeName = l.name; lp.radius = Mathf.Max(10f, l.radius * 1.5f);
        }
        return stops;
    }
}
