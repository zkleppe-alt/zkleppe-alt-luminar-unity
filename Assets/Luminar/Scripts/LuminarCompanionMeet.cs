using UnityEngine;

// On the lane below Tobias the miller's house in Hearthvale (Zak's opening): a new knight comes out of the house where he woke and sets foot on the path, and
// someone calls out behind him. The view turns to a hooded stranger running up the lane (a scene: LuminarWatch.Film), who takes him aside, and says the road can
// be a lonely one, and it helps to have a companion. He offers the knight his pick of the three (LuminarCompanion's window). Once one is chosen he says "Good
// luck, hero," the knight looks down at his new companion, and when he looks up the stranger is gone: no one on the lane at all. The other two lines come later,
// from Eldan. Only while the knight has no companion; the flag pet:met remembers the meeting.
public sealed class LuminarCompanionMeet : MonoBehaviour
{
    public Transform door;            // just outside the door, on the step
    public Vector3 outward;           // the way the door faces
    public Vector3[] lane;            // the path by the house, corner to corner, in the world: he comes along it
    public GameObject stranger;       // a hooded figure, hidden until he comes
    public string strangerName = "A green-hooded traveller";
    [TextArea] public string[] hail = {
        "You're the one Tobias took in, aren't you? The knight? I hoped I'd catch you.",
        "Forgive me. A word, before you go.",
        "The road ahead of you can be a lonely one. It helps to have a companion on it, believe me.",
        "I've brought three young ones who would walk with you. Take your pick. As it grows, it will carry you across the land." };
    [TextArea] public string[] farewell = {
        "A good choice. It has chosen you too, I think.",
        "The others? Oh, they'll find their way to you, in time.",
        "Good luck, hero." };

    public static LuminarCompanionMeet Here { get; private set; }
    enum Stage { Waiting, Running, Talking, Gone }
    Stage stage;
    bool wasInside, later; Vector3 from, stand; float scene = -1f; GUIStyle words; const float TURN = 1.7f, NEAR = 2.3f, PACE = 4.6f;

    void OnEnable() => Here = this;
    void OnDisable() { if (Here == this) Here = null; }
    void Start() { if (stranger != null) stranger.SetActive(false); if (LuminarStory.Flags.Contains("pet:met")) stage = Stage.Gone; }

