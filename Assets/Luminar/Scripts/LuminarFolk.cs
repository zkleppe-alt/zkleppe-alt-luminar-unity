using UnityEngine;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// A person on the new bodies (Quaternius's Universal Base Characters, dressed as the browser's BODY3 dresses them; the
// menu builders put them together from Art/People/people.bytes). It plays the Universal Animation Library's motions on
// the skeleton: stands, walks or runs by how fast the person is actually moving, talks when spoken to, and now and
// then nods or shakes its head while it waits.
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

    void Update()
    {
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
