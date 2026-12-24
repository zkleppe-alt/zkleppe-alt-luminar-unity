using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Menu 18: the Crystal Mine, the Crystalpeak brothers' small mine in the west cliff (chapter 6, a side dungeon).
//
// Zak, Dec 2026: "drop the mining stuff (that's more Ironhold), unless we have a small mine shaft to explore in the side of
// the mountain that the monks up top use to sell for resources at the markets."
//
// Small, and quiet: a working mine kept by a few brothers, not Ironhold's great workings. Granite, blue crystal in the
// walls, the brothers' timber and rails. Since they broke into the geode at the bottom something has crept up out of it,
// and Brother Cyprian has stopped working past the Cutting.
//
//   the Adit Foot (y 0; daylight; back up to Crystalpeak)
//   -> the Brothers' Drift, down to the Cutting (y -3): where the brothers work. Sacks of crystal for the Stair, the
//      tally slate, the pick rack, a prayer niche and fire (rest). Two demons.
//        north-east, a black crack (the lantern): the Collapsed Seam, the brothers' savings.
//      west: the Old Heading to the Old Stope (a tall worked-out chamber): a ladder to the scaffold (a potion), and from
//            its end a crook vault to the high ledge under the crystal roof (gold).
//      east: down to the Flooded Gallery (a spring broke in): a ledge, and on the bottom, glowing, the brothers' tithe-box.
//      north: the Deep Vein, down to the Geode (y -9): a cave of great crystals, three demons. Clear it and the slab at
//             its back slides down: the Heart of the Vein, the one great crystal the brothers would not cut.
// State keeps in the save (mine6:* flags).
public static partial class LuminarSceneBuilder
{
    public const string CrystalMineArrive = "Mine Adit Foot";

    // a cluster of crystal: a few long six-sided-looking prisms leaning out of one root, glowing, with a little blue light
    static void CrystalCluster(Vector3 root, Vector3 outward, float size, int seed, Material glow, bool light = true, bool solid = false)
    {
        var rnd = new System.Random(seed);
        float R() => (float)rnd.NextDouble();
        Quaternion baseRot = Quaternion.FromToRotation(Vector3.up, outward.normalized);
        int n = 3 + rnd.Next(3);
        for (int i = 0; i < n; i++)
        {
            float len = size * (0.6f + R() * 0.8f), wid = size * (0.14f + R() * 0.1f);
            Quaternion q = baseRot * Quaternion.Euler((R() - 0.5f) * 50f, R() * 360f, (R() - 0.5f) * 50f);
            var p = Solid("Crystal", cata, root + q * Vector3.up * (len / 2 - 0.1f), new Vector3(wid, len, wid), q * Quaternion.Euler(0, 45, 0), glow, solid ? cWall : -1);
            if (!solid) Object.DestroyImmediate(p.GetComponent<Collider>());
        }
        if (!light) return;
        var l = new GameObject("Crystal Light").AddComponent<Light>();
        l.transform.SetParent(cata, false); l.transform.position = root + outward.normalized * (size * 0.8f);
        l.type = LightType.Point; l.range = 3f + size * 3f; l.intensity = 0.9f; l.color = new Color(0.55f, 0.82f, 1f); l.shadows = LightShadows.None;
    }

    // a sack of cut crystal, tied, waiting to go down the Stair
    static void CrystalSack(Vector3 at, float yaw, Material sack, Material glow)
    {
        var s = Solid("Sack of Crystal", cata, at + Vector3.up * 0.35f, new Vector3(0.6f, 0.7f, 0.5f), Quaternion.Euler(0, yaw, 0), sack);
        Object.DestroyImmediate(s.GetComponent<Collider>());
        var t = Solid("Crystal (in the neck)", cata, at + Vector3.up * 0.75f, new Vector3(0.16f, 0.22f, 0.16f), Quaternion.Euler(10, yaw + 45, 0), glow);
        Object.DestroyImmediate(t.GetComponent<Collider>());
    }

