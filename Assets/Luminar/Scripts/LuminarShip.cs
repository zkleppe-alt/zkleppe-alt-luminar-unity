using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using S = LuminarSail;
using D9 = LuminarDeep;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// Your ship. She lies at Saltmere's Long Pier; go aboard, take the wheel, and sail the southern sea and its isles (Zak's sailing game on the phone, brought into the realm: the same ship, the same sea, the same
// places). At the wheel: A and D (or the stick) steer, W and S make and take in sail. E brings her alongside a pier, or drops the anchor and rows you ashore; Q leaves the wheel to walk about her deck while she lies
// at anchor; F (X) fishes over her side when she's slow
// (LuminarShip.Fishing); R (A) over the blue mark on the chart dives (LuminarShip.Dive); M opens the chart. What she's made of, and the shipwright who changes it: LuminarShip.Yard. Where she lies is saved.
[DefaultExecutionOrder(-10)]
public sealed partial class LuminarShip : MonoBehaviour
{
    [System.Serializable] public class Berth { public string name; public Vector3 at; public float yaw; public Vector3 land; }   // where she ties up (Unity's metres; y is the sea's level), which way she lies, and where he steps off
    [System.Serializable] public class Place { public string id, name, line, verse, where; public Vector3 at; public float r; }
    [System.Serializable] public class Canvas9 { public Transform boom; public MeshFilter cloth; public Vector3[] corners; public float belly; public bool gaff; }
    public Transform hull, wheel, flag, helmSpot, eyes, dinghy; public MeshFilter flagCloth; public Canvas9[] sails; public Berth[] berths; public Place[] places; public GameObject board, takeWheel, stepOff; public GameObject[] calls; public Material wakeMat; public float mastTop = 9.9f;

    public static LuminarShip Aboard { get; private set; }   // the ship he's on, if he is
    public static bool HandsFull => Aboard != null && (Aboard.he == Where.Helm || Aboard.he == Where.Fish || Aboard.he == Where.Dive);   // his hands are on the wheel, or the rod: no sword in them
    public float Speed => Mathf.Abs(boat.v); public float Knots => boat.Knots;
    enum Where { Off, Helm, Deck, Fish, Dive } Where he = Where.Off; readonly S.Boat boat = new S.Boat(); LuminarKnight knight; LuminarInteractor actor; CharacterController motor; LuminarRig rig; LuminarOrbit orbit; bool busy, leaving, chart, sits; float back0, high0; Transform eye0; LayerMask walls0; float idle, veil, veilTo, swing, steer, canvas, saveIn; bool swung; Berth nearBerth; Vector3 shore; bool shoreNear; static float Level => LuminarSea.Main != null ? LuminarSea.Main.level : 20f;
    S.Sky Sky => LuminarSea.Main != null ? LuminarSea.Main.sky : still; readonly S.Sky still = new S.Sky();

    void Awake() { Settle9(); foreach (var s in sails) { s.cloth.sharedMesh = Cloth(); } if (flagCloth != null) flagCloth.sharedMesh = FlagMesh(); BuildWake(); Moor(0); if (dinghy != null) dinghy.gameObject.SetActive(false); }
    void OnEnable() { LuminarGame.Applied += Restore; }
    void OnDisable() { LuminarGame.Applied -= Restore; if (Aboard == this) Aboard = null; if (yard == this) yard = null; letters.Listen(false); if (buzzing && Gamepad.current != null) Gamepad.current.SetMotorSpeeds(0f, 0f); buzzing = false; LuminarSmoothness.AtSea = 0f; }
    void OnDestroy() { if (wakeMesh != null) Destroy(wakeMesh); foreach (var m in dyed) Destroy(m); foreach (var m in cut) Destroy(m); }

    // ---------- where she lies ---------- kept as a flag: ship:at=x;z;yaw (tenths of a metre, degrees)
    void Moor(int i) { if (berths == null || i >= berths.Length) return; var b = berths[i]; Put(b.at.x, b.at.z, b.yaw); }
    void Put(float X, float Z, float yaw) { boat.x = X; boat.z = -Z; boat.yaw = S.Wrap(Mathf.PI - yaw * Mathf.Deg2Rad); boat.v = boat.side = boat.r = boat.sail = boat.helm = boat.y = boat.pitch = boat.roll = boat.heel = 0f; boat.anchor = true; wake.Clear(); Pose(); }
    float Yaw => 180f - boat.yaw * Mathf.Rad2Deg;
    void Remember() { LuminarStory.Flags.RemoveWhere(f => f.StartsWith("ship:at=") || f == "ship:aboard"); LuminarStory.Flags.Add($"ship:at={Mathf.RoundToInt(boat.x * 10f)};{Mathf.RoundToInt(-boat.z * 10f)};{Mathf.RoundToInt(Mathf.Repeat(Yaw, 360f))}"); if (he != Where.Off) LuminarStory.Flags.Add("ship:aboard"); }
    void Restore()
    {
        told = null; Dress(); bool on = false; string at = null; foreach (var f in LuminarStory.Flags) { if (f == "ship:aboard") on = true; else if (f.StartsWith("ship:at=")) at = f.Substring(8); } if (at == null) { if (he == Where.Off) Moor(0); return; } var p = at.Split(';'); if (p.Length != 3 || !int.TryParse(p[0], out int x) || !int.TryParse(p[1], out int z) || !int.TryParse(p[2], out int y)) return;
        if (he == Where.Helm || he == Where.Fish || he == Where.Dive) Release(); he = Where.Off; if (Aboard == this) Aboard = null; Put(x / 10f, z / 10f, y); if (on) StartCoroutine(Resume());
    }
    IEnumerator Resume() { yield return null; yield return null; var k = LuminarKnight.Main; bool home = ComingHome; ComingHome = false; if (k != null && home) { var c = k.GetComponent<CharacterController>(); if (c != null) c.enabled = false; k.transform.position = helmSpot.position; } if (k != null && (home || Far(k.transform.position) < 60f) && Take(k.GetComponent<LuminarInteractor>())) { AtWheel(); } }   // he saved at sea: back at the wheel
    float Far(Vector3 p) { Vector3 d = p - transform.position; d.y = 0f; return d.magnitude; }

