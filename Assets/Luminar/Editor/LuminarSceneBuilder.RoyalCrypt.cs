using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Menu 23: Stormgate's royal crypt, the Crypt of the Kings, under the Royal Circle (chapter 8's dungeon). The plan is
// redrawn for Unity by Tools/dungeons/royalcrypt_plan.py (the browser's puzzles and story kept: catacomb.js LV[7]) and
// turned into boxes by royalcrypt.py (Editor/Plans/royalcrypt.json); Ruth's tomb is the browser's own.
//  - down the Royal Mausoleum's stair into the Rotunda of the Founder (his tomb and effigy in the middle), and north up the
//    Kings' Gallery, the kings of Stormgate on their tombs either side, crowned effigies, their swords on their breasts;
//  - the Crypt Hall at its head (demons; clear them and the map alcove opens), the bell-loft under its pulley (Lydia's
//    rope), the great door north to the Guards' Rest and the stair up to the nave on the Temple Mount;
//  - west, the Guard's Ossuary: the king's guard with their shields over them; set the stone block on the plate and the
//    bars over the key's alcove lift; Ira's tomb (Old Benaiah's errand); a walled-up tomb (the hammer);
//  - east, the People's Catacombs, every citizen by name, in the dark (the lantern); the compass;
//  - through the locked door in the gallery and down to the Storm Galleries: the storm-columns' lightning (LuminarStorm)
//    throws you back until you have Ruth's shield; then raise it in a bolt and turn it on the copper rods; three rods open
//    the vault of the great key. Uriah sheltering in the pocket the bolts cut off; the guard roll behind the lightning; the
//    Stormbound Warden; beat it and the stair goes down to Ruth's tomb: her vision, her question, her shield.
public static partial class LuminarSceneBuilder
{
    public const string RoyalCryptScene = "StormgateCrypt";
    public const string StormNaveScene = "StormgateSanctum";

