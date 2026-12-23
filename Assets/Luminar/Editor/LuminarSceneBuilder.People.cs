using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// The people (Dec 2026: "what will bring us to ultimately higher quality art and people?"): the browser game's newest
// bodies, BODY3, brought over. Quaternius's Universal Base Characters (CC0) skinned to their real 65-bone skeleton,
// dressed in Quaternius's peasant and ranger outfits (the men) or in clothes made from the body itself (the women: the
// browser's "shells", and a skirt), moving with the Universal Animation Library's clips as the browser baked them.
// Tools/art/people.py writes Art/People/people.bytes from the browser repo; this side turns it into meshes and clips
// (Art/People/Generated, made once and again whenever people.bytes changes) and puts people together.
//   MakeFolk(look, name, parent)  a dressed person with a LuminarFolk on it (idle, walk, run, talk, nods)
//   Menu 9                        the look test: every kind of villager, a parade, every clip in turn
public static partial class LuminarSceneBuilder
{
    const string PeopleDir = Root + "/Art/People";
    const string PeopleGen = PeopleDir + "/Generated";

    class PBone { public string name; public int parent; public Vector3 t; public Quaternion r; public Vector3 s; }
    class PMesh { public string name, body, kind, mat, attach; public bool twoSided; public Mesh mesh; }
    class PClip { public string name; public float length; public bool loop; public float[] times; public List<(string bone, float[] q, float[] p)> bones = new List<(string, float[], float[])>(); }
    class PeopleData
    {
        public Dictionary<string, List<PBone>> skel = new Dictionary<string, List<PBone>>();
        public Dictionary<string, PMesh> meshes = new Dictionary<string, PMesh>();
        public Dictionary<string, Dictionary<string, AnimationClip>> clips = new Dictionary<string, Dictionary<string, AnimationClip>>();
    }
    static PeopleData people;

    // ---------- reading people.bytes, making the assets ----------