    // ---------- coming aboard, and leaving ----------
    public void Use(string what, int which, LuminarInteractor who, LuminarUsePoint at = null)
    {
        if (who != null && at != null && what.StartsWith("word:")) { Word(what.Substring(5), at, who); return; } if (busy || who == null) return; actor = who; if (what == "board") StartCoroutine(Board(who)); else if (what == "wheel") StartCoroutine(Board(who)); else if (what == "off") { var b = Alongside(3f); if (b != null) StartCoroutine(StepOff(b.land)); } else if (what == "call") StartCoroutine(Call(which)); else if (what == "row") StartCoroutine(RowBack(who)); else if (what == "yard") StartCoroutine(Shipwright(which, who));
    }
    bool Take(LuminarInteractor who)
    {
        if (who == null) return false; knight = who.GetComponent<LuminarKnight>(); motor = who.GetComponent<CharacterController>(); rig = who.GetComponent<LuminarRig>(); if (knight == null || motor == null || knight.Steed != null || knight.Carrying) return false; actor = who; orbit = knight.orbit; if (knight.Hunt != null) knight.Hunt.PutAway();
        actor.ExternalLock = true; knight.enabled = false; motor.enabled = false; if (rig != null) rig.carried = true; return true;
    }
    void AtWheel()
    {
        Dress(); he = Where.Helm; Aboard = this; leaving = false; boat.anchor = true; if (rig != null) { rig.after -= Hands; rig.after += Hands; } if (dinghy != null) dinghy.gameObject.SetActive(false); LuminarSmoothness.AtSea = 1700f; Stand();
        if (orbit != null) { if (eye0 == null) { eye0 = orbit.target; back0 = orbit.distance; high0 = orbit.pivotHeight; } orbit.target = eyes; orbit.distance = 16f; orbit.pivotHeight = 0f; orbit.focus = null; orbit.Face(Yaw); } idle = 9f;
        if (!LuminarStory.Flags.Contains("ship:met")) { LuminarStory.Flags.Add("ship:met"); LuminarJournal.Write("ship:met", "The southern sea", "I have a ship, at the end of Saltmere's Long Pier. There are isles to the south that aren't on Mario's maps."); Banner("Your ship", "South is open water. W makes sail, A and D steer, M is the chart.", "", ""); }
    }
    void Release()   // his own feet, and his own eyes, again
    {
        if (he == Where.Fish) StopFishing(false); if (he == Where.Dive) Surface(); if (rig != null) { rig.after -= Hands; rig.carried = false; } if (orbit != null && eye0 != null) { orbit.target = eye0; orbit.distance = back0; orbit.pivotHeight = high0; eye0 = null; } chart = false; if (motor != null) motor.enabled = true; if (knight != null) knight.enabled = true; if (actor != null) actor.ExternalLock = false;
    }
    IEnumerator Board(LuminarInteractor who)
    {
        if (!Take(who)) { LuminarJournal.Toast("Put down what you're carrying first."); yield break; } busy = true; Vector3 from = who.transform.position; Quaternion turned = who.transform.rotation; bool step = (from - helmSpot.position).magnitude < 14f; if (step) { if (rig != null) rig.carried = false; for (float t = 0f; t < 1f; t += Time.deltaTime / 1.1f) { float u = Mathf.SmoothStep(0f, 1f, t); Vector3 p = Vector3.Lerp(from, helmSpot.position, u); p.y += Mathf.Sin(u * Mathf.PI) * 0.35f; who.transform.SetPositionAndRotation(p, Quaternion.Slerp(turned, helmSpot.rotation, u)); yield return null; } if (rig != null) rig.carried = true; }
        else { yield return Dark(); } AtWheel(); veilTo = 0f; LuminarHuntSound.Play("wood", 0.4f); busy = false;
    }
    IEnumerator Dark() { veilTo = 1f; while (veil < 0.98f) yield return null; }
    IEnumerator StepOff(Vector3 land)
    {
        busy = true; bool helm = he == Where.Helm; if (!helm && !Take(actor)) { busy = false; yield break; } yield return Dark(); boat.anchor = true; boat.sail = 0f; if (Alongside(60f) is Berth b && (b.land - land).sqrMagnitude < 1f) Put(b.at.x, b.at.z, b.yaw); Vector3 face = land - transform.position; face.y = 0f; he = Where.Off; if (Aboard == this) Aboard = null; LuminarSmoothness.AtSea = 0f; Release(); string sold = Alongside(60f) != null ? Sell() : ""; if (sold != "") LuminarJournal.Toast(sold); LuminarGame.Place(knight, land + Vector3.up * 0.06f, face.sqrMagnitude > 0.01f ? Quaternion.LookRotation(face).eulerAngles.y : 0f); Remember(); if (LuminarGame.Current != null) LuminarGame.Current.Save(); veilTo = 0f; busy = false;
    }
    IEnumerator RowAshore()
    {
        Vector3 land = shore; yield return StepOff(land); if (dinghy != null) { Vector3 d = transform.position - land; d.y = 0f; d.Normalize(); Vector3 p = land; for (float r = 0f; r < 24f; r += 0.5f) { p = land + d * r; if (S.Ground(p.x, p.z) < -0.25f) break; } p.y = Level - 0.25f; dinghy.SetPositionAndRotation(p, Quaternion.LookRotation(d)); dinghy.gameObject.SetActive(true); }
    }
    IEnumerator RowBack(LuminarInteractor who) { if (!Take(who)) { LuminarJournal.Toast("Put down what you're carrying first."); yield break; } busy = true; yield return Dark(); AtWheel(); veilTo = 0f; busy = false; }
    IEnumerator Call(int i) { busy = true; yield return Dark(); Moor(i); if (dinghy != null) dinghy.gameObject.SetActive(false); Remember(); veilTo = 0f; LuminarJournal.Toast("The harbour lads bring her round."); busy = false; }
    Berth Alongside(float within) { Berth best = null; float d = within; foreach (var b in berths) { Vector3 q = b.at - transform.position; q.y = 0f; if (q.magnitude < d) { d = q.magnitude; best = b; } } return best; }

