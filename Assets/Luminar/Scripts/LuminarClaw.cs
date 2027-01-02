using System.Collections.Generic;
using UnityEngine;

// A demon: any of the kinds in LuminarDemonRules, as the phone's arena has them (Web/arena/rules.js). It comes on, circles till it's its turn, gives
// its warning, strikes, and rests. It can be blocked, parried and rolled from; a blow drives it back, and a heavy one throws it. What it looks like
// is LuminarDemon (or, for the men of the cult, LuminarCultist), which it puts on itself when the game starts, in place of the capsule the scene was built with.
[RequireComponent(typeof(CharacterController), typeof(LuminarHealth))]
[DefaultExecutionOrder(20)]
public sealed class LuminarClaw : MonoBehaviour
{
    public LuminarKnight player;
    public LayerMask walls;
    public Renderer tellMesh;               // the capsule: seen only if the demons' own shapes are missing. Turns red as it winds up
    [Min(1)] public int demonLevel = 3;     // head.js, CHAPELS[0].floors[0]: maze demon (35 HP)
    public bool rooted;                     // a shoot (the Root Fiend's): it stands where it grew and only takes blows
    public string kind = "";                // raker, hound, warder, gorger, ogre; empty: LuminarDemonRules.Choose says

    public LuminarHealth Health { get; private set; }
    public bool Staggered => boss != null ? boss.Open : phase == Phase.Reel;
    public LuminarWraith Boss => boss; LuminarWraith boss;   // the arena's guardian, if that is what it is: it does its own fighting
    public bool Shown => boss == null || boss.State != LuminarWraith.St.Asleep && boss.Born < 0.35f;   // up and about: something to fix his eyes on
    public bool Threat => boss != null ? boss.Threat : Busy; public bool RedBlow => boss != null ? boss.Red : K != null && K.red; public float WindUp => boss != null ? boss.WindUp : phase == Phase.Wind ? Mathf.Clamp01(t / Mathf.Max(0.05f, warn)) : phase == Phase.Act ? 1f : 0f;
    public float Tall => K == null ? 1.8f : K.tall * Mathf.Max(1f, transform.localScale.y > 1.2f ? 1.3f : 1f);
    public int Would(int dmg) => boss == null ? dmg : boss.Bites(dmg, 0f, true);   // how much of an arrow, or a companion's bite, gets through
    public LuminarDemonRules.Kind Kind => K;
    public float Radius => K == null ? 0.4f : K.r;
    public bool HasShield => guard > 0f;

    // registry so the knight can find the nearest living claw on a full floor
    static readonly List<LuminarClaw> live = new List<LuminarClaw>();
    public static int Remaining => live.Count;
    public static IReadOnlyList<LuminarClaw> Live => live;
    public static LuminarClaw Nearest(Vector3 from)
    {
        LuminarClaw best = null; float bestSq = float.MaxValue;
        foreach (LuminarClaw c in live)
        {
            if (c.Health == null || !c.Health.Alive) continue;
            float sq = (c.transform.position - from).sqrMagnitude;
            if (sq < bestSq) { bestSq = sq; best = c; }
        }
        return best;
    }

    // how hard they fight (the menu's System page)
    public static int Hard { get => Mathf.Clamp(PlayerPrefs.GetInt("luminar.hard", 1), 0, LuminarDemonRules.Levels.Length - 1); set => PlayerPrefs.SetInt("luminar.hard", value); }
    static LuminarDemonRules.Level H => LuminarDemonRules.Levels[Hard];

    enum Phase { Come, Wind, Act, Rest, Flinch, Reel }
    LuminarDemonRules.Kind K; Phase phase; CharacterController motor; LuminarFoe look; MaterialPropertyBlock tint; float hardHp = 1f;
    float t, cool, warn, last, guard, hurt, side = 1f, vy, speed, lay, seenAt = -9f; int sore; bool mad, hit, twice, thrown, walled, woken; Vector3 shove, struck = Vector3.back;
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    const float Aggro = 8f, Lose = 13f, Gravity = 17f * LuminarScale.Tile;