    static PeopleData People()
    {
        if (people != null && people.meshes.Count > 0 && people.meshes.Values is var vs && AllLive(vs)) return people;
        string src = $"{PeopleDir}/people.bytes";
        if (!File.Exists(src)) { Debug.LogWarning("Luminar: Art/People/people.bytes is missing (run Tools/art/people.py)."); return null; }
        byte[] bytes = File.ReadAllBytes(src);
        string stamp = $"{bytes.Length}:{File.GetLastWriteTimeUtc(src).Ticks}";
        string stampPath = $"{PeopleGen}/stamp.txt";
        bool fresh = !(File.Exists(stampPath) && File.ReadAllText(stampPath) == stamp);
        EnsureFolder(PeopleGen); EnsureFolder($"{PeopleGen}/Meshes"); EnsureFolder($"{PeopleGen}/Clips");

        var d = new PeopleData();
        using (var br = new BinaryReader(new MemoryStream(bytes)))
        {
            string S() { int n = br.ReadUInt16(); return System.Text.Encoding.UTF8.GetString(br.ReadBytes(n)); }
            float[] F() { int n = (int)br.ReadUInt32(); var a = new float[n]; for (int i = 0; i < n; i++) a[i] = br.ReadSingle(); return a; }
            int[] I() { int n = (int)br.ReadUInt32(); var a = new int[n]; for (int i = 0; i < n; i++) a[i] = br.ReadInt32(); return a; }
            if (new string(br.ReadChars(4)) != "LUMP") { Debug.LogError("Luminar: people.bytes is not a people file."); return null; }
            br.ReadUInt32();
            int nSkel = (int)br.ReadUInt32();
            for (int k = 0; k < nSkel; k++)
            {
                string body = S(); int nb = (int)br.ReadUInt32(); var list = new List<PBone>();
                for (int i = 0; i < nb; i++)
                {
                    var b = new PBone { name = S(), parent = br.ReadInt32() };
                    float[] v = new float[10]; for (int j = 0; j < 10; j++) v[j] = br.ReadSingle();
                    b.t = new Vector3(v[0], v[1], v[2]); b.r = new Quaternion(v[3], v[4], v[5], v[6]); b.s = new Vector3(v[7], v[8], v[9]);
                    list.Add(b);
                }
                d.skel[body] = list;
            }
            int nMesh = (int)br.ReadUInt32();
            for (int k = 0; k < nMesh; k++)
            {
                var m = new PMesh { name = S(), body = S(), kind = S(), mat = S(), attach = S() };
                m.twoSided = br.ReadByte() != 0;
                float[] v = F(), n = F(), uv = F(); int[] tri = I(); int[] jo = I(); float[] w = F(); float[] bp = F();
                string path = $"{PeopleGen}/Meshes/{m.name.Replace('/', '_')}.asset";
                Mesh mesh = fresh ? null : AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (mesh == null)
                {
                    mesh = new Mesh { name = m.name.Replace('/', ' ') };
                    int nv = v.Length / 3;
                    if (nv > 65000) mesh.indexFormat = IndexFormat.UInt32;
                    var V = new Vector3[nv]; var N = new Vector3[nv]; var UV = new Vector2[nv];
                    for (int i = 0; i < nv; i++)
                    {
                        V[i] = new Vector3(v[i * 3], v[i * 3 + 1], v[i * 3 + 2]);
                        N[i] = new Vector3(n[i * 3], n[i * 3 + 1], n[i * 3 + 2]);
                        UV[i] = new Vector2(uv[i * 2], uv[i * 2 + 1]);
                    }
                    mesh.vertices = V; mesh.normals = N; mesh.uv = UV; mesh.triangles = tri;
                    if (m.kind == "skinned")
                    {
                        var BW = new BoneWeight[nv];
                        for (int i = 0; i < nv; i++)
                            BW[i] = new BoneWeight
                            {
                                boneIndex0 = jo[i * 4], boneIndex1 = jo[i * 4 + 1], boneIndex2 = jo[i * 4 + 2], boneIndex3 = jo[i * 4 + 3],
                                weight0 = w[i * 4], weight1 = w[i * 4 + 1], weight2 = w[i * 4 + 2], weight3 = w[i * 4 + 3]
                            };
                        mesh.boneWeights = BW;
                        int nb = bp.Length / 16; var B = new Matrix4x4[nb];
                        for (int i = 0; i < nb; i++)
                        {
                            int o = i * 16;
                            B[i] = new Matrix4x4(new Vector4(bp[o], bp[o + 1], bp[o + 2], bp[o + 3]), new Vector4(bp[o + 4], bp[o + 5], bp[o + 6], bp[o + 7]),
                                                 new Vector4(bp[o + 8], bp[o + 9], bp[o + 10], bp[o + 11]), new Vector4(bp[o + 12], bp[o + 13], bp[o + 14], bp[o + 15]));
                        }
                        mesh.bindposes = B;
                    }
                    mesh.RecalculateBounds();
                    mesh.RecalculateTangents();
                    if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
                    AssetDatabase.CreateAsset(mesh, path);
                }
                m.mesh = mesh;
                d.meshes[m.name] = m;
            }
            int nClip = (int)br.ReadUInt32();
            var raw = new List<PClip>();
            for (int k = 0; k < nClip; k++)
            {
                var c = new PClip { name = S(), length = br.ReadSingle(), loop = br.ReadByte() != 0, times = F() };
                int nb = (int)br.ReadUInt32();
                for (int i = 0; i < nb; i++) { string bn = S(); float[] q = F(), p = F(); c.bones.Add((bn, q, p)); }
                raw.Add(c);
            }
            foreach (string body in d.skel.Keys) d.clips[body] = MakeClips(d, body, raw, fresh);
        }
        File.WriteAllText(stampPath, stamp);
        AssetDatabase.SaveAssets();
        people = d;
        return d;
    }

    static bool AllLive(IEnumerable<PMesh> ms) { foreach (var m in ms) if (m.mesh == null) return false; return true; }

