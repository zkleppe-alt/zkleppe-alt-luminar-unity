using System.Collections.Generic;
using UnityEngine;

// Water you can swim in. The sea (one level everywhere), a lake (an ellipse), a river (a ribbon with its own water height
// along it), or a box (a pool). The knight asks SurfaceAt where he stands; deep enough over his feet, he swims.
public sealed class LuminarWaterBody : MonoBehaviour
{
    public enum Kind { Sea, Lake, River, Box }
    public Kind kind;
    public float level;                 // the surface (sea, lake, box)
    public float rx, rz;                // lake: half-widths about this object's position
    public Vector3 size;                // box: x and z extent about this object's position
    public float[] ribbon;              // river: x, water y, z, half-width, repeating

    static readonly List<LuminarWaterBody> all = new List<LuminarWaterBody>();
    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);
    // how far to the nearest water of a kind (its edge), as far as `far`: for the sound of it
    public static float Beside(Vector3 p, Kind kind, float far)
    {
        float best = far; foreach (var w in all) { if (w == null || w.kind != kind || w.ribbon == null) continue; for (int i = 0; i + 3 < w.ribbon.Length; i += 4) { float dx = w.ribbon[i] - p.x, dz = w.ribbon[i + 2] - p.z, d = Mathf.Sqrt(dx * dx + dz * dz) - w.ribbon[i + 3]; if (d < best) best = Mathf.Max(0f, d); } } return best;
    }

    public static bool SurfaceAt(Vector3 p, out float y)
    {
        y = float.MinValue; bool any = false;
        foreach (var w in all)
            if (w.Surface(p, out float s) && s > y) { y = s; any = true; }
        return any;
    }

    bool Surface(Vector3 p, out float s)
    {
        s = level;
        Vector3 c = transform.position;
        switch (kind)
        {
            case Kind.Sea: if (LuminarSea.Main != null && LuminarSea.Main.enabled) s = LuminarSea.Main.Surface(p); return true;   // (it rises and falls: LuminarSea)
            case Kind.Lake:
            {
                float dx = (p.x - c.x) / Mathf.Max(0.01f, rx), dz = (p.z - c.z) / Mathf.Max(0.01f, rz);
                return dx * dx + dz * dz < 1f;
            }
            case Kind.Box: return Mathf.Abs(p.x - c.x) < size.x / 2f && Mathf.Abs(p.z - c.z) < size.z / 2f;
            default:
            {
                if (ribbon == null || ribbon.Length < 8) return false;
                float best = float.MaxValue; bool inside = false;
                for (int i = 0; i + 7 < ribbon.Length; i += 4)
                {
                    float ax = ribbon[i], az = ribbon[i + 2], bx = ribbon[i + 4], bz = ribbon[i + 6];
                    float vx = bx - ax, vz = bz - az, len2 = vx * vx + vz * vz;
                    float t = len2 > 0f ? Mathf.Clamp01(((p.x - ax) * vx + (p.z - az) * vz) / len2) : 0f;
                    float qx = ax + vx * t - p.x, qz = az + vz * t - p.z, d2 = qx * qx + qz * qz;
                    float half = Mathf.Lerp(ribbon[i + 3], ribbon[i + 7], t);
                    if (d2 < best && d2 < half * half) { best = d2; s = Mathf.Lerp(ribbon[i + 1], ribbon[i + 5], t); inside = true; }
                }
                return inside;
            }
        }
    }
}
