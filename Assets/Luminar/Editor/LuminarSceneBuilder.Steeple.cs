using UnityEngine;

// Hearthvale's two great buildings, painted: the chapel (pale stone, stained glass, a bell tower and spire) and the Hearth & Home Inn. The artist painted each
// part straight on (batch 4); here they're given their depth and set where the plans put them. Called from PaintBuilding (Paint.cs), piece by piece and
// then once for what the plain blocks never had.
public static partial class LuminarSceneBuilder
{
    // half the width of each arched picture (as a part of its whole width) at heights from its top down to its foot
    static readonly float[] archY = { 1f, 0.97f, 0.93f, 0.88f, 0.82f, 0.76f, 0.70f, 0.64f, 0.58f, 0f };
    static readonly float[] cwindowX = { 0.012f, 0.088f, 0.2f, 0.301f, 0.382f, 0.429f, 0.453f, 0.498f, 0.459f, 0.47f }, glassX = { 0.016f, 0.1f, 0.21f, 0.31f, 0.395f, 0.455f, 0.49f, 0.499f, 0.499f, 0.499f }, eastX = { 0.013f, 0.08f, 0.161f, 0.242f, 0.316f, 0.373f, 0.413f, 0.44f, 0.452f, 0.46f }, chapelArchX = { 0.007f, 0.054f, 0.119f, 0.214f, 0.298f, 0.355f, 0.402f, 0.429f, 0.453f, 0.468f }, innArchX = { 0.07f, 0.111f, 0.252f, 0.344f, 0.412f, 0.452f, 0.478f, 0.488f, 0.488f, 0.49f };

    // an arched picture standing off a wall by 'deep', its edge carried back to the wall in stone. foot: the middle of its foot, on the wall
    static void Relief(Brush br, string tex, string stone, Vector3 foot, Vector3 face, float w, float h, float[] X, float deep)
    {
        if (iron && IronRelief(br, tex, foot, face, w, h)) return;
        br.Card(tex, foot + Vector3.up * (h / 2) + face * deep, face, w, h); Vector3 r = Vector3.Cross(face, Vector3.up); float L = 0;
        for (int i = 0; i + 1 < X.Length; i++)
        {
            float l = new Vector2((X[i + 1] - X[i]) * w, (archY[i] - archY[i + 1]) * h).magnitude;
            foreach (int s in new[] { -1, 1 }) { Vector3 a = foot + r * (s * X[i] * w * 0.985f) + Vector3.up * (archY[i] * h * 0.995f), b = foot + r * (s * X[i + 1] * w * 0.985f) + Vector3.up * (archY[i + 1] * h * 0.995f), n = (r * (s * (archY[i] - archY[i + 1]) * h) + Vector3.up * ((X[i + 1] - X[i]) * w)).normalized; br.Quad(stone, b, a, a + face * deep, b + face * deep, new Vector2(0, -(L + l) / 2.4f), new Vector2(0, -L / 2.4f), new Vector2(deep / 2.4f, -L / 2.4f), new Vector2(deep / 2.4f, -(L + l) / 2.4f), n); }
            L += l;
        }
    }

    // a square opening filled down to an arch (half-width a, springing at y0, its top at y1, round or pointed), with the arch's own thickness from z0 to z1
    static void ArchFill(Brush br, string tex, float a, float y0, float y1, float top, float z0, float z1, bool pointed)
    {
        const int N = 14; float rise = y1 - y0, R = (a * a + rise * rise) / (2 * a); float Y(float x) => pointed ? y0 + Mathf.Sqrt(Mathf.Max(0, R * R - Mathf.Pow(Mathf.Abs(x) + (R - a), 2))) : y0 + rise * Mathf.Sqrt(Mathf.Max(0, 1 - x * x / (a * a)));
        for (int i = 0; i < N; i++)
        {
            float x0 = -a * Mathf.Cos(Mathf.PI * i / N), x1 = -a * Mathf.Cos(Mathf.PI * (i + 1) / N), h0 = Y(x0), h1 = Y(x1); Vector2 U(float x, float y) => new Vector2(x / 2.4f, y / 2.4f);
            foreach (int s in new[] { -1, 1 }) { float z = s > 0 ? z1 : z0; br.Quad(tex, new Vector3(x0, h0, z), new Vector3(x0, top, z), new Vector3(x1, top, z), new Vector3(x1, h1, z), U(x0, h0), U(x0, top), U(x1, top), U(x1, h1), new Vector3(0, 0, s)); }
            br.Quad(tex, new Vector3(x0, h0, z0), new Vector3(x0, h0, z1), new Vector3(x1, h1, z1), new Vector3(x1, h1, z0), U(z0, x0), U(z1, x0), U(z1, x1), U(z0, x1), new Vector3(-(x0 + x1), -a, 0).normalized);
        }
    }

