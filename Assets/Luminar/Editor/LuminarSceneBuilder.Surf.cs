using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// The surf breaks (LuminarSurf, LuminarSurfRules, LuminarSurfShores): one scene for all four. The moving sea, the thrown
// lips and each break's shore (Thornwood Rivermouth, Saltmere Point, Sunfall Reef, Mistral Bluffs) are made when it plays,
// for the break whose surfer sent you. Here: the light, the far sea, the board, the knight's stand-in, the knight himself.
// The scene's frame: X along the beach, +Z out to sea, the break line at Z = 0, the waterline about Z = -58.
public static partial class LuminarSceneBuilder
{
    public const string SurfScene = "SurfBreaks";
    public const string SurfArrive = "The Surf (arrival)";
    public const string SurfPierWorld = "The Long Pier (Saltmere)";

    [MenuItem("Luminar/33. Build the Surf Breaks (four breaks: Thornwood, Saltmere, Sunfall, Mistral)", priority = 33)]
    public static void BuildSurfBreaks()
    {
        if (!TmpReady()) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        cWall = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.78f, 0.94f); RenderSettings.ambientEquatorColor = new Color(0.56f, 0.70f, 0.78f); RenderSettings.ambientGroundColor = new Color(0.20f, 0.32f, 0.38f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 80f; RenderSettings.fogEndDistance = 360f; RenderSettings.fogColor = new Color(0.78f, 0.88f, 0.96f);
        var sunGo = GameObject.Find("Directional Light");
        if (sunGo != null) { sunGo.transform.rotation = Quaternion.Euler(38f, 200f, 0f); var sl = sunGo.GetComponent<Light>(); sl.color = new Color(1f, 0.95f, 0.84f); sl.intensity = 1.3f; sl.shadows = LightShadows.Soft; }
        var camGo = GameObject.Find("Main Camera");
        if (camGo != null) { var c = camGo.GetComponent<Camera>(); c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.70f, 0.84f, 0.96f); c.farClipPlane = 700f; c.fieldOfView = 58f; }

        var root = new GameObject("The Surf Breaks").transform;
        Material face = Mat("Surf Face", new Color(0.10f, 0.42f, 0.50f)), lip = Mat("Surf Lip", new Color(0.30f, 0.66f, 0.70f)), foam = Matte("Surf Foam", new Color(0.95f, 0.98f, 1f)),
                 seaM = Mat("Surf Sea", new Color(0.16f, 0.46f, 0.58f)), boardM = Mat("Surfboard", new Color(0.96f, 0.86f, 0.60f)), stripe = Matte("Surfboard Stripe", new Color(0.70f, 0.20f, 0.16f)),
                 sand = Matte("Surf Beach Sand", new Color(0.86f, 0.78f, 0.58f));
        GameObject Prim(PrimitiveType k, string n, Vector3 at, Vector3 size, Material m, Transform under = null)
        {
            var go = GameObject.CreatePrimitive(k); go.name = n; go.transform.SetParent(under ?? root, false);
            go.transform.localPosition = at; go.transform.localScale = size; go.GetComponent<Renderer>().sharedMaterial = m;
            Object.DestroyImmediate(go.GetComponent<Collider>()); return go;
        }
        var sea = Prim(PrimitiveType.Plane, "The Far Sea", new Vector3(0, -0.06f, 120f), new Vector3(100f, 1f, 100f), seaM);
        // the board and the knight's stand-in (LuminarSurf lays him down to paddle and stands him up to ride)
        var boardGo = new GameObject("Surfboard"); boardGo.transform.SetParent(root, false);
        var deck = Prim(PrimitiveType.Capsule, "Deck", new Vector3(0, 0.03f, 0), new Vector3(0.61f, 1.15f, 0.08f), boardM, boardGo.transform); deck.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Prim(PrimitiveType.Cube, "Stripe", new Vector3(0, 0.075f, 0), new Vector3(0.06f, 0.01f, 1.8f), stripe, boardGo.transform);
        Prim(PrimitiveType.Cube, "Fin", new Vector3(0, -0.08f, -0.8f), new Vector3(0.02f, 0.18f, 0.16f), boardM, boardGo.transform);
        GameObject me = SurfHero();
        me.transform.SetParent(root, false);
        var surf = new GameObject("The Surf").AddComponent<LuminarSurf>(); surf.transform.SetParent(root, false);
        surf.waveMat = face; surf.lipMat = lip; surf.foamMat = foam; surf.seaMat = seaM; surf.boardMat = boardM; var ws = Shader.Find("Luminar/Surf Water"); if (ws != null && ws.isSupported) { var wm = Mat("Surf Water", Color.white); wm.shader = ws; EditorUtility.SetDirty(wm); surf.waterMat = wm; } surf.sea = sea.GetComponent<Renderer>();
        surf.rider = me.GetComponent<LuminarRig>(); surf.board = boardGo.transform; surf.backScene = "LuminarWorld";
        // the rivals for a contest heat: three surfers on their own boards, in their own colours
        string[] looks = { "peasant", "peasantF", "soldier" }; Color[] boardCols = { new Color(0.55f, 0.80f, 0.92f), new Color(0.92f, 0.62f, 0.55f), new Color(0.70f, 0.86f, 0.55f) };
        for (int i = 0; i < 3; i++)
        {
            var rb = new GameObject("Rival Board " + (i + 1)); rb.transform.SetParent(root, false);
            var rd = Prim(PrimitiveType.Capsule, "Deck", new Vector3(0, 0.03f, 0), new Vector3(0.52f, 1.05f, 0.08f), Mat("Rival Board " + (i + 1), boardCols[i]), rb.transform); rd.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var rv = Npc("Rival surfer " + (i + 1), Vector3.zero, null, 1f, looks[i]); { var col = rv.GetComponent<Collider>(); if (col != null) Object.DestroyImmediate(col); }
            rv.transform.SetParent(root, false);
            surf.rivalRigs[i] = rv.GetComponent<LuminarRig>(); surf.rivalBoards[i] = rb.transform;
        }

