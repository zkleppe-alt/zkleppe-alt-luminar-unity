using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Menu 27: Hellgate's ossuary, the Ossuary of the Pilgrims, under the First Circle (chapter 10's dungeon). The plan is
// redrawn for Unity by Tools/dungeons/hellossuary_plan.py (the browser's puzzles and story kept: catacomb.js LV[9]) and
// turned into boxes by hellossuary.py (Editor/Plans/hellossuary.json); Michael's tomb is the browser's own.
// "Everything you have been given will be wanted here":
//  - down the ossuary stair from the First Circle into the Pilgrims' Hall: shelf over shelf of the pilgrims' bones, their
//    tombs in ranks, a scallop shell and a staff on every one (Eli of Saltmere: Widow Naomi's errand); the bell-loft under
//    its pulley (Lydia's rope); demons (clear them and the map alcove opens); a walled tomb (Miriam's hammer); a reliquary
//    sealed for the knights' oil (Samuel's horn); the great door north to the Long Stair;
//  - west, behind the roots (Deborah's lantern), the Little Crypt in the dark: the book of names (Brother Jude's errand);
//  - west, the Chasm of the Fire, crossed on the crook rings (Aiden's staff); the first pilgrims' ossuary, its plate and
//    the stone for it (the key);
//  - east, down the bone stair behind the locked door, the Void Galleries: the lightning the Thunder Lord sent north came
//    down here and stayed (storm-columns; Ruth's shield); Sergeant Ira behind the first bolt (Captain Joab's errand);
//    three copper rods open the little side room; the Void Warden; the sealed vault of the great key (Michael's trumpet);
//  - the Cistern off the galleries, a sunken basin of black water, its bell-post on the rim (Caleb's Tide Bell); the
//    compass on the basin floor;
//  - the Chamber of the Light-shaft: noon, a fallen pier, a mirror, an empty bracket (Josiah's mirror), the disc; a drift
//    of ash in the niche (Gideon's horn); the stair down to Michael's tomb: his vision, his question, his trumpet;
//  - the great door, the Long Stair up through the mountain, the Brothers' Watch, and the stair into the cathedral's nave.
public static partial class LuminarSceneBuilder
{
    public const string HellOssuaryScene = "HellgateOssuary";
    public const string HellNaveScene = "HellgateSanctum";

