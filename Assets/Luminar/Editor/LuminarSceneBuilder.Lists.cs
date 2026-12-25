using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Stormgate's lists (the browser's lists.js joust, remade to be winnable: LuminarJoust, LuminarJoustRules). A long sanded
// run with the striped tilt down its middle, and beside it the ring for the sword duel (LuminarDuel); stands either side three tiers high, full of the city in its colours; the
// royal box with its canopy at the middle of the tilt; the knights' pavilions at either end; banners all along; the
// quintain on its post for practice. The herald stands by the near pavilion; the gate back to the city is behind him.
// Reached from the Training Yard in the Lower City, where Dame Elspeth, the Marshal of the Lists, sends you through.
public static partial class LuminarSceneBuilder
{
    public const string ListsScene = "StormgateLists";

    [MenuItem("Luminar/31. Build Stormgate's Lists (the joust, the duel, the melee and the tournament)", priority = 31)]
    public static void BuildStormgateLists()
    {
        if (!TmpReady()) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        cWall = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.70f, 0.82f); RenderSettings.ambientEquatorColor = new Color(0.55f, 0.52f, 0.46f); RenderSettings.ambientGroundColor = new Color(0.30f, 0.26f, 0.20f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 60f; RenderSettings.fogEndDistance = 200f; RenderSettings.fogColor = new Color(0.72f, 0.78f, 0.86f);
        var sunGo = GameObject.Find("Directional Light");
        if (sunGo != null) { sunGo.transform.rotation = Quaternion.Euler(48f, 140f, 0f); var sl = sunGo.GetComponent<Light>(); sl.color = new Color(1f, 0.95f, 0.86f); sl.intensity = 1.25f; sl.shadows = LightShadows.Soft; }

        var root = new GameObject("The Lists of Stormgate").transform;
        Material sand = Matte("Lists Sand", new Color(0.80f, 0.70f, 0.52f)), grass = Matte("Lists Grass", new Color(0.36f, 0.52f, 0.28f)),
                 red = Matte("Lists Red", new Color(0.55f, 0.12f, 0.14f)), goldM = Mat("Lists Gold", new Color(0.84f, 0.68f, 0.30f)), blue = Matte("Lists Blue", new Color(0.18f, 0.28f, 0.58f)),
                 timber = Matte("Lists Timber", new Color(0.46f, 0.32f, 0.18f)), white = Matte("Lists White", new Color(0.93f, 0.91f, 0.86f)), stone = Matte("Lists Stone", new Color(0.74f, 0.71f, 0.64f)),
                 lanceM = Matte("Lance Ash", new Color(0.90f, 0.86f, 0.76f)), steel = Mat("Lists Steel", new Color(0.62f, 0.64f, 0.68f));
        Material[] crowdM = { Matte("Crowd Red", new Color(0.70f, 0.18f, 0.18f)), Matte("Crowd Blue", new Color(0.20f, 0.32f, 0.62f)), Matte("Crowd Gold", new Color(0.84f, 0.70f, 0.32f)), Matte("Crowd White", new Color(0.92f, 0.90f, 0.84f)), Matte("Crowd Green", new Color(0.24f, 0.48f, 0.30f)) };
        Material skin = Matte("Crowd Skin", new Color(0.88f, 0.70f, 0.54f));
        GameObject Block(string n, Transform p, Vector3 at, Vector3 size, Material m, bool solid = true, Quaternion? rot = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = n; go.transform.SetParent(p, false);
            go.transform.SetPositionAndRotation(at, rot ?? Quaternion.identity); go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = m; if (!solid) Object.DestroyImmediate(go.GetComponent<Collider>()); else go.layer = cWall;
            return go;
        }
        GameObject Prim(PrimitiveType k, string n, Transform p, Vector3 at, Vector3 size, Material m, Quaternion? rot = null)
        {
            var go = GameObject.CreatePrimitive(k); go.name = n; go.transform.SetParent(p, false); Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetPositionAndRotation(at, rot ?? Quaternion.identity); go.transform.localScale = size; go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        // the field, the run and the tilt
        Block("Meadow", root, new Vector3(0, -0.1f, 0), new Vector3(160f, 0.2f, 270f), grass);
        Block("The Run", root, new Vector3(0, 0.01f, 0), new Vector3(9.6f, 0.02f, 156f), sand, false);
        for (int i = 0; i < 88; i++)   // the tilt: boards striped red and gold, on posts
        {
            float z = -66f + i * 1.5f;
            Block("Tilt Board", root, new Vector3(0, 0.95f, z + 0.75f), new Vector3(0.12f, 0.6f, 1.5f), i % 2 == 0 ? red : goldM);
            if (i % 2 == 0) Block("Tilt Post", root, new Vector3(0, 0.6f, z), new Vector3(0.16f, 1.3f, 0.16f), timber);
        }
        Block("Tilt Rail", root, new Vector3(0, 1.3f, 0), new Vector3(0.14f, 0.1f, 132f), timber);
        foreach (int s in new[] { -1, 1 }) Block("Run Fence", root, new Vector3(s * 4.6f, 0.55f, 0), new Vector3(0.1f, 1.1f, 140f), white);

        // the stands either side, three tiers, full of people
        var crowd = new List<Transform>();
        var rnd = new System.Random(11);
        foreach (int s in new[] { -1, 1 })
            for (float z = -59.4f; z <= 59.4f; z += 2.2f)
            {
                if (s > 0 && Mathf.Abs(z) < 6f) continue;   // the royal box goes here
                for (int tier = 0; tier < 3; tier++)
                {
                    float x = s * (7f + tier * 1.4f), y = 0.6f + tier * 0.8f;
                    Block("Stand", root, new Vector3(x, y / 2f, z), new Vector3(1.4f, y, 2.2f), tier % 2 == 0 ? timber : Matte("Lists Timber Pale", new Color(0.56f, 0.42f, 0.26f)));
                    for (int k = 0; k < 2; k++)
                    {
                        if (rnd.NextDouble() < 0.12) continue;
                        var person = new GameObject("Spectator").transform; person.SetParent(root, false); person.position = new Vector3(x, y, z - 0.5f + k * 1.0f);
                        Prim(PrimitiveType.Cube, "Body", person, person.position + new Vector3(0, 0.3f, 0), new Vector3(0.4f, 0.55f, 0.34f), crowdM[rnd.Next(crowdM.Length)]);
                        Prim(PrimitiveType.Sphere, "Head", person, person.position + new Vector3(0, 0.72f, 0), Vector3.one * 0.26f, skin);
                        crowd.Add(person);
                    }
                }
            }
        // the royal box: a dais, a canopy in blue and gold, the king's chair
        Block("Royal Dais", root, new Vector3(8.5f, 0.9f, 0), new Vector3(4f, 1.8f, 11f), stone);
        Block("Royal Canopy", root, new Vector3(8.5f, 4.8f, 0), new Vector3(4.6f, 0.2f, 11.6f), blue, false);
        foreach (int sz in new[] { -1, 1 }) foreach (int sx in new[] { -1, 1 }) Block("Canopy Pole", root, new Vector3(8.5f + sx * 2.1f, 3.3f, sz * 5.5f), new Vector3(0.15f, 3f, 0.15f), goldM);
        Block("Canopy Valance", root, new Vector3(6.25f, 4.45f, 0), new Vector3(0.06f, 0.5f, 11.6f), goldM, false);
        Block("The King's Chair", root, new Vector3(8.8f, 2.4f, 0), new Vector3(1f, 1.2f, 1f), goldM, false);
        for (int k = 0; k < 6; k++) { var pr = new GameObject("Courtier").transform; pr.SetParent(root, false); pr.position = new Vector3(8.0f, 1.8f, -4f + k * 1.6f + (k >= 3 ? 1.6f : 0f)); Prim(PrimitiveType.Cube, "Body", pr, pr.position + new Vector3(0, 0.32f, 0), new Vector3(0.42f, 0.6f, 0.36f), k % 2 == 0 ? blue : crowdM[2]); Prim(PrimitiveType.Sphere, "Head", pr, pr.position + new Vector3(0, 0.78f, 0), Vector3.one * 0.26f, skin); crowd.Add(pr); }
        // banners all along, red and blue
        for (float z = -64f; z <= 64f; z += 8f)
            foreach (int s in new[] { -1, 1 })
            {
                Block("Banner Pole", root, new Vector3(s * 5.2f, 2.5f, z), new Vector3(0.1f, 5f, 0.1f), timber, false);
                Block("Banner", root, new Vector3(s * 5.2f, 4.0f, z + 0.5f), new Vector3(0.04f, 1.6f, 0.9f), (z / 8f + s) % 2 == 0 ? red : blue, false);
            }
        // the pavilions at either end: round tents, striped, with pennants
        foreach (var (x, z, m) in new[] { (-9f, 76f, blue), (9f, 76f, red), (-9f, -76f, red), (9f, -76f, blue) })
        {
            var pv = new GameObject("Pavilion").transform; pv.SetParent(root, false); pv.position = new Vector3(x, 0, z);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cylinder); wall.name = "Pavilion Wall"; wall.transform.SetParent(pv, false); wall.transform.position = new Vector3(x, 1.4f, z); wall.transform.localScale = new Vector3(5f, 1.4f, 5f); wall.GetComponent<Renderer>().sharedMaterial = white; wall.layer = cWall;
            Prim(PrimitiveType.Cylinder, "Pavilion Band", pv, new Vector3(x, 2.6f, z), new Vector3(5.1f, 0.25f, 5.1f), m);
            Prim(PrimitiveType.Capsule, "Pavilion Roof", pv, new Vector3(x, 3.2f, z), new Vector3(5.2f, 1.6f, 5.2f), m);
            Prim(PrimitiveType.Cylinder, "Pennant Pole", pv, new Vector3(x, 5.4f, z), new Vector3(0.08f, 1.2f, 0.08f), timber);
            Block("Pennant", root, new Vector3(x, 6.3f, z + 0.45f), new Vector3(0.03f, 0.4f, 0.8f), goldM, false);
        }
        // the city beyond: Stormgate's walls on the rise
        for (int i = 0; i < 9; i++) Block("Distant Wall", root, new Vector3(-60f + i * 15f, 6f, -128f), new Vector3(15f, 12f, 3f), stone, false);
        for (int i = 0; i < 4; i++) Prim(PrimitiveType.Cylinder, "Distant Tower", root, new Vector3(-45f + i * 30f, 9f, -128f), new Vector3(6f, 9f, 6f), stone);

        // the riders (stand-ins: the knight himself is set aside while a joust runs). Their horses, shields and lances, and the
        // quintain, are made by LuminarJoust when it plays, in whatever colours are flown
        var me = SurfHero("You (riding)", false); var him = Npc("Your Opponent", Vector3.zero, null, 1f, "knight");
        foreach (var r in new[] { me, him }) { var col = r.GetComponent<Collider>(); if (col != null) Object.DestroyImmediate(col); r.transform.SetParent(root, false); }
        var myRig = me.GetComponent<LuminarRig>(); var hisRig = him.GetComponent<LuminarRig>();

        // the ring, west of the pavilions: a round of sand railed about, benches all round it, a gate toward the lists. Its
        // fighters, swords and shields are LuminarDuel's; Godric, the master-at-arms, stands by the gate
        Vector3 rc = new Vector3(-34f, 0f, 72f); var ringCrowd = new List<Transform>(); const int Bays = 24; Vector3 Round(float a, float rad, float y) => rc + new Vector3(Mathf.Sin(a) * rad, y, Mathf.Cos(a) * rad);
        var ringSand = Prim(PrimitiveType.Cylinder, "The Ring", root, rc + new Vector3(0, 0.012f, 0), new Vector3(14.9f, 0.012f, 14.9f), sand); ringSand.isStatic = true;
        Block("Path to the Ring", root, new Vector3(-16.5f, 0.006f, 72f), new Vector3(20f, 0.012f, 3f), sand, false);
        for (int i = 0; i < Bays; i++)
        {
            float a = i * Mathf.PI * 2f / Bays, deg = a * Mathf.Rad2Deg; bool gate = i == 6, royal = i == 18; var rot = Quaternion.Euler(0, deg, 0); float Wide(float rad) => rad * 2f * Mathf.Tan(Mathf.PI / Bays) + 0.04f;
            Block("Ring Post", root, Round(a + Mathf.PI / Bays, 7.6f, 0.57f), new Vector3(0.14f, 1.15f, 0.14f), timber, false); if (gate) continue;
            Block("Ring Rail", root, Round(a, 7.5f, 0.58f), new Vector3(Wide(7.5f), 0.95f, 0.08f), i % 4 == 0 ? red : i % 4 == 2 ? blue : i % 4 == 1 ? goldM : white, true, rot); Block("Ring Rail Top", root, Round(a, 7.5f, 1.08f), new Vector3(Wide(7.5f), 0.09f, 0.14f), timber, false, rot);
            for (int k = 0; k < 4; k++)
            {
                float rad = 9f + k * 1.05f, y = 0.5f + k * 0.55f; Block("Ring Bench", root, Round(a, rad, y / 2f), new Vector3(Wide(rad + 0.5f), y, 1.05f), k % 2 == 0 ? timber : Matte("Lists Timber Pale", new Color(0.56f, 0.42f, 0.26f)), true, rot); if (royal && k < 2) continue; int n = Mathf.FloorToInt(Wide(rad) / 0.85f);
                for (int j = 0; j < n; j++) { if (rnd.NextDouble() < 0.12) continue; float da = ((j + 0.5f) / n - 0.5f) * Mathf.PI * 2f / Bays * 0.96f; var person = new GameObject("Spectator").transform; person.SetParent(root, false); person.SetPositionAndRotation(Round(a + da, rad, y), Quaternion.Euler(0, deg + 180f, 0)); Prim(PrimitiveType.Cube, "Body", person, person.position + new Vector3(0, 0.3f, 0), new Vector3(0.4f, 0.55f, 0.34f), crowdM[rnd.Next(crowdM.Length)], person.rotation); Prim(PrimitiveType.Sphere, "Head", person, person.position + new Vector3(0, 0.72f, 0), Vector3.one * 0.26f, skin); ringCrowd.Add(person); }
            }
            Block("Ring Awning", root, Round(a, 11.4f, 5f), new Vector3(Wide(13f), 0.08f, 4.7f), royal ? blue : i % 2 == 1 ? white : i % 4 == 0 ? red : blue, false, Quaternion.Euler(0, deg, 0) * Quaternion.Euler(-9f, 0, 0)); Block("Awning Pole", root, Round(a + Mathf.PI / Bays, 13.3f, 2.65f), new Vector3(0.14f, 5.3f, 0.14f), timber, false); if (i % 2 == 1) Block("Awning Pole", root, Round(a, 9.3f, 2.35f), new Vector3(0.12f, 4.7f, 0.12f), timber, false);
            if (i % 3 == 1) { Block("Ring Banner Pole", root, Round(a, 8.3f, 3.2f), new Vector3(0.09f, 6.4f, 0.09f), white, false); Block("Ring Banner", root, Round(a, 8.3f, 5.6f) + rot * new Vector3(0.5f, 0, 0), new Vector3(0.9f, 1.6f, 0.04f), i % 2 == 0 ? red : blue, false, rot); }
        }
        Block("Judge's Chair", root, Round(18 * Mathf.PI * 2f / Bays, 10.4f, 1.9f), new Vector3(0.9f, 1.5f, 0.8f), goldM, false, Quaternion.Euler(0, 270f, 0));
        var duelMe = SurfHero("You (duelling)", false); var duelHim = Npc("Your Opponent (duelling)", Vector3.zero, null, 1f, "knight"); foreach (var q in new[] { duelMe, duelHim }) { var col = q.GetComponent<Collider>(); if (col != null) Object.DestroyImmediate(col); q.transform.SetParent(root, false); }
        var duel = new GameObject("The Duel").AddComponent<LuminarDuel>(); duel.transform.SetParent(root, false); duel.transform.position = rc + new Vector3(0, 0.024f, 0); duel.myRig = duelMe.GetComponent<LuminarRig>(); duel.foeRig = duelHim.GetComponent<LuminarRig>(); duel.crowd = ringCrowd.ToArray();
        var godric = Npc("Godric, Master-at-Arms", new Vector3(-18.4f, 0, 74.6f), null, 1f, "soldier"); godric.transform.SetParent(root, true); godric.transform.rotation = Quaternion.Euler(0, 100f, 0);
        var gTalk = new GameObject("Talk"); gTalk.transform.SetParent(godric.transform, false); var gp = gTalk.AddComponent<LuminarUsePoint>(); gp.action = LuminarUsePoint.ActionKind.Talk; gp.label = "Godric, Master-at-Arms (the duel)"; gp.reach = 2.6f; gp.lines = new[] { "This is the ring." }; gp.custom = duel;
        var after = new GameObject("After the Duel"); after.transform.SetParent(root, false); after.transform.SetPositionAndRotation(new Vector3(-16.6f, 0.05f, 73.4f), Quaternion.Euler(0, 300f, 0)); duel.knightReturn = after.transform;

        // the melee, in the same ring: eight stand-ins, and Wynn and Tobin waiting by the gate for a third
        var melee = new GameObject("The Melee").AddComponent<LuminarMelee>(); melee.transform.SetParent(root, false); melee.transform.position = duel.transform.position; melee.crowd = duel.crowd; melee.rigs = new LuminarRig[8];
        for (int i = 0; i < 8; i++) { var q = i == 0 ? SurfHero("You (in the melee)", false) : Npc(i < 3 ? "Your Friend " + i : "Their Man " + (i - 2), Vector3.zero, null, 1f, "knight"); var col = q.GetComponent<Collider>(); if (col != null) Object.DestroyImmediate(col); q.transform.SetParent(root, false); melee.rigs[i] = q.GetComponent<LuminarRig>(); }
        var wynn = Npc("Wynn", new Vector3(-18.4f, 0, 69.2f), null, 1f, "peasantF"); wynn.transform.SetParent(root, true); wynn.transform.rotation = Quaternion.Euler(0, 80f, 0); var tobin = Npc("Tobin", new Vector3(-19.0f, 0, 67.8f), null, 1.06f, "soldier"); tobin.transform.SetParent(root, true); tobin.transform.rotation = Quaternion.Euler(0, 60f, 0);
        var wTalk = new GameObject("Talk"); wTalk.transform.SetParent(wynn.transform, false); var wp = wTalk.AddComponent<LuminarUsePoint>(); wp.action = LuminarUsePoint.ActionKind.Talk; wp.label = "Wynn (the melee)"; wp.reach = 2.6f; wp.lines = new[] { "We need a third!" }; wp.custom = melee;
        var afterM = new GameObject("After the Melee"); afterM.transform.SetParent(root, false); afterM.transform.SetPositionAndRotation(new Vector3(-16.6f, 0.05f, 70.0f), Quaternion.Euler(0, 250f, 0)); melee.knightReturn = afterM.transform;

        // the Grand Tournament: the Lord Steward at his table on the path between the lists and the ring; two stand-ins for the giving of the cup
        var tourney = new GameObject("The Grand Tournament").AddComponent<LuminarTourney>(); tourney.transform.SetParent(root, false); tourney.transform.position = duel.transform.position; tourney.duel = duel; tourney.melee = melee;
        GameObject StandIn(string n, bool hero) { var q = hero ? SurfHero(n, false) : Npc(n, Vector3.zero, null, 1f, "knight"); var col = q.GetComponent<Collider>(); if (col != null) Object.DestroyImmediate(col); q.transform.SetParent(root, false); return q; }
        tourney.myRig = StandIn("You (with the cup)", true).GetComponent<LuminarRig>(); tourney.champRig = StandIn("The Champion (with the cup)", false).GetComponent<LuminarRig>();
        Block("Steward's Table", root, new Vector3(-12.6f, 0.45f, 74.4f), new Vector3(1.9f, 0.9f, 0.8f), timber); Block("Table Cloth", root, new Vector3(-12.6f, 0.92f, 74.4f), new Vector3(2.0f, 0.04f, 0.9f), red, false); for (int i = 0; i < 3; i++) Prim(PrimitiveType.Cylinder, "Cup on Show", root, new Vector3(-13.2f + i * 0.6f, 1.1f, 74.4f), new Vector3(0.16f, 0.15f, 0.16f), i == 2 ? goldM : i == 1 ? steel : timber);
        var steward = Npc("The Lord Steward", new Vector3(-12.6f, 0, 75.4f), null, 1f, "elder"); steward.transform.SetParent(root, true); steward.transform.rotation = Quaternion.Euler(0, 180f, 0);
        var sTalk = new GameObject("Talk"); sTalk.transform.SetParent(steward.transform, false); var sp = sTalk.AddComponent<LuminarUsePoint>(); sp.action = LuminarUsePoint.ActionKind.Talk; sp.label = "The Lord Steward (the Grand Tournament)"; sp.reach = 3.2f; sp.lines = new[] { "Eight knights, four days." }; sp.custom = tourney;
        var afterT = new GameObject("After the Tournament"); afterT.transform.SetParent(root, false); afterT.transform.SetPositionAndRotation(new Vector3(-12.6f, 0.05f, 72.6f), Quaternion.identity); tourney.knightReturn = afterT.transform;

        // the herald, the way back to the city, the knight
        var herald = Npc("The Herald", new Vector3(-6f, 0, 71f), null, 1f, "soldier"); herald.transform.SetParent(root, true); herald.transform.rotation = Quaternion.Euler(0, 150f, 0);
        Prim(PrimitiveType.Cylinder, "Herald's Trumpet", herald.transform, herald.transform.position + new Vector3(0.25f, 1.35f, -0.2f), new Vector3(0.05f, 0.35f, 0.05f), goldM, Quaternion.Euler(70, 0, 0));
        var talk = new GameObject("Talk"); talk.transform.SetParent(herald.transform, false);
        var hp = talk.AddComponent<LuminarUsePoint>(); hp.action = LuminarUsePoint.ActionKind.Talk; hp.label = "The Herald"; hp.reach = 2.6f; hp.lines = new[] { "Hear ye!" };
        var joust = new GameObject("The Joust").AddComponent<LuminarJoust>(); joust.transform.SetParent(root, false); tourney.joust = joust;
        hp.custom = joust;
        joust.myRider = myRig; joust.foeRider = hisRig; joust.crowd = crowd.ToArray();
        var back = new GameObject("After the Joust"); back.transform.SetParent(root, false); back.transform.SetPositionAndRotation(new Vector3(-4.6f, 0.05f, 70f), Quaternion.Euler(0, 160f, 0));
        joust.knightReturn = back.transform;

        var arrive = new GameObject("The Lists (arrival)"); arrive.transform.SetParent(root, false); arrive.transform.SetPositionAndRotation(new Vector3(-5f, 0.05f, 77f), Quaternion.Euler(0, 180f, 0));
        Block("City Gate Arch", root, new Vector3(-5f, 4.2f, 80f), new Vector3(6f, 1.2f, 1.2f), stone);
        foreach (int s in new[] { -1, 1 }) Block("City Gate Pier", root, new Vector3(-5f + s * 3.4f, 2f, 80f), new Vector3(1.2f, 4f, 1.2f), stone);
        var exitGo = new GameObject("Back to the city"); exitGo.transform.SetParent(root, false); exitGo.transform.position = new Vector3(-5f, 0, 79.5f);
        var exit = exitGo.AddComponent<LuminarUsePoint>(); exit.action = LuminarUsePoint.ActionKind.Enter; exit.label = "the gate (back into Stormgate)"; exit.scene = "LuminarWorld"; exit.arriveAt = ListsGateWorld; exit.reach = 2.4f;

        LuminarKnight knight = MakeKnight(arrive.transform.position);
        knight.transform.rotation = arrive.transform.rotation;
        knight.enemy = null; knight.showDebugHud = false;
        var interactor = knight.gameObject.AddComponent<LuminarInteractor>(); interactor.walls = 1 << cWall; knight.interactions = interactor;
        Wire(knight, new List<LuminarClaw>(), cWall); knight.enemy = null;
        interactor.points = new[] { hp, gp, wp, sp, exit };
        new GameObject("Luminar Game (save)").AddComponent<LuminarGame>();
        BuildHud(knight, interactor, null);
        var place = root.gameObject.AddComponent<LuminarPlace>(); place.placeName = "The Lists of Stormgate"; place.radius = 110f;
        Save(scene, ListsScene);
        Debug.Log("[Luminar] Stormgate's lists built: the tilt, the stands, the royal box, the quintain, the herald and the joust, and the ring with Godric (the duel) and Wynn (the melee).");
    }

    public const string ListsGateWorld = "The Lists Gate (Stormgate)";
}
