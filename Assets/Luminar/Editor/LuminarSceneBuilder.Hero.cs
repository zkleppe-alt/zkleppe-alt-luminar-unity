using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// The knight as the browser game makes him now (Zak, Dec 2026: "look back at how we built the knight last — how his helmet
// and armor sat; that took a lot of time to get right and it affected all the other armors"). Tools/art/capture runs the
// browser game and captures him at rest; Tools/art/knight_browser.py makes Art/Knight/hero.bytes. Here:
//   his rig's joints go where the browser's are (hips 0.80, shoulders 1.23, the helm's heart 1.44, scaled to 1.8 m);
//   his body's skeleton is posed exactly as the browser had it at rest, and every skinned piece (the body itself in mail,
//   the arm and leg plate, the skinned surcoat, cowl and skirts) is bound to it there; every rigid piece (the helm and
//   plume, pauldrons, gauntlets, sabatons, belt, cape, the crest shield) hangs from the joint it hung from;
//   LuminarBody turns the skeleton's bones with the rig's joints, so every move works as before.
// Falls back to the sculpt (Art/Knight/knight.bytes, DressHero) when hero.bytes is missing.
public static partial class LuminarSceneBuilder
{
    class HMesh { public string kind, piv, part, mtype, map; public uint col; public bool two; public Mesh mesh; public bool vc; }
    class HData { public float S; public Dictionary<string, Vector3> piv = new Dictionary<string, Vector3>(); public List<(string name, string parent, Vector3 p, Quaternion q)> bones = new List<(string, string, Vector3, Quaternion)>(); public List<HMesh> meshes = new List<HMesh>(); }
    static HData hero;

