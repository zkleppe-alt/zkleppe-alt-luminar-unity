using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// The insides of Hearthvale's chapel, inn and mill, set out from the artist's pieces and to match his pictures of each room (batches 7 to 9). See Things.cs for how a picture is made solid.
public static partial class LuminarSceneBuilder
{
    // ---------- the chapel ----------
    static bool PaintNave(Brush br, string nm, string mat, Vector3 c0, Vector3 s, Quaternion q, HashSet<string> once)
    {
        Quaternion no = Quaternion.identity, west = Quaternion.Euler(0, 180, 0); float A(string n) => Its(n).aspect; Vector3 foot = c0 + Vector3.down * (s.y / 2);
        switch (nm)
        {
            case "Nave Floor": case "Tower Floor": case "Sanctuary Step": br.Tiled("chapelfloor", c0, s, q, 3.4f, 3.4f); return true;
            case "Ceiling": br.Tiled("ceilboards", c0, s, q, 2.4f, 2.4f, true); return true;
            case "Tie Beam": br.Wood("ceilbeam", c0, s, q, 2.4f, 0.32f); return true;
            case "Aisle Runner": Runner(br, "aisle-runner", c0 + Vector3.up * (s.y / 2 + 0.004f), no, s.x, s.z); return true;
            case "Pew Seat":
                {   // two of his pews side by side make one: the front board, the seat, the back with its rail, an end to each
                    float w = s.x / 2 + 0.03f, h = 1.10f; Vector3 b = new Vector3(c0.x, 0, c0.z); foreach (int e in new[] { -1, 1 }) { Vector3 m = b + Vector3.right * (e * s.x / 4); Cut(br, "pew-front", m + Vector3.back * 0.21f, west, w, h, 0.05f, 0f, 0.44f, false); Cut(br, "pew-front", m + Vector3.forward * 0.27f, west, w, h, 0.07f, 0.40f, 1f); }
                    br.Tiled("oak", b + new Vector3(0, 0.465f, 0.02f), new Vector3(s.x + 0.02f, 0.05f, 0.52f), no, 2.6f, 0.45f); br.Tiled("oak", b + new Vector3(0, 0.22f, 0.27f), new Vector3(s.x, 0.44f, 0.05f), no, 2.6f, 0.45f);
                    foreach (int e in new[] { -1, 1 }) Cut(br, "pew-side", b + new Vector3(e * (s.x / 2 + 0.02f), 0, 0.03f), Quaternion.Euler(0, -90, 0), 1.12f * A("pew-side"), 1.12f, 0.09f);
                }
                return true;
            case "Pew Back": case "Pew End": case "Altar Cloth": case "Altar Frontal": case "Candlestick": case "Candle": case "Lectern Top": case "Open Book": case "Font Water": return true;
            case "Altar":
                {
                    float h = 1.92f, w = h * A("altar-front"), y = foot.y, z1 = c0.z + s.z / 2; Vector3 b = new Vector3(c0.x, y, 0); Cut(br, "altar-front", b + Vector3.forward * (z1 - 0.02f), no, w, h, 0.06f, 0f, 0.555f, false); Cut(br, "altar-front", b + Vector3.forward * (c0.z - s.z / 2 + 0.02f), west, w, h, 0.06f, 0f, 0.555f, false);
                    foreach (int e in new[] { -1, 1 }) { float hs = 0.55f * h / 0.63f; Cut(br, "altar-side", new Vector3(c0.x + e * w * 0.42f, y, c0.z), Quaternion.Euler(0, 90, 0), 1.02f, hs, 0.05f, 0f, 0.635f); }
                    br.Tiled("oak", new Vector3(c0.x, y + 0.26f * h, c0.z), new Vector3(w * 0.80f, 0.48f * h, s.z - 0.1f), no, 2.6f, 0.45f); br.Tiled("linen", new Vector3(c0.x, y + 0.545f * h, c0.z), new Vector3(w * 0.94f, 0.035f, s.z + 0.02f), no, 0.9f, 0.9f, true);
                    Cut(br, "altar-front", b + Vector3.forward * (c0.z + 0.05f), no, w, h, 0.10f, 0.545f, 1f); foreach (float u in new[] { 0.115f, 0.82f }) Lit(br, "altar-front", b + Vector3.forward * (c0.z + 0.05f), no, w, h, 0.055f, u, 0.78f, u + 0.065f, 0.845f, true);
                    foreach (int e in new[] { -1, 1 }) { Vector3 c = new Vector3(e * 4.3f, y, c0.z + 1.0f); Turn(br, "candlestick", c, no, 1.55f); Lit(br, "candlestick", c, no, 1.55f * A("candlestick"), 1.55f, 0.02f, 0.3f, 0.86f, 0.7f, 1f, true); }
                }
                return true;
            case "Lectern": { float h = 1.62f, w = h * A("lectern-bible"); Cut(br, "lectern-bible", foot, no, w, h, 0.42f, 0f, 0.61f, true, 0.22f, 0.78f); Cut(br, "lectern-bible", foot, no, w, h, 0.50f, 0f, 0.11f); Cut(br, "lectern-bible", foot + new Vector3(0, 0.36f * h * 0.10f, 0.10f), Quaternion.Euler(-16, 0, 0), w, h, 0.12f, 0.60f, 1f); } return true;
            case "Greek Stand Top": case "Greek Page": return true;
            case "Greek Stand": { float h = 1.5f, w = h * A("lectern-bible"); Cut(br, "lectern-bible", foot, q, w, h, 0.42f, 0f, 0.61f, true, 0.22f, 0.78f); Cut(br, "lectern-bible", foot, q, w, h, 0.50f, 0f, 0.11f); Cut(br, "lectern-bible", foot + q * new Vector3(0, 0.36f * h * 0.10f, 0.10f), q * Quaternion.Euler(-16, 0, 0), w, h, 0.12f, 0.60f, 1f); } return true;
            case "Font": Turn(br, "stone-font", foot, no, 1.12f, 0.925f, 0.068f, 1f, 8); return true;
            case "Hanging Lamp": HangLamp(br, new Vector3(c0.x, 7.55f, c0.z), 0.35f, "hanging-lamp-chapel", 1.9f); return true;
            case "Bell Rope": if (br != null) return true;   // (the real one goes up and down: HangBell)
                { float h = 1.5f; br.Turned("sack", new Vector3(c0.x, 1.9f, c0.z), no, new[] { 0f, 3.25f }, new[] { 0.035f, 0.035f }, 8, 1f, 3f); Crossed(br, "bell-rope", new Vector3(c0.x - 0.02f, 0.75f, c0.z), no, h * A("bell-rope"), h, 0f, 0.80f); } return true;
        }
        return false;
    }