    static float Ground(Vector3 at)
    {
        if (Physics.Raycast(at + Vector3.up * 4f, Vector3.down, out RaycastHit h, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !(h.collider is CharacterController)) return h.point.y;
        var t = Terrain.activeTerrain; return t != null ? t.SampleHeight(at) + t.GetPosition().y : at.y;
    }

    void Update()
    {
        var k = LuminarKnight.Main;
        if (k == null || door == null || stage == Stage.Gone) return;
        if (LuminarCompanion.Current != null && stage == Stage.Waiting) { stage = Stage.Gone; return; }
        Vector3 rel = k.transform.position - door.position; rel.y = 0f;
        float side = Vector3.Dot(rel, outward.normalized);
        if (stage == Stage.Waiting)
        {
            if (side < -0.6f && rel.magnitude < 9f) wasInside = true;   // in the house
            bool left = wasInside || (!later && LuminarStory.Flags.Contains("start:mill"));
            bool onPath = side > 4.8f && rel.magnitude < 40f && OffLane(k.transform.position) < 1.7f, away = side > 0.4f && rel.magnitude > 14f && rel.magnitude < 40f;   // (or off across the grass, past it)
            bool free = k.Health.Alive && (k.interactions == null || !k.interactions.ControlsLocked) && !LuminarMenu.IsOpen && k.Steed == null && !LuminarWatch.On;
            if (left && free && (onPath || away)) Begin(k);
            return;
        }
        if (stage == Stage.Running && stranger != null)
        {
            // the knight looks round at the voice; the stranger runs up to him
            Vector3 back = from - k.transform.position; back.y = 0f; if (scene > 0.55f && back.sqrMagnitude > 0.01f) k.transform.rotation = Quaternion.RotateTowards(k.transform.rotation, Quaternion.LookRotation(back), 260f * Time.deltaTime);
            if (scene >= TURN - 0.25f) { if (!stranger.activeSelf) Set(from, k); Vector3 to = stand - stranger.transform.position; to.y = 0f; if (to.magnitude > 0.05f) { Vector3 p = stranger.transform.position + Vector3.ClampMagnitude(to, PACE * Time.deltaTime); p.y = Ground(p); Set(p, k); } }
        }
    }

    // how far off the lane he is, over the ground
    float OffLane(Vector3 at)
    {
        float best = 99f; if (lane == null) return best; at.y = 0f;
        for (int i = 0; i + 1 < lane.Length; i++) { Vector3 a = lane[i], b = lane[i + 1]; a.y = b.y = 0f; Vector3 ab = b - a; best = Mathf.Min(best, (a + ab * Mathf.Clamp01(Vector3.Dot(at - a, ab) / Mathf.Max(0.01f, ab.sqrMagnitude)) - at).magnitude); }
        return best;
    }

    void Set(Vector3 p, LuminarKnight k)
    {
        Vector3 to = k.transform.position - p; to.y = 0f; stranger.transform.SetPositionAndRotation(p, to.sqrMagnitude > 0.01f ? Quaternion.LookRotation(to) : stranger.transform.rotation); if (!stranger.activeSelf) stranger.SetActive(true);
    }

    static bool Clear(Vector3 a, Vector3 b, LayerMask walls) => !Physics.SphereCast(a + Vector3.up * 1.1f, 0.3f, b - a, out _, (b - a).magnitude, walls, QueryTriggerInteraction.Ignore);

    void Begin(LuminarKnight k)
    {
        if (stranger == null) { stage = Stage.Talking; LuminarCompanion.Main.OfferChoice(() => Farewell(k)); return; }
        // which way he comes from: along the lane, behind the knight if it's open there, and never through a wall
        Vector3 me = k.transform.position, ahead = k.orbit != null ? k.orbit.Planar * Vector3.forward : k.transform.forward, along = k.transform.forward; float near = 99f;
        if (lane != null) for (int i = 0; i + 1 < lane.Length; i++) { Vector3 a = lane[i], b = lane[i + 1]; float off = Vector3.ProjectOnPlane(a + (b - a) * Mathf.Clamp01(Vector3.Dot(me - a, b - a) / (b - a).sqrMagnitude) - me, Vector3.up).magnitude; if (off < near) { near = off; along = b - a; } }
        along.y = 0f; along = along.sqrMagnitude > 0.01f ? along.normalized : Vector3.forward; LayerMask walls = k.orbit != null ? k.orbit.walls : (LayerMask)Physics.DefaultRaycastLayers; Vector3 way = along; float best = -99f;
        foreach (float turn in new[] { 0f, 180f, 25f, -25f, 155f, -155f, 60f, -60f, 120f, -120f })
        {
            Vector3 d = Quaternion.Euler(0f, turn, 0f) * along, far = me + d * 15f; far.y = Ground(far); float rough = Mathf.Abs(far.y - me.y); Vector3 mid = me + d * 7.5f; mid.y = Ground(mid); float bump = Mathf.Abs(mid.y - (me.y + far.y) * 0.5f);
            float score = -Vector3.Dot(d, ahead) - (turn == 0f || turn == 180f ? 0f : 0.8f) - (rough > 4f ? 3f : 0f) - (bump > 1f ? 3f : 0f) - (Clear(me, mid, walls) && Clear(mid, far, walls) ? 0f : 6f); if (score > best) { best = score; way = d; }
        }
        from = me + way * 15f; from.y = Ground(from); stand = me + way * NEAR; stand.y = Ground(stand); Vector3 right = Vector3.Cross(Vector3.up, way), pair = (me + stand) * 0.5f; if (!Clear(pair, pair + right * 4.4f, walls) && Clear(pair, pair - right * 4.4f, walls)) right = -right;   // seen from whichever side is open
        float ran = TURN + (15f - NEAR) / PACE, end = ran + 0.9f; scene = 0f; stage = Stage.Running;
        Vector3 Open(Vector3 look, Vector3 eye) { if (Physics.SphereCast(look, 0.2f, eye - look, out RaycastHit h, (eye - look).magnitude, walls, QueryTriggerInteraction.Ignore)) eye = look + (eye - look).normalized * Mathf.Max(0.8f, h.distance - 0.1f); eye.y = Mathf.Max(eye.y, Ground(eye) + 0.35f); return eye; }
        bool played = LuminarWatch.Film(end, (float t, out Vector3 eye, out Vector3 look, out bool cut) =>
        {
            scene = t; cut = false; Vector3 head = me + Vector3.up * 1.55f, his = (stranger.activeSelf ? stranger.transform.position : from) + Vector3.up * 1.5f;
            if (t < TURN) { look = head; eye = Open(head, me + way * 3.1f + right * 1.1f + Vector3.up * 1.7f); }                              // the knight, as the voice reaches him
            else if (t < ran - 0.7f) { look = his; eye = Open(his, his - way * 4.6f + right * 1.9f - Vector3.up * 0.35f); }                   // running with him, from a little ahead
            else { look = Vector3.Lerp(head, his, 0.55f); eye = Open(look, (me + stand) * 0.5f + right * 4.1f - way * 0.8f + Vector3.up * 1.75f); }   // the two of them, face to face
        }, () => Arrived(k));
        if (!played) Arrived(k);
    }

    void Arrived(LuminarKnight k)
    {
        if (stage != Stage.Running) return; stage = Stage.Talking; scene = -1f; if (stranger == null) return;
        Vector3 p = stand; p.y = Ground(p); Set(p, k); Vector3 to = p - k.transform.position; to.y = 0f; if (to.sqrMagnitude > 0.01f) { k.transform.rotation = Quaternion.LookRotation(to); if (k.orbit != null) k.orbit.Face(k.transform.eulerAngles.y + 24f); }
        var folk = stranger.GetComponentInChildren<LuminarFolk>(); if (folk != null) { folk.Talk(3f); folk.Attend(k.interactions); }
        if (k.interactions != null) k.interactions.Say(strangerName, hail, () => LuminarCompanion.Main.OfferChoice(() => Farewell(k)));
        else LuminarCompanion.Main.OfferChoice(() => Farewell(k));
    }

    // his call, along the foot of the picture while the scene plays
    void OnGUI()
    {
        if (scene < 0.45f || stage != Stage.Running || Event.current.type != EventType.Repaint) return; GUI.depth = -60; string line = scene < 2.9f ? "“Ho there! Wait!”" : "“You there — knight! A moment!”"; float a = Mathf.Clamp01((scene - 0.45f) * 4f);
        if (words == null) words = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold }; words.fontSize = Mathf.RoundToInt(Screen.height * 0.034f); var r = new Rect(0f, Screen.height * 0.905f, Screen.width, Screen.height * 0.095f); var keep = GUI.color; GUI.color = new Color(1f, 0.95f, 0.82f, a); GUI.Label(r, line, words); GUI.color = keep;
    }

