using UnityEngine;

// ---------- the Void Champion (Hellgate, chapter 10: General Michael's guardian) ----------
// "In the nave the Champion drains your hope while you hold back, and gives it back while you strike. Strike. Its voids
// will offer you rest: they mend it, not you." (General Michael, in the tomb.)
//  - Hope: while you have not struck it for a few seconds, your health drains slowly (never below 1: it cannot kill you by
//    itself, only leave you nothing to take its blows with). Every blow that lands gives some back.
//  - The voids: pools of still dark open on the nave floor. Stand in one and the draining stops, and it is quiet, and you
//    are tempted to stay; but the Champion mends while you rest there.
//  - Its moves: its great blade in two or three cuts (guard as each lands: a parry staggers it); the silence, a ring of
//    nothing that rolls out along the floor from it (jump it, or be far away); and a scatter of slow dark orbs.
public sealed partial class LuminarChapelEncounter
{
    public Transform[] voids;                            // the pools on the floor (a few, moved about)
    public float voidRadius = 1.7f;

    enum VMove { None, Blade, Silence, Orbs }
    VMove vmove;
    int vCuts;
    float lastStruck, hopeDebt, mendDebt, voidMoveAt;
    bool inVoid;

    void VoidHide()
    {
        if (voids != null) foreach (var v in voids) if (v != null) v.gameObject.SetActive(false);
    }

    // a blow landed on it (from ReceiveSword): hope comes back
    void VoidStruck(int damage)
    {
        lastStruck = Time.time;
        int back = Mathf.Max(2, Mathf.RoundToInt(player.Health.maxHP * 0.025f));
        player.Health.Heal(back);
    }

    void PlaceVoids()
    {
        if (voids == null) return;
        int n = Mathf.Min(voids.Length, Phase + 1);
        for (int i = 0; i < voids.Length; i++)
        {
            var v = voids[i]; if (v == null) continue;
            bool on = i < n;
            v.gameObject.SetActive(on);
            if (!on) continue;
            for (int tries = 0; tries < 12; tries++)
            {
                var p = new Vector3(Random.Range(arenaMin.x + 1.5f, arenaMax.x - 1.5f), arenaMin.y + 0.03f, Random.Range(arenaMin.z + 1.5f, arenaMax.z - 1.5f));
                if (Flat(p - Guardian.position).magnitude > 4f) { v.position = p; break; }
            }
        }
        voidMoveAt = Time.time + (Phase == 3 ? 10f : 14f);
    }

