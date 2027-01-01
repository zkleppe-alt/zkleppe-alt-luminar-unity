using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

// What stands and hangs in each sanctum, where the artist's floor plans have it (Sanctuary.cs has the rooms themselves). Everything keeps to the walls: the open floor in the middle is 18 m square, and is the fight's.
// Distances 'from the far wall' are his; At(h, d) turns one into z.
public static partial class LuminarSceneBuilder
{
    static float Down(Hall9 h, float fromFar) => h.z1 - fromFar;

    // ---------- 1. Hearthvale: a library gone dark, eight lecterns with their candles ----------
    static LuminarPageLamp[] HearthHall(Hall9 h)
    {
        var lamps = new List<LuminarPageLamp>(); foreach (int s in new[] { -1, 1 })
        {
            float x = h.cx + s * (h.W / 2 - 1.75f); foreach (float d in new[] { 4.6f, 8.4f, 15.4f, 19.6f }) lamps.Add(Lectern9(h, new Vector3(x, 0.012f, Down(h, d)), s));
            foreach (float d in new[] { 6.5f, 17.5f, 22f }) Piece9(h, "scroll-shelf", new Vector3(h.cx + s * (h.W / 2 - 0.3f), 0, Down(h, d)), Looks(s), 4.9f, 0.55f, true); if (s > 0) Piece9(h, "scroll-shelf", new Vector3(h.x1 - 0.3f, 0, Down(h, 12f)), Looks(s), 4.9f, 0.55f, true);
            { Vector3 at = new Vector3(h.cx + s * (h.W / 2 - 0.95f), 0, Down(h, 17.5f)); Cut(cPaint.At(at + Vector3.up * 2f), h.Of("library-ladder"), at, Looks(s) * Quaternion.Euler(-10f, 0, 0), 1.0f, 3.9f, 0.06f); }
            foreach (float d in new[] { 4.4f, 10f, 15f, 20f }) Hung9(h, "crimson-banner", s, Down(h, d), 10.1f, 4.4f); foreach (float d in new[] { 8.2f, 14f, 19f }) Hung9(h, "snuffed-lamp", s, Down(h, d), 4.6f, 1.5f, 0.16f, 0.12f);
        }
        cPaint.At(new Vector3(h.cx, 0.1f, h.z0 + 9f)).Card("rugA", new Vector3(h.cx, 0.026f, h.z0 + 9.2f), Vector3.up, 8f, 7f, Vector3.forward); return lamps.ToArray();
    }
    // his lectern: each side of it his picture of that side, the book on its slope, a candle at the corner that lights four metres of floor and can be snuffed
    static LuminarPageLamp Lectern9(Hall9 h, Vector3 foot, int side)
    {
        Quaternion q = Looks(side); const float H = 1.62f, W = 0.94f, D = 0.60f; var br = cPaint.At(foot + Vector3.up); Vector3 P(float x, float y, float z) => foot + q * new Vector3(x, y, z);
        Cut(br, h.Of("lectern-front"), P(0, 0, D / 2), q, W, H, 0, 0, 0.56f, false); Cut(br, h.Of("lectern-back"), P(0, 0, -D / 2), q * Quaternion.Euler(0, 180, 0), W, H, 0, 0, 0.80f, false); foreach (int s in new[] { -1, 1 }) Cut(br, h.Of("lectern-side"), P(s * W * 0.43f, 0, 0), q * Quaternion.Euler(0, 90, 0), D, H, 0, 0, 0.79f);
        var t = Its(h.Of("lectern-top")); float yl = 0.57f * H, yh = 0.79f * H, w = W * 0.5f; br.Quad(t.sheet, P(w, yl, D * 0.48f), P(w, yh, -D * 0.34f), P(-w, yh, -D * 0.34f), P(-w, yl, D * 0.48f), t.At(0, 0), t.At(0, 1), t.At(1, 1), t.At(1, 0), q * new Vector3(0, 0.9f, 0.4f).normalized);
        Vector3 c = P(W * 0.40f, yh * 0.985f, -D * 0.2f); br.Turned("gold", c, Quaternion.identity, new[] { 0f, 0.03f, 0.05f }, new[] { 0.03f, 0.05f, 0.08f }, 8, 1f); br.Turned("candle", c + Vector3.up * 0.04f, Quaternion.identity, new[] { 0f, 0.02f, 0.26f, 0.28f }, new[] { 0.045f, 0.038f, 0.036f, 0.025f }, 8, 1f);
        { var b = Solid("Lectern", cata, foot + Vector3.up * 0.6f, new Vector3(W, 1.25f, D), q, cStone, cWall); b.GetComponent<Renderer>().enabled = false; }
        var on = new GameObject("Page lamp").AddComponent<LuminarPageLamp>(); on.transform.SetParent(cata, false); on.transform.position = foot; var fl = new GameObject("Flame").transform; fl.SetParent(on.transform, false); fl.position = c + Vector3.up * 0.31f; var fb = new Brush(); FlameCard(fb, Vector3.zero, 0.24f); fb.Hang(fl, 0, false); on.flame = fl.gameObject; on.glow = Lamp9(P(0, 2.4f, 0.7f), 5.4f, 7.6f, new Color(1f, 0.78f, 0.48f)); return on;
    }

