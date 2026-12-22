using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Builds the guide's gray-box scenes so nothing has to be wired by hand.
// Menu: Luminar > 1. Build Gray-Box Slice   and   Luminar > 2. Build Chapel Floor...
public static partial class LuminarSceneBuilder
{
    const string Root = "Assets/Luminar";
    const string WallLayerName = "ChapelWall";
    const float T = LuminarScale.Tile;     // metres per browser tile
    const float WallHeight = 2.4f * T;      // 3.6 m chapel walls

    // ---------- 1. The guide's one-room fight ----------

    [MenuItem("Luminar/1. Build Gray-Box Slice (one claw)", priority = 1)]
    public static void BuildSlice()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        int wallLayer = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        Material floorMat = Mat("Floor", new Color(0.33f, 0.30f, 0.34f));
        Material wallMat = Mat("Wall", new Color(0.62f, 0.52f, 0.40f));

        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Floor";
        floor.transform.position = Vector3.zero;
        floor.transform.localScale = Vector3.one * T;
        floor.GetComponent<Renderer>().sharedMaterial = floorMat;

        // A short wall and a pillar to test camera pull-in and blocked swings.
        Wall(new Vector3(-2.5f, 0, 0) * T, new Vector3(0.6f * T, WallHeight, 4f * T), wallMat, wallLayer, "Wall");
        Wall(new Vector3(2f, 0, 0.5f) * T, new Vector3(0.8f * T, WallHeight, 0.8f * T), wallMat, wallLayer, "Pillar");

        LuminarKnight knight = MakeKnight(new Vector3(0, 0, -2) * T);
        LuminarClaw claw = MakeClaw(new Vector3(0, 0, 2) * T, 35, 3, "Claw");
        Wire(knight, new[] { claw }, wallLayer);

