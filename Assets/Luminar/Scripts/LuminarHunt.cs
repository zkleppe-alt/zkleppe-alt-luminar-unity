using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using R = LuminarHuntRules;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// The bow and the hunt. The knight carries this himself (LuminarKnight adds it), so it works in any scene without a rebuild.
//   THE BOW (once he owns one: a Hunting Bow from an inn or a store, lent by Hunter Esau, or Samuel's Bow):
//     B (D-pad left) takes it out or puts it away. Hold the left mouse button (RT) to draw, let go to loose; the right button
//     (LB) eases it off. While it's out there is no sword and no shield. Arrows strike demons too.
//   THE HUNT: out in the thick woods, away from the towns, there are deer, rabbits, grouse, and once in a while the White
//     Hart. Creep (Ctrl), keep trees and brush between you, and mind the wind. The rules are in LuminarHuntRules.
//   CAMP: gather dead wood under the trees; with three sticks, U (or the menu's Items page) lays a fire (LuminarCampfire).
[DefaultExecutionOrder(-15)]   // after the camera has read the mouse (-20), before the knight moves (0)
public sealed class LuminarHunt : MonoBehaviour
{
    public static LuminarHunt Main { get; private set; }
    LuminarKnight knight; LuminarInteractor actor; LuminarOrbit orbit; LuminarRig rig;
    R.Wood wood; bool wild; Terrain land; readonly R.Hunter me = new R.Hunter(); Vector3 lastAt; Transform[] towns;
    LuminarHuntArt.Bow bow; string bowKind;
    readonly Dictionary<R.Beast, LuminarHuntArt.Look> looks = new Dictionary<R.Beast, LuminarHuntArt.Look>(); readonly Dictionary<R.Beast, LuminarHuntSpot> toGather = new Dictionary<R.Beast, LuminarHuntSpot>();
    sealed class Shaft { public R.Arrow a; public GameObject go; public bool set; } readonly List<Shaft> shafts = new List<Shaft>();
    readonly List<GameObject> sticks = new List<GameObject>(); readonly Queue<GameObject> tracks = new Queue<GameObject>();

    public bool Out { get; private set; }          // the bow is in his hands
    public bool Aiming => zoom > 0.2f;
    public float Aim => zoom;                       // 0..1: how far into the archer's stance (LuminarRig, LuminarOrbit)
    public float Draw { get; private set; }         // 0..1: how far the string is back
    public bool Between => cool > 0.25f;            // reaching for the next shaft
    public Vector3 AimDirection => orbit != null ? orbit.Forward : transform.forward;
    float zoom, held, cool, stockIn = 2f, eye, hartSeen; bool holding, onGame, hartTold;
    static readonly HashSet<string> told = new HashSet<string>();

    public static bool HasBow => !string.IsNullOrEmpty(LuminarGear.Worn("bow"));
    float BowPower => LuminarStory.Flags.Contains("hunt:yew") || LuminarGear.Wearing("bow_samuel") ? 1.15f : 1f;
    public static int Arrows => LuminarGear.Count("arrow");
    public static int Sticks => LuminarGear.Count("stick");

    void Awake() { Main = this; knight = GetComponent<LuminarKnight>(); actor = GetComponent<LuminarInteractor>(); rig = GetComponent<LuminarRig>(); }
    void OnDestroy() { if (Main == this) Main = null; if (bow != null) Destroy(bow.go); }

    void Start()
    {
        orbit = knight.orbit; lastAt = transform.position; wood = new R.Wood(() => Random.value) { Ground = GroundAt, Inside = Inside, Other = StrikeOther, CentreX = _ => transform.position.x, CentreZ = _ => transform.position.z };
        wood.OnAlert = b => { if (Near(b, 45f)) { LuminarHuntSound.Play("earth", 0.35f); Tell("alert", "It has heard something. Hold still until it settles."); } };
        wood.OnBolt = (b, why) => { if (b.k == R.Grouse) LuminarHuntSound.Play("wings", Near(b, 40f) ? 0.7f : 0.2f); if (why == "seen") Tell("bolt", "Gone. Creep (Ctrl), keep the trees between you, and mind which way the wind blows."); };
        wood.OnHit = Hit; wood.OnTrack = (b, x, z, h) => Track(x, z, h);
        wood.OnStuck = a => LuminarHuntSound.Play(a.wood ? "wood" : "earth", 0.5f);
        wood.OnDown = b => { if (!b.clean) LuminarJournal.Toast("It lies still, a little way on."); };
        land = Terrain.activeTerrain; if (land != null) PlantWood();
        var keys = GetComponent<LuminarTravelKeys>(); towns = keys != null ? keys.stops : null;
    }

