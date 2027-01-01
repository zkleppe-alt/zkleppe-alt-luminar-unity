using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// The sanctums as the artist drew them (Jan 2027; his floor plans and pieces, cut up by Tools/art/valley/sanct.py into Art/Valley/s_<town>...). One builder for all of them: a Hall9 says how wide, deep and high the room is
// and where in the picture of its far wall the steps and the altar are, and RaiseHall puts it up: his walls, floor and doors, the far wall behind the altar with its steps and altar brought out of the picture into the room
// so they can be stood on. The captive was painted into that wall; he's been painted out of it, and hangs there as a body (Captive), to come down when the guardian falls.
// All in metres. 'cx' is the middle of the room, z0 its near wall, z1 the altar wall. The blocks he bumps into are CRoom's and CB's, unseen; everything seen is laid over them. Each town's furniture is in Sanctuary.Towns.cs.
public static partial class LuminarSceneBuilder
{
    sealed class Hall9
    {
        public string t, name; public float W, D, H, cx, z0; public float side = 12f;   // the side door's middle, from the altar wall
        public float foot, sx0, sx1, tx0, tx1, ax0, ax1, ay0, ay1; public float[] steps;   // on his picture of the far wall (1672 by 941): the floor's line; the steps' ends at the bottom and the top; the front of the altar; the line of each step, floor first
        public float leafL, leafR, leafT;   // where the leaves are in the picture of the front door
        public float flag = 5f; public int bays = 2; public string beam = "beam", top9; public Color lamp = new Color(1f, 0.74f, 0.44f), dark = new Color(0.2f, 0.19f, 0.21f), mist = new Color(0.05f, 0.04f, 0.05f); public float bright = 3.2f, far = 60f, doorW = 2.7f, pw = 6f, ph = 5.8f, pl = 7.5f;
        public float x0 => cx - W / 2; public float x1 => cx + W / 2; public float z1 => z0 + D; public float X(float px) => cx + (px / 1672f - 0.5f) * W; public float Y(float py) => (foot - py) / foot * H;
        public float Deck => Y(steps[steps.Length - 1]); public float Front => z1 - Plat - (steps.Length - 2) * Tread; public const float Plat = 3.7f, Tread = 0.36f, Altar = 1.7f;
        public string Tex(string part) => "s_" + t + part; public string Of(string piece) => t + "-" + piece; public Vector3 Stand => new Vector3(cx, Deck, z1 - 2.75f);
    }
    static Hall9 At9(this Hall9 h, float cx, float z0) { h.cx = cx; h.z0 = z0; return h; }

