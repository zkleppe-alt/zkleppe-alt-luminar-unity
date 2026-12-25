using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// The racecourse scene for all four of the King's Tourney's courses (the browser's race.js; LuminarRace and
// LuminarRaceRules): Hearthvale, Ironhold's moor, Dusthaven's sand, Stormgate's Royal Park. Everything that differs by
// course (the turf and fences, ponds, trees, the town on the skyline, the grandstand, where the Clerk, the gate and the
// arrival stand) is laid by LuminarRace when the scene wakes, for the course the town's horse-master sent you to. Here go
// what all four share: the ground, the four horses and their jockeys in silks, the knight's stand-in, the Clerk.
public static partial class LuminarSceneBuilder
{
    public const string RaceScene = "TheRacecourse";
    public const string RaceGateWorld = "The Royal Park Gate (Stormgate)";

    [MenuItem("Luminar/32. Build the Racecourse (the steeplechase: four courses)", priority = 32)]
    public static void BuildRoyalPark()
    {
        if (!TmpReady()) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        cWall = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.60f, 0.72f, 0.88f); RenderSettings.ambientEquatorColor = new Color(0.56f, 0.60f, 0.50f); RenderSettings.ambientGroundColor = new Color(0.28f, 0.30f, 0.20f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 90f; RenderSettings.fogEndDistance = 260f; RenderSettings.fogColor = new Color(0.80f, 0.86f, 0.94f);
        var sunGo = GameObject.Find("Directional Light");
        if (sunGo != null) { sunGo.transform.rotation = Quaternion.Euler(50f, 210f, 0f); var sl = sunGo.GetComponent<Light>(); sl.color = new Color(1f, 0.96f, 0.84f); sl.intensity = 1.25f; sl.shadows = LightShadows.Soft; }
        var course = LuminarRaceRules.RoyalParkCourse();
        var root = new GameObject("The Royal Park").transform;
        Material meadow = Matte("Park Meadow", new Color(0.36f, 0.60f, 0.34f)), turf = Matte("Park Turf", new Color(0.56f, 0.74f, 0.38f)), rail = Matte("Park Rail", new Color(0.95f, 0.94f, 0.90f)),
                 hedge = Matte("Park Hedge", new Color(0.24f, 0.46f, 0.22f)), water = Glow("Park Water", new Color(0.30f, 0.52f, 0.80f), 0.4f), ditch = Matte("Park Ditch", new Color(0.36f, 0.28f, 0.18f)),
                 stone = Matte("Park Stone", new Color(0.70f, 0.68f, 0.62f)), slate = Matte("Park Slate", new Color(0.29f, 0.40f, 0.66f)), oak = Matte("Park Oak Leaves", new Color(0.24f, 0.46f, 0.24f)),
                 bark = Matte("Park Bark", new Color(0.36f, 0.24f, 0.13f)), clay = Matte("Park Clay Pot", new Color(0.63f, 0.35f, 0.23f)), red = Matte("Park Red", new Color(0.62f, 0.14f, 0.14f)), goldM = Mat("Park Gold", new Color(0.84f, 0.68f, 0.30f)),
                 timber = Matte("Park Timber", new Color(0.48f, 0.34f, 0.20f));
        GameObject Prim(PrimitiveType k, string n, Vector3 at, Vector3 size, Material m, bool solid = false, float yaw = 0f)
        {
            var go = GameObject.CreatePrimitive(k); go.name = n; go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); go.transform.localScale = size; go.GetComponent<Renderer>().sharedMaterial = m;
            if (!solid) Object.DestroyImmediate(go.GetComponent<Collider>()); else go.layer = cWall; return go;
        }
        var meadowGo = Prim(PrimitiveType.Cube, "Meadow", new Vector3(0, -0.1f, 0), new Vector3(280f, 0.2f, 260f), meadow, true);   // (coloured for the course when it plays)
        // the horses (Tempest, Ember, Psalm, Raven: the rules' order) and their jockeys in silks
        var unused = new List<LuminarUsePoint>();
        var horses = new LuminarSteed[4]; var jockeys = new LuminarRig[4];
        string[] silk = { "#c82a2a", "#2a7a3a", "#d8b04a", "#6a3a9a" };
        for (int i = 0; i < 4; i++)
        {
            var m = LuminarRaceRules.Horses[i]; ColorUtility.TryParseHtmlString(m.coat, out Color coat);
            var h = MakeSteed(new Vector3(0, 0, 0), 0f, m.name, coat, unused);
            var mt = h.transform.Find("Mount"); if (mt != null) Object.DestroyImmediate(mt.gameObject);
            h.puppet = true; h.transform.SetParent(root, true); horses[i] = h;
            var j = Npc($"{m.name}'s jockey", Vector3.zero, null, 0.92f, "child");
            var col = j.GetComponent<Collider>(); if (col != null) Object.DestroyImmediate(col);
            ColorUtility.TryParseHtmlString(silk[i], out Color sc);
            var silks = GameObject.CreatePrimitive(PrimitiveType.Cube); silks.name = "Silks"; Object.DestroyImmediate(silks.GetComponent<Collider>());
            silks.transform.SetParent(j.transform, false); silks.transform.localPosition = new Vector3(0, 1.0f, 0); silks.transform.localScale = new Vector3(0.42f, 0.42f, 0.26f); silks.GetComponent<Renderer>().sharedMaterial = Matte("Silks " + m.name, sc);
            var cap = GameObject.CreatePrimitive(PrimitiveType.Sphere); cap.name = "Cap"; Object.DestroyImmediate(cap.GetComponent<Collider>());
            cap.transform.SetParent(j.transform, false); cap.transform.localPosition = new Vector3(0, 1.48f, 0); cap.transform.localScale = new Vector3(0.24f, 0.14f, 0.26f); cap.GetComponent<Renderer>().sharedMaterial = Matte("Silks " + m.name, sc);
            j.transform.SetParent(h.saddle, false); var jr = j.GetComponent<LuminarRig>(); jr.pose = LuminarRig.Pose.Ride; jockeys[i] = jr;
        }
        var me = Npc("You (riding)", Vector3.zero, null, 1f, "knight"); { var col = me.GetComponent<Collider>(); if (col != null) Object.DestroyImmediate(col); }
        me.transform.SetParent(root, false); var meRig = me.GetComponent<LuminarRig>(); meRig.pose = LuminarRig.Pose.Ride; me.SetActive(false);

