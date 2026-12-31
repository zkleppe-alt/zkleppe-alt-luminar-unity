using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// The artist's townsfolk (Dec 31 2026, character batch 2): thirteen people he painted from before, beside and behind, each made one
// skinned mesh on the villagers' own skeleton by Tools/art/folk.py (Art/People/painted.bytes, painted_<who>.jpg, and the same
// person dyed other ways, painted_<who>_2.jpg and on). MakeFolk wears one of these in place of the put-together outfits; everything
// that moves a villager (clips, the rig's sitting, lying and working) moves these the same.
public static partial class LuminarSceneBuilder
{
    class PaintedOne { public string body; public Mesh mesh; public List<Texture2D> dyes = new List<Texture2D>(); }
    static Dictionary<string, PaintedOne> painted;

    static Dictionary<string, PaintedOne> PaintedFolk()
    {
        if (painted != null) { bool live = painted.Count > 0; foreach (var p in painted.Values) if (p.mesh == null) live = false; if (live) return painted; }
        painted = new Dictionary<string, PaintedOne>();
        string src = $"{PeopleDir}/painted.bytes"; if (!File.Exists(src)) return painted;
        byte[] bytes = File.ReadAllBytes(src); int sum = 17; foreach (byte q in bytes) sum = unchecked(sum * 31 + q);
        string stamp = $"{bytes.Length}:{sum}", stampPath = $"{PeopleGen}/painted.txt"; bool fresh = !(File.Exists(stampPath) && File.ReadAllText(stampPath) == stamp);
        EnsureFolder(PeopleGen); EnsureFolder($"{PeopleGen}/Meshes");
        using (var br = new BinaryReader(new MemoryStream(bytes)))
        {
            if (new string(br.ReadChars(4)) != "LUPF") { Debug.LogError("Luminar: painted.bytes is not a painted people file."); return painted; }
            int count = br.ReadInt32();
            string S() => System.Text.Encoding.UTF8.GetString(br.ReadBytes(br.ReadByte()));
            float[] F(int n) { var a = new float[n]; for (int i = 0; i < n; i++) a[i] = br.ReadSingle(); return a; }
            for (int k = 0; k < count; k++)
            {
                string name = S(), body = S(); int nv = br.ReadInt32(), nt = br.ReadInt32(), nb = br.ReadInt32();
                float[] v = F(nv * 3), n = F(nv * 3), uv = F(nv * 2); var tri = new int[nt * 3]; for (int i = 0; i < tri.Length; i++) tri[i] = br.ReadInt32();
                byte[] jo = br.ReadBytes(nv * 4); float[] w = F(nv * 4), bp = F(nb * 16);
                var one = new PaintedOne { body = body }; string path = $"{PeopleGen}/Meshes/painted_{name}.asset";
                Mesh mesh = fresh ? null : AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (mesh == null)
                {
                    mesh = new Mesh { name = "Painted " + name };
                    var V = new Vector3[nv]; var N = new Vector3[nv]; var UV = new Vector2[nv]; var W = new BoneWeight[nv]; var B = new Matrix4x4[nb];
                    for (int i = 0; i < nv; i++)
                    {
                        V[i] = new Vector3(v[i * 3], v[i * 3 + 1], v[i * 3 + 2]); N[i] = new Vector3(n[i * 3], n[i * 3 + 1], n[i * 3 + 2]); UV[i] = new Vector2(uv[i * 2], uv[i * 2 + 1]);
                        int o = i * 4; W[i] = new BoneWeight { boneIndex0 = jo[o], boneIndex1 = jo[o + 1], boneIndex2 = jo[o + 2], boneIndex3 = jo[o + 3], weight0 = w[o], weight1 = w[o + 1], weight2 = w[o + 2], weight3 = w[o + 3] };
                    }
                    for (int i = 0; i < nb; i++) { int o = i * 16; Vector4 C(int c) => new Vector4(bp[o + c * 4], bp[o + c * 4 + 1], bp[o + c * 4 + 2], bp[o + c * 4 + 3]); B[i] = new Matrix4x4(C(0), C(1), C(2), C(3)); }
                    if (nv > 65000) mesh.indexFormat = IndexFormat.UInt32;
                    mesh.vertices = V; mesh.normals = N; mesh.uv = UV; mesh.triangles = tri; mesh.boneWeights = W; mesh.bindposes = B; mesh.RecalculateBounds(); mesh.RecalculateTangents();
                    if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
                    AssetDatabase.CreateAsset(mesh, path);
                }
                one.mesh = mesh;
                for (int i = 1; i < 9; i++)
                {
                    string at = $"{PeopleDir}/painted_{name}{(i == 1 ? "" : "_" + i)}.jpg"; var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(at); if (tex == null) break;
                    if (AssetImporter.GetAtPath(at) is TextureImporter im && (im.wrapMode != TextureWrapMode.Clamp || im.anisoLevel != 4)) { im.wrapMode = TextureWrapMode.Clamp; im.anisoLevel = 4; im.maxTextureSize = 1024; im.SaveAndReimport(); tex = AssetDatabase.LoadAssetAtPath<Texture2D>(at); }
                    one.dyes.Add(tex);
                }
                if (one.dyes.Count > 0) painted[name] = one;
            }
        }
        File.WriteAllText(stampPath, stamp); AssetDatabase.SaveAssets();
        return painted;
    }

