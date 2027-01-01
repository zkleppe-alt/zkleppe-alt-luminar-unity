using System;
using System.Collections.Generic;
using UnityEngine;

// The realm's roads, laid as the lanes in Hearthvale are: a strip of the artist's worn earth with grass hanging over its sides, from town to town (Zak, walking to Ironhold: "there's no trail from Hearthvale";
// there was one, but only as a stain in the ground's own colours). And a signpost where each road leaves a town, and wherever two meet, its arms turned to where they lead.
public static partial class LuminarSceneBuilder
{
    static List<Vector3> RoadCurve(float[] pts)
    {   // smooth through its points; Tools/world/ironhold_walls.py wears the ground along the same line
        var p = new List<Vector3>(); for (int i = 0; i + 1 < pts.Length; i += 2) p.Add(new Vector3(pts[i], 0, pts[i + 1])); var o = new List<Vector3>(); if (p.Count < 2) return o; p.Insert(0, 2 * p[0] - p[1]); p.Add(2 * p[p.Count - 1] - p[p.Count - 2]);
        for (int k = 1; k + 2 < p.Count; k++)
        {
            Vector3 a = p[k - 1], b = p[k], c = p[k + 1], d = p[k + 2]; int n = Mathf.Max(2, Mathf.RoundToInt((c - b).magnitude / 1.6f));
            for (int i = 0; i < n; i++) { float t = i / (float)n; o.Add(0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * (t * t) + (3 * b - a - 3 * c + d) * (t * t * t))); }
        }
        o.Add(p[p.Count - 2]); return o;
    }

    static void Roads(WorldMeta meta, Terrain terrain, List<LuminarUsePoint> points)
    {
        if (meta.roads == null) return; var home = new GameObject("Roads").transform; var laid = new Dictionary<(int, int), Brush>(); const float big = 48f; float level = 0; int signs = 0; double metres = 0; Vector3 quick = QuickCentre(); var ways = new List<List<Vector3>>();
        float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude; Vector3 Of(WorldVillage v) => new Vector3(v.x, 0, v.z);
        // grass hangs over a road's sides only where grass grows: not on Ironhold's red rock, nor the desert, nor the ash
        float[,,] paint = terrain.terrainData != null ? terrain.terrainData.GetAlphamaps(0, 0, terrain.terrainData.alphamapWidth, terrain.terrainData.alphamapHeight) : null; var grassy = new List<int>(); if (meta.layers != null) for (int l = 0; l < meta.layers.Length; l++) if (meta.layers[l].name == "Meadow" || meta.layers[l].name == "Fell grass" || meta.layers[l].name == "Forest floor" || meta.layers[l].name == "Marsh") grassy.Add(l);
        bool Green(Vector3 p) { if (paint == null || paint.GetLength(0) < 2) return false; int j = Mathf.Clamp((int)(p.z / meta.size[2] * paint.GetLength(0)), 0, paint.GetLength(0) - 1), i = Mathf.Clamp((int)(p.x / meta.size[0] * paint.GetLength(1)), 0, paint.GetLength(1) - 1); float s = 0; foreach (int l in grassy) s += paint[j, i, l]; return s > 0.45f; }
        bool Gone(Vector3 p)
        {   // Hearthvale has had its lanes laid already, and the towns are paved within
            if (quickVillage != null && Flat(p, quick) > quickReach) return true; foreach (var v in meta.villages) if (Flat(p, Of(v)) < (v.name == "Hearthvale" ? 130f : v.name == "Ironhold" ? 22f : 40f)) return true;
            if (GroundAt(terrain, p) < meta.seaLevel + 0.25f) return true; if (meta.rivers != null) foreach (var r in meta.rivers) for (int i = 0; i + 7 < r.points.Length; i += 4)
                    {
                        float ax = r.points[i], az = r.points[i + 2]; if (Mathf.Abs(ax - p.x) > 90f || Mathf.Abs(az - p.z) > 90f) continue; Vector2 d = new Vector2(r.points[i + 4] - ax, r.points[i + 6] - az), q = new Vector2(p.x - ax, p.z - az); float u = d.sqrMagnitude < 1e-6f ? 0 : Mathf.Clamp01(Vector2.Dot(q, d) / d.sqrMagnitude);
                        if ((q - d * u).magnitude < Mathf.Max(r.points[i + 3], r.points[i + 7]) + 0.6f && GroundAt(terrain, p) < Mathf.Lerp(r.points[i + 1], r.points[i + 5], u) + 0.3f) return true;
                    }
            return false;
        }
        bool OnOther(List<Vector3> me, Vector3 p) { foreach (var o in ways) { if (o == me) continue; for (int i = 0; i < o.Count; i += 2) if (Mathf.Abs(o[i].x - p.x) < 3f && Mathf.Abs(o[i].z - p.z) < 3f && Flat(o[i], p) < 2.6f) return true; } return false; }
        void Lay(List<Vector3> at, float half)
        {
            foreach (var (tex, from, wide, every) in new[] { ("lane", -half - 0.1f, half * 2 + 0.2f, 5.5f), ("pathedge", half - 0.42f, 1.0f, 8f), ("pathedge", half - 0.42f, -1.0f, 8f) })
            {
                int side = wide < 0 ? -1 : 1; float w = Mathf.Abs(wide), run = 0; const int K = 5; Vector3[] had = null; float hadU = 0;
                for (int i = 0; i < at.Count; i++)
                {
                    if (i > 0) run += Flat(at[i], at[i - 1]); if (Gone(at[i])) { had = null; continue; } Vector3 d = at[Mathf.Min(at.Count - 1, i + 1)] - at[Mathf.Max(0, i - 1)]; d.y = 0; d.Normalize(); Vector3 s = new Vector3(d.z, 0, -d.x) * side; if (tex == "pathedge" && (!Green(at[i] + s * (half + 4.5f)) || OnOther(at, at[i] + s * half))) { had = null; continue; } var row = new Vector3[K];
                    for (int q = 0; q < K; q++) { Vector3 p = at[i] + s * (from + w * q / (K - 1f)); p.y = GroundAt(terrain, p) + 0.035f; row[q] = p; }
                    if (had != null)
                    {
                        var k = (Mathf.FloorToInt(had[0].x / big), Mathf.FloorToInt(had[0].z / big)); if (!laid.TryGetValue(k, out var br)) laid[k] = br = new Brush(); Vector3 o = new Vector3((k.Item1 + 0.5f) * big, level, (k.Item2 + 0.5f) * big); if (tex == "lane") metres += Flat(at[i], at[i - 1]);
                        for (int q = 0; q + 1 < K; q++) { float v0 = q / (K - 1f), v1 = (q + 1) / (K - 1f); br.Quad(tex, had[q] - o, had[q + 1] - o, row[q + 1] - o, row[q] - o, new Vector2(hadU, v0), new Vector2(hadU, v1), new Vector2(run / every, v1), new Vector2(run / every, v0), Vector3.up); }
                    }
                    had = row; hadU = run / every;
                }
            }
        }
        foreach (var r in meta.roads) ways.Add(RoadCurve(r.points)); foreach (var c in ways) Lay(c, 2.0f);
        foreach (var kv in laid) { var g = new GameObject($"Road {kv.Key.Item1} {kv.Key.Item2}"); g.transform.SetParent(home, false); g.transform.position = new Vector3((kv.Key.Item1 + 0.5f) * big, level, (kv.Key.Item2 + 0.5f) * big); g.isStatic = true; kv.Value.Hang(g.transform, 0); }

        // ---- the signposts ----
        string Town(Vector3 p) { string best = null; float d = 170f; foreach (var v in meta.villages) if (Flat(p, Of(v)) < d) { d = Flat(p, Of(v)); best = v.name; } return best; }
        for (int w = 0; w < ways.Count; w++) foreach (bool last in new[] { false, true })
            {
                var way = ways[w]; if (way.Count < 90) continue; Vector3 end = way[last ? way.Count - 1 : 0]; string near = Town(end), beyond = Town(way[last ? 0 : way.Count - 1]); if (near == null) continue;
                float far = near == "Hearthvale" ? 96f : near == "Ironhold" ? 116f : 120f, run = 0; Vector3 mid = Vector3.zero; foreach (var v in meta.villages) if (v.name == near) mid = Of(v);
                int at = last ? way.Count - 1 : 0, step = last ? -1 : 1; while (at + step > 0 && at + step < way.Count - 1 && (Flat(way[at], mid) < far)) { run += Flat(way[at], way[at + step]); at += step; } int off = Mathf.Clamp(at + step * 6, 0, way.Count - 1); if (off == at) continue;
                Vector3 onward = (way[off] - way[at]); onward.y = 0; onward.Normalize(); var arms = new List<(string, Vector3)>(); if (beyond != null) arms.Add((beyond, onward)); arms.Add((near, -onward));
                for (int o = 0; o < ways.Count; o++)
                {   // where another road runs off from beside it, that one's town too
                    if (o == w) continue; int k = 0; float d = 1e9f; for (int i = 0; i < ways[o].Count; i++) { float e = Flat(ways[o][i], way[at]); if (e < d) { d = e; k = i; } } if (d > 24f) continue;
                    foreach (int dir in new[] { -1, 1 }) { int to = k + dir * 14; if (to < 0 || to >= ways[o].Count) continue; string there = Town(ways[o][dir < 0 ? 0 : ways[o].Count - 1]); if (there == null || arms.Exists(a => a.Item1 == there)) continue; Vector3 q = ways[o][to] - way[at]; q.y = 0; arms.Add((there, q.normalized)); }
                }
                Vector3 stand = way[at] + new Vector3(onward.z, 0, -onward.x) * 3.3f; stand.y = GroundAt(terrain, stand); if (Gone(stand) && near != "Hearthvale" || quickVillage != null && Flat(stand, quick) > quickReach) continue; bool taken = false; foreach (Transform t in home) if (t.name.StartsWith("Signpost", StringComparison.Ordinal) && Flat(t.position, stand) < 45f) taken = true; if (taken) continue;
                RoadSign(home, stand, arms, points); signs++;
            }
        Debug.Log($"Luminar: {metres:F0} m of road laid, {signs} signposts.");
    }

    static readonly string[] SignRows = { "Hearthvale", "Ironhold", "Saltmere", "Thornwood", "Dusthaven", "Crystalpeak", "Ashfield", "Stormgate", "Shadowmere", "Hellgate", "Homestead", "" };   // armsr.png, from the top
    static void RoadSign(Transform home, Vector3 at, List<(string to, Vector3 way)> arms, List<LuminarUsePoint> points)
    {
        var g = new GameObject("Signpost: " + arms[0].to); g.transform.SetParent(home, false); g.transform.position = at; var br = new Brush(); float top = 1.95f + arms.Count * 0.46f; g.isStatic = true;
        br.Wood("beam", new Vector3(0, top / 2 - 0.15f, 0), new Vector3(0.20f, top + 0.3f, 0.20f), Quaternion.identity); br.Turned("beam", Vector3.up * (top - 0.02f), Quaternion.Euler(0, 45, 0), new[] { 0f, 0.05f, 0.18f }, new[] { 0.18f, 0.18f, 0.01f }, 4, 4f);
        br.Tiled("stone", Vector3.up * 0.06f, new Vector3(0.50f, 0.34f, 0.50f), Quaternion.Euler(0, 20, 0), 1.8f, 1.8f); Boulder(br, "river-stone-1", new Vector3(0.38f, -0.06f, 0.22f), 0.42f, 40f); Boulder(br, "river-stone-3", new Vector3(-0.30f, -0.06f, 0.30f), 0.32f, 160f);
        string words = ""; for (int i = 0; i < arms.Count; i++)
        {
            Vector3 d = arms[i].way, f = Vector3.Cross(d, Vector3.up).normalized, m = d * 0.66f + Vector3.up * (top - 0.28f - i * 0.46f); const float w = 1.26f, h = 0.44f; int row = Array.IndexOf(SignRows, arms[i].to); if (row < 0) row = SignRows.Length - 1; float v0 = 1 - (row + 1) / 12f, v1 = 1 - row / 12f;
            foreach (int e in new[] { -1, 1 }) { Vector3 n = f * e; bool right = Vector3.Dot(Vector3.Cross(n, Vector3.up), d) > 0; br.Card("armsr", m + n * 0.05f, n, w, h, null, right ? 0f : 0.5f, v0, right ? 0.5f : 1f, v1, (n + Vector3.up * 0.4f).normalized); }
            br.Wood("board", m - d * 0.13f, new Vector3(0.09f, 0.31f, w * 0.7f), Quaternion.LookRotation(d)); words += (i == 0 ? "" : i == arms.Count - 1 ? ", and " : ", ") + arms[i].to;
        }
        br.Hang(g.transform, 0); var post = g.AddComponent<BoxCollider>(); post.center = Vector3.up * 1.3f; post.size = new Vector3(0.3f, 2.6f, 0.3f);
        var u = new GameObject("Read: the signpost").AddComponent<LuminarUsePoint>(); u.transform.SetParent(g.transform, false); u.action = LuminarUsePoint.ActionKind.Talk; u.label = "the signpost"; u.verb = "Read"; u.speaker = "The signpost"; u.lines = new[] { $"Each arm is turned the way it says: {words}." }; u.reach = 2.2f; points?.Add(u);
    }
}
