using UnityEngine;

// ---------- the Dark Paladin (Shadowmere, chapter 9: General Samuel's guardian) ----------
// It comes in the shape you admire: your own, in black. And it is not alone: its reflections stand round you in the nave,
// one, then two, then three, every one of them the same, every one lifting its sword when it does. Only one of them is
// real. The reflections stand where the real one would stand if the nave were turned about you; a reflection's blow is
// cold air, but the real one's lands, and it can come from behind. Strike a reflection and it shatters, and the real one
// strikes at you while you are looking the wrong way; it forms again a moment later.
// How to tell: the real one casts a shadow, and the reflections cast none ("it has no reflection, because it is no lie"
// turned about: the lie has no substance). Now and then a light falls from the roof on the real one alone: the angels
// that kept the faith, on your side of the fight. And you cannot fix your eyes on it (no lock-on): "do not look at it
// any longer than it takes to strike it."
// Its sword comes two and three cuts at a time (guard as each lands: a parry staggers it); from further off it lunges
// (roll aside); and now and then it flickers into one of its reflections' places.
public sealed partial class LuminarChapelEncounter
{
    public Transform[] reflections;                      // copies of the guardian's look: no health, no collider
    public Renderer[] reflectionTells;                   // their bodies, tinted red with the real one's tell
    public Transform shadowMark;                         // the shadow under the real one only
    public Light angelLight;                             // the light that falls on the real one
    public Transform angelBeam;
    public bool NoFocus => style == 8 && InFight;        // (the knight cannot lock on to it)

    enum PMove { None, Sword, Lunge }
    PMove pmove;
    int pCuts;
    Vector3 lungeDir;
    float lungeLeft, angelAt, angelUntil, swapAt;
    bool lungeHit;
    float[] reformAt;

    void PaladinHide()
    {
        if (reflections != null) foreach (var r in reflections) if (r != null) r.gameObject.SetActive(false);
        if (shadowMark != null) shadowMark.gameObject.SetActive(false);
        if (angelLight != null) angelLight.enabled = false;
        if (angelBeam != null) angelBeam.gameObject.SetActive(false);
    }

    int Shown => reflections == null ? 0 : Mathf.Min(reflections.Length, Phase);

    // a reflection's place: the real one's, turned about the knight
    void PlaceReflections()
    {
        if (reflections == null) return;
        if (reformAt == null || reformAt.Length != reflections.Length) reformAt = new float[reflections.Length];
        Vector3 k = player.transform.position, rel = Flat(Guardian.position - k);
        int n = Shown;
        for (int i = 0; i < reflections.Length; i++)
        {
            var r = reflections[i]; if (r == null) continue;
            bool want = i < n && Time.time >= reformAt[i];
            if (r.gameObject.activeSelf != want) r.gameObject.SetActive(want);
            if (!want) continue;
            Vector3 pos = k + Quaternion.Euler(0, 360f / (n + 1) * (i + 1), 0) * rel;
            pos.x = Mathf.Clamp(pos.x, arenaMin.x, arenaMax.x); pos.z = Mathf.Clamp(pos.z, arenaMin.z, arenaMax.z);
            pos.y = Guardian.position.y;
            r.position = pos;
            Vector3 face = Flat(k - pos);
            r.rotation = face.sqrMagnitude > 0.01f ? Quaternion.LookRotation(face) : Guardian.rotation;
        }
        if (reflectionTells != null)
        {
            bool red = beat == Beat.Tell;
            foreach (var t in reflectionTells)
            {
                if (t == null) continue;
                if (!red) t.SetPropertyBlock(null);
                else { tint.Clear(); tint.SetColor(BaseColor, new Color(1f, 0.2f, 0.2f)); t.SetPropertyBlock(tint); }
            }
        }
    }

    // the knight's sword found a reflection: it shatters, and the real one is at your back
    public void StrikeReflection(Transform r)
    {
        if (!InFight || reflections == null) return;
        int i = System.Array.IndexOf(reflections, r);
        if (i < 0) return;
        if (reformAt == null || reformAt.Length != reflections.Length) reformAt = new float[reflections.Length];
        reformAt[i] = Time.time + 4f;
        r.gameObject.SetActive(false);
        Hit(0.5f, true);
        Status = "Only a reflection: it shatters like black glass, and the real one strikes while you look the wrong way. Look for the shadow.";
    }

