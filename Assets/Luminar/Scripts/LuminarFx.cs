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

    Mesh arcMesh;
    float arcReach, arcHalf;
    Material arcMaterial;

    static LuminarFx I
    {
        get
        {
            if (instance == null) instance = new GameObject("Luminar FX").AddComponent<LuminarFx>();
            return instance;
        }
    }

    void OnDestroy() { if (instance == this) instance = null; }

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

    IEnumerator Number(Vector3 at, string text, Color color)
    {
        var go = new GameObject("Pop " + text);
        go.transform.position = at + new Vector3(Random.Range(-0.15f, 0.15f), 0, 0);
        var label = go.AddComponent<TextMeshPro>();
        label.text = text;
        label.fontSize = 5f;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = color;
        label.outlineWidth = 0.25f;
        label.outlineColor = new Color32(20, 16, 24, 255);
        label.rectTransform.sizeDelta = new Vector2(4f, 1f);

        const float life = 0.75f;
        for (float t = 0f; t < life && go != null; t += Time.deltaTime)
        {
            Camera cam = Camera.main;
            if (cam != null) go.transform.rotation = cam.transform.rotation;
            go.transform.position += Vector3.up * (1.1f * Time.deltaTime);
            label.alpha = t < life * 0.5f ? 1f : 1f - (t - life * 0.5f) / (life * 0.5f);
            yield return null;
        }
        if (go != null) Destroy(go);
    }

    IEnumerator ShowArc(Vector3 at, Quaternion facing, float reach, float halfAngle)
    {
        if (arcMesh == null || !Mathf.Approximately(arcReach, reach) || !Mathf.Approximately(arcHalf, halfAngle))
            arcMesh = BuildFan(arcReach = reach, arcHalf = halfAngle);
        if (arcMaterial == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            arcMaterial = new Material(shader);
            Color c = new Color(1f, 0.9f, 0.6f);
            if (arcMaterial.HasProperty(BaseColor)) arcMaterial.SetColor(BaseColor, c);
            arcMaterial.color = c;
        }
        var go = new GameObject("Sword Arc");
        go.transform.SetPositionAndRotation(at, facing);
        go.AddComponent<MeshFilter>().sharedMesh = arcMesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = arcMaterial;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        yield return new WaitForSeconds(0.1f);
        Destroy(go);
    }

    // Flat fan facing +Z, wound to face up. Only the outer 40% is filled so it reads as a swing, not a disc.
    static Mesh BuildFan(float reach, float halfAngle)
    {
        const int segments = 20;
        float inner = reach * 0.6f;
        var verts = new Vector3[(segments + 1) * 2];
        var tris = new int[segments * 6];
        for (int i = 0; i <= segments; i++)
        {
            float a = Mathf.Deg2Rad * Mathf.Lerp(-halfAngle, halfAngle, i / (float)segments);
            var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            verts[i * 2] = dir * inner;
            verts[i * 2 + 1] = dir * reach;
        }
        for (int i = 0; i < segments; i++)
        {
            int v = i * 2, t = i * 6;
            tris[t] = v; tris[t + 1] = v + 1; tris[t + 2] = v + 3;
            tris[t + 3] = v; tris[t + 4] = v + 3; tris[t + 5] = v + 2;
        }
        var mesh = new Mesh { name = "Sword Arc", vertices = verts, triangles = tris };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
