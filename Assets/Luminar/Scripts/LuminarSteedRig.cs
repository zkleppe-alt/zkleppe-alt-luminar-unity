using UnityEngine;

// The horse's legs, neck and tail, moved in code: a four-beat walk, a trot on diagonal pairs, a gallop, legs tucked for
// a jump, and now and then a head down to graze when it stands. Bones made by LuminarSceneBuilder.Steed.
public sealed class LuminarSteedRig : MonoBehaviour
{
    public Transform body, neck, head, tail;
    public Transform[] upper = new Transform[4], lower = new Transform[4];   // front left, front right, back left, back right
    LuminarSteed steed;
    Vector3 bodyRest; float phase, t, graze, grazeAt;
    readonly float[] curU = new float[4], curL = new float[4];
    float curNeck, curBodyPitch, curBob;

    void Awake()
    {
        steed = GetComponent<LuminarSteed>();
        if (body != null) bodyRest = body.localPosition;
        grazeAt = 6f + Random.value * 6f;
    }

    void LateUpdate()
    {
        float dt = Mathf.Max(Time.deltaTime, 1e-4f); t += dt;
        float speed = steed != null ? steed.Speed : 0f;
        bool air = steed != null && !steed.Grounded;
        float gallop = Mathf.Clamp01((speed - 7f) / 2.5f), trot = Mathf.Clamp01((speed - 3.6f) / 1.5f) * (1f - gallop);
        float stride = Mathf.Lerp(Mathf.Lerp(1.7f, 2.4f, trot), 3.6f, gallop);
        phase = (phase + speed * dt / stride) % 1f;
        // when each leg's step comes round: walk (4-beat), trot (diagonals), gallop (back pair, then front pair)
        float[] walkO = { 0.25f, 0.75f, 0f, 0.5f }, trotO = { 0f, 0.5f, 0.5f, 0f }, galO = { 0.45f, 0.55f, 0f, 0.1f };
        float amp = speed < 0.1f ? 0f : Mathf.Lerp(Mathf.Lerp(16f, 26f, trot), 42f, gallop) * Mathf.Clamp01(speed / 1.2f);
        float k = 1f - Mathf.Exp(-14f * dt);
        for (int i = 0; i < 4; i++)
        {
            float off = Mathf.Lerp(Mathf.Lerp(walkO[i], trotO[i], trot), galO[i], gallop);
            float a = (phase + off) * Mathf.PI * 2f, s = Mathf.Sin(a), c = Mathf.Cos(a);
            float u = -amp * s, l = (i < 2 ? 1f : 0.8f) * amp * 1.4f * Mathf.Max(0f, c);
            if (air) { u = i < 2 ? -55f : 40f; l = i < 2 ? 100f : 60f; }   // over the fence: fronts folded, hinds trailing
            curU[i] = Mathf.Lerp(curU[i], u, k); curL[i] = Mathf.Lerp(curL[i], l, k);
            if (upper[i] != null) upper[i].localRotation = Quaternion.Euler(curU[i], 0, 0);
            if (lower[i] != null) lower[i].localRotation = Quaternion.Euler(curL[i], 0, 0);
        }
        // the body rocks in a gallop and bobs in a trot; the neck nods with the stride
        float a0 = phase * Mathf.PI * 2f;
        float bob = Mathf.Abs(Mathf.Sin(a0 * (trot > 0.5f ? 2f : 1f))) * Mathf.Lerp(0.02f, 0.06f, Mathf.Max(trot, gallop)) * Mathf.Clamp01(speed / 1.5f);
        curBob = Mathf.Lerp(curBob, bob, k);
        curBodyPitch = Mathf.Lerp(curBodyPitch, air ? -8f : gallop * 4f * Mathf.Sin(a0), k);
        if (body != null) { body.localPosition = bodyRest + Vector3.up * curBob; body.localRotation = Quaternion.Euler(curBodyPitch, 0, 0); }
        // grazing, now and then, when it's been standing a while
        if (speed < 0.1f && steed != null && steed.Rider == null) { grazeAt -= dt; if (grazeAt < 0f) { graze = graze > 0.5f ? 0f : 1f; grazeAt = graze > 0.5f ? 4f + Random.value * 4f : 8f + Random.value * 8f; } }
        else graze = 0f;
        float nod = gallop * 10f * Mathf.Sin(a0 + 0.6f) + trot * 4f * Mathf.Sin(a0 * 2f);
        curNeck = Mathf.Lerp(curNeck, graze * 70f + nod + (air ? -15f : 0f), 1f - Mathf.Exp(-4f * dt));
        if (neck != null) neck.localRotation = Quaternion.Euler(35f + curNeck, 0, 0);     // up and forward from the withers
        if (head != null) head.localRotation = Quaternion.Euler(12f + curNeck * 0.3f, 0, 0);   // nose down a little
        if (tail != null) tail.localRotation = Quaternion.Euler(20f + 25f * Mathf.Clamp01(speed / 9f), 12f * Mathf.Sin(t * 1.3f), 0);
    }
}