    // ---------- the wood ---------- the world's own planted trees: their trunks hide him and stop a shaft, their shrubs are cover
    void PlantWood()
    {
        var d = land.terrainData; var at = land.transform.position; var size = d.size; var kinds = d.treePrototypes; int n = 0;
        foreach (var t in d.treeInstances)
        {
            string k = t.prototypeIndex < kinds.Length && kinds[t.prototypeIndex].prefab != null ? kinds[t.prototypeIndex].prefab.name : ""; double x = at.x + t.position.x * size.x, z = at.z + t.position.z * size.z; float s = t.widthScale;
            if (k.Contains("Shrub")) { wood.AddBush(x, z, 1.1f * s); continue; }
            var (r, h) = k.Contains("giant") ? (0.8f, 9f) : k.Contains("Pine") ? (0.22f, 2.6f) : k.Contains("Orchard") ? (0.16f, 1.7f) : k.Contains("Dead") ? (0.2f, 4f) : (0.3f, 3.2f); wood.AddTrunk(x, z, r * s, h * s); n++;
        }
        wild = n > 200;   // (the small test scenes have no woods to hunt in)
    }
    double GroundAt(double x, double z) => land != null ? land.SampleHeight(new Vector3((float)x, 0, (float)z)) + land.transform.position.y : -999.0;
    bool Inside(double x, double z, double margin)   // where the game will go: on the land, out of the water, and nowhere near a town
    {
        if (land == null) return false; var at = land.transform.position; var size = land.terrainData.size; if (x < at.x + margin || z < at.z + margin || x > at.x + size.x - margin || z > at.z + size.z - margin) return false;
        var p = new Vector3((float)x, (float)GroundAt(x, z), (float)z); if (LuminarWaterBody.SurfaceAt(p, out float w) && w > p.y - 0.1f) return false; return !NearTown(p, 85f + (float)margin);
    }
    bool NearTown(Vector3 p, float within) { if (towns != null) foreach (var t in towns) if (t != null) { float dx = t.position.x - p.x, dz = t.position.z - p.z; if (dx * dx + dz * dz < within * within) return true; } return false; }
    bool Near(R.Beast b, float d) => new Vector2((float)b.x - transform.position.x, (float)b.z - transform.position.z).magnitude < d;
    static void Tell(string id, string text) { if (told.Add(id)) LuminarJournal.Toast(text); }

