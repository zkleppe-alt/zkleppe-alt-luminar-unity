using System.Collections.Generic;
using UnityEngine;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// The arena's guardian: a chapel's Iron Wraith, as the phone's arena has it (Web/arena/boss.js). It is a LuminarClaw of the kind "wraith": the claw hands it
// every frame and every blow, so arrows, companions, skills and the knight's fixed eye find it as they find any foe. What it looks like is LuminarWraithBody.
//   Its iron turns most of a blow while it stalks and strikes. It comes in runs of blows, each painted on the ground before it falls: gold can be guarded or
//   parried, red can only be rolled. After a run it rests, and then everything bites. And its guard can be cracked: every parry, every roll clean through a
//   blow and every heavy blow on its iron fills the gold bar; full, it falls open. Three phases, at two thirds and one third.
public sealed class LuminarWraith : MonoBehaviour
{
    public enum Shape { Arc, Slam, Spin, Line }
    public sealed class Blow { public Shape sh; public float tel, far, arc, w, at, lunge, dmg; public int side = 1; public bool red, pull, lept; public Blow Leap(float how) { var b = (Blow)MemberwiseClone(); b.lunge = how; b.lept = true; return b; } }
    sealed class Run { public string name; public float n, near, far; public int vanish; public Blow[] s, end = new Blow[0]; }
    static Blow Arc(float tel, int side, float lunge = 0.9f) => new Blow { sh = Shape.Arc, tel = tel, far = 3.3f, arc = 1.12f, lunge = lunge, side = side, dmg = 14 };
    static Blow Slam(float tel, float lunge = 1.3f, float far = 2.5f) => new Blow { sh = Shape.Slam, tel = tel, far = far, at = 1.7f, lunge = lunge, dmg = 23, red = true };
    static Blow Lash(float tel, int side) => new Blow { sh = Shape.Line, tel = tel, far = 6.6f, w = 1.15f, lunge = 0.4f, side = side, dmg = 13 };
    static Blow Spin(float tel) => new Blow { sh = Shape.Spin, tel = tel, far = 3.7f, lunge = 0.3f, dmg = 20, red = true };
    static readonly Blow Pull = new Blow { sh = Shape.Line, tel = 0.85f, far = 11f, w = 1.1f, dmg = 8, pull = true };
    // what it knows in each phase: n how likely, near / far: only when he's further or nearer than this
    static readonly Run[][] Runs = {
        new[] { new Run { n = 3, name = "Flail", far = 5.5f, s = new[] { Arc(0.68f, 1), Arc(0.42f, -1), Slam(0.78f) } }, new Run { n = 2, name = "Lash", s = new[] { Lash(0.72f, 1), Lash(0.48f, -1) } }, new Run { n = 2, name = "Haul", near = 4, s = new[] { Pull, Arc(0.5f, 1), Arc(0.42f, -1) } }, new Run { n = 1, name = "Leap", near = 4.5f, s = new[] { Slam(0.95f, 5f, 2.9f) } } },
        new[] { new Run { n = 3, name = "Flail", far = 5.5f, s = new[] { Arc(0.62f, 1), Arc(0.38f, -1), Arc(0.38f, 1), Slam(0.72f) } }, new Run { n = 2, name = "Step", vanish = 1, s = new[] { Arc(0.6f, 1, 0.6f), Arc(0.4f, -1) } }, new Run { n = 2, name = "Haul", near = 4, s = new[] { Pull, Arc(0.46f, 1), Slam(0.7f) } }, new Run { n = 1, name = "Lash", s = new[] { Lash(0.66f, 1), Lash(0.42f, -1), Lash(0.42f, 1) } } },
        new[] { new Run { n = 3, name = "Iron storm", far = 5.5f, s = new[] { Arc(0.58f, 1), Arc(0.34f, -1), Slam(0.66f), Spin(0.56f) } }, new Run { n = 3, name = "Step", vanish = 2, s = new[] { Arc(0.56f, 1, 0.6f) }, end = new[] { Spin(0.62f) } }, new Run { n = 2, name = "Haul", near = 4, s = new[] { Pull, Arc(0.42f, 1), Arc(0.34f, -1), Slam(0.64f) } }, new Run { n = 1, name = "Leap", near = 4.5f, s = new[] { Slam(0.85f, 5.5f, 3f), Spin(0.6f) } } } };
    static readonly string[] Say = { "", "The chains rise. Roll through them, or jump", "The iron howls. It steps through the dark" }; static readonly float[] Idle = { 1.0f, 0.75f, 0.5f };
    public const float Hall = 10.4f; const float Thick = 0.85f, Pace = 2.1f, Range = 3.3f;