    [MenuItem("Luminar/23. Build Stormgate Royal Crypt (the Crypt of the Kings)", priority = 23)]
    public static void BuildRoyalCrypt()
    {
        if (!TmpReady()) return;
        string path = Path.Combine(Application.dataPath, "Luminar/Editor/Plans/royalcrypt.json");
        if (!File.Exists(path)) { Debug.LogError("Luminar: the royal crypt's plan is missing (Assets/Luminar/Editor/Plans/royalcrypt.json). Run Tools/dungeons/royalcrypt.py."); return; }
        var plan = JsonUtility.FromJson<CSPlan>(File.ReadAllText(path));
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Cata = "cata7";
        cWall = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var sun = GameObject.Find("Directional Light"); if (sun != null) Object.DestroyImmediate(sun);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.13f, 0.14f, 0.18f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 10f; RenderSettings.fogEndDistance = 52f;
        RenderSettings.fogColor = new Color(0.07f, 0.08f, 0.11f);
        var cam = Camera.main; if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.03f, 0.035f, 0.05f); }

        StormgateMaterials();
        cata = new GameObject("The Crypt of the Kings").transform;
        cStone = kStone = Matte("Crypt Limestone", new Color(0.62f, 0.60f, 0.56f));
        cFloor = kFloor = Matte("Crypt Flags", new Color(0.50f, 0.48f, 0.45f));
        cDark = kDark = Matte("Crypt Shadow", new Color(0.18f, 0.19f, 0.22f));
        Material slate = Matte("Storm Slate", new Color(0.26f, 0.29f, 0.34f)), copper = Mat("Storm Copper", new Color(0.70f, 0.42f, 0.24f));
        Material boltM = Glow("Lightning", new Color(0.80f, 0.92f, 1f), 3.2f), stormGlow = Glow("Storm-light", new Color(0.55f, 0.75f, 1f), 1.6f);
        Material marble = sgMarble, gilt = sgGold, blue = sgBlue;
        cBone = Matte("Yard Bone", new Color(0.86f, 0.82f, 0.70f));
        cWood = sgOak;
        cIron = Mat("Village Iron", new Color(0.30f, 0.30f, 0.32f));
        cGold = Mat("Knight Gold", new Color(0.83f, 0.66f, 0.29f));
        cMoss = cDark; fCaveRock = slate; fFrost = cStone;
        sCrypt = cStone; sCryptDark = cDark;
        cPoints = new List<LuminarUsePoint>();
        cRooms = new List<LuminarDungeonMap.Room>();
        var hallDemons = new List<LuminarClaw>(); var stormFoes = new List<LuminarClaw>(); var other = new List<LuminarClaw>();

        var zones = plan.things.Where(t => t.t == "zone").Select(t => (t.s, UnityEngine.Rect.MinMaxRect(t.x, t.z, t.x1, t.z1))).ToList();
        bool Caves(Vector3 q) => InZone(zones, "cave", q);

        // ---------- the rock: dressed limestone everywhere, slate in the storm galleries ----------
        var stormRoomR = plan.rooms.FirstOrDefault(r => r.name == "The Storm Galleries");
        bool InStorm(float x, float z) => stormRoomR != null && x >= stormRoomR.x0 - 2f && x <= stormRoomR.x1 + 2f && z >= stormRoomR.z0 - 2f && z <= stormRoomR.z1 + 2f;
        var rockRoot = new GameObject("Rock").transform; rockRoot.SetParent(cata, false);
        var keepCata = cata; cata = rockRoot;
        foreach (var b in plan.boxes)
        {
            var a = b.a; bool st = InStorm((a[0] + a[3]) / 2, (a[2] + a[5]) / 2);
            switch (b.k)
            {
                case "floor": CB("Floor", a[0], a[1], a[2], a[3], a[4], a[5], st ? slate : cFloor); break;
                case "step": CB("Step", a[0], a[1], a[2], a[3], a[4], a[5], cStone); break;
                case "roof": CB("Vault", a[0], a[1], a[2], a[3], a[4], a[5], cDark); break;
                default: CB("Crypt Wall", a[0], a[1], a[2], a[3], a[4], a[5], st ? slate : cStone); break;
            }
        }
        cata = keepCata;
        foreach (var r in plan.rooms) cRooms.Add(new LuminarDungeonMap.Room { name = r.name, min = new Vector2(r.x0, r.z0), max = new Vector2(r.x1, r.z1), floorY = r.y });
        var rects = new Dictionary<string, (UnityEngine.Rect r, float y)>();
        foreach (var t in plan.things.Where(t => t.t == "clearrect")) rects[t.id] = (UnityEngine.Rect.MinMaxRect(t.x, t.z, t.x1, t.z1), t.y);
        bool InClear(string id, CSThing t) => rects.TryGetValue(id, out var q) && q.r.Contains(new Vector2(t.x, t.z)) && Mathf.Abs(t.y - q.y) < 0.6f;
        Material niche = Matte("Crypt Niche", new Color(0.06f, 0.06f, 0.08f)), shroud = Matte("Shroud", new Color(0.80f, 0.78f, 0.72f)), shroud2 = Matte("Shroud (old)", new Color(0.66f, 0.62f, 0.55f));
        RCRoom RoomOf(string nm) => plan.rooms.FirstOrDefault(r => r.name == nm);
        bool InRoom(string nm, Vector3 q, float pad = 0.5f) { var r = RoomOf(nm); return r != null && q.x >= r.x0 - pad && q.x <= r.x1 + pad && q.z >= r.z0 - pad && q.z <= r.z1 + pad && Mathf.Abs(q.y - r.y) < 3f; }
        var stormCols = new List<LuminarStorm.Column>(); var rods = new List<LuminarStormRod>();
        LuminarPressurePlate plate = null;

        Transform tombArrive = null, tombBack = null;
        var downPoints = new List<LuminarUsePoint>(); var upPoints = new List<LuminarUsePoint>();
        var pendingGates = new List<CSThing>();
        int ringN = 0, rodN = 0, kingN = 0;
        string[] kings = { "Aldred the Founder", "Edwin", "Oswin the Builder", "Cuthbert", "Alfred the Lawgiver", "Edgar", "Athelstan", "Wulfric", "Ethelred", "Osric", "Alaric" };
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
                        ch.lines = new[] { "Heavy, gold, and humming faintly in your hand. A shield and a cross are cut into its bow.", "It opens the great door at the head of the crypt hall, and the stair to the nave, where the guardian waits." };
                    break;
                }
                case "tablet": Tablet(p, t.yaw, t.title, t.lines); break;
                case "book": Book(p, t.yaw, t.title, t.lines); break;
                case "sarcophagus":
                    if (InRoom("The Kings' Gallery", p) || InRoom("The Rotunda of the Founder", p))   // a king on his tomb: a marble effigy, crowned, his sword on his breast
                    {
                        Quaternion r = Quaternion.Euler(0, t.yaw, 0);
                        Solid("Royal Tomb", cata, p + Vector3.up * 0.45f, new Vector3(1.2f, 0.9f, 2.5f), r, marble, cWall);
                        Deco2(cata, "Tomb Moulding", p + Vector3.up * 0.86f, new Vector3(1.32f, 0.1f, 2.62f), r, gilt);
                        Deco2(cata, "Effigy (robe)", p + Vector3.up * 1.05f + r * new Vector3(0, 0, -0.1f), new Vector3(0.62f, 0.3f, 1.7f), r, marble);
                        Deco2(cata, "Effigy (head)", p + Vector3.up * 1.12f + r * new Vector3(0, 0, -0.95f), new Vector3(0.3f, 0.3f, 0.32f), r, marble);
                        Deco2(cata, "Effigy (pillow)", p + Vector3.up * 0.98f + r * new Vector3(0, 0, -1.0f), new Vector3(0.5f, 0.12f, 0.36f), r, blue);
                        Deco2(cata, "Effigy (sword)", p + Vector3.up * 1.24f + r * new Vector3(0, 0, 0.05f), new Vector3(0.07f, 0.04f, 1.2f), r, gilt);
                        Deco2(cata, "Effigy (crown, laid at his feet)", p + Vector3.up * 1.0f + r * new Vector3(0, 0, 1.05f), new Vector3(0.36f, 0.16f, 0.36f), r, gilt);
                        string kn = kings[Mathf.Min(kingN, kings.Length - 1)]; kingN++;
                        Tablet(p + r * new Vector3(0, 0, 1.4f), t.yaw, "King " + kn, InRoom("The Rotunda of the Founder", p)
                            ? new[] { "ALDRED THE FOUNDER, FIRST KING OF STORMGATE.", "He laid the Temple Mount's first stone before he laid his own hall's.", "“Except the LORD build the house, they labour in vain that build it.” — Psalm 127:1" }
                            : new[] { "KING " + kn.ToUpper() + ", WHO RULED IN STORMGATE.", "His crown is at his feet. All of them are: the Founder's rule." });
                        break;
                    }
                    Sarcophagus(p, t.yaw);
                    { var sh = Solid("Shield on the Lid", cata, p + new Vector3(0, 0.98f, 0), new Vector3(0.7f, 0.06f, 0.7f), Quaternion.Euler(0, t.yaw + 45, 0), blue); Object.DestroyImmediate(sh.GetComponent<Collider>()); }
                    break;
                case "pillar":
                    if (InStorm(p.x, p.z)) { Stalagmite(p, t.h); Deco2(cata, "Copper Band", p + Vector3.up * 1.6f, new Vector3(1.0f, 0.12f, 1.0f), Quaternion.identity, copper); break; }
                    RomanColumn(cata, p, Mathf.Min(t.h, 9f), 0.9f, cStone, marble);
                    break;
                case "loculi":   // niches: the guard with a shield over each, the people with their names, the kings' household
                {
                    Quaternion r = Quaternion.Euler(0, t.yaw, 0);
                    bool guard = InRoom("The Guard's Ossuary", p), people = InRoom("The People's Catacombs", p);
                    int tiers = Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(t.h, 5.5f) - 0.4f) / 1.05f), 1, people ? 3 : 4);
                    for (int k = 0; k < tiers; k++)
                    {
                        float y = 0.45f + k * 1.05f;
                        var hole = Solid("Niche", cata, p + Vector3.up * (y + 0.32f) + r * new Vector3(0, 0, 0.03f), new Vector3(1.15f, 0.62f, 0.06f), r, niche); Object.DestroyImmediate(hole.GetComponent<Collider>());
                        var arch = Solid("Niche Arch", cata, p + Vector3.up * (y + 0.68f) + r * new Vector3(0, 0, 0.06f), new Vector3(1.3f, 0.12f, 0.1f), r, cStone); Object.DestroyImmediate(arch.GetComponent<Collider>());
                        if ((t.n + k) % 4 == 3) continue;
                        var body = Solid("The Dead (wrapped)", cata, p + Vector3.up * (y + 0.17f) + r * new Vector3(0, 0, 0.1f), new Vector3(1.0f, 0.24f, 0.12f), r, (t.n + k) % 3 == 0 ? shroud2 : shroud); Object.DestroyImmediate(body.GetComponent<Collider>());
                        if (guard) { var sh = Solid("Shield over him", cata, p + Vector3.up * (y + 0.3f) + r * new Vector3(0, 0, 0.18f), new Vector3(0.5f, 0.5f, 0.05f), r, (t.n + k) % 2 == 0 ? blue : cIron); Object.DestroyImmediate(sh.GetComponent<Collider>()); }
                        else { var pl = Solid("Name Plaque", cata, p + Vector3.up * (y - 0.04f) + r * new Vector3(0, 0, 0.12f), new Vector3(0.5f, 0.1f, 0.02f), r, people ? cBone : gilt); Object.DestroyImmediate(pl.GetComponent<Collider>()); }
                    }
                    break;
                }
                case "zone": break;
                case "ladder": SeaLadder(p, t.yaw, t.h); break;
                case "demon":
                {
                    int hp = t.s == "b" ? 80 : t.s == "s" ? 46 : t.s == "c" ? 56 : 50;
                    string nm = t.s == "b" ? "Brute" : t.s == "s" ? "Spitter" : t.s == "c" ? "Clawer" : "Pouncer";
                    bool inHall = InClear("hall", t), inStorm = InClear("storm", t);
                    Fiend(p, hp + 12, 12, "Storm " + nm + (inHall ? " (crypt hall)" : inStorm ? " (storm galleries)" : ""), inHall ? hallDemons : inStorm ? stormFoes : other);
                    break;
                }
                case "warden":
                {
                    var w = MakeClaw(p, 280, 13, "The Stormbound Warden");
                    w.transform.SetParent(cata, true); w.transform.localScale = Vector3.one * 1.75f;
                    stormFoes.Add(w);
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
                    ToolGate("pulley" + ringN, "rope", "An iron pulley over the bell-loft", p + r * Vector3.back * 1.1f, new GameObject[0], new[] { lift.gameObject },
                        new[] { "High in the west wall, the bell-ringers' loft, where they rang the dead to their rest. An iron pulley hangs over its lip. The marble under it is polished smooth; nothing could climb it.", "(A rope cast over the pulley would lift you.)" },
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
                case "storm":   // a storm-column: a column of slate, a copper crown, lightning crawling between its prongs, and its bolt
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
                    var go = new GameObject("Storm-column (read)"); go.transform.SetParent(cata, false); go.transform.position = p - dir * 1.2f;
                    var sp = go.AddComponent<LuminarUsePoint>(); sp.action = LuminarUsePoint.ActionKind.Talk; sp.verb = "Look at"; sp.label = "a storm-column"; sp.reach = 2.2f;
                    sp.lines = new[] { "A column of slate with a crown of copper prongs, and lightning crawling between them, and leaping out, straight as a rule, across the hall.", "It has not stopped in fifteen years. Nothing crosses its bolt, not without a shield made for it." };
                    cPoints.Add(sp);
                    break;
                }
                case "rod":   // a copper rod on a slate base, coiled, waiting for the lightning
                {
                    rodN++;
                    var holder = new GameObject("Copper Rod " + rodN).transform; holder.SetParent(cata, false); holder.position = p;
                    Column(holder, "Rod Base", p, 0.9f, 0.4f, slate);
                    var shaft = Solid("Copper Rod", holder, p + Vector3.up * 1.4f, new Vector3(0.22f, 2.0f, 0.22f), Quaternion.identity, copper, cWall); shaft.isStatic = false;
                    GameObject coil = null;
                    for (int k = 0; k < 5; k++) { coil = Deco2(holder, "Coil", p + Vector3.up * (0.8f + k * 0.28f), new Vector3(0.42f, 0.06f, 0.42f), Quaternion.Euler(0, k * 30, 0), copper); coil.isStatic = false; }
                    var gl = new GameObject("Rod Glow").AddComponent<Light>(); gl.transform.SetParent(holder, false); gl.transform.position = p + Vector3.up * 2.3f;
                    gl.type = LightType.Point; gl.range = 5f; gl.intensity = 0f; gl.color = new Color(0.5f, 0.75f, 1f); gl.shadows = LightShadows.None;
                    var rod = holder.gameObject.AddComponent<LuminarStormRod>(); rod.dungeon = Cata; rod.id = "rod" + rodN; rod.coil = shaft.GetComponent<Renderer>(); rod.glow = gl;
                    rods.Add(rod);
                    var go = new GameObject("Copper Rod (read)"); go.transform.SetParent(holder, false); go.transform.position = p + Vector3.forward * 1.2f;
                    var sp = go.AddComponent<LuminarUsePoint>(); sp.action = LuminarUsePoint.ActionKind.Talk; sp.verb = "Look at"; sp.label = "a copper rod"; sp.reach = 1.8f;
                    sp.lines = new[] { "A copper rod on a slate base, coiled round with copper wire, cold and dark.", "It wants the lightning. Something would have to send it here." };
                    cPoints.Add(sp);
                    break;
                }
                case "plate":   // a stone plate in the floor of the guard's ossuary: something heavy on it lifts the bars over the key
                {
                    var plateGo = new GameObject("The Plate under the Ossuary"); plateGo.transform.SetParent(cata, false); plateGo.transform.position = p;
                    var look = Solid("Plate Stone", plateGo.transform, p + Vector3.up * 0.04f, new Vector3(1.4f, 0.08f, 1.4f), Quaternion.identity, marble);
                    look.isStatic = false; Object.DestroyImmediate(look.GetComponent<Collider>());
                    foreach (var (dx, dz, sx, sz) in new[] { (0f, 0.76f, 1.6f, 0.12f), (0f, -0.76f, 1.6f, 0.12f), (0.76f, 0f, 0.12f, 1.6f), (-0.76f, 0f, 0.12f, 1.6f) })
                    { var rim = Solid("Plate Rim", plateGo.transform, p + new Vector3(dx, 0.02f, dz), new Vector3(sx, 0.04f, sz), Quaternion.identity, gilt); Object.DestroyImmediate(rim.GetComponent<Collider>()); }
                    plate = plateGo.AddComponent<LuminarPressurePlate>(); plate.requireHeavy = true; plate.latch = true; plate.plateVisual = look.transform;
                    var go = new GameObject("Plate (read)"); go.transform.SetParent(plateGo.transform, false); go.transform.position = p + Vector3.back * 1.2f;
                    var sp = go.AddComponent<LuminarUsePoint>(); sp.action = LuminarUsePoint.ActionKind.Talk; sp.verb = "Look at"; sp.label = "a stone plate in the floor"; sp.reach = 1.8f;
                    sp.lines = new[] { "A plate of white stone let into the floor, a gold rim round it. Cut on it: a shield, and under it, THE GUARD KEEPS.", "You stand on it. It does not move. It wants something heavier than one guardsman." };
                    cPoints.Add(sp);
                    break;
                }
                case "block":   // the stone block to set on it (a guard's grave-marker, fallen)
                    MakeCarryable(cata, p, "a fallen grave-marker (heavy)", true, cStone, cPoints);
                    break;
                case "cracked":
                {
                    float wh = Mathf.Min(t.h, 5f);
                    var wall = Solid("Walled-up Tomb Front", cata, p + Vector3.up * wh / 2, t.ax ? new Vector3(t.w, wh, 0.9f) : new Vector3(0.9f, wh, t.w), Quaternion.identity, Matte("Crypt Cracked Wall", new Color(0.55f, 0.53f, 0.50f)), cWall);
                    wall.isStatic = false;
                    ToolGate("walled", "hammer", "A walled-up tomb", p + Vector3.back * 1.4f, new[] { wall }, null,
                        new[] { "Rough stones laid across a tomb-mouth and mortared in a hurry, the mortar cracked through.", "(A smith's hammer would bring it down.)" },
                        new[] { "You swing Miriam's hammer and the old stones come away. Behind them, a little tomb." });
                    break;
                }
                case "exit":
                {
                    var go = new GameObject("Up the Mausoleum Stair"); go.transform.SetParent(cata, false); go.transform.position = p;
                    var ep = go.AddComponent<LuminarUsePoint>(); ep.action = LuminarUsePoint.ActionKind.Enter; ep.label = "the stair up (into the Royal Mausoleum)"; ep.scene = "LuminarWorld"; ep.arriveAt = "The Royal Mausoleum (outside)"; ep.reach = 2f;
                    cPoints.Add(ep);
                    var foot = new GameObject("Mausoleum Stair Foot"); foot.transform.SetParent(cata, false); foot.transform.SetPositionAndRotation(new Vector3(t.arrive[0], t.arrive[1] + 0.05f, t.arrive[2]), Quaternion.Euler(0, t.yaw, 0));
                    for (int k = 0; k < 5; k++) CB("Mausoleum Step", t.x - 0.75f, t.y + k * 0.35f, t.z - 0.75f + k * 0.3f, t.x + 0.75f, t.y + (k + 1) * 0.35f, t.z - 0.75f + (k + 1) * 0.3f, marble);
                    var day = new GameObject("Daylight down the Mausoleum Stair").AddComponent<Light>(); day.transform.SetParent(cata, false); day.transform.position = p + Vector3.up * 3f;
                    day.type = LightType.Point; day.range = 10f; day.intensity = 1.2f; day.color = new Color(0.95f, 0.88f, 0.78f); day.shadows = LightShadows.None;
                    break;
                }
                case "nave":
                {
                    var go = new GameObject("Up to the Nave"); go.transform.SetParent(cata, false); go.transform.position = p;
                    var np = go.AddComponent<LuminarUsePoint>(); np.action = LuminarUsePoint.ActionKind.Enter; np.label = "the stair to the nave"; np.scene = StormNaveScene; np.arriveAt = "Crypt Stair Head"; np.reach = 2f;
                    np.lines = new[] { "The stair goes up and up, under the Royal Circle and into the Temple Mount, toward the cathedral. The air hums, like a storm about to break." };
                    cPoints.Add(np);
                    var foot = new GameObject("Nave Stair Foot"); foot.transform.SetParent(cata, false); foot.transform.SetPositionAndRotation(new Vector3(t.arrive[0], t.arrive[1] + 0.05f, t.arrive[2]), Quaternion.Euler(0, t.yaw, 0));
                    break;
                }
                case "down": case "up":
                {
                    var go = new GameObject(t.t == "down" ? "Down to the Tomb" : "Up to the Storm Galleries"); go.transform.SetParent(cata, false); go.transform.position = p;
                    var sp = go.AddComponent<LuminarUsePoint>(); sp.action = LuminarUsePoint.ActionKind.Enter; sp.reach = 2f;
                    sp.label = t.t == "down" ? "the stair down to the tomb" : "the stair up to the storm galleries";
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
                case "tomb": BuildRuthTomb(p); break;
            }
        }
        foreach (var sp in downPoints) sp.warpTo = tombArrive;
        foreach (var sp in upPoints) sp.warpTo = tombBack;
        var storm = new GameObject("The Storm-columns (LuminarStorm)").AddComponent<LuminarStorm>(); storm.transform.SetParent(cata, false);
        storm.dungeon = Cata; storm.columns = stormCols.ToArray(); storm.rods = rods.ToArray(); storm.wallMask = 1 << cWall;
        { var rf = new GameObject("The Bolt sent on").transform; rf.SetParent(cata, false); var rb = Solid("Bolt", rf, Vector3.zero, Vector3.one, Quaternion.identity, boltM); Object.DestroyImmediate(rb.GetComponent<Collider>()); rb.isStatic = false; storm.reflected = rf; rf.gameObject.SetActive(false); }
        foreach (var r in plan.rooms.Where(r => r.lvl == 0))
        {
            float w = r.x1 - r.x0, d = r.z1 - r.z0; if (w * d < 30f) continue;
            var l = new GameObject("Lamplight (" + r.name + ")").AddComponent<Light>(); l.transform.SetParent(cata, false); l.transform.position = new Vector3((r.x0 + r.x1) / 2, r.y + 4f, (r.z0 + r.z1) / 2);
            l.type = LightType.Point; l.range = Mathf.Clamp(Mathf.Max(w, d) * 0.8f, 8f, 30f); l.intensity = r.name == "The People's Catacombs" ? 0f : r.name == "The Storm Galleries" ? 0.35f : 0.8f;
            l.color = r.name == "The Storm Galleries" ? new Color(0.6f, 0.75f, 1f) : new Color(1f, 0.86f, 0.66f); l.shadows = LightShadows.None;
        }
        // the Kings' Gallery's banners, a blue banner over every tomb, and the vault painted blue with gold stars
        var gal = plan.rooms.FirstOrDefault(r => r.name == "The Kings' Gallery");
        if (gal != null)
            for (float z = gal.z0 + 2f; z < gal.z1 - 1f; z += 6f)
                foreach (int s2 in new[] { -1, 1 })
                {
                    float x = s2 < 0 ? gal.x0 + 0.15f : gal.x1 - 0.15f;
                    Deco2(cata, "Royal Banner", new Vector3(x, gal.y + 4.2f, z), new Vector3(0.05f, 3.2f, 1.2f), Quaternion.identity, blue);
                    Deco2(cata, "Banner Cross", new Vector3(x - s2 * 0.04f, gal.y + 4.6f, z), new Vector3(0.03f, 1.4f, 0.2f), Quaternion.identity, gilt);
                    Deco2(cata, "Banner Cross Arm", new Vector3(x - s2 * 0.04f, gal.y + 4.9f, z), new Vector3(0.03f, 0.2f, 0.7f), Quaternion.identity, gilt);
                }

        // ---------- the errands (the browser's side quests for Stormgate) ----------
        Vector3 Gd(float gx, float gy, float h) => plan.beam == null ? Vector3.zero : new Vector3((gx + plan.beam.ox) * 1.5f, plan.beam.oy + h * 1.5f, (plan.beam.zy - gy) * 1.5f);
        // Old Benaiah's: his brother Ira's tomb in the guard's ossuary, a shield carved at its head, his own on its stand on the lid
        {
            Vector3 at = Gd(23.5f, 34.5f, 2.5f);
            Sarcophagus(at, 90f);
            var carved = Solid("Shield (carved at its head)", cata, at + new Vector3(-1.15f, 0.6f, 0), new Vector3(0.06f, 0.6f, 0.6f), Quaternion.identity, cStone); Object.DestroyImmediate(carved.GetComponent<Collider>());
            var sh = new GameObject("Ira's Shield").transform; sh.SetParent(cata, false);
            Deco2(sh, "Shield Stand", at + new Vector3(0, 1.2f, 0), new Vector3(0.1f, 0.6f, 0.1f), Quaternion.identity, sgOak);
            Deco2(sh, "Ira's Shield", at + new Vector3(0, 1.55f, 0.06f), new Vector3(0.7f, 0.7f, 0.08f), Quaternion.identity, blue);
            Deco2(sh, "Shield Boss", at + new Vector3(0, 1.55f, 0.11f), new Vector3(0.18f, 0.18f, 0.05f), Quaternion.identity, gilt);
            var go = new GameObject("Errand: Ira's tomb"); go.transform.SetParent(cata, false); go.transform.position = at + new Vector3(0, 0, 1.5f);
            var ep = go.AddComponent<LuminarUsePoint>(); ep.action = LuminarUsePoint.ActionKind.Errand; ep.errand = "q7a"; ep.verb = "Kneel at"; ep.label = "the guardsman's tomb with a shield carved at its head"; ep.reach = 1.9f;
            cPoints.Add(ep);
            var spot = go.AddComponent<LuminarErrandSpot>(); spot.errand = "q7a"; spot.hideWhenFound = new[] { sh.gameObject };
        }
        // Leah's: her husband Uriah, sheltering in the pocket the lightning has cut off
        {
            Vector3 at = Gd(36.5f, 49.5f, 0f);
            GameObject uri = Npc("Uriah", at, null, 1f, "soldier");
            uri.transform.SetParent(cata, true); uri.transform.rotation = Quaternion.Euler(0, 200f, 0);
            uri.GetComponent<LuminarRig>().pose = LuminarRig.Pose.SitGround;
            var go = new GameObject("Errand: Uriah"); go.transform.SetParent(uri.transform, false);
            var mp = go.AddComponent<LuminarUsePoint>(); mp.action = LuminarUsePoint.ActionKind.Errand; mp.errand = "q7b"; mp.verb = "Talk to"; mp.label = "a guardsman sitting with his back to the wall"; mp.reach = 2.2f;
            mp.lines = new[] {
                "(A guardsman in the king's blue sits hunched against the wall in a corner the lightning has boxed in, his hands over his ears.)",
                "“I wouldn't wait for the others. I thought I'd be quicker on my own. Then the bolts came on either side of me and I've been sat here since.”",
                "(You hold Ruth's shield up in the bolt and he comes through behind it, close at your back.)",
                "“A guard keeps the others. That's what Ruth's mother used to tell us. I'll go home to Leah now, and I'll tell the whole watch I was a fool.”" };
            cPoints.Add(mp);
            var mspot = new GameObject("Uriah (errand)").AddComponent<LuminarErrandSpot>(); mspot.transform.SetParent(cata, false); mspot.errand = "q7b"; mspot.hideWhenFound = new[] { uri };
        }
        // Sergeant Abner's: the old guard roll in its copper case, behind the lightning
        {
            Vector3 at = Gd(12.5f, 48.6f, 0f);
            var roll = new GameObject("The Guard Roll").transform; roll.SetParent(cata, false);
            Deco2(roll, "Shelf", at + new Vector3(0, 1.0f, 0), new Vector3(1.4f, 0.1f, 0.5f), Quaternion.identity, cStone);
            Deco2(roll, "The Guard Roll (copper case)", at + new Vector3(0, 1.12f, 0), new Vector3(0.9f, 0.14f, 0.14f), Quaternion.identity, copper);
            var go = new GameObject("Errand: the guard roll"); go.transform.SetParent(cata, false); go.transform.position = at + new Vector3(0, 0, -1.0f);
            var bp = go.AddComponent<LuminarUsePoint>(); bp.action = LuminarUsePoint.ActionKind.Errand; bp.errand = "q7c"; bp.verb = "Take"; bp.label = "a long copper case on a shelf"; bp.reach = 1.8f;
            cPoints.Add(bp);
            var bspot = go.AddComponent<LuminarErrandSpot>(); bspot.errand = "q7c"; bspot.hideWhenFound = new[] { roll.gameObject };
        }

        // ---------- the demons, the warden, and the gates ----------
        var hallClear = new GameObject("Crypt Hall Demons (clear)").AddComponent<LuminarRoomClear>(); hallClear.transform.SetParent(cata, false);
        hallClear.dungeon = Cata; hallClear.id = "hall"; hallClear.claws = hallDemons.ToArray();
        hallClear.message = "The crypt hall falls quiet. The bars over the alcove in the east wall grind up.";
        var stormClear = new GameObject("Storm Galleries (clear)").AddComponent<LuminarRoomClear>(); stormClear.transform.SetParent(cata, false);
        stormClear.dungeon = Cata; stormClear.id = "storm"; stormClear.claws = stormFoes.ToArray();
        stormClear.message = "The Stormbound Warden falls, the light going out of it. In the south wall a gate grinds up over a stair going down: to the tomb.";
        foreach (var t in pendingGates)
        {
            Vector3 p = new Vector3(t.x, t.y, t.z); float gh = Mathf.Min(t.h, 4.2f);
            MonoBehaviour[] sw = t.id == "4" ? rods.Cast<MonoBehaviour>().ToArray() : t.id == "1" ? new MonoBehaviour[] { plate } : t.id == "2" ? new MonoBehaviour[] { hallClear } : new MonoBehaviour[] { stormClear };
            string msg = t.id == "4" ? "The third rod takes the charge, and all three ring out together, and in the south wall the vault gate grinds up." : t.id == "1" ? "The plate sinks under the stone, and the bars over the little alcove grind up." : "";
            var root = new GameObject("Iron Gate " + t.id).transform; root.SetParent(cata, false); root.position = p;
            for (float o = -t.w / 2 + 0.13f; o < t.w / 2; o += 0.26f)
            { var bar = Solid("Bar", root, p + (t.ax ? new Vector3(o, gh / 2, 0) : new Vector3(0, gh / 2, o)), new Vector3(0.08f, gh, 0.08f), Quaternion.identity, cIron); bar.isStatic = false; Object.DestroyImmediate(bar.GetComponent<Collider>()); }
            var block = Solid("Gate (blocks)", root, p + Vector3.up * gh / 2, t.ax ? new Vector3(t.w, gh, 0.14f) : new Vector3(0.14f, gh, t.w), Quaternion.identity, cStone, cWall);
            block.isStatic = false; block.GetComponent<Renderer>().enabled = false;
            var lk = new GameObject("Iron Gate " + t.id + " (lock)").AddComponent<LuminarLock>(); lk.transform.SetParent(cata, false);
            lk.slide = root; lk.slideBy = new Vector3(0, gh + 0.2f, 0); lk.switches = sw; lk.message = msg;
            if (t.h > gh + 0.1f) CB("Gate Lintel", t.x - (t.ax ? t.w / 2 : 0.75f), t.y + gh + 0.3f, t.z - (t.ax ? 0.75f : t.w / 2), t.x + (t.ax ? t.w / 2 : 0.75f), t.y + t.h + 0.1f, t.z + (t.ax ? 0.75f : t.w / 2), cStone);
        }

        // ---------- the people's catacombs, in the dark ----------
        var dark = new GameObject("The People's Catacombs (no lamp)").AddComponent<LuminarDarkZone>(); dark.transform.SetParent(cata, false);
        dark.boxes = plan.things.Where(t => t.t == "dark").Select(t => { var b = new Bounds(); b.SetMinMax(new Vector3(t.x, t.y, t.z), new Vector3(t.x1, t.y1, t.z1)); return b; }).ToArray();
        dark.gutter = "The torch gutters and goes out. The air down the lanes is old, and drinks the light.";

        // ===== the knight, the save, the map =====
        var start = plan.things.First(t => t.t == "exit");
        LuminarKnight knight = MakeKnight(new Vector3(start.arrive[0], start.arrive[1] + 0.05f, start.arrive[2]));
        var allClaws = new List<LuminarClaw>(hallDemons); allClaws.AddRange(stormFoes); allClaws.AddRange(other);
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
        map.dungeon = Cata; map.title = "The Crypt of the Kings"; map.rooms = cRooms.ToArray();
        map.intro = new[] {
            "Damp stone and the smell of rain, and a hum in the air like a storm about to break. The kings of Stormgate are buried here, and their guard, and their people: under one roof, the Founder's rule.",
            "The cathedral overhead is bound by the dark. The way to it is down, through the royal crypt.",
            "Lightning still crawls in the old storm-columns. Doors stay open once opened; halls stay cleared. Look for keys, and the map." };
        BuildHud(knight, interactor, null, mockupLayout: true, questTitle: "The Assembly Behind the Doors", questStep: "Find the way through the royal crypt to the cathedral");
        Save(scene, RoyalCryptScene);
        Cata = "cata0";
        Debug.Log($"[Luminar] Stormgate's royal crypt: {plan.boxes.Length} pieces of rock, {cRooms.Count} rooms on the map, {cPoints.Count} things to use, {allClaws.Count} demons, {stormCols.Count} storm-columns, {rods.Count} copper rods.");
    }

    // General Ruth's tomb under its dome: empty, a round shield where she lay, and the damp has not touched it
    static void BuildRuthTomb(Vector3 at)
    {
        CB("Tomb Dais", at.x - 3.5f, at.y, at.z - 3f, at.x + 3.5f, at.y + 0.3f, at.z + 3f, cDark);
        Sarcophagus(at + Vector3.up * 0.3f, 0f, open: true);
        var relic = new GameObject("The Shield in the Tomb").transform; relic.SetParent(cata, false);
        Column(relic, "Round Shield", at + new Vector3(1.4f, 0.36f, -1.2f), 1.0f, 0.08f, sgOak);
        Column(relic, "Shield Rim", at + new Vector3(1.4f, 0.34f, -1.2f), 1.08f, 0.05f, cIron);
        Column(relic, "Shield Boss", at + new Vector3(1.4f, 0.44f, -1.2f), 0.24f, 0.08f, sgGold);
        var light = new GameObject("Light like after a Storm").AddComponent<Light>(); light.transform.SetParent(cata, false); light.transform.position = at + Vector3.up * 8f;
        light.type = LightType.Spot; light.spotAngle = 45f; light.range = 16f; light.intensity = 2.6f; light.color = new Color(0.86f, 0.92f, 1f); light.transform.rotation = Quaternion.Euler(90, 0, 0);
        var ghostRoot = new GameObject("General Ruth (in light)"); ghostRoot.transform.SetParent(cata, false);
        ghostRoot.transform.SetPositionAndRotation(at + new Vector3(0, 0.3f, 2.4f), Quaternion.Euler(0, 180f, 0));
        Material glow = Glow("Cata Ghost Light", new Color(0.70f, 0.82f, 1f), 1.6f);
        BuildHuman(ghostRoot.transform, new HumanLook { skin = glow, hair = glow, top = glow, top2 = glow, legs = glow, boots = glow, belt = glow, dark = Glow("Cata Ghost Eyes", new Color(1f, 1f, 1f), 3f), skirt = true, bun = true });
        var ghostLight = new GameObject("Ghost Light").AddComponent<Light>(); ghostLight.transform.SetParent(ghostRoot.transform, false); ghostLight.transform.localPosition = new Vector3(0, 1.4f, 0.4f);
        ghostLight.type = LightType.Point; ghostLight.range = 12f; ghostLight.intensity = 2.5f; ghostLight.color = new Color(0.75f, 0.85f, 1f);
        var tombGo = new GameObject("The Tomb"); tombGo.transform.SetParent(cata, false); tombGo.transform.position = at + Vector3.back * 1.6f;
        var tomb = tombGo.AddComponent<LuminarTomb>();
        tomb.dungeon = Cata; tomb.general = "General Ruth"; tomb.tool = "shield"; tomb.place = "the royal crypt under Stormgate's Royal Circle"; tomb.cleanFlag = "chapel:7";
        tomb.ghost = ghostRoot; tomb.relicInDust = relic.gameObject;
        tomb.open = new[] { "The tomb lies open, the lid pushed aside, and it is empty. Only a round shield lies where she was laid, and the damp has not touched it.", "You kneel. And the dome fills with a light like the sky after a storm." };
        tomb.vision = new[] {
            "Do not be afraid. I am not a ghost, knight. I am dead, and my body is not here.",
            "I was captain of the king's guard. I kept King Karl's door ten years, and I never once asked after his soul. I counted the stones of Stormgate and not its sheep. I mended the gates while no one preached the Word in his hall.",
            "The thing I guarded him from was already inside him. When the dark came, it was the king's own hand, crackling with storm-light, that struck me down at his side. Within the month the shadow carried me out of this tomb and hung me in the nave. But the dead are not lost to God. He lets you see me now, as He sees me.",
            "The king is up there, knight. The Thunder Lord is in him. Before you go up, answer the lie I lived." };
        tomb.question = "The lie was: “A city is its walls. Keep the stones and you have kept the people, and the church with them.” Which word answers it?";
        tomb.answers = new[] { "“Ye also, as lively stones, are built up a spiritual house, an holy priesthood.” (1 Peter 2:5)",
                               "“So built we the wall; and all the wall was joined together unto the half thereof.” (Nehemiah 4:6)",
                               "“He that hath no rule over his own spirit is like a city that is broken down, and without walls.” (Proverbs 25:28)",
                               "“Moreover Uzziah built towers in Jerusalem at the corner gate, and at the valley gate.” (2 Chronicles 26:9)" };
        tomb.right = 0;
        tomb.wrong = new[] { "That is a true word, and I could have cut it over every gate I mended. But it does not answer the lie. What is the house God builds, knight: stones, or people?" };
        tomb.give = new[] {
            "Lively stones: the people, built up into a house for God. The church was never the walls; the walls were only there to keep it. That is the lie answered.",
            "Then take my shield. I carried it ten years at a door, and never once held it over anyone. Hold it over them.",
            "Raise it (hold Guard) and the lightning breaks on it and does not touch you; turn it to a copper rod and the bolt goes where you send it.",
            "In the storm galleries above, three rods want the lightning. Send it to all three and the vault with the great key will open. And in the nave, the king. Do not strike him. Turn his blows with this, and the storm will come out of him.",
            "“Above all, taking the shield of faith, wherewith ye shall be able to quench all the fiery darts of the wicked.” (Ephesians 6:16)" };
        tomb.again = new[] { "Go up, knight, to the storm galleries. Stand in the lightning with my shield raised: hold your guard, and it will not touch you.",
            "And turn the shield to the copper rods, and the bolt will go where you send it. Three rods, and the vault with the great key opens. There is a little room behind the lightning, too, for anyone with a shield.",
            "Then the great door in the crypt, and the nave. The king is there, knight. It is in him. Do not strike him. Turn his blows, and the storm will come out of him." };
        tomb.clean = new[] { "Still empty, and now it always will be. The guard have hung a shield over it, the way they mark a grave they are glad of.",
            "“He is not here: for he is risen.” (Matthew 28:6) The General keeps the king's door again, and knows the name of everyone who passes it." };
        tomb.journal = "Down in the royal crypt under Stormgate I found General Ruth's tomb empty: her body hangs in the nave. The Lord gave me a vision of her. She kept the king's door and the city's stones and never asked after his soul; the answer to that lie is 1 Peter 2:5: the church is lively stones, the people, built up a spiritual house. She gave me her shield, and told me the king is in the nave with the storm inside him, and not to strike him.";
        tomb.toast = "Ruth's Shield is yours. Raise it (hold Guard) in a storm-column's bolt, and turn it to a copper rod.";
        var kneel = tombGo.AddComponent<LuminarUsePoint>(); kneel.action = LuminarUsePoint.ActionKind.Kneel; kneel.label = "the General's tomb"; kneel.tomb = tomb; kneel.reach = 2.4f;
        cPoints.Add(kneel);
    }
}
