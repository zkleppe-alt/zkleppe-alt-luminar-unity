using System;
using System.Collections.Generic;
using UnityEngine;

// Ironhold's rooms dressed after the artist's three pictures of them (batch 6): the keep's hall under its timbers with rug, banners, torches and rings of candles; the forge with its bins, bars and great iron
// anvil; the houses in grey stone and oak. And his mine mouth (batch 5). What's lifted out of the pictures is on ironr.png (Tools/art/valley/ironrooms.py); what's solid is carved by keep.py.
public static partial class LuminarSceneBuilder
{
    // ---------- small things ----------
    static void IronLamp(Brush br, Vector3 foot, Quaternion q, float h) { Carved(br, "ih-lamp", foot, q, h); for (int i = 0; i < 4; i++) Lit(br, "ih-lamp-glass", foot + Vector3.up * (h * 0.285f), q * Quaternion.Euler(0, i * 90, 0), h * 0.40f, h * 0.265f, h * (i % 2 == 0 ? 0.222f : 0.236f), 0f, 0f, 1f, 1f); }
    static void IronShield(Brush br, Vector3 foot, Quaternion q, float h) => Cut(br, "ih-shield-iron", foot, q, h * Its("ih-shield-iron").aspect, h, 0.07f);
    // a runner the length of a table, his flag hanging at each end. q: the table's length runs along z
    static void IronRunner(Brush br, Vector3 top, Quaternion q, float len, float w)
    {
        Drape(br, "ih-runner", top, q, len, w, 0.02f); Thing t = Its("ih-table-flag"); float h = w / t.aspect; foreach (int e in new[] { 1, -1 }) Cut(br, "ih-table-flag", top + q * new Vector3(0, -h + 0.01f, e * (len / 2 + 0.022f)), q * Quaternion.Euler(0, e > 0 ? 0 : 180, 0), w, h, 0.015f);
    }
    static void IronTorch(Brush br, Vector3 wall, Vector3 n)
    {   // a bowl of fire on a bracket. wall: where it's fixed
        Vector3 b = wall + n * 0.24f; br.Beam("cryptiron", wall + Vector3.down * 0.28f, b + Vector3.down * 0.04f, 0.05f, 0.05f, Vector3.Cross(n, Vector3.up)); br.Tiled("cryptiron", wall + n * 0.02f + Vector3.down * 0.16f, new Vector3(Mathf.Abs(n.z) > 0.5f ? 0.14f : 0.05f, 0.42f, Mathf.Abs(n.z) > 0.5f ? 0.05f : 0.14f), squarely, 0.7f, 0.7f, true);
        br.Turned("cryptiron", b + Vector3.down * 0.08f, squarely, new[] { 0f, 0.05f, 0.14f, 0.19f, 0.20f }, new[] { 0.03f, 0.10f, 0.16f, 0.18f, 0.13f }, 10, 1f); Flames(br, b + Vector3.up * 0.07f, Quaternion.LookRotation(n), 0.42f); Flames(br, b + Vector3.up * 0.07f, Quaternion.LookRotation(Vector3.Cross(n, Vector3.up)), 0.42f);
    }
    static void IronCandles(Brush br, Vector3 ceiling, float drop, float r)
    {   // a ring of iron on chains, eight candles on it
        Vector3 c = ceiling + Vector3.down * drop; const int N = 20; float side = 2 * r * Mathf.Sin(Mathf.PI / N) + 0.02f; for (int i = 0; i < N; i++) { Quaternion t = Quaternion.Euler(0, (i + 0.5f) * 360f / N, 0); br.Tiled("cryptiron", c + t * new Vector3(0, 0.065f, r - 0.03f), new Vector3(side, 0.13f, 0.05f), t, 0.7f, 0.7f, true); if (i % 5 == 0) br.Tiled("cryptiron", c + t * new Vector3(0, 0.065f, r - 0.03f), new Vector3(0.10f, 0.17f, 0.08f), t, 0.5f, 0.5f, true); }
        foreach (float a in new[] { 0f, 90f, 180f, 270f }) { Vector3 o = Quaternion.Euler(0, a + 22, 0) * Vector3.forward; br.Beam("cryptiron", c + o * (r - 0.03f) + Vector3.up * 0.12f, ceiling + Vector3.down * 0.35f, 0.03f, 0.03f, Vector3.Cross(o, Vector3.up)); } br.Tiled("cryptiron", ceiling + Vector3.down * 0.17f, new Vector3(0.05f, 0.4f, 0.05f), squarely, 0.7f, 0.7f, true);
        for (int i = 0; i < 8; i++) { Vector3 p = c + Quaternion.Euler(0, i * 45, 0) * Vector3.forward * (r - 0.02f) + Vector3.up * 0.12f; br.Turned("cryptiron", p, squarely, new[] { 0f, 0.03f }, new[] { 0.03f, 0.075f }, 8, 1f); br.Turned("linen", p + Vector3.up * 0.02f, squarely, new[] { 0f, 0.20f, 0.205f }, new[] { 0.035f, 0.033f, 0.004f }, 8, 0.3f); Flames(br, p + Vector3.up * 0.21f, Quaternion.Euler(0, i * 45, 0), 0.13f); }
    }
    static void IronBars(Brush br, Vector3 at, Quaternion q, int across, int rows)
    {   // bars of iron, stacked on a shelf
        for (int j = 0; j < rows; j++) for (int i = 0; i < across - j; i++) br.Tiled("ihsteel", at + q * new Vector3((i - (across - j - 1) / 2f) * 0.125f, 0.035f + j * 0.072f, 0), new Vector3(0.105f, 0.065f, 0.24f), q, 0.5f, 0.5f, true);
    }

