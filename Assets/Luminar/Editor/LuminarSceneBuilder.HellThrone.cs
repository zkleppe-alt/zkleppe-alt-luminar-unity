using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Menu 30: THE FINALE. Hellgate's throne hall, cut into the mountain under the crater, behind the bronze doors between the
// two colossal kings (the doors open only once all ten chapels are free: LuminarAllChapels sets "chapels:all").
//  - THE HALL OF THE TEN: a long dark processional, a lamp burning for every general you freed, each with a plaque of the
//    doctrine they kept and the word they gave you, and at its head the old kings carved forty feet high.
//  - THE THRONE ROOM (the browser's finale arena, pastimes.json: 27 x 21 tiles): the dais and the throne, four broken
//    pillars in each half, veins of old fire in the floor. Abaddon, the Destroyer, in three phases (encounter style 10);
//    the floor falls into the chasm at each phase. When he falls he dissolves in a shaft of light, and Sir Aldric, chained
//    fifteen years at the foot of the throne, is free. Then King Karl's grant in Stormgate (the Homestead's key).
public static partial class LuminarSceneBuilder
{
    public const string HellThroneScene = "HellgateThroneHall";

    [MenuItem("Luminar/30. Build Hellgate Throne Hall (the finale: Abaddon)", priority = 30)]
    public static void BuildHellgateThroneHall()
    {
        if (!TmpReady()) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        cWall = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var sun = GameObject.Find("Directional Light"); if (sun != null) Object.DestroyImmediate(sun);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.11f, 0.09f, 0.13f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 14f; RenderSettings.fogEndDistance = 70f;
        RenderSettings.fogColor = new Color(0.06f, 0.04f, 0.08f);
        var cam = Camera.main; if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.03f, 0.02f, 0.04f); }

        cata = new GameObject("The Throne Hall").transform;
        cStone = kStone = Matte("Throne Hall Rock", new Color(0.24f, 0.22f, 0.22f));
        cFloor = kFloor = Matte("Throne Hall Flags", new Color(0.30f, 0.27f, 0.27f));
        cDark = kDark = Matte("Throne Hall Shadow", new Color(0.07f, 0.06f, 0.08f));
        cIron = Mat("Village Iron", new Color(0.30f, 0.30f, 0.32f));
        cGold = Mat("Knight Gold", new Color(0.83f, 0.66f, 0.29f));
        cWood = Matte("Throne Hall Oak", new Color(0.24f, 0.19f, 0.14f));
        cBone = Matte("Yard Bone", new Color(0.86f, 0.82f, 0.70f));
        cPoints = new List<LuminarUsePoint>();
        cRooms = new List<LuminarDungeonMap.Room>();
        Material ashlar = Matte("Hellgate Ashlar", new Color(0.55f, 0.52f, 0.47f)), bronze = Mat("Hellgate Bronze", new Color(0.36f, 0.27f, 0.17f)), gold = Mat("Hellgate Gold", new Color(0.80f, 0.64f, 0.30f));
        Material violet = Glow("Abaddon's Violet", new Color(0.62f, 0.25f, 0.95f), 3.0f), fireVein = Glow("Old Fire in the Floor", new Color(0.95f, 0.35f, 0.12f), 2.2f), chasmGlow = Glow("The Chasm", new Color(0.30f, 0.08f, 0.40f), 1.0f);
        Material lampGold = Glow("A Lumin's Lamp", new Color(1f, 0.82f, 0.45f), 2.4f), shadowM = Matte("The Creeping Shadow", new Color(0f, 0f, 0f)), boltM = Glow("Violet Bolt", new Color(0.75f, 0.35f, 1f), 2.6f);

        // ----- the doors (inside), and the way back out -----
        CRoom("The Doors", -3f, -6f, 3f, 4f, 0f, 9f, gaps: new[] { new Gap('N', 0f, 6f, 8f) });
        var head = new GameObject("Throne Hall Doors (inside)"); head.transform.SetParent(cata, false); head.transform.SetPositionAndRotation(new Vector3(0, 0.05f, -2f), Quaternion.identity);
        foreach (int s in new[] { -1, 1 }) CB("Bronze Door Leaf (open)", s * 3f - 0.15f, 0f, -5.8f, s * 3f + 0.15f, 8f, -2.6f, bronze);
        var outP = new GameObject("Out through the Bronze Doors"); outP.transform.SetParent(cata, false); outP.transform.position = new Vector3(0, 0, -5f);
        var exitPoint = outP.AddComponent<LuminarUsePoint>(); exitPoint.action = LuminarUsePoint.ActionKind.Enter; exitPoint.label = "the bronze doors (out onto the Citadel)"; exitPoint.scene = "LuminarWorld"; exitPoint.arriveAt = "The Throne Hall (outside)"; exitPoint.reach = 2f;

        // ----- the Hall of the Ten -----
        const float HW = 6f, H0 = 4f, H1 = 62f, HH = 14f;
        CRoom("The Hall of the Ten", -HW, H0, HW, H1, 0f, HH, gaps: new[] { new Gap('S', 0f, 6f, 8f), new Gap('N', 0f, 8f, 10f) });
        string[,] gens = {
            { "Lumin Aiden", "Hearthvale", "Bibliology: the doctrine of Scripture", "“All scripture is given by inspiration of God.” (2 Timothy 3:16)", "the Shepherd's Staff" },
            { "Lumin Miriam", "Ironhold", "Theology proper: the doctrine of God", "“Hear, O Israel: The LORD our God is one LORD.” (Deuteronomy 6:4)", "the Smith's Hammer" },
            { "Lumin Caleb", "Saltmere", "Anthropology: the doctrine of man", "“So God created man in his own image.” (Genesis 1:27)", "the Tide Bell" },
            { "Lumin Deborah", "Thornwood", "Hamartiology: the doctrine of sin", "“By one man sin entered into the world, and death by sin.” (Romans 5:12)", "the Lantern" },
            { "Lumin Josiah", "Dusthaven", "Christology: the doctrine of Christ", "“The Word was made flesh, and dwelt among us.” (John 1:14)", "the Sun Mirror" },
            { "Lumin Lydia", "Crystalpeak", "Soteriology: the doctrine of salvation", "“By grace are ye saved through faith.” (Ephesians 2:8)", "the Rope" },
            { "Lumin Gideon", "Ashfield", "Pneumatology: the doctrine of the Spirit", "“Not by might, nor by power, but by my spirit, saith the LORD.” (Zechariah 4:6)", "the Horn" },
            { "Lumin Ruth", "Stormgate", "Ecclesiology: the doctrine of the church", "“Ye also, as lively stones, are built up a spiritual house.” (1 Peter 2:5)", "the Shield" },
            { "Lumin Samuel", "Shadowmere", "Angelology: angels, and the fallen", "“We wrestle not against flesh and blood, but against principalities, against powers.” (Ephesians 6:12)", "the Horn of Oil" },
            { "Lumin Michael", "Hellgate", "Eschatology: the last things", "“The Lord himself shall descend from heaven with a shout.” (1 Thessalonians 4:16)", "the Trumpet" } };
        for (int i = 0; i < 10; i++)
        {
            int s = i % 2 == 0 ? -1 : 1; float z = 8f + (i / 2) * 10.5f;
            Vector3 p = new Vector3(s * (HW - 1.4f), 0, z);
            Column(cata, "Lamp Pillar", p, 0.9f, 3.2f, ashlar);
            var bowl = Solid("Lamp Bowl", cata, p + Vector3.up * 3.35f, new Vector3(1.1f, 0.3f, 1.1f), Quaternion.Euler(0, 45, 0), gold); Object.DestroyImmediate(bowl.GetComponent<Collider>());
            var fl = Flame(cata, Vector3.zero, 0.3f, 12f); fl.transform.position = p + Vector3.up * 3.7f;
            var glow = Solid("The Light of " + gens[i, 0], cata, p + Vector3.up * 3.75f, new Vector3(0.4f, 0.5f, 0.4f), Quaternion.identity, lampGold); Object.DestroyImmediate(glow.GetComponent<Collider>());
            Tablet(p + new Vector3(-s * 1.0f, 0, 0), s < 0 ? 90f : 270f, gens[i, 0] + " of " + gens[i, 1],
                gens[i, 2] + ".", gens[i, 3], "This lamp was lit when " + gens[i, 0].Split(new[] { ' ' })[1] + " was raised up, and it gave you " + gens[i, 4] + ".");
            var banner = Solid(gens[i, 1] + "'s Banner", cata, new Vector3(s * (HW - 0.06f), 7.5f, z), new Vector3(0.06f, 4.2f, 1.6f), Quaternion.identity, Matte(gens[i, 1] + " Banner", Color.HSVToRGB(i / 10f, 0.45f, 0.55f)));
            Object.DestroyImmediate(banner.GetComponent<Collider>());
        }
        // the colossal kings at the head of the hall, their swords grounded
        foreach (int s in new[] { -1, 1 })
        {
            Vector3 k = new Vector3(s * (HW - 1.6f), 0, 57.5f);
            CB("Colossus Plinth", k.x - 1.4f, 0f, k.z - 1.6f, k.x + 1.4f, 1.2f, k.z + 1.6f, ashlar);
            CB("Colossus (robe)", k.x - 1.0f, 1.2f, k.z - 1.0f, k.x + 1.0f, 8.2f, k.z + 1.0f, ashlar);
            CB("Colossus (shoulders)", k.x - 1.3f, 8.2f, k.z - 0.9f, k.x + 1.3f, 9.4f, k.z + 0.9f, ashlar, false);
            CB("Colossus (head)", k.x - 0.6f, 9.4f, k.z - 0.6f, k.x + 0.6f, 10.8f, k.z + 0.6f, ashlar, false);
            CB("Colossus (crown, laid at his feet)", k.x - 0.5f + s * 0.0f, 1.2f, k.z - 1.55f, k.x + 0.5f, 1.6f, k.z - 1.15f, gold, false);
            CB("Colossus (sword, grounded)", k.x - s * 1.25f - 0.1f, 1.2f, k.z - 1.2f, k.x - s * 1.25f + 0.1f, 7.5f, k.z - 1.0f, cIron, false);
        }
        var hallLight = new GameObject("Hall Light").AddComponent<Light>(); hallLight.transform.SetParent(cata, false); hallLight.transform.position = new Vector3(0, 10f, 33f);
        hallLight.type = LightType.Point; hallLight.range = 40f; hallLight.intensity = 0.6f; hallLight.color = new Color(1f, 0.85f, 0.65f); hallLight.shadows = LightShadows.None;

        // ----- the throne room: the browser's 27 x 21 tile arena (1.5 m a tile), north up; the chasm under it -----
        const int TW = 27, TH = 21; const float T = 1.5f, AZ0 = 64f, AH = 20f;
        float AX0 = -TW * T / 2f, AX1 = TW * T / 2f, AZ1 = AZ0 + TH * T;
        string[] grid = {   // pastimes.json finale.grid (row 0 is the dais end, north): 1 dais, 2 pillar, 4 fire vein
            "..........1111111..........", "..........1111111..........", "...........................", "...........................",
            "....2.................2....", ".............4.............", "...........................", ".........2.......2.........",
            "..4.....................4..", "...........................", "....2......4...4......2....", "...........................",
            "...........................", "...........................", ".........2.......2.........", ".............4.............",
            "....2.................2....", ".......4...........4.......", "...........................", "...........................", "..........................." };
        int[][] brk2 = { new[] { 7, 7 }, new[] { 19, 7 }, new[] { 13, 12 }, new[] { 10, 17 }, new[] { 16, 17 } };
        int[][] brk3 = { new[] { 6, 12 }, new[] { 20, 12 }, new[] { 11, 4 }, new[] { 15, 4 }, new[] { 13, 9 }, new[] { 8, 15 }, new[] { 18, 15 }, new[] { 3, 13 }, new[] { 23, 13 } };
        var phaseOf = new Dictionary<(int, int), int>();
        foreach (var (list, ph) in new[] { (brk2, 2), (brk3, 3) })
            foreach (var b in list)
                foreach (var (dx, dy) in new[] { (0, 0), (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int x = b[0] + dx, y = b[1] + dy;
                    if (x < 0 || y < 2 || x >= TW || y >= TH || grid[y][x] != '.') continue;   // never under the dais, a pillar, or a vein
                    if (!phaseOf.ContainsKey((x, y))) phaseOf[(x, y)] = ph;
                }
        Vector3 TileC(int x, int y) => new Vector3(AX0 + (x + 0.5f) * T, 0f, AZ1 - (y + 0.5f) * T);
        CRoom("The Throne Room", AX0, AZ0, AX1, AZ1, 0f, AH, floor: false, gaps: new[] { new Gap('S', 0f, 8f, 10f) });
        CB("The Chasm's Floor", AX0, -9f, AZ0, AX1, -8f, AZ1, cDark);
        var abyss = Solid("The Glow far down", cata, new Vector3(0, -7.95f, (AZ0 + AZ1) / 2), new Vector3(AX1 - AX0 - 0.4f, 0.04f, AZ1 - AZ0 - 0.4f), Quaternion.identity, chasmGlow); Object.DestroyImmediate(abyss.GetComponent<Collider>());
        CB("Chasm Wall W", AX0 - 0.5f, -9f, AZ0, AX0, 0f, AZ1, cStone); CB("Chasm Wall E", AX1, -9f, AZ0, AX1 + 0.5f, 0f, AZ1, cStone);
        CB("Chasm Wall N", AX0 - 0.5f, -9f, AZ1, AX1 + 0.5f, 0f, AZ1 + 0.5f, cStone); CB("Chasm Wall S", AX0 - 0.5f, -9f, AZ0 - 0.5f, AX1 + 0.5f, 0f, AZ0, cStone);
        var fall2 = new GameObject("Floor that falls at phase 2").transform; fall2.SetParent(cata, false);
        var fall3 = new GameObject("Floor that falls at phase 3").transform; fall3.SetParent(cata, false);
        var b2 = new List<GameObject>(); var b3 = new List<GameObject>();
        for (int y = 0; y < TH; y++)
        {
            int x = 0;
            while (x < TW)   // solid runs along the row, merged; the tiles that fall each their own piece
            {
                if (phaseOf.TryGetValue((x, y), out int ph))
                {
                    var c = TileC(x, y);
                    var tile = CB("Cracked Flag", c.x - T / 2, -0.6f, c.z - T / 2, c.x + T / 2, 0f, c.z + T / 2, Matte("Cracked Flags", new Color(0.26f, 0.22f, 0.24f)));
                    tile.transform.SetParent(ph == 2 ? fall2 : fall3, true); tile.isStatic = false;
                    var crk = Solid("Crack (violet)", tile.transform, c + Vector3.up * 0.01f, new Vector3(T * 0.8f, 0.02f, 0.06f), Quaternion.Euler(0, (x * 37 + y * 11) % 180, 0), violet); Object.DestroyImmediate(crk.GetComponent<Collider>()); crk.isStatic = false;
                    (ph == 2 ? b2 : b3).Add(tile);
                    x++; continue;
                }
                int x1 = x; while (x1 + 1 < TW && !phaseOf.ContainsKey((x1 + 1, y))) x1++;
                CB("Throne Room Floor", AX0 + x * T, -0.6f, AZ1 - (y + 1) * T, AX0 + (x1 + 1) * T, 0f, AZ1 - y * T, cFloor);
                x = x1 + 1;
            }
        }
        for (int y = 0; y < TH; y++)
            for (int x = 0; x < TW; x++)
            {
                var c = TileC(x, y);
                if (grid[y][x] == '2')   // a broken pillar
                {
                    float h = 3f + ((x * 7 + y * 3) % 5) * 1.6f;
                    Column(cata, "Broken Pillar", c, 1.3f, h, ashlar);
                    CB("Pillar (blocks)", c.x - 0.6f, 0f, c.z - 0.6f, c.x + 0.6f, h, c.z + 0.6f, ashlar).GetComponent<Renderer>().enabled = false;
                }
                else if (grid[y][x] == '4') { var v = Solid("Vein of Old Fire", cata, c + Vector3.up * 0.01f, new Vector3(T * 1.6f, 0.02f, 0.14f), Quaternion.Euler(0, (x * 53) % 180, 0), fireVein); Object.DestroyImmediate(v.GetComponent<Collider>()); }
            }
        // the dais and the throne
        CB("The Dais", AX0 + 10 * T, 0f, AZ1 - 2 * T, AX0 + 17 * T, 0.6f, AZ1, cDark);
        CB("Dais Step", AX0 + 10.5f * T, 0f, AZ1 - 2.5f * T, AX0 + 16.5f * T, 0.3f, AZ1 - 2 * T, cDark);
        Vector3 throne = new Vector3(0, 0.6f, AZ1 - 1.2f);
        CB("The Throne (seat)", -1.1f, 0.6f, throne.z - 0.6f, 1.1f, 1.4f, throne.z + 0.6f, cDark);
        CB("The Throne (back)", -1.2f, 1.4f, throne.z + 0.3f, 1.2f, 5.6f, throne.z + 0.7f, cDark);
        CB("The Throne (violet in the back)", -0.4f, 2.2f, throne.z + 0.26f, 0.4f, 5.0f, throne.z + 0.3f, violet, false);
        var roomLight = new GameObject("Throne Room Light (violet)").AddComponent<Light>(); roomLight.transform.SetParent(cata, false); roomLight.transform.position = new Vector3(0, 14f, (AZ0 + AZ1) / 2);
        roomLight.type = LightType.Point; roomLight.range = 45f; roomLight.intensity = 1.1f; roomLight.color = new Color(0.7f, 0.5f, 0.95f); roomLight.shadows = LightShadows.None;

        // ----- Sir Aldric: chained fifteen years at the foot of the throne; freed when Abaddon falls -----
        var chained = new GameObject("Sir Aldric (in chains, at the throne's foot)"); chained.transform.SetParent(cata, false);
        GameObject aldC = Npc("Sir Aldric in chains", new Vector3(3.2f, 0.6f, AZ1 - 1.6f), null, 1f, "soldier");
        aldC.transform.SetParent(chained.transform, true); aldC.transform.rotation = Quaternion.Euler(0, 200f, 0);
        aldC.GetComponent<LuminarRig>().pose = LuminarRig.Pose.SitGround;
        { var ch = Solid("Chain to the Throne", chained.transform, new Vector3(2.0f, 0.9f, AZ1 - 1.4f), new Vector3(2.4f, 0.08f, 0.08f), Quaternion.Euler(0, 10, 0), cIron); Object.DestroyImmediate(ch.GetComponent<Collider>()); }
        var freed = new GameObject("Sir Aldric (free)"); freed.transform.SetParent(cata, false);
        GameObject ald = Npc("Sir Aldric out of his chains", new Vector3(0, 0.05f, AZ1 - 6f), null, 1f, "soldier");
        ald.transform.SetParent(freed.transform, true); ald.transform.rotation = Quaternion.Euler(0, 180f, 0);
        var shaft = new GameObject("The Shaft of Light (when he falls)"); shaft.transform.SetParent(cata, false);
        { var l = shaft.AddComponent<Light>(); shaft.transform.position = new Vector3(0, 18f, (AZ0 + AZ1) / 2); shaft.transform.rotation = Quaternion.Euler(90, 0, 0);
          l.type = LightType.Spot; l.spotAngle = 40f; l.range = 30f; l.intensity = 5f; l.color = new Color(1f, 0.96f, 0.85f); }
        { var beamS = Solid("Light from Above", shaft.transform, new Vector3(0, 9f, (AZ0 + AZ1) / 2), new Vector3(3.5f, 18f, 3.5f), Quaternion.identity, SunHaloMat("Finale Light", new Color(1f, 0.95f, 0.82f), 1.2f));
          Object.DestroyImmediate(beamS.GetComponent<Collider>()); beamS.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; }

        // ----- Abaddon, the Destroyer -----
        GameObject guardian = Actor("Guardian - Abaddon, the Destroyer", new Vector3(0, 0.6f, AZ1 - 4f), Matte("Abaddon (robe)", new Color(0.23f, 0.08f, 0.20f)));
        var guardianHealth = guardian.AddComponent<LuminarHealth>();
        guardianHealth.maxHP = 1500;
        guardian.transform.localScale = Vector3.one * 1.6f;
        guardian.transform.rotation = Quaternion.Euler(0, 180f, 0);
        var looks = new GameObject[3];
        {
            Transform gv = guardian.transform; float H = LuminarScale.KnightHeight;
            string[] tint = { "#3a1a4a", "#2a0a2e", "#1a0418" }, hi = { "#8a4ad8", "#b026ff", "#ff2a5a" }, eye = { "#ff8a3a", "#ff3a3a", "#ffffff" };
            for (int ph = 0; ph < 3; ph++)
            {
                var g = new GameObject("Phase " + (ph + 1) + (ph == 0 ? " (the Deceiver)" : ph == 1 ? " (the Destroyer)" : " (the Desperate)")); g.transform.SetParent(gv, false);
                ColorUtility.TryParseHtmlString(tint[ph], out Color ct); ColorUtility.TryParseHtmlString(hi[ph], out Color ch); ColorUtility.TryParseHtmlString(eye[ph], out Color ce);
                Material mt = Matte("Abaddon Tint " + ph, ct), mh = Glow("Abaddon Light " + ph, ch, 1.4f), me = Glow("Abaddon Eyes " + ph, ce, 3f);
                Bit(g.transform, "Torso", new Vector3(0, H * 0.72f, 0), new Vector3(0.78f, 0.66f, 0.5f), mt);
                Bit(g.transform, "Head", new Vector3(0, H * 0.98f, 0), new Vector3(0.5f, 0.42f, 0.42f), mt);
                foreach (int s in new[] { -1, 1 }) Bit(g.transform, "Eye", new Vector3(s * 0.11f, H * 0.99f, 0.22f), new Vector3(0.1f, 0.08f, 0.04f), me);
                float span = 0.9f + ph * 0.45f;
                foreach (int s in new[] { -1, 1 }) Bit(g.transform, "Wing", new Vector3(s * (0.4f + span / 2), H * 0.85f + ph * 0.08f, -0.25f), new Vector3(span, 0.08f, 0.7f + ph * 0.2f), mt, 1f, new Vector3(0, 0, s * (25f - ph * 12f)));
                foreach (int s in new[] { -1, 1 }) Bit(g.transform, "Wing's Edge", new Vector3(s * (0.4f + span / 2), H * 0.86f + ph * 0.08f, -0.0f), new Vector3(span * 0.9f, 0.05f, 0.14f), mh, 1f, new Vector3(0, 0, s * (25f - ph * 12f)));
                if (ph == 0) { Bit(g.transform, "Crown", new Vector3(0, H * 1.1f, 0), new Vector3(0.52f, 0.14f, 0.44f), gold); Bit(g.transform, "Girdle of Gold", new Vector3(0, H * 0.6f, 0), new Vector3(0.82f, 0.1f, 0.54f), gold); }
                else foreach (int s in new[] { -1, 1 }) Bit(g.transform, "Horn", new Vector3(s * 0.2f, H * 1.12f + ph * 0.05f, 0), new Vector3(0.08f, 0.3f + ph * 0.18f, 0.08f), ph == 1 ? gold : mh, 1f, new Vector3(0, 0, -s * 20f));
                if (ph == 2) Bit(g.transform, "Mouth (teeth)", new Vector3(0, H * 0.92f, 0.22f), new Vector3(0.3f, 0.05f, 0.03f), cBone);
                g.SetActive(ph == 0);
                looks[ph] = g;
            }
            var heat = new GameObject("His Light").AddComponent<Light>(); heat.transform.SetParent(gv, false); heat.transform.localPosition = new Vector3(0, H * 0.9f, 0.5f);
            heat.type = LightType.Point; heat.range = 10f; heat.intensity = 2f; heat.color = new Color(0.7f, 0.3f, 1f);
        }
        var shades = new List<LuminarClaw>();
        for (int k = 0; k < 3; k++)
        {
            var sh = MakeClaw(new Vector3(-4f + k * 4f, 0.05f, AZ0 + 12f), 110, 22, "A Shade of Abaddon");
            sh.transform.SetParent(cata, true); sh.transform.localScale = Vector3.one * 1.15f;
            shades.Add(sh);
        }
        var edges = new List<Transform>();
        for (int k = 0; k < 4; k++)
        {
            var e = GameObject.CreatePrimitive(PrimitiveType.Cube); e.name = "The Creeping Shadow " + (k + 1);
            Object.DestroyImmediate(e.GetComponent<Collider>()); e.GetComponent<Renderer>().sharedMaterial = shadowM; e.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            e.transform.SetParent(cata, false); edges.Add(e.transform);
        }
        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder); ring.name = "The Slam (ring)";
        Object.DestroyImmediate(ring.GetComponent<Collider>()); ring.GetComponent<Renderer>().sharedMaterial = Glow("The Slam", new Color(0.7f, 0.3f, 1f), 1.2f); ring.transform.SetParent(cata, false);
        var lash = GameObject.CreatePrimitive(PrimitiveType.Cube); lash.name = "Volley Line";
        Object.DestroyImmediate(lash.GetComponent<Collider>()); lash.GetComponent<Renderer>().sharedMaterial = Glow("Volley Line (violet)", new Color(0.7f, 0.3f, 1f), 0.9f); lash.transform.SetParent(cata, false);
        var bolts = new List<Transform>();
        for (int k = 0; k < 48; k++)
        {
            var b = new GameObject("Violet Bolt " + (k + 1)).transform; b.SetParent(cata, false);
            var s = Solid("Bolt", b, Vector3.zero, new Vector3(0.2f, 0.2f, 0.8f), Quaternion.Euler(0, 0, 45), boltM); Object.DestroyImmediate(s.GetComponent<Collider>()); s.isStatic = false;
            b.gameObject.SetActive(false); bolts.Add(b);
        }

        // ----- the knight and the encounter -----
        LuminarKnight knight = MakeKnight(new Vector3(0, 0.05f, -2f));
        knight.enemy = null; knight.showDebugHud = false;
        var interactor = knight.gameObject.AddComponent<LuminarInteractor>();
        interactor.walls = 1 << cWall;
        knight.interactions = interactor;
        ApplyFinaleArrival(knight);
        Wire(knight, shades, cWall);
        knight.enemy = null;
        knight.orbit.distance = 4.6f; knight.orbit.pivotHeight = 1.55f; knight.orbit.shoulder = 0.55f;

        // the gate into the throne room (the "sanctum door"): it opens on the fight
        var gate = new GameObject("The Throne Room Threshold");
        gate.transform.SetParent(cata, false);
        var gateBlock = Solid("Threshold (blocks)", gate.transform, new Vector3(0, 4f, AZ0 - 0.2f), new Vector3(8f, 8f, 0.3f), Quaternion.identity, cStone, cWall);
        var veil = Solid("A Veil of Violet across the Threshold", gate.transform, new Vector3(0, 4f, AZ0 - 0.2f), new Vector3(8f, 8f, 0.05f), Quaternion.identity, Glow("Threshold Veil", new Color(0.4f, 0.15f, 0.6f), 0.6f));
        Object.DestroyImmediate(veil.GetComponent<Collider>()); gateBlock.GetComponent<Renderer>().enabled = false;

        var encounter = new GameObject("The Finale (Abaddon)").AddComponent<LuminarChapelEncounter>();
        encounter.player = knight;
        encounter.guardianHealth = guardianHealth;
        encounter.tellMesh = guardian.transform.Find("Visual").GetComponent<MeshRenderer>();
        encounter.walls = 1 << cWall;
        encounter.guardianLevel = 34;
        encounter.chapelIndex = 10; encounter.style = 10;
        encounter.bossName = "Abaddon, the Destroyer"; encounter.generalName = "Sir Aldric"; encounter.townName = "Luminar"; encounter.rewardId = "finale";
        encounter.tune = 0.7f;
        encounter.phaseLooks = looks; encounter.breakAtPhase2 = b2.ToArray(); encounter.breakAtPhase3 = b3.ToArray();
        encounter.shades = shades.ToArray(); encounter.shadowEdges = edges.ToArray();
        encounter.ring = ring.transform; encounter.lashLine = lash.transform; encounter.bolts = bolts.ToArray();
        encounter.showOnDefeat = new[] { shaft };
        encounter.introLines = new[] {
            "The throne room is cut into the heart of the mountain. Veins of old fire run in the floor; four broken pillars stand in each half; and on the dais, on the throne of the old kings, sits the one who promised the city the stars.",
            "Abaddon rises, and his wings unfold, almost courtly. At the foot of the throne, in chains, a grey knight lifts his head: General Aldric, head of the Lumins. Your father, who rode out fifteen years ago and did not return.",
            "“I am the morning star,” Abaddon says. “Did your God not also fall?”",
            "(His bolts come down a line, or out in a ring. Later he charges, slams the floor so a ring rolls out (jump it), and calls up shades: destroy them, for nothing touches him while they stand. Do not crowd him while he winds up. The floor will give way as he weakens, and from the second phase the shadow creeps in from the walls.)" };
        encounter.trialTitle = "Sir Aldric\nWhose doing is this, child?";
        encounter.answers = new[] { "My own: the strength of my arm, and all I have learned", "The ten Lumins', and the tools they gave me",
                                    "“This is the LORD's doing; it is marvellous in our eyes.” (Psalm 118:23)", "No one's. The dark simply ran its course" };
        encounter.rightAnswer = 2;
        encounter.wrongLines = new[] { "No, child. Think again whose strength was in your arm, and whose light was in those ten lamps." };
        encounter.rightLines = new[] {
            "My child… it is done. The Destroyer is fallen, and the long night with him.",
            "Fifteen years at his feet. He could beat me, child, and shame me, and make me watch; but he could never make me stop hoping. The Lord held on to me.",
            "You found my letters, then. I can see it in your face. There is more to tell, and it is a longer road than Luminar. But not tonight.",
            "Blessed be the Lord my Rock! “This is the LORD's doing; it is marvellous in our eyes.”",
            "Through your hand He has delivered us: Luminar is free. Come; King Karl himself would honour you. Kneel first, and give thanks with me. (E / Y)" };
        encounter.gate = gate;
        encounter.chainedGeneral = chained; encounter.freedGeneral = freed;
        encounter.arenaMin = new Vector3(AX0 + 0.8f, 0f, AZ0 + 0.8f); encounter.arenaMax = new Vector3(AX1 - 0.8f, 0f, AZ1 - 0.8f);
        knight.chapel = encounter;
        interactor.chapel = encounter;

        var gateUse = new GameObject("Threshold Use"); gateUse.transform.SetParent(cata, false); gateUse.transform.position = new Vector3(0, 0, AZ0 - 1.6f);
        var gatePoint = gateUse.AddComponent<LuminarUsePoint>();
        gatePoint.action = LuminarUsePoint.ActionKind.GuardianDoor; gatePoint.label = "the throne room"; gatePoint.reach = 2.2f;
        gatePoint.barrier = gate; gatePoint.chapel = encounter;
        var aldUse = new GameObject("Sir Aldric Use"); aldUse.transform.SetParent(freed.transform, false); aldUse.transform.position = new Vector3(0, 0, AZ1 - 7.5f);
        var aldPoint = aldUse.AddComponent<LuminarUsePoint>();
        aldPoint.action = LuminarUsePoint.ActionKind.General; aldPoint.label = "Sir Aldric"; aldPoint.chapel = encounter; aldPoint.reach = 2.4f;

        interactor.points = new[] { gatePoint, aldPoint, exitPoint }.Concat(cPoints).ToArray();
        new GameObject("Luminar Game (save)").AddComponent<LuminarGame>();
        BuildHud(knight, interactor, encounter);
        Save(scene, HellThroneScene);
        Debug.Log("[Luminar] The finale built: the Hall of the Ten, the throne room, Abaddon in three phases, Sir Aldric.");
    }

    // what a knight has on reaching the throne hall after all ten chapels (only used when the scene is played on its own)
    static void ApplyFinaleArrival(LuminarKnight knight)
    {
        knight.level = 30;
        knight.GetComponent<LuminarHealth>().maxHP = 100 + 12 * 29 + 20 + 10 + 12 + 15 + 12 + 10;   // 527, with Michael's armour, the helm, cloak, ring, buckler and bow
        knight.attack = 12 + 3 * 29 + 12 + 4 + 3 + 5;                                             // 123
        knight.defense = (int)(1.5f * 29) + 14 + 4 + 5 + 6 + 4 + 7;                               // 83
        knight.potions = 8;
        knight.potionHeal = 40;
    }
}
