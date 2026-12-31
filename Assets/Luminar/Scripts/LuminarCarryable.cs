using System.Collections;
using UnityEngine;

// Something the knight can pick up (E), set down (E again) and throw (the strike button): a pot, a crate, a stone.
// A breakable one smashes when it hits something hard enough, scattering shards and giving up what's inside: gold, a
// healing draught, or a hidden object (a key for a dungeon door, say). A thrown one hurts what it hits. Heavy ones (a crate)
// slow him down and can only be set down or shoved, not thrown, but they're what holds down a pressure plate.
[RequireComponent(typeof(Rigidbody))]
public sealed class LuminarCarryable : MonoBehaviour
{
    public string itemName = "pot";
    public string kind = "pot";             // what sockets and pens look for: torch, sheep, wheel, skull, cross-red...
    public bool noThrow;                     // a lamb: set down, never thrown
    public bool lit;                         // a torch: burning
    public GameObject flame;                 // a torch's flame (and its light), shown while lit
    public bool heavy;
    public bool breakable = true;
    public float breakSpeed = 4.5f;          // m/s against something to smash it (a throw is 8)
    public int throwDamage = 8;
    public int giveGold;                     // what's inside
    public bool givePotion;
    public GameObject reveal;                // hidden until it breaks, then left where it broke

    // how he holds it (LuminarHands): the small things in one hand, by the shaft or sat in his palm; the rest in both
    public bool InFist => kind == "torch" || kind.StartsWith("cross-", System.StringComparison.Ordinal);
    public bool OneHand => !heavy && (InFist || kind == "skull" || kind == "water");
    public bool Held { get; private set; }
    public bool Broken { get; private set; }
    public bool Socketed { get; private set; }
    public static readonly System.Collections.Generic.List<LuminarCarryable> All = new System.Collections.Generic.List<LuminarCarryable>();
    void OnEnable() => All.Add(this);
    public Bounds WorldBounds { get { var r = GetComponentInChildren<Renderer>(); return r != null ? r.bounds : new Bounds(transform.position, Vector3.one * 0.4f); } }
    void OnDisable() => All.Remove(this);
    public bool Moving => !Held && rb != null && !rb.isKinematic && rb.linearVelocity.sqrMagnitude > 0.25f;
    public float HalfHeight { get; private set; } = 0.25f;
    public float HalfDepth { get; private set; } = 0.25f;   // how far it sticks out in front of whoever holds it

    Rigidbody rb;
    Vector3 homePos; Quaternion homeRot; Transform homeParent;
    RigidbodyInterpolation smoothing;

