using UnityEngine;

// The chapel's bell, hung for good (Zak, Jan 1 2027: "can we make the bell a real bell and actually ringable"). The artist's belfry has its arch open now (Tools/art/valley/belfry.py), the stage behind it
// is hollow, and a bell of bronze hangs there on its beam; the rope comes down through the porch to a hand's height. LuminarBell swings it. A chapel whose belfry isn't open has the rope and the sound.
public static partial class LuminarSceneBuilder
{
    // the arch's outline in his picture, from its point down the left and the right side, in the picture's points (652 by 900)
    static readonly Vector2[] archL = { new Vector2(326, 290), new Vector2(303, 306), new Vector2(288, 318), new Vector2(274, 330), new Vector2(264, 342), new Vector2(256, 354), new Vector2(238, 390), new Vector2(226, 426), new Vector2(216, 462), new Vector2(215, 486), new Vector2(215, 712) };
    static readonly Vector2[] archR = { new Vector2(326, 290), new Vector2(346, 306), new Vector2(364, 318), new Vector2(377, 330), new Vector2(387, 342), new Vector2(394, 354), new Vector2(413, 390), new Vector2(425, 426), new Vector2(436, 462), new Vector2(437, 486), new Vector2(437, 712) };
    const float BellFloor = 13.05f, BellHang = 16.15f;   // the floor of the bell stage, and the beam's height, above the chapel's floor

    // the wall behind each of his pictures: the arch's thickness, and the inside of the wall with the arch through it
    static void BellStage(Brush br, float tz, float half, float foot, float cw, float TH)
    {
        float k = cw / 652f, d1 = half + 0.095f, d0 = half - 0.42f; br.Tiled("cstone", new Vector3(0, BellFloor - 0.1f, tz), new Vector3(half * 2 - 0.1f, 0.2f, half * 2 - 0.1f), Quaternion.identity, 2.4f, 2.4f, true); br.Tiled("cstone", new Vector3(0, TH - 0.1f, tz), new Vector3(half * 2 - 0.1f, 0.2f, half * 2 - 0.1f), Quaternion.identity, 2.4f, 2.4f, true);
        br.Tiled("cstone", new Vector3(0, (BellFloor + TH) / 2, tz - half + 0.53f), new Vector3(d0 * 2 - 0.02f, TH - BellFloor, 0.94f), Quaternion.identity, 2.4f, 2.4f);   // its back is blind: the nave's roof runs in behind
        for (int i = 0; i < 4; i++)
        {
            Vector3 f = Quaternion.Euler(0, i * 90, 0) * Vector3.forward, r = Vector3.Cross(f, Vector3.up), c = new Vector3(0, 0, tz); Vector3 P(Vector2 q, float d) => c + f * d + r * ((q.x - 326f) * k) + Vector3.up * (foot + (900f - q.y) * k); Vector2 U(float a, float b) => new Vector2(a / 2.4f, b / 2.4f);
            foreach (var side in new[] { archL, archR })
            {
                float s = side == archL ? 1f : -1f, run = 0f; for (int j = 0; j + 1 < side.Length; j++)
                {   // through the wall, and the wall's inner face from the arch out to the corner
                    Vector2 a = side[j], b = side[j + 1]; float len = (a - b).magnitude * k; Vector3 n = (r * (s * (b.y - a.y)) + Vector3.up * (-Mathf.Abs(b.x - a.x))).normalized;
                    br.Quad("cstone", P(b, d0), P(a, d0), P(a, d1), P(b, d1), U(0, run + len), U(0, run), U(d1 - d0, run), U(d1 - d0, run + len), n); run += len;
                    Vector3 In(Vector2 q) => c + f * d0 - r * (s * d0) + Vector3.up * (foot + (900f - q.y) * k); Vector3 pa = P(a, d0), pb = P(b, d0), ea = In(a), eb = In(b); br.Quad("cstone", eb, ea, pa, pb, U(0, eb.y), U(0, ea.y), U((pa - ea).magnitude, pa.y), U((pb - eb).magnitude, pb.y), -f);
                }
            }
            float top = foot + (900f - 290f) * k, sill = foot + (900f - 712f) * k, w = d0; Vector3 Q(float x, float y) => c + f * d0 + r * x + Vector3.up * y; br.Quad("cstone", Q(w, top), Q(w, TH), Q(-w, TH), Q(-w, top), U(0, top), U(0, TH), U(2 * w, TH), U(2 * w, top), -f); br.Quad("cstone", Q(w, BellFloor), Q(w, sill), Q(-w, sill), Q(-w, BellFloor), U(0, BellFloor), U(0, sill), U(2 * w, sill), U(2 * w, BellFloor), -f);
            float hx = (437f - 215f) / 2f * k; br.Quad("cstone", c + f * d0 - r * hx + Vector3.up * sill, c + f * d0 + r * hx + Vector3.up * sill, c + f * d1 + r * hx + Vector3.up * sill, c + f * d1 - r * hx + Vector3.up * sill, U(0, 0), U(2 * hx, 0), U(2 * hx, d1 - d0), U(0, d1 - d0), Vector3.up);
        }
        br.Wood("beam", new Vector3(0, BellHang + 0.16f, tz), new Vector3(half * 2 - 0.9f, 0.34f, 0.36f), Quaternion.identity);
    }

