using UnityEngine;

// ---------- Abaddon, the Destroyer (the finale, in Hellgate's throne hall; the browser's abaddon.js and pastimes.json) ----------
// Three phases by his health, each with its own moves and taunt:
//  - The Deceiver (100%): volleys of violet bolts down a line, and rings of them every way.
//  - The Destroyer (66%): the charge, the slam (a ring that rolls along the floor: jump it), the rings, and the SHIELD:
//    three shades come up out of the floor and he cannot be hurt until they are destroyed.
//  - The Desperate (33%): all of it, faster.
// The rules the browser kept: crowd him through a wind-up and it lands once anyway, piercing (the retaliation nova); his
// blows can't be taken in great bites (no more than 8% of him a blow, and only a third while he winds up); from the second
// phase the shadow creeps in from the walls, and standing in it hurts; under 15% he rages and his wind-ups shorten. The
// floor gives way as he loses: tiles fall into the chasm at each phase, and a fall costs you and sets you back on
// solid ground. When he falls he dissolves in a shaft of light, and Sir Aldric, his prisoner fifteen years, walks out.
public sealed partial class LuminarChapelEncounter
{
    public GameObject[] phaseLooks;                      // what he looks like in each phase (crown and courtly wings; horns; torn wide)
    public GameObject[] breakAtPhase2, breakAtPhase3;    // floor tiles that fall into the chasm at each phase
    public LuminarClaw[] shades;                         // the three shades of his SHIELD (kept, and raised again each time)
    public Transform[] shadowEdges;                      // the creeping shadow's four bands along the walls
    public string[] taunts = { "“I am the morning star. Did your God not also fall?”", "“Every kingdom I have laid waste. Yours is no different.”", "“NO! I will not be cast down by a child of dust!”" };
    public bool AbShielded => style == 10 && shades != null && System.Array.Exists(shades, s => s != null && s.gameObject.activeInHierarchy && s.Health != null && s.Health.Alive);

    enum AMove { None, Volley, Spread, Charge, Slam, Shield }
    AMove amove;
    float margin, chargeLeft, edgeDebt, abNextMove;
    Vector3 abLastSafe; bool abHaveSafe, chargeHurt;
    int abPhaseShown;

    void AbaddonHide()
    {
        if (shades != null) foreach (var s in shades) if (s != null) s.gameObject.SetActive(false);
        if (shadowEdges != null) foreach (var e in shadowEdges) if (e != null) e.gameObject.SetActive(false);
    }

    // his blows can't be taken in great bites
    int AbaddonBite(int damage)
    {
        int cap = Mathf.Max(1, Mathf.RoundToInt(guardianHealth.maxHP * 0.08f));
        damage = Mathf.Min(damage, cap);
        if (beat == Beat.Tell) damage = Mathf.Max(1, Mathf.RoundToInt(damage * 0.3f));
        return damage;
    }

    void ShowPhase()
    {
        if (phaseLooks != null) for (int i = 0; i < phaseLooks.Length; i++) if (phaseLooks[i] != null) phaseLooks[i].SetActive(i == Phase - 1);
        if (Phase >= 2 && breakAtPhase2 != null) foreach (var g in breakAtPhase2) if (g != null) g.SetActive(false);
        if (Phase >= 3 && breakAtPhase3 != null) foreach (var g in breakAtPhase3) if (g != null) g.SetActive(false);
        abPhaseShown = Phase; if (worn >= 0) Abaddon9();
    }