    static Hall9 HallOf(string town)
    {
        switch (town)
        {
            case "hearthvale": return new Hall9 { t = town, name = "Hearthvale's Sanctum", W = 21, D = 24, H = 12, side = 12f, foot = 918, steps = new[] { 918f, 900, 882, 862, 842, 820 }, sx0 = 502, sx1 = 1168, tx0 = 502, tx1 = 1168, ax0 = 665, ax1 = 1005, ay0 = 702, ay1 = 815, leafL = 0.182f, leafR = 0.824f, leafT = 0.879f, top9 = "oak", dark = new Color(0.27f, 0.235f, 0.27f), mist = new Color(0.05f, 0.035f, 0.06f), bright = 2.6f };
            case "ironhold": return new Hall9 { t = town, name = "Ironhold's Sanctum", W = 24, D = 24, H = 12, side = 12f, foot = 868, steps = new[] { 868f, 853, 838, 815 }, sx0 = 451, sx1 = 1221, tx0 = 538, tx1 = 1135, ax0 = 693, ax1 = 978, ay0 = 738, ay1 = 812, leafL = 0.223f, leafR = 0.777f, leafT = 0.831f, top9 = "oak", dark = new Color(0.50f, 0.45f, 0.45f), mist = new Color(0.06f, 0.045f, 0.04f), lamp = new Color(1f, 0.62f, 0.32f), bright = 3.6f };
            case "saltmere": return new Hall9 { t = town, name = "Saltmere's Sanctum", W = 24, D = 24, H = 12, side = 16f, foot = 900, steps = new[] { 900f, 884, 866, 843, 824 }, sx0 = 532, sx1 = 1135, tx0 = 600, tx1 = 1070, ax0 = 690, ax1 = 980, ay0 = 705, ay1 = 822, leafL = 0.265f, leafR = 0.742f, leafT = 0.85f, beam = null, bays = 2, dark = new Color(0.34f, 0.43f, 0.45f), mist = new Color(0.05f, 0.11f, 0.12f), lamp = new Color(0.55f, 1f, 0.92f), bright = 2.6f };
            case "thornwood": return new Hall9 { t = town, name = "Thornwood's Sanctum", W = 27, D = 27, H = 13, side = 17f, foot = 882, steps = new[] { 882f, 867, 850, 830 }, sx0 = 658, sx1 = 1008, tx0 = 673, tx1 = 988, ax0 = 710, ax1 = 963, ay0 = 742, ay1 = 828, leafL = 0.2f, leafR = 0.806f, leafT = 0.9f, top9 = "oak", dark = new Color(0.50f, 0.50f, 0.41f), mist = new Color(0.07f, 0.08f, 0.045f), lamp = new Color(1f, 0.80f, 0.48f), bright = 2.8f };
            case "dusthaven": return new Hall9 { t = town, name = "Dusthaven's Sanctum", W = 24, D = 27, H = 14, side = 7f, foot = 880, steps = new[] { 880f, 862, 845, 820 }, sx0 = 478, sx1 = 1195, tx0 = 600, tx1 = 1080, ax0 = 692, ax1 = 980, ay0 = 727, ay1 = 818, leafL = 0.245f, leafR = 0.755f, leafT = 0.869f, dark = new Color(0.46f, 0.39f, 0.31f), mist = new Color(0.14f, 0.095f, 0.055f), lamp = new Color(1f, 0.80f, 0.50f), bright = 2.8f };
            case "crystalpeak": return new Hall9 { t = town, name = "The Mountain Cathedral's Sanctum", W = 24, D = 27, H = 15, side = 7f, foot = 935, steps = new[] { 935f, 918, 900, 885, 868, 850, 830 }, sx0 = 435, sx1 = 1272, tx0 = 555, tx1 = 1150, ax0 = 700, ax1 = 968, ay0 = 735, ay1 = 820, leafL = 0.258f, leafR = 0.748f, leafT = 0.786f, beam = null, dark = new Color(0.40f, 0.44f, 0.54f), mist = new Color(0.09f, 0.11f, 0.17f), lamp = new Color(0.78f, 0.88f, 1f), bright = 2.4f };
            case "ashfield": return new Hall9 { t = town, name = "Ashfield's Sanctum", W = 24, D = 27, H = 15, side = 13.5f, foot = 885, steps = new[] { 885f, 865, 842, 822, 808 }, sx0 = 599, sx1 = 1071, tx0 = 599, tx1 = 1071, ax0 = 654, ax1 = 1017, ay0 = 710, ay1 = 805, leafL = 0.216f, leafR = 0.79f, leafT = 0.846f, dark = new Color(0.40f, 0.27f, 0.22f), mist = new Color(0.17f, 0.055f, 0.03f), lamp = new Color(1f, 0.52f, 0.24f), bright = 3.4f };
            case "stormgate": return new Hall9 { t = town, name = "Stormgate's Sanctum", W = 27, D = 30, H = 17, side = 19f, flag = 6f, foot = 905, steps = new[] { 905f, 888, 872, 853, 835, 815 }, sx0 = 539, sx1 = 1131, tx0 = 607, tx1 = 1079, ax0 = 719, ax1 = 963, ay0 = 730, ay1 = 808, leafL = 0.234f, leafR = 0.766f, leafT = 0.864f, beam = null, dark = new Color(0.50f, 0.50f, 0.54f), mist = new Color(0.13f, 0.14f, 0.19f), lamp = new Color(1f, 0.90f, 0.66f), bright = 2.6f, far = 70f };
            case "shadowmere": return new Hall9 { t = town, name = "Shadowmere's Sanctum", W = 27, D = 27, H = 15, side = 13.5f, foot = 905, steps = new[] { 905f, 880, 858, 838, 817, 795 }, sx0 = 507, sx1 = 1183, tx0 = 575, tx1 = 1097, ax0 = 639, ax1 = 1035, ay0 = 682, ay1 = 792, leafL = 0.223f, leafR = 0.777f, leafT = 0.643f, beam = null, dark = new Color(0.62f, 0.60f, 0.80f), mist = new Color(0.05f, 0.045f, 0.10f), lamp = new Color(0.78f, 0.70f, 1f), bright = 5f };
            case "hellgate": return new Hall9 { t = town, name = "Hellgate's Sanctum", W = 30, D = 30, H = 18, side = 15f, foot = 898, steps = new[] { 898f, 866, 845, 822, 805, 787 }, sx0 = 499, sx1 = 1171, tx0 = 499, tx1 = 1171, ax0 = 727, ax1 = 927, ay0 = 692, ay1 = 785, leafL = 0.298f, leafR = 0.702f, leafT = 0.779f, beam = null, dark = new Color(0.50f, 0.40f, 0.52f), mist = new Color(0.10f, 0.035f, 0.11f), lamp = new Color(1f, 0.60f, 0.95f), bright = 3.2f, far = 70f };
            default: return new Hall9 { t = "abaddon", name = "The Throne Hall", doorW = 4f, pw = 8f, ph = 10f, pl = 1.5f, W = 31.5f, D = 40.5f, H = 20, side = 20f, bays = 3, foot = 920, steps = new[] { 920f, 903, 886, 869, 852, 835, 818, 801, 785, 768, 752, 736 }, sx0 = 467, sx1 = 1207, tx0 = 567, tx1 = 1115, ax0 = 0, ax1 = 0, leafL = 0.229f, leafR = 0.771f, leafT = 0.771f, beam = null, dark = new Color(0.60f, 0.47f, 0.46f), mist = new Color(0.09f, 0.03f, 0.03f), lamp = new Color(1f, 0.52f, 0.26f), bright = 3.8f, far = 80f };
        }
    }