    // ---------- the inn ----------
    static bool PaintCommonRoom(Brush br, string nm, Vector3 c0, Vector3 s, Quaternion q, Transform root, HashSet<string> once, float W, float D)
    {
        Quaternion no = Quaternion.identity, toBar = Quaternion.Euler(0, -90, 0), intoRoom = Quaternion.Euler(0, 90, 0); float A(string n) => Its(n).aspect; Vector3 foot = c0 + Vector3.down * (s.y / 2);
        if (iron && PaintAnvilRest(br, nm, c0, s, q, root)) return true;
        switch (nm)
        {
            case "Inglenook":
                {   // his great hearth, standing out from the wall as the old arch did, lit
                    float w = 3.35f, h = 3.92f, x = -5.52f; Vector3 at = new Vector3(x, 0, 0); Fireplace(br, "inn-hearth-front", at, intoRoom, w, h, 0.585f, 0.42f, 1.0f, 4.0f, 0.27f, 0.17f, 1.1f); Lit(br, "inn-hearth-front", at, intoRoom, w, h, 0.004f, 0.26f, 0.12f, 0.74f, 0.42f); foreach (float u in new[] { 0.14f, 0.77f }) Lit(br, "inn-hearth-front", at + Vector3.left * 0.30f, intoRoom, w, h, 0.004f, u, 0.62f, u + 0.09f, 0.71f);
                    var stop = new GameObject("Hearth Front"); stop.transform.SetParent(root, false); stop.transform.localPosition = new Vector3(-6.0f, 1.2f, 0); stop.transform.localScale = new Vector3(0.9f, 2.4f, 3.0f); stop.AddComponent<BoxCollider>(); stop.isStatic = true;
                }
                return true;
            case "Inglenook Arch": case "Pewter": case "Inglenook Fire": case "Cauldron": case "Crane": case "Settle Back": case "Trestle": case "Tap": case "Basin": case "Stool Leg": return true;
            case "Mantel": return c0.x < -5;
            case "Settle":
                {   // the high back behind, the seat and its box before it, an arm at each end
                    Quaternion f = Quaternion.Euler(0, c0.z < 0 ? 0 : 180, 0); float w = 1.75f, h = w / A("settle"); Vector3 P(float x, float y, float z) => foot + f * new Vector3(x, y, z); Cut(br, "settle", P(0, 0, -0.24f), f, w, h, 0.09f); Cut(br, "settle", P(0, 0, 0.24f), f, w, h, 0.05f, 0f, 0.355f, false); br.Tiled("oak", P(0, 0.355f * h - 0.025f, 0.02f), new Vector3(w * 0.95f, 0.05f, 0.52f), f, 2.6f, 0.45f);
                    foreach (int e in new[] { -1, 1 }) { br.Tiled("oak", P(e * w * 0.47f, 0.18f * h, 0.02f), new Vector3(0.09f, 0.36f * h, 0.46f), f, 2.6f, 0.45f); br.Wood("oak", P(e * w * 0.47f, 0.53f * h, 0.02f), new Vector3(0.12f, 0.07f, 0.56f), f); br.Wood("oak", P(e * w * 0.47f, 0.43f * h, 0.23f), new Vector3(0.08f, 0.17f * h, 0.08f), f); }
                }
                return true;
            case "Trestle Top": Bench9(br, "long-table-front", new Vector3(c0.x, 0, c0.z), q, s.x, c0.y + s.y / 2, s.z, 0.995f); Turn(br, "table-candle", c0 + new Vector3(0.45f, s.y / 2, 0.1f), no, 0.3f); Lit(br, "table-candle", c0 + new Vector3(0.45f, s.y / 2, 0.1f), no, 0.3f * A("table-candle"), 0.3f, 0.02f, 0.28f, 0.76f, 0.62f, 1f, true); Cut(br, "bread-board", c0 + new Vector3(-0.55f, s.y / 2, -0.1f), no, 0.6f, 0.6f / A("bread-board"), 0.10f); return true;
            case "Tankard": Turn(br, "tankard", foot, Quaternion.Euler(0, c0.x * 130f, 0), 0.20f, 1f, 0f, 1f, 12, 0.12f); return true;
            case "Corner Table": PaintTable(br, foot, q, s.x, s.z, s.y); Turn(br, "pewter-jug", foot + new Vector3(0.25f, s.y, 0.2f), no, 0.26f); return true;
            case "Bar":
                {   // his bar in two bays: the panelled front to the room, shelves of mugs behind it, his end on each end, its shelves of tankards up on the wall
                    float top = c0.y + s.y / 2 + 0.07f, len = s.z, bay = len / 2; Vector3 b = new Vector3(c0.x, 0, c0.z); for (int i = 0; i < 2; i++)
                    {
                        Vector3 m = b + Vector3.forward * ((i - 0.5f) * bay); float h = top / 0.515f; Cut(br, "bar-front", m + Vector3.left * (s.x / 2 - 0.02f), toBar, bay, h, 0.08f, 0f, 0.50f, false); Cut(br, "bar-back", m + Vector3.right * (s.x / 2 - 0.02f), intoRoom, bay, top - 0.04f, 0.05f, 0f, 1f, false);
                        if (i == 1) Cut(br, "bar-front", new Vector3(6.86f, 1.78f - 0.53f * 2.3f, m.z + 0.15f), toBar, bay, 2.3f, 0.26f, 0.53f, 1f);
                    }
                    br.Tiled("oak", b + Vector3.up * (top * 0.47f), new Vector3(s.x - 0.12f, top * 0.94f, len - 0.1f), no, 2.6f, 0.45f); foreach (int e in new[] { -1, 1 }) br.Tiled("oak", b + new Vector3(0, top * 0.47f, e * (len / 2 - 0.02f)), new Vector3(s.x - 0.02f, top * 0.94f, 0.06f), no, 2.6f, 0.45f);
                    Turn(br, "pewter-jug", b + new Vector3(0.05f, top, 1.5f), no, 0.32f); Turn(br, "tankard", b + new Vector3(-0.1f, top, 0.9f), toBar, 0.2f, 1f, 0f, 1f, 12, 0.12f); Turn(br, "tankard", b + new Vector3(-0.05f, top, -2.4f), no, 0.2f, 1f, 0f, 1f, 12, 0.12f); Turn(br, "bowls", b + new Vector3(0, top, 2.4f), no, 0.22f); Cut(br, "shelf-jars", b + new Vector3(0.12f, top, -1.1f), toBar, 0.95f, 0.95f / Its("shelf-jars").aspect, 0.13f); Turn(br, "cider-jug", b + new Vector3(0.08f, top, -0.2f), toBar, 0.32f); Turn(br, "milk-jug", b + new Vector3(0.08f, top, 0.25f), toBar, 0.28f); foreach (float z9 in new[] { -1.9f, 0.55f }) Turn(br, "clay-cup", b + new Vector3(-0.1f, top, z9), no, 0.13f, 0.92f, 0.10f);
                }
                return true;
            case "Bar Top": br.Tiled("oak", c0, s, q, 2.6f, 0.45f, true); return true;
            case "Mug Shelf": return true;
            case "Stool": { float h = c0.y + 0.035f; Carved(br, "bar-stool", new Vector3(c0.x, 0, c0.z), Quaternion.Euler(0, 90 + c0.z * 50, 0), 0, new Vector3(0.50f, h, 0.50f)); } return true;
            case "Barrel Rack": foreach (int e in new[] { -1, 1 }) br.Wood("oak", new Vector3(c0.x + e * 0.27f, 0.62f, c0.z), new Vector3(0.12f, 0.14f, 0.80f), no); br.Wood("oak", new Vector3(c0.x, 0.30f, c0.z), new Vector3(0.66f, 0.60f, 0.09f), no); br.Wood("oak", new Vector3(c0.x - 0.27f, 0.12f, c0.z), new Vector3(0.09f, 0.12f, 0.80f), no); return true;
            case "Cask":
                {
                    Thing t = Its("barrel-rack"); int i = Mathf.Abs(Mathf.RoundToInt(c0.z / 0.8f)) % 3; br.Turned("barrel", c0 + Vector3.right * 0.38f, Quaternion.Euler(0, 0, 90), new[] { 0f, 0.38f, 0.74f }, new[] { 0.31f, 0.375f, 0.325f }, 16, 4f, 0f, true); br.Disc(t.sheet, c0 + Vector3.left * 0.362f, Vector3.left, Vector3.up, 0.335f, 18, t.At(new[] { 0.212f, 0.50f, 0.79f }[i], 0.655f), new Vector2(0.137f * (t.u1 - t.u0), 0.325f * (t.v1 - t.v0)));
                    Cut(br, "barrel-rack", c0 + Vector3.left * 0.40f + Vector3.down * (0.655f * 0.98f), toBar, 2.42f, 0.98f / 1f, 0.07f, 0.36f, 0.62f, false, new[] { 0.165f, 0.455f, 0.74f }[i], new[] { 0.265f, 0.555f, 0.84f }[i]);
                }
                return true;
            case "Stair": br.Tiled("oak", c0, s, q, 2.6f, 0.45f); if (once.Add("stair side")) { Cut(br, "stair-side-board", new Vector3(3.28f, -0.10f, 4.4f - 0.64f), no, 5.7f, 4.30f, 0.06f); } return true;
            case "Stair Rail": { float w = s.x / 4; for (int i = 0; i < 4; i++) { float x = 5.92f - w * (i + 0.5f), y = 0.60f + (5.80f - x - w / 2) * 0.707f; Cut(br, "stair-rail", new Vector3(x, y - 0.12f, 4.4f - 0.60f), no, w * 1.06f, w * 0.707f + 1.0f, 0.07f); } } return true;
            case "Washstand": { Quaternion f = q; float w = 0.86f, h = 1.36f; Cabinet(br, "washstand", foot, f, w, 0.52f * h, s.z, 0.52f); Cut(br, "washstand", foot + f * new Vector3(0, 0, -0.15f), f, w, h, 0.05f, 0.515f, 1f); Turn(br, "bowls", foot + f * new Vector3(-0.18f, 0.52f * h, 0.08f), f, 0.13f); } return true;
            case "Door Lintel":
                {   // each room's own door, his number on it, standing open against the passage wall
                    br.Wood("ceilbeam", c0, s, q); string n = c0.x < -1 ? "room-door-number" : c0.x > 1 ? "room-door-3" : "room-door-2"; float h = 2.55f / 0.90f, w = 1.12f / 0.74f; Cut(br, n, new Vector3(c0.x - 1.24f, 4.18f, c0.z + 0.16f), no, w, h, 0.07f, 0f, 0.895f, true, 0.13f, 0.87f); foreach (int e in new[] { -1, 1 }) br.Wood("ceilbeam", new Vector3(c0.x + e * 0.62f, 5.43f, c0.z), new Vector3(0.12f, 2.5f, 0.27f), no);
                }
                return true;
        }
        return false;
    }