    // ---------- 2. Ironhold: three long forge-grates in the floor, his armour on its stands ----------
    static void IronHall(Hall9 h, LuminarSanctum rule)
    {
        foreach (float x in new[] { -6f, 0f, 6f })
        {
            float z0 = h.z0 + 2.6f, len = Mathf.Min(16f, h.Front - 0.5f - z0), w = 1.6f; Vector3 mid = new Vector3(h.cx + x, 0.03f, z0 + len / 2); void Bars(Brush b, string piece, Vector3 at, float lift) { for (int i = 0; i < 3; i++) Laid(b, h.Of(piece), at + new Vector3(0, lift, (i - 1) * len / 3), Quaternion.identity, w, len / 3); }
            Bars(cPaint.At(mid), "floor-grate-cold", mid, 0f); var hot = Apart("Grate (hot)", cata, mid, b => Bars(b, "floor-grate-hot", Vector3.zero, 0.006f)); Lamp9(mid + Vector3.up * 0.8f, 2.6f, 7f, new Color(1f, 0.45f, 0.16f)).transform.SetParent(hot.transform, true); hot.SetActive(false);
            var fire = Apart("Grate (flaring)", cata, mid, b => { for (int i = 0; i < 9; i++) foreach (float s in new[] { -0.36f, 0.36f }) FlameCard(b, new Vector3(s, 0, (i - 4) * len / 9.2f + s * 0.8f), 1.7f + 0.5f * ((i * 7 + (s > 0 ? 3 : 0)) % 4) / 3f); }); Lamp9(mid + Vector3.up * 1.6f, 6f, 11f, new Color(1f, 0.55f, 0.2f)).transform.SetParent(fire.transform, true); fire.SetActive(false);
            rule.grates.Add(new LuminarSanctum.Grate { hot = hot, fire = fire, mid = mid, half = new Vector2(w / 2, len / 2) });
        }
        foreach (int s in new[] { -1, 1 })
        {
            foreach (float d in new[] { 6.5f, 9.3f, 15f, 20.5f }) Cross9(h, "armour-stand-front", new Vector3(h.cx + s * (h.W / 2 - 1.0f), 0, Down(h, d)), s < 0 ? 90f : -90f, 2.5f, true, "armour-stand-side");
            foreach (float d in new[] { 17.7f, 4f }) Piece9(h, "weapon-rack", new Vector3(h.cx + s * (h.W / 2 - 0.35f), 0, Down(h, d)), Looks(s), 3.1f, 0.34f, true); Piece9(h, "anvil", new Vector3(h.cx + s * (h.W / 2 - 1.0f), 0, h.z0 + 1.5f), Quaternion.Euler(0, s < 0 ? 60f : -60f, 0), 1.35f, 0.55f, true);
            foreach (float d in new[] { 4.6f, 9.4f, 14.8f, 19.4f }) Hung9(h, "red-banner", s, Down(h, d), 9.9f, 4.2f); foreach (float d in new[] { 8f, 14f, 20f }) { Vector3 at = new Vector3(h.cx + s * (h.W / 2 - 2.4f), 7.2f, Down(h, d)); Cross9(h, "hanging-chain", at, 20f, 3.9f); }
        }
    }

    // ---------- 3. Saltmere: the flood, and nine stones standing out of it ----------
    static List<Transform> SaltHall(Hall9 h)
    {
        Flat9(h.Tex("water"), h.x0, h.z0 + 2f, h.x1, h.Front, NaveWater, 6f);   // (the sea came in as far as the steps; a strip of dry flags by the door)
        CB("Threshold", h.x0, 0f, h.z0, h.x1, 0.22f, h.z0 + 2f, cFloor, false).GetComponent<Renderer>().enabled = false; Flat9(h.Tex("plain"), h.x0, h.z0, h.x1, h.z0 + 2f, 0.224f, 5f); Plain9(h.Tex("plain"), new Vector3(h.x1, 0, h.z0 + 2f), Vector3.left, Vector3.forward, h.W, 0.224f);
        var stones = new List<Transform>(); float zm = h.z0 + 11.2f; Vector3 size = new Vector3(4f, 0.52f, 4f);
        foreach (var (c, r) in new[] { (-1, 1), (1, 1), (-1, -1), (1, -1), (-1, 0), (1, 0), (0, 1), (0, -1), (0, 0) })   // in the order the water takes them: the corners, then the edges; the middle one never
        {
            Vector3 at = new Vector3(h.cx + c * 6f, 0.06f, zm + r * 6f); var s = Solid("Counting-stone", cata, at, size, Quaternion.identity, cStone); s.isStatic = false; s.GetComponent<Renderer>().enabled = false;
            var p = new GameObject("Painted"); p.transform.SetParent(s.transform, false); p.transform.localScale = new Vector3(1 / size.x, 1 / size.y, 1 / size.z); var b = new Brush(); Laid(b, h.Of("ledger-stone-top"), new Vector3(0, size.y / 2 + 0.003f, 0), Quaternion.Euler(0, c * 90 + r * 180, 0), 4.06f, 4.06f);
            for (int k = 0; k < 4; k++) { Quaternion q = Quaternion.Euler(0, k * 90, 0); Cut(b, h.Of("ledger-stone-side"), q * new Vector3(0, 0, 1.97f) + Vector3.down * size.y / 2, q, 4f, size.y, 0f, back: false); } b.Hang(p.transform, 0, false); stones.Add(s.transform);
        }
        foreach (int s in new[] { -1, 1 })
        {
            foreach (float d in new[] { 5.2f, 10.5f, 20.5f }) { Vector3 at = new Vector3(h.cx + s * (h.W / 2 - 1.0f), 0, Down(h, d)); Cross9(h, "spectral-brazier", at, 45f, 2.9f, true); Lamp9(at + new Vector3(-s * 0.5f, 3f, 0), 3f, 8f, h.lamp); }
            foreach (float d in new[] { 4f, 7.5f, 12.6f, 18.9f, 22.6f }) Cross9(h, "weed-and-shells", new Vector3(h.cx + s * (h.W / 2 - 0.6f), 0.02f, Down(h, d)), d * 31f, 1.9f + 0.4f * Mathf.Sin(d)); foreach (float d in new[] { 3.6f, 9f, 13f, 20.6f }) Hung9(h, "teal-banner", s, Down(h, d), 10f, 4.4f);
        }
        return stones;
    }