    public enum St { Asleep, Come, Wind, Act, Rest, Gone, Roar, Reel, Dead }
    public St State { get; private set; } = St.Asleep; public Blow Step { get; private set; } public float T { get; private set; } public float WindFor { get; private set; } = 1f; public float Born { get; private set; } public float Hurt { get; private set; } public float Hop { get; private set; } public float Speed { get; private set; } public bool Fallen { get; private set; }
    public int Phase { get; private set; } public float Post { get; private set; } public Vector3 Home => home; public readonly List<Wave> waves = new List<Wave>(); public Chains chains;
    public sealed class Wave { public Vector3 at; public float r = 0.8f; public bool hit; }
    public sealed class Chains { public float t, a, dir, wait, up; public int n; }
    public bool Open => State == St.Reel || State == St.Rest; public bool Shut => State == St.Asleep || State == St.Roar || State == St.Gone || State == St.Dead || Born > 0f;   // nothing touches it
    public bool Threat => State == St.Wind || State == St.Act; public float WindUp => State == St.Wind ? Mathf.Clamp01(T / Mathf.Max(0.05f, WindFor)) : State == St.Act ? 1f : 0f; public bool Red => Step != null && Step.red;

    LuminarClaw claw; CharacterController motor; LuminarWraithBody body; Vector3 home, shove; float dur, cool, postT, side = 1f, rest9, vy, away, said = -9f, sayFor; string last = "", line = ""; Blow[] run; Run m; int i, left; bool landed, rang, chainSaid;
    LuminarKnight Him => claw.player; LuminarDemonRules.Level H => LuminarDemonRules.Levels[LuminarClaw.Hard];
    float Dmg(float d) => d * (8f + claw.demonLevel * 0.7f) / 10.8f * (1f + 0.12f * Phase) * (1f + (H.dmg - 1f) * 0.7f) - Him.defense * 0.5f;

    public void Begin(LuminarClaw c)
    {
        claw = c; home = transform.position; motor = GetComponent<CharacterController>(); float own = Mathf.Max(0.01f, transform.localScale.x); motor.radius = Thick * 0.8f / own; motor.height = 2.9f / own; motor.center = new Vector3(0f, motor.height / 2f, 0f); motor.enabled = false;
        body = LuminarWraithBody.Make(this); foreach (var r in GetComponentsInChildren<Renderer>(true)) if (body != null && !r.transform.IsChildOf(body.transform)) r.enabled = false;
    }
    void To(St s, float d = 0f) { State = s; T = 0f; dur = d; if (s == St.Act) Fallen = false; Hop = 0f; }
    void Tell(string s, float secs) { line = s; said = Time.time; sayFor = secs; }
    // he's gone, or down: it sinks back where it was and is whole again
    void Sleep() { To(St.Asleep); run = null; Step = null; chains = null; waves.Clear(); Phase = 0; Post = 0f; Born = 0f; shove = Vector3.zero; motor.enabled = false; transform.position = home; motor.enabled = false; claw.Health.SetHP(claw.Health.maxHP); }
    static float Yaw(Vector3 d) => Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;

