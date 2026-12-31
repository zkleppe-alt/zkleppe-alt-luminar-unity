using UnityEngine;

// Parkour: climbing onto ledges, vaulting rails, catching a ledge mid-jump, hanging and shimmying along it, pulling up,
// lowering himself over an edge, and climbing ivy and ladders. The measures are in LuminarMoves.
//   Walk into a waist-high ledge: climb onto it.  Sprint at a low rail: vault it.
//   Jump at a high ledge (or across a gap at one): catch it and hang.
//   Hanging: W or Space pull up · A / D along the ledge · S or Ctrl let go.
//   Crouch (Ctrl) and walk to an edge: he stops at it; keep walking and he lowers himself to hang.
//   Walk into ivy or a ladder: climb. W / S up and down, A / D sideways (ivy), Space jump off, Ctrl let go; over the top by himself.
//   Ctrl: crouch low (1.15 m) to get under things; he stands back up only where there's room. Ctrl while sprinting: slide.
//   Z: sit down where he stands; Z again: lie down; Z, Space or walking: up again. E on a bench, chair or bed: sit or lie on it.
//   E by a horse: mount. Riding: W A S D, V to gallop, Space to jump; Z or Ctrl to get down.
//   With the Shepherd's Staff: sprint and jump to vault, about 7 m across and up to 2.4 m up (or catch a ledge further).
//   Deep water (chest high): he swims. Swim into a bank or a low wall to climb out.
//   Diving: swimming, Space or Ctrl takes him under. Under the water: Space up, Ctrl down, W A S D along; he stays at his depth,
//   can pick things up off the bottom (E), and has about 20 s of breath (then he's pushed up, and it hurts). Running into
//   deep water at a sprint, he goes in head first with a fast shallow glide.
public sealed partial class LuminarKnight
{
    public enum Moves { Free, Hang, Climb, Mantle, Swim, Sit, Lie, Ride, Work }
    public Moves Move { get; private set; }
    public void Upright() { if (Move != Moves.Free) { Move = Moves.Free; Rest = null; noGrabUntil = Time.time + 0.5f; } vy = -2f; feedback = ""; }   // on his feet again, whatever he was hanging from (LuminarFallen)
    public bool Traversing => Move != Moves.Free;

    float groundedAt = -9f, jumpPressedAt = -9f, pushAt = -1f, dropAt = -1f, noGrabUntil, modeSince;
    bool hangReleased;      // forward let go of since he caught the ledge (so holding W from the jump doesn't pull him straight up)
    float slideLeft, glideT = -1f;
    Vector3 glideDir;
    Vector3 slideDir;
    Transform body;         // everything you see of him; squashed when crouching (the stand-in capsule only)
    LuminarRig rig;         // the jointed body, when he has one: it does the crouching, sitting and lying itself
    float rollAt = -9f, seatHeight;

    // what the body needs to know to move like him
    public bool Crouching => crouch;
    public bool IsSliding => slideLeft > 0f;
    public bool Sprinting => sprint;
    public bool Guarding => guarding;
    public bool Grounded => motor != null && motor.enabled && motor.isGrounded;
    public float VerticalSpeed => vy;
    public float SwingT => swingLeft > 0f ? 1f - swingLeft / SwingTime : -1f;
    public float RollT => Time.time - rollAt < 0.45f ? (Time.time - rollAt) / 0.45f : -1f;
    public float SeatHeight => seatHeight;
    Vector3 wallN;          // the face he's on looks this way: out, toward him
    float ledgeY;
    Vector3 mFrom, mCtrl, mTo; float mT, mDur;

    const float R = LuminarScale.ActorRadius;
    const QueryTriggerInteraction NoTriggers = QueryTriggerInteraction.Ignore;
    static int Mask => Physics.DefaultRaycastLayers;
    static bool Solidish(Collider c) => c != null && !c.isTrigger && !(c is CharacterController);

    // overlap tests that ignore the knight himself (and the other folk: their capsules move)
    static bool Blocked(Vector3 a, Vector3 b, float r)
    {
        foreach (Collider c in Physics.OverlapCapsule(a, b, r, Mask, NoTriggers)) if (Solidish(c)) return true;
        return false;
    }
    static bool BlockedSphere(Vector3 p, float r)
    {
        foreach (Collider c in Physics.OverlapSphere(p, r, Mask, NoTriggers)) if (Solidish(c)) return true;
        return false;
    }

    const float CrouchHeight = 1.15f;

    void InitMoves()
    {
        // gather what you see of him under one "Body" so a crouch can squash it without squashing the capsule
        body = new GameObject("Body").transform;
        body.SetParent(transform, false);
        var kids = new System.Collections.Generic.List<Transform>();
        foreach (Transform c in transform) if (c != body) kids.Add(c);
        foreach (Transform c in kids) c.SetParent(body, true);
        rig = GetComponent<LuminarRig>();
        carryPoint = new GameObject("Carry Point").transform;      // held in front, at the chest
        carryPoint.SetParent(transform, false);
        carryPoint.localPosition = new Vector3(0, 1.15f, 0.62f);
    }

    // crouch down, or stand back up (only if there's headroom); true when he ends up as asked
    bool SetCrouch(bool down)
    {
        if (down == crouch) return true;
        if (!down && Blocked(transform.position + Vector3.up * (CrouchHeight - 0.1f), transform.position + Vector3.up * (LuminarScale.KnightHeight - R), R * 0.95f))
        { feedback = "No room to stand up here."; return false; }
        crouch = down;
        float h = down ? CrouchHeight : LuminarScale.KnightHeight;
        motor.height = h; motor.center = new Vector3(0, h / 2f, 0);
        if (body != null && rig == null) body.localScale = new Vector3(1f, down ? CrouchHeight / LuminarScale.KnightHeight : 1f, 1f);
        return true;
    }

    void ToggleCrouch(Vector3 wish)
    {
        if (crouch) { SetCrouch(false); return; }
        if (sprint && motor.isGrounded && wish.sqrMagnitude > 0.25f)
        {
            slideLeft = LuminarMoves.SlideTime; slideDir = wish.normalized;
            transform.rotation = Quaternion.LookRotation(slideDir);
            feedback = "Slide";
        }
        else sprint = false;
        SetCrouch(true);
    }

    bool Sliding(ref Vector3 move, float dt)
    {
        if (slideLeft <= 0f) return false;
        slideLeft -= dt;
        float u = Mathf.Clamp01(slideLeft / LuminarMoves.SlideTime);
        move = slideDir * (baseSpeed * actorPace * Mathf.Lerp(0.5f, 1.35f, u) * dt);
        if (slideLeft <= 0f && sprint && !SetCrouch(false)) sprint = false;   // up and running again, if there's room
        return true;
    }

    // stand straight for a move that needs the whole body (hanging, climbing, swimming)
    void ForceStand()
    {
        slideLeft = 0f;
        if (!crouch) return;
        crouch = false;
        motor.height = LuminarScale.KnightHeight; motor.center = new Vector3(0, LuminarScale.KnightHeight / 2f, 0);
        if (body != null && rig == null) body.localScale = Vector3.one;
    }

    // ---------- looking ----------

