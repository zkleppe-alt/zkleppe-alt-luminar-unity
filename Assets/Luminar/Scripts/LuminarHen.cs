using UnityEngine;

// A hen about the yard: she walks a little, stands, scratches and pecks, and hurries off when you come too close. She keeps near her house and to the ground, and goes to sleep (does nothing at all) when you're far away.
public sealed class LuminarHen : MonoBehaviour
{
    public Transform body; public Vector3 home; public float reach = 3.8f;
    enum Doing { Stand, Peck, Walk, Run }
    Doing now; float left, t, step; Vector3 to; Terrain land; System.Random dice;

    void Start() { dice = new System.Random(name.GetHashCode() ^ (int)(transform.position.x * 131f) ^ (int)(transform.position.z * 977f)); land = Terrain.activeTerrain; left = R(0f, 2f); }
    float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);

    void Update()
    {
        var k = LuminarKnight.Main; Vector3 p = transform.position; float far = k == null ? 0f : Vector3.Distance(k.transform.position, p); if (far > 45f || body == null) return;
        float dt = Time.deltaTime; t += dt; left -= dt;
        if (k != null && far < 1.7f && now != Doing.Run) { Vector3 away = p - k.transform.position; away.y = 0f; if (away.sqrMagnitude < 0.01f) away = transform.forward; Go(Doing.Run, Within(p + Quaternion.Euler(0f, R(-40f, 40f), 0f) * away.normalized * 2.8f), 1.6f); }
        else if (left <= 0f) { float d = R(0f, 1f); if (d < 0.40f) Go(Doing.Peck, p, R(1.4f, 3.2f)); else if (d < 0.62f) Go(Doing.Stand, p, R(0.8f, 2.4f)); else Go(Doing.Walk, Within(home + Quaternion.Euler(0f, R(0f, 360f), 0f) * Vector3.forward * R(1.9f, reach)), R(2f, 5f)); }
        float nod = 0f, bob = 0f;
        if (now == Doing.Walk || now == Doing.Run)
        {
            Vector3 way = to - p; way.y = 0f; if (way.magnitude < 0.12f) left = 0f;
            else
            {
                float v = now == Doing.Run ? 2.3f : 0.55f; transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(way), (now == Doing.Run ? 620f : 240f) * dt); p += transform.forward * (v * dt); Vector3 out9 = p - home; out9.y = 0f; if (out9.magnitude < 1.45f) p = home + out9.normalized * 1.45f + Vector3.up * (p.y - home.y);   // (round her house, not through it)
                p.y = land != null ? land.SampleHeight(p) + land.GetPosition().y : p.y; transform.position = p; step += v * dt; bob = Mathf.Abs(Mathf.Sin(step * 16f)) * 0.022f; nod = Mathf.Sin(step * 32f) * 5f;
            }
        }
        else if (now == Doing.Peck) { float c = Mathf.Repeat(t * 1.5f, 1f); nod = c < 0.55f ? Mathf.Sin(c / 0.55f * Mathf.PI) * 44f : 0f; }
        else nod = Mathf.Sin(t * 1.7f) * 3f;
        body.localPosition = new Vector3(0f, bob, 0f); body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.Euler(nod, now == Doing.Walk ? Mathf.Sin(step * 16f) * 4f : 0f, 0f), Mathf.Clamp01(dt * 14f));
    }
    void Go(Doing what, Vector3 where, float time) { now = what; to = where; left = time; t = 0f; }
    Vector3 Within(Vector3 p) { Vector3 d = p - home; d.y = 0f; float m = Mathf.Clamp(d.magnitude, 1.7f, reach + 1.2f); return home + (d.sqrMagnitude < 0.01f ? Vector3.forward : d.normalized) * m; }
}
