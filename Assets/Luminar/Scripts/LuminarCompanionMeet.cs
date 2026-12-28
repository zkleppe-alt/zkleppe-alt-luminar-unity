using UnityEngine;

// Outside Tobias the miller's door in Hearthvale (Zak's opening): a new knight steps out of the house where he woke, and a
// hooded stranger comes running up the lane, takes him aside, and says the road can be a lonely one, and it helps to have
// a companion. He offers the knight his pick of the three (LuminarCompanion's window). Once one is chosen he says "Good
// luck, hero," and when the knight looks round he is gone: no one on the lane at all. The other two lines come later, from
// Eldan. Only while the knight has no companion; the flag pet:met remembers the meeting.
public sealed class LuminarCompanionMeet : MonoBehaviour
{
    public Transform door;            // just outside the door, on the step
    public Vector3 outward;           // the way the door faces
    public GameObject stranger;       // a hooded figure, hidden until he comes
    public string strangerName = "A green-hooded traveller";
    [TextArea] public string[] hail = {
        "Ho there! Wait! You're the one Tobias took in, aren't you? The knight?",
        "Forgive me. A word, before you go. Over here, out of the lane.",
        "The road ahead of you can be a lonely one. It helps to have a companion on it, believe me.",
        "I've brought three young ones who would walk with you. Take your pick. As it grows, it will carry you across the land." };
    [TextArea] public string[] farewell = {
        "A good choice. It has chosen you too, I think.",
        "The others? Oh, they'll find their way to you, in time.",
        "Good luck, hero." };

    public static LuminarCompanionMeet Here { get; private set; }
    enum Stage { Waiting, Running, Talking, Gone }
    Stage stage;
    bool wasInside, later; float vanishAt;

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
            bool leaving = side > 0.4f && rel.magnitude < 7f && (wasInside || (!later && LuminarStory.Flags.Contains("start:mill")));
            bool free = k.Health.Alive && (k.interactions == null || !k.interactions.ControlsLocked) && !LuminarMenu.IsOpen;
            if (leaving && free) Begin(k);
            return;
        }
        if (stage == Stage.Running && stranger != null)
        {
            Vector3 to = k.transform.position - stranger.transform.position; to.y = 0f;
            float d = to.magnitude;
            if (d > 1.7f)
            {
                Vector3 step = to / d * Mathf.Min(d - 1.6f, 4.6f * Time.deltaTime);
                Vector3 p = stranger.transform.position + step; p.y = Ground(p);
                stranger.transform.SetPositionAndRotation(p, Quaternion.LookRotation(to / d));
            }
            else
            {
                stage = Stage.Talking;
                stranger.transform.rotation = Quaternion.LookRotation(to / Mathf.Max(d, 0.01f));
                var folk = stranger.GetComponentInChildren<LuminarFolk>(); if (folk != null) folk.Talk(10f);
                if (k.interactions != null) k.interactions.Say(strangerName, hail, () => LuminarCompanion.Main.OfferChoice(() => Farewell(k)));
                else LuminarCompanion.Main.OfferChoice(() => Farewell(k));
            }
        }
        if (stage == Stage.Talking && vanishAt > 0f && Time.time >= vanishAt) Vanish();
    }

    void Begin(LuminarKnight k)
    {
        stage = Stage.Running;
        if (stranger == null) { stage = Stage.Talking; LuminarCompanion.Main.OfferChoice(() => Farewell(k)); return; }
        // he comes running up the lane from round the side of the house
        Vector3 o = outward.normalized, right = Vector3.Cross(Vector3.up, o);
        Vector3 from = door.position + o * 4f + right * 11f;
        from.y = Ground(from);
        stranger.transform.SetPositionAndRotation(from, Quaternion.LookRotation(-right));
        stranger.SetActive(true);
    }

    void Farewell(LuminarKnight k)
    {
        LuminarStory.SetFlag("pet:met");
        var folk = stranger != null ? stranger.GetComponentInChildren<LuminarFolk>() : null; if (folk != null) folk.Talk(6f);
        var l = LuminarCompanion.Current;
        string name = l != null ? l.forms[LuminarCompanion.FormNow].name : "companion";
        LuminarJournal.Write("pet:chosen", "Hearthvale", $"Outside Tobias's door a green-hooded traveller came running up the lane and took me aside. The road would be a lonely one, he said, and it helps to have a companion. I chose the {name}. He wished me luck, and when I looked round he was gone: there was no one on the lane at all.");
        if (k.interactions != null) k.interactions.Say(strangerName, farewell, () => vanishAt = Time.time + 0.6f);
        else vanishAt = Time.time + 0.6f;
    }

    // the knight said "not now": he steps back out of sight, and tries again the next time the knight comes out of the mill
    public void PutOff()
    {
        if (stage != Stage.Talking) return;
        stage = Stage.Waiting; wasInside = false; later = true; vanishAt = 0f;
        if (stranger != null) stranger.SetActive(false);
        LuminarJournal.Toast("“Another time, then.” The traveller will look out for you by Tobias's door.");
    }

    void Vanish()
    {
        stage = Stage.Gone;
        if (stranger != null) { stranger.SetActive(false); }
        LuminarJournal.Toast("You look round, and the stranger is gone. There's no one on the lane at all.");
    }
}