    static HData Hero()
    {
        if (hero != null && hero.meshes.Count > 0 && hero.meshes[0].mesh != null) return hero;
        string src = $"{KnightDir}/hero.bytes";
        if (!File.Exists(src)) return null;
        byte[] bytes = File.ReadAllBytes(src);
        string stamp = $"{bytes.Length}:{File.GetLastWriteTimeUtc(src).Ticks}";
        string gen = $"{KnightDir}/GeneratedHero", stampPath = $"{gen}/stamp.txt";
        bool fresh = !(File.Exists(stampPath) && File.ReadAllText(stampPath) == stamp);
        EnsureFolder(gen);
        var d = new HData();
        using (var br = new BinaryReader(new MemoryStream(bytes)))
        {
            string Str() { int n = br.ReadUInt16(); return System.Text.Encoding.UTF8.GetString(br.ReadBytes(n)); }
            float[] F() { int n = (int)br.ReadUInt32(); var a = new float[n]; for (int i = 0; i < n; i++) a[i] = br.ReadSingle(); return a; }
            int[] I() { int n = (int)br.ReadUInt32(); var a = new int[n]; for (int i = 0; i < n; i++) a[i] = br.ReadInt32(); return a; }
            Vector3 V3() => new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
            if (new string(br.ReadChars(4)) != "LUMH") { Debug.LogError("Luminar: hero.bytes is not a knight file."); return null; }
            br.ReadUInt32(); d.S = br.ReadSingle();
            int np = (int)br.ReadUInt32();
            for (int k = 0; k < np; k++) { string n = Str(); d.piv[n] = V3(); }
            int nb = (int)br.ReadUInt32();
            for (int k = 0; k < nb; k++)
            {
                string n = Str(), par = Str(); Vector3 p = V3();
                var q = new Quaternion(br.ReadSingle(), br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                d.bones.Add((n, par, p, q));
            }
            int nm = (int)br.ReadUInt32();
            for (int k = 0; k < nm; k++)
            {
                var h = new HMesh { kind = Str(), piv = Str(), part = Str(), mtype = Str(), map = Str() };
                h.col = br.ReadUInt32(); h.two = br.ReadByte() != 0;
                float[] v = F(), n = F(); int[] t = I(); float[] uv = F(), c3 = F(); int[] bi = I(); float[] bw = F();
                h.vc = c3.Length > 0;
                string path = $"{gen}/{k:000}_{h.kind}_{h.part}.asset";
                Mesh mesh = fresh ? null : AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (mesh == null)
                {
                    int nv = v.Length / 3;
                    var Vv = new Vector3[nv]; var Nn = new Vector3[nv];
                    for (int i = 0; i < nv; i++) { Vv[i] = new Vector3(v[i * 3], v[i * 3 + 1], v[i * 3 + 2]); Nn[i] = new Vector3(n[i * 3], n[i * 3 + 1], n[i * 3 + 2]); }
                    mesh = new Mesh { name = $"Hero {k} {h.kind} {h.part}" };
                    if (nv > 65000) mesh.indexFormat = IndexFormat.UInt32;
                    mesh.vertices = Vv; mesh.normals = Nn; mesh.triangles = t;
                    if (uv.Length == nv * 2) { var U = new Vector2[nv]; for (int i = 0; i < nv; i++) U[i] = new Vector2(uv[i * 2], uv[i * 2 + 1]); mesh.uv = U; }
                    if (h.vc) { var C = new Color[nv]; for (int i = 0; i < nv; i++) C[i] = new Color(c3[i * 3], c3[i * 3 + 1], c3[i * 3 + 2], 1f); mesh.colors = C; }
                    if (h.kind == "skin" && bi.Length == nv * 4)
                    {
                        var BW = new BoneWeight[nv];
                        for (int i = 0; i < nv; i++)
                            BW[i] = new BoneWeight { boneIndex0 = bi[i * 4], boneIndex1 = bi[i * 4 + 1], boneIndex2 = bi[i * 4 + 2], boneIndex3 = bi[i * 4 + 3],
                                                     weight0 = bw[i * 4], weight1 = bw[i * 4 + 1], weight2 = bw[i * 4 + 2], weight3 = bw[i * 4 + 3] };
                        mesh.boneWeights = BW;   // (bind poses are set when the knight is built: his skeleton at rest, in his own space)
                    }
                    mesh.RecalculateBounds();
                    if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
                    AssetDatabase.CreateAsset(mesh, path);
                }
                h.mesh = mesh;
                d.meshes.Add(h);
            }
        }
        File.WriteAllText(stampPath, stamp);
        AssetDatabase.SaveAssets();
        hero = d;
        return d;
    }

    // the browser's colours, on URP Lit (or the baked shader where the browser painted the vertices)
    static Material HeroMat(HMesh h)
    {
        Color c = new Color(((h.col >> 16) & 255) / 255f, ((h.col >> 8) & 255) / 255f, (h.col & 255) / 255f);
        string p = h.part;
        bool metal = p == "helm" || p == "helm2" || p == "steel" || p == "paul" || p == "gold" || p == "gold2" || p == "cross" || p == "plate" || p == "trim";
        bool gold = p.StartsWith("gold") || p == "cross" || p == "trim" || (c.r > 0.7f && c.g > 0.5f && c.b < 0.4f);
        string key = $"Hero {(string.IsNullOrEmpty(p) ? h.mtype : p)} {ColorUtility.ToHtmlStringRGB(c)}{(h.two ? " 2s" : "")}{(h.vc ? " vc" : "")}{(string.IsNullOrEmpty(h.map) ? "" : " " + h.map)}";
        EnsureFolder($"{Root}/Materials/Hero");
        string path = $"{Root}/Materials/Hero/{key}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        Shader sh = h.vc ? (Shader.Find("Luminar/Baked Lit") ?? Shader.Find("Universal Render Pipeline/Lit")) : Shader.Find("Universal Render Pipeline/Lit");
        m = new Material(sh);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        m.color = c;
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal ? (gold ? 0.85f : 0.7f) : 0f);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", metal ? 0.55f : p == "leather" ? 0.3f : 0.12f);
        if (m.HasProperty("_Gloss")) m.SetFloat("_Gloss", 0.35f);
        if (m.HasProperty("_Spec")) m.SetFloat("_Spec", 0.12f);
        if (h.two && m.HasProperty("_Cull")) { m.SetFloat("_Cull", 0f); m.doubleSidedGI = true; }
        if (!string.IsNullOrEmpty(h.map))
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{KnightDir}/hero_{h.map}.png");
            if (tex != null) { if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex); m.mainTexture = tex; }
        }
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // Dresses the box knight as the browser's knight. False (nothing changed) without hero.bytes.
    static bool DressBrowserHero(Transform root, LuminarRig rig)
    {
        HData d = Hero();
        if (d == null || rig == null) return false;
        float S = d.S;
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))   // the boxes go; what he carries stays
        {
            Transform t = r.transform;
            bool carried = (rig.sword != null && t.IsChildOf(rig.sword.transform)) || (rig.staff != null && t.IsChildOf(rig.staff.transform)) ||
                           (rig.broom != null && t.IsChildOf(rig.broom.transform)) || (rig.axe != null && t.IsChildOf(rig.axe.transform));
            if (!carried) r.enabled = false;
        }
        Vector3 W(string n) => root.TransformPoint(d.piv.TryGetValue(n, out Vector3 p) ? p : Vector3.zero);
        Vector3 up = root.up;
        // the rig's joints where the browser's are (parents first)
        rig.hips.position = W("hips");
        rig.spine.position = W("hips") + up * 0.10f * S;
        rig.chest.position = W("hips") + up * 0.28f * S;
        rig.neck.position = W("head") - up * 0.06f * S;
        rig.head.position = W("head");
        // the arms' joints where his arms really are (the browser's lay 11 cm lower, so what he held was never quite in his hand)
        Vector3 At(string bone, string piv) { foreach (var q in d.bones) if (q.name == bone) return root.TransformPoint(q.p); return W(piv); }
        rig.armL.position = At("upperarm_l", "shL"); rig.foreL.position = At("lowerarm_l", "elL"); rig.handL.position = At("hand_l", "handL");
        rig.armR.position = At("upperarm_r", "shR"); rig.foreR.position = At("lowerarm_r", "elR"); rig.handR.position = At("hand_r", "handR");
        rig.thighL.position = W("hipL"); rig.shinL.position = W("kneeL"); rig.footL.position = W("kneeL") - up * 0.37f * S;
        rig.thighR.position = W("hipR"); rig.shinR.position = W("kneeR"); rig.footR.position = W("kneeR") - up * 0.37f * S;
        if (rig.cape != null) rig.cape.position = W("cape");
        if (rig.cape2 != null) rig.cape2.position = W("cape") - up * 0.45f * S;
        rig.stride = 1.6f * S * 0.85f;
        Transform skF = Bone("Surcoat Front", rig.hips, Vector3.zero), skB = Bone("Surcoat Back", rig.hips, Vector3.zero);
        skF.position = W("skirtF"); skB.position = W("skirtB");
        var coat = root.gameObject.AddComponent<LuminarSurcoat>();
        coat.thighL = rig.thighL; coat.thighR = rig.thighR; coat.front = skF; coat.back = skB;

        // his skeleton, posed exactly as the browser had it at rest
        var body = new GameObject("Body").transform;
        body.SetParent(root, false);
        var bones = new Transform[d.bones.Count]; var byName = new Dictionary<string, Transform>();
        for (int i = 0; i < d.bones.Count; i++) { bones[i] = new GameObject(d.bones[i].name).transform; byName[d.bones[i].name] = bones[i]; }
        for (int i = 0; i < d.bones.Count; i++)
        {
            Transform par = !string.IsNullOrEmpty(d.bones[i].parent) && byName.TryGetValue(d.bones[i].parent, out Transform pp) ? pp : body;
            bones[i].SetParent(par, false);
        }
        for (int i = 0; i < d.bones.Count; i++)   // world pose, parents first (the list is in skeleton order)
        {
            bones[i].position = root.TransformPoint(d.bones[i].p);
            bones[i].rotation = root.rotation * d.bones[i].q;
        }

        var halves = new List<Transform>(); var halfOf = new List<Transform>(); var halfByName = new Dictionary<string, Transform>();
        Transform Piv(string n)
        {
            if (n.StartsWith("bone:") && byName.TryGetValue(n.Substring(5), out Transform onBone)) return onBone;   // the plate rides the bone under it
            if (n.StartsWith("half:") && byName.TryGetValue(n.Substring(5), out Transform arm))                       // a pauldron: part of the arm's turn
            {
                if (halfByName.TryGetValue(n, out Transform hj)) return hj;
                hj = new GameObject("Half " + arm.name).transform; hj.SetParent(arm.parent, false);
                hj.position = arm.position; hj.rotation = arm.rotation;
                halfByName[n] = hj; halves.Add(hj); halfOf.Add(arm); return hj;
            }
            switch (n)
            {
                case "hips": return rig.hips;
                case "torso": return rig.chest;
                case "head": case "plume": return rig.head;
                case "capeP": case "cape": return rig.cape != null ? rig.cape : rig.chest;
                case "cape2": return rig.cape2 != null ? rig.cape2 : rig.chest;
                case "shield": case "shieldMount": return rig.foreL;
                case "hipL": return rig.thighL; case "kneeL": return rig.shinL;
                case "hipR": return rig.thighR; case "kneeR": return rig.shinR;
                case "shL": return rig.armL; case "elL": return rig.foreL; case "handL": return rig.handL;
                case "shR": return rig.armR; case "elR": return rig.foreR; case "handR": return rig.handR;
                case "skirtF": return skF; case "skirtB": return skB;
            }
            return root;
        }
        int k = 0;
        foreach (HMesh h in d.meshes)
        {
            if (h.kind != "skin" && (h.piv == "handL" || h.piv == "handR")) { k++; continue; }   // an older model's small gloves, hidden inside the gauntlets: they showed whenever he held anything
            var go = new GameObject($"Hero {k++} {h.part}{(h.piv == "shield" || h.piv == "shieldMount" ? " (shield)" : "")}");   // (the rig puts the shield by for a two-handed weapon)
            go.transform.SetParent(root, false);   // its points are in the knight's own space ...
            if (h.kind == "skin")
            {
                go.transform.SetParent(body, true);
                var smr = go.AddComponent<SkinnedMeshRenderer>();
                var bp = new Matrix4x4[bones.Length];
                for (int i = 0; i < bones.Length; i++) bp[i] = bones[i].worldToLocalMatrix * go.transform.localToWorldMatrix;
                h.mesh.bindposes = bp;   // bound where his skeleton stands now: at rest
                smr.sharedMesh = h.mesh; smr.bones = bones; smr.rootBone = bones[0];
                smr.sharedMaterial = HeroMat(h);
                smr.updateWhenOffscreen = false;
                smr.localBounds = new Bounds(bones[0].InverseTransformPoint(root.position + up * 0.9f), Vector3.one * 4f);   // room for any reach, roll or climb
                EditorUtility.SetDirty(h.mesh);
            }
            else
            {
                go.transform.SetParent(Piv(h.piv), true);   // ... and it rides its joint from where it hangs at rest
                go.AddComponent<MeshFilter>().sharedMesh = h.mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = HeroMat(h);
            }
        }

        // the bones turn with the rig's joints (the browser's BODY3 way)
        var pairs = new (Transform pivot, string bone)[] {
            (rig.hips, "pelvis"), (rig.spine, "spine_01"), (rig.chest, "spine_03"), (rig.neck, "neck_01"), (rig.head, "Head"),
            (rig.armL, "upperarm_l"), (rig.foreL, "lowerarm_l"), (rig.handL, "hand_l"), (rig.armR, "upperarm_r"), (rig.foreR, "lowerarm_r"), (rig.handR, "hand_r"),
            (rig.thighL, "thigh_l"), (rig.shinL, "calf_l"), (rig.footL, "foot_l"), (rig.thighR, "thigh_r"), (rig.shinR, "calf_r"), (rig.footR, "foot_r") };
        var piv = new List<Transform>(); var bon = new List<Transform>(); var off = new List<Quaternion>();
        foreach (var (pivot, bone) in pairs)
        {
            if (pivot == null || !byName.TryGetValue(bone, out Transform b)) continue;
            piv.Add(pivot); bon.Add(b); off.Add(Quaternion.Inverse(pivot.rotation) * b.rotation);
        }
        var wear = root.gameObject.AddComponent<LuminarBody>();
        wear.halves = halves.ToArray(); wear.halfOf = halfOf.ToArray(); wear.halfRest = halfOf.ConvertAll(t => t.localRotation).ToArray();
        wear.rig = rig; wear.pivots = piv.ToArray(); wear.bones = bon.ToArray(); wear.offsets = off.ToArray();
        if (byName.TryGetValue("pelvis", out Transform pel)) { wear.pelvis = pel; wear.pelvisInHips = rig.hips.InverseTransformPoint(pel.position); }
        AssetDatabase.SaveAssets();
        return true;
    }
}
