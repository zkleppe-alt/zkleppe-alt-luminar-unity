using UnityEngine;

// The Forest of Disillusionment's fog (browser: "fog never lifts in here"): walk in under the trees and it closes round
// you, grey-green; it thins in the Homestead meadow and the hidden places, "the fog does not come in here".
public sealed class LuminarFogZone : MonoBehaviour
{
    public Vector2[] poly;                     // the forest's edge (x, z)
    public Vector3[] clear;                    // x, z, radius: no fog here
    public float edgeBlend = 40f;              // metres to thicken over, coming in from the edge
    public float clearBlend = 10f;
    public float nearStart = 8f, nearEnd = 70f;
    public Color fogColour = new Color(0.62f, 0.68f, 0.64f);

    Transform knight; float baseStart, baseEnd; Color baseColour; bool baseFog, wasOn; float amount;
    public static bool Holding { get; private set; }   // the fog is this place's own just now
    void OnDisable() => Holding = false;

    void Start()
    {
        var k = FindFirstObjectByType<LuminarKnight>(); if (k != null) knight = k.transform;
        baseStart = RenderSettings.fogStartDistance; baseEnd = RenderSettings.fogEndDistance; baseColour = RenderSettings.fogColor; baseFog = RenderSettings.fog;
    }

    void Update()
    {
        if (knight == null || poly == null || poly.Length < 3) return;
        if (LuminarKnight.Diving) return;   // under water the knight's own fog holds
        Vector2 p = new Vector2(knight.position.x, knight.position.z);
        float want = 0f;
        if (Inside(p)) want = Mathf.Clamp01(EdgeDistance(p) / edgeBlend);
        if (clear != null)
            foreach (var c in clear)
            {
                float d = (p - new Vector2(c.x, c.y)).magnitude - c.z;
                want *= Mathf.Clamp01(d / clearBlend);
            }
        amount = Mathf.MoveTowards(amount, want, Time.deltaTime * 0.5f);
        if (amount <= 0.001f)
        {
            Holding = false;
            if (wasOn) { RenderSettings.fog = baseFog; RenderSettings.fogStartDistance = baseStart; RenderSettings.fogEndDistance = baseEnd; RenderSettings.fogColor = baseColour; wasOn = false; }
            return;
        }
        if (!wasOn) { baseStart = RenderSettings.fogStartDistance; baseEnd = RenderSettings.fogEndDistance; baseColour = RenderSettings.fogColor; baseFog = RenderSettings.fog; }   // as it is outside today (LuminarSmoothness may have drawn it in)
        wasOn = Holding = true;
        RenderSettings.fog = true;
        RenderSettings.fogStartDistance = Mathf.Lerp(baseStart, nearStart, amount);
        RenderSettings.fogEndDistance = Mathf.Lerp(baseEnd, nearEnd, amount);
        RenderSettings.fogColor = Color.Lerp(baseColour, fogColour, amount);
    }

    bool Inside(Vector2 p)
    {
        bool c = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            if ((poly[i].y > p.y) != (poly[j].y > p.y) && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) c = !c;
        return c;
    }

    float EdgeDistance(Vector2 p)
    {
        float best = float.MaxValue;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            Vector2 a = poly[j], b = poly[i], ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f));
            best = Mathf.Min(best, (p - (a + ab * t)).magnitude);
        }
        return best;
    }
}