    static string BonePath(List<PBone> sk, int i)
    {
        string p = sk[i].name;
        for (int j = sk[i].parent; j >= 0; j = sk[j].parent) p = sk[j].name + "/" + p;
        return p;
    }

    static Dictionary<string, AnimationClip> MakeClips(PeopleData d, string body, List<PClip> raw, bool fresh)
    {
        var sk = d.skel[body]; var index = new Dictionary<string, int>();
        for (int i = 0; i < sk.Count; i++) index[sk[i].name] = i;
        // the clips were baked on the man: a woman's hips ride lower by her own proportion
        float hipScale = d.skel.ContainsKey("male") ? sk[index["pelvis"]].t.magnitude / Mathf.Max(0.01f, d.skel["male"][index["pelvis"]].t.magnitude) : 1f;
        var outp = new Dictionary<string, AnimationClip>();
        foreach (PClip c in raw)
        {
            string path = $"{PeopleGen}/Clips/{body}_{c.name}.anim";
            AnimationClip clip = fresh ? null : AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip { name = c.name, legacy = true, frameRate = 30f, wrapMode = c.loop ? WrapMode.Loop : WrapMode.Once };
                foreach (var (bone, q, p) in c.bones)
                {
                    if (!index.TryGetValue(bone, out int bi)) continue;
                    string bp = BonePath(sk, bi);
                    int n = c.times.Length;
                    for (int axis = 0; axis < 4; axis++)
                    {
                        var keys = new Keyframe[n];
                        for (int f = 0; f < n; f++) keys[f] = new Keyframe(c.times[f], q[f * 4 + axis]);
                        clip.SetCurve(bp, typeof(Transform), "localRotation." + "xyzw"[axis], new AnimationCurve(keys));
                    }
                    if (p != null && p.Length == n * 3)
                        for (int axis = 0; axis < 3; axis++)
                        {
                            var keys = new Keyframe[n];
                            for (int f = 0; f < n; f++) keys[f] = new Keyframe(c.times[f], p[f * 3 + axis] * hipScale);
                            clip.SetCurve(bp, typeof(Transform), "localPosition." + "xyz"[axis], new AnimationCurve(keys));
                        }
                }
                clip.EnsureQuaternionContinuity();
                if (AssetDatabase.LoadAssetAtPath<AnimationClip>(path) != null) AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(clip, path);
            }
            outp[c.name] = clip;
        }
        return outp;
    }

    // ---------- the looks ----------

    // What each kind of villager wears. Parts are mesh names (Tools/art/people.py); colours by material slot.
    class FolkLook { public string body; public string[] parts; public float scale = 1f, head = 1f; public string hairShade = "", clothes = ""; }
    static readonly string[] FaceParts = { "Skin_Head", "Eyes", "Eyebrows" };
    static readonly string[] Peasant = { "Male_Peasant_Arms", "Male_Peasant_Arms.1", "Male_Peasant_Body", "Male_Peasant_Legs", "Male_Peasant_Feet" };
    static readonly string[] Ranger = { "Male_Ranger_Arms", "Male_Ranger_Arms.1", "Male_Ranger_Body", "Male_Ranger_Legs", "Male_Ranger_Feet_Boots", "Male_Ranger_Acc_Pauldron" };
    static readonly string[] Gown = { "Skin_Hands", "Shell_LongTop", "Skirt", "Shell_Legs", "Shell_Boots" };

    static FolkLook LookFor(string look, string name, System.Random rnd)
    {
        string n = (name ?? "").ToLowerInvariant();
        bool woman = look == "peasantF" || n.Contains("grandmother") || n.Contains("widow") || n.Contains("wife") || WomanName(name);
        string[] P(params string[][] sets) { var l = new List<string>(FaceParts); foreach (var s in sets) l.AddRange(s); return l.ToArray(); }
        string[] menHair = { "Hair_SimpleParted", "Hair_Buzzed", "Hair_SimpleParted" }, womenHair = { "Hair_Long", "Hair_Buns" };   // (the short buzz reads as bald from any distance: not for the village women)
        switch (look)
        {
            case "child":
                return woman ? new FolkLook { body = "female", parts = P(Gown, new[] { womenHair[rnd.Next(2)] }), scale = 0.62f, head = 1.18f, clothes = "child" }
                             : new FolkLook { body = "male", parts = P(Peasant, new[] { menHair[rnd.Next(3)] }), scale = 0.6f, head = 1.2f, clothes = "child" };
            case "elder":
                return woman ? new FolkLook { body = "female", parts = P(Gown, new[] { "Hair_Buns" }), hairShade = "grey", clothes = "elder" }
                             : new FolkLook { body = "male", parts = P(Peasant, new[] { "Hair_Buzzed", "Hair_Beard" }), hairShade = "grey", clothes = "elder" };
            case "soldier": return new FolkLook { body = "male", parts = P(Ranger, new[] { "Hair_Buzzed" }), clothes = "soldier" };
            case "brother": case "monk": return new FolkLook { body = "male", parts = P(Gown, new[] { "Hair_Buzzed" }), clothes = "habit" };
        }
        if (woman) return new FolkLook { body = "female", parts = P(Gown, new[] { womenHair[rnd.Next(womenHair.Length)] }) };
        var men = new List<string>(P(Peasant, new[] { menHair[rnd.Next(menHair.Length)] }));
        if (rnd.NextDouble() < 0.5) men.Add("Hair_Beard");
        return new FolkLook { body = "male", parts = men.ToArray() };
    }

    static bool WomanName(string name)
    {
        string first = (name ?? "").Split(' ', ',')[0];
        foreach (string w in new[] { "Martha", "Hannah", "Bess", "Ellie", "Mercy", "Keturah", "Lois", "Dinah", "Leah", "Phoebe", "Ada", "Hester", "Ruth", "Dorcas", "Lydia", "Tamsin", "Naomi", "Abigail", "Mira", "Joan", "Nell" })
            if (first == w) return true;
        return false;
    }

    static readonly Color[] SkinTones = { Hex(0xF1, 0xC2, 0x9A), Hex(0xE0, 0xAC, 0x82), Hex(0xC6, 0x8E, 0x62), Hex(0x9C, 0x6A, 0x44), Hex(0x6E, 0x46, 0x2C), Hex(0xF4, 0xCF, 0xAE) };
    static readonly Color[] HairTones = { Hex(0x3A, 0x26, 0x18), Hex(0x6B, 0x45, 0x26), Hex(0x24, 0x1C, 0x16), Hex(0xA8, 0x6A, 0x32), Hex(0xC9, 0xA4, 0x62), Hex(0x8A, 0x3A, 0x1E) };
    static readonly Color[] TopTones = { Hex(0xD8, 0xCC, 0xB0), Hex(0x8E, 0x5A, 0x3C), Hex(0x6E, 0x7E, 0x52), Hex(0x5C, 0x72, 0x94), Hex(0xA8, 0x4A, 0x3A), Hex(0xC4, 0xA8, 0x6A) };
    static readonly Color[] SkirtTones = { Hex(0x4A, 0x3A, 0x2E), Hex(0x3E, 0x52, 0x7A), Hex(0x6A, 0x4A, 0x6E), Hex(0x5A, 0x62, 0x3A), Hex(0x7A, 0x34, 0x2C), Hex(0x3A, 0x3A, 0x42) };

    static Material FolkMat(string slot, Color c, bool twoSided = false)
    {
        string key = $"Folk {slot} {ColorUtility.ToHtmlStringRGB(c)}{(twoSided ? " 2s" : "")}";
        Material m = Matte(key, c);
        if (twoSided && m.HasProperty("_Cull")) { m.SetFloat("_Cull", 0f); m.doubleSidedGI = true; EditorUtility.SetDirty(m); }
        return m;
    }

    static Material FolkTextured(string name, string texture, Color tint)
    {
        string key = $"Folk {name} {ColorUtility.ToHtmlStringRGB(tint)}";
        Material m = Matte(key, tint);
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{PeopleDir}/{texture}");
        if (tex != null)
        {
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            m.mainTexture = tex;
            EditorUtility.SetDirty(m);
        }
        return m;
    }

    // ---------- putting a person together ----------

    // A dressed person: the skeleton, the skinned body parts and clothes, hair on the head, the clips, and a LuminarFolk.
    // Its root stands on the ground at the parent's origin, facing the parent's forward. Null if people.bytes is missing.
    static GameObject MakeFolk(string look, string name, Transform parent, int seed = -1)
    {
        PeopleData d = People();
        if (d == null) return null;
        var rnd = new System.Random(seed >= 0 ? seed : (name ?? look ?? "").GetHashCode() & 0x7fffffff);
        FolkLook L = LookFor(look, name, rnd);
        var sk = d.skel[L.body];

        var root = new GameObject(string.IsNullOrEmpty(name) ? $"Folk ({look})" : name);
        root.transform.SetParent(parent, false);
        root.transform.localScale = Vector3.one * L.scale;
        var bones = new Transform[sk.Count];
        for (int i = 0; i < sk.Count; i++)
        {
            var t = new GameObject(sk[i].name).transform;
            t.SetParent(sk[i].parent >= 0 ? bones[sk[i].parent] : root.transform, false);
            t.localPosition = sk[i].t; t.localRotation = sk[i].r; t.localScale = sk[i].s;
            bones[i] = t;
        }
        Transform Bone(string bn) { for (int i = 0; i < sk.Count; i++) if (sk[i].name == bn) return bones[i]; return null; }
        if (L.head != 1f) { Transform h = Bone("Head"); if (h != null) h.localScale *= L.head; }

        // colours: skin, hair, clothes (by the kind of villager, varied by the seed)
        Color skin = SkinTones[rnd.Next(SkinTones.Length)];
        Color hair = L.hairShade == "grey" ? Color.Lerp(new Color(0.78f, 0.78f, 0.80f), new Color(0.95f, 0.95f, 0.96f), (float)rnd.NextDouble()) : HairTones[rnd.Next(HairTones.Length)];
        Color top = TopTones[rnd.Next(TopTones.Length)], bottom = SkirtTones[rnd.Next(SkirtTones.Length)];
        Color tint = Color.Lerp(Color.white, TopTones[rnd.Next(TopTones.Length)], 0.35f);   // a peasant outfit's dye
        if (L.clothes == "habit") { top = bottom = Hex(0x5C, 0x40, 0x2A); }
        if (L.clothes == "elder") { top = Color.Lerp(top, new Color(0.35f, 0.32f, 0.36f), 0.5f); bottom = Color.Lerp(bottom, new Color(0.2f, 0.2f, 0.22f), 0.5f); tint = new Color(0.82f, 0.80f, 0.78f); }
        if (L.clothes == "soldier") tint = Hex(0xB0, 0xBC, 0xD8);   // the watch's blue-grey, over the ranger's green
        Material Slot(PMesh m)
        {
            switch (m.mat)
            {
                case "skin": return FolkMat("Skin", skin);
                case "eyes": return FolkTextured("Eyes", "T_Eye_Brown.png", Color.white);
                case "brow": case "hair": case "beard": return FolkMat("Hair", hair);
                case "outfit_peasant": return FolkTextured("Peasant", "T_Peasant_BaseColor.jpg", tint);
                case "outfit_ranger": return FolkTextured("Ranger", "T_Ranger_BaseColor.jpg", tint);
                case "top": return FolkMat("Cloth", top);
                case "bottom": return FolkMat("Cloth", bottom, m.twoSided);
                case "boot": return FolkMat("Leather", Hex(0x3A, 0x2A, 0x20));
            }
            return FolkMat("Cloth", top);
        }

        foreach (string part in L.parts)
        {
            if (!d.meshes.TryGetValue($"{L.body}/{part}", out PMesh m)) continue;
            if (m.kind == "skinned")
            {
                var go = new GameObject(part);
                go.transform.SetParent(root.transform, false);
                var smr = go.AddComponent<SkinnedMeshRenderer>();
                smr.sharedMesh = m.mesh; smr.bones = bones; smr.rootBone = bones[0];
                smr.sharedMaterial = Slot(m);
                Bounds b = m.mesh.bounds; b.Expand(0.8f); smr.localBounds = b;   // room for a swing or a roll
            }
            else
            {
                Transform at = Bone(m.attach) ?? bones[0];
                var go = new GameObject(part);
                go.transform.SetParent(at, false);
                go.AddComponent<MeshFilter>().sharedMesh = m.mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = Slot(m);
            }
        }

        var anim = root.AddComponent<Animation>();
        foreach (var kv in d.clips[L.body]) anim.AddClip(kv.Value, kv.Key);
        anim.clip = d.clips[L.body].TryGetValue("idleCalm", out AnimationClip idle) ? idle : null;
        anim.playAutomatically = true;
        anim.cullingType = AnimationCullingType.BasedOnRenderers;
        var folk = root.AddComponent<LuminarFolk>();
        folk.anim = anim;
        return root;
    }

    // ---------- menu 9: the look test ----------

    [MenuItem("Luminar/9. Build People Look Test (the new villagers)", priority = 9)]
    public static void BuildPeopleTest()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (People() == null) { EditorUtility.DisplayDialog("Luminar", "Art/People/people.bytes is missing. Run Tools/art/people.py first.", "OK"); return; }
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        AfternoonLight();
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground"; ground.transform.localScale = new Vector3(6, 1, 6);
        ground.GetComponent<Renderer>().sharedMaterial = Matte("Look Grass", Grass);
        Flat("Lane", new Vector3(0, 0.01f, 3f), new Vector3(30f, 0.02f, 3f), Matte("Look Dirt", Dirt));

        var row = new GameObject("Villagers").transform;
        var kinds = new (string look, string name)[] {
            ("peasant", "A villager"), ("peasantF", "A villager"), ("peasant", "Uncle Barnabas"), ("peasantF", "Martha"),
            ("elder", "Old Jethro"), ("elder", "Grandmother Lois"), ("child", "Pip"), ("child", "Ellie"),
            ("soldier", "Caleb the watchman"), ("brother", "Brother Silas"), ("peasantF", "Hester the beekeeper"), ("peasant", "Amos the Shepherd") };
        for (int i = 0; i < kinds.Length; i++)
        {
            var spot = new GameObject($"Spot {i}").transform;
            spot.SetParent(row, false);
            spot.localPosition = new Vector3(-13.2f + i * 2.4f, 0, 0);
            spot.localRotation = Quaternion.Euler(0, 180, 0);   // facing the camera
            MakeFolk(kinds[i].look, kinds[i].name, spot, i * 7 + 3);
        }
        // a parade round the lane, to see the walk
        for (int i = 0; i < 3; i++)
        {
            var c = new GameObject($"Walker {i}").transform; c.position = new Vector3(-6f + i * 6f, 0, 6.5f);
            GameObject w = MakeFolk(i == 1 ? "peasantF" : "peasant", "A walker", c, 40 + i);
            if (w != null) { var f = w.GetComponent<LuminarFolk>(); f.circleRadius = 2.2f; f.circleSpeed = 1.2f + 0.2f * i; }
        }
        // every clip in turn, its name over its head
        var show = new GameObject("Every Clip").transform; show.position = new Vector3(17f, 0, -1f); show.rotation = Quaternion.Euler(0, 180, 0);
        GameObject all = MakeFolk("peasant", "Every clip", show, 5);
        if (all != null)
        {
            var f = all.GetComponent<LuminarFolk>(); f.cycleAll = true;
            var names = new List<string>(); foreach (var kv in People().clips["male"]) names.Add(kv.Key);
            f.cycleClips = names.ToArray();
        }

        Camera cam = Camera.main;
        if (cam != null) { cam.transform.position = new Vector3(0, 2.4f, -13f); cam.transform.rotation = Quaternion.Euler(8, 0, 0); cam.fieldOfView = 55; }
        Save(scene, "PeopleLookTest");
    }
}
