using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// The things the artist painted from the front, the back, the side and above (batch 12): beasts, stools, the bell, the saw, the tomb's door. Tools/art/valley/carve.py carves each out of its pictures
// (Art/Valley/carved.bytes, carveda.jpg, carvedb.jpg); here they're put in the village. Each stands with its feet at 0, its front toward +z, one metre high until it's scaled.
public static partial class LuminarSceneBuilder
{
    sealed class Hewn { public string sheet; public float wide, deep; public Vector3[] v, n; public Vector2[] uv; public int[] t; }
    static Dictionary<string, Hewn> carvedBook; static DateTime carvedWhen;
    static Hewn CarvedOf(string name)
    {
        string f0 = ValleyArt + "/carved.bytes"; var all = new[] { f0, ValleyArt + "/carvedi.bytes", ValleyArt + "/carvedk.bytes" }; if (!File.Exists(f0)) return null; DateTime when = default; foreach (string f in all) if (File.Exists(f) && File.GetLastWriteTimeUtc(f) > when) when = File.GetLastWriteTimeUtc(f); if (carvedBook == null || when != carvedWhen)
        {
            carvedWhen = when; carvedBook = new Dictionary<string, Hewn>(); foreach (string f in all) if (File.Exists(f)) using (var r = new BinaryReader(File.OpenRead(f)))
                for (int left = r.ReadInt32(); left > 0; left--)
                {
                    string nm = System.Text.Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte())); var b = new Hewn { sheet = "carved" + (char)r.ReadByte(), wide = r.ReadSingle(), deep = r.ReadSingle() }; int nv = r.ReadInt32(), nt = r.ReadInt32(); b.v = new Vector3[nv]; b.n = new Vector3[nv]; b.uv = new Vector2[nv]; b.t = new int[nt];
                    for (int i = 0; i < nv; i++) b.v[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); for (int i = 0; i < nv; i++) b.n[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); for (int i = 0; i < nv; i++) b.uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle()); for (int i = 0; i < nt; i++) b.t[i] = r.ReadInt32(); carvedBook[nm] = b;
                }
        }
        return carvedBook.TryGetValue(name, out var c) ? c : null;
    }
    // foot: the ground under its middle; q: the way it faces; h: how high. size: across, up and deep, where it isn't to keep its own shape
    static void Carved(Brush br, string name, Vector3 foot, Quaternion q, float h, Vector3? size = null)
    {
        var b = CarvedOf(name); if (b == null) return; Vector3 s = size is Vector3 z ? new Vector3(z.x / b.wide, z.y, z.z / b.deep) : Vector3.one * h, u = new Vector3(1 / s.x, 1 / s.y, 1 / s.z); var v = new Vector3[b.v.Length]; var n = new Vector3[v.Length];
        for (int i = 0; i < v.Length; i++) { v[i] = foot + q * Vector3.Scale(b.v[i], s); n[i] = (q * Vector3.Scale(b.n[i], u)).normalized; } br.Mass(b.sheet, v, n, b.uv, b.t);
    }

    // what goes about: Farmer Eli's hens, scratching round their house
    static void PaintLife(Transform village, Terrain terrain)
    {
        var house = village.Find("Hen House"); if (house == null || CarvedOf("hen") == null) return;
        for (int i = 0; i < 5; i++)
        {
            float a = (40 + i * 67) * Mathf.Deg2Rad, r = 2.1f + (i * 5 % 3) * 0.55f; Vector3 p = house.position + new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r); p.y = GroundAt(terrain, p); var g = new GameObject("Hen").transform; g.SetParent(house, true); g.SetPositionAndRotation(p, Quaternion.Euler(0, i * 81, 0));
            var body = new GameObject("Hen Body").transform; body.SetParent(g, false); var br = new Brush(); Carved(br, "hen", Vector3.zero, squarely, 0.46f + (i % 3) * 0.03f); br.Hang(body, 0, false); var life = g.gameObject.AddComponent<LuminarHen>(); life.body = body; life.home = house.position; life.reach = 3.8f;
        }
    }
}