    void Stock()   // keep a few about him while he's in thick woods; let go of what's far behind
    {
        Vector3 p = transform.position; for (int i = wood.beasts.Count - 1; i >= 0; i--) if (!Near(wood.beasts[i], 125f)) wood.beasts.RemoveAt(i);
        sticks.RemoveAll(s => { if (s == null) return true; if ((s.transform.position - p).magnitude < 80f) return false; Destroy(s); return true; });
        if (NearTown(p, 95f) || wood.Trees(p.x, p.z, 32) < 10) return;
        int deer = 0, rab = 0, bird = 0; bool hart = false; foreach (var b in wood.beasts) if (b.st != "down") { if (b.k == R.Rabbit) rab++; else if (b.k == R.Grouse) bird++; else if (b.k == R.Hart) hart = true; else deer++; }
        var clock = LuminarVillageClock.Main; bool night = clock != null && clock.Night;
        if (deer < 5) { var got = wood.Place(R.Doe, Random.Range(2, 5), me, 40, true); if (got.Count > 0 && Random.value < 0.45f) got[0].k = R.Doe; }
        if (rab < 4) wood.Place(R.Rabbit, 2, me, 28); if (bird < 4 && !night) wood.Place(R.Grouse, Random.Range(2, 4), me, 30);
        if (!hart && Marks() >= 2 && !LuminarStory.Flags.Contains("hunt:hart") && Random.value < 0.2f) wood.Place(R.Hart, 1, me, 48);
        for (int t = 0; t < 140 && sticks.Count < 6; t++) { Vector2 q = Random.insideUnitCircle * 38f; if (q.magnitude < 9f) continue; double x = p.x + q.x, z = p.z + q.y; if (!Inside(x, z, 0) || wood.TrunkAt(x, z, 1.6) == null || wood.TrunkAt(x, z, 0.4) != null) continue; LayWood(new Vector3((float)x, (float)GroundAt(x, z), (float)z)); }
    }
    void LayWood(Vector3 at)
    {
        var g = LuminarHuntArt.Put("Dead Wood", null, LuminarHuntArt.SticksMesh()); g.transform.SetPositionAndRotation(at, Quaternion.Euler(0, Random.value * 360f, 0)); sticks.Add(g);
        LuminarHuntSpot.Make(actor, g.transform, "Gather", "dead wood", 1.8f, _ => { PutAway(); knight.Work(LuminarKnight.Chores.Kneel, 1.2f, at, () => { if (g == null) return; sticks.Remove(g); Destroy(g); LuminarGear.Add("stick", 2); LuminarJournal.Toast(Sticks >= 3 ? $"{Sticks} sticks: enough for a fire. Press U on open ground to lay it." : $"{Sticks} sticks. A fire wants three."); }); LuminarHuntSound.Play("sticks"); });
    }

    // ---------- each frame ----------
    public void PutAway() { Out = false; holding = false; held = Draw = 0f; }
    void Update()
    {
        if (LuminarMenu.IsOpen) return; float dt = Time.deltaTime; var k = Keyboard.current; var m = Mouse.current; var g = Gamepad.current; LuminarMeals.Tick(knight);
        bool locked = actor == null || actor.ControlsLocked || actor.ExternalLock || !knight.Health.Alive || LuminarLyre.IsOut || LuminarShop.IsOpen, free = !locked && !knight.Traversing && !knight.Carrying && (knight.chapel == null || !knight.chapel.InFight);
        if (free && ((k != null && k.bKey.wasPressedThisFrame) || (g != null && g.dpad.left.wasPressedThisFrame))) { if (Out) PutAway(); else if (HasBow) TakeOut(); else LuminarJournal.Toast("You have no bow. An inn or a store will sell you one; Hunter Esau at Thornwood lends his."); }
        if (free && k != null && k.uKey.wasPressedThisFrame) LuminarJournal.Toast(MakeCamp());
        if (Out && (!HasBow || (!free && !locked))) PutAway();
        bool can = Out && free && !knight.IsDodging, press = can && ((m != null && m.leftButton.wasPressedThisFrame && orbit != null && orbit.MouseWasLocked) || (g != null && g.rightTrigger.wasPressedThisFrame));
        bool hold = (m != null && m.leftButton.isPressed) || (g != null && g.rightTrigger.isPressed), ease = (m != null && m.rightButton.wasPressedThisFrame) || (g != null && g.leftShoulder.wasPressedThisFrame);
        cool = Mathf.Max(0f, cool - dt);
        if (press && cool <= 0f) { if (Arrows <= 0) LuminarJournal.Toast("Your quiver is empty. Pick up shafts, or buy a sheaf at an inn or a store."); else { holding = true; held = 0f; if (zoom < 0.2f && orbit != null) orbit.Level(); LuminarHuntSound.Play("draw", 0.5f); } }
        if (holding && (!can || ease)) { holding = false; held = 0f; }
        else if (holding && !hold) { holding = false; if (held >= 0.22f) Loose(); held = 0f; }
        if (holding) { held += dt / (1f - Mathf.Min(0.5f, LuminarSkills.Sum(b => b.drawK))); Draw = 1f - Mathf.Pow(1f - Mathf.Min(1f, held / (float)R.Full), 1.7f); } else Draw *= Mathf.Exp(-18f * dt);
        zoom = Mathf.MoveTowards(Mathf.Lerp(zoom, holding || cool > 0.35f ? 1f : 0f, 1f - Mathf.Exp(-(holding ? 9f : 5f) * dt)), holding || cool > 0.35f ? 1f : 0f, 0.02f * dt * 60f);
        if (orbit != null) { orbit.aim = zoom; orbit.pull = Mathf.Clamp01(held / (float)R.Full); float past = held - (float)R.Full, s = zoom * (past > 0f && past < 3f ? 0.07f : 0.16f + Mathf.Clamp(past - 3f, 0f, 3f) * 0.14f) * (knight.Crouching ? 0.6f : 1f) * LuminarMeals.Steady, T = Time.time; orbit.sway = new Vector2(Mathf.Sin(T * 1.3f) + Mathf.Sin(T * 2.9f) * 0.4f, Mathf.Cos(T * 1.05f) + Mathf.Sin(T * 3.3f) * 0.3f) * s; orbit.slow = onGame ? 0.55f : 1f; }

        Vector3 p = transform.position; Vector3 step = p - lastAt; lastAt = p; step.y = 0f; float sp = step.magnitude / Mathf.Max(dt, 1e-4f); if (sp > 30f) sp = 0f; me.x = p.x; me.z = p.z; me.speed = Mathf.Lerp((float)me.speed, sp, Mathf.Min(1f, dt * 10f)); me.crouch = knight.Crouching; me.brush = wild && wood.InBrush(p.x, p.z);
        if (wild) { stockIn -= dt; if (stockIn <= 0f) { stockIn = 10f; Stock(); } }
        if (wild || wood.arrows.Count > 0) wood.Step(Mathf.Min(dt, 0.05f), me);
        eye = wild ? (float)wood.Eye(me) : 0f; onGame = false; if (zoom > 0.3f) { var mk = Mark(); onGame = mk.b != null && mk.b.k != R.Hart || mk.d < 0; }
        Show(dt); if (wild) Watch(dt);
    }
    void TakeOut()
    {
        Out = true; string kind = LuminarGear.Wearing("bow_samuel") ? "samuel" : LuminarStory.Flags.Contains("hunt:yew") ? "yew" : "hunt";
        if (bow == null || bowKind != kind) { if (bow != null) Destroy(bow.go); bow = new LuminarHuntArt.Bow(kind == "samuel" ? 0x9a6a34 : kind == "yew" ? 0xc08a3a : 0x7a4e28); bowKind = kind; }
        Tell("bow", "Hold the left mouse button (RT) to draw, let go to loose. The right button (LB) eases it off. B puts it away.");
    }

