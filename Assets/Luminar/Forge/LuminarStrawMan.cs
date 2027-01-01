using System.Collections.Generic;
using UnityEngine;

// The straw man at a smithy: takes a blow, shows what it was worth, and rocks back on his pole.
public sealed class LuminarStrawMan : MonoBehaviour
{
    public static readonly List<LuminarStrawMan> Live = new List<LuminarStrawMan>();
    Transform body; float lean, speed; Vector3 away = Vector3.forward;
    public static GameObject Make(Transform under, Vector3 at, bool real)
    {
        var g = LuminarHuntArt.Put("Straw man", under, LuminarHomesteadArt.MeshOf("straw")); g.transform.localPosition = at; if (!real) return g; var root = new GameObject("Straw man (to strike)"); root.transform.SetParent(under, false); root.transform.localPosition = at; g.transform.SetParent(root.transform, true);
        var c = root.AddComponent<CapsuleCollider>(); c.radius = 0.24f; c.height = 1.8f; c.center = new Vector3(0, 0.9f, 0); root.AddComponent<LuminarStrawMan>().body = g.transform; return root;
    }
    void Awake() { if (body == null && transform.childCount > 0) body = transform.GetChild(0); }
    void OnEnable() => Live.Add(this);
    void OnDisable() => Live.Remove(this);
    public void Struck(int damage, Vector3 from)
    {
        LuminarFx.Pop(gameObject, damage.ToString(), LuminarFx.Damage, true); away = from; speed += 2f + Mathf.Min(damage, 40) * 0.1f; LuminarHuntSound.Play("wood", 0.4f);
    }
    public void Rock(Vector3 way, float hard) { away = way; speed += hard; }   // another's blow (LuminarDrill): no number for it
    void Update()
    {
        if (body == null || Mathf.Abs(lean) < 0.0005f && Mathf.Abs(speed) < 0.005f) return; float left = Mathf.Min(Time.deltaTime, 0.1f); while (left > 0f) { float h = Mathf.Min(left, 0.02f); speed += (-lean * 90f - speed * 5f) * h; lean += speed * h; left -= h; }
        Vector3 axis = Vector3.Cross(Vector3.up, away); if (axis.sqrMagnitude > 0.001f) body.rotation = Quaternion.AngleAxis(lean * 32f, axis.normalized) * transform.rotation;
    }
}
