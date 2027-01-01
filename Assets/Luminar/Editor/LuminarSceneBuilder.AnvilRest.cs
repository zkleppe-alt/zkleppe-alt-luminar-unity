using UnityEngine;

// The Anvil Rest's common room, after the artist's picture of it: flags underfoot, oak posts and rails on the stone, the great hearth with the anvil shield hung on it, blue banners and a long blue rug, rings of
// candles, iron-bound tables, stools and bar, and a blue runner up the stair. It stands where every inn's does (Village.cs); this is only what it's made of. What's lifted from the picture is on anvilr.png
// (Tools/art/valley/anvilrest.py).
public static partial class LuminarSceneBuilder
{
    static void IronStrap(Brush br, Vector3 at, Vector3 size, Quaternion q) => br.Tiled("cryptiron", at, size, q, 0.7f, 0.7f, true);
    // a pot of something on a shelf: two cards crossed
    static void Potted(Brush br, string name, Vector3 foot, Quaternion q, float h) { float w = h * Its(name).aspect; Crossed(br, name, foot, q, w, h); }

    static bool PaintAnvilRest(Brush br, string nm, Vector3 c0, Vector3 s, Quaternion q, Transform root)
    {
        Quaternion no = squarely, intoRoom = Quaternion.Euler(0, 90, 0), toBar = Quaternion.Euler(0, -90, 0); Vector3 foot = c0 + Vector3.down * (s.y / 2);
        switch (nm)
        {
            case "Floor": br.Tiled("paving", c0, s, q, 5.2f, 5.2f); return true;
            case "Inglenook":
                {
                    const float w = 3.05f, h = 3.965f, x = -5.52f; Vector3 at = new Vector3(x, 0, 0); var was = br.wear; br.wear = ironWear; Fireplace(br, "ar-hearth", at, intoRoom, w, h, 0.498f, 0.42f, 1.0f, 4.05f, 0.357f, 0.276f, 1.68f); br.wear = was; Lit(br, "ar-hearth", at, intoRoom, w, h, 0.004f, 0.25f, 0.01f, 0.73f, 0.31f);
                    Stop(root, "Hearth Front", new Vector3(-6.0f, 1.2f, 0), new Vector3(0.9f, 2.4f, 3.0f), no); float top = 0.498f * h;
                    foreach (int e in new[] { -1, 1 }) { IronLamp(br, at + new Vector3(-0.17f, top, e * 1.02f), no, 0.60f); Potted(br, e > 0 ? "ar-ivy-left" : "ar-ivy-right", at + new Vector3(-0.18f, top, e * 1.33f), intoRoom, 0.52f); string ivy = e > 0 ? "ivy-left" : "ivy-right"; float hh = 1.0f; Cut(br, ivy, at + new Vector3(0.03f, top - 0.86f, e * 1.42f), intoRoom, hh * Its(ivy).aspect * 0.8f, hh, 0.03f); }
                }
                return true;
            case "Trestle Top":
                {   // two iron-bound lengths end to end, his runner along them with the anvil hanging at each end
                    float h = c0.y + s.y / 2; for (int i = 0; i < 2; i++) Carved(br, "ih-long-table", new Vector3(c0.x + (i - 0.5f) * s.x / 2, 0, c0.z), q, 0, new Vector3(s.x / 2 - 0.01f, h, s.z)); Vector3 top = new Vector3(c0.x, h + 0.004f, c0.z); Drape(br, "ih-runner", top, Quaternion.Euler(0, 90, 0), s.x + 0.04f, 0.50f, 0.02f);
                    Thing t = Its("ar-flag"); float fh = 0.50f / t.aspect; foreach (int e in new[] { 1, -1 }) Cut(br, "ar-flag", top + new Vector3(e * (s.x / 2 + 0.045f), -fh + 0.01f, 0), Quaternion.Euler(0, e > 0 ? 90 : 270, 0), 0.50f, fh, 0.015f);
                    Vector3 c = top + new Vector3(0.45f, 0, 0.1f); Turn(br, "table-candle", c, no, 0.3f); Lit(br, "table-candle", c, no, 0.3f * Its("table-candle").aspect, 0.3f, 0.02f, 0.28f, 0.76f, 0.62f, 1f, true); Cut(br, "bread-board", top + new Vector3(-0.55f, 0, -0.1f), no, 0.6f, 0.6f / Its("bread-board").aspect, 0.10f); Potted(br, "ar-posy", top + new Vector3(1.25f, 0, 0), no, 0.40f); Turn(br, "bowls", top + new Vector3(-1.35f, 0, 0.3f), no, 0.17f);
                }
                return true;
            case "Bench Seat": { float h = c0.y + s.y / 2, up = h > 3 ? h - 0.46f : 0f; if (Mathf.Abs(c0.z) > 4.6f || s.x < 3f) return false; for (int i = 0; i < 2; i++) Carved(br, "ih-bench", new Vector3(c0.x + (i - 0.5f) * s.x / 2, up, c0.z), q, 0, new Vector3(s.x / 2 - 0.02f, h - up, 0.44f)); } return true;
            case "Bar":
                {   // oak boards between heavy posts, an iron shoe and an iron collar on every one
                    float top = c0.y + s.y / 2, len = s.z, face = s.x / 2; Vector3 b = new Vector3(c0.x, 0, c0.z); br.Wood("oak", b + Vector3.up * (top * 0.5f), new Vector3(s.x - 0.10f, top, len - 0.1f), no);
                    foreach (float y in new[] { 0.10f, top - 0.10f }) br.Wood("beam", b + new Vector3(0, y, 0), new Vector3(s.x + 0.02f, 0.18f, len), no); int boards = Mathf.RoundToInt(len / 0.24f); for (int i = 0; i < boards; i++) { float z = ((i + 0.5f) / boards - 0.5f) * len; br.Wood("oak", b + new Vector3(-face + 0.045f, top * 0.5f, z), new Vector3(0.05f, top - 0.34f, len / boards - 0.014f), no); }
                    const int posts = 4; for (int i = 0; i <= posts; i++) { float z = (i / (float)posts - 0.5f) * (len - 0.16f); foreach (int e in new[] { -1, 1 }) { if (e > 0 && i > 0 && i < posts) continue; Vector3 p = b + new Vector3(e * (face - 0.02f), 0, z); br.Wood("beam", p + Vector3.up * (top / 2), new Vector3(0.18f, top, 0.18f), no); foreach (float y in new[] { 0.10f, top - 0.13f }) { IronStrap(br, p + Vector3.up * y, new Vector3(0.205f, 0.17f, 0.205f), no); foreach (int k in new[] { -1, 1 }) br.Turned("cryptiron", p + new Vector3(e * 0.10f, y + k * 0.045f, 0), Quaternion.Euler(0, 0, -e * 90), new[] { 0f, 0.012f, 0.018f }, new[] { 0.018f, 0.014f, 0.002f }, 6, 1f); } } }
                    float t = top + 0.07f; Cut(br, "bar-back", b + Vector3.right * (face - 0.02f), intoRoom, len / 2, t - 0.04f, 0.05f, 0f, 1f, false); for (int i = 0; i < 2; i++) { float z = c0.z + (i - 0.5f) * len / 2; if (i == 1) Cut(br, "bar-front", new Vector3(6.58f, 1.86f - 0.53f * 2.3f, z + 0.10f), toBar, len / 2, 2.3f, 0.26f, 0.53f, 1f); } { float w = 1.05f; Cut(br, "ar-mugs", new Vector3(6.55f, 1.95f, c0.z - 2.55f + 5.6f), toBar, w, w / Its("ar-mugs").aspect, 0.06f); }
                    IronLamp(br, b + new Vector3(0.06f, t, -2.75f), no, 0.50f); IronLamp(br, b + new Vector3(0.06f, t, 2.9f), no, 0.50f); Potted(br, "ar-posy", b + new Vector3(0.08f, t, 1.9f), toBar, 0.46f); Turn(br, "pewter-jug", b + new Vector3(0.05f, t, 1.3f), no, 0.34f); foreach (float z in new[] { -2.2f, -1.6f, 0.75f, 2.4f }) Turn(br, "tankard", b + new Vector3(-0.1f, t, z), Quaternion.Euler(0, z * 90, 0), 0.21f, 1f, 0f, 1f, 12, 0.12f); Turn(br, "bowls", b + new Vector3(-0.02f, t, 0.3f), no, 0.20f); Cut(br, "shelf-jars", b + new Vector3(0.14f, t, -0.9f), toBar, 0.95f, 0.95f / Its("shelf-jars").aspect, 0.13f); Turn(br, "cider-jug", b + new Vector3(0.10f, t, -0.15f), toBar, 0.32f);
                }
                return true;
            case "Bar Top":
                {
                    br.Wood("oak", c0 + Vector3.up * 0.005f, new Vector3(s.x + 0.04f, 0.10f, s.z + 0.06f), q); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) { Vector3 k = c0 + new Vector3(f * (s.x / 2 - 0.05f), 0.005f, e * (s.z / 2 - 0.05f)); IronStrap(br, k, new Vector3(0.16f, 0.125f, 0.18f), q); }
                }
                return true;
            case "Stool":
                {   // square and heavy, bound with iron under the seat and round the feet
                    float h = c0.y + 0.035f; Vector3 p = new Vector3(c0.x, 0, c0.z); Quaternion r = Quaternion.Euler(0, 6f * Mathf.Sin(c0.z * 7f), 0); for (int i = 0; i < 3; i++) br.Wood("oak", p + r * new Vector3(0, h - 0.04f, (i - 1) * 0.142f), new Vector3(0.42f, 0.08f, 0.138f), r);
                    foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) { Vector3 a = p + r * new Vector3(x * 0.155f, h - 0.08f, z * 0.155f), b = p + r * new Vector3(x * 0.185f, 0, z * 0.185f); br.Beam("beam", b, a, 0.075f, 0.075f, r * Vector3.right); IronStrap(br, Vector3.Lerp(b, a, 0.92f), new Vector3(0.092f, 0.07f, 0.092f), r); IronStrap(br, Vector3.Lerp(b, a, 0.30f), new Vector3(0.092f, 0.06f, 0.092f), r); }
                    foreach (int e in new[] { -1, 1 }) { br.Wood("beam", p + r * new Vector3(e * 0.175f, h * 0.30f, 0), new Vector3(0.05f, 0.05f, 0.32f), r); br.Wood("beam", p + r * new Vector3(0, h * 0.30f, e * 0.175f), new Vector3(0.32f, 0.05f, 0.05f), r); }
                }
                return true;
            case "Stair":
                {   // the oak steps every inn has, with his runner up them
                    if (s.z < 1f) return false; float top = c0.y + s.y / 2, rise = 0.20f; Laid(br, "ar-tread", new Vector3(c0.x, top + 0.007f, c0.z), Quaternion.Euler(0, 90, 0), 0.82f, s.x + 0.01f); if (s.x < 1f) Cut(br, "ar-tread", new Vector3(c0.x + s.x / 2 + 0.006f, top - rise, c0.z), intoRoom, 0.82f, rise + 0.006f, 0.008f);
                }
                return false;
        }
        return false;
    }

    static void DressAnvilRest(Brush br, float W, float D)
    {
        Quaternion no = squarely, back = Quaternion.Euler(0, 180, 0); float xR = W / 2 - 0.5f, zF = D / 2 - 0.5f;
        IronFrame(br, -xR, xR, -zF, zF, 0.02f, 4.02f, 3.12f, 2.7f, (x, z) => Mathf.Abs(z) > zF - 0.3f && (Mathf.Abs(x) < 1.1f || Mathf.Abs(x + 4.6f) < 1.4f) || z < -zF + 0.3f && Mathf.Abs(x - 4.6f) < 1.4f || z > zF - 0.3f && x > 0.4f || x < -xR + 0.3f && Mathf.Abs(z) < 1.9f || x > xR - 0.3f && (z < -0.5f || z > 3.2f));
        Laid(br, "ar-rug", new Vector3(2.08f, 0.027f, -0.05f), no, 1.95f, 4.35f); foreach (int e in new[] { -1, 1 }) IronBanner(br, new Vector3(-xR + 0.19f, 3.80f, e * 3.45f), Quaternion.Euler(0, 90, 0), 2.0f, "ih-banner-anvil");
        foreach (var p in new[] { new Vector3(-1.2f, 3.96f, -0.3f), new Vector3(2.1f, 3.96f, 0.6f) }) IronCandles(br, p, 1.10f, 0.80f); foreach (float x in new[] { -2.65f, 2.55f }) IronLampOn(br, new Vector3(x, 2.75f, -zF + 0.02f), Vector3.forward); IronLampOn(br, new Vector3(-2.95f, 2.75f, zF - 0.02f), Vector3.back);
        // the side of the stair: oak framed like the walls, a lamp on it, a barrel and a pot of ivy at its foot
        float side = zF - 1.25f - 0.05f; float High(float x) => 0.20f + (5.50f - x) * 0.707f; br.Wood("beam", new Vector3(3.0f, 0.10f, side), new Vector3(4.55f, 0.20f, 0.10f), no); foreach (float x in new[] { 0.86f, 2.0f, 3.15f, 4.3f }) { float h = Mathf.Min(3.0f, High(x + 0.11f)); br.Wood("beam", new Vector3(x, h / 2, side), new Vector3(0.22f, h, 0.12f), no); IronStrap(br, new Vector3(x, 0.12f, side), new Vector3(0.245f, 0.16f, 0.14f), no); }
        foreach (float x in new[] { 2.0f, 3.15f }) br.Wood("beam", new Vector3(x - 0.57f, 1.45f, side), new Vector3(0.95f, 0.16f, 0.09f), no); IronLampOn(br, new Vector3(2.0f, 2.42f, side - 0.05f), Vector3.back);
    }
}
