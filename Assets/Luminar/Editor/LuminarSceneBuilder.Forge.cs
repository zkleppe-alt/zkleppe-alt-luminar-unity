using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Menu 34: a scene of its own to try the forge in, without playing to the end of the story: the smithy with its anvil and straw man,
// and three demons of different strength beyond it to try a sword on. The knight starts with gold for the stall. Nothing here is part of
// the world, and it has no save of its own.
public static partial class LuminarSceneBuilder
{
    [MenuItem("Luminar/34. Build the Forge Test (an anvil, a straw man, three demons)", priority = 34)]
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
            MakeClaw(new Vector3(-14f, 0, -26f), 55, 3, "Hound (test)"), MakeClaw(new Vector3(-12f, 0, -28f), 55, 3, "Hound (test)"), MakeClaw(new Vector3(14f, 0, -18f), 55, 3, "Gorger (test)") };
        Wire(knight, claws, wallLayer);
        knight.showDebugHud = false; knight.gold = 400;
        var interactor = knight.gameObject.AddComponent<LuminarInteractor>();
        interactor.walls = 1 << wallLayer; interactor.points = new[] { use }; knight.interactions = interactor;
        knight.gameObject.AddComponent<LuminarFallGuard>(); knight.orbit.distance = 5.2f;
        BuildHud(knight, interactor, null, mockupLayout: true, questTitle: "The forge (test)", questStep: "E at the anvil. Make a sword, equip it, try it on the straw man, then on the demons behind you.");
        Save(scene, "ForgeTest");
    }
}
