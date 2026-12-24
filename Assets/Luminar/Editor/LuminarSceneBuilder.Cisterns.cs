using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Menu 16: Dusthaven's cisterns, the caravan-folk's catacombs under the dry town well (chapter 5's dungeon). Built from the
// browser's own plan (catacomb.js LV[4]), turned into boxes by Tools/dungeons/cisterns.py (Editor/Plans/cisterns.json):
//  - down the rope ladder from the market square to the well foot, and down a broad stair into the great cistern, three
//    storeys of dry pillared dark with sand drifted on its floor; its demons (clear them and the map alcove opens); the
//    caravan-master's perch, out of reach (a pulley: a later chapel's rope); the water-keepers' walk up a ladder;
//  - north up the ramp to the hall of bronze stands, where the noon sun comes down a shaft into a bowl and is thrown along
//    the floor. Turn the two mirrors so the light finds the sun-disc, and the key alcove opens. A cracked pier (the hammer)
//    to the well-shaft room;
//  - east through the locked door: the ledge over the long passage, crumbling in the middle (keep moving), the compass at
//    its end; down into the Hall of the Teacher, ten gilded images of a kindly man with a lamp and no wounds in his hands,
//    and the Gilded Warden among them. Beat him and the tomb-stair opens: General Josiah's tomb, his vision and question
//    (John 1:14), and his Sun Mirror;
//  - set the mirror in the hall's empty bracket and turn the sun on the images, all ten. The vault behind them opens: the
//    great key, the great door, the brothers' rest, and the stair up to the nave.
public static partial class LuminarSceneBuilder
{
    public const string CisternsScene = "DusthavenCisterns";
    [System.Serializable] class CSBeam { public string[] rows; public float ox, zy, oy; }
    [System.Serializable] class CSThing { public string t, id, s, title; public float x, y, z, yaw, w, h, x1, y1, z1, ph, low; public int n, m, lvl, gx, gy; public bool ax; public string[] lines; public float[] arrive; }
    [System.Serializable] class CSPlan { public RCBox[] boxes; public CSThing[] things; public RCRoom[] rooms; public CSBeam beam; }

    static Material dSand, dBronze, dGilt, dPlaster, dSunCore, dSunHalo, dSunBowl;

    static Material SunHaloMat(string name, Color c, float strength)
    {
        var m = Glow(name, c, strength);
        if (m.HasProperty("_Surface"))   // URP Lit, see-through
        {
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 1f);   // additive
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.One); m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)RenderQueue.Transparent;
            m.SetColor("_BaseColor", new Color(c.r, c.g, c.b, 0.28f));
            EditorUtility.SetDirty(m);
        }
        return m;
    }

    [MenuItem("Luminar/16. Build Dusthaven Cisterns (the caravan-folk's catacombs)", priority = 16)]
    public static void BuildCisterns()
    {
        if (!TmpReady()) return;
        string path = Path.Combine(Application.dataPath, "Luminar/Editor/Plans/cisterns.json");
        if (!File.Exists(path)) { Debug.LogError("Luminar: the cisterns' plan is missing (Assets/Luminar/Editor/Plans/cisterns.json). Run Tools/dungeons/cisterns.py."); return; }
        var plan = JsonUtility.FromJson<CSPlan>(File.ReadAllText(path));
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Cata = "cata4";
        cWall = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var sun = GameObject.Find("Directional Light"); if (sun != null) Object.DestroyImmediate(sun);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.17f, 0.14f, 0.10f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 12f; RenderSettings.fogEndDistance = 60f;
        RenderSettings.fogColor = new Color(0.07f, 0.055f, 0.035f);
        var cam = Camera.main; if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.05f, 0.04f, 0.03f); }

        cata = new GameObject("The Cisterns").transform;
        cStone = kStone = Matte("Cistern Sandstone", new Color(0.66f, 0.55f, 0.40f));
        cFloor = kFloor = Matte("Cistern Floor", new Color(0.58f, 0.47f, 0.33f));
        cDark = kDark = Matte("Cistern Dark", new Color(0.22f, 0.17f, 0.12f));
        dSand = Matte("Drifted Sand", new Color(0.80f, 0.68f, 0.47f));
        dBronze = Mat("Mirror Bronze", new Color(0.72f, 0.52f, 0.26f)); if (dBronze.HasProperty("_Smoothness")) dBronze.SetFloat("_Smoothness", 0.85f);
        dGilt = Glow("Stolen Gilt", new Color(0.80f, 0.60f, 0.22f), 0.25f); if (dGilt.HasProperty("_Smoothness")) dGilt.SetFloat("_Smoothness", 0.8f);
        dPlaster = Matte("Broken Plaster", new Color(0.86f, 0.82f, 0.74f));
        dSunCore = Glow("Sunlight Core", new Color(1f, 0.96f, 0.85f), 2.2f);
        dSunHalo = SunHaloMat("Sunlight Halo", new Color(1f, 0.82f, 0.48f), 1.2f);
        dSunBowl = Glow("Sun Bowl Bronze", new Color(0.85f, 0.62f, 0.28f), 0.6f);
        cBone = Matte("Yard Bone", new Color(0.86f, 0.82f, 0.70f));
        cWood = Matte("Cistern Timber", new Color(0.40f, 0.28f, 0.17f));
        cIron = Mat("Village Iron", new Color(0.30f, 0.30f, 0.32f));
        cGold = Mat("Knight Gold", new Color(0.83f, 0.66f, 0.29f));
        cMoss = dSand;
        sCrypt = cStone; sCryptDark = cDark;
        cPoints = new List<LuminarUsePoint>();
        cRooms = new List<LuminarDungeonMap.Room>();
        var cisternDemons = new List<LuminarClaw>(); var teacherFoes = new List<LuminarClaw>(); var other = new List<LuminarClaw>();

        // ---------- the rock ----------
        var rock = new GameObject("Rock").transform; rock.SetParent(cata, false);
        var keepCata = cata; cata = rock;
        foreach (var b in plan.boxes)
        {
            var a = b.a;
            switch (b.k)
            {
                case "floor": CB("Floor", a[0], a[1], a[2], a[3], a[4], a[5], cFloor); break;
                case "step": CB("Step", a[0], a[1], a[2], a[3], a[4], a[5], cFloor); break;
                case "roof": CB("Ceiling", a[0], a[1], a[2], a[3], a[4], a[5], cDark); break;
                default: CB("Rock Wall", a[0], a[1], a[2], a[3], a[4], a[5], cStone); break;
            }
        }
        cata = keepCata;
        foreach (var r in plan.rooms) cRooms.Add(new LuminarDungeonMap.Room { name = r.name, min = new Vector2(r.x0, r.z0), max = new Vector2(r.x1, r.z1), floorY = r.y });
        var rects = new Dictionary<string, (UnityEngine.Rect r, float y)>();
        foreach (var t in plan.things.Where(t => t.t == "clearrect")) rects[t.id] = (UnityEngine.Rect.MinMaxRect(t.x, t.z, t.x1, t.z1), t.y);
        bool InClear(string id, CSThing t) => rects.TryGetValue(id, out var q) && q.r.Contains(new Vector2(t.x, t.z)) && Mathf.Abs(t.y - q.y) < 0.6f;
        float wellShaft = plan.things.Where(t => t.t == "welltop").Select(t => t.h).DefaultIfEmpty(9f).First();
        Material cloth = Matte("Burial Cloak", new Color(0.78f, 0.70f, 0.56f)), clothB = Matte("Burial Cloak Indigo", new Color(0.26f, 0.30f, 0.46f)), niche = Matte("Niche Dark", new Color(0.12f, 0.09f, 0.06f));
        Material clay = Matte("Water-jar Clay", new Color(0.70f, 0.42f, 0.26f));

        // ---------- the light and what it touches ----------
        var beamGo = new GameObject("The Noon Light (sun, mirrors, images)"); beamGo.transform.SetParent(cata, false);
        var beam = beamGo.AddComponent<LuminarSunBeam>();
        beam.dungeon = Cata; beam.cleanFlag = "chapel:4"; beam.core = dSunCore; beam.halo = dSunHalo;
        if (plan.beam != null) { beam.rows = plan.beam.rows; beam.ox = plan.beam.ox; beam.zy = plan.beam.zy; }
        var suns = new List<LuminarSunBeam.Sun>(); var mirrors = new List<LuminarSunMirror>(); var idols = new List<LuminarSunIdol>(); var discs = new List<LuminarSunDisc>();
        const float BY = 1.74f;   // the browser's beam height (1.16 tiles)

        // ---------- what stands in it ----------
        Transform tombArrive = null, tombBack = null;
        var downPoints = new List<LuminarUsePoint>(); var upPoints = new List<LuminarUsePoint>();
        LuminarClaw warden = null;
        var pendingGates = new List<CSThing>(); var planks = new List<Transform>();
        foreach (var t in plan.things)
        {
            Vector3 p = new Vector3(t.x, t.y, t.z);
            switch (t.t)
            {
                case "chest":
                {
                    var what = t.s == "key" ? LuminarChest.Contents.SmallKey : t.s == "map" ? LuminarChest.Contents.Map : t.s == "compass" ? LuminarChest.Contents.Compass
                             : t.s == "bosskey" ? LuminarChest.Contents.BossKey : LuminarChest.Contents.Gold;
                    var ch = MakeChest(t.id, what, p, t.yaw, t.n > 0 ? t.n : 20);
                    if (what == LuminarChest.Contents.BossKey)
                        ch.lines = new[] { "Heavy, gold, and warm to the touch. A sun and a cross are cut into its bow.", "It opens the great door at the head of the cistern, and the stair to the nave, where the guardian waits." };
                    break;
                }
                case "tablet": Tablet(p, t.yaw, t.title, t.lines); break;
                case "book": Book(p, t.yaw, t.title, t.lines); break;
                case "sarcophagus":
                    Sarcophagus(p, t.yaw);
                    { var sd = Solid("Drifted Sand", cata, p + new Vector3(0.5f, 0.12f, 0.6f), new Vector3(1.4f, 0.24f, 0.9f), Quaternion.Euler(0, 20, 4), dSand); Object.DestroyImmediate(sd.GetComponent<Collider>()); }
                    break;
                case "pillar":
                    CB("Pillar", t.x - 0.5f, t.y, t.z - 0.5f, t.x + 0.5f, t.y + t.h, t.z + 0.5f, cStone);
                    CB("Pillar Foot", t.x - 0.65f, t.y, t.z - 0.65f, t.x + 0.65f, t.y + 0.35f, t.z + 0.65f, cDark, false);
                    { var sd = Solid("Drifted Sand", cata, p + new Vector3(-0.4f, 0.1f, 0.5f), new Vector3(1.6f, 0.2f, 1.0f), Quaternion.Euler(0, 35, 3), dSand); Object.DestroyImmediate(sd.GetComponent<Collider>()); }
                    break;
                case "ladder": SeaLadder(p, t.yaw, t.h); break;
                case "demon":
                {
                    int hp = t.s == "b" ? 88 : t.s == "s" ? 50 : t.s == "c" ? 62 : 56;
                    string nm = t.s == "b" ? "Brute" : t.s == "s" ? "Spitter" : t.s == "c" ? "Clawer" : "Pouncer";
                    bool inCistern = InClear("cistern", t), inTeacher = InClear("teacher", t);
                    Fiend(p, hp, 10, nm + (inCistern ? " (catacombs)" : inTeacher ? " (hall of the teacher)" : ""), inCistern ? cisternDemons : inTeacher ? teacherFoes : other);
                    break;
                }
                case "warden":
                    warden = MakeClaw(p, 300, 12, "The Gilded Warden");
                    warden.transform.SetParent(cata, true); warden.transform.localScale = Vector3.one * 1.7f;
                    teacherFoes.Add(warden);
                    break;
                case "pulley":
                {
                    Quaternion r = Quaternion.Euler(0, t.yaw, 0);
                    var arm = Solid("Pulley Bracket", cata, p + Vector3.up * (t.h + 0.5f) + r * new Vector3(0, 0, -0.15f), new Vector3(0.1f, 0.1f, 0.7f), r, cIron); Object.DestroyImmediate(arm.GetComponent<Collider>());
                    var wheel = Solid("Pulley Wheel", cata, p + Vector3.up * (t.h + 0.35f) + r * new Vector3(0, 0, -0.45f), new Vector3(0.06f, 0.34f, 0.34f), r, cIron); Object.DestroyImmediate(wheel.GetComponent<Collider>());
                    var go = new GameObject("Pulley (read)"); go.transform.SetParent(cata, false); go.transform.position = p + r * new Vector3(0, 0, -0.9f);
                    var pp = go.AddComponent<LuminarUsePoint>(); pp.action = LuminarUsePoint.ActionKind.Talk; pp.verb = "Look at"; pp.label = "an iron pulley on the caravan-master's perch"; pp.reach = 2f;
                    pp.lines = new[] { "An iron pulley on a bracket at the lip of the perch, far over your head. The caravan-master hauled himself up by it. No rope in it now.", "(A rope run through it would take you up. A later chapel's tool.)" };
                    cPoints.Add(pp);
                    break;
                }
                case "cracked":
                {
                    float wh = Mathf.Min(t.h, 6f);
                    var wall = Solid("Cracked Pier", cata, p + Vector3.up * wh / 2, t.ax ? new Vector3(t.w, wh, 0.9f) : new Vector3(0.9f, wh, t.w), Quaternion.identity, Matte("Cistern Cracked Pier", new Color(0.55f, 0.45f, 0.33f)), cWall);
                    wall.isStatic = false;
                    ToolGate("pier", "hammer", "A cracked pier", p + Vector3.back * 1.4f, new[] { wall }, null,
                        new[] { "A pier of stone blocks shoring up the well-shaft room behind it, cracked right through since the well went dry.", "(A smith's hammer would bring it down, and the shaft would still stand.)" },
                        new[] { "You swing Miriam's hammer and the pier comes down in a slide of blocks and sand. Behind it, the room at the foot of the old well-shaft." });
                    break;
                }
                case "door": case "greatdoor":
                {
                    bool great = t.t == "greatdoor"; float dh = Mathf.Min(t.h, 4.2f);
                    Vector3 approach = great ? Vector3.back * 1.4f : Vector3.left * 1.4f;   // the great door from the cistern side (south), the east door from the cistern (west)
                    MakeKeyDoor(great ? "great" : t.id, great, p, t.ax, t.w, dh, approach);
                    if (t.h > dh + 0.1f) CB("Lintel", t.x - (t.ax ? t.w / 2 : 0.75f), t.y + dh, t.z - (t.ax ? 0.75f : t.w / 2), t.x + (t.ax ? t.w / 2 : 0.75f), t.y + t.h + 0.1f, t.z + (t.ax ? 0.75f : t.w / 2), cStone);
                    break;
                }
                case "gate": pendingGates.Add(t); break;
                case "sun":
                {
                    // a shaft of noon light down through the rock, into a bronze bowl that throws it level along the floor
                    int dir = t.s == "e" ? 1 : t.s == "s" ? 2 : t.s == "w" ? 3 : 0;
                    suns.Add(new LuminarSunBeam.Sun { gx = t.gx, gy = t.gy, dir = dir, y = t.y + BY });
                    Column(cata, "Sun Bowl Stand", p, 0.7f, 1.3f, cStone);
                    var bowl = Solid("Sun Bowl", cata, p + Vector3.up * 1.5f, new Vector3(1.0f, 0.35f, 1.0f), Quaternion.Euler(0, 45, 0), dSunBowl); Object.DestroyImmediate(bowl.GetComponent<Collider>());
                    var shaft = Solid("Shaft of Noon Light", cata, p + Vector3.up * (1.7f + (t.h - 1.7f) / 2), new Vector3(1.1f, t.h - 1.7f, 1.1f), Quaternion.identity, dSunHalo); Object.DestroyImmediate(shaft.GetComponent<Collider>());
                    shaft.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                    var l = new GameObject("Noon Light").AddComponent<Light>(); l.transform.SetParent(cata, false); l.transform.position = p + Vector3.up * 2.4f;
                    l.type = LightType.Point; l.range = 11f; l.intensity = 2.2f; l.color = new Color(1f, 0.86f, 0.6f); l.shadows = LightShadows.None;
                    var go = new GameObject("Sun Bowl (read)"); go.transform.SetParent(cata, false); go.transform.position = p + Vector3.back * 1.2f;
                    var sp = go.AddComponent<LuminarUsePoint>(); sp.action = LuminarUsePoint.ActionKind.Talk; sp.verb = "Look at"; sp.label = "the sun bowl"; sp.reach = 2f;
                    sp.lines = new[] { "A bronze bowl on a stone stand, right under a shaft cut up through the rock to the sky. The noon sun comes down it, and the bowl throws it level along the floor.", "The brothers' mirrors carried it on from here, room to room." };
                    cPoints.Add(sp);
                    break;
                }
                case "mirror":
                {
                    bool empty = t.s == "empty";
                    var holder = new GameObject(empty ? "The Empty Mirror-bracket" : "Mirror Stand").transform; holder.SetParent(cata, false); holder.position = p;
                    Column(holder, "Stand Foot", p, 0.65f, 0.15f, cDark);
                    Column(holder, "Stand Post", p, 0.12f, 1.35f, cWood);
                    var yoke = new GameObject("Yoke").transform; yoke.SetParent(holder, false); yoke.position = p + Vector3.up * BY;
                    foreach (int s in new[] { -1, 1 }) { var arm = Solid("Yoke Arm", yoke, yoke.position + yoke.right * s * 0.62f, new Vector3(0.07f, 0.9f, 0.07f), Quaternion.identity, cIron); Object.DestroyImmediate(arm.GetComponent<Collider>()); }
                    var glassRoot = new GameObject("Glass").transform; glassRoot.SetParent(yoke, false);
                    var glass = Solid("Bronze Mirror", glassRoot, yoke.position, new Vector3(1.1f, 1.1f, 0.06f), Quaternion.identity, dBronze); Object.DestroyImmediate(glass.GetComponent<Collider>()); glass.isStatic = false;
                    var sheen = Solid("Mirror Sheen", glassRoot, yoke.position + Vector3.forward * 0.04f, new Vector3(1.0f, 1.0f, 0.02f), Quaternion.identity, dSunCore); Object.DestroyImmediate(sheen.GetComponent<Collider>()); sheen.isStatic = false;
                    sheen.GetComponent<Renderer>().enabled = false;
                    var block = Solid("Stand (blocks)", holder, p + Vector3.up * 0.9f, new Vector3(0.6f, 1.8f, 0.6f), Quaternion.identity, cWood); block.GetComponent<Renderer>().enabled = false;
                    var m = holder.gameObject.AddComponent<LuminarSunMirror>();
                    m.gx = t.gx; m.gy = t.gy; m.start = t.n; m.empty = empty; m.dungeon = Cata; m.yoke = yoke; m.glass = glassRoot.gameObject; m.sheen = sheen.GetComponent<Renderer>();
                    yoke.localRotation = Quaternion.Euler(0, t.n == 0 ? 135f : 45f, 0);
                    if (empty) glassRoot.gameObject.SetActive(false);
                    var go = new GameObject(empty ? "Bracket (use)" : "Mirror (use)"); go.transform.SetParent(holder, false); go.transform.position = p;
                    var up = go.AddComponent<LuminarUsePoint>(); up.action = LuminarUsePoint.ActionKind.Mirror; up.mirror = m; up.label = empty ? "the empty bracket" : "the mirror"; up.reach = 1.9f;
                    cPoints.Add(up);
                    mirrors.Add(m);
                    break;
                }
                case "disc":
                {
                    var holder = new GameObject("The Sun-disc").transform; holder.SetParent(cata, false); holder.position = p;
                    Column(holder, "Disc Post", p, 0.3f, 1.3f, cStone);
                    var face = Solid("Sun-disc (gilt)", holder, p + Vector3.up * BY, new Vector3(1.0f, 1.0f, 0.12f), Quaternion.identity, Glow("Sun-disc Face", new Color(0.55f, 0.38f, 0.12f), 0.3f)); face.isStatic = false;
                    for (int k = 0; k < 8; k++) { var ray = Solid("Disc Ray", holder, p + Vector3.up * BY + Quaternion.Euler(0, 0, k * 45) * Vector3.up * 0.62f + Vector3.back * 0.02f, new Vector3(0.1f, 0.28f, 0.08f), Quaternion.Euler(0, 0, k * 45), dGilt); Object.DestroyImmediate(ray.GetComponent<Collider>()); }
                    var gl = new GameObject("Disc Glow").AddComponent<Light>(); gl.transform.SetParent(holder, false); gl.transform.position = p + Vector3.up * BY + Vector3.forward * 0.6f;
                    gl.type = LightType.Point; gl.range = 7f; gl.intensity = 0f; gl.color = new Color(1f, 0.8f, 0.4f); gl.shadows = LightShadows.None;
                    var d = holder.gameObject.AddComponent<LuminarSunDisc>(); d.gx = t.gx; d.gy = t.gy; d.face = face.GetComponent<Renderer>(); d.glow = gl;
                    discs.Add(d);
                    var go = new GameObject("Sun-disc (read)"); go.transform.SetParent(holder, false); go.transform.position = p + Vector3.forward * 1.2f;
                    var sp = go.AddComponent<LuminarUsePoint>(); sp.action = LuminarUsePoint.ActionKind.Talk; sp.verb = "Look at"; sp.label = "the sun-disc"; sp.reach = 1.8f;
                    sp.lines = new[] { "A disc of gilt bronze on a post, a sun with eight rays, facing up the hall. It is cold, and dull.", "(The light on it would warm it.)" };
                    cPoints.Add(sp);
                    break;
                }
                case "idol":
                {
                    var holder = new GameObject("An Image of the Teacher").transform; holder.SetParent(cata, false); holder.SetPositionAndRotation(p, Quaternion.Euler(0, t.yaw, 0));
                    CB("Plinth", t.x - 0.55f, t.y, t.z - 0.55f, t.x + 0.55f, t.y + 0.25f, t.z + 0.55f, cDark, false);
                    var fig = new GameObject("The Image (gilt over plaster)").transform; fig.SetParent(holder, false); fig.localPosition = Vector3.up * 0.25f; fig.localRotation = Quaternion.identity;
                    BuildHuman(fig, new HumanLook { skin = dGilt, hair = dGilt, top = dGilt, top2 = dGilt, legs = dGilt, boots = dGilt, belt = dGilt, dark = cDark, s = 1.05f });
                    var lamp = Solid("Gilt Lamp held up", fig, holder.position + holder.rotation * new Vector3(0.35f, 2.2f, 0.25f), new Vector3(0.18f, 0.24f, 0.18f), holder.rotation, dSunBowl); Object.DestroyImmediate(lamp.GetComponent<Collider>());
                    var block = Solid("Image (blocks)", fig, p + Vector3.up * 1.2f, new Vector3(0.7f, 2.0f, 0.7f), Quaternion.identity, dGilt); block.GetComponent<Renderer>().enabled = false; block.isStatic = false;
                    var rub = new GameObject("Rubble (gilt and plaster)").transform; rub.SetParent(holder, false); rub.localPosition = Vector3.zero;
                    for (int k = 0; k < 7; k++) { var c = Solid("Plaster", rub, p + new Vector3(((k * 37) % 9 - 4) * 0.12f, 0.3f + (k % 3) * 0.08f, ((k * 53) % 7 - 3) * 0.13f), new Vector3(0.28f, 0.16f, 0.22f), Quaternion.Euler(k * 23, k * 41, k * 13), k % 3 == 0 ? dGilt : dPlaster); Object.DestroyImmediate(c.GetComponent<Collider>()); c.isStatic = false; }
                    rub.gameObject.SetActive(false);
                    var gl = new GameObject("Blister Glow").AddComponent<Light>(); gl.transform.SetParent(holder, false); gl.transform.localPosition = new Vector3(0, 1.6f, 0.4f);
                    gl.type = LightType.Point; gl.range = 4f; gl.intensity = 0f; gl.color = new Color(1f, 0.85f, 0.55f); gl.shadows = LightShadows.None;
                    var idol = holder.gameObject.AddComponent<LuminarSunIdol>(); idol.gx = t.gx; idol.gy = t.gy; idol.dungeon = Cata; idol.figure = fig.gameObject; idol.rubble = rub.gameObject; idol.glow = gl;
                    idols.Add(idol);
                    var go = new GameObject("Image (read)"); go.transform.SetParent(fig, false); go.transform.position = p + holder.forward * 1.1f;
                    var sp = go.AddComponent<LuminarUsePoint>(); sp.action = LuminarUsePoint.ActionKind.Talk; sp.verb = "Look at"; sp.label = "an image of the Teacher"; sp.reach = 1.6f;
                    sp.lines = new[] { "A kindly man in a robe, gilt over plaster, his lamp held up for the road. The face is gentle and a little sad.", "His hands are smooth. There are no wounds in them.", "(A blade only chips the gilt. Nothing here would bring it down, but the light might.)" };
                    cPoints.Add(sp);
                    break;
                }
                case "crumble":
                {
                    var pl = Solid("Crumbling Flag", cata, p + Vector3.down * 0.15f, new Vector3(1.48f, 0.3f, 1.48f), Quaternion.Euler(0, (t.gx * 7 + t.gy * 3) % 5 - 2, 0), Matte("Crumbling Sandstone", new Color(0.62f, 0.50f, 0.36f)));
                    pl.isStatic = false; planks.Add(pl.transform);
                    for (int k = 0; k < 2; k++) { var cr = Solid("Crack", pl.transform, p + new Vector3((k - 0.5f) * 0.4f, 0.005f, 0.1f * k), new Vector3(0.04f, 0.02f, 1.0f), Quaternion.Euler(0, 20 + k * 50, 0), cDark); Object.DestroyImmediate(cr.GetComponent<Collider>()); cr.isStatic = false; }
                    break;
                }
                case "exit":
                {
                    var go = new GameObject("Up the Rope Ladder"); go.transform.SetParent(cata, false); go.transform.position = p;
                    var ep = go.AddComponent<LuminarUsePoint>(); ep.action = LuminarUsePoint.ActionKind.Enter; ep.label = "the rope ladder (up to the market square)"; ep.scene = "LuminarWorld"; ep.arriveAt = "Dry Well Lip"; ep.reach = 2f;
                    cPoints.Add(ep);
                    var foot = new GameObject("Well Ladder Foot"); foot.transform.SetParent(cata, false); foot.transform.SetPositionAndRotation(new Vector3(t.arrive[0], t.arrive[1] + 0.05f, t.arrive[2]), Quaternion.Euler(0, t.yaw, 0));
                    // the shaft overhead, the rope ladder hanging down it, a little daylight from the top
                    var lad = Solid("Rope Ladder", cata, p + new Vector3(0, wellShaft / 2, 0), new Vector3(0.6f, wellShaft, 0.05f), Quaternion.Euler(0, t.yaw, 0), Matte("Rope", new Color(0.66f, 0.55f, 0.36f))); Object.DestroyImmediate(lad.GetComponent<Collider>());
                    var day = new GameObject("Daylight down the Well").AddComponent<Light>(); day.transform.SetParent(cata, false); day.transform.position = p + Vector3.up * 8f;
                    day.type = LightType.Point; day.range = 22f; day.intensity = 2.0f; day.color = new Color(1f, 0.93f, 0.8f); day.shadows = LightShadows.None;
                    break;
                }
                case "nave":
                {
                    var go = new GameObject("Up to the Nave"); go.transform.SetParent(cata, false); go.transform.position = p;
                    var np = go.AddComponent<LuminarUsePoint>(); np.action = LuminarUsePoint.ActionKind.Enter; np.label = "the stair to the nave"; np.scene = "DusthavenSanctum"; np.reach = 2f;   // the nave is the next piece to build
                    np.lines = new[] { "The stair goes up toward the chapel. It is warm here, warmer than the noon, and there is a smell of hot ash." };
                    cPoints.Add(np);
                    var foot = new GameObject("Nave Stair Foot"); foot.transform.SetParent(cata, false); foot.transform.SetPositionAndRotation(new Vector3(t.arrive[0], t.arrive[1] + 0.05f, t.arrive[2]), Quaternion.Euler(0, t.yaw, 0));
                    break;
                }
                case "down": case "up":
                {
                    var go = new GameObject(t.t == "down" ? "Down to the Tomb" : "Up to the Hall"); go.transform.SetParent(cata, false); go.transform.position = p;
                    var sp = go.AddComponent<LuminarUsePoint>(); sp.action = LuminarUsePoint.ActionKind.Enter; sp.reach = 2f;
                    sp.label = t.t == "down" ? "the stair down to the tomb" : "the stair up to the Hall of the Teacher";
                    cPoints.Add(sp); (t.t == "down" ? downPoints : upPoints).Add(sp);
                    var arrive = new GameObject(t.t == "down" ? "Tomb Stair Head (back up)" : "Tomb Arrival").transform; arrive.SetParent(cata, false);
                    arrive.SetPositionAndRotation(new Vector3(t.arrive[0], t.arrive[1] + 0.05f, t.arrive[2]), Quaternion.Euler(0, t.yaw, 0));
                    if (t.t == "down") tombBack = arrive; else tombArrive = arrive;
                    break;
                }
                case "firebowl": MakeBrazier(cata, p, true, 0f, "a fire-bowl by the tomb", cPoints); break;
                case "lamp":
                    Column(cata, "Lamp Stand", p, 0.12f, 1.1f, cIron);
                    { var f = Flame(cata, Vector3.zero, 0.14f, 8f); f.transform.position = p + Vector3.up * 1.25f; }
                    break;
                case "tomb": BuildJosiahTomb(p); break;
                case "shaft":   // an old access shaft up through the rock to the sky: a column of daylight
                {
                    var col = Solid("Daylight down a Shaft", cata, p + Vector3.up * t.h / 2, new Vector3(1.2f, t.h, 1.2f), Quaternion.identity, dSunHalo); Object.DestroyImmediate(col.GetComponent<Collider>());
                    col.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                    var l = new GameObject("Shaft Light").AddComponent<Light>(); l.transform.SetParent(cata, false); l.transform.position = p + Vector3.up * 2.2f;
                    l.type = LightType.Point; l.range = 9f; l.intensity = 1.3f; l.color = new Color(1f, 0.9f, 0.72f); l.shadows = LightShadows.None;
                    var sd = Solid("Sand under the Shaft", cata, p + Vector3.up * 0.08f, new Vector3(1.6f, 0.16f, 1.4f), Quaternion.Euler(0, t.x * 13f, 2), dSand); Object.DestroyImmediate(sd.GetComponent<Collider>());
                    break;
                }
                case "sand":
                    for (int k = 0; k < 3; k++) { var sd = Solid("Sand Drift", cata, p + Quaternion.Euler(0, t.yaw + k * 120, 0) * Vector3.forward * 0.35f + Vector3.up * (0.1f + k * 0.04f), new Vector3(1.5f - k * 0.3f, 0.22f, 1.1f - k * 0.2f), Quaternion.Euler(k * 3, t.yaw + k * 40, 0), dSand); Object.DestroyImmediate(sd.GetComponent<Collider>()); }
                    break;
                case "jars":
                {
                    for (int k = 0; k < 4; k++)
                    {
                        Vector3 q = p + Quaternion.Euler(0, t.yaw + k * 90, 0) * Vector3.forward * (0.38f + (k % 2) * 0.1f);
                        Column(cata, "Water-jar", q, 0.42f - (k % 2) * 0.08f, 0.75f - (k % 2) * 0.2f, clay);
                        var neck = Solid("Jar Neck", cata, q + Vector3.up * (0.8f - (k % 2) * 0.2f), new Vector3(0.16f, 0.14f, 0.16f), Quaternion.identity, clay); Object.DestroyImmediate(neck.GetComponent<Collider>());
                    }
                    break;
                }
                case "loculi":   // burial niches cut in tiers into the wall, the dead wrapped in their cloaks, a camel-bell by some
                {
                    Quaternion r = Quaternion.Euler(0, t.yaw, 0);
                    int tiers = Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(t.h, 6f) - 0.4f) / 1.05f), 1, 4);
                    for (int k = 0; k < tiers; k++)
                    {
                        float y = 0.45f + k * 1.05f;
                        var hole = Solid("Niche", cata, p + Vector3.up * (y + 0.32f) + r * new Vector3(0, 0, 0.03f), new Vector3(1.15f, 0.62f, 0.06f), r, niche); Object.DestroyImmediate(hole.GetComponent<Collider>());
                        var lip = Solid("Niche Lip", cata, p + Vector3.up * y + r * new Vector3(0, 0, 0.07f), new Vector3(1.3f, 0.08f, 0.14f), r, cStone); Object.DestroyImmediate(lip.GetComponent<Collider>());
                        if ((t.n + k) % 4 == 3) continue;   // an empty one
                        var body = Solid("The Dead (wrapped)", cata, p + Vector3.up * (y + 0.17f) + r * new Vector3(0, 0, 0.1f), new Vector3(1.0f, 0.24f, 0.12f), r, (t.n + k) % 3 == 0 ? clothB : cloth); Object.DestroyImmediate(body.GetComponent<Collider>());
                        if ((t.n + k) % 5 == 1) { var bell = Solid("Camel-bell", cata, p + Vector3.up * (y + 0.12f) + r * new Vector3(0.45f, 0, 0.16f), new Vector3(0.1f, 0.14f, 0.1f), r, cGold); Object.DestroyImmediate(bell.GetComponent<Collider>()); }
                    }
                    break;
                }
            }
        }
        foreach (var sp in downPoints) sp.warpTo = tombArrive;
        foreach (var sp in upPoints) sp.warpTo = tombBack;

        // ---------- the errands (the browser's side quests for Dusthaven) ----------
        Vector3 Gd(float gx, float gy, float h) => plan.beam == null ? Vector3.zero : new Vector3((gx + plan.beam.ox) * 1.5f, plan.beam.oy + h * 1.5f, (plan.beam.zy - gy) * 1.5f);
        Material jarClay = Matte("Water-jar Clay", new Color(0.70f, 0.42f, 0.26f)), wax = Matte("Jar Wax", new Color(0.85f, 0.70f, 0.40f));
        // Old Hagar's: Keturah's tomb in the catacombs, a rayed sun at its head, her water-jar beside it, still sealed
        var ketT = plan.things.Where(t => t.t == "sarcophagus" && t.lvl == 0).OrderBy(t => (new Vector3(t.x, t.y, t.z) - Gd(29, 72, 2)).sqrMagnitude).FirstOrDefault();
        if (ketT != null)
        {
            Vector3 at = new Vector3(ketT.x, ketT.y, ketT.z);
            var sunC = Solid("Rayed Sun (carved)", cata, at + new Vector3(0, 0.95f, 0.9f), new Vector3(0.5f, 0.04f, 0.5f), Quaternion.Euler(0, 45, 0), cGold); Object.DestroyImmediate(sunC.GetComponent<Collider>());
            var jar = new GameObject("Keturah's Water-jar").transform; jar.SetParent(cata, false);
            Column(jar, "Water-jar", at + new Vector3(0.95f, 0, 1.0f), 0.5f, 0.9f, jarClay);
            var seal = Solid("Wax Seal", jar, at + new Vector3(0.95f, 0.98f, 1.0f), new Vector3(0.2f, 0.06f, 0.2f), Quaternion.identity, wax); Object.DestroyImmediate(seal.GetComponent<Collider>());
            var go = new GameObject("Errand: Keturah's tomb"); go.transform.SetParent(cata, false); go.transform.position = at + new Vector3(0, 0, 1.7f);
            var ep = go.AddComponent<LuminarUsePoint>(); ep.action = LuminarUsePoint.ActionKind.Errand; ep.errand = "q4a"; ep.verb = "Kneel at"; ep.label = "the tomb with the rayed sun at its head"; ep.reach = 1.9f;
            cPoints.Add(ep);
            var spot = go.AddComponent<LuminarErrandSpot>(); spot.errand = "q4a"; spot.hideWhenFound = new[] { jar.gameObject };
        }
        // Jethro's: his daughter Zipporah, on the floor of the reservoir by the way down to the Hall of the Teacher
        {
            Vector3 at = Gd(66.5f, 51f, 2f);
            GameObject zip = Npc("Zipporah", at, null, 0.85f, "child");
            zip.transform.SetParent(cata, true); zip.transform.rotation = Quaternion.Euler(0, 160f, 0);
            zip.GetComponent<LuminarRig>().pose = LuminarRig.Pose.SitGround;
            var go = new GameObject("Errand: Zipporah"); go.transform.SetParent(zip.transform, false);
            var zp = go.AddComponent<LuminarUsePoint>(); zp.action = LuminarUsePoint.ActionKind.Errand; zp.errand = "q4b"; zp.verb = "Talk to"; zp.label = "a girl sitting by the way down"; zp.reach = 2.2f;
            zp.lines = new[] {
                "(A girl of twelve or so sits hugging her knees on the reservoir floor, looking down the passage toward the hall.)",
                "“I went down to see the images. Everyone says how beautiful he is, the Teacher, with his lamp.”",
                "“There's gilt flaking off one of them, and underneath it's only plaster, and it's hollow. They're all hollow. I didn't want to see any more.”",
                "“…Will you walk me to the ladder? I want to ask Brother Elam something. Lots of things.”",
                "She goes off up the ledge ladder ahead of you, quick and sure." };
            cPoints.Add(zp);
            var zspot = new GameObject("Zipporah (errand)").AddComponent<LuminarErrandSpot>(); zspot.transform.SetParent(cata, false); zspot.errand = "q4b"; zspot.hideWhenFound = new[] { zip };
        }
        // Brother Elam's: the plain wooden cross put away at the back of the vault behind the images
        {
            Vector3 at = Gd(85.9f, 66.6f, 0f);
            var cross = new GameObject("The Plain Cross (in the vault)").transform; cross.SetParent(cata, false);
            var up = Solid("Cross Upright", cross, at + new Vector3(0, 1.0f, 0), new Vector3(0.14f, 2.0f, 0.1f), Quaternion.Euler(0, 0, 8), cWood); Object.DestroyImmediate(up.GetComponent<Collider>());
            var arm = Solid("Cross Arm", cross, at + new Vector3(0.1f, 1.45f, 0), new Vector3(0.9f, 0.12f, 0.1f), Quaternion.Euler(0, 0, 8), cWood); Object.DestroyImmediate(arm.GetComponent<Collider>());
            var wrap = Solid("Moth-eaten Cloth", cross, at + new Vector3(0, 0.3f, 0.1f), new Vector3(0.6f, 0.6f, 0.08f), Quaternion.identity, cloth); Object.DestroyImmediate(wrap.GetComponent<Collider>());
            var go = new GameObject("Errand: the cross"); go.transform.SetParent(cata, false); go.transform.position = at + new Vector3(-0.6f, 0, 0.4f);
            var xp = go.AddComponent<LuminarUsePoint>(); xp.action = LuminarUsePoint.ActionKind.Errand; xp.errand = "q4c"; xp.verb = "Look at"; xp.label = "something wrapped in a cloth"; xp.reach = 1.8f;
            cPoints.Add(xp);
            var xspot = go.AddComponent<LuminarErrandSpot>(); xspot.errand = "q4c"; xspot.hideWhenFound = new[] { cross.gameObject };
        }
        beam.suns = suns.ToArray(); beam.mirrors = mirrors.ToArray(); beam.idols = idols.ToArray(); beam.discs = discs.ToArray();

        // ---------- the crumbling ledge: each flag bears you a moment, then drops; it is back a while later ----------
        if (planks.Count > 0)
        {
            var cb = new GameObject("The Crumbling Ledge").AddComponent<LuminarCrumbleBridge>(); cb.transform.SetParent(cata, false);
            cb.planks = planks.ToArray(); cb.holds = 0.45f; cb.regrow = 8f;
            cb.chasm = new Bounds(new Vector3(0, -999f, 0), Vector3.zero); cb.fallY = -9999f;   // a fall only drops you to the passage floor; the ladders climb back
            cb.ledges = new Bounds[0]; cb.ledgeSpots = new Vector3[0];
        }

        // ---------- the demons, the warden, and the gates ----------
        var cisternClear = new GameObject("Cistern Demons (clear)").AddComponent<LuminarRoomClear>(); cisternClear.transform.SetParent(cata, false);
        cisternClear.dungeon = Cata; cisternClear.id = "cistern"; cisternClear.claws = cisternDemons.ToArray();
        cisternClear.message = "The cistern falls quiet. The bars over the alcove in the west wall grind up.";
        var teacherClear = new GameObject("Hall of the Teacher (clear)").AddComponent<LuminarRoomClear>(); teacherClear.transform.SetParent(cata, false);
        teacherClear.dungeon = Cata; teacherClear.id = "teacher"; teacherClear.claws = teacherFoes.ToArray();
        teacherClear.message = "The Gilded Warden falls. In the south wall a gate grinds up over a stair going down: to the tomb.";
        var idolsDown = new GameObject("Every Image Down").AddComponent<LuminarIdolsDown>(); idolsDown.transform.SetParent(cata, false); idolsDown.beam = beam;
        foreach (var t in pendingGates)
        {
            Vector3 p = new Vector3(t.x, t.y, t.z); float gh = Mathf.Min(t.h, 4.2f);
            MonoBehaviour sw = t.id == "1" ? (MonoBehaviour)(discs.Count > 0 ? discs[0] : null) : t.id == "2" ? cisternClear : t.id == "4" ? idolsDown : teacherClear;
            string msg = t.id == "1" ? "The light strikes the sun-disc full on, and the bars over the little alcove grind up."
                       : t.id == "4" ? "The last image comes down in a heap of gilt and plaster, and in the east wall the vault gate grinds up." : "";
            var root = new GameObject("Iron Gate " + t.id).transform; root.SetParent(cata, false); root.position = p;
            for (float o = -t.w / 2 + 0.13f; o < t.w / 2; o += 0.26f)
            { var bar = Solid("Bar", root, p + (t.ax ? new Vector3(o, gh / 2, 0) : new Vector3(0, gh / 2, o)), new Vector3(0.08f, gh, 0.08f), Quaternion.identity, cIron); bar.isStatic = false; Object.DestroyImmediate(bar.GetComponent<Collider>()); }
            var block = Solid("Gate (blocks)", root, p + Vector3.up * gh / 2, t.ax ? new Vector3(t.w, gh, 0.14f) : new Vector3(0.14f, gh, t.w), Quaternion.identity, cStone, cWall);
            block.isStatic = false; block.GetComponent<Renderer>().enabled = false;
            var lk = new GameObject("Iron Gate " + t.id + " (lock)").AddComponent<LuminarLock>(); lk.transform.SetParent(cata, false);
            lk.slide = root; lk.slideBy = new Vector3(0, gh + 0.2f, 0); lk.switches = new[] { sw }; lk.message = msg;
            if (t.h > gh + 0.1f) CB("Gate Lintel", t.x - (t.ax ? t.w / 2 : 0.75f), t.y + gh + 0.3f, t.z - (t.ax ? 0.75f : t.w / 2), t.x + (t.ax ? t.w / 2 : 0.75f), t.y + t.h + 0.1f, t.z + (t.ax ? 0.75f : t.w / 2), cStone);
        }

        // ---------- the dark store ----------
        var dark = new GameObject("The Dark Store (no lamp)").AddComponent<LuminarDarkZone>(); dark.transform.SetParent(cata, false);
        dark.boxes = plan.things.Where(t => t.t == "dark").Select(t => { var b = new Bounds(); b.SetMinMax(new Vector3(t.x, t.y, t.z), new Vector3(t.x1, t.y1, t.z1)); return b; }).ToArray();

        // lamps in the niches, and a warm glow in the big rooms (the cisterns were lit, once)
        foreach (var r in plan.rooms.Where(r => r.lvl == 0))
        {
            float w = r.x1 - r.x0, d = r.z1 - r.z0; if (w * d < 30f) continue;
            var l = new GameObject("Cistern Glow (" + r.name + ")").AddComponent<Light>(); l.transform.SetParent(cata, false); l.transform.position = new Vector3((r.x0 + r.x1) / 2, r.y + 4.5f, (r.z0 + r.z1) / 2);
            l.type = LightType.Point; l.range = Mathf.Clamp(Mathf.Max(w, d) * 0.8f, 8f, 30f); l.intensity = r.name == "The Dark Store" ? 0f : 0.8f; l.color = new Color(1f, 0.82f, 0.6f); l.shadows = LightShadows.None;
        }

        // ===== the knight, the save, the map =====
        var start = plan.things.First(t => t.t == "exit");
        LuminarKnight knight = MakeKnight(new Vector3(start.arrive[0], start.arrive[1] + 0.05f, start.arrive[2]));
        var allClaws = new List<LuminarClaw>(cisternDemons); allClaws.AddRange(teacherFoes); allClaws.AddRange(other);
        Wire(knight, allClaws, cWall);
        knight.enemy = null; knight.showDebugHud = false;
        var interactor = knight.gameObject.AddComponent<LuminarInteractor>();
        interactor.walls = 1 << cWall;
        AddSeats(cata, cPoints);
        interactor.points = cPoints.ToArray();
        knight.interactions = interactor;
        knight.gameObject.AddComponent<LuminarFallGuard>();
        knight.orbit.distance = 4.2f; knight.orbit.pivotHeight = 1.55f; knight.orbit.shoulder = 0.55f;
        new GameObject("Luminar Game (save)").AddComponent<LuminarGame>();
        var map = new GameObject("Dungeon Map (Tab)").AddComponent<LuminarDungeonMap>();
        map.dungeon = Cata; map.title = "The Cisterns of the Caravan-folk"; map.rooms = cRooms.ToArray();
        map.intro = new[] {
            "Dry, warm air, and sand underfoot: sand drifted in down the well-shaft, years of it. The caravan-folk of Dusthaven are buried here, in the cisterns their fathers cut.",
            "The chapel overhead is bound by the dark. The way to it is down, through the old cisterns.",
            "Shafts of noon light come down through the rock, and bronze stands stand in the dark to carry it. Doors stay open once opened; halls stay cleared. Look for keys, and the map." };
        BuildHud(knight, interactor, null, mockupLayout: true, questTitle: "The Words Are Wrong", questStep: "Find the way through the cisterns to the chapel");
        Save(scene, CisternsScene);
        Cata = "cata0";
        Debug.Log($"[Luminar] The cisterns: {plan.boxes.Length} pieces of rock, {cRooms.Count} rooms on the map, {cPoints.Count} things to use, {allClaws.Count} demons, {idols.Count} images, {mirrors.Count} mirrors.");
    }

    // General Josiah's tomb, under its dome and oculus: empty, his round bronze mirror in the dust where he lay
    static void BuildJosiahTomb(Vector3 at)
    {
        CB("Tomb Dais", at.x - 3.5f, at.y, at.z - 3f, at.x + 3.5f, at.y + 0.3f, at.z + 3f, cDark);
        Sarcophagus(at + Vector3.up * 0.3f, 0f, open: true);
        var relic = new GameObject("The Mirror in the Dust").transform; relic.SetParent(cata, false);
        { var mr = Solid("Round Bronze Mirror", relic, at + new Vector3(1.5f, 0.33f, -1.3f), new Vector3(0.6f, 0.04f, 0.6f), Quaternion.Euler(0, 20, 0), dBronze); Object.DestroyImmediate(mr.GetComponent<Collider>()); }
        var oculus = new GameObject("Light from the Oculus").AddComponent<Light>(); oculus.transform.SetParent(cata, false); oculus.transform.position = at + Vector3.up * 9f;
        oculus.type = LightType.Spot; oculus.spotAngle = 40f; oculus.range = 16f; oculus.intensity = 3f; oculus.color = new Color(1f, 0.9f, 0.7f); oculus.transform.rotation = Quaternion.Euler(90, 0, 0);
        var ghostRoot = new GameObject("General Josiah (in light)"); ghostRoot.transform.SetParent(cata, false);
        ghostRoot.transform.SetPositionAndRotation(at + new Vector3(0, 0.3f, 2.4f), Quaternion.Euler(0, 180f, 0));
        Material glow = Glow("Cata Ghost Light", new Color(0.70f, 0.82f, 1f), 1.6f);
        BuildHuman(ghostRoot.transform, new HumanLook { skin = glow, hair = glow, top = glow, top2 = glow, legs = glow, boots = glow, belt = glow, dark = Glow("Cata Ghost Eyes", new Color(1f, 1f, 1f), 3f) });
        var ghostLight = new GameObject("Ghost Light").AddComponent<Light>(); ghostLight.transform.SetParent(ghostRoot.transform, false); ghostLight.transform.localPosition = new Vector3(0, 1.4f, 0.4f);
        ghostLight.type = LightType.Point; ghostLight.range = 12f; ghostLight.intensity = 2.5f; ghostLight.color = new Color(0.75f, 0.85f, 1f);
        var tombGo = new GameObject("The Tomb"); tombGo.transform.SetParent(cata, false); tombGo.transform.position = at + Vector3.back * 1.6f;
        var tomb = tombGo.AddComponent<LuminarTomb>();
        tomb.dungeon = Cata; tomb.general = "General Josiah"; tomb.tool = "mirror"; tomb.place = "the cisterns under Dusthaven's dry well"; tomb.cleanFlag = "chapel:4";
        tomb.ghost = ghostRoot; tomb.relicInDust = relic.gameObject;
        tomb.open = new[] { "The tomb lies open, the lid pushed aside, and it is empty. Only a round mirror of polished bronze lies in the dust where he was laid, turned up to the light.", "You kneel. And the dome fills with a light that is brighter than the noon." };
        tomb.vision = new[] {
            "Do not be afraid. I am not a ghost, knight. I am dead, and my body is not here.",
            "I fell fifteen years ago, when the shadow came up the dry well and took Dusthaven. Within the month it carried me out of this tomb and up into the nave, and hung me there in chains. But the dead are not lost to God. He lets you see me now, as He sees me.",
            "I preached a Christ my people could carry home: a good teacher, a brave man, a lamp for the road. Nothing they would need saving by. They loved it. They built Him a hall and filled it with His image: a kindly man with a lamp, and no wounds in His hands.",
            "And a lamp, knight, cannot raise the dead. When the Ember Hollow came, the lamp I had given them was all they had, and it went out.",
            "Before you go up, answer the lie I preached." };
        tomb.question = "The lie was: “He was a good man and a great teacher, and He was nothing more than that.” Which word answers it?";
        tomb.answers = new[] { "“And the Word was made flesh, and dwelt among us, full of grace and truth.” (John 1:14)", "“A soft answer turneth away wrath: but grievous words stir up anger.” (Proverbs 15:1)",
                               "“To every thing there is a season, and a time to every purpose under the heaven.” (Ecclesiastes 3:1)", "“The LORD is my light and my salvation; whom shall I fear?” (Psalm 27:1)" };
        tomb.right = 0;
        tomb.wrong = new[] { "That is a true word. But it does not answer the lie. Who was He: only a teacher, or the Word who was God, made flesh?" };
        tomb.give = new[] {
            "The Word made flesh. Not a good man lifted up, but God come down: truly God, to save; truly man, to stand where we stand. That is the lie answered.",
            "Then take my mirror. I polished this glass every morning and never once looked into it. It does not shine by itself. Nothing does. It only gives back the light that falls on it.",
            "Set it in an empty mirror-bracket, and turn it to send the sun where you will. In the Hall of the Teacher above you there is an empty bracket where the brothers' mirror hung. Set mine there. Turn the light on the images, every one. The vault behind them holds the great key.",
            "“But we all, with open face beholding as in a glass the glory of the Lord, are changed into the same image from glory to glory.” (2 Corinthians 3:18)" };
        tomb.again = new[] { "Go up, knight, to the Hall of the Teacher. They melted down the mirrors from every stand in the catacombs to gild those images, every one but mine.",
            "There is an empty bracket in the hall where a mirror used to hang. Set mine in it, and turn the sun on the images. They are only plaster under the gilt.",
            "When the last of them falls, the vault in the hall will open, and the great key with it. Then the great door in the cisterns, and the nave, where my body hangs." };
        tomb.clean = new[] { "Still empty, and now it always will be. The caravan-folk have set a little bronze mirror in it, turned up to the oculus, the way they mark a grave they are glad of.",
            "“He is not here: for he is risen.” (Matthew 28:6) The General preaches in Dusthaven again, and this time he preaches the whole of Him." };
        tomb.journal = "Down in the dry cisterns under Dusthaven's chapel I found General Josiah's tomb empty: the shadow has his body in the nave. The Lord gave me a vision of him. He preached a Christ who was only a good teacher; the answer to that lie is John 1:14: the Word was made flesh. He gave me his Sun Mirror, and told me it only gives back the light that falls on it.";
        tomb.toast = "Josiah's Sun Mirror is yours. Set it in an empty bracket and turn the sun where you will.";
        var kneel = tombGo.AddComponent<LuminarUsePoint>(); kneel.action = LuminarUsePoint.ActionKind.Kneel; kneel.label = "the General's tomb"; kneel.tomb = tomb; kneel.reach = 2.4f;
        cPoints.Add(kneel);
    }
}