    [MenuItem("Luminar/27. Build Hellgate Ossuary (the Ossuary of the Pilgrims)", priority = 27)]
    public static void BuildHellOssuary()
    {
        if (!TmpReady()) return;
        string path = Path.Combine(Application.dataPath, "Luminar/Editor/Plans/hellossuary.json");
        if (!File.Exists(path)) { Debug.LogError("Luminar: the ossuary's plan is missing (Assets/Luminar/Editor/Plans/hellossuary.json). Run Tools/dungeons/hellossuary.py."); return; }
        var plan = JsonUtility.FromJson<CSPlan>(File.ReadAllText(path));
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Cata = "cata9";
        cWall = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var sun = GameObject.Find("Directional Light"); if (sun != null) Object.DestroyImmediate(sun);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.13f, 0.11f, 0.14f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 8f; RenderSettings.fogEndDistance = 40f;   // the browser's fog [7, 34]
        RenderSettings.fogColor = new Color(0.08f, 0.06f, 0.09f);
        var cam = Camera.main; if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.04f, 0.03f, 0.05f); }

        cata = new GameObject("The Ossuary of the Pilgrims").transform;
        // dry bone and old smoke: grey volcanic stone, soot-darkened; the galleries' slate scorched violet by the lightning
        cStone = kStone = Matte("Ossuary Tuff", new Color(0.36f, 0.33f, 0.31f));
        cFloor = kFloor = Matte("Ossuary Flags", new Color(0.30f, 0.28f, 0.27f));
        cDark = kDark = Matte("Ossuary Smoke", new Color(0.09f, 0.08f, 0.09f));
        Material slime = Matte("Soot", new Color(0.12f, 0.11f, 0.11f)), silt = Matte("Basin Silt", new Color(0.14f, 0.13f, 0.14f));
        Material voidGlow = Glow("The Void (violet)", new Color(0.45f, 0.22f, 0.70f), 1.4f), shell = Matte("Scallop Shell", new Color(0.88f, 0.80f, 0.70f));
        Material knightIron = Mat("Effigy Iron", new Color(0.36f, 0.37f, 0.40f));
        Material green = Matte("Pilgrim Grey", new Color(0.42f, 0.38f, 0.33f)), silver = Mat("Hellgate Gold", new Color(0.80f, 0.64f, 0.30f)), staffWood = Matte("Pilgrim Staff", new Color(0.44f, 0.33f, 0.22f));
        Material boltM = Glow("Lightning", new Color(0.80f, 0.92f, 1f), 3.2f), stormGlow = Glow("Storm-light", new Color(0.55f, 0.75f, 1f), 1.6f), slate = Matte("Storm Slate", new Color(0.26f, 0.29f, 0.34f)), copper = Mat("Storm Copper", new Color(0.70f, 0.42f, 0.24f));
        Material oilGold = Mat("Trumpet Gold", new Color(0.88f, 0.70f, 0.30f));
        cBone = Matte("Yard Bone", new Color(0.86f, 0.82f, 0.70f));
        cWood = Matte("Ossuary Larch", new Color(0.30f, 0.23f, 0.17f));
        cIron = Mat("Village Iron", new Color(0.30f, 0.30f, 0.32f));
        cGold = Mat("Knight Gold", new Color(0.83f, 0.66f, 0.29f));
        cMoss = slime; fCaveRock = cStone; fFrost = cStone;
        sCrypt = cStone; sCryptDark = cDark;
        sWater = Glow("Cistern Water", new Color(0.06f, 0.06f, 0.09f), 0.25f);
        dBronze = Mat("Mirror Bronze", new Color(0.72f, 0.52f, 0.26f)); if (dBronze.HasProperty("_Smoothness")) dBronze.SetFloat("_Smoothness", 0.85f);
        dGilt = Glow("Stolen Gilt", new Color(0.80f, 0.60f, 0.22f), 0.25f);
        dSunCore = Glow("Sunlight Core", new Color(1f, 0.96f, 0.85f), 2.2f);
        dSunHalo = SunHaloMat("Sunlight Halo", new Color(1f, 0.82f, 0.48f), 1.2f);
        dSunBowl = Glow("Sun Bowl Bronze", new Color(0.85f, 0.62f, 0.28f), 0.6f);
        cPoints = new List<LuminarUsePoint>();
        cRooms = new List<LuminarDungeonMap.Room>();
        var hallDemons = new List<LuminarClaw>(); var drowned = new List<LuminarClaw>(); var other = new List<LuminarClaw>();
        var rods = new List<LuminarStormRod>(); int rodN = 0;

        RCRoom RoomOf(string nm) => plan.rooms.FirstOrDefault(r => r.name == nm);
        bool InRoom(string nm, Vector3 q, float pad = 0.5f) { var r = RoomOf(nm); return r != null && q.x >= r.x0 - pad && q.x <= r.x1 + pad && q.z >= r.z0 - pad && q.z <= r.z1 + pad && Mathf.Abs(q.y - r.y) < 3f; }
        bool Wet(float x, float z) { var r = RoomOf("The Void Galleries"); return r != null && x >= r.x0 - 1f && x <= r.x1 + 1f && z >= r.z0 - 1f && z <= r.z1 + 1f; }

        // ---------- the rock: black stone; slime up the walls of the galleries, to the high-water line ----------
        var rockRoot = new GameObject("Rock").transform; rockRoot.SetParent(cata, false);
        var keepCata = cata; cata = rockRoot;
        foreach (var b in plan.boxes)
        {
            var a = b.a; bool wet = Wet((a[0] + a[3]) / 2, (a[2] + a[5]) / 2);
            switch (b.k)
            {
                case "floor": CB("Floor", a[0], a[1], a[2], a[3], a[4], a[5], wet ? slate : a[4] < -1f ? silt : cFloor); break;
                case "step": CB("Step", a[0], a[1], a[2], a[3], a[4], a[5], cStone); break;
                case "roof": CB("Vault", a[0], a[1], a[2], a[3], a[4], a[5], cDark); break;
                default: CB("Ossuary Wall", a[0], a[1], a[2], a[3], a[4], a[5], wet ? slate : cStone); break;
            }
        }
        cata = keepCata;
        foreach (var r in plan.rooms) cRooms.Add(new LuminarDungeonMap.Room { name = r.name, min = new Vector2(r.x0, r.z0), max = new Vector2(r.x1, r.z1), floorY = r.y });
        var rects = new Dictionary<string, (UnityEngine.Rect r, float y)>();
        foreach (var t in plan.things.Where(t => t.t == "clearrect")) rects[t.id] = (UnityEngine.Rect.MinMaxRect(t.x, t.z, t.x1, t.z1), t.y);
        bool InClear(string id, CSThing t) => rects.TryGetValue(id, out var q) && q.r.Contains(new Vector2(t.x, t.z)) && Mathf.Abs(t.y - q.y) < 0.6f;
        Material niche = Matte("Ossuary Niche", new Color(0.04f, 0.05f, 0.05f)), shroud = Matte("Shroud", new Color(0.80f, 0.78f, 0.72f)), shroud2 = Matte("Shroud (old)", new Color(0.66f, 0.62f, 0.55f));

        // ---------- the water first (the bell-post needs its tide), and what only comes up at low water ----------
        LuminarTide tide = null; UnityEngine.Rect wetRect = default;
        foreach (var t in plan.things.Where(t => t.t == "water"))
        {
            var (surf, body) = TideWater("The Cistern Water", t.x, t.z, t.x1, t.z1, t.y);
            tide = new GameObject("The Cistern (its water)").AddComponent<LuminarTide>(); tide.transform.SetParent(cata, false);
            tide.dungeon = Cata; tide.id = "cistern"; tide.startLow = false; tide.high = t.y; tide.low = t.low; tide.water = surf; tide.body = body; tide.crates = new Transform[0]; tide.speed = 1.0f;
            tide.noBell = new[] { "A bell-post on the cistern's rim, its bracket empty.", "The cistern under the gate was let down by a bell once, the tablet says, to clean it. There is something on the bottom." };
            wetRect = UnityEngine.Rect.MinMaxRect(t.x, t.z, t.x1, t.z1);
        }

        // ---------- the light (the noon sun, the mirror, the empty bracket, the disc) ----------
        var beamGo = new GameObject("The Noon Light (sun, mirror, bracket, disc)"); beamGo.transform.SetParent(cata, false);
        var beam = beamGo.AddComponent<LuminarSunBeam>();
        beam.dungeon = Cata; beam.cleanFlag = "chapel:9"; beam.core = dSunCore; beam.halo = dSunHalo;
        if (plan.beam != null) { beam.rows = plan.beam.rows; beam.ox = plan.beam.ox; beam.zy = plan.beam.zy; }
        var suns = new List<LuminarSunBeam.Sun>(); var mirrors = new List<LuminarSunMirror>(); var discs = new List<LuminarSunDisc>();
        const float BY = 1.74f;

        Transform tombArrive = null, tombBack = null;
        var downPoints = new List<LuminarUsePoint>(); var upPoints = new List<LuminarUsePoint>();
        var pendingGates = new List<CSThing>(); var stormCols = new List<LuminarStorm.Column>();
        LuminarPressurePlate plate = null;
        int ringN = 0, knightN = 0;
        string[] knights = { "Anna of Hearthvale", "Barnabas of Ironhold", "Chloe of Saltmere", "Demas of Thornwood", "Eunice of Dusthaven", "Festus of Crystalpeak",
                             "Gaius of Ashfield", "Hermas of Stormgate", "Iris of Shadowmere", "Jairus", "Keziah", "Lois", "Mnason", "Nympha", "Onesimus", "Persis", "Quartus", "Rufus", "Susanna", "Tertius" };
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
                        ch.lines = new[] { "Heavy, gold, and warm: the only warm thing down here. A trumpet and a cross are cut into its bow.", "It opens the great door at the head of the pilgrims' hall, and the long stair to the nave, where the guardian waits." };
                    break;
                }
                case "tablet": Tablet(p, t.yaw, t.title, t.lines); break;
                case "book": Book(p, t.yaw, t.title, t.lines); break;
                case "sarcophagus":
                {
                    Quaternion r = Quaternion.Euler(0, t.yaw, 0);
                    if (!InRoom("The Pilgrims' Hall", p)) { Sarcophagus(p, t.yaw); break; }
                    // a pilgrim's tomb: plain stone, a scallop shell cut at its head, a pilgrim's staff laid along the lid
                    Sarcophagus(p, t.yaw);
                    Deco2(cata, "Scallop Shell (carved)", p + Vector3.up * 0.98f + r * new Vector3(0, 0, -0.95f), new Vector3(0.34f, 0.04f, 0.3f), r, shell);
                    Deco2(cata, "Pilgrim's Staff (on the lid)", p + Vector3.up * 1.0f + r * new Vector3(0.18f, 0, 0.1f), new Vector3(0.06f, 0.06f, 1.7f), r, staffWood);
                    {
                        string kn = knights[knightN % knights.Length]; knightN++;
                        Tablet(p + r * new Vector3(0, 0, 1.45f), t.yaw, kn, "“" + kn.ToUpper() + ", WHO CAME TO PRAY AT THE GATE.”",
                            knightN % 3 == 0 ? "Under it, smaller: “The trumpet shall sound.”" : knightN % 3 == 1 ? "Under it, smaller: “Walked the whole way.”" : "Under it, smaller: “Asleep, not lost.”");
                    }
                    break;
                }
                case "pillar":
                    if (Wet(p.x, p.z)) { Column(cata, "Scorched Pier", p, 1.1f, t.h, slate); Deco2(cata, "Copper Band", p + Vector3.up * 1.6f, new Vector3(1.16f, 0.12f, 1.16f), Quaternion.identity, copper); break; }
                    Column(cata, "Pier of Bones", p, 1.1f, Mathf.Min(t.h, 12f), cStone);
                    for (int k = 0; k < 6; k++) { var sk = Solid("Skull set in the Pier", cata, p + Vector3.up * (1.2f + k * 0.9f) + Quaternion.Euler(0, k * 60, 0) * Vector3.forward * 0.56f, new Vector3(0.22f, 0.22f, 0.2f), Quaternion.Euler(0, k * 60, 0), cBone); Object.DestroyImmediate(sk.GetComponent<Collider>()); }
                    break;
                case "loculi":   // shelf over shelf: the pilgrims' bones, skulls in rows, a name painted under each
                {
                    Quaternion r = Quaternion.Euler(0, t.yaw, 0);
                    int tiers = Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(t.h, 5.5f) - 0.4f) / 1.05f), 1, 4);
                    for (int k = 0; k < tiers; k++)
                    {
                        float y = 0.45f + k * 1.05f;
                        var hole = Solid("Niche", cata, p + Vector3.up * (y + 0.32f) + r * new Vector3(0, 0, 0.03f), new Vector3(1.15f, 0.62f, 0.06f), r, niche); Object.DestroyImmediate(hole.GetComponent<Collider>());
                        var arch = Solid("Niche Arch", cata, p + Vector3.up * (y + 0.68f) + r * new Vector3(0, 0, 0.06f), new Vector3(1.3f, 0.12f, 0.1f), r, cStone); Object.DestroyImmediate(arch.GetComponent<Collider>());
                        if ((t.n + k) % 4 == 3) continue;
                        var body = Solid("Long Bones (stacked)", cata, p + Vector3.up * (y + 0.1f) + r * new Vector3(0, 0, 0.1f), new Vector3(1.0f, 0.14f, 0.12f), r, (t.n + k) % 3 == 0 ? shroud2 : cBone); Object.DestroyImmediate(body.GetComponent<Collider>());
                        for (int q = -1; q <= 1; q++) { var sk = Solid("Skull", cata, p + Vector3.up * (y + 0.3f) + r * new Vector3(q * 0.34f, 0, 0.14f), new Vector3(0.2f, 0.2f, 0.18f), r, cBone); Object.DestroyImmediate(sk.GetComponent<Collider>()); }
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
                    Fiend(p, hp + 20, 16, (wet ? "Void " : "Ash ") + nm, inHall ? hallDemons : wet ? drowned : other);
                    break;
                }
                case "warden":
                {
                    var w = MakeClaw(p, 340, 16, "The Void Warden");
                    w.transform.SetParent(cata, true); w.transform.localScale = Vector3.one * 1.85f;
                    drowned.Add(w);
                    break;
                }
                case "ropering":   // an iron pulley over a high place: Lydia's rope lifts you
                {
                    ringN++;
                    bool ledge = false;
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
                              : new[] { "High in the corner of the hall, the bell-loft, where the pilgrims' bell was rung once for every pilgrim who reached the city. An iron pulley hangs over its lip. The stone under it is smooth with soot.", "(A rope cast over the pulley would lift you.)" },
                        new[] { "You cast Lydia's rope over the pulley. It runs true, and hangs waiting." });
                    break;
                }
                case "door": case "greatdoor":
                {
                    bool great = t.t == "greatdoor"; float dh = Mathf.Min(t.h, 4.2f);
                    MakeKeyDoor(great ? "great" : t.id, great, p, t.ax, t.w, dh, great ? Vector3.back * 1.4f : Vector3.left * 1.4f);   // the great door from the hall (south of it); the bone-stair door from the hall (west of it)
                    if (t.h > dh + 0.1f) CB("Lintel", t.x - (t.ax ? t.w / 2 : 0.75f), t.y + dh, t.z - (t.ax ? 0.75f : t.w / 2), t.x + (t.ax ? t.w / 2 : 0.75f), t.y + t.h + 0.1f, t.z + (t.ax ? 0.75f : t.w / 2), cStone);
                    break;
                }
                case "gate": pendingGates.Add(t); break;
                case "root":
                {
                    var holder = new GameObject("Roots (" + t.id + ")").transform; holder.SetParent(cata, false); holder.position = p;
                    var parts = RootTangle(holder, p, t.ax, t.w, t.h, t.id.GetHashCode());
                    ToolGate("roots-" + t.id, "lantern", "A tangle of roots", p + Vector3.right * 1.6f, parts.ToArray(), null,
                        new[] { "Roots, dry and grey as the bones, come down through the roof from the old garden in the First Circle and knot across the mouth of a little crypt. Beyond them, no light at all.", "“The roots grew across it in the dark,” Brother Jude said, “and nothing burns them. Nothing we have.”" },
                        new[] { "You hold Deborah's lantern to them. The roots catch at once, and crackle, and fall away in ash. The dark in the crypt beyond does not go back an inch." });
                    break;
                }
                case "cracked":   // a pilgrim walled in with what he carried
                {
                    float wh = Mathf.Min(t.h, 4.5f);
                    var wall = Solid("Walled-up Tomb", cata, p + Vector3.up * wh / 2, t.ax ? new Vector3(t.w, wh, 0.9f) : new Vector3(0.9f, wh, t.w), Quaternion.identity, Matte("Ossuary Rubble Wall", new Color(0.40f, 0.36f, 0.33f)), cWall);
                    wall.isStatic = false;
                    ToolGate("walled", "hammer", "A walled-up tomb", p + Vector3.left * 1.4f, new[] { wall }, null,
                        new[] { "Rough stones mortared across a tomb-mouth, the mortar cracked through. A scallop shell is scratched in the plaster.", "(A smith's hammer would bring it down.)" },
                        new[] { "You swing Miriam's hammer and the stones come away. A pilgrim who came the whole way on foot and died at the gate, walled in with what he carried: a little coin, a scrip, a psalter." });
                    break;
                }
                case "plate":
                {
                    var plateGo = new GameObject("The Plate under the First Pilgrims' Ossuary"); plateGo.transform.SetParent(cata, false); plateGo.transform.position = p;
                    var look = Solid("Plate Stone", plateGo.transform, p + Vector3.up * 0.04f, new Vector3(1.4f, 0.08f, 1.4f), Quaternion.identity, slate);
                    look.isStatic = false; Object.DestroyImmediate(look.GetComponent<Collider>());
                    foreach (var (dx, dz, sx, sz) in new[] { (0f, 0.76f, 1.6f, 0.12f), (0f, -0.76f, 1.6f, 0.12f), (0.76f, 0f, 0.12f, 1.6f), (-0.76f, 0f, 0.12f, 1.6f) })
                    { var rim = Solid("Plate Rim", plateGo.transform, p + new Vector3(dx, 0.02f, dz), new Vector3(sx, 0.04f, sz), Quaternion.identity, silver); Object.DestroyImmediate(rim.GetComponent<Collider>()); }
                    plate = plateGo.AddComponent<LuminarPressurePlate>(); plate.requireHeavy = true; plate.latch = true; plate.plateVisual = look.transform;
                    var go = new GameObject("Plate (read)"); go.transform.SetParent(plateGo.transform, false); go.transform.position = p + Vector3.back * 1.2f;
                    var sp = go.AddComponent<LuminarUsePoint>(); sp.action = LuminarUsePoint.ActionKind.Talk; sp.verb = "Look at"; sp.label = "a stone plate in the floor"; sp.reach = 1.8f;
                    sp.lines = new[] { "A plate of slate let into the floor, a gold rim round it, a scallop shell cut on it.", "You stand on it. It does not move. It wants something heavier: the first pilgrims' ossuary-stone, lying over there where it fell." };
                    cPoints.Add(sp);
                    break;
                }
                case "block": MakeCarryable(cata, p, "the first pilgrims' ossuary-stone (heavy)", true, cStone, cPoints); break;
                case "ash":   // a drift of ash, blown down the light-shaft over the years, banked across a niche
                {
                    var drift = new GameObject("Drift of Earth and Ash").transform; drift.SetParent(cata, false); drift.position = p;
                    float h = Mathf.Min(t.h, 5f);
                    Material ash = Matte("Volcano Ash", new Color(0.46f, 0.44f, 0.42f)), ashDark = Matte("Volcano Ash (dark)", new Color(0.30f, 0.29f, 0.28f));
                    var block = Solid("Earth (blocks)", drift, p + Vector3.up * h / 2, new Vector3(1.5f, h, 1.5f), Quaternion.identity, ash, cWall); block.isStatic = false;
                    for (int k = 0; k < 4; k++) { var lump = Solid("Earth Heap", drift, p + new Vector3(((k * 37) % 5 - 2) * 0.25f, 0.3f + k * 0.2f, ((k * 53) % 5 - 2) * 0.3f), new Vector3(1.3f - k * 0.15f, 0.7f, 1.2f), Quaternion.Euler(k * 7, k * 41, 0), k % 2 == 0 ? ash : ashDark); Object.DestroyImmediate(lump.GetComponent<Collider>()); lump.isStatic = false; }
                    ToolGate("ash-" + t.gx + "-" + t.gy, "horn", "A drift of ash", p + Vector3.back * 1.3f, new[] { drift.gameObject }, null,
                        new[] { "Ash from the volcano, blown down the light-shaft over fifteen years and banked to the roof across a little niche. It comes away in your hands and slides straight back.", "(Only a good wind would clear it.)" },
                        new[] { "You blow Gideon's horn. The breath goes out of it like a wind through a door: the ash lifts, and swirls up the shaft into the light, and is gone." });
                    break;
                }
                case "ring":
                {
                    Column(cata, "Ring Post", p + Quaternion.Euler(0, t.yaw, 0) * new Vector3(0.9f, 0, -0.3f), 0.2f, 2.3f, cWood);
                    var ring = Solid("Iron Ring", cata, p + Quaternion.Euler(0, t.yaw, 0) * new Vector3(0.9f, 2.1f, -0.3f), new Vector3(0.05f, 0.34f, 0.34f), Quaternion.Euler(0, t.yaw, 0), cIron); Object.DestroyImmediate(ring.GetComponent<Collider>());
                    CrookMark(p, t.yaw);
                    break;
                }
                case "pit":   // the floor gone down in the year of the fire: far down, a violet glow, like a void
                {
                    Vector3 mid = new Vector3((t.x + t.x1) / 2, t.y, (t.z + t.z1) / 2);
                    var bed = Solid("The Void at the Bottom", cata, mid + Vector3.up * 0.03f, new Vector3(t.x1 - t.x - 0.2f, 0.04f, t.z1 - t.z - 0.2f), Quaternion.identity, voidGlow); Object.DestroyImmediate(bed.GetComponent<Collider>());
                    var l = new GameObject("Violet up out of the Chasm").AddComponent<Light>(); l.transform.SetParent(cata, false); l.transform.position = mid + Vector3.up * 2f;
                    l.type = LightType.Point; l.range = 16f; l.intensity = 1.4f; l.color = new Color(0.6f, 0.35f, 0.9f); l.shadows = LightShadows.None;
                    break;
                }
                case "bell": if (tide != null) BellPost(p, tide); break;
                case "storm":   // a storm-column: the lightning the Thunder Lord sent north came down here and stayed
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
                    l.type = LightType.Point; l.range = Mathf.Max(8f, len * 0.7f); l.intensity = 1f; l.color = new Color(0.6f, 0.8f, 1f); l.shadows = LightShadows.None;
                    stormCols.Add(new LuminarStorm.Column { from = p, dir = dir, length = len, bolt = bolt, glow = glow.transform, light = l });
                    var go = new GameObject("Storm-column (read)"); go.transform.SetParent(cata, false); go.transform.position = p - dir * 0.2f + Quaternion.Euler(0, 90, 0) * dir * 1.3f;
                    var sp = go.AddComponent<LuminarUsePoint>(); sp.action = LuminarUsePoint.ActionKind.Talk; sp.verb = "Look at"; sp.label = "a storm-column"; sp.reach = 2.2f;
                    sp.lines = new[] { "A column of slate with a crown of copper prongs. The brothers say it was a plain pier until the lightning the Thunder Lord sent north came down here and stayed in it.", "Its bolt goes straight across the gallery. Nothing crosses it, not without a shield made for it. Three copper rods want the charge." };
                    cPoints.Add(sp);
                    break;
                }
                case "rod":   // a copper rod on a slate base, coiled, waiting for the lightning
                {
                    rodN++;
                    var holder = new GameObject("Copper Rod " + rodN).transform; holder.SetParent(cata, false); holder.position = p;
                    Column(holder, "Rod Base", p, 0.9f, 0.4f, slate);
                    var shaftR = Solid("Copper Rod", holder, p + Vector3.up * 1.4f, new Vector3(0.22f, 2.0f, 0.22f), Quaternion.identity, copper, cWall); shaftR.isStatic = false;
                    for (int k = 0; k < 5; k++) { var coil = Deco2(holder, "Coil", p + Vector3.up * (0.8f + k * 0.28f), new Vector3(0.42f, 0.06f, 0.42f), Quaternion.Euler(0, k * 30, 0), copper); coil.isStatic = false; }
                    var gl = new GameObject("Rod Glow").AddComponent<Light>(); gl.transform.SetParent(holder, false); gl.transform.position = p + Vector3.up * 2.3f;
                    gl.type = LightType.Point; gl.range = 5f; gl.intensity = 0f; gl.color = new Color(0.5f, 0.75f, 1f); gl.shadows = LightShadows.None;
                    var rod = holder.gameObject.AddComponent<LuminarStormRod>(); rod.dungeon = Cata; rod.id = "rod" + rodN; rod.coil = shaftR.GetComponent<Renderer>(); rod.glow = gl;
                    rods.Add(rod);
                    var go = new GameObject("Copper Rod (read)"); go.transform.SetParent(holder, false); go.transform.position = p + Vector3.forward * 1.2f;
                    var sp = go.AddComponent<LuminarUsePoint>(); sp.action = LuminarUsePoint.ActionKind.Talk; sp.verb = "Look at"; sp.label = "a copper rod"; sp.reach = 1.8f;
                    sp.lines = new[] { "A copper rod on a slate base, coiled round with copper wire, cold and dark.", "It wants the lightning. Something would have to send it here." };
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
                    sp.lines = new[] { "A bronze bowl under a shaft cut up through the mountain to the open sky. Noon comes down it through the haze, and the bowl throws it level along the floor.", "It throws it straight into the fallen pier." };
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
                    var gl = new GameObject("Disc Glow").AddComponent<Light>(); gl.transform.SetParent(holder, false); gl.transform.position = p + Vector3.up * BY + Vector3.right * 0.6f;
                    gl.type = LightType.Point; gl.range = 7f; gl.intensity = 0f; gl.color = new Color(1f, 0.8f, 0.4f); gl.shadows = LightShadows.None;
                    var d = holder.gameObject.AddComponent<LuminarSunDisc>(); d.gx = t.gx; d.gy = t.gy; d.face = face.GetComponent<Renderer>(); d.glow = gl;
                    discs.Add(d);
                    var go = new GameObject("Sun-disc (read)"); go.transform.SetParent(holder, false); go.transform.position = p + Vector3.right * 1.2f;
                    var sp = go.AddComponent<LuminarUsePoint>(); sp.action = LuminarUsePoint.ActionKind.Talk; sp.verb = "Look at"; sp.label = "the sun-disc"; sp.reach = 1.8f;
                    sp.lines = new[] { "A disc of gilt bronze on a post, a sun with eight rays, facing back down the chamber. It is cold, and dull.", "(The light on it would warm it.)" };
                    cPoints.Add(sp);
                    break;
                }
                case "exit":
                {
                    var go = new GameObject("Up the Ossuary Stair"); go.transform.SetParent(cata, false); go.transform.position = p;
                    var ep = go.AddComponent<LuminarUsePoint>(); ep.action = LuminarUsePoint.ActionKind.Enter; ep.label = "the ossuary stair (up into the First Circle)"; ep.scene = "LuminarWorld"; ep.arriveAt = "The Pilgrims' Ossuary (outside)"; ep.reach = 2f;
                    cPoints.Add(ep);
                    var foot = new GameObject("Ossuary Stair Foot"); foot.transform.SetParent(cata, false); foot.transform.SetPositionAndRotation(new Vector3(t.arrive[0], t.arrive[1] + 0.05f, t.arrive[2]), Quaternion.Euler(0, t.yaw, 0));
                    for (int k = 0; k < 5; k++) CB("Ossuary Step", t.x - 0.75f, t.y + k * 0.35f, t.z - 0.75f + k * 0.3f, t.x + 0.75f, t.y + (k + 1) * 0.35f, t.z - 0.75f + (k + 1) * 0.3f, cStone);
                    var day = new GameObject("Ash-grey Daylight down the Stair").AddComponent<Light>(); day.transform.SetParent(cata, false); day.transform.position = p + Vector3.up * 3f;
                    day.type = LightType.Point; day.range = 10f; day.intensity = 0.9f; day.color = new Color(0.78f, 0.84f, 0.86f); day.shadows = LightShadows.None;
                    break;
                }
                case "nave":
                {
                    var go = new GameObject("Up to the Nave"); go.transform.SetParent(cata, false); go.transform.position = new Vector3(p.x, t.arrive[1], p.z);   // at the head of the long stair, where he comes out (it lay fourteen metres under it, out of reach)
                    var np = go.AddComponent<LuminarUsePoint>(); np.action = LuminarUsePoint.ActionKind.Enter; np.label = "the stair to the nave"; np.scene = HellNaveScene; np.arriveAt = "Ossuary Stair Head"; np.reach = 2f;
                    np.lines = new[] { "The stair goes on up through the mountain, past the Citadel's foundations, toward the cathedral. The quiet up here hums, and the hum has no note in it at all." };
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
                case "tomb": BuildMichaelTomb(p, oilGold); break;
            }
        }
        foreach (var sp in downPoints) sp.warpTo = tombArrive;
        foreach (var sp in upPoints) sp.warpTo = tombBack;
        beam.suns = suns.ToArray(); beam.mirrors = mirrors.ToArray(); beam.idols = new LuminarSunIdol[0]; beam.discs = discs.ToArray();
        var storm = new GameObject("The Storm-column (LuminarStorm)").AddComponent<LuminarStorm>(); storm.transform.SetParent(cata, false);
        storm.dungeon = Cata; storm.cleanFlag = "chapel:9"; storm.columns = stormCols.ToArray(); storm.rods = rods.ToArray(); storm.wallMask = 1 << cWall;
        { var rf = new GameObject("The Bolt sent on").transform; rf.SetParent(cata, false); var rb = Solid("Bolt", rf, Vector3.zero, Vector3.one, Quaternion.identity, boltM); Object.DestroyImmediate(rb.GetComponent<Collider>()); rb.isStatic = false; storm.reflected = rf; rf.gameObject.SetActive(false); }

        // ---------- the lamps: warm in the hall, violet in the galleries ----------
        foreach (var r in plan.rooms.Where(r => r.lvl == 0))
        {
            float w = r.x1 - r.x0, d = r.z1 - r.z0; if (w * d < 30f) continue;
            bool unlit = r.name == "The Little Crypt", wet = r.name == "The Void Galleries";
            var l = new GameObject("Lamplight (" + r.name + ")").AddComponent<Light>(); l.transform.SetParent(cata, false); l.transform.position = new Vector3((r.x0 + r.x1) / 2, r.y + (wet ? 6f : 4f), (r.z0 + r.z1) / 2);
            l.type = LightType.Point; l.range = Mathf.Clamp(Mathf.Max(w, d) * 0.8f, 8f, 34f); l.intensity = unlit ? 0f : wet ? 0.45f : 0.7f;
            l.color = wet ? new Color(0.62f, 0.55f, 0.95f) : new Color(0.95f, 0.80f, 0.62f); l.shadows = LightShadows.None;
        }
        // the pilgrims' hall: lamps on brackets down both walls, and the pilgrims' scallop banners
        var hall = RoomOf("The Pilgrims' Hall");
        if (hall != null)
            for (float z = hall.z0 + 3f; z < hall.z1 - 2f; z += 7.5f)
                foreach (int s2 in new[] { -1, 1 })
                {
                    float x = s2 < 0 ? hall.x0 + 0.3f : hall.x1 - 0.3f;
                    var br = Solid("Lamp Bracket", cata, new Vector3(x - s2 * 0.25f, hall.y + 3.2f, z), new Vector3(0.5f, 0.06f, 0.06f), Quaternion.identity, cIron); Object.DestroyImmediate(br.GetComponent<Collider>());
                    var f = Flame(cata, Vector3.zero, 0.12f, 7f); f.transform.position = new Vector3(x - s2 * 0.5f, hall.y + 2.95f, z);
                    Deco2(cata, "Pilgrims' Banner", new Vector3(x, hall.y + 7.5f, z + 3.75f), new Vector3(0.05f, 3.4f, 1.1f), Quaternion.identity, green);
                    Deco2(cata, "Banner Device (a scallop shell)", new Vector3(x - s2 * 0.04f, hall.y + 8.0f, z + 3.75f), new Vector3(0.03f, 0.5f, 0.5f), Quaternion.identity, shell);
                }
        var loft = RoomOf("The Bell-loft");
        if (loft != null) Deco2(cata, "The Pilgrims' Bell (fallen)", new Vector3(loft.x0 + 2f, loft.y + 0.5f, loft.z0 + 2f), new Vector3(1.0f, 1.0f, 1.0f), Quaternion.Euler(0, 0, 70), silver);

        // ---------- the errands (the browser's side quests for Shadowmere) ----------
        Vector3 Gd(float gx, float gy, float h) => plan.beam == null ? Vector3.zero : new Vector3((gx + plan.beam.ox) * 1.5f, plan.beam.oy + h * 1.5f, (plan.beam.zy - gy) * 1.5f);
        // Widow Naomi's: her husband Eli, in the pilgrims' hall, a scallop shell cut at the head of his tomb, his staff on the lid
        {
            Vector3 at = Gd(50f, 69.5f, 2.5f);
            Sarcophagus(at, 0f);
            var carved = Solid("Scallop Shell (carved at its head)", cata, at + new Vector3(0, 0.6f, -1.3f), new Vector3(0.5f, 0.45f, 0.06f), Quaternion.identity, shell); Object.DestroyImmediate(carved.GetComponent<Collider>());
            var relicE = new GameObject("Eli's Staff and Shell").transform; relicE.SetParent(cata, false);
            Deco2(relicE, "Eli's Staff", at + new Vector3(0.15f, 1.0f, 0), new Vector3(0.07f, 0.07f, 1.8f), Quaternion.identity, staffWood);
            Deco2(relicE, "The Shell, tied to it", at + new Vector3(0.15f, 1.06f, -0.6f), new Vector3(0.24f, 0.05f, 0.22f), Quaternion.identity, shell);
            var go = new GameObject("Errand: Eli's tomb"); go.transform.SetParent(cata, false); go.transform.position = at + new Vector3(0, 0, 1.6f);
            var ep = go.AddComponent<LuminarUsePoint>(); ep.action = LuminarUsePoint.ActionKind.Errand; ep.errand = "q9a"; ep.verb = "Kneel at"; ep.label = "the pilgrim's tomb with a scallop shell at its head"; ep.reach = 1.9f;
            cPoints.Add(ep);
            var spot = go.AddComponent<LuminarErrandSpot>(); spot.errand = "q9a"; spot.hideWhenFound = new[] { relicE.gameObject };
        }
        // Captain Joab's: Sergeant Ira, behind the first bolt, looking for the General's trumpet
        {
            Vector3 at = Gd(86f, 43.5f, 0f);
            GameObject ira = Npc("Sergeant Ira", at, null, 1f, "soldier");
            ira.transform.SetParent(cata, true); ira.transform.rotation = Quaternion.Euler(0, 180f, 0);
            ira.GetComponent<LuminarRig>().pose = LuminarRig.Pose.SitGround;
            var go = new GameObject("Errand: Sergeant Ira"); go.transform.SetParent(ira.transform, false);
            var mp = go.AddComponent<LuminarUsePoint>(); mp.action = LuminarUsePoint.ActionKind.Errand; mp.errand = "q9b"; mp.verb = "Talk to"; mp.label = "a soldier of the watch, sitting with his back to the wall"; mp.reach = 2.2f;
            mp.lines = new[] {
                "(A soldier of Hellgate's watch sits against the wall behind the lightning, his spear across his knees, staring at the bolt.)",
                "“I came for the General's trumpet. I thought if I found it I'd blow it, and the end would come, and we could all stop.”",
                "“Then the lightning shut me in, and I sat here two days with nothing to do but wait. And I thought: that's all he ever asked of us. Keep the gate till the end comes. Not bring it.”",
                "(You hold Ruth's shield up in the bolt, and he comes through behind it, and goes back up to the gate.)" };
            cPoints.Add(mp);
            var mspot = new GameObject("Sergeant Ira (errand)").AddComponent<LuminarErrandSpot>(); mspot.transform.SetParent(cata, false); mspot.errand = "q9b"; mspot.hideWhenFound = new[] { ira };
        }
        // Brother Jude's: the book of names, on its lectern in the little crypt behind the roots
        {
            Vector3 at = Gd(28f, 61f, 2.5f);
            var book = new GameObject("The Book of Names").transform; book.SetParent(cata, false);
            Deco2(book, "Lectern (gone green)", at + new Vector3(0, 0.55f, 0), new Vector3(0.6f, 1.1f, 0.5f), Quaternion.identity, Matte("Verdigris Bronze", new Color(0.32f, 0.48f, 0.40f)));
            Deco2(book, "The Book of Names (ten thousand)", at + new Vector3(0, 1.18f, 0), new Vector3(0.6f, 0.16f, 0.44f), Quaternion.Euler(-12, 0, 0), Matte("Book Leather", new Color(0.42f, 0.18f, 0.14f)));
            var go = new GameObject("Errand: the book of names"); go.transform.SetParent(cata, false); go.transform.position = at + new Vector3(0, 0, -1.0f);
            var bp = go.AddComponent<LuminarUsePoint>(); bp.action = LuminarUsePoint.ActionKind.Errand; bp.errand = "q9c"; bp.verb = "Take"; bp.label = "a great book on a lectern"; bp.reach = 1.8f;
            cPoints.Add(bp);
            var bspot = go.AddComponent<LuminarErrandSpot>(); bspot.errand = "q9c"; bspot.hideWhenFound = new[] { book.gameObject };
        }

        // ---------- the demons, the warden, and the gates ----------
        var hallClear = new GameObject("Pilgrims' Hall Demons (clear)").AddComponent<LuminarRoomClear>(); hallClear.transform.SetParent(cata, false);
        hallClear.dungeon = Cata; hallClear.id = "hall"; hallClear.claws = hallDemons.ToArray();
        hallClear.message = "The pilgrims' hall falls quiet. The bars over the alcove in the west wall grind up.";
        var wetClear = new GameObject("Void Galleries (clear)").AddComponent<LuminarRoomClear>(); wetClear.transform.SetParent(cata, false);
        wetClear.dungeon = Cata; wetClear.id = "galleries"; wetClear.claws = drowned.ToArray();
        wetClear.message = "The Void Warden falls, the dark going out of it like smoke. In the west wall a gate grinds up on the chamber of the light-shaft.";
        foreach (var t in pendingGates)
        {
            Vector3 p = new Vector3(t.x, t.y, t.z); float gh = Mathf.Min(t.h, 4.2f);
            var root = new GameObject("Iron Gate " + t.id).transform; root.SetParent(cata, false); root.position = p;
            for (float o = -t.w / 2 + 0.13f; o < t.w / 2; o += 0.26f)
            { var bar = Solid("Bar", root, p + (t.ax ? new Vector3(o, gh / 2, 0) : new Vector3(0, gh / 2, o)), new Vector3(0.08f, gh, 0.08f), Quaternion.identity, cIron); bar.isStatic = false; Object.DestroyImmediate(bar.GetComponent<Collider>()); }
            var block = Solid("Gate (blocks)", root, p + Vector3.up * gh / 2, t.ax ? new Vector3(t.w, gh, 0.14f) : new Vector3(0.14f, gh, t.w), Quaternion.identity, cStone, cWall);
            block.isStatic = false; block.GetComponent<Renderer>().enabled = false;
            if (t.h > gh + 0.1f) CB("Gate Lintel", t.x - (t.ax ? t.w / 2 : 0.75f), t.y + gh + 0.3f, t.z - (t.ax ? 0.75f : t.w / 2), t.x + (t.ax ? t.w / 2 : 0.75f), t.y + t.h + 0.1f, t.z + (t.ax ? 0.75f : t.w / 2), cStone);
            if (t.id == "4")   // the sealed vault: a gold mouth set in black iron, like the bell of a horn turned to the wall
            {
                var seal = new GameObject("The Sealed Vault's Gold Mouth").transform; seal.SetParent(root, false);
                Deco2(seal, "Gold Mouth", p + new Vector3(0, gh * 0.55f, 0.1f), new Vector3(0.8f, 0.8f, 0.12f), Quaternion.identity, oilGold);
                Deco2(seal, "Its Throat", p + new Vector3(0, gh * 0.55f, 0.16f), new Vector3(0.4f, 0.4f, 0.04f), Quaternion.identity, cDark);
                ToolGate("trumpet-vault", "trumpet", "The sealed vault", p + Vector3.forward * 1.4f, new[] { root.gameObject }, null,
                    new[] { "A gate of black iron with a gold mouth set in it, like the bell of a horn turned to the wall.", "No key fits it. The brothers' mark over it: a trumpet, and a cross, and the words “at the last”." },
                    new[] { "One note on the trumpet: clear, and long, and it does not echo. The vault gate goes up as if it had been waiting for it.", "“In a moment, in the twinkling of an eye, at the last trump.” (1 Corinthians 15:52)" });
                continue;
            }
            if (t.id == "8")   // the reliquary, sealed for the knights' oil
            {
                var seal = new GameObject("The Reliquary Seal").transform; seal.SetParent(root, false);
                Deco2(seal, "Seal Stone", p + new Vector3(0.14f, gh * 0.6f, 0), new Vector3(0.1f, 1.0f, 1.0f), Quaternion.identity, cStone);
                Deco2(seal, "Seal: a Cross over a Shell", p + new Vector3(0.22f, gh * 0.6f, 0), new Vector3(0.04f, 0.7f, 0.12f), Quaternion.identity, silver);
                ToolGate("reliquary", "oil", "The pilgrims' reliquary", p + Vector3.right * 1.4f, new[] { root.gameObject }, null,
                    new[] { "A little reliquary behind a grille, a seal of stone over it: a cross over a scallop shell. The stone round the seal is dark, as if it had been oiled once.", "It has no keyhole. A pilgrim's offering, set apart. It wants anointing." },
                    new[] { "You touch Samuel's oil to the seal. It drinks it, and goes dark, and the grille swings in on what the pilgrims left: the little gifts of ten thousand people who came a long way to pray." });
                continue;
            }
            MonoBehaviour[] sw = t.id == "1" ? new MonoBehaviour[] { plate } : t.id == "2" ? new MonoBehaviour[] { hallClear } : t.id == "5" ? new MonoBehaviour[] { wetClear }
                               : t.id == "7" ? rods.Cast<MonoBehaviour>().ToArray() : new MonoBehaviour[] { discs.Count > 0 ? discs[0] : null };
            string msg = t.id == "1" ? "The ossuary-stone grinds onto the plate, and the bars over the little alcove in the south wall go up."
                       : t.id == "7" ? "The third rod takes the charge, and all three ring out together, and the little gate in the east wall rattles up."
                       : t.id == "6" ? "The light strikes the sun-disc, and the gate over the stair going down grinds up. To the tomb." : "";
            var lk = new GameObject("Iron Gate " + t.id + " (lock)").AddComponent<LuminarLock>(); lk.transform.SetParent(cata, false);
            lk.slide = root; lk.slideBy = new Vector3(0, gh + 0.2f, 0); lk.switches = sw; lk.message = msg;
        }

        // ---------- the little crypt, in the dark ----------
        var dark = new GameObject("The Little Crypt (no torch burns)").AddComponent<LuminarDarkZone>(); dark.transform.SetParent(cata, false);
        dark.boxes = plan.things.Where(t => t.t == "dark").Select(t => { var b = new Bounds(); b.SetMinMax(new Vector3(t.x, t.y, t.z), new Vector3(t.x1, t.y1, t.z1)); return b; }).ToArray();
        dark.gutter = "The torch gutters and goes out. The dark in the little crypt is the kind that drinks a flame.";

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
        map.dungeon = Cata; map.title = "The Ossuary of the Pilgrims"; map.rooms = cRooms.ToArray();
        map.intro = new[] {
            "Dry bone and old smoke, and a quiet so deep it hums. The pilgrims who died at Hellgate's gate are laid here, shelf over shelf: ten thousand of them.",
            "The cathedral overhead is bound by the dark. The way to it is down, through the ossuary, and then up through the mountain.",
            "Everything you have been given will be wanted here, knight. Doors stay open once opened; halls stay cleared. Look for keys, and the map." };
        BuildHud(knight, interactor, null, mockupLayout: true, questTitle: "The Trumpet at the Gate", questStep: "Find the way through the pilgrims' ossuary to the cathedral");
        Save(scene, HellOssuaryScene);
        Cata = "cata0";
        Debug.Log($"[Luminar] Hellgate's ossuary: {plan.boxes.Length} pieces of rock, {cRooms.Count} rooms on the map, {cPoints.Count} things to use, {allClaws.Count} demons.");
    }

    // General Michael's tomb under its dome: empty, a long trumpet of old gold where he lay, and the dust has not settled on it
    static void BuildMichaelTomb(Vector3 at, Material gold)
    {
        CB("Tomb Dais", at.x - 3.5f, at.y, at.z - 3f, at.x + 3.5f, at.y + 0.3f, at.z + 3f, cDark);
        Sarcophagus(at + Vector3.up * 0.3f, 0f, open: true);
        var relic = new GameObject("The Trumpet in the Tomb").transform; relic.SetParent(cata, false);
        Vector3 h0 = at + new Vector3(1.2f, 0.4f, -1.4f);
        Deco2(relic, "Trumpet (the tube)", h0 + new Vector3(0, 0, 0.5f), new Vector3(0.07f, 0.07f, 1.4f), Quaternion.Euler(0, -15, 0), gold);
        Deco2(relic, "Trumpet (the bell)", h0 + new Vector3(0.3f, 0, 1.25f), new Vector3(0.36f, 0.36f, 0.2f), Quaternion.Euler(0, -15, 0), gold);
        Deco2(relic, "Trumpet (the mouthpiece)", h0 + new Vector3(-0.2f, 0, -0.2f), new Vector3(0.09f, 0.09f, 0.14f), Quaternion.Euler(0, -15, 0), gold);
        var light = new GameObject("A Light like Morning").AddComponent<Light>(); light.transform.SetParent(cata, false); light.transform.position = at + Vector3.up * 8f;
        light.type = LightType.Spot; light.spotAngle = 45f; light.range = 16f; light.intensity = 2.8f; light.color = new Color(1f, 0.93f, 0.80f); light.transform.rotation = Quaternion.Euler(90, 0, 0);
        var ghostRoot = new GameObject("General Michael (in light)"); ghostRoot.transform.SetParent(cata, false);
        ghostRoot.transform.SetPositionAndRotation(at + new Vector3(0, 0.3f, 2.4f), Quaternion.Euler(0, 180f, 0));
        Material glow = Glow("Cata Ghost Light", new Color(1f, 0.92f, 0.78f), 1.6f);
        BuildHuman(ghostRoot.transform, new HumanLook { skin = glow, hair = glow, top = glow, top2 = glow, legs = glow, boots = glow, belt = glow, dark = Glow("Cata Ghost Eyes", new Color(1f, 1f, 1f), 3f) });
        var ghostLight = new GameObject("Ghost Light").AddComponent<Light>(); ghostLight.transform.SetParent(ghostRoot.transform, false); ghostLight.transform.localPosition = new Vector3(0, 1.4f, 0.4f);
        ghostLight.type = LightType.Point; ghostLight.range = 12f; ghostLight.intensity = 2.5f; ghostLight.color = new Color(1f, 0.92f, 0.78f);
        var tombGo = new GameObject("The Tomb"); tombGo.transform.SetParent(cata, false); tombGo.transform.position = at + Vector3.back * 1.6f;
        var tomb = tombGo.AddComponent<LuminarTomb>();
        tomb.dungeon = Cata; tomb.general = "General Michael"; tomb.tool = "trumpet"; tomb.place = "the pilgrims' ossuary under Hellgate"; tomb.cleanFlag = "chapel:9";
        tomb.ghost = ghostRoot; tomb.relicInDust = relic.gameObject;
        tomb.open = new[] { "The tomb lies open, the lid pushed aside, and it is empty. Only a long trumpet of old gold lies where he was laid, and the dust has not settled on it.", "You kneel. And the dome fills with a light like morning." };
        tomb.vision = new[] {
            "Do not be afraid. I am not a ghost, knight. I am dead, and my body is not here.",
            "I kept Hellgate's gate twenty years. I fought as if the last day hung on the strength of my arm, as if the ending were mine to hold up. I had no rest in me, and no joy.",
            "When the Void Champion came, it offered to take the weight. It showed me an ending with nothing on the other side of it, and for one moment I was grateful, and I lay down. But the dead are not lost to God. He lets you see me now, as He sees me.",
            "Before you go up, answer the lie it told me, the one I nearly believed." };
        tomb.question = "The lie was: “There is nothing after. The last day ends in silence, and the silence is all.” Which word answers it?";
        tomb.answers = new[] { "“For the Lord himself shall descend from heaven with a shout, with the voice of the archangel.” (1 Thessalonians 4:16)",
                               "“Weeping may endure for a night, but joy cometh in the morning.” (Psalm 30:5)",
                               "“They are new every morning: great is thy faithfulness.” (Lamentations 3:23)",
                               "“While we were yet sinners, Christ died for us.” (Romans 5:8)" };
        tomb.right = 0;
        tomb.wrong = new[] { "That is a true word, and a kind one. But the lie is about the last day itself. What does the Word say will break the silence at the end?" };
        tomb.give = new[] {
            "A shout, and the archangel's voice, and the trump of God. The last day does not end in silence. It ends with the Lord Himself coming down, and the dead in Christ rising first. That is the lie answered.",
            "Then take my trumpet. I never once blew it. I thought it was for the end, and the end was mine to keep away.",
            "Sound it at the sealed vault in the void galleries and the vault will open. The great key is inside.",
            "In the nave the Champion drains your hope while you hold back, and gives it back while you strike. Strike. Its voids will offer you rest: they mend it, not you. Do not stand in them. The ending is not yours to hold up, knight. It is His to bring.",
            "“For the trumpet shall sound, and the dead shall be raised incorruptible, and we shall be changed.” (1 Corinthians 15:52)" };
        tomb.again = new[] { "Go up, knight, to the void galleries. Sound the trumpet at the sealed vault, one note, and the great key is yours.",
            "Then the great door in the pilgrims' hall, and the long stair, and the nave.",
            "The thing up there will offer you rest. Do not take rest from it. Take it from Him, and keep striking." };
        tomb.clean = new[] { "Still empty, and now it always will be. The pilgrims' children have laid palm branches over it.",
            "“He is not here: for he is risen.” (Matthew 28:6) The General keeps the gate again, and sleeps at night." };
        tomb.journal = "Down in the ossuary under Hellgate I found General Michael's tomb empty: his body hangs in the nave. The Lord gave me a vision of him. He held up the ending by the strength of his arm until the Void Champion offered him an ending with nothing after it; 1 Thessalonians 4:16 answers that lie: the Lord Himself shall descend with a shout and the trump of God, and the dead in Christ shall rise. He gave me his trumpet to sound at the sealed vault, and told me the ending is not mine to hold up.";
        tomb.toast = "Michael's Trumpet is yours. Sound it at the sealed vault in the void galleries.";
        var kneel = tombGo.AddComponent<LuminarUsePoint>(); kneel.action = LuminarUsePoint.ActionKind.Kneel; kneel.label = "the General's tomb"; kneel.tomb = tomb; kneel.reach = 2.4f;
        cPoints.Add(kneel);
    }

    // The pilgrims' ossuary just inside the Great Gate, in the First Circle: a low vaulted house of grey stone, a scallop
    // shell over its door, the door sealed with a great stone with an iron ring in it. "A crook could drag it clear":
    // with Aiden's staff the stone comes away, and the stair goes down into the Ossuary of the Pilgrims (menu 27).
    static void PilgrimOssuary(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer, List<LuminarUsePoint> points)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.05f);
        float W = b.w, D = b.d, H = 3.2f;
        Material shellM = Matte("Scallop Shell", new Color(0.88f, 0.80f, 0.70f));
        foreach (int s in new[] { -1, 1 }) f.Put("Ossuary Side Wall", new Vector3(s * (W / 2 - 0.3f), H / 2, 0), new Vector3(0.6f, H, D), hgAshlar, default, true, true);
        f.Put("Ossuary Back Wall", new Vector3(0, H / 2, -D / 2 + 0.3f), new Vector3(W, H, 0.6f), hgAshlar, default, true, true);
        foreach (int s in new[] { -1, 1 }) f.Put("Ossuary Front (beside the door)", new Vector3(s * (W / 4 + 0.45f), H / 2, D / 2 - 0.3f), new Vector3(W / 2 - 0.9f, H, 0.6f), hgAshlar, default, true, true);
        f.Put("Lintel", new Vector3(0, H - 0.4f, D / 2 - 0.3f), new Vector3(1.8f, 0.8f, 0.6f), hgAshlarDark);
        f.Put("Vaulted Roof", new Vector3(0, H + 0.35f, 0), new Vector3(W + 0.3f, 0.7f, D + 0.3f), hgAshlarDark);
        f.Put("Roof Ridge", new Vector3(0, H + 0.85f, 0), new Vector3(0.6f, 0.4f, D + 0.3f), hgAshlarDark);
        f.Put("Scallop Shell (over the door)", new Vector3(0, H - 0.25f, D / 2 + 0.03f), new Vector3(0.7f, 0.5f, 0.06f), shellM, default, false);
        f.Put("The Dark Within", new Vector3(0, 1.2f, D / 2 - 0.62f), new Vector3(1.6f, 2.3f, 0.05f), Matte("Cata Pitch Dark", new Color(0.005f, 0.005f, 0.005f)), default, false);
        var sealed_ = new GameObject("The Seal-stone (until the crook)"); sealed_.transform.SetParent(f.root, false);
        foreach (var go in new[] {
            f.Put("Seal-stone", new Vector3(0, 1.15f, D / 2 + 0.05f), new Vector3(1.9f, 2.3f, 0.45f), hgAshlar),
            f.Put("Iron Ring in it", new Vector3(0, 1.2f, D / 2 + 0.32f), new Vector3(0.06f, 0.38f, 0.38f), vIron, default, false) })
            go.transform.SetParent(sealed_.transform, true);
        var lookP = new GameObject("The Ossuary Door").AddComponent<LuminarUsePoint>(); lookP.transform.SetParent(sealed_.transform, false);
        lookP.transform.position = f.World(new Vector3(-1.3f, 0, D / 2 + 1.3f));
        lookP.action = LuminarUsePoint.ActionKind.Talk; lookP.verb = "Look at"; lookP.label = b.name; lookP.speaker = b.name; lookP.reach = 2.2f;
        lookP.lines = b.lines != null && b.lines.Length > 0 ? b.lines : new[] { "A sealed ossuary." };
        points.Add(lookP);
        var wayIn = new GameObject("The Ossuary Stair (open)"); wayIn.transform.SetParent(f.root, false);
        var dragged = f.Put("Seal-stone (dragged aside)", new Vector3(W / 2 + 0.9f, 0.6f, D / 2 + 0.8f), new Vector3(1.9f, 0.45f, 2.3f), hgAshlar, new Vector3(0, 14, 0));
        dragged.transform.SetParent(wayIn.transform, true);
        var enter = new GameObject("Down the Ossuary Stair").AddComponent<LuminarUsePoint>(); enter.transform.SetParent(wayIn.transform, false);
        enter.transform.position = f.World(new Vector3(0, 0, D / 2 + 0.8f));
        enter.action = LuminarUsePoint.ActionKind.Enter; enter.label = "the ossuary stair (down to the pilgrims)"; enter.reach = 2.2f;
        enter.scene = HellOssuaryScene; enter.arriveAt = "Ossuary Stair Foot";
        enter.lines = new[] { "Behind the stone a stair goes down into dry bone and old smoke, and a quiet so deep it hums.", "Ten thousand pilgrims are down there, shelf over shelf. And beyond them, a way up through the mountain to the cathedral." };
        points.Add(enter);
        var gateGo = new GameObject("The Iron Ring (drag the stone clear)"); gateGo.transform.SetParent(f.root, false);
        gateGo.transform.position = f.World(new Vector3(0, 0, D / 2 + 1.4f));
        var tg = gateGo.AddComponent<LuminarToolGate>();
        tg.dungeon = "cata9"; tg.id = "ossuary-door"; tg.tool = "staff"; tg.title = "The seal-stone";
        tg.blockers = new[] { sealed_ }; tg.reveal = new[] { wayIn };
        tg.hint = new[] { "A great stone sealed across the ossuary door, an iron ring let into it. You haul on the ring with both hands and it does not stir.", "Something with a long reach and a hook would get a purchase on it. A crook could drag it clear." };
        tg.opened = new[] { "You hook the Shepherd's Staff through the iron ring and lean back on it, and the stone grinds, and tips, and comes away from the door.", "Behind it, a stair going down. The air that comes up it is dry, and old, and very still." };
        var gp = gateGo.AddComponent<LuminarUsePoint>(); gp.action = LuminarUsePoint.ActionKind.Gate; gp.label = "the iron ring in the seal-stone"; gp.gate = tg; gp.reach = 2.2f;
        points.Add(gp);
        var outside = new GameObject("The Pilgrims' Ossuary (outside)"); outside.transform.SetParent(f.root, false);
        outside.transform.localPosition = new Vector3(0, 0.1f, D / 2 + 2.6f); outside.transform.localRotation = Quaternion.identity;
        var place = f.root.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 9f;
    }
}