    void AbaddonUpdate(float dt)
    {
        timer -= dt;
        BoltTick(dt);
        if (abPhaseShown != Phase) ShowPhase();
        float hp = (float)guardianHealth.HP / guardianHealth.maxHP;
        enraged = hp < 0.15f;
        float rage = enraged ? 0.65f : 1f;
        if (Phase < 3 && hp < (Phase == 1 ? 0.66f : 0.33f) && beat != Beat.Tell && beat != Beat.Roar && chargeLeft <= 0f && volleyLeft == 0)
        {
            Phase++; amove = AMove.None; Enter(Beat.Roar, 100f / 60f); ShowPhase();
            Status = (Phase == 2 ? "The Destroyer: " : "The Desperate: ") + taunts[Phase - 1] + " The floor gives way!";
        }

        // the chasm: a fall costs you, and sets you back on solid ground
        Vector3 kp = player.transform.position;
        if (player.Grounded && kp.y > arenaMin.y - 0.5f) { abLastSafe = kp; abHaveSafe = true; }
        if (kp.y < arenaMin.y - 2.5f && abHaveSafe)
        {
            Hit(0.6f, true);
            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.transform.position = abLastSafe + Vector3.up * 0.3f;
            if (cc != null) cc.enabled = true;
            Status = "You fall into the chasm, and claw your way back up onto the stone.";
        }
        // the creeping shadow, from the second phase: it comes in from the walls, and it hurts to stand in
        float want = Phase == 1 ? 0f : Phase == 2 ? 2.2f * T_ : 3.4f * T_;
        margin = Mathf.MoveTowards(margin, want, 0.25f * T_ * dt);
        if (shadowEdges != null && shadowEdges.Length == 4)
        {
            Vector3 c = (arenaMin + arenaMax) / 2; float w = arenaMax.x - arenaMin.x, d = arenaMax.z - arenaMin.z, m = Mathf.Max(0.01f, margin);
            for (int i = 0; i < 4; i++)
            {
                var e = shadowEdges[i]; if (e == null) continue;
                if (e.gameObject.activeSelf != margin > 0.05f) e.gameObject.SetActive(margin > 0.05f);
                bool ns = i < 2; float sgn = i % 2 == 0 ? -1 : 1;
                e.position = ns ? new Vector3(c.x, arenaMin.y + 0.05f, (sgn < 0 ? arenaMin.z : arenaMax.z) - sgn * m / 2) : new Vector3((sgn < 0 ? arenaMin.x : arenaMax.x) - sgn * m / 2, arenaMin.y + 0.05f, c.z);
                e.localScale = ns ? new Vector3(w, 0.02f, m) : new Vector3(m, 0.02f, d);
            }
        }
        if (margin > 0.05f && (kp.x < arenaMin.x + margin || kp.x > arenaMax.x - margin || kp.z < arenaMin.z + margin || kp.z > arenaMax.z - margin))
        {
            edgeDebt += player.Health.maxHP * 0.04f * dt;
            if (edgeDebt >= 1f) { int dd = Mathf.FloorToInt(edgeDebt); edgeDebt -= dd; player.Health.Hurt(dd); }
            if (beat == Beat.Approach) Status = "The shadow at the walls burns. Come away from it.";
        }

        Vector3 delta = player.transform.position - Guardian.position;
        float height = Mathf.Abs(delta.y); delta.y = 0f;
        float gap = delta.magnitude;
        Vector3 step = Vector3.zero;

        if (slamRolling && ring != null)
        {
            float before = ringR;
            ringR += 5.0f * T_ * dt;
            ring.localScale = new Vector3(ringR * 2f, 0.02f, ringR * 2f);
            Vector3 rel = player.transform.position - ring.position; float pr = Flat(rel).magnitude;
            if (pr >= before - 0.3f && pr <= ringR + 0.3f && player.Grounded && Mathf.Abs(rel.y) < 1.0f && !chargeHit) { chargeHit = true; Hit(1.2f, true); Status = "The slam's ring throws you!"; }
            if (ringR > 10f * T_) { ring.gameObject.SetActive(false); slamRolling = false; }
        }
        if (volleyLeft > 0 && Time.time >= volleyAt)
        {
            volleyLeft--; volleyAt = Time.time + 0.16f;
            Bolt(Guardian.position + Vector3.up * 1.6f + lockDir * 1.2f, lockDir * (Phase == 3 ? 10f : 8f));
            if (volleyLeft == 0 && lashLine != null) lashLine.gameObject.SetActive(false);
        }

        if (chargeLeft > 0f)
        {
            float d = Mathf.Min(chargeLeft, (Phase == 3 ? 15f : 13f) * T_ * dt); chargeLeft -= d; step = lockDir * d;
            if (!chargeHurt && gap <= 1.3f * T_ && height <= 1.2f * T_) { chargeHurt = true; Hit(1.3f, true); Status = "The charge takes you!"; }
            if (chargeLeft <= 0f) { Enter(Beat.Recover, 60f / 60f); Status = "He overruns, and turns. Strike!"; }
        }
        else switch (beat)
        {
            case Beat.Approach:
                if (gap > 0.001f) Guardian.rotation = Quaternion.Slerp(Guardian.rotation, Quaternion.LookRotation(delta), dt * 4f);
                if (gap > 3.0f * T_) step = delta.normalized * Mathf.Min(0.035f * 60f * T_ * dt, gap - 3.0f * T_);
                if (timer > 0f || volleyLeft > 0) break;
                float r = Random.value;
                if (Phase == 1) amove = r < 0.55f ? AMove.Volley : AMove.Spread;
                else if (Phase == 2) amove = r < 0.28f ? AMove.Charge : r < 0.48f ? AMove.Slam : r < 0.68f ? AMove.Spread : AMove.Shield;
                else amove = r < 0.22f ? AMove.Spread : r < 0.42f ? AMove.Charge : r < 0.62f ? AMove.Volley : r < 0.8f ? AMove.Slam : AMove.Shield;
                if (amove == AMove.Shield && AbShielded) amove = AMove.Spread;
                if (delta.sqrMagnitude > 0.01f) Guardian.rotation = Quaternion.LookRotation(delta);
                switch (amove)
                {
                    case AMove.Volley:
                        lockDir = delta.normalized;
                        if (lashLine != null)
                        {
                            lashLine.gameObject.SetActive(true); lashLine.rotation = Quaternion.LookRotation(lockDir);
                            lashLine.position = new Vector3(Guardian.position.x, arenaMin.y + 0.06f, Guardian.position.z) + lockDir * (8f * T_ / 2f);
                            lashLine.localScale = new Vector3(1.0f * T_, 0.02f, 8f * T_);
                        }
                        Enter(Beat.Tell, (Phase == 1 ? 38f : 30f) / 60f * rage); Status = "He levels a hand at you (step out of the line)"; break;
                    case AMove.Spread:
                        Enter(Beat.Tell, (Phase == 1 ? 38f : Phase == 2 ? 32f : 26f) / 60f * rage); Status = "Violet light gathers round him (find a gap in the ring, or close in)"; break;
                    case AMove.Charge:
                        lockDir = delta.normalized;
                        Enter(Beat.Tell, (Phase == 2 ? 32f : 24f) / 60f * rage); Status = "He lowers his head and spreads his wings (roll aside)"; break;
                    case AMove.Slam:
                        if (ring != null) { ring.gameObject.SetActive(true); ring.position = new Vector3(Guardian.position.x, arenaMin.y + 0.06f, Guardian.position.z); ring.localScale = new Vector3(1.6f * T_ * 2f, 0.02f, 1.6f * T_ * 2f); }
                        Enter(Beat.Tell, (Phase == 2 ? 34f : 28f) / 60f * rage); Status = "He rises into the air (jump the ring when he comes down)"; break;
                    case AMove.Shield:
                        Enter(Beat.Tell, 30f / 60f * rage); Status = "He calls on the dark: shades come up out of the floor!"; break;
                }
                break;

            case Beat.Tell:
                if (timer > 0f) break;
                // the retaliation nova: crowd him through a wind-up and it lands once, piercing
                if (gap <= 1.4f * T_ && height <= 1.2f * T_ && amove != AMove.Charge) { Hit(0.9f, true); Status = "Crowding him through the wind-up, you take the nova full on!"; }
                if (amove == AMove.Volley) { volleyLeft = Phase == 1 ? 3 : Phase == 2 ? 4 : 5; volleyAt = Time.time; Enter(Beat.Recover, 56f / 60f); Status = "The bolts go down the line."; }
                else if (amove == AMove.Spread)
                {
                    int n = Phase == 1 ? 10 : Phase == 2 ? 12 : 14; float off = Random.value * 360f / n;
                    for (int i = 0; i < n; i++) { Vector3 dd = Quaternion.Euler(0, off + i * 360f / n, 0) * Vector3.forward; Bolt(Guardian.position + Vector3.up * 1.3f + dd * 1.6f * T_, dd * (Phase == 3 ? 7f : 6f)); }
                    Enter(Beat.Recover, 54f / 60f); Status = "The ring of violet flies out.";
                }
                else if (amove == AMove.Charge) { chargeLeft = Mathf.Min(gap + 3f * T_, 12f * T_); chargeHurt = false; Status = "He charges!"; }
                else if (amove == AMove.Slam)
                {
                    if (gap <= 1.6f * T_ && height <= 1.2f * T_) Hit(1.3f, true);
                    chargeHit = false; ringR = 1.6f * T_; slamRolling = ring != null;
                    Enter(Beat.Recover, 64f / 60f); Status = "He comes down, and the ring rolls out!";
                }
                else if (amove == AMove.Shield)
                {
                    if (shades != null)
                        for (int i = 0; i < shades.Length; i++)
                        {
                            var s = shades[i]; if (s == null) continue;
                            Vector3 at = Guardian.position + Quaternion.Euler(0, i * 120f + 60f, 0) * Vector3.forward * 3.2f * T_;
                            at.x = Mathf.Clamp(at.x, arenaMin.x + margin + 1f, arenaMax.x - margin - 1f); at.z = Mathf.Clamp(at.z, arenaMin.z + margin + 1f, arenaMax.z - margin - 1f); at.y = arenaMin.y + 0.05f;
                            var cc = s.GetComponent<CharacterController>(); if (cc != null) cc.enabled = false;
                            s.transform.position = at;
                            if (cc != null) cc.enabled = true;
                            s.gameObject.SetActive(true);
                            if (s.Health != null) s.Health.SetHP(s.Health.maxHP);
                        }
                    Enter(Beat.Recover, 80f / 60f); Status = "Three shades shield him. Destroy them: until they fall, nothing touches him.";
                }
                amove = AMove.None;
                break;

            case Beat.Stagger:
            case Beat.Recover:
                if (timer <= 0f)
                {
                    amove = AMove.None;
                    Enter(Beat.Approach, (Phase == 1 ? 46f : Phase == 2 ? 36f : 26f) / 60f * rage);
                    Status = AbShielded ? "His shades shield him: destroy them." : Phase == 1 ? "The Deceiver: " + taunts[0] : "He comes on.";
                }
                break;

            case Beat.Roar:
                if (timer <= 0f) { Enter(Beat.Approach, 24f / 60f); Status = "He comes on."; }
                break;
        }

        if (motor.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
        verticalSpeed -= 17f * T_ * dt;
        step.y = verticalSpeed * dt;
        motor.Move(step);
        Vector3 g = Guardian.position;   // he keeps to the hall, and does not fall: he has wings
        if (g.x < arenaMin.x || g.x > arenaMax.x || g.z < arenaMin.z || g.z > arenaMax.z || g.y < arenaMin.y - 0.2f)
        {
            motor.enabled = false; Guardian.position = new Vector3(Mathf.Clamp(g.x, arenaMin.x + 1f, arenaMax.x - 1f), Mathf.Max(g.y, arenaMin.y + 0.05f), Mathf.Clamp(g.z, arenaMin.z + 1f, arenaMax.z - 1f)); motor.enabled = true;
            verticalSpeed = 0f;
            if (chargeLeft > 0f) { chargeLeft = 0f; Enter(Beat.Recover, 60f / 60f); }
        }
    }
}