    // a block standing against a wall, narrowing as it goes up, with a strip out of the middle of a picture on its front
    static void Block(Brush br, string tex, string side, Vector3 foot, Vector3 face, float y0, float y1, float w0, float w1, float d0, float d1, float full, float v0, float v1)
    {
        Vector3 r = Vector3.Cross(face, Vector3.up), u = Vector3.up; Vector3 P(float x, float y, float d) => foot + r * x + u * y + face * d; float a = w0 / full / 2, b = w1 / full / 2;
        br.Quad(tex, P(-w0 / 2, y0, d0), P(-w1 / 2, y1, d1), P(w1 / 2, y1, d1), P(w0 / 2, y0, d0), new Vector2(0.5f - a, v0), new Vector2(0.5f - b, v1), new Vector2(0.5f + b, v1), new Vector2(0.5f + a, v0), (face * (y1 - y0) + u * (d0 - d1)).normalized);
        foreach (int s in new[] { -1, 1 }) br.Quad(side, P(s * w0 / 2, y0, 0), P(s * w1 / 2, y1, 0), P(s * w1 / 2, y1, d1), P(s * w0 / 2, y0, d0), new Vector2(0, y0 / 2.4f), new Vector2(0, y1 / 2.4f), new Vector2(d1 / 2.4f, y1 / 2.4f), new Vector2(d0 / 2.4f, y0 / 2.4f), (r * (s * (y1 - y0)) + u * ((w0 - w1) / 2)).normalized);
        if (w1 > 0.02f) br.Quad(side, P(-w1 / 2, y1, d1), P(-w1 / 2, y1, 0), P(w1 / 2, y1, 0), P(w1 / 2, y1, d1), new Vector2(0, 0), new Vector2(0, d1 / 2.4f), new Vector2(w1 / 2.4f, d1 / 2.4f), new Vector2(w1 / 2.4f, 0), u);
    }

    static void Pyramid(Brush br, string tex, Vector3 c, float a, float h, float tw, float th) { for (int i = 0; i < 4; i++) { Vector3 f = Quaternion.Euler(0, i * 90, 0) * Vector3.forward, r = Vector3.Cross(f, Vector3.up), t = c + Vector3.up * h; float sl = Mathf.Sqrt(h * h + a * a); br.Quad(tex, c + f * a - r * a, t, t, c + f * a + r * a, new Vector2(-a / tw, 0), new Vector2(0, sl / th), new Vector2(0, sl / th), new Vector2(a / tw, 0), (f * h + Vector3.up * a).normalized); } }
    static void GoldCross(Brush br, Vector3 foot, float h, Quaternion q)
    {
        float t = h * 0.10f; var y = new float[7]; var r = new float[7]; for (int i = 0; i < 7; i++) { float a = Mathf.PI * i / 6; y[i] = -Mathf.Cos(a) * h * 0.12f; r[i] = Mathf.Max(0.001f, Mathf.Sin(a) * h * 0.12f); }
        br.Turned("gold", foot + Vector3.up * h * 0.10f, q, y, r, 10, 2f); br.Tiled("gold", foot + Vector3.up * h * 0.6f, new Vector3(t, h * 0.8f, t), q, t * 2f, h, true); br.Tiled("gold", foot + Vector3.up * h * 0.73f, new Vector3(h * 0.5f, t, t), q, h, t * 2f, true);
    }

    // ---------- the chapel ----------

