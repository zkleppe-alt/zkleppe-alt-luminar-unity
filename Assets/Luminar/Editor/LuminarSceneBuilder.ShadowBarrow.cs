using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Menu 25: Shadowmere's barrow, the Barrow of the Fallen Knights, under the black mere (chapter 9's dungeon). The plan is
// redrawn for Unity by Tools/dungeons/shadowbarrow_plan.py (the browser's puzzles and story kept: catacomb.js LV[8]) and
// turned into boxes by shadowbarrow.py (Editor/Plans/shadowbarrow.json); Samuel's tomb is the browser's own.
// "Everything you have been given will be wanted here":
//  - down the barrow stair from the knights' isle into the Barrow Hall: the knights of Shadowmere on their biers in their
//    ranks, iron effigies, swords on their breasts; the sunken barrow (Sir Gareth: Old Mordecai's errand); the
//    banner-loft under its pulley (Lydia's rope); demons (clear them and the map alcove opens); the great door south;
//  - west, behind a tangle of roots (Deborah's lantern), the Dark Sepulchre: the horses' ossuary bricked up in the north
//    wall (Miriam's hammer), its marker-stone to set on the plate (the bars over the key);
//  - east, the Sunken Grave, crossed on the crook rings (Aiden's staff); a drift of earth and ash (Gideon's horn); the
//    locked door and the stair down under the mere;
//  - the Drowned Galleries: black water; the General's bell-post at the stair-head (Caleb's Tide Bell). At high water
//    swim to the far pier and let the rope lift you to the High Ledge (the compass; the knights' roll: Brother Ansel's
//    errand); at low water the Drowned Warden and its demons come up off the floor; Tobiah on the far shore (Hannah's
//    errand); the vault of the great key behind the knights' seal (Samuel's horn of oil);
//  - the Chamber of the Light-shaft: the noon light, a fallen pier, a mirror, an empty bracket (Josiah's mirror), the
//    sun-disc; the stair down to Samuel's tomb: his vision, his question, his horn of oil;
//  - the great door, the Brothers' Way south under the mere past the storm-column the dark turned on it (Ruth's shield),
//    the Brothers' Rest and the stair up into the nave of the chapel on the rise.
public static partial class LuminarSceneBuilder
{
    public const string ShadowBarrowScene = "ShadowmereBarrow";
    public const string ShadowNaveScene = "ShadowmereSanctum";