    // the bell itself, what it swings on, and the rope. real: its belfry is open, so it's seen
    static void HangBell(Transform chapel, bool real)
    {
        var bell = chapel.GetComponentInChildren<LuminarBell>(true); if (bell == null) return; Quaternion no = Quaternion.identity;
        Transform Node(string name, Transform on, Vector3 at) { var g = new GameObject(name).transform; g.SetParent(on, false); g.localPosition = at; return g; }
        Vector3 rope = bell.transform.localPosition; float tz = rope.z + 0.6f;
        if (real)
        {
            bell.swing = Node("The Bell", chapel, new Vector3(0, BellHang, tz)); var br = new Brush();
            // its shape, from the crown down to the lip, and the dark inside of it
            float[] y = { -1.86f, -1.80f, -1.72f, -1.60f, -1.35f, -1.05f, -0.75f, -0.50f, -0.36f, -0.28f, -0.24f }, r = { 0.84f, 0.90f, 0.88f, 0.78f, 0.66f, 0.585f, 0.54f, 0.49f, 0.40f, 0.22f, 0.02f }; br.Turned("bellskin", Vector3.zero, no, y, r, 32, 4f, 0f, true);
            foreach (var (yy, rr) in new[] { (-1.58f, 0.80f), (-0.66f, 0.55f) }) br.Turned("bellskin", Vector3.up * yy, no, new[] { -0.035f, -0.02f, 0.02f, 0.035f }, new[] { rr - 0.03f, rr + 0.02f, rr + 0.02f, rr - 0.03f }, 32, 4f, 0.2f, true, 0.1f);
            br.Turned("cryptdark", Vector3.zero, no, new[] { -0.45f, -0.80f, -1.35f, -1.72f, -1.86f }, new[] { 0.02f, 0.46f, 0.58f, 0.80f, 0.845f }, 28, 3f, 0.5f);
            foreach (int e in new[] { -1, 1 }) br.Tiled("cryptiron", new Vector3(e * 0.17f, 0.02f, 0), new Vector3(0.09f, 0.62f, 0.42f), no, 1f, 1f, true); br.Tiled("cryptiron", new Vector3(0, -0.24f, 0), new Vector3(0.46f, 0.10f, 0.20f), no, 1f, 1f, true); br.Hang(bell.swing, 0, false, "Bell ");
            bell.clapper = Node("The Clapper", bell.swing, new Vector3(0, -0.55f, 0)); var cl = new Brush(); cl.Turned("cryptiron", Vector3.zero, no, new[] { -1.45f, -1.42f, -1.34f, -1.24f, -1.16f, -1.12f, 0f }, new[] { 0.01f, 0.08f, 0.13f, 0.12f, 0.05f, 0.028f, 0.022f }, 12, 2f, 1f); cl.Hang(bell.clapper, 0, false, "Clapper ");
        }
        // the rope, in one piece that goes up and down with the pull of it
        bell.rope = Node("The Rope", chapel, Vector3.zero); var rb = new Brush(); rb.Turned("sack", new Vector3(rope.x, 1.9f, rope.z), no, new[] { 0f, 3.6f }, new[] { 0.035f, 0.035f }, 8, 1f, 3f); float h = 1.5f; Crossed(rb, "bell-rope", new Vector3(rope.x - 0.02f, 0.75f, rope.z), no, h * Its("bell-rope").aspect, h, 0f, 0.80f); rb.Hang(bell.rope, 0, false, "Rope ");
    }
}