    static void DressInn(Brush br, float W, float D)
    {
        if (iron) DressAnvilRest(br, W, D);   // lamps over the tables and the bar, curtains at the windows, a cross and his verse on the wall, a mirror in each room
        float A(string n) => Its(n).aspect; Quaternion no = Quaternion.identity; if (!iron) foreach (var p in new[] { new Vector3(-2.42f, 3.68f, -2f), new Vector3(-2.42f, 3.68f, 1.4f), new Vector3(2.78f, 3.68f, -0.9f) }) HangLamp(br, p, 0.25f, "hanging-lamp", 0.9f);
        void Drape(Vector3 at, Quaternion q) => Cut(br, "curtains", at + q * Vector3.forward * 0.12f + Vector3.down * 1.12f, q, 2.75f, 2.42f, 0.05f);
        Drape(new Vector3(-4.6f, 2f, D / 2 - 0.52f), Quaternion.Euler(0, 180, 0)); Drape(new Vector3(-4.6f, 2f, -D / 2 + 0.52f), no); foreach (float x in new[] { -4.68f, 0f, 4.68f }) Drape(new Vector3(x, 6.17f, -D / 2 - 0.08f), no);
        Cut(br, "framed-verse", new Vector3(-1.9f, 1.75f, D / 2 - 0.55f), Quaternion.Euler(0, 180, 0), 1.0f, 1.0f / A("framed-verse"), 0.06f); Cut(br, "wall-cross", new Vector3(1.6f, 2.0f, -D / 2 + 0.55f), no, 0.8f * A("wall-cross"), 0.8f, 0.07f); Cut(br, "plate-rail", new Vector3(3.1f, 1.9f, -D / 2 + 0.58f), no, 1.6f, 1.6f / A("plate-rail"), 0.16f);
        foreach (float x in new[] { -2.24f, 2.22f, 6.99f }) Cut(br, "small-mirror", new Vector3(x - 0.02f, 5.35f, -0.2f), Quaternion.Euler(0, -90, 0), 0.95f * A("small-mirror"), 0.95f, 0.05f);
    }