    static bool PaintChapelPiece(Brush br, string nm, string mat, Vector3 c0, Vector3 s, Quaternion q, float W, float D, ref int n)
    {
        Vector3 o = new Vector3(Mathf.Sign(c0.x), 0, 0);
        switch (nm)
        {
            case "Lancet": Relief(br, "cwindow", "cstone", new Vector3(o.x * W / 2, 1.55f, c0.z), o, 1.80f, 4.05f, cwindowX, 0.14f); return true;
            case "Lancet Inside": { string[] g = { "glass1", "glass2", "glass3" }; int k = Mathf.RoundToInt(c0.z / 3.2f) + 2 + (o.x > 0 ? 0 : 1); float w = g[k % 3] == "glass3" ? 1.95f : 1.62f; Relief(br, g[k % 3], "cstone", new Vector3(c0.x, 1.65f, c0.z), -o, w, 3.83f, glassX, 0.10f); } return true;
            case "East Window": Relief(br, "east", "cstone", new Vector3(0, 1.75f, c0.z - 0.02f), Vector3.forward, 3.3f, 5.85f, eastX, 0.10f); Relief(br, "east", "cstone", new Vector3(0, 1.75f, -D / 2), Vector3.back, 3.3f, 5.85f, eastX, 0.14f); return true;
            case "Wall Cross Upright": case "Wall Cross Arm": case "Belfry Opening": case "Door Arch": case "Cross Arm": case "Spire": return true;   // in the glass, or made in PaintChapel
            case "Cross Upright": GoldCross(br, c0 + Vector3.down * 0.55f, 2.3f, Quaternion.identity); return true;
            case "Buttress" when iron:
                {
                    float z = c0.z; foreach (var (y0, y1, w9, d9) in new[] { (0f, 1.3f, 1.35f, 0.95f), (1.3f, 4.3f, 0.95f, 0.70f), (4.3f, 6.3f, 0.75f, 0.46f) }) { br.Tiled("ihgranite", new Vector3(o.x * (W / 2 + d9 / 2), (y0 + y1) / 2, z), new Vector3(d9, y1 - y0, w9), Quaternion.identity, 2.4f, 2.4f); br.Tiled("ihgranite", new Vector3(o.x * (W / 2 + d9 / 2 + 0.03f), y1, z), new Vector3(d9 + 0.10f, 0.16f, w9 + 0.14f), Quaternion.identity, 1.7f, 1.7f, true); }
                }
                return true;
            case "Gravestone" when iron: { string g = new[] { "ih-cross-iron", "ih-headstone", "ih-cross-stone" }[n++ % 3]; float h = g == "ih-headstone" ? 1.55f : 1.75f; Cut(br, g, c0 + Vector3.down * 0.72f, q, h * Its(g).aspect, h, 0.20f); } return true;
            case "Buttress":
                {
                    Vector3 f = new Vector3(o.x * W / 2, 0, c0.z); const float F = 1.42f, H = 6.75f; float[] y = { 0, 0.155f, 0.39f, 0.415f, 0.645f, 0.68f, 0.83f, 0.86f }; void B(int i, float w0, float w1, float d0, float d1) => Block(br, "buttress", "cstone", f, o, y[i] * H, y[i + 1] * H, w0 * F, w1 * F, d0, d1, F, y[i], y[i + 1]);
                    B(0, 0.98f, 0.98f, 0.95f, 0.95f); B(1, 0.92f, 0.48f, 0.88f, 0.62f); B(2, 0.52f, 0.52f, 0.68f, 0.68f); B(3, 0.43f, 0.43f, 0.58f, 0.58f); B(4, 0.48f, 0.48f, 0.62f, 0.62f); B(5, 0.33f, 0.33f, 0.44f, 0.44f); B(6, 0.40f, 0.40f, 0.50f, 0.50f); Block(br, "buttress", "cstone", f, o, y[7] * H, H * 0.985f, 0.38f * F, 0.05f * F, 0.46f, 0.10f, F, y[7], 0.985f);
                }
                return true;
            case "Tower Ceiling": br.Tiled("beam", c0, s - new Vector3(0, 0, 0.9f), q, 2.6f, 0.36f, true); return true;
            case "Aisle Runner":
                {   // his red rug, let out to the length of the aisle: its ends once, its middle as often as it takes
                    float L = s.z, w = s.x, e = 0.42f, y = c0.y + s.y / 2 + 0.004f; int k = Mathf.RoundToInt((L - 2 * e) / 1.7f); float m = (L - 2 * e) / k, z = c0.z - L / 2; void Bit(float a, float b, float u0, float u1) => br.Quad("rugA", new Vector3(c0.x + w / 2, y, a), new Vector3(c0.x - w / 2, y, a), new Vector3(c0.x - w / 2, y, b), new Vector3(c0.x + w / 2, y, b), new Vector2(u0, 0), new Vector2(u0, 1), new Vector2(u1, 1), new Vector2(u1, 0), Vector3.up);
                    Bit(z, z + e, 0, 0.17f); for (int i = 0; i < k; i++) Bit(z + e + i * m, z + e + (i + 1) * m, (i & 1) == 0 ? 0.17f : 0.83f, (i & 1) == 0 ? 0.83f : 0.17f); Bit(z + L - e, z + L, (k & 1) == 0 ? 0.17f : 0.83f, (k & 1) == 0 ? 0 : 1);
                }
                return true;
            case "Altar Cloth": br.Tiled("linen", c0, s, q, 0.9f, 0.9f); foreach (int e in new[] { -1, 1 }) br.Tiled("linen", c0 + new Vector3(e * s.x * 0.5f, -0.22f, 0), new Vector3(0.03f, 0.44f, s.z), q, 0.9f, 0.9f, true); return true;
            case "Altar Frontal": br.Card("banner", c0 + new Vector3(0, -0.05f, 0.03f), Vector3.forward, 0.56f, 0.84f); return true;
            case "Hanging Lamp": br.Tiled("beam", c0 + Vector3.up * 0.9f, new Vector3(0.03f, 1.2f, 0.03f), q, 9f, 9f); foreach (float a in new[] { 0f, 90f }) br.Card("lantern", c0, Quaternion.Euler(0, a, 0) * Vector3.forward, 0.62f, 1.0f, null, 0.345f, 0f, 1f, 0.8f); return true;
            case "Gravestone":
                {
                    int k = n++ % 3; string g = "grave" + (k + 1); float h = k == 1 ? 1.62f : k == 0 ? 1.36f : 1.42f, w = h * new[] { 393f, 278f, 369f }[k] / 480f; Vector3 foot = c0 + Vector3.down * 0.62f, f = q * Vector3.forward; foreach (int e in new[] { -1, 1 }) br.Card(g, foot + Vector3.up * (h / 2) + f * (e * 0.09f), f * e, w, h);
                    if (k == 1) { br.Tiled("cstone", foot + Vector3.up * h * 0.55f, new Vector3(w * 0.16f, h * 0.84f, 0.16f), q, 2.4f, 2.4f); br.Tiled("cstone", foot + Vector3.up * h * 0.75f, new Vector3(w * 0.72f, h * 0.10f, 0.16f), q, 2.4f, 2.4f, true); } else br.Tiled("cstone", foot + Vector3.up * h * 0.42f, new Vector3(w * 0.58f, h * 0.70f, 0.16f), q, 2.4f, 2.4f);
                    br.Tiled("cstone", foot + Vector3.up * 0.1f, new Vector3(w * 0.68f, 0.2f, 0.30f), q, 2.4f, 2.4f);
                }
                return true;
            case "Gables": { Vector3 g = c0; float rise = W * 0.75f; foreach (int e in new[] { -1, 1 }) { Vector3 f = Vector3.forward * e, r = Vector3.Cross(f, Vector3.up), at = new Vector3(0, g.y, e * D / 2); Vector2 U(float x, float y) => new Vector2(x / 2.4f, y / 2.4f); br.Quad("cstone", at - r * (W / 2), at + Vector3.up * rise, at + Vector3.up * rise, at + r * (W / 2), U(-W / 2, g.y), U(0, g.y + rise), U(0, g.y + rise), U(W / 2, g.y), f); } } return true;
        }
        if (!iron && (nm == "Tower Side" || nm == "Tower Front" || nm == "Tower Over Door")) { float y0 = c0.y - s.y / 2, y1 = Mathf.Min(c0.y + s.y / 2, BellFloor - 0.15f); c0.y = (y0 + y1) / 2; s.y = y1 - y0; }   // no higher than the bell's floor: it's open above
        if (mat == "Look Stone") { br.Tiled("cstone", c0, s, q, 2.4f, 2.4f); return true; }
        return false;
    }

