using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Menu 19: Crystalpeak's frost-crypts, the brothers' crypts behind the falls (chapter 6's dungeon). Built from the browser's
// own plan (catacomb.js LV[5]: the Frost-crypts of the Mountain and Lydia's Tomb), turned into boxes by
// Tools/dungeons/frostcrypts.py (Editor/Plans/frostcrypts.json):
//  - in behind the falling water and down the frozen stair into the frost hall: pillars rimed white, the brothers' dead in
//    their niches under the frost, demons (clear them and the map alcove opens), a frozen vine up to the gallery, the
//    bell-ringers' perch high on the north wall with an iron pulley over it (a rope, later: the pardon-book is up there);
//  - the ice crypt to the south-west: a floor of ice you slide across until a pillar stops you; the small key on the far side;
//  - the chamber of the noon sun to the north-west: an empty mirror-bracket (Josiah's mirror) and a sun-disc; the gate of light;
//  - the bone-crypt to the east, in the dark (Deborah's lantern); the walled tomb (the hammer);
//  - through the locked door and down to the frozen falls: a great cavern, the falls hanging frozen at its end, a rink of
//    ice among pillars, the Frostbound Warden. Beat it and the tomb-stair opens: General Lydia's tomb, her vision and her
//    question, and her rope. Cast the rope over the pulley on the cavern's high ledge and let it lift you to the great chest;
//    then the great door in the frost hall, the brothers' rest, and the stair up to the nave.
public static partial class LuminarSceneBuilder
{
    public const string FrostCryptsScene = "CrystalpeakCrypts";
    public const string CrystalNaveScene = "CrystalpeakSanctum";
    static Material fIce, fFrost, fRime, fCurtain, fCarve, fCarveDark, fInlay, fInlay2, fCaveRock;

    [MenuItem("Luminar/19. Build Crystalpeak Frost-crypts (behind the falls)", priority = 19)]
    public static void BuildFrostCrypts()
    {
        if (!TmpReady()) return;
        string path = Path.Combine(Application.dataPath, "Luminar/Editor/Plans/frostcrypts.json");
        if (!File.Exists(path)) { Debug.LogError("Luminar: the frost-crypts' plan is missing (Assets/Luminar/Editor/Plans/frostcrypts.json). Run Tools/dungeons/frostcrypts.py."); return; }
        var plan = JsonUtility.FromJson<CSPlan>(File.ReadAllText(path));
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Cata = "cata5";
        cWall = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var sun = GameObject.Find("Directional Light"); if (sun != null) Object.DestroyImmediate(sun);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.12f, 0.15f, 0.19f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 10f; RenderSettings.fogEndDistance = 55f;
        RenderSettings.fogColor = new Color(0.07f, 0.09f, 0.12f);
        var cam = Camera.main; if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.04f, 0.05f, 0.07f); }

        cata = new GameObject("The Frost-crypts").transform;
        cStone = kStone = Matte("Frost-crypt Rock", new Color(0.48f, 0.51f, 0.56f));
        cFloor = kFloor = Matte("Frost-crypt Floor", new Color(0.44f, 0.47f, 0.52f));
        cDark = kDark = Matte("Frost-crypt Dark", new Color(0.16f, 0.18f, 0.22f));
        fIce = Glow("Crypt Ice", new Color(0.62f, 0.80f, 0.92f), 0.18f); if (fIce.HasProperty("_Smoothness")) fIce.SetFloat("_Smoothness", 0.95f);
        fFrost = Matte("Hoarfrost", new Color(0.88f, 0.92f, 0.96f));
        fRime = Matte("Rime on Stone", new Color(0.74f, 0.80f, 0.86f));
        fCurtain = Glow("The Falls, from Behind", new Color(0.70f, 0.86f, 0.95f), 0.9f);
        fCarve = Matte("Dressed Granite", new Color(0.66f, 0.66f, 0.68f)); fCarveDark = Matte("Dressed Granite (shadow)", new Color(0.38f, 0.39f, 0.42f));
        fInlay = Matte("Inlaid Serpentine", new Color(0.24f, 0.36f, 0.34f)); fInlay2 = Matte("Inlaid Marble", new Color(0.86f, 0.84f, 0.80f));
        fCaveRock = Matte("Cave Rock", new Color(0.40f, 0.43f, 0.48f));
        dBronze = Mat("Mirror Bronze", new Color(0.72f, 0.52f, 0.26f)); if (dBronze.HasProperty("_Smoothness")) dBronze.SetFloat("_Smoothness", 0.85f);
        dGilt = Glow("Stolen Gilt", new Color(0.80f, 0.60f, 0.22f), 0.25f);
        dSunCore = Glow("Sunlight Core", new Color(1f, 0.96f, 0.85f), 2.2f);
        dSunHalo = SunHaloMat("Sunlight Halo", new Color(1f, 0.82f, 0.48f), 1.2f);
        dSunBowl = Glow("Sun Bowl Bronze", new Color(0.85f, 0.62f, 0.28f), 0.6f);
        cBone = Matte("Yard Bone", new Color(0.86f, 0.82f, 0.70f));
        cWood = Matte("Crypt Larch", new Color(0.40f, 0.30f, 0.20f));
        cIron = Mat("Village Iron", new Color(0.30f, 0.30f, 0.32f));
        cGold = Mat("Knight Gold", new Color(0.83f, 0.66f, 0.29f));
        cMoss = fFrost;
        sCrypt = cStone; sCryptDark = cDark;
        cPoints = new List<LuminarUsePoint>();
        cRooms = new List<LuminarDungeonMap.Room>();
        Material crystalGlow = Glow("Crystal Blue", new Color(0.55f, 0.85f, 1f), 1.6f);
        var hallDemons = new List<LuminarClaw>(); var fallsFoes = new List<LuminarClaw>(); var other = new List<LuminarClaw>();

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
        Material shroud = Matte("Frosted Shroud", new Color(0.82f, 0.84f, 0.86f));

        // ---------- the light (the noon sun, the mirror-bracket, the disc) ----------
        var beamGo = new GameObject("The Noon Light (sun, bracket, disc)"); beamGo.transform.SetParent(cata, false);
        var beam = beamGo.AddComponent<LuminarSunBeam>();
        beam.dungeon = Cata; beam.cleanFlag = "chapel:5"; beam.core = dSunCore; beam.halo = dSunHalo;
        if (plan.beam != null) { beam.rows = plan.beam.rows; beam.ox = plan.beam.ox; beam.zy = plan.beam.zy; }
        var suns = new List<LuminarSunBeam.Sun>(); var mirrors = new List<LuminarSunMirror>(); var discs = new List<LuminarSunDisc>();
        const float BY = 1.74f;

        var zones = plan.things.Where(t => t.t == "zone").Select(t => (t.s, UnityEngine.Rect.MinMaxRect(t.x, t.z, t.x1, t.z1))).ToList();
        var iceRects = plan.things.Where(t => t.t == "ice").Select(t => UnityEngine.Rect.MinMaxRect(t.x - 0.8f, t.z - 0.8f, t.x1 + 0.8f, t.z1 + 0.8f)).ToList();
        bool iceAt(Vector3 q) => iceRects.Any(r => r.Contains(new Vector2(q.x, q.z)));
        var charnelRoom = plan.rooms.FirstOrDefault(r => r.name == "The Charnel Chapel");
        bool InCharnel(Vector3 q) => charnelRoom != null && q.x >= charnelRoom.x0 - 1f && q.x <= charnelRoom.x1 + 1f && q.z >= charnelRoom.z0 - 1f && q.z <= charnelRoom.z1 + 1f && Mathf.Abs(q.y - charnelRoom.y) < 1f;
        Transform tombArrive = null, tombBack = null;
        var downPoints = new List<LuminarUsePoint>(); var upPoints = new List<LuminarUsePoint>();
        var pendingGates = new List<CSThing>();
        var ice = new List<Bounds>();
        int ringN = 0;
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
                        ch.lines = new[] { "Heavy, gold, and warm to the touch: the only warm thing in the crypts. A coil of rope and a cross are cut into its bow.", "It opens the great door at the head of the frost hall, and the stair to the nave, where the guardian waits." };
                    break;
                }
                case "tablet": Tablet(p, t.yaw, t.title, t.lines); break;
                case "book": Book(p, t.yaw, t.title, t.lines); break;
                case "sarcophagus":
                    Sarcophagus(p, t.yaw);
                    { var fr = Solid("Frost on the Lid", cata, p + new Vector3(0, 0.98f, 0), new Vector3(0.9f, 0.04f, 2.0f), Quaternion.Euler(0, t.yaw, 0), fFrost); Object.DestroyImmediate(fr.GetComponent<Collider>()); }
                    break;
                case "pillar":
                    if (InZone(zones, "carved", p)) CarvedColumn(p, t.h);
                    else if (iceAt(p) && p.y < 2f) IcePillar(p, t.h);
                    else Stalagmite(p, t.h);
                    break;
                case "loculi": CarvedFace(p, t.yaw, t.h, t.n, InCharnel(p)); break;
                case "zone": break;
                case "crystal":   // crystal growing out of the cave wall, as in the brothers' mine: blue, and faintly lit from within
                {
                    Vector3 outv = Quaternion.Euler(0, t.yaw, 0) * Vector3.forward;
                    CrystalCluster(p + Vector3.up * (0.2f + (t.n % 3) * 0.9f), outv + Vector3.up * 0.6f, 0.9f + (t.n % 4) * 0.3f, 300 + t.n * 7 + (int)(t.x * 3), crystalGlow, t.n % 2 == 0);
                    CrystalCluster(p + Vector3.up * 0.05f + outv * 0.3f, Vector3.up + outv * 0.3f, 0.6f, 500 + t.n, crystalGlow, false);
                    break;
                }
                case "ladder": SeaLadder(p, t.yaw, t.h); break;
                case "ivy":   // a vine frozen to the wall: climb it (sideways too)
                {
                    Quaternion r = Quaternion.Euler(0, t.yaw, 0);
                    var v = Solid("Frozen Vine (climb)", cata, p + Vector3.up * t.h / 2 + r * new Vector3(0, 0, 0.12f), new Vector3(1.3f, t.h, 0.16f), r, Matte("Frozen Vine", new Color(0.30f, 0.40f, 0.34f)));
                    v.AddComponent<LuminarClimbable>().ladder = false;
                    for (int k = 0; k < 5; k++) { var fr = Solid("Frost on the Vine", cata, p + Vector3.up * (0.4f + k * t.h / 5f) + r * new Vector3((k % 2 - 0.5f) * 0.5f, 0, 0.22f), new Vector3(0.4f, 0.12f, 0.05f), r, fFrost); Object.DestroyImmediate(fr.GetComponent<Collider>()); }
                    break;
                }
                case "demon":
                {
                    int hp = t.s == "b" ? 70 : t.s == "s" ? 40 : t.s == "c" ? 50 : 45;
                    string nm = t.s == "b" ? "Brute" : t.s == "s" ? "Spitter" : t.s == "c" ? "Clawer" : "Pouncer";
                    bool inHall = InClear("hall", t), inFalls = InClear("falls", t);
                    Fiend(p, hp, 8, nm + (inHall ? " (frost hall)" : inFalls ? " (frozen falls)" : ""), inHall ? hallDemons : inFalls ? fallsFoes : other);
                    break;
                }
                case "warden":
                {
                    var w = MakeClaw(p, 220, 10, "The Frostbound Warden");
                    w.transform.SetParent(cata, true); w.transform.localScale = Vector3.one * 1.7f;
                    fallsFoes.Add(w);
                    break;
                }
                case "ropering":   // an iron pulley on a bracket at the lip of a ledge too high and slick to climb
                {
                    ringN++;
                    Quaternion r = Quaternion.Euler(0, t.yaw, 0);   // facing the ledge
                    Vector3 lip = p + Vector3.up * t.h;
                    var arm = Solid("Pulley Bracket", cata, lip + Vector3.up * 0.9f + r * new Vector3(0, 0, -0.1f), new Vector3(0.1f, 0.1f, 0.8f), r, cIron); Object.DestroyImmediate(arm.GetComponent<Collider>());
                    var wheel = Solid("Pulley Wheel", cata, lip + Vector3.up * 0.75f + r * new Vector3(0, 0, -0.45f), new Vector3(0.06f, 0.38f, 0.38f), r, cIron); Object.DestroyImmediate(wheel.GetComponent<Collider>());
                    var sheet = Solid("Ice on the Face", cata, p + Vector3.up * t.h / 2 + r * new Vector3(0, 0, 0.06f), new Vector3(1.4f, t.h, 0.08f), r, fIce); Object.DestroyImmediate(sheet.GetComponent<Collider>());
                    // the lift, once the rope is cast over: up from the foot, and back down from the top
                    var lift = new GameObject("Lydia's Rope over the Pulley").transform; lift.SetParent(cata, false);
                    var rope = Solid("Lydia's Rope", lift, p + Vector3.up * (t.h + 0.75f) / 2 + r * new Vector3(0, 0, -0.45f), new Vector3(0.06f, t.h + 0.75f, 0.06f), r, Matte("Rope", new Color(0.66f, 0.55f, 0.36f))); Object.DestroyImmediate(rope.GetComponent<Collider>());
                    var top = new GameObject("Rope Top " + ringN).transform; top.SetParent(cata, false); top.SetPositionAndRotation(lip + r * Vector3.forward * 1.1f + Vector3.up * 0.05f, r);
                    var foot = new GameObject("Rope Foot " + ringN).transform; foot.SetParent(cata, false); foot.SetPositionAndRotation(p + r * Vector3.back * 1.0f + Vector3.up * 0.05f, r);
                    var upGo = new GameObject("Let the Rope Lift You"); upGo.transform.SetParent(lift, false); upGo.transform.position = p + r * Vector3.back * 0.8f;
                    var up = upGo.AddComponent<LuminarUsePoint>(); up.action = LuminarUsePoint.ActionKind.Enter; up.label = "Lydia's rope, over the pulley"; up.verb = "Let it lift you up"; up.warpTo = top; up.reach = 2f;
                    up.lines = new[] { "The rope takes your weight, and the ledge comes down to meet you." };
                    var dnGo = new GameObject("Down the Rope"); dnGo.transform.SetParent(lift, false); dnGo.transform.position = lip + r * Vector3.forward * 0.6f;
                    var dn = dnGo.AddComponent<LuminarUsePoint>(); dn.action = LuminarUsePoint.ActionKind.Enter; dn.label = "Lydia's rope"; dn.verb = "Go down"; dn.warpTo = foot; dn.reach = 2f;
                    cPoints.Add(up); cPoints.Add(dn);
                    lift.gameObject.SetActive(false);
                    ToolGate("pulley" + ringN, "rope", "An iron pulley high over the ledge", p + r * Vector3.back * 1.1f, new GameObject[0], new[] { lift.gameObject },
                        new[] { "An iron pulley on a bracket at the lip of the ledge, far over your head. The face under it is sheeted in ice; nothing could climb it.", "(A rope cast over the pulley would lift you. General Lydia's, perhaps.)" },
                        new[] { "You cast Lydia's rope over the pulley. It runs true, and hangs waiting. Don't climb it, she said. Let it lift you." });
                    break;
                }
                case "cracked":
                {
                    float wh = Mathf.Min(t.h, 6f);
                    var wall = Solid("Walled-up Tomb Front", cata, p + Vector3.up * wh / 2, t.ax ? new Vector3(t.w, wh, 0.9f) : new Vector3(0.9f, wh, t.w), Quaternion.identity, Matte("Crypt Cracked Wall", new Color(0.46f, 0.49f, 0.54f)), cWall);
                    wall.isStatic = false;
                    ToolGate("walled", "hammer", "A walled-up tomb", p + Vector3.forward * 1.4f, new[] { wall }, null,
                        new[] { "Rough stones laid across a tomb-mouth and mortared in a hurry, cracked through by fifteen winters of frost.", "(A smith's hammer would bring it down.)" },
                        new[] { "You swing Miriam's hammer and the frost-split stones come away. Behind them, a little tomb." });
                    break;
                }
                case "door": case "greatdoor":
                {
                    bool great = t.t == "greatdoor"; float dh = Mathf.Min(t.h, 4.2f);
                    Vector3 approach = great ? Vector3.back * 1.4f : Vector3.forward * 1.4f;   // the great door from the hall (south of it); the locked door from the hall (north of it)
                    MakeKeyDoor(great ? "great" : t.id, great, p, t.ax, t.w, dh, approach);
                    if (t.h > dh + 0.1f) CB("Lintel", t.x - (t.ax ? t.w / 2 : 0.75f), t.y + dh, t.z - (t.ax ? 0.75f : t.w / 2), t.x + (t.ax ? t.w / 2 : 0.75f), t.y + t.h + 0.1f, t.z + (t.ax ? 0.75f : t.w / 2), cStone);
                    break;
                }
                case "gate": pendingGates.Add(t); break;
                case "sun":
                {
                    int dir = t.s == "e" ? 1 : t.s == "s" ? 2 : t.s == "w" ? 3 : 0;
                    suns.Add(new LuminarSunBeam.Sun { gx = t.gx, gy = t.gy, dir = dir, y = t.y + BY });
                    Column(cata, "Sun Bowl Stand", p, 0.7f, 1.3f, cStone);
                    var bowl = Solid("Sun Bowl", cata, p + Vector3.up * 1.5f, new Vector3(1.0f, 0.35f, 1.0f), Quaternion.Euler(0, 45, 0), dSunBowl); Object.DestroyImmediate(bowl.GetComponent<Collider>());
                    var shaft = Solid("Shaft of Noon Light", cata, p + Vector3.up * (1.7f + (t.h - 1.7f) / 2), new Vector3(1.1f, t.h - 1.7f, 1.1f), Quaternion.identity, dSunHalo); Object.DestroyImmediate(shaft.GetComponent<Collider>());
                    shaft.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                    var l = new GameObject("Noon Light").AddComponent<Light>(); l.transform.SetParent(cata, false); l.transform.position = p + Vector3.up * 2.4f;
                    l.type = LightType.Point; l.range = 11f; l.intensity = 2.0f; l.color = new Color(1f, 0.93f, 0.8f); l.shadows = LightShadows.None;
                    var go = new GameObject("Sun Bowl (read)"); go.transform.SetParent(cata, false); go.transform.position = p + Vector3.back * 1.2f;
                    var sp = go.AddComponent<LuminarUsePoint>(); sp.action = LuminarUsePoint.ActionKind.Talk; sp.verb = "Look at"; sp.label = "the sun bowl"; sp.reach = 2f;
                    sp.lines = new[] { "A bronze bowl under a shaft cut up through the mountain to the sky. The noon sun comes down it, white off the snow, and the bowl throws it level across the floor.", "It runs to an empty bracket where a mirror used to hang." };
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
                    var gl = new GameObject("Disc Glow").AddComponent<Light>(); gl.transform.SetParent(holder, false); gl.transform.position = p + Vector3.up * BY + Vector3.forward * 0.6f;
                    gl.type = LightType.Point; gl.range = 7f; gl.intensity = 0f; gl.color = new Color(1f, 0.8f, 0.4f); gl.shadows = LightShadows.None;
                    var d = holder.gameObject.AddComponent<LuminarSunDisc>(); d.gx = t.gx; d.gy = t.gy; d.face = face.GetComponent<Renderer>(); d.glow = gl;
                    discs.Add(d);
                    var go = new GameObject("Sun-disc (read)"); go.transform.SetParent(holder, false); go.transform.position = p + Vector3.forward * 1.2f;
                    var sp = go.AddComponent<LuminarUsePoint>(); sp.action = LuminarUsePoint.ActionKind.Talk; sp.verb = "Look at"; sp.label = "the sun-disc"; sp.reach = 1.8f;
                    sp.lines = new[] { "A disc of gilt bronze on a post, rimed over. It is cold, and dull.", "(The light on it would warm it.)" };
                    cPoints.Add(sp);
                    break;
                }
                case "exit":
                {
                    var go = new GameObject("Out behind the Falls"); go.transform.SetParent(cata, false); go.transform.position = p;
                    var ep = go.AddComponent<LuminarUsePoint>(); ep.action = LuminarUsePoint.ActionKind.Enter; ep.label = "the stair up (out behind the falls)"; ep.scene = "LuminarWorld"; ep.arriveAt = "Behind the Falls (outside)"; ep.reach = 2f;
                    cPoints.Add(ep);
                    var foot = new GameObject("Falls Stair Foot"); foot.transform.SetParent(cata, false); foot.transform.SetPositionAndRotation(new Vector3(t.arrive[0], t.arrive[1] + 0.05f, t.arrive[2]), Quaternion.Euler(0, t.yaw, 0));
                    var curtain = Solid("The Falls (from behind)", cata, p + Quaternion.Euler(0, t.yaw, 0) * new Vector3(0, 2.6f, -0.9f), new Vector3(5.5f, 5.2f, 0.12f), Quaternion.Euler(0, t.yaw, 0), fCurtain);
                    Object.DestroyImmediate(curtain.GetComponent<Collider>()); curtain.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                    for (int k = 0; k < 6; k++) { var st = Solid("Falling Streak", cata, p + Quaternion.Euler(0, t.yaw, 0) * new Vector3(-2.2f + k * 0.85f, 2.6f, -0.82f), new Vector3(0.12f, 5.2f, 0.05f), Quaternion.Euler(0, t.yaw, 0), fFrost); Object.DestroyImmediate(st.GetComponent<Collider>()); }
                    var day = new GameObject("Light through the Falls").AddComponent<Light>(); day.transform.SetParent(cata, false); day.transform.position = p + Vector3.up * 3f;
                    day.type = LightType.Point; day.range = 14f; day.intensity = 1.6f; day.color = new Color(0.8f, 0.9f, 1f); day.shadows = LightShadows.None;
                    break;
                }
                case "nave":
                {
                    var go = new GameObject("Up to the Nave"); go.transform.SetParent(cata, false); go.transform.position = p;
                    var np = go.AddComponent<LuminarUsePoint>(); np.action = LuminarUsePoint.ActionKind.Enter; np.label = "the stair to the nave"; np.scene = CrystalNaveScene; np.arriveAt = "Crypt Stair Head"; np.reach = 2f;
                    np.lines = new[] { "The stair goes up toward the cathedral. The cold comes down it like water." };
                    cPoints.Add(np);
                    var foot = new GameObject("Nave Stair Foot"); foot.transform.SetParent(cata, false); foot.transform.SetPositionAndRotation(new Vector3(t.arrive[0], t.arrive[1] + 0.05f, t.arrive[2]), Quaternion.Euler(0, t.yaw, 0));
                    break;
                }
                case "down": case "up":
                {
                    var go = new GameObject(t.t == "down" ? "Down to the Tomb" : "Up to the Falls"); go.transform.SetParent(cata, false); go.transform.position = p;
                    var sp = go.AddComponent<LuminarUsePoint>(); sp.action = LuminarUsePoint.ActionKind.Enter; sp.reach = 2f;
                    sp.label = t.t == "down" ? "the stair down to the tomb" : "the stair up to the frozen falls";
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
                case "tomb": BuildLydiaTomb(p); break;
                case "ice":
                {
                    var b = new Bounds(); b.SetMinMax(new Vector3(t.x, t.y, t.z), new Vector3(t.x1, t.y + 0.1f, t.z1)); ice.Add(b);
                    var slab = Solid("Ice", cata, new Vector3((t.x + t.x1) / 2, t.y + 0.02f, (t.z + t.z1) / 2), new Vector3(t.x1 - t.x, 0.04f, t.z1 - t.z), Quaternion.identity, fIce);
                    Object.DestroyImmediate(slab.GetComponent<Collider>());
                    break;
                }
            }
        }
        DressCrypts(plan, zones);
        foreach (var sp in downPoints) sp.warpTo = tombArrive;
        foreach (var sp in upPoints) sp.warpTo = tombBack;
        var iceZone = new GameObject("Ice (slide)").AddComponent<LuminarIce>(); iceZone.transform.SetParent(cata, false);
        iceZone.boxes = ice.ToArray();
        beam.suns = suns.ToArray(); beam.mirrors = mirrors.ToArray(); beam.idols = new LuminarSunIdol[0]; beam.discs = discs.ToArray();

        // ---------- the frozen falls at the cavern's end, and frost everywhere ----------
        var fallsRoom = plan.rooms.FirstOrDefault(r => r.name == "The Frozen Falls");
        if (fallsRoom != null)
        {
            float fx = fallsRoom.x0 + 0.3f, fz = (fallsRoom.z0 + fallsRoom.z1) / 2;
            for (int k = 0; k < 9; k++)
            {
                float zz = fz - 9f + k * 2.2f, hh = 7.2f - Mathf.Abs(k - 4) * 0.5f;
                var col = Solid("The Frozen Falls", cata, new Vector3(fx + 0.4f + (k % 2) * 0.3f, fallsRoom.y + hh / 2, zz), new Vector3(0.9f, hh, 2.3f), Quaternion.Euler(0, 0, (k % 3 - 1) * 2f), fIce);
                Object.DestroyImmediate(col.GetComponent<Collider>());
            }
            CB("Falls Ice (blocks)", fx, fallsRoom.y, fz - 10.5f, fx + 1.2f, fallsRoom.y + 7.5f, fz + 10.5f, fIce, true);
            var l = new GameObject("Light in the Falls").AddComponent<Light>(); l.transform.SetParent(cata, false); l.transform.position = new Vector3(fx + 2.5f, fallsRoom.y + 3f, fz);
            l.type = LightType.Point; l.range = 18f; l.intensity = 1.4f; l.color = new Color(0.6f, 0.82f, 1f); l.shadows = LightShadows.None;
        }
        foreach (var r in plan.rooms.Where(r => r.lvl == 0))
        {
            float w = r.x1 - r.x0, d = r.z1 - r.z0; if (w * d < 30f) continue;
            var l = new GameObject("Cold Light (" + r.name + ")").AddComponent<Light>(); l.transform.SetParent(cata, false); l.transform.position = new Vector3((r.x0 + r.x1) / 2, r.y + 4.5f, (r.z0 + r.z1) / 2);
            l.type = LightType.Point; l.range = Mathf.Clamp(Mathf.Max(w, d) * 0.8f, 8f, 30f); l.intensity = r.name == "The Bone-crypt" ? 0f : 0.75f; l.color = new Color(0.75f, 0.86f, 1f); l.shadows = LightShadows.None;
        }

        // ---------- the errands (the browser's side quests for Crystalpeak) ----------
        Vector3 Gd(float gx, float gy, float h) => plan.beam == null ? Vector3.zero : new Vector3((gx + plan.beam.ox) * 1.5f, plan.beam.oy + h * 1.5f, (plan.beam.zy - gy) * 1.5f);
        Material stone = Matte("Valley Stone", new Color(0.62f, 0.56f, 0.48f));
        // Old Silas's: his father Zacchaeus's tomb in the frost hall, a frost-star at its head, a cairn of valley stones on the lid
        var zT = plan.things.Where(t => t.t == "sarcophagus" && t.lvl == 0).OrderBy(t => (new Vector3(t.x, t.y, t.z) - Gd(94, 27, 2.5f)).sqrMagnitude).FirstOrDefault();
        if (zT != null)
        {
            Vector3 at = new Vector3(zT.x, zT.y, zT.z);
            var star = Solid("Frost-star (carved)", cata, at + new Vector3(0, 0.99f, 0.85f), new Vector3(0.5f, 0.04f, 0.5f), Quaternion.Euler(0, 45, 0), fFrost); Object.DestroyImmediate(star.GetComponent<Collider>());
            var cairn = new GameObject("Zacchaeus's Cairn").transform; cairn.SetParent(cata, false);
            for (int k = 0; k < 7; k++) { var st = Solid("Valley Stone", cairn, at + new Vector3(((k * 37) % 5 - 2) * 0.12f, 1.05f + (k / 3) * 0.12f, ((k * 53) % 5 - 2) * 0.14f), new Vector3(0.2f, 0.12f, 0.16f), Quaternion.Euler(k * 11, k * 47, 0), stone); Object.DestroyImmediate(st.GetComponent<Collider>()); }
            var go = new GameObject("Errand: Zacchaeus's tomb"); go.transform.SetParent(cata, false); go.transform.position = at + new Vector3(0, 0, 1.7f);
            var ep = go.AddComponent<LuminarUsePoint>(); ep.action = LuminarUsePoint.ActionKind.Errand; ep.errand = "q5a"; ep.verb = "Kneel at"; ep.label = "the tomb with the frost-star at its head"; ep.reach = 1.9f;
            cPoints.Add(ep);
            var spot = go.AddComponent<LuminarErrandSpot>(); spot.errand = "q5a"; spot.hideWhenFound = new[] { cairn.gameObject };
        }
        // Sister Phoebe's: Brother Matthias, kneeling in the ice by the frozen falls
        {
            Vector3 at = Gd(67.5f, 50.5f, 0f);
            GameObject mat = Npc("Brother Matthias", at, null, 1f, "brother");
            mat.transform.SetParent(cata, true); mat.transform.rotation = Quaternion.Euler(0, 270f, 0);
            mat.GetComponent<LuminarRig>().pose = LuminarRig.Pose.SitGround;
            var go = new GameObject("Errand: Brother Matthias"); go.transform.SetParent(mat.transform, false);
            var mp = go.AddComponent<LuminarUsePoint>(); mp.action = LuminarUsePoint.ActionKind.Errand; mp.errand = "q5b"; mp.verb = "Talk to"; mp.label = "a brother kneeling by the frozen falls"; mp.reach = 2.2f;
            mp.lines = new[] {
                "(A brother kneels on the stone before the frozen falls, his hands blue, his habit stiff with frost. He doesn't look round.)",
                "“I have to stay until it's paid. The General stayed. Every night, she stayed.”",
                "(You tell him what General Lydia's tomb says: that it was paid before she ever came down here. That the rope was for letting go.)",
                "“…Then what have I been doing?” (He tries to stand, and can't, and laughs, and you help him up.) “Sister Phoebe will have soup on. She always has soup on.”",
                "He goes off up the passage, slow and stiff, toward the fire." };
            cPoints.Add(mp);
            var mspot = new GameObject("Brother Matthias (errand)").AddComponent<LuminarErrandSpot>(); mspot.transform.SetParent(cata, false); mspot.errand = "q5b"; mspot.hideWhenFound = new[] { mat };
        }
        // Brother Simeon's: the cathedral's pardon-book, up on the bell-ringers' perch, under a crust of frost
        {
            Vector3 at = Gd(91.5f, 7.5f, 7f);
            var book = new GameObject("The Pardon-book").transform; book.SetParent(cata, false);
            var lect = Solid("Little Lectern", book, at + new Vector3(0, 0.5f, 0), new Vector3(0.5f, 1.0f, 0.4f), Quaternion.identity, cWood); Object.DestroyImmediate(lect.GetComponent<Collider>());
            var bk = Solid("A Small Book", book, at + new Vector3(0, 1.06f, 0), new Vector3(0.36f, 0.08f, 0.26f), Quaternion.Euler(-12, 0, 0), Matte("Book Leather", new Color(0.42f, 0.18f, 0.14f))); Object.DestroyImmediate(bk.GetComponent<Collider>());
            var cr = Solid("Crust of Frost", book, at + new Vector3(0, 1.12f, 0), new Vector3(0.4f, 0.03f, 0.3f), Quaternion.Euler(-12, 0, 0), fFrost); Object.DestroyImmediate(cr.GetComponent<Collider>());
            var go = new GameObject("Errand: the pardon-book"); go.transform.SetParent(cata, false); go.transform.position = at + new Vector3(0, 0, -0.9f);
            var bp = go.AddComponent<LuminarUsePoint>(); bp.action = LuminarUsePoint.ActionKind.Errand; bp.errand = "q5c"; bp.verb = "Look at"; bp.label = "a small book on a lectern, frosted over"; bp.reach = 1.8f;
            cPoints.Add(bp);
            var bspot = go.AddComponent<LuminarErrandSpot>(); bspot.errand = "q5c"; bspot.hideWhenFound = new[] { book.gameObject };
        }

        // ---------- the demons, the warden, and the gates ----------
        var hallClear = new GameObject("Frost Hall Demons (clear)").AddComponent<LuminarRoomClear>(); hallClear.transform.SetParent(cata, false);
        hallClear.dungeon = Cata; hallClear.id = "hall"; hallClear.claws = hallDemons.ToArray();
        hallClear.message = "The frost hall falls quiet. The bars over the alcove in the east wall grind up.";
        var fallsClear = new GameObject("Frozen Falls (clear)").AddComponent<LuminarRoomClear>(); fallsClear.transform.SetParent(cata, false);
        fallsClear.dungeon = Cata; fallsClear.id = "falls"; fallsClear.claws = fallsFoes.ToArray();
        fallsClear.message = "The Frostbound Warden falls. In the south wall a gate grinds up over a stair going down: to the tomb.";
        foreach (var t in pendingGates)
        {
            Vector3 p = new Vector3(t.x, t.y, t.z); float gh = Mathf.Min(t.h, 4.2f);
            MonoBehaviour sw = t.id == "3" ? (MonoBehaviour)(discs.Count > 0 ? discs[0] : null) : t.id == "2" ? hallClear : fallsClear;
            string msg = t.id == "3" ? "The light strikes the disc full on, and the little gate in the north wall grinds up." : "";
            var root = new GameObject("Iron Gate " + t.id).transform; root.SetParent(cata, false); root.position = p;
            for (float o = -t.w / 2 + 0.13f; o < t.w / 2; o += 0.26f)
            { var bar = Solid("Bar", root, p + (t.ax ? new Vector3(o, gh / 2, 0) : new Vector3(0, gh / 2, o)), new Vector3(0.08f, gh, 0.08f), Quaternion.identity, cIron); bar.isStatic = false; Object.DestroyImmediate(bar.GetComponent<Collider>()); }
            var block = Solid("Gate (blocks)", root, p + Vector3.up * gh / 2, t.ax ? new Vector3(t.w, gh, 0.14f) : new Vector3(0.14f, gh, t.w), Quaternion.identity, cStone, cWall);
            block.isStatic = false; block.GetComponent<Renderer>().enabled = false;
            var lk = new GameObject("Iron Gate " + t.id + " (lock)").AddComponent<LuminarLock>(); lk.transform.SetParent(cata, false);
            lk.slide = root; lk.slideBy = new Vector3(0, gh + 0.2f, 0); lk.switches = new[] { sw }; lk.message = msg;
            if (t.h > gh + 0.1f) CB("Gate Lintel", t.x - (t.ax ? t.w / 2 : 0.75f), t.y + gh + 0.3f, t.z - (t.ax ? 0.75f : t.w / 2), t.x + (t.ax ? t.w / 2 : 0.75f), t.y + t.h + 0.1f, t.z + (t.ax ? 0.75f : t.w / 2), cStone);
        }

        // ---------- the bone-crypt, in the dark ----------
        var dark = new GameObject("The Bone-crypt (no lamp)").AddComponent<LuminarDarkZone>(); dark.transform.SetParent(cata, false);
        dark.boxes = plan.things.Where(t => t.t == "dark").Select(t => { var b = new Bounds(); b.SetMinMax(new Vector3(t.x, t.y, t.z), new Vector3(t.x1, t.y1, t.z1)); return b; }).ToArray();

        // ===== the knight, the save, the map =====
        var start = plan.things.First(t => t.t == "exit");
        LuminarKnight knight = MakeKnight(new Vector3(start.arrive[0], start.arrive[1] + 0.05f, start.arrive[2]));
        var allClaws = new List<LuminarClaw>(hallDemons); allClaws.AddRange(fallsFoes); allClaws.AddRange(other);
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
        map.dungeon = Cata; map.title = "The Frost-crypts of the Mountain"; map.rooms = cRooms.ToArray();
        map.intro = new[] {
            "Behind the falling water the mountain is hollow: caves, glittering with frost, winding east into the rock. Beyond them, the brothers' own work: the crypts they cut and carved for their dead, and kept for three hundred years.",
            "The cathedral overhead is bound. The way to it is down, through the crypts.",
            "Some floors are sheeted in ice: step onto it and you slide until something stops you. Doors stay open once opened; halls stay cleared. Look for keys, and the map." };
        BuildHud(knight, interactor, null, mockupLayout: true, questTitle: "The Debt That Was Paid", questStep: "Find the way through the crypts to the cathedral");
        Save(scene, FrostCryptsScene);
        Cata = "cata0";
        Debug.Log($"[Luminar] The frost-crypts: {plan.boxes.Length} pieces of rock, {cRooms.Count} rooms on the map, {cPoints.Count} things to use, {allClaws.Count} demons, {ice.Count} stretches of ice.");
    }

    // General Lydia's tomb under its dome: empty, a coil of rope where she lay, and no frost on it
    static void BuildLydiaTomb(Vector3 at)
    {
        CB("Tomb Dais", at.x - 3.5f, at.y, at.z - 3f, at.x + 3.5f, at.y + 0.3f, at.z + 3f, cDark);
        Sarcophagus(at + Vector3.up * 0.3f, 0f, open: true);
        var relic = new GameObject("The Rope in the Tomb").transform; relic.SetParent(cata, false);
        for (int k = 0; k < 4; k++) { var coil = Solid("Coil of Rope", relic, at + new Vector3(1.4f, 0.34f + k * 0.06f, -1.2f), new Vector3(0.7f - k * 0.1f, 0.06f, 0.7f - k * 0.1f), Quaternion.Euler(0, k * 30, 0), Matte("Rope", new Color(0.66f, 0.55f, 0.36f))); Object.DestroyImmediate(coil.GetComponent<Collider>()); }
        var light = new GameObject("Warm Light in the Dome").AddComponent<Light>(); light.transform.SetParent(cata, false); light.transform.position = at + Vector3.up * 8f;
        light.type = LightType.Spot; light.spotAngle = 45f; light.range = 16f; light.intensity = 2.6f; light.color = new Color(1f, 0.88f, 0.7f); light.transform.rotation = Quaternion.Euler(90, 0, 0);
        var ghostRoot = new GameObject("General Lydia (in light)"); ghostRoot.transform.SetParent(cata, false);
        ghostRoot.transform.SetPositionAndRotation(at + new Vector3(0, 0.3f, 2.4f), Quaternion.Euler(0, 180f, 0));
        Material glow = Glow("Cata Ghost Light", new Color(0.70f, 0.82f, 1f), 1.6f);
        BuildHuman(ghostRoot.transform, new HumanLook { skin = glow, hair = glow, top = glow, top2 = glow, legs = glow, boots = glow, belt = glow, dark = Glow("Cata Ghost Eyes", new Color(1f, 1f, 1f), 3f), skirt = true, bun = true });
        var ghostLight = new GameObject("Ghost Light").AddComponent<Light>(); ghostLight.transform.SetParent(ghostRoot.transform, false); ghostLight.transform.localPosition = new Vector3(0, 1.4f, 0.4f);
        ghostLight.type = LightType.Point; ghostLight.range = 12f; ghostLight.intensity = 2.5f; ghostLight.color = new Color(0.75f, 0.85f, 1f);
        var tombGo = new GameObject("The Tomb"); tombGo.transform.SetParent(cata, false); tombGo.transform.position = at + Vector3.back * 1.6f;
        var tomb = tombGo.AddComponent<LuminarTomb>();
        tomb.dungeon = Cata; tomb.general = "General Lydia"; tomb.tool = "rope"; tomb.place = "the frost-crypts behind Crystalpeak's falls"; tomb.cleanFlag = "chapel:5";
        tomb.ghost = ghostRoot; tomb.relicInDust = relic.gameObject;
        tomb.open = new[] { "The tomb lies open, the lid pushed aside, and it is empty. Only a coil of rope lies where she was laid, and no frost has touched it.", "You kneel. And the dome fills with a light that is warm." };
        tomb.vision = new[] {
            "Do not be afraid. I am not a ghost, knight. I am dead, and my body is not here.",
            "I fell fifteen years ago, when the cold came down the mountain and took Crystalpeak. Within the month it carried me out of this tomb and up into the nave, and hung me there in chains. But the dead are not lost to God. He lets you see me now, as He sees me.",
            "I was pardoned, knight. Years before. The debt was torn up in front of me. And I could not believe it, so I set out to deserve it. Every night I went down to the falls and climbed, to pay a little more of what was already paid.",
            "The Frost Revenant never struck me once. It did not need to. It only let me work, out in the cold, until I had earned everything, and could no longer feel my hands.",
            "Before you go up, answer the lie I lived." };
        tomb.question = "The lie was: “Labour without ceasing, and at the last your works shall be weighed, and so shall you be saved.” Which word answers it?";
        tomb.answers = new[] { "“For by grace are ye saved through faith; and that not of yourselves: it is the gift of God: not of works, lest any man should boast.” (Ephesians 2:8–9)",
                               "“Go to the ant, thou sluggard; consider her ways, and be wise.” (Proverbs 6:6)",
                               "“Whatsoever thy hand findeth to do, do it with thy might.” (Ecclesiastes 9:10)",
                               "“The hand of the diligent shall bear rule.” (Proverbs 12:24)" };
        tomb.right = 0;
        tomb.wrong = new[] { "That is a true word, and a good one for the lazy. But it does not answer the lie. Is a pardon earned, or given?" };
        tomb.give = new[] {
            "By grace, through faith, and not of works. Not a debt paid down a little every night, but a debt torn up, and Christ's own righteousness counted to me instead. That is the lie answered.",
            "Then take my rope. The brothers gave it to me the year I was pardoned. I never once let it take my weight.",
            "At the foot of a ledge too high and slick to climb, cast it over the iron pulley above. It will lift you. Not your strength. That is the whole of it.",
            "At the frozen falls above you there is a pulley over the high ledge. The great chest is up there. Let the rope take you up to it.",
            "“He brought me up also out of an horrible pit, out of the miry clay, and set my feet upon a rock.” (Psalm 40:2)" };
        tomb.again = new[] { "Go up, knight, to the frozen falls. The high ledge: I climbed at it every night of my life and never once reached it.",
            "There is a pulley over it. Cast my rope over the pulley and let it take you up. Do not climb. You cannot climb it. Let it lift you.",
            "The great chest is on the ledge. Then the great door in the frost hall, and the nave, where my body hangs." };
        tomb.clean = new[] { "Still empty, and now it always will be. The brothers have hung a rope over it, the way they mark a grave they are glad of.",
            "“He is not here: for he is risen.” (Matthew 28:6) The General walks Crystalpeak again, and sleeps through the night." };
        tomb.journal = "Down in the frost-crypts under Crystalpeak's cathedral I found General Lydia's tomb empty: the shadow has her body in the nave. The Lord gave me a vision of her. She was pardoned and spent her life trying to earn it; the answer to that lie is Ephesians 2:8–9: by grace, through faith, not of works. She gave me her rope, and told me not to climb it, but to let it lift me.";
        tomb.toast = "Lydia's Rope is yours. Cast it over an iron pulley and let it lift you.";
        var kneel = tombGo.AddComponent<LuminarUsePoint>(); kneel.action = LuminarUsePoint.ActionKind.Kneel; kneel.label = "the General's tomb"; kneel.tomb = tomb; kneel.reach = 2.4f;
        cPoints.Add(kneel);
    }
}