    // a picture laid on a wall: 'o' its lower left corner as it's looked at, r to the right, u up, the picture's part uv, in pieces that lamps can light one by one; and not over the holes (x and y along r and u, from o)
    static void Sheet9(string tex, Vector3 o, Vector3 r, Vector3 u, Vector3 n, float w, float h, Rect uv, List<Rect> holes = null, float bit = 1.5f)
    {
        List<float> Cuts(float len, bool across) { int k = Mathf.Max(1, Mathf.CeilToInt(len / bit)); var c = new List<float>(); for (int i = 0; i <= k; i++) c.Add(len * i / k); if (holes != null) foreach (var q in holes) foreach (float v in across ? new[] { q.x, q.xMax } : new[] { q.y, q.yMax }) if (v > 0.001f && v < len - 0.001f) c.Add(v); c.Sort(); return c; }
        var X = Cuts(w, true); var Y = Cuts(h, false); Vector2 T(float x, float y) => new Vector2(uv.x + uv.width * x / w, uv.y + uv.height * y / h); Vector3 P(float x, float y) => o + r * x + u * y;
        for (int i = 0; i + 1 < X.Count; i++) for (int j = 0; j + 1 < Y.Count; j++)
            {
                float a = X[i], b = X[i + 1], c = Y[j], e = Y[j + 1]; if (b - a < 0.002f || e - c < 0.002f) continue; Vector2 m = new Vector2((a + b) / 2, (c + e) / 2); if (holes != null && holes.Exists(q => q.Contains(m))) continue;
                cPaint.At(P(m.x, m.y) + n * 0.1f).Quad(tex, P(a, c), P(a, e), P(b, e), P(b, c), T(a, c), T(a, e), T(b, e), T(b, c), n);
            }
    }
    static void Flat9(string tex, float x0, float z0, float x1, float z1, float y, float tile, bool up = true) => Sheet9(tex, up ? new Vector3(x0, y, z0) : new Vector3(x1, y, z0), up ? Vector3.right : Vector3.left, Vector3.forward, up ? Vector3.up : Vector3.down, x1 - x0, z1 - z0, new Rect(x0 / tile, z0 / tile, (x1 - x0) / tile, (z1 - z0) / tile));
    static void Plain9(string tex, Vector3 o, Vector3 r, Vector3 n, float w, float h, float tile = 4f) => Sheet9(tex, o, r, Vector3.up, n, w, h, new Rect(Vector3.Dot(o, r) / tile, o.y / tile, w / tile, h / tile));

