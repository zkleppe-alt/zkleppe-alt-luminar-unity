using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Menu 34: a scene of its own to try the forge in, without playing to the end of the story: the smithy with its anvil and straw man,
// and three demons of different strength beyond it to try a sword on. The knight starts with gold for the stall. Nothing here is part of
// the world, and it has no save of its own.
public static partial class LuminarSceneBuilder
{
    [MenuItem("Luminar/34. Build the Forge Test (an anvil, a straw man, demons, the cult, the Iron Wraith, Sir Joshua)", priority = 34)]
    public static void BuildForgeTest()
    {
        if (!TmpReady()) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        int wallLayer = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        AfternoonLight();
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground"; ground.transform.localScale = new Vector3(8, 1, 8); ground.GetComponent<Renderer>().sharedMaterial = Matte("Look Grass", Grass);

        // the smithy is built from Resources/Homestead when the scene starts (LuminarForgeYard); its marker is here so it can be moved
        var shop = new GameObject("Smithy"); shop.transform.position = new Vector3(0, 0, 4f); shop.transform.rotation = Quaternion.Euler(0, 180f, 0);
        var station = shop.AddComponent<LuminarForgeStation>(); station.anvil = new Vector3(-0.7f, 1.1f, 0.3f); shop.AddComponent<LuminarForgeYard>();
        var mark = new GameObject("Anvil (use)"); mark.transform.SetParent(shop.transform, false); mark.transform.localPosition = new Vector3(-0.7f, 0, 0.3f);
        var use = mark.AddComponent<LuminarUsePoint>(); use.action = LuminarUsePoint.ActionKind.Forge; use.label = "the forge"; use.forge = station; use.reach = 1.9f;

        LuminarKnight knight = MakeKnight(new Vector3(0, 0, -5f));
        var claws = new[] { MakeClaw(new Vector3(-7f, 0, -16f), 60, 2, "Raker (test)"), MakeClaw(new Vector3(0, 0, -22f), 70, 3, "Shield-bearer (test)"), MakeClaw(new Vector3(7f, 0, -28f), 200, 4, "Ogre (test)"),
            MakeClaw(new Vector3(-14f, 0, -26f), 55, 3, "Hound (test)"), MakeClaw(new Vector3(-12f, 0, -28f), 55, 3, "Hound (test)"), MakeClaw(new Vector3(14f, 0, -18f), 55, 3, "Gorger (test)"),
            // the cult, off to his left (Zak, Dec 2026): two Thralls, then a Raider, then the High Priest and his guard
            MakeClaw(new Vector3(-24f, 0, 6f), 56, 3, "Thrall (test)"), MakeClaw(new Vector3(-26f, 0, 1f), 56, 3, "Thrall (test)"), MakeClaw(new Vector3(-34f, 0, 5f), 56, 3, "Raider (test)"), MakeClaw(new Vector3(-37f, 0, 16f), 60, 4, "High Priest (test)"), MakeClaw(new Vector3(-32f, 0, 17f), 56, 3, "Thrall (test)"),
            // the guardian, off to his right in a ring of stones: it rises when he steps inside
            MakeClaw(new Vector3(30f, 0, 4f), 1150, 4, "Iron Wraith (test)") };
        var ringStone = Matte("Look Stone", new Color(0.52f, 0.51f, 0.49f)); for (int i = 0; i < 28; i++) { float a = i * Mathf.PI / 14f; GameObject st = GameObject.CreatePrimitive(PrimitiveType.Cube); st.name = "Ring stone"; st.transform.position = new Vector3(30f + Mathf.Sin(a) * 11.3f, 0.18f, 4f + Mathf.Cos(a) * 11.3f); st.transform.rotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg + i * 37 % 11 - 5, 0f); st.transform.localScale = new Vector3(1.5f, 0.42f + 0.1f * (i % 3), 0.6f); st.GetComponent<Renderer>().sharedMaterial = ringStone; }
        void Sign(Vector3 at, float yaw, bool ground) { var sg = new GameObject(ground ? "Cult Mark" : "Cult Banner"); sg.transform.position = at; sg.transform.rotation = Quaternion.Euler(0, yaw, 0); sg.AddComponent<LuminarCultSign>().ground = ground; }
        Sign(new Vector3(-37f, 0, 0f), 90f, false); Sign(new Vector3(-37.5f, 0, 9f), 90f, false); Sign(new Vector3(-31f, 0, 9f), 90f, true);
        GameObject joshua = Npc("Sir Joshua", new Vector3(5f, 0, -3f), null, 1f, "kin"); joshua.transform.rotation = Quaternion.Euler(0, 215f, 0);
        Wire(knight, claws, wallLayer);
        knight.showDebugHud = false; knight.gold = 400;
        var interactor = knight.gameObject.AddComponent<LuminarInteractor>();
        interactor.walls = 1 << wallLayer; interactor.points = new[] { use }; knight.interactions = interactor;
        knight.gameObject.AddComponent<LuminarForgeTrial>();   // N: the great weapons, one after another (this scene only)
        knight.gameObject.AddComponent<LuminarFallGuard>(); knight.orbit.distance = 5.2f;
        BuildHud(knight, interactor, null, mockupLayout: true, questTitle: "The forge (test)", questStep: "N puts the next legendary weapon in your hand. E at the anvil: make a sword, equip it, try it on the straw man, then on the demons behind you, the cult to the left, or the Iron Wraith in the ring of stones to the right. R fixes your eyes on a foe; flick the mouse for the next. I, then Gear: change the look of your armor.");
        Save(scene, "ForgeTest");
    }
}