    public void Step9(float dt)
    {
        Hurt = Mathf.Max(0f, Hurt - dt); if (State == St.Dead) return; T += dt; bool foe = Him != null && Him.Health.Alive; Vector3 d = foe ? Him.transform.position - transform.position : transform.forward * 99f; d.y = 0f; float gap = Mathf.Max(0.01f, d.magnitude); Vector3 n = d / gap; float out9 = foe ? Flat(Him.transform.position - home).magnitude : 99f;
        if (State == St.Asleep) { if (foe && out9 < Hall - 1f && Mathf.Abs(Him.transform.position.y - home.y) < 2f) { Phase = 0; Post = 0f; cool = 1.2f; Born = 1.6f; last = ""; transform.rotation = Quaternion.LookRotation(n); motor.enabled = true; To(St.Come); LuminarHuntSound.Play("boom", 0.5f); Tell("The Iron Wraith", 2.4f); } return; }
        away = foe && out9 < Hall + 6f ? 0f : away + dt; if (away > 3f) { Sleep(); return; }
        if (Born > 0f) { Born = Mathf.Max(0f, Born - dt); transform.rotation = Quaternion.LookRotation(n); if (Born <= 0f) { LuminarHuntSound.Play("roar", 0.8f); Jolt(0.6f); } return; }
        postT += dt; if (postT > 3f) Post = Mathf.Max(0f, Post - dt * 0.05f); Vector3 go = shove; shove *= Mathf.Exp(-7f * dt); Speed = 0f;
        void Turn(float rad) => transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(n), rad * Mathf.Rad2Deg);
        if (!foe) { if (State != St.Come) { run = null; Step = null; To(St.Come); } Move(go, dt); Hallway(dt); return; }
        Vector3 walk = Vector3.zero;
        switch (State)
        {
            case St.Come:
                Turn(dt * 4.5f); cool -= dt; float want = cool <= 0f ? Range * 0.85f : 4.2f, off = gap - want; if (cool <= 0f && (gap < 5.5f || cool < -0.9f)) { Pick(gap); break; }
                if (Mathf.Abs(off) > 0.3f) walk = n * (Mathf.Clamp(off, -0.5f, 1f) * Pace * (1f + 0.18f * Phase)); if (Random.value < dt * 0.3f) side = -side; walk += new Vector3(n.z, 0f, -n.x) * (side * Pace * 0.4f); break;
            case St.Wind:
                if (T < WindFor - 0.16f) Turn(dt * (Step.sh == Shape.Line ? 3.2f : 5f)); if (Step.lunge > 3f && !Step.lept || Step.lept) Step = Step.Leap(Mathf.Clamp(gap - Step.at, 0.6f, 5.5f));
                if (T >= WindFor) { To(St.Act); LuminarHuntSound.Play(Step.pull ? "clang" : "swish", 0.5f); } break;
            case St.Act:
                float in9 = Step.lept ? 0.26f : 0.12f, u0 = Mathf.Clamp01((T - dt) / in9), u1 = Mathf.Clamp01(T / in9), far = Step.lunge * (u1 - u0); if (!Step.lept && Step.sh != Shape.Slam) far = Mathf.Min(far, Mathf.Max(0f, gap - Thick - 0.9f)); go += transform.forward * (far / dt); Hop = Step.lept ? Mathf.Sin(Mathf.PI * u1) * 1.1f : 0f;
                if (T >= in9 && !Fallen) { Fallen = true; Move(go, dt); go = Vector3.zero; Fall(Step); } if (State == St.Act && T >= in9 + 0.24f) { if (left > 0 && i >= run.Length) Vanish(); else Next(); } break;
            case St.Rest: if (T >= rest9) { cool = Idle[Phase] * (0.6f + H.cool) * (0.7f + 0.5f * Random.value); To(St.Come); } break;
            case St.Gone:
                if (T < dur) break; float b = Him.transform.eulerAngles.y + 180f + (Random.value - 0.5f) * 74f; Vector3 way = Quaternion.Euler(0f, b, 0f) * Vector3.forward * 2.7f, to = Him.transform.position + way; if (Flat(to - home).magnitude > Hall - 1f) to = Him.transform.position - way; to.y = home.y;
                motor.enabled = false; transform.SetPositionAndRotation(to, Quaternion.LookRotation(Flat(Him.transform.position - to))); motor.enabled = true; LuminarHuntSound.Play("boom", 0.35f); Next(); break;
            case St.Roar:
                Turn(dt * 3f); if (!rang && T > 0.75f) { rang = true; waves.Add(new Wave { at = transform.position }); chains = new Chains { n = Phase, a = Yaw(Flat(Him.transform.position - home)) + 90f, dir = Random.value < 0.5f ? 1f : -1f }; LuminarHuntSound.Play("roar", 1f); LuminarHuntSound.Play("boom", 0.8f); Jolt(1f); }
                if (T >= dur) { cool = 0.5f; To(St.Come); } break;
            case St.Reel: if (T >= dur) { cool = 0.6f; To(St.Come); } break;
        }
        Speed = walk.magnitude; Move(go + walk, dt); Hallway(dt);
    }
    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
    void Move(Vector3 v, float dt)
    {
        if (!motor.enabled) return; if (State == St.Gone) return; vy = motor.isGrounded ? -2f : vy - 17f * LuminarScale.Tile * dt; Vector3 step = v * dt, at = Flat(transform.position + step - home); float most = Hall - Thick; if (at.magnitude > most) { Vector3 to = home + at.normalized * most; step = Flat(to - transform.position); } motor.Move(step + Vector3.up * (vy * dt));
    }
    void Jolt(float u) { var c = Camera.main != null ? Camera.main.GetComponent<LuminarOrbit>() : null; if (c != null) c.Jolt(u); }

    // ---------- what it does ----------
    void Next()
    {
        if (run == null || i >= run.Length) { rest9 = (Step != null && Step.red && !landed ? 1.75f : 1.25f) * (H.cool < 0.5f ? 0.85f : 1f); run = null; Step = null; To(St.Rest); return; }
        Step = run[i++]; To(St.Wind); WindFor = Step.tel * (H.wind + (H.dmg <= 1f ? 0.2f : 0f)) + (i > 1 && Random.value < H.wait * 0.6f ? 0.16f + 0.14f * Random.value : 0f); landed = false; LuminarHuntSound.Play(Step.red ? "roar" : "growl", 0.4f);
    }
    void Pick(float gap)
    {
        var L = new List<Run>(); float all = 0f; foreach (var r in Runs[Phase]) if (!(r.near > 0f && gap < r.near) && !(r.far > 0f && gap > r.far) && r.name != last) { L.Add(r); all += r.n; } if (L.Count == 0) { L.Add(Runs[Phase][0]); all = L[0].n; }
        float x = Random.value * all; int k = 0; while (k < L.Count - 1 && (x -= L[k].n) > 0f) k++; m = L[k]; last = m.name; i = 0; run = m.s; left = 0; if (m.vanish > 0) { left = m.vanish; Vanish(); } else Next();
    }
    void Vanish() { left--; Step = null; i = 0; if (left > 0 || m.end.Length == 0) run = m.s; else { var l = new List<Blow>(m.s); l.AddRange(m.end); run = l.ToArray(); } To(St.Gone, 0.75f); LuminarHuntSound.Play("wings", 0.5f); for (int q = 0; q < 6; q++) LuminarFx.Splinter(transform.position + Vector3.up * (0.6f + q * 0.4f), 0x3a4048); }
    // is he where the blow falls?
    public bool Under(Blow s, Vector3 him)
    {
        if (Mathf.Abs(him.y - transform.position.y) > 1.6f) return false; Vector3 o = transform.position; if (s.sh == Shape.Slam) o += transform.forward * s.at; Vector3 d = Flat(him - o); float r = d.magnitude; const float pad = 0.3f; if (s.sh == Shape.Slam || s.sh == Shape.Spin) return r < s.far + pad;
        if (s.sh == Shape.Line) { float al = Vector3.Dot(d, transform.forward); return al > -pad && al < s.far + pad && Mathf.Abs(Vector3.Dot(d, transform.right)) < s.w / 2f + pad; } return r < s.far + pad && (r < 1f || Vector3.Angle(d, transform.forward) * Mathf.Deg2Rad < s.arc + 0.1f);
    }
    void Fall(Blow s)
    {
        if (s.red) { LuminarHuntSound.Play("boom", 0.6f); Jolt(0.8f); } if (!Under(s, Him.transform.position)) return; Vector3 n = Flat(Him.transform.position - transform.position).normalized; bool rolling = Him.RollT >= 0f;
        var r = Him.ReceiveStrike(Mathf.Max(1, Mathf.RoundToInt(Dmg(s.dmg))), s.red); if (r == LuminarKnight.DefenseResult.Miss) { if (rolling) Crack(0.14f); return; } landed = true;
        if (r == LuminarKnight.DefenseResult.Parry) { Crack(s.pull ? 1f : 0.38f); return; }
        if (s.pull && r == LuminarKnight.DefenseResult.Hit) { Him.Shoved(-n, Mathf.Max(0f, Flat(Him.transform.position - transform.position).magnitude - 2.2f) * 9f); LuminarHuntSound.Play("clang", 0.6f); return; } Him.Shoved(n, s.red ? 6f : r == LuminarKnight.DefenseResult.Hit ? 3.6f : 2.4f);
    }
    // the shockwave, and the chains that sweep the ring from its middle
    void Hallway(float dt)
    {
        var him = Him; bool foe = him != null && him.Health.Alive; Vector3 p = foe ? him.transform.position : Vector3.zero; bool air = foe && p.y > home.y + 0.75f;
        for (int k = waves.Count - 1; k >= 0; k--) { var w = waves[k]; float was = w.r; w.r += 7f * dt; if (foe && !w.hit) { float l = Flat(p - w.at).magnitude; if (l < w.r + 0.2f && l > was - 0.3f && !air) { w.hit = true; him.ReceiveStrike(Mathf.Max(1, Mathf.RoundToInt(Dmg(10f)))); } } if (w.r > Hall * 2f) waves.RemoveAt(k); }
        var c = chains; if (c == null) return; float W = c.n > 1 ? 0.62f : 0.48f; if (c.wait > 0f) { if ((c.wait -= dt) <= 0f) { c.t = 0f; c.a = foe ? Yaw(Flat(p - home)) + 90f : 0f; c.dir = -c.dir; LuminarHuntSound.Play("clang", 0.4f); } return; }
        c.t += dt; c.up = Mathf.Clamp01(c.t / 1.6f) * Mathf.Clamp01((13f - c.t) / 0.8f); if (c.t > 1.6f) c.a += W * Mathf.Rad2Deg * c.dir * dt; if (c.t > 13f) { c.wait = 10f; c.up = 0f; return; } if (c.up < 0.95f || !foe || air) return;
        for (int k = 0; k < c.n; k++)
        {
            Vector3 f = Quaternion.Euler(0f, c.a + k * 180f, 0f) * Vector3.forward, q = Flat(p - home); float al = Vector3.Dot(q, f), pe = Vector3.Dot(q, new Vector3(f.z, 0f, -f.x)); if (al < 0.4f || Mathf.Abs(pe) > 0.36f) continue; if (him.RollT >= 0f || chainSaid) { return; }
            chainSaid = true; if (him.ReceiveStrike(Mathf.Max(1, Mathf.RoundToInt(Dmg(8f)))) != LuminarKnight.DefenseResult.Miss) { him.Shoved(new Vector3(f.z, 0f, -f.x) * c.dir, 4f); LuminarHuntSound.Play("clang", 0.5f); } him.Shelter(0.7f); return;
        }
        chainSaid = false;
    }

    // ---------- what is done to it ----------
    void Crack(float n)
    {
        if (Open || Shut) return; Post += n * (H.dmg <= 1f ? 1.4f : 1f); postT = 0f; if (Post < 1f) return; Post = 0f; run = null; Step = null; left = 0; To(St.Reel, 2.7f); if (chains != null && chains.wait <= 0f) { chains.wait = 8f; chains.up = 0f; }
        LuminarFx.Pop(gameObject, "ITS GUARD IS BROKEN!", LuminarFx.Gold, false); LuminarHuntSound.Play("broken", 1f); LuminarFx.Freeze(0.14f); Jolt(0.8f); for (int q = 0; q < 10; q++) LuminarFx.Splinter(transform.position + Vector3.up * 1.7f, q % 2 == 0 ? 0x8a929c : 0x3a4048);
    }
    public void Stagger() => Crack(0.25f);   // a companion's pounce, a skill
    // how much of a blow bites
    public int Bites(int dmg, float heft, bool shot) => Shut ? 0 : Mathf.Max(1, Mathf.RoundToInt(Open ? dmg : dmg * (shot ? 0.45f : 0.3f + 0.22f * heft)));
    // a blow lands. What it hasn't already been told of the number (say) it shows itself
    public void Struck(int dmg, Vector3 way, float heft, float power, bool reel, bool shot, bool say)
    {
        if (State == St.Dead) return; int n = Bites(dmg, heft, shot); if (n == 0) { if (say && Born <= 0f && State != St.Asleep) LuminarFx.Pop(gameObject, "it doesn't bite", LuminarFx.Muted, false); return; } bool open = Open, turn = false; int max = claw.Health.maxHP, floor = Phase < 2 ? Mathf.CeilToInt(max * (2 - Phase) / 3f) : 0;
        if (Phase < 2 && claw.Health.HP - n <= floor) { n = Mathf.Max(1, claw.Health.HP - floor); turn = true; } Hurt = 0.32f; if (say) LuminarFx.Pop(gameObject, n.ToString(), open ? LuminarFx.Gold : LuminarFx.Damage, false); if (!open) LuminarHuntSound.Play("clang", 0.35f); shove += way * (heft * power * 0.6f);
        if (!open) Crack((0.02f + 0.075f * heft * power + (reel ? 0.05f : 0f)) * (shot ? 1.4f : 1f)); claw.Bitten(n); if (claw.Health.Alive && turn) Turn();
    }
    void Turn() { Phase++; run = null; Step = null; Post = 0f; left = 0; rang = false; To(St.Roar, 1.9f); if (Him != null) { int got = Him.Health.Heal(25); if (got > 0) LuminarFx.Pop(Him.gameObject, $"+{got}", LuminarFx.Heal, false); } Tell(Say[Phase], 3f); }
    public void Die() { To(St.Dead); chains = null; waves.Clear(); if (body != null) body.Fall(); LuminarHuntSound.Play("roar", 0.7f); LuminarHuntSound.Play("golden", 0.7f); if (Him != null) LuminarFx.Pop(Him.gameObject, "The Iron Wraith falls", LuminarFx.Gold, false); }

    // ---------- its name and its two bars, at the head of the screen ----------
    static Texture2D white; static GUIStyle name9, small9; static void Fill(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, white); GUI.color = o; }
    void OnGUI()
    {
        if (State == St.Asleep || State == St.Dead || LuminarMenu.IsOpen || claw == null || !claw.Health.Alive) return; if (white == null) { white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(false); }
        if (name9 == null) { name9 = new GUIStyle(GUI.skin.label) { fontSize = 34, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold }; small9 = new GUIStyle(name9) { fontSize = 26, fontStyle = FontStyle.Italic }; }
        var keep = GUI.matrix; var col = GUI.color; float s = Screen.height / 1080f, W = Screen.width / s, w = 760f, x = (W - w) / 2f, y = 74f; GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));
        void Text(string t, float at, GUIStyle g, Color c) { GUI.color = new Color(0f, 0f, 0f, c.a * 0.8f); GUI.Label(new Rect(x - 298, at + 2, w + 600, 44), t, g); GUI.color = c; GUI.Label(new Rect(x - 300, at, w + 600, 44), t, g); GUI.color = Color.white; }
        Text("The Iron Wraith", y - 48f, name9, new Color(0.94f, 0.90f, 0.78f)); Fill(new Rect(x - 4, y - 4, w + 8, 34), new Color(0f, 0f, 0f, 0.7f)); Fill(new Rect(x, y, w * Mathf.Clamp01(claw.Health.HP / (float)claw.Health.maxHP), 18), new Color(0.74f, 0.16f, 0.13f)); for (int k = 1; k < 3; k++) Fill(new Rect(x + w * k / 3f - 1, y, 2, 18), new Color(0f, 0f, 0f, 0.7f));
        float p = State == St.Reel ? 1f - Mathf.Clamp01(T / Mathf.Max(0.1f, dur)) : Post; Fill(new Rect(x + w * (1f - p) / 2f, y + 21, w * p, 6), State == St.Reel ? new Color(1f, 0.95f, 0.7f) : new Color(1f, 0.78f, 0.25f));
        string note = State == St.Reel ? "Its guard is broken. Strike!" : State == St.Rest ? "It's spent. Strike!" : ""; float since = Time.time - said; if (since < sayFor && line != "The Iron Wraith") Text(line, y + 34f, small9, new Color(1f, 0.86f, 0.5f, Mathf.Clamp01((sayFor - since) * 2f))); else if (note != "") Text(note, y + 34f, small9, new Color(1f, 0.86f, 0.5f));
        GUI.matrix = keep; GUI.color = col;
    }
}
