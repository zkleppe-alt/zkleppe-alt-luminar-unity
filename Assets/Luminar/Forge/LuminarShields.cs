using System;
using System.Collections.Generic;
using UnityEngine;

// His shields, with the arms of Luminar on them (the tree, the wheel in the thorns, the crown): the phone's own (Web/forge/shields.js, by
// Tools/unity/shields.py). Three kinds, and each is a trade: the kite is good at everything; the round one is quick, and much easier to parry with, but more
// gets past it; the tower lets almost nothing through, and is slow. Which he carries goes by the shield he wears (LuminarGear); with the whole armor of God on, it is the Shield of Faith.
public static class LuminarShields
{
    public sealed class Kind { public string id, note; public float parry, block, move; public Vector3 back; public float askew; }   // parry: his moment to parry, against the kite's; block: how much more or less gets through; move: how fast he goes behind it; back, askew: how it lies on his back (his left +x, as on the phone)
    public static readonly Kind Kite = new Kind { id = "kite", parry = 1f, block = 1f, move = 1f, back = new Vector3(0f, -0.06f, -0.315f), askew = 0.20f, note = "Good at everything." },
        Round = new Kind { id = "round", parry = 1.45f, block = 2.2f, move = 1.45f, back = new Vector3(0f, -0.05f, -0.305f), askew = 0f, note = "Quick: much easier to parry with, and you hardly slow down, but more gets past it." },
        Tower = new Kind { id = "tower", parry = 0.6f, block = 0.35f, move = 0.68f, back = new Vector3(0f, -0.20f, -0.33f), askew = 0.10f, note = "A wall: almost nothing gets through, and held up it halves even a red blow. Slow, and hard to parry with." };
    static readonly Dictionary<string, (string look, Kind kind)> Items = new Dictionary<string, (string, Kind)> { ["knight_shield"] = ("knight", Kite), ["kite"] = ("kite", Kite), ["buckler"] = ("round", Round), ["shield_ruth"] = ("captain", Round), ["tower"] = ("tower", Tower), ["shield_faith"] = ("faith", Kite) };
    public static readonly string[] All = { "knight_shield", "kite", "buckler", "shield_ruth", "tower" };
    public static string Worn => LuminarSuit.Worn == "glory" ? "shield_faith" : LuminarGear.Worn("shield") is string s && Items.ContainsKey(s) ? s : "knight_shield";
    public static Kind Of(string item) => Items.TryGetValue(item ?? "", out var i) ? i.kind : null;
    public static Kind Now => Of(Worn);

    static Dictionary<string, Mesh> meshes; static readonly Dictionary<string, Material> faces = new Dictionary<string, Material>();
    static Mesh MeshOf(string name)
    {
        if (meshes == null) { meshes = new Dictionary<string, Mesh>(); var a = Resources.Load<TextAsset>("Forge/shields"); if (a != null) LuminarHomesteadArt.Meshes(a, meshes); else Debug.LogWarning("[Luminar] Resources/Forge/shields.bytes is missing: he keeps the old shield."); }
        return meshes.TryGetValue(name, out var m) ? m : null;
    }
    public static bool Ready => MeshOf("knight") != null;
    static Material Face(string look, Mesh m)
    {
        if (faces.TryGetValue(look, out var f) && f != null) return f; var v = m.vertices; var uv = new Vector2[v.Length]; Vector2 lo = new Vector2(9f, 9f), hi = new Vector2(-9f, -9f); foreach (var p in v) { lo = new Vector2(Mathf.Min(lo.x, p.x), Mathf.Min(lo.y, p.y)); hi = new Vector2(Mathf.Max(hi.x, p.x), Mathf.Max(hi.y, p.y)); } for (int i = 0; i < v.Length; i++) uv[i] = new Vector2((hi.x - v[i].x) / (hi.x - lo.x), (v[i].y - lo.y) / (hi.y - lo.y)); m.uv = uv;   // seen from before him, his left is on the right
        f = new Material(LuminarHuntArt.Painted) { name = "Shield " + look }; var a = Resources.Load<TextAsset>("Forge/shield_" + look); if (a != null) { var t = new Texture2D(2, 2, TextureFormat.RGB24, true) { name = "Shield " + look, anisoLevel = 4, wrapMode = TextureWrapMode.Clamp }; t.LoadImage(a.bytes, true); f.mainTexture = t; if (f.HasProperty("_BaseMap")) f.SetTexture("_BaseMap", t); Resources.UnloadAsset(a); }
        if (f.HasProperty("_Smoothness")) f.SetFloat("_Smoothness", 0.45f); return faces[look] = f;
    }
    // its face is toward +z, its grip at the middle
    public static GameObject Make(string item, Transform under)
    {
        string look = Items.TryGetValue(item ?? "", out var i) ? i.look : "knight"; var g = new GameObject("Arms of Luminar"); g.transform.SetParent(under, false); var face = MeshOf(look + ":face"); if (face == null) return g; LuminarHuntArt.Put("Its face", g.transform, face, Face(look, face)); LuminarHuntArt.Put("Its rim", g.transform, MeshOf(look)); return g;
    }
    public static Mesh Ring => MeshOf("ring");   // what he hangs an axe or a mace through, at his belt
}
