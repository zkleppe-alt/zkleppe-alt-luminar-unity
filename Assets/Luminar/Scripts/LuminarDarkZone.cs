using UnityEngine;

// A dark no torch can stand (Thornwood's root-crypts, browser V161: "the roots drink the light"). Inside its boxes the
// world closes in to a few metres of black, and a lit torch you carry in gutters out. Deborah's Lantern (tool:lantern)
// carries its own light: with it, a warm glow goes with you and you can see the galleries. The glowing fungus is lit on
// its own, so the old paths show even without the lamp.
public sealed class LuminarDarkZone : MonoBehaviour
{
    public Bounds[] boxes;
    public float darkEnd = 7f, lampEnd = 24f;
    public Color darkColour = new Color(0.01f, 0.012f, 0.01f);
    public Color darkAmbient = new Color(0.015f, 0.018f, 0.015f);
    [TextArea] public string gutter = "The torch gutters and goes out. The roots drink the light.";

    LuminarKnight knight; Light lamp;
    float baseStart, baseEnd; Color baseFog, baseAmbient; bool baseOn, saved; float amount;

    void Start()
    {
        knight = FindFirstObjectByType<LuminarKnight>();
        baseStart = RenderSettings.fogStartDistance; baseEnd = RenderSettings.fogEndDistance; baseFog = RenderSettings.fogColor;
        baseAmbient = RenderSettings.ambientLight; baseOn = RenderSettings.fog; saved = true;
        if (knight != null)
        {
            lamp = new GameObject("Deborah's Lantern (light)").AddComponent<Light>();
            lamp.transform.SetParent(knight.transform, false); lamp.transform.localPosition = new Vector3(0.35f, 1.35f, 0.3f);
            lamp.type = LightType.Point; lamp.range = 11f; lamp.intensity = 2.2f; lamp.color = new Color(1f, 0.78f, 0.45f); lamp.shadows = LightShadows.Soft;
            lamp.enabled = false;
        }
    }

    public bool Inside(Vector3 p)
    {
        if (boxes == null) return false;
        foreach (var b in boxes) if (b.Contains(p)) return true;
        return false;
    }

    void Update()
    {
        if (knight == null || !saved) return;
        bool inside = Inside(knight.transform.position + Vector3.up);
        bool lantern = LuminarDungeon.HasTool("lantern");
        if (inside && knight.Carried != null && knight.Carried.kind == "torch" && knight.Carried.lit)
        {
            knight.Carried.SetLit(false);
            LuminarJournal.Toast(gutter);
        }
        if (lamp != null) lamp.enabled = inside && lantern;
        amount = Mathf.MoveTowards(amount, inside ? 1f : 0f, Time.deltaTime * 1.5f);
        if (LuminarKnight.Diving) return;
        float end = Mathf.Lerp(baseEnd, lantern ? lampEnd : darkEnd, amount), start = Mathf.Lerp(baseStart, 0.5f, amount);
        RenderSettings.fog = baseOn || amount > 0.001f;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = start; RenderSettings.fogEndDistance = end;
        RenderSettings.fogColor = Color.Lerp(baseFog, darkColour, amount);
        RenderSettings.ambientLight = Color.Lerp(baseAmbient, lantern ? baseAmbient * 0.5f : darkAmbient, amount);
    }
}
