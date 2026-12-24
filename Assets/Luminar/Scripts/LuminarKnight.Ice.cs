using UnityEngine;

// The knight on ice (LuminarIce): a slide along the grid that only a wall or a pillar ends.
public sealed partial class LuminarKnight
{
    Vector3 iceDir;
    bool onIce;
    public bool OnIce => onIce;
    const float IceSpeed = 7.5f;

    // called with this frame's move; returns the move to make instead while on ice
    Vector3 IceMove(Vector3 move, Vector3 wish, float dt)
    {
        onIce = motor.isGrounded && LuminarIce.Under(transform.position);
        if (!onIce) { iceDir = Vector3.zero; return move; }
        if (iceDir == Vector3.zero)
        {
            if (wish.sqrMagnitude < 0.2f)   // standing on the ice: settle into the middle of the tile it stopped on
            {
                Vector3 at = transform.position; float gg = LuminarIce.Grid, lim = 3f * dt;
                return new Vector3(Mathf.Clamp(Mathf.Round(at.x / gg) * gg - at.x, -lim, lim), 0, Mathf.Clamp(Mathf.Round(at.z / gg) * gg - at.z, -lim, lim));
            }
            iceDir = Mathf.Abs(wish.x) >= Mathf.Abs(wish.z) ? new Vector3(Mathf.Sign(wish.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(wish.z));
            transform.rotation = Quaternion.LookRotation(iceDir);
        }
        // keep to the middle of the row of tiles it runs down, so the pillars stand square in its way
        Vector3 pos = transform.position, side = Vector3.zero;
        float g = LuminarIce.Grid;
        if (iceDir.x != 0f) side.z = Mathf.Clamp(Mathf.Round(pos.z / g) * g - pos.z, -4f * dt, 4f * dt);
        else side.x = Mathf.Clamp(Mathf.Round(pos.x / g) * g - pos.x, -4f * dt, 4f * dt);
        return iceDir * IceSpeed * dt + side;
    }

    // after the move: anything struck from the side ends the slide
    void IceHit(CollisionFlags touches) { if (onIce && (touches & CollisionFlags.Sides) != 0) iceDir = Vector3.zero; }
}
