using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Stormgate's lists (the browser's lists.js joust, remade to be winnable: LuminarJoust, LuminarJoustRules). A long sanded
// run with the striped tilt down its middle; stands either side three tiers high, full of the city in its colours; the
// royal box with its canopy at the middle of the tilt; the knights' pavilions at either end; banners all along; the
// quintain on its post for practice. The herald stands by the near pavilion; the gate back to the city is behind him.
// Reached from the Training Yard in the Lower City, where Dame Elspeth, the Marshal of the Lists, sends you through.
public static partial class LuminarSceneBuilder
{
    public const string ListsScene = "StormgateLists";

    [MenuItem("Luminar/31. Build Stormgate's Lists (the joust)", priority = 31)]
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
        Block("Meadow", root, new Vector3(0, -0.1f, 0), new Vector3(140f, 0.2f, 180f), grass);
        Block("The Run", root, new Vector3(0, 0.01f, 0), new Vector3(9f, 0.02f, 96f), sand, false);
        for (int i = 0; i < 48; i++)   // the tilt: boards striped red and gold, on posts
        {
            float z = -36f + i * 1.5f;
            Block("Tilt Board", root, new Vector3(0, 0.95f, z + 0.75f), new Vector3(0.12f, 0.6f, 1.5f), i % 2 == 0 ? red : goldM);
            if (i % 2 == 0) Block("Tilt Post", root, new Vector3(0, 0.6f, z), new Vector3(0.16f, 1.3f, 0.16f), timber);
        }
        Block("Tilt Rail", root, new Vector3(0, 1.3f, 0), new Vector3(0.14f, 0.1f, 72f), timber);
        foreach (int s in new[] { -1, 1 }) Block("Run Fence", root, new Vector3(s * 4.6f, 0.55f, 0), new Vector3(0.1f, 1.1f, 92f), white);