    // somewhere to land, within a row of her: a beach or a low bank, and dry. Two ways are looked along each frame, all round in a quarter of a second (looking every way at once made the game catch its breath)
    int bearing; float landBest = 64f; Vector3 landAt;
    void LookAshore()
    {
        Vector3 me = transform.position; for (int n = 0; n < 2; n++)
        {
            Vector3 d = Quaternion.Euler(0, bearing * 12f, 0) * Vector3.forward; for (float r = 8f; r < landBest; r += 2f) { Vector3 p = me + d * r; float g = S.Ground(p.x, p.z); if (g < 0.35f) continue; if (g < 3.4f && Physics.Raycast(new Vector3(p.x, Level + 9f, p.z), Vector3.down, out RaycastHit h, 10f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && h.normal.y > 0.75f && h.point.y > Level + 0.25f && h.point.y < Level + 4f && !h.collider.transform.IsChildOf(transform) && !Physics.CheckCapsule(h.point + Vector3.up * 0.45f, h.point + Vector3.up * 1.5f, 0.3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) { landBest = r; landAt = h.point; } break; }
            if (++bearing >= 30) { bearing = 0; shoreNear = landBest < 64f; if (shoreNear) shore = landAt; landBest = 64f; }
        }
    }

    // ---------- each frame ----------
    void Update()
    {
        float dt = Even(Mathf.Min(Time.deltaTime, 0.1f)); if (dt <= 0f) return; veil = Mathf.MoveTowards(veil, veilTo, Time.deltaTime / 0.35f); steer = canvas = 0f; bool sailing = he == Where.Helm && !busy; Found(); YardKeys(); if (he == Where.Fish) { if (!LuminarMenu.IsOpen && !busy) FishKeys(); else holding = tapped = false; }
        if (sailing && !asking && !LuminarMenu.IsOpen) Keys(dt); if (sailing && leaving) { boat.anchor = true; boat.Rest(dt); if (Mathf.Abs(boat.v) < 0.12f && Mathf.Abs(boat.y) < 0.02f && Mathf.Abs(boat.pitch) + Mathf.Abs(boat.roll) < 0.01f) { boat.Rest(9f); ToDeck(); } }
        else if (he == Where.Helm) { for (float left = dt; left > 0f; left -= 0.034f) boat.Tick(Mathf.Min(left, 0.034f), chart ? 0f : steer, chart ? 0f : canvas, Sky); if (boat.said == "gust") { Say("A gust! She leaps."); LuminarHuntSound.Play("wings", 0.3f); } else if (boat.said == "touch") { Say("She touches, and slides off."); LuminarHuntSound.Play("wood", 0.5f); } }
        else if (he == Where.Fish) { for (float left = dt; left > 0f; left -= 0.034f) boat.Tick(Mathf.Min(left, 0.034f), 0f, 0f, Sky); }
        else boat.Rest(dt);
        Pose();   // (here, before the camera looks: left till later the view trailed her by a frame, and every uneven frame showed as a jolt)
        FishTick(dt); DiveTick(dt); Asked(); Buzz(dt); Gulls(dt); Drops(dt); Places(); Marks(); Reef(); Turned(); if (he == Where.Deck) { Vector3 l = transform.InverseTransformPoint(knight.transform.position); if (Mathf.Abs(l.x) > 2.7f || Mathf.Abs(l.z) > LN + 1.8f || l.y < 0.2f) { he = Where.Off; Aboard = null; LuminarSmoothness.AtSea = 0f; Remember(); } }
        bool off = he == Where.Off && !busy && page == Page.Shut; var k = LuminarKnight.Main; Show(board, off); Show(takeWheel, he == Where.Deck && !busy); Show(stepOff, he == Where.Deck && !busy && Alongside(3f) != null); if (calls != null) for (int i = 0; i < calls.Length; i++) Show(calls[i], off && Far(berths[i].at) > 12f); if (dinghy != null && dinghy.gameObject.activeSelf && Far(dinghy.position) > 90f) dinghy.gameObject.SetActive(false);
        if (he != Where.Off && (saveIn -= dt) < 0f) { saveIn = 10f; Remember(); } sayT -= dt; bannerT -= dt;
    }
    static void Show(GameObject g, bool on) { if (g != null && g.activeSelf != on) g.SetActive(on); }
    void ToDeck() { leaving = false; he = Where.Deck; Aboard = this; Pose(); Vector3 at = transform.TransformPoint(new Vector3(0.9f, 1.55f, -3.9f)); Release(); LuminarGame.Place(knight, at, Yaw); Say("She lies at anchor. Walk about; the wheel's where you left it."); }

    float nextE; bool stickUp;
    void Keys(float dt)
    {
        var k = Keyboard.current; var g = Gamepad.current; Vector2 a = g != null ? g.leftStick.ReadValue() : Vector2.zero; if (Mathf.Abs(a.x) < 0.14f) a.x = 0f; if (Mathf.Abs(a.y) < 0.35f) a.y = 0f;
        if (k != null) { a.x += (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0); a.y += (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0); } steer = Mathf.Clamp(a.x, -1f, 1f); canvas = Mathf.Clamp(a.y, -1f, 1f);
        if ((k != null && k.mKey.wasPressedThisFrame) || (g != null && g.dpad.up.wasPressedThisFrame)) { chart = !chart; LuminarSounds.Play("blip", 1.2f); } if (chart) { if ((k != null && k.eKey.wasPressedThisFrame) || (g != null && (g.buttonEast.wasPressedThisFrame || g.buttonNorth.wasPressedThisFrame))) chart = false; return; }
        var m = Mouse.current; if (m != null && m.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; } if (k != null && k.escapeKey.wasPressedThisFrame) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        bool looked = (m != null && m.delta.ReadValue().sqrMagnitude > 4f) || (g != null && g.rightStick.ReadValue().sqrMagnitude > 0.05f); idle = looked ? 0f : idle + dt; if (orbit != null && idle > 2.5f && Speed > 1f) orbit.Drift(Yaw, 1f - Mathf.Exp(-dt * 0.9f), 13f, 1f - Mathf.Exp(-dt * 0.5f));
        nearBerth = Alongside(55f); if (Speed > 6f) { shoreNear = false; bearing = 0; landBest = 64f; } else LookAshore();
        bool e = (k != null && k.eKey.wasPressedThisFrame) || (g != null && g.buttonNorth.wasPressedThisFrame), q = (k != null && k.qKey.wasPressedThisFrame) || (g != null && g.buttonEast.wasPressedThisFrame); if ((k != null && k.fKey.wasPressedThisFrame) || (g != null && g.buttonWest.wasPressedThisFrame)) { Fish(); return; } if (atBreak != null && ((k != null && k.rKey.wasPressedThisFrame) || (g != null && g.buttonSouth.wasPressedThisFrame))) { Paddle(); return; } if (overReef && ((k != null && k.rKey.wasPressedThisFrame) || (g != null && g.buttonSouth.wasPressedThisFrame))) { Plunge(); return; } Weather9(k); if (leaving && (canvas > 0f || e)) leaving = false;
        if (e) { if (nearBerth != null) { if (Speed < 5f) StartCoroutine(StepOff(nearBerth.land)); else Say("Slow her down first. S takes in sail."); } else if (shoreNear) { if (Speed < 5f) StartCoroutine(RowAshore()); else Say("Slow her down first. S takes in sail."); } } else if (q) { leaving = true; Say("Down goes the anchor."); LuminarHuntSound.Play("earth", 0.4f); }
    }
    // (in the test world only: B brings the next weather, so that a storm needn't be waited for)
    void Weather9(Keyboard k) { if (k == null || !k.bKey.wasPressedThisFrame || LuminarVillageClock.Main == null || !LuminarVillageClock.Main.testKeys) return; Sky.Turn(Sky.Kind + 1); Say("(Testing) " + Sky.Name + ". Give it half a minute to come on."); }
    int weather = -1; void Turned() { int k = Sky.Kind; if (weather >= 0 && k != weather && he != Where.Off && he != Where.Dive) { if (k == S.Sky.Mist) Say("A mist is coming down on the water."); else if (k == S.Sky.Storm) Say("The sky blackens to windward. Here comes a blow."); else if (weather == S.Sky.Storm) Say("The worst of it has gone by."); else if (weather == S.Sky.Mist) Say("The mist is lifting."); } weather = k; }
    void Places()
    {
        if (he == Where.Off || places == null) return; Vector3 p = transform.position; foreach (var q in places) { Vector3 d = q.at - p; d.y = 0f; float far = q.r * 1.25f + 70f; if (d.sqrMagnitude > far * far || LuminarStory.Flags.Contains("sea:seen:" + q.id)) continue; LuminarStory.Flags.Add("sea:seen:" + q.id); Banner(q.name, q.line, q.verse, q.where); LuminarSounds.Play("levelUp", 0.5f); string word = ""; foreach (var w in LuminarShipParts.Words) if (w.place == q.id) { bLine += $"   {w.greek}, {w.said}: {w.means}"; word = $" A word to keep: {w.greek}, {w.said}, {w.means}."; } LuminarJournal.Write("sea:" + q.id, "The southern sea", q.name + ". " + q.line + word); return; }
    }

    // ---------- how she sits, and how he stands ----------
    // the time that has gone, let out evenly: a frame that takes a little longer than the last doesn't throw her forward, and nothing's lost
    float even = -1f, owing;
    float Even(float dt) { if (even < 0f || Mathf.Abs(owing) > 0.25f) { even = dt; owing = 0f; } even += (dt - even) * 0.12f; owing += dt - even; float back = owing * 0.08f; owing -= back; return Mathf.Max(0.001f, even + back); }

    void LateUpdate() { Rig(Time.deltaTime); Wake(Time.deltaTime); if (he == Where.Helm || he == Where.Fish || he == Where.Dive) Stand(); StringOut(); }
    void Pose()
    {
        transform.SetPositionAndRotation(new Vector3(boat.x, Level + boat.y, -boat.z), Quaternion.Euler(-boat.pitch * Mathf.Rad2Deg, Yaw, (boat.heel - boat.roll) * Mathf.Rad2Deg)); if (eyes != null) { eyes.position = new Vector3(boat.x, Level + boat.y * 0.4f + 3.9f, -boat.z) + Quaternion.Euler(0, Yaw, 0) * Vector3.forward * 1.5f; eyes.rotation = Quaternion.Euler(0, Yaw, 0); }
    }
    void Stand()
    {
        if (he == Where.Fish) { knight.transform.SetPositionAndRotation(transform.TransformPoint(new Vector3(0.95f, 1.05f, -0.35f)), Quaternion.Euler(0f, Yaw + 90f - (angler != null && angler.enabled ? angler.Turn * Mathf.Rad2Deg : 0f), 0f)); return; }
        var f = Quaternion.Euler(-boat.pitch * Mathf.Rad2Deg * 0.5f, Yaw, (boat.heel - boat.roll) * Mathf.Rad2Deg * 0.45f); knight.transform.SetPositionAndRotation(helmSpot.position, f);
    }
    void Hands()   // on the wheel's rim, and they go round with it a little way
    {
        if (he != Where.Helm || rig == null || rig.handR == null || rig.handL == null || busy) return; float turn = -boat.helm * 24f; foreach (int s in new[] { -1, 1 }) { float a = (s > 0 ? 22f : 158f) + turn; Vector3 rim = Quaternion.Euler(0, 0, a) * Vector3.right * 0.43f, along = Quaternion.Euler(0, 0, a) * Vector3.up * s; Vector3 at = wheel.parent.TransformPoint(wheel.localPosition + rim + Vector3.back * 0.04f), d = wheel.parent.TransformDirection(along); LuminarGrip.Hold(rig, s > 0, at, d, Vector3.down * 0.8f + rig.transform.right * (s * 0.5f)); }
    }

    // ---------- her canvas ---------- (look.js: Sail.set, Ship.tick)
    const int CN = 9; static int[] clothTris;
    static Mesh Cloth()
    {
        var m = new Mesh { name = "Sail" }; m.MarkDynamic(); int w = CN + 1; var uv = new Vector2[w * w]; var c = new Color[w * w]; if (clothTris == null) { var t = new List<int>(); for (int i = 0; i < CN; i++) for (int j = 0; j < CN; j++) { int a = i * w + j; t.AddRange(new[] { a, a + 1, a + w, a + 1, a + w + 1, a + w }); } clothTris = t.ToArray(); }
        for (int i = 0; i < w; i++) for (int j = 0; j < w; j++) { uv[i * w + j] = new Vector2(j / (float)CN, 1f - i / (float)CN); c[i * w + j] = new Color(1f, 1f, 1f, 1f); } m.vertices = new Vector3[w * w]; m.uv = uv; m.colors = c; m.triangles = clothTris; return m;
    }
    readonly Vector3[] pts = new Vector3[(CN + 1) * (CN + 1)]; float shownSail = -1f;
    void Set(Canvas9 s, float up, float belly, float t)
    {
        var c = s.corners; int k = 0; for (int i = 0; i <= CN; i++) for (int j = 0; j <= CN; j++)
            {
                float v = i / (float)CN, u = j / (float)CN, w = Mathf.Sin(u * Mathf.PI) * Mathf.Sin((0.12f + 0.88f * v) * Mathf.PI * 0.62f), fl = 0.05f * Mathf.Sin(t * 6f + u * 7f + v * 4f) * (1f - Mathf.Min(1f, Mathf.Abs(belly))) * u; Vector3 top = Vector3.Lerp(c[0], c[1], u), foot = Vector3.Lerp(c[3], c[2], u), p = Vector3.Lerp(top, foot, v);
                float dn = S.Smooth(0.22f, 0f, up), ra = (0.13f + 0.03f * Mathf.Sin(u * 23f)) * (1f - 0.35f * u), aa = v * 2f * Mathf.PI * 1.02f, y = Mathf.Lerp(Mathf.Lerp(foot.y, p.y, up), foot.y + 0.13f + ra * Mathf.Cos(aa), dn), z = Mathf.Lerp(Mathf.Lerp(foot.z, p.z, Mathf.Sqrt(up)), foot.z, dn);
                pts[k++] = new Vector3(-(p.x + dn * ra * Mathf.Sin(aa) + w * belly * s.belly * up + fl * S.Smooth(0f, 0.3f, up)), y, z);
            }
        var m = s.cloth.sharedMesh; m.SetVertices(pts); m.RecalculateNormals(); m.RecalculateBounds();
    }
    float lastSide = 1f; Mesh flagMesh; Vector3[] flagPts;
    void Rig(float dt)
    {
        var cam = Camera.main; if (cam != null && (cam.transform.position - transform.position).sqrMagnitude > 900f * 900f) return; float t = Time.time, rel = S.Wrap(Sky.dir - boat.yaw), wx = Mathf.Sin(rel), wz = Mathf.Cos(rel); float sd = Mathf.Abs(wx) < 0.12f ? lastSide : wx >= 0f ? 1f : -1f; lastSide = sd; float want = sd * (wz > 0f ? Mathf.Lerp(0.95f, 1.3f, wz) : Mathf.Lerp(0.95f, 0.20f, -wz)); if (!swung) { swing = want; swung = true; } swing += (want - swing) * Mathf.Min(1f, dt * 1.6f); if (he == Where.Off && boat.sail < 0.02f) { want = swing = 0f; }
        float bl = Mathf.Clamp(Sky.wind, 0.5f, 1.3f) * (boat.boost > 0f ? 1.25f : 1f), belly = Mathf.Clamp(swing * 1.4f, -1f, 1f) * bl; Row(dt); second = false; bool moving = boat.sail > 0.001f || Mathf.Abs(shownSail - boat.sail) > 0.0005f; shownSail = boat.sail; foreach (var s in sails) { if (s.gaff) { s.boom.localRotation = Quaternion.Euler(0, swing * (second ? 0.92f : 1f) * Mathf.Rad2Deg, 0); second = true; } if (moving || s.cloth.sharedMesh.bounds.size.sqrMagnitude < 0.01f) Set(s, boat.sail, belly * (s.gaff ? 1f : 1.2f), t); }
        if (wheel != null) wheel.localRotation = Quaternion.Slerp(wheel.localRotation, Quaternion.Euler(0, 0, -boat.helm * 149f), Mathf.Min(1f, dt * 6f)); if (flag != null) { flag.localRotation = Quaternion.Euler(0, 90f - rel * Mathf.Rad2Deg, 0); int n = flagPts.Length / 2; for (int i = 0; i < n; i++) { float x = i / (n - 1f) * 1.7f, z = 0.17f * x * Mathf.Sin(t * 7f - x * 4f); flagPts[i * 2] = new Vector3(-x, 0.21f, z); flagPts[i * 2 + 1] = new Vector3(-x, -0.21f, z); } flagMesh.vertices = flagPts; flagMesh.RecalculateNormals(); }
    }
    Mesh FlagMesh()
    {
        const int n = 9; flagPts = new Vector3[n * 2]; var c = new Color[n * 2]; var t = new List<int>(); for (int i = 0; i < n; i++) { float x = i / (n - 1f) * 1.7f; flagPts[i * 2] = new Vector3(-x, 0.21f, 0); flagPts[i * 2 + 1] = new Vector3(-x, -0.21f, 0); c[i * 2] = c[i * 2 + 1] = new Color(0.20f, 0.35f, 0.72f); if (i + 1 < n) { int a = i * 2; t.AddRange(new[] { a, a + 1, a + 2, a + 1, a + 3, a + 2 }); } }
        flagMesh = new Mesh { name = "Masthead flag", vertices = flagPts, colors = c, triangles = t.ToArray() }; flagMesh.MarkDynamic(); flagMesh.RecalculateNormals(); flagMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4f); return flagMesh;
    }

    // ---------- her wake ----------
    sealed class Track { public float x, z, sx, sz, t, s; } const int WN = 60, WC = 7; readonly List<Track> wake = new List<Track>(); Mesh wakeMesh; readonly Vector3[] wp = new Vector3[WN * WC]; readonly Color[] wc = new Color[WN * WC];
    void BuildWake()
    {
        if (wakeMat == null) return; wakeMesh = new Mesh { name = "Wake" }; wakeMesh.MarkDynamic(); var uv = new Vector2[WN * WC]; var t = new List<int>(); for (int i = 0; i < WN; i++) for (int j = 0; j < WC; j++) { uv[i * WC + j] = new Vector2(j / (WC - 1f), i / (WN - 1f)); if (i + 1 < WN && j + 1 < WC) { int a = i * WC + j; t.AddRange(new[] { a, a + 1, a + WC, a + 1, a + WC + 1, a + WC }); } }
        wakeMesh.vertices = wp; wakeMesh.uv = uv; wakeMesh.colors = wc; wakeMesh.triangles = t.ToArray(); wakeMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f); var g = new GameObject("Her wake"); g.transform.SetParent(transform.parent, false); g.transform.position = Vector3.zero; g.AddComponent<MeshFilter>().sharedMesh = wakeMesh; wakeDraws = g.AddComponent<MeshRenderer>(); wakeDraws.sharedMaterial = wakeMat; wakeDraws.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; wakeDraws.enabled = false;
    }
    MeshRenderer wakeDraws;
    void Wake(float dt)
    {
        if (wakeMesh == null) return; if (he != Where.Helm && wake.Count == 0) { wakeDraws.enabled = false; return; } float fx = Mathf.Sin(boat.yaw), fz = Mathf.Cos(boat.yaw), hx = boat.x + fx * 4.4f, hz = boat.z + fz * 4.4f, sp = Mathf.Clamp01((Mathf.Abs(boat.v) - 0.8f) / 6f); if (wake.Count == 0 || new Vector2(wake[0].x - hx, wake[0].z - hz).magnitude > 1.3f) { wake.Insert(0, new Track { x = hx, z = hz, sx = fz, sz = -fx, s = sp }); if (wake.Count > WN) wake.RemoveAt(WN); }
        bool any = false; float A = Sky.amp; for (int i = 0; i < WN; i++)
        {
            var p = wake[Mathf.Min(i, wake.Count - 1)]; if (i < wake.Count) p.t += dt; float x = i == 0 ? hx : p.x, z = i == 0 ? hz : p.z, w = 0.35f + p.t * (0.55f + 0.5f * p.s) + (i > 0 ? 0.9f * Mathf.Min(1f, i / 3f) : 0f), g = Mathf.Min(1f, p.t / 9f + i / (float)WN * 0.35f), o = i >= wake.Count - 1 ? 0f : p.s * (1f - g); any |= o > 0.01f; float amp = A * S.Damp(p.x, -p.z);
            for (int j = 0; j < WC; j++) { float u = j / (WC - 1f) * 2f - 1f, X = x + p.sx * u * w, Z = z + p.sz * u * w; int k = i * WC + j; wp[k] = new Vector3(X, Level + S.Chop(X, Z, Sky.t, amp) + S.Rise(X, Z, Sky.t) + 0.06f, -Z); wc[k] = new Color(1f, 1f, 1f, o); }
        }
        wakeDraws.enabled = any; if (!any) { if (he != Where.Helm) wake.Clear(); return; } wakeMesh.vertices = wp; wakeMesh.colors = wc;
    }

