using UnityEngine;

// Stands the Homestead's smithy up in the forge's test scene (menu 34).
public sealed class LuminarForgeYard : MonoBehaviour
{
    void Start() { var l = new LuminarHomesteadArt.Look("smithy", transform); l.Solid(LuminarHomesteadRules.Get("smithy")); if (l.flame) { var g = new GameObject("Hearth"); g.transform.SetParent(transform, false); g.transform.localPosition = l.flameAt + Vector3.up * 0.6f; var f = g.AddComponent<Light>(); f.type = LightType.Point; f.color = new Color(1f, 0.6f, 0.28f); f.range = 7f; f.intensity = 2f; } }
}