    // ---------- 4. Thornwood: six places where the root comes through the floor ----------
    static List<Vector3> ThornHall(Hall9 h)
    {
        var sockets = new List<Vector3>(); foreach (float d in new[] { 21.5f, 14.5f, 7.8f }) foreach (int s in new[] { -1, 1 }) { Vector3 at = new Vector3(h.cx + s * (d == 14.5f ? 9.4f : 8.4f), 0, Down(h, d)); sockets.Add(at); var br = cPaint.At(at + Vector3.up * 0.3f); Laid(br, h.Of("root-top"), at + Vector3.up * 0.03f, Quaternion.Euler(0, d * 40, 0), 3.1f, 3.1f / Its(h.Of("root-top")).aspect); }
        foreach (int s in new[] { -1, 1 })
        {
            foreach (float d in new[] { 1.2f, 9f, 18f + s * 2f, 25.8f }) Post9(h, "log-pillar", new Vector3(h.cx + s * (h.W / 2), 0, Down(h, d)), Looks(s), 0.85f, 11.2f);
            foreach (float d in new[] { 4.3f, 11.6f, 23.4f }) Cross9(h, "thorn-bramble", new Vector3(h.cx + s * (h.W / 2 - 1.3f), 0, Down(h, d)), d * 17f, 1.5f, true); foreach (float d in new[] { 6.4f, 13f, 20.5f, 24.6f }) Cross9(h, "toadstools", new Vector3(h.cx + s * (h.W / 2 - 0.8f), 0, Down(h, d)), d * 53f, 0.95f);
            foreach (float d in new[] { 5.5f, 12.8f, 22.6f }) Hung9(h, "green-banner", s, Down(h, d), 10.4f, 4.5f); Lamp9(new Vector3(h.cx + s * (h.W / 2 - 1.6f), 1.2f, Down(h, 13f)), 1.6f, 6f, new Color(0.6f, 1f, 0.45f));
        }
        return sockets;
    }
    // a root standing up out of its socket, on what the knight cuts
    static void RootBody(Hall9 h, Transform on) { var g = new GameObject("Painted"); g.transform.SetParent(on, false); var b = new Brush(); Cut(b, h.Of("root-front"), Vector3.zero, Quaternion.identity, 2.9f * Its(h.Of("root-front")).aspect, 2.9f, 0f); Cut(b, h.Of("root-side"), Vector3.zero, Quaternion.Euler(0, 90, 0), 2.9f * Its(h.Of("root-side")).aspect, 2.9f, 0f); b.Hang(g.transform, 0, false); var l = Lamp9(on.position + Vector3.up * 0.9f, 2f, 5f, new Color(0.6f, 1f, 0.3f)); l.transform.SetParent(on, true); }

