using UnityEngine;
using S = LuminarStrikes;

// The Lumins' strikes (LuminarStrikes) in the knight's hands. Each is his own weapon's blow, done at a certain moment: so what it's worth is still his weapon, his strength and his
// skills, and it's done the same way with any of them. One strike straight after another, different one joins on to it, and is the stronger for it.
public sealed partial class LuminarKnight
{
    public int Special { get; private set; } = -1;   // which of them this blow is; -1: a plain one
    public bool Straight => Loosed && (Special < 0 || Special == S.Trumpet);   // a held blow let go starts from drawn back; the strikes draw back as they come
    public int Flowing => flowing;
    int rolled = -1, links, lastSpecial = -1; float rollSide, parriedAt = -9f, ranFrom = -9f, linkAt = -9f, fellSince; readonly float[] ready9 = new float[10]; bool toldFlow;
    bool Plunging => Special == S.Descent && swingLeft > 0f && hitPending && !motor.isGrounded && BlowTime >= HitAt - 0.05f && Time.time - fellSince < 1.6f;

    // as he rolls: toward the one he's fixed on, round him, or away
    void Rolled9(bool moving)
    {
        rolled = moving ? S.Step : S.Tide; if (!moving || Focus == null) return; Vector3 d = Focus.position - transform.position; d.y = 0f; float a = Vector3.SignedAngle(d, dodgeDir, Vector3.up);
        rolled = Mathf.Abs(a) > 125f ? S.Tide : Mathf.Abs(a) > 42f ? S.Eye : S.Step; rollSide = a > 0f ? 1f : -1f;
    }
    void StrikeTick(Vector3 wish)
    {
        if (sprint && !crouch && motor.isGrounded && wish.sqrMagnitude > 0.5f && dodgeLeft <= 0f) { if (ranFrom < 0f) ranFrom = Time.time; } else if (swingLeft <= 0f) ranFrom = -9f;
        if (flowing < 4) toldFlow = false; else if (!toldFlow && S.Known(S.Trumpet)) { toldFlow = true; LuminarFx.Pop(gameObject, "The trumpet: hold, and let go", LuminarFx.Gold, false); }
        if (Special == S.Descent && swingLeft > 0f && hitPending && !motor.isGrounded && BlowTime > 0.10f) vy = Mathf.Min(vy, -10f);
    }

    // which of them this moment calls for, if he knows it
    int Called(Vector2 stick)
    {
        float now = Time.time; bool On(int i) => S.Known(i) && now >= ready9[i];
        if (now - parriedAt < 1.3f && On(S.Open)) return S.Open;
        if (!motor.isGrounded && now - groundedAt > 0.10f && !Vaulting && On(S.Descent)) return S.Descent;
        if (now - rollAt < 0.62f) { if (rolled == S.Eye && Focus != null && On(S.Eye)) return S.Eye; if (rolled == S.Tide) { if (On(S.Tide)) return S.Tide; } else if (On(S.Step)) return S.Step; }
        if (ranFrom > 0f && now - ranFrom > 0.45f && On(S.Wind)) return S.Wind;
        if (crouch && On(S.Root)) return S.Root;
        if (guarding && On(S.Door)) return S.Door;
        if (Focus != null && stick.y < -0.5f && On(S.Reach)) return S.Reach;
        return -1;
    }

    // the swing has begun: if it's one of them, it becomes that instead
    void StrikeBegin(Vector2 stick)
    {
        Special = -1; if (!LuminarForgeRules.Fights(InHand)) return; int i = Called(stick); if (i < 0) return;
        var k = InHand; var b = Make(i, k); if (b == null) return; Special = i; blow = b; chain = 0; charge = -1f; full = false; power = b.power; swingLeft = SwingTime; ready9[i] = Time.time + S.All[i].rest; fellSince = Time.time; if (i == S.Open) parriedAt = -9f; rollAt = Mathf.Min(rollAt, Time.time - 0.46f); Join(i);
        LuminarHuntSound.Play("swish", 0.5f); if (i == S.Descent) vy = Mathf.Min(vy, 1.5f); if (i == S.Eye) punishReady = true; if (i == S.Wind) ranFrom = -9f;
    }
    // straight on from a different one that landed
    void Join(int i) { links = Time.time - linkAt < 2.2f && lastSpecial != i && lastSpecial >= 0 ? Mathf.Min(3, links + 1) : 0; power *= 1f + 0.12f * links; }

