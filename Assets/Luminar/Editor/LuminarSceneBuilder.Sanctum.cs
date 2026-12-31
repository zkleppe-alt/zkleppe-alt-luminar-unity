using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Hearthvale's sanctum, until the artist's own is ready (Zak, Dec 31: "Can we place a stand in so I can see the size and how it plays?"): the room of the 2D game, Aiden's library
// gone dark, over the same floor the fight has always had: 19.5 m across, 13.5 m deep and 10 m to the crown of its vault; shelves to the ceiling, the red carpet, six candles each over its open book, and the tall window he's bound before. The floor plan's own blocks stay as what he bumps
// into, unseen; everything seen is laid here, so when the artist's hall comes this one file goes. All in metres: the floor's middle is (10.5, -7.5), the altar to the north (+z).
public static partial class LuminarSceneBuilder
{
    const float HallHigh = 10f, HallWay = 3.6f;
    static LuminarPageLamp[] StandInSanctum(Transform level, GameObject gate, int wallLayer)
    {
        const float x0 = 0.75f, x1 = 20.25f, z0 = -14.25f, z1 = -0.75f, cx = 10.5f, cz = -7.5f, ex0 = 8.25f, ex1 = 12.75f, ez0 = -18.75f, ez1 = -15.75f, gx0 = 9.75f, gx1 = 11.25f, D9 = caseDeep;   // the shelves stand back in the walls, their fronts where he's stopped
        const float X0 = x0 - D9, X1 = x1 + D9, Z1 = z1 + D9; float mx = (X0 + X1) / 2, mz = (z0 + Z1) / 2;
        var hall = new GameObject("Stand-in hall").transform; var keep = cata; cata = hall; cPaint = new Patches(); cSolid = new List<Bounds>(); var lamps = new List<LuminarPageLamp>();

        // the plan's blocks: walls felt and not seen; its six stands are the six candles; the box chest goes
        for (int i = level.childCount - 1; i >= 0; i--)
        {
            Transform k = level.GetChild(i); var r = k.GetComponent<Renderer>(); if (r != null) r.enabled = false; if (k.name == "Chest 2,2") { Object.DestroyImmediate(k.gameObject); continue; }
            if (k.name.StartsWith("Stand ", System.StringComparison.Ordinal)) { Vector3 foot = new Vector3(k.position.x, 0.012f, k.position.z); k.position = foot + Vector3.up * 0.7f; k.localScale = new Vector3(0.55f, 1.4f, 0.55f); lamps.Add(BookStand(foot)); }
        }
        void Block(string n, Vector3 c, Vector3 s) { var b = Solid(n, hall, c, s, Quaternion.identity, Mat("Wall", new Color(0.42f, 0.36f, 0.40f)), wallLayer); b.GetComponent<Renderer>().enabled = false; }
        float up = HallHigh - HallWay, um = HallWay + up / 2; Block("Upper Wall S", new Vector3(cx, um, z0 - 0.75f), new Vector3(22.5f, up, 1.5f)); Block("Upper Wall N", new Vector3(cx, um, z1 + 0.75f), new Vector3(22.5f, up, 1.5f)); Block("Upper Wall W", new Vector3(x0 - 0.75f, um, cz), new Vector3(1.5f, up, 16.5f)); Block("Upper Wall E", new Vector3(x1 + 0.75f, um, cz), new Vector3(1.5f, up, 16.5f));
        Block("Roof", new Vector3(cx, HallHigh + 0.25f, cz), new Vector3(22.5f, 0.5f, 16.5f)); Block("Stair-head Roof", new Vector3(cx, HallWay + 0.25f, (ez0 + ez1) / 2 - 0.75f), new Vector3(7.5f, 0.5f, 4.5f));

        // what's seen: one face at a time, looking inward
        void Face(string tex, Vector3 mid, Vector3 n, float w, float h, List<Rect> holes = null, float tile = 3f) { Vector3 u = n.y != 0 ? Vector3.forward : Vector3.up; Wall9(tex, mid, n, Vector3.Cross(n, u), u, w, h, tile, holes); }
        Face("floor2", new Vector3(mx, 0.012f, mz), Vector3.up, X1 - X0, Z1 - z0, null, 2.6f); Face("cryptfloor", new Vector3(cx, 0.012f, (ez0 + ez1) / 2), Vector3.up, ex1 - ex0, ez1 - ez0); Face("cryptfloor", new Vector3(cx, 0.012f, -15f), Vector3.up, 1.5f, 1.5f);
        var way = new List<Rect> { new Rect(-gx1, 0, gx1 - gx0, HallWay) }; var wayBack = new List<Rect> { new Rect(gx0, 0, gx1 - gx0, HallWay) };
        Face("boardwall", new Vector3(mx, HallHigh / 2, z0), Vector3.forward, X1 - X0, HallHigh, way); Face("boardwall", new Vector3(mx, HallHigh / 2, Z1), Vector3.back, X1 - X0, HallHigh); Face("boardwall", new Vector3(X0, HallHigh / 2, mz), Vector3.right, Z1 - z0, HallHigh); Face("boardwall", new Vector3(X1, HallHigh / 2, mz), Vector3.left, Z1 - z0, HallHigh);
        Face("stone", new Vector3(cx, HallWay / 2, ez0), Vector3.forward, ex1 - ex0, HallWay); Face("stone", new Vector3(cx, HallWay / 2, ez1), Vector3.back, ex1 - ex0, HallWay, wayBack); Face("stone", new Vector3(ex0, HallWay / 2, (ez0 + ez1) / 2), Vector3.right, ez1 - ez0, HallWay); Face("stone", new Vector3(ex1, HallWay / 2, (ez0 + ez1) / 2), Vector3.left, ez1 - ez0, HallWay);
        Face("cryptvault", new Vector3(cx, HallWay - 0.01f, (ez0 + ez1) / 2), Vector3.down, ex1 - ex0, ez1 - ez0); Face("cstone", new Vector3(gx0, HallWay / 2, -15f), Vector3.right, 1.5f, HallWay, null, 1.7f); Face("cstone", new Vector3(gx1, HallWay / 2, -15f), Vector3.left, 1.5f, HallWay, null, 1.7f); Face("cstone", new Vector3(cx, HallWay - 0.01f, -15f), Vector3.down, 1.5f, 1.5f, null, 1.7f);
        Vaulted(new Shell { name = "Hearthvale's sanctum", x0 = X0, x1 = X1, z0 = z0, z1 = Z1, y = 0f, h = HallHigh, skip = "", gaps = new Gap[0], ceiling = true }); Face("cryptvault", new Vector3(mx, HallHigh - 0.01f, mz), Vector3.down, X1 - X0, Z1 - z0);
        Archway(new Vector3(cx, 0, z0), Vector3.forward, 1.5f, HallWay, 0.09f); Archway(new Vector3(cx, 0, ez1), Vector3.back, 1.5f, HallWay, 0.09f);

        // the shelves, three high, all round but where the door is and where he hangs
        int tiers = Mathf.Max(1, Mathf.FloorToInt(7.6f / caseHigh)); const float niche = 2.6f;
        void Row(Vector3 a, Vector3 b, Vector3 face, float seed) { float L = (b - a).magnitude; int n = Mathf.Max(1, Mathf.RoundToInt(L / 1.9f)); Vector3 step = (b - a) / n; for (int t = 0; t < tiers; t++) for (int i = 0; i < n; i++) { Vector3 at = a + step * (i + 0.5f) + Vector3.up * (t * caseHigh + 0.012f); CasePaint(cPaint.At(at + Vector3.up + face * 0.2f), at, face, L / n, seed + i * 1.7f + t * 5.3f); } }
        Row(new Vector3(X0, 0, Z1), new Vector3(cx - niche / 2, 0, Z1), Vector3.back, 1f); Row(new Vector3(cx + niche / 2, 0, Z1), new Vector3(X1, 0, Z1), Vector3.back, 2f); Row(new Vector3(X0, 0, z0), new Vector3(X0, 0, z1), Vector3.right, 3f); Row(new Vector3(X1, 0, z0), new Vector3(X1, 0, z1), Vector3.left, 4f);

        // the tall window he's bound before: violet panes in iron, a step under it
        {
            const float wh = 6.6f; Vector3 pane = new Vector3(cx, wh / 2, Z1 - 0.02f); var g = Solid("Violet Panes", hall, pane, new Vector3(niche - 0.3f, wh, 0.03f), Quaternion.identity, Glow("Library Window", new Color(0.21f, 0.18f, 0.40f), 0.55f)); Object.DestroyImmediate(g.GetComponent<Collider>());
            var br = cPaint.At(pane - Vector3.forward * 0.2f); for (int i = 1; i < 4; i++) br.Tiled("cryptiron", new Vector3(cx - niche / 2 + niche * i / 4f, wh / 2, Z1 - 0.05f), new Vector3(0.045f, wh, 0.05f), Quaternion.identity, 1f, 1f); for (float y = 0.75f; y < wh; y += 0.75f) br.Tiled("cryptiron", new Vector3(cx, y, Z1 - 0.05f), new Vector3(niche, 0.045f, 0.05f), Quaternion.identity, 1f, 1f);
            foreach (float s in new[] { -1f, 1f }) br.Wood("beam", new Vector3(cx + s * (niche / 2 - 0.02f), wh / 2, z1 + D9 / 2), new Vector3(0.22f, wh, D9 + 0.08f), Quaternion.identity); Archway(new Vector3(cx, 0, Z1 - 0.1f), Vector3.back, niche - 0.24f, wh, 0.09f); br.Wood("beam", new Vector3(cx, 0.09f, z1 + D9 / 2), new Vector3(niche, 0.18f, D9), Quaternion.identity);
            Lamp9(new Vector3(cx, 3.6f, z1 - 1.3f), 3.4f, 9f, new Color(0.56f, 0.50f, 0.95f));
        }
        // the carpet: a gold edge round red, laid between the candles
        cPaint.At(new Vector3(cx, 0.1f, cz)).Card("rugA", new Vector3(cx, 0.024f, cz), Vector3.up, 9.6f, 6.6f, Vector3.forward);
        foreach (float s in new[] { -1f, 1f }) { Vector3 at = new Vector3(s < 0 ? ex0 : ex1, 2.4f, -17.2f), n = Vector3.right * -s; var br = cPaint.At(at + n * 0.1f); br.Tiled("cryptiron", at + n * 0.03f, new Vector3(0.05f, 0.42f, 0.16f), Quaternion.identity, 1f, 1f, true); br.Beam("cryptiron", at + n * 0.04f - Vector3.up * 0.12f, at + n * 0.26f, 0.045f, 0.045f, Vector3.forward); br.Turned("cryptiron", at + n * 0.26f, Quaternion.identity, new[] { -0.06f, 0f, 0.1f, 0.14f }, new[] { 0.03f, 0.08f, 0.13f, 0.12f }, 9, 2f); FlameCard(br, at + n * 0.26f + Vector3.up * 0.1f, 0.42f); Lamp9(at + n * 0.6f + Vector3.up * 0.35f, 3.4f, 9f, new Color(1f, 0.72f, 0.42f)); }

        // the gate: the same block to walk into, a painted door to look at
        if (gate != null) { var r = gate.GetComponent<Renderer>(); if (r != null) r.enabled = false; Vector3 s = gate.transform.localScale; var leaf = new GameObject("Painted"); leaf.transform.SetParent(gate.transform, false); leaf.transform.localScale = new Vector3(1 / s.x, 1 / s.y, 1 / s.z); var br = new Brush(); DoorLeaf(br, Vector3.zero, new Vector3(1.5f, HallWay, 0.18f), true, 0f, 1f); br.Hang(leaf.transform, 0, false); }

        // the light of the place: no sky, no sun
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.115f, 0.10f, 0.145f); RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential; RenderSettings.fogDensity = 0.010f; RenderSettings.fogColor = new Color(0.03f, 0.022f, 0.045f);
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) l.gameObject.SetActive(false); var cam = Camera.main; if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.03f, 0.022f, 0.045f); }
        if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset urp && urp.maxAdditionalLightsCount < 8) { urp.maxAdditionalLightsCount = 8; EditorUtility.SetDirty(urp); }
        cPaint.Hang(hall); cata = keep; return lamps.ToArray();
    }
    // one of the six: a turned post, two books open back to back, and a tall candle over them that lights its own round of floor
    static LuminarPageLamp BookStand(Vector3 foot)
    {
        var br = cPaint.At(foot + Vector3.up); br.Turned("oak", foot, Quaternion.identity, new[] { 0f, 0.05f, 0.10f, 0.16f, 0.6f, 1.0f, 1.12f }, new[] { 0.30f, 0.30f, 0.20f, 0.07f, 0.05f, 0.065f, 0.10f }, 10, 1f);
        foreach (float s in new[] { -1f, 1f }) { Quaternion q = Quaternion.Euler(s * -32f, 0, 0); Vector3 c = foot + new Vector3(0, 1.20f, s * -0.19f); br.Wood("oak", c, new Vector3(0.62f, 0.035f, 0.42f), q); br.Card("cryptpage", c + q * Vector3.up * 0.045f, q * Vector3.up, 0.54f, 0.36f, q * new Vector3(0, 0, s)); }
        br.Turned("candle", foot + Vector3.up * 1.28f, Quaternion.identity, new[] { 0f, 0.02f, 0.40f, 0.42f }, new[] { 0.066f, 0.045f, 0.043f, 0.03f }, 8, 1f); br.Disc("candle", foot + Vector3.up * 1.70f, Vector3.up, Vector3.forward, 0.032f, 8, new Vector2(0.3f, 0.7f), new Vector2(0.08f, 0.05f));
        // its flame and its light are its own, for the Imp to snuff
        var on = new GameObject("Page lamp").AddComponent<LuminarPageLamp>(); on.transform.SetParent(cata, false); on.transform.position = foot; var fl = new GameObject("Flame").transform; fl.SetParent(on.transform, false); fl.localPosition = Vector3.up * 1.70f; var fb = new Brush(); FlameCard(fb, Vector3.zero, 0.24f); fb.Hang(fl, 0, false); on.flame = fl.gameObject; on.glow = Lamp9(foot + Vector3.up * 2.25f, 5.2f, 6.8f, new Color(1f, 0.78f, 0.48f)); return on;
    }
    static Light Lamp9(Vector3 at, float strength, float range, Color c) { var li = new GameObject("Hall Light").AddComponent<Light>(); li.transform.SetParent(cata, false); li.transform.position = at; li.type = LightType.Point; li.range = range; li.intensity = strength; li.color = c; li.shadows = LightShadows.None; return li; }
}
