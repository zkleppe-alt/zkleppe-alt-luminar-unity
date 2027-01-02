using UnityEngine;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// A person on the new bodies (Quaternius's Universal Base Characters, dressed as the browser's BODY3 dresses them; the
// menu builders put them together from Art/People/people.bytes). It plays the Universal Animation Library's motions on
// the skeleton: stands, walks or runs by how fast the person is actually moving, talks when spoken to, and now and
// then nods or shakes its head while it waits.
[DefaultExecutionOrder(60)]   // after the body has settled for the frame (LuminarBody, 50), so a turned head stays turned
public class LuminarFolk : MonoBehaviour
{
    public Animation anim;
    public string idle = "idleCalm", walk = "walk", run = "runCalm", talk = "talk";
    public float walkClipSpeed = 1.35f;      // how fast (m/s) the walk clip carries its feet
    public float runClipSpeed = 3.6f;
    public float fidgetEvery = 14f;          // seconds, give or take, between nods and head shakes while idle
    [Header("test scene only")]
    public float circleRadius;               // > 0: walk round and round (the look test)
    public float circleSpeed = 1.3f;
    public bool cycleAll;                    // play every clip in turn, its name over its head
    public string[] cycleClips;

    Vector3 last, centre;
    float speed, talkUntil, nextFidget, cycleNext, angle;
    int cycleIndex;
    string current = "", label = "";

    void Start()
    {
        if (anim == null) anim = GetComponent<Animation>();
        last = transform.position; centre = transform.position;
        nextFidget = Time.time + Random.Range(fidgetEvery * 0.5f, fidgetEvery * 1.5f);
        if (anim != null && anim[idle] != null)
        {
            anim.Play(idle); current = idle;
            anim[idle].time = Random.Range(0f, anim[idle].length);   // nobody breathes in step with the person beside them
        }
    }

    public float Speed => speed;   // metres a second, as the person is actually moving

    // Someone is talking to this person: the talking motion for a while.
    public void Talk(float seconds = 4f) => talkUntil = Time.time + seconds;

    // ---------- looking at whoever he's talking to ----------
    // Spoken to, he turns to the knight, and the knight to him, until the talk is over; then he goes back to facing as he did. Sitting, he stays in his
    // seat and turns his head and shoulders. And anyone the knight comes close to, in front of him, looks up.
    LuminarInteractor with; LuminarRig rig; bool looked, turned; float atLeast, over, gaze, gYaw, gPitch; Quaternion home; Transform body, head, neck, chest;
    public bool Attending => with != null;
    void Bones()
    {
        looked = true; rig = GetComponentInParent<LuminarRig>(); body = rig != null ? rig.transform : transform;
        foreach (var t in GetComponentsInChildren<Transform>(true)) { if (t.name == "Head" && head == null) head = t; else if (t.name == "neck_01" && neck == null) neck = t; else if (t.name == "spine_03" && chest == null) chest = t; }
    }
    bool Seated => rig != null && (rig.pose == LuminarRig.Pose.Sit || rig.pose == LuminarRig.Pose.SitGround);
    bool Free => rig == null || rig.pose == LuminarRig.Pose.Stand || rig.pose == LuminarRig.Pose.Work;
    public void Attend(LuminarInteractor actor)
    {
        if (actor == null) return; if (!looked) Bones(); if (!turned && Free) { turned = true; home = body.rotation; }
        with = actor; atLeast = Time.time + 1.2f; over = 0f;
    }
    void Turning()
    {
        if (with != null)
        {
            Vector3 to = with.transform.position - body.position; to.y = 0f; bool going = Time.time < atLeast || with.ControlsLocked; if (going) over = Time.time + 0.5f;
            if (Time.time > over || to.magnitude > 7f) with = null;
            else if (to.sqrMagnitude > 0.04f)
            {
                if (Free) body.rotation = Quaternion.RotateTowards(body.rotation, Quaternion.LookRotation(to), 300f * Time.deltaTime);
                var k = LuminarKnight.Main; if (going && Time.time < atLeast && k != null && k.transform == with.transform && k.Steed == null && k.Move != LuminarKnight.Moves.Sit && k.Move != LuminarKnight.Moves.Lie) k.transform.rotation = Quaternion.RotateTowards(k.transform.rotation, Quaternion.LookRotation(-to), 480f * Time.deltaTime);
            }
            if (with != null && with.Speaker != null) talkUntil = Mathf.Max(talkUntil, Time.time + 0.2f);
        }
        else if (turned)
        {
            if (speed > 0.25f) turned = false;   // (he has walked off: his own road turns him)
            else { body.rotation = Quaternion.RotateTowards(body.rotation, home, 130f * Time.deltaTime); if (Quaternion.Angle(body.rotation, home) < 0.5f) turned = false; }
        }
    }
    void LateUpdate()
    {
        var k = LuminarKnight.Main; if (k == null || circleRadius > 0f || cycleAll) return; Vector3 me = transform.position; float d = (k.transform.position - me).sqrMagnitude; bool bell = Time.time - LuminarBell.HeardAt < 5f && with == null && (LuminarBell.From - me).sqrMagnitude < 200f * 200f; if (d > 64f && gaze <= 0f && (!bell || d > 90f * 90f)) return;
        if (!looked) Bones(); if (head == null || body == null || rig != null && !Free && !Seated) return;
        Vector3 to = (bell ? LuminarBell.From : k.transform.position + Vector3.up * 1.6f) - head.position;   // (a bell ringing: they all look up at it)
        Vector3 flat = Quaternion.Inverse(Quaternion.Euler(0f, body.eulerAngles.y, 0f)) * to; float yaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg, pitch = -Mathf.Atan2(flat.y, new Vector2(flat.x, flat.z).magnitude) * Mathf.Rad2Deg;
        bool talking = with != null, want = talking || bell && speed < 0.25f || d < 3.4f * 3.4f && Mathf.Abs(yaw) < 70f && speed < 0.25f && (rig == null || rig.pose != LuminarRig.Pose.Work); float ease = 1f - Mathf.Exp(-6f * Time.deltaTime);
        gaze = Mathf.MoveTowards(gaze, want ? talking ? 1f : 0.75f : 0f, 2.2f * Time.deltaTime); if (want) { gYaw = Mathf.Lerp(gYaw, Mathf.Clamp(yaw, -92f, 92f), ease); gPitch = Mathf.Lerp(gPitch, Mathf.Clamp(pitch, bell ? -34f : -22f, 24f), ease); } if (gaze <= 0f) { gYaw = gPitch = 0f; return; }
        float g = gaze * gaze * (3f - 2f * gaze), y = gYaw * g, hy = Mathf.Clamp(y, -58f, 58f), cy = y - hy; Vector3 side = Quaternion.Euler(0f, body.eulerAngles.y + y, 0f) * Vector3.right;   // the head as far as a neck goes, the shoulders the rest of the way
        if (chest != null && Mathf.Abs(cy) > 0.1f) chest.rotation = Quaternion.AngleAxis(cy, Vector3.up) * chest.rotation;
        if (neck != null) neck.rotation = Quaternion.AngleAxis(hy * 0.4f, Vector3.up) * neck.rotation; head.rotation = Quaternion.AngleAxis(gPitch * g, side) * Quaternion.AngleAxis(hy * (neck != null ? 0.6f : 1f), Vector3.up) * head.rotation;
    }

