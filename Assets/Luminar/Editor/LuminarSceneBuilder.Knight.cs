using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// The knight (Dec 2026, Zak's concept sheet: "LUMINAR 3D — THE KNIGHT"): the browser game's hero, sculpted in Blender
// from that sheet, brought over piece for piece (Tools/art/knight.py → Art/Knight/knight.bytes). The great helm with its
// gold-framed T visor and the crimson plume; layered, gold-edged pauldrons; plate over dark mail; the navy surcoat with
// the gold Jerusalem cross and its dagged, gold-edged front and back; belts and pouches; the navy cowl; the full navy
// cape edged in gold; and the kite shield with the Jerusalem cross. Each piece rides its joint of the rig, as in the
// browser, so every move he has (sword, guard, roll, climbing, swimming, riding, chores) works as before.
// His frame becomes the hero's (hips 0.80, shoulders 1.23, the helm's heart 1.44 in the browser's metres), scaled so the
// top of his helm stands at LuminarScale.KnightHeight. Without knight.bytes he keeps the box knight.
public static partial class LuminarSceneBuilder
{
    const string KnightDir = Root + "/Art/Knight";
    const float HeroHeight = 1.63f;   // the browser hero, ground to the top of the helm

    class KPart { public string seg, side, mat; public Mesh mesh; }

    static List<KPart> knightParts;

    static List<KPart> KnightParts()
    {
        if (knightParts != null && knightParts.Count > 0 && knightParts[0].mesh != null) return knightParts;
        string src = $"{KnightDir}/knight.bytes";
        if (!File.Exists(src)) { Debug.LogWarning("Luminar: Art/Knight/knight.bytes is missing (run Tools/art/knight.py): the knight stays boxes."); return null; }
        byte[] bytes = File.ReadAllBytes(src);
        string stamp = $"{bytes.Length}:{File.GetLastWriteTimeUtc(src).Ticks}";
        string gen = $"{KnightDir}/Generated", stampPath = $"{gen}/stamp.txt";
        bool fresh = !(File.Exists(stampPath) && File.ReadAllText(stampPath) == stamp);
        EnsureFolder(gen);
        float S = LuminarScale.KnightHeight / HeroHeight;
        var list = new List<KPart>();
        using (var br = new BinaryReader(new MemoryStream(bytes)))
        {
            string Str() { int n = br.ReadUInt16(); return System.Text.Encoding.UTF8.GetString(br.ReadBytes(n)); }
            float[] F() { int n = (int)br.ReadUInt32(); var a = new float[n]; for (int i = 0; i < n; i++) a[i] = br.ReadSingle(); return a; }
            int[] I() { int n = (int)br.ReadUInt32(); var a = new int[n]; for (int i = 0; i < n; i++) a[i] = br.ReadInt32(); return a; }
            if (new string(br.ReadChars(4)) != "LUMK") { Debug.LogError("Luminar: knight.bytes is not a knight file."); return null; }
            br.ReadUInt32(); int count = (int)br.ReadUInt32();
            for (int k = 0; k < count; k++)
            {
                var p = new KPart { seg = Str(), side = Str(), mat = Str() };
                float[] v = F(), n = F(), ao = F(); int[] tri = I();
                string path = $"{gen}/{k:00}_{p.seg}{p.side}_{p.mat}.asset";
                Mesh mesh = fresh ? null : AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (mesh == null)
                {
                    int nv = v.Length / 3;
                    var V = new Vector3[nv]; var N = new Vector3[nv]; var C = new Color[nv];
                    for (int i = 0; i < nv; i++)
                    {
                        V[i] = new Vector3(v[i * 3], v[i * 3 + 1], v[i * 3 + 2]) * S;
                        N[i] = new Vector3(n[i * 3], n[i * 3 + 1], n[i * 3 + 2]);
                        C[i] = new Color(ao[i], ao[i], ao[i], 1f);
                    }
                    mesh = new Mesh { name = $"Knight {p.seg}{p.side} {p.mat}" };
                    if (nv > 65000) mesh.indexFormat = IndexFormat.UInt32;
                    mesh.vertices = V; mesh.normals = N; mesh.colors = C; mesh.triangles = tri;
                    mesh.RecalculateBounds();
                    if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
                    AssetDatabase.CreateAsset(mesh, path);
                }
                p.mesh = mesh;
                list.Add(p);
            }
        }
        File.WriteAllText(stampPath, stamp);
        AssetDatabase.SaveAssets();
        knightParts = list;
        return list;
    }