    // where the shot will go: the first thing under the crosshair, be it game, trunk, ground, wall or demon (d below zero: a demon)
    R.Mark Mark()
    {
        Transform c = orbit.transform; Vector3 f = c.forward, o = c.position + f * (orbit.Back * 0.8f); var m = wood.Look(o.x, o.y, o.z, f.x, f.y, f.z, 85); if (land == null) m.d = 85;
        foreach (var h in Physics.RaycastAll(o, f, (float)m.d, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) if (h.collider != null && !h.collider.transform.IsChildOf(transform) && h.distance < m.d) m = new R.Mark { x = h.point.x, y = h.point.y, z = h.point.z, d = h.distance };
        foreach (var claw in LuminarClaw.Live) if (Alive(claw)) { Vector3 to = claw.transform.position + Vector3.up * 0.9f - o; float along = Vector3.Dot(to, f); if (along > 0f && along < m.d + 0.5f && (to - f * along).magnitude < 0.6f) return new R.Mark { x = o.x + f.x * along, y = o.y + f.y * along, z = o.z + f.z * along, d = -1 }; }
        if (knight.chapel != null && knight.chapel.CanTarget) { Vector3 to = knight.chapel.Guardian.position + Vector3.up * 1.5f - o; float along = Vector3.Dot(to, f); if (along > 0f && along < m.d + 1.5f && (to - f * along).magnitude < 0.9f) return new R.Mark { x = o.x + f.x * along, y = o.y + f.y * along, z = o.z + f.z * along, d = -1 }; }
        return m;
    }
    static bool Alive(LuminarClaw c) => c != null && c.isActiveAndEnabled && c.Health != null && c.Health.Alive;
    readonly Dictionary<R.Arrow, LuminarClaw> through = new Dictionary<R.Arrow, LuminarClaw>();
    readonly Dictionary<R.Arrow, float> power = new Dictionary<R.Arrow, float>();
    void Loose()
    {
        var m = Mark(); Vector3 from = bow.go.transform.position; float draw = Mathf.Clamp(held / (float)R.Full, 0.2f, 1f); if (new Vector2((float)m.x - from.x, (float)m.z - from.z).magnitude < 0.8f) { Vector3 f = AimDirection; m.x = from.x + f.x * 20f; m.y = from.y + f.y * 20f; m.z = from.z + f.z * 20f; }
        var a = wood.Loose(from.x, from.y, from.z, m.x, m.y, m.z, draw, BowPower); shafts.Add(new Shaft { a = a, go = LuminarHuntArt.Put("Arrow", null, LuminarHuntArt.ArrowMesh()) }); power[a] = 0.7f + 0.6f * draw; LuminarGear.Add("arrow", -1); cool = 0.75f; Draw = 0f; if (orbit != null) orbit.Kick(-0.7f); LuminarHuntSound.Play("loose", 0.5f + 0.3f * draw);
        if (shafts.Count > 24) { Destroy(shafts[0].go); wood.arrows.Remove(shafts[0].a); power.Remove(shafts[0].a); through.Remove(shafts[0].a); shafts.RemoveAt(0); }
    }
    bool StrikeOther(R.Arrow a, double qx, double qy, double qz)   // demons, and anything solid
    {
        Vector3 p = new Vector3((float)a.x, (float)a.y, (float)a.z), q = new Vector3((float)qx, (float)qy, (float)qz), d = q - p; float len = d.magnitude; if (len < 1e-5f) return false; d /= len;
        foreach (var c in new List<LuminarClaw>(LuminarClaw.Live))
        {
            if (!Alive(c) || (through.TryGetValue(a, out var past) && past == c)) continue; Vector3 mid = c.transform.position + Vector3.up * 0.9f; float s = Mathf.Clamp(Vector3.Dot(mid - p, d), 0f, len); Vector3 off = p + d * s - mid; off.y *= 0.6f; if (off.magnitude > 0.62f) continue;
            if (c.Blocks(p)) { LuminarFx.Pop(c.gameObject, "on the shield", LuminarFx.Muted, false); LuminarHuntSound.Play("shield", 0.5f); a.gone = true; return true; }
            int dmg = Mathf.Max(1, Mathf.RoundToInt(knight.attack * (power.TryGetValue(a, out float w) ? w : 1f) * (knight.Zeal(false) + LuminarKnight.Mark(c.Health, 1))) + Random.Range(-2, 3)); bool crit = Random.value < 0.06f + LuminarSkills.Sum(b => b.crit) + LuminarGear.Crit + LuminarMeals.Crit; if (crit) dmg = Mathf.RoundToInt(dmg * 1.8f);
            LuminarFx.Pop(c.gameObject, c.Would(dmg).ToString(), LuminarFx.Damage, true); c.ReceiveSword(dmg); LuminarHuntSound.Play("hit"); if (power.TryGetValue(a, out float drawn) && drawn > 1.28f) knight.Gifts.TrueShot(c, dmg); if (Random.value < LuminarSkills.Sum(b => b.arrowSave)) LuminarGear.Add("arrow", 1);   // Waste Not
            if (!through.ContainsKey(a) && LuminarSkills.Sum(b => b.pierce) > 0f) { through[a] = c; continue; }   // Master of the Bow: on through the first
            a.gone = true; return true;
        }
        if (knight.chapel != null && knight.chapel.CanTarget && knight.chapel.Arrow(p, q, Mathf.Max(1, Mathf.RoundToInt(knight.attack * (power.TryGetValue(a, out float w9) ? w9 : 1f) * knight.Zeal(false))))) { LuminarHuntSound.Play("hit"); a.gone = true; return true; }   // a sanctum's guardian
        float best = float.MaxValue; Collider on = null; foreach (var h in Physics.RaycastAll(p, d, len, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) if (h.collider != null && !h.collider.transform.IsChildOf(transform) && h.distance < best) { best = h.distance; on = h.collider; }
        if (best == float.MaxValue) return false; a.x = p.x + d.x * best; a.y = p.y + d.y * best; a.z = p.z + d.z * best; a.wood = a.y > GroundAt(a.x, a.z) + 0.15;
        var butt = on.GetComponent<LuminarButt>(); if (butt != null) butt.Struck(p + d * best, knight); var man = on.GetComponent<LuminarStrawMan>(); if (man != null) man.Struck(Mathf.Max(1, Mathf.RoundToInt(knight.attack * (power.TryGetValue(a, out float w8) ? w8 : 1f) * knight.Zeal(false))), d);   // the training ground's
        return true;
    }

    // ---------- what comes of a shot ----------
    void Hit(R.Shot s)
    {
        LuminarHuntSound.Play("hit"); int paces = Mathf.RoundToInt((float)s.d / 0.76f);
        LuminarJournal.Toast(s.clean ? (s.wing ? $"On the wing! {paces} paces." : $"A clean shot: {paces} paces." + (s.unseen ? " It never knew you were there." : "")) : "Struck, but not clean. It won't go far: follow its tracks.");
        foreach (var id in R.MarksFor(s)) Earn(id);
    }
    public static int Marks() { int n = 0; foreach (var (id, _) in R.Marks) if (LuminarStory.Flags.Contains("hunt:" + id)) n++; return n; }
    void Earn(string id)
    {
        if (LuminarStory.Flags.Contains("hunt:" + id)) return; LuminarStory.SetFlag("hunt:" + id); string text = ""; foreach (var (i, t) in R.Marks) if (i == id) text = t; int n = Marks(); LuminarHuntSound.Play("good", 0.5f); LuminarProgress.GainXp(knight, 30);
        LuminarJournal.Write("hunt:" + id, "The hunt", $"One of Hunter Esau's marks: {char.ToLower(text[0]) + text.Substring(1)}. {n} of {R.Marks.Length}.");
        if (n == 3 || n == R.Marks.Length) LuminarJournal.Write("hunt:call" + n, "The hunt", n == 3 ? "Three marks. Hunter Esau at Thornwood said there'd be a better bow in it. I should go and see him." : "All six of Hunter Esau's marks. He'll want to hear about the White Hart.");
    }
    void Watch(float dt)   // the White Hart: nobody looses at him. Watch him, unseen
    {
        R.Beast h = null; foreach (var b in wood.beasts) if (b.k == R.Hart) h = b; if (h == null || LuminarStory.Flags.Contains("hunt:hart")) return; Vector3 at = new Vector3((float)h.x, (float)h.y + 1.2f, (float)h.z), to = at - orbit.transform.position; if (h.st != "graze" || !Near(h, 50f)) { hartSeen = Mathf.Max(0f, hartSeen - dt); return; }
        if (Vector3.Angle(orbit.transform.forward, to) > 24f || wood.Screened(me.x, me.z, h.x, h.z)) return; if (!hartTold) { hartTold = true; LuminarJournal.Toast("The White Hart. Leave your bow be. Only watch."); }
        hartSeen += dt; if (hartSeen > 10f) { Earn("hart"); LuminarJournal.Toast("“As the hart panteth after the water brooks, so panteth my soul after thee, O God.” (Psalm 42:1)"); }
    }
    void Track(double x, double z, double h) { var g = LuminarHuntArt.Put("Track", null, LuminarHuntArt.TrackMesh()); g.transform.SetPositionAndRotation(new Vector3((float)x, (float)GroundAt(x, z) + 0.02f, (float)z), Quaternion.Euler(0, (float)h * Mathf.Rad2Deg, 0)); tracks.Enqueue(g); while (tracks.Count > 90) Destroy(tracks.Dequeue()); }
    void TakeUp(R.Beast b)
    {
        PutAway(); knight.Work(LuminarKnight.Chores.Kneel, 1.8f, new Vector3((float)b.x, (float)b.y, (float)b.z), () =>
        {
            if (!wood.Gather(b, out var got)) return; LuminarGear.Add(got.meat, got.n); if (got.hide > 0) LuminarGear.Add("hide", got.hide); var it = LuminarGear.Get(got.meat);
            LuminarJournal.Toast($"You give thanks. +{got.n} {(it != null ? it.name.ToLower() : got.meat)}" + (got.hide > 0 ? ", and a hide" : "") + (got.clean && got.n > 1 ? " (one more for a clean shot)." : "."));
            if (told.Add("thanks")) actor.Say("The hunt", new[] { "You kneel and give thanks for the life given.", "“Every moving thing that liveth shall be meat for you; even as the green herb have I given you all things.” (Genesis 9:3)", "Gather dead wood under the trees. With three sticks you can lay a fire (U, or from the menu's Items page) and cook." });
        });
    }

    // ---------- making camp ----------
    public string MakeCamp()
    {
        if (land == null) return "Only out under the sky."; if (Sticks < 3) return $"A fire wants three sticks; you have {Sticks}. Look under the trees."; if (knight.Traversing || knight.Carrying || !knight.Grounded) return "Not just now.";
        if (LuminarClaw.Nearest(transform.position) is LuminarClaw c && Alive(c) && (c.transform.position - transform.position).magnitude < 20f) return "Not with demons this close. Deal with them first.";
        Vector3 at = transform.position + transform.forward * 1.4f; at.y = (float)GroundAt(at.x, at.z); if (Mathf.Abs(at.y - transform.position.y) > 0.6f) return "Face open, level ground."; if (LuminarWaterBody.SurfaceAt(at, out float w) && w > at.y) return "Not in the water.";
        if (wood.TrunkAt(at.x, at.z, 1.0) != null || Physics.CheckSphere(at + Vector3.up * 1.1f, 0.8f, knight.walls, QueryTriggerInteraction.Ignore)) return "Not here: face open ground.";
        PutAway(); LuminarHuntSound.Play("sticks"); knight.Work(LuminarKnight.Chores.Kneel, 1.8f, at, () => { LuminarGear.Add("stick", -3); LuminarCampfire.Light(at, actor); foreach (var b in wood.beasts) if (new Vector2((float)b.x - at.x, (float)b.z - at.z).magnitude < 22f) b.w = System.Math.Min(0.95, b.w + 0.3); }); return "You lay the fire...";
    }

    // ---------- showing it ----------
    readonly List<R.Beast> gone = new List<R.Beast>();
    void Show(float dt)
    {
        foreach (var b in wood.beasts) { if (!looks.TryGetValue(b, out var l)) looks[b] = l = new LuminarHuntArt.Look(b); l.Tick(dt, GroundAt); if (b.st == "down" && !toGather.ContainsKey(b)) { var beast = b; toGather[b] = LuminarHuntSpot.Make(actor, l.go.transform, "Give thanks for", "the " + b.k.name, 2.2f, _ => TakeUp(beast)); } }
        gone.Clear(); foreach (var kv in looks) if (!wood.beasts.Contains(kv.Key)) gone.Add(kv.Key); foreach (var b in gone) { Destroy(looks[b].go); looks.Remove(b); toGather.Remove(b); }
        for (int i = shafts.Count - 1; i >= 0; i--)
        {
            var s = shafts[i]; var a = s.a; if (a.gone) { Destroy(s.go); power.Remove(a); shafts.RemoveAt(i); continue; } Vector3 v = new Vector3((float)a.vx, (float)a.vy, (float)a.vz).normalized, p = new Vector3((float)a.x, (float)a.y, (float)a.z);
            if (a.on) s.go.transform.SetPositionAndRotation(p - v * 0.8f, Quaternion.LookRotation(v)); else if (!s.set) { s.set = true; s.go.transform.SetPositionAndRotation(p - v * 0.64f, Quaternion.LookRotation(v)); }
            else if ((s.go.transform.position - transform.position).magnitude < 1.7f && !holding) { Destroy(s.go); wood.arrows.Remove(a); power.Remove(a); shafts.RemoveAt(i); LuminarGear.Add("arrow"); }   // walk over it to have it back
        }
    }
    void LateUpdate() { if (bow == null) return; if (bow.go.activeSelf != Out) bow.go.SetActive(Out); if (Out && (rig == null || rig.handL == null)) bow.go.transform.SetPositionAndRotation(transform.position + Vector3.up * 1.4f + transform.forward * 0.6f, Quaternion.LookRotation(AimDirection)); }
    // LuminarRig puts it in his hand once his arms are where they'll be this frame
    public Transform BowAt => bow != null && bow.go != null ? bow.go.transform : null;
    public void Hold(Vector3 at, Quaternion turn) { if (bow == null) return; bow.Great(LuminarGreat.Of("bow") != ""); bow.go.transform.SetPositionAndRotation(at, turn); bow.Set(Draw, Arrows > 0 && !Between && zoom > 0.4f); }
    public float NockBack => -0.17f - Draw * 0.50f;

    // ---------- the eye, the wind and the ring ----------
    static Texture2D ring, white; static readonly Texture2D[] eyes = new Texture2D[9]; static Texture2D arrowTx; static GUIStyle style;
    static Texture2D Paint(int w, int h, System.Func<float, float, float> f) { var t = new Texture2D(w, h, TextureFormat.RGBA32, false); for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(f((x + 0.5f) / w * 2f - 1f, (y + 0.5f) / h * 2f - 1f)))); t.Apply(false); return t; }
    void OnGUI()
    {
        if (LuminarMenu.IsOpen || LuminarCampfire.IsOpen || knight == null || !knight.Health.Alive || !(Out || (wild && knight.Crouching && eye > 0.02f))) return;
        if (white == null)
        {
            white = Texture2D.whiteTexture; ring = Paint(128, 128, (x, y) => 1.6f - Mathf.Abs(Mathf.Sqrt(x * x + y * y) - 0.93f) * 60f); arrowTx = Paint(64, 64, (x, y) => (y > 0.05f ? (0.85f - y) * 0.75f - Mathf.Abs(x) : 0.16f - Mathf.Abs(x)) * (y > -0.85f && y < 0.85f ? 20f : 0f));
            for (int i = 0; i < 9; i++) { float open = 0.06f + i / 8f * 0.8f; eyes[i] = Paint(128, 64, (x, y) => Mathf.Max(1.5f - Mathf.Abs(Mathf.Abs(y) - open * (1f - x * x)) * 16f - (Mathf.Abs(x) > 0.98f ? 9f : 0f), (Mathf.Min(0.42f, open * 0.75f) - Mathf.Sqrt(x * x * 4f + y * y)) * 14f)); }
            style = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter }; style.normal.textColor = new Color(0.95f, 0.92f, 0.84f);
        }
        var keep = GUI.matrix; var col = GUI.color; float sx = Screen.width / 1920f, sy = Screen.height / 1080f; GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(sx, sy, 1f));
        if (wild) { GUI.color = eye > 0.97f ? new Color(1f, 0.48f, 0.35f) : eye > R.Alert ? new Color(1f, 0.78f, 0.3f) : new Color(1f, 0.96f, 0.85f, 0.4f + eye); GUI.DrawTexture(new Rect(910, 24, 100, 50), eyes[Mathf.Clamp(Mathf.RoundToInt(eye * 8f), 0, 8)]); }
        if (Out)
        {
            float px = 38f * sy / sx, r = zoom > 0.3f ? Mathf.Lerp(46f, 15f, Draw) : 9f; GUI.color = onGame ? new Color(1f, 0.82f, 0.24f, 0.95f) : new Color(1f, 1f, 1f, zoom > 0.3f ? 0.85f : 0.35f); float rx = r * sy / sx; GUI.DrawTexture(new Rect(960 - rx, 540 - r, rx * 2, r * 2), ring); GUI.DrawTexture(new Rect(960 - 2 * sy / sx, 538, 4 * sy / sx, 4), white);
            GUI.color = col; GUI.Label(new Rect(1700, 985, 200, 34), $"Arrows {Arrows}", style);
            if (wild && orbit != null) { GUI.Label(new Rect(1700, 118, 200, 30), "wind", style); GUI.color = new Color(0.85f, 0.94f, 1f, 0.9f); GUI.matrix = Matrix4x4.TRS(new Vector3(1800 * sx, 78 * sy, 0), Quaternion.Euler(0, 0, (float)wood.windA * Mathf.Rad2Deg - orbit.Planar.eulerAngles.y), new Vector3(sy, sy, 1f)); GUI.DrawTexture(new Rect(-px, -38, px * 2, 76), arrowTx); }
        }
        GUI.matrix = keep; GUI.color = col;
    }
}
