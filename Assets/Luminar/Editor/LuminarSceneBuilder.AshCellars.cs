using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Menu 21: Ashfield's cellars, the Cellars of the Hearth-folk (chapter 7's dungeon). The plan is redrawn for Unity by
// Tools/dungeons/ashcellars_plan.py (the browser's puzzles and story kept, the places fitted to a town that burned) and
// turned into boxes by ashcellars.py (Editor/Plans/ashcellars.json); Gideon's tomb is the browser's own.
//  - down the cooper's cellar door by his ruin, among his barrels, and on to Cellar Row: the brick vault that ran under the
//    old high street and joined the town's cellars one to the next, soot-black: the vintner's racks; the side vault the ash
//    choked to the roof (Gideon's horn clears it: Brother Hadad's banner); the baker's cellar, where the old ovens still
//    breathe fire up through the floor, row by row (cross when a row sleeps); the coal-store, in the dark (the lantern);
//    the chandlery;
//  - the Hearth-hall: the hearth-folk's undercroft under the old market, brick piers, their dead in brick niches, a flame
//    cut at every tomb's head (Jael's is one); demons (clear them and the map alcove opens); the bellows-loft high on the
//    east wall under an iron pulley (Lydia's rope); the great door north to the brothers' rest and the nave; the locked
//    door south and down;
//  - the burnt galleries: the fall in the floor, crossed by the crook rings (the staff); the listening gallery where the
//    boy Eli is; the Smoke Hall, the Charred Warden's, its floor breathing fire, the brothers' three wind-vanes standing
//    still in the smoke, a crumbling ledge out to the compass, the vault with the great key; beat the Warden and the
//    tomb-stair opens: General Gideon's tomb, his vision and his question, and his horn. Blow it at the ash on the third
//    vane, then at all three: the smoke goes, the vault opens; then the great door, and the nave.
public static partial class LuminarSceneBuilder
{
    public const string AshCellarsScene = "AshfieldCellars";
    public const string AshNaveScene = "AshfieldSanctum";

