using UnityEngine;

// A lost lamb: it wanders when it's set down, wriggles and bleats when it's carried, and goes home when it's put in its pen.
[RequireComponent(typeof(LuminarCarryable))]
public sealed class LuminarSheep : MonoBehaviour
{
    public float wanderSpeed = 0.7f;
    LuminarCarryable item; Rigidbody rb;
    Vector3 heading; float turnAt, bleatAt, t;

    void Awake()
    {
        item = GetComponent<LuminarCarryable>(); rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        bleatAt = Time.time + 3f + Random.value * 4f;
    }

    void Update()
    {
        t += Time.deltaTime;
        if (item.Held)
        {
            transform.localRotation = Quaternion.Euler(8f * Mathf.Sin(t * 13f), 12f * Mathf.Sin(t * 7f), 0);   // wriggling
            if (Time.time > bleatAt) { bleatAt = Time.time + 2.5f + Random.value * 3f; LuminarFx.Pop(gameObject, "Baa!", LuminarFx.Muted, false); }
            return;
        }
        if (item.Socketed) { if (Time.time > bleatAt) { bleatAt = Time.time + 8f + Random.value * 6f; LuminarFx.Pop(gameObject, "baa", LuminarFx.Muted, false); } return; }
        if (rb.isKinematic) return;
        if (Time.time > turnAt) { turnAt = Time.time + 2f + Random.value * 3f; heading = Random.value < 0.35f ? Vector3.zero : Quaternion.Euler(0, Random.value * 360f, 0) * Vector3.forward; }
        Vector3 v = rb.linearVelocity;
        Vector3 want = heading * wanderSpeed;
        rb.linearVelocity = new Vector3(want.x, v.y, want.z);
        if (heading != Vector3.zero) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(heading), 120f * Time.deltaTime);
        if (Time.time > bleatAt) { bleatAt = Time.time + 6f + Random.value * 6f; LuminarFx.Pop(gameObject, "baa", LuminarFx.Muted, false); }
    }
}