        Save(scene, "ChapelSlice");
    }

    // ---------- 2. A real chapel floor from 3dlumi's data ----------

    [MenuItem("Luminar/2. Build Chapel Floor...", priority = 2)]
    public static void OpenFloorWindow() => EditorWindow.GetWindow<LuminarFloorWindow>(true, "Build Chapel Floor");

    public static FloorFile LoadFloors()
    {
        var text = AssetDatabase.LoadAssetAtPath<TextAsset>($"{Root}/Data/chapel_floors.json");
        if (text == null) throw new InvalidOperationException($"Missing {Root}/Data/chapel_floors.json");
        return JsonUtility.FromJson<FloorFile>(text.text);
    }

    // Tile codes from head.js CHAPELS[*].tiles. 1 and COLUMN block like walls; the rest are markers.
    enum Kind { Floor, Wall, Prop, Step, Flat }
    static readonly Dictionary<int, (string name, Kind kind, Color color)> Tiles = new Dictionary<int, (string, Kind, Color)>
    {
        { 1,  ("Wall",       Kind.Wall,  new Color(0.62f, 0.52f, 0.40f)) },
        { 58, ("Column",     Kind.Wall,  new Color(0.70f, 0.64f, 0.55f)) },
        { 2,  ("Exit",       Kind.Flat,  new Color(0.35f, 0.75f, 0.55f)) },
        { 8,  ("Entrance",   Kind.Flat,  new Color(0.35f, 0.55f, 0.85f)) },
        { 7,  ("Altar",      Kind.Flat,  new Color(0.95f, 0.85f, 0.45f)) },
        { 16, ("Seal",       Kind.Flat,  new Color(0.55f, 0.35f, 0.75f)) },
        { 45, ("Plaza",      Kind.Flat,  new Color(0.45f, 0.42f, 0.46f)) },
        { 46, ("PlazaStep",  Kind.Flat,  new Color(0.50f, 0.47f, 0.50f)) },
        { 59, ("Mere",       Kind.Flat,  new Color(0.25f, 0.45f, 0.70f)) },
        { 47, ("Stone",      Kind.Step,  new Color(0.55f, 0.55f, 0.58f)) },
        { 5,  ("Chest",      Kind.Prop,  new Color(0.85f, 0.65f, 0.20f)) },
        { 20, ("Tablet",     Kind.Prop,  new Color(0.80f, 0.80f, 0.85f)) },
        { 21, ("Lectern",    Kind.Prop,  new Color(0.50f, 0.35f, 0.22f)) },
        { 22, ("Hearth",     Kind.Prop,  new Color(0.85f, 0.40f, 0.20f)) },
        { 23, ("Chair",      Kind.Prop,  new Color(0.50f, 0.35f, 0.22f)) },
        { 41, ("Pedestal",   Kind.Prop,  new Color(0.80f, 0.80f, 0.85f)) },
        { 42, ("Sign",       Kind.Prop,  new Color(0.60f, 0.45f, 0.30f)) },
        { 49, ("Stand",      Kind.Prop,  new Color(0.90f, 0.80f, 0.50f)) },
        { 51, ("Stand",      Kind.Prop,  new Color(0.60f, 0.65f, 0.75f)) },
    };

    public static void BuildFloor(Floor f)
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        int wallLayer = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        PlaceTiles(f, wallLayer);

        var actors = new GameObject("Demons").transform;
        var claws = new List<LuminarClaw>();
        foreach (Demon d in f.demons)
        {
            string label = d.boss ? $"BOSS {d.name} (claw stand-in)" : $"Claw {d.x},{d.y}";
            LuminarClaw c = MakeClaw(new Vector3(d.x, 0, -d.y) * T, d.hp, d.level, label);
            c.transform.SetParent(actors, true);
            claws.Add(c);
        }

        LuminarKnight knight = MakeKnight(new Vector3(f.arrive.x, 0, -f.arrive.y) * T);
        Wire(knight, claws, wallLayer);

        string safeTown = new string(f.town.Where(char.IsLetterOrDigit).ToArray());
        Save(scene, $"Chapel{f.chapel}_{safeTown}_Floor{f.floor}_{f.type}");
    }

    // Tile (x, y) sits at world (x, 0, -y) * T metres, so the map reads top-down like the browser.
    static Transform PlaceTiles(Floor f, int wallLayer)
    {
        var level = new GameObject($"{f.town} floor {f.floor} ({f.type})").transform;
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Floor";
        floor.transform.SetParent(level, false);
        floor.transform.position = new Vector3((f.width - 1) / 2f * T, -0.05f, -(f.height - 1) / 2f * T);
        floor.transform.localScale = new Vector3(f.width * T, 0.1f, f.height * T);
        floor.GetComponent<Renderer>().sharedMaterial = Mat("Floor", new Color(0.33f, 0.30f, 0.34f));

        for (int y = 0; y < f.height; y++)
        {
            int[] row = f.rows[y].Split(',').Select(int.Parse).ToArray();
            for (int x = 0; x < row.Length; x++)
            {
                if (row[x] == 0 || !Tiles.TryGetValue(row[x], out var t)) continue;
                var at = new Vector3(x, 0, -y) * T;
                Material m = Mat(t.name, t.color);
                GameObject go;
                switch (t.kind)
                {
                    case Kind.Wall:
                        go = Wall(at, new Vector3(T, WallHeight, T), m, wallLayer, $"{t.name} {x},{y}");
                        break;
                    case Kind.Step:
                        go = Box(at, new Vector3(T, 0.25f, T), m, $"{t.name} {x},{y}");
                        break;
                    case Kind.Prop:
                        go = Box(at, new Vector3(0.6f * T, 1.1f, 0.6f * T), m, $"{t.name} {x},{y}");
                        break;
                    default: // flat marker, no collider
                        go = Box(at + Vector3.up * 0.001f, new Vector3(T, 0.02f, T), m, $"{t.name} {x},{y}");
                        Object.DestroyImmediate(go.GetComponent<Collider>());
                        break;
                }
                go.transform.SetParent(level, true);
            }
        }

        return level;
    }

    // ---------- shared pieces ----------

    static LuminarKnight MakeKnight(Vector3 at)
    {
        GameObject go = Actor("Knight", at, Mat("Knight Silver", new Color(0.72f, 0.74f, 0.78f)));
        var knight = go.AddComponent<LuminarKnight>(); // adds LuminarHealth (100 HP)
        float r = LuminarScale.ActorRadius;

        // Gray-box identity from the art bible: blue cape, red plume, gold Jerusalem-style cross.
        Object.DestroyImmediate(go.transform.Find("Facing").gameObject); // the chest cross shows facing now
        Material cape = Mat("Knight Cape", new Color(0.19f, 0.24f, 0.42f));
        Material plume = Mat("Knight Plume", new Color(0.75f, 0.15f, 0.13f));
        Material gold = Mat("Knight Gold", new Color(0.83f, 0.66f, 0.29f));
        Trim(go.transform, "Cape", new Vector3(0, 0.95f, -(r + 0.03f)), new Vector3(0.75f, 1.25f, 0.05f), cape);
        Trim(go.transform, "Plume", new Vector3(0, 1.92f, -0.05f), new Vector3(0.1f, 0.32f, 0.45f), plume);
        Trim(go.transform, "Back Cross V", new Vector3(0, 1.05f, -(r + 0.07f)), new Vector3(0.08f, 0.5f, 0.02f), gold);
        Trim(go.transform, "Back Cross H", new Vector3(0, 1.15f, -(r + 0.07f)), new Vector3(0.32f, 0.08f, 0.02f), gold);
        Trim(go.transform, "Chest Cross V", new Vector3(0, 1.2f, r + 0.02f), new Vector3(0.07f, 0.36f, 0.02f), gold);
        Trim(go.transform, "Chest Cross H", new Vector3(0, 1.28f, r + 0.02f), new Vector3(0.24f, 0.07f, 0.02f), gold);

        // Gray-box shield shape, shown only while guarding.
        GameObject shield = Trim(go.transform, "Guard Shield", new Vector3(0, 1.0f, r + 0.12f), new Vector3(0.65f, 0.9f, 0.08f), Mat("Shield", new Color(0.85f, 0.70f, 0.30f)));
        shield.SetActive(false);
        knight.guardVisual = shield;
        return knight;
    }

    // A collider-free box parented to an actor.
    static GameObject Trim(Transform parent, string name, Vector3 localPos, Vector3 size, Material m)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = size;
        Object.DestroyImmediate(go.GetComponent<BoxCollider>());
        go.GetComponent<Renderer>().sharedMaterial = m;
        return go;
    }

    static LuminarClaw MakeClaw(Vector3 at, int hp, int level, string name)
    {
        GameObject go = Actor(name, at, Mat("Claw", new Color(0.45f, 0.30f, 0.60f)));
        var claw = go.AddComponent<LuminarClaw>(); // adds LuminarHealth
        go.GetComponent<LuminarHealth>().maxHP = hp;
        claw.demonLevel = Mathf.Max(1, level);
        claw.tellMesh = go.GetComponentInChildren<MeshRenderer>();
        return claw;
    }

    static void Wire(LuminarKnight knight, IList<LuminarClaw> claws, int wallLayer)
    {
        LayerMask walls = 1 << wallLayer;
        Camera cam = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
        var orbit = cam.gameObject.GetComponent<LuminarOrbit>();
        if (orbit == null) orbit = cam.gameObject.AddComponent<LuminarOrbit>(); // not ??: Unity's fake-null
        orbit.target = knight.transform;
        orbit.walls = walls;
        // Park the editor camera roughly where the orbit will put it.
        cam.transform.SetPositionAndRotation(knight.transform.position + new Vector3(0, 2.6f, -4.3f), Quaternion.Euler(15f, 0, 0));

        knight.orbit = orbit;
        knight.walls = walls;
        knight.enemy = claws.Count > 0 ? claws[0] : null;
        foreach (LuminarClaw c in claws) { c.player = knight; c.walls = walls; }
    }

    // CharacterController on the root at floor level, capsule visual as a child (guide step 4).
    static GameObject Actor(string name, Vector3 at, Material mat)
    {
        var root = new GameObject(name);
        root.transform.position = at;
        var cc = root.AddComponent<CharacterController>();
        float h = LuminarScale.KnightHeight, r = LuminarScale.ActorRadius;
        cc.height = h; cc.radius = r; cc.center = new Vector3(0, h / 2f, 0); cc.stepOffset = 0.3f;

        GameObject vis = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        vis.name = "Visual";
        vis.transform.SetParent(root.transform, false);
        vis.transform.localPosition = new Vector3(0, h / 2f, 0);
        vis.transform.localScale = new Vector3(2f * r, h / 2f, 2f * r); // Unity's capsule is 2 units tall, 1 wide
        Object.DestroyImmediate(vis.GetComponent<CapsuleCollider>());
        vis.GetComponent<Renderer>().sharedMaterial = mat;

        // A small "nose" so you can see which way each actor faces.
        GameObject nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
        nose.name = "Facing";
        nose.transform.SetParent(root.transform, false);
        nose.transform.localPosition = new Vector3(0, 1.4f, r + 0.05f);
        nose.transform.localScale = new Vector3(0.12f, 0.12f, 0.2f);
        Object.DestroyImmediate(nose.GetComponent<BoxCollider>());
        nose.GetComponent<Renderer>().sharedMaterial = Mat("Facing", new Color(0.95f, 0.95f, 0.9f));
        return root;
    }

    static GameObject Wall(Vector3 baseAt, Vector3 size, Material m, int layer, string name)
    {
        GameObject go = Box(baseAt, size, m, name);
        go.layer = layer;
        go.isStatic = true;
        return go;
    }

    static GameObject Box(Vector3 baseAt, Vector3 size, Material m, string name)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.position = baseAt + Vector3.up * (size.y / 2f);
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = m;
        return go;
    }

    static Material Mat(string name, Color color)
    {
        EnsureFolder($"{Root}/Materials");
        string path = $"{Root}/Materials/{name}.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var mat = new Material(shader);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        mat.color = color;
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    static int EnsureLayer(string layerName)
    {
        int found = LayerMask.NameToLayer(layerName);
        if (found >= 0) return found;
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");
        for (int i = 8; i < layers.arraySize; i++)
        {
            SerializedProperty slot = layers.GetArrayElementAtIndex(i);
            if (!string.IsNullOrEmpty(slot.stringValue)) continue;
            slot.stringValue = layerName;
            tagManager.ApplyModifiedProperties();
            return i;
        }
        throw new InvalidOperationException("No free user layer for ChapelWall. Free one in Project Settings > Tags and Layers.");
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = path.Substring(0, path.LastIndexOf('/'));
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, path.Substring(path.LastIndexOf('/') + 1));
    }

    static void Save(Scene scene, string name)
    {
        EnsureFolder($"{Root}/Scenes");
        string path = $"{Root}/Scenes/{name}.unity";
        EditorSceneManager.SaveScene(scene, path);
        // Add to Build Settings so File > Build gets a Windows test of it (guide day 7).
        var list = EditorBuildSettings.scenes.ToList();
        if (!list.Any(s => s.path == path)) list.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = list.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log($"[Luminar] Built {path}. Press Play, click the Game view to capture the mouse, and fight.");
    }

    // ---------- JSON shapes (Tools/export_chapels.py writes these) ----------

    [Serializable] public class FloorFile { public Floor[] floors; }
    [Serializable] public class Floor
    {
        public int chapel; public string town; public int floor; public string type;
        public int width; public int height; public string[] rows;
        public Point arrive; public Demon[] demons; public Point[] chests;
    }
    [Serializable] public class Point { public int x; public int y; }
    [Serializable] public class Demon { public int x; public int y; public int hp; public int level; public bool boss; public string name; }
}

public sealed class LuminarFloorWindow : EditorWindow
{
    LuminarSceneBuilder.Floor[] floors;
    string[] labels;
    int pick;

    void OnEnable()
    {
        floors = LuminarSceneBuilder.LoadFloors().floors;
        labels = floors.Select(f => $"{f.chapel}: {f.town} / floor {f.floor} - {f.type} ({f.demons.Length} demons)").ToArray();
        minSize = new Vector2(420, 110);
    }

    void OnGUI()
    {
        EditorGUILayout.LabelField("Pick a floor exported from 3dlumi's CHAPELS data.", EditorStyles.wordWrappedLabel);
        pick = EditorGUILayout.Popup("Floor", pick, labels);
        EditorGUILayout.Space();
        if (GUILayout.Button("Build scene"))
        {
            LuminarSceneBuilder.Floor f = floors[pick];
            Close();
            LuminarSceneBuilder.BuildFloor(f);
        }
    }
}
