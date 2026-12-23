using System.Collections;
using UnityEngine;

// A ridable ore cart (the Deepcut's Great Workings, Zak Dec 2026: "a little mine cart rollercoaster that gets you through
// a section, but you have to pick the right cart based on hints marked along the way"). Each cart is painted with a
// miner's mark and its track is set: E / Y to climb in, and it runs its line to the end, faster downhill, slower up,
// then lets you off (or, on the spoil line, tips you onto the heap). Afterwards it is hauled back to where it waits.
public sealed class LuminarMineCart : MonoBehaviour
{
    public string mark = "lamp";              // what's painted on it: pick, bell, hammer, lamp
    public Transform cart;                    // pivot at the tub's floor centre, facing along the track
    public Vector3[] path;                    // world points along the rails, about a metre apart, from where it waits
    public Vector3 exit;                      // where you step off
    public float exitYaw;
    public bool tip;                          // the spoil line: the cart pitches you out at the bottom
    [TextArea] public string[] arriveLines;
    public float slowest = 3.5f, fastest = 11f;
    public static bool Busy { get; private set; }

    Vector3 homePos; Quaternion homeRot;
    void Awake() { if (cart != null) { homePos = cart.position; homeRot = cart.rotation; } }

    public void Ride(LuminarInteractor rider) { if (!Busy && path != null && path.Length > 1) StartCoroutine(RideRoutine(rider)); }

    IEnumerator RideRoutine(LuminarInteractor rider)
    {
        Busy = true;
        var knight = rider.GetComponent<LuminarKnight>();
        var motor = rider.GetComponent<CharacterController>();
        rider.ExternalLock = true;
        if (knight != null) knight.enabled = false;
        if (motor != null) motor.enabled = false;
        Transform who = rider.transform;

        Vector3 start = who.position, seat = cart.position + Vector3.up * 0.35f;
        for (float t = 0; t < 1f; t += Time.deltaTime / 0.5f) { who.position = Vector3.Lerp(start, seat, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.6f; yield return null; }

        // along the line: speed from the drop so far (a little friction), never below a crawl or above a gallop
        float speed = slowest, topY = path[0].y;
        for (int i = 0; i + 1 < path.Length; i++)
        {
            Vector3 a = path[i], b = path[i + 1];
            float len = Vector3.Distance(a, b);
            Quaternion face = Quaternion.LookRotation((b - a).normalized, Vector3.up);
            for (float d = 0; d < len; d += speed * Time.deltaTime)
            {
                Vector3 p = Vector3.Lerp(a, b, d / len);
                topY = Mathf.Max(topY, p.y);
                speed = Mathf.Clamp(Mathf.Sqrt(slowest * slowest + 2f * 9.81f * 0.8f * Mathf.Max(0f, topY - p.y)), slowest, fastest);
                if (b.y > a.y + 0.05f) speed = Mathf.Max(slowest, speed * 0.98f);   // hauled up the rises
                cart.SetPositionAndRotation(p, Quaternion.Slerp(cart.rotation, face, Time.deltaTime * 8f));
                who.SetPositionAndRotation(cart.position + Vector3.up * 0.35f, Quaternion.Euler(0, cart.eulerAngles.y, 0));
                yield return null;
            }
            topY = Mathf.Lerp(topY, b.y, 0.012f);   // friction: every metre of line costs a little of the drop
        }

        if (tip)   // pitched out onto the heap
        {
            Quaternion r0 = cart.rotation, r1 = r0 * Quaternion.Euler(70f, 0, 0);
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.5f) { cart.rotation = Quaternion.Slerp(r0, r1, t); yield return null; }
        }
        start = who.position;
        for (float t = 0; t < 1f; t += Time.deltaTime / (tip ? 0.7f : 0.5f))
        {
            who.position = Vector3.Lerp(start, exit, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * (tip ? 1.4f : 0.6f);
            yield return null;
        }
        who.SetPositionAndRotation(exit, Quaternion.Euler(0, exitYaw, 0));
        if (motor != null) motor.enabled = true;
        if (knight != null) knight.enabled = true;
        rider.ExternalLock = false;
        if (arriveLines != null && arriveLines.Length > 0) rider.Say("The " + mark + " cart", arriveLines);

        yield return new WaitForSeconds(1.2f);   // hauled back to its siding
        cart.SetPositionAndRotation(homePos, homeRot);
        Busy = false;
    }
}