    // held or fitted somewhere: it moves with its new parent, so physics smoothing must be off (smoothing keeps putting it
    // back where physics last had it, and it's left behind); loose again: smoothing back on
    void Pin() { rb.interpolation = RigidbodyInterpolation.None; rb.isKinematic = true; }
    void Loose() { rb.isKinematic = false; rb.interpolation = smoothing; }
    Collider[] cols;
    LuminarKnight thrower;
    float releasedAt = -9f;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        homePos = transform.position; homeRot = transform.rotation; homeParent = transform.parent;
        smoothing = rb.interpolation;
        cols = GetComponentsInChildren<Collider>();
        var r = GetComponentInChildren<Renderer>();
        if (r != null) { HalfHeight = r.bounds.extents.y; HalfDepth = Mathf.Max(r.bounds.extents.x, r.bounds.extents.z); }
        if (reveal != null) reveal.SetActive(false);
        if (flame != null) flame.SetActive(lit);
    }

    public void SetLit(bool on) { lit = on; if (flame != null) flame.SetActive(on); }

    // fitted into a socket, a pen, a wagon: held there, not loose
    public void SocketInto(Transform at)
    {
        Held = false; Socketed = true;
        Pin(); rb.detectCollisions = true;
        transform.SetParent(at, false);
        transform.localPosition = Vector3.zero; transform.localRotation = Quaternion.identity;
    }

    public void Unsocket() { Socketed = false; }

    // back where it started (a chore's bucket, each new day)
    public void ReturnHome()
    {
        Socketed = false; Held = false;
        transform.SetParent(homeParent, true);
        transform.SetPositionAndRotation(homePos, homeRot);
        rb.position = homePos; rb.rotation = homeRot; Physics.SyncTransforms();
        Loose(); rb.detectCollisions = true; rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
        releasedAt = Time.time;
    }

    public void Hold(Transform at, LuminarKnight by)
    {
        Held = true; Socketed = false; thrower = by;
        Pin(); rb.detectCollisions = false;
        transform.SetParent(at, false);
        transform.localPosition = Vector3.zero; transform.localRotation = Quaternion.identity;
    }

    public void Place(Vector3 at, Quaternion facing)
    {
        Held = false;
        transform.SetParent(null, true);
        transform.SetPositionAndRotation(at, facing);
        rb.position = at; rb.rotation = facing; Physics.SyncTransforms();   // the body too, not just the look
        Loose(); rb.detectCollisions = true;
        rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
        releasedAt = Time.time;
    }

    public void Release(Vector3 velocity, LuminarKnight by)
    {
        Held = false; thrower = by;
        transform.SetParent(null, true);
        Loose(); rb.detectCollisions = true;
        rb.linearVelocity = velocity;
        rb.angularVelocity = Random.insideUnitSphere * 4f;
        releasedAt = Time.time;
        // don't bump the thrower on the way out
        var cc = by != null ? by.GetComponent<CharacterController>() : null;
        if (cc != null) StartCoroutine(IgnoreFor(cc, 0.4f));
    }

    IEnumerator IgnoreFor(Collider other, float seconds)
    {
        foreach (var c in cols) if (c != null) Physics.IgnoreCollision(c, other, true);
        yield return new WaitForSeconds(seconds);
        foreach (var c in cols) if (c != null && other != null) Physics.IgnoreCollision(c, other, false);
    }

    void OnCollisionEnter(Collision hit)
    {
        if (Held || Broken) return;
        float speed = hit.relativeVelocity.magnitude;
        // thrown into something alive (not the thrower): it hurts
        var health = hit.collider.GetComponentInParent<LuminarHealth>();
        if (health != null && speed > 3f && (thrower == null || health.gameObject != thrower.gameObject) && Time.time - releasedAt < 3f)
        {
            health.Hurt(throwDamage);
            LuminarFx.Pop(health.gameObject, $"-{throwDamage}", LuminarFx.Hurt, true);
        }
        if (breakable && speed >= breakSpeed && Time.time - releasedAt > 0.04f) Break();
    }

    public void Break()
    {
        if (Broken) return;
        Broken = true;
        var r = GetComponentInChildren<Renderer>();
        Material m = r != null ? r.sharedMaterial : null;
        Vector3 size = r != null ? r.bounds.size : Vector3.one * 0.4f;
        for (int i = 0; i < 8; i++)   // shards
        {
            var s = GameObject.CreatePrimitive(PrimitiveType.Cube);
            s.name = "Shard";
            s.transform.position = transform.position + Vector3.Scale(Random.insideUnitSphere, size * 0.35f);
            s.transform.rotation = Random.rotation;
            s.transform.localScale = size * Random.Range(0.15f, 0.3f);
            if (m != null) s.GetComponent<Renderer>().sharedMaterial = m;
            var srb = s.AddComponent<Rigidbody>();
            srb.mass = 0.05f;
            srb.linearVelocity = (Random.insideUnitSphere + Vector3.up * 0.8f) * 3f;
            Destroy(s, 2.5f + Random.value);
        }
        var knight = thrower != null ? thrower : FindFirstObjectByType<LuminarKnight>();
        if (knight != null && (giveGold > 0 || givePotion))
        {
            LuminarProgress.AddGold(knight, giveGold);
            if (givePotion) knight.potions++;
            string got = (giveGold > 0 ? $"+{giveGold} gold" : "") + (givePotion ? (giveGold > 0 ? "  " : "") + "+1 healing draught" : "");
            LuminarFx.Pop(gameObject, got, LuminarFx.Gold, false);
            LuminarJournal.Toast($"Inside the {itemName}: {got}");
        }
        if (reveal != null)
        {
            reveal.transform.SetParent(null, true);
            reveal.transform.position = transform.position + Vector3.up * 0.1f;
            reveal.SetActive(true);
        }
        Destroy(gameObject);
    }
}
