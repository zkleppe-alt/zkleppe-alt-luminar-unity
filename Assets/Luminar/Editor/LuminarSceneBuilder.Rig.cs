using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Jointed low-poly bodies for the knight and the villagers (LuminarRig moves them). Every piece is a box, straight or
// tapered, hung on a bone; the bones start unrotated, limbs hanging from their joints, the body facing +z.
// Proportions: 1.8 m tall at scale 1 (hips 0.95, shoulders 1.46, top of the head 1.83).
public static partial class LuminarSceneBuilder
{
    // ---------- tapered boxes ----------

    static readonly Dictionary<int, Mesh> tapers = new Dictionary<int, Mesh>();

    // a unit box (y from -0.5 to 0.5) whose bottom face is `bottom` times the top's width and depth; flat-shaded
    static Mesh Taper(float bottom)
    {
        int key = Mathf.RoundToInt(bottom * 100f);
        if (tapers.TryGetValue(key, out Mesh cached) && cached != null) return cached;
        EnsureFolder($"{Root}/Meshes");
        string path = $"{Root}/Meshes/Taper_{key}.asset";
        Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (m == null)
        {
            float b = bottom * 0.5f;
            Vector3[] c = {
                new Vector3(-b, -0.5f, -b), new Vector3(b, -0.5f, -b), new Vector3(b, -0.5f, b), new Vector3(-b, -0.5f, b),
                new Vector3(-0.5f, 0.5f, -0.5f), new Vector3(0.5f, 0.5f, -0.5f), new Vector3(0.5f, 0.5f, 0.5f), new Vector3(-0.5f, 0.5f, 0.5f) };
            int[][] faces = { new[] { 0, 1, 2, 3 }, new[] { 7, 6, 5, 4 }, new[] { 0, 4, 5, 1 }, new[] { 1, 5, 6, 2 }, new[] { 2, 6, 7, 3 }, new[] { 3, 7, 4, 0 } };
            var verts = new List<Vector3>(); var tris = new List<int>();
            foreach (int[] f in faces)
            {
                int o = verts.Count;
                foreach (int i in f) verts.Add(c[i]);
                tris.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
            }
            m = new Mesh { name = $"Taper {key}", vertices = verts.ToArray(), triangles = tris.ToArray() };
            m.RecalculateNormals(); m.RecalculateBounds();
            AssetDatabase.CreateAsset(m, path);
        }
        tapers[key] = m;
        return m;
    }

