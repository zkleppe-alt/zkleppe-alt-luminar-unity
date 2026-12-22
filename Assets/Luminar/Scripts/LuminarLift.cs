using System.Collections;
using UnityEngine;

// The Crystalpeak basket lift (browser V378): a timber-and-wicker basket on a rope from a jib over the cliff.
// E / Y at either landing: the basket is fetched first if it waits at the other end, then it carries you.
public sealed class LuminarLift : MonoBehaviour
{
    public Transform basket;        // its pivot is the basket floor's centre
    public Transform rope;          // a thin box, stretched each frame from the pulley to the basket
    public Vector3 pulley;          // world position of the pulley at the jib's tip
    public float footY, headY;      // basket floor heights at the two ends
    public Vector3 headLanding;     // where you step off at the top (on the deck)
    public Vector3 footLanding;     // where you step off at the bottom (in town)
    public float speed = 5f;        // metres a second; a gentle start and stop

    bool atTop;
    public bool Moving { get; private set; }

    void Start() => SetBasket(footY);

    void Update()
    {
        if (rope == null || basket == null) return;
        float top = pulley.y - 0.3f, bottom = basket.position.y + 2.35f;
        rope.position = new Vector3(pulley.x, (top + bottom) * 0.5f, pulley.z);
        rope.localScale = new Vector3(0.06f, Mathf.Max(0.1f, top - bottom), 0.06f);
    }

    public void Ride(LuminarInteractor rider, bool fromTop)
    {
        if (!Moving) StartCoroutine(RideRoutine(rider, fromTop));
    }

    IEnumerator RideRoutine(LuminarInteractor rider, bool fromTop)
    {
        Moving = true;
        if (atTop != fromTop)                          // fetch the basket to this end first
            yield return Travel(atTop ? headY : footY, fromTop ? headY : footY, null);

        var knight = rider.GetComponent<LuminarKnight>();
        var motor = rider.GetComponent<CharacterController>();
        rider.ExternalLock = true;
        if (knight != null) knight.enabled = false;
        if (motor != null) motor.enabled = false;      // carried, not walking

        Transform who = rider.transform;
        Vector3 start = who.position, inBasket = basket.position + Vector3.up * 0.1f;
        for (float t = 0; t < 1f; t += Time.deltaTime / 0.6f)   // step into the basket
        {
            who.position = Vector3.Lerp(start, inBasket, t);
            yield return null;
        }
        yield return Travel(fromTop ? headY : footY, fromTop ? footY : headY, who);

        Vector3 off = fromTop ? footLanding : headLanding;
        start = who.position;
        for (float t = 0; t < 1f; t += Time.deltaTime / 0.6f)   // and out onto the landing
        {
            who.position = Vector3.Lerp(start, off, t);
            yield return null;
        }
        who.position = off;
        if (motor != null) motor.enabled = true;
        if (knight != null) knight.enabled = true;
        rider.ExternalLock = false;
        Moving = false;
    }

    IEnumerator Travel(float fromY, float toY, Transform passenger)
    {
        float duration = Mathf.Abs(toY - fromY) / Mathf.Max(0.5f, speed) + 1.5f;
        for (float t = 0; t < 1f; t += Time.deltaTime / duration)
        {
            float y = Mathf.Lerp(fromY, toY, Mathf.SmoothStep(0, 1, t));
            SetBasket(y);
            if (passenger != null) passenger.position = basket.position + Vector3.up * 0.1f;
            yield return null;
        }
        SetBasket(toY);
        atTop = toY > (footY + headY) * 0.5f;
    }

    void SetBasket(float y)
    {
        if (basket == null) return;
        Vector3 p = basket.position; p.y = y; basket.position = p;
    }
}
