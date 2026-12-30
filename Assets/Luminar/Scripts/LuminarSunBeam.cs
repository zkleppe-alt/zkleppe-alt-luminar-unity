using System.Collections.Generic;
using UnityEngine;

// Dusthaven's cisterns (the browser's V166, "the sun and the mirrors"): noon light comes down a shaft into a bronze bowl
// and is thrown level across the hall. A mirror on its stand turns it a quarter-turn, one slant or the other, and Turn
// swings it to the other slant. The light lights a sun-disc (a gate opens) and breaks the gilded images it rests on.
// An empty bracket lets the light straight past: set General Josiah's Sun Mirror in it (it comes away with you when you
// leave) and it turns the light like the rest.
//
// Like the browser, the light runs on the dungeon's own tile grid (rows of '#' rock and '.' open floor, 1.5 m a tile),
// so it goes exactly where the plan says and never snags on a demon or the knight.
public sealed class LuminarSunBeam : MonoBehaviour
{
    [System.Serializable] public struct Sun { public int gx, gy, dir; public float y; }   // dir 0 north, 1 east, 2 south, 3 west
    public string dungeon = "cata4";
    public string cleanFlag = "chapel:4";
    public string[] rows;                  // '#' stops the light; anything else lets it by
    public float ox, zy;                   // a tile's centre: x = (gx + ox) * 1.5, z = (zy - gy) * 1.5
    public Sun[] suns;
    public LuminarSunMirror[] mirrors;
    public LuminarSunIdol[] idols;
    public LuminarSunDisc[] discs;
    public Material core, halo;
    public float tile = 1.5f;

    readonly List<Transform> pool = new List<Transform>();
    readonly Dictionary<long, LuminarSunMirror> mAt = new Dictionary<long, LuminarSunMirror>();
    readonly Dictionary<long, LuminarSunIdol> iAt = new Dictionary<long, LuminarSunIdol>();
    readonly Dictionary<long, LuminarSunDisc> dAt = new Dictionary<long, LuminarSunDisc>();
    readonly HashSet<LuminarSunIdol> hitIdols = new HashSet<LuminarSunIdol>();
    readonly HashSet<LuminarSunDisc> hitDiscs = new HashSet<LuminarSunDisc>();
    readonly HashSet<LuminarSunMirror> hitMirrors = new HashSet<LuminarSunMirror>();
    float next; string lastKey = "";

    static long K(int x, int y) => ((long)x << 32) ^ (uint)y;
    public bool Clean => !string.IsNullOrEmpty(cleanFlag) && LuminarStory.Flags.Contains(cleanFlag);

    void Start()
    {
        foreach (var m in mirrors) if (m != null) { mAt[K(m.gx, m.gy)] = m; m.beam = this; }
        foreach (var i in idols) if (i != null) { iAt[K(i.gx, i.gy)] = i; i.beam = this; }
        foreach (var d in discs) if (d != null) dAt[K(d.gx, d.gy)] = d;
    }

    bool Rock(int x, int y) => y < 0 || y >= rows.Length || x < 0 || x >= rows[y].Length || rows[y][x] == '#';
    Vector3 At(float gx, float gy, float y) => new Vector3((gx + ox) * tile, y, (zy - gy) * tile);

    public void Poke() { next = 0f; }

    void Update()
    {
        float dt = Time.deltaTime;
        next -= dt;
        if (next <= 0f)
        {
            next = 0.12f;
            hitIdols.Clear(); hitDiscs.Clear(); hitMirrors.Clear();
            var segs = new List<(Vector3 a, Vector3 b)>();
            var key = new System.Text.StringBuilder();
            foreach (var s in suns) Trace(s, segs, key);
            if (key.ToString() != lastKey) { lastKey = key.ToString(); Draw(segs); }
        }
        foreach (var i in idols) if (i != null) i.Shine(hitIdols.Contains(i), dt);
        foreach (var d in discs) if (d != null) d.Shine(hitDiscs.Contains(d) || Clean, dt);
        foreach (var m in mirrors) if (m != null) m.Sheen(hitMirrors.Contains(m));
        float f = 0.85f + Mathf.Sin(Time.time * 9f) * 0.08f;
        if (core != null && core.HasProperty("_EmissionColor")) core.SetColor("_EmissionColor", new Color(1f, 0.96f, 0.85f) * (2.2f * f));
    }

    void Trace(Sun s, List<(Vector3, Vector3)> segs, System.Text.StringBuilder key)
    {
        int dx = s.dir == 1 ? 1 : s.dir == 3 ? -1 : 0, dy = s.dir == 0 ? -1 : s.dir == 2 ? 1 : 0;
        int x = s.gx, y = s.gy; float ax = s.gx, ay = s.gy;
        var seen = new HashSet<long>();
        for (int n = 0; n < 220; n++)
        {
            x += dx; y += dy;
            long vk = K(x, y) * 7 + (dx + 1) * 3 + (dy + 1);
            if (!seen.Add(vk)) break;
            if (Rock(x, y)) { End(ax, ay, x - dx * 0.5f, y - dy * 0.5f, s.y, segs, key); return; }
            if (mAt.TryGetValue(K(x, y), out var m))
            {
                int o = m.State;
                if (o < 0) continue;   // an empty bracket: the light goes straight past
                End(ax, ay, x, y, s.y, segs, key); hitMirrors.Add(m); ax = x; ay = y;
                int t0 = dx;
                if (o == 0) { dx = -dy; dy = -t0; } else { dx = dy; dy = t0; }
                continue;
            }
            if (iAt.TryGetValue(K(x, y), out var idol) && !idol.Gone) { End(ax, ay, x - dx * 0.28f, y - dy * 0.28f, s.y, segs, key); hitIdols.Add(idol); return; }
            if (dAt.TryGetValue(K(x, y), out var disc)) { End(ax, ay, x - dx * 0.2f, y - dy * 0.2f, s.y, segs, key); hitDiscs.Add(disc); return; }
        }
        End(ax, ay, x, y, s.y, segs, key);
    }

    void End(float ax, float ay, float bx, float by, float y, List<(Vector3, Vector3)> segs, System.Text.StringBuilder key)
    {
        segs.Add((At(ax, ay, y), At(bx, by, y)));
        key.Append(ax).Append(',').Append(ay).Append('>').Append(bx).Append(',').Append(by).Append(';');
    }

    void Draw(List<(Vector3 a, Vector3 b)> segs)
    {
        int used = 0;
        foreach (var (a, b) in segs)
        {
            float len = Vector3.Distance(a, b); if (len < 0.01f) continue;
            for (int layer = 0; layer < 2; layer++)
            {
                if (used >= pool.Count)
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = "Sunlight";
                    Destroy(go.GetComponent<Collider>()); go.transform.SetParent(transform, false);
                    var r = go.GetComponent<Renderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                    pool.Add(go.transform);
                }
                var t = pool[used++]; t.gameObject.SetActive(true);
                float w = layer == 0 ? 0.08f : 0.3f;
                t.GetComponent<Renderer>().sharedMaterial = layer == 0 ? core : halo;
                t.SetPositionAndRotation((a + b) / 2f, Quaternion.LookRotation(b - a));
                t.localScale = new Vector3(w, w, len);
            }
        }
        for (int i = used; i < pool.Count; i++) pool[i].gameObject.SetActive(false);
    }

    // the vault gate's switch: every image down
    public bool AllIdolsDown { get { foreach (var i in idols) if (i != null && !i.Gone) return false; return true; } }
}
