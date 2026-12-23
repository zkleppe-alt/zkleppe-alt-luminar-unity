using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using Object = UnityEngine.Object;

// Menu 7: the parkour yard. One station for each move, built to the measures in LuminarMoves, with a signpost at each
// to read (E). Test the moves here before they go into the catacombs.
public static partial class LuminarSceneBuilder
{
    [MenuItem("Luminar/7. Build Parkour Yard (test the moves)", priority = 7)]
    public static void BuildParkourYard()
    {
        if (!TmpReady()) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        int wallLayer = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        AfternoonLight();

        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.position = new Vector3(55f, 0, 5f);
        ground.transform.localScale = new Vector3(24, 1, 7);   // 240 x 70 m: every station, left (-35) to right (150)
        ground.GetComponent<Renderer>().sharedMaterial = Matte("Look Grass", Grass);

        Transform yard = new GameObject("Parkour Yard").transform;
        Material stone = Matte("Yard Stone", SunlitStone), timber = Matte("Look Timber", WarmTimber);
        Material dark = Matte("Yard Dark Stone", new Color(0.45f, 0.42f, 0.40f));
        Material ivy = Matte("Yard Ivy", new Color(0.26f, 0.45f, 0.18f));
        Material mark = Matte("Yard Mark", new Color(0.86f, 0.70f, 0.30f));
        var signs = new List<LuminarUsePoint>();

        // the piece's base sits on y; size is width (x), height, depth (z)
        GameObject Block(string name, float x, float y, float z, float w, float h, float d, Material m)
            => Solid(name, yard, new Vector3(x, y + h / 2f, z), new Vector3(w, h, d), Quaternion.identity, m, wallLayer);

        void Sign(float x, string title, params string[] lines)
        {
            Block(title + " Sign Post", x - 2.2f, 0, -2.5f, 0.15f, 1.3f, 0.15f, timber).GetComponent<Collider>().enabled = false;
            Solid(title + " Sign", yard, new Vector3(x - 2.2f, 1.35f, -2.5f), new Vector3(0.9f, 0.5f, 0.06f), Quaternion.identity, timber);
            var go = new GameObject(title + " (read)");
            go.transform.SetParent(yard, false);
            go.transform.position = new Vector3(x - 2.2f, 0, -3.0f);
            var p = go.AddComponent<LuminarUsePoint>();
            p.action = LuminarUsePoint.ActionKind.Talk; p.verb = "Read"; p.label = title; p.lines = lines; p.reach = 2.2f;
            signs.Add(p);
        }

        // 1. Climb on: walk into them
        float sx = -30f;
        Sign(sx, "Climbing on", "Walk into a ledge up to about 1.3 m and keep walking: you climb onto it.",
             "These are 0.6, 0.9 and 1.2 m. Anything under 0.45 m you just step up.");
        Block("Climb 0.6", sx - 3f, 0, 2f, 2f, 0.6f, 2f, stone);
        Block("Climb 0.9", sx, 0, 2f, 2f, 0.9f, 2f, stone);
        Block("Climb 1.2", sx + 3f, 0, 2f, 2f, 1.2f, 2f, stone);
        Block("Climb 1.2 then 2.4", sx, 0, 6f, 6f, 1.2f, 2f, stone);
        Block("Climb 2.4", sx, 1.2f, 7.5f, 6f, 1.2f, 1f, stone);

        // 2. Vault: sprint at them
        sx = -19f;
        Sign(sx, "Vaulting", "Sprint (V) at a rail or a low wall and you vault it.",
             "Walk into it instead and you climb on top. The rail is 1.0 m, the wall 0.9 m high and 0.8 m thick.");
        Block("Rail", sx, 0, 2.5f, 3.5f, 1.0f, 0.25f, timber);
        Block("Low Wall", sx, 0, 7f, 3.5f, 0.9f, 0.8f, stone);
        Block("Rail 2", sx, 0, 11.5f, 3.5f, 1.0f, 0.25f, timber);

        // 3. Gaps
        sx = -8f;
        Sign(sx, "Jumping gaps", "Platforms 1.2 m high: climb on, then jump the gaps.",
             "The first gap (1.8 m) you can jump walking. The second (2.8 m) needs a sprint (V).",
             "The last platform is higher, 3.2 m across: jump and catch its edge, then pull up (W or Space).",
             "Fall short and you'll usually catch the edge anyway.");
        Block("Gap Platform 1", sx, 0, 1.5f, 3f, 1.2f, 3f, stone);
        Block("Gap Platform 2", sx, 0, 1.5f + 3f + 1.8f, 3f, 1.2f, 3f, stone);
        Block("Gap Platform 3", sx, 0, 1.5f + 6f + 1.8f + 2.8f, 3f, 1.2f, 3f, stone);
        Block("Gap Platform 4 (catch it)", sx, 0, 1.5f + 9f + 1.8f + 2.8f + 3.2f, 3f, 2.4f, 3f, dark);
        Block("Gap Mark 1", sx, 0, 1.5f + 1.5f + 0.9f, 3f, 0.02f, 1.8f, mark).GetComponent<Collider>().enabled = false;

        // 4. Catch a ledge from the ground
        sx = 4f;
        Sign(sx, "Catching a ledge", "Jump at a high wall to catch its edge and hang.",
             "Then W or Space pulls you up, A / D moves you along, S or Ctrl lets go.",
             "These are 2.0, 2.5 and 2.9 m: 2.9 m is as high as a jump reaches.");
        Block("Ledge 2.0", sx - 3.5f, 0, 2f, 3f, 2.0f, 1.5f, stone);
        Block("Ledge 2.5", sx, 0, 2f, 3f, 2.5f, 1.5f, stone);
        Block("Ledge 2.9", sx + 3.5f, 0, 2f, 3f, 2.9f, 1.5f, dark);

        // 5. Shimmy: a long wall with a low roof over the middle, so the middle can only be crossed hanging
        sx = 17f;
        Sign(sx, "Shimmying", "Catch the wall's edge at the left end and move along it with A / D.",
             "Over the middle a roof leaves no room to stand, so you can't pull up there: keep going to the right end.",
             "From the top, crouch (Ctrl) and walk off the front edge: you stop, then lower yourself to hang.");
        Block("Shimmy Wall", sx, 0, 3f, 10f, 2.4f, 1.2f, stone);
        Block("Shimmy Roof", sx, 3.0f, 3f, 4f, 0.4f, 1.6f, dark);
        foreach (int s in new[] { -1, 1 }) Block("Shimmy Roof Post", sx + s * 1.8f, 2.4f, 3.4f, 0.3f, 0.6f, 0.3f, timber);

        // 6. Ivy and a ladder
        sx = 30f;
        Sign(sx, "Ivy and ladders", "Walk into the ivy or the ladder and you climb.",
             "W / S up and down; on ivy A / D sideways too. At the top you climb over by yourself.",
             "Space jumps off backwards; Ctrl lets go.");
        Block("Ivy Tower", sx - 2.5f, 0, 3f, 3f, 5f, 3f, stone);
        var ivyPanel = Block("Ivy", sx - 2.5f, 0.3f, 1.45f, 2.4f, 4.6f, 0.12f, ivy);
        ivyPanel.AddComponent<LuminarClimbable>();
        Block("Ladder Tower", sx + 2.5f, 0, 3f, 3f, 4f, 3f, stone);
        var ladder = Block("Ladder", sx + 2.5f, 0, 1.42f, 0.7f, 4.0f, 0.1f, timber);
        ladder.AddComponent<LuminarClimbable>().ladder = true;
        ladder.GetComponent<Renderer>().enabled = false;       // the collider; the rails and rungs are the look
        foreach (int s in new[] { -1, 1 })
            Solid("Ladder Rail", ladder.transform.parent, new Vector3(sx + 2.5f + s * 0.32f, 2.0f, 1.36f), new Vector3(0.07f, 4.0f, 0.07f), Quaternion.identity, timber).GetComponent<Collider>().enabled = false;
        for (float y = 0.3f; y < 4f; y += 0.35f)
            Solid("Ladder Rung", yard, new Vector3(sx + 2.5f, y, 1.36f), new Vector3(0.62f, 0.05f, 0.05f), Quaternion.identity, timber).GetComponent<Collider>().enabled = false;

        // 7. Crouch and slide: a crawl space 1.3 m high, and a low bar to slide under
        sx = 43f;
        Sign(sx, "Crouching and sliding", "Ctrl crouches (1.15 m tall): crawl through the low passage. You stand back up only where there's room.",
             "Sprint (V) and press Ctrl to slide: under the low bar on the right without stopping.");
        foreach (int s in new[] { -1, 1 }) Block("Crawl Wall", sx - 2.5f + s * 1.0f, 0, 4f, 0.4f, 2.2f, 6f, stone);
        Block("Crawl Roof", sx - 2.5f, 1.3f, 4f, 2.4f, 0.9f, 6f, dark);
        foreach (int s in new[] { -1, 1 }) Block("Slide Post", sx + 2.5f + s * 1.4f, 0, 4f, 0.3f, 2.2f, 0.3f, timber);
        Block("Slide Bar", sx + 2.5f, 1.3f, 4f, 3.1f, 0.9f, 0.4f, timber);

        // 8. Swimming: a raised pool, 2 m deep
        sx = 57f;
        Sign(sx, "Swimming", "Climb the steps and jump in: in water over 1.25 m deep you swim.",
             "Space or Ctrl dives under. Under the water: Space up, Ctrl down, W A S D along. Watch your breath.",
             "Something glints on the bottom in the far corner: swim down to it and press E.",
             "Sprint (V) off the rim to go in head first with a fast glide. Swim into the side and you climb out.");
        const float poolW = 8f, poolD = 8f, rim = 2.2f, water = 2.0f, t = 0.5f;
        Block("Pool Wall Front", sx, 0, 1f, poolW + 2 * t, rim, t, stone);
        Block("Pool Wall Back", sx, 0, 1f + poolD + t, poolW + 2 * t, rim, t, stone);
        foreach (int s in new[] { -1, 1 }) Block("Pool Wall Side", sx + s * (poolW / 2 + t / 2), 0, 1f + (poolD + t) / 2, t, rim, poolD, stone);
        Block("Pool Step 1", sx - 2f, 0, -0.05f, 2f, 0.6f, 1.6f, stone);
        Block("Pool Step 2", sx + 0.4f, 0, -0.05f, 2f, 1.2f, 1.6f, stone);
        var pool = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pool.name = "Pool Water"; pool.transform.SetParent(yard, false);
        pool.transform.position = new Vector3(sx, water - 0.02f, 1f + (poolD + t) / 2);
        pool.transform.localScale = new Vector3(poolW, 0.04f, poolD);
        Object.DestroyImmediate(pool.GetComponent<BoxCollider>());
        pool.GetComponent<Renderer>().sharedMaterial = WaterMat("Look Fresh Water", new Color(0.25f, 0.56f, 0.71f));
        var pw = pool.AddComponent<LuminarWaterBody>(); pw.kind = LuminarWaterBody.Kind.Box; pw.level = water; pw.size = new Vector3(poolW, 0, poolD);
        // a find on the bottom, to test diving for things (hide them the same way in rivers, ponds and lakes)
        Vector3 coinAt = new Vector3(sx + 2.6f, 0f, 1f + poolD - 1.2f);
        var coin = Solid("Old Coin", yard, coinAt + Vector3.up * 0.04f, new Vector3(0.22f, 0.04f, 0.22f), Quaternion.Euler(0, 30, 0), Glow("Yard Coin", new Color(0.95f, 0.80f, 0.35f), 1.2f));
        coin.GetComponent<Collider>().enabled = false;
        var findGo = new GameObject("Find: An old silver coin");
        findGo.transform.SetParent(yard, false);
        findGo.transform.position = coinAt + Vector3.up * 0.3f;
        var find = findGo.AddComponent<LuminarFind>();
        find.id = "yard:coin"; find.who = "An old silver coin"; find.place = "The parkour yard"; find.give = "gold";
        find.lines = new[] { "A silver coin, black with age, lying in the silt.", "Someone threw it in for luck once." };
        find.journal = "Dived for an old silver coin at the bottom of the yard's pool.";
        var findPoint = findGo.AddComponent<LuminarUsePoint>();
        findPoint.action = LuminarUsePoint.ActionKind.Find; findPoint.label = "An old silver coin"; findPoint.find = find; findPoint.reach = 1.6f; findPoint.underwater = true;
        signs.Add(findPoint);

        // 9. Sitting, lying down and riding: a bench, a bed and a horse, with a fence to jump on horseback
        sx = 71f;
        Sign(sx, "Sitting, lying down and riding", "Z sits you down anywhere; Z again lies you down. Z, Space or walking gets you up.",
             "E on the bench to sit on it, or on the bed to lie on it.",
             "E by the horse to mount. Riding: W A S D, V to gallop, Space to jump the fence. Z or Ctrl to get down.");
        Block("Bench Seat", sx - 3.5f, 0.42f, 1.5f, 1.8f, 0.08f, 0.45f, timber);
        foreach (int s in new[] { -1, 1 }) Block("Bench Leg", sx - 3.5f + s * 0.75f, 0, 1.5f, 0.1f, 0.42f, 0.4f, timber);
        Block("Bed", sx - 3.5f, 0, 5f, 1.1f, 0.5f, 2.1f, timber);
        Block("Bed Blanket", sx - 3.5f, 0.5f, 4.8f, 1.05f, 0.06f, 1.5f, Matte("Yard Blanket", new Color(0.55f, 0.20f, 0.18f))).GetComponent<Collider>().enabled = false;
        Block("Bed Pillow", sx - 3.5f, 0.5f, 5.85f, 0.7f, 0.1f, 0.35f, Matte("Interior Pillow", new Color(0.95f, 0.93f, 0.86f))).GetComponent<Collider>().enabled = false;
        foreach (int s in new[] { -1, 1 }) Block("Fence Post", sx + 3f + s * 2.2f, 0, 10f, 0.15f, 1.0f, 0.15f, timber);
        Block("Fence Rail", sx + 3f, 0.8f, 10f, 4.6f, 0.12f, 0.1f, timber);
        AddSeats(yard, signs);
        MakeSteed(new Vector3(sx + 3f, 0, 3f), 0f, "Bramble", new Color(0.45f, 0.30f, 0.18f), signs);

        // 10. Carrying, setting down, throwing; a pressure plate that only a crate will hold down
        sx = 85f;
        Sign(sx, "Carrying and throwing", "E picks up a pot or a crate; E again sets it down. With a pot in your hands, strike (J or click) throws it.",
             "Pots break when they hit something: throw them at the wall. Some have something inside.",
             "Stand on the plate and the bars lift, but they drop when you step off. The crate is heavy and won't be thrown: set it on the plate to keep them up.");
        Material clay = Matte("Yard Clay", new Color(0.70f, 0.42f, 0.28f));
        Material wood = Matte("Yard Crate", new Color(0.55f, 0.40f, 0.24f));
        MakeCarryable(yard, new Vector3(sx - 3.5f, 0, 1.5f), "pot", false, clay, signs);
        MakeCarryable(yard, new Vector3(sx - 2.5f, 0, 1.8f), "pot", false, clay, signs, gold: 10);
        MakeCarryable(yard, new Vector3(sx - 1.5f, 0, 1.4f), "pot", false, clay, signs, potion: true);
        Block("Target Wall", sx - 2.5f, 0, 9f, 6f, 2.5f, 0.5f, stone);
        MakeCarryable(yard, new Vector3(sx + 2.5f, 0, 1.5f), "crate", true, wood, signs);
        // the plate, and the alcove behind its bars
        var plateGo = new GameObject("Pressure Plate");
        plateGo.transform.SetParent(yard, false);
        plateGo.transform.position = new Vector3(sx + 3f, 0, 5.5f);
        var plateLook = Solid("Plate Stone", plateGo.transform, new Vector3(sx + 3f, 0.04f, 5.5f), new Vector3(1.2f, 0.08f, 1.2f), Quaternion.identity, dark);
        plateLook.isStatic = false; Object.DestroyImmediate(plateLook.GetComponent<Collider>());
        var plate = plateGo.AddComponent<LuminarPressurePlate>();
        plate.requireHeavy = false; plate.latch = false; plate.plateVisual = plateLook.transform;   // any weight; open only while it stays
        foreach (int s in new[] { -1, 1 }) Block("Alcove Wall", sx + 3f + s * 1.35f, 0, 10f, 0.3f, 2.5f, 2.6f, stone);
        Block("Alcove Back", sx + 3f, 0, 11.2f, 3f, 2.5f, 0.3f, stone);
        Block("Alcove Roof", sx + 3f, 2.5f, 10f, 3f, 0.2f, 2.6f, stone);
        var bars = new GameObject("Bars").transform; bars.SetParent(yard, false);
        for (float bx = -1.0f; bx <= 1.01f; bx += 0.25f)
        {
            var bar = Solid("Bar", bars, new Vector3(sx + 3f + bx, 1.25f, 8.75f), new Vector3(0.06f, 2.5f, 0.06f), Quaternion.identity, Mat("Village Iron", new Color(0.30f, 0.30f, 0.32f)));
            bar.isStatic = false;
        }
        var barCollider = Solid("Bars Blocker", bars, new Vector3(sx + 3f, 1.25f, 8.75f), new Vector3(2.4f, 2.5f, 0.1f), Quaternion.identity, stone);
        barCollider.isStatic = false; barCollider.GetComponent<Renderer>().enabled = false;
        plate.hideWhenPressed = new[] { bars.gameObject };
        MakeCarryable(yard, new Vector3(sx + 3f, 0, 10.3f), "pot", false, clay, signs, gold: 25);

        // 11. Torches and braziers: light the torch, light both braziers while they burn, burn the cobweb
        sx = 100f;
        Sign(sx, "Torches and braziers", "Pick up the torch (E) and light it at the fire (E). A lit torch lights braziers and burns away cobwebs.",
             "The two braziers by the door only burn for 25 seconds: get both burning at once and the door opens.");
        MakeTorch(yard, new Vector3(sx - 3.5f, 0, 1f), false, signs);
        MakeBrazier(yard, new Vector3(sx - 3.5f, 0, 3.5f), true, 0f, "the fire", signs);
        var b1 = MakeBrazier(yard, new Vector3(sx - 1.6f, 0, 8f), false, 25f, "the left brazier", signs);
        var b2 = MakeBrazier(yard, new Vector3(sx + 1.6f, 0, 8f), false, 25f, "the right brazier", signs);
        LuminarLock FrontDoor(float x, float z, string name, params MonoBehaviour[] sw)
        {
            foreach (int s in new[] { -1, 1 }) Block(name + " Side", x + s * 1.35f, 0, z + 1.15f, 0.3f, 2.8f, 2.3f, stone);
            Block(name + " Back", x, 0, z + 2.3f, 3f, 2.8f, 0.3f, stone);
            Block(name + " Roof", x, 2.8f, z + 1.15f, 3f, 0.25f, 2.6f, stone);
            var door = Block(name + " Door", x, 0, z, 2.4f, 2.8f, 0.25f, dark);
            door.isStatic = false;
            var lk = new GameObject(name + " Lock").AddComponent<LuminarLock>();
            lk.transform.SetParent(yard, false);
            lk.slide = door.transform; lk.switches = sw;
            return lk;
        }
        FrontDoor(sx, 9.5f, "Brazier Door", b1, b2);
        MakeCarryable(yard, new Vector3(sx, 0, 10.6f), "pot", false, clay, signs, gold: 15);
        // the cobweb across a little passage
        foreach (int s in new[] { -1, 1 }) Block("Web Passage Wall", sx + 5f + s * 1.0f, 0, 3f, 0.3f, 2.4f, 3f, stone);
        var web = Block("Cobweb", sx + 5f, 0, 1.6f, 1.7f, 2.3f, 0.05f, Matte("Yard Cobweb", new Color(0.85f, 0.85f, 0.82f)));
        web.isStatic = false; web.AddComponent<LuminarBurnable>();

        // 12. A lost lamb and a broken cart: carry each where it belongs
        sx = 114f;
        Sign(sx, "The lamb and the cart", "A lamb has strayed: pick it up (it won't be thrown) and put it in the pen (E at the gate).",
             "The cart has lost a wheel. It's heavy: carry it to the cart and fit it (E).");
        MakeLamb(yard, new Vector3(sx - 2f, 0, 1.5f), signs);
        foreach (int s in new[] { -1, 1 }) Block("Pen Rail", sx - 3f + s * 1.6f, 0.5f, 7f, 0.1f, 0.1f, 3.2f, timber);
        Block("Pen Back Rail", sx - 3f, 0.5f, 8.6f, 3.2f, 0.1f, 0.1f, timber);
        foreach (int sxx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) Block("Pen Post", sx - 3f + sxx * 1.6f, 0, 7f + sz * 1.6f, 0.12f, 1.0f, 0.12f, timber);
        var pen = MakeSocket(yard, new Vector3(sx - 3f, 0.32f, 7.2f), Quaternion.identity, "sheep", "in the pen", signs, 2.6f);
        pen.acceptAny = false; pen.lockWhenRight = true; pen.gold = 5;
        pen.rightMessage = "The lamb trots off to the others. The shepherd will be glad.";
        // the cart, missing its left wheel
        Block("Cart Bed", sx + 3f, 0.7f, 7f, 1.5f, 0.15f, 2.4f, timber);
        foreach (int s in new[] { -1, 1 }) Block("Cart Side", sx + 3f + s * 0.72f, 0.85f, 7f, 0.06f, 0.35f, 2.4f, timber);
        Block("Cart Axle", sx + 3f, 0.42f, 7f, 1.9f, 0.08f, 0.08f, timber);
        Block("Cart Prop", sx + 2.4f, 0, 7f, 0.2f, 0.42f, 0.2f, stone);
        var wheelOn = Block("Cart Wheel (right)", sx + 3.95f, 0, 7f, 0.12f, 0.9f, 0.9f, timber);
        var axle = MakeSocket(yard, new Vector3(sx + 2.05f, 0.46f, 7f), Quaternion.identity, "wheel", "on the cart", signs, 2.4f);
        axle.acceptAny = false; axle.lockWhenRight = true; axle.gold = 10;   // the wheel itself goes on the axle
        axle.rightMessage = "The wheel goes on with a knock. The cart's whole again.";
        MakeWheel(yard, new Vector3(sx + 5f, 0, 2f), signs);

        // 13. The niches: a skull and two coloured crosses, in the right places, open the door
        sx = 128f;
        Sign(sx, "The niches", "Three niches in the wall, each marked: a skull, a red cross, a blue cross.",
             "Carry the right thing to each (E to put it in, E to take it back out). A gold cross lies about to fool you.");
        Block("Niche Wall", sx - 1.4f, 0, 6f, 6.2f, 3f, 0.6f, stone);            // a gap at sx + 2.6 for the door
        Block("Niche Wall End", sx + 4f, 0, 6f, 1f, 3f, 0.6f, stone);
        foreach (float wx in new[] { sx + 1.55f, sx + 3.65f }) Block("Niche Alcove Side", wx, 0, 7.45f, 0.3f, 3f, 2.3f, stone);
        Block("Niche Alcove Back", sx + 2.6f, 0, 8.6f, 2.4f, 3f, 0.3f, stone);
        string[] wants = { "skull", "cross-red", "cross-blue" };
        Color[] marks = { new Color(0.86f, 0.82f, 0.70f), new Color(0.75f, 0.16f, 0.14f), new Color(0.20f, 0.30f, 0.70f) };
        var niches = new List<MonoBehaviour>();
        for (int i = 0; i < 3; i++)
        {
            float nx = sx - 3f + i * 1.6f;
            Block("Niche Shelf", nx, 1.0f, 5.55f, 0.6f, 0.06f, 0.35f, dark);
            Block("Niche Mark", nx, 1.75f, 5.69f, 0.14f, 0.14f, 0.02f, Matte("Yard Mark " + i, marks[i])).GetComponent<Collider>().enabled = false;
            var n = MakeSocket(yard, new Vector3(nx, 1.25f, 5.55f), Quaternion.Euler(0, 180f, 0), wants[i], "in the niche", signs, 1.7f);   // facing out
            niches.Add(n);
        }
        // the door in the same wall, to the right of the niches
        var nicheDoor = Block("Niche Door", sx + 2.6f, 0, 6f, 1.8f, 2.6f, 0.65f, dark);
        nicheDoor.isStatic = false;
        var nicheLock = new GameObject("Niche Lock").AddComponent<LuminarLock>();
        nicheLock.transform.SetParent(yard, false); nicheLock.slide = nicheDoor.transform; nicheLock.switches = niches.ToArray();
        nicheLock.message = "All three in their places. The door sinks into the floor.";
        MakeCarryable(yard, new Vector3(sx + 2.6f, 0, 7.6f), "pot", false, clay, signs, potion: true);
        MakeSkull(yard, new Vector3(sx - 2.5f, 0, 1.0f), signs);
        MakeCross(yard, new Vector3(sx - 0.5f, 0, 0.6f), "red", marks[1], signs);
        MakeCross(yard, new Vector3(sx + 1.2f, 0, 1.4f), "blue", marks[2], signs);
        MakeCross(yard, new Vector3(sx + 3f, 0, 0.8f), "gold", new Color(0.85f, 0.68f, 0.30f), signs);

        // 14. The tools (for testing): the staff's vault, and the hammer, lantern and rope for the catacombs' secrets
        sx = 142f;
        Sign(sx, "The tools (for testing)", "In the game you earn these. Here, take them from the rack to test (E on each).",
             "The Shepherd's Staff: sprint (V) and jump at the crook mark to vault onto the high platform, 6 m off and 2 m up.",
             "The hammer, lantern and rope open the catacombs' secret ways (a cracked wall, a dark passage, a ring high up).");
        Block("Tool Rack", sx - 3.5f, 0, 1.5f, 3.2f, 1.2f, 0.5f, timber);
        string[] tools = { "staff", "hammer", "lantern", "rope" };
        string[] toolNames = { "the Shepherd's Staff", "the Smith's Hammer", "Deborah's Lantern", "Lydia's Rope" };
        for (int i = 0; i < 4; i++)
        {
            var go = new GameObject("Test Tool: " + tools[i]);
            go.transform.SetParent(yard, false); go.transform.position = new Vector3(sx - 4.7f + i * 0.8f, 0, 0.8f);
            var p = go.AddComponent<LuminarUsePoint>();
            p.action = LuminarUsePoint.ActionKind.Talk; p.verb = "Take"; p.label = toolNames[i] + " (test)"; p.reach = 1.0f;
            p.lines = new[] { $"You take {toolNames[i]}. (For testing; in the game it's earned.)" };
            p.setFlag = "tool:" + tools[i];
            signs.Add(p);
            Block("Rack Peg", sx - 4.7f + i * 0.8f, 1.2f, 1.5f, 0.1f, 0.5f, 0.1f, Matte("Staff Wood", new Color(0.45f, 0.32f, 0.19f))).GetComponent<Collider>().enabled = false;
        }
        Block("Vault Mark", sx + 1f, 0, 3f, 0.1f, 0.02f, 0.9f, Mat("Knight Gold", new Color(0.83f, 0.66f, 0.29f))).GetComponent<Collider>().enabled = false;
        Block("Vault Platform (2 m up, 6 m off)", sx + 1f, 0, 9.5f + 3f, 4f, 2f, 6f, stone);

        LuminarKnight knight = MakeKnight(new Vector3(0, 0, -8));
        Wire(knight, new LuminarClaw[0], wallLayer);
        knight.enemy = null;
        knight.showDebugHud = false;
        var interactor = knight.gameObject.AddComponent<LuminarInteractor>();
        interactor.walls = 1 << wallLayer;
        interactor.points = signs.ToArray();
        knight.interactions = interactor;
        knight.gameObject.AddComponent<LuminarFallGuard>();
        knight.orbit.distance = 5.2f;
        BuildHud(knight, interactor, null, mockupLayout: true, questTitle: "The parkour yard",
                 questStep: "Fourteen stations, left to right. Read each sign (E). V sprint, Ctrl crouch, Space jump.");
        Save(scene, "ParkourYard");
    }
}