    // ---------- the mill ----------
    static bool PaintMill(Brush br, string nm, Vector3 c0, Vector3 s, Quaternion q, float W, float D)
    {
        Vector3 foot = c0 + Vector3.down * (s.y / 2); float A(string n) => Its(n).aspect; Quaternion no = Quaternion.identity;
        switch (nm)
        {
            case "Mill Floor": br.Tiled("floor2", c0, s, q, 2.3f, 2.3f); return true;
            case "Mill Beam": br.Wood("ceilbeam", c0, s, q, 2.0f, 0.27f); return true;
            case "Millstones": { float h = 2.35f, w = h * A("millstones-case-front"); foreach (int e in new[] { -1, 1 }) Cut(br, "millstones-case-front", foot + q * new Vector3(0, 0, e * s.z * 0.42f), q * Quaternion.Euler(0, e > 0 ? 0 : 180, 0), w, h, 0.10f, 0f, 0.44f, false); Cut(br, "millstones-case-front", foot, q, w, h, 0.5f, 0.60f, 1f);
                    br.Tiled("oak", foot + Vector3.up * 0.46f, new Vector3(w * 0.90f, 0.86f, s.z * 0.80f), q, 2.6f, 0.45f); foreach (int e in new[] { -1, 1 }) { Vector3 m = foot + q * new Vector3(e * w * 0.215f, 0.90f, 0); br.Turned("stone", m, no, new[] { 0f, 0.22f }, new[] { 0.52f, 0.52f }, 22, 3f, 0.4f); br.Card("millstone", m + Vector3.up * 0.225f, Vector3.up, 1.06f, 1.06f, Vector3.forward); } } return true;
            case "Flour Bin": { float w = s.x, h = 1.35f; foreach (int e in new[] { -1, 1 }) Cut(br, "flour-bin", foot + q * new Vector3(0, 0, e * (s.z / 2 - 0.03f)), q * Quaternion.Euler(0, e > 0 ? 0 : 180, 0), w, h, 0.06f, 0f, e > 0 ? 0.90f : 0.56f, false); br.Tiled("oak", foot + Vector3.up * 0.33f * h, new Vector3(w * 0.90f, 0.62f * h, s.z - 0.12f), q, 2.6f, 0.45f); br.Tiled("flour", foot + Vector3.up * 0.66f * h, new Vector3(w * 0.8f, 0.05f, s.z - 0.15f), q, 1f, 1f); br.Tiled("oak", foot + q * new Vector3(0, 0.88f * h, 0), new Vector3(w, 0.07f, s.z), q, 2.6f, 0.45f, true); } return true;
            case "Sack Hoist": { float h = 3.3f; Cut(br, "sack-hoist", foot, q, h * A("sack-hoist"), h, 0.16f); } return true;
            case "Mill Ladder": { float h = s.y; Cut(br, "ladder-stair", new Vector3(c0.x, 0, c0.z) + q * new Vector3(0, 0, 0.25f), q * Quaternion.Euler(-12, 0, 0), h * A("ladder-stair"), h * 1.02f, 0.16f); } return true;
            case "Cogwheel": { float d = s.y; Cut(br, "cogwheel", c0 + Vector3.down * (d / 2), q, d, d, 0.20f); br.Turned("beam", c0 - q * Vector3.forward * 0.9f, q * Quaternion.Euler(90, 0, 0), new[] { 0f, 1.25f }, new[] { 0.11f, 0.11f }, 10, 2f); } return true;
            case "Mill Bench": Cut(br, "mill-stool-tools", foot + q * new Vector3(0, 0, 0), q, 1.75f, 1.75f / A("mill-stool-tools"), 0.16f); return true;
            case "Axle": br.Turned("beam", c0 - q * Vector3.forward * (s.z / 2), q * Quaternion.Euler(90, 0, 0), new[] { 0f, s.z }, new[] { 0.16f, 0.16f }, 12, 2f); return true;
        }
        return false;
    }