    // ---------- 5. Dusthaven: eight stacks of the town's grain ----------
    static List<Transform> DustHall(Hall9 h)
    {
        var grain = new List<Transform>(); foreach (int s in new[] { -1, 1 })
        {
            foreach (float d in s < 0 ? new[] { 10.6f, 14.6f, 18.6f, 22.8f } : new[] { 8.2f, 13f, 17.8f, 22.6f })
            {
                Vector3 at = new Vector3(h.cx + s * (h.W / 2 - 1.5f), 0, Down(h, d)); var holder = new GameObject("Grain Stack").transform; holder.SetParent(cata, false); holder.position = at; Quaternion q = Looks(s);
                Transform State(string n, System.Action<Brush> paint) { var g = Apart(n, holder, at, paint); g.transform.localPosition = Vector3.zero; return g.transform; }
                var sacks = State("Sacks", b => { cutRim = "sack"; Cut(b, h.Of("grain-stack-front"), q * new Vector3(0, 0, 0.55f), q, 2.5f, 1.75f, 0f, back: false); Cut(b, h.Of("grain-stack-front"), q * new Vector3(0, 0, -0.1f), q, 2.5f, 1.75f, 1.0f); foreach (int e in new[] { -1, 1 }) Cut(b, h.Of("grain-stack-side"), q * new Vector3(e * 1.1f, 0, 0), q * Quaternion.Euler(0, e * 90, 0), 1.15f, 1.7f, 0f); cutRim = null; });
                var cover = Solid("Sacks (cover)", sacks, at + Vector3.up * 0.8f, new Vector3(2.3f, 1.6f, 1.2f), q, cStone); cover.isStatic = false; cover.GetComponent<Renderer>().enabled = false;
                var fire = State("Fire", b => { Cut(b, h.Of("grain-stack-burning"), q * new Vector3(0, 0, 0.62f), q, 2.7f, 2.45f, 0f); Cut(b, h.Of("grain-stack-burning"), Vector3.zero, q * Quaternion.Euler(0, 90, 0), 1.7f, 2.4f, 0f); for (int i = 0; i < 3; i++) FlameCard(b, q * new Vector3((i - 1) * 0.8f, 1.2f, 0.1f), 1.5f); }); Lamp9(at + Vector3.up * 1.8f, 4f, 7f, new Color(1f, 0.6f, 0.25f)).transform.SetParent(fire, true); fire.gameObject.SetActive(false);
                var ash = State("Ash", b => { Cut(b, h.Of("grain-stack-ash"), q * new Vector3(0, 0, 0.3f), q, 2.4f, 1.3f, 0f); Cut(b, h.Of("grain-stack-ash"), Vector3.zero, q * Quaternion.Euler(0, 90, 0), 1.5f, 1.0f, 0f); }); ash.gameObject.SetActive(false); grain.Add(holder);
            }
            foreach (float d in new[] { 4.6f, 11.8f + s * 0.9f, 20.3f }) { Vector3 at = new Vector3(h.cx + s * (h.W / 2 - 0.9f), 0, Down(h, d + (s > 0 ? 0.3f : 0.6f))); Cross9(h, "fire-bowl", at, 45f, 2.1f, true); Lamp9(at + new Vector3(-s * 0.5f, 2.4f, 0), 2.4f, 7f, h.lamp); }
            foreach (float d in new[] { 10.6f, 20.6f }) Hung9(h, "harvest-relief", s, Down(h, d), 7.4f, 3.0f, 0.1f, 0.12f); Piece9(h, "clay-urns", new Vector3(h.cx + s * (h.W / 2 - 1.0f), 0, h.z0 + 1.6f), Quaternion.Euler(0, s < 0 ? 50 : -50, 0), 1.25f, 0.3f, true); Cross9(h, "sand-drift", new Vector3(h.cx + s * 4.6f, 0, h.z0 + 0.9f), 0f, 0.7f);
            Cross9(h, "sand-drift", new Vector3(h.cx + s * (h.W / 2 - 0.8f), 0, Down(h, 1.6f)), 30f, 1.0f);
        }
        { float a = h.z0 + 0.5f, b = h.Front; Runner(cPaint.At(new Vector3(h.cx, 0.1f, (a + b) / 2)), h.Of("carpet"), new Vector3(h.cx, 0.026f, (a + b) / 2), Quaternion.identity, 1.6f, b - a); } return grain;
    }

    // ---------- 6. Crystalpeak: a floor of ice, and a hearth in each long wall ----------
    static void CrystalHall(Hall9 h, LuminarSanctum rule)
    {
        foreach (int s in new[] { -1, 1 })
        {
            Vector3 at = new Vector3(h.cx + s * (h.W / 2 - 0.42f), 0, Down(h, 13.5f)); Quaternion q = Looks(s); float H9 = 5.4f, w = H9 * Its(h.Of("hearth-lit-front")).aspect; { var b = Solid("Hearth", cata, at + Vector3.up * 1.6f, new Vector3(w * 0.95f, 3.2f, 0.9f), q, cStone, cWall); b.GetComponent<Renderer>().enabled = false; }
            var lit = Apart("Hearth (lit)", cata, at, b => Rim9(h.Tex("plain"), () => Cut(b, h.Of("hearth-lit-front"), Vector3.zero, q, w, H9, 0.84f))); Lamp9(at + new Vector3(-s * 1.5f, 1.5f, 0), 5.5f, 9f, new Color(1f, 0.62f, 0.28f)).transform.SetParent(lit.transform, true); var cold = Apart("Hearth (out)", cata, at, b => Rim9(h.Tex("plain"), () => Cut(b, h.Of("hearth-cold"), Vector3.zero, q, w, H9, 0.84f))); cold.SetActive(false);
            rule.hearths.Add(new LuminarSanctum.Hearth { lit = lit, cold = cold, at = at + new Vector3(-s * 1.2f, 0, 0) });
            foreach (float d in s < 0 ? new[] { 3.6f, 18.2f, 23.4f } : new[] { 3.6f, 8.2f, 18.6f, 23.4f }) Piece9(h, "crystal-cluster", new Vector3(h.cx + s * (h.W / 2 - 0.8f), 0, Down(h, d)), Looks(s), 2.9f, 0.5f, true); foreach (float d in new[] { 9.9f, 17f }) { Vector3 c = new Vector3(h.cx + s * (h.W / 2 - 0.9f), 0, Down(h, d)); Cross9(h, "candelabrum", c, 45f, 2.3f); }
            foreach (float d in new[] { 4.5f, 10.4f, 16.6f, 22.6f }) Hung9(h, "blue-banner", s, Down(h, d), 11.4f, 4.6f); foreach (float d in new[] { 2.6f, 13.5f, 19.6f, 25f }) Hung9(h, "wall-icicles", s, Down(h, d), 12.6f, 3.4f, 0.3f, 0.3f);
        }
        for (int i = 0; i < 7; i++)
        {
            var mark = GameObject.CreatePrimitive(PrimitiveType.Cylinder); mark.name = "Where an icicle falls"; Object.DestroyImmediate(mark.GetComponent<Collider>()); mark.GetComponent<Renderer>().sharedMaterial = Glow("Icicle Mark", new Color(0.92f, 0.97f, 1f), 0.9f); mark.transform.SetParent(cata, false); mark.transform.localScale = new Vector3(2.4f, 0.01f, 2.4f); mark.SetActive(false);
            var ice = Apart("Falling Icicle", cata, new Vector3(0, 20f, 0), b => { for (int k = 0; k < 2; k++) Cut(b, h.Of("falling-icicle"), Vector3.zero, Quaternion.Euler(0, k * 90, 0), 2.6f * Its(h.Of("falling-icicle")).aspect, 2.6f, 0f); }); ice.SetActive(false); rule.icicles.Add(new LuminarSanctum.Icicle { mark = mark.transform, ice = ice.transform });
        }
    }