    [MenuItem("Luminar/21. Build Ashfield Cellars (the Hearth-folk)", priority = 21)]
    public static void BuildAshCellars()
    {
        if (!TmpReady()) return;
        string path = Path.Combine(Application.dataPath, "Luminar/Editor/Plans/ashcellars.json");
        if (!File.Exists(path)) { Debug.LogError("Luminar: the cellars' plan is missing (Assets/Luminar/Editor/Plans/ashcellars.json). Run Tools/dungeons/ashcellars.py."); return; }
        var plan = JsonUtility.FromJson<CSPlan>(File.ReadAllText(path));
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Cata = "cata6";
        cWall = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var sun = GameObject.Find("Directional Light"); if (sun != null) Object.DestroyImmediate(sun);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.17f, 0.12f, 0.10f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 8f; RenderSettings.fogEndDistance = 46f;
        RenderSettings.fogColor = new Color(0.10f, 0.07f, 0.06f);
        var cam = Camera.main; if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.05f, 0.035f, 0.03f); }

        cata = new GameObject("The Cellars of the Hearth-folk").transform;
        cStone = kStone = Matte("Sooted Brick", new Color(0.36f, 0.25f, 0.21f));
        cFloor = kFloor = Matte("Cellar Flags (ash)", new Color(0.33f, 0.30f, 0.28f));
        cDark = kDark = Matte("Soot", new Color(0.10f, 0.08f, 0.07f));
        Material brick = Matte("Old Brick", new Color(0.50f, 0.30f, 0.22f)), brickDark = Matte("Old Brick (burnt)", new Color(0.26f, 0.17f, 0.14f));
        Material rock = Matte("Burnt Rock", new Color(0.22f, 0.17f, 0.15f)), slag = Matte("Fire-glazed Rock", new Color(0.30f, 0.14f, 0.10f));
        Material ash = Matte("Grey Ash", new Color(0.58f, 0.56f, 0.54f)), ashDark = Matte("Ash (wet)", new Color(0.38f, 0.37f, 0.36f));
        Material charred = Matte("Charred Oak", new Color(0.12f, 0.09f, 0.07f)), oak = Matte("Cooper's Oak", new Color(0.46f, 0.32f, 0.20f));
        Material emberGlow = Glow("Embers in the Floor", new Color(1f, 0.45f, 0.15f), 1.2f), crack = Glow("Fire in the Cracks", new Color(1f, 0.38f, 0.10f), 1.8f);
        Material canvas = Matte("Sooty Canvas", new Color(0.52f, 0.48f, 0.42f)), smokeM = SunHaloMat("Smoke", new Color(0.28f, 0.26f, 0.25f), 0.05f);
        cBone = Matte("Yard Bone", new Color(0.86f, 0.82f, 0.70f));
        cWood = charred;
        cIron = Mat("Village Iron", new Color(0.30f, 0.30f, 0.32f));
        cGold = Mat("Knight Gold", new Color(0.83f, 0.66f, 0.29f));
        cMoss = ash; fCaveRock = rock; fFrost = ashDark;   // (the cave helpers shared with the frost-crypts)
        sCrypt = cStone; sCryptDark = cDark;
        cPoints = new List<LuminarUsePoint>();
        cRooms = new List<LuminarDungeonMap.Room>();
        var hallDemons = new List<LuminarClaw>(); var smokeFoes = new List<LuminarClaw>(); var other = new List<LuminarClaw>();

        var zones = plan.things.Where(t => t.t == "zone").Select(t => (t.s, UnityEngine.Rect.MinMaxRect(t.x, t.z, t.x1, t.z1))).ToList();
        bool Caves(Vector3 q) => InZone(zones, "cave", q);

        // ---------- the rock: brick under the town, burnt rock in the galleries below ----------
        var rockRoot = new GameObject("Rock").transform; rockRoot.SetParent(cata, false);
        var keepCata = cata; cata = rockRoot;
        foreach (var b in plan.boxes)
        {
            var a = b.a; bool cave = Caves(new Vector3((a[0] + a[3]) / 2, 0, (a[2] + a[5]) / 2));
            switch (b.k)
            {
                case "floor": CB("Floor", a[0], a[1], a[2], a[3], a[4], a[5], cave ? rock : cFloor); break;
                case "step": CB("Step", a[0], a[1], a[2], a[3], a[4], a[5], cave ? rock : brickDark); break;
                case "roof": CB("Ceiling", a[0], a[1], a[2], a[3], a[4], a[5], cave ? rock : cDark); break;
                default: CB(cave ? "Burnt Rock" : "Brick Wall", a[0], a[1], a[2], a[3], a[4], a[5], cave ? (((int)(a[0] * 3 + a[2])) % 3 == 0 ? slag : rock) : cStone); break;
            }
        }
        cata = keepCata;
        foreach (var r in plan.rooms) cRooms.Add(new LuminarDungeonMap.Room { name = r.name, min = new Vector2(r.x0, r.z0), max = new Vector2(r.x1, r.z1), floorY = r.y });
        var rects = new Dictionary<string, (UnityEngine.Rect r, float y)>();
        foreach (var t in plan.things.Where(t => t.t == "clearrect")) rects[t.id] = (UnityEngine.Rect.MinMaxRect(t.x, t.z, t.x1, t.z1), t.y);
        bool InClear(string id, CSThing t) => rects.TryGetValue(id, out var q) && q.r.Contains(new Vector2(t.x, t.z)) && Mathf.Abs(t.y - q.y) < 0.6f;
        Material niche = Matte("Brick Niche", new Color(0.07f, 0.05f, 0.05f)), shroud = Matte("Shroud (sooted)", new Color(0.55f, 0.50f, 0.45f)), shroud2 = Matte("Shroud (scorched)", new Color(0.42f, 0.36f, 0.30f));

        Transform tombArrive = null, tombBack = null;
        var downPoints = new List<LuminarUsePoint>(); var upPoints = new List<LuminarUsePoint>();
        var pendingGates = new List<CSThing>();
        var emberRows = new List<LuminarEmbers.Row>();
        var vanes = new List<LuminarVane>();
        var planks = new List<Transform>(); var crumbles = new List<CSThing>();
        int ringN = 0, vaneN = 0;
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
                        ch.lines = new[] { "Heavy, gold, and cool to the touch: the only cool thing in the cellars. A ram's horn and a cross are cut into its bow.", "It opens the great door at the head of the hearth-hall, and the stair to the nave, where the guardian waits." };
                    break;
                }
                case "tablet": Tablet(p, t.yaw, t.title, t.lines); break;
                case "book": Book(p, t.yaw, t.title, t.lines); break;
                case "sarcophagus":   // a hearth-folk tomb: a flame cut at its head
                    Sarcophagus(p, t.yaw);
                    { var fl = Solid("Flame (carved)", cata, p + new Vector3(0, 0.93f, 0.85f), new Vector3(0.22f, 0.04f, 0.36f), Quaternion.Euler(0, t.yaw, 0), brick); Object.DestroyImmediate(fl.GetComponent<Collider>()); }
                    break;
                case "pillar":   // brick piers in the hall; a column of burnt rock in the galleries
                    if (Caves(p)) { Stalagmite(p, t.h); break; }
                    CB("Brick Pier", t.x - 0.55f, t.y, t.z - 0.55f, t.x + 0.55f, t.y + t.h, t.z + 0.55f, brick);
                    CB("Pier Foot", t.x - 0.7f, t.y, t.z - 0.7f, t.x + 0.7f, t.y + 0.4f, t.z + 0.7f, brickDark, false);
                    CB("Pier Soot", t.x - 0.57f, t.y + t.h * 0.55f, t.z - 0.57f, t.x + 0.57f, t.y + t.h, t.z + 0.57f, cDark, false);
                    break;
                case "loculi":   // the hearth-folk's niches in the brick, a little flame painted over some
                {
                    Quaternion r = Quaternion.Euler(0, t.yaw, 0);
                    int tiers = Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(t.h, 6f) - 0.4f) / 1.05f), 1, 4);
                    for (int k = 0; k < tiers; k++)
                    {
                        float y = 0.45f + k * 1.05f;
                        var hole = Solid("Niche", cata, p + Vector3.up * (y + 0.32f) + r * new Vector3(0, 0, 0.03f), new Vector3(1.15f, 0.62f, 0.06f), r, niche); Object.DestroyImmediate(hole.GetComponent<Collider>());
                        var arch = Solid("Niche Arch (brick)", cata, p + Vector3.up * (y + 0.68f) + r * new Vector3(0, 0, 0.06f), new Vector3(1.3f, 0.12f, 0.1f), r, brick); Object.DestroyImmediate(arch.GetComponent<Collider>());
                        var lip = Solid("Niche Sill", cata, p + Vector3.up * y + r * new Vector3(0, 0, 0.07f), new Vector3(1.3f, 0.08f, 0.14f), r, brickDark); Object.DestroyImmediate(lip.GetComponent<Collider>());
                        if ((t.n + k) % 4 == 3) continue;
                        var body = Solid("The Dead (wrapped)", cata, p + Vector3.up * (y + 0.17f) + r * new Vector3(0, 0, 0.1f), new Vector3(1.0f, 0.24f, 0.12f), r, (t.n + k) % 3 == 0 ? shroud2 : shroud); Object.DestroyImmediate(body.GetComponent<Collider>());
                        if ((t.n + k) % 5 == 1) { var fl = Solid("Painted Flame", cata, p + Vector3.up * (y + 0.78f) + r * new Vector3(0, 0, 0.12f), new Vector3(0.12f, 0.18f, 0.02f), r, crack); Object.DestroyImmediate(fl.GetComponent<Collider>()); }
                    }
                    break;
                }
                case "zone": break;
                case "barrels":   // the cooper's and the vintner's barrels, some charred
                {
                    for (int k = 0; k < 2 + t.n; k++)
                    {
                        Vector3 o = Quaternion.Euler(0, t.yaw + k * 120f, 0) * new Vector3(0.35f, 0, 0);
                        bool burnt = (k + t.n) % 3 == 0;
                        Column(cata, burnt ? "Charred Barrel" : "Barrel", p + o, 0.62f, 0.85f, burnt ? charred : oak);
                        for (int hb = 0; hb < 2; hb++) { var hoop = Solid("Hoop", cata, p + o + Vector3.up * (0.18f + hb * 0.5f), new Vector3(0.66f, 0.05f, 0.66f), Quaternion.Euler(0, 45, 0), cIron); Object.DestroyImmediate(hoop.GetComponent<Collider>()); }
                    }
                    break;
                }
                case "ladder": SeaLadder(p, t.yaw, t.h); break;
                case "demon":
                {
                    int hp = t.s == "b" ? 80 : t.s == "s" ? 46 : t.s == "c" ? 56 : 50;
                    string nm = t.s == "b" ? "Brute" : t.s == "s" ? "Spitter" : t.s == "c" ? "Clawer" : "Pouncer";
                    bool inHall = InClear("hall", t), inSmoke = InClear("smoke", t);
                    Fiend(p, hp, 9, "Cinder " + nm + (inHall ? " (hearth-hall)" : inSmoke ? " (smoke hall)" : ""), inHall ? hallDemons : inSmoke ? smokeFoes : other);
                    break;
                }
                case "warden":
                {
                    var w = MakeClaw(p, 240, 11, "The Charred Warden");
                    w.transform.SetParent(cata, true); w.transform.localScale = Vector3.one * 1.75f;
                    smokeFoes.Add(w);
                    break;
                }
                case "ropering":   // the iron pulley over the bellows-loft (Lydia's rope lifts you)
                {
                    ringN++;
                    Quaternion r = Quaternion.Euler(0, t.yaw, 0);
                    Vector3 lip = p + Vector3.up * t.h;
                    var arm = Solid("Pulley Bracket", cata, lip + Vector3.up * 0.9f + r * new Vector3(0, 0, -0.1f), new Vector3(0.1f, 0.1f, 0.8f), r, cIron); Object.DestroyImmediate(arm.GetComponent<Collider>());
                    var wheel = Solid("Pulley Wheel", cata, lip + Vector3.up * 0.75f + r * new Vector3(0, 0, -0.45f), new Vector3(0.06f, 0.38f, 0.38f), r, cIron); Object.DestroyImmediate(wheel.GetComponent<Collider>());
                    var lift = new GameObject("Lydia's Rope over the Pulley").transform; lift.SetParent(cata, false);
                    var rope = Solid("Lydia's Rope", lift, p + Vector3.up * (t.h + 0.75f) / 2 + r * new Vector3(0, 0, -0.45f), new Vector3(0.06f, t.h + 0.75f, 0.06f), r, Matte("Rope", new Color(0.66f, 0.55f, 0.36f))); Object.DestroyImmediate(rope.GetComponent<Collider>());
                    var top = new GameObject("Rope Top " + ringN).transform; top.SetParent(cata, false); top.SetPositionAndRotation(lip + r * Vector3.forward * 1.1f + Vector3.up * 0.05f, r);
                    var foot = new GameObject("Rope Foot " + ringN).transform; foot.SetParent(cata, false); foot.SetPositionAndRotation(p + r * Vector3.back * 1.0f + Vector3.up * 0.05f, r);
                    var upGo = new GameObject("Let the Rope Lift You"); upGo.transform.SetParent(lift, false); upGo.transform.position = p + r * Vector3.back * 0.8f;
                    var up = upGo.AddComponent<LuminarUsePoint>(); up.action = LuminarUsePoint.ActionKind.Enter; up.label = "Lydia's rope, over the pulley"; up.verb = "Let it lift you up"; up.warpTo = top; up.reach = 2f;
                    up.lines = new[] { "The rope takes your weight, and the loft comes down to meet you." };
                    var dnGo = new GameObject("Down the Rope"); dnGo.transform.SetParent(lift, false); dnGo.transform.position = lip + r * Vector3.forward * 0.6f;
                    var dn = dnGo.AddComponent<LuminarUsePoint>(); dn.action = LuminarUsePoint.ActionKind.Enter; dn.label = "Lydia's rope"; dn.verb = "Go down"; dn.warpTo = foot; dn.reach = 2f;
                    cPoints.Add(up); cPoints.Add(dn);
                    lift.gameObject.SetActive(false);
                    ToolGate("pulley" + ringN, "rope", "An iron pulley over the bellows-loft", p + r * Vector3.back * 1.1f, new GameObject[0], new[] { lift.gameObject },
                        new[] { "High in the east wall, the hearth-folk's bellows-loft, where they worked the great bellows for the town's forges. An iron pulley hangs over its lip. The brick under it is glazed smooth by the fire; nothing could climb it.", "(A rope cast over the pulley would lift you.)" },
                        new[] { "You cast Lydia's rope over the pulley. It runs true, and hangs waiting." });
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
                case "ring":   // a crook ring on a post at the fall's edge: vault the fall with the staff
                    Column(cata, "Ring Post", p + Quaternion.Euler(0, t.yaw, 0) * new Vector3(0.9f, 0, -0.3f), 0.2f, 2.3f, charred);
                    { var ring = Solid("Iron Ring", cata, p + Quaternion.Euler(0, t.yaw, 0) * new Vector3(0.9f, 2.1f, -0.3f), new Vector3(0.05f, 0.34f, 0.34f), Quaternion.Euler(0, t.yaw, 0), cIron); Object.DestroyImmediate(ring.GetComponent<Collider>()); }
                    CrookMark(p, t.yaw);
                    break;
                case "pit":   // the fall in the floor: a glow of fire far down in it
                {
                    var bed = Solid("Coals at the Bottom", cata, new Vector3((t.x + t.x1) / 2, t.y + 0.03f, (t.z + t.z1) / 2), new Vector3(t.x1 - t.x - 0.2f, 0.04f, t.z1 - t.z - 0.2f), Quaternion.identity, emberGlow); Object.DestroyImmediate(bed.GetComponent<Collider>());
                    var l = new GameObject("Glow up out of the Fall").AddComponent<Light>(); l.transform.SetParent(cata, false); l.transform.position = new Vector3((t.x + t.x1) / 2, t.y + 1.2f, (t.z + t.z1) / 2);
                    l.type = LightType.Point; l.range = 12f; l.intensity = 1.8f; l.color = new Color(1f, 0.45f, 0.18f); l.shadows = LightShadows.None;
                    break;
                }
                case "crumble":   // a flag of the old ledge, cracked through by the heat: it holds a moment, then goes
                {
                    var pl = Solid("Crumbling Flag", cata, p + Vector3.down * 0.15f, new Vector3(1.48f, 0.3f, 1.48f), Quaternion.Euler(0, (t.gx * 7 + t.gy * 3) % 5 - 2, 0), Matte("Cracked Brick", new Color(0.40f, 0.26f, 0.20f)));
                    pl.isStatic = false; planks.Add(pl.transform); crumbles.Add(t);
                    var cr = Solid("Fire in the Crack", pl.transform, p + new Vector3(0.1f, 0.005f, 0f), new Vector3(0.05f, 0.02f, 1.1f), Quaternion.Euler(0, 25 + t.gx * 13, 0), crack); Object.DestroyImmediate(cr.GetComponent<Collider>()); cr.isStatic = false;
                    break;
                }
                case "ember":   // a row of the old ovens' fire, under a grate in the floor
                {
                    var b = new Bounds(); b.SetMinMax(new Vector3(t.x, t.y, t.z), new Vector3(t.x1, t.y + 0.1f, t.z1));
                    var glow = Solid("Embers (breathing)", cata, new Vector3((t.x + t.x1) / 2, t.y + 0.015f, (t.z + t.z1) / 2), new Vector3(t.x1 - t.x - 0.06f, 0.02f, t.z1 - t.z - 0.06f), Quaternion.identity, emberGlow);
                    Object.DestroyImmediate(glow.GetComponent<Collider>()); glow.isStatic = false;
                    for (float gx = t.x + 0.375f; gx < t.x1; gx += 0.75f)   // the grate bars over it
                    { var bar = Solid("Grate Bar", cata, new Vector3(gx, t.y + 0.035f, (t.z + t.z1) / 2), new Vector3(0.06f, 0.03f, t.z1 - t.z - 0.1f), Quaternion.identity, cDark); Object.DestroyImmediate(bar.GetComponent<Collider>()); }
                    emberRows.Add(new LuminarEmbers.Row { box = b, phase = t.ph, glow = glow.GetComponent<Renderer>() });
                    var l = new GameObject("Oven Glow").AddComponent<Light>(); l.transform.SetParent(cata, false); l.transform.position = new Vector3((t.x + t.x1) / 2, t.y + 0.8f, (t.z + t.z1) / 2);
                    l.type = LightType.Point; l.range = Mathf.Clamp((t.x1 - t.x) * 0.6f, 5f, 14f); l.intensity = 0.7f; l.color = new Color(1f, 0.42f, 0.14f); l.shadows = LightShadows.None;
                    break;
                }
                case "ash":   // a drift of ash to the roof: Gideon's horn blows it away
                {
                    var drift = new GameObject("Drift of Ash").transform; drift.SetParent(cata, false); drift.position = p;
                    float h = Mathf.Min(t.h, 5f);
                    var block = Solid("Ash (blocks)", drift, p + Vector3.up * h / 2, new Vector3(1.5f, h, 1.5f), Quaternion.identity, ash, cWall); block.isStatic = false;
                    for (int k = 0; k < 4; k++) { var lump = Solid("Ash Heap", drift, p + new Vector3(((k * 37) % 5 - 2) * 0.25f, 0.3f + k * 0.2f, ((k * 53) % 5 - 2) * 0.3f), new Vector3(1.3f - k * 0.15f, 0.7f, 1.2f), Quaternion.Euler(k * 7, k * 41, 0), k % 2 == 0 ? ash : ashDark); Object.DestroyImmediate(lump.GetComponent<Collider>()); lump.isStatic = false; }
                    Vector3 face = t.ax ? Vector3.back : Vector3.right;
                    ToolGate("ash-" + t.gx + "-" + t.gy, "horn", "A drift of ash", p + face * 1.3f, new[] { drift.gameObject }, null,
                        new[] { "Ash, packed to the roof, grey and soft and settled hard underneath. It comes away in your hands and slides straight back.", "(Only a good wind would clear it.)" },
                        new[] { "You blow Gideon's horn. The note is low and long, and the breath goes out of it like a wind out of a door: the ash lifts, and swirls, and goes up into the dark, and is gone." });
                    break;
                }
                case "vane":   // one of the brothers' wind-vanes, still since the fire
                {
                    vaneN++;
                    var holder = new GameObject("Wind-vane " + vaneN).transform; holder.SetParent(cata, false); holder.position = p;
                    Column(holder, "Vane Post", p, 0.22f, 3.2f, charred);
                    var hub = new GameObject("Hub").transform; hub.SetParent(holder, false); hub.position = p + new Vector3(0, 3.1f, 0.25f);
                    { var c = Solid("Hub Boss", hub, hub.position, new Vector3(0.22f, 0.22f, 0.2f), Quaternion.identity, cIron); Object.DestroyImmediate(c.GetComponent<Collider>()); c.isStatic = false; }
                    for (int k = 0; k < 4; k++)
                    {
                        Quaternion q = Quaternion.Euler(0, 0, k * 90f);
                        var armGo = Solid("Arm", hub, hub.position + q * new Vector3(0, 0.6f, 0), new Vector3(0.06f, 1.2f, 0.06f), q, charred); Object.DestroyImmediate(armGo.GetComponent<Collider>()); armGo.isStatic = false;
                        var sail = Solid("Canvas Sail", hub, hub.position + q * new Vector3(0.2f, 0.7f, 0.02f), new Vector3(0.36f, 0.85f, 0.02f), q, canvas); Object.DestroyImmediate(sail.GetComponent<Collider>()); sail.isStatic = false;
                    }
                    var shaft = Solid("Shaft up through the Rock", cata, p + Vector3.up * (t.h - 0.2f), new Vector3(1.4f, 0.3f, 1.4f), Quaternion.identity, niche); Object.DestroyImmediate(shaft.GetComponent<Collider>());
                    var block = Solid("Vane (blocks)", holder, p + Vector3.up * 1.2f, new Vector3(0.5f, 2.4f, 0.5f), Quaternion.identity, cWood); block.GetComponent<Renderer>().enabled = false;
                    var v = holder.gameObject.AddComponent<LuminarVane>(); v.dungeon = Cata; v.id = "vane" + vaneN; v.hub = hub;
                    vanes.Add(v);
                    ToolGate("vane" + vaneN, "horn", "A wind-vane", p + Vector3.back * 1.4f, new GameObject[0], null,
                        new[] { "A vane on a post: four canvas sails on a hub, set under a shaft that goes up through the rock. The brothers set it to draw the smoke up out of the galleries. It has not turned in a long time; the sails are grey with soot.", "You give one sail a shove. It creaks round a quarter-turn and stops. It wants wind." },
                        new[] { "You blow Gideon's horn at it. The sails fill, and the vane begins to turn, and keeps turning; and somewhere up the shaft, air moves." });
                    break;
                }
                case "exit":
                {
                    var go = new GameObject("Up the Cellar Stair"); go.transform.SetParent(cata, false); go.transform.position = p;
                    var ep = go.AddComponent<LuminarUsePoint>(); ep.action = LuminarUsePoint.ActionKind.Enter; ep.label = "the cellar stair (up to the cooper's ruin)"; ep.scene = "LuminarWorld"; ep.arriveAt = "The Cellar Door (outside)"; ep.reach = 2f;
                    cPoints.Add(ep);
                    var foot = new GameObject("Cellar Stair Foot"); foot.transform.SetParent(cata, false); foot.transform.SetPositionAndRotation(new Vector3(t.arrive[0], t.arrive[1] + 0.05f, t.arrive[2]), Quaternion.Euler(0, t.yaw, 0));
                    for (int k = 0; k < 5; k++) CB("Cellar Step", t.x - 0.75f, t.y + k * 0.35f, t.z + 0.75f - (k + 1) * 0.3f, t.x + 0.75f, t.y + (k + 1) * 0.35f, t.z + 0.75f - k * 0.3f, oak);
                    var day = new GameObject("Daylight through the Cellar Door").AddComponent<Light>(); day.transform.SetParent(cata, false); day.transform.position = p + Vector3.up * 3f;
                    day.type = LightType.Point; day.range = 10f; day.intensity = 1.2f; day.color = new Color(0.95f, 0.88f, 0.78f); day.shadows = LightShadows.None;
                    break;
                }
                case "nave":
                {
                    var go = new GameObject("Up to the Nave"); go.transform.SetParent(cata, false); go.transform.position = p;
                    var np = go.AddComponent<LuminarUsePoint>(); np.action = LuminarUsePoint.ActionKind.Enter; np.label = "the stair to the nave"; np.scene = AshNaveScene; np.arriveAt = "Cellar Stair Head"; np.reach = 2f;
                    np.lines = new[] { "The stair goes up toward the chapel. Heat comes down it like breath from an oven." };
                    cPoints.Add(np);
                    var foot = new GameObject("Nave Stair Foot"); foot.transform.SetParent(cata, false); foot.transform.SetPositionAndRotation(new Vector3(t.arrive[0], t.arrive[1] + 0.05f, t.arrive[2]), Quaternion.Euler(0, t.yaw, 0));
                    break;
                }
                case "down": case "up":
                {
                    var go = new GameObject(t.t == "down" ? "Down to the Tomb" : "Up to the Smoke Hall"); go.transform.SetParent(cata, false); go.transform.position = p;
                    var sp = go.AddComponent<LuminarUsePoint>(); sp.action = LuminarUsePoint.ActionKind.Enter; sp.reach = 2f;
                    sp.label = t.t == "down" ? "the stair down to the tomb" : "the stair up to the Smoke Hall";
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
                case "tomb": BuildGideonTomb(p, ash); break;
            }
        }
        foreach (var sp in downPoints) sp.warpTo = tombArrive;
        foreach (var sp in upPoints) sp.warpTo = tombBack;
        var embers = new GameObject("The Floors that Breathe Fire").AddComponent<LuminarEmbers>(); embers.transform.SetParent(cata, false);
        embers.rows = emberRows.ToArray();

        // the crumbling ledge in the Smoke Hall: the flags drop into the pocket under it (back down into the hall: climb again)
        if (crumbles.Count > 0)
        {
            float x0 = crumbles.Min(c => c.x) - 0.75f, x1 = crumbles.Max(c => c.x) + 0.75f, z0 = crumbles.Min(c => c.z) - 0.75f, z1 = crumbles.Max(c => c.z) + 0.75f, ly = crumbles[0].y;
            var cb = new GameObject("The Crumbling Ledge").AddComponent<LuminarCrumbleBridge>(); cb.transform.SetParent(cata, false);
            cb.planks = planks.ToArray(); cb.holds = 0.55f; cb.regrow = 5f; cb.damage = 6;
            cb.chasm = new Bounds(); cb.chasm.SetMinMax(new Vector3(x0, ly - 6f, z0), new Vector3(x1, ly + 0.2f, z1)); cb.fallY = ly - 1.2f;
            var west = new Bounds(); west.SetMinMax(new Vector3(x0 - 6f, ly - 0.3f, z0), new Vector3(x0, ly + 2f, z1));
            var east = new Bounds(); east.SetMinMax(new Vector3(x1, ly - 0.3f, z0), new Vector3(x1 + 6f, ly + 2f, z1));
            cb.ledges = new[] { west, east };
            cb.ledgeSpots = new[] { new Vector3(x0 - 0.8f, ly + 0.05f, (z0 + z1) / 2), new Vector3(x1 + 0.8f, ly + 0.05f, (z0 + z1) / 2) };
            cb.ledgeYaw = new[] { 90f, 270f };
            cb.fallNote = "The flags go out from under you and you drop, and scramble back up onto the ledge, bruised.";
        }

        // ---------- smoke in the burnt galleries (gone once all three vanes turn) and a glow of fire everywhere ----------
        var smoke = new GameObject("Smoke in the Galleries").transform; smoke.SetParent(cata, false);
        var smokeRoom = plan.rooms.FirstOrDefault(r => r.name == "The Smoke Hall");
        if (smokeRoom != null)
            for (int k = 0; k < 7; k++)
            {
                float u = (k + 0.5f) / 7f;
                var s = Solid("Smoke", smoke, new Vector3(Mathf.Lerp(smokeRoom.x0 + 3f, smokeRoom.x1 - 3f, u), smokeRoom.y + 3.5f + (k % 3) * 1.2f, Mathf.Lerp(smokeRoom.z0 + 3f, smokeRoom.z1 - 3f, (k * 3 % 7) / 7f)), new Vector3(9f, 2.2f, 8f), Quaternion.Euler(0, k * 37, 0), smokeM);
                Object.DestroyImmediate(s.GetComponent<Collider>()); s.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; s.isStatic = false;
            }
        foreach (var r in plan.rooms.Where(r => r.lvl == 0))
        {
            float w = r.x1 - r.x0, d = r.z1 - r.z0; if (w * d < 30f) continue;
            var l = new GameObject("Ember Light (" + r.name + ")").AddComponent<Light>(); l.transform.SetParent(cata, false); l.transform.position = new Vector3((r.x0 + r.x1) / 2, r.y + 4f, (r.z0 + r.z1) / 2);
            l.type = LightType.Point; l.range = Mathf.Clamp(Mathf.Max(w, d) * 0.8f, 8f, 28f); l.intensity = r.name == "The Coal-store" ? 0f : 0.7f; l.color = new Color(1f, 0.62f, 0.38f); l.shadows = LightShadows.None;
        }
        // the cellar row's vault: charred beams across it, and soot running up the brick from every old fire
        var row = plan.rooms.FirstOrDefault(r => r.name == "Cellar Row");
        if (row != null)
            for (float x = row.x0 + 2f; x < row.x1 - 1f; x += 4.5f)
            { var bm = Solid("Charred Beam", cata, new Vector3(x, row.y + 6.2f, (row.z0 + row.z1) / 2), new Vector3(0.35f, 0.4f, row.z1 - row.z0), Quaternion.Euler(0, 0, ((int)x % 3 - 1) * 4f), charred); Object.DestroyImmediate(bm.GetComponent<Collider>()); }

        // ---------- the errands (the browser's side quests for Ashfield) ----------
        Vector3 Gd(float gx, float gy, float h) => plan.beam == null ? Vector3.zero : new Vector3((gx + plan.beam.ox) * 1.5f, plan.beam.oy + h * 1.5f, (plan.beam.zy - gy) * 1.5f);
        Material hearth = Matte("Hearthstone", new Color(0.30f, 0.26f, 0.24f));
        // Old Naomi's: Jael's tomb in the hearth-hall, a flame at its head, her hearthstone beside it, still faintly warm
        var jT = plan.things.Where(t => t.t == "sarcophagus" && t.lvl == 0).OrderBy(t => (new Vector3(t.x, t.y, t.z) - Gd(77, 31, 2.5f)).sqrMagnitude).FirstOrDefault();
        if (jT != null)
        {
            Vector3 at = new Vector3(jT.x, jT.y, jT.z);
            var stone = new GameObject("Jael's Hearthstone").transform; stone.SetParent(cata, false);
            Column(stone, "Hearthstone", at + new Vector3(1.0f, 0f, 0.4f), 0.9f, 0.14f, hearth);
            var warm = Solid("Warmth in it", stone, at + new Vector3(1.0f, 0.15f, 0.4f), new Vector3(0.5f, 0.01f, 0.5f), Quaternion.Euler(0, 45, 0), crack); Object.DestroyImmediate(warm.GetComponent<Collider>());
            var go = new GameObject("Errand: Jael's tomb"); go.transform.SetParent(cata, false); go.transform.position = at + new Vector3(0, 0, 1.7f);
            var ep = go.AddComponent<LuminarUsePoint>(); ep.action = LuminarUsePoint.ActionKind.Errand; ep.errand = "q6a"; ep.verb = "Kneel at"; ep.label = "the tomb with the flame at its head"; ep.reach = 1.9f;
            cPoints.Add(ep);
            var spot = go.AddComponent<LuminarErrandSpot>(); spot.errand = "q6a"; spot.hideWhenFound = new[] { stone.gameObject };
        }
        // Joab's: his boy Eli, listening, deep in the listening gallery
        {
            Vector3 at = Gd(40.5f, 57.5f, 0f);
            GameObject eli = Npc("Eli", at, null, 0.72f, "child");
            eli.transform.SetParent(cata, true); eli.transform.rotation = Quaternion.Euler(0, 250f, 0);
            var go = new GameObject("Errand: Eli"); go.transform.SetParent(eli.transform, false);
            var mp = go.AddComponent<LuminarUsePoint>(); mp.action = LuminarUsePoint.ActionKind.Errand; mp.errand = "q6b"; mp.verb = "Talk to"; mp.label = "a boy standing very still in the gallery"; mp.reach = 2.2f;
            mp.lines = new[] {
                "(A boy stands at the end of the gallery with his head on one side, listening. His face is black with soot. He holds up a hand for quiet before you can say anything.)",
                "“Someone keeps calling me. ‘Eli.’ Like that. Not loud. I came down to see who.”",
                "(You tell him what Samuel said, the boy in the temple, when the Lord called him in the night: Speak, LORD; for thy servant heareth. And that the Lord can find him just as well in his own bed.)",
                "“…At home? He'd call me at home?” (He thinks about it.) “Father will be cross. I'd better go.”",
                "He goes off up the gallery toward the light, stopping every few steps to listen." };
            cPoints.Add(mp);
            var mspot = new GameObject("Eli (errand)").AddComponent<LuminarErrandSpot>(); mspot.transform.SetParent(cata, false); mspot.errand = "q6b"; mspot.hideWhenFound = new[] { eli };
        }
        // Brother Hadad's: the Pentecost banner, folded small in the corner of the ash-choked vault
        {
            Vector3 at = Gd(42.5f, 4.0f, 2.5f);
            var ban = new GameObject("The Dove Banner").transform; ban.SetParent(cata, false);
            var cl = Solid("Folded Banner", ban, at + new Vector3(0, 0.1f, 0), new Vector3(0.6f, 0.2f, 0.45f), Quaternion.Euler(0, 15, 0), Matte("Banner Linen", new Color(0.88f, 0.86f, 0.80f))); Object.DestroyImmediate(cl.GetComponent<Collider>());
            var dv = Solid("Silver Dove (stitched)", ban, at + new Vector3(0, 0.21f, 0), new Vector3(0.22f, 0.01f, 0.14f), Quaternion.Euler(0, 15, 0), Mat("Silver Thread", new Color(0.78f, 0.80f, 0.84f))); Object.DestroyImmediate(dv.GetComponent<Collider>());
            var go = new GameObject("Errand: the dove banner"); go.transform.SetParent(cata, false); go.transform.position = at + new Vector3(0, 0, -0.9f);
            var bp = go.AddComponent<LuminarUsePoint>(); bp.action = LuminarUsePoint.ActionKind.Errand; bp.errand = "q6c"; bp.verb = "Pick up"; bp.label = "a folded banner in the corner"; bp.reach = 1.8f;
            cPoints.Add(bp);
            var bspot = go.AddComponent<LuminarErrandSpot>(); bspot.errand = "q6c"; bspot.hideWhenFound = new[] { ban.gameObject };
        }

        // ---------- the demons, the warden, and the gates ----------
        var hallClear = new GameObject("Hearth-hall Demons (clear)").AddComponent<LuminarRoomClear>(); hallClear.transform.SetParent(cata, false);
        hallClear.dungeon = Cata; hallClear.id = "hall"; hallClear.claws = hallDemons.ToArray();
        hallClear.message = "The hearth-hall falls quiet. The bars over the alcove in the north wall grind up.";
        var smokeClear = new GameObject("Smoke Hall (clear)").AddComponent<LuminarRoomClear>(); smokeClear.transform.SetParent(cata, false);
        smokeClear.dungeon = Cata; smokeClear.id = "smoke"; smokeClear.claws = smokeFoes.ToArray();
        smokeClear.message = "The Charred Warden falls in a heap of clinker. In the south wall a gate grinds up over a stair going down: to the tomb.";
        foreach (var t in pendingGates)
        {
            Vector3 p = new Vector3(t.x, t.y, t.z); float gh = Mathf.Min(t.h, 4.2f);
            MonoBehaviour[] sw = t.id == "4" ? vanes.Cast<MonoBehaviour>().ToArray() : t.id == "2" ? new MonoBehaviour[] { hallClear } : new MonoBehaviour[] { smokeClear };
            string msg = t.id == "4" ? "The last vane turns, and all three draw together: the smoke goes up out of the galleries like a breath let out, and in the east wall the vault gate grinds up." : "";
            var root = new GameObject("Iron Gate " + t.id).transform; root.SetParent(cata, false); root.position = p;
            for (float o = -t.w / 2 + 0.13f; o < t.w / 2; o += 0.26f)
            { var bar = Solid("Bar", root, p + (t.ax ? new Vector3(o, gh / 2, 0) : new Vector3(0, gh / 2, o)), new Vector3(0.08f, gh, 0.08f), Quaternion.identity, cIron); bar.isStatic = false; Object.DestroyImmediate(bar.GetComponent<Collider>()); }
            var block = Solid("Gate (blocks)", root, p + Vector3.up * gh / 2, t.ax ? new Vector3(t.w, gh, 0.14f) : new Vector3(0.14f, gh, t.w), Quaternion.identity, cStone, cWall);
            block.isStatic = false; block.GetComponent<Renderer>().enabled = false;
            var lk = new GameObject("Iron Gate " + t.id + " (lock)").AddComponent<LuminarLock>(); lk.transform.SetParent(cata, false);
            lk.slide = root; lk.slideBy = new Vector3(0, gh + 0.2f, 0); lk.switches = sw; lk.message = msg;
            if (t.id == "4") lk.hideWhenOpen = new[] { smoke.gameObject };
            if (t.h > gh + 0.1f) CB("Gate Lintel", t.x - (t.ax ? t.w / 2 : 0.75f), t.y + gh + 0.3f, t.z - (t.ax ? 0.75f : t.w / 2), t.x + (t.ax ? t.w / 2 : 0.75f), t.y + t.h + 0.1f, t.z + (t.ax ? 0.75f : t.w / 2), cStone);
        }

        // ---------- the coal-store, in the dark ----------
        var dark = new GameObject("The Coal-store (no lamp)").AddComponent<LuminarDarkZone>(); dark.transform.SetParent(cata, false);
        dark.boxes = plan.things.Where(t => t.t == "dark").Select(t => { var b = new Bounds(); b.SetMinMax(new Vector3(t.x, t.y, t.z), new Vector3(t.x1, t.y1, t.z1)); return b; }).ToArray();
        dark.gutter = "The torch gutters and goes out. The coal-dust drinks the light.";

        // ===== the knight, the save, the map =====
        var start = plan.things.First(t => t.t == "exit");
        LuminarKnight knight = MakeKnight(new Vector3(start.arrive[0], start.arrive[1] + 0.05f, start.arrive[2]));
        var allClaws = new List<LuminarClaw>(hallDemons); allClaws.AddRange(smokeFoes); allClaws.AddRange(other);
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
        map.dungeon = Cata; map.title = "The Cellars of the Hearth-folk"; map.rooms = cRooms.ToArray();
        map.intro = new[] {
            "Under Ashfield the cellars ran one into the next, and in the hard winters the whole town went down and lived under the street. The fire went down after them.",
            "The chapel overhead is bound. The way to it is down, through the cellars.",
            "Some floors still breathe fire: watch a row flare and die down, and cross when it sleeps. Doors stay open once opened; halls stay cleared. Look for keys, and the map." };
        BuildHud(knight, interactor, null, mockupLayout: true, questTitle: "The Breath and the Fire", questStep: "Find the way through the cellars to the chapel");
        Save(scene, AshCellarsScene);
        Cata = "cata0";
        Debug.Log($"[Luminar] Ashfield's cellars: {plan.boxes.Length} pieces of rock, {cRooms.Count} rooms on the map, {cPoints.Count} things to use, {allClaws.Count} demons, {emberRows.Count} rows of embers, {vanes.Count} wind-vanes.");
    }

    // General Gideon's tomb under its dome: empty, a ram's horn where he lay, and no ash on it
    static void BuildGideonTomb(Vector3 at, Material ash)
    {
        CB("Tomb Dais", at.x - 3.5f, at.y, at.z - 3f, at.x + 3.5f, at.y + 0.3f, at.z + 3f, cDark);
        Sarcophagus(at + Vector3.up * 0.3f, 0f, open: true);
        { var a = Solid("Ash round the Tomb", cata, at + new Vector3(0, 0.32f, 0), new Vector3(6.6f, 0.04f, 5.6f), Quaternion.identity, ash); Object.DestroyImmediate(a.GetComponent<Collider>()); }
        var relic = new GameObject("The Horn in the Tomb").transform; relic.SetParent(cata, false);
        Material horn = Matte("Ram's Horn", new Color(0.82f, 0.74f, 0.58f));
        for (int k = 0; k < 5; k++)   // a ram's horn: a curl of short pieces, wide at the mouth
        {
            float a = k * 0.5f, rr = 0.34f - k * 0.04f;
            var seg = Solid("Horn", relic, at + new Vector3(1.4f + Mathf.Cos(a) * rr, 0.42f + k * 0.03f, -1.2f + Mathf.Sin(a) * rr), new Vector3(0.14f - k * 0.015f, 0.14f - k * 0.015f, 0.24f), Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0), horn);
            Object.DestroyImmediate(seg.GetComponent<Collider>());
        }
        var light = new GameObject("Warm Light in the Dome").AddComponent<Light>(); light.transform.SetParent(cata, false); light.transform.position = at + Vector3.up * 8f;
        light.type = LightType.Spot; light.spotAngle = 45f; light.range = 16f; light.intensity = 2.6f; light.color = new Color(1f, 0.86f, 0.66f); light.transform.rotation = Quaternion.Euler(90, 0, 0);
        var ghostRoot = new GameObject("General Gideon (in light)"); ghostRoot.transform.SetParent(cata, false);
        ghostRoot.transform.SetPositionAndRotation(at + new Vector3(0, 0.3f, 2.4f), Quaternion.Euler(0, 180f, 0));
        Material glow = Glow("Cata Ghost Light", new Color(0.70f, 0.82f, 1f), 1.6f);
        BuildHuman(ghostRoot.transform, new HumanLook { skin = glow, hair = glow, top = glow, top2 = glow, legs = glow, boots = glow, belt = glow, dark = Glow("Cata Ghost Eyes", new Color(1f, 1f, 1f), 3f) });
        var ghostLight = new GameObject("Ghost Light").AddComponent<Light>(); ghostLight.transform.SetParent(ghostRoot.transform, false); ghostLight.transform.localPosition = new Vector3(0, 1.4f, 0.4f);
        ghostLight.type = LightType.Point; ghostLight.range = 12f; ghostLight.intensity = 2.5f; ghostLight.color = new Color(0.75f, 0.85f, 1f);
        var tombGo = new GameObject("The Tomb"); tombGo.transform.SetParent(cata, false); tombGo.transform.position = at + Vector3.back * 1.6f;
        var tomb = tombGo.AddComponent<LuminarTomb>();
        tomb.dungeon = Cata; tomb.general = "General Gideon"; tomb.tool = "horn"; tomb.place = "the cellars under Ashfield's chapel"; tomb.cleanFlag = "chapel:6";
        tomb.ghost = ghostRoot; tomb.relicInDust = relic.gameObject;
        tomb.open = new[] { "The tomb lies open, the lid pushed aside, and it is empty. Only a ram's horn lies in the ash where he was laid, and no ash has settled on it.", "You kneel. And the dome fills with a light, and a stir of air like a breath." };
        tomb.vision = new[] {
            "Do not be afraid. I am not a ghost, knight. I am dead, and my body is not here.",
            "I fell fifteen years ago, when the fire took Ashfield. Within the month the shadow carried me out of this tomb and up into the nave, and hung me there in chains. But the dead are not lost to God. He lets you see me now, as He sees me.",
            "I wanted the fire of Pentecost. I was loud, and tireless, and certain, and I called all of it the Spirit, because it felt like power. The Char Demon gave me every bit of the fire I asked for. Ashfield burned for eleven days.",
            "The Spirit is not my zeal turned up hot. He is the breath of God, and He blows where He wills, and He gives life to the dead. I never once waited for Him. I only ever shouted.",
            "Before you go up, answer the lie I lived." };
        tomb.question = "The lie was: “The louder the fire, the surer the Spirit. Work yourself up hot enough and you will have Him.” Which word answers it?";
        tomb.answers = new[] { "“Not by might, nor by power, but by my spirit, saith the LORD of hosts.” (Zechariah 4:6)",
                               "“Come with me, and see my zeal for the LORD.” (2 Kings 10:16)",
                               "“Not slothful in business; fervent in spirit; serving the Lord.” (Romans 12:11)",
                               "“The zeal of thine house hath eaten me up.” (Psalm 69:9)" };
        tomb.right = 0;
        tomb.wrong = new[] { "That is a true word, and a fervent one. But I had fervour enough to burn a town. Whose work is it, knight: mine, or His?" };
        tomb.give = new[] {
            "Not by might, nor by power, but by my spirit. The Spirit gives life to the dead, as He wills; my heat never gave life to anything. That is the lie answered.",
            "Then take my horn. I blew it to call the town to me. Blow it now, and let the breath go where it is sent.",
            "Blow it at the ash that chokes a way and the breath will scatter it; blow it at the brothers' wind-vanes and they will turn.",
            "In the Smoke Hall above you, three vanes stand still; ash chokes the last of them. Turn them all: the smoke will go, and the vault with the great key will open.",
            "“Come from the four winds, O breath, and breathe upon these slain, that they may live.” (Ezekiel 37:9)" };
        tomb.again = new[] { "Go up, knight, to the Smoke Hall. The brothers' wind-vanes there have not turned since the fire.",
            "Blow my horn at them: not as I blew it. Not to call the town to me. Blow it, and let the breath go where it will.",
            "Blow away the ash that chokes the last of them. When all three turn the smoke will go, and the vault with the great key will open. Then the great door in the hearth-hall, and the nave, where my body hangs." };
        tomb.clean = new[] { "Still empty, and now it always will be. The brothers have set a sprig of green in it, the way they mark a grave they are glad of.",
            "“He is not here: for he is risen.” (Matthew 28:6) The General keeps Ashfield again, and listens before he speaks." };
        tomb.journal = "Down in the ash-choked cellars under Ashfield's chapel I found General Gideon's tomb empty: his body hangs in the nave. The Lord gave me a vision of him. He took the heat of his own zeal for the Spirit; the answer to that lie is Zechariah 4:6: not by might, nor by power, but by my spirit. He gave me his ram's horn, and told me to let the breath go where it is sent.";
        tomb.toast = "Gideon's Horn is yours. Blow it at ash to clear it, and at a wind-vane to turn it.";
        var kneel = tombGo.AddComponent<LuminarUsePoint>(); kneel.action = LuminarUsePoint.ActionKind.Kneel; kneel.label = "the General's tomb"; kneel.tomb = tomb; kneel.reach = 2.4f;
        cPoints.Add(kneel);
    }
}