    static void PaintChapel(Brush br, float W, float D)
    {
        const float TH = 17f, tw = 4.8f; float tz = D / 2 + 2.2f, front = tz + tw / 2, rise = W * 0.75f; Quaternion no = Quaternion.identity; void Stone(Vector3 c, Vector3 s) => br.Tiled("cstone", c, s, no, 2.4f, 2.4f, true);
        // the door: his arch, the corners behind it filled, a gable over it, lamps either side, broad steps
        ArchFill(br, "cstone", 1.0f, 2.38f, 3.33f, 3.46f, front - 0.58f, front + 0.02f, true); Relief(br, "chapelarch", "cstone", new Vector3(0, -0.02f, front), Vector3.forward, 3.14f, 4.10f, chapelArchX, 0.22f);
        if (!iron) foreach (int e in new[] { -1, 1 }) { Vector3 a = new Vector3(e * 2.0f, 3.75f, front + 0.16f), b = new Vector3(0, 5.35f, front + 0.16f), d = (b - a).normalized; br.Tiled("cstone", (a + b) / 2, new Vector3(0.26f, (b - a).magnitude + 0.2f, 0.34f), Quaternion.LookRotation(Vector3.forward, d), 2.4f, 2.4f, true); foreach (float r in new[] { 0f, 90f }) br.Card("lantern", new Vector3(e * 1.95f, 2.75f, front + 0.32f), Quaternion.Euler(0, r, 0) * Vector3.forward, 0.52f, 0.86f, null, 0.345f, 0f, 1f, 0.8f); br.Wood("beam", new Vector3(e * 1.95f, 3.2f, front + 0.17f), new Vector3(0.07f, 0.07f, 0.34f), no); }
        GoldCross(br, new Vector3(0, 5.35f, front + 0.16f), 0.95f, no); for (int i = 0; i < 2; i++) Stone(new Vector3(0, -0.16f - i * 0.17f, front + 1.25f + i * 0.35f), new Vector3(4.8f + i * 0.7f, 0.17f, 1.9f + i * 0.7f));
        // windows in the front: one over the door, one each side of the tower
        Relief(br, "cwindow", "cstone", new Vector3(0, 6.75f, front), Vector3.forward, 1.95f, 4.40f, cwindowX, 0.14f); foreach (int e in new[] { -1, 1 }) Relief(br, "cwindow", "cstone", new Vector3(e * (tw / 2 + (W - tw) / 4), 1.7f, D / 2), Vector3.forward, 1.75f, 3.95f, cwindowX, 0.14f);
        // the foot of the walls, the line under the eaves, the coping on the gables
        foreach (int e in new[] { -1, 1 })
        {
            Stone(new Vector3(e * W / 2, 0.24f, 0), new Vector3(0.36f, 0.75f, D + 0.36f)); Stone(new Vector3(e * W / 2, 7.05f, 0), new Vector3(0.30f, 0.24f, D)); Stone(new Vector3(e * (tw / 2), 0.24f, tz), new Vector3(0.36f, 0.75f, tw + 0.36f)); Stone(new Vector3(e * (tw / 4 + 0.72f), 0.24f, front), new Vector3(tw / 2 - 1.40f, 0.75f, 0.36f)); Stone(new Vector3(e * (tw / 2 + (W - tw) / 4), 0.24f, D / 2), new Vector3((W - tw) / 2, 0.75f, 0.36f));
            foreach (int g in new[] { -1, 1 }) { Vector3 a = new Vector3(e * (W / 2 + 0.55f), 8f - 0.55f * 1.5f + 0.28f, g * (D / 2 + 0.42f)), b = new Vector3(0, 8f + rise + 0.42f, a.z), d = (b - a).normalized; br.Tiled("cstone", (a + b) / 2, new Vector3(0.44f, (b - a).magnitude + 0.1f, 0.38f), Quaternion.LookRotation(Vector3.forward, d), 2.4f, 2.4f, true); }
            // pinnacles where the front and back walls end
            foreach (int g in new[] { -1, 1 }) Pinnacle(br, new Vector3(e * (W / 2 + 0.1f), 7.1f, g * (D / 2 + 0.2f)), 0.62f, 1.1f);
        }
        Stone(new Vector3(0, 0.24f, -D / 2), new Vector3(W, 0.75f, 0.36f)); GoldCross(br, new Vector3(0, 8f + rise + 0.6f, -D / 2 - 0.42f), 1.5f, no);
        // the bell stage: his arch and bell on every side, a gable to each, pinnacles at the corners, and the spire
        const float half = 2.52f, cw = 5.14f; float ch = cw * 900f / 652f, foot = TH - ch * 221f / 297f, gable = ch * 76f / 297f; if (iron) { foot = 13.1f; ch = 5f; } else { Stone(new Vector3(0, (foot + BellFloor) / 2, tz), new Vector3(half * 2, BellFloor - foot, half * 2)); BellStage(br, tz, half, foot, cw, TH); } Stone(new Vector3(0, foot - 0.12f, tz), new Vector3(half * 2 + 0.3f, 0.3f, half * 2 + 0.3f)); Stone(new Vector3(0, TH - 0.02f, tz), new Vector3(half * 2 + 0.12f, 0.22f, half * 2 + 0.12f));
        for (int i = 0; i < 4; i++)
        {
            if (iron) { Quaternion t9 = Quaternion.Euler(0, i * 90, 0); float w9 = 5.0f, h9 = w9 / Its("ih-bell").aspect; Cut(br, "ih-bell", new Vector3(0, 13.1f, tz) + t9 * new Vector3(0, 0, half - 0.05f), t9, w9, h9, 0.5f); br.Tiled("cryptdark", new Vector3(0, 13.1f + h9 * 0.26f, tz) + t9 * new Vector3(0, 0, half - 0.9f), new Vector3(3.6f, h9 * 0.5f, 0.05f), t9, 3f, 3f); continue; }
            Vector3 f = Quaternion.Euler(0, i * 90, 0) * Vector3.forward, r = Vector3.Cross(f, Vector3.up), c = new Vector3(0, 0, tz); br.Card("belfry", c + f * (half + 0.10f) + Vector3.up * (foot + ch / 2), f, cw, ch);
            float gw = cw * 0.36f; Vector3 bl = c + f * half + Vector3.up * TH; br.Quad("cstone", bl + r * gw - f * 0.5f, bl + Vector3.up * gable * 0.93f - f * 0.5f, bl + Vector3.up * gable * 0.93f - f * 0.5f, bl - r * gw - f * 0.5f, new Vector2(0, 0), new Vector2(0.7f, 0.8f), new Vector2(0.7f, 0.8f), new Vector2(1.5f, 0), -f);
            foreach (int e in new[] { -1, 1 }) { Vector3 a = bl + r * (e * gw), t = bl + Vector3.up * gable * 0.96f; br.Quad("cstone", a + f * 0.1f, t + f * 0.1f, t - f * 0.5f, a - f * 0.5f, new Vector2(0, 0), new Vector2(0, 1.1f), new Vector2(0.25f, 1.1f), new Vector2(0.25f, 0), (r * (e * gable) + Vector3.up * gw).normalized); }
            GoldCross(br, bl + Vector3.up * (gable - 0.08f) - f * 0.1f, 0.8f, Quaternion.LookRotation(f)); Pinnacle(br, c + (f + r) * (half - 0.22f) + Vector3.up * TH, 0.56f, 0.85f);
        }
        Pyramid(br, iron ? "ihslatered" : "slate", new Vector3(0, TH, tz), 2.3f, 9.0f, 3.2f, 3.3f); if (iron) IronChapelFront(br, front, tw);
        for (int i = 0; i < 4; i++) { Vector3 e = Quaternion.Euler(0, 45 + i * 90, 0) * Vector3.forward * (2.3f * 1.4142f), a = new Vector3(0, TH, tz) + e, b = new Vector3(0, TH + 9f, tz); Vector3 d = (b - a).normalized; br.Beam("cstone", a, b, 0.16f, 0.16f, (e - d * Vector3.Dot(e, d)).normalized); }
        Stone(new Vector3(0, TH + 8.75f, tz), new Vector3(0.34f, 0.3f, 0.34f));
    }