    // his water wheel, both faces, with real paddles and rims between; it turns, so it hangs on the wheel itself
    static void PaintWheels(Transform village)
    {
        foreach (var spin in village.GetComponentsInChildren<LuminarSpin>(true))
        {
            Transform w = spin.transform; if (w.name != "Water Wheel") continue; for (int i = w.childCount - 1; i >= 0; i--) Object.DestroyImmediate(w.GetChild(i).gameObject);
            var br = new Brush(); const float R = 4.15f; foreach (int e in new[] { -1, 1 }) Cut(br, iron ? "ih-wheel" : "waterwheel-front", new Vector3(0, -R, e * 0.68f), Quaternion.Euler(0, e > 0 ? 0 : 180, 0), R * 2, R * 2, 0.14f);
            for (int k = 0; k < 12; k++) { Quaternion a = Quaternion.Euler(0, 0, k * 30); br.Tiled("oak", a * new Vector3(0, R * 0.885f, 0), new Vector3(0.10f, R * 0.22f, 1.30f), a, 2.6f, 0.45f, true); Quaternion b = Quaternion.Euler(0, 0, k * 30 + 15); br.Tiled("oak", b * new Vector3(0, R * 0.735f, 0), new Vector3(R * 0.40f, 0.05f, 1.30f), b, 2.6f, 0.45f, true); }
            br.Turned("oak", new Vector3(0, 0, -0.95f), Quaternion.Euler(90, 0, 0), new[] { 0f, 1.9f }, new[] { 0.30f, 0.30f }, 14, 2f); foreach (int e in new[] { -1, 1 }) br.Disc("oak", new Vector3(0, 0, e * 0.95f), new Vector3(0, 0, e), Vector3.up, 0.30f, 14, new Vector2(0.5f, 0.5f), new Vector2(0.1f, 0.4f));
            br.Hang(w, 0, false); if (iron) IronPiers(w);
        }
    }
}
