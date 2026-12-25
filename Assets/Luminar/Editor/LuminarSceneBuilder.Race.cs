using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// The Royal Park, under Stormgate's walls: the steeplechase (the browser's race.js "The King's Tourney"; LuminarRace and
// LuminarRaceRules). The course itself (turf, rails, fences, take-off lines, the finish) is built by LuminarRace when the
// scene plays, from the rules' own line; here go the park round it: the meadow, the pond in the middle, oaks and topiary,
// the grandstand by the finish with the King's box, the four horses and their jockeys in their silks, the Clerk of the
// Course, and the gate back to the Royal Stables in the city (the Stablemaster sends you out).
public static partial class LuminarSceneBuilder
{
    public const string RaceScene = "StormgateRoyalPark";
    public const string RaceGateWorld = "The Royal Park Gate (Stormgate)";

    [MenuItem("Luminar/32. Build the Royal Park (the steeplechase)", priority = 32)]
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
        Prim(PrimitiveType.Cube, "Meadow", new Vector3(0, -0.1f, 0), new Vector3(260f, 0.2f, 240f), meadow, true);
        Prim(PrimitiveType.Cylinder, "The Pond", new Vector3(course.pond.x, 0.02f, course.pond.z), new Vector3(course.pond.r * 2f, 0.02f, course.pond.r * 1.4f), water);
        bool OnCourse(Vector3 p, float margin) { for (int i = 0; i < course.x.Count; i += 2) if ((new Vector2(course.x[i], course.z[i]) - new Vector2(p.x, p.z)).magnitude < course.width / 2f + margin) return true; return false; }
        var rnd = new System.Random(4);
        for (int i = 0; i < 140; i++)   // oaks and topiary round the park, kept off the turf and the pond
        {
            var p = new Vector3((float)rnd.NextDouble() * 220f - 110f, 0, (float)rnd.NextDouble() * 200f - 100f);
            if (OnCourse(p, 8f) || new Vector2(p.x - course.pond.x, (p.z - course.pond.z) / 0.7f).magnitude < course.pond.r + 4f) continue;
            if (rnd.NextDouble() < 0.7) { Prim(PrimitiveType.Cylinder, "Oak Trunk", p + Vector3.up * 1.4f, new Vector3(0.6f, 1.4f, 0.6f), bark); Prim(PrimitiveType.Sphere, "Oak Crown", p + Vector3.up * 4.0f, new Vector3(4.6f, 3.6f, 4.6f), oak); }
            else { Prim(PrimitiveType.Cylinder, "Topiary Pot", p + Vector3.up * 0.3f, new Vector3(0.8f, 0.3f, 0.8f), clay); Prim(PrimitiveType.Sphere, "Topiary", p + Vector3.up * 1.2f, new Vector3(1.4f, 1.4f, 1.4f), hedge); Prim(PrimitiveType.Sphere, "Topiary Top", p + Vector3.up * 2.2f, Vector3.one * 0.9f, hedge); }
        }
        // the grandstand on the outside of the finish, the King's box in its middle
        var fp = course.At(0f); Vector3 fn = new Vector3(-Mathf.Sin(fp.ang), 0, Mathf.Cos(fp.ang)), ff = new Vector3(Mathf.Cos(fp.ang), 0, Mathf.Sin(fp.ang));
        Vector3 outside = Vector3.Dot(new Vector3(fp.x, 0, fp.z) - new Vector3(course.pond.x, 0, course.pond.z), fn) > 0 ? fn : -fn;
        float standYaw = Quaternion.LookRotation(-outside).eulerAngles.y;
        Vector3 standAt = new Vector3(fp.x, 0, fp.z) + outside * (course.width / 2f + 6f);
        var crowdM = new[] { Matte("Crowd Red", new Color(0.70f, 0.18f, 0.18f)), Matte("Crowd Blue", new Color(0.20f, 0.32f, 0.62f)), Matte("Crowd Gold", new Color(0.84f, 0.70f, 0.32f)), Matte("Crowd White", new Color(0.92f, 0.90f, 0.84f)) };
        Material skin = Matte("Crowd Skin", new Color(0.88f, 0.70f, 0.54f));
        for (int tier = 0; tier < 4; tier++)
        {
            float h = 0.6f + tier * 0.8f; Vector3 at = standAt + outside * (tier * 1.5f);
            Prim(PrimitiveType.Cube, "Grandstand", at + Vector3.up * h / 2f, new Vector3(30f, h, 1.5f), tier % 2 == 0 ? timber : stone, true, standYaw);
            for (float x = -14f; x <= 14f; x += 1.1f)
            {
                if (rnd.NextDouble() < 0.15 || (Mathf.Abs(x) < 3f && tier >= 2)) continue;
                Vector3 sp = at + ff * x + Vector3.up * h;
                Prim(PrimitiveType.Cube, "Spectator", sp + Vector3.up * 0.3f, new Vector3(0.4f, 0.55f, 0.34f), crowdM[rnd.Next(crowdM.Length)], false, standYaw);
                Prim(PrimitiveType.Sphere, "Head", sp + Vector3.up * 0.72f, Vector3.one * 0.26f, skin);
            }
        }
        Vector3 box = standAt + outside * 3.5f + Vector3.up * 2.8f;
        Prim(PrimitiveType.Cube, "The King's Box Canopy", box + Vector3.up * 2.8f, new Vector3(6f, 0.2f, 4f), slate, false, standYaw);
        foreach (int s in new[] { -1, 1 }) Prim(PrimitiveType.Cube, "Canopy Pole", box + ff * s * 2.9f + Vector3.up * 1.4f, new Vector3(0.15f, 2.8f, 0.15f), goldM, false, standYaw);
        Prim(PrimitiveType.Cube, "The King's Chair", box + Vector3.up * 0.6f, new Vector3(1f, 1.2f, 1f), goldM, false, standYaw);
        // Stormgate on its rise beyond the park
        for (int i = 0; i < 10; i++) Prim(PrimitiveType.Cube, "City Wall", new Vector3(-80f + i * 17f, 8f, -125f), new Vector3(17f, 16f, 3f), stone);
        for (int i = 0; i < 5; i++) { Prim(PrimitiveType.Cylinder, "City Tower", new Vector3(-72f + i * 36f, 12f, -125f), new Vector3(7f, 12f, 7f), stone); Prim(PrimitiveType.Capsule, "Tower Roof", new Vector3(-72f + i * 36f, 25f, -125f), new Vector3(7.6f, 3f, 7.6f), slate); }
        Prim(PrimitiveType.Cube, "The Cathedral", new Vector3(0, 18f, -140f), new Vector3(16f, 36f, 10f), stone); Prim(PrimitiveType.Capsule, "Cathedral Spire", new Vector3(0, 40f, -140f), new Vector3(6f, 8f, 6f), slate);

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