    [MenuItem("Luminar/18. Build the Crystal Mine (Crystalpeak's brothers)", priority = 18)]
    public static void BuildCrystalMine()
    {
        if (!TmpReady()) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Cata = "mine6";
        cWall = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var sun = GameObject.Find("Directional Light"); if (sun != null) Object.DestroyImmediate(sun);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.07f, 0.08f, 0.10f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential; RenderSettings.fogDensity = 0.028f;
        RenderSettings.fogColor = new Color(0.03f, 0.045f, 0.06f);
        var cam = Camera.main; if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.02f, 0.03f, 0.04f); }

        cata = new GameObject("The Crystal Mine").transform;
        mRock = Matte("Crystal Mine Rock", new Color(0.40f, 0.41f, 0.44f));
        mRockFloor = Matte("Crystal Mine Floor", new Color(0.29f, 0.30f, 0.32f));
        mRockDark = Matte("Crystal Mine Roof", new Color(0.15f, 0.16f, 0.18f));
        cBone = Matte("Yard Bone", new Color(0.86f, 0.82f, 0.70f));
        cMoss = Matte("Cata Moss", new Color(0.25f, 0.33f, 0.20f));
        cWood = Matte("Mine Timber (larch)", new Color(0.45f, 0.33f, 0.21f));
        cIron = Mat("Village Iron", new Color(0.30f, 0.30f, 0.32f));
        cGold = Mat("Knight Gold", new Color(0.83f, 0.66f, 0.29f));
        Material crystal = Glow("Crystal Blue", new Color(0.55f, 0.85f, 1f), 1.6f);
        Material crystalDim = Glow("Crystal Blue (dim)", new Color(0.45f, 0.70f, 0.95f), 0.7f);
        Material sack = Matte("Sacking", new Color(0.62f, 0.52f, 0.36f));
        Material clay = Matte("Yard Clay", new Color(0.70f, 0.42f, 0.28f));
        cPoints = new List<LuminarUsePoint>();
        cRooms = new List<LuminarDungeonMap.Room>();
        var geodeDemons = new List<LuminarClaw>();
        var other = new List<LuminarClaw>();
        UseMine();

        // ----- the Adit Foot: daylight behind you, the rails running in -----
        CRoom("The Adit Foot", -3f, -8f, 3f, 0f, 0f, 4.2f, gaps: new[] { new Gap('N', 0f, 3.2f, 3.4f) });
        var daylight = new GameObject("Daylight from the adit").AddComponent<Light>();
        daylight.transform.SetParent(cata, false); daylight.transform.position = new Vector3(0, 3.4f, -8.4f); daylight.transform.rotation = Quaternion.Euler(25, 0, 0);
        daylight.type = LightType.Spot; daylight.range = 14f; daylight.spotAngle = 60f; daylight.intensity = 2.6f; daylight.color = new Color(0.92f, 0.96f, 1f);
        CB("Daylight (the mouth)", -1.6f, 0f, -8.05f, 1.6f, 3.2f, -7.95f, Glow("Mine Mouth Daylight", new Color(0.85f, 0.92f, 1f), 1.4f), false);
        var up = new GameObject("Up to Crystalpeak"); up.transform.SetParent(cata, false); up.transform.position = new Vector3(0f, 0f, -7f);
        var upPoint = up.AddComponent<LuminarUsePoint>();
        upPoint.action = LuminarUsePoint.ActionKind.Enter; upPoint.label = "Crystalpeak (out into the daylight)"; upPoint.scene = "LuminarWorld"; upPoint.arriveAt = "Crystal Mine Mouth"; upPoint.reach = 2f;
        cPoints.Add(upPoint);
        var arrive = new GameObject(CrystalMineArrive); arrive.transform.SetParent(cata, false); arrive.transform.position = new Vector3(0, 0.1f, -5f);
        Tablet(new Vector3(-2.4f, 0f, -2.5f), 90f, "a board on the first prop, the letters cut neatly",
            "THE BROTHERS' MINE. TAKE ONLY WHAT IS GIVEN. LEAVE A LAMP BURNING FOR THE NEXT MAN.",
            "“In all labour there is profit.” (Proverbs 14:23)");
        Rails(new Vector3(0, 0, -6.5f), new Vector3(0, 0, 0));
        MineLamp(new Vector3(2.4f, 3.2f, -1.2f));
        for (int i = 0; i < 3; i++) CrystalSack(new Vector3(-2.2f + i * 0.7f, 0f, -7.3f), 20f * i, sack, crystal);

        // ----- the Brothers' Drift: down, 24 m -----
        Drift("The Brothers' Drift", new Vector3(0, 0, 0), new Vector3(0, -3f, 24f), 3.2f, 3.4f);
        CrystalCluster(new Vector3(-1.95f, -0.6f, 12f), new Vector3(1, 0.3f, 0), 0.5f, 1, crystalDim, false);
        CrystalCluster(new Vector3(1.95f, -1.4f, 18f), new Vector3(-1, 0.2f, 0), 0.6f, 2, crystalDim);

        // ----- the Cutting: where the brothers work -----
        CRoom("The Cutting", -7f, 24f, 7f, 38f, -3f, 6f, gaps: new[] {
            new Gap('S', 0f, 3.2f, 3.4f), new Gap('N', 0f, 3.4f, 3.4f), new Gap('N', 5f, 1.6f, 2.2f), new Gap('W', 31f, 3f, 3.2f), new Gap('E', 31f, 3f, 3.2f) });
        // the face: a seam of crystal along the east wall, half cut
        for (int i = 0; i < 4; i++) CrystalCluster(new Vector3(6.95f, -1.2f + (i % 2) * 1.4f, 25.5f + i * 1.0f), new Vector3(-1, 0.1f * i, 0), 0.7f, 10 + i, crystal, i % 2 == 0);
        for (int i = 0; i < 3; i++) CrystalCluster(new Vector3(6.95f, -0.8f + (i % 2) * 1.6f, 34.2f + i * 1.2f), new Vector3(-1, 0.2f, 0.1f * i), 0.6f, 20 + i, crystal, i == 1);
        CB("Cutting Bench", -6.6f, -3f, 25.2f, -4.4f, -2.2f, 26.2f, cWood);
        foreach (var (x, z) in new[] { (-4.9f, 25.7f), (-5.6f, 25.6f) }) { var c = Solid("Cut Crystal (on the bench)", cata, new Vector3(x, -2.05f, z), new Vector3(0.14f, 0.3f, 0.14f), Quaternion.Euler(15, 30, 0), crystal); Object.DestroyImmediate(c.GetComponent<Collider>()); }
        CB("Pick Rack", -6.95f, -3f, 28.2f, -6.75f, -1.4f, 30.2f, cWood);
        for (int i = 0; i < 4; i++) { var p = Solid("Pick (on the rack)", cata, new Vector3(-6.6f, -2.0f, 28.5f + i * 0.45f), new Vector3(0.06f, 1.1f, 0.06f), Quaternion.Euler(0, 0, 8), cWood); Object.DestroyImmediate(p.GetComponent<Collider>()); }
        for (int i = 0; i < 5; i++) CrystalSack(new Vector3(-6.2f + (i % 3) * 0.7f, -3f, 36.6f - (i / 3) * 0.7f), 35f * i, sack, crystal);
        Tablet(new Vector3(-6.5f, -3f, 33.5f), 90f, "the brothers' tally slate",
            "Sacks to the Stair this month: XI. To Dusthaven: VII. To the pilgrims' beds: IV. To the poor at Ironhold gate: IV.",
            "And at the bottom, in Brother Cyprian's hand, freshly: “No one past the Cutting until it is dealt with. We broke into the geode and something has come up out of it.”");
        Tablet(new Vector3(-2.4f, -3f, 37.6f), 180f, "cut into the rock over the prayer niche",
            "“Surely there is a vein for the silver, and a place for gold where they fine it… But where shall wisdom be found?”",
            "“Behold, the fear of the Lord, that is wisdom; and to depart from evil is understanding.” (Job 28:1, 12, 28)");
        MakeBrazier(cata, new Vector3(-4.2f, -3f, 37.2f), true, 0f, "the brothers' fire", cPoints);
        var restGo = new GameObject("Rest Here"); restGo.transform.SetParent(cata, false); restGo.transform.position = new Vector3(-4.2f, -3f, 35.6f);
        var rest = restGo.AddComponent<LuminarUsePoint>();
        rest.action = LuminarUsePoint.ActionKind.Rest; rest.label = "the brothers' fire"; rest.reach = 2f;
        rest.lines = new[] { "You sit by the brothers' fire. The crystal in the walls takes the firelight and gives it back, blue.", "Below, through the stone, something scrapes, and is still." };
        cPoints.Add(rest);
        OreCart(new Vector3(2.4f, -3f, 27f), 0f);
        { var load = Solid("Crystal (in the cart)", cata, new Vector3(2.4f, -2.2f, 27f), new Vector3(0.8f, 0.25f, 1.1f), Quaternion.identity, crystal); Object.DestroyImmediate(load.GetComponent<Collider>()); }
        MakeCarryable(cata, new Vector3(5.6f, -3f, 24.8f), "pot", false, clay, cPoints, gold: 5);
        MineLamp(new Vector3(-6.4f, 2.2f, 26f)); MineLamp(new Vector3(6.4f, 2.2f, 37f));
        Fiend(new Vector3(-2f, -3f, 31f), 48, 6, "Claw (the Cutting)", other);
        Fiend(new Vector3(3f, -3f, 34f), 48, 6, "Claw (the Cutting)", other);

        // the Collapsed Seam, through a black crack in the north wall (the lantern)
        var dark = CB("Darkness", 4.2f, -3f, 38.0f, 5.8f, -0.8f, 38.45f, Matte("Cata Pitch Dark", new Color(0.005f, 0.005f, 0.005f)));
        dark.isStatic = false;
        CRoom("The Collapsed Seam", 3.6f, 38.5f, 6.6f, 43f, -3f, 2.4f, skip: "S", onMap: false);
        Rubble(new Vector3(5.6f, -3f, 42.2f), 0.6f, 6, 61);
        MakeChest("seam-gold", LuminarChest.Contents.Gold, new Vector3(4.6f, -3f, 41.6f), 180f, 90).lines = new[] { "The brothers' savings, in a tin under a fallen prop: coins from every market down the Stair.", "Under them, a note: “For the day the roof comes in. The Lord will provide; this is in case He means us to.”" };
        CrystalCluster(new Vector3(6.55f, -2.0f, 40f), new Vector3(-1, 0.1f, 0), 0.5f, 62, crystal);
        ToolGate("seam-dark", "lantern", "A crack black as pitch", new Vector3(5f, -3f, 36.8f), new[] { dark }, new GameObject[0],
            new[] { "Through the crack the dark is total. Your torch shows the edge of the rock and nothing past it.", "A better light might push into it." },
            new[] { "The lantern burns clean and white. Behind the crack, a short seam, half fallen in." });

        // ----- west: the Old Heading to the Old Stope -----
        Drift("The Old Heading", new Vector3(-7f, -3f, 31f), new Vector3(-20f, -3f, 31f), 3f, 3.2f, rails: false);
        CRoom("The Old Stope", -32f, 25f, -20f, 37f, -3f, 12f, gaps: new[] { new Gap('E', 31f, 3f, 3.2f) });
        CB("Scaffold Deck", -32f, 0.4f, 25f, -28f, 0.8f, 37f, cWood);
        for (float z = 26f; z < 37f; z += 3.5f) foreach (float x in new[] { -31.5f, -28.4f }) CB("Scaffold Post", x - 0.12f, -3f, z - 0.12f, x + 0.12f, 0.4f, z + 0.12f, cWood);
        var stopeLadder = CB("Scaffold Ladder", -28f, -3f, 33.5f, -27.88f, 0.8f, 34.3f, cWood);
        stopeLadder.AddComponent<LuminarClimbable>().ladder = true;
        MakeChest("stope-potion", LuminarChest.Contents.Potion, new Vector3(-31f, 0.8f, 35.6f), 90f);
        CB("High Ledge", -23f, 2.0f, 25f, -20f, 2.4f, 31f, cWood);
        for (float z = 25.5f; z < 31f; z += 2.5f) CB("High Ledge Post", -21.6f, -3f, z - 0.12f, -21.36f, 2.0f, z + 0.12f, cWood);
        CrookMark(new Vector3(-28.4f, 0.8f, 28.8f), 90f);
        MakeChest("stope-gold", LuminarChest.Contents.Gold, new Vector3(-21.4f, 2.4f, 27f), -90f, 70);
        Tablet(new Vector3(-26f, -3f, 36.5f), 180f, "scratched into a pit-prop",
            "The first brothers cut upward here, after the crystal in the roof, until the roof was too high for any ladder.",
            "The ledge under the crystal we reached with a crook and a leap. Brother Barnabas could do it with the Psalter in his other hand.");
        for (int i = 0; i < 6; i++) CrystalCluster(new Vector3(-30f + i * 1.8f, 8.95f, 27f + (i % 3) * 3.5f), Vector3.down, 0.9f, 30 + i, crystal, i % 2 == 0);
        Rubble(new Vector3(-24f, -3f, 36f), 1.0f, 6, 33);
        MineLamp(new Vector3(-29f, 3.4f, 31f));
        Fiend(new Vector3(-25f, -3f, 29f), 48, 6, "Claw (the Old Stope)", other);

        // ----- east: down to the Flooded Gallery (a spring broke in; the tithe-box on the bottom) -----
        Drift("The Wet Heading", new Vector3(7f, -3f, 31f), new Vector3(18f, -5f, 31f), 3f, 3.2f, rails: false);
        CRoom("The Flooded Gallery", 18f, 25f, 30f, 37f, -8f, 7f, gaps: new[] { new Gap('W', 31f, 3f, 3.2f, 3f) });
        CB("Gallery Ledge", 18f, -8f, 27f, 21.5f, -5f, 35f, cFloor);
        var water = GameObject.CreatePrimitive(PrimitiveType.Cube);
        water.name = "Gallery Water"; water.transform.SetParent(cata, false);
        water.transform.position = new Vector3(25.75f, -5.42f, 31f); water.transform.localScale = new Vector3(8.5f, 0.04f, 12f);
        Object.DestroyImmediate(water.GetComponent<BoxCollider>());
        water.GetComponent<Renderer>().sharedMaterial = WaterMat("Crystal Mine Water", new Color(0.18f, 0.32f, 0.40f));
        var pool = water.AddComponent<LuminarWaterBody>(); pool.kind = LuminarWaterBody.Kind.Box; pool.level = -5.4f; pool.size = new Vector3(8.5f, 0f, 12f);
        for (int i = 0; i < 5; i++) CrystalCluster(new Vector3(23f + (i % 3) * 2.5f, -8f, 26.5f + i * 2.2f), Vector3.up, 0.8f, 40 + i, crystal, i % 2 == 0);
        MakeChest("tithe-box", LuminarChest.Contents.Gold, new Vector3(28.4f, -8f, 34.5f), -90f, 120, underwater: true).lines = new[] {
            "The brothers' tithe-box, iron-bound, lost when the spring broke in. Through the slot: coins, and a folded paper.",
            "“A tenth of every sack, for the widows at the foot of the Stair.” The brothers will be glad to know it's safe; take what you need on the road, and the Lord sees the rest." };
        var glint = new GameObject("Glint").AddComponent<Light>();
        glint.transform.SetParent(cata, false); glint.transform.position = new Vector3(27.8f, -6.8f, 34.5f);
        glint.type = LightType.Point; glint.range = 3f; glint.intensity = 1.5f; glint.color = new Color(1f, 0.85f, 0.45f);
        Tablet(new Vector3(20.8f, -5f, 34.6f), 180f, "chalked on the ledge wall",
            "SPRING IN. TITHE-BOX GONE UNDER. Water too cold for old men; leave it for the thaw.");
        MineLamp(new Vector3(18.6f, -1.6f, 28f));

        // ----- north: the Deep Vein, down to the Geode -----
        Drift("The Deep Vein", new Vector3(0, -3f, 38f), new Vector3(0, -9f, 62f), 3.4f, 3.4f);
        CrystalCluster(new Vector3(-2.05f, -6.2f, 50f), new Vector3(1, 0.2f, 0), 0.7f, 50, crystal);
        CrystalCluster(new Vector3(2.05f, -7.4f, 56f), new Vector3(-1, 0.3f, 0), 0.8f, 51, crystal);
        CRoom("The Geode", -10f, 62f, 10f, 80f, -9f, 10f, gaps: new[] { new Gap('S', 0f, 3.4f, 3.4f), new Gap('N', 0f, 2.6f, 3f) });
        // crystal everywhere: up from the floor, down from the roof, out of the walls
        var rndG = new System.Random(77);
        for (int i = 0; i < 14; i++)
        {
            float x = -8.5f + (float)rndG.NextDouble() * 17f, z = 64f + (float)rndG.NextDouble() * 14f;
            if (Mathf.Abs(x) < 3f && (z < 67f || z > 76f)) continue;   // keep the way in and the slab clear
            CrystalCluster(new Vector3(x, -9f, z), Vector3.up + new Vector3(x * 0.03f, 0, 0), 1.1f + (float)rndG.NextDouble() * 0.9f, 100 + i, crystal, i % 3 == 0, true);
        }
        for (int i = 0; i < 10; i++)
            CrystalCluster(new Vector3(-8f + i * 1.8f, 0.95f, 64f + (i % 4) * 4f), Vector3.down, 1.2f, 120 + i, crystalDim, i % 3 == 1);
        for (int i = 0; i < 6; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            CrystalCluster(new Vector3(side * 9.95f, -6f + (i % 3), 65f + i * 2.4f), new Vector3(-side, 0.3f, 0), 1.0f, 140 + i, crystal, false);
        }
        var geodeLight = new GameObject("Geode Glow").AddComponent<Light>();
        geodeLight.transform.SetParent(cata, false); geodeLight.transform.position = new Vector3(0, -3f, 71f);
        geodeLight.type = LightType.Point; geodeLight.range = 22f; geodeLight.intensity = 0.8f; geodeLight.color = new Color(0.5f, 0.78f, 1f);
        Tablet(new Vector3(-2.8f, -9f, 63f), 0f, "a brother's mark at the breakthrough",
            "We broke through here at Candlemas, and stood a long time and said nothing.",
            "“All things were made by him; and without him was not any thing made that was made.” (John 1:3)");
        Fiend(new Vector3(-4f, -9f, 70f), 55, 7, "Claw (the Geode)", geodeDemons);
        Fiend(new Vector3(4f, -9f, 72f), 55, 7, "Claw (the Geode)", geodeDemons);
        Fiend(new Vector3(0f, -9f, 76f), 70, 7, "Crystal-eater", geodeDemons);
        var geodeClear = new GameObject("Geode Demons (clear)").AddComponent<LuminarRoomClear>();
        geodeClear.transform.SetParent(cata, false);
        geodeClear.dungeon = Cata; geodeClear.id = "geode"; geodeClear.claws = geodeDemons.ToArray();
        geodeClear.message = "The geode falls quiet; the crystal rings faintly, like a struck glass. At its back, the slab grinds down.";
        SlideDoor("The Slab", new Vector3(0f, -9f, 80.25f), true, 2.6f, 3f, "", geodeClear);

        // ----- the Heart of the Vein: the one crystal the brothers would not cut -----
        CRoom("The Heart of the Vein", -3.5f, 80.5f, 3.5f, 88f, -9f, 5f, skip: "S");
        Solid("The Heart Crystal", cata, new Vector3(0, -7.2f, 85.5f), new Vector3(1.1f, 3.6f, 1.1f), Quaternion.Euler(0, 45, 4), Glow("Heart Crystal", new Color(0.75f, 0.92f, 1f), 2.6f));
        CrystalCluster(new Vector3(0, -9f, 85.5f), Vector3.up, 1.3f, 160, crystal);
        Tablet(new Vector3(-2.6f, -9f, 83f), 90f, "cut beneath the great crystal, by the first abbot",
            "This one we leave. Let every brother who comes down here see that not everything is for selling.",
            "“Lay not up for yourselves treasures upon earth… but lay up for yourselves treasures in heaven.” (Matthew 6:19–20)");
        MakeChest("heart-potion", LuminarChest.Contents.Potion, new Vector3(2.4f, -9f, 83.5f), -90f).lines = new[] { "A flask of the brothers' herb-water, left as an offering under the great crystal.", "It will mend a good deal of hurt." };
        MakeCarryable(cata, new Vector3(-2.8f, -9f, 87.2f), "pot", false, clay, cPoints, gold: 20);

        // ===== the knight, the save, the map =====
        LuminarKnight knight = MakeKnight(new Vector3(0, 0.05f, -5f));
        var allClaws = new List<LuminarClaw>(geodeDemons); allClaws.AddRange(other);
        Wire(knight, allClaws, cWall);
        knight.enemy = null;
        knight.showDebugHud = false;
        var interactor = knight.gameObject.AddComponent<LuminarInteractor>();
        interactor.walls = 1 << cWall;
        AddSeats(cata, cPoints);
        interactor.points = cPoints.ToArray();
        knight.interactions = interactor;
        knight.gameObject.AddComponent<LuminarFallGuard>();
        knight.orbit.distance = 4.2f; knight.orbit.pivotHeight = 1.55f; knight.orbit.shoulder = 0.55f;
        new GameObject("Luminar Game (save)").AddComponent<LuminarGame>();
        var map = new GameObject("Dungeon Map (Tab)").AddComponent<LuminarDungeonMap>();
        map.dungeon = Cata; map.title = "The Crystal Mine"; map.rooms = cRooms.ToArray();
        map.intro = new[] {
            "Cold, clean air, and a faint ringing in the rock. Blue light far down the rails.",
            "The Crystalpeak brothers cut a little crystal here to sell down the Stair. Since they broke into the geode at the bottom, they've stopped going past the Cutting." };
        BuildHud(knight, interactor, null, mockupLayout: true, questTitle: "The Brothers' Mine", questStep: "See what came up out of the geode");
        Save(scene, CrystalMineScene);
        Cata = "cata0";
        Debug.Log($"[Luminar] The Crystal Mine: {cRooms.Count} rooms on the map, {cPoints.Count} things to use, {allClaws.Count} demons.");
    }
}
