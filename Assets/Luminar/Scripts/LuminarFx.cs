using System.Collections;
using TMPro;
using UnityEngine;

// Gray-box combat feedback so capsule fights are readable:
// a brief sword-arc fan on the floor, a white hit flash, and floating numbers.
// Created on demand; nothing to wire in the scene.
public sealed class LuminarFx : MonoBehaviour
{
    public static readonly Color Damage = new Color(1f, 0.95f, 0.75f);
    public static readonly Color Hurt = new Color(1f, 0.35f, 0.3f);
    public static readonly Color Heal = new Color(0.45f, 1f, 0.55f);
    public static readonly Color Gold = new Color(1f, 0.82f, 0.3f);
    public static readonly Color Muted = new Color(0.75f, 0.75f, 0.8f);

    static LuminarFx instance;
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    static readonly int LegacyColor = Shader.PropertyToID("_Color");

    Material arcMaterial;

    static LuminarFx I
    {
        get
        {
            if (instance == null) instance = new GameObject("Luminar FX").AddComponent<LuminarFx>();
            return instance;
        }
    }

    // what the first blow needs, made before it's struck (making it then held the game up)
    public static void Warm() { var f = I; f.MakeArc(); if (f.words.Count == 0) { var made = new[] { f.Word(), f.Word(), f.Word() }; foreach (var w in made) f.words.Push(w); } LuminarHuntSound.Warm("swish", "unsheathe", "sheathe", "shield", "hit"); }

    void OnDestroy() { if (holding && Mathf.Approximately(Time.timeScale, 0.06f)) Time.timeScale = 1f; holding = false; if (instance == this) instance = null; }

    // Floating text above an actor, with an optional white flash on its body.
    public static void Pop(GameObject target, string text, Color color, bool flash)
    {
        if (target == null) return;
        Vector3 at = target.transform.position + Vector3.up * ((LuminarScale.KnightHeight + 0.3f) * target.transform.lossyScale.y);
        I.StartCoroutine(I.Number(at, text, color));
        if (flash)
        {
            Renderer body = target.GetComponentInChildren<MeshRenderer>();
            if (body != null) I.StartCoroutine(I.Flash(body));
        }
    }

    // The swing's real reach and arc, drawn on the floor for a tenth of a second.
    public static void Arc(Transform who, float reach, float halfAngleDegrees)
    {
        if (who == null) return;
        I.StartCoroutine(I.ShowArc(who.position + Vector3.up * 0.04f, who.rotation, reach, halfAngleDegrees));
    }

    static readonly System.Collections.Generic.Dictionary<int, Material> chips = new System.Collections.Generic.Dictionary<int, Material>();
    public static Material Glow(Color c) { int k = -1 - (Mathf.RoundToInt(c.r * 255) << 16 | Mathf.RoundToInt(c.g * 255) << 8 | Mathf.RoundToInt(c.b * 255)); if (!chips.TryGetValue(k, out var m) || m == null) chips[k] = m = Plain("Universal Render Pipeline/Unlit", "Unlit/Color", c); return m; }
    // a bit of something broken, flying off
    public static void Splinter(Vector3 at, int colour) { if (!chips.TryGetValue(colour, out var m) || m == null) chips[colour] = m = Plain("Universal Render Pipeline/Lit", "Standard", new Color((colour >> 16 & 255) / 255f, (colour >> 8 & 255) / 255f, (colour & 255) / 255f)); I.StartCoroutine(I.Fly(at, m)); }
    IEnumerator Fly(Vector3 at, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(g.GetComponent<Collider>()); g.GetComponent<Renderer>().sharedMaterial = m; var tr = g.transform; tr.position = at + Random.insideUnitSphere * 0.15f; tr.localScale = new Vector3(0.04f, 0.04f, 0.08f + 0.2f * Random.value); tr.rotation = Random.rotation; Vector3 v = new Vector3((Random.value - 0.5f) * 5f, 1f + Random.value * 3.5f, (Random.value - 0.5f) * 5f);
        for (float t = 0f; t < 0.9f; t += Time.deltaTime) { v.y -= 9.8f * Time.deltaTime; tr.position += v * Time.deltaTime; tr.Rotate(500f * Time.deltaTime, 300f * Time.deltaTime, 0f); yield return null; } Destroy(g);
    }
    // the world holds its breath as a blow lands (seconds, by the clock on the wall)
    static float holdTill; static bool holding;
    public static void Freeze(float seconds) { holdTill = Mathf.Max(holdTill, Time.unscaledTime + Mathf.Min(0.16f, seconds)); if (!holding && Mathf.Approximately(Time.timeScale, 1f)) I.StartCoroutine(I.Hold()); }
    IEnumerator Hold() { holding = true; Time.timeScale = 0.06f; while (Time.unscaledTime < holdTill && Mathf.Approximately(Time.timeScale, 0.06f)) yield return null; if (Mathf.Approximately(Time.timeScale, 0.06f)) Time.timeScale = 1f; holding = false; }