    static void Pinnacle(Brush br, Vector3 foot, float w, float h) { br.Tiled("cstone", foot + Vector3.up * h * 0.3f, new Vector3(w, h * 0.6f, w), Quaternion.identity, 2.4f, 2.4f); br.Tiled("cstone", foot + Vector3.up * h * 0.62f, new Vector3(w * 1.18f, 0.12f, w * 1.18f), Quaternion.identity, 2.4f, 2.4f, true); Pyramid(br, "cstone", foot + Vector3.up * h * 0.62f, w * 0.48f, h * 0.95f, 2.4f, 2.4f); GoldCross(br, foot + Vector3.up * h * 1.50f, 0.62f, Quaternion.identity); }

    // ---------- the inn ----------

    static bool PaintInnPiece(Brush br, string nm, string mat, Vector3 c0, Vector3 s, Quaternion q, float W, float D)
    {
        const float up = 4.17f, upH = 4.03f; float Du = D + 1.2f; Vector3 front = q * Vector3.forward;
        switch (nm)
        {
            case "Wall Side": case "Wall": case "Wall Over Door": br.Tiled("fieldstone", c0 + Vector3.down * 0.02f, s - new Vector3(0, 0.04f, 0), q, 2.7f, 2.7f); return true;
            case "Upper Side": case "Upper Wall":
                {   // plaster within; his timber frame, two bays to a square, without
                    br.Tiled("plaster", c0, s, q, 2.8f, 2.8f); bool side = nm == "Upper Side"; Vector3 f = side ? new Vector3(Mathf.Sign(c0.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(c0.z)), r = Vector3.Cross(f, Vector3.up); float half = side ? Du / 2 : W / 2, bays = side ? 3f : 4f; Vector3 m = new Vector3(side ? c0.x + f.x * (s.x / 2 + 0.02f) : 0, up, side ? 0 : c0.z + f.z * (s.z / 2 + 0.02f));
                    for (int e = 0; e < 2; e++) { Vector3 a = m + r * (e == 0 ? -half : half); Vector2 U(float x, float y) => new Vector2(x, y); br.Quad("innwall", e == 0 ? a : m, (e == 0 ? a : m) + Vector3.up * upH, (e == 0 ? m : a) + Vector3.up * upH, e == 0 ? m : a, e == 0 ? U(0, 0) : U(bays / 2, 0), e == 0 ? U(0, 1) : U(bays / 2, 1), e == 0 ? U(bays / 2, 1) : U(0, 1), e == 0 ? U(bays / 2, 0) : U(0, 0), f); }   // the braces lean in from both ends
                }
                return true;
            case "Rail": case "Brace": case "Gable Post": case "Dormer Roof": case "Dormer Window": case "Sign Bracket": case "Sign Flame": case "Sign Roof": case "Terrace Rail": case "Baluster": return true;
            case "Post": return c0.y > up;
            case "Flower Box": case "Flowers": return Mathf.Abs(c0.z) > D / 2 && (s.x > 0.6f);
            case "Window": InnWindow(br, c0 - front * 0.04f, front, c0.y < up); return true;
            case "Terrace Door": br.Tiled("oak", c0, s, q, 2.6f, 0.45f); foreach (int e in new[] { -1, 1 }) br.Card("inndoor", c0 + Vector3.right * (e * (s.x / 2 + 0.01f)), Vector3.right * e, s.z, s.y, null, e > 0 ? 0 : 1, 0, e > 0 ? 1 : 0, 1); return true;
            case "Jetty Beam": br.Wood("board", c0, s + new Vector3(0.1f, 0.06f, 0), q); return true;
            case "Jetty Bracket": if (c0.x > 0) return true; { float z = Mathf.Sign(c0.z); for (int i = 0; i < 6; i++) InnBracket(br, new Vector3(-W / 2 + 0.35f + i * (W - 0.7f) / 5f, 3.94f, z * D / 2), new Vector3(0, 0, z)); } return true;
            case "Gables":
                foreach (int e in new[] { -1, 1 })
                {
                    float rise = Du * 0.55f; Vector3 f = new Vector3(e, 0, 0), r = Vector3.Cross(f, Vector3.up), at = new Vector3(e * W / 2, c0.y, 0); Vector2 U(float x, float y) => new Vector2(x / 4.08f, y / 4.03f); br.Quad("innwall", at - r * (Du / 2), at + Vector3.up * rise, at + Vector3.up * rise, at + r * (Du / 2), U(-Du / 2, 0), U(0, rise), U(0, rise), U(Du / 2, 0), f);
                    foreach (int k in new[] { -1, 1 }) br.Beam("board", at + r * (k * (Du / 2 + 0.5f)) + f * 0.6f + Vector3.down * 0.5f, at + Vector3.up * (rise + 0.12f) + f * 0.6f, 0.42f, 0.16f, f); br.Wood("board", at + f * 0.05f, new Vector3(0.2f, 0.30f, Du), Quaternion.identity);
                    if (e > 0) { InnWindow(br, at + Vector3.up * 1.75f, f, false); foreach (int k in new[] { -1, 1 }) InnWindow(br, at + r * (k * 2.05f) + Vector3.down * 2.05f, f, false); }
                }
                return true;
            case "Dormer": InnDormer(br, new Vector3(c0.x, 0, 0), Du); return true;
            case "Chimney":
                {
                    float top = c0.y + s.y / 2; br.Tiled("chimstone", new Vector3(c0.x, top / 2, 0), new Vector3(s.x, top, s.z), q, 1.75f, 4.6f); br.Tiled("chimstone", new Vector3(c0.x, 1.2f, 0), new Vector3(s.x + 0.4f, 2.4f, s.z + 0.5f), q, 1.75f, 4.6f);
                    br.Tiled("brick", new Vector3(c0.x, top + 0.05f, 0), new Vector3(s.x + 0.14f, 0.5f, s.z + 0.14f), q, 1.3f, 0.5f); br.Tiled("brick", new Vector3(c0.x, top + 0.42f, 0), new Vector3(s.x + 0.42f, 0.3f, s.z + 0.42f), q, 1.3f, 0.5f, true); foreach (int e in new[] { -1, 1 }) br.Turned("pot", new Vector3(c0.x, top + 0.55f, e * 0.55f), Quaternion.identity, new[] { 0f, 0.55f, 0.56f, 0.64f, 0.641f }, new[] { 0.26f, 0.23f, 0.29f, 0.29f, 0.08f }, 12, 2f);
                }
                return true;
            case "Sign":
                {   // hung out over the road, his picture on both faces, the board and post with their own thickness
                    if (iron) { const float h9 = 2.7f; Cut(br, "ih-inn-sign", new Vector3(c0.x, 4.45f, Du / 2 + h9 * Its("ih-inn-sign").aspect / 2), Quaternion.Euler(0, -90, 0), h9 * Its("ih-inn-sign").aspect, h9, 0.14f); return true; }
                    Vector3 m = new Vector3(c0.x, 5.75f, Du / 2); const float w = 2.35f, h = 2.02f; foreach (int e in new[] { -1, 1 }) { Vector3 f = new Vector3(e, 0, 0); br.Card("innsign", m + new Vector3(e * 0.055f, 0, w / 2), f, w, h, null, e < 0 ? 0 : 1, 0, e < 0 ? 1 : 0, 1); }
                    br.Tiled("board", m + new Vector3(0, -h * 0.17f, w * 0.565f), new Vector3(0.10f, h * 0.64f, w * 0.585f), Quaternion.identity, 2f, 0.4f, true); br.Wood("board", m + new Vector3(0, 0, w * 0.05f), new Vector3(0.10f, h * 0.98f, w * 0.085f), Quaternion.identity); br.Tiled("beam", m + new Vector3(0, h * 0.317f, w * 0.48f), new Vector3(0.07f, 0.055f, w * 0.72f), Quaternion.identity, 9f, 9f, true);
                }
                return true;
        }
        if (mat == "Look Stone" && c0.y < up) { br.Tiled("fieldstone", c0, s, q, 2.7f, 2.7f); return true; }
        return false;
    }

    static void InnWindow(Brush br, Vector3 at, Vector3 f, bool shutters)
    {   if (iron) { if (shutters) IronWindow(br, at, f, 1.75f); else IronPane(br, at + Vector3.down * 0.1f, f); return; }
        // his window on the wall: a heavy head and sill, the glass back between them; upstairs it goes without its shutters
        Quaternion q = Quaternion.LookRotation(f); Vector3 r = Vector3.Cross(f, Vector3.up); const float w = 3.0f, h = 2.27f; Vector3 m = at + Vector3.down * 0.22f; float a = shutters ? 0f : 0.163f; br.Tiled("oak", m + Vector3.up * 0.16f + f * 0.03f, new Vector3(w * 0.62f, h * 0.78f, 0.08f), q, 2.6f, 0.45f, true);
        br.Card(shutters ? "innwin" : "innwin2", m + f * 0.10f, f, w * (1 - 2 * a), h, null, a, 0, 1 - a, 1); br.Wood("oak", m + Vector3.up * (h * 0.44f) + f * 0.09f, new Vector3(w * 0.675f, h * 0.115f, 0.16f), q);
        if (shutters) foreach (int s in new[] { -1, 1 }) br.Tiled("boards", m + r * (s * w * 0.39f) + Vector3.up * h * 0.055f + f * 0.045f, new Vector3(w * 0.19f, h * 0.66f, 0.09f), q, 1.25f, 0.92f, true);
        br.Card("flowers", m + f * 0.24f + Vector3.down * h * 0.27f, f, 1.62f, 0.78f, null, 0, 0, 1, 1, (f + Vector3.up).normalized); br.Card("flowers", m + f * 0.12f + Vector3.down * h * 0.20f, (f + Vector3.up * 0.5f).normalized, 1.5f, 0.5f, null, 1, 0.42f, 0, 1, (f + Vector3.up).normalized);
    }

    static void InnBracket(Brush br, Vector3 at, Vector3 f)
    {   // at: where it meets the wall, under the floor above
        Vector3 x = Vector3.right; const float w = 0.78f, h = 0.94f; Vector3 m = at + f * (w / 2) + Vector3.down * (h / 2); foreach (float d in new[] { -0.09f, -0.03f, 0.03f, 0.09f }) { Vector3 n = x * Mathf.Sign(d); bool wall = Vector3.Dot(Vector3.Cross(n, Vector3.up), f) > 0; br.Card("bracket", m + x * d, n, w, h, null, wall ? 0 : 1, 0, wall ? 1 : 0, 1); }
        br.Wood("board", at + f * 0.065f + Vector3.down * h * 0.5f, new Vector3(0.17f, h * 0.98f, 0.12f), Quaternion.identity); br.Wood("board", at + f * (w * 0.5f) + Vector3.down * 0.075f, new Vector3(0.17f, 0.13f, w * 0.98f), Quaternion.identity);
    }

    static void InnDormer(Brush br, Vector3 at, float Du)
    {
        const float w = 3.3f, h = 3.09f, zf = 5.5f, y0 = 9.25f; Vector3 m = new Vector3(at.x, y0, 0); br.Card("dormer", m + new Vector3(0, h / 2, zf), Vector3.forward, w, h); if (iron) br.Wood("oak", m + new Vector3(0, h * 0.215f, zf + 0.12f), new Vector3(w * 0.60f, h * 0.24f, 0.24f), Quaternion.identity); br.Tiled("plaster", m + new Vector3(0, h * 0.30f, zf - 1.42f), new Vector3(w * 0.60f, h * 0.62f, 2.7f), Quaternion.identity, 2.8f, 2.8f);
        foreach (int s in new[] { -1, 1 }) { Vector3 top = m + new Vector3(0, h * 0.90f, zf - 1.6f), foot = m + new Vector3(s * w * 0.485f, h * 0.435f, zf - 1.6f), d = (foot - top).normalized; br.Slope("shingle", (top + foot) / 2, Vector3.forward, d, 3.16f, (foot - top).magnitude + 0.06f, 0.10f, 0.42f, 0.05f, 3.0f, 3.0f); br.Wood("board", m + new Vector3(s * w * 0.29f, h * 0.32f, zf - 0.09f), new Vector3(0.18f, h * 0.55f, 0.16f), Quaternion.identity); }
        br.Wood("board", m + new Vector3(0, h * 0.945f, zf - 1.5f), new Vector3(0.24f, 0.2f, 3.1f), Quaternion.identity); br.Wood("oak", m + new Vector3(0, 0.12f, zf + 0.08f), new Vector3(w * 0.42f, 0.2f, 0.26f), Quaternion.identity); br.Card("flowers", m + new Vector3(0, h * 0.20f, zf + 0.22f), Vector3.forward, 1.55f, 0.75f, null, 0, 0, 1, 1, new Vector3(0, 1, 1).normalized);
    }

    static void PaintInn(Brush br, float W, float D)
    {
        // the door: his round arch, stone going in, tubs of flowers by it
        ArchFill(br, "fieldstone", 0.8f, 2.12f, 2.86f, 2.95f, D / 2 - 0.5f, D / 2 + 0.02f, false); if (iron) IronPorch(br, D); else Relief(br, "innarch", "fieldstone", new Vector3(0, -0.02f, D / 2), Vector3.forward, 2.52f, 3.42f, innArchX, 0.20f); br.Tiled("fieldstone", new Vector3(0, -0.10f, D / 2 + 0.7f), new Vector3(3.2f, 0.2f, 1.3f), Quaternion.identity, 2.7f, 2.7f);
        InnWindow(br, new Vector3(4.6f, 2.0f, D / 2), Vector3.forward, true); foreach (int e in new[] { -1, 1 }) { Tub(br, new Vector3(e * 4.55f, -0.05f, D / 2 + 0.75f), 0.36f, 0.56f); Tub(br, new Vector3(e * 1.62f, -0.05f, D / 2 + 0.55f), 0.27f, 0.42f); Bush(br, new Vector3(e * (W / 2 + 0.3f), -0.15f, D / 2 + 0.35f), 1.5f, 1.3f, 3, "bush2"); }
        // the terrace: his railing, bay by bay, on three sides
        float z1 = -D / 2 - 3.92f, z0 = -D / 2; void Rail(Vector3 a, Vector3 b)
        {
            Vector3 d = (b - a).normalized, n = Vector3.Cross(Vector3.up, d); float L = (b - a).magnitude; int k = Mathf.Max(1, Mathf.RoundToInt(L / 2.3f)); float w = L / k, h = 1.12f; for (int i = 0; i < k; i++) { Vector3 m = a + d * (w * (i + 0.5f)) + Vector3.up * h / 2; foreach (int e in new[] { -1, 1 }) br.Card("innrail", m + n * (e * 0.055f), n * e, w * 1.09f, h); }
            foreach (float y in new[] { 0.825f, 0.21f }) br.Wood("oak", (a + b) / 2 + Vector3.up * y * h, new Vector3(0.10f, h * 0.10f, L), Quaternion.LookRotation(d)); for (int i = 0; i <= k; i++) br.Wood("oak", a + d * (w * i) + Vector3.up * h * 0.44f, new Vector3(0.17f, h * 0.88f, 0.17f), Quaternion.LookRotation(d));
        }
        Rail(new Vector3(-W / 2 + 0.1f, 0, z1), new Vector3(W / 2 - 0.1f, 0, z1)); foreach (int s in new[] { -1, 1 }) Rail(new Vector3(s * (W / 2 - 0.1f), 0, z0 - 0.1f), new Vector3(s * (W / 2 - 0.1f), 0, z1));
    }
}
