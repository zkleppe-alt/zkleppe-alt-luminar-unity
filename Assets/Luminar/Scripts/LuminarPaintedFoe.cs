using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

// The artist's own demons (Dec 31 2026, character batches 3 and 4), made by Tools/art/foes: the game's bodies bent to his outlines and his pictures laid on them, on the same joints,
// so every pose and blow is as it was. Read from Resources/Demons; where a file is missing the body before it is still worn.
public static class LuminarPaintedFoe
{
    public sealed class Bit { public string name; public Vector3 at; public Mesh mesh; public byte[] joint, weight; }
    public sealed class Solid { public float low, high; public List<Bit> parts = new List<Bit>(); public List<(Vector3 p, float r, int c)> eyes = new List<(Vector3, float, int)>(); public Bit wing; public Material skin, wingSkin; }
    public sealed class Beast { public Vector3[] at, glows, drips; public Bit body, wing; public Texture2D skin, wingSkin; }
    static Dictionary<string, Beast> beasts; static readonly Dictionary<string, Solid> solids = new Dictionary<string, Solid>(); static readonly int Emission = Shader.PropertyToID("_EmissionColor");

    static Vector3 P(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
    static string Name(BinaryReader r) => Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte()));
    static Bit Read(BinaryReader r, string name, bool jointed)
    {
        int n = r.ReadInt32(), tris = r.ReadInt32(); var v = new Vector3[n]; var nn = new Vector3[n]; var uv = new Vector2[n]; var t = new int[tris]; for (int i = 0; i < n; i++) v[i] = P(r); for (int i = 0; i < n; i++) nn[i] = new Vector3(r.ReadSByte(), r.ReadSByte(), r.ReadSByte()).normalized;
        for (int i = 0; i < n; i++) uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle()); for (int i = 0; i < tris; i++) t[i] = r.ReadUInt16(); var b = new Bit { name = name }; if (jointed) { b.joint = r.ReadBytes(n * 4); b.weight = r.ReadBytes(n * 4); }
        b.mesh = new Mesh { name = "Painted " + name, vertices = v, normals = nn, uv = uv, triangles = t }; b.mesh.RecalculateBounds(); return b;
    }
    public static Material Skin(Texture2D t, Color tint) { var m = new Material(LuminarHuntArt.Painted) { name = "Painted foe", color = tint, mainTexture = t }; if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", t); if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint); m.EnableKeyword("_EMISSION"); if (m.HasProperty(Emission)) m.SetColor(Emission, Color.black); return m; }

    public static Beast Of(string id)
    {
        if (beasts == null)
        {
            beasts = new Dictionary<string, Beast>(); var a = Resources.Load<TextAsset>("Demons/painted"); if (a == null) return null;
            using (var r = new BinaryReader(new MemoryStream(a.bytes)))
            {
                r.ReadBytes(4); int many = r.ReadInt32();
                for (int q = 0; q < many; q++)
                {
                    string n = Name(r); var b = new Beast { at = new Vector3[r.ReadByte()] }; for (int i = 0; i < b.at.Length; i++) b.at[i] = P(r); b.body = Read(r, n, true); b.glows = new Vector3[r.ReadByte()]; for (int i = 0; i < b.glows.Length; i++) b.glows[i] = P(r); b.drips = new Vector3[r.ReadByte()]; for (int i = 0; i < b.drips.Length; i++) b.drips[i] = P(r);
                    if (r.ReadByte() == 1) { Vector3 at = P(r); b.wing = Read(r, n + " wing", false); b.wing.at = at; b.wingSkin = Resources.Load<Texture2D>("Demons/painted_" + n + "_wing"); } b.skin = Resources.Load<Texture2D>("Demons/painted_" + n); if (b.skin != null) beasts[n] = b;
                }
            }
        }
        return beasts.TryGetValue(id, out var had) ? had : null;
    }

    public static Solid Whole(string id)
    {
        if (solids.TryGetValue(id, out var had) && (had == null || had.skin != null)) return had; var a = Resources.Load<TextAsset>("Demons/" + id + "_painted"); var tex = Resources.Load<Texture2D>("Demons/" + id + "_painted"); if (a == null || tex == null) return solids[id] = null; var o = new Solid();
        using (var r = new BinaryReader(new MemoryStream(a.bytes)))
        {
            r.ReadBytes(4); o.low = r.ReadSingle(); o.high = r.ReadSingle(); int many = r.ReadInt32(); for (int q = 0; q < many; q++) { string n = Name(r); Vector3 at = P(r); var b = Read(r, id + " " + n, false); b.name = n; b.at = at; o.parts.Add(b); }
            int e = r.ReadByte(); for (int i = 0; i < e; i++) { Vector3 p = P(r); o.eyes.Add((p, r.ReadSingle(), r.ReadInt32())); } if (r.ReadByte() == 1) { Vector3 at = P(r); o.wing = Read(r, id + " wing", false); o.wing.at = at; }
        }
        o.skin = Skin(tex, Color.white); if (o.wing != null) o.wingSkin = Skin(Resources.Load<Texture2D>("Demons/" + id + "_wing"), Color.white); return solids[id] = o;
    }
}