        // the Clerk of the Course by the finish, the gate back to the city behind the stand
        Vector3 clerkAt = new Vector3(fp.x, 0, fp.z) + outside * (course.width / 2f + 3f) - ff * 18f;
        var clerk = Npc("The Clerk of the Course", clerkAt, null, 1f, "elder"); clerk.transform.SetParent(root, true); clerk.transform.rotation = Quaternion.LookRotation(-outside);
        var talk = new GameObject("Talk"); talk.transform.SetParent(clerk.transform, false);
        var cp = talk.AddComponent<LuminarUsePoint>(); cp.action = LuminarUsePoint.ActionKind.Talk; cp.label = "The Clerk of the Course"; cp.reach = 2.6f; cp.lines = new[] { "The King's Tourney!" };
        var race = new GameObject("The Race").AddComponent<LuminarRace>(); race.transform.SetParent(root, false);
        cp.custom = race;
        race.horses = horses; race.jockeys = jockeys; race.knightRider = meRig;
        race.turf = turf; race.rail = rail; race.hedge = hedge; race.water = water; race.white = rail; race.ditch = ditch;
        var back = new GameObject("After the Race"); back.transform.SetParent(root, false); back.transform.SetPositionAndRotation(clerkAt + outside * 1.6f + ff * 1.5f, Quaternion.LookRotation(-outside)); race.knightReturn = back.transform;
        Vector3 gateAt = clerkAt + outside * 9f;
        Prim(PrimitiveType.Cube, "Park Gate Arch", gateAt + Vector3.up * 4.2f, new Vector3(6f, 1.2f, 1.2f), stone, true, standYaw);
        foreach (int s in new[] { -1, 1 }) Prim(PrimitiveType.Cube, "Park Gate Pier", gateAt + ff * s * 3.4f + Vector3.up * 2f, new Vector3(1.2f, 4f, 1.2f), stone, true, standYaw);
        var arrive = new GameObject("The Royal Park (arrival)"); arrive.transform.SetParent(root, false); arrive.transform.SetPositionAndRotation(gateAt - outside * 2f + Vector3.up * 0.05f, Quaternion.LookRotation(-outside));
        var exitGo = new GameObject("Back to the city"); exitGo.transform.SetParent(root, false); exitGo.transform.position = gateAt;
        var exit = exitGo.AddComponent<LuminarUsePoint>(); exit.action = LuminarUsePoint.ActionKind.Enter; exit.label = "the park gate (back to the Royal Stables)"; exit.scene = "LuminarWorld"; exit.arriveAt = RaceGateWorld; exit.reach = 2.6f;

        LuminarKnight knight = MakeKnight(arrive.transform.position); knight.transform.rotation = arrive.transform.rotation;
        knight.enemy = null; knight.showDebugHud = false;
        var interactor = knight.gameObject.AddComponent<LuminarInteractor>(); interactor.walls = 1 << cWall; knight.interactions = interactor;
        Wire(knight, new List<LuminarClaw>(), cWall); knight.enemy = null;
        interactor.points = new[] { cp, exit };
        new GameObject("Luminar Game (save)").AddComponent<LuminarGame>();
        BuildHud(knight, interactor, null);
        var place = root.gameObject.AddComponent<LuminarPlace>(); place.placeName = "The Royal Park"; place.radius = 120f;
        Save(scene, RaceScene);
        Debug.Log("[Luminar] The Royal Park built: the meadow, the pond, the grandstand, four horses, the Clerk. The course itself is laid when it plays.");
    }
}
