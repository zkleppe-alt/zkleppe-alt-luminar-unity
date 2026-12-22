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
    {
        public float[] size; public int heightRes; public int alphaRes; public float seaLevel; public int splats;
        public WorldLayer[] layers; public WorldVillage[] villages; public WorldLandmark[] landmarks; public WorldRiver[] rivers; public WorldLake[] lakes; public WorldBridge[] bridges; public WorldStairs[] stairs;
    }
    [Serializable] class WorldBridge { public float[] ends; }
    [Serializable] class WorldStairs { public float[] points; }
    [Serializable] class WorldLayer { public string name; public float[] color; }
    [Serializable] class WorldVillage { public string name; public int chapter; public float x, y, z; public float radius; public float[] spawn; }
    [Serializable] class WorldLandmark { public string name, kind; public float x, y, z, radius, facing; public float[] spawn; }
    [Serializable] class WorldRiver { public string name; public float[] points; }   // x, water y, z, half-width repeating
    [Serializable] class WorldLake { public string name; public float x, z, rx, rz, level; }

    [MenuItem("Luminar/6. Build World Terrain (2x plan)", priority = 6)]
    public static void BuildWorld()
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

        EditorUtility.DisplayProgressBar("Luminar world", "Reading heights", 0.1f);
        try
        {
            TerrainData data = MakeTerrainData(meta, dir);
            GameObject terrainGo = Terrain.CreateTerrainGameObject(data);
            terrainGo.name = "Luminar Terrain";
            terrainGo.layer = wallLayer;   // the camera pulls in against hillsides instead of going through them
            terrainGo.isStatic = true;
            Terrain terrain = terrainGo.GetComponent<Terrain>();
            terrain.heightmapPixelError = 4;
            terrain.basemapDistance = 1200;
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
            BuildWater(meta);
            EditorUtility.DisplayProgressBar("Luminar world", "Village plots", 0.9f);
            Transform[] villagePlots = VillagePlots(meta, terrain);
            Bridges(meta);
            Stairs(meta);
            Transform[] places = Landmarks(meta);
            Transform[] plots = new Transform[villagePlots.Length + places.Length];
            villagePlots.CopyTo(plots, 0);
            places.CopyTo(plots, villagePlots.Length);

            // The knight starts on the Hearthvale plot; T / Shift+T jump between plots for testing.
            LuminarKnight knight = MakeKnight(plots[0].position + Vector3.up * 0.2f);
            Wire(knight, new LuminarClaw[0], wallLayer);
            knight.enemy = null;
            knight.showDebugHud = false;
            var interactor = knight.gameObject.AddComponent<LuminarInteractor>();
            interactor.walls = 1 << wallLayer;
            knight.interactions = interactor;
            var travel = knight.gameObject.AddComponent<LuminarTravelKeys>();
            travel.stops = plots;
            var stopNames = new System.Collections.Generic.List<string>(Array.ConvertAll(meta.villages, v => v.name));
            if (meta.landmarks != null) stopNames.AddRange(Array.ConvertAll(meta.landmarks, l => l.name));
            travel.names = stopNames.ToArray();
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

            BuildHud(knight, interactor, null, mockupLayout: true, questTitle: "The new Luminar", questStep: "F to fly and look around. T jumps to the next village.");
        }
        finally { EditorUtility.ClearProgressBar(); }
        Save(scene, "LuminarWorld");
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
            if (tex == null)
            {
                tex = new Texture2D(32, 32, TextureFormat.RGBA32, true) { name = "Ground " + wl.name };
                var rand = new System.Random(l * 97 + 13);
                var px = new Color[32 * 32];
                for (int i = 0; i < px.Length; i++) { float j = 0.94f + 0.12f * (float)rand.NextDouble(); px[i] = new Color(c.r * j, c.g * j, c.b * j, 1); }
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

        string dataPath = $"{WorldDir}/Generated/LuminarTerrain.asset";
        AssetDatabase.DeleteAsset(dataPath);
        AssetDatabase.CreateAsset(data, dataPath);
        return data;
    }

    static void BuildWater(WorldMeta meta)
    {
        Transform root = new GameObject("Water").transform;
        Material sea = WaterMat("Look Sea", new Color(0.17f, 0.43f, 0.54f));
        Material fresh = WaterMat("Look Fresh Water", new Color(0.25f, 0.56f, 0.71f));

        // Sea: one wide sheet at sea level, reaching past the horizon fog
        GameObject s = GameObject.CreatePrimitive(PrimitiveType.Plane);
        s.name = "Sea";
        s.transform.SetParent(root, false);
        s.transform.position = new Vector3(meta.size[0] / 2f, meta.seaLevel, meta.size[2] / 2f);
        s.transform.localScale = new Vector3(900, 1, 900);  // 9 km
        Object.DestroyImmediate(s.GetComponent<MeshCollider>());
        s.GetComponent<Renderer>().sharedMaterial = sea;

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
        }

        foreach (WorldRiver river in meta.rivers)
        {
            var go = new GameObject(river.name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = RiverMesh(river);
            go.AddComponent<MeshRenderer>().sharedMaterial = fresh;
        }
    }

    static Material WaterMat(string name, Color c)
    {
        Material m = Mat(name, c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.75f);
        return m;
    }

    // A flat ribbon along the river at its water height, saved as a mesh asset so the scene keeps it.
    static Mesh RiverMesh(WorldRiver river)
    {
        float[] p = river.points;
        int count = p.Length / 4;
        var verts = new Vector3[count * 2];
        var tris = new int[(count - 1) * 6];
        for (int i = 0; i < count; i++)
        {
            Vector3 at = new Vector3(p[i * 4], p[i * 4 + 1], p[i * 4 + 2]);
            int a = Mathf.Max(0, i - 1), b = Mathf.Min(count - 1, i + 1);
            Vector3 dir = new Vector3(p[b * 4] - p[a * 4], 0, p[b * 4 + 2] - p[a * 4 + 2]).normalized;
            Vector3 side = new Vector3(dir.z, 0, -dir.x) * p[i * 4 + 3];   // to the right of the flow
            verts[i * 2] = at - side;
            verts[i * 2 + 1] = at + side;
        }
        for (int i = 0; i < count - 1; i++)
        {
            int v = i * 2, t = i * 6;
            tris[t] = v; tris[t + 1] = v + 2; tris[t + 2] = v + 1;
            tris[t + 3] = v + 1; tris[t + 4] = v + 2; tris[t + 5] = v + 3;
        }
        var mesh = new Mesh { name = river.name, vertices = verts, triangles = tris };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        string path = $"{WorldDir}/Generated/River_{river.name.Replace(' ', '_')}.asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    // Each village gets a flat plot (already levelled in the terrain), a ring showing its edge, and a banner.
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

    static Transform[] Landmarks(WorldMeta meta)
    {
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
                    labelY = 6f;
                    break;
                case "hut":    // Old Man Mario's hut at the wood's edge
                    Solid("Hut", t, P(0, 1.5f, 0), new Vector3(4.5f, 3f, 4f), r, timber);
                    Solid("Hut Roof W", t, P(-1.2f, 3.5f, 0), new Vector3(3f, 0.25f, 4.8f), r * Quaternion.Euler(0, 0, 32), roof);
                    Solid("Hut Roof E", t, P(1.2f, 3.5f, 0), new Vector3(3f, 0.25f, 4.8f), r * Quaternion.Euler(0, 0, -32), roof);
                    Solid("Hut Door", t, P(0, 1f, -2.02f), new Vector3(1f, 2f, 0.1f), r, dark);
                    labelY = 7f;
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
        }
        return stops;
    }
}
