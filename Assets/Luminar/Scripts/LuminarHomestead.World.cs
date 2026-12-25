using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using R = LuminarHomesteadRules;
using Art = LuminarHomesteadArt;

// The Homestead's life: animals about their houses, ducks on the pond, a dog at his heel, the charger by the stable; smoke, sails
// and the swing; lamps, windows and fireflies after dusk; and the rill, which is laid here (the plot was levelled for it).
public sealed partial class LuminarHomestead
{
    sealed class Animal { public string id, k; public R.Thing home; public Art.Beast b; public LuminarCharger horse; public Transform t; public float x, z, tx, tz, a, wait, y, r = 1f, speed; public bool graze; public int n; }
    readonly List<Animal> animals = new List<Animal>(); sealed class Mote { public SpriteRenderer s; public Vector3 from; public float at, x, z; public int kind; public bool room; } readonly List<Mote> motes = new List<Mote>(); readonly List<Vector4> lamps = new List<Vector4>(); Light[] lit; float night; GameObject rill; Vector3? forgeAt;   // the smithy's fire lights the shop by day as well

    void Herd()
    {
        var want = new Dictionary<string, (string k, R.Thing o, int n)>(); foreach (var o in F.items) { var q = R.Get(o.k); for (int i = 0; i < q.herd; i++) want[$"{o.i}:{i}"] = (q.beast, o, i); if (o.k == "stable") want["horse"] = ("horse", o, 0); } for (int i = 0; i < 3; i++) want["duck" + i] = ("duck", null, i);
        animals.RemoveAll(a => { if (want.TryGetValue(a.id, out var w)) { a.home = w.o; want.Remove(a.id); return false; } Destroy(a.t.gameObject); return true; });
        foreach (var w in want)
        {
            var a = new Animal { id = w.Key, k = w.Value.k, home = w.Value.o, n = w.Value.n, a = UnityEngine.Random.value * 6f, wait = UnityEngine.Random.value * 3f }; if (a.k == "horse") { a.horse = new LuminarCharger("The White Charger", root); a.horse.Dress("white", "#24489a", "#e0b040"); a.t = a.horse.go.transform; a.speed = 1.1f; } else { a.b = new Art.Beast(a.k, a.n, root); a.t = a.b.go.transform; a.speed = a.b.speed; }
            double hx = a.home != null ? a.home.x : 36.5, hz = a.home != null ? a.home.z : -27.4; a.x = (float)hx; a.z = (float)hz; for (int i = 0; i < 40; i++) { float s = a.home != null ? 7f : 5f, x = (float)hx + UnityEngine.Random.Range(-s, s), z = (float)hz + UnityEngine.Random.Range(-s, s); if (Fits(a, x, z)) { a.x = x; a.z = z; break; } } a.tx = a.x; a.tz = a.z; animals.Add(a);
        }
    }
    bool Fits(Animal a, float x, float z)
    {
        if (a.k == "duck") return R.InPond(x, z, -2); if (R.InPool(x, z, 0.4) || R.InPond(x, z, 0.4) || R.Seg(x, z, R.Rill) < 1.2 || z > R.Bluff - 2 || R.Hyp(x, z) > R.RingR(x, z) - 5) return false;
        foreach (var o in F.items) { var q = R.Get(o.k); if (!q.solid || q.path || q.id == "stable" || q.id == "byre" || q.id == "fold") continue; var s = R.Farm.Size(o.k, o.r); if (Math.Abs(o.x - x) < s.w / 2 + 0.4 && Math.Abs(o.z - z) < s.d / 2 + 0.4) return false; } return true;
    }
    void Roam(Animal a, float dt)
    {
        a.wait -= dt; bool dark = night > 0.6f; Vector3 me = Me; float hx = a.home != null ? (float)a.home.x : 36.5f, hz = a.home != null ? (float)a.home.z : -27.4f; bool run = false;
        if (a.k == "dove")   // up and round, morning and evening; on the roof the rest of the day
        {
            float f = clock != null ? clock.Fraction : 0.4f; bool fly = !dark && ((f > 0.27f && f < 0.42f) || (f > 0.62f && f < 0.8f)); a.a += dt * (0.32f + 0.1f * Mathf.Sin(Time.time * 0.2f + a.n)); a.y = Mathf.Lerp(a.y, fly ? 9f + 2f * Mathf.Sin(a.a * 1.7f + a.n) : 4.9f, 1f - Mathf.Exp(-0.8f * dt)); a.r = Mathf.Lerp(a.r, fly ? 8f + a.n * 1.1f : 0.7f, 1f - Mathf.Exp(-0.7f * dt)); float g = a.a * (fly ? 1f : 0.02f) + a.n * 1.2f;
            a.t.position = transform.position + new Vector3(hx + Mathf.Cos(g) * a.r, Ground(hx, hz) + a.y, hz + Mathf.Sin(g) * a.r); a.t.rotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(g), 0, Mathf.Cos(g))); a.b.Tick(dt, fly || a.r > 1.4f ? 1f : 0f, false); return;
        }
        float mine = new Vector2(me.x - a.x, me.z - a.z).magnitude; if (a.k == "dog" && Home && owned && mine < 26f && !building) { a.graze = false; run = mine > 5f; if (mine > 3.2f) { a.tx = me.x; a.tz = me.z; } else if (mine < 2.1f) { a.tx = a.x; a.tz = a.z; } }
        else if (a.wait < 0f)
        {
            a.wait = UnityEngine.Random.Range(3f, 10f); a.graze = UnityEngine.Random.value < 0.55f; float far = a.k == "sheep" ? 10f : a.k == "cow" ? 13f : a.k == "horse" ? 9f : 7f; if (dark) far *= 0.4f;
            if (!a.graze || a.k == "duck") for (int i = 0; i < 12; i++) { Vector2 q = UnityEngine.Random.insideUnitCircle * far; if (Fits(a, hx + q.x, hz + q.y)) { a.tx = hx + q.x; a.tz = hz + q.y; break; } } if (UnityEngine.Random.value < 0.12f && mine < 16f && Home) LuminarHuntSound.Play(a.k == "horse" ? "earth" : a.k, 0.35f * (1f - mine / 16f));
        }
        float dx = a.tx - a.x, dz = a.tz - a.z, v = 0f; if (dx * dx + dz * dz > 0.09f) { v = a.speed * (run ? 3.2f : 1f); a.a = Mathf.MoveTowardsAngle(a.a * Mathf.Rad2Deg, Mathf.Atan2(dx, dz) * Mathf.Rad2Deg, 195f * dt) * Mathf.Deg2Rad; float nx = a.x + Mathf.Sin(a.a) * v * dt, nz = a.z + Mathf.Cos(a.a) * v * dt; if (a.k == "dog" || a.k == "duck" || Fits(a, nx, nz)) { a.x = nx; a.z = nz; } else { a.tx = a.x; a.tz = a.z; a.wait = 0.4f; v = 0f; } }
        Vector3 p = At(a.x, a.z); if (a.k == "duck" && LuminarWaterBody.SurfaceAt(p, out float wy) && wy > p.y - 0.2f) p.y = wy - 0.03f + Mathf.Sin(Time.time * 1.6f + a.n * 2f) * 0.015f; a.t.SetPositionAndRotation(p, Quaternion.Euler(0, a.a * Mathf.Rad2Deg, 0)); if (a.horse != null) a.horse.Tick(dt, v); else a.b.Tick(dt, v, a.graze && v <= 0f);
    }

    // where the lamps, the hearths and the chimneys are, whenever something is built or moved
    void Lights()
    {
        lamps.Clear(); forgeAt = null; foreach (var o in F.items) if (o.k == "smithy" && looks.TryGetValue(o.i, out var shop)) forgeAt = shop.go.transform.TransformPoint(new Vector3(-1.6f, 1.9f, -0.5f)); foreach (var m in motes) if (m.s != null && !m.room) Destroy(m.s.gameObject); motes.RemoveAll(m => !m.room); if (rill == null) LayRill();
        foreach (var o in F.items) { if (!looks.TryGetValue(o.i, out var l)) continue; foreach (var q in l.lights) { Vector3 p = l.go.transform.TransformPoint(q); lamps.Add(new Vector4(p.x, p.y, p.z, q.w)); } if (l.flame) for (int i = 0; i < 9; i++) Add(0, l.go.transform.TransformPoint(l.flameAt), i / 9f); if (l.smoke || l.flame) for (int i = 0; i < 6; i++) Add(1, l.go.transform.TransformPoint(l.smoke ? l.smokeAt : l.flameAt + Vector3.up * 0.8f), i / 6f); }
        for (int i = 0; i < 34; i++) { float x = UnityEngine.Random.Range(-52f, 52f), z = UnityEngine.Random.Range(-52f, 52f); Add(2, At(x, z, 0.9f), UnityEngine.Random.value * 9f); }
    }
    void Add(int kind, Vector3 from, float at, Transform under = null) { var g = new GameObject(kind == 0 ? "Flame" : kind == 1 ? "Smoke" : "Firefly"); g.transform.SetParent(under != null ? under : root, false); var s = g.AddComponent<SpriteRenderer>(); s.sprite = Art.Puff; motes.Add(new Mote { s = s, from = from, at = at, kind = kind, room = under != null }); }
    void World(float dt)
    {
        float f = clock != null ? clock.Fraction : 0.4f; night = f > 0.5f ? Mathf.InverseLerp(0.74f, 0.82f, f) : 1f - Mathf.InverseLerp(0.24f, 0.31f, f); Art.Night(night); foreach (var a in animals) Roam(a, dt); foreach (var l in looks.Values) { if (l.spin != null) l.spin.Rotate(0, 0, -32f * dt, Space.Self); if (l.swing != null) l.swing.localRotation = Quaternion.Euler(9f * Mathf.Sin(Time.time * 1.3f), 0, 0); }
        var cam = Camera.main; if (cam != null) foreach (var m in motes)
        {
            if (!m.s.gameObject.activeInHierarchy) continue;
            Vector3 p = m.from; float size, alpha; Color c; if (m.kind == 0) { m.at += dt * 1.3f; if (m.at > 1f) { m.at -= 1f; m.x = UnityEngine.Random.Range(-0.16f, 0.16f); m.z = UnityEngine.Random.Range(-0.16f, 0.16f); } p += new Vector3(m.x * (1 - m.at), 0.1f + m.at * 0.9f, m.z * (1 - m.at)); size = 0.55f * (1f - m.at) + 0.12f; c = Color.Lerp(new Color(1f, 0.85f, 0.4f), new Color(0.95f, 0.35f, 0.12f), m.at); alpha = 0.85f * (1f - m.at); }
            else if (m.kind == 1) { m.at += dt * 0.12f; if (m.at > 1f) m.at -= 1f; p += new Vector3(m.at * 1.4f, m.at * 4f, m.at * 0.6f); size = 0.5f + m.at * 1.7f; c = new Color(0.82f, 0.82f, 0.84f); alpha = 0.26f * (1f - m.at) * Mathf.Min(1f, m.at * 6f); }
            else { m.at += dt; p += new Vector3(Mathf.Sin(m.at * 0.4f) * 3f, 0.5f * Mathf.Sin(m.at * 0.7f), Mathf.Cos(m.at * 0.33f) * 3f); size = 0.13f; c = new Color(0.85f, 1f, 0.45f); alpha = Mathf.Max(0f, Mathf.Sin(m.at * 1.6f)) * night; }
            bool on = alpha > 0.01f; if (m.s.enabled != on) m.s.enabled = on; if (!on) continue; m.s.transform.SetPositionAndRotation(p, cam.transform.rotation); m.s.transform.localScale = Vector3.one * size; c.a = alpha; m.s.color = c;
        }
        // four real lights are enough: they go to whichever lamps are nearest him
        if (lit == null) { lit = new Light[4]; for (int i = 0; i < 4; i++) { lit[i] = new GameObject("Lamplight").AddComponent<Light>(); lit[i].transform.SetParent(root, false); lit[i].type = LightType.Point; lit[i].color = new Color(1f, 0.74f, 0.42f); lit[i].shadows = LightShadows.None; lit[i].range = 13f; } }
        if (forgeAt.HasValue && (night < 0.02f)) { for (int i = 1; i < 4; i++) lit[i].enabled = false; lit[0].enabled = true; lit[0].transform.position = forgeAt.Value; lit[0].intensity = 1.2f + 0.12f * Mathf.Sin(Time.time * 9f) * Mathf.Sin(Time.time * 5.3f); return; } if (night < 0.02f) { foreach (var l in lit) l.enabled = false; return; } Vector3 at = building ? transform.position + focus : knight.transform.position; var near = lamps.OrderBy(q => ((Vector3)q - at).sqrMagnitude).Take(4).ToList(); for (int i = 0; i < 4; i++) { lit[i].enabled = i < near.Count; if (i < near.Count) { lit[i].transform.position = near[i]; lit[i].intensity = night * (1.1f + near[i].w * 0.7f) * (0.96f + 0.04f * Mathf.Sin(Time.time * 9f + i)); } }
    }
    // Aldric's rill, from the pool to the pond: pebbled banks, and water a finger deep over the grass
    void LayRill()
    {
        var pts = new List<Vector2>(); var P = R.Rill; for (int i = 0; i < P.GetLength(0) - 1; i++) for (int s = 0; s < 8; s++) { float u = s / 8f; Vector2 K(int j) { j = Mathf.Clamp(j, 0, P.GetLength(0) - 1); return new Vector2((float)P[j, 0], (float)P[j, 1]); } Vector2 a = K(i - 1), b = K(i), c = K(i + 1), d = K(i + 2); pts.Add(0.5f * (2f * b + (c - a) * u + (2f * a - 5f * b + 4f * c - d) * u * u + (3f * b - a - 3f * c + d) * u * u * u)); } pts.Add(new Vector2((float)P[P.GetLength(0) - 1, 0], (float)P[P.GetLength(0) - 1, 1]));
        Mesh Strip(float half, float up, Color col) { var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); for (int i = 0; i < pts.Count; i++) { Vector2 d = (pts[Mathf.Min(i + 1, pts.Count - 1)] - pts[Mathf.Max(0, i - 1)]).normalized, n = new Vector2(-d.y, d.x) * half * (1f + 0.12f * Mathf.Sin(i * 1.7f)); foreach (float e in new[] { -1f, 1f }) { Vector2 q = pts[i] + n * e; v.Add(new Vector3(q.x, Ground(pts[i].x, pts[i].y) + up, q.y)); uv.Add(LuminarHuntArt.Uv(col)); } if (i > 0) { int k = i * 2; t.AddRange(new[] { k - 2, k - 1, k, k - 1, k + 1, k }); } } LuminarHuntArt.Settle(); var m = new Mesh { name = "Rill", vertices = v.ToArray(), uv = uv.ToArray(), triangles = t.ToArray() }; m.RecalculateNormals(); if (m.normals[0].y < 0f) { m.triangles = m.triangles.Reverse().ToArray(); m.RecalculateNormals(); } m.RecalculateBounds(); return m; }
        rill = new GameObject("Aldric's Rill"); rill.transform.SetParent(root, false); LuminarHuntArt.Put("Bed", rill.transform, Strip(1.05f, 0.03f, new Color(0.55f, 0.49f, 0.37f))); LuminarHuntArt.Put("Water", rill.transform, Strip(0.72f, 0.06f, new Color(0.30f, 0.58f, 0.74f)), water);
        var stone = new LuminarHuntArt.Shape(); var r = new System.Random(4); for (int i = 1; i < pts.Count; i++) foreach (float e in new[] { -1f, 1f }) { Vector2 d = (pts[i] - pts[i - 1]).normalized, q = pts[i] + new Vector2(-d.y, d.x) * e * (0.85f + (float)r.NextDouble() * 0.3f); float s = 0.1f + (float)r.NextDouble() * 0.16f; stone.Ball(i % 2 == 0 ? 0x9c968a : 0x857f74, new Vector3(q.x, Ground(q.x, q.y) + s * 0.3f, q.y), new Vector3(s, s * 0.7f, s * 1.1f), new Vector3(0, i * 40f, 0), 0f, 6, 4); } LuminarHuntArt.Put("Pebbles", rill.transform, stone.Mesh("Pebbles"));
        if (actor != null) { var g = new GameObject("The Homestead Pond (fish)"); g.transform.SetParent(root, false); g.transform.position = At(36.5 - 13.7 - 0.9, -27.4, 0.1f); var u = g.AddComponent<LuminarUsePoint>(); u.action = LuminarUsePoint.ActionKind.Talk; u.verb = "Fish at"; u.label = "the pond"; u.reach = 2.4f; u.lines = new[] { "" }; var fish = g.AddComponent<LuminarFishing>(); fish.place = "the Homestead pond"; fish.golden = false; u.fishing = fish; actor.AddPoint(u); }
    }
}