    // ---------- who sails with him ---------- (LuminarCompanion asks) the turtle and the Sea Dragon swim beside her; the dove roosts at the masthead and now and then flies round; the lion lies by the bow
    float roost, round;
    public void Mate(LuminarSteed m, string key)
    {
        float dt = Time.deltaTime; var body = m.GetComponent<CharacterController>();
        if (key == "steadfast") { m.puppet = false; m.gait = LuminarSteed.Gait.Swim; if (body != null && body.height < 1.3f) m.swimDepth = 0.22f; m.gallop = Mathf.Max(m.gallop, 15f); m.hasLead = true; Vector3 side = transform.position + Quaternion.Euler(0, Yaw, 0) * new Vector3(6.2f, 0f, 1.5f + Speed * 0.9f); m.lead = side; Vector3 d = m.transform.position - transform.position; d.y = 0f; if (d.magnitude > 34f || Mathf.Abs(m.transform.position.y - Level) > 6f) { if (body != null) body.enabled = false; m.transform.SetPositionAndRotation(new Vector3(side.x, Level - 0.5f, side.z), Quaternion.Euler(0, Yaw, 0)); if (body != null) body.enabled = true; } return; }
        m.puppet = true; if (body != null && body.enabled) body.enabled = false;
        if (key == "grace") { roost += dt; if (round > 0f) { round -= dt; float u = 1f - round / 13f, a = Yaw + u * 720f, r = 9.5f * Mathf.Sin(Mathf.Clamp01(Mathf.Min(u, 1f - u) * 5f) * Mathf.PI / 2f); Vector3 o = Quaternion.Euler(0, a, 0) * Vector3.forward * r; m.transform.SetPositionAndRotation(transform.TransformPoint(new Vector3(0f, mastTop + 0.55f, 0.9f)) + o + Vector3.up * (Mathf.Sin(u * Mathf.PI * 3f) * 1.2f + r * 0.1f), Quaternion.Euler(0, a + 90f, -18f * r / 9.5f)); m.PuppetSpeed(8f); } else { m.transform.SetPositionAndRotation(transform.TransformPoint(new Vector3(0f, mastTop + 0.55f, 0.9f)), Quaternion.Euler(0, Yaw, 0)); m.PuppetSpeed(0f); if (roost > 32f) { roost = 0f; round = 13f; } } return; }
        m.transform.SetPositionAndRotation(transform.TransformPoint(new Vector3(0f, 1.07f, 3.75f)), transform.rotation * Quaternion.Euler(0, 24f, 0)); m.PuppetSpeed(0f);
    }

