using UnityEngine;

[DefaultExecutionOrder(10)]
public sealed class LuminarNpcRoutine : MonoBehaviour
{
    public enum Role { Adult, Child, DayGuard, NightGuard }
    public Role role;
    public string scheduleKey = "v:hearthvale:sample"; // Give each villager a stable unique key.
    public LuminarVillageClock clock;
    public Transform actor;                // Separate NPC root, including its UsePoint and any collider.
    public Transform post, door;
    public Transform[] pathToDoor;         // Fixed markers, in order from post toward door. Do not parent to actor.
    public Light lantern;                  // Optional, for the NightGuard.
    public Animator animator;              // Optional child Animator with a bool named Walking; root motion off.

    static readonly int Walking = Animator.StringToHash("Walking");
    float go, back, speed;
    int index;
    bool outside, walking, towardDoor, asked; LuminarFolk folk;

    void Start()
    {
        if (actor == null || clock == null || post == null || door == null || actor == transform || transform.IsChildOf(actor))
        {
            Debug.LogWarning("NPC routine needs a separate actor, clock, post and door.", this);
            enabled = false;
            return;
        }
        bool guard = role == Role.DayGuard || role == Role.NightGuard;
        // routine.js: children go first, adult and morning departure times are staggered.
        go = guard ? 0.84f : (role == Role.Child ? 0.80f : 0.832f) + 0.026f * Stagger("go");
        back = guard ? 0.28f : 0.272f + 0.04f * Stagger("back");
        speed = (0.95f + 0.25f * Stagger("spd")) * 1.4f * LuminarScale.Tile;
        outside = ShouldBeOutside();
        Transform start = outside ? post : door;
        actor.SetPositionAndRotation(start.position, start.rotation);
        SetOutside(outside);
    }

    void Update()
    {
        if (clock.Paused) return;
        if (folk == null && !asked) { asked = true; folk = actor.GetComponentInChildren<LuminarFolk>(true); } if (folk != null && folk.Attending) return;   // someone is talking to him: home can wait
        if (!walking)
        {
            if (outside == ShouldBeOutside()) return;
            towardDoor = outside;
            index = towardDoor ? 0 : PathCount - 1;
            if (!towardDoor) SetOutside(true); // Emerge before walking to the post.
            walking = true;
            if (animator != null) animator.SetBool(Walking, true);
        }

        bool final = index < 0 || index >= PathCount;
        Transform target = final ? (towardDoor ? door : post) : pathToDoor[index];
        if (target != null)
        {
            Vector3 direction = target.position - actor.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.0001f) actor.rotation = Quaternion.LookRotation(direction);
            actor.position = Vector3.MoveTowards(actor.position, target.position, speed * Time.deltaTime);
            if ((actor.position - target.position).sqrMagnitude > 0.000001f) return;
        }
        if (!final) { index += towardDoor ? 1 : -1; return; }

        walking = false;
        if (animator != null) animator.SetBool(Walking, false);
        if (towardDoor) SetOutside(false);
        else actor.rotation = post.rotation;
    }

    int PathCount => pathToDoor == null ? 0 : pathToDoor.Length;

    bool ShouldBeOutside()
    {
        bool night = LuminarVillageClock.IsNight(clock.Fraction, go, back);
        return role == Role.NightGuard ? night : !night;
    }

    void SetOutside(bool value)
    {
        outside = value;
        actor.gameObject.SetActive(value); // No outside collider or Talk point once indoors.
        if (lantern != null) lantern.enabled = value && role == Role.NightGuard;
    }

    float Stagger(string salt)
    {
        unchecked
        {
            uint h = 2166136261u;
            foreach (char c in scheduleKey + "|" + salt) h = (h ^ (uint)c) * 16777619u;
            return (h % 10000u) / 10000f;
        }
    }
}