    void Farewell(LuminarKnight k)
    {
        LuminarStory.SetFlag("pet:met");
        var folk = stranger != null ? stranger.GetComponentInChildren<LuminarFolk>() : null; if (folk != null) folk.Talk(6f);
        var l = LuminarCompanion.Current;
        string name = l != null ? l.forms[LuminarCompanion.FormNow].name : "companion";
        LuminarJournal.Write("pet:chosen", "Hearthvale", $"Below Tobias's house a green-hooded traveller called after me on the lane, came running up, and took me aside. The road would be a lonely one, he said, and it helps to have a companion. I chose the {name}. He wished me luck, and when I looked round he was gone: there was no one on the lane at all.");
        if (k.interactions != null) k.interactions.Say(strangerName, farewell, () => LookAway(k));
        else Vanish();
    }

    // the knight said "not now": he steps back out of sight, and tries again the next time the knight comes out of the mill
    public void PutOff()
    {
        if (stage != Stage.Talking) return;
        stage = Stage.Waiting; wasInside = false; later = true;
        if (stranger != null) stranger.SetActive(false);
        LuminarJournal.Toast("“Another time, then.” The traveller will look out for you by Tobias's door.");
    }

    // the knight looks down at his companion; behind the view the stranger goes; and when he looks up there's only the lane
    void LookAway(LuminarKnight k)
    {
        var l = LuminarCompanion.Current; var pal = LuminarCompanion.Main != null ? LuminarCompanion.Main.Body : null; if (stranger == null || k.orbit == null || l == null) { Vanish(); return; }
        Vector3 me = k.transform.position, gone = stranger.transform.position; Vector3 way = gone - me; way.y = 0f; way.Normalize(); float yaw = Quaternion.LookRotation(way).eulerAngles.y; LayerMask walls = k.orbit.walls;
        bool played = LuminarWatch.Film(2.7f, (float t, out Vector3 eye, out Vector3 look, out bool cut) =>
        {
            cut = false; Vector3 at = pal != null ? pal.position + Vector3.up * 0.55f : me + Vector3.up; if ((at - me).magnitude > 6f) at = me + Vector3.up; look = Vector3.Lerp(at, me + Vector3.up * 1.2f, 0.35f);
            eye = me + way * 1.7f + Vector3.Cross(Vector3.up, way) * 1.3f + Vector3.up * 1.5f; if (Physics.SphereCast(look, 0.2f, eye - look, out RaycastHit h, (eye - look).magnitude, walls, QueryTriggerInteraction.Ignore)) eye = look + (eye - look).normalized * Mathf.Max(0.8f, h.distance - 0.1f);
            if (t > 0.9f && stranger.activeSelf) stranger.SetActive(false);   // (the view is where he stood, looking back)
        }, () => { k.transform.rotation = Quaternion.Euler(0f, yaw, 0f); k.orbit.Face(yaw); Vanish(); });
        if (!played) Vanish();
    }

    void Vanish()
    {
        stage = Stage.Gone;
        if (stranger != null) { stranger.SetActive(false); }
        LuminarJournal.Toast("You look round, and the stranger is gone. There's no one on the lane at all.");
    }
}