    // The concept sheet's colours, on the baked-shadow shader (Luminar/Baked Lit); URP Lit if that shader is missing.
    static Material KnightMat(string mat)
    {
        Color c; float gloss, sheen; bool twoSided = false;
        switch (mat)
        {
            case "helm": c = new Color(0.74f, 0.76f, 0.79f); gloss = 0.65f; sheen = 0.55f; break;
            case "paul": c = new Color(0.72f, 0.74f, 0.77f); gloss = 0.62f; sheen = 0.5f; break;
            case "steel": c = new Color(0.68f, 0.70f, 0.73f); gloss = 0.6f; sheen = 0.45f; break;
            case "gold": case "cross": c = new Color(0.90f, 0.70f, 0.29f); gloss = 0.6f; sheen = 0.6f; break;
            case "mail": c = new Color(0.22f, 0.21f, 0.20f); gloss = 0.45f; sheen = 0.25f; break;
            case "tunic": c = new Color(0.13f, 0.21f, 0.38f); gloss = 0.1f; sheen = 0.03f; twoSided = true; break;
            case "cape": case "field": c = new Color(0.12f, 0.19f, 0.35f); gloss = 0.1f; sheen = 0.03f; twoSided = mat == "cape"; break;
            case "scarf": c = new Color(0.09f, 0.14f, 0.28f); gloss = 0.1f; sheen = 0.02f; twoSided = true; break;
            case "leather": c = new Color(0.38f, 0.23f, 0.13f); gloss = 0.3f; sheen = 0.08f; break;
            case "hand": c = new Color(0.42f, 0.29f, 0.19f); gloss = 0.25f; sheen = 0.06f; break;
            case "hair": c = new Color(0.80f, 0.16f, 0.11f); gloss = 0.3f; sheen = 0.08f; twoSided = true; break;
            case "hair2": c = new Color(0.62f, 0.11f, 0.08f); gloss = 0.3f; sheen = 0.06f; twoSided = true; break;
            case "visor": c = new Color(0.05f, 0.05f, 0.06f); gloss = 0.2f; sheen = 0.05f; break;
            default: c = new Color(0.68f, 0.70f, 0.73f); gloss = 0.5f; sheen = 0.3f; break;
        }
        EnsureFolder($"{Root}/Materials");
        string path = $"{Root}/Materials/Hero {mat}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            Shader sh = Shader.Find("Luminar/Baked Lit") ?? Shader.Find("Universal Render Pipeline/Lit");
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, path);
        }
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        m.color = c;
        if (m.HasProperty("_Gloss")) m.SetFloat("_Gloss", gloss);
        if (m.HasProperty("_Spec")) m.SetFloat("_Spec", sheen);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", gloss * 0.6f);
        if (m.HasProperty("_Cull")) m.SetFloat("_Cull", twoSided ? 0f : 2f);
        EditorUtility.SetDirty(m);
        return m;
    }

    // Dresses the box knight BuildKnight made as the concept knight. False (and nothing changed) without knight.bytes.
    // withBody: his own body goes on under the armour (WearBody, after this), with its own limb plate, so the sculpt's
    // rigid limb plate (cuisses, greaves, vambraces, the arm plate under the pauldrons) stays off, as in the browser's BODY3.
    static bool DressHero(Transform root, LuminarRig rig, bool withBody)
    {
        List<KPart> parts = KnightParts();
        if (parts == null || rig == null) return false;
        float S = LuminarScale.KnightHeight / HeroHeight;

        // the boxes go; what he carries stays (sword, staff, broom, axe)
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
        {
            Transform t = r.transform;
            bool carried = (rig.sword != null && t.IsChildOf(rig.sword.transform)) || (rig.staff != null && t.IsChildOf(rig.staff.transform)) ||
                           (rig.broom != null && t.IsChildOf(rig.broom.transform)) || (rig.axe != null && t.IsChildOf(rig.axe.transform));
            if (!carried) r.enabled = false;
        }

        // the hero's frame (browser metres x S; his left at -x)
        Vector3 M(float x, float y, float z) => new Vector3(x, y, z) * S;
        rig.hips.localPosition = M(0, 0.80f, 0);
        rig.spine.localPosition = M(0, 0.10f, 0); rig.chest.localPosition = M(0, 0.18f, 0);
        rig.neck.localPosition = M(0, 0.30f, 0); rig.head.localPosition = M(0, 0.06f, 0.012f);
        rig.armL.localPosition = M(-0.23f, 0.15f, 0); rig.armR.localPosition = M(0.23f, 0.15f, 0);
        rig.foreL.localPosition = M(-0.012f, -0.27f, 0); rig.foreR.localPosition = M(0.012f, -0.27f, 0);
        rig.handL.localPosition = M(-0.004f, -0.245f, 0.02f); rig.handR.localPosition = M(0.004f, -0.245f, 0.02f);
        rig.thighL.localPosition = M(-0.1f, 0, 0); rig.thighR.localPosition = M(0.1f, 0, 0);
        rig.shinL.localPosition = M(0, -0.36f, 0); rig.shinR.localPosition = M(0, -0.36f, 0);
        rig.footL.localPosition = M(0, -0.37f, 0); rig.footR.localPosition = M(0, -0.37f, 0);
        if (rig.cape != null) rig.cape.localPosition = M(0, 0.15f, -0.13f);
        if (rig.cape2 != null) rig.cape2.localPosition = M(0, -0.45f, 0);
        rig.stride = 1.6f * S * 0.92f;

        // new joints: the surcoat's front and back skirts, and the shield
        Transform skF = Bone("Surcoat Front", rig.hips, M(0, 0.06f, 0)), skB = Bone("Surcoat Back", rig.hips, M(0, 0.06f, 0));
        var coat = root.gameObject.AddComponent<LuminarSurcoat>();
        coat.thighL = rig.thighL; coat.thighR = rig.thighR; coat.front = skF; coat.back = skB;
        Transform shield = Bone("Hero Shield", rig.foreL, M(-0.11f, -0.12f, 0.0f));
        shield.localRotation = Quaternion.Euler(0, -90f, 0);   // its face (+z) out from his left side
        shield.localScale = new Vector3(1.15f, 1f, 1f);

        foreach (KPart p in parts)
        {
            if (withBody && (p.seg == "hip" || p.seg == "knee" || p.seg == "el" || (p.seg == "sh" && p.mat == "steel"))) continue;
            Transform par; Vector3 at = Vector3.zero;
            bool left = p.side == "L";
            switch (p.seg)
            {
                case "torso": par = rig.chest; at = M(0, -0.28f, 0); break;      // the torso's joint is at the hips; the chest carries it
                case "skirtF": par = skF; break;                                 // (each skirt was made about its own joint)
                case "skirtB": par = skB; break;
                case "head": par = rig.head; break;
                case "plume": par = rig.head; at = M(0, 0.165f, -0.01f); break;
                case "cape": par = rig.cape != null ? rig.cape : rig.chest; break;
                case "cape2": par = rig.cape2 != null ? rig.cape2 : rig.chest; break;
                case "shield": par = shield; break;
                case "sh": par = left ? rig.armL : rig.armR; break;
                case "el": par = left ? rig.foreL : rig.foreR; break;
                case "hand": par = left ? rig.handL : rig.handR; break;
                case "hip": par = left ? rig.thighL : rig.thighR; break;
                case "knee": par = left ? rig.shinL : rig.shinR; break;
                default: continue;
            }
            var go = new GameObject($"Hero {p.seg}{p.side} {p.mat}");
            go.transform.SetParent(par, false);
            go.transform.localPosition = at;
            go.AddComponent<MeshFilter>().sharedMesh = p.mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = KnightMat(p.mat);
            mr.shadowCastingMode = ShadowCastingMode.On;
        }
        return true;
    }
}