    // ---------- what's written on the screen ----------
    string say = "", bTitle = "", bLine = "", bVerse = ""; float sayT, bannerT; GUIStyle big, mid, small, left; Texture2D chartPic, dot;
    void Say(string s) { say = s; sayT = 3.5f; } void Banner(string t, string l, string v, string w) { bTitle = t; bLine = l; bVerse = string.IsNullOrEmpty(v) ? "" : $"“{v}”  {w}"; bannerT = bVerse == "" ? 6f : 9f; }
    void Styles() { if (big != null) return; big = new GUIStyle(GUI.skin.label) { fontSize = 52, alignment = TextAnchor.MiddleCenter }; mid = new GUIStyle(big) { fontSize = 27, wordWrap = true }; small = new GUIStyle(big) { fontSize = 22, wordWrap = true }; left = new GUIStyle(small) { alignment = TextAnchor.MiddleLeft }; foreach (var s in new[] { big, mid, small, left }) s.normal.textColor = Color.white; dot = Texture2D.whiteTexture; }
    void Words(Rect r, string s, GUIStyle st, Color c) { var keep = st.normal.textColor; st.normal.textColor = new Color(0.03f, 0.10f, 0.16f, c.a * 0.85f); GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, st); st.normal.textColor = c; GUI.Label(r, s, st); st.normal.textColor = keep; }
    void Fill(Rect r, Color c) { var k = GUI.color; GUI.color = c; GUI.DrawTexture(r, dot); GUI.color = k; }
    void Arrow(Vector2 at, float degrees, float size, Color c) { var k = GUI.matrix; LuminarUi.Turn(degrees, at); Fill(new Rect(at.x - 2, at.y - size * 0.35f, 4, size * 0.85f), c); var k2 = GUI.matrix; foreach (float s in new[] { -1f, 1f }) { GUI.matrix = k2; Vector2 tip = new Vector2(at.x, at.y - size * 0.5f); LuminarUi.Turn(s * 32f, tip); Fill(new Rect(tip.x - 2, tip.y, 4, size * 0.42f), c); } GUI.matrix = k; }
    void OnGUI()
    {
        if (LuminarMenu.IsOpen) return; if (he == Where.Off && veil <= 0f && bannerT <= 0f && page == Page.Shut && sayT <= 0f) return; Styles(); var keep = GUI.matrix; float sc = Screen.height / 1080f, W = Screen.width / sc; GUI.matrix = Matrix4x4.Scale(new Vector3(sc, sc, 1f)); Color cream = new Color(1f, 0.97f, 0.88f), gold = new Color(1f, 0.87f, 0.5f);
        if (page != Page.Shut && page != Page.Build && !busy) YardPage(W); if (he == Where.Fish && !busy) FishPage(W, cream); if (he == Where.Dive) DivePage(W, cream);
        if (he == Where.Helm && chart) Chart(W, cream); else if (he == Where.Helm && !busy && !asking)
        {
            // the glass: how fast, how much sail, and which way the wind blows on her (up is ahead)
            Vector2 c = new Vector2(W - 130, 930); Fill(new Rect(c.x - 92, c.y - 92, 184, 184), new Color(0.05f, 0.16f, 0.24f, 0.55f)); Arrow(c, -S.Wrap(Sky.dir - boat.yaw) * Mathf.Rad2Deg, 96f, new Color(0.62f, 0.87f, 1f)); Words(new Rect(c.x - 92, c.y - 90, 184, 26), Sky.Name, small, cream); Words(new Rect(c.x - 92, c.y + 60, 184, 30), $"{Mathf.RoundToInt(boat.Knots)} knots", small, cream); Fill(new Rect(c.x - 112, c.y - 92, 12, 184), new Color(0.05f, 0.16f, 0.24f, 0.55f)); Fill(new Rect(c.x - 112, c.y + 92 - 184 * boat.sail, 12, 184 * boat.sail), new Color(1f, 0.97f, 0.88f, 0.9f));
            string can = atBreak != null ? "R / A Paddle out and surf   ·   " : overReef ? "R / A Dive   ·   " : ""; can += nearBerth != null ? $"E / Y Tie up at {nearBerth.name}   ·   " : shoreNear ? "E / Y Anchor, and row ashore   ·   " : ""; Words(new Rect(0, 1018, W, 34), (boat.anchor && !leaving ? "W makes sail   ·   " : "W S sail   ·   A D steer   ·   ") + can + "F / X fish   ·   Q / B leave the wheel   ·   M / D-pad up chart", small, cream); if (boat.Gusting) { Vector3 d = boat.GustAt - transform.position; float b = Mathf.DeltaAngle(Yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg); if (Mathf.Abs(b) < 90f) Words(new Rect(0, 980, W, 30), b < -14f ? "A gust on the water, off to the left" : b > 14f ? "A gust on the water, off to the right" : "A gust on the water, dead ahead", small, new Color(0.7f, 0.9f, 1f)); } else { var birds = Birds(); if (birds != null) Words(new Rect(0, 980, W, 30), birds, small, new Color(0.7f, 0.9f, 1f)); }
        }
        if (bannerT > 0f) { float a = Mathf.Clamp01(bannerT); Words(new Rect(0, 170, W, 70), bTitle, big, new Color(gold.r, gold.g, gold.b, a)); Words(new Rect(W / 2 - 560, 240, 1120, 60), bLine, mid, new Color(1, 1, 1, a)); if (bVerse != "") Words(new Rect(W / 2 - 520, 304, 1040, 90), bVerse, small, new Color(1f, 0.9f, 0.68f, a)); }
        if (sayT > 0f && (he != Where.Off || page == Page.Build || shutAt > 0)) Words(he == Where.Dive ? new Rect(W / 2 - 600, 888, 1200, 74) : new Rect(0, 900, W, 40), say, mid, new Color(1f, 1f, 1f, Mathf.Clamp01(sayT))); if (veil > 0f) Fill(new Rect(0, 0, W, 1080), new Color(0.05f, 0.14f, 0.20f, veil)); GUI.matrix = keep;
    }
    void Chart(float W, Color cream)
    {
        if (chartPic == null) chartPic = Resources.Load<Texture2D>("Sail/chart"); const float z = 940f; var r = new Rect(W / 2 - z / 2, 66, z, z); Fill(new Rect(r.x - 14, r.y - 14, z + 28, z + 28), new Color(0.42f, 0.28f, 0.14f)); if (chartPic != null) GUI.DrawTexture(r, chartPic); Vector2 P(float X, float Z) => new Vector2(r.x + (X - S.West) / 4000f * z, r.y + (1f - (Z - S.South) / 4000f) * z); Color ink = new Color(0.24f, 0.15f, 0.08f); void Name(Vector2 p, string s, Color c) { var k = small.normal.textColor; small.normal.textColor = c; GUI.Label(new Rect(p.x - 150, p.y, 300, 30), s, small); small.normal.textColor = k; }
        foreach (var q in places) { bool seen = LuminarStory.Flags.Contains("sea:seen:" + q.id); Vector2 p = P(q.at.x, q.at.z); Name(new Vector2(p.x, p.y + q.r / 4000f * z + 2f), seen ? q.name : "?", ink); } foreach (var b in S.Breaks) { Vector2 p = P(b.mx, -b.mz); Fill(new Rect(p.x - 6, p.y - 6, 12, 12), new Color(0.90f, 0.50f, 0.16f)); Name(new Vector2(p.x, p.y + 6f), LuminarStory.Flags.Contains("sea:seen:" + b.id) ? b.name : "?", ink); } { Vector2 p = P(D9.MarkX, -D9.MarkZ); Fill(new Rect(p.x - 6, p.y - 6, 12, 12), new Color(0.16f, 0.50f, 0.72f)); Name(new Vector2(p.x, p.y + 6f), LuminarStory.Flags.Contains("sea:seen:coral") ? "The Coral Gardens" : "?", ink); } foreach (var b in berths) { Vector2 p = P(b.at.x, b.at.z); Fill(new Rect(p.x - 5, p.y - 5, 10, 10), new Color(0.72f, 0.20f, 0.16f)); if (b.name == "Saltmere") Name(new Vector2(p.x, p.y - 34), b.name, ink); }
        Vector2 me = P(transform.position.x, transform.position.z); Arrow(me, Yaw, 34f, new Color(0.62f, 0.12f, 0.10f)); Words(new Rect(0, 1030, W, 34), "M / D-pad up: back to the wheel", small, cream);
    }
}
