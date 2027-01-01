using UnityEngine;

// A thing someone carries, as the artist painted it (Resources/Demons/<what>_painted, made by Tools/art/foes/props.py): Eldan's staff, the royal guards' halberd, the bard's lute.
// Its origin is where the hand takes it, +y toward its head. LuminarPike holds the long ones; the lute he holds himself, here.
[DefaultExecutionOrder(56)]
public sealed class LuminarCarried : MonoBehaviour
{
    public string what; public Transform player;   // player: whoever plays it, if it's played
    LuminarBody body; LuminarRig rig; LuminarBard bard; float strum;
    void Awake()
    {
        var s = LuminarPaintedFoe.Whole(what); if (s == null) return; foreach (var p in s.parts) { var g = new GameObject(what); g.transform.SetParent(transform, false); g.transform.localPosition = p.at; g.AddComponent<MeshFilter>().sharedMesh = p.mesh; g.AddComponent<MeshRenderer>().sharedMaterial = s.skin; }
        if (player != null) { body = player.GetComponent<LuminarBody>(); rig = player.GetComponent<LuminarRig>(); }
    }
    void LateUpdate()
    {
        if (player == null || body == null || rig == null) return; if (bard == null) bard = player.GetComponentInChildren<LuminarBard>(); var p = rig.pose; bool sits = p == LuminarRig.Pose.Sit, held = sits || p == LuminarRig.Pose.Stand || p == LuminarRig.Pose.Work; if (transform.childCount > 0 && transform.GetChild(0).gameObject.activeSelf != held) transform.GetChild(0).gameObject.SetActive(held); if (!held) return;
        bool plays = bard != null && bard.Busy; strum = plays ? strum + Time.deltaTime * 7.5f : 0f; float low = sits ? 0.95f - 0.55f : 0f;   // (a seat is 45 cm up)
        Vector3 up = player.TransformDirection(new Vector3(-0.86f, 0.48f, 0.12f)).normalized, face = Vector3.ProjectOnPlane(player.TransformDirection(new Vector3(0f, 0.12f, 1f)), up).normalized, at = player.TransformPoint(new Vector3(0.06f, 1.06f - low, 0.225f)); transform.SetPositionAndRotation(at, Quaternion.LookRotation(face, up));
        float s = player.lossyScale.y; LuminarGrip.Bones(body, player, false, at + up * (0.36f * s) - face * (0.01f * s), up, player.TransformDirection(new Vector3(-0.6f, -0.75f, 0.1f))); body.Fist(false, 0.55f);
        Vector3 pick = at + (up * -0.01f + Vector3.Cross(face, up) * (0.03f * Mathf.Sin(strum)) + face * 0.075f) * s; LuminarGrip.Bones(body, player, true, pick, player.TransformDirection(new Vector3(0.25f, -0.9f, 0.1f)), player.TransformDirection(new Vector3(0.9f, -0.35f, -0.2f))); body.Fist(true, 0.35f);
    }
}