    void Awake()
    {
        motor = GetComponent<CharacterController>(); Health = GetComponent<LuminarHealth>(); tint = new MaterialPropertyBlock(); if (rooted) return;
        if (string.IsNullOrEmpty(kind)) kind = LuminarDemonRules.Choose(name, demonLevel, transform.position.x, transform.position.z); K = spar != null ? spar.Ways : LuminarDemonRules.Of(kind);
        hardHp = H.hp; Health.maxHP = Mathf.Max(1, Mathf.RoundToInt(Health.maxHP * K.hp * hardHp)); Health.SetHP(Health.maxHP); guard = K.shield * Health.maxHP; cool = Random.Range(0.3f, 1.2f); side = Random.value < 0.5f ? 1f : -1f;
        if (K.id == "wraith") { boss = gameObject.AddComponent<LuminarWraith>(); boss.Begin(this); return; }
        Dress();
        if (K.r > 0.6f) { motor.radius = Mathf.Min(motor.radius * 1.5f, 0.75f / Mathf.Max(0.01f, transform.localScale.x)); motor.center = new Vector3(0, Mathf.Max(motor.height / 2f, motor.radius), 0); }
    }
    // set by something that has charge of it (LuminarCopying): how much of each blow gets through to it; and a place it's making for, before all else, and stands at a while
    [System.NonSerialized] public System.Func<int, int> ward; [System.NonSerialized] public System.Func<bool> faded; public bool Faded => faded != null && faded(); [System.NonSerialized] public Vector3? errand; [System.NonSerialized] public System.Action reached; float errandT; const float ErrandFor = 2.1f;
    [System.NonSerialized] public LuminarSpar spar;   // not a foe at all: one of the Lumins, on the threshing floor
    // the rope: brought in to where he stands, off its feet
    public void Drawn(Vector3 to, float stop) { if (boss != null || rooted || K == null || K.red || !Health.Alive) return; Vector3 d = to - transform.position; d.y = 0f; float l = d.magnitude; if (l < 0.1f) return; shove = d / l * (Mathf.Max(0f, l - stop) * 7f); walled = true; To(Phase.Reel, 1.2f); }
    void Dress()
    {
        if (spar != null) { look = GetComponentInChildren<LuminarSparFoe>(true); return; }
        int tone = name.Contains("Shade") ? 0x6a4a86 : name.Contains("Cinder") || name.Contains("Charred") || name.Contains("Ash ") ? 0xc09a86 : name.Contains("Frost") ? 0xa8c4e0 : name.Contains("Drowned") || name.Contains("Void") ? 0x8fb0b8 : K.id == "warder" ? 0xb4bfe0 : 0xffffff;
        float own = Mathf.Max(0.01f, transform.localScale.x); look = K.model == "cult" ? LuminarCultist.Make(transform, K) : (LuminarFoe)LuminarDemon.Make(transform, K, demonLevel, tone, own > 1.2f ? 1.3f : 1f); if (look == null) return; look.watch = player != null ? player.transform : null;
        foreach (var r in GetComponentsInChildren<Renderer>(true)) if (!r.transform.IsChildOf(look.transform) && r.name != "Warning") r.enabled = false;   // the capsule, its nose
    }
    void OnEnable() { live.Add(this); if (K != null && boss == null && look == null && t > 0f) Dress(); To(Phase.Come); shove = Vector3.zero; thrown = false; lay = 0f; }
    void OnDisable() => live.Remove(this);

    bool Busy => phase == Phase.Wind || phase == Phase.Act;
    int Others() { int n = 0; foreach (var c in live) if (c != this && !c.rooted && c.Threat && (c.transform.position - transform.position).sqrMagnitude < 15f * 15f) n++; return n; }
    int Near() { int n = 0; foreach (var c in live) if (!c.rooted && c.woken && (c.transform.position - transform.position).sqrMagnitude < 15f * 15f) n++; return n; }

