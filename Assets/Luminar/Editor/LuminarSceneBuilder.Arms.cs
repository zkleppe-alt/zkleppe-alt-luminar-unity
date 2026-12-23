using UnityEditor;
using UnityEngine;

// The flag of Luminar (the browser game's ARMS, V215, after Zak's own shield patch: the crown and its cross over the
// cart-wheel, the wreath of thorns, the three drops, ΧΡΙCΤΟC ΒΑCΙΛΕΥC arched over all). Every town flies it in its own
// colours: Tools/art/capture/capture_arms.py takes each town's flag from the browser game into Art/Arms/arms_<town>.png.
public static partial class LuminarSceneBuilder
{
    static Material ArmsMat(string town)
    {
        string key = (town ?? "stormgate").ToLowerInvariant().Replace(" ", "").Replace("'", "");
        EnsureFolder($"{Root}/Materials");
        string path = $"{Root}/Materials/Arms {key}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Art/Arms/arms_{key}.png")
               ?? AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Art/Arms/arms_stormgate.png");
        m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        if (tex != null) { if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex); m.mainTexture = tex; }
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.05f);
        if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // A cloth w x h hanging from `at` (its top edge's middle), the arms on both faces, stirring. Faces along local +z.
    static Transform ArmsCloth(Transform parent, Vector3 at, Quaternion rot, float w, float h, string town, float sway = 7f)
    {
        var hoist = new GameObject("Flag of Luminar").transform;
        hoist.SetParent(parent, false); hoist.localPosition = at; hoist.localRotation = rot;
        var flag = hoist.gameObject.AddComponent<LuminarFlag>(); flag.sway = sway; flag.axis = Vector3.up;
        Material arms = ArmsMat(town);
        foreach (int s in new[] { 1, -1 })
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = s > 0 ? "Arms (front)" : "Arms (back)";
            q.transform.SetParent(hoist, false);
            q.transform.localPosition = new Vector3(0, -h / 2, s * 0.012f);
            q.transform.localRotation = Quaternion.Euler(0, s > 0 ? 180f : 0f, 0);   // a Unity quad faces -z: each face outward
            q.transform.localScale = new Vector3(w, h, 1);
            q.GetComponent<Renderer>().sharedMaterial = arms;
        }
        return hoist;
    }

    // A banner pole on the ground with the arms hanging from its crossbar (layout kind "banner").
    static void BannerPole(Transform parent, VBuilding b, Vector3 c, Terrain terrain, string town)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, 0.4f, 0.4f, terrain, -1, 0.0f);
        float H = 4.4f, w = 1.0f, h = 1.6f;
        f.Put("Banner Pole", new Vector3(0, H / 2, 0), new Vector3(0.12f, H, 0.12f), vTimber);
        f.Put("Banner Finial", new Vector3(0, H + 0.08f, 0), new Vector3(0.16f, 0.16f, 0.16f), Matte("Look Gold", new Color(0.85f, 0.68f, 0.30f)), default, false);
        f.Put("Banner Crossbar", new Vector3(0, H - 0.2f, 0.06f + 0.0f), new Vector3(w + 0.2f, 0.07f, 0.07f), vTimber, default, false);
        ArmsCloth(f.root, new Vector3(0, H - 0.24f, 0.07f), Quaternion.identity, w, h, town, 5f);
    }
}