    [MenuItem("Luminar/25. Build Shadowmere Barrow (the Barrow of the Fallen Knights)", priority = 25)]
    public static void BuildShadowBarrow()
    {
        if (!TmpReady()) return;
        string path = Path.Combine(Application.dataPath, "Luminar/Editor/Plans/shadowbarrow.json");
        if (!File.Exists(path)) { Debug.LogError("Luminar: the barrow's plan is missing (Assets/Luminar/Editor/Plans/shadowbarrow.json). Run Tools/dungeons/shadowbarrow.py."); return; }
        var plan = JsonUtility.FromJson<CSPlan>(File.ReadAllText(path));
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Cata = "cata8";
        cWall = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var sun = GameObject.Find("Directional Light"); if (sun != null) Object.DestroyImmediate(sun);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.10f, 0.12f, 0.13f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 8f; RenderSettings.fogEndDistance = 40f;   // the browser's fog [7, 34]
        RenderSettings.fogColor = new Color(0.06f, 0.08f, 0.09f);
        var cam = Camera.main; if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.03f, 0.04f, 0.045f); }

        cata = new GameObject("The Barrow of the Fallen Knights").transform;
        // cold stone, black and polished; marsh-slime where the water has been
        cStone = kStone = Matte("Barrow Black Stone", new Color(0.21f, 0.22f, 0.25f));
        if (cStone.HasProperty("_Smoothness")) cStone.SetFloat("_Smoothness", 0.55f);
        cFloor = kFloor = Matte("Barrow Flags", new Color(0.27f, 0.27f, 0.29f));
        cDark = kDark = Matte("Barrow Shadow", new Color(0.08f, 0.09f, 0.10f));
        Material slime = Matte("Marsh Slime", new Color(0.17f, 0.24f, 0.19f)), silt = Matte("Black Silt", new Color(0.13f, 0.14f, 0.13f));
        Material knightIron = Mat("Effigy Iron", new Color(0.36f, 0.37f, 0.40f)); if (knightIron.HasProperty("_Smoothness")) knightIron.SetFloat("_Smoothness", 0.7f);
        Material green = Matte("Shadowmere Green", new Color(0.12f, 0.24f, 0.18f)), silver = Mat("Shadowmere Silver", new Color(0.75f, 0.77f, 0.80f));
        Material boltM = Glow("Lightning", new Color(0.80f, 0.92f, 1f), 3.2f), stormGlow = Glow("Storm-light", new Color(0.55f, 0.75f, 1f), 1.6f), slate = Matte("Storm Slate", new Color(0.26f, 0.29f, 0.34f)), copper = Mat("Storm Copper", new Color(0.70f, 0.42f, 0.24f));
        Material oilGold = Mat("Horn Gold", new Color(0.86f, 0.68f, 0.30f)), hornM = Matte("Ram's Horn", new Color(0.78f, 0.70f, 0.55f));
        cBone = Matte("Yard Bone", new Color(0.86f, 0.82f, 0.70f));
        cWood = Matte("Barrow Oak", new Color(0.26f, 0.21f, 0.16f));
        cIron = Mat("Village Iron", new Color(0.30f, 0.30f, 0.32f));
        cGold = Mat("Knight Gold", new Color(0.83f, 0.66f, 0.29f));
        cMoss = slime; fCaveRock = cStone; fFrost = cStone;
        sCrypt = cStone; sCryptDark = cDark;
        sWater = Glow("Black Mere Water", new Color(0.05f, 0.09f, 0.09f), 0.2f);
        dBronze = Mat("Mirror Bronze", new Color(0.72f, 0.52f, 0.26f)); if (dBronze.HasProperty("_Smoothness")) dBronze.SetFloat("_Smoothness", 0.85f);
        dGilt = Glow("Stolen Gilt", new Color(0.80f, 0.60f, 0.22f), 0.25f);
        dSunCore = Glow("Sunlight Core", new Color(1f, 0.96f, 0.85f), 2.2f);
        dSunHalo = SunHaloMat("Sunlight Halo", new Color(1f, 0.82f, 0.48f), 1.2f);
        dSunBowl = Glow("Sun Bowl Bronze", new Color(0.85f, 0.62f, 0.28f), 0.6f);
        cPoints = new List<LuminarUsePoint>();
        cRooms = new List<LuminarDungeonMap.Room>();
        var hallDemons = new List<LuminarClaw>(); var drowned = new List<LuminarClaw>(); var other = new List<LuminarClaw>();

        RCRoom RoomOf(string nm) => plan.rooms.FirstOrDefault(r => r.name == nm);
        bool InRoom(string nm, Vector3 q, float pad = 0.5f) { var r = RoomOf(nm); return r != null && q.x >= r.x0 - pad && q.x <= r.x1 + pad && q.z >= r.z0 - pad && q.z <= r.z1 + pad && Mathf.Abs(q.y - r.y) < 3f; }
        bool Wet(float x, float z) { var r = RoomOf("The Drowned Galleries"); return r != null && x >= r.x0 - 1f && x <= r.x1 + 1f && z >= r.z0 - 1f && z <= r.z1 + 1f; }

        // ---------- the rock: black stone; slime up the walls of the galleries, to the high-water line ----------
        var rockRoot = new GameObject("Rock").transform; rockRoot.SetParent(cata, false);
        var keepCata = cata; cata = rockRoot;
        foreach (var b in plan.boxes)
        {
            var a = b.a; bool wet = Wet((a[0] + a[3]) / 2, (a[2] + a[5]) / 2) && a[1] < 3.5f;
            switch (b.k)
            {
                case "floor": CB("Floor", a[0], a[1], a[2], a[3], a[4], a[5], wet ? silt : cFloor); break;
                case "step": CB("Step", a[0], a[1], a[2], a[3], a[4], a[5], cStone); break;
                case "roof": CB("Vault", a[0], a[1], a[2], a[3], a[4], a[5], cDark); break;
                default: CB("Barrow Wall", a[0], a[1], a[2], a[3], a[4], a[5], cStone); break;
            }
        }
        cata = keepCata;
        foreach (var r in plan.rooms) cRooms.Add(new LuminarDungeonMap.Room { name = r.name, min = new Vector2(r.x0, r.z0), max = new Vector2(r.x1, r.z1), floorY = r.y });
        var rects = new Dictionary<string, (UnityEngine.Rect r, float y)>();
        foreach (var t in plan.things.Where(t => t.t == "clearrect")) rects[t.id] = (UnityEngine.Rect.MinMaxRect(t.x, t.z, t.x1, t.z1), t.y);
        bool InClear(string id, CSThing t) => rects.TryGetValue(id, out var q) && q.r.Contains(new Vector2(t.x, t.z)) && Mathf.Abs(t.y - q.y) < 0.6f;
        Material niche = Matte("Barrow Niche", new Color(0.04f, 0.05f, 0.05f)), shroud = Matte("Shroud", new Color(0.80f, 0.78f, 0.72f)), shroud2 = Matte("Shroud (old)", new Color(0.66f, 0.62f, 0.55f));

        // ---------- the water first (the bell-post needs its tide), and what only comes up at low water ----------
        LuminarTide tide = null; UnityEngine.Rect wetRect = default;
        foreach (var t in plan.things.Where(t => t.t == "water"))
        {
            var (surf, body) = TideWater("The Black Water", t.x, t.z, t.x1, t.z1, t.y);
            tide = new GameObject("The Drowned Galleries (their water)").AddComponent<LuminarTide>(); tide.transform.SetParent(cata, false);
            tide.dungeon = Cata; tide.id = "galleries"; tide.startLow = false; tide.high = t.y; tide.low = t.low; tide.water = surf; tide.body = body; tide.crates = new Transform[0]; tide.speed = 1.0f;
            tide.noBell = new[] { "A post over the black water with an iron bracket at the top. The bell that hung from it is gone.", "“General Samuel had a bell for the water. Rung once, the water went down.”" };
            wetRect = UnityEngine.Rect.MinMaxRect(t.x, t.z, t.x1, t.z1);
        }
        var lowWater = new GameObject("At Low Water (the Drowned Warden and its demons come up off the floor)").transform; lowWater.SetParent(cata, false);
        lowWater.gameObject.AddComponent<LuminarFlagShow>().flag = Cata + ":low:galleries";

        // ---------- the light (the noon sun, the mirror, the empty bracket, the disc) ----------
        var beamGo = new GameObject("The Noon Light (sun, mirror, bracket, disc)"); beamGo.transform.SetParent(cata, false);
        var beam = beamGo.AddComponent<LuminarSunBeam>();
        beam.dungeon = Cata; beam.cleanFlag = "chapel:8"; beam.core = dSunCore; beam.halo = dSunHalo;
        if (plan.beam != null) { beam.rows = plan.beam.rows; beam.ox = plan.beam.ox; beam.zy = plan.beam.zy; }
        var suns = new List<LuminarSunBeam.Sun>(); var mirrors = new List<LuminarSunMirror>(); var discs = new List<LuminarSunDisc>();
        const float BY = 1.74f;

        Transform tombArrive = null, tombBack = null;
        var downPoints = new List<LuminarUsePoint>(); var upPoints = new List<LuminarUsePoint>();
        var pendingGates = new List<CSThing>(); var stormCols = new List<LuminarStorm.Column>();
        LuminarPressurePlate plate = null;
        int ringN = 0, knightN = 0;
        string[] knights = { "Sir Aldo", "Sir Brannoc", "Sir Cedric", "Sir Dunstan", "Sir Edric", "Sir Falk", "Sir Godric", "Sir Hamon", "Sir Ivo", "Sir Jocelyn",
                             "Sir Kenward", "Sir Lambert", "Sir Merrick", "Sir Norbert", "Sir Osmund", "Sir Piers", "Sir Ranulf", "Sir Stigand", "Sir Thurstan", "Sir Waleran" };
        foreach (var t in plan.things)
        {
            Vector3 p = new Vector3(t.x, t.y, t.z);
            switch (t.t)
            {
                case "chest":
                {
                    var what = t.s == "key" ? LuminarChest.Contents.SmallKey : t.s == "map" ? LuminarChest.Contents.Map : t.s == "compass" ? LuminarChest.Contents.Compass
                             : t.s == "bosskey" ? LuminarChest.Contents.BossKey : LuminarChest.Contents.Gold;
                    bool under = tide != null && wetRect.Contains(new Vector2(t.x, t.z)) && t.y < tide.high - 1f;
                    var ch = MakeChest(t.id, what, p, t.yaw, t.n > 0 ? t.n : 20, under);
                    if (what == LuminarChest.Contents.BossKey)
                        ch.lines = new[] { "Heavy, gold, and cold as the barrow. A horn and a cross are cut into its bow.", "It opens the great door at the head of the barrow hall, and the stair to the nave, where the guardian waits." };
                    break;
                }
                case "tablet": Tablet(p, t.yaw, t.title, t.lines); break;
                case "book": Book(p, t.yaw, t.title, t.lines); break;
                case "sarcophagus":
                {
                    Quaternion r = Quaternion.Euler(0, t.yaw, 0);
                    if (InRoom("The Brothers' Rest", p)) { Sarcophagus(p, t.yaw); break; }
                    // a knight of Shadowmere on his bier: an iron effigy in his armour, his sword on his breast, his helm at his head
                    Solid("Knight's Bier", cata, p + Vector3.up * 0.45f, new Vector3(1.2f, 0.9f, 2.5f), r, cStone, cWall);
                    Deco2(cata, "Bier Moulding", p + Vector3.up * 0.86f, new Vector3(1.3f, 0.08f, 2.6f), r, silver);
                    Deco2(cata, "Effigy (mail)", p + Vector3.up * 1.05f + r * new Vector3(0, 0, -0.05f), new Vector3(0.6f, 0.3f, 1.75f), r, knightIron);
                    Deco2(cata, "Effigy (helm)", p + Vector3.up * 1.12f + r * new Vector3(0, 0, -0.98f), new Vector3(0.32f, 0.34f, 0.34f), r, knightIron);
                    Deco2(cata, "Effigy (surcoat)", p + Vector3.up * 1.21f + r * new Vector3(0, 0, 0.0f), new Vector3(0.5f, 0.02f, 0.9f), r, green);
                    Deco2(cata, "Effigy (sword)", p + Vector3.up * 1.25f + r * new Vector3(0, 0, 0.1f), new Vector3(0.07f, 0.04f, 1.3f), r, silver);
                    Deco2(cata, "Effigy (crossguard)", p + Vector3.up * 1.26f + r * new Vector3(0, 0, -0.4f), new Vector3(0.36f, 0.04f, 0.06f), r, silver);
                    Deco2(cata, "Effigy (shield, at his feet)", p + Vector3.up * 1.1f + r * new Vector3(0, 0, 1.05f), new Vector3(0.5f, 0.4f, 0.06f), r * Quaternion.Euler(-60, 0, 0), green);
                    string kn = knights[knightN % knights.Length]; knightN++;
                    if (InRoom("The Barrow Hall", p))
                        Tablet(p + r * new Vector3(0, 0, 1.45f), t.yaw, kn, "“" + kn.ToUpper() + ", KNIGHT OF SHADOWMERE, WHO KEPT THE MARSH ROAD.”",
                            knightN % 3 == 0 ? "Under it, smaller: “Fell at the ford.”" : knightN % 3 == 1 ? "Under it, smaller: “He kept the watch.”" : "Under it, smaller: “Watchman, what of the night?”");
                    break;
                }
                case "pillar":
                    if (Wet(p.x, p.z)) { Column(cata, "Drowned Pier", p, 1.1f, t.h, cStone); Deco2(cata, "Slime to the High-water Line", p + Vector3.up * 1.6f, new Vector3(1.16f, 3.2f, 1.16f), Quaternion.identity, slime); break; }
                    RomanColumn(cata, p, Mathf.Min(t.h, 10f), 0.9f, cStone, silver);
                    break;
                case "loculi":   // niches: in the sepulchre the knights' squires, shrouded; in the brothers' rest the brothers, their names in bone
                {
                    Quaternion r = Quaternion.Euler(0, t.yaw, 0);
                    int tiers = Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(t.h, 5.5f) - 0.4f) / 1.05f), 1, 4);
                    for (int k = 0; k < tiers; k++)
                    {
                        float y = 0.45f + k * 1.05f;
                        var hole = Solid("Niche", cata, p + Vector3.up * (y + 0.32f) + r * new Vector3(0, 0, 0.03f), new Vector3(1.15f, 0.62f, 0.06f), r, niche); Object.DestroyImmediate(hole.GetComponent<Collider>());
                        var arch = Solid("Niche Arch", cata, p + Vector3.up * (y + 0.68f) + r * new Vector3(0, 0, 0.06f), new Vector3(1.3f, 0.12f, 0.1f), r, cStone); Object.DestroyImmediate(arch.GetComponent<Collider>());
                        if ((t.n + k) % 4 == 3) continue;
                        var body = Solid("The Dead (wrapped)", cata, p + Vector3.up * (y + 0.17f) + r * new Vector3(0, 0, 0.1f), new Vector3(1.0f, 0.24f, 0.12f), r, (t.n + k) % 3 == 0 ? shroud2 : shroud); Object.DestroyImmediate(body.GetComponent<Collider>());
                        var pl = Solid("Name Plaque", cata, p + Vector3.up * (y - 0.04f) + r * new Vector3(0, 0, 0.12f), new Vector3(0.5f, 0.1f, 0.02f), r, cBone); Object.DestroyImmediate(pl.GetComponent<Collider>());
                    }
                    break;
                }
                case "zone": case "clearrect": case "welltop": break;
                case "ladder": SeaLadder(p, t.yaw, t.h); break;
                case "demon":
                {
                    int hp = t.s == "b" ? 86 : t.s == "s" ? 50 : t.s == "c" ? 60 : 54;
                    string nm = t.s == "b" ? "Brute" : t.s == "s" ? "Spitter" : t.s == "c" ? "Clawer" : "Pouncer";
                    bool inHall = InClear("hall", t), wet = InClear("galleries", t);
                    var c = Fiend(p, hp + 14, 14, (wet ? "Drowned " : "Barrow ") + nm, inHall ? hallDemons : wet ? drowned : other);
                    if (wet) c.transform.SetParent(lowWater, true);
                    break;
                }
                case "warden":
                {
                    var w = MakeClaw(p, 300, 14, "The Drowned Warden");
                    w.transform.SetParent(lowWater, true); w.transform.localScale = Vector3.one * 1.8f;
                    drowned.Add(w);
                    break;
                }
                case "ropering":   // an iron pulley over a high place: Lydia's rope lifts you
                {
                    ringN++;
                    bool ledge = InRoom("The High Ledge", p + Vector3.up * t.h, 1.5f) || Wet(p.x, p.z);
                    Quaternion r = Quaternion.Euler(0, t.yaw, 0);
                    Vector3 lip = p + Vector3.up * t.h;
                    var arm = Solid("Pulley Bracket", cata, lip + Vector3.up * 0.9f + r * new Vector3(0, 0, -0.1f), new Vector3(0.1f, 0.1f, 0.8f), r, cIron); Object.DestroyImmediate(arm.GetComponent<Collider>());
                    var wheel = Solid("Pulley Wheel", cata, lip + Vector3.up * 0.75f + r * new Vector3(0, 0, -0.45f), new Vector3(0.06f, 0.38f, 0.38f), r, cIron); Object.DestroyImmediate(wheel.GetComponent<Collider>());
                    var lift = new GameObject("Lydia's Rope over the Pulley " + ringN).transform; lift.SetParent(cata, false);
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
                    ToolGate("pulley" + ringN, "rope", ledge ? "An iron pulley over the high ledge" : "An iron pulley over the banner-loft", p + r * Vector3.back * 1.1f, new GameObject[0], new[] { lift.gameObject },
                        ledge ? new[] { "High over the far pier, a ledge the water has never reached, and an iron pulley on its lip. The rock under it is slick with slime; nothing could climb it.", "(A rope cast over the pulley would lift you.)" }
                              : new[] { "High in the corner of the hall, the banner-loft, where the banners of the fallen hung, one for every knight. An iron pulley hangs over its lip. The black stone under it is polished smooth.", "(A rope cast over the pulley would lift you.)" },
                        new[] { "You cast Lydia's rope over the pulley. It runs true, and hangs waiting." });
                    break;
                }
                case "door": case "greatdoor":
                {
                    bool great = t.t == "greatdoor"; float dh = Mathf.Min(t.h, 4.2f);
                    MakeKeyDoor(great ? "great" : t.id, great, p, t.ax, t.w, dh, Vector3.forward * 1.4f);   // both from the north: the hall, and the sunken grave
                    if (t.h > dh + 0.1f) CB("Lintel", t.x - (t.ax ? t.w / 2 : 0.75f), t.y + dh, t.z - (t.ax ? 0.75f : t.w / 2), t.x + (t.ax ? t.w / 2 : 0.75f), t.y + t.h + 0.1f, t.z + (t.ax ? 0.75f : t.w / 2), cStone);
                    break;
                }
                case "gate": pendingGates.Add(t); break;
                case "root":
                {
                    var holder = new GameObject("Roots (" + t.id + ")").transform; holder.SetParent(cata, false); holder.position = p;
                    var parts = RootTangle(holder, p, t.ax, t.w, t.h, t.id.GetHashCode());
                    ToolGate("roots-" + t.id, "lantern", "A tangle of roots", p + Vector3.right * 1.6f, parts.ToArray(), null,
                        new[] { "Roots, black and wet, come down through the roof of the barrow from the marsh above and knot across the way. Beyond them, no light at all.", "A flame would take them, if a flame would burn down here." },
                        new[] { "You hold Deborah's lantern to them. The roots hiss, and catch, and fall away in ash. The dark beyond does not go back an inch." });
                    break;
                }
                case "cracked":   // the horses' ossuary, bricked up when the roof came down
                {
                    float wh = Mathf.Min(t.h, 4.5f);
                    var wall = Solid("Bricked-up Niche", cata, p + Vector3.up * wh / 2, t.ax ? new Vector3(t.w, wh, 0.9f) : new Vector3(0.9f, wh, t.w), Quaternion.identity, Matte("Barrow Bricks", new Color(0.30f, 0.26f, 0.24f)), cWall);
                    wall.isStatic = false;
                    ToolGate("ossuary", "hammer", "A bricked-up niche", p + Vector3.back * 1.4f, new[] { wall }, null,
                        new[] { "Bricks laid across a wide niche in a hurry and mortared badly, the mortar cracked right through. A horse's head is cut in the stone over it.", "(A smith's hammer would bring it down.)" },
                        new[] { "You swing Miriam's hammer and the bricks come away. Behind them, the horses' ossuary: and lying across its floor, the stone that marked it." });
                    break;
                }
                case "plate":
                {
                    var plateGo = new GameObject("The Plate (it wants a weight)"); plateGo.transform.SetParent(cata, false); plateGo.transform.position = p;
                    var look = Solid("Plate Stone", plateGo.transform, p + Vector3.up * 0.04f, new Vector3(1.4f, 0.08f, 1.4f), Quaternion.identity, slate);
                    look.isStatic = false; Object.DestroyImmediate(look.GetComponent<Collider>());
                    foreach (var (dx, dz, sx, sz) in new[] { (0f, 0.76f, 1.6f, 0.12f), (0f, -0.76f, 1.6f, 0.12f), (0.76f, 0f, 0.12f, 1.6f), (-0.76f, 0f, 0.12f, 1.6f) })
                    { var rim = Solid("Plate Rim", plateGo.transform, p + new Vector3(dx, 0.02f, dz), new Vector3(sx, 0.04f, sz), Quaternion.identity, silver); Object.DestroyImmediate(rim.GetComponent<Collider>()); }
                    plate = plateGo.AddComponent<LuminarPressurePlate>(); plate.requireHeavy = true; plate.latch = true; plate.plateVisual = look.transform;
                    var go = new GameObject("Plate (read)"); go.transform.SetParent(plateGo.transform, false); go.transform.position = p + Vector3.back * 1.2f;
                    var sp = go.AddComponent<LuminarUsePoint>(); sp.action = LuminarUsePoint.ActionKind.Talk; sp.verb = "Look at"; sp.label = "a stone plate in the floor"; sp.reach = 1.8f;
                    sp.lines = new[] { "A plate of slate let into the floor, a silver rim round it, a horse's head cut on it.", "You stand on it. It does not move. It wants the marker-stone of the horses' ossuary, the tablet says." };
                    cPoints.Add(sp);
                    break;
                }
                case "block": MakeCarryable(cata, p, "the horses' marker-stone (heavy)", true, cStone, cPoints); break;
                case "ash":   // a drift of earth and ash, where the roof came in over a side-grave
                {
                    var drift = new GameObject("Drift of Earth and Ash").transform; drift.SetParent(cata, false); drift.position = p;
                    float h = Mathf.Min(t.h, 5f);
                    Material ash = Matte("Barrow Earth", new Color(0.28f, 0.26f, 0.23f)), ashDark = Matte("Barrow Earth (dark)", new Color(0.18f, 0.17f, 0.15f));
                    var block = Solid("Earth (blocks)", drift, p + Vector3.up * h / 2, new Vector3(1.5f, h, 1.5f), Quaternion.identity, ash, cWall); block.isStatic = false;
                    for (int k = 0; k < 4; k++) { var lump = Solid("Earth Heap", drift, p + new Vector3(((k * 37) % 5 - 2) * 0.25f, 0.3f + k * 0.2f, ((k * 53) % 5 - 2) * 0.3f), new Vector3(1.3f - k * 0.15f, 0.7f, 1.2f), Quaternion.Euler(k * 7, k * 41, 0), k % 2 == 0 ? ash : ashDark); Object.DestroyImmediate(lump.GetComponent<Collider>()); lump.isStatic = false; }
                    ToolGate("ash-" + t.gx + "-" + t.gy, "horn", "A drift of earth and ash", p + Vector3.left * 1.3f, new[] { drift.gameObject }, null,
                        new[] { "Earth and old ash, fallen in from the roof and packed to it, fine and dry as flour. It comes away in your hands and slides straight back.", "(Only a good wind would clear it.)" },
                        new[] { "You blow Gideon's horn. The breath goes out of it like a wind through a door: the earth and ash lift, and swirl, and are gone into the dark. Behind them, a little side-grave." });
                    break;
                }
                case "ring":
                {
                    Column(cata, "Ring Post", p + Quaternion.Euler(0, t.yaw, 0) * new Vector3(0.9f, 0, -0.3f), 0.2f, 2.3f, cWood);
                    var ring = Solid("Iron Ring", cata, p + Quaternion.Euler(0, t.yaw, 0) * new Vector3(0.9f, 2.1f, -0.3f), new Vector3(0.05f, 0.34f, 0.34f), Quaternion.Euler(0, t.yaw, 0), cIron); Object.DestroyImmediate(ring.GetComponent<Collider>());
                    CrookMark(p, t.yaw);
                    break;
                }
                case "pit":   // the floor gone over a knight's grave: far down, his bones, and his sword where it lay
                {
                    Vector3 mid = new Vector3((t.x + t.x1) / 2, t.y, (t.z + t.z1) / 2);
                    var bed = Solid("Black Water at the Bottom", cata, mid + Vector3.up * 0.03f, new Vector3(t.x1 - t.x - 0.2f, 0.04f, t.z1 - t.z - 0.2f), Quaternion.identity, sWater); Object.DestroyImmediate(bed.GetComponent<Collider>());
                    Sarcophagus(mid + new Vector3(4f, 0, 0), 90f, open: true);
                    Deco2(cata, "His Sword, where it lay", mid + new Vector3(2.2f, 0.06f, 0.3f), new Vector3(1.1f, 0.04f, 0.08f), Quaternion.Euler(0, 20, 0), silver);
                    var l = new GameObject("Glimmer in the Grave").AddComponent<Light>(); l.transform.SetParent(cata, false); l.transform.position = mid + Vector3.up * 1.5f;
                    l.type = LightType.Point; l.range = 9f; l.intensity = 0.6f; l.color = new Color(0.55f, 0.75f, 0.72f); l.shadows = LightShadows.None;
                    break;
                }
                case "bell": if (tide != null) BellPost(p, tide); break;
                case "storm":   // a storm-column, carried here from Stormgate for the brothers' way, and turned by the dark
                {
                    Quaternion r = Quaternion.Euler(0, t.yaw, 0); Vector3 dir = r * Vector3.forward;
                    Column(cata, "Storm-column", p, 1.0f, 2.4f, slate);
                    Column(cata, "Copper Crown", p + Vector3.up * 2.4f, 1.1f, 0.25f, copper);
                    for (int k = 0; k < 4; k++) Deco2(cata, "Crown Prong", p + Vector3.up * 2.85f + Quaternion.Euler(0, k * 90 + 45, 0) * Vector3.forward * 0.45f, new Vector3(0.08f, 0.7f, 0.08f), Quaternion.identity, copper);
                    var glow = Deco2(cata, "Storm-light", p + Vector3.up * 3.0f, new Vector3(0.7f, 0.5f, 0.7f), Quaternion.identity, stormGlow);
                    float len = t.n * 1.5f;
                    var bolt = new GameObject("The Bolt").transform; bolt.SetParent(cata, false);
                    bolt.SetPositionAndRotation(p + Vector3.up * 1.85f + dir * (0.75f + len / 2), r); bolt.localScale = new Vector3(0.15f, 0.15f, len);
                    var bm = Solid("Bolt", bolt, bolt.position, Vector3.one, r, boltM); Object.DestroyImmediate(bm.GetComponent<Collider>()); bm.transform.localScale = Vector3.one; bm.isStatic = false;
                    bm.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                    var l = new GameObject("Storm Light").AddComponent<Light>(); l.transform.SetParent(cata, false); l.transform.position = p + Vector3.up * 2f + dir * len / 2;
                    l.type = LightType.Point; l.range = 8f; l.intensity = 1f; l.color = new Color(0.6f, 0.8f, 1f); l.shadows = LightShadows.None;
                    stormCols.Add(new LuminarStorm.Column { from = p, dir = dir, length = len, bolt = bolt, glow = glow.transform, light = l });
                    var go = new GameObject("Storm-column (read)"); go.transform.SetParent(cata, false); go.transform.position = p + dir * 1.0f + Vector3.forward * 1.2f;
                    var sp = go.AddComponent<LuminarUsePoint>(); sp.action = LuminarUsePoint.ActionKind.Talk; sp.verb = "Look at"; sp.label = "a storm-column across the brothers' way"; sp.reach = 2.2f;
                    sp.lines = new[] { "A storm-column out of Stormgate, a gift of the old king to the knights, set here to keep the brothers' way. The dark has turned it: its lightning goes straight across the road.", "Nothing crosses its bolt, not without a shield made for it." };
                    cPoints.Add(sp);
                    break;
                }
                case "sun":
                {
                    int dir = t.s == "e" ? 1 : t.s == "s" ? 2 : t.s == "w" ? 3 : 0;
                    suns.Add(new LuminarSunBeam.Sun { gx = t.gx, gy = t.gy, dir = dir, y = t.y + BY });
                    Column(cata, "Sun Bowl Stand", p, 0.7f, 1.3f, cStone);
                    var bowl = Solid("Sun Bowl", cata, p + Vector3.up * 1.5f, new Vector3(1.0f, 0.35f, 1.0f), Quaternion.Euler(0, 45, 0), dSunBowl); Object.DestroyImmediate(bowl.GetComponent<Collider>());
                    var shaft = Solid("Shaft of Noon Light", cata, p + Vector3.up * (1.7f + (t.h - 1.7f) / 2), new Vector3(1.1f, t.h - 1.7f, 1.1f), Quaternion.identity, dSunHalo); Object.DestroyImmediate(shaft.GetComponent<Collider>());
                    shaft.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                    var l = new GameObject("Noon Light").AddComponent<Light>(); l.transform.SetParent(cata, false); l.transform.position = p + Vector3.up * 2.4f;
                    l.type = LightType.Point; l.range = 11f; l.intensity = 2.2f; l.color = new Color(1f, 0.86f, 0.6f); l.shadows = LightShadows.None;
                    var go = new GameObject("Sun Bowl (read)"); go.transform.SetParent(cata, false); go.transform.position = p + Vector3.back * 1.2f;
                    var sp = go.AddComponent<LuminarUsePoint>(); sp.action = LuminarUsePoint.ActionKind.Talk; sp.verb = "Look at"; sp.label = "the bronze bowl"; sp.reach = 2f;
                    sp.lines = new[] { "A bronze bowl under a shaft cut up through the rock and the mere to the open sky, lined with lead where it passes the water. Noon comes down it, and the bowl throws it level along the floor.", "It throws it straight into the fallen pier." };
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
                    var face = Solid("Sun-disc (gilt)", holder, p + Vector3.up * BY, new Vector3(1.0f, 1.0f, 0.12f), Quaternion.Euler(0, 90, 0), Glow("Sun-disc Face", new Color(0.55f, 0.38f, 0.12f), 0.3f)); face.isStatic = false;
                    for (int k = 0; k < 8; k++) { var ray = Solid("Disc Ray", holder, p + Vector3.up * BY + Quaternion.Euler(k * 45, 0, 0) * Vector3.up * 0.62f + Vector3.right * 0.02f, new Vector3(0.08f, 0.28f, 0.1f), Quaternion.Euler(k * 45, 0, 0), dGilt); Object.DestroyImmediate(ray.GetComponent<Collider>()); }
                    var gl = new GameObject("Disc Glow").AddComponent<Light>(); gl.transform.SetParent(holder, false); gl.transform.position = p + Vector3.up * BY + Vector3.left * 0.6f;
                    gl.type = LightType.Point; gl.range = 7f; gl.intensity = 0f; gl.color = new Color(1f, 0.8f, 0.4f); gl.shadows = LightShadows.None;
                    var d = holder.gameObject.AddComponent<LuminarSunDisc>(); d.gx = t.gx; d.gy = t.gy; d.face = face.GetComponent<Renderer>(); d.glow = gl;
                    discs.Add(d);
                    var go = new GameObject("Sun-disc (read)"); go.transform.SetParent(holder, false); go.transform.position = p + Vector3.left * 1.2f;
                    var sp = go.AddComponent<LuminarUsePoint>(); sp.action = LuminarUsePoint.ActionKind.Talk; sp.verb = "Look at"; sp.label = "the sun-disc"; sp.reach = 1.8f;
                    sp.lines = new[] { "A disc of gilt bronze on a post, a sun with eight rays, facing back down the chamber. It is cold, and dull.", "(The light on it would warm it.)" };
                    cPoints.Add(sp);
                    break;
                }
                case "exit":
                {
                    var go = new GameObject("Up the Barrow Stair"); go.transform.SetParent(cata, false); go.transform.position = p;
                    var ep = go.AddComponent<LuminarUsePoint>(); ep.action = LuminarUsePoint.ActionKind.Enter; ep.label = "the barrow stair (up onto the knights' isle)"; ep.scene = "LuminarWorld"; ep.arriveAt = "The Knights' Tomb (outside)"; ep.reach = 2f;
                    cPoints.Add(ep);
                    var foot = new GameObject("Barrow Stair Foot"); foot.transform.SetParent(cata, false); foot.transform.SetPositionAndRotation(new Vector3(t.arrive[0], t.arrive[1] + 0.05f, t.arrive[2]), Quaternion.Euler(0, t.yaw, 0));
                    for (int k = 0; k < 5; k++) CB("Barrow Step", t.x - 0.75f, t.y + k * 0.35f, t.z - 0.75f + k * 0.3f, t.x + 0.75f, t.y + (k + 1) * 0.35f, t.z - 0.75f + (k + 1) * 0.3f, cStone);
                    var day = new GameObject("Grey Daylight down the Barrow Stair").AddComponent<Light>(); day.transform.SetParent(cata, false); day.transform.position = p + Vector3.up * 3f;
                    day.type = LightType.Point; day.range = 10f; day.intensity = 0.9f; day.color = new Color(0.78f, 0.84f, 0.86f); day.shadows = LightShadows.None;
                    break;
                }
                case "nave":
                {
                    var go = new GameObject("Up to the Nave"); go.transform.SetParent(cata, false); go.transform.position = p;
                    var np = go.AddComponent<LuminarUsePoint>(); np.action = LuminarUsePoint.ActionKind.Enter; np.label = "the stair to the nave"; np.scene = ShadowNaveScene; np.arriveAt = "Barrow Stair Head"; np.reach = 2f;
                    np.lines = new[] { "The stair goes up and up, out from under the mere and into the dry rise, toward the chapel. It is very quiet. You can hear your own breathing, and it sounds like someone else's." };
                    cPoints.Add(np);
                    var foot = new GameObject("Nave Stair Foot"); foot.transform.SetParent(cata, false); foot.transform.SetPositionAndRotation(new Vector3(t.arrive[0], t.arrive[1] + 0.05f, t.arrive[2]), Quaternion.Euler(0, t.yaw, 0));
                    break;
                }
                case "down": case "up":
                {
                    var go = new GameObject(t.t == "down" ? "Down to the Tomb" : "Up to the Light-shaft"); go.transform.SetParent(cata, false); go.transform.position = p;
                    var sp = go.AddComponent<LuminarUsePoint>(); sp.action = LuminarUsePoint.ActionKind.Enter; sp.reach = 2f;
                    sp.label = t.t == "down" ? "the stair down to the tomb" : "the stair up to the light-shaft";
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
                case "tomb": BuildSamuelTomb(p, hornM, oilGold); break;
            }
        }
        foreach (var sp in downPoints) sp.warpTo = tombArrive;
        foreach (var sp in upPoints) sp.warpTo = tombBack;
        beam.suns = suns.ToArray(); beam.mirrors = mirrors.ToArray(); beam.idols = new LuminarSunIdol[0]; beam.discs = discs.ToArray();
        var storm = new GameObject("The Storm-column (LuminarStorm)").AddComponent<LuminarStorm>(); storm.transform.SetParent(cata, false);
        storm.dungeon = Cata; storm.cleanFlag = "chapel:8"; storm.columns = stormCols.ToArray(); storm.rods = new LuminarStormRod[0]; storm.wallMask = 1 << cWall;
        storm.shieldTip = "The lightning breaks on Ruth's shield. Walk on through it.";
        { var rf = new GameObject("The Bolt sent on").transform; rf.SetParent(cata, false); var rb = Solid("Bolt", rf, Vector3.zero, Vector3.one, Quaternion.identity, boltM); Object.DestroyImmediate(rb.GetComponent<Collider>()); rb.isStatic = false; storm.reflected = rf; rf.gameObject.SetActive(false); }

        // ---------- the lamps: few, and cold; the knights' hall a little warmer ----------
        foreach (var r in plan.rooms.Where(r => r.lvl == 0))
        {
            float w = r.x1 - r.x0, d = r.z1 - r.z0; if (w * d < 30f) continue;
            bool unlit = r.name == "The Dark Sepulchre", wet = r.name == "The Drowned Galleries";
            var l = new GameObject("Lamplight (" + r.name + ")").AddComponent<Light>(); l.transform.SetParent(cata, false); l.transform.position = new Vector3((r.x0 + r.x1) / 2, r.y + (wet ? 6f : 4f), (r.z0 + r.z1) / 2);
            l.type = LightType.Point; l.range = Mathf.Clamp(Mathf.Max(w, d) * 0.8f, 8f, 34f); l.intensity = unlit ? 0f : wet ? 0.45f : 0.7f;
            l.color = wet ? new Color(0.55f, 0.72f, 0.74f) : new Color(0.92f, 0.86f, 0.72f); l.shadows = LightShadows.None;
        }
        // the barrow hall: a lantern on every pier (Shadowmere's lanterns, that never go out), and the banners of the fallen in the loft
        var hall = RoomOf("The Barrow Hall");
        if (hall != null)
        {
            for (float z = hall.z0 + 3f; z < hall.z1 - 2f; z += 7.5f)
                foreach (int s2 in new[] { -1, 1 })
                {
                    float x = s2 < 0 ? hall.x0 + 0.3f : hall.x1 - 0.3f;
                    var br = Solid("Lantern Bracket", cata, new Vector3(x - s2 * 0.25f, hall.y + 3.2f, z), new Vector3(0.5f, 0.06f, 0.06f), Quaternion.identity, cIron); Object.DestroyImmediate(br.GetComponent<Collider>());
                    var f = Flame(cata, Vector3.zero, 0.12f, 7f); f.transform.position = new Vector3(x - s2 * 0.5f, hall.y + 2.95f, z);
                    Deco2(cata, "Banner of a Fallen Knight", new Vector3(x, hall.y + 6.5f, z + 3.75f), new Vector3(0.05f, 3.4f, 1.1f), Quaternion.identity, green);
                    Deco2(cata, "Banner Device (a silver lamp)", new Vector3(x - s2 * 0.04f, hall.y + 7.0f, z + 3.75f), new Vector3(0.03f, 0.7f, 0.5f), Quaternion.identity, silver);
                }
        }
        var loft = RoomOf("The Banner-loft");
        if (loft != null)
            for (int k = 0; k < 4; k++) Deco2(cata, "Furled Banner (taken down)", new Vector3(loft.x0 + 1f + k * 1.2f, loft.y + 0.25f, loft.z1 - 1.2f), new Vector3(0.25f, 0.25f, 2.2f), Quaternion.Euler(0, 0, 0), green);

        // ---------- the errands (the browser's side quests for Shadowmere) ----------
        Vector3 Gd(float gx, float gy, float h) => plan.beam == null ? Vector3.zero : new Vector3((gx + plan.beam.ox) * 1.5f, plan.beam.oy + h * 1.5f, (plan.beam.zy - gy) * 1.5f);
        // Old Mordecai's: his captain, Sir Gareth, in the sunken barrow, a helm carved at the head of his tomb, his own on the lid
        {
            Vector3 at = Gd(50f, 21.5f, 1.5f);
            Sarcophagus(at, 0f);
            var carved = Solid("Helm (carved at its head)", cata, at + new Vector3(0, 0.6f, -1.3f), new Vector3(0.5f, 0.5f, 0.06f), Quaternion.identity, cStone); Object.DestroyImmediate(carved.GetComponent<Collider>());
            var helm = new GameObject("Sir Gareth's Helm").transform; helm.SetParent(cata, false);
            Deco2(helm, "Helm (dented, polished)", at + new Vector3(0, 1.08f, -0.5f), new Vector3(0.34f, 0.38f, 0.36f), Quaternion.Euler(0, 12, 0), knightIron);
            Deco2(helm, "Helm Visor-slit", at + new Vector3(0, 1.14f, -0.68f), new Vector3(0.26f, 0.04f, 0.03f), Quaternion.Euler(0, 12, 0), cDark);
            var go = new GameObject("Errand: Sir Gareth's tomb"); go.transform.SetParent(cata, false); go.transform.position = at + new Vector3(0, 0, 1.6f);
            var ep = go.AddComponent<LuminarUsePoint>(); ep.action = LuminarUsePoint.ActionKind.Errand; ep.errand = "q8a"; ep.verb = "Kneel at"; ep.label = "the knight's tomb with a helm carved at its head"; ep.reach = 1.9f;
            cPoints.Add(ep);
            var spot = go.AddComponent<LuminarErrandSpot>(); spot.errand = "q8a"; spot.hideWhenFound = new[] { helm.gameObject };
        }
        // Hannah's: her boy Tobiah, cold on the far shore of the drowned galleries
        {
            Vector3 at = Gd(52.5f, 66f, 2.5f);
            GameObject boy = Npc("Tobiah", at, null, 0.72f, "child");
            boy.transform.SetParent(cata, true); boy.transform.rotation = Quaternion.Euler(0, 60f, 0);
            boy.GetComponent<LuminarRig>().pose = LuminarRig.Pose.SitGround;
            var go = new GameObject("Errand: Tobiah"); go.transform.SetParent(boy.transform, false);
            var mp = go.AddComponent<LuminarUsePoint>(); mp.action = LuminarUsePoint.ActionKind.Errand; mp.errand = "q8b"; mp.verb = "Talk to"; mp.label = "a boy hugging his knees on the far shore"; mp.reach = 2.2f;
            mp.lines = new[] {
                "(A boy sits on the far shore with his knees hugged up to his chin, soaked to the skin and shaking.)",
                "“I wanted to see the drowned knights. In the stories they stand guard under the water with their swords drawn and their eyes open.”",
                "“There's nothing down there but cold, and the things in the water. They're not grand at all. They're just dark.”",
                "(You get him across the water and onto the stair, and he goes up it at a run toward the light.)" };
            cPoints.Add(mp);
            var mspot = new GameObject("Tobiah (errand)").AddComponent<LuminarErrandSpot>(); mspot.transform.SetParent(cata, false); mspot.errand = "q8b"; mspot.hideWhenFound = new[] { boy };
        }
        // Brother Ansel's: the knights' roll of honour, in its oiled case on the high ledge
        {
            Vector3 at = Gd(92f, 51f, 4.5f);
            var roll = new GameObject("The Knights' Roll").transform; roll.SetParent(cata, false);
            Deco2(roll, "Little Stone Table", at + new Vector3(0, 0.45f, 0), new Vector3(1.0f, 0.9f, 0.6f), Quaternion.identity, cStone);
            Deco2(roll, "The Roll (oiled case)", at + new Vector3(0, 0.98f, 0), new Vector3(0.8f, 0.14f, 0.14f), Quaternion.identity, Matte("Oiled Leather", new Color(0.34f, 0.22f, 0.14f)));
            var go = new GameObject("Errand: the knights' roll"); go.transform.SetParent(cata, false); go.transform.position = at + new Vector3(-1.0f, 0, 0);
            var bp = go.AddComponent<LuminarUsePoint>(); bp.action = LuminarUsePoint.ActionKind.Errand; bp.errand = "q8c"; bp.verb = "Take"; bp.label = "a long leather case on a stone table"; bp.reach = 1.8f;
            cPoints.Add(bp);
            var bspot = go.AddComponent<LuminarErrandSpot>(); bspot.errand = "q8c"; bspot.hideWhenFound = new[] { roll.gameObject };
        }

        // ---------- the demons, the warden, and the gates ----------
        var hallClear = new GameObject("Barrow Hall Demons (clear)").AddComponent<LuminarRoomClear>(); hallClear.transform.SetParent(cata, false);
        hallClear.dungeon = Cata; hallClear.id = "hall"; hallClear.claws = hallDemons.ToArray();
        hallClear.message = "The barrow hall falls quiet. The bars over the alcove in the east wall grind up.";
        // the galleries' clear only counts while they are up off the floor (it lives with them, under the low water)
        var wetClear = new GameObject("Drowned Galleries (clear)").AddComponent<LuminarRoomClear>(); wetClear.transform.SetParent(lowWater, false);
        wetClear.dungeon = Cata; wetClear.id = "galleries"; wetClear.claws = drowned.ToArray();
        wetClear.message = "The Drowned Warden falls, black water running out of it. In the south wall a gate grinds up on the chamber of the light-shaft.";
        foreach (var t in pendingGates)
        {
            Vector3 p = new Vector3(t.x, t.y, t.z); float gh = Mathf.Min(t.h, 4.2f);
            var root = new GameObject("Iron Gate " + t.id).transform; root.SetParent(cata, false); root.position = p;
            for (float o = -t.w / 2 + 0.13f; o < t.w / 2; o += 0.26f)
            { var bar = Solid("Bar", root, p + (t.ax ? new Vector3(o, gh / 2, 0) : new Vector3(0, gh / 2, o)), new Vector3(0.08f, gh, 0.08f), Quaternion.identity, cIron); bar.isStatic = false; Object.DestroyImmediate(bar.GetComponent<Collider>()); }
            var block = Solid("Gate (blocks)", root, p + Vector3.up * gh / 2, t.ax ? new Vector3(t.w, gh, 0.14f) : new Vector3(0.14f, gh, t.w), Quaternion.identity, cStone, cWall);
            block.isStatic = false; block.GetComponent<Renderer>().enabled = false;
            if (t.h > gh + 0.1f) CB("Gate Lintel", t.x - (t.ax ? t.w / 2 : 0.75f), t.y + gh + 0.3f, t.z - (t.ax ? 0.75f : t.w / 2), t.x + (t.ax ? t.w / 2 : 0.75f), t.y + t.h + 0.1f, t.z + (t.ax ? 0.75f : t.w / 2), cStone);
            if (t.id == "4")   // the knights' seal on the vault: it wants anointing, not a key
            {
                var seal = new GameObject("The Knights' Seal").transform; seal.SetParent(root, false);
                Deco2(seal, "Seal Stone", p + new Vector3(0.14f, gh + 0.3f, 0), new Vector3(0.1f, 1.3f, 1.3f), Quaternion.identity, cStone);
                Deco2(seal, "Seal: the Sword", p + new Vector3(0.22f, gh + 0.0f, 0), new Vector3(0.04f, 0.9f, 0.1f), Quaternion.identity, silver);
                Deco2(seal, "Seal: the Crossguard", p + new Vector3(0.22f, gh + 0.2f, 0), new Vector3(0.04f, 0.08f, 0.4f), Quaternion.identity, silver);
                Deco2(seal, "Seal: the Crown over it", p + new Vector3(0.22f, gh + 0.55f, 0), new Vector3(0.04f, 0.16f, 0.36f), Quaternion.identity, oilGold);
                ToolGate("seal", "oil", "The knights' seal", p + Vector3.right * 1.4f, new[] { root.gameObject }, null,
                    new[] { "A seal cut into the stone over the vault gate: a sword, and a crown over it. The stone round it is dark, as if it had been oiled once and the oil gone into it.", "It has no keyhole. It does not want a key. It wants anointing." },
                    new[] { "You touch the oil to the seal, the knights' seal, a sword and a crown. It drinks it, and goes dark, and the vault gate grinds up into the roof.", "“Thou anointest my head with oil; my cup runneth over.” (Psalm 23:5)" });
                continue;
            }
            MonoBehaviour[] sw = t.id == "1" ? new MonoBehaviour[] { plate } : t.id == "2" ? new MonoBehaviour[] { hallClear } : t.id == "5" ? new MonoBehaviour[] { wetClear }
                               : new MonoBehaviour[] { discs.Count > 0 ? discs[0] : null };
            string msg = t.id == "1" ? "The marker-stone settles on the plate, and under the floor a chain runs, and the bars over the little alcove in the south wall grind up."
                       : t.id == "6" ? "The light strikes the sun-disc full on, and the gate over the stair going down grinds up. To the tomb." : "";
            var lk = new GameObject("Iron Gate " + t.id + " (lock)").AddComponent<LuminarLock>(); lk.transform.SetParent(cata, false);
            lk.slide = root; lk.slideBy = new Vector3(0, gh + 0.2f, 0); lk.switches = sw; lk.message = msg;
        }

        // ---------- the dark sepulchre ----------
        var dark = new GameObject("The Dark Sepulchre (no torch burns)").AddComponent<LuminarDarkZone>(); dark.transform.SetParent(cata, false);
        dark.boxes = plan.things.Where(t => t.t == "dark").Select(t => { var b = new Bounds(); b.SetMinMax(new Vector3(t.x, t.y, t.z), new Vector3(t.x1, t.y1, t.z1)); return b; }).ToArray();
        dark.gutter = "The torch gutters and goes out. The dark in the sepulchre is the kind that drinks a flame.";

        // ===== the knight, the save, the map =====
        var start = plan.things.First(t => t.t == "exit");
        LuminarKnight knight = MakeKnight(new Vector3(start.arrive[0], start.arrive[1] + 0.05f, start.arrive[2]));
        var allClaws = new List<LuminarClaw>(hallDemons); allClaws.AddRange(drowned); allClaws.AddRange(other);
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
        map.dungeon = Cata; map.title = "The Barrow of the Fallen Knights"; map.rooms = cRooms.ToArray();
        map.intro = new[] {
            "Cold stone, black and polished, and somewhere water dripping. The knights of Shadowmere are buried here, rank on rank of them, laid out in their armour.",
            "The chapel overhead is bound by the dark. The way to it is down, through the barrow, and under the mere.",
            "Everything you have been given will be wanted here, knight. Doors stay open once opened; halls stay cleared. Look for keys, and the map." };
        BuildHud(knight, interactor, null, mockupLayout: true, questTitle: "The Watch-Bell on the Isle", questStep: "Find the way through the knights' barrow to the chapel");
        Save(scene, ShadowBarrowScene);
        Cata = "cata0";
        Debug.Log($"[Luminar] Shadowmere's barrow: {plan.boxes.Length} pieces of rock, {cRooms.Count} rooms on the map, {cPoints.Count} things to use, {allClaws.Count} demons.");
    }

    // General Samuel's tomb under its dome: empty, a horn of oil where he lay, capped in gold
    static void BuildSamuelTomb(Vector3 at, Material horn, Material gold)
    {
        CB("Tomb Dais", at.x - 3.5f, at.y, at.z - 3f, at.x + 3.5f, at.y + 0.3f, at.z + 3f, cDark);
        Sarcophagus(at + Vector3.up * 0.3f, 0f, open: true);
        var relic = new GameObject("The Horn of Oil in the Tomb").transform; relic.SetParent(cata, false);
        Vector3 h0 = at + new Vector3(1.3f, 0.42f, -1.1f);
        for (int k = 0; k < 5; k++)   // a ram's horn, curving, thinner toward the tip
        {
            float s = 0.22f - k * 0.03f;
            Deco2(relic, "Horn", h0 + new Vector3(k * 0.14f, k * k * 0.012f, k * 0.05f), new Vector3(0.18f, s, s), Quaternion.Euler(0, -20, k * 8), horn);
        }
        Deco2(relic, "Gold Cap", h0 + new Vector3(-0.1f, 0, -0.02f), new Vector3(0.06f, 0.26f, 0.26f), Quaternion.Euler(0, -20, 0), gold);
        Deco2(relic, "Gold Band", h0 + new Vector3(0.3f, 0.02f, 0.1f), new Vector3(0.04f, 0.22f, 0.22f), Quaternion.Euler(0, -20, 0), gold);
        var light = new GameObject("A Light that throws no Shadow").AddComponent<Light>(); light.transform.SetParent(cata, false); light.transform.position = at + Vector3.up * 8f;
        light.type = LightType.Spot; light.spotAngle = 45f; light.range = 16f; light.intensity = 2.6f; light.color = new Color(1f, 0.97f, 0.88f); light.transform.rotation = Quaternion.Euler(90, 0, 0);
        light.shadows = LightShadows.None;
        var ghostRoot = new GameObject("General Samuel (in light)"); ghostRoot.transform.SetParent(cata, false);
        ghostRoot.transform.SetPositionAndRotation(at + new Vector3(0, 0.3f, 2.4f), Quaternion.Euler(0, 180f, 0));
        Material glow = Glow("Cata Ghost Light", new Color(0.95f, 0.92f, 0.80f), 1.6f);
        BuildHuman(ghostRoot.transform, new HumanLook { skin = glow, hair = glow, top = glow, top2 = glow, legs = glow, boots = glow, belt = glow, dark = Glow("Cata Ghost Eyes", new Color(1f, 1f, 1f), 3f) });
        var ghostLight = new GameObject("Ghost Light").AddComponent<Light>(); ghostLight.transform.SetParent(ghostRoot.transform, false); ghostLight.transform.localPosition = new Vector3(0, 1.4f, 0.4f);
        ghostLight.type = LightType.Point; ghostLight.range = 12f; ghostLight.intensity = 2.5f; ghostLight.color = new Color(1f, 0.95f, 0.82f);
        var tombGo = new GameObject("The Tomb"); tombGo.transform.SetParent(cata, false); tombGo.transform.position = at + Vector3.back * 1.6f;
        var tomb = tombGo.AddComponent<LuminarTomb>();
        tomb.dungeon = Cata; tomb.general = "General Samuel"; tomb.tool = "oil"; tomb.place = "the knights' barrow under Shadowmere"; tomb.cleanFlag = "chapel:8";
        tomb.ghost = ghostRoot; tomb.relicInDust = relic.gameObject;
        tomb.open = new[] { "The tomb lies open, the lid pushed aside, and it is empty. Only a horn, capped in gold, lies where he was laid. It smells of olive oil.", "You kneel. And the dome fills with a light that throws no shadow at all." };
        tomb.vision = new[] {
            "Do not be afraid. I am not a ghost, knight. I am dead, and my body is not here.",
            "I was captain of the knights of Shadowmere. I studied the enemy longer than any man living. I knew their ranks and their names. I came to admire the discipline of some of them, and admiring is only a short step from wanting.",
            "When the Dark Paladin came, it came in the shape I admired, and I lowered my sword to look closer. That was all it needed. But the dead are not lost to God. He lets you see me now, as He sees me.",
            "Before you go up to it, answer the lie I came to believe, looking at it so long." };
        tomb.question = "The lie was: “There are no devils. What men call demons are only the shapes of their own fear.” Which word answers it?";
        tomb.answers = new[] { "“For we wrestle not against flesh and blood, but against principalities, against powers.” (Ephesians 6:12)",
                               "“He that dwelleth in the secret place of the most High shall abide under the shadow of the Almighty.” (Psalm 91:1)",
                               "“The name of the LORD is a strong tower: the righteous runneth into it, and is safe.” (Proverbs 18:10)",
                               "“Fear thou not; for I am with thee: be not dismayed; for I am thy God.” (Isaiah 41:10)" };
        tomb.right = 0;
        tomb.wrong = new[] { "That is a true word, and a comfort; I wish I had held to it. But it does not answer the lie. The lie says there is no enemy at all. What does the Word say we wrestle?" };
        tomb.give = new[] {
            "Principalities, and powers: real, and fallen, and not flesh and blood. Not the shapes of our fear, and not our equals either. They rebelled with the Dragon and were cast down, and they work only as far as God allows. That is the lie answered.",
            "Then take this: the horn of oil. Samuel of old filled his horn and went out to anoint a king, and did not look on the outward appearance.",
            "The knights' seal on the vault in the drowned galleries wants anointing. Nothing else will open it. The great key is inside.",
            "And in the nave: it will copy you. Strike the one that is not a reflection. The angels that kept the faith are on your side of the fight, knight, not the other; and there are more of them.",
            "“For the LORD seeth not as man seeth; for man looketh on the outward appearance, but the LORD looketh on the heart.” (1 Samuel 16:7)" };
        tomb.again = new[] { "Go up, knight, to the galleries. Anoint the knights' seal on the vault with the oil; it opens to nothing else, and the great key is yours.",
            "Then the great door in the barrow hall, and the brothers' way, and the nave.",
            "The thing up there will wear your shape. Do not admire it. Do not look at it any longer than it takes to strike it." };
        tomb.clean = new[] { "Still empty, and now it always will be. The knights' widows have left a little flask of oil on it, the way you anoint a thing that is set apart.",
            "“He is not here: for he is risen.” (Matthew 28:6) The General rides the marsh road again, and does not look at the dark too long." };
        tomb.journal = "Down in the barrow under Shadowmere I found General Samuel's tomb empty: his body hangs in the nave. The Lord gave me a vision of him. He studied the enemy until he admired it; the lie he came to believe was that there are no devils at all, and Ephesians 6:12 answers it: we wrestle against principalities and powers, real and fallen. He gave me his horn of oil to anoint the knights' seal on the vault, and told me the thing in the nave will wear my shape.";
        tomb.toast = "Samuel's Horn of Oil is yours. Anoint the knights' seal on the vault in the drowned galleries.";
        var kneel = tombGo.AddComponent<LuminarUsePoint>(); kneel.action = LuminarUsePoint.ActionKind.Kneel; kneel.label = "the General's tomb"; kneel.tomb = tomb; kneel.reach = 2.4f;
        cPoints.Add(kneel);
    }
}