    // A ledge ahead: the wall face (at the top), which way it faces, and the top, with room to stand up there.
    bool FindLedge(Vector3 feet, Vector3 dir, float minUp, float maxUp, float reach, out Vector3 face, out Vector3 n, out float top, bool stand = true) =>
        FindWallTop(feet, dir, minUp, maxUp, reach, out face, out n, out top, stand) || FindLip(feet, dir, minUp, maxUp, reach, out face, out n, out top, stand);

    // An edge with no wall under it (a balcony, a deck, a dock, a wall-walk, the eaves): felt for from above, then its front found just under its top. The nearest and highest he can hold.
    bool FindLip(Vector3 feet, Vector3 dir, float minUp, float maxUp, float reach, out Vector3 face, out Vector3 n, out float top, bool stand)
    {
        face = n = Vector3.zero; top = 0f; dir.y = 0f; if (dir.sqrMagnitude < 1e-4f) return false; dir.Normalize(); float from = feet.y + maxUp + 0.12f;
        for (float d = R + 0.08f; d <= reach + 0.12f; d += 0.12f)
        {
            Vector3 over = feet + dir * d; if (!Physics.Raycast(new Vector3(over.x, from, over.z), Vector3.down, out RaycastHit t, maxUp + 0.12f - minUp, Mask, NoTriggers) || !Solidish(t.collider) || t.normal.y < 0.7f) continue;
            top = t.point.y; Vector3 back = feet; back.y = top - 0.05f; if (!Physics.Raycast(back, dir, out RaycastHit w, d + 0.1f, Mask, NoTriggers) || !Solidish(w.collider)) continue;
            n = w.normal; if (Mathf.Abs(n.y) > 0.6f) continue; n.y = 0f; n.Normalize(); if (Vector3.Dot(n, dir) > -0.35f) continue;
            face = new Vector3(w.point.x, top, w.point.z); if (stand ? RoomToStand(face - n * (R + 0.15f)) : !BlockedSphere(face - n * 0.1f + Vector3.up * 0.3f, 0.15f)) return true;
        }
        return false;
    }

    bool FindWallTop(Vector3 feet, Vector3 dir, float minUp, float maxUp, float reach, out Vector3 face, out Vector3 n, out float top, bool stand)
    {
        face = n = Vector3.zero; top = 0f;
        dir.y = 0f; if (dir.sqrMagnitude < 1e-4f) return false; dir.Normalize();
        Vector3 o = feet + Vector3.up * Mathf.Max(0.2f, minUp - 0.15f);
        if (!Physics.Raycast(o, dir, out RaycastHit w, reach, Mask, NoTriggers) || !Solidish(w.collider)) return false;
        n = w.normal; if (Mathf.Abs(n.y) > 0.45f) return false;
        n.y = 0f; n.Normalize();
        if (Vector3.Dot(n, dir) > -0.5f) return false;   // only a wall he's facing
        Vector3 inside = w.point - n * 0.12f;   // just past the face: a thin rail has a top too
        float startY = feet.y + maxUp + 0.5f;
        if (!Physics.Raycast(new Vector3(inside.x, startY, inside.z), Vector3.down, out RaycastHit t, maxUp + 0.8f - minUp, Mask, NoTriggers)
            || !Solidish(t.collider) || t.normal.y < 0.7f) return false;
        top = t.point.y;
        if (top < feet.y + minUp || top > feet.y + maxUp) return false;
        face = new Vector3(w.point.x, top, w.point.z);
        if (stand) return RoomToStand(face - n * (R + 0.15f));
        // to hang from it there need only be a lip to hold: clear just above the edge
        return !BlockedSphere(face - n * 0.1f + Vector3.up * 0.3f, 0.15f);
    }

