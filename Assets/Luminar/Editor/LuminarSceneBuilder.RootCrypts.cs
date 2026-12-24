using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Menu 14: Thornwood's root-crypts, the woodsmen's ossuary under the deep wood (chapter 4's dungeon). Built from the
// browser's own plan (catacomb.js LV[3]), turned into boxes by Tools/dungeons/rootcrypts.py (Editor/Plans/rootcrypts.json):
//  - the root-stair down from the Old Stones' sunken court; the woodsmen's hall, three storeys high, its demons (clear them
//    and the alcove bars lift: a small key); the root-chasm (vault it with the crook) to the far wing, a small key and a
//    walled-up tomb (the hammer); the cistern (ring the Tide Bell to let it out; a chest glints on its floor); the ivy-wall
//    to the woodsmen's loft; the root-cellar (the compass) and its ledge out of reach (a pulley: a later chapel's rope);
//  - down the locked stair into the dark galleries, where no torch will burn and only the glowing fungus shows the old paths;
//    the Rootbound Warden in his hall (a lever after: the grate up to the cellar, a short way back) and the stair down to
//    General Deborah's tomb, a dome of its own: the vision, her question (Jeremiah 17:9), and Deborah's Lantern;
//  - with the lantern the dark galleries light up and a root-tangle burns; in the middle of the dark, behind one, the heart
//    the roots grow from. Burn it and every root that grew from it withers, the one sealing the vault in the hall too: the
//    great key, the great door, the brothers' rest, and the stair up to the nave (menu 15).
public static partial class LuminarSceneBuilder
{
    public const string RootCryptsScene = "ThornwoodRootCrypts";
    [Serializable] class RCBox { public string k; public float[] a; }
    [Serializable] class RCThing { public string t, id, s, title; public float x, y, z, yaw, w, h, x1, y1, z1, low; public int n, m, lvl; public bool ax; public string[] lines; public float[] arrive; }
    [Serializable] class RCRoom { public string name; public float x0, z0, x1, z1, y; public int lvl; }
    [Serializable] class RCPlan { public RCBox[] boxes; public RCThing[] things; public RCRoom[] rooms; }

    static Material rEarth, rRoot, rRot, rIvy, rMoss;

    // a knot of roots filling a doorway (thick as a man, the rot purple where they split); its pieces block the way
    static List<GameObject> RootTangle(Transform parent, Vector3 floor, bool acrossX, float w, float h, int seed)
    {
        var parts = new List<GameObject>();
        var rng = new System.Random(seed);
        float hh = Mathf.Min(h, 5.5f);
        var wallBlock = Solid("Root Tangle (blocks)", parent, floor + Vector3.up * hh / 2, acrossX ? new Vector3(w, hh, 0.9f) : new Vector3(0.9f, hh, w), Quaternion.identity, rRoot);
        wallBlock.GetComponent<Renderer>().enabled = false; wallBlock.isStatic = false; parts.Add(wallBlock);
        for (int i = 0; i < 14; i++)
        {
            float u = (float)rng.NextDouble() - 0.5f, v = (float)rng.NextDouble();
            Vector3 along = acrossX ? Vector3.right : Vector3.forward;
            var r = Solid("Root", parent, floor + along * u * w + Vector3.up * (0.2f + v * hh * 0.9f) + (acrossX ? Vector3.forward : Vector3.right) * ((float)rng.NextDouble() - 0.5f) * 0.6f,
                          new Vector3(0.22f + (float)rng.NextDouble() * 0.25f, 0.22f + (float)rng.NextDouble() * 0.2f, w * (0.5f + (float)rng.NextDouble() * 0.6f)),
                          Quaternion.LookRotation(acrossX ? Vector3.right : Vector3.forward) * Quaternion.Euler(((float)rng.NextDouble() - 0.5f) * 70f, ((float)rng.NextDouble() - 0.5f) * 40f, 0), i % 5 == 0 ? rRot : rRoot);
            Object.DestroyImmediate(r.GetComponent<Collider>()); r.isStatic = false; parts.Add(r);
        }
        return parts;
    }

    static void Fungus(Vector3 at, float yaw, bool light, Material capA, Material capB)
    {
        var rng = new System.Random((int)(at.x * 7 + at.z * 13));
        for (int i = 0; i < 6; i++)
        {
            Vector3 p = at + Quaternion.Euler(0, yaw + i * 61f, 0) * Vector3.forward * (0.15f + (float)rng.NextDouble() * 0.45f);
            float hgt = 0.1f + (float)rng.NextDouble() * 0.18f;
            var st = Solid("Fungus Stalk", cata, p + Vector3.up * hgt / 2, new Vector3(0.05f, hgt, 0.05f), Quaternion.identity, cBone); Object.DestroyImmediate(st.GetComponent<Collider>());
            var cap = Solid("Glowing Cap", cata, p + Vector3.up * (hgt + 0.03f), new Vector3(0.16f + (float)rng.NextDouble() * 0.1f, 0.07f, 0.16f), Quaternion.Euler(0, i * 30, 0), i % 2 == 0 ? capA : capB); Object.DestroyImmediate(cap.GetComponent<Collider>());
        }
        if (!light) return;
        var l = new GameObject("Fungus Glow").AddComponent<Light>(); l.transform.SetParent(cata, false); l.transform.position = at + Vector3.up * 0.5f;
        l.type = LightType.Point; l.range = 4.5f; l.intensity = 0.9f; l.color = new Color(0.45f, 0.95f, 0.85f); l.shadows = LightShadows.None;
    }

    [MenuItem("Luminar/14. Build Thornwood Root-crypts (the woodsmen's ossuary)", priority = 14)]
    public static void BuildRootCrypts()
    {
        if (!TmpReady()) return;
        string path = Path.Combine(Application.dataPath, "Luminar/Editor/Plans/rootcrypts.json");
        if (!File.Exists(path)) { Debug.LogError("Luminar: the root-crypts' plan is missing (Assets/Luminar/Editor/Plans/rootcrypts.json). Run Tools/dungeons/rootcrypts.py."); return; }
        var plan = JsonUtility.FromJson<RCPlan>(File.ReadAllText(path));
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Cata = "cata3";
        cWall = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var sun = GameObject.Find("Directional Light"); if (sun != null) Object.DestroyImmediate(sun);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.13f, 0.15f, 0.11f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 10f; RenderSettings.fogEndDistance = 52f;
        RenderSettings.fogColor = new Color(0.04f, 0.05f, 0.035f);
        var cam = Camera.main; if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.03f, 0.04f, 0.03f); }

        cata = new GameObject("The Root-crypts").transform;
        cStone = kStone = Matte("Root-crypt Stone", new Color(0.42f, 0.40f, 0.34f));
        cFloor = kFloor = Matte("Root-crypt Earth Floor", new Color(0.30f, 0.25f, 0.18f));
        cDark = kDark = Matte("Root-crypt Dark", new Color(0.14f, 0.13f, 0.10f));
        rEarth = Matte("Root-crypt Earth", new Color(0.26f, 0.21f, 0.15f));
        rRoot = Matte("Root", new Color(0.29f, 0.21f, 0.13f));
        rRot = Glow("Root Rot", new Color(0.42f, 0.23f, 0.55f), 0.5f);
        rIvy = Matte("Crypt Ivy", new Color(0.22f, 0.36f, 0.18f));
        rMoss = Matte("Cata Moss", new Color(0.25f, 0.33f, 0.20f)); cMoss = rMoss;
        cBone = Matte("Yard Bone", new Color(0.86f, 0.82f, 0.70f));
        cWood = Matte("Root-crypt Timber", new Color(0.36f, 0.25f, 0.15f));
        cIron = Mat("Village Iron", new Color(0.30f, 0.30f, 0.32f));
        cGold = Mat("Knight Gold", new Color(0.83f, 0.66f, 0.29f));
        sWater = Glow("Cistern Water", new Color(0.12f, 0.22f, 0.20f), 0.35f);
        sCrypt = cStone; sCryptDark = cDark;
        Material capA = Glow("Fungus Cap Teal", new Color(0.42f, 0.94f, 0.78f), 1.6f), capB = Glow("Fungus Cap Blue", new Color(0.54f, 0.85f, 0.94f), 1.6f);
        cPoints = new List<LuminarUsePoint>();
        cRooms = new List<LuminarDungeonMap.Room>();
        var hallDemons = new List<LuminarClaw>(); var other = new List<LuminarClaw>();

        // ---------- the rock: floors, stairs, walls, ceilings ----------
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

        // ---------- the water, first (the bell-post needs its tide) ----------
        LuminarTide cistern = null; UnityEngine.Rect cisternRect = default;
        foreach (var t in plan.things.Where(t => t.t == "water"))
        {
            var (surf, body) = TideWater("The Cistern Water", t.x, t.z, t.x1, t.z1, t.y);
            cistern = new GameObject("The Cistern (its water)").AddComponent<LuminarTide>(); cistern.transform.SetParent(cata, false);
            cistern.dungeon = Cata; cistern.id = "cistern"; cistern.startLow = false; cistern.high = t.y; cistern.low = t.low; cistern.water = surf; cistern.body = body; cistern.crates = new Transform[0];
            cistern.noBell = new[] { "A bell-post over the cistern, its bracket empty.", "“The cistern filled when the roots broke the spring. There was a bell for letting it out, once.”" };
            cisternRect = UnityEngine.Rect.MinMaxRect(t.x, t.z, t.x1, t.z1);
        }
        UnityEngine.Rect hallRect = default, arenaRect = default;
        foreach (var t in plan.things) { if (t.t == "hallclear") hallRect = UnityEngine.Rect.MinMaxRect(t.x, t.z, t.x1, t.z1); if (t.t == "arena") arenaRect = UnityEngine.Rect.MinMaxRect(t.x, t.z, t.x1, t.z1); }

        // ---------- what stands in it ----------
        Transform tombArrive = null, tombBack = null;
        var downPoints = new List<LuminarUsePoint>(); var upPoints = new List<LuminarUsePoint>();
        var arenaGates = new List<GameObject>(); LuminarClaw warden = null;
        var witherHolder = new GameObject("Roots that grew from the heart (wither when it burns)").transform; witherHolder.SetParent(cata, false);
        var wither = witherHolder.gameObject.AddComponent<LuminarFlagShow>(); wither.flag = Cata + ":gate:heart"; wither.invert = true;
        var leverShow = new GameObject("The Lever (after the Warden)").transform; leverShow.SetParent(cata, false);
        leverShow.gameObject.AddComponent<LuminarFlagShow>().flag = Cata + ":clear:warden";
        var pendingGates = new List<RCThing>();
        foreach (var t in plan.things)
        {
            Vector3 p = new Vector3(t.x, t.y, t.z);
            switch (t.t)
            {
                case "chest":
                {
                    var what = t.s == "key" ? LuminarChest.Contents.SmallKey : t.s == "map" ? LuminarChest.Contents.Map : t.s == "compass" ? LuminarChest.Contents.Compass
                             : t.s == "bosskey" ? LuminarChest.Contents.BossKey : LuminarChest.Contents.Gold;
                    bool wet = cistern != null && cisternRect.Contains(new Vector2(t.x, t.z)) && t.y < cistern.high - 1f;
                    var ch = MakeChest(t.id, what, p, t.yaw, t.n > 0 ? t.n : 20, wet);
                    if (what == LuminarChest.Contents.BossKey)
                        ch.lines = new[] { "Heavy, gold, and warm to the touch. A lamp and a cross are cut into its bow.", "It opens the great door at the head of the woodsmen's hall, and the stair to the nave, where the guardian waits." };
                    break;
                }
                case "tablet": Tablet(p, t.yaw, t.title, t.lines); break;
                case "book": Book(p, t.yaw, t.title, t.lines); break;
                case "sarcophagus":
                    Sarcophagus(p, t.yaw);
                    foreach (var (o, s) in new[] { (new Vector3(0, 0.93f, 0.2f), new Vector3(0.22f, 0.02f, 0.5f)), (new Vector3(0, 0.93f, 0.25f), new Vector3(0.5f, 0.02f, 0.18f)), (new Vector3(0, 0.93f, -0.15f), new Vector3(0.04f, 0.02f, 0.5f)) })
                    { var leaf = Solid("Oak Leaf (carved)", cata, p + Quaternion.Euler(0, t.yaw, 0) * o, s, Quaternion.Euler(0, t.yaw, 0), rMoss); Object.DestroyImmediate(leaf.GetComponent<Collider>()); }
                    break;
                case "pillar":
                    CB("Pillar", t.x - 0.5f, t.y, t.z - 0.5f, t.x + 0.5f, t.y + t.h, t.z + 0.5f, cStone);
                    for (int k = 0; k < 3; k++) { var rt = Solid("Root on the Pillar", cata, p + new Vector3(Mathf.Sin(k * 2.1f) * 0.55f, t.h * (0.3f + k * 0.2f), Mathf.Cos(k * 2.1f) * 0.55f), new Vector3(0.18f, t.h * 0.5f, 0.18f), Quaternion.Euler(k * 9f, k * 40f, 6f), rRoot); Object.DestroyImmediate(rt.GetComponent<Collider>()); }
                    break;
                case "ladder": SeaLadder(p, t.yaw, t.h); break;
                case "ivy":
                {
                    SeaLadder(p, t.yaw, t.h);   // climbable like a ladder; the ivy drawn over it
                    Quaternion r = Quaternion.Euler(0, t.yaw, 0);
                    for (int k = 0; k < 10; k++)
                    { var lf = Solid("Ivy", cata, p + r * new Vector3(((k * 37) % 11 - 5) * 0.12f, 0.3f + k * t.h / 10f, 0.08f), new Vector3(0.5f, 0.45f, 0.06f), r * Quaternion.Euler(0, 0, k * 23f), rIvy); Object.DestroyImmediate(lf.GetComponent<Collider>()); }
                    break;
                }
                case "ring":
                {
                    Column(cata, "Ring Post", p + Quaternion.Euler(0, t.yaw, 0) * new Vector3(0.9f, 0, -0.3f), 0.2f, 2.3f, cWood);
                    var ring = Solid("Iron Ring", cata, p + Quaternion.Euler(0, t.yaw, 0) * new Vector3(0.9f, 2.1f, -0.3f), new Vector3(0.05f, 0.34f, 0.34f), Quaternion.Euler(0, t.yaw, 0), cIron); Object.DestroyImmediate(ring.GetComponent<Collider>());
                    CrookMark(p, t.yaw);
                    break;
                }
                case "bell": if (cistern != null) BellPost(p, cistern); break;
                case "fungus": Fungus(p, t.yaw, t.n == 0, capA, capB); break;
                case "demon":
                {
                    int hp = t.s == "b" ? 80 : t.s == "s" ? 46 : t.s == "c" ? 58 : 52;
                    string nm = t.s == "b" ? "Brute" : t.s == "s" ? "Spitter" : t.s == "c" ? "Clawer" : "Pouncer";
                    bool inHall = hallRect.Contains(new Vector2(t.x, t.z)) && Mathf.Abs(t.y - 3.75f) < 0.5f;
                    Fiend(p, hp, 8, nm + (inHall ? " (hall)" : ""), inHall ? hallDemons : other);
                    break;
                }
                case "warden":
                    warden = MakeClaw(p, 260, 10, "The Rootbound Warden");
                    warden.transform.SetParent(cata, true); warden.transform.localScale = Vector3.one * 1.7f;
                    other.Add(warden);
                    break;
                case "lever":
                {
                    var holder = new GameObject("Lever").transform; holder.SetParent(leverShow, false); holder.position = p;
                    Solid("Lever Box", holder, p + Vector3.up * 0.6f, new Vector3(0.5f, 1.2f, 0.3f), Quaternion.Euler(0, t.yaw, 0), cIron);
                    var hd = Solid("Lever Handle", holder, p + Vector3.up * 1.45f, new Vector3(0.08f, 0.8f, 0.08f), Quaternion.Euler(-20, t.yaw, 0), cWood); Object.DestroyImmediate(hd.GetComponent<Collider>());
                    var lp = holder.gameObject.AddComponent<LuminarUsePoint>(); lp.action = LuminarUsePoint.ActionKind.Talk; lp.verb = "Pull"; lp.label = "the lever"; lp.speaker = "The lever"; lp.reach = 1.8f;
                    lp.lines = new[] { "The lever drops. Far off up the grate stair, the grate into the root-cellar rattles open. A short way back." };
                    lp.setFlag = Cata + ":lever";
                    cPoints.Add(lp);
                    break;
                }
                case "pulley":
                {
                    Quaternion r = Quaternion.Euler(0, t.yaw, 0);
                    var arm = Solid("Pulley Bracket", cata, p + Vector3.up * (t.h + 0.5f) + r * new Vector3(0, 0, -0.15f), new Vector3(0.1f, 0.1f, 0.7f), r, cIron); Object.DestroyImmediate(arm.GetComponent<Collider>());
                    var wheel = Solid("Pulley Wheel", cata, p + Vector3.up * (t.h + 0.35f) + r * new Vector3(0, 0, -0.45f), new Vector3(0.06f, 0.34f, 0.34f), r, cIron); Object.DestroyImmediate(wheel.GetComponent<Collider>());
                    var go = new GameObject("Pulley (read)"); go.transform.SetParent(cata, false); go.transform.position = p + r * new Vector3(0, 0, -0.9f);
                    var pp = go.AddComponent<LuminarUsePoint>(); pp.action = LuminarUsePoint.ActionKind.Talk; pp.verb = "Look at"; pp.label = "an iron pulley high on the ledge"; pp.reach = 2f;
                    pp.lines = new[] { "An iron pulley on a bracket over the lip of the ledge, far over your head. No rope in it.", "(A rope run through it would take you up. A later chapel's tool.)" };
                    cPoints.Add(pp);
                    break;
                }
                case "heart":
                {
                    var holder = new GameObject("The Heart of the Roots").transform; holder.SetParent(cata, false); holder.position = p;
                    var parts = RootTangle(holder, p, true, 3.0f, 3.0f, 99);
                    var knot = Solid("The Heart (a knot of root and rot)", holder, p + Vector3.up * 1.2f, new Vector3(2.6f, 2.4f, 2.4f), Quaternion.Euler(10, 30, 5), rRot); knot.isStatic = false; parts.Add(knot);
                    var hl = new GameObject("Heart Glow").AddComponent<Light>(); hl.transform.SetParent(holder, false); hl.transform.position = p + Vector3.up * 1.5f;
                    hl.type = LightType.Point; hl.range = 9f; hl.intensity = 1.6f; hl.color = new Color(0.55f, 0.23f, 0.85f); hl.shadows = LightShadows.None; parts.Add(hl.gameObject);
                    ToolGate("heart", "lantern", "The heart of the roots", p + Vector3.back * 2.0f, parts.ToArray(), null,
                        new[] { "A knot of root and rot the size of a cart, pulsing, slick, warm. Every root you have seen grows from it.", "It has been here, under the chapel, a long time. (A flame would take it, if a flame could live down here.)" },
                        new[] { "You hold up the lantern and the flame takes it. It does not scream. It only shrinks, and blackens, and goes still.",
                                "All through the galleries you hear the roots crack and wither, the one over the vault in the woodsmen's hall too.",
                                "“Search me, O God, and know my heart.” (Psalm 139:23)" });
                    break;
                }
                case "root":
                {
                    var holder = new GameObject("Roots (" + t.id + ")").transform; holder.SetParent(t.s == "wither" ? witherHolder : cata, false); holder.position = p;
                    var parts = RootTangle(holder, p, t.ax, t.w, t.h, t.id.GetHashCode());
                    Vector3 approach = t.id == "7,79" ? Vector3.right * 1.6f : t.ax ? Vector3.back * 1.6f : Vector3.left * 1.6f;   // the side you come at it from
                    if (t.s == "wither")   // these come from the heart: burn the ends and they only grow back
                    {
                        var go = new GameObject("Roots (read)"); go.transform.SetParent(holder, false); go.transform.position = p + approach;
                        var rp = go.AddComponent<LuminarUsePoint>(); rp.action = LuminarUsePoint.ActionKind.Talk; rp.verb = "Look at"; rp.label = "the roots over the vault door"; rp.reach = 2.2f;
                        rp.lines = new[] { "These are not the ends of roots. They are as thick as a man's waist, and they come up out of the floor, from something deep below the chapel.",
                                           "Burn the ends and they would only grow back. What they grow from is somewhere down in the dark." };
                        cPoints.Add(rp);
                    }
                    else
                        ToolGate("roots-" + t.id, "lantern", "A tangle of roots", p + approach, parts.ToArray(), null,
                            new[] { "Roots, knotted thick across the way, the rot showing purple in them where they split.", "A flame would take them. A torch goes out the moment it comes near, but a lamp that carried its own light might not." },
                            new[] { "You hold the lantern to them. The roots catch, crackle, and fall away in ash." });
                    break;
                }
                case "cracked":
                {
                    var wall = Solid("Cracked Wall", cata, p + Vector3.up * Mathf.Min(t.h, 6f) / 2, t.ax ? new Vector3(t.w, Mathf.Min(t.h, 6f), 0.6f) : new Vector3(0.6f, Mathf.Min(t.h, 6f), t.w), Quaternion.identity, Matte("Root-crypt Cracked", new Color(0.36f, 0.33f, 0.28f)), cWall);
                    wall.isStatic = false;
                    ToolGate("walled-tomb", "hammer", "A walled-up doorway", p + (t.ax ? Vector3.back : Vector3.left) * 1.4f, new[] { wall }, null,
                        new[] { "Stones mortared into an old doorway, in a hurry, and cracked across since. Something is behind them.", "(A smith's hammer would break them.)" },
                        new[] { "You swing Miriam's hammer and the stones come away. Behind them, a woodsman's tomb that someone walled up." });
                    break;
                }
                case "door": case "greatdoor":
                {
                    bool great = t.t == "greatdoor"; float dh = Mathf.Min(t.h, 4.2f);
                    Vector3 approach = t.id == "53,44" ? Vector3.left * 1.4f : t.id == "24,49" ? Vector3.forward * 1.4f : Vector3.back * 1.4f;
                    MakeKeyDoor(great ? "great" : t.id, great, p, t.ax, t.w, dh, approach);
                    if (t.h > dh + 0.1f) CB("Lintel", t.x - (t.ax ? t.w / 2 : 0.75f), t.y + dh, t.z - (t.ax ? 0.75f : t.w / 2), t.x + (t.ax ? t.w / 2 : 0.75f), t.y + t.h + 0.1f, t.z + (t.ax ? 0.75f : t.w / 2), cStone);
                    break;
                }
                case "gate": pendingGates.Add(t); break;
                case "arenagate":
                {
                    var g = new GameObject("Roots Burst Up (warden's gate)"); g.transform.SetParent(cata, false); g.transform.position = p;
                    foreach (var part in RootTangle(g.transform, p, t.ax, t.w, t.h, (int)(t.z * 10))) { part.layer = cWall; }
                    arenaGates.Add(g);
                    break;
                }
                case "exit":
                {
                    var go = new GameObject("Up to the Old Stones"); go.transform.SetParent(cata, false); go.transform.position = p;
                    var ep = go.AddComponent<LuminarUsePoint>(); ep.action = LuminarUsePoint.ActionKind.Enter; ep.label = "the Old Stones (up the root-stair)"; ep.scene = "LuminarWorld"; ep.arriveAt = "Old Stones Court"; ep.reach = 2f;
                    cPoints.Add(ep);
                    var foot = new GameObject("Crypt Stair Foot"); foot.transform.SetParent(cata, false); foot.transform.SetPositionAndRotation(new Vector3(t.arrive[0], t.arrive[1] + 0.05f, t.arrive[2]), Quaternion.Euler(0, t.yaw, 0));
                    for (int k = 0; k < 5; k++) CB("Root-stair Step", t.x - 0.75f, t.y, t.z - 0.75f + k * 0.3f, t.x + 0.75f, t.y + 0.22f * (k + 1), t.z - 0.45f + k * 0.3f, cStone, false);
                    break;
                }
                case "nave":
                {
                    var go = new GameObject("Up to the Nave"); go.transform.SetParent(cata, false); go.transform.position = p;
                    var np = go.AddComponent<LuminarUsePoint>(); np.action = LuminarUsePoint.ActionKind.Enter; np.label = "the stair to the nave"; np.scene = "ThornwoodSanctum"; np.reach = 2f;   // menu 15 builds it
                    np.lines = new[] { "The stair goes up into the chapel's roots. Overhead, something creaks, like a tree in wind." };
                    cPoints.Add(np);
                    var foot = new GameObject("Nave Stair Foot"); foot.transform.SetParent(cata, false); foot.transform.SetPositionAndRotation(new Vector3(t.arrive[0], t.arrive[1] + 0.05f, t.arrive[2]), Quaternion.Euler(0, t.yaw, 0));
                    break;
                }
                case "down": case "up":
                {
                    var go = new GameObject(t.t == "down" ? "Down to the Tomb" : "Up to the Galleries"); go.transform.SetParent(cata, false); go.transform.position = p;
                    var sp = go.AddComponent<LuminarUsePoint>(); sp.action = LuminarUsePoint.ActionKind.Enter; sp.reach = 2f;
                    sp.label = t.t == "down" ? "the stair down to the tomb" : "the stair up to the galleries";
                    cPoints.Add(sp); (t.t == "down" ? downPoints : upPoints).Add(sp);
                    var arrive = new GameObject(t.t == "down" ? "Tomb Stair Head (back up)" : "Tomb Arrival").transform; arrive.SetParent(cata, false);
                    if (t.t == "down") { arrive.SetPositionAndRotation(p + Vector3.left * 3.2f + Vector3.up * 0.05f, Quaternion.Euler(0, 270f, 0)); tombBack = arrive; }
                    else { arrive.SetPositionAndRotation(p + Vector3.back * 3.0f + Vector3.up * 0.05f, Quaternion.Euler(0, 180f, 0)); tombArrive = arrive; }
                    break;
                }
                case "firebowl": MakeBrazier(cata, p, true, 0f, "a fire-bowl by the tomb", cPoints); break;
                case "lamp":
                    Column(cata, "Lamp Stand", p, 0.12f, 1.1f, cIron);
                    { var f = Flame(cata, Vector3.zero, 0.14f, 8f); f.transform.position = p + Vector3.up * 1.25f; }
                    break;
                case "tomb": BuildDeborahTomb(p); break;
            }
        }
        foreach (var sp in downPoints) sp.warpTo = tombArrive;
        foreach (var sp in upPoints) sp.warpTo = tombBack;

        // ---------- the errands (the browser's side quests for Thornwood) ----------
        // Old Gideon's: Elah's tomb in the woodsmen's hall, an oak leaf at its head, his axe-head tangled in the roots
        var elahT = plan.things.FirstOrDefault(t => t.t == "sarcophagus" && t.lvl == 0 && hallRect.Contains(new Vector2(t.x, t.z)))
                    ?? plan.things.First(t => t.t == "sarcophagus" && t.lvl == 0);
        {
            Vector3 at = new Vector3(elahT.x, elahT.y, elahT.z);
            var axe = new GameObject("Elah's Axe-head (in the roots)").transform; axe.SetParent(cata, false);
            var head = Solid("Axe-head", axe, at + new Vector3(0.55f, 0.35f, 0.9f), new Vector3(0.08f, 0.22f, 0.3f), Quaternion.Euler(10, 30, 70), cIron); Object.DestroyImmediate(head.GetComponent<Collider>());
            for (int k = 0; k < 3; k++) { var rt = Solid("Root round it", axe, at + new Vector3(0.5f + k * 0.08f, 0.3f, 0.75f + k * 0.12f), new Vector3(0.1f, 0.1f, 0.7f), Quaternion.Euler(0, k * 50f, 20), rRoot); Object.DestroyImmediate(rt.GetComponent<Collider>()); }
            var go = new GameObject("Errand: Elah's tomb"); go.transform.SetParent(cata, false); go.transform.position = at + new Vector3(0, 0, 1.6f);
            var ep = go.AddComponent<LuminarUsePoint>(); ep.action = LuminarUsePoint.ActionKind.Errand; ep.errand = "q3a"; ep.verb = "Kneel at"; ep.label = "the tomb with the oak leaf at its head"; ep.reach = 1.9f;
            cPoints.Add(ep);
            var spot = go.AddComponent<LuminarErrandSpot>(); spot.errand = "q3a"; spot.hideWhenFound = new[] { axe.gameObject };
        }
        // Tirzah's: her husband Abel, sitting still in the dark galleries by the glowing fungus, waiting for a light
        var darkBox = plan.things.FirstOrDefault(t => t.t == "dark");
        var abelAt = plan.things.Where(t => t.t == "fungus" && darkBox != null && t.x > darkBox.x && t.x < darkBox.x1 && t.z > darkBox.z && t.z < darkBox.z1)
                                .OrderBy(t => Mathf.Abs(t.x - (darkBox.x + darkBox.x1) * 0.3f) + Mathf.Abs(t.z - (darkBox.z + darkBox.z1) / 2)).FirstOrDefault();
        if (abelAt != null)
        {
            GameObject abel = Npc("Abel the forager", new Vector3(abelAt.x + 0.8f, abelAt.y, abelAt.z + 0.4f), null, 1f, "peasant");
            abel.transform.SetParent(cata, true); abel.transform.rotation = Quaternion.Euler(0, 200f, 0);
            abel.GetComponent<LuminarRig>().pose = LuminarRig.Pose.SitGround;
            var bag = Solid("Forager's Bag (fungus)", abel.transform, abel.transform.position + new Vector3(0.5f, 0.15f, 0.3f), new Vector3(0.4f, 0.3f, 0.3f), Quaternion.identity, rIvy); Object.DestroyImmediate(bag.GetComponent<Collider>());
            var go = new GameObject("Errand: Abel"); go.transform.SetParent(abel.transform, false);
            var ap = go.AddComponent<LuminarUsePoint>(); ap.action = LuminarUsePoint.ActionKind.Errand; ap.errand = "q3b"; ap.verb = "Talk to"; ap.label = "a man sitting still in the dark"; ap.reach = 2.2f;
            ap.lines = new[] {
                "(A thin man sits with his back to the rock and his knees drawn up, a sack of glowing fungus beside him. He doesn't look up.)",
                "“The light went out. I thought if I sat still by the fungus it would show me the way. It only shows you where you are.”",
                "“…You've a lamp. Tirzah sent you? Then I'll walk behind your light, and I'll not come down here again for any price.”",
                "He gets up stiffly and goes off toward the stair, one hand on the wall, the sack left behind him." };
            cPoints.Add(ap);
            var aspot = new GameObject("Abel (errand)").AddComponent<LuminarErrandSpot>(); aspot.transform.SetParent(cata, false); aspot.errand = "q3b"; aspot.hideWhenFound = new[] { abel };
        }
        // Brother Ash's: the chapel's communion cup, in the heart-chamber, under the ash once the heart has burned
        var heartT = plan.things.FirstOrDefault(t => t.t == "heart");
        if (heartT != null)
        {
            var cupShow = new GameObject("The Communion Cup (after the heart burns)").AddComponent<LuminarFlagShow>(); cupShow.transform.SetParent(cata, false);
            cupShow.flag = Cata + ":gate:heart";
            Vector3 at = new Vector3(heartT.x + 2.2f, heartT.y, heartT.z + 1.6f);
            var cup = new GameObject("The Cup (in the ash)").transform; cup.SetParent(cupShow.transform, false);
            var bowl = Solid("Wooden Cup", cup, at + Vector3.up * 0.22f, new Vector3(0.18f, 0.16f, 0.18f), Quaternion.identity, rRoot); Object.DestroyImmediate(bowl.GetComponent<Collider>());
            var stem = Solid("Cup Stem", cup, at + Vector3.up * 0.08f, new Vector3(0.06f, 0.14f, 0.06f), Quaternion.identity, rRoot); Object.DestroyImmediate(stem.GetComponent<Collider>());
            var ash = Solid("Root Ash", cup, at + Vector3.up * 0.02f, new Vector3(1.0f, 0.04f, 0.8f), Quaternion.Euler(0, 20, 0), Matte("Ash", new Color(0.16f, 0.14f, 0.13f))); Object.DestroyImmediate(ash.GetComponent<Collider>());
            var go = new GameObject("Errand: the cup"); go.transform.SetParent(cupShow.transform, false); go.transform.position = at;
            var cp = go.AddComponent<LuminarUsePoint>(); cp.action = LuminarUsePoint.ActionKind.Errand; cp.errand = "q3c"; cp.verb = "Look at"; cp.label = "something in the ash"; cp.reach = 1.8f;
            cPoints.Add(cp);
            var cspot = go.AddComponent<LuminarErrandSpot>(); cspot.errand = "q3c"; cspot.hideWhenFound = new[] { cup.gameObject };
        }

        // ---------- the hall's demons, the warden's fight, and the gates they open ----------
        var hallClear = new GameObject("Hall Demons (clear)").AddComponent<LuminarRoomClear>(); hallClear.transform.SetParent(cata, false);
        hallClear.dungeon = Cata; hallClear.id = "hall"; hallClear.claws = hallDemons.ToArray();
        hallClear.message = "The hall falls quiet. The bars over the alcove in the west wall grind up.";
        LuminarArena arena = null;
        if (warden != null)
        {
            arena = new GameObject("Warden Fight").AddComponent<LuminarArena>(); arena.transform.SetParent(cata, false);
            arena.transform.position = new Vector3(arenaRect.center.x, -1f, arenaRect.center.y);
            arena.dungeon = Cata; arena.id = "warden"; arena.size = new Vector3(arenaRect.width, 9f, arenaRect.height); arena.foes = new[] { warden }; arena.gates = arenaGates.ToArray();
            arena.startMessage = "Roots burst up out of the floor behind you. The Rootbound Warden: a brute grown through with roots. Its blows come after a long heave: roll clear, or guard as they land, and strike while it reels.";
            arena.endMessage = "The Rootbound Warden falls, and the roots across the ways sink back into the floor. In the east wall a gate grinds up over a stair going down: to the tomb.";
        }
        var lever = new GameObject("Lever (flag)").AddComponent<LuminarFlagSwitch>(); lever.transform.SetParent(cata, false); lever.flag = Cata + ":lever";
        foreach (var t in pendingGates)
        {
            Vector3 p = new Vector3(t.x, t.y, t.z); float gh = Mathf.Min(t.h, 4.2f);
            MonoBehaviour sw = t.id == "1" ? hallClear : t.id == "4" ? lever : (MonoBehaviour)arena;
            string msg = t.id == "1" ? "" : t.id == "4" ? "" : "";
            var root = new GameObject("Iron Gate " + t.id).transform; root.SetParent(cata, false); root.position = p;
            for (float o = -t.w / 2 + 0.13f; o < t.w / 2; o += 0.26f)
            { var bar = Solid("Bar", root, p + (t.ax ? new Vector3(o, gh / 2, 0) : new Vector3(0, gh / 2, o)), new Vector3(0.08f, gh, 0.08f), Quaternion.identity, cIron); bar.isStatic = false; Object.DestroyImmediate(bar.GetComponent<Collider>()); }
            var block = Solid("Gate (blocks)", root, p + Vector3.up * gh / 2, t.ax ? new Vector3(t.w, gh, 0.14f) : new Vector3(0.14f, gh, t.w), Quaternion.identity, cStone, cWall);
            block.isStatic = false; block.GetComponent<Renderer>().enabled = false;
            var lk = new GameObject("Iron Gate " + t.id + " (lock)").AddComponent<LuminarLock>(); lk.transform.SetParent(cata, false);
            lk.slide = root; lk.slideBy = new Vector3(0, gh + 0.2f, 0); lk.switches = new[] { sw }; lk.message = msg;
            if (t.h > gh + 0.1f) CB("Gate Lintel", t.x - (t.ax ? t.w / 2 : 0.75f), t.y + gh + 0.3f, t.z - (t.ax ? 0.75f : t.w / 2), t.x + (t.ax ? t.w / 2 : 0.75f), t.y + t.h + 0.1f, t.z + (t.ax ? 0.75f : t.w / 2), cStone);
        }

        // ---------- the dark ----------
        var dark = new GameObject("The Dark (no torch will burn)").AddComponent<LuminarDarkZone>(); dark.transform.SetParent(cata, false);
        dark.boxes = plan.things.Where(t => t.t == "dark").Select(t => { var b = new Bounds(); b.SetMinMax(new Vector3(t.x, t.y, t.z), new Vector3(t.x1, t.y1, t.z1)); return b; }).ToArray();

        // a little light in the upper crypts: sconces by the stair, along the hall, in the rooms off it
        foreach (var (x, y, z, yaw) in new[] { (-2.2f, 9.6f, 4f, 90f), (2.2f, 9.6f, 4f, -90f), (-24f, 6f, 36f, 90f), (24f, 6f, 36f, -90f), (-24f, 6f, 54f, 90f), (24f, 6f, 54f, -90f),
                                                (-36f, 6f, 60f, 0f), (-12f, 6f, 70f, 180f), (16f, 6f, 70f, 180f), (34f, 6f, 30f, 90f) })
            Sconce(new Vector3(x, y, z), yaw);
        foreach (var (x, z, r) in new[] { (0f, 45f, 24f), (-38f, 55f, 16f), (32f, 55f, 12f), (0f, 10f, 10f) })
        { var l = new GameObject("Crypt Glow").AddComponent<Light>(); l.transform.SetParent(cata, false); l.transform.position = new Vector3(x, 9f, z); l.type = LightType.Point; l.range = r; l.intensity = 0.7f; l.color = new Color(0.85f, 0.88f, 0.7f); l.shadows = LightShadows.None; }

        // ===== the knight, the save, the map =====
        var start = plan.things.First(t => t.t == "exit");
        LuminarKnight knight = MakeKnight(new Vector3(start.arrive[0], start.arrive[1] + 0.05f, start.arrive[2]));
        var allClaws = new List<LuminarClaw>(hallDemons); allClaws.AddRange(other);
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
        map.dungeon = Cata; map.title = "The Root-crypts of the Woodsmen"; map.rooms = cRooms.ToArray();
        map.intro = new[] {
            "Damp earth and old leaves, and roots: roots everywhere, through the walls, through the tombs, thick as a man. The woodsmen of Thornwood are buried here.",
            "The chapel overhead is bound by the dark. The way to it is down, among the roots.",
            "Doors stay open once opened; halls stay cleared. Look for keys, and the map. And mind the dark below: it is darker than it ought to be." };
        BuildHud(knight, interactor, null, mockupLayout: true, questTitle: "Singing Under the Stones", questStep: "Find the way through the root-crypts to the chapel");
        Save(scene, RootCryptsScene);
        Cata = "cata0";
        Debug.Log($"[Luminar] The root-crypts: {plan.boxes.Length} pieces of rock, {cRooms.Count} rooms on the map, {cPoints.Count} things to use, {allClaws.Count} demons.");
    }

    // General Deborah's tomb, in the middle of its dome: split by roots, empty, her lantern in the leaf-litter
    static void BuildDeborahTomb(Vector3 at)
    {
        CB("Tomb Dais", at.x - 3.5f, at.y, at.z - 3f, at.x + 3.5f, at.y + 0.3f, at.z + 3f, cDark);
        Sarcophagus(at + Vector3.up * 0.3f, 0f, open: true);
        foreach (var k in new[] { -1, 1 }) { var rt = Solid("Root through the tomb", cata, at + new Vector3(k * 0.4f, 0.9f, 0.3f * k), new Vector3(0.3f, 0.3f, 3.2f), Quaternion.Euler(20 * k, 15 * k, 0), rRoot); Object.DestroyImmediate(rt.GetComponent<Collider>()); }
        var relic = new GameObject("The Lantern in the Leaves").transform; relic.SetParent(cata, false);
        { var lb = Solid("Old Iron Lantern", relic, at + new Vector3(1.6f, 0.45f, -1.2f), new Vector3(0.24f, 0.32f, 0.24f), Quaternion.Euler(0, 0, 70), cIron); Object.DestroyImmediate(lb.GetComponent<Collider>()); }
        for (int i = 0; i < 8; i++) { var lf = Solid("Leaf-litter", cata, at + new Vector3(1.2f + (i % 3) * 0.3f, 0.32f, -1.6f + (i / 3) * 0.35f), new Vector3(0.3f, 0.02f, 0.22f), Quaternion.Euler(0, i * 40, 0), i % 2 == 0 ? rRoot : rMoss); Object.DestroyImmediate(lf.GetComponent<Collider>()); }
        var ghostRoot = new GameObject("General Deborah (in light)"); ghostRoot.transform.SetParent(cata, false);
        ghostRoot.transform.SetPositionAndRotation(at + new Vector3(0, 0.3f, 2.4f), Quaternion.Euler(0, 180f, 0));
        Material glow = Glow("Cata Ghost Light", new Color(0.70f, 0.82f, 1f), 1.6f);
        BuildHuman(ghostRoot.transform, new HumanLook { skin = glow, hair = glow, top = glow, top2 = glow, legs = glow, boots = glow, belt = glow, dark = Glow("Cata Ghost Eyes", new Color(1f, 1f, 1f), 3f) });
        var ghostLight = new GameObject("Ghost Light").AddComponent<Light>(); ghostLight.transform.SetParent(ghostRoot.transform, false); ghostLight.transform.localPosition = new Vector3(0, 1.4f, 0.4f);
        ghostLight.type = LightType.Point; ghostLight.range = 12f; ghostLight.intensity = 2.5f; ghostLight.color = new Color(0.75f, 0.85f, 1f);
        var tombGo = new GameObject("The Tomb"); tombGo.transform.SetParent(cata, false); tombGo.transform.position = at + Vector3.back * 1.6f;
        var tomb = tombGo.AddComponent<LuminarTomb>();
        tomb.dungeon = Cata; tomb.general = "General Deborah"; tomb.tool = "lantern"; tomb.place = "the root-crypts under the Old Stones"; tomb.cleanFlag = "chapel:3";
        tomb.ghost = ghostRoot; tomb.relicInDust = relic.gameObject;
        tomb.open = new[] { "The tomb lies open, split through by roots, and it is empty. Only an old iron lantern lies in the leaf-litter where she was laid, unlit.", "You kneel. And the dome fills with a light that no lamp gave." };
        tomb.vision = new[] {
            "Do not be afraid. I am not a ghost, knight. I am dead, and my body is not here.",
            "I fell fifteen years ago, when the shadow came up out of the ground and took Thornwood. Within the month the roots split my tomb, and it was carried up into the nave and hung there in chains. But the dead are not lost to God. He lets you see me now, as He sees me.",
            "I burned the rot out of Thornwood twice. Both times I looked outward: over the wall, into the woods, at the strangers on the road. I never once carried this lamp into my own house. The root was under my own chapel the whole time. It was under me.",
            "Before you go up, answer the lie I came to believe." };
        tomb.question = "The lie was: “Sin is a sickness caught from without. Guard the gate and the heart stays clean.” Which word answers it?";
        tomb.answers = new[] { "“The heart is deceitful above all things, and desperately wicked: who can know it?” (Jeremiah 17:9)", "“Come unto me, all ye that labour and are heavy laden, and I will give you rest.” (Matthew 11:28)",
                               "“God is our refuge and strength, a very present help in trouble.” (Psalm 46:1)", "“Charity suffereth long, and is kind; charity envieth not.” (1 Corinthians 13:4)" };
        tomb.right = 0;
        tomb.wrong = new[] { "That is a true word, and a good one. But it does not answer the lie. Where does the rot in a man come from: over the wall, or from within?" };
        tomb.give = new[] {
            "From within. The heart. Every one of us, from Adam down; not caught on the road, but born in us. That is the lie answered.",
            "Then take my lantern. I carried the lamp along the walls every night and never below. Carry it down, where it was always meant to go.",
            "It lights the dark galleries where no torch will burn, and it will set a root-tangle alight. In the middle of the dark, behind a knot of roots, is the heart they grow from. Burn it, and every root that grew from it will wither, the one over the vault in the woodsmen's hall too.",
            "“The spirit of man is the candle of the LORD, searching all the inward parts.” (Proverbs 20:27)" };
        tomb.again = new[] { "Go up, knight, and take my lamp into the dark galleries. Burn the roots that choke the way. Find the heart of them.",
            "It is not outside the walls. It never was. It is under the chapel, in the middle of the dark, and it has been there the whole time.",
            "Burn it, and every root that grew from it will wither. Then the great key, the great door, and the nave, where my body hangs." };
        tomb.clean = new[] { "Still empty, and now it always will be. The woodsmen keep a lamp burning in it, the way they mark a grave they are glad of.",
            "“He is not here: for he is risen.” (Matthew 28:6) The General walks the woods of Thornwood again, and carries her lamp indoors first." };
        tomb.journal = "Down among the roots under Thornwood's chapel I found General Deborah's tomb empty: the shadow has her body in the nave. The Lord gave me a vision of her. She had hunted the rot everywhere but in herself; the answer to that lie is Jeremiah 17:9: the heart is deceitful above all things. She gave me her lantern, and told me the root was never outside the walls.";
        tomb.toast = "Deborah's Lantern is yours. It lights the dark where no torch will burn, and it burns the roots.";
        var kneel = tombGo.AddComponent<LuminarUsePoint>(); kneel.action = LuminarUsePoint.ActionKind.Kneel; kneel.label = "the General's tomb"; kneel.tomb = tomb; kneel.reach = 2.4f;
        cPoints.Add(kneel);
    }
}