        // the stands either side, three tiers, full of people
        var crowd = new List<Transform>();
        var rnd = new System.Random(11);
        foreach (int s in new[] { -1, 1 })
            for (float z = -32f; z <= 32f; z += 2.2f)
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
        for (float z = -40f; z <= 40f; z += 8f)
            foreach (int s in new[] { -1, 1 })
            {
                Block("Banner Pole", root, new Vector3(s * 5.2f, 2.5f, z), new Vector3(0.1f, 5f, 0.1f), timber, false);
                Block("Banner", root, new Vector3(s * 5.2f, 4.0f, z + 0.5f), new Vector3(0.04f, 1.6f, 0.9f), (z / 8f + s) % 2 == 0 ? red : blue, false);
            }
        // the pavilions at either end: round tents, striped, with pennants
        foreach (var (x, z, m) in new[] { (-9f, 46f, blue), (9f, 46f, red), (-9f, -46f, red), (9f, -46f, blue) })
        {
            var pv = new GameObject("Pavilion").transform; pv.SetParent(root, false); pv.position = new Vector3(x, 0, z);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cylinder); wall.name = "Pavilion Wall"; wall.transform.SetParent(pv, false); wall.transform.position = new Vector3(x, 1.4f, z); wall.transform.localScale = new Vector3(5f, 1.4f, 5f); wall.GetComponent<Renderer>().sharedMaterial = white; wall.layer = cWall;
            Prim(PrimitiveType.Cylinder, "Pavilion Band", pv, new Vector3(x, 2.6f, z), new Vector3(5.1f, 0.25f, 5.1f), m);
            Prim(PrimitiveType.Capsule, "Pavilion Roof", pv, new Vector3(x, 3.2f, z), new Vector3(5.2f, 1.6f, 5.2f), m);
            Prim(PrimitiveType.Cylinder, "Pennant Pole", pv, new Vector3(x, 5.4f, z), new Vector3(0.08f, 1.2f, 0.08f), timber);
            Block("Pennant", root, new Vector3(x, 6.3f, z + 0.45f), new Vector3(0.03f, 0.4f, 0.8f), goldM, false);
        }
        // the city beyond: Stormgate's walls on the rise
        for (int i = 0; i < 9; i++) Block("Distant Wall", root, new Vector3(-60f + i * 15f, 6f, -80f), new Vector3(15f, 12f, 3f), stone, false);
        for (int i = 0; i < 4; i++) Prim(PrimitiveType.Cylinder, "Distant Tower", root, new Vector3(-45f + i * 30f, 9f, -80f), new Vector3(6f, 9f, 6f), stone);

        // the quintain: a post on the tilt's far side, an arm, a shield to strike and a sandbag to swing round
        var quintain = new GameObject("The Quintain").transform; quintain.SetParent(root, false); quintain.position = new Vector3(1.25f, 0, 0f);
        Prim(PrimitiveType.Cylinder, "Quintain Post", quintain, new Vector3(1.25f, 1.25f, 0f), new Vector3(0.22f, 1.25f, 0.22f), timber);
        Prim(PrimitiveType.Cube, "Quintain Arm", quintain, new Vector3(1.25f, 2.35f, 0f), new Vector3(1.8f, 0.12f, 0.12f), timber);
        Prim(PrimitiveType.Sphere, "Sandbag", quintain, new Vector3(2.0f, 2.0f, 0f), new Vector3(0.35f, 0.5f, 0.35f), Matte("Sandbag", new Color(0.62f, 0.52f, 0.36f)));
        var qPivot = new GameObject("Quintain Shield Pivot").transform; qPivot.SetParent(quintain, false); qPivot.position = new Vector3(0.62f, 2.05f, 0.05f); qPivot.rotation = Quaternion.Euler(0, -20f, 0);
        var qDisc = new GameObject("Quintain Shield").transform; qDisc.SetParent(qPivot, false);
        ShieldOn(qDisc, Matte("Quintain Shield", new Color(0.70f, 0.56f, 0.34f)), steel, out _);

        // the two horses and their riders (stand-ins: the knight himself is set aside while a joust runs)
        var unused = new List<LuminarUsePoint>();
        var myHorse = MakeSteed(new Vector3(-1.25f, 0, 34f), 180f, "Your Charger", new Color(0.88f, 0.86f, 0.82f), unused);
        var foeHorse = MakeSteed(new Vector3(1.25f, 0, -34f), 0f, "His Charger", new Color(0.36f, 0.22f, 0.12f), unused);
        foreach (var h in new[] { myHorse, foeHorse }) { var m = h.transform.Find("Mount"); if (m != null) Object.DestroyImmediate(m.gameObject); h.puppet = true; }
        var me = Npc("You", Vector3.zero, null, 1f, "knight"); var him = Npc("Your Opponent", Vector3.zero, null, 1f, "knight");
        foreach (var r in new[] { me, him }) { var col = r.GetComponent<Collider>(); if (col != null) Object.DestroyImmediate(col); }
        me.transform.SetParent(myHorse.saddle, false); him.transform.SetParent(foeHorse.saddle, false);
        var myRig = me.GetComponent<LuminarRig>(); var hisRig = him.GetComponent<LuminarRig>();
        myRig.pose = LuminarRig.Pose.Ride; hisRig.pose = LuminarRig.Pose.Ride;
        Transform Lance(Transform rider, Material m)
        {
            var piv = new GameObject("Lance").transform; piv.SetParent(rider, false); piv.localPosition = new Vector3(0.3f, 0.8f, 0.1f);
            Prim(PrimitiveType.Cylinder, "Shaft", piv, Vector3.zero, Vector3.one, m).transform.localScale = new Vector3(0.09f, 1.9f, 0.09f);
            var sh = piv.Find("Shaft"); sh.localPosition = new Vector3(0, 0, 1.6f); sh.localRotation = Quaternion.Euler(90, 0, 0);
            var vam = Prim(PrimitiveType.Cylinder, "Vamplate", piv, Vector3.zero, Vector3.one, steel).transform; vam.localPosition = new Vector3(0, 0, 0.4f); vam.localRotation = Quaternion.Euler(90, 0, 0); vam.localScale = new Vector3(0.3f, 0.04f, 0.3f);
            return piv;
        }
        var myLance = Lance(me.transform, lanceM); var hisLance = Lance(him.transform, Matte("Lance Striped", new Color(0.62f, 0.18f, 0.16f)));
        var myShield = new GameObject("Your Shield (his target)").transform; myShield.SetParent(me.transform, false); myShield.localPosition = new Vector3(-0.35f, 0.95f, 0.15f);
        var myDisc = new GameObject("Shield").transform; myDisc.SetParent(myShield, false); myDisc.localRotation = Quaternion.Euler(0, -25f, 0); ShieldOn(myDisc, blue, goldM, out _);
        var foePivot = new GameObject("His Shield Pivot").transform; foePivot.SetParent(him.transform, false); foePivot.localPosition = new Vector3(-0.38f, 0.95f, 0.2f); foePivot.localRotation = Quaternion.Euler(0, -25f, 0);
        var foeDisc = new GameObject("His Shield").transform; foeDisc.SetParent(foePivot, false);
        ShieldOn(foeDisc, Matte("Foe Shield", new Color(0.3f, 0.4f, 0.6f)), goldM, out Renderer paint);

        // the aiming ring: gold, glowing, laid on his shield
        var ring = new GameObject("Aim Ring").transform; ring.SetParent(root, false);
        Material glowM = Glow("Aim Ring", new Color(1f, 0.85f, 0.35f), 3f);
        for (int k = 0; k < 16; k++)
        {
            float a = k * Mathf.PI * 2f / 16f;
            var seg = Prim(PrimitiveType.Cube, "Ring", ring, Vector3.zero, Vector3.one, glowM).transform;
            seg.localPosition = new Vector3(Mathf.Cos(a) * 0.1f, Mathf.Sin(a) * 0.1f, 0); seg.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg + 90f); seg.localScale = new Vector3(0.042f, 0.014f, 0.01f);
        }
        Prim(PrimitiveType.Sphere, "Ring Dot", ring, Vector3.zero, Vector3.one * 0.022f, glowM).transform.localPosition = Vector3.zero;

        // the herald, the way back to the city, the knight
        var herald = Npc("The Herald", new Vector3(-6f, 0, 41f), null, 1f, "soldier"); herald.transform.SetParent(root, true); herald.transform.rotation = Quaternion.Euler(0, 150f, 0);
        Prim(PrimitiveType.Cylinder, "Herald's Trumpet", herald.transform, herald.transform.position + new Vector3(0.25f, 1.35f, -0.2f), new Vector3(0.05f, 0.35f, 0.05f), goldM, Quaternion.Euler(70, 0, 0));
        var talk = new GameObject("Talk"); talk.transform.SetParent(herald.transform, false);
        var hp = talk.AddComponent<LuminarUsePoint>(); hp.action = LuminarUsePoint.ActionKind.Talk; hp.label = "The Herald"; hp.reach = 2.6f; hp.lines = new[] { "Hear ye!" };
        var joust = new GameObject("The Joust").AddComponent<LuminarJoust>(); joust.transform.SetParent(root, false);
        hp.custom = joust;
        joust.myHorse = myHorse; joust.foeHorse = foeHorse; joust.myRider = myRig; joust.foeRider = hisRig; joust.myLance = myLance; joust.foeLance = hisLance;
        joust.foePivot = foePivot; joust.foeDisc = foeDisc; joust.foePaint = paint; joust.myShield = myShield;
        joust.quintain = quintain; joust.quintainPivot = qPivot; joust.quintainDisc = qDisc; joust.reticle = ring; joust.crowd = crowd.ToArray();
        var back = new GameObject("After the Joust"); back.transform.SetParent(root, false); back.transform.SetPositionAndRotation(new Vector3(-4.6f, 0.05f, 40f), Quaternion.Euler(0, 160f, 0));
        joust.knightReturn = back.transform;

        var arrive = new GameObject("The Lists (arrival)"); arrive.transform.SetParent(root, false); arrive.transform.SetPositionAndRotation(new Vector3(-5f, 0.05f, 47f), Quaternion.Euler(0, 180f, 0));
        Block("City Gate Arch", root, new Vector3(-5f, 4.2f, 50f), new Vector3(6f, 1.2f, 1.2f), stone);
        foreach (int s in new[] { -1, 1 }) Block("City Gate Pier", root, new Vector3(-5f + s * 3.4f, 2f, 50f), new Vector3(1.2f, 4f, 1.2f), stone);
        var exitGo = new GameObject("Back to the city"); exitGo.transform.SetParent(root, false); exitGo.transform.position = new Vector3(-5f, 0, 49.5f);
        var exit = exitGo.AddComponent<LuminarUsePoint>(); exit.action = LuminarUsePoint.ActionKind.Enter; exit.label = "the gate (back into Stormgate)"; exit.scene = "LuminarWorld"; exit.arriveAt = ListsGateWorld; exit.reach = 2.4f;

        LuminarKnight knight = MakeKnight(arrive.transform.position);
        knight.transform.rotation = arrive.transform.rotation;
        knight.enemy = null; knight.showDebugHud = false;
        var interactor = knight.gameObject.AddComponent<LuminarInteractor>(); interactor.walls = 1 << cWall; knight.interactions = interactor;
        Wire(knight, new List<LuminarClaw>(), cWall); knight.enemy = null;
        interactor.points = new[] { hp, exit };
        new GameObject("Luminar Game (save)").AddComponent<LuminarGame>();
        BuildHud(knight, interactor, null);
        var place = root.gameObject.AddComponent<LuminarPlace>(); place.placeName = "The Lists of Stormgate"; place.radius = 80f;
        Save(scene, ListsScene);
        Debug.Log("[Luminar] Stormgate's lists built: the tilt, the stands, the royal box, the quintain, the herald and the joust.");
    }

    public const string ListsGateWorld = "The Lists Gate (Stormgate)";

    // a heater shield as a round-topped disc: the field, a rim, a boss (its front, the boss, toward the pivot's +z: the
    // oncoming rider), its face flat along the pivot's x and y
    static void ShieldOn(Transform at, Material field, Material trim, out Renderer paint)
    {
        GameObject P(PrimitiveType k, string n, Vector3 pos, Vector3 size, Material m)
        {
            var go = GameObject.CreatePrimitive(k); go.name = n; Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(at, false); go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(90, 0, 0); go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = m; return go;
        }
        P(PrimitiveType.Cylinder, "Rim", new Vector3(0, 0, -0.012f), new Vector3(0.76f, 0.012f, 0.76f), trim);
        paint = P(PrimitiveType.Cylinder, "Field", Vector3.zero, new Vector3(0.72f, 0.02f, 0.72f), field).GetComponent<Renderer>();
        P(PrimitiveType.Sphere, "Boss", new Vector3(0, 0, 0.03f), new Vector3(0.2f, 0.2f, 0.08f), trim);
    }
}