    void VoidUpdate(float dt)
    {
        timer -= dt;
        BoltTick(dt);
        if (lastStruck <= 0f) lastStruck = Time.time;
        if (voidMoveAt <= 0f || Time.time >= voidMoveAt) PlaceVoids();
        float hp = (float)guardianHealth.HP / guardianHealth.maxHP;
        if (hp < 0.35f) enraged = true;
        if (Phase < 3 && hp < (Phase == 1 ? 0.66f : 0.33f) && beat != Beat.Tell && beat != Beat.Roar)
        {
            Phase++; vmove = VMove.None; Enter(Beat.Roar, 84f / 60f); PlaceVoids();
            Status = Phase == 2 ? "Phase 2: More voids open in the floor. Do not rest in them." : "Phase 3: It throws everything at you now. Keep striking.";
        }

        // the voids: rest, and it mends
        inVoid = false;
        if (voids != null)
            foreach (var v in voids)
                if (v != null && v.gameObject.activeSelf && Flat(player.transform.position - v.position).magnitude < voidRadius) { inVoid = true; break; }
        if (inVoid)
        {
            mendDebt += guardianHealth.maxHP * 0.015f * dt;
            if (mendDebt >= 1f) { int m = Mathf.FloorToInt(mendDebt); mendDebt -= m; guardianHealth.Heal(m); }
            if (beat != Beat.Tell) Status = "It is quiet in the void, and the draining stops. And the Champion mends while you rest. Get out!";
        }
        // hope drains while you hold back
        else if (Time.time - lastStruck > 3f && player.Health.HP > 1)
        {
            hopeDebt += player.Health.maxHP * (Phase == 3 ? 0.014f : 0.01f) * dt;
            if (hopeDebt >= 1f) { int d = Mathf.FloorToInt(hopeDebt); hopeDebt -= d; player.Health.SetHP(Mathf.Max(1, player.Health.HP - d)); }
            if (beat == Beat.Approach && Time.time - lastStruck > 3.2f && Time.time - lastStruck < 3.5f) Status = "Your hope drains while you hold back. Strike it!";
        }

        Vector3 delta = player.transform.position - Guardian.position;
        float height = Mathf.Abs(delta.y); delta.y = 0f;
        float gap = delta.magnitude;
        float quick = Phase == 3 ? 0.85f : Phase == 2 ? 0.95f : 1f;
        Vector3 step = Vector3.zero;

        if (slamRolling && ring != null)   // the silence, rolling out along the floor
        {
            float before = ringR;
            ringR += 4.6f * T_ * dt;
            ring.localScale = new Vector3(ringR * 2f, 0.02f, ringR * 2f);
            Vector3 rel = player.transform.position - ring.position; float pr = Flat(rel).magnitude;
            if (pr >= before - 0.3f && pr <= ringR + 0.3f && player.Grounded && Mathf.Abs(rel.y) < 1.0f && !chargeHit) { chargeHit = true; Hit(1.0f, true); Status = "The silence goes through you!"; }
            if (ringR > 8f * T_) { ring.gameObject.SetActive(false); slamRolling = false; }
        }

        switch (beat)
        {
            case Beat.Approach:
                if (gap > 0.001f) Guardian.rotation = Quaternion.Slerp(Guardian.rotation, Quaternion.LookRotation(delta), dt * 5f);
                if (gap > 2.0f * T_) step = delta.normalized * Mathf.Min(0.045f * 60f * T_ * dt, gap - 2.0f * T_);
                if (timer > 0f) break;
                float r = Random.value;
                if (gap <= 2.8f * T_) vmove = r < 0.65f ? VMove.Blade : r < 0.85f ? VMove.Silence : VMove.Orbs;
                else vmove = r < 0.5f ? VMove.Orbs : r < 0.8f ? VMove.Silence : VMove.Blade;
                if (delta.sqrMagnitude > 0.01f) Guardian.rotation = Quaternion.LookRotation(delta);
                switch (vmove)
                {
                    case VMove.Blade:
                        if (gap > 2.8f * T_) { vmove = VMove.None; timer = 0.3f; break; }
                        vCuts = Phase == 1 ? 2 : 3;
                        Enter(Beat.Tell, (Phase == 1 ? 30f : 26f) / 60f * quick); Status = "It lifts its great blade (guard just as it lands!)"; break;
                    case VMove.Silence:
                        if (ring != null) { ring.gameObject.SetActive(true); ring.position = new Vector3(Guardian.position.x, arenaMin.y + 0.06f, Guardian.position.z); ring.localScale = new Vector3(1.4f * T_ * 2f, 0.02f, 1.4f * T_ * 2f); }
                        Enter(Beat.Tell, 34f / 60f * quick); Status = "The air goes dead round it (jump the silence when it rolls out, or be far off)"; break;
                    case VMove.Orbs:
                        Enter(Beat.Tell, 26f / 60f * quick); Status = "Dark gathers in its open hand (step between the orbs)"; break;
                }
                break;

            case Beat.Tell:
                if (timer > 0f) break;
                if (vmove == VMove.Blade)
                {
                    vCuts--;
                    if (gap <= 2.4f * T_ && height <= 1.1f * T_ && Vector3.Angle(Guardian.forward, delta) <= 65f && Land(1.15f, false)) { vmove = VMove.None; Status = "Parried! It reels. Strike, and your hope comes back."; break; }
                    if (vCuts > 0) { Enter(Beat.Tell, (Phase == 3 ? 18f : 22f) / 60f); Status = "Again!"; break; }
                    Enter(Beat.Recover, 48f / 60f); Status = "It stands, the blade low. Your opening.";
                }
                else if (vmove == VMove.Silence)
                {
                    if (gap <= 1.4f * T_ && height <= 1.1f * T_) Hit(1.2f, true);
                    chargeHit = false; ringR = 1.4f * T_; slamRolling = ring != null;
                    Enter(Beat.Recover, 60f / 60f); Status = "The silence rolls out along the floor!";
                }
                else if (vmove == VMove.Orbs)
                {
                    int n = Phase == 1 ? 5 : Phase == 2 ? 7 : 9;
                    Vector3 aim = gap > 0.01f ? delta.normalized : Guardian.forward;
                    for (int i = 0; i < n; i++)
                    {
                        Vector3 d = Quaternion.Euler(0, (i - (n - 1) / 2f) * 14f, 0) * aim;
                        Bolt(Guardian.position + Vector3.up * 1.1f + d * 1.2f * T_, d * 4.2f);
                    }
                    Enter(Beat.Recover, 52f / 60f); Status = "The orbs drift out across the nave.";
                }
                vmove = VMove.None;
                break;

            case Beat.Stagger:
            case Beat.Recover:
                if (timer <= 0f)
                {
                    vmove = VMove.None;
                    Enter(Beat.Approach, (Phase == 1 ? 40f : Phase == 2 ? 32f : 24f) / 60f);
                    Status = "It comes on, slow and sure, offering you rest.";
                }
                break;

            case Beat.Roar:
                if (timer <= 0f) { Enter(Beat.Approach, 20f / 60f); Status = "It comes on, slow and sure, offering you rest."; }
                break;
        }

        if (motor.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
        verticalSpeed -= 17f * T_ * dt;
        step.y = verticalSpeed * dt;
        motor.Move(step);
    }
}