    // ---------- 7. Ashfield: the roof half gone, burnt beams against the walls; a pyre comes up where he struck from, and its scar stays ----------
    static void AshHall(Hall9 h, LuminarSanctum rule)
    {
        foreach (int s in new[] { -1, 1 })
        {
            foreach (float d in new[] { 3.4f, 8.6f, 18.2f, 23f }) { Vector3 at = new Vector3(h.cx + s * (h.W / 2 - 0.85f), 0, Down(h, d)); Cut(cPaint.At(at + Vector3.up * 2.5f), h.Of("fallen-beam"), at, Looks(s) * Quaternion.Euler(-9f, 0, 0), 5.6f * Its(h.Of("fallen-beam")).aspect, 5.6f, 0.3f); var b = Solid("Burnt Beam", cata, at + Vector3.up, new Vector3(0.9f, 2f, 1.6f), Quaternion.identity, cStone, cWall); b.GetComponent<Renderer>().enabled = false; }
            foreach (float d in new[] { 6f, 20.6f }) Piece9(h, "charred-pew", new Vector3(h.cx + s * (h.W / 2 - 0.9f), 0, Down(h, d)), Looks(s), 1.45f, 0.5f, true); foreach (float d in new[] { 11f, 25.6f }) Cross9(h, "rubble-pile", new Vector3(h.cx + s * (h.W / 2 - 1.3f), 0, Down(h, d)), 90f + s * 20f, 1.7f, true);
            foreach (float d in new[] { 5.8f, 11f, 16.6f, 21.4f }) Hung9(h, "torn-banner", s, Down(h, d), 10.8f, 4.4f); foreach (float d in new[] { 4.9f, 9.8f, 16.2f, 21.9f }) Hung9(h, "wall-torch", s, Down(h, d), 5.1f, 1.7f, 0.32f, 0.1f);
        }
        for (int i = 0; i < 14; i++)
        {
            var scar = Apart("Scar", cata, Vector3.zero, b => Laid(b, h.Of("scorch-scar"), Vector3.up * (0.03f + i * 0.0008f), Quaternion.Euler(0, i * 77f, 0), 2.5f, 2.5f)); scar.SetActive(false);
            var fire = Apart("Pyre", cata, Vector3.zero, b => { for (int k = 0; k < 2; k++) Cut(b, h.Of("pyre"), Vector3.zero, Quaternion.Euler(0, k * 90, 0), 3.2f * Its(h.Of("pyre")).aspect, 3.2f, 0f); }); Lamp9(Vector3.up * 1.6f, 4.5f, 8f, new Color(1f, 0.55f, 0.2f)).transform.SetParent(fire.transform, false); fire.SetActive(false); rule.pyres.Add(new LuminarSanctum.Pyre { fire = fire.transform, scar = scar.transform });
        }
        for (int i = 0; i < 3; i++) rule.grates.Add(Rift9("Line of fire", 1.5f, 15f, b => { for (int k = 0; k < 3; k++) Laid(b, h.Of("lava-crack"), new Vector3(0, 0.035f, (k - 1) * 5f), Quaternion.Euler(0, k * 180, 0), 2.2f, 5.1f); }, b => { for (int k = 0; k < 11; k++) FlameCard(b, new Vector3((k % 3 - 1) * 0.35f, 0, (k - 5) * 1.35f), 1.9f + 0.5f * (k % 2)); }, new Color(1f, 0.5f, 0.2f)));
    }
    // a line that warns and then goes off: where the room says, or (roams) through wherever he's standing
    static LuminarSanctum.Grate Rift9(string name, float w, float len, System.Action<Brush> warn, System.Action<Brush> burst, Color c, bool roams = true, Vector3 at = default)
    {
        var hot = Apart(name + " (coming)", cata, at, warn); var fire = Apart(name, cata, at, burst); foreach (float z in new[] { -0.3f, 0.3f }) { var l = Lamp9(new Vector3(0, 1.4f, z * len), 5f, 9f, c); l.transform.SetParent(fire.transform, false); l.transform.localPosition = new Vector3(0, 1.4f, z * len); } hot.SetActive(false); fire.SetActive(false); return new LuminarSanctum.Grate { hot = hot, fire = fire, mid = at, half = new Vector2(w / 2, len / 2), roams = roams };
    }