    // The hammer goes into the ground: a crack where it struck, dirt thrown up, and a ring of dust running out as far as the blow is felt.
    public static void Quake(Transform who, float reach, float power, bool full)
    {
        if (who == null) return; float u = full ? 1f : 0.45f; Vector3 at = who.position + who.forward * 1.3f, up = Vector3.up;
        Vector3 from = at + Vector3.up; float top = float.NegativeInfinity;
        foreach (var h in Physics.RaycastAll(from, Vector3.down, 2.5f, ~0, QueryTriggerInteraction.Ignore)) if (h.point.y > top && !h.collider.transform.IsChildOf(who) && h.normal.y > 0.5f && h.collider.GetComponentInParent<LuminarHealth>() == null) { top = h.point.y; at = h.point; up = h.normal; }
        var cam = Camera.main != null ? Camera.main.GetComponent<LuminarOrbit>() : null; if (cam != null) cam.Jolt(0.6f + 0.6f * u); LuminarHuntSound.Play("boom", 0.6f + 0.3f * u); I.StartCoroutine(I.Break(at, up, who.position, reach, u));
    }
    Material crackMaterial, clodMaterial;
    static Material Plain(string shader, string other, Color c) { var s = Shader.Find(shader); if (s == null) s = Shader.Find(other); var m = new Material(s); if (m.HasProperty(BaseColor)) m.SetColor(BaseColor, c); m.color = c; return m; }
    IEnumerator Break(Vector3 at, Vector3 up, Vector3 middle, float reach, float u)
    {
        if (crackMaterial == null) crackMaterial = Plain("Universal Render Pipeline/Unlit", "Unlit/Color", new Color(0.11f, 0.08f, 0.05f)); if (clodMaterial == null) clodMaterial = Plain("Universal Render Pipeline/Lit", "Standard", new Color(0.42f, 0.31f, 0.2f));
        var root = new GameObject("Broken ground").transform; root.SetPositionAndRotation(at + up * 0.03f, Quaternion.FromToRotation(Vector3.up, up));
        var v = new System.Collections.Generic.List<Vector3>(); var t = new System.Collections.Generic.List<int>();
        for (int i = 0; i < 9; i++)
        {
            float a = i * 0.698f + Random.value * 0.4f, w = 0.075f, far = 0.75f + 0.35f * u + 0.75f * u * Random.value; Vector3 p = Vector3.zero;
            for (float r = 0f; r < far;) { float l = 0.2f + Random.value * 0.16f, w1 = w * 0.62f; Vector3 q = p + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * l, s = new Vector3(Mathf.Cos(a), 0f, -Mathf.Sin(a)); int n = v.Count; v.Add(p - s * w); v.Add(q - s * w1); v.Add(q + s * w1); v.Add(p + s * w); t.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 }); p = q; w = w1; r += l; a += (Random.value - 0.5f) * 1.1f; }
        }
        var mesh = new Mesh { name = "Crack" }; mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
        var crack = new GameObject("Crack").transform; crack.SetParent(root, false); crack.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh; var cr = crack.gameObject.AddComponent<MeshRenderer>(); cr.sharedMaterial = crackMaterial; cr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        const int N = 18, C = 14; var puffs = new SpriteRenderer[N]; var out1 = new float[N]; var clods = new Transform[C]; var fly = new Vector3[C]; middle.y = at.y;
        for (int i = 0; i < N; i++) { var g = new GameObject("Dust"); g.transform.SetParent(root, false); puffs[i] = g.AddComponent<SpriteRenderer>(); puffs[i].sprite = LuminarHuntArt.Puff; out1[i] = 0.88f + Random.value * 0.24f; }
        for (int i = 0; i < C; i++) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(g.GetComponent<Collider>()); g.GetComponent<Renderer>().sharedMaterial = clodMaterial; g.transform.SetParent(root, false); g.transform.localScale = Vector3.one * (0.03f + 0.05f * Random.value); clods[i] = g.transform; fly[i] = new Vector3((Random.value - 0.5f) * 4f, 2f + Random.value * 2.4f * (0.6f + u), (Random.value - 0.5f) * 4f); }
        for (float s = 0f; s < 4.5f; s += Time.deltaTime)
        {
            float f = 1f - Mathf.Pow(1f - Mathf.Min(1f, s / 0.55f), 2f), o = Mathf.Max(0f, 1f - s / 0.95f); crack.localScale = Vector3.one * Mathf.Max(0.01f, Mathf.Min(1f, s / 0.07f)); crack.localPosition = Vector3.down * Mathf.Max(0f, s - 3.5f) * 0.06f; var cam = Camera.main;   // (it closes by sinking away)
            for (int i = 0; i < N; i++) { var p = puffs[i]; if (p == null) continue; p.enabled = o > 0f; if (o <= 0f) continue; float a = i * Mathf.PI * 2f / N; p.transform.position = Vector3.Lerp(at, middle, f) + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (0.3f + (reach - 0.3f) * f * out1[i]) + Vector3.up * (0.14f + 0.32f * f); if (cam != null) p.transform.rotation = cam.transform.rotation; p.transform.localScale = Vector3.one * (0.6f + 1.2f * f); p.color = new Color(0.79f, 0.71f, 0.55f, 0.62f * o * (0.5f + 0.5f * u)); }
            for (int i = 0; i < C; i++) { if (clods[i] == null) continue; if (s > 0.8f) { Destroy(clods[i].gameObject); clods[i] = null; continue; } fly[i].y -= 9f * Time.deltaTime; clods[i].position += fly[i] * Time.deltaTime; clods[i].Rotate(400f * Time.deltaTime, 0f, 0f); }
            yield return null;
        }
        Destroy(mesh); if (root != null) Destroy(root.gameObject);
    }

    IEnumerator Flash(Renderer body)
    {
        var saved = new MaterialPropertyBlock();
        body.GetPropertyBlock(saved);
        var white = new MaterialPropertyBlock();
        white.SetColor(BaseColor, Color.white);
        white.SetColor(LegacyColor, Color.white);
        body.SetPropertyBlock(white);
        yield return new WaitForSeconds(0.08f);
        if (body != null) body.SetPropertyBlock(saved.isEmpty ? null : saved);
    }

    // What comes and goes in a fight is made once and kept, shown and hidden by its renderer alone. Making, destroying or switching off an object makes Unity's
    // Hierarchy window read the whole scene over again, thousands of things, and every blow stopped the game while it did.
    readonly System.Collections.Generic.Stack<TextMeshPro> words = new System.Collections.Generic.Stack<TextMeshPro>();
    TextMeshPro Word()
    {
        while (words.Count > 0) { var w = words.Pop(); if (w != null) return w; }
        var go = new GameObject("Pop"); go.transform.SetParent(transform, false);
        var label = go.AddComponent<TextMeshPro>();
        label.fontSize = 5f;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.outlineWidth = 0.25f;
        label.outlineColor = new Color32(20, 16, 24, 255);
        label.rectTransform.sizeDelta = new Vector2(4f, 1f);
        label.GetComponent<MeshRenderer>().enabled = false; return label;
    }

    IEnumerator Number(Vector3 at, string text, Color color)
    {
        var label = Word(); Transform tr = label.transform; tr.position = at + new Vector3(Random.Range(-0.15f, 0.15f), 0, 0); label.text = text; label.color = color; label.alpha = 1f; label.GetComponent<MeshRenderer>().enabled = true;
        const float life = 0.75f;
        for (float t = 0f; t < life && label != null; t += Time.deltaTime)
        {
            Camera cam = Camera.main;
            if (cam != null) tr.rotation = cam.transform.rotation;
            tr.position += Vector3.up * (1.1f * Time.deltaTime);
            label.alpha = t < life * 0.5f ? 1f : 1f - (t - life * 0.5f) / (life * 0.5f);
            yield return null;
        }
        if (label != null) { label.GetComponent<MeshRenderer>().enabled = false; words.Push(label); }
    }

    MeshFilter arcShape; MeshRenderer arcSeen; int arcTurn; readonly System.Collections.Generic.Dictionary<(int, int), Mesh> fans = new System.Collections.Generic.Dictionary<(int, int), Mesh>();
    void MakeArc()
    {
        if (arcMaterial == null) arcMaterial = new Material(Shader.Find("Sprites/Default")); if (arcSeen != null) return;
        var go = new GameObject("Sword Arc"); go.transform.SetParent(transform, false); arcShape = go.AddComponent<MeshFilter>(); arcSeen = go.AddComponent<MeshRenderer>();
        arcSeen.sharedMaterial = arcMaterial; arcSeen.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; arcSeen.enabled = false;
    }
    // a pale breath of air where the blade went, gone almost at once
    IEnumerator ShowArc(Vector3 at, Quaternion facing, float reach, float halfAngle)
    {
        MakeArc(); var key = (Mathf.RoundToInt(reach * 50f), Mathf.RoundToInt(halfAngle)); if (!fans.TryGetValue(key, out var fan)) fans[key] = fan = BuildFan(reach, halfAngle); arcShape.sharedMesh = fan;
        int mine = ++arcTurn; arcShape.transform.SetPositionAndRotation(at + Vector3.up * 0.06f, facing); LuminarHuntSound.Play("swish", 0.22f); const float life = 0.2f;
        for (float u = 0f; u < life && mine == arcTurn; u += Time.deltaTime) { arcMaterial.color = new Color(1f, 0.95f, 0.8f, 1f - u / life); arcSeen.enabled = true; yield return null; }
        if (mine == arcTurn && arcSeen != null) arcSeen.enabled = false;
    }

    // Flat fan facing +Z, wound to face up. Only the outer 40% is filled so it reads as a swing, not a disc.
    static Mesh BuildFan(float reach, float halfAngle)
    {
        const int segments = 20;
        float inner = reach * 0.6f;
        var verts = new Vector3[(segments + 1) * 2];
        var tris = new int[segments * 6];
        var tint = new Color[verts.Length];   // clear at its inner edge and its two ends
        for (int i = 0; i <= segments; i++)
        {
            float a = Mathf.Deg2Rad * Mathf.Lerp(-halfAngle, halfAngle, i / (float)segments);
            var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            verts[i * 2] = dir * inner;
            verts[i * 2 + 1] = dir * reach;
            float mid = Mathf.Sin(Mathf.PI * i / segments); tint[i * 2] = new Color(1f, 1f, 1f, 0f); tint[i * 2 + 1] = new Color(1f, 1f, 1f, 0.28f * mid);
        }
        for (int i = 0; i < segments; i++)
        {
            int v = i * 2, t = i * 6;
            tris[t] = v; tris[t + 1] = v + 1; tris[t + 2] = v + 3;
            tris[t + 3] = v; tris[t + 4] = v + 3; tris[t + 5] = v + 2;
        }
        var mesh = new Mesh { name = "Sword Arc", vertices = verts, colors = tint, triangles = tris };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
