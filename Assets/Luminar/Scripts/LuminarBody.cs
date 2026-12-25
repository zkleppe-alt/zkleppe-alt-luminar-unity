using UnityEngine;

// The new body (Art/People, LuminarFolk) worn over a LuminarRig: the browser's BODY3 way. The rig goes on working out
// every pose in code as before (sitting on a bench or the ground, lying down, working, and for the knight climbing,
// swimming, riding...); its own boxes are hidden, and each frame the skeleton's bones take the rig's joints' turns from
// the rest pose. Where an animation clip does it better (standing, walking, running, talking), the clips play instead,
// and the two blend over a moment when one hands over to the other.
// Runs after LuminarRig (both in LateUpdate).
[DefaultExecutionOrder(50)]
public sealed class LuminarBody : MonoBehaviour
{
    public LuminarRig rig;
    public LuminarFolk folk;
    public Transform[] pivots;          // the rig's joints ...
    public Transform[] bones;           // ... and the skeleton's bones they turn (parents first)
    public Quaternion[] offsets;        // bone = pivot * offset (taken when both stood at rest)
    public Transform pelvis;            // follows the rig's hips in place too (sitting, lying, crouching)
    public Vector3 pelvisInHips;
    public Transform[] halves, halfOf;  // the pauldrons' joints: each turns 0.6 of the way with its arm, so a raised arm doesn't swing it out
    public Quaternion[] halfRest;
    public float blendTime = 0.3f;

    float w = -1f;

    // true while the rig, not a clip, should move the body
    bool RigPose()
    {
        if (rig == null) return false;
        if (folk == null || rig.pose == LuminarRig.Pose.Ride || rig.pose == LuminarRig.Pose.Surf || rig.pose == LuminarRig.Pose.Paddle) return true;   // a rider (or a surfer) is posed by the rig at any speed
        return rig.pose != LuminarRig.Pose.Stand && folk.Speed < 0.25f;
    }

    void LateUpdate()
    {
        if (bones == null || pivots == null || offsets == null) return;
        float want = RigPose() ? 1f : 0f;
        w = w < 0f ? want : Mathf.MoveTowards(w, want, Time.deltaTime / Mathf.Max(0.01f, blendTime));
        if (w <= 0.001f) return;
        if (pelvis != null && pivots.Length > 0 && pivots[0] != null)
        {
            Vector3 p = pivots[0].TransformPoint(pelvisInHips);
            pelvis.position = w >= 0.999f ? p : Vector3.Lerp(pelvis.position, p, w);
        }
        for (int i = 0; i < bones.Length; i++)
        {
            if (bones[i] == null || pivots[i] == null) continue;
            Quaternion r = pivots[i].rotation * offsets[i];
            bones[i].rotation = w >= 0.999f ? r : Quaternion.Slerp(bones[i].rotation, r, w);
        }
        if (halves != null && halfOf != null && halfRest != null)
            for (int i = 0; i < halves.Length; i++)
                if (halves[i] != null && halfOf[i] != null) { halves[i].localPosition = halfOf[i].localPosition; halves[i].localRotation = Quaternion.Slerp(halfRest[i], halfOf[i].localRotation, 0.6f); }
    }
}
