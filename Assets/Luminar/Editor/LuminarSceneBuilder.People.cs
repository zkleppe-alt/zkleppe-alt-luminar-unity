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
        bool woman = look == "peasantF" || n.StartsWith("dame ") || n.Contains("grandmother") || n.Contains("widow") || n.Contains("wife") || WomanName(name);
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
            case "soldier":   // (a woman soldier, General Miriam: the gown's body in the watch's blue-grey, her hair up)
                if (woman || n.Contains("general miriam")) return new FolkLook { body = "female", parts = P(Gown, new[] { "Hair_Buns" }), clothes = "soldier" };
                return new FolkLook { body = "male", parts = P(Ranger, new[] { "Hair_Buzzed" }), clothes = "soldier" };
            case "kin": { Kin.TryGetValue(name ?? "", out var kin); if (kin.woman) return new FolkLook { body = "female", parts = P(Gown, new[] { kin.hair }) }; var wear = new List<string>(P(kin.ranger ? new[] { "Male_Ranger_Arms", "Male_Ranger_Arms.1", "Male_Ranger_Body", "Male_Ranger_Legs", "Male_Ranger_Feet_Boots" } : Peasant, new[] { kin.hair ?? "Hair_SimpleParted" })); if (kin.beard) wear.Add("Hair_Beard"); return new FolkLook { body = "male", parts = wear.ToArray() }; }
            case "brother": case "monk": return new FolkLook { body = "male", parts = P(Gown, new[] { "Hair_Buzzed" }), clothes = "habit" };
            case "knight":   // the browser's BODY3.hero: his own body in mail where the plates part, steel plate edged in gold on the
                             // limbs and feet, the knee and elbow cops (head, hands, chest and belly are the helm's, gauntlets' and breastplate's)
                return new FolkLook { body = "male", clothes = "mail", parts = new[] { "Skin_Hips", "Skin_UpperArms", "Skin_Forearms", "Skin_Thighs", "Skin_Calves",
                    "Plate_Thigh", "Trim_Thigh", "Plate_Shin", "Trim_Shin", "Plate_UpperArm", "Trim_UpperArm", "Plate_Forearm", "Trim_Forearm", "Plate_Foot", "Trim_Foot",
                    "Poleyn_l_dome", "Poleyn_l_ring", "Poleyn_r_dome", "Poleyn_r_ring", "Couter_l_dome", "Couter_l_ring", "Couter_r_dome", "Couter_r_ring" } };
        }
        if (woman) return new FolkLook { body = "female", parts = P(Gown, new[] { womenHair[rnd.Next(womenHair.Length)] }) };
        var men = new List<string>(P(Peasant, new[] { menHair[rnd.Next(menHair.Length)] }));
        if (rnd.NextDouble() < 0.5) men.Add("Hair_Beard");
        return new FolkLook { body = "male", parts = men.ToArray() };
    }

    // the Homestead's household, dressed as they are in the phone version (Tools/art/folk_web.py): what they wear, and its colours
    static readonly Dictionary<string, (bool woman, bool ranger, bool beard, string hair, Color skin, Color shade, Color top, Color skirt)> Kin = new Dictionary<string, (bool, bool, bool, string, Color, Color, Color, Color)> {
        ["Sir Aldric"] = (false, true, true, "Hair_SimpleParted", Hex(0xE8, 0xB4, 0x8A), Hex(0x8D, 0x87, 0x80), Hex(0xAE, 0xBB, 0xD6), Color.white), ["Lady Elara"] = (true, false, false, "Hair_Buns", Hex(0xF1, 0xC2, 0x9A), Hex(0x6B, 0x4A, 0x30), Hex(0x5C, 0x72, 0x94), Hex(0x4A, 0x3A, 0x2E)),
        ["Tobias"] = (false, false, true, "Hair_Buzzed", Hex(0xE8, 0xB4, 0x8A), Hex(0xDC, 0xDC, 0xE0), Hex(0xD6, 0xCF, 0xC2), Color.white), ["Mara"] = (true, false, false, "Hair_Long", Hex(0xF1, 0xC2, 0x9A), Hex(0x7A, 0x4A, 0x28), Hex(0xB8, 0x50, 0x3C), Hex(0x6A, 0x40, 0x30)),
        ["Tobiah"] = (false, false, false, "Hair_SimpleParted", Hex(0xF1, 0xC2, 0x9A), Hex(0x6B, 0x45, 0x26), Hex(0xA8, 0xC8, 0x90), Color.white), ["Princess Madison"] = (true, false, false, "Hair_Long", Hex(0xF4, 0xCF, 0xAE), Hex(0xD0, 0xA0, 0x50), Hex(0xF2, 0xEA, 0xD8), Hex(0x8A, 0x3A, 0x5A)),
        ["Squire Matthew"] = (false, true, false, "Hair_SimpleParted", Hex(0xF1, 0xC2, 0x9A), Hex(0x3A, 0x26, 0x18), Hex(0xD8, 0xB8, 0xA0), Color.white), ["Sir Joshua"] = (false, true, true, "Hair_Buzzed", Hex(0xC6, 0x8E, 0x62), Hex(0x24, 0x1C, 0x16), Hex(0xC0, 0xC4, 0xD0), Color.white), ["Hal the farmhand"] = (false, false, false, "Hair_SimpleParted", Hex(0xE8, 0xB4, 0x8A), Hex(0xA8, 0x6A, 0x32), Hex(0xE8, 0xC8, 0x90), Color.white) };
    // one of each, in home.json's order; LuminarHomestead wakes and moves them
    static GameObject[] Household(Transform under)
    {
        kinNow = true; var made = new List<GameObject>(); foreach (var k in Kin) { bool child = k.Key == "Mara" || k.Key == "Tobiah"; var g = Npc(k.Key, under.position, null, child ? 0.72f : 1f, child ? "child" : "kin"); g.transform.SetParent(under, true); g.SetActive(false); made.Add(g); } kinNow = false; return made.ToArray();
    }
    static bool kinNow;   // (another Mara is another Mara: these colours are for the household alone)

    static bool WomanName(string name)
    {
        string first = (name ?? "").Split(' ', ',')[0];
        foreach (string w in new[] { "Martha", "Hannah", "Bess", "Ellie", "Mercy", "Keturah", "Lois", "Dinah", "Leah", "Phoebe", "Ada", "Hester", "Ruth", "Dorcas", "Lydia", "Tamsin", "Naomi", "Abigail", "Mira", "Joan", "Nell", "Miriam", "Zillah", "Keziah", "Shua", "Deborah", "Sparks", "Mara" })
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

    static Material FolkMetal(string name, Color c, float metallic, float smooth)
    {
        Material m = Mat($"Folk {name}", c);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(m);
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
        FolkLook L = LookFor(look, name, rnd); bool art = WearPainted(look, name, rnd, out string artBody, out Mesh artMesh, out Material artMat, out float artScale);
        if (art) L = new FolkLook { body = artBody, parts = new[] { "Painted" }, scale = artScale };   // (the artist's own painting of him: LuminarSceneBuilder.Painted.cs)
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
        if (kinNow && Kin.TryGetValue(name ?? "", out var me)) { skin = me.skin; hair = me.shade; top = me.top; bottom = me.skirt; tint = me.top; }
        Material Slot(PMesh m)
        {
            switch (m.mat)
            {
                case "skin": return L.clothes == "mail" ? FolkMetal("Mail", new Color(0.30f, 0.33f, 0.37f), 0.5f, 0.35f) : FolkMat("Skin", skin);
                case "plate": return FolkMetal("Plate Steel", new Color(0.64f, 0.67f, 0.71f), 0.75f, 0.58f);
                case "plate_gold": return FolkMetal("Plate Gold", new Color(0.82f, 0.62f, 0.22f), 0.85f, 0.6f);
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
            PMesh m; if (art) m = new PMesh { name = part, kind = "skinned", mesh = artMesh }; else if (!d.meshes.TryGetValue($"{L.body}/{part}", out m)) continue;
            if (m.kind == "skinned")
            {
                var go = new GameObject(part);
                go.transform.SetParent(root.transform, false);
                var smr = go.AddComponent<SkinnedMeshRenderer>();
                smr.sharedMesh = m.mesh; smr.bones = bones; smr.rootBone = bones[0];
                smr.sharedMaterial = art ? artMat : Slot(m);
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

        if (art && CapeOf(name, out Mesh capeMesh, out Material capeMat)) { var go = new GameObject("Cape"); go.transform.SetParent(root.transform, false); var smr = go.AddComponent<SkinnedMeshRenderer>(); smr.sharedMesh = capeMesh; smr.bones = bones; smr.rootBone = bones[0]; smr.sharedMaterial = capeMat; Bounds b = capeMesh.bounds; b.Expand(0.8f); smr.localBounds = b; }

        var anim = root.AddComponent<Animation>();
        foreach (var kv in d.clips[L.body]) anim.AddClip(kv.Value, kv.Key);
        anim.clip = d.clips[L.body].TryGetValue("idleCalm", out AnimationClip idle) ? idle : null;
        anim.playAutomatically = true;
        anim.cullingType = AnimationCullingType.BasedOnRenderers;
        var folk = root.AddComponent<LuminarFolk>();
        folk.anim = anim;
        return root;
    }

    // ---------- wearing the body over a rig (villagers now; the knight next) ----------

    // Puts the new body on an actor that has a LuminarRig: hides the rig's boxes, hangs the body's arms and legs straight
    // as the rig's rest has them, moves the rig's joints onto the body's joints (so whatever the rig holds sits in the
    // body's hands), and records how each joint turns its bone. False (and nothing changed) without people.bytes.
    // fitToRig: the body's joints go to the rig's instead (the knight: his frame is the hero's, and the armour is made for it;
    // his limbs stretch or shorten to fit, as the browser's BODY3 fits its skeleton to the rig).
    static bool WearBody(GameObject actor, LuminarRig rig, string look, string name, float scale, bool fitToRig = false)
    {
        if (rig == null || People() == null) return false;
        var boxes = actor.GetComponentsInChildren<Renderer>(true);
        GameObject body = MakeFolk(look, name, actor.transform);
        if (body == null) return false;
        if (!fitToRig) foreach (Renderer r in boxes) r.enabled = false;   // (the knight's own dressing decides what of his shows)
        body.name = "Body";
        body.transform.localPosition = Vector3.zero; body.transform.localRotation = Quaternion.identity;
        body.transform.localScale = Vector3.one * scale * (look == "child" ? 0.88f : 1f);

        var B = new Dictionary<string, Transform>();
        foreach (Transform t in body.GetComponentsInChildren<Transform>(true)) if (!B.ContainsKey(t.name)) B[t.name] = t;
        Transform Bn(string n) => B.TryGetValue(n, out Transform t) ? t : null;
        Vector3 down = -actor.transform.up, side = actor.transform.right;
        void Aim(string bone, string child, Vector3 dir)
        {
            Transform b = Bn(bone), c = Bn(child);
            if (b == null || c == null) return;
            b.rotation = Quaternion.FromToRotation(c.position - b.position, dir) * b.rotation;
        }
        // the rig's rest: arms hang at the sides, a little out from the hips; legs straight down
        Aim("upperarm_l", "lowerarm_l", (down - side * 0.12f).normalized); Aim("lowerarm_l", "hand_l", (down - side * 0.04f).normalized);
        Aim("upperarm_r", "lowerarm_r", (down + side * 0.12f).normalized); Aim("lowerarm_r", "hand_r", (down + side * 0.04f).normalized);
        Aim("hand_l", "middle_01_l", down); Aim("hand_r", "middle_01_r", down);
        Aim("thigh_l", "calf_l", (down - side * 0.03f).normalized); Aim("thigh_r", "calf_r", (down + side * 0.03f).normalized);
        Aim("calf_l", "foot_l", down); Aim("calf_r", "foot_r", down);

        var pairs = new (Transform pivot, string bone)[] {
            (rig.hips, "pelvis"), (rig.spine, "spine_01"), (rig.chest, "spine_03"), (rig.neck, "neck_01"), (rig.head, "Head"),
            (rig.armL, "upperarm_l"), (rig.foreL, "lowerarm_l"), (rig.handL, "hand_l"), (rig.armR, "upperarm_r"), (rig.foreR, "lowerarm_r"), (rig.handR, "hand_r"),
            (rig.thighL, "thigh_l"), (rig.shinL, "calf_l"), (rig.footL, "foot_l"), (rig.thighR, "thigh_r"), (rig.shinR, "calf_r"), (rig.footR, "foot_r") };
        var piv = new List<Transform>(); var bon = new List<Transform>(); var off = new List<Quaternion>();
        foreach (var (pivot, bone) in pairs)
        {
            Transform b = Bn(bone);
            if (pivot == null || b == null) continue;
            if (fitToRig) b.position = pivot.position;   // the bone goes to the joint (parents first: each lands in turn)
            else pivot.position = b.position;           // the joint goes to the bone (parents come first, so each lands where its bone is)
        }
        foreach (var (pivot, bone) in pairs)
        {
            Transform b = Bn(bone);
            if (pivot == null || b == null) continue;
            piv.Add(pivot); bon.Add(b); off.Add(Quaternion.Inverse(pivot.rotation) * b.rotation);
        }
        var wear = actor.AddComponent<LuminarBody>();
        wear.rig = rig; wear.folk = body.GetComponent<LuminarFolk>();
        if (fitToRig)   // the knight: his rig moves him in everything he does, never the townsfolk's clips
        {
            Object.DestroyImmediate(wear.folk); wear.folk = null;
            Object.DestroyImmediate(body.GetComponent<Animation>());
        }
        wear.pivots = piv.ToArray(); wear.bones = bon.ToArray(); wear.offsets = off.ToArray();
        wear.pelvis = Bn("pelvis"); wear.pelvisInHips = rig.hips.InverseTransformPoint(wear.pelvis.position);
        return true;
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
            ("soldier", "Caleb the watchman"), ("brother", "Brother Silas"), ("peasantF", "Bess the innkeeper"), ("peasant", "The innkeeper"), ("peasant", "Joel the carpenter"), ("peasant", "Jethro the trader"), ("soldier", "General Aiden"), ("soldier", "General Miriam"), ("soldier", "General Caleb"), ("soldier", "General Deborah"), ("soldier", "General Josiah"), ("soldier", "General Lydia"), ("soldier", "General Gideon"), ("soldier", "General Ruth"), ("soldier", "General Samuel"), ("soldier", "General Michael") };
        for (int i = 0; i < kinds.Length; i++)
        {
            var spot = new GameObject($"Spot {i}").transform;
            spot.SetParent(row, false);
            spot.localPosition = new Vector3(-(kinds.Length - 1) * 1.1f + i * 2.2f, 0, 0);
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

        // the village way: rig villagers wearing the body, holding the rig's poses (bench, ground, lying, working)
        var poses = new (LuminarRig.Pose pose, string look, string name)[] {
            (LuminarRig.Pose.Sit, "elder", "Old Jethro"), (LuminarRig.Pose.Sit, "peasantF", "Keturah"), (LuminarRig.Pose.SitGround, "child", "Mercy"),
            (LuminarRig.Pose.Lie, "peasant", "A sleeper"), (LuminarRig.Pose.Work, "peasant", "Gideon the sawyer"), (LuminarRig.Pose.Stand, "brother", "Brother Hollis") };
        for (int i = 0; i < poses.Length; i++)
        {
            Vector3 at = new Vector3(-8f + i * 3.2f, 0, -4.5f);
            GameObject npc = Npc(poses[i].name, at, null, poses[i].look == "child" ? 0.72f : 1f, poses[i].look);
            npc.transform.rotation = Quaternion.Euler(0, 180, 0);
            npc.GetComponent<LuminarRig>().pose = poses[i].pose;
            if (poses[i].pose == LuminarRig.Pose.Sit)
            {
                Flat("Bench Seat", at + new Vector3(0, 0.42f, 0.05f), new Vector3(1.0f, 0.08f, 0.4f), Matte("Village Plank", new Color(0.55f, 0.42f, 0.28f)));
                Flat("Bench Legs", at + new Vector3(0, 0.2f, 0.05f), new Vector3(0.8f, 0.4f, 0.3f), Matte("Village Timber", new Color(0.42f, 0.30f, 0.20f)));
            }
        }

        Camera cam = Camera.main;
        if (cam != null) { cam.transform.position = new Vector3(0, 2.4f, -13f); cam.transform.rotation = Quaternion.Euler(8, 0, 0); cam.fieldOfView = 55; }
        Save(scene, "PeopleLookTest");
    }
}