    // posts, rails and a plate of oak on the four walls of a room. bare(x, z): no post there
    static void IronFrame(Brush br, float x0, float x1, float z0, float z1, float y0, float high, float rail, float step, Func<float, float, bool> bare)
    {
        Quaternion no = squarely; const float T = 0.14f;
        foreach (int e in new[] { -1, 1 })
        {
            float z = e < 0 ? z0 + T / 2 : z1 - T / 2, x = e < 0 ? x0 + T / 2 : x1 - T / 2; foreach (float y in new[] { rail, high - 0.16f }) { float h = y == rail ? 0.24f : 0.32f; br.Wood("beam", new Vector3((x0 + x1) / 2, y0 + y, z), new Vector3(x1 - x0, h, T), no); br.Wood("beam", new Vector3(x, y0 + y, (z0 + z1) / 2), new Vector3(T, h, z1 - z0), no); }
            int k = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / step)); for (int i = 0; i <= k; i++) { float at = Mathf.Lerp(x0 + 0.14f, x1 - 0.14f, i / (float)k); if (!bare(at, z)) br.Wood("beam", new Vector3(at, y0 + high / 2, z), new Vector3(0.28f, high, T + 0.04f), no); }
            k = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / step)); for (int i = 1; i < k; i++) { float at = Mathf.Lerp(z0 + 0.14f, z1 - 0.14f, i / (float)k); if (!bare(x, at)) br.Wood("beam", new Vector3(x, y0 + high / 2, at), new Vector3(T + 0.04f, high, 0.28f), no); }
        }
    }

    // ---------- the keep ----------
    static void IronHall(Brush br, Transform root, float W, float D)
    {
        const float S = 5f; float xL = -W / 2 + 1f, xR = W / 2 - 1f, zB = -D / 2 + 1f, zF = D / 2 - 1f; Quaternion no = squarely;
        for (int k = 0; k < 3; k++)
        {
            float y = k * S, high = k == 2 ? 4.62f : 4.68f; int floor = k;
            IronFrame(br, xL, xR, zB, zF, y, high, 3.42f, 2.7f, (x, z) => floor == 0 && (z > zF - 0.3f && Mathf.Abs(x) < 1.6f || x > xR - 0.3f && z > 0.2f && z < 3.8f || z < zB + 0.3f && x > 0f) || floor == 1 && x < xL + 0.3f && z > zB + 0.4f || floor > 0 && (z > zF - 0.3f && Near(x, W * 0.3f, 1f) || Mathf.Abs(x) > xR - 0.3f && Near(z, D * 0.3f, 1f)) || floor == 2 && z < zB + 0.3f && x > xR - 1.5f);
            for (float x = xL + 2.1f; x < xR - 1.5f; x += 2.2f) { float z0 = floor == 0 && x > 0.2f ? zB + 1.5f : zB; br.Wood("beam", new Vector3(x, y + high - 0.14f, (z0 + zF) / 2), new Vector3(0.28f, 0.28f, zF - z0), no); }   // (none over the stair)
            if (k > 0) for (int j = -1; j <= 1; j++) { IronWindow(br, new Vector3(j * W * 0.3f, 2.45f + y, zF), Vector3.back, 1.3f); if (k == 2) IronWindow(br, new Vector3(xR, 2.45f + y, j * D * 0.3f), Vector3.left, 1.3f); if (k == 2) IronWindow(br, new Vector3(xL, 2.45f + y, j * D * 0.3f), Vector3.right, 1.3f); }
        }
        // the hall: his rug from the door, the anvil on the walls, fire on either side of the door and the hearth, two rings of candles, a runner down the long table with something on it
        Laid(br, "ih-rug", new Vector3(0, 0.024f, zF - 1.95f), no, 1.9f, 3.4f); foreach (float x in new[] { -4.75f, -1.95f }) IronBanner(br, new Vector3(x, 4.35f, zB + 0.20f), no, 2.3f, "ih-banner-anvil"); foreach (float x in new[] { -5.2f }) IronBanner(br, new Vector3(x, 4.35f, zF - 0.20f), Quaternion.Euler(0, 180, 0), 2.3f, "ih-banner-anvil");
        foreach (float x in new[] { -1.95f, 1.95f }) IronTorch(br, new Vector3(x, 2.45f, zF - 0.02f), Vector3.back); foreach (float z in new[] { -0.1f, 4.1f }) IronTorch(br, new Vector3(xR - 0.02f, 2.45f, z), Vector3.left); IronTorch(br, new Vector3(-3.35f, 2.45f, zB + 0.02f), Vector3.forward);
        IronShield(br, new Vector3(xR - 0.74f, 2.55f, 2.0f), Quaternion.Euler(0, 270, 0), 0.95f); foreach (float x in new[] { -3.6f, 3.0f }) IronCandles(br, new Vector3(x, 4.68f, 0.6f), 1.5f, 0.85f); IronCandles(br, new Vector3(1.0f, S + 4.68f, 1.0f), 1.45f, 0.75f); IronCandles(br, new Vector3(0, 2 * S + 4.6f, 0.4f), 1.4f, 0.75f);
        Vector3 top = new Vector3(-0.8f, 0.855f, 0.6f); IronRunner(br, top, Quaternion.Euler(0, 90, 0), 4.62f, 0.50f); for (int i = 0; i < 5; i++) { float x = top.x - 1.8f + i * 0.9f; Turn(br, "tankard", new Vector3(x, top.y, top.z + (i % 2 == 0 ? 0.34f : -0.36f)), Quaternion.Euler(0, i * 70, 0), 0.19f); if (i % 2 == 1) Turn(br, "bowls", new Vector3(x + 0.2f, top.y, top.z + 0.32f), Quaternion.Euler(0, 40, 0), 0.17f); } foreach (float x in new[] { -1.5f, 1.2f }) { Vector3 p = new Vector3(top.x + x, top.y + 0.004f, top.z); Turn(br, "table-candle", p, no, 0.32f); Lit(br, "table-candle", p, no, 0.32f * Its("table-candle").aspect, 0.32f, 0.02f, 0.28f, 0.76f, 0.62f, 1f, true); } Turn(br, "pewter-jug", top, Quaternion.Euler(0, 30, 0), 0.30f);
        IronLamp(br, new Vector3(-1.9f, S + 0.845f, 0.95f), Quaternion.Euler(0, 20, 0), 0.42f);
    }
    static bool Near(float v, float step, float r) => Mathf.Abs(v) < r || Mathf.Abs(Mathf.Abs(v) - step) < r;

    // ---------- the forge ----------
    static void IronSmithy(Brush br, Transform root, float W, float D)
    {
        Quaternion no = squarely, fromL = Quaternion.Euler(0, 90, 0), fromR = Quaternion.Euler(0, 270, 0); float back = -D / 2 + 0.6f, xR = W / 2 - 0.6f, xL = -xR, side = D * 0.2f;
        foreach (float y in new[] { 3.0f, 4.95f }) { br.Wood("beam", new Vector3(0, y, back + 0.07f), new Vector3(xR * 2, 0.28f, 0.14f), no); foreach (int e in new[] { -1, 1 }) br.Wood("beam", new Vector3(e * (xR - 0.07f), y, (back + side) / 2), new Vector3(0.14f, 0.28f, side - back), no); }
        foreach (float x in new[] { xL + 0.14f, -2.5f, 2.5f, xR - 0.14f }) br.Wood("beam", new Vector3(x, 2.55f, back + 0.09f), new Vector3(0.28f, 5.1f, 0.18f), no); foreach (int e in new[] { -1, 1 }) br.Wood("beam", new Vector3(e * (xR - 0.09f), 2.55f, side - 0.14f), new Vector3(0.18f, 5.1f, 0.28f), no);
        foreach (int e in new[] { -1, 1 }) IronBanner(br, new Vector3(e * 3.75f, 4.75f, back + 0.20f), no, 1.75f, "ih-banner-hammer"); { const float w = 3.3f; Cut(br, "ih-great-anvil-sign", new Vector3(0, 3.55f, back + 2.16f), no, w, w / Its("ih-great-anvil-sign").aspect, 0.34f); }   // the great iron anvil bolted across the hood
        // the ore, by its kinds, along the left as you come in; crates on the right
        string[] ore = { "ih-bin-iron", "ih-bin-copper", "ih-bin-silver" }; for (int i = 0; i < 2; i++) { Vector3 p = new Vector3(xL + 0.25f, 0.01f, side + 0.75f + i * 1.22f); Carved(br, ore[i], p, fromL, 1.2f); Stop(root, "Ore Bin", p + Vector3.up * 0.5f, new Vector3(1.2f, 1.0f, 0.92f), fromL); }
        { Vector3 p = new Vector3(xL + 1.3f, 0.01f, side + 1.97f); Carved(br, ore[2], p, fromL * Quaternion.Euler(0, 8, 0), 1.1f); Stop(root, "Ore Bin", p + Vector3.up * 0.5f, new Vector3(1.1f, 1.0f, 0.8f), fromL); }
        { Vector3 p = new Vector3(xR - 0.45f, 0.01f, side + 1.25f); Carved(br, "ih-crates", p, fromR, 1.5f); Stop(root, "Crates", p + Vector3.up * 0.7f, new Vector3(1.7f, 1.4f, 1.2f), fromR); }
        // bars on shelves by the hearth, a tub of them under; his tool block and the hammer's stump by the anvil
        for (int j = 0; j < 2; j++) { float y = Ledge(br, new Vector3(3.85f, 1.25f + j * 0.62f, back + 0.32f), no, 1.9f); for (int i = 0; i < 3; i++) IronBars(br, new Vector3(3.25f + i * 0.6f, y, back + 0.32f), no, 4 - (i + j) % 2, 3 - (i + j) % 2); }
        { Vector3 p = new Vector3(-0.05f, 0.01f, 1.05f); float h = 0.80f; Crossed(br, "ih-hammer-block", p, Quaternion.Euler(0, 20, 0), h * Its("ih-hammer-block").aspect, h, 0.80f); br.Turned("oak", p, no, new[] { 0f, h * 0.76f }, new[] { h * 0.25f, h * 0.23f }, 12, 2f); Cut(br, "ih-hammer-block", p, Quaternion.Euler(0, 20, 0), h * Its("ih-hammer-block").aspect, h, 0.10f, 0.76f, 1f); }
        { Vector3 p = new Vector3(xR - 0.55f, 0.01f, 2.0f - 0.35f); float h = 0.95f, w = h * Its("ih-tool-block").aspect; Turned9(br, p, w * 0.45f, h * 0.76f); Crossed(br, "ih-tool-block", p, Quaternion.Euler(0, 280, 0), w, h, 0.74f); }
        foreach (int e in new[] { -1, 1 }) IronLampOn(br, new Vector3(e * (W / 2 - 0.3f), 2.9f, D / 2 - 0.55f), Vector3.back);
    }
    static void Turned9(Brush br, Vector3 p, float r, float h) { br.Turned("barrel", p, squarely, new[] { 0f, h * 0.5f, h }, new[] { r, r * 1.03f, r }, 14, 3f, 0f, true); br.Disc("cryptdark", p + Vector3.up * (h * 0.93f), Vector3.up, Vector3.forward, r * 0.98f, 14, new Vector2(0.5f, 0.5f), new Vector2(0.2f, 0.2f)); }
    static void IronLampOn(Brush br, Vector3 wall, Vector3 n) { Vector3 b = wall + n * 0.38f; br.Beam("cryptiron", wall, b, 0.05f, 0.05f, Vector3.up); br.Beam("cryptiron", wall + Vector3.down * 0.3f, wall + n * 0.28f, 0.035f, 0.035f, Vector3.Cross(n, Vector3.up)); IronLamp(br, b + Vector3.down * 0.60f, Quaternion.LookRotation(n), 0.58f); }

    static bool IronStock(Brush br, string nm, Vector3 c0, Vector3 s, Quaternion q, Vector3 foot, float W)
    {
        switch (nm)
        {
            case "Bar Stock": br.Tiled("ihsteel", c0, s, q, 0.7f, 0.7f, true); return true;
            case "Ore Bin": { int k = Mathf.Clamp(Mathf.RoundToInt((c0.x + W / 2 - 1.2f) / 1.8f), 0, 2); Carved(br, k == 0 ? "ih-bin-copper" : k == 1 ? "ih-bin-iron" : "ih-bin-silver", foot, q, 0, new Vector3(s.x + 0.1f, 1.42f, s.z + 0.08f)); } return true;
            case "Picking Table": { int many = Mathf.Max(1, Mathf.RoundToInt(s.x / 2.2f)); float w = s.x / many; for (int i = 0; i < many; i++) Carved(br, "ih-long-table", foot + q * new Vector3((i + 0.5f) * w - s.x / 2, 0, 0), q, 0, new Vector3(w - 0.02f, s.y, s.z)); IronLamp(br, foot + new Vector3(s.x * 0.45f, s.y, 0.35f), q, 0.45f); } return true;
        }
        return true;
    }

    // ---------- the mine ----------
    static void IronMouth(Brush br, Transform root, bool shut)
    {   // his timbered mouth, the rock heaped round it, set so that its posts stand where the way in does
        Quaternion no = squarely; const float w = 9.5f, h = 5.9f, deep = 4.6f, z = -0.98f; Carved(br, "ih-mine-mouth", new Vector3(0, -0.10f, z), no, 0, new Vector3(w, h, deep)); foreach (int e in new[] { -1, 1 }) Stop(root, "Mine Rock", new Vector3(e * 3.25f, 1.9f, -1.35f), new Vector3(2.9f, 4.0f, 3.7f), no); Stop(root, "Mine Head", new Vector3(0, 4.75f, -0.9f), new Vector3(5.6f, 1.9f, 3.4f), no);
        IronLamp(br, new Vector3(0, 2.92f, 0.98f), no, 0.78f); Cut(br, "ih-tunnel", new Vector3(0, -0.02f, -1.30f), no, 3.62f, 3.95f, 0.04f); Stop(root, "The Dark", new Vector3(0, 1.8f, -1.45f), new Vector3(3.6f, 3.8f, 0.3f), no); if (shut) return;   // (a few steps in the hill has filled the drift: from there it's his picture of it, running into the dark)
        Carved(br, "ih-pick", new Vector3(-2.25f, 0.02f, 1.35f), Quaternion.Euler(-14, 20, 0), 1.15f); Carved(br, "ih-pick", new Vector3(-2.75f, 0.02f, 1.30f), Quaternion.Euler(-13, -12, 0), 1.10f); IronLamp(br, new Vector3(2.35f, 0.0f, 1.45f), Quaternion.Euler(0, 25, 0), 0.62f);
    }

    // ---------- the houses ----------
    static void IronHouse(Brush br, Transform root, List<(string nm, Vector3 at, Vector3 s, Quaternion q)> set, int index, float W, float D)
    {
        const float T = 0.10f, Rail = 3.45f, Plate = 4.22f; int hung = index; var wide = new HashSet<string> { "Window Inside" }; var some = new HashSet<string> { "Shelf", "Cupboard", "Tool Board", "Peg Rail", "Chest", "Linen Chest", "Hearth Surround", "Headboard", "Weapon Rack", "Bedside Table", "Barrel" };
        // is there anything on or against the wall here? along: which way the wall runs; r: how much room is wanted either side
        bool Free(Vector3 p, bool alongX, float r) { foreach (var b in set) { bool w = wide.Contains(b.nm); if (!w && !some.Contains(b.nm) && !(b.nm.Contains("Door") && !b.nm.StartsWith("Wall", StringComparison.Ordinal))) continue; Vector3 d = b.at - p; if (Mathf.Abs(alongX ? d.z : d.x) > 1.0f) continue; float half = w ? 1.4f : b.nm == "Chest" ? 0.9f : Mathf.Max(b.s.x, b.s.z) / 2 + 0.05f; if (Mathf.Abs(alongX ? d.x : d.z) < half + r) return false; } return true; }
        void Face(Vector3 mid, bool alongX, float len, Vector3 n, float y0, float y1)
        {   // one side of one wall
            Vector3 a = alongX ? Vector3.right : Vector3.forward, at = mid + n * (T / 2); at.y = 0; Vector3 Size(float l, float h) => alongX ? new Vector3(l, h, T) : new Vector3(T, h, l);
            foreach (float y in new[] { Rail, Plate }) if (y > y0 && y < y1) br.Wood("beam", at + Vector3.up * y, Size(len, y == Rail ? 0.20f : 0.26f), squarely); if (y0 > 0.1f) return; br.Wood("beam", at + Vector3.up * 0.10f, Size(len, 0.20f), squarely);
            int k = Mathf.Max(1, Mathf.RoundToInt(len / 1.9f)); for (int i = 0; i <= k; i++)
            {
                Vector3 p = at + a * ((i / (float)k - 0.5f) * (len - 0.24f)); if (i == 0 || i == k || Free(p, alongX, 0.18f)) br.Wood("beam", new Vector3(p.x, y1 / 2, p.z) + n * 0.02f, alongX ? new Vector3(0.24f, y1, T + 0.04f) : new Vector3(T + 0.04f, y1, 0.24f), squarely);
                if (i == k || k < 2) continue; Vector3 m = at + a * (((i + 0.5f) / k - 0.5f) * (len - 0.24f)); if (len < 3f || !Free(m, alongX, 0.45f)) continue; Quaternion q = Quaternion.LookRotation(n); Vector3 on = m - n * (T / 2 - 0.03f);   // between two posts, something hung up
                switch (hung++ % 4) { case 0: Cut(br, "ih-coat", on + Vector3.up * 0.95f, q, 1.25f * Its("ih-coat").aspect, 1.25f, 0.08f); break; case 1: Cut(br, "ih-rope", on + Vector3.up * 1.15f, q, 0.75f * Its("ih-rope").aspect, 0.75f, 0.09f); break; case 2: IronLampOn(br, on + Vector3.up * 2.15f, n); break; default: { float y = Ledge(br, on + Vector3.up * 1.75f + n * 0.12f, q, 1.1f); Turn(br, "jug", on + n * 0.12f + a * 0.3f + Vector3.up * (y - on.y), squarely, 0.30f); Turn(br, "clay-cup", on + n * 0.12f - a * 0.02f + Vector3.up * (y - on.y), squarely, 0.14f); Turn(br, "milk-jug", on + n * 0.12f - a * 0.3f + Vector3.up * (y - on.y), squarely, 0.24f); } break; }
            }
        }
        foreach (var b in set)
        {
            float y0 = b.at.y - b.s.y / 2, y1 = Mathf.Min(4.4f, b.at.y + b.s.y / 2); bool ax = b.s.x > b.s.z; if (y1 < 1f) continue;
            if (b.nm.StartsWith("Inner Wall", StringComparison.Ordinal)) { ax = b.s.x > b.s.z || b.nm.Length > 10 && b.s.x > 0.5f; float t = ax ? b.s.z : b.s.x, len = ax ? b.s.x : b.s.z; Vector3 n = ax ? Vector3.forward : Vector3.right; foreach (int e in new[] { -1, 1 }) Face(b.at + n * (e * t / 2), ax, len, n * e, y0, y1); }
            else if (b.nm.StartsWith("Wall Back", StringComparison.Ordinal) || b.nm.StartsWith("Wall Front", StringComparison.Ordinal) || b.nm.StartsWith("Wall Side", StringComparison.Ordinal) || b.nm == "Wall Over Door")
            {
                bool side = b.nm.StartsWith("Wall Side", StringComparison.Ordinal); Vector3 n = side ? new Vector3(-Mathf.Sign(b.at.x), 0, 0) : b.at.z < 0 ? Vector3.forward : Vector3.back; float t = side ? b.s.x : b.s.z, len = side ? b.s.z : b.s.x; Vector3 mid = b.at + n * (t / 2 + 0.008f); float lo = (side ? mid.z : mid.x) - len / 2, hi = lo + len, lim = (side ? D : W) / 2 - 0.4f; lo = Mathf.Max(lo, -lim); hi = Mathf.Min(hi, lim); if (hi - lo < 0.3f) continue; if (side) mid.z = (lo + hi) / 2; else mid.x = (lo + hi) / 2; Face(mid, !side, hi - lo, n, y0, y1);
            }
        }
    }
}