    // ---------- 8. Stormgate: the townsfolk along the walls, and the drains that carry the lightning ----------
    static void StormHall(Hall9 h, LuminarSanctum rule)
    {
        foreach (int s in new[] { -1, 1 })
        {
            foreach (float d in new[] { 6.9f, 14.9f, 23.9f })
            {
                Vector3 at = new Vector3(h.cx + s * 11.5f, 0, Down(h, d)); { var br = cPaint.At(at + Vector3.up * 0.6f); Cut(br, h.Of("townsfolk-front"), at, Looks(s), 1.25f * Its(h.Of("townsfolk-front")).aspect, 1.25f, 0.08f); } var b = Solid("Townsfolk", cata, at + Vector3.up * 0.55f, new Vector3(0.7f, 1.1f, 1.2f), Quaternion.identity, cStone, cWall); b.GetComponent<Renderer>().enabled = false;
                var warn = Apart("Light gathering over them", cata, at, q => { for (int k = 0; k < 20; k++) { float a = k * Mathf.PI / 10f, e = a + Mathf.PI / 10f; Vector3 P(float w, float r) => new Vector3(Mathf.Sin(w) * r, 0.03f, Mathf.Cos(w) * r); q.Quad("gold", P(a, 2.3f), P(a, 2.5f), P(e, 2.5f), P(e, 2.3f), new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0), Vector3.up); } }); Lamp9(at + Vector3.up * 3f, 5f, 7f, new Color(0.7f, 0.85f, 1f)).transform.SetParent(warn.transform, true); warn.SetActive(false); rule.folk.Add(new LuminarSanctum.Folk { at = at, warn = warn });
            }
            { float a = Down(h, 28f), b = h.Front - 0.4f; Vector3 mid = new Vector3(h.cx + s * 9.3f, 0, (a + b) / 2); int n = 9; for (int k = 0; k < n; k++) Laid(cPaint.At(new Vector3(mid.x, 0.1f, a + (b - a) * (k + 0.5f) / n)), h.Of("copper-drain"), new Vector3(mid.x, 0.03f, a + (b - a) * (k + 0.5f) / n), Quaternion.identity, 0.62f, (b - a) / n); Material arc = Glow("Drain Lightning", new Color(0.66f, 0.85f, 1f), 3f);
              var g = Rift9("The drain, live", 1.0f, b - a, q => q.Card("gold", Vector3.up * 0.034f, Vector3.up, 0.34f, b - a, Vector3.forward), q => { }, new Color(0.65f, 0.82f, 1f), false, mid); for (int k = 0; k < 14; k++) { var z = Solid("Arc", g.fire.transform, g.fire.transform.position + new Vector3((k % 2 - 0.5f) * 0.3f, 0.35f + 0.3f * (k % 3), (b - a) * ((k + 0.5f) / 14f - 0.5f)), new Vector3(0.05f, 0.05f, 2.0f), Quaternion.Euler(k % 2 == 0 ? 24 : -24, k % 3 * 12 - 12, 0), arc); Object.DestroyImmediate(z.GetComponent<Collider>()); z.isStatic = false; } rule.grates.Add(g); }
            foreach (float d in new[] { 3.4f, 10.9f, 20.9f - (s < 0 ? -1.4f : 0f), 27.6f }) { Cross9(h, "cracked-column", new Vector3(h.cx + s * (h.W / 2 - 0.9f), 0, Down(h, d)), 45f, 6.2f, true); } foreach (float d in new[] { 5.2f, 25.9f }) Cross9(h, "flower-urn", new Vector3(h.cx + s * (h.W / 2 - 1.0f), 0, Down(h, d)), 45f, 2.1f, true);
            foreach (float d in new[] { 9.2f, 17f - s * 0.6f }) Piece9(h, "guardian-statue", new Vector3(h.cx + s * (h.W / 2 - 0.55f), 0, Down(h, d)), Looks(s), 4.2f, 0.7f, true); foreach (float d in new[] { 12.6f, 22f }) Cross9(h, "candelabrum", new Vector3(h.cx + s * (h.W / 2 - 0.9f), 0, Down(h, d)), 45f, 2.4f); foreach (float d in new[] { 7f, 12.8f, 23.8f }) Hung9(h, "blue-banner", s, Down(h, d), 12.6f, 5f);
        }
        // the great star in the floor, twelve metres across
        { Vector3 c = new Vector3(h.cx, 0.026f, h.z0 + 15f); for (int k = 0; k < 48; k++) { float a = k * Mathf.PI / 24f, e = a + Mathf.PI / 24f; Vector3 P(float w, float r) => c + new Vector3(Mathf.Sin(w) * r, 0, Mathf.Cos(w) * r); cPaint.At(P(a, 5f)).Quad("gold", P(a, 5.8f), P(a, 6f), P(e, 6f), P(e, 5.8f), new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0), Vector3.up); } for (int k = 0; k < 8; k++) { Quaternion q = Quaternion.Euler(0, k * 45, 0); float r = k % 2 == 0 ? 5.8f : 4f; Vector3 tip = c + q * new Vector3(0, 0.002f, r); foreach (int s in new[] { -1, 1 }) cPaint.At(c + q * Vector3.forward * 2).Quad("gold", c + Vector3.up * 0.002f, tip, tip, c + q * new Vector3(s * 0.55f, 0.002f, 0.95f), new Vector2(0, 0), new Vector2(0, 1), new Vector2(0.2f, 1), new Vector2(s > 0 ? 1 : 0.6f, 0), Vector3.up); } }
    }

    // ---------- 9. Shadowmere: six tall mirrors ----------
    static void ShadowHall(Hall9 h, LuminarSanctum rule)
    {
        foreach (int s in new[] { -1, 1 })
        {
            foreach (float d in new[] { 6.6f, 10.2f, 20f })
            {
                Vector3 at = new Vector3(h.cx + s * (h.W / 2 - 0.35f), 0, Down(h, d)); Quaternion q = Looks(s); const float H9 = 5f; float w = H9 * Its(h.Of("mirror-empty")).aspect; Piece9(h, "mirror-empty", at, q, H9, 0.36f, true, false); var on = Apart("Something in the glass", cata, at + q * Vector3.forward * 0.2f, b => Cut(b, h.Of("mirror-reflection"), Vector3.zero, q, w, H9, 0f, back: false)); on.SetActive(false); rule.mirrors.Add(on);
            }
            foreach (float d in new[] { 3.6f, 24.6f }) Piece9(h, "kneeling-statue", new Vector3(h.cx + s * (h.W / 2 - 1.1f), 0, Down(h, d)), Looks(s), 3.3f, 0.9f, true); foreach (float d in new[] { 8.4f, 16.6f + s * 0.6f, 22.2f }) { Hung9(h, "violet-brazier", s, Down(h, d), 4.9f, 1.9f, 0.3f, 0.1f); }
            foreach (float d in new[] { 6.6f, 20f }) Hung9(h, "purple-banner", s, Down(h, d), 11.4f, 4.6f); foreach (float d in new[] { 2.2f, 10.4f, 16.9f, 23.4f }) Hung9(h, "black-drape", s, Down(h, d), 12f, 5.6f, 0.12f);
        }
        Material blade = Glow("Blade of Shadow", new Color(0.36f, 0.22f, 0.62f), 1.6f), warn = Glow("Shadow Line", new Color(0.42f, 0.20f, 0.70f), 0.8f); for (int i = 0; i < 3; i++)
        {
            var g = Rift9("Blades of shadow", 1.3f, 14f, b => { }, b => { }, new Color(0.6f, 0.4f, 1f)); { var z = Solid("Line", g.hot.transform, Vector3.up * 0.03f, new Vector3(1.2f, 0.02f, 14f), Quaternion.identity, warn); Object.DestroyImmediate(z.GetComponent<Collider>()); z.isStatic = false; }
            for (int k = 0; k < 13; k++) { var z = Solid("Blade", g.fire.transform, new Vector3((k % 3 - 1) * 0.3f, 0.95f, (k - 6) * 1.06f), new Vector3(0.06f, 2.3f, 0.34f), Quaternion.Euler(k % 2 == 0 ? 10 : -10, k * 37, (k % 3 - 1) * 12), blade); Object.DestroyImmediate(z.GetComponent<Collider>()); z.isStatic = false; } rule.grates.Add(g);
        }
    }

    // ---------- 10. Hellgate: the cathedral open to the void ----------
    static void HellHall(Hall9 h)
    {
        foreach (int s in new[] { -1, 1 })
        {
            foreach (float d in new[] { 4f, 11.6f, 19f, 26.5f }) { Vector3 at = new Vector3(h.cx + s * (h.W / 2 - 1.1f), 0, Down(h, d)); Cross9(h, "skull-brazier", at, 45f, 3f, true); Lamp9(at + new Vector3(-s * 0.6f, 3f, 0), 3f, 8f, new Color(1f, 0.5f, 0.95f)); }
            foreach (float d in new[] { 7.6f, 23f }) Cross9(h, "broken-spire", new Vector3(h.cx + s * (h.W / 2 - 1.1f), 0, Down(h, d)), 45f, 6.6f, true); foreach (float d in new[] { 2f, 9.6f, 21f, 28.4f }) Cross9(h, "obsidian-shards", new Vector3(h.cx + s * (h.W / 2 - 1.4f), 0, Down(h, d)), d * 29f, 2.4f, true);
            foreach (float d in new[] { 5.6f, 13.1f - s * 1.6f, 20.5f, 25.6f }) Hung9(h, "purple-banner", s, Down(h, d), 13f, 5f); foreach (float d in new[] { 8f, 16f, 23f }) Cross9(h, "floating-rock", new Vector3(h.cx + s * (5f + Mathf.Sin(d) * 2.5f), 9.5f + Mathf.Cos(d * 2f) * 1.2f, Down(h, d)), d * 41f, 2.6f);
        }
    }
    static void VoidFace(Hall9 h, Transform pool, float across)   // his picture of a void, on the flat disc the fight moves about
    {
        pool.localScale = new Vector3(across, 0.01f, across); var r = pool.GetComponent<Renderer>(); if (r != null) r.enabled = false; var g = new GameObject("Painted"); g.transform.SetParent(pool, false); g.transform.localScale = new Vector3(1 / across, 100f, 1 / across); var b = new Brush(); Laid(b, h.Of("void-open"), Vector3.up * 0.02f, Quaternion.identity, across * 1.25f, across * 1.25f); b.Hang(g.transform, 0, false);
    }

    // ---------- 11. The Throne Hall: its floor is squares, and fourteen of them fall ----------
    static (List<GameObject> two, List<GameObject> three) ThroneHall(Hall9 h, Material glow)
    {
        var two = new List<GameObject>(); var three = new List<GameObject>(); const float R = 1.05f; var holes = new List<(Vector2 c, int ph)>(); void Pair(float x, float d, int ph) { holes.Add((new Vector2(h.cx + x, Down(h, d)), ph)); if (x > 0) holes.Add((new Vector2(h.cx - x, Down(h, d)), ph)); }
        Pair(7f, 14.35f, 2); Pair(0, 24.05f, 2); Pair(3.5f, 33.7f, 2); Pair(2.35f, 9.6f, 3); Pair(0, 18.2f, 3); Pair(8.2f, 24.05f, 3); Pair(11.7f, 26.4f, 3); Pair(5.85f, 29.8f, 3);
        string tex = h.Tex("floor"); var Z = new SortedSet<float> { h.z0, h.z1 }; foreach (var q in holes) { Z.Add(q.c.y - R); Z.Add(q.c.y + R); } var zs = new List<float>(Z); var fall2 = new GameObject("Floor that falls at phase 2").transform; fall2.SetParent(cata, false); var fall3 = new GameObject("Floor that falls at phase 3").transform; fall3.SetParent(cata, false);
        for (int i = 0; i + 1 < zs.Count; i++)   // what stays, in strips from wall to wall, left out where a square is
        {
            float a = zs[i], b = zs[i + 1], m = (a + b) / 2, x = h.x0; if (b - a < 0.01f) continue; var cut = holes.FindAll(q => Mathf.Abs(q.c.y - m) < R); cut.Sort((p, q) => p.c.x.CompareTo(q.c.x)); void Strip(float l, float r) { if (r - l < 0.02f) return; CB("Throne Hall Floor", l, -0.6f, a, r, 0f, b, cFloor).GetComponent<Renderer>().enabled = false; Flat9(tex, l, a, r, b, 0.012f, h.flag); }
            foreach (var q in cut) { Strip(x, q.c.x - R); x = q.c.x + R; } Strip(x, h.x1);
        }
        foreach (var (c, ph) in holes)
        {
            var tile = CB("Cracked Square", c.x - R, -0.6f, c.y - R, c.x + R, 0f, c.y + R, cFloor); tile.transform.SetParent(ph == 2 ? fall2 : fall3, true); tile.isStatic = false; tile.GetComponent<Renderer>().enabled = false; Vector3 s = tile.transform.localScale; var g = new GameObject("Painted"); g.transform.SetParent(tile.transform, false); g.transform.localScale = new Vector3(1 / s.x, 1 / s.y, 1 / s.z);
            var br = new Brush(); br.Tiled(tex, Vector3.zero, new Vector3(2 * R - 0.05f, 0.62f, 2 * R - 0.05f), Quaternion.identity, 3.1f, 3.1f); Laid(br, h.Of("chasm"), new Vector3(0, 0.318f, 0), Quaternion.Euler(0, c.x * 50, 0), 0.9f, 0.9f); br.Hang(g.transform, 0, false); (ph == 2 ? two : three).Add(tile);
            foreach (var (o, r, n) in new[] { (new Vector3(-R, 0, -R), Vector3.forward, Vector3.right), (new Vector3(R, 0, R), Vector3.back, Vector3.left), (new Vector3(R, 0, -R), Vector3.left, Vector3.forward), (new Vector3(-R, 0, R), Vector3.right, Vector3.back) }) Plain9(h.Tex("plain"), new Vector3(c.x, -0.62f, c.y) + o, r, n, 2 * R, 0.63f);   // the broken edge
        }
        CB("The Chasm's Floor", h.x0, -9f, h.z0, h.x1, -8f, h.z1, cDark); { var far = Solid("The Glow far down", cata, new Vector3(h.cx, -7.95f, (h.z0 + h.z1) / 2), new Vector3(h.W - 0.4f, 0.04f, h.D - 0.4f), Quaternion.identity, glow); Object.DestroyImmediate(far.GetComponent<Collider>()); }
        CB("Chasm Wall W", h.x0 - 0.5f, -9f, h.z0, h.x0, 0f, h.z1, cStone); CB("Chasm Wall E", h.x1, -9f, h.z0, h.x1 + 0.5f, 0f, h.z1, cStone); CB("Chasm Wall N", h.x0 - 0.5f, -9f, h.z1, h.x1 + 0.5f, 0f, h.z1 + 0.5f, cStone); CB("Chasm Wall S", h.x0 - 0.5f, -9f, h.z0 - 0.5f, h.x1 + 0.5f, 0f, h.z0, cStone);
        foreach (int s in new[] { -1, 1 })
        {
            foreach (float d in new[] { 11.5f, 29.5f }) { Cross9(h, "broken-pillar-front", new Vector3(h.cx + s * 12.3f, 0, Down(h, d)), 45f, 6.4f, false, "broken-pillar-side"); var b = Solid("Broken Pillar", cata, new Vector3(h.cx + s * 12.3f, 3f, Down(h, d)), new Vector3(1.6f, 6f, 1.6f), Quaternion.identity, cStone, cWall); b.GetComponent<Renderer>().enabled = false; }
            foreach (float d in new[] { 8.8f, 16f, 25f, 35.4f }) { Vector3 at = new Vector3(h.cx + s * (h.W / 2 - 1.0f), 0, Down(h, d)); Cross9(h, "horned-brazier", at, 45f, 2.9f, true); Lamp9(at + new Vector3(-s * 0.6f, 3f, 0), 4f, 9f, h.lamp); }
            foreach (float d in new[] { 6.7f, 13.4f, 20.4f, 27.4f, 33.9f }) Hung9(h, "demon-banner", s, Down(h, d), 15.4f, 5.6f); foreach (float d in new[] { 10f, 17f, 24f, 31f }) Hung9(h, "anchored-chain", s, Down(h, d), 12f, 3.4f, 0.14f, 0.1f);
        }
        return (two, three);
    }
}
