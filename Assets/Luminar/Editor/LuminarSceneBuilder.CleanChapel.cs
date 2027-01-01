using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// What a chapel has in it once it's clean (LuminarSanctuary.cs): its Lumin with the helmet on, a priest at the lectern, people in the pews, the Lumin's gift in a chest before the altar, and a page of the
// Scriptures in Greek on a stand by the door. And the Lumins as they're seen in the tombs: themselves, made of light.
public static partial class LuminarSceneBuilder
{
    static readonly (string id, LuminarChest.Contents what, int gold)[] gifts9 = {   // the same chests as stand in the sanctums, by the same names: opened in one place, they're open in the other
        ("aiden-blade", LuminarChest.Contents.AidenBlade, 100), ("miriam-armour", LuminarChest.Contents.MiriamArmour, 150), ("caleb-gauntlets", LuminarChest.Contents.CalebGauntlets, 180), ("deborah-helm", LuminarChest.Contents.DeborahHelm, 200), ("josiah-cloak", LuminarChest.Contents.JosiahCloak, 220),
        ("lydia-ring", LuminarChest.Contents.LydiaRing, 240), ("gideon-sword", LuminarChest.Contents.GideonSword, 260), ("ruth-buckler", LuminarChest.Contents.RuthShield, 280), ("samuel-bow", LuminarChest.Contents.SamuelBow, 300), ("michael-armour", LuminarChest.Contents.MichaelArmour, 340) };

    static void CleanChapel(Frame f, int index, string town, LuminarUsePoint keeper, float wi, float di, float az, List<LuminarUsePoint> points)
    {
        // the Lumin himself, armed again
        var man = keeper.transform.parent.gameObject; HelmOn(man, keeper.label); var keep = keeper.gameObject.AddComponent<LuminarKeeper>(); keep.who = keeper.label; keep.chapel = index; keep.lines = keeper.lines; keeper.custom = keep;

        var flock = new GameObject("The Congregation (once the chapel is clean)").transform; flock.SetParent(f.root, false); flock.gameObject.AddComponent<LuminarFlagShow>().flag = ChapelFlag; float yaw = f.root.eulerAngles.y;
        // the priest, behind the lectern
        var c = LuminarSanctuary.Of(index); if (c != null)
        {
            var p = Person(flock, new VFolk { name = c.priest, look = "elder", lines = c.teachings }, f.World(new Vector3(-2.6f, 0.24f, az + 0.15f)), yaw, false); var say = p.gameObject.AddComponent<LuminarPriest>(); say.who = c.priest; say.chapel = index; p.custom = say; points.Add(p);
        }
        // the people in the pews, facing the altar: which side of the aisle, how many rows from the front, and how far along
        var rows = new List<float>(); for (float z = di / 2 - 3.2f; z > -di / 2 + 5.2f; z -= 1.6f) rows.Add(z); rows.Reverse(); float px = 1.2f + (wi / 2 - 1.6f) / 2, pw = wi / 2 - 1.8f;
        var who = new (string name, string look, int side, int row, float along, string[] lines)[] {
            ("An old woman in the front pew", "elder", -1, 0, -0.3f, new[] { "I kept coming. Fifteen years the doors were barred, and every Lord's day I came and sat on the step. Somebody ought to, I thought.", "And now look at it. Look at the light." }),
            ("An old shepherd", "elder", 1, 0, 0.3f, new[] { "Shh. Listen. Hear that? Nothing under the floor. Not a whisper.", "That's the sweetest sound I've heard in fifteen years." }),
            ("A mother with her boy", "peasantF", 1, 1, -0.32f, new[] { "He's never been inside a chapel. None of the little ones have. I told him there's nothing here now but the Lord and a few neighbours.", "Thank you, knight. I mean it." }),
            ("Her boy", "child", 1, 1, 0.22f, new[] { "Did it have teeth? Mama says I'm not to ask in church. Did it, though?" }),
            ("A farmer at prayer", "peasant", -1, 1, 0.25f, new[] { "Came straight from the field. He won't mind the mud.", "“I was glad when they said unto me, Let us go into the house of the LORD.” Well, I am." }),
            ("A young woman singing under her breath", "peasantF", -1, 2, -0.2f, new[] { "Oh! Was I loud? I was small when they barred the doors. My mother taught me the hymns over the washing, so I'd have them when it opened.", "We'll sing all of them on the Lord's day. You should come." }) };
        foreach (var w in who) if (w.row < rows.Count) points.Add(Person(flock, new VFolk { name = w.name, look = w.look, lines = w.lines }, f.World(new Vector3(w.side * (px + w.along * pw), 0.02f, rows[w.row] + 0.02f)), yaw + 180f, true));

        // the gift, before the altar
        if (index >= 0 && index < gifts9.Length)
        {
            var g = gifts9[index]; var was = cata; var had = cPoints; if (cGold == null) cGold = Mat("Knight Gold", new Color(0.83f, 0.66f, 0.29f)); if (cIron == null) cIron = Mat("Village Iron", new Color(0.30f, 0.30f, 0.32f));
            cata = flock; cPoints = new List<LuminarUsePoint>(); var chest = MakeChest(g.id, g.what, f.World(new Vector3(0, 0.24f, az + 0.45f)), yaw, g.gold); chest.dungeon = "chapel" + index; points.AddRange(cPoints); cata = was; cPoints = had;
        }

        // the page in Greek, on its stand to the left of the door as he comes in
        Vector3 at = new Vector3(Mathf.Min(wi / 2 - 0.75f, 3.1f), 0, di / 2 - 3.05f + 1.55f); at.x = -at.x; Quaternion q = Quaternion.Euler(0, -90, 0);
        f.Put("Greek Stand", at + Vector3.up * 0.6f, new Vector3(0.5f, 1.2f, 0.5f), vTimber, new Vector3(0, -90, 0)); f.Put("Greek Stand Top", at + new Vector3(0.05f, 1.25f, 0), new Vector3(0.7f, 0.06f, 0.55f), vTimber, (q * Quaternion.Euler(-20, 0, 0)).eulerAngles, false); f.Put("Greek Page", at + new Vector3(0.06f, 1.31f, 0), new Vector3(0.6f, 0.03f, 0.42f), vPillow, (q * Quaternion.Euler(-20, 0, 0)).eulerAngles, false);
        var stand = new GameObject("The Greek Page"); stand.transform.SetParent(f.root, false); stand.transform.localPosition = at + new Vector3(0.55f, 0.05f, 0); var u = stand.AddComponent<LuminarUsePoint>(); u.action = LuminarUsePoint.ActionKind.Talk; u.label = "the old page on the stand"; u.verb = "Look at"; u.speaker = "An old page, in Greek"; u.reach = 1.5f; var gk = stand.AddComponent<LuminarGreekStand>(); gk.chapel = index; gk.town = town; u.custom = gk; points.Add(u);
    }