    static Transform Bone(string name, Transform parent, Vector3 local)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = local;
        return t;
    }

    static GameObject Bit(Transform bone, string name, Vector3 centre, Vector3 size, Material m, float taper = 1f, Vector3 euler = default)
    {
        var go = new GameObject(name);
        go.transform.SetParent(bone, false);
        go.transform.localPosition = centre;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = size;
        go.AddComponent<MeshFilter>().sharedMesh = Taper(taper);
        go.AddComponent<MeshRenderer>().sharedMaterial = m;
        return go;
    }

    // ---------- what a person looks like ----------

    class HumanLook
    {
        public Material skin, hair, top, top2, legs, boots, belt, dark, hat;
        public bool skirt, beard, strawHat, scarf, bun, noHair;
        public float s = 1f, hs = 1f;
        public bool elder;
    }

    static LuminarRig BuildHuman(Transform root, HumanLook L)
    {
        float s = L.s, hs = L.hs * s;
        var rig = root.gameObject.AddComponent<LuminarRig>();
        Transform hips = Bone("Hips", root, new Vector3(0, 0.95f * s, 0));
        Transform spine = Bone("Spine", hips, new Vector3(0, 0.10f * s, 0));
        Transform chest = Bone("Chest", spine, new Vector3(0, 0.20f * s, 0));
        Transform neck = Bone("Neck", chest, new Vector3(0, 0.27f * s, 0));
        Transform head = Bone("Head", neck, new Vector3(0, 0.06f * s, 0));
        Transform armL = Bone("Upper Arm L", chest, new Vector3(-0.21f * s, 0.21f * s, 0)), armR = Bone("Upper Arm R", chest, new Vector3(0.21f * s, 0.21f * s, 0));
        Transform foreL = Bone("Forearm L", armL, new Vector3(0, -0.29f * s, 0)), foreR = Bone("Forearm R", armR, new Vector3(0, -0.29f * s, 0));
        Transform handL = Bone("Hand L", foreL, new Vector3(0, -0.27f * s, 0)), handR = Bone("Hand R", foreR, new Vector3(0, -0.27f * s, 0));
        Transform thighL = Bone("Thigh L", hips, new Vector3(-0.1f * s, -0.05f * s, 0)), thighR = Bone("Thigh R", hips, new Vector3(0.1f * s, -0.05f * s, 0));
        Transform shinL = Bone("Shin L", thighL, new Vector3(0, -0.44f * s, 0)), shinR = Bone("Shin R", thighR, new Vector3(0, -0.44f * s, 0));
        Transform footL = Bone("Foot L", shinL, new Vector3(0, -0.42f * s, 0)), footR = Bone("Foot R", shinR, new Vector3(0, -0.42f * s, 0));
        rig.hips = hips; rig.spine = spine; rig.chest = chest; rig.neck = neck; rig.head = head;
        rig.armL = armL; rig.armR = armR; rig.foreL = foreL; rig.foreR = foreR; rig.handL = handL; rig.handR = handR;
        rig.thighL = thighL; rig.thighR = thighR; rig.shinL = shinL; rig.shinR = shinR; rig.footL = footL; rig.footR = footR;
        rig.elder = L.elder; rig.stride = 1.6f * s;

        Vector3 S(float x, float y, float z) => new Vector3(x, y, z) * s;
        Vector3 H(float x, float y, float z) => new Vector3(x, y, z) * hs;

        // body
        Bit(hips, "Pelvis", S(0, -0.02f, 0), S(0.33f, 0.2f, 0.21f), L.skirt ? L.top : L.legs);
        Bit(spine, "Belly", S(0, 0.1f, 0), S(0.3f, 0.22f, 0.19f), L.top);
        Bit(chest, "Chest", S(0, 0.12f, 0), S(L.skirt ? 0.37f : 0.4f, 0.3f, 0.23f), L.top, 0.8f);
        if (L.belt != null) Bit(spine, "Belt", S(0, 0.0f, 0), S(0.32f, 0.05f, 0.21f), L.belt);
        if (L.skirt) Bit(hips, "Skirt", S(0, -0.42f, 0), S(0.4f, 0.86f, 0.32f), L.top2 ?? L.top, 1.45f);
        else if (L.top2 != null) Bit(hips, "Tunic Hem", S(0, -0.15f, 0), S(0.37f, 0.28f, 0.25f), L.top, 1.22f);
        // head
        Bit(neck, "Neck", S(0, 0.03f, 0), S(0.09f, 0.08f, 0.09f), L.skin);
        Bit(head, "Head", H(0, 0.12f, 0.01f), H(0.2f, 0.24f, 0.22f), L.skin, 0.85f);
        Bit(head, "Nose", H(0, 0.1f, 0.125f), H(0.035f, 0.055f, 0.035f), L.skin);
        foreach (int i in new[] { -1, 1 }) Bit(head, "Eye", H(i * 0.048f, 0.145f, 0.12f), H(0.032f, 0.026f, 0.012f), L.dark);
        if (!L.noHair)
        {
            Bit(head, "Hair", H(0, 0.225f, -0.005f), H(0.215f, 0.07f, 0.235f), L.hair);
            Bit(head, "Hair Back", H(0, 0.14f, -0.1f), H(0.212f, 0.17f, 0.04f), L.hair);
            if (L.bun) Bit(head, "Bun", H(0, 0.2f, -0.135f), H(0.09f, 0.09f, 0.09f), L.hair);
        }
        if (L.beard) Bit(head, "Beard", H(0, 0.035f, 0.1f), H(0.17f, 0.1f, 0.06f), L.hair, 0.8f);
        if (L.scarf)
        {
            Bit(head, "Headscarf", H(0, 0.205f, -0.01f), H(0.235f, 0.12f, 0.255f), L.top2 ?? L.top);
            Bit(head, "Scarf Drape", H(0, 0.1f, -0.12f), H(0.22f, 0.2f, 0.04f), L.top2 ?? L.top, 1.2f);
        }
        if (L.strawHat && L.hat != null)
        {
            Bit(head, "Hat Brim", H(0, 0.255f, 0), H(0.42f, 0.02f, 0.42f), L.hat);
            Bit(head, "Hat Crown", H(0, 0.3f, 0), H(0.22f, 0.09f, 0.22f), L.hat, 1.1f);
        }
        // arms
        foreach (var (arm, fore, hand) in new[] { (armL, foreL, handL), (armR, foreR, handR) })
        {
            Bit(arm, "Upper Arm", S(0, -0.14f, 0), S(0.1f, 0.3f, 0.11f), L.top, 0.8f);
            Bit(fore, "Forearm", S(0, -0.13f, 0), S(0.085f, 0.27f, 0.09f), L.skirt ? L.skin : L.top, 0.8f);
            Bit(hand, "Hand", S(0, -0.05f, 0.01f), S(0.075f, 0.1f, 0.06f), L.skin);
        }
        // legs
        foreach (var (thigh, shin, foot) in new[] { (thighL, shinL, footL), (thighR, shinR, footR) })
        {
            Bit(thigh, "Thigh", S(0, -0.22f, 0), S(0.145f, 0.45f, 0.155f), L.legs, 0.75f);
            Bit(shin, "Shin", S(0, -0.2f, 0), S(0.11f, 0.42f, 0.12f), L.legs, 0.8f);
            Bit(shin, "Boot", S(0, -0.33f, 0.005f), S(0.12f, 0.18f, 0.13f), L.boots);
            Bit(foot, "Foot", S(0, -0.015f, 0.05f), S(0.11f, 0.07f, 0.24f), L.boots);
        }
        return rig;
    }

    // ---------- the knight ----------

    static LuminarRig BuildKnight(Transform root)
    {
        Material silver = Mat("Knight Silver", new Color(0.72f, 0.74f, 0.78f));
        Material mail = Matte("Knight Mail", new Color(0.36f, 0.37f, 0.40f));
        Material cape = Mat("Knight Cape", new Color(0.19f, 0.24f, 0.42f));
        Material plume = Mat("Knight Plume", new Color(0.75f, 0.15f, 0.13f));
        Material gold = Mat("Knight Gold", new Color(0.83f, 0.66f, 0.29f));
        Material leather = Matte("Knight Leather", new Color(0.30f, 0.20f, 0.13f));
        Material dark = Matte("Rig Dark", new Color(0.08f, 0.07f, 0.07f));
        var L = new HumanLook { skin = Matte("Folk Skin 1", new Color(0.86f, 0.66f, 0.50f)), top = mail, legs = mail, boots = leather, belt = leather, dark = dark, noHair = true };
        LuminarRig rig = BuildHuman(root, L);
        // plate over the mail
        Bit(rig.chest, "Breastplate", new Vector3(0, 0.12f, 0.005f), new Vector3(0.43f, 0.31f, 0.25f), silver, 0.8f);
        Bit(rig.chest, "Chest Cross V", new Vector3(0, 0.14f, 0.128f), new Vector3(0.05f, 0.2f, 0.012f), gold);
        Bit(rig.chest, "Chest Cross H", new Vector3(0, 0.17f, 0.128f), new Vector3(0.16f, 0.05f, 0.012f), gold);
        Bit(rig.hips, "Fauld", new Vector3(0, -0.07f, 0), new Vector3(0.4f, 0.2f, 0.26f), silver, 1.2f);
        Bit(rig.head, "Helmet", new Vector3(0, 0.125f, 0), new Vector3(0.25f, 0.29f, 0.27f), silver, 0.9f);
        Bit(rig.head, "Visor Slit", new Vector3(0, 0.145f, 0.137f), new Vector3(0.17f, 0.026f, 0.012f), dark);
        Bit(rig.head, "Helmet Crest", new Vector3(0, 0.275f, 0), new Vector3(0.04f, 0.03f, 0.26f), gold);
        Bit(rig.head, "Plume", new Vector3(0, 0.36f, -0.06f), new Vector3(0.05f, 0.18f, 0.3f), plume, 0.7f, new Vector3(-12f, 0, 0));
        foreach (var arm in new[] { rig.armL, rig.armR }) Bit(arm, "Pauldron", new Vector3(0, -0.01f, 0), new Vector3(0.17f, 0.12f, 0.17f), silver, 1.15f);
        foreach (var fore in new[] { rig.foreL, rig.foreR }) Bit(fore, "Vambrace", new Vector3(0, -0.14f, 0), new Vector3(0.1f, 0.22f, 0.105f), silver, 0.85f);
        foreach (var hand in new[] { rig.handL, rig.handR }) Bit(hand, "Gauntlet", new Vector3(0, -0.05f, 0.01f), new Vector3(0.085f, 0.11f, 0.07f), mail);
        foreach (var shin in new[] { rig.shinL, rig.shinR })
        {
            Bit(shin, "Knee Cop", new Vector3(0, 0f, 0.035f), new Vector3(0.125f, 0.1f, 0.09f), silver);
            Bit(shin, "Greave", new Vector3(0, -0.19f, 0.01f), new Vector3(0.122f, 0.34f, 0.132f), silver, 0.85f);
        }
        foreach (var foot in new[] { rig.footL, rig.footR }) Bit(foot, "Sabaton", new Vector3(0, -0.01f, 0.06f), new Vector3(0.115f, 0.06f, 0.2f), silver);
        // the cape, in two hinged lengths from the shoulders
        Transform c1 = Bone("Cape", rig.chest, new Vector3(0, 0.25f, -0.15f));
        Transform c2 = Bone("Cape Lower", c1, new Vector3(0, -0.52f, 0));
        Bit(c1, "Cape Upper", new Vector3(0, -0.26f, -0.01f), new Vector3(0.5f, 0.52f, 0.025f), cape, 1.08f);
        Bit(c2, "Cape Hem", new Vector3(0, -0.21f, -0.01f), new Vector3(0.54f, 0.42f, 0.025f), cape, 1.06f);
        Bit(c1, "Back Cross V", new Vector3(0, -0.3f, -0.03f), new Vector3(0.07f, 0.3f, 0.012f), gold);
        Bit(c1, "Back Cross H", new Vector3(0, -0.25f, -0.03f), new Vector3(0.22f, 0.07f, 0.012f), gold);
        rig.cape = c1; rig.cape2 = c2;
        // the Shepherd's Staff across his back (shown once he has it)
        Transform staff = Bone("Staff", rig.chest, new Vector3(0.02f, 0.12f, -0.2f));
        staff.localRotation = Quaternion.Euler(0, 0, 28f);
        Material wood = Matte("Staff Wood", new Color(0.45f, 0.32f, 0.19f));
        Bit(staff, "Staff Pole", new Vector3(0, 0.1f, 0), new Vector3(0.04f, 1.7f, 0.04f), wood);
        Bit(staff, "Crook Bend", new Vector3(0.07f, 0.98f, 0), new Vector3(0.16f, 0.04f, 0.04f), wood);
        Bit(staff, "Crook Hook", new Vector3(0.14f, 0.9f, 0), new Vector3(0.04f, 0.16f, 0.04f), wood);
        rig.staff = staff.gameObject;
        // chore tools in the right hand, shown only while he works: a broom, a woodsman's axe
        Transform broom = Bone("Broom", rig.handR, new Vector3(0, -0.05f, 0.02f));
        broom.localRotation = Quaternion.Euler(150f, 0, 0);
        Bit(broom, "Broom Handle", new Vector3(0, 0.35f, 0), new Vector3(0.035f, 1.3f, 0.035f), wood);
        Bit(broom, "Broom Head", new Vector3(0, 1.05f, 0), new Vector3(0.28f, 0.28f, 0.1f), Matte("Folk Straw", new Color(0.82f, 0.70f, 0.42f)), 1.4f);
        Transform axe = Bone("Axe", rig.handR, new Vector3(0, -0.05f, 0.02f));
        axe.localRotation = Quaternion.Euler(90f, 0, 0);
        Bit(axe, "Axe Handle", new Vector3(0, 0.3f, 0), new Vector3(0.04f, 0.8f, 0.04f), wood);
        Bit(axe, "Axe Head", new Vector3(0, 0.62f, 0.08f), new Vector3(0.03f, 0.16f, 0.2f), silver);
        broom.gameObject.SetActive(false); axe.gameObject.SetActive(false);
        rig.broom = broom.gameObject; rig.axe = axe.gameObject;
        // the sword in the right hand, held point forward and down
        Transform sword = Bone("Sword", rig.handR, new Vector3(0, -0.06f, 0.02f));
        sword.localRotation = Quaternion.Euler(60f, 0, 0);
        Bit(sword, "Grip", new Vector3(0, 0, -0.04f), new Vector3(0.035f, 0.035f, 0.13f), leather);
        Bit(sword, "Pommel", new Vector3(0, 0, -0.12f), new Vector3(0.05f, 0.05f, 0.05f), gold);
        Bit(sword, "Crossguard", new Vector3(0, 0, 0.035f), new Vector3(0.2f, 0.03f, 0.03f), gold);
        Bit(sword, "Blade", new Vector3(0, 0, 0.45f), new Vector3(0.05f, 0.78f, 0.012f), silver, 0.4f, new Vector3(-90f, 0, 0));   // narrowing to the point
        rig.sword = sword.gameObject;
        // the shield on the left forearm, face outward (it comes round in front when he guards)
        Bit(rig.foreL, "Shield", new Vector3(-0.085f, -0.13f, 0.0f), new Vector3(0.04f, 0.56f, 0.42f), cape, 0.75f);
        Bit(rig.foreL, "Shield Rim", new Vector3(-0.08f, -0.13f, 0.0f), new Vector3(0.035f, 0.6f, 0.46f), silver, 0.75f);
        Bit(rig.foreL, "Shield Cross V", new Vector3(-0.108f, -0.12f, 0.0f), new Vector3(0.01f, 0.36f, 0.06f), gold);
        Bit(rig.foreL, "Shield Cross H", new Vector3(-0.108f, -0.05f, 0.0f), new Vector3(0.01f, 0.06f, 0.24f), gold);
        return rig;
    }

    // ---------- villagers ----------

    static readonly HashSet<string> WomenNames = new HashSet<string> {
        "martha", "bess", "ellie", "lois", "naomi", "ruth", "hester", "dorcas", "lydia", "tamsin", "hannah", "keturah", "grandmother",
        "widow", "mary", "sarah", "rebekah", "rachel", "leah", "miriam", "deborah", "abigail", "esther", "anna", "elizabeth", "joanna",
        "susanna", "priscilla", "phoebe", "eunice", "rhoda", "tabitha", "mrs", "mother", "aunt", "maid", "girl", "dame", "goody" };

    static uint NameHash(string s)
    {
        uint h = 2166136261u;
        foreach (char ch in s.ToLowerInvariant()) { h ^= ch; h *= 16777619u; }
        return h;
    }

    static readonly Color[] Tunics = { new Color(0.46f, 0.52f, 0.30f), new Color(0.55f, 0.33f, 0.22f), new Color(0.35f, 0.42f, 0.55f),
                                       new Color(0.64f, 0.57f, 0.40f), new Color(0.48f, 0.30f, 0.35f), new Color(0.62f, 0.46f, 0.25f), new Color(0.38f, 0.46f, 0.42f) };
    static readonly Color[] Skins = { new Color(0.93f, 0.76f, 0.62f), new Color(0.86f, 0.66f, 0.50f), new Color(0.72f, 0.52f, 0.38f), new Color(0.55f, 0.38f, 0.27f) };
    static readonly Color[] Hairs = { new Color(0.22f, 0.15f, 0.09f), new Color(0.10f, 0.08f, 0.06f), new Color(0.55f, 0.32f, 0.15f), new Color(0.76f, 0.62f, 0.38f) };
    static readonly Color[] Trousers = { new Color(0.36f, 0.28f, 0.20f), new Color(0.32f, 0.32f, 0.30f), new Color(0.42f, 0.36f, 0.26f) };

    // a villager's body: the name picks colours and details, the look picks the kind (peasant, elder, child, soldier)
    static LuminarRig BuildFolk(Transform root, string name, string look, float scale, Color? tunic = null)
    {
        uint h = NameHash(name ?? "folk");
        string first = (name ?? "").Split(' ')[0].ToLowerInvariant();
        bool woman = look == "peasantF" || WomenNames.Contains(first) || (name ?? "").ToLowerInvariant().Contains("grandmother") || (name ?? "").ToLowerInvariant().Contains("widow");
        bool elder = look == "elder", child = look == "child", soldier = look == "soldier";
        int ti = (int)(h % (uint)Tunics.Length), si = (int)((h >> 4) % (uint)Skins.Length), hi = (int)((h >> 8) % (uint)Hairs.Length), li = (int)((h >> 12) % (uint)Trousers.Length);
        Color top = tunic ?? Tunics[ti];
        var L = new HumanLook
        {
            s = scale, hs = child ? 1.3f : 1f, elder = elder,
            skin = Matte($"Folk Skin {si}", Skins[si]),
            hair = elder ? Matte("Folk Hair Grey", new Color(0.80f, 0.79f, 0.76f)) : Matte($"Folk Hair {hi}", Hairs[hi]),
            top = Matte($"Folk Cloth {top.r:0.00}-{top.g:0.00}-{top.b:0.00}", top),
            legs = Matte($"Folk Trousers {li}", Trousers[li]),
            boots = Matte("Folk Boots", new Color(0.26f, 0.18f, 0.12f)),
            belt = Matte("Folk Belt", new Color(0.32f, 0.22f, 0.14f)),
            dark = Matte("Rig Dark", new Color(0.08f, 0.07f, 0.07f)),
            hat = Matte("Folk Straw", new Color(0.82f, 0.70f, 0.42f)),
        };
        if (woman)
        {
            Color apron = Color.Lerp(top, Color.white, 0.45f);
            L.skirt = true; L.top2 = Matte($"Folk Skirt {(ti + 3) % Tunics.Length}", Color.Lerp(Tunics[(ti + 3) % Tunics.Length], Color.black, 0.15f));
            L.belt = Matte($"Folk Apron {apron.r:0.00}", apron);
            if (h % 2 == 0 || elder) L.scarf = true; else L.bun = true;
        }
        else
        {
            L.top2 = L.top;                                          // a tunic down to mid-thigh
            L.beard = elder || (!child && h % 3 == 0);
            L.strawHat = !child && !soldier && h % 4 == 1;
        }
        if (look == "brother")   // a brother of the catacombs: a brown habit to the ankle, a rope belt, the tonsure
        {
            L.skirt = true; L.beard = h % 2 == 0; L.strawHat = false;
            L.top = L.top2 = Matte("Folk Habit", new Color(0.36f, 0.27f, 0.19f));
            L.belt = Matte("Folk Rope Belt", new Color(0.78f, 0.70f, 0.50f));
            L.legs = L.top;
        }
        if (soldier)
        {
            L.top = Matte("Knight Mail", new Color(0.36f, 0.37f, 0.40f)); L.top2 = Mat("Knight Cape", new Color(0.19f, 0.24f, 0.42f));
            L.legs = L.top; L.noHair = false;
        }
        LuminarRig rig = BuildHuman(root, L);
        if (soldier)
        {
            Material iron = Mat("Village Iron", new Color(0.30f, 0.30f, 0.32f));
            Bit(rig.head, "Kettle Helm", new Vector3(0, 0.24f, 0), new Vector3(0.26f, 0.09f, 0.28f), iron, 1.2f);
            Bit(rig.head, "Helm Brim", new Vector3(0, 0.2f, 0), new Vector3(0.36f, 0.02f, 0.38f), iron);
            Bit(rig.chest, "Tabard", new Vector3(0, 0.08f, 0.0f), new Vector3(0.41f, 0.36f, 0.245f), L.top2, 0.82f);
            Transform spear = Bone("Spear", rig.handR, new Vector3(0, -0.05f, 0.02f));
            Bit(spear, "Shaft", new Vector3(0, 0.55f, 0), new Vector3(0.035f, 2.0f, 0.035f), Matte("Look Timber", WarmTimber));
            Bit(spear, "Spearhead", new Vector3(0, 1.62f, 0), new Vector3(0.06f, 0.16f, 0.02f), iron, 0.2f, new Vector3(180f, 0, 0));
        }
        return rig;
    }
}
