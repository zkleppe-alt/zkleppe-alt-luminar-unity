using UnityEngine;

// A guard and his spear: it stands on the ground at his right side and his hand is closed on it, whatever the rest of him is doing (breathing, talking, looking about); carried upright as he
// walks; put by when he sits or lies down. (It used to hang from the box figure's hand inside him, which stays where it is while the body you see moves: Zak, Dec 31, "the helmet and spear need
// some fitting to them".) After the body has taken its pose (LuminarBody).
[DefaultExecutionOrder(55)]
public sealed class LuminarPike : MonoBehaviour
{
    public Transform spear;          // its origin is where he holds it, +y toward the point
    public float grip = 1.05f;       // how far up it from the butt
    LuminarBody body; LuminarRig rig; float going;
    void Awake() { body = GetComponent<LuminarBody>(); rig = GetComponent<LuminarRig>(); }
    void LateUpdate()
    {
        if (spear == null || body == null || rig == null) return; var p = rig.pose; bool up = p == LuminarRig.Pose.Stand || p == LuminarRig.Pose.Work; if (spear.gameObject.activeSelf != up) spear.gameObject.SetActive(up); if (!up) { body.Fist(true, 0f); return; }
        going = Mathf.MoveTowards(going, body.folk != null && body.folk.Speed > 0.25f ? 1f : 0f, Time.deltaTime * 4f); Vector3 along = transform.TransformDirection(new Vector3(0.03f, 1f, 0.02f + 0.10f * going)).normalized, at = transform.TransformPoint(new Vector3(0.37f, grip + 0.10f * going, 0.17f)), pole = transform.TransformDirection(new Vector3(0.7f, -0.55f, -0.45f));
        Vector3 palm = LuminarGrip.Bones(body, transform, true, at, along, pole); body.Fist(true, 1f); if ((palm - at).sqrMagnitude > 1e-5f) at = palm; spear.SetPositionAndRotation(at, Quaternion.LookRotation(Vector3.Cross(transform.right, along), along));
    }
}