    static LuminarForgeRules.Blow Make(int i, ForgeClass k)
    {
        var kind = LuminarForgeRules.Kinds[(int)k]; var first = LuminarForgeRules.Next(k, 0); var second = LuminarForgeRules.Next(k, 1); var held = LuminarForgeRules.Held(k); if (held == null) return null; string last = LuminarForgeRules.Last(k).id;
        if (k == ForgeClass.Spear) last = "thrust"; float heft = LuminarSwing.Of(kind.id)?.heft ?? 0.15f, slow = 1f + 0.45f * heft;
        LuminarForgeRules.Blow B(string id, float at, float swing, float reach, float arc, float much, float leap = 0f, bool reel = false, bool crush = false, bool ring = false, bool spin = false, float hop = 0f)
            => new LuminarForgeRules.Blow { id = id, name = S.All[i].name, at = at * slow, swing = swing * slow, reach = reach, arc = arc, power = kind.power * much, full = 1f, leap = leap, reel = reel, crush = crush, ring = ring, spin = spin, hop = hop };
        switch (i)
        {
            case S.Step: return B(last, 0.24f, 0.52f, kind.reach + 0.5f, 42f, 1.35f, leap: 2.6f, crush: true);
            case S.Open: return B(k == ForgeClass.Sword ? "thrust" : last, 0.22f, 0.56f, kind.reach + 0.5f, 70f, 2.0f, leap: 1.4f, reel: true, crush: true);
            case S.Tide: return B(first.id, 0.26f, 0.54f, kind.reach + 0.4f, 60f, 1.45f, leap: 3.4f);
            case S.Root: return B(k == ForgeClass.Staff ? "legs" : first.id, 0.30f, 0.66f, kind.reach + 0.3f, 180f, 1.05f, reel: true, spin: true);
            case S.Descent: return B(k == ForgeClass.Sword ? "cut" : last, 0.26f, 0.72f, 2.9f, 180f, 1.6f, leap: 1.5f, ring: true);
            case S.Reach: return B(second.id, 0.26f, 0.66f, 6.0f, 32f, 0.6f);
            case S.Wind: return B(k == ForgeClass.Sword ? "cut" : last, 0.24f, 0.58f, kind.reach + 0.4f, 62f, 1.5f, leap: 3.4f, hop: 0.12f);
            case S.Door: return B(second.id, 0.18f, 0.50f, 2.1f, 65f, 0.5f, leap: 1.1f, reel: true, crush: true);
            case S.Eye: return B(first.id, 0.34f, 0.64f, kind.reach + 0.4f, 80f, 1.15f);
        }
        return null;
    }
    // a full held blow, after four landed and none taken: the trumpet
    void TrumpetMaybe()
    {
        Special = -1; if (!full || flowing < 4 || !S.Known(S.Trumpet)) return; var h = blow; float was = power; blow = new LuminarForgeRules.Blow { id = h.id, name = S.All[S.Trumpet].name, at = h.at, swing = h.swing, reach = 4.6f, arc = 180f, power = h.power, full = h.full, least = h.least, most = h.most, leap = 0f, ring = true, spin = h.spin, reel = true };
        Special = S.Trumpet; power = was * 1.3f; flowing = 0; Join(S.Trumpet); LuminarSounds.Play("levelUp", 0.35f);
    }

    // the Unturned Eye: round him, his eyes on him all the way
    Vector3 Around(float dt)
    {
        Transform at = meant != null ? meant.transform : Focus; if (at == null || swingLeft <= 0f || !hitPending || HitAt <= 0f) return Vector3.zero; Vector3 from = transform.position - at.position; float y = from.y; from.y = 0f; float r = from.magnitude; if (r < 0.1f) return Vector3.zero;
        float near = meant != null ? meant.Radius + 1.15f : blow.reach * 0.8f, to = Mathf.MoveTowards(r, Mathf.Min(r, near), 9f * dt); Vector3 next = Quaternion.Euler(0f, -rollSide * 150f * dt / HitAt, 0f) * (from / r) * to, move = next - from; transform.rotation = Quaternion.LookRotation(-next); return Vector3.ClampMagnitude(move, 16f * dt);
    }

    // it has struck something
    void StrikeLanded()
    {
        if (Special < 0) return; linkAt = Time.time; lastSpecial = Special; LuminarFx.Pop(gameObject, S.All[Special].name + (links > 0 ? $"   ·   joined ×{links + 1}" : ""), LuminarFx.Gold, false);
        if (Special == S.Trumpet) LuminarGlow9.Ring(transform.position, 4.6f, new Color(1f, 0.90f, 0.62f));
    }
    void Drew(Transform what, LuminarClaw c)   // the rope
    {
        LuminarGlow9.Rope(this, what); if (c != null) c.Drawn(transform.position, 1.35f + c.Radius);
    }
}

// the light and the rope the strikes show
public sealed class LuminarGlow9 : MonoBehaviour
{
    LineRenderer line; float t, life, wide; Transform a, b; bool rope; Vector3 at; Color col;
    static LuminarGlow9 Make(Color c, float w) { var g = new GameObject("Strike light"); var q = g.AddComponent<LuminarGlow9>(); q.line = g.AddComponent<LineRenderer>(); q.line.sharedMaterial = LuminarFx.Glow(c); q.line.useWorldSpace = true; q.line.startWidth = q.line.endWidth = w; q.line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; q.col = c; return q; }
    public static void Ring(Vector3 at, float wide, Color c) { var q = Make(c, 0.16f); q.at = at; q.wide = wide; q.life = 0.55f; q.line.positionCount = 49; q.Update(); var l = q.gameObject.AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.range = wide * 2f; l.intensity = 3f; q.transform.position = at + Vector3.up * 1.4f; }
    public static void Rope(LuminarKnight k, Transform to) { var q = Make(new Color(0.80f, 0.66f, 0.42f), 0.045f); q.a = k.transform; q.b = to; q.rope = true; q.life = 0.42f; q.line.positionCount = 14; q.Update(); }
    void Update()
    {
        t += Time.deltaTime; if (t >= life || rope && (a == null || b == null)) { Destroy(gameObject); return; } float u = t / life;
        if (rope) { Vector3 p = a.position + Vector3.up * 1.15f + a.forward * 0.35f, q = b.position + Vector3.up * 1.05f; for (int i = 0; i < 14; i++) { float v = i / 13f; line.SetPosition(i, Vector3.Lerp(p, q, v) + Vector3.up * (Mathf.Sin(v * 3.14f) * 0.35f * (1f - u))); } return; }
        float r = wide * (1f - (1f - u) * (1f - u)); line.startWidth = line.endWidth = 0.22f * (1f - u) + 0.01f; for (int i = 0; i < 49; i++) { float s = i / 48f * 6.2832f; line.SetPosition(i, at + new Vector3(Mathf.Cos(s) * r, 0.25f + 0.9f * u, Mathf.Sin(s) * r)); } var l = GetComponent<Light>(); if (l != null) l.intensity = 3f * (1f - u);
    }
}