        // the knight himself stands up the beach, hidden while the session runs (he carries the save)
        var arrive = new GameObject(SurfArrive); arrive.transform.SetParent(root, false); arrive.transform.position = new Vector3(-20f, 2.6f, -96f);
        var standOn = GameObject.CreatePrimitive(PrimitiveType.Cube); standOn.name = "Beach (where you stand)"; standOn.transform.SetParent(root, false);
        standOn.transform.position = new Vector3(-20f, 2.1f, -96f); standOn.transform.localScale = new Vector3(8f, 0.4f, 8f); standOn.GetComponent<Renderer>().sharedMaterial = sand; standOn.layer = cWall;
        LuminarKnight knight = MakeKnight(arrive.transform.position); knight.transform.rotation = arrive.transform.rotation;
        knight.enemy = null; knight.showDebugHud = false;
        var interactor = knight.gameObject.AddComponent<LuminarInteractor>(); interactor.walls = 1 << cWall; knight.interactions = interactor;
        Wire(knight, new List<LuminarClaw>(), cWall); knight.enemy = null;
        interactor.points = new LuminarUsePoint[0];
        new GameObject("Luminar Game (save)").AddComponent<LuminarGame>();
        BuildHud(knight, interactor, null);
        var place = root.gameObject.AddComponent<LuminarPlace>(); place.placeName = "The Surf"; place.radius = 220f;
        Save(scene, SurfScene);
        Debug.Log("[Luminar] The Surf Breaks built. The sea, the sets and each break's shore are made when it plays.");
    }

    // the hero himself, 1.8 m to the top of his helm as everywhere, with his sword, staff and shield left on the beach
    static GameObject SurfHero(string name = "You (surfing)", bool suit = true)
    {
        if (Hero() == null) { var stand = Npc(name, Vector3.zero, null, 1f, "knight"); var col = stand.GetComponent<Collider>(); if (col != null) Object.DestroyImmediate(col); return stand; }
        var go = new GameObject(name);
        LuminarRig rig = BuildKnight(go.transform);
        DressBrowserHero(go.transform, rig);
        foreach (GameObject g in new[] { rig.sword, rig.staff, rig.broom, rig.axe }) if (g != null) g.SetActive(false);
        HData d = Hero(); int k = 0;
        foreach (HMesh h in d.meshes)
        {
            string n = $"Hero {k++} {h.part}";
            if (h.piv != "shield" && h.piv != "shieldMount") continue;
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) if (t.name == n) t.gameObject.SetActive(false);
        }
        if (suit) Wetsuit(go, d);
        return go;
    }

    // his wetsuit (a contest prize): Art/Knight/suit.bytes on the same bones, a submesh for each printed panel; off until he's won one
    static void Wetsuit(GameObject go, HData d)
    {
        string src = $"{KnightDir}/suit.bytes"; if (!File.Exists(src)) return;
        SkinnedMeshRenderer body = null; foreach (var q in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (q.bones != null && q.bones.Length == d.bones.Count) { body = q; break; }
        if (body == null) return;
        Mesh mesh;
        using (var br = new BinaryReader(new MemoryStream(File.ReadAllBytes(src))))
        {
            if (new string(br.ReadChars(4)) != "LUMS") return;
            int nv = (int)br.ReadUInt32(), nt = (int)br.ReadUInt32(); var cnt = new int[6]; for (int i = 0; i < 6; i++) cnt[i] = (int)br.ReadUInt32();
            Vector3 V3() => new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
            var v = new Vector3[nv]; var n = new Vector3[nv]; var bw = new BoneWeight[nv];
            for (int i = 0; i < nv; i++) v[i] = V3(); for (int i = 0; i < nv; i++) n[i] = V3();
            for (int i = 0; i < nv; i++) { bw[i].boneIndex0 = br.ReadInt32(); bw[i].boneIndex1 = br.ReadInt32(); bw[i].boneIndex2 = br.ReadInt32(); bw[i].boneIndex3 = br.ReadInt32(); }
            for (int i = 0; i < nv; i++) { bw[i].weight0 = br.ReadSingle(); bw[i].weight1 = br.ReadSingle(); bw[i].weight2 = br.ReadSingle(); bw[i].weight3 = br.ReadSingle(); }
            mesh = new Mesh { name = "Knight's Wetsuit", vertices = v, normals = n, boneWeights = bw, subMeshCount = 6 };
            for (int s = 0; s < 6; s++) { var t = new int[cnt[s] * 3]; for (int i = 0; i < t.Length; i++) t[i] = br.ReadInt32(); mesh.SetTriangles(t, s); }
        }
        var sg = new GameObject("Wetsuit"); sg.transform.SetParent(go.transform, false); sg.transform.SetParent(body.transform.parent, true);
        var bones = body.bones; var bp = new Matrix4x4[bones.Length]; for (int i = 0; i < bones.Length; i++) bp[i] = bones[i].worldToLocalMatrix * sg.transform.localToWorldMatrix;
        mesh.bindposes = bp; mesh.RecalculateBounds(); string path = $"{KnightDir}/GeneratedHero/Wetsuit.asset"; EnsureFolder($"{KnightDir}/GeneratedHero"); if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(mesh, path);
        var smr = sg.AddComponent<SkinnedMeshRenderer>(); smr.sharedMesh = mesh; smr.bones = bones; smr.rootBone = bones[0]; smr.localBounds = new Bounds(bones[0].InverseTransformPoint(go.transform.position + Vector3.up * 0.9f), Vector3.one * 4f);
        var pal = LuminarSurfPrizes.Suits[2].pal; var ms = new Material[6]; for (int i = 0; i < 6; i++) ms[i] = Mat("Wetsuit " + i, pal[i]); smr.sharedMaterials = ms; smr.enabled = false;
        // all of the armour but the helm and its plume comes off with it on
        var off = new List<Renderer>(); int k = 0;
        foreach (HMesh h in d.meshes)
        {
            string n = $"Hero {k++} {h.part}"; if (h.piv == "bone:Head") continue;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) if (r.name == n) off.Add(r);
        }
        // the Dragon Slayer's spines, seated on his back and split over three bones so they bend with him
        var spines = new List<Renderer>(); Material gold = Mat("Wetsuit Spines", new Color(0.88f, 0.66f, 0.20f)); Vector3[] pts = mesh.vertices;
        for (int i = 0; i < 9; i++)
        {
            float y = 1.40f - i * 0.062f, back = 0f, s = 0.055f - Mathf.Abs(i - 3) * 0.004f; foreach (Vector3 q in pts) if (Mathf.Abs(q.x) < 0.03f && Mathf.Abs(q.y - y) < 0.03f && q.z < back) back = q.z;
            string bone = i < 3 ? "spine_03" : i < 6 ? "spine_02" : "pelvis"; int bi = d.bones.FindIndex(q => q.name == bone); if (bi < 0) continue;
            var c = GameObject.CreatePrimitive(PrimitiveType.Cube); c.name = "Spine"; Object.DestroyImmediate(c.GetComponent<Collider>());
            c.transform.position = go.transform.TransformPoint(new Vector3(0f, y, back - 0.008f)); c.transform.rotation = go.transform.rotation * Quaternion.Euler(45f, 0f, 0f); c.transform.localScale = new Vector3(0.014f, s, s);
            c.transform.SetParent(bones[bi], true); var cr = c.GetComponent<Renderer>(); cr.sharedMaterial = gold; cr.enabled = false; spines.Add(cr);
        }
        var w = go.AddComponent<LuminarWetsuit>(); w.suit = smr; w.armour = off.ToArray(); w.spines = spines.ToArray();
    }
}