    void Update()
    {
        if (!Health.Alive || rooted || K == null || LuminarWatch.On) return; float dt = Time.deltaTime, was = t; if (dt <= 0f) return; if (boss != null) { boss.Step9(dt); return; } t += dt; hurt = Mathf.Max(0f, hurt - dt); bool foe = player != null && player.Health.Alive;
        Vector3 d = foe ? player.transform.position - transform.position : transform.forward * 99f; float height = Mathf.Abs(d.y); d.y = 0f; float gap = d.magnitude; Vector3 n = gap > 0.01f ? d / gap : transform.forward, go = Vector3.zero;
        bool see = foe && height < 1.1f * LuminarScale.Tile && gap < Lose && !Physics.Linecast(transform.position + Vector3.up, player.transform.position + Vector3.up, walls, QueryTriggerInteraction.Ignore); if (see) seenAt = Time.time; woken = foe && (woken ? gap < Lose && Time.time - seenAt < 2.5f : see && gap <= Mathf.Max(Aggro, K.range));
        switch (phase)
        {
            case Phase.Come:
                if (errand.HasValue) { Vector3 e = errand.Value - transform.position; e.y = 0f; float far9 = e.magnitude; if (far9 > 0.05f) Face(e / far9, 420f * dt); if (far9 > 1.35f) { go = e / far9 * (K.speed * 1.7f); errandT = 0f; } else if ((errandT += dt) >= ErrandFor) { errand = null; errandT = 0f; cool = 0.6f; reached?.Invoke(); } break; }
                errandT = 0f; if (!woken || !see) break; Face(n, 340f * dt); cool -= dt; int near = Near(); bool may = (spar == null || spar.Attacks) && cool <= 0f && Others() < Mathf.Max(near > 2 ? 2 : 1, Mathf.Min(H.many, near));
                float want = K.keep > 0f ? K.keep : may ? K.range * 0.8f : Mathf.Max(3.3f, K.range), off = gap - want;
                if (may && gap <= K.range) { Warn(1f); break; }
                if (Mathf.Abs(off) > 0.25f) go += n * (Mathf.Clamp(off * 2f, -0.6f, 1f) * K.speed);
                if (!may || K.keep > 0f) { if (Random.value < dt * 0.35f) side = -side; if (off < 2f) go += new Vector3(n.z, 0f, -n.x) * (side * K.speed * 0.42f); }
                break;
            case Phase.Wind:
                if (!foe || !woken) { To(Phase.Come); break; } if (t < warn - 0.12f) Face(n, 290f * dt); if (t >= warn) { To(Phase.Act); LuminarHuntSound.Play("swish", 0.25f); }
                break;
            case Phase.Act:
                float span = K.act * 0.7f, u = Mathf.Min(dt, Mathf.Max(0f, span - was)) / span; go = transform.forward * (Mathf.Min(K.dash * u, Mathf.Max(0f, gap - K.r - 0.45f)) / dt);
                foreach (float b in K.beats) if (phase == Phase.Act && was < b && t >= b && !(K.once && hit)) Beat(n, gap, see);
                if (phase != Phase.Act || t < K.act) break;
                if (!K.red && K.spit <= 0f && !twice && foe && gap < K.range + 0.8f && Random.value < H.again) { twice = true; Warn(0.62f); } else { twice = mad = false; sore = 0; To(Phase.Rest); }
                break;
            case Phase.Rest: if (t >= K.rest) { cool = K.cool * H.cool * Random.Range(0.7f, 1.3f); To(Phase.Come); } break;
            default: if (t >= last) { cool = Mathf.Max(cool, 0.35f); To(Phase.Come); } break;
        }
        // no two in one place
        foreach (var o in live) if (o != this && !o.rooted) { Vector3 x = transform.position - o.transform.position; if (Mathf.Abs(x.y) > 1.5f) continue; x.y = 0f; float l = x.magnitude, m = K.r + o.Radius + 0.25f; if (l < m && l > 0.01f) go += x / l * ((m - l) * 5f); }
        Move(go, dt); Show(dt, new Vector2(go.x, go.z).magnitude);
    }
    void Face(Vector3 n, float deg) => transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(n), deg);

    // one of its blows falls
    void Beat(Vector3 n, float gap, bool see)
    {
        int raw = Mathf.RoundToInt(LuminarDemonRules.Damage(K, demonLevel, H) - player.defense * 0.5f), dmg = Mathf.Max(1, raw); if (K.spit > 0f) { LuminarSpit.Throw(this, player, transform.position + Vector3.up * (K.model == "cult" ? 1.45f : 0.75f) + transform.forward * 0.7f, n, K.spit, dmg, walls); LuminarHuntSound.Play("spit", 0.5f); return; }
        if (K.red) LuminarFx.Quake(transform, 2.2f, 0f, false); float far = K.far + 0.25f + (transform.localScale.x > 1.2f ? 0.6f : 0f); if (!see || gap > far || (gap > 0.05f && Vector3.Angle(transform.forward, n) > 72f)) return;
        var r = player.ReceiveStrike(dmg, K.red); if (r != LuminarKnight.DefenseResult.Miss) { hit = true; player.Shoved(n, K.red ? 6f : r == LuminarKnight.DefenseResult.Hit ? 3.6f : r == LuminarKnight.DefenseResult.Block ? 2.4f : 0f); }
        if (r == LuminarKnight.DefenseResult.Parry) Parried(n);
    }
    public void Parried(Vector3 n) { if (boss != null) return; shove = -n * 3f; struck = -n; twice = mad = false; sore = 0; To(Phase.Reel, 1.45f * (1f + LuminarSkills.Sum(b => b.staggerK))); }   // + Off Balance, Relentless
    void Warn(float much) { To(Phase.Wind); warn = K.wind * H.wind * much + (Random.value < H.wait ? Random.Range(0.22f, 0.42f) : 0f); LuminarHuntSound.Play(K.red ? "roar" : K.model == "cult" ? "shout" : "growl", 0.35f); }

    void Move(Vector3 go, float dt)
    {
        if (motor.isGrounded && vy < 0f) { if (thrown && vy < -1.5f) { LuminarHuntSound.Play("earth", 0.6f); thrown = false; } vy = -2f; } vy -= Gravity * dt; Vector3 flat = (go + shove) * dt;
        // never off an edge, by its own feet or by a blow: what it carries, and the doors that wait on it, would be lost
        if (flat.sqrMagnitude > 1e-8f && !Physics.Raycast(transform.position + flat + flat.normalized * Mathf.Min(0.4f, K.r) + Vector3.up * 0.6f, Vector3.down, 2.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) { flat = Vector3.zero; shove = Vector3.zero; }
        var touch = motor.Move(flat + Vector3.up * (vy * dt)); float hard = new Vector2(shove.x, shove.z).magnitude;
        if ((touch & CollisionFlags.Sides) != 0 && hard > 5f && !walled && AtWall(shove / hard)) { walled = true; shove *= -0.25f; int more = Mathf.RoundToInt((6f + hard) * Mathf.Max(1f, 0.6f + demonLevel * 0.1f)); LuminarFx.Pop(gameObject, $"into the wall! {more}", LuminarFx.Gold, true); LuminarFx.Freeze(0.08f); Jolt(0.6f); LuminarHuntSound.Play("boom", 0.4f); hurt = 0.32f; Take(more); if (Health.Alive) To(Phase.Reel, 1.7f); }
        shove *= Mathf.Exp(-7f * dt); speed = go.magnitude;
    }
    bool AtWall(Vector3 way) => Physics.SphereCast(transform.position + Vector3.up * 0.9f, 0.2f, way, out var h, K.r * Mathf.Max(1f, transform.localScale.x) + 0.7f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && h.normal.y < 0.5f && h.collider.GetComponentInParent<LuminarHealth>() == null;

    // ---------- struck ----------
    public enum Took { Hurt, OnShield, Broke }
    // is his shield between them? It's up as he comes on, down as he winds up, strikes, rests or reels
    public bool Blocks(Vector3 from) { if (guard <= 0f || (phase != Phase.Come && phase != Phase.Flinch)) return false; Vector3 d = from - transform.position; d.y = 0f; return Vector3.Angle(transform.forward, d) < 69f; }
    // the knight's own blow. from: where he stands; heft: the weapon's weight; far: how far it sends it; reel: it reels, whatever it was doing
    public Took Strike(int dmg, Vector3 from, float heft, float far, bool round, bool crush, bool reel)
    {
        if (rooted || K == null) { ReceiveSword(dmg); return Took.Hurt; } Vector3 way = transform.position - from; way.y = 0f; way = way.sqrMagnitude > 0.001f ? way.normalized : -transform.forward; if (!round && player != null) way = player.transform.forward; struck = way; if (boss != null) { float heave = Mathf.Max(0.3f, (far - 0.22f) / 0.72f); boss.Struck(dmg, way, heft, heave / Mathf.Max(0.1f, heft), reel, false, true); return Took.Hurt; } bool sent = !K.red && far > LuminarDemonRules.Thrown;
        if (Blocks(from)) { guard -= dmg * (0.7f + heft) * (1f + LuminarSkills.Sum(b => b.sunder)); if (crush || guard <= 0f) { guard = 0f; if (look != null) look.Break(); shove = way * (far * 4.9f); To(Phase.Reel, 1.9f); return Took.Broke; } shove = way * (far * 3.2f); if (reel) To(Phase.Reel, 0.95f); return Took.OnShield; }
        shove = way * (far * 7f); walled = false; if (sent) { vy = LuminarDemonRules.Lift(far) * 1.3f; thrown = true; } hurt = 0.32f; Take(dmg); if (!Health.Alive) return Took.Hurt;
        if (sent) { sore = 0; To(Phase.Reel, reel ? 1.85f : 1.5f); lay = 1f; return Took.Hurt; } if (reel) { To(Phase.Reel, K.red ? 1.1f : 1.3f); return Took.Hurt; } Flinch(dmg); return Took.Hurt;
    }
    void Flinch(int dmg)
    {
        if (Busy && dmg >= K.poise * Health.maxHP && !mad) { cool = 50f / 60f; To(Phase.Flinch, 0.35f); }
        if (++sore >= 3 && !Busy) { sore = 0; mad = true; cool = 0f; if (phase != Phase.Come && phase != Phase.Reel) To(Phase.Come); }   // struck three times running, it stops flinching and comes on
    }
    // anything else that hurts it: an arrow, the companion, holy light
    public void ReceiveSword(int damage) { if (!Health.Alive) return; if (boss != null) { boss.Struck(damage, Vector3.zero, 0f, 1f, false, true, false); return; } hurt = 0.32f; Take(damage); if (Health.Alive && !rooted && K != null) Flinch(damage); }
    // it burns (The Unconsumed): hurt, but not put off its stroke
    public void Singe(int damage) { if (!Health.Alive) return; if (boss != null) boss.Struck(damage, Vector3.zero, 0f, 1f, false, true, false); else { hurt = Mathf.Max(hurt, 0.12f); Take(damage); } }
    public void Bitten(int damage) => Take(damage);   // (the guardian, once it knows how much of a blow bit)
    void Take(int damage)
    {
        if (spar != null) { spar.Landed(); return; } if (ward != null) { damage = ward(damage); if (damage <= 0) return; }
        if (!Health.Hurt(damage) || Health.Alive) return;
        // a demon down is worth something: more for a stronger one
        if (player != null) { int xp = 6 + 4 * demonLevel; LuminarProgress.GainXp(player, xp); LuminarFx.Pop(player.gameObject, $"+{xp} XP", LuminarFx.Gold, false); }
        if (boss != null) boss.Die();
        if (look != null) { look.struck = struck; look.hurt = 0f; look.Fall(shove); look = null; LuminarHuntSound.Play("die", 0.5f); }
        gameObject.SetActive(false);
    }
    // the companion's pounce (or its roar), or a skill: it reels, as from a parry
    public void Stagger() { if (boss != null) { boss.Stagger(); return; } if (Health != null && Health.Alive && !rooted) To(Phase.Reel, 1.2f * (1f + LuminarSkills.Sum(b => b.staggerK))); }
    void Jolt(float u) { var c = Camera.main != null ? Camera.main.GetComponent<LuminarOrbit>() : null; if (c != null) c.Jolt(u); }

    void To(Phase next, float forHowLong = 0f)
    {
        phase = next; t = 0f; last = forHowLong; hit = false; if (next != Phase.Reel) lay = 0f; if (tellMesh == null || look != null || tint == null) return;
        if (next == Phase.Wind) { tint.Clear(); tint.SetColor(BaseColor, new Color(1f, 0.2f, 0.2f)); tellMesh.SetPropertyBlock(tint); } else tellMesh.SetPropertyBlock(null);
    }
    void Show(float dt, float v)
    {
        if (look == null) return; look.wind = phase == Phase.Wind ? t / Mathf.Max(0.05f, warn) : errand.HasValue && errandT > 0f ? errandT / ErrandFor : -1f; look.blow = phase == Phase.Act ? t : -1f; look.open = phase == Phase.Rest; look.reel = phase == Phase.Reel; look.hurt = hurt; look.speed = v; look.mad = mad; look.struck = struck; look.shielded = guard > 0f; look.guard = phase == Phase.Come || phase == Phase.Flinch ? 1f : 0f;
        float all = warn + K.beats[0]; look.mark = phase == Phase.Wind ? t / all : phase == Phase.Act && t < K.beats[0] ? (warn + t) / all : -1f; bool flat = lay > 0f && phase == Phase.Reel && last - t > 0.35f; look.lay += ((flat ? 1f : 0f) - look.lay) * Mathf.Min(1f, dt * (flat ? 11f : 7f));
    }
}

// What the Gorger spits. It can be blocked, rolled from, or parried back at it.
public sealed class LuminarSpit : MonoBehaviour
{
    LuminarClaw from; LuminarKnight at; Vector3 way; float speed, t; int dmg; LayerMask walls; bool back, fire;
    public static void Throw(LuminarClaw from, LuminarKnight at, Vector3 where, Vector3 way, float speed, int dmg, LayerMask walls)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); g.name = "Spit"; Destroy(g.GetComponent<Collider>()); g.transform.position = where; g.transform.localScale = Vector3.one * 0.32f; bool fire = from != null && from.Kind != null && from.Kind.model == "cult"; g.GetComponent<Renderer>().sharedMaterial = LuminarFx.Glow(fire ? new Color(1f, 0.35f, 0.16f) : new Color(0.66f, 1f, 0.35f));
        var s = g.AddComponent<LuminarSpit>(); s.from = from; s.at = at; Vector3 to = at.transform.position + Vector3.up * 0.95f - where; s.way = to.sqrMagnitude > 0.01f ? to.normalized : way; s.speed = speed; s.dmg = dmg; s.walls = walls; s.fire = fire;
    }
    void Update()
    {
        float dt = Time.deltaTime; t += dt; Vector3 p = transform.position, q = p + way * (speed * dt); if (t > 3.5f || Physics.Linecast(p, q, walls, QueryTriggerInteraction.Ignore)) { Splash(); return; } transform.position = q;
        if (back) { foreach (var c in new List<LuminarClaw>(LuminarClaw.Live)) if (c.Health != null && c.Health.Alive && (c.transform.position + Vector3.up * 0.8f - q).magnitude < c.Radius + 0.5f) { LuminarFx.Pop(c.gameObject, (dmg * 2).ToString(), LuminarFx.Damage, true); c.ReceiveSword(dmg * 2); if (c.Health.Alive) c.Stagger(); Splash(); return; } return; }
        if (at == null || !at.Health.Alive) return; Vector3 d = at.transform.position + Vector3.up * 0.95f - q; if (new Vector2(d.x, d.z).magnitude > 0.6f || Mathf.Abs(d.y) > 1f) return;
        var r = at.ReceiveStrike(dmg); if (r == LuminarKnight.DefenseResult.Miss) return; if (r == LuminarKnight.DefenseResult.Parry) { back = true; t = 0f; speed *= 1.6f; way = from != null && from.isActiveAndEnabled ? (from.transform.position + Vector3.up * 0.7f - q).normalized : -way; return; } Splash();
    }
    void Splash() { for (int i = 0; i < 8; i++) LuminarFx.Splinter(transform.position, fire ? 0xff6a2a : 0x8fe04a); LuminarHuntSound.Play(fire ? "earth" : "water", 0.25f); Destroy(gameObject); }
}