    // the Lumins' helmet, on one of them (Tools/art/helmet.py): worn over the painted head, on the same bones
    static void HelmOn(GameObject man, string name)
    {
        if (!LuminOf(Spoken(name), out string who) || !PaintedFolk().TryGetValue("helm-" + who, out var helm)) return; SkinnedMeshRenderer face = null; foreach (var s in man.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (s.name == "Painted") face = s; if (face == null) return;
        var go = new GameObject("Helmet"); go.transform.SetParent(face.transform.parent, false); var smr = go.AddComponent<SkinnedMeshRenderer>(); smr.sharedMesh = helm.mesh; smr.bones = face.bones; smr.rootBone = face.rootBone; Bounds b = helm.mesh.bounds; b.Expand(0.8f); smr.localBounds = b;
        var mat = Matte($"Painted helmet {who}", Color.white); if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", helm.dyes[0]); mat.mainTexture = helm.dyes[0]; EditorUtility.SetDirty(mat); smr.sharedMaterial = mat;
    }

    // one of them as he's seen in his tomb: his own face and armour, made of light. (Without the painted people: the figure of plain light there was)
    static void Spirit(Transform root, Color tint)
    {
        string name = root.name.Replace(" (in light)", ""); var sh = Shader.Find("Luminar/Spirit"); var folk = sh != null ? MakeFolk("soldier", name, root) : null; if (folk == null) { Material glow = Glow("Cata Ghost Light", new Color(0.50f, 0.62f, 0.8f), 0.6f); BuildHuman(root, new HumanLook { skin = glow, hair = glow, top = glow, top2 = glow, legs = glow, boots = glow, belt = glow, dark = glow, beard = true }); return; }
        folk.name = "Body"; folk.transform.localPosition = Vector3.zero; folk.transform.localRotation = Quaternion.identity; int n = 0; foreach (var r in folk.GetComponentsInChildren<Renderer>(true))
        {
            var was = r.sharedMaterial; var tex = was == null ? null : was.mainTexture; var m = Matte($"Spirit {name} {n++}", Color.white); m.shader = sh; m.SetTexture("_BaseMap", tex); m.SetColor("_Tint", tint); m.renderQueue = 3000; EditorUtility.SetDirty(m); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }
    }
}