    void Update()
    {
        Turning();
        if (anim == null) return;
        if (cycleAll && cycleClips != null && cycleClips.Length > 0) { Cycle(); return; }
        if (circleRadius > 0f)
        {
            angle += circleSpeed / circleRadius * Time.deltaTime;
            Vector3 p = centre + new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * circleRadius;
            transform.rotation = Quaternion.LookRotation(new Vector3(Mathf.Cos(angle), 0, -Mathf.Sin(angle)));
            transform.position = p;
        }
        Vector3 d = transform.position - last; d.y = 0; last = transform.position;
        float now = Time.deltaTime > 0f ? d.magnitude / Time.deltaTime : 0f;
        speed = Mathf.Lerp(speed, now, 1f - Mathf.Exp(-8f * Time.deltaTime));

        string want;
        if (speed > 2.6f && anim[run] != null) { want = run; anim[run].speed = Mathf.Clamp(speed / runClipSpeed, 0.6f, 1.6f); }
        else if (speed > 0.25f && anim[walk] != null) { want = walk; anim[walk].speed = Mathf.Clamp(speed / walkClipSpeed, 0.5f, 1.8f); }
        else if (Time.time < talkUntil && anim[talk] != null) want = talk;
        else want = idle;

        if (want == idle && current == idle && Time.time > nextFidget)   // a nod or a shake, then back to standing
        {
            nextFidget = Time.time + Random.Range(fidgetEvery * 0.5f, fidgetEvery * 1.5f);
            string f = Random.value < 0.5f ? "agree" : "headShake";
            if (anim[f] != null)
            {
                anim.CrossFade(f, 0.3f);
                anim.CrossFadeQueued(idle, 0.4f, QueueMode.CompleteOthers);
                return;
            }
        }
        if (want != current && !(want == idle && anim.IsPlaying("agree") || want == idle && anim.IsPlaying("headShake")))
        {
            anim.CrossFade(want, 0.25f);
            current = want;
        }
    }

    void Cycle()
    {
        if (Time.time < cycleNext) return;
        string c = cycleClips[cycleIndex % cycleClips.Length]; cycleIndex++;
        if (anim[c] == null) return;
        anim.CrossFade(c, 0.2f);
        label = c;
        cycleNext = Time.time + Mathf.Max(anim[c].length, 1.2f) * (anim[c].wrapMode == WrapMode.Loop ? 2f : 1f) + 0.3f;
    }

    void OnGUI()
    {
        if (!cycleAll || string.IsNullOrEmpty(label) || Camera.main == null) return;
        Vector3 s = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 2.1f);
        if (s.z <= 0) return;
        GUI.Label(new Rect(s.x - 60, Screen.height - s.y - 12, 120, 24), label);
    }
}