        // the Clerk, the gate, the arrival: LuminarRace sets them beside whichever course's finish
        var clerk = Npc("The Clerk of the Course", new Vector3(0, 0, 0), null, 1f, "elder"); clerk.transform.SetParent(root, true);
        var talk = new GameObject("Talk"); talk.transform.SetParent(clerk.transform, false);
        var cp = talk.AddComponent<LuminarUsePoint>(); cp.action = LuminarUsePoint.ActionKind.Talk; cp.label = "The Clerk of the Course"; cp.reach = 2.6f; cp.lines = new[] { "The King's Tourney!" };
        var race = new GameObject("The Race").AddComponent<LuminarRace>(); race.transform.SetParent(root, false);
        cp.custom = race;
        race.horses = horses; race.jockeys = jockeys; race.knightRider = meRig; race.clerk = clerk.transform; race.meadow = meadowGo.GetComponent<Renderer>();
        race.turf = turf; race.rail = rail; race.hedge = hedge; race.water = water; race.white = rail; race.ditch = ditch;
        var back = new GameObject("After the Race"); back.transform.SetParent(root, false); race.back = back.transform; race.knightReturn = back.transform;
        var arrive = new GameObject("The Racecourse (arrival)"); arrive.transform.SetParent(root, false); arrive.transform.position = new Vector3(0, 0.05f, 60f); race.arrival = arrive.transform;
        var exitGo = new GameObject("Back to town"); exitGo.transform.SetParent(root, false);
        var exit = exitGo.AddComponent<LuminarUsePoint>(); exit.action = LuminarUsePoint.ActionKind.Enter; exit.label = "the gate (back to town)"; exit.scene = "LuminarWorld"; exit.arriveAt = RaceGateWorld; exit.reach = 2.6f;
        race.exit = exit;

        LuminarKnight knight = MakeKnight(arrive.transform.position); knight.transform.rotation = arrive.transform.rotation;
        knight.enemy = null; knight.showDebugHud = false;
        var interactor = knight.gameObject.AddComponent<LuminarInteractor>(); interactor.walls = 1 << cWall; knight.interactions = interactor;
        Wire(knight, new List<LuminarClaw>(), cWall); knight.enemy = null;
        interactor.points = new[] { cp, exit };
        new GameObject("Luminar Game (save)").AddComponent<LuminarGame>();
        BuildHud(knight, interactor, null);
        var place = root.gameObject.AddComponent<LuminarPlace>(); place.placeName = "The Racecourse"; place.radius = 130f;
        Save(scene, RaceScene);
        Debug.Log("[Luminar] The Racecourse built: four horses, the Clerk. The course and its country are laid when it plays (Hearthvale, Ironhold, Dusthaven or the Royal Park).");
    }
}
