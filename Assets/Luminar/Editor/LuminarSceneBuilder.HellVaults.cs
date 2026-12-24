using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Menu 29: the two vaults under Hellgate's Third Circle (the browser's hellgate.js "the undercroft, inside"), each its own
// little scene, down the stairs that VaultStair builds in the city:
//  - THE UNDERCROFT OF THE KINGS: a long vaulted crypt, the city's ten kings on their tombs, every crown laid down at the
//    foot of a carved cross; the tenth tomb empty, its lid never carved. Rook's sister Tabitha's locket in the dust between
//    two of them (Rook's errand); a king's coffer under a fallen slab, "For the poor of the city".
//  - THE DEEP ARCHIVE: the city's chronicle on shelves of stone and scroll-cases, a reading table with the last entry
//    ("I will exalt my throne above the stars"; Isaiah 14:12 scratched under it); a scribe's chest with two draughts.
// And Hellgate's own errands in the city (the browser's): Wren's water from the cistern by the Great Gate (CisternPoint),
// Rook's locket, Tam's false toll, and Ash-Mary's rag-market (talk stages in hellgate.py).
public static partial class LuminarSceneBuilder
{
    public const string HellUndercroftScene = "HellgateUndercroft";
    public const string HellArchiveScene = "HellgateArchive";

    [MenuItem("Luminar/29. Build Hellgate Vaults (the Undercroft of the Kings + the Deep Archive)", priority = 29)]
    public static void BuildHellgateVaults()
    {
        if (!TmpReady()) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        BuildHellVault(true);
        BuildHellVault(false);
        Debug.Log("[Luminar] Hellgate's two vaults built: the Undercroft of the Kings, and the Deep Archive.");
    }

