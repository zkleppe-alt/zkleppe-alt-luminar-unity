using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Saltmere Point: the surf (LuminarSurf, LuminarSurfRules; the browser's engine/surf.js). The wave and its lip are shaped
// by LuminarSurf every frame; here go the sea, the sky, the Gull Head with its lighthouse out on the left, the pier and
// the town's beach houses along the shore behind the camera, the board and the knight's stand-in.
// The scene's frame is the curl's: the wave peels toward +X, the shore lies toward -Z, the open sea toward +Z.
public static partial class LuminarSceneBuilder
{
    public const string SurfScene = "SaltmerePoint";
    public const string SurfPierWorld = "The Long Pier (Saltmere)";

    [MenuItem("Luminar/33. Build Saltmere Point (the surf)", priority = 33)]
    public static void BuildSaltmerePoint()
    {
        if (!TmpReady()) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        cWall = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.78f, 0.94f); RenderSettings.ambientEquatorColor = new Color(0.56f, 0.70f, 0.78f); RenderSettings.ambientGroundColor = new Color(0.20f, 0.32f, 0.38f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 70f; RenderSettings.fogEndDistance = 320f; RenderSettings.fogColor = new Color(0.78f, 0.88f, 0.96f);
        var sunGo = GameObject.Find("Directional Light");
        if (sunGo != null) { sunGo.transform.rotation = Quaternion.Euler(38f, 200f, 0f); var sl = sunGo.GetComponent<Light>(); sl.color = new Color(1f, 0.95f, 0.84f); sl.intensity = 1.3f; sl.shadows = LightShadows.Soft; }
        var camGo = GameObject.Find("Main Camera");
        if (camGo != null) { var c = camGo.GetComponent<Camera>(); c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.70f, 0.84f, 0.96f); c.farClipPlane = 600f; c.fieldOfView = 58f; }

        var root = new GameObject("Saltmere Point").transform;
        Material face = Mat("Surf Face", new Color(0.10f, 0.42f, 0.50f)), lip = Mat("Surf Lip", new Color(0.30f, 0.66f, 0.70f)), foam = Matte("Surf Foam", new Color(0.95f, 0.98f, 1f)),
                 seaM = Mat("Surf Sea", new Color(0.16f, 0.46f, 0.58f)), sand = Matte("Saltmere Sand", new Color(0.86f, 0.78f, 0.58f)), rock = Matte("Gull Head Rock", new Color(0.42f, 0.40f, 0.38f)),
                 grass = Matte("Gull Head Turf", new Color(0.40f, 0.56f, 0.30f)), white = Matte("Lighthouse White", new Color(0.94f, 0.93f, 0.90f)), red = Matte("Lighthouse Red", new Color(0.70f, 0.16f, 0.14f)),
                 lamp = Glow("Lighthouse Lamp", new Color(1f, 0.86f, 0.52f), 1.6f), wood = Matte("Pier Timber", new Color(0.46f, 0.34f, 0.22f)), plank = Matte("Pier Planks", new Color(0.62f, 0.50f, 0.36f)),
                 wall = Matte("Beach House Wall", new Color(0.90f, 0.86f, 0.76f)), roofM = Matte("Beach House Roof", new Color(0.36f, 0.48f, 0.62f)), boardM = Mat("Surfboard", new Color(0.96f, 0.86f, 0.60f)),
                 stripe = Matte("Surfboard Stripe", new Color(0.70f, 0.20f, 0.16f));
        GameObject Prim(PrimitiveType k, string n, Vector3 at, Vector3 size, Material m, float yaw = 0f, Transform under = null)
        {
            var go = GameObject.CreatePrimitive(k); go.name = n; go.transform.SetParent(under ?? root, false);
            go.transform.localPosition = at; go.transform.localRotation = Quaternion.Euler(0, yaw, 0); go.transform.localScale = size; go.GetComponent<Renderer>().sharedMaterial = m;
            Object.DestroyImmediate(go.GetComponent<Collider>()); return go;
        }
        // the open sea (its ripples scroll past when it plays), and the shore: a sand beach behind the camera
        var sea = Prim(PrimitiveType.Plane, "The Sea", new Vector3(0, -0.02f, 60f), new Vector3(80f, 1f, 80f), seaM);
        var beach = Prim(PrimitiveType.Cube, "The Beach", new Vector3(10f, -0.6f, -58f), new Vector3(240f, 1.6f, 40f), sand); beach.transform.localRotation = Quaternion.Euler(-4f, 0, 0);
        // the Gull Head: a ridge of rock off to the left, out to sea, the lighthouse on its end
        var head = new GameObject("The Gull Head").transform; head.SetParent(root, false); head.localPosition = new Vector3(-78f, 0f, 46f); head.localRotation = Quaternion.Euler(0, 24f, 0);
        var rnd = new System.Random(7);
        for (int i = 0; i < 9; i++)
        {
            float u = i / 8f, h = 7f + 9f * Mathf.Sin(u * Mathf.PI) + (float)rnd.NextDouble() * 3f;
            var r = Prim(PrimitiveType.Cube, "Rock", new Vector3(-22f + u * 46f, h * 0.5f - 1f, (float)rnd.NextDouble() * 6f - 3f), new Vector3(9f + (float)rnd.NextDouble() * 5f, h, 12f + (float)rnd.NextDouble() * 6f), rock, (float)rnd.NextDouble() * 40f - 20f, head);
            r.transform.localRotation = Quaternion.Euler((float)rnd.NextDouble() * 10f - 5f, (float)rnd.NextDouble() * 40f - 20f, (float)rnd.NextDouble() * 10f - 5f);
            Prim(PrimitiveType.Cube, "Turf", new Vector3(r.transform.localPosition.x, h - 0.9f, r.transform.localPosition.z), new Vector3(r.transform.localScale.x * 0.9f, 0.6f, r.transform.localScale.z * 0.85f), grass, r.transform.localEulerAngles.y, head);
        }
        var lh = new GameObject("The Lighthouse").transform; lh.SetParent(head, false); lh.localPosition = new Vector3(24f, 9.5f, 0f);
        for (int b = 0; b < 5; b++) Prim(PrimitiveType.Cylinder, "Band", new Vector3(0, 1.4f + b * 2.8f, 0), new Vector3(3.2f - b * 0.22f, 1.4f, 3.2f - b * 0.22f), b % 2 == 0 ? white : red, 0f, lh);
        Prim(PrimitiveType.Cylinder, "Gallery", new Vector3(0, 14.4f, 0), new Vector3(3.4f, 0.2f, 3.4f), wood, 0f, lh);
        Prim(PrimitiveType.Cylinder, "Lantern", new Vector3(0, 15.4f, 0), new Vector3(1.6f, 0.8f, 1.6f), lamp, 0f, lh);
        Prim(PrimitiveType.Sphere, "Cap", new Vector3(0, 16.4f, 0), new Vector3(1.8f, 1.0f, 1.8f), red, 0f, lh);
        var beam = new GameObject("Lamp Light").AddComponent<Light>(); beam.transform.SetParent(lh, false); beam.transform.localPosition = new Vector3(0, 15.4f, 0); beam.type = LightType.Point; beam.range = 40f; beam.intensity = 1.2f; beam.color = new Color(1f, 0.86f, 0.55f);
        // the Long Pier off to the right along the shore, and the Strand's beach houses behind the beach
        var pier = new GameObject("The Long Pier").transform; pier.SetParent(root, false); pier.localPosition = new Vector3(70f, 0f, -44f); pier.localRotation = Quaternion.Euler(0, -8f, 0);
        Prim(PrimitiveType.Cube, "Deck", new Vector3(0, 3.0f, 28f), new Vector3(4f, 0.3f, 60f), plank, 0f, pier);
        for (int i = 0; i < 12; i++) for (int s = -1; s <= 1; s += 2) Prim(PrimitiveType.Cylinder, "Post", new Vector3(s * 1.8f, 1.2f, i * 5f), new Vector3(0.35f, 1.9f, 0.35f), wood, 0f, pier);
        for (int i = 0; i < 9; i++)
        {
            float x = -60f + i * 16f + (float)rnd.NextDouble() * 4f;
            var hs = new GameObject("Beach House").transform; hs.SetParent(root, false); hs.localPosition = new Vector3(x, 0.4f, -70f - (float)rnd.NextDouble() * 4f);
            Prim(PrimitiveType.Cube, "Walls", new Vector3(0, 2.2f, 0), new Vector3(7f, 4.4f, 6f), wall, 0f, hs);
            var rf = Prim(PrimitiveType.Cube, "Roof", new Vector3(0, 5.0f, 0), new Vector3(5.2f, 5.2f, 6.4f), roofM, 0f, hs); rf.transform.localRotation = Quaternion.Euler(0, 0, 45f); rf.transform.localScale = new Vector3(5.0f, 5.0f, 6.4f);
            Prim(PrimitiveType.Cube, "Stilts", new Vector3(0, -0.2f, 3.4f), new Vector3(7f, 0.3f, 1.2f), plank, 0f, hs);
        }
        // the board and the knight's stand-in (LuminarSurf sets them on the wave, and lays him down to paddle)
        var boardGo = new GameObject("Surfboard"); boardGo.transform.SetParent(root, false);
        var deck = Prim(PrimitiveType.Capsule, "Deck", new Vector3(0, 0.03f, 0), new Vector3(0.52f, 1.05f, 0.08f), boardM, 0f, boardGo.transform); deck.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var st = Prim(PrimitiveType.Cube, "Stripe", new Vector3(0, 0.075f, 0), new Vector3(0.06f, 0.01f, 1.8f), stripe, 0f, boardGo.transform);
        var fin = Prim(PrimitiveType.Cube, "Fin", new Vector3(0, -0.08f, -0.8f), new Vector3(0.02f, 0.18f, 0.16f), boardM, 0f, boardGo.transform);
        var me = Npc("You (surfing)", Vector3.zero, null, 1f, "knight"); { var col = me.GetComponent<Collider>(); if (col != null) Object.DestroyImmediate(col); }
        me.transform.SetParent(root, false);
        var surf = new GameObject("The Surf").AddComponent<LuminarSurf>(); surf.transform.SetParent(root, false);
        surf.waveMat = face; surf.lipMat = lip; surf.foamMat = foam; surf.seaMat = seaM; surf.boardMat = boardM; surf.sea = sea.GetComponent<Renderer>();
        surf.rider = me.GetComponent<LuminarRig>(); surf.board = boardGo.transform; surf.backScene = "LuminarWorld"; surf.backAt = SurfPierWorld;

        // the knight himself stands on the beach, out of the way and hidden while the set runs (he carries the save)
        var arrive = new GameObject("Saltmere Point (arrival)"); arrive.transform.SetParent(root, false); arrive.transform.position = new Vector3(-20f, 0.4f, -56f);
        var standOn = Prim(PrimitiveType.Cube, "Beach (where you stand)", new Vector3(-20f, -0.1f, -56f), new Vector3(8f, 0.4f, 8f), sand); standOn.AddComponent<BoxCollider>(); standOn.layer = cWall;
        LuminarKnight knight = MakeKnight(arrive.transform.position); knight.transform.rotation = arrive.transform.rotation;
        knight.enemy = null; knight.showDebugHud = false;
        var interactor = knight.gameObject.AddComponent<LuminarInteractor>(); interactor.walls = 1 << cWall; knight.interactions = interactor;
        Wire(knight, new List<LuminarClaw>(), cWall); knight.enemy = null;
        interactor.points = new LuminarUsePoint[0];
        new GameObject("Luminar Game (save)").AddComponent<LuminarGame>();
        BuildHud(knight, interactor, null);
        var place = root.gameObject.AddComponent<LuminarPlace>(); place.placeName = "Saltmere Point"; place.radius = 200f;
        Save(scene, SurfScene);
        Debug.Log("[Luminar] Saltmere Point built: the sea, the Gull Head and its lighthouse, the pier, the board. The wave is shaped when it plays.");
    }
}