    void PaladinUpdate(float dt)
    {
        timer -= dt;
        float hp = (float)guardianHealth.HP / guardianHealth.maxHP;
        if (hp < 0.35f) enraged = true;
        if (Phase < 3 && hp < (Phase == 1 ? 0.66f : 0.33f) && beat != Beat.Tell && beat != Beat.Roar && lungeLeft <= 0f)
        {
            Phase++; pmove = PMove.None; Enter(Beat.Roar, 84f / 60f);
            Status = Phase == 2 ? "Phase 2: Another of you steps out of the dark. Look for the one with a shadow." : "Phase 3: Three reflections now, and it flickers among them. Keep your eyes on the shadow.";
        }
        if (shadowMark != null)
        {
            if (!shadowMark.gameObject.activeSelf) shadowMark.gameObject.SetActive(true);
            shadowMark.position = new Vector3(Guardian.position.x, arenaMin.y + 0.03f, Guardian.position.z);
        }
        // the light from the roof, now and then, on the real one alone
        if (angelAt <= 0f) angelAt = Time.time + 5f;
        if (Time.time >= angelAt) { angelUntil = Time.time + 1.8f; angelAt = Time.time + (Phase == 3 ? 7f : 9f); Status = "A light falls from the roof on one of them: that one is real."; }
        bool lit = Time.time < angelUntil;
        if (angelLight != null) { angelLight.enabled = lit; if (lit) angelLight.transform.position = Guardian.position + Vector3.up * 9f; }
        if (angelBeam != null) { if (angelBeam.gameObject.activeSelf != lit) angelBeam.gameObject.SetActive(lit); if (lit) angelBeam.position = new Vector3(Guardian.position.x, arenaMin.y + 4.5f, Guardian.position.z); }

        Vector3 delta = player.transform.position - Guardian.position;
        float height = Mathf.Abs(delta.y); delta.y = 0f;
        float gap = delta.magnitude;
        float quick = Phase == 3 ? 0.85f : Phase == 2 ? 0.95f : 1f;
        Vector3 step = Vector3.zero;

        if (lungeLeft > 0f)   // the lunge: a straight rush along the line it took
        {
            float d = Mathf.Min(lungeLeft, 13f * T_ * dt); lungeLeft -= d;
            step = lungeDir * d;
            if (!lungeHit && gap <= 1.1f * T_ && height <= 1.1f * T_) { lungeHit = true; Hit(1.2f, true); Status = "The lunge takes you!"; }
            if (lungeLeft <= 0f) { Enter(Beat.Recover, 50f / 60f); Status = "It overruns, and turns. Your opening."; }
        }
        else switch (beat)
        {
            case Beat.Approach:
                if (gap > 0.001f) Guardian.rotation = Quaternion.Slerp(Guardian.rotation, Quaternion.LookRotation(delta), dt * 6f);
                if (gap > 1.8f * T_) step = delta.normalized * Mathf.Min(0.05f * 60f * T_ * dt, gap - 1.8f * T_);
                // now and then it flickers into the place of one of its reflections
                if (Shown > 0 && swapAt > 0f && Time.time >= swapAt)
                {
                    int k = Random.Range(0, Shown);
                    var r = reflections[k];
                    if (r != null && r.gameObject.activeSelf)
                    {
                        Vector3 to = r.position;
                        motor.enabled = false; Guardian.position = new Vector3(to.x, Guardian.position.y, to.z); motor.enabled = true;
                        Status = "It flickers, and is somewhere else among its reflections. Find the shadow.";
                    }
                    swapAt = Time.time + Random.Range(6f, 10f) * quick;
                }
                if (swapAt <= 0f) swapAt = Time.time + 8f;
                if (timer > 0f) break;
                if (gap > 4.5f * T_ && Phase >= 2 || gap > 6f * T_)
                {
                    pmove = PMove.Lunge; lungeDir = delta.normalized; Guardian.rotation = Quaternion.LookRotation(lungeDir);
                    Enter(Beat.Tell, 30f / 60f * quick); Status = "It draws back for a lunge (roll aside)";
                }
                else if (gap <= 2.6f * T_)
                {
                    pmove = PMove.Sword; pCuts = Phase == 1 ? 2 : 3;
                    Guardian.rotation = Quaternion.LookRotation(delta);
                    Enter(Beat.Tell, (Phase == 1 ? 28f : 24f) / 60f * quick); Status = "Every one of them raises its sword (guard just as the real one's lands)";
                }
                break;

            case Beat.Tell:
                if (timer > 0f) break;
                if (pmove == PMove.Sword)
                {
                    pCuts--;
                    if (gap <= 2.3f * T_ && height <= 1.1f * T_ && Vector3.Angle(Guardian.forward, delta) <= 60f && Land(1f, false)) { pmove = PMove.None; Status = "Parried! It reels. Strike it, not its reflections."; break; }
                    if (pCuts > 0) { Enter(Beat.Tell, (Phase == 3 ? 16f : 20f) / 60f); Status = "Again!"; break; }
                    Enter(Beat.Recover, 46f / 60f); Status = "It steps back to look at you, the way you look at it. Your opening.";
                }
                else if (pmove == PMove.Lunge)
                {
                    lungeLeft = Mathf.Min(gap + 2.5f * T_, 9f * T_); lungeHit = false;
                    Status = "It lunges!";
                }
                pmove = PMove.None;
                break;

            case Beat.Stagger:
            case Beat.Recover:
                if (timer <= 0f)
                {
                    pmove = PMove.None;
                    Enter(Beat.Approach, (Phase == 1 ? 40f : Phase == 2 ? 32f : 24f) / 60f);
                    Status = "It comes on, wearing your face.";
                }
                break;

            case Beat.Roar:
                if (timer <= 0f) { Enter(Beat.Approach, 20f / 60f); Status = "It comes on, wearing your face."; }
                break;
        }
        PlaceReflections();

        if (motor.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
        verticalSpeed -= 17f * T_ * dt;
        step.y = verticalSpeed * dt;
        motor.Move(step);
        // keep to the nave's floor
        Vector3 g = Guardian.position;
        if (g.x < arenaMin.x || g.x > arenaMax.x || g.z < arenaMin.z || g.z > arenaMax.z)
        {
            motor.enabled = false; Guardian.position = new Vector3(Mathf.Clamp(g.x, arenaMin.x, arenaMax.x), g.y, Mathf.Clamp(g.z, arenaMin.z, arenaMax.z)); motor.enabled = true;
            if (lungeLeft > 0f) { lungeLeft = 0f; Enter(Beat.Recover, 50f / 60f); }
        }
    }
}