    static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude < 1e-4f ? Vector3.forward : v; }

    internal static bool ClearAt(Vector3 feet) => !Blocked(feet + Vector3.up * 0.62f, feet + Vector3.up * 1.45f, 0.17f);   // from the knee up: somewhere to stand before a seat (LuminarRest)

    static bool RoomToStand(Vector3 feet) =>
        !Blocked(feet + Vector3.up * (R + 0.08f), feet + Vector3.up * (LuminarScale.KnightHeight - R), R * 0.95f);

    static bool RoomToHang(Vector3 feet) =>
        !Blocked(feet + Vector3.up * (R + 0.05f), feet + Vector3.up * (LuminarScale.KnightHeight - R), R * 0.85f);

    bool FindClimbable(Vector3 feet, Vector3 dir, float height, out Vector3 n, out float distance)
    {
        n = Vector3.zero; distance = 0f;
        dir.y = 0f; if (dir.sqrMagnitude < 1e-4f) return false; dir.Normalize();
        if (!Physics.Raycast(feet + Vector3.up * height, dir, out RaycastHit h, R + 0.5f, Mask, NoTriggers) || !Solidish(h.collider)) return false;
        if (h.collider.GetComponentInParent<LuminarClimbable>() == null) return false;
        n = h.normal; n.y = 0f; if (n.sqrMagnitude < 1e-4f) return false; n.Normalize();
        distance = h.distance;
        return Vector3.Dot(n, dir) < -0.5f;
    }

    bool Ladder(Vector3 feet, Vector3 dir)
    {
        return Physics.Raycast(feet + Vector3.up * 1.0f, dir, out RaycastHit h, R + 0.6f, Mask, NoTriggers)
               && h.collider.GetComponentInParent<LuminarClimbable>() is LuminarClimbable c && c.ladder;
    }

    // how far the middle of the ladder is to his right: he climbs up the middle of it, whichever side he took hold of, so the gap at the top is over his head
    float OffLadder(Vector3 feet, Vector3 dir, Vector3 right) =>
        Physics.Raycast(feet + Vector3.up * 1.0f, dir, out RaycastHit h, R + 0.6f, Mask, NoTriggers) ? Vector3.Dot(h.collider.bounds.center - feet, right) : 0f;

    // the top of a ladder over the edge ahead of him: walk at it and he climbs down
    bool DownLadder(Vector3 feet, Vector3 dir)
    {
        if (!Physics.Raycast(feet + dir * (R + 1.2f) + Vector3.down * 1.2f, -dir, out RaycastHit h, R + 1.2f, Mask, NoTriggers)
            || !(h.collider.GetComponentInParent<LuminarClimbable>() is LuminarClimbable c) || !c.ladder) return false;
        Vector3 n = h.normal; n.y = 0f; if (n.sqrMagnitude < 1e-4f) return false; n.Normalize(); if (Vector3.Dot(n, dir) < 0.6f) return false;
        Vector3 right = Vector3.Cross(Vector3.up, -n); float off = Vector3.Dot(h.collider.bounds.center - feet, right); if (Mathf.Abs(off) > 0.9f) return false;
        ForceStand(); Move = Moves.Mantle; modeSince = Time.time; vy = 0f; sprint = false; wallN = n; ontoLadder = true;
        mFrom = feet; mTo = h.point + right * Vector3.Dot(h.collider.bounds.center - h.point, right) + n * (R + 0.05f); mTo.y = Mathf.Min(feet.y, h.collider.bounds.max.y) - 1.25f;
        mCtrl = new Vector3(mTo.x, feet.y + 0.1f, mTo.z); mT = 0f; mDur = 0.6f;
        transform.rotation = Quaternion.LookRotation(-n); motor.enabled = false; feedback = "Down the ladder";
        return true;
    }
    bool ontoLadder;

    bool Held(ref float since, float seconds)
    {
        if (since < 0f) since = Time.time;
        return Time.time - since >= seconds;
    }

    // ---------- starting a move (called after the ordinary walk) ----------

    bool TryTraverse(Vector3 wish)
    {
        if (LuminarWaterBody.SurfaceAt(transform.position, out float surface) && surface - transform.position.y > LuminarMoves.SwimDepth)
        {
            if (Carried != null) Drop(Vector3.zero);   // can't swim holding it
            bool running = sprint && wish.sqrMagnitude > 0.25f; StartSwim(running ? wish.normalized : Vector3.zero); return true;
        }
        if (Time.time < noGrabUntil || Carried != null) return false;   // hands full: no climbing
        bool pushing = wish.sqrMagnitude > 0.25f;
        if (!pushing) { pushAt = -1f; return false; }
        Vector3 dir = wish.normalized, feet = transform.position;

        if (FindClimbable(feet, dir, 1.0f, out Vector3 cn, out _))
        {
            if (!motor.isGrounded || Held(ref pushAt, LuminarMoves.PushToClimb)) { StartClimb(cn); return true; }
            return false;
        }
        if (motor.isGrounded)
        {
            if (FindLedge(feet, dir, LuminarMoves.StepUp, LuminarMoves.ClimbOnMax, R + 0.35f, out Vector3 face, out Vector3 n, out float top))
            {
                if (sprint && top - feet.y <= LuminarMoves.VaultMax && TryVault(feet, face, n, top)) return true;
                if (Held(ref pushAt, LuminarMoves.PushToClimb)) { StartMantle(face, n, top, 0.32f); return true; }
                return false;
            }
            pushAt = -1f;
            return false;
        }
        // in the air: climb straight onto something low, or catch a ledge at hand height
        if (vy < 3.5f)
        {
            if (FindLedge(feet, dir, 0.3f, 1.55f, R + 0.45f, out Vector3 face, out Vector3 n, out float top))
            { StartMantle(face, n, top, 0.28f); return true; }
            if (FindLedge(feet, dir, 1.55f, LuminarMoves.HangReach + 0.35f, R + 0.45f, out face, out n, out top, stand: false))
                return StartHang(face, n, top);
        }
        return false;
    }

    // crouched at an edge: stop there; keep going and he lowers himself over it to hang
    Vector3 EdgeGuard(Vector3 move, Vector3 wish)
    {
        if (slideLeft > 0f || !motor.isGrounded || wish.sqrMagnitude < 0.05f) { dropAt = -1f; return move; }
        Vector3 dir = wish.normalized, feet = transform.position;
        if ((crouch || !sprint) && Carried == null && Move == Moves.Free && !Physics.Raycast(feet + dir * (R + 0.3f) + Vector3.up * 0.3f, Vector3.down, 1.6f, Mask, NoTriggers) && DownLadder(feet, dir)) { dropAt = -1f; return Vector3.zero; }
        if (!crouch) { dropAt = -1f; return move; }
        if (Physics.Raycast(feet + dir * (R + 0.2f) + Vector3.up * 0.3f, Vector3.down, 1.1f, Mask, NoTriggers)) { dropAt = -1f; return move; }
        feedback = "At the edge. Keep going to lower yourself over.";
        if (Held(ref dropAt, LuminarMoves.PushToDrop)
            && Physics.Raycast(feet + dir * (R + 0.6f) + Vector3.down * 0.3f, -dir, out RaycastHit e, R + 0.8f, Mask, NoTriggers)
            && Solidish(e.collider) && Vector3.Dot(e.normal, dir) > 0.5f)
        {
            Vector3 n = e.normal; n.y = 0f; n.Normalize();
            dropAt = -1f;
            if (StartHang(new Vector3(e.point.x, feet.y, e.point.z), n, feet.y)) return Vector3.zero;
        }
        float ahead = Vector3.Dot(move, dir);
        return ahead > 0f ? move - dir * ahead : move;
    }

    bool StartHang(Vector3 face, Vector3 n, float top)
    {
        Vector3 feet = face + n * (R + 0.04f); feet.y = top - LuminarMoves.HangReach;
        // ground right under him: it's a ledge to climb from standing, not one to hang from
        if (Physics.Raycast(feet + Vector3.up * LuminarMoves.HangReach, Vector3.down, out RaycastHit g, LuminarMoves.HangReach - 0.05f, Mask, NoTriggers) && Solidish(g.collider))
        {
            if (top - g.point.y <= LuminarMoves.ClimbOnMax + 0.2f) { StartMantle(face, n, top, 0.32f); return true; }
            return false;
        }
        if (!RoomToHang(feet)) return false;
        ForceStand(); Vaulting = false;
        Move = Moves.Hang; modeSince = Time.time; wallN = n; ledgeY = top; vy = 0f; sprint = false; hangReleased = false;
        Pose(feet, -n);
        feedback = "Hanging. W / Space pull up · A / D along · S / Ctrl let go";
        return true;
    }

    void StartMantle(Vector3 face, Vector3 n, float top, float seconds)
    {
        ForceStand();
        Move = Moves.Mantle; modeSince = Time.time; vy = 0f;
        mFrom = transform.position;
        mTo = face - n * (R + 0.15f); mTo.y = top + 0.02f;
        mCtrl = new Vector3(mFrom.x, top + 0.35f, mFrom.z);
        mT = 0f; mDur = Mathf.Max(0.15f, seconds);
        transform.rotation = Quaternion.LookRotation(-n);
        motor.enabled = false;
        feedback = "Climb";
    }

    bool TryVault(Vector3 feet, Vector3 face, Vector3 n, float top)
    {
        // thin enough to go over: the far side drops back down within a vault's width
        Vector3 beyond = face - n * LuminarMoves.VaultThick;
        if (!Physics.Raycast(new Vector3(beyond.x, top + 0.3f, beyond.z), Vector3.down, out RaycastHit land, top - feet.y + 1.2f, Mask, NoTriggers)) return false;
        if (land.point.y > top - 0.4f || !RoomToStand(land.point)) return false;
        Move = Moves.Mantle; modeSince = Time.time; vy = 0f;
        mFrom = feet; mTo = land.point + Vector3.up * 0.02f;
        Vector3 over = face - n * 0.35f; mCtrl = new Vector3(over.x, top + 0.7f, over.z);
        mT = 0f; mDur = 0.38f;
        transform.rotation = Quaternion.LookRotation(-n);
        motor.enabled = false;
        feedback = "Vault";
        return true;
    }

    void StartClimb(Vector3 n)
    {
        ForceStand();
        Move = Moves.Climb; modeSince = Time.time; wallN = n; vy = 0f; sprint = false;
        transform.rotation = Quaternion.LookRotation(-n);
        feedback = Ladder(transform.position, -n) ? "Ladder. W / S up and down · Space jump off · Ctrl let go"
                                                  : "Climbing. W / S / A / D · Space jump off · Ctrl let go";
    }

    void StartSwim(Vector3 runningDir)
    {
        ForceStand(); Vaulting = false;
        Move = Moves.Swim; modeSince = Time.time; vy = 0f; sprint = false; glideT = -1f; underwater = false;
        feedback = "Swimming. Space dives under · swim into a bank to climb out";
        if (runningDir != Vector3.zero) StartGlide(runningDir);   // in at a run: a shallow dive
    }

    void StartGlide(Vector3 dir)
    {
        glideT = 0f; glideDir = dir;
        transform.rotation = Quaternion.LookRotation(dir);
        feedback = "Shallow dive";
    }

    void Pose(Vector3 feet, Vector3 facing)
    {
        motor.enabled = false;
        transform.SetPositionAndRotation(feet, Quaternion.LookRotation(facing));
        motor.enabled = true;
    }

    void LetGo(float push)
    {
        Move = Moves.Free; vy = 0f; noGrabUntil = Time.time + 0.4f;
        if (motor.enabled && push > 0f) motor.Move(wallN * push);
    }

    // ---------- while hanging, climbing or pulling up ----------

    void TraverseUpdate(Vector3 wish, Vector2 axes, bool jumpPressed, bool crouchPressed, bool sprintPressed, float dt)
    {
        if (Move == Moves.Sit || Move == Moves.Lie) { SeatedUpdate(wish, jumpPressed, crouchPressed); return; }
        if (Move == Moves.Work) { WorkUpdate(jumpPressed || crouchPressed, dt); return; }
        if (Move == Moves.Ride) { if (SitKey() || crouchPressed) Dismount(); return; }
        if (Move == Moves.Swim) { SwimUpdate(wish, jumpPressed, crouchPressed, sprintPressed, dt); return; }
        if (Move == Moves.Mantle)
        {
            mT += dt / mDur;
            float u = Mathf.Clamp01(mT), e = u * u * (3f - 2f * u);
            Vector3 a = Vector3.Lerp(mFrom, mCtrl, e), b = Vector3.Lerp(mCtrl, mTo, e);
            transform.position = Vector3.Lerp(a, b, e);
            if (u >= 1f) { transform.position = mTo; motor.enabled = true; Move = Moves.Free; vy = -2f; groundedAt = Time.time; if (ontoLadder) { ontoLadder = false; StartClimb(wallN); } }
            return;
        }

        Vector3 feet = transform.position;
        if (Move == Moves.Hang)
        {
            Vector3 along = Vector3.Cross(Vector3.up, wallN);      // sideways along the wall
            float side = Vector3.Dot(wish, along), into = Vector3.Dot(wish, -wallN);
            if (crouchPressed || into < -0.6f) { LetGo(0.12f); feedback = "Let go"; return; }
            if (into < 0.3f) hangReleased = true;
            if (jumpPressed || (hangReleased && into > 0.6f))
            {
                Vector3 face = feet - wallN * (R + 0.04f); face.y = ledgeY;
                if (RoomToStand(face - wallN * (R + 0.15f))) { StartMantle(face, wallN, ledgeY, 0.5f); return; }
                feedback = "No room to stand up there.";
            }
            if (Mathf.Abs(side) > 0.2f)
            {
                Vector3 step = feet + along * (Mathf.Sign(side) * Mathf.Min(1f, Mathf.Abs(side)) * LuminarMoves.ShimmySpeed * dt);
                if (FindLedge(step, -wallN, LuminarMoves.HangReach - 0.45f, LuminarMoves.HangReach + 0.3f, R + 0.5f, out Vector3 f2, out Vector3 n2, out float t2, stand: false))
                {
                    Vector3 p = f2 + n2 * (R + 0.04f); p.y = t2 - LuminarMoves.HangReach;
                    if (RoomToHang(p)) { wallN = n2; ledgeY = t2; Pose(p, -n2); }
                }
            }
            return;
        }

        // climbing ivy or a ladder
        bool ladder = Ladder(feet, -wallN);
        if (crouchPressed) { LetGo(0.15f); feedback = "Let go"; return; }
        if (jumpPressed)
        {
            Move = Moves.Free; noGrabUntil = Time.time + 0.45f;
            motor.Move(wallN * 0.4f);
            transform.rotation = Quaternion.LookRotation(wallN);
            vy = JumpVelocity * 0.6f;
            feedback = "Jump off";
            return;
        }
        float upIn = axes.y, sideIn = ladder ? 0f : axes.x;
        Vector3 right = transform.right;
        Vector3 delta = Vector3.up * (upIn * LuminarMoves.ClimbSpeed * dt) + right * (sideIn * LuminarMoves.ClimbSpeed * 0.75f * dt);
        Vector3 next = feet + delta;
        if (FindClimbable(next, -wallN, 1.0f, out Vector3 n, out float dist))
        {
            wallN = n;
            Vector3 hold = -wallN * (dist - (R + 0.05f));            // keep a hand's distance from the surface
            if (ladder) hold += right * Mathf.Clamp(OffLadder(feet, -wallN, right), -1.5f * dt, 1.5f * dt);
            motor.Move(delta + hold);
            transform.rotation = Quaternion.LookRotation(-wallN);
            if (upIn < -0.1f && motor.isGrounded) { Move = Moves.Free; feedback = ""; }
            return;
        }
        if (upIn > 0.1f)    // run out of ivy going up: over the top
        {
            if (FindLedge(feet, -wallN, 0.3f, 2.4f, R + 0.6f, out Vector3 face, out Vector3 n3, out float top)) { StartMantle(face, n3, top, 0.45f); return; }
            if (ladder) foreach (Vector3 way in new[] { right, -right, wallN })   // up through a hatch: the floor to step off onto is beside him, or behind
                if (FindLedge(feet, way, 0.3f, 2.4f, R + 1.0f, out face, out n3, out top)) { StartMantle(face, n3, top, 0.6f); return; }
        }
        else if (upIn < -0.1f && Physics.Raycast(feet + Vector3.up * 0.1f, Vector3.down, 0.35f, Mask, NoTriggers)) { Move = Moves.Free; feedback = ""; }
    }

    // ---------- swimming, and under the water ----------

    bool underwater;
    float breath = LuminarMoves.Breath, diveKick, drownTick, underSince;
    public bool Underwater => Move == Moves.Swim && underwater;
    public static bool Diving { get; private set; }   // the knight is under the water (things on the bottom can be picked up)
    public float BreathLeft => breath / LuminarMoves.Breath;

    void SwimUpdate(Vector3 wish, bool jumpPressed, bool crouchPressed, bool sprintPressed, float dt)
    {
        Vector3 feet = transform.position;
        if (sprintPressed) sprint = !sprint;
        if (!LuminarWaterBody.SurfaceAt(feet, out float surface)) { Surface(); Move = Moves.Free; return; }
        float floatY = surface - LuminarMoves.SwimFloat;

        if (!underwater)
        {
            breath = Mathf.Min(LuminarMoves.Breath, breath + LuminarMoves.Breath * 0.5f * dt);
            // shallow enough to stand (the bottom right under him): wade out
            if (Physics.Raycast(feet + Vector3.up * 0.6f, Vector3.down, out RaycastHit bed, 0.9f, Mask, NoTriggers) && Solidish(bed.collider)
                && surface - bed.point.y < LuminarMoves.SwimDepth - 0.1f)
            { Move = Moves.Free; vy = 0f; feedback = ""; return; }
            // climb out onto a bank or a low wall
            if (glideT < 0f && wish.sqrMagnitude > 0.25f && FindLedge(feet, wish, 0.6f, 2.1f, R + 0.45f, out Vector3 face, out Vector3 n, out float top))
            { StartMantle(face, n, top, 0.45f); return; }
        }

        // a running dive in: head first, just under the surface, fast and slowing; steer a little
        if (glideT >= 0f)
        {
            glideT += dt;
            float u = Mathf.Clamp01(glideT / LuminarMoves.GlideTime);
            if (wish.sqrMagnitude > 0.25f) glideDir = Vector3.RotateTowards(glideDir, wish.normalized, 1.2f * dt, 0f);
            Vector3 g = glideDir * (baseSpeed * actorPace * Mathf.Lerp(1.5f, 0.5f, u) * dt);
            g.y = (floatY - LuminarMoves.GlideDepth * Mathf.Sin(Mathf.PI * u) - feet.y) * Mathf.Min(1f, 6f * dt);
            transform.rotation = Quaternion.LookRotation(glideDir);
            motor.Move(g);
            if (u >= 1f) { glideT = -1f; feedback = "Swimming. Space or Ctrl dives under"; }
            return;
        }

        var kb = UnityEngine.InputSystem.Keyboard.current; var pad = UnityEngine.InputSystem.Gamepad.current;
        bool upHeld = (kb != null && kb.spaceKey.isPressed) || (pad != null && pad.buttonSouth.isPressed);
        bool downHeld = (kb != null && kb.leftCtrlKey.isPressed) || (pad != null && (pad.rightStickButton.isPressed || pad.leftTrigger.isPressed));
        float speed = baseSpeed * actorPace * (sprint ? 0.62f : 0.42f);
        Vector3 move = wish * (speed * (underwater ? 0.8f : 1f) * dt);
        if (wish.sqrMagnitude > 0f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(wish), 540f * dt);

        if (!underwater)
        {
            if (jumpPressed || crouchPressed) { GoUnder(); }
            else { move.y = (floatY - feet.y) * Mathf.Min(1f, 5f * dt); motor.Move(move); return; }
        }

        // under the water: Space up, Ctrl down, otherwise he stays at his depth; the breath runs down
        float vert = (upHeld ? 1f : 0f) - (downHeld ? 1f : 0f);
        if (diveKick > 0f) { diveKick -= dt; vert = Mathf.Min(vert, -1f); }
        breath -= dt;
        if (breath <= 0f)
        {
            breath = 0f; vert = 1f;                       // out of breath: up he goes, and it hurts
            drownTick -= dt;
            if (drownTick <= 0f) { drownTick = 1f; Health.Hurt(LuminarMoves.DrownDamage); LuminarFx.Pop(gameObject, $"-{LuminarMoves.DrownDamage}", LuminarFx.Hurt, true); }
        }
        move.y = vert * LuminarMoves.UnderSpeed * dt;
        if (feet.y + move.y >= floatY && Time.time - underSince > 0.5f && vert >= 0f) { move.y = floatY - feet.y; Surface(); }
        motor.Move(move);
        if (underwater)
        {
            int dots = Mathf.CeilToInt(BreathLeft * 10f);
            feedback = "Breath " + new string('●', dots) + new string('○', 10 - dots) + "   Space up · Ctrl down · E pick up";
        }
    }

    void GoUnder()
    {
        underwater = true; Diving = true; underSince = Time.time; diveKick = 0.45f; drownTick = 1f;
        feedback = "Under the water";
        UnderwaterLook(true);
    }

    void Surface()
    {
        if (!underwater) return;
        underwater = false; Diving = false;
        UnderwaterLook(false);
        feedback = breath <= 0.01f ? "Gasping for air." : "Swimming. Space or Ctrl dives under";
    }

    // under the water the world goes green-blue and close
    bool fogSaved, oldFog; Color oldFogColor; FogMode oldFogMode; float oldDensity, oldStart, oldEnd;
    void UnderwaterLook(bool under)
    {
        if (under)
        {
            if (!fogSaved) { fogSaved = true; oldFog = RenderSettings.fog; oldFogColor = RenderSettings.fogColor; oldFogMode = RenderSettings.fogMode; oldDensity = RenderSettings.fogDensity; oldStart = RenderSettings.fogStartDistance; oldEnd = RenderSettings.fogEndDistance; }
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential; RenderSettings.fogDensity = 0.11f;
            RenderSettings.fogColor = new Color(0.12f, 0.32f, 0.36f);
        }
        else if (fogSaved)
        {
            fogSaved = false;
            RenderSettings.fog = oldFog; RenderSettings.fogColor = oldFogColor; RenderSettings.fogMode = oldFogMode;
            RenderSettings.fogDensity = oldDensity; RenderSettings.fogStartDistance = oldStart; RenderSettings.fogEndDistance = oldEnd;
        }
    }

    void OnDisable() { Diving = false; UnderwaterLook(false); }

    // ---------- sitting, lying down, riding ----------

    Vector3 standSpot; bool seatedOnSomething; float seatedAt;
    public LuminarSteed Steed { get; private set; }

    static bool SitKey()
    {
        var kb = UnityEngine.InputSystem.Keyboard.current; var pad = UnityEngine.InputSystem.Gamepad.current;
        return (kb != null && kb.zKey.wasPressedThisFrame) || (pad != null && pad.dpad.down.wasPressedThisFrame);
    }

    // Z on the ground: sit where he stands
    bool TrySitOnGround()
    {
        if (!SitKey() || !motor.isGrounded || swingLeft > 0f || dodgeLeft > 0f || Carried != null) return false;
        ForceStand();
        standSpot = transform.position; seatedOnSomething = false;
        Seat(Moves.Sit, transform.position, transform.eulerAngles.y, 0f);
        return true;
    }

    // sit on a bench or chair, or lie on a bed (from a use point); seatTop is the top of the seat or the bed
    public LuminarRest Rest { get; private set; }   // how far he is into sitting or lying down on something (LuminarRest); nothing on the ground
    public void SitOn(Vector3 seatTop, float bedYaw, bool lie, LuminarSeat kind = LuminarSeat.Bench, float half = 0.55f)
    {
        if (Move != Moves.Free) return;
        ForceStand();
        standSpot = transform.position; seatedOnSomething = true;
        if (rig != null)
        {
            Vector3 off = transform.position - seatTop; off.y = 0f; float face = !float.IsNaN(bedYaw) ? bedYaw : off.sqrMagnitude > 0.01f ? Quaternion.LookRotation(off).eulerAngles.y : transform.eulerAngles.y + 180f;
            motor.enabled = false; Rest = new LuminarRest(this, rig, lie ? LuminarSeat.Bed : kind, seatTop, face, half);
            Move = lie ? Moves.Lie : Moves.Sit; modeSince = seatedAt = Time.time; vy = 0f; sprint = false; seatHeight = Mathf.Max(0.2f, Rest.SeatTop - transform.position.y); feedback = lie ? "Lying down. E, Space or walk to get up" : "Sitting. E, Space or walk to get up"; return;
        }
        if (lie)
        {
            float yaw = float.IsNaN(bedYaw) ? transform.eulerAngles.y : bedYaw;
            Vector3 along = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            Seat(Moves.Lie, seatTop - along * 0.9f, yaw, 0f);     // feet at the foot, head on the pillow
        }
        else
        {
            Vector3 away = transform.position - seatTop; away.y = 0f;   // turn round and sit, facing back the way he came
            float yaw = !float.IsNaN(bedYaw) ? bedYaw : away.sqrMagnitude > 0.01f ? Quaternion.LookRotation(away).eulerAngles.y : transform.eulerAngles.y + 180f;
            Seat(Moves.Sit, new Vector3(seatTop.x, seatTop.y - 0.45f, seatTop.z), yaw, 0.45f);
        }
    }

    void Seat(Moves mode, Vector3 rootAt, float yaw, float seatHeight_)
    {
        Rest = null; Move = mode; modeSince = seatedAt = Time.time; vy = 0f; sprint = false; seatHeight = seatHeight_;
        motor.enabled = false;
        transform.SetPositionAndRotation(rootAt, Quaternion.Euler(0, yaw, 0));
        PoseBody(mode, seatHeight_);
        feedback = mode == Moves.Sit ? (seatedOnSomething ? "Sitting. Z, Space or walk to get up" : "Sitting. Z to lie down · Space or walk to get up")
                                     : "Lying down. Z, Space or walk to get up";
    }

    // the stand-in body: squashed to sit, laid flat to lie, astride to ride
    void PoseBody(Moves mode, float seatHeight)
    {
        if (body == null || rig != null) return;
        body.localRotation = Quaternion.identity; body.localPosition = Vector3.zero; body.localScale = Vector3.one;
        if (mode == Moves.Sit)
        {
            float h = seatHeight > 0f ? (seatHeight + 0.9f) / LuminarScale.KnightHeight : 0.55f;   // on a seat, or cross-legged on the ground
            body.localScale = new Vector3(1f, h, 1f);
        }
        else if (mode == Moves.Lie) { body.localRotation = Quaternion.Euler(90f, 0f, 0f); body.localPosition = new Vector3(0, R, 0); }
        else if (mode == Moves.Ride) body.localScale = new Vector3(1f, 0.78f, 1f);
    }

    void SeatedUpdate(Vector3 wish, bool jumpPressed, bool crouchPressed)
    {
        if (SitKey())
        {
            if (Move == Moves.Sit && !seatedOnSomething)   // on the ground: lie back
            { Seat(Moves.Lie, transform.position - transform.forward * 0.2f, transform.eulerAngles.y + 180f, 0f); return; }
            StandUp(); return;
        }
        if (jumpPressed || crouchPressed || (wish.sqrMagnitude > 0.25f && Time.time - seatedAt > 0.4f)) StandUp();
    }

    public void GetUp() { if (Move == Moves.Sit || Move == Moves.Lie) StandUp(); }
    // LuminarRig, once a frame: carries him on through it, and lets him go when he's on his feet
    internal void RestOn(float dt)
    {
        if (Rest == null) return; if (Move != Moves.Sit && Move != Moves.Lie) { Rest = null; return; } if (!Rest.Tick(dt)) return;
        if (!RoomToStand(transform.position) && RoomToStand(standSpot)) transform.position = standSpot; Rest = null; motor.enabled = true; Move = Moves.Free; vy = -2f; feedback = "";
    }
    void StandUp()
    {
        if (Rest != null) { Rest.Rise(); feedback = ""; return; }
        PoseBody(Moves.Free, 0f);
        Vector3 at = seatedOnSomething ? standSpot : transform.position;
        if (Move == Moves.Lie && !seatedOnSomething) at = transform.position + transform.forward * 0.9f;   // up where his middle was
        if (!RoomToStand(at)) at = standSpot;
        transform.position = at;
        motor.enabled = true;
        Move = Moves.Free; vy = -2f; feedback = "";
    }

    public void MountSteed(LuminarSteed steed)
    {
        if (Move != Moves.Free || steed == null || steed.Rider != null) return;
        if (Carried != null) SetDown();
        ForceStand();
        Steed = steed;
        Move = Moves.Ride; modeSince = Time.time; vy = 0f; sprint = false;
        motor.enabled = false;
        transform.SetParent(steed.saddle, false);
        transform.localPosition = Vector3.zero; transform.localRotation = Quaternion.identity;
        PoseBody(Moves.Ride, 0f);
        steed.Carry(this);
        feedback = steed.boat ? $"Rowing {steed.steedName}. W A S D · V pull hard · Z or Ctrl to step out onto dry land"
                 : steed.gait == LuminarSteed.Gait.Fly ? $"On the wing on {steed.steedName}. W A S D · V full speed · Space climb · Shift dive · Z or Ctrl to land"
                 : steed.gait == LuminarSteed.Gait.Swim ? $"Riding {steed.steedName}: it swims. W A S D · V full speed · Z or Ctrl to get down (on solid ground)"
                              : $"Riding {steed.steedName}. W A S D · V gallop · Space jump · Z or Ctrl to get down";
    }

    public void Dismount()
    {
        if (Move != Moves.Ride || Steed == null) return;
        LuminarSteed s = Steed;
        if (s.gait == LuminarSteed.Gait.Fly && s.Height > 0.6f) { if (!s.Landing) { s.Land(); feedback = "Coming down to land..."; } return; }   // a flyer comes down first
        if (s.InDeepWater) { feedback = "Find solid ground before getting down!"; return; }
        if (s.boat)   // out of a boat: only onto dry land within a step of her
        {
            if (!s.FindLanding(out Vector3 land)) { feedback = "No dry land within reach. Row in to a quay, the steps, a beach or a landing."; return; }
            transform.SetParent(null, true);
            transform.SetPositionAndRotation(land + Vector3.up * 0.05f, Quaternion.Euler(0, Quaternion.LookRotation(Flat(land - s.transform.position)).eulerAngles.y, 0));
            PoseBody(Moves.Free, 0f);
            s.Carry(null);
            Steed = null;
            motor.enabled = true;
            Move = Moves.Free; vy = -2f; noGrabUntil = Time.time + 0.3f; feedback = "";
            return;
        }
        transform.SetParent(null, true);
        Transform h = s.transform;
        // down on the left if there's room, else the right, else behind
        Vector3 ground = h.position;
        Vector3[] tries = { ground - h.right * 1.3f, ground + h.right * 1.3f, ground - h.forward * 2.2f, ground + h.forward * 2.2f };
        Vector3 at = tries[0];
        foreach (Vector3 t in tries) if (RoomToStand(t + Vector3.up * 0.05f)) { at = t; break; }
        transform.SetPositionAndRotation(at + Vector3.up * 0.05f, Quaternion.Euler(0, h.eulerAngles.y, 0));
        PoseBody(Moves.Free, 0f);
        s.Carry(null);
        Steed = null;
        motor.enabled = true;
        Move = Moves.Free; vy = -2f; noGrabUntil = Time.time + 0.3f; feedback = "";
    }

    // ---------- carrying, setting down, throwing ----------

    Transform carryPoint; public Transform CarryPoint => carryPoint;
    public LuminarCarryable Carried { get; private set; }
    public static LuminarKnight Main { get; private set; }   // the player's knight (use points ask what he's holding)
    public bool Carrying => Carried != null;
    public bool HandsFull => Carried != null && !Carried.OneHand;   // both of them

    public bool PickUp(LuminarCarryable item)
    {
        if (item == null || Carried != null || Move != Moves.Free || item.Held || item.Broken) return false;
        ForceStand();
        Carried = item;
        carryPoint.localPosition = new Vector3(0, item.heavy ? 1.0f : 1.15f, R + 0.12f + item.HalfDepth);   // out in front, clear of his chest
        if (GetComponent<LuminarHands>() != null) carryPoint.SetPositionAndRotation(item.transform.position, item.transform.rotation);   // from where it stood, into his hands
        item.Hold(carryPoint, this);
        feedback = item.heavy ? $"Carrying the {item.itemName}. E set it down" : $"Carrying the {item.itemName}. E set it down · J / click throw";
        return true;
    }

    // set it down gently in front, on whatever's there (or at his feet if there's no room)
    public void SetDown()
    {
        if (Carried == null) return;
        Vector3 front = transform.position + transform.forward * 0.9f + Vector3.up * 1.2f;
        Vector3 at = transform.position + transform.forward * 0.6f + Vector3.up * 0.3f;
        if (!Physics.Raycast(transform.position + Vector3.up * 1.2f, transform.forward, 0.9f, Mask, NoTriggers)
            && Physics.Raycast(front, Vector3.down, out RaycastHit g, 3f, Mask, NoTriggers))
            at = g.point + Vector3.up * (Carried.HalfHeight + 0.02f);
        LuminarCarryable item = Carried; Carried = null;
        item.Place(at, transform.rotation);
        feedback = "";
    }

    void Throw(Vector3 wish)
    {
        if (Carried == null) return;
        if (Carried.heavy) { Drop(transform.forward * 1.5f); return; }   // too heavy to throw: a shove
        if (Carried.noThrow) { string n = Carried.itemName; SetDown(); feedback = $"You set the {n} down gently: it won't be thrown."; return; }
        Vector3 dir = wish.sqrMagnitude > 0.25f ? wish.normalized : transform.forward;
        transform.rotation = Quaternion.LookRotation(dir);
        LuminarCarryable item = Carried; Carried = null;
        item.Release(dir * LuminarMoves.ThrowSpeed + Vector3.up * LuminarMoves.ThrowLift, this);
        feedback = "Throw";
    }

    // a socket, a pen or a wagon takes it out of his hands
    public LuminarCarryable TakeFromHands()
    {
        LuminarCarryable item = Carried; Carried = null; feedback = "";
        return item;
    }

    void Drop(Vector3 velocity)
    {
        if (Carried == null) return;
        LuminarCarryable item = Carried; Carried = null;
        item.Release(velocity, this);
    }

    // ---------- the Shepherd's Staff: a vault ----------

    public bool HasStaff => LuminarStory.Flags.Contains("tool:staff");
    public bool Vaulting { get; private set; }
    Vector3 vaultDir; float vaultAt;

    bool TryStartVault(bool jumpPressed, Vector3 wish)
    {
        if (!jumpPressed || !sprint || !HasStaff || Carried != null || crouch || !motor.isGrounded || wish.sqrMagnitude < 0.25f) return false;
        Vaulting = true; vaultAt = Time.time;
        vaultDir = wish.normalized;
        transform.rotation = Quaternion.LookRotation(vaultDir);
        vy = LuminarMoves.VaultUp; groundedAt = -9f;
        feedback = "Vault!";
        return true;
    }

    // in the air on the staff: carried forward at the vault's speed, steering a little
    Vector3 VaultMove(Vector3 wish, float dt)
    {
        if (Move != Moves.Free || (motor.isGrounded && Time.time - vaultAt > 0.2f)) { Vaulting = false; return wish * 0f; }
        Vector3 side = wish - vaultDir * Vector3.Dot(wish, vaultDir);
        return (vaultDir * LuminarMoves.VaultSpeed + side * 1.2f) * dt;
    }

    // ---------- chores: a moment's work (sweeping, chopping, kneeling at weeds or eggs, reaching up to the line) ----------

    public enum Chores { None, Sweep, Chop, Kneel, Reach }
    public Chores Working { get; private set; }
    float workLeft; System.Action workDone;

    public bool Work(Chores how, float seconds, Vector3 faceAt, System.Action done)
    {
        if (Move != Moves.Free || Carried != null) return false;
        ForceStand();
        Move = Moves.Work; Working = how; workLeft = seconds; workDone = done; vy = 0f;
        Vector3 d = faceAt - transform.position; d.y = 0f;
        if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d);
        feedback = how == Chores.Sweep ? "Sweeping…" : how == Chores.Chop ? "Splitting…" : how == Chores.Reach ? "Hanging it out…" : "Kneeling to it…";
        return true;
    }

    void WorkUpdate(bool stop, float dt)
    {
        workLeft -= dt;
        if (stop) { Move = Moves.Free; Working = Chores.None; workDone = null; feedback = ""; return; }
        if (workLeft > 0f) return;
        Move = Moves.Free; Working = Chores.None; feedback = "";
        var d = workDone; workDone = null; d?.Invoke();
    }

    // ---------- focus: fix on a foe (R, the middle mouse button, or the left trigger) ----------
    // Press to fix on the foe most in front of you (within 14 m, in sight; one about to strike comes first); press again to let go. While fixed, the camera
    // swings round behind you to keep it in view, you always face it, and W A S D close in, back off and circle. Flick the mouse or the right stick to the side
    // for the next foe that way. If it falls, the next one close by is taken up (or the next to come, for a few seconds); too far, or out of sight for a
    // moment, and it drops. As the phone's arena has it (Web/arena/rules.js and game.js); what's drawn on the foe is LuminarLockOn.

    public Transform Focus { get; private set; }
    LuminarHealth focusHealth; LuminarLockOn lockOn;
    float focusLostAt = -1f, focusKeep = -9f, flickBy, flickLast = -9f, flickedAt = -9f; bool stickOver;

    void FocusUpdate(UnityEngine.InputSystem.Keyboard k, UnityEngine.InputSystem.Mouse m, UnityEngine.InputSystem.Gamepad g)
    {
        bool press = (k != null && k.rKey.wasPressedThisFrame) || (m != null && m.middleButton.wasPressedThisFrame) || (g != null && g.leftTrigger.wasPressedThisFrame);
        if (press) { focusKeep = -9f; if (Focus != null) SetFocus(null, null); else FocusBest(14f, true); }
        if (Focus == null) { if (Time.time < focusKeep) FocusBest(10f, false); return; }
        bool alive = focusHealth != null && focusHealth.Alive && Focus.gameObject.activeInHierarchy;
        if (!alive) { SetFocus(null, null); focusKeep = Time.time + 4f; FocusBest(10f, false); return; }
        Vector3 d = Focus.position - transform.position;
        bool seen = !Physics.Linecast(transform.position + Vector3.up * 1.2f, Focus.position + Vector3.up * 1.0f, walls, QueryTriggerInteraction.Ignore);
        if (seen) focusLostAt = -1f; else if (focusLostAt < 0f) focusLostAt = Time.time;
        if (d.magnitude > 20f || (focusLostAt > 0f && Time.time - focusLostAt > 1.5f)) { SetFocus(null, null); return; }

        // a flick to one side: the next one that way
        int way = 0;
        if (m != null && Cursor.lockState == CursorLockMode.Locked) { float dx = m.delta.ReadValue().x; if (Mathf.Abs(dx) > 0.5f) { if (Time.time - flickLast > 0.14f || flickBy * dx < 0f) flickBy = 0f; flickLast = Time.time; flickBy += dx; if (Mathf.Abs(flickBy) > 130f && Time.time - flickedAt > 0.32f) { way = flickBy > 0f ? 1 : -1; flickBy = 0f; } } }
        if (g != null) { float x = g.rightStick.ReadValue().x; if (Mathf.Abs(x) > 0.7f) { if (!stickOver && Time.time - flickedAt > 0.2f) way = x > 0f ? 1 : -1; stickOver = true; } else if (Mathf.Abs(x) < 0.35f) stickOver = false; }
        if (way != 0) { flickedAt = Time.time; FocusNext(way); }
    }

    // every foe he could fix on from where he stands
    public bool FoeNear(float range) { bool any = false; Foes(range, (t, h, _) => any = true); return any; }   // someone to have his sword out for (LuminarCarry)
    void Foes(float range, System.Action<Transform, LuminarHealth, float> each)
    {
        void Consider(Transform t, LuminarHealth h, bool threat)
        {
            if (t == null || h == null || !h.Alive || !t.gameObject.activeInHierarchy) return; Vector3 d = t.position - transform.position; if (Mathf.Abs(d.y) > 3f) return; d.y = 0f; if (d.magnitude > range) return;
            if (Physics.Linecast(transform.position + Vector3.up * 1.2f, t.position + Vector3.up * 1.0f, walls, QueryTriggerInteraction.Ignore)) return; each(t, h, threat ? 2.5f : 0f);
        }
        foreach (var c in LuminarClaw.Live) if (c != null && c.Shown) Consider(c.transform, c.Health, c.Threat);
        if (chapel != null && chapel.CanTarget && !chapel.NoFocus) Consider(chapel.Guardian, chapel.guardianHealth, false);   // (not the Dark Paladin: no fixing your eyes on it)
    }

    // the foe most in front of the camera, within range and in sight
    void FocusBest(float range, bool sayIfNone)
    {
        Vector3 ahead = orbit != null ? orbit.Planar * Vector3.forward : transform.forward; Transform best = null; LuminarHealth bestH = null; float bestScore = float.MaxValue;
        Foes(range, (t, h, threat) => { Vector3 d = t.position - transform.position; d.y = 0f; float dist = d.magnitude, angle = Vector3.Angle(ahead, d); if (sayIfNone && angle > 80f && dist > 3f) return; float score = dist + angle * 0.056f - threat; if (score < bestScore) { bestScore = score; best = t; bestH = h; } });
        if (best == null) { if (sayIfNone) feedback = "Nothing to fix on."; return; }
        SetFocus(best, bestH);
    }
    // the next one that way (+1: to the right); past the last, round to the first
    void FocusNext(int way)
    {
        Vector3 at = Focus.position - transform.position; at.y = 0f; Transform best = null; LuminarHealth bestH = null; float least = 999f;
        Foes(16f, (t, h, _) => { if (t == Focus) return; Vector3 d = t.position - transform.position; d.y = 0f; float a = Vector3.SignedAngle(at, d, Vector3.up) * way; if (a <= 0f) a += 360f; if (a < least) { least = a; best = t; bestH = h; } }); if (best != null) SetFocus(best, bestH);
    }

    void SetFocus(Transform t, LuminarHealth h)
    {
        Focus = t; focusHealth = h; focusLostAt = -1f; if (orbit != null) { orbit.focus = t; var c = t != null ? t.GetComponent<LuminarClaw>() : null; orbit.focusTall = c == null ? 0f : c.Boss != null ? 0.95f : Mathf.Max(0f, c.Tall - 1.7f); }
        if (lockOn == null) { lockOn = GetComponent<LuminarLockOn>(); if (lockOn == null) lockOn = gameObject.AddComponent<LuminarLockOn>(); } lockOn.Fix(t); if (t == null) return;
        LuminarHuntSound.Play("lock", 0.35f); feedback = "Focused on " + t.name;
    }

    // fixed on one, he goes about it: forward is toward it, and to the side is round it, not away from it
    Vector3 Circle(Vector2 axes, Vector3 wish)
    {
        if (Focus == null || orbit == null || axes.sqrMagnitude < 0.0001f) return wish; Vector3 d = Focus.position - transform.position; d.y = 0f; float l = d.magnitude; if (l < 0.05f) return wish; float yaw = orbit.Planar.eulerAngles.y, to = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; yaw += Mathf.DeltaAngle(yaw, to) * Mathf.Clamp01((l - 0.9f) / 0.8f);
        if (axes.y < 0.5f && Mathf.Abs(axes.x) > 0.3f && axes.y > -0.4f) axes.y += Mathf.Min(0.25f, 0.4f / Mathf.Max(1f, l)) * Mathf.Abs(axes.x); axes = Vector2.ClampMagnitude(axes, 1f); return Quaternion.Euler(0f, yaw, 0f) * new Vector3(axes.x, 0f, axes.y);
    }
    // and slower going back than forward
    float Footwork(Vector3 wish) { if (Focus == null || wish.sqrMagnitude < 0.01f) return 1f; float a = Vector3.Angle(transform.forward, wish); return a > 115f ? 0.78f : a > 52f ? 0.9f : 1f; }

    // ---------- what the skills add to a fight ----------

    bool punishReady, counterReady, perfectThisRoll, revivedHere;
    float regenAt;

    // a blow turned aside (a parry or a perfect dodge): Psalm of Mending heals, Holy Burst strikes what's near
    void OnTurnedBlow(string say)
    {
        if (!string.IsNullOrEmpty(say)) { feedback = say; LuminarFx.Pop(gameObject, say, LuminarFx.Gold, false); }
        float mend = LuminarSkills.Sum(b => b.mend);
        if (mend > 0f) { int healed = Health.Heal(Mathf.Max(1, Mathf.RoundToInt(Health.maxHP * mend))); if (healed > 0) LuminarFx.Pop(gameObject, $"+{healed}", LuminarFx.Heal, false); }
        Burst(LuminarSkills.Sum(b => b.burst));
    }
    // the Holy Burst: light on every foe near him
    void Burst(float burst)
    {
        if (burst <= 0f) return; float wide = 3.2f * (1f + LuminarSkills.Sum(b => b.burstR)); bool reel = LuminarSkills.Sum(b => b.burstReel) > 0f;
        {
            int hurt = Mathf.Max(1, Mathf.RoundToInt(attack * 0.5f * burst));
            foreach (var c in new System.Collections.Generic.List<LuminarClaw>(LuminarClaw.Live))
                if (c != null && c.Health != null && c.Health.Alive && Vector3.Distance(c.transform.position, transform.position) < wide)
                { LuminarFx.Pop(c.gameObject, hurt.ToString(), LuminarFx.Damage, true); c.ReceiveSword(hurt); if (reel) c.Stagger(); }
        }
    }

    // Still Waters: in a fight (a foe close by), a little health back every three seconds
    void SkillTick()
    {
        if (RollT < 0f) perfectThisRoll = false;
        float regen = LuminarSkills.Sum(b => b.regen);
        if (regen <= 0f || Time.time < regenAt || Health.HP >= Health.maxHP) return;
        regenAt = Time.time + 3f;
        bool fighting = false;
        foreach (var c in LuminarClaw.Live) if (c != null && c.Health != null && c.Health.Alive && Vector3.Distance(c.transform.position, transform.position) < 10f) { fighting = true; break; }
        if (fighting) Health.Heal(Mathf.Max(1, Mathf.RoundToInt(Health.maxHP * regen)));
    }
}