    static void BuildHellVault(bool kings)
    {
        cWall = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var sun = GameObject.Find("Directional Light"); if (sun != null) Object.DestroyImmediate(sun);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.12f, 0.11f, 0.11f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 8f; RenderSettings.fogEndDistance = 34f;
        RenderSettings.fogColor = new Color(0.06f, 0.05f, 0.05f);
        var cam = Camera.main; if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.03f, 0.03f, 0.03f); }
        string title = kings ? "The Undercroft of the Kings" : "The Deep Archive";
        cata = new GameObject(title).transform;
        cStone = kStone = Matte("Hellgate Ashlar", new Color(0.55f, 0.52f, 0.47f));
        cFloor = kFloor = Matte("Vault Flags", new Color(0.36f, 0.34f, 0.31f));
        cDark = kDark = Matte("Vault Shadow", new Color(0.10f, 0.09f, 0.09f));
        cIron = Mat("Village Iron", new Color(0.30f, 0.30f, 0.32f));
        cGold = Mat("Knight Gold", new Color(0.83f, 0.66f, 0.29f));
        cWood = Matte("Vault Oak", new Color(0.30f, 0.23f, 0.17f));
        cBone = Matte("Yard Bone", new Color(0.86f, 0.82f, 0.70f));
        cPoints = new List<LuminarUsePoint>();
        cRooms = new List<LuminarDungeonMap.Room>();
        Material marble = Matte("Kings' Marble", new Color(0.78f, 0.76f, 0.72f)), gold = Mat("Hellgate Gold", new Color(0.80f, 0.64f, 0.30f));
        Material vellum = Matte("Vellum", new Color(0.86f, 0.80f, 0.66f)), leather = Matte("Book Leather", new Color(0.42f, 0.18f, 0.14f));

        const float HW = 7f, D = 26f, H = 6.5f;
        // the stair down from the city, and the vault
        CRoom(title + " (stair)", -1.6f, -7f, 1.6f, 0f, 1.75f, 4.5f, gaps: new[] { new Gap('N', 0f, 3.2f, 3.8f) });
        StairsZ("Stair Down", -1.6f, 1.6f, -7f, -0.5f, 1.75f, 0f, -0.5f);
        CRoom(title, -HW, 0f, HW, D, 0f, H, gaps: new[] { new Gap('S', 0f, 3.2f, 3.8f) });
        for (float z = 4f; z < D - 2f; z += 5.5f)   // the vault's ribs on pilasters
            foreach (int s in new[] { -1, 1 })
            {
                CB("Pilaster", s > 0 ? HW - 0.5f : -HW, 0f, z - 0.35f, s > 0 ? HW : -HW + 0.5f, H, z + 0.35f, cStone, false);
                var rib = Solid("Vault Rib", cata, new Vector3(s * HW / 2, H - 0.5f, z), new Vector3(HW + 0.4f, 0.3f, 0.3f), Quaternion.Euler(0, 0, s * 18f), cDark); Object.DestroyImmediate(rib.GetComponent<Collider>());
                Sconce(new Vector3(s * (HW - 0.2f), 2.6f, z + 2.7f), s > 0 ? 270f : 90f);
            }
        var foot = new GameObject(title + " Stair Foot"); foot.transform.SetParent(cata, false); foot.transform.SetPositionAndRotation(new Vector3(0, 0.05f, 1.2f), Quaternion.identity);
        var up = new GameObject("Up the Stair"); up.transform.SetParent(cata, false); up.transform.position = new Vector3(0, 1.75f, -5.5f);
        var upP = up.AddComponent<LuminarUsePoint>(); upP.action = LuminarUsePoint.ActionKind.Enter; upP.label = "the stair up into the Third Circle"; upP.scene = "LuminarWorld"; upP.arriveAt = title + " (outside)"; upP.reach = 2f;
        cPoints.Add(upP);
        var light = new GameObject("Vault Light").AddComponent<Light>(); light.transform.SetParent(cata, false); light.transform.position = new Vector3(0, 4.5f, D / 2);
        light.type = LightType.Point; light.range = 24f; light.intensity = 0.9f; light.color = new Color(1f, 0.84f, 0.64f); light.shadows = LightShadows.None;

        if (kings)
        {
            // ten kings, five a side, each on his tomb in his robes, his crown laid at the foot of a carved cross; the tenth empty
            string[] names = { "Ardan the First", "Belgar", "Cador", "Dunmar the Builder", "Edric", "Fennan", "Gerold", "Halvard", "Ivar the Last", "" };
            for (int i = 0; i < 10; i++)
            {
                int s = i % 2 == 0 ? -1 : 1; float z = 4f + (i / 2) * 4.6f;
                Vector3 p = new Vector3(s * (HW - 2.2f), 0, z); Quaternion r = Quaternion.Euler(0, 90f, 0);
                Solid("King's Tomb", cata, p + Vector3.up * 0.45f, new Vector3(1.2f, 0.9f, 2.5f), r, marble, cWall);
                Deco2(cata, "Tomb Moulding", p + Vector3.up * 0.86f, new Vector3(1.3f, 0.08f, 2.6f), r, gold);
                bool empty = names[i] == "";
                if (!empty)
                {
                    Deco2(cata, "Effigy (robed)", p + Vector3.up * 1.05f + r * new Vector3(0, 0, -0.1f), new Vector3(0.6f, 0.3f, 1.7f), r, marble);
                    Deco2(cata, "Effigy (head)", p + Vector3.up * 1.12f + r * new Vector3(0, 0, -0.95f), new Vector3(0.3f, 0.3f, 0.32f), r, marble);
                    Deco2(cata, "Carved Cross (at his feet)", p + Vector3.up * 1.25f + r * new Vector3(0, 0, 1.05f), new Vector3(0.08f, 0.5f, 0.06f), r, marble);
                    Deco2(cata, "Carved Cross (arm)", p + Vector3.up * 1.36f + r * new Vector3(0, 0, 1.05f), new Vector3(0.3f, 0.07f, 0.06f), r, marble);
                    Deco2(cata, "His Crown (laid down)", p + Vector3.up * 1.02f + r * new Vector3(0, 0, 0.9f), new Vector3(0.3f, 0.14f, 0.3f), r, gold);
                }
                Tablet(p + new Vector3(-s * 1.1f, 0, 0), s < 0 ? 90f : 270f, empty ? "The tenth tomb" : "King " + names[i], empty
                    ? new[] { "The lid was never carved. The city fell before the tenth king died.", "Someone has scratched a cross on it since, small, with a knife." }
                    : new[] { "KING " + names[i].ToUpper() + ", WHO REIGNED IN THE CITY OF THE GATE.", "His crown is laid down at the foot of the cross, as all of theirs are." });
            }
            // Rook's errand: Tabitha's locket in the dust between two of the tombs
            {
                Vector3 at = new Vector3(-2.2f, 0, 13.4f);
                var locket = new GameObject("Tabitha's Locket (in the dust)").transform; locket.SetParent(cata, false);
                var lk = GameObject.CreatePrimitive(PrimitiveType.Sphere); lk.name = "Locket"; lk.transform.SetParent(locket, false); lk.transform.position = at + Vector3.up * 0.04f; lk.transform.localScale = new Vector3(0.12f, 0.04f, 0.12f);
                Object.DestroyImmediate(lk.GetComponent<Collider>()); lk.GetComponent<Renderer>().sharedMaterial = Mat("Locket Silver", new Color(0.82f, 0.82f, 0.86f));
                var gl = new GameObject("A Glint").AddComponent<Light>(); gl.transform.SetParent(locket, false); gl.transform.position = at + Vector3.up * 0.5f; gl.type = LightType.Point; gl.range = 2f; gl.intensity = 0.8f; gl.shadows = LightShadows.None;
                var holder = new GameObject("The Locket (until it is found)"); holder.transform.SetParent(cata, false);
                holder.AddComponent<LuminarFlagShow>().flag = "hg:locket:found"; holder.GetComponent<LuminarFlagShow>().invert = true;
                locket.SetParent(holder.transform, true);
                var go = new GameObject("Look: the dust between the tombs"); go.transform.SetParent(cata, false); go.transform.position = at + new Vector3(0.6f, 0, 0);
                var p = go.AddComponent<LuminarUsePoint>(); p.action = LuminarUsePoint.ActionKind.Talk; p.verb = "Look at"; p.label = "something glinting in the dust"; p.speaker = "In the dust"; p.reach = 1.8f;
                p.lines = new[] { "Something glints in the dust between two of the old kings' tombs. A little silver locket on a broken chain, like a hundred other trinkets the scavengers have dropped down here.", "(It isn't yours to take.)" };
                var ft = go.AddComponent<LuminarFlagTalk>(); ft.place = "Hellgate"; p.flagTalk = ft;
                ft.stages = new[] {
                    new LuminarTalkStage { need = new[] { "hg:locket:asked", "!hg:locket:found" }, set = "hg:locket:found", toast = "Tabitha's locket. Take it back to Rook in the West Camp.",
                        lines = new[] { "In the dust between two of the old kings' tombs: a little silver locket on a broken chain. “Tabitha” on the front; on the back, one word: “Arise.”", "(You take it, for Rook.)" } },
                    new LuminarTalkStage { need = new[] { "hg:locket:found" }, lines = new[] { "The old kings sleep on in their tombs. You've already found what you came for." } } };
                cPoints.Add(p);
            }
            // the king's coffer, under a fallen slab
            {
                Vector3 at = new Vector3(4.6f, 0, D - 2.2f);
                CB("Fallen Slab", at.x - 1.2f, 0f, at.z - 0.2f, at.x + 1.2f, 0.35f, at.z + 0.9f, cStone, false);
                var ch = MakeChest("hgv-coffer", LuminarChest.Contents.Gold, at + new Vector3(0, 0, -0.9f), 180f, 40);
                ch.dungeon = "hgvault";
                ch.lines = new[] { "An iron-bound coffer, overlooked by every scavenger in Hellgate because it was under a fallen slab. Old coin of the city.", "On the lid: “For the poor of the city.” Perhaps some of it should go back to them." };
            }
            Tablet(new Vector3(0, 0, D - 0.4f), 180f, "Over the undercroft's far wall", "Ten kings of the city of the gate, and every one laid his crown down at the foot of the cross.", "“The elders… cast their crowns before the throne.” (Revelation 4:10)");
        }
        else
        {
            // shelves of stone down both walls, scroll-cases, a reading table in the middle with the chronicle's last tablet
            for (float z = 2.5f; z < D - 2f; z += 3.2f)
                foreach (int s in new[] { -1, 1 })
                {
                    float x = s * (HW - 0.6f);
                    CB("Stone Shelves", x - 0.55f, 0f, z - 1.2f, x + 0.55f, 4.2f, z + 1.2f, cStone);
                    for (int k = 0; k < 5; k++)
                    {
                        var row = Solid("Scrolls and Codices", cata, new Vector3(x - s * 0.6f, 0.5f + k * 0.8f, z), new Vector3(0.12f, 0.4f, 2.1f), Quaternion.identity, (k + (int)z) % 3 == 0 ? leather : vellum);
                        Object.DestroyImmediate(row.GetComponent<Collider>());
                    }
                }
            Vector3 tableAt = new Vector3(0, 0, D / 2);
            CB("Reading Table", -1.4f, 0f, tableAt.z - 0.8f, 1.4f, 0.85f, tableAt.z + 0.8f, cWood);
            foreach (int s in new[] { -1, 1 }) CB("Reading Bench", -1.2f, 0f, tableAt.z + s * 1.4f - 0.25f, 1.2f, 0.45f, tableAt.z + s * 1.4f + 0.25f, cWood);
            { var tab = Solid("The Chronicle's Last Tablet", cata, tableAt + new Vector3(0, 0.9f, 0), new Vector3(0.8f, 0.08f, 0.55f), Quaternion.identity, Matte("Chronicle Slate", new Color(0.54f, 0.52f, 0.48f))); Object.DestroyImmediate(tab.GetComponent<Collider>()); }
            var go = new GameObject("Read: the chronicle of Hellgate"); go.transform.SetParent(cata, false); go.transform.position = tableAt + new Vector3(0, 0, -1.1f);
            var p = go.AddComponent<LuminarUsePoint>(); p.action = LuminarUsePoint.ActionKind.Talk; p.verb = "Read"; p.label = "a stone tablet on the reading table"; p.speaker = "The chronicle of Hellgate"; p.reach = 1.9f;
            var ft = go.AddComponent<LuminarFlagTalk>(); ft.place = "Hellgate"; p.flagTalk = ft;
            string[] chron = { "A stone tablet, the last entry of the city's chronicle, cut in a hurried hand:",
                "“In the days of the ten circles the city said in its heart, I will ascend; I will exalt my throne above the stars. And the gates were opened to him who promised it, and he sat upon the throne, and the city fell.”",
                "Below it, scratched later and deeper: “How art thou fallen from heaven, O Lucifer, son of the morning!” (Isaiah 14:12)" };
            ft.stages = new[] { new LuminarTalkStage { need = new[] { "!hg:chronicle" }, set = "hg:chronicle", lines = chron,
                journal = "In the Deep Archive under Hellgate I read the last entry of the city's chronicle: the city wanted to ascend above the stars, and opened its gates to the one who promised it. “Pride goeth before destruction.” (Proverbs 16:18)" } };
            p.lines = chron;
            cPoints.Add(p);
            var ch = MakeChest("hgv-scribe", LuminarChest.Contents.Potion, new Vector3(HW - 2.2f, 0, D - 2.0f), 270f, 0);
            ch.dungeon = "hgvault";
            ch.lines = new[] { "A scribe's chest: quills, a dried-up ink pot, and a stoppered flask of a healer's draught, still good." };
            var ch2 = MakeChest("hgv-scribe2", LuminarChest.Contents.Potion, new Vector3(-HW + 2.2f, 0, D - 2.0f), 90f, 0);
            ch2.dungeon = "hgvault";
            Tablet(new Vector3(0, 0, D - 0.4f), 180f, "Over the archive's door, inside", "WHAT IS WRITTEN REMAINS.", "“Heaven and earth shall pass away, but my words shall not pass away.” (Matthew 24:35)");
        }

        LuminarKnight knight = MakeKnight(new Vector3(0, 0.05f, 1.2f));
        knight.enemy = null; knight.showDebugHud = false;
        var interactor = knight.gameObject.AddComponent<LuminarInteractor>();
        interactor.walls = 1 << cWall;
        knight.interactions = interactor;
        interactor.points = cPoints.ToArray();
        knight.orbit.distance = 4.2f; knight.orbit.pivotHeight = 1.55f; knight.orbit.shoulder = 0.55f;
        new GameObject("Luminar Game (save)").AddComponent<LuminarGame>();
        BuildHud(knight, interactor, null);
        Save(scene, kings ? HellUndercroftScene : HellArchiveScene);
    }

    // the cistern by Hellgate's Great Gate: Wren's clean water (her errand: the skin filled here, taken to her)
    static LuminarUsePoint CisternPoint(Transform parent, Vector3 c)
    {
        var go = new GameObject("The Cistern (draw water)"); go.transform.SetParent(parent, false); go.transform.position = c + new Vector3(0, 0, 1.8f);
        var p = go.AddComponent<LuminarUsePoint>(); p.action = LuminarUsePoint.ActionKind.Talk; p.verb = "Look at"; p.label = "the cistern by the Great Gate"; p.speaker = "The cistern"; p.reach = 2.2f;
        p.lines = new[] { "An old cistern under a stone lid, a bucket on a chain. The water is cold, and clean: the only clean water in Hellgate." };
        var ft = go.AddComponent<LuminarFlagTalk>(); ft.place = "Hellgate"; p.flagTalk = ft;
        ft.stages = new[] { new LuminarTalkStage { need = new[] { "hg:water:asked", "!hg:water:got" }, set = "hg:water:got", toast = "A skin of clean, cold water. Take it to Wren in the East Camp.",
            lines = new[] { "You let the bucket down on its chain and draw it up brimming, and fill a skin with clean, cold water." } } };
        return p;
    }
}