    // the room itself. Returns the gate (the front door's leaves and the block behind them), for the guardian's door to open
    static GameObject RaiseHall(Hall9 h, bool floor = true)
    {
        string wall = h.Tex("wall"), plain = h.Tex("plain"), flags = h.t == "saltmere" ? plain : h.Tex("floor"); float rise = h.H * 0.14f, h1 = h.H - rise, x0 = h.x0, x1 = h.x1, z0 = h.z0, z1 = h.z1;
        cPaint = new Patches(); cSolid = new List<Bounds>(); cShells.Clear(); int first = cata.childCount; var arch = Its(h.Of("arch")); float dw = h.doorW, aw = dw / (h.leafR - h.leafL), ah = Mathf.Min(aw / arch.aspect, 5.5f * dw / 2.7f), lh = h.leafT * ah, gapH = lh * 0.82f;

        // what he bumps into
        CRoom(h.name, x0, z0, x1, z1, 0f, h.H, floor: floor, gaps: new[] { new Gap('S', h.cx, dw, gapH) }); CRoom("The Porch", h.cx - h.pw / 2, z0 - 0.5f - h.pl, h.cx + h.pw / 2, z0 - 0.5f, 0f, h.ph, skip: h.pl < 2f ? "NS" : "N");
        CB("Doorsill", h.cx - h.pw / 2, -0.4f, z0 - 0.5f, h.cx + h.pw / 2, 0f, z0, cFloor, false);   // (the thickness of the wall, to step across)
        int n = h.steps.Length - 1; for (int k = 0; k < n; k++) { float f = n == 1 ? 1 : k / (float)(n - 1); CB("Altar Step", h.X(Mathf.Lerp(h.sx0, h.tx0, f)), k == 0 ? 0f : h.Y(h.steps[k]), h.Front + k * Hall9.Tread, h.X(Mathf.Lerp(h.sx1, h.tx1, f)), h.Y(h.steps[k + 1]), z1, cDark, false); float ya = k == 0 ? 0f : h.Y(h.steps[k]); CB("Altar Step (half)", h.X(Mathf.Lerp(h.sx0, h.tx0, f)), 0f, h.Front + (k - 0.45f) * Hall9.Tread, h.X(Mathf.Lerp(h.sx1, h.tx1, f)), (ya + h.Y(h.steps[k + 1])) / 2, z1, cDark, false); }   // (unseen, so none of them is too high to walk up)
        bool altar = h.ax1 > h.ax0; if (altar) CB("Altar", h.X(h.ax0), h.Deck, z1 - Hall9.Altar, h.X(h.ax1), h.Y(h.ay0), z1, cStone);
        for (int i = first; i < cata.childCount; i++) { var r = cata.GetChild(i).GetComponent<Renderer>(); if (r != null) r.enabled = false; }

        // what he sees: the floor, the two long walls and the near one, the picture at the far end
        if (floor) Flat9(flags, x0, z0, x1, z1, 0.012f, h.flag); float reps = Mathf.Max(1, Mathf.Round(h.D / h1)), near = Mathf.Max(1, Mathf.Round(h.W / h1)); List<Rect> Hole(float m) => new List<Rect> { new Rect(m - dw / 2, 0, dw, lh * 0.74f), new Rect(m - dw * 0.38f, 0, dw * 0.76f, lh * 0.86f), new Rect(m - dw * 0.22f, 0, dw * 0.44f, lh * 0.95f) }; var door = Hole(h.W / 2);
        Sheet9(wall, new Vector3(x0, 0, z0), Vector3.forward, Vector3.up, Vector3.right, h.D, h1, new Rect(0, 0, reps, 1)); Sheet9(wall, new Vector3(x1, 0, z1), Vector3.back, Vector3.up, Vector3.left, h.D, h1, new Rect(0, 0, reps, 1));
        Sheet9(wall, new Vector3(x1, 0, z0), Vector3.left, Vector3.up, Vector3.forward, h.W, h1, new Rect(0, 0, near, 1), door); Plain9(plain, new Vector3(x1, h1, z0), Vector3.left, Vector3.forward, h.W, rise);
        Sheet9(h.Tex("far") + "+", new Vector3(x0, 0, z1), Vector3.right, Vector3.up, Vector3.back, h.W, h.H, new Rect(0, 1f - h.foot / 941f, 1, h.foot / 941f));
        // the vault: a low curve from wall to wall, a rib over every pillar
        {
            const int N = 10; Vector3 V(int i, float z, float drop = 0f) { float a = Mathf.PI * i / N; return new Vector3(h.cx - Mathf.Cos(a) * (h.W / 2), h1 + Mathf.Sin(a) * rise - 0.02f - drop, z); } int M = Mathf.CeilToInt(h.D / 1.8f); float run = 0f;
            for (int i = 0; i < N; i++)
            {
                float len = (V(i + 1, 0) - V(i, 0)).magnitude; for (int j = 0; j < M; j++) { float a = z0 + h.D * j / M, b = z0 + h.D * (j + 1) / M; Vector3 p = V(i, a), q = V(i + 1, a); Vector3 nn = Vector3.Cross(Vector3.forward, q - p).normalized; if (nn.y > 0) nn = -nn; cPaint.At((p + q) / 2 + nn * 0.2f).Quad(plain, p, q, V(i + 1, b), V(i, b), new Vector2(a / 4f, run / 4f), new Vector2(a / 4f, (run + len) / 4f), new Vector2(b / 4f, (run + len) / 4f), new Vector2(b / 4f, run / 4f), nn); } run += len;
                int ribs = Mathf.RoundToInt(reps) * h.bays; for (int j = 0; j <= ribs; j++) { float z = Mathf.Clamp(z0 + h.D * j / ribs, z0 + 0.22f, z1 - 0.22f); Vector3 p = V(i, z, 0.14f), q = V(i + 1, z, 0.14f); var br = cPaint.At((p + q) / 2); if (h.beam != null) br.Beam(h.beam, p, q, 0.34f, 0.36f, Vector3.forward); else br.Tiled(plain, (p + q) / 2, new Vector3((q - p).magnitude + 0.04f, 0.34f, 0.36f), Quaternion.FromToRotation(Vector3.right, q - p), 4f, 4f, true); }
            }
        }
        // the steps and the altar, out of the picture
        for (int k = 0; k < n; k++)
        {
            float f = n == 1 ? 1 : k / (float)(n - 1), a = Mathf.Lerp(h.sx0, h.tx0, f), b = Mathf.Lerp(h.sx1, h.tx1, f), y0 = h.Y(h.steps[k]), y1 = h.Y(h.steps[k + 1]), z = h.Front + k * Hall9.Tread, back = k == n - 1 ? z1 : z + Hall9.Tread + 0.01f; Vector3 o = new Vector3(h.X(a), y0, z - 0.004f);
            Sheet9(h.Tex("far"), o, Vector3.right, Vector3.up, Vector3.back, h.X(b) - h.X(a), y1 - y0, new Rect(a / 1672f, 1 - h.steps[k] / 941f, (b - a) / 1672f, (h.steps[k] - h.steps[k + 1]) / 941f)); Flat9(flags, h.X(a), z, h.X(b), back, y1 + 0.004f, h.flag);
            float inn = k == n - 1 ? 0 : 1; if (inn > 0) { float a2 = Mathf.Lerp(h.sx0, h.tx0, (k + 1) / (float)(n - 1)), b2 = Mathf.Lerp(h.sx1, h.tx1, (k + 1) / (float)(n - 1)); if (a2 - a > 0.5f) { Flat9(flags, h.X(a), back, h.X(a2), z1, y1 + 0.004f, h.flag); Flat9(flags, h.X(b2), back, h.X(b), z1, y1 + 0.004f, h.flag); } }
            Plain9(plain, new Vector3(h.X(a), y0, z1), Vector3.back, Vector3.left, z1 - z, y1 - y0); Plain9(plain, new Vector3(h.X(b), y0, z), Vector3.forward, Vector3.right, z1 - z, y1 - y0);
        }
        if (altar)
        {
            float a = h.X(h.ax0), b = h.X(h.ax1), y0 = h.Deck, y1 = h.Y(h.ay0), z = z1 - Hall9.Altar; string side = h.top9 ?? plain;
            Sheet9(h.Tex("far"), new Vector3(a, y0, z), Vector3.right, Vector3.up, Vector3.back, b - a, y1 - y0, new Rect(h.ax0 / 1672f, 1 - h.ay1 / 941f, (h.ax1 - h.ax0) / 1672f, (h.ay1 - h.ay0) / 941f));
            Flat9(side, a, z, b, z1, y1 + 0.002f, 2.6f); Plain9(side, new Vector3(a, y0, z1), Vector3.back, Vector3.left, Hall9.Altar, y1 - y0, 2.6f); Plain9(side, new Vector3(b, y0, z), Vector3.forward, Vector3.right, Hall9.Altar, y1 - y0, 2.6f);
        }

        // the porch before the door
        {
            float px0 = h.cx - h.pw / 2, px1 = h.cx + h.pw / 2, pz1 = z0 - 0.5f, pz0 = pz1 - h.pl, ph = h.ph; Flat9(flags, px0, pz0, px1, z0, 0.012f, h.flag); Flat9(plain, px0, pz0, px1, pz1, ph - 0.01f, 4f, false);
            Plain9(plain, new Vector3(px0, 0, pz0), Vector3.forward, Vector3.right, h.pl, ph); Plain9(plain, new Vector3(px1, 0, pz1), Vector3.back, Vector3.left, h.pl, ph); if (h.pl > 2f) Plain9(plain, new Vector3(px1, 0, pz0), Vector3.left, Vector3.forward, h.pw, ph);
            Sheet9(plain, new Vector3(px0, 0, pz1), Vector3.right, Vector3.up, Vector3.back, h.pw, ph, new Rect(px0 / 4f, 0, h.pw / 4f, ph / 4f), Hole(h.pw / 2)); foreach (int s in new[] { -1, 1 }) Plain9(plain, new Vector3(h.cx + s * dw / 2, 0, s < 0 ? pz1 : z0), s < 0 ? Vector3.forward : Vector3.back, Vector3.right * -s, 0.5f, lh * 0.74f);
            if (h.pl > 2f) Lamp9(new Vector3(h.cx, 3.6f, z0 - 4.5f), h.bright * 1.1f, 9f, h.lamp);
        }
        // the front door: his arch either side of the wall, and the leaves in it
        Cut(cPaint.At(new Vector3(h.cx, 2.6f, z0 + 0.1f)), h.Of("arch"), new Vector3(h.cx - (0.5f - (h.leafL + h.leafR) / 2f) * -aw, 0, z0 - 0.25f), Quaternion.identity, aw, ah, 0.74f);
        var gate = new GameObject("The Sanctum Door"); gate.transform.SetParent(cata, false); gate.transform.position = new Vector3(h.cx, 0, z0 - 0.25f); var stop = Solid("Door (shut)", gate.transform, new Vector3(h.cx, lh / 2, z0 - 0.25f), new Vector3(dw, lh, 0.34f), Quaternion.identity, cStone, cWall); stop.GetComponent<Renderer>().enabled = false;
        { var br = new Brush(); Cut(br, h.Of("leaf"), Vector3.zero, Quaternion.identity, dw, lh, 0.2f); var leaf = new GameObject("Painted"); leaf.transform.SetParent(gate.transform, false); br.Hang(leaf.transform, 0, false); }
        // the side door, shut in its wall: the way out, once he's blessed (WayOut)
        { var t = Its(h.Of("side-door")); float sh = 4.7f, sw = sh * t.aspect; Vector3 at = new Vector3(x0 + 0.1f, 0, z1 - h.side); Cut(cPaint.At(at + new Vector3(0.2f, 2f, 0)), h.Of("side-door"), at, Quaternion.Euler(0, 90, 0), sw, sh, 0.2f, back: false); }

        // the light of it
        foreach (float s in new[] { -1f, 1f }) for (int k = 0; k < 3; k++) Lamp9(new Vector3(h.cx + s * (h.W / 2 - 3.4f), 5f, z0 + h.D * (0.17f + k * 0.29f)), h.bright * 1.9f, 14f, h.lamp);
        Lamp9(new Vector3(h.cx, h.Deck + 4f, z1 - 4.2f), h.bright * 1.2f, 12f, Color.Lerp(h.lamp, Color.white, 0.35f)); Lamp9(new Vector3(h.cx, h.H * 0.66f, z0 + h.D * 0.45f), h.bright * 0.8f, h.W * 0.9f, Color.Lerp(h.lamp, Color.white, 0.5f));
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = h.dark; RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 20f; RenderSettings.fogEndDistance = h.far * 1.3f; RenderSettings.fogColor = h.mist;
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) l.gameObject.SetActive(false); var cam = Camera.main; if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = h.mist; }
        if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset urp && urp.maxAdditionalLightsCount < 8) { urp.maxAdditionalLightsCount = 8; EditorUtility.SetDirty(urp); }
        return gate;
    }
    static void HallDone() { cPaint.Hang(cata); cPaint = null; }

    // ---------- putting his pieces about ----------
    static Quaternion Looks(int side) => Quaternion.Euler(0, side < 0 ? 90f : -90f, 0);   // from the left wall (-1) or the right (1), into the room
    static void Rim9(string tex, System.Action what) { cutRim = tex; what(); cutRim = null; }   // the thickness of a thing shown in stone or oak, not in its own edge drawn out
    // one of his pieces standing on the floor, so high, given some thickness; 'block' makes it solid
    static void Piece9(Hall9 h, string piece, Vector3 foot, Quaternion q, float high, float deep, bool block = false, bool back = true, float wide = 1f)
    {
        var t = Its(h.Of(piece)); float w = high * t.aspect * wide; string rim = deep < 0.2f ? null : piece == "scroll-shelf" || piece == "weapon-rack" || piece == "charred-pew" ? "oak" : piece == "anvil" ? "cryptiron" : piece == "clay-urns" ? null : h.Tex("plain"); Rim9(rim, () => Cut(cPaint.At(foot + Vector3.up * high * 0.5f + q * Vector3.forward * 0.1f), h.Of(piece), foot, q, w, high, deep, back: back));
        if (block) { var b = Solid(piece, cata, foot + Vector3.up * high * 0.5f, new Vector3(w * 0.86f, high, Mathf.Max(0.3f, deep)), q, cStone, cWall); b.GetComponent<Renderer>().enabled = false; }
    }
    static void Post9(Hall9 h, string piece, Vector3 foot, Quaternion q, float r, float high, float from = 0.06f, float to = 0.94f)
    {
        var t = Its(h.Of(piece)); const int N = 10, M = 6; var p = new Vector3[(N + 1) * (M + 1)]; var n = new Vector3[p.Length]; var uv = new Vector2[p.Length]; for (int j = 0; j <= M; j++) for (int i = 0; i <= N; i++) { float a = Mathf.PI * i / N; Vector3 o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a) * 0.9f); int k = j * (N + 1) + i; p[k] = foot + q * (o * r + Vector3.up * (high * j / M)); n[k] = q * o.normalized; uv[k] = t.At(Mathf.Lerp(from, to, i / (float)N), 0.01f + 0.98f * j / M); }
        cPaint.At(foot + Vector3.up * high * 0.5f + q * Vector3.forward * r).Round(t.sheet, p, n, uv, N + 1);
    }
    static void Cross9(Hall9 h, string piece, Vector3 foot, float yaw, float high, bool block = false, string other = null)
    {
        var br = cPaint.At(foot + Vector3.up * high * 0.5f); for (int i = 0; i < 2; i++) { string p = i == 1 && other != null ? other : piece; Cut(br, h.Of(p), foot, Quaternion.Euler(0, yaw + i * 90, 0), high * Its(h.Of(p)).aspect, high, 0f); }
        if (block) { var b = Solid(piece, cata, foot + Vector3.up * high * 0.35f, new Vector3(0.7f, high * 0.7f, 0.7f), Quaternion.identity, cStone, cWall); b.GetComponent<Renderer>().enabled = false; }
    }
    // hung on a side wall, its top at 'top'
    static void Hung9(Hall9 h, string piece, int side, float z, float top, float high, float off = 0.09f, float deep = 0.05f) => Piece9(h, piece, new Vector3(side < 0 ? h.x0 + off : h.x1 - off, top - high, z), Looks(side), high, deep, false, false);
    static GameObject Apart(string name, Transform on, Vector3 at, System.Action<Brush> paint) { var g = new GameObject(name); g.transform.SetParent(on, false); g.transform.position = at; var b = new Brush(); paint(b); b.Hang(g.transform, 0, false); return g; }   // something that moves, or comes and goes

    // ---------- the captive ----------
    // the Lumin, hung by his wrists before the far wall over the altar, and the one who stands there when he's free (LuminarGeneralFall)
    static (GameObject chained, GameObject freed) Captive(Hall9 h, string name, string held, Material chain, Material straps)
    {
        float y = h.Deck + 2.5f, z = h.z1 - 0.62f; var chained = new GameObject($"{name} ({held})"); chained.transform.SetParent(cata, false); GameObject body = Npc(name, new Vector3(h.cx, y, z), null, 1f, "soldier"); body.transform.SetParent(chained.transform, true); body.transform.rotation = Quaternion.Euler(0, 180f, 0);
        var fall = chained.AddComponent<LuminarGeneralFall>(); fall.floorY = h.Deck + 0.006f; fall.iron = chain; fall.vellum = straps; fall.anchors = new Transform[2];
        for (int e = 0; e < 2; e++)
        {
            var ring = new GameObject("Ring in the wall"); ring.transform.SetParent(cata, false); ring.transform.position = new Vector3(h.cx + (e == 0 ? -1.42f : 1.42f), y + 3.2f, h.z1 - 0.42f); fall.anchors[e] = ring.transform;
            var plate = Solid("Plate", ring.transform, ring.transform.position + Vector3.forward * 0.2f, new Vector3(0.3f, 0.3f, 0.42f), Quaternion.identity, cIron); Object.DestroyImmediate(plate.GetComponent<Collider>());
        }
        var freed = new GameObject($"{name} (freed)"); freed.transform.SetParent(cata, false); GameObject up = Npc(name, h.Stand, null, 1f, "soldier"); up.transform.SetParent(freed.transform, true); up.transform.rotation = Quaternion.Euler(0, 180f, 0); return (chained, freed);
    }
    static Light Lamp9(Vector3 at, float strength, float range, Color c) { var li = new GameObject("Hall Light").AddComponent<Light>(); li.transform.SetParent(cata, false); li.transform.position = at; li.type = LightType.Point; li.range = range; li.intensity = strength; li.color = c; li.shadows = LightShadows.None; return li; }
    static Vector3 ChestBy(Hall9 h) => new Vector3(h.X(h.sx0) - 1.3f, 0f, h.z1 - 2.2f);
    static LuminarUsePoint Use9(string name, Vector3 at, LuminarUsePoint.ActionKind kind, string label, float reach, LuminarChapelEncounter encounter, Transform on = null)
    { var g = new GameObject(name); g.transform.SetParent(on ?? cata, false); g.transform.position = at; var p = g.AddComponent<LuminarUsePoint>(); p.action = kind; p.label = label; p.reach = reach; p.chapel = encounter; return p; }
}
