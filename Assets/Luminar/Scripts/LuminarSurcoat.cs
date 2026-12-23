using UnityEngine;

// The knight's surcoat skirts (the dagged front and back panels below the belt): the front follows whichever thigh
// swings furthest forward, the back whichever swings furthest back, as cloth would, so his legs never pass through them.
// When he sits, the front lies across his lap. Runs after LuminarRig has set the thighs.
[DefaultExecutionOrder(40)]
public sealed class LuminarSurcoat : MonoBehaviour
{
    public Transform thighL, thighR, front, back;
    public float follow = 0.85f, ease = 14f;
    float f, b;

    static float Pitch(Transform t) => Mathf.DeltaAngle(0f, t.localEulerAngles.x);   // negative: swung forward

    void LateUpdate()
    {
        if (thighL == null || thighR == null) return;
        float l = Pitch(thighL), r = Pitch(thighR);
        float wantF = Mathf.Clamp(Mathf.Min(l, r), -85f, 0f) * follow, wantB = Mathf.Clamp(Mathf.Max(l, r), 0f, 75f) * follow;
        float k = 1f - Mathf.Exp(-ease * Time.deltaTime);
        f = Mathf.Lerp(f, wantF, k); b = Mathf.Lerp(b, wantB, k);
        if (front != null) front.localRotation = Quaternion.Euler(f, 0f, 0f);
        if (back != null) back.localRotation = Quaternion.Euler(b, 0f, 0f);
    }
}