    // Which of them a villager is, by what the village file says he is and what he's called; null for those who keep a look of their own
    // (the knights, the Homestead's household, Eldan). dye: 0 is as the artist painted him; -1 leaves it to chance.
    static string PaintedLook(string look, string name, out int dye)
    {
        dye = -1; string n = " " + (name ?? "").ToLowerInvariant().Replace('-', ' ').Replace('’', '\'').Replace(",", "") + " "; bool woman = IsWoman(look, name);
        bool Any(params string[] words) { foreach (string w in words) if (n.Contains(" " + w)) return true; return false; }
        if (look == "knight" || look == "kin" || kinNow || Any("eldan", "green hooded", "sir joshua")) return null;
        if (LuminOf(n, out string lumin)) { dye = 0; return "lumin-" + lumin; }
        if (look == "child") return woman ? "girl" : "boy";
        if (Any("brother ", "monk ", "abbot ") || look == "brother" || look == "monk") { if (woman) return "old-woman"; if (look == "elder" || Any("abbot ")) dye = 1; return "brother"; }
        if (look == "soldier") return woman ? "town-guard-woman" : "town-guard-man";
        if (look == "elder") return woman ? "old-woman" : "old-man";
        if (Any("innkeeper", "warm hearth")) { dye = 0; return woman ? "innkeeper-woman" : "innkeeper-man"; }   // (nobody else dresses as the innkeeper does)
        if (woman) return "working-woman";
        if (Any("merchant", "trader", "seller", "money changer", "pedlar", "peddler", "guildmaster", "caravan", "harbourmaster", "tutor", "clerk", "scribe", "horse dealer", "herald")) return "merchant";
        if (Any("smith", "armour", "armor", "cooper", "carpenter", "sawyer", "miller", "baker", "ferrier", "bellows", "miner", "mason", "wright", "glazier", "potter", "builder", "chandler", "fletcher", "foreman", "founder", "apprentice", "boatwright", "shipwright", "burner", "netmender", "stablemaster")) return "craftsman";
        return "working-man";
    }

    // the ten who kept the ten truths (batch 5; Zak: "the Lumins"): by title and name, so another Ruth or Caleb stays a villager. Each wears the order's armour with his own colour, and the cape of it
    static readonly string[] Lumins = { "aiden", "miriam", "caleb", "deborah", "josiah", "lydia", "gideon", "ruth", "samuel", "michael" };
    static bool LuminOf(string n, out string who) { foreach (string q in Lumins) foreach (string title in new[] { "general", "lumin" }) if (n.StartsWith(" " + title + " " + q + " ")) { who = q; return true; } who = null; return false; }
    static bool CapeOf(string name, out Mesh mesh, out Material mat)
    {
        mesh = null; mat = null; if (kinNow || !LuminOf(" " + (name ?? "").ToLowerInvariant() + " ", out string who) || !PaintedFolk().TryGetValue("cape-" + who, out var one)) return false; mesh = one.mesh;
        mat = Matte($"Painted cape {who}", Color.white); if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", one.dyes[0]); mat.mainTexture = one.dyes[0]; EditorUtility.SetDirty(mat); return true;
    }

    static bool IsWoman(string look, string name)
    {
        if (look == "peasantF" || WomanName(name)) return true;
        string n = " " + (name ?? "").ToLowerInvariant().Replace('-', ' ').Replace('’', '\'').Replace(",", "") + " ";
        foreach (string w in new[] { "dame ", "grandmother ", "widow ", "mother ", "sister ", "aunt ", "daughter ", "wife ", "woman ", "girl ", "huntress ", "general miriam ", "judith ", "old naomi ", "old hagar ", "old zillah " }) if (n.Contains(" " + w) || (w == "wife " || w == "woman ") && n.Contains(w)) return true;
        return false;
    }

    // his painted body on the bones; false if there's none for him
    static bool WearPainted(string look, string name, System.Random rnd, out string body, out Mesh mesh, out Material mat, out float scale)
    {
        body = null; mesh = null; mat = null; scale = 1f; string who = PaintedLook(look, name, out int dye); if (who == null || !PaintedFolk().TryGetValue(who, out var one)) return false;
        body = one.body; mesh = one.mesh; int i = dye >= 0 ? Mathf.Min(dye, one.dyes.Count - 1) : rnd.Next(one.dyes.Count); if (look == "child") scale = 0.62f;
        mat = Matte($"Painted {who} {i + 1}", Color.white); if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", one.dyes[i]); mat.mainTexture = one.dyes[i]; EditorUtility.SetDirty(mat);
        return true;
    }
}
