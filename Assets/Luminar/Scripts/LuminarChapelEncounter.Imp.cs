using System.Collections.Generic;
using UnityEngine;

// The Shadow Imp as the 3D browser game has it (bossfight.js, bossmove.js, guardians.js: form 0), which the plain three-blow fight stood in for.
//  On the ground: flurries of claws, a tail that sweeps, a pounce from far off, and the swoop down a red line. A parry ends the flurry and leaves it reeling.
//  It takes to the air: up to a wall, where it clings and scuttles and spits shadow; on to another wall; in its last third round the vault, raining it; then a red line fills and it dives.
//  Up there no blade reaches it. An arrow, a bolt parried back at it, or a lit candle raised beside it brings it down, open.
//  Past half its health it goes for the candles: three blows drive it off one. Those it snuffs stay dark till it's beaten.
// Only in a sanctum built with its lamps (menu 3 or 6a); an older one keeps the old fight. Distances are the browser's tiles (T_ metres), times its ticks (60 to the second).
public sealed partial class LuminarChapelEncounter
{
    public LuminarPageLamp[] lamps;
    bool Imp => style == 0 && lamps != null && lamps.Length > 0 && (arenaMax - arenaMin).sqrMagnitude > 1f;
    const float ImpStrong = 3f; bool ImpGuarded => Imp && !Snuffing && (beat == Beat.Approach || beat == Beat.Tell || beat == Beat.Recover && combo != null);
    enum Air { No, Launch, Fly, Cling, Circle, Aim, Dive, Fall }
    struct Step { public int blow; public float wind, dmg, lunge; public Step(int b, float w, float d = 1f, float l = 0.5f) { blow = b; wind = w; dmg = d; lunge = l; } }
    static readonly Step[][] Combos = {
        new[] { new Step(0, 26, 1f, 0.6f), new Step(0, 18), new Step(0, 18, 1.2f, 0.6f) }, new[] { new Step(1, 32, 1.2f, 0.2f) }, new[] { new Step(2, 34, 1.4f, 2.6f) },
        new[] { new Step(0, 24, 1f, 0.6f), new Step(0, 16), new Step(0, 16), new Step(1, 24, 1.2f, 0.2f) }, new[] { new Step(2, 30, 1.4f, 2.8f), new Step(0, 20, 1f, 0.6f) },
        new[] { new Step(0, 22, 1f, 0.7f), new Step(0, 15), new Step(0, 15), new Step(0, 15), new Step(2, 26, 1.5f, 1.2f) }, new[] { new Step(1, 28, 1.2f, 0.2f) } };
    Air air; float airT, airFor, alt, alt0, altTo, apex, coolTill, hold, turnRound, ringA, ringRad, vFall, beatAt, windFor = 0.4f; Vector3 fly0, flyTo, wallOut, lineTo, lungeTo; bool circled, spat, low, bitten, offBalance, lineHit, tipAir, tipDown, tipLamp; int perches, sorties, fights, swoops, crawl = 1; Step[] combo; int at;
    LuminarPageLamp errand; bool snuffing; float errandAt, errandT; int errandHits; Color darkness; bool darkKept;

    public float Height => alt; bool ImpUp => air != Air.No && !(air == Air.Dive && low) && !(air == Air.Aim && low);
    Vector3 Mid => (arenaMin + arenaMax) / 2f; static float Ez(float k) => k < 0.5f ? 2f * k * k : 1f - Mathf.Pow(-2f * k + 2f, 2f) / 2f; int Ph => Phase - 1; const float Tick = 1f / 60f;
    int Dmg(float mul) => Mathf.Max(1, Mathf.RoundToInt((6f + guardianLevel * 0.9f) * mul * (enraged ? 1.4f : 1f) * tune - player.defense * 0.5f));
    Vector3 Inside(Vector3 p, float edge = 0.9f) => new Vector3(Mathf.Clamp(p.x, arenaMin.x + edge, arenaMax.x - edge), arenaMin.y, Mathf.Clamp(p.z, arenaMin.z + edge, arenaMax.z - edge));
    void Say(string pop, Color c) => LuminarFx.Pop(Guardian.gameObject, pop, c, false);

    void ImpUpdate(float dt)
    {
        Relight(dt); timer -= dt; since += dt; Bolts(dt); Vector3 delta = Flat(player.transform.position - Guardian.position); float gap = delta.magnitude, hp = (float)guardianHealth.HP / guardianHealth.maxHP; if (hp < 0.35f) enraged = true;
        if (!darkKept) { darkKept = true; darkness = RenderSettings.ambientLight; coolTill = Time.time + 4f; errandAt = Time.time; }
        if (air != Air.No) { InAir(dt); return; }
        if (Phase < 3 && hp < (Phase == 1 ? 0.66f : 0.33f) && (beat == Beat.Approach || beat == Beat.Recover)) { Phase++; combo = null; Leave(); Enter(Beat.Roar, 84f * Tick); Status = Phase == 2 ? "Phase 2: The shadows multiply!" : "Phase 3: It is frenzied. The dark is everywhere!"; LuminarSounds.Play("bossRoar", 0.8f); }
        Vector3 step = Vector3.zero;
        switch (beat)
        {
            case Beat.Approach:
                if (Errand(dt, ref step)) break; if (gap > 0.001f) Guardian.rotation = Quaternion.Slerp(Guardian.rotation, Quaternion.LookRotation(delta), 1f - Mathf.Exp(-9f * dt)); if (gap > 1.9f * T_) step = delta.normalized * Mathf.Min(0.062f * 60f * T_ * dt, gap - 1.9f * T_);
                if (timer > 0f) break; if (Time.time > coolTill && (sorties == 0 && fights >= 1 || Random.value < (Ph == 0 ? 0.34f : Ph == 1 ? 0.5f : 0.62f))) { ToAir(); break; }
                bool far = gap > 2.7f * T_; float r = Random.value; if (far && r < 0.5f) { swoops = Ph == 2 ? 2 : 1; Swoop(); break; } if (far && r > 0.9f) { timer = 0.4f; break; }
                combo = far ? Combos[Ph == 0 ? 2 : Ph == 1 ? 4 : 5] : Ph == 0 ? Combos[r < 0.6f ? 0 : 1] : Ph == 1 ? Combos[r < 0.65f ? 3 : 4] : Combos[r < 0.62f ? 5 : 6]; if (!far && gap > 2.1f * T_) { timer = 0.05f; combo = null; break; } fights++; at = 0; Wind(); break;
            case Beat.Tell:
            {
                var s = combo[at]; float k = Mathf.Clamp01(1f - timer / windFor); if (k < 0.72f && gap > 0.05f) { Guardian.rotation = Quaternion.Slerp(Guardian.rotation, Quaternion.LookRotation(delta), 1f - Mathf.Exp(-(at == 0 ? 10f : 18f) * dt)); lungeTo = Guardian.position + Guardian.forward * Mathf.Min(s.lunge * T_, Mathf.Max(0f, gap - 0.8f)); }
                else if (s.lunge > 0f) { Vector3 to = Flat(lungeTo - Guardian.position); float left = Mathf.Max(dt, timer); step = to * Mathf.Min(1f, dt / left); }
                if (timer > 0f) break; delta = Flat(player.transform.position - Guardian.position); gap = delta.magnitude; bool hit = gap <= Reach[s.blow] && (s.blow != 0 || gap < 0.6f || Vector3.Angle(Guardian.forward, delta) <= 0.95f * Mathf.Rad2Deg) && Mathf.Abs(player.transform.position.y - Guardian.position.y) < 1.1f * T_ && !(s.blow == 1 && !player.Grounded);
                if (s.blow == 2) LuminarSounds.Play("bossStrike"); if (hit && player.ReceiveStrike(Dmg(s.dmg), s.blow > 0) == LuminarKnight.DefenseResult.Parry) { combo = null; Enter(Beat.Stagger, 80f * Tick); Status = "Parried. Strike while it reels."; break; }
                at++; if (at < combo.Length && gap < 4.5f * T_) { since = 0f; beat = Beat.Recover; timer = 0.13f; break; } bool heavy = s.blow > 0; combo = null; Enter(Beat.Recover, (heavy && !hit ? 62f : 44f) * Tick); Status = heavy && !hit ? "It overreached. Your opening." : "Recovery. Your opening."; break;
            }
            default:
                if (timer > 0f) break; if (combo != null) { Wind(); break; } Enter(Beat.Approach, (Ph == 0 ? 34f : Ph == 1 ? 22f : 16f) * Tick); Status = "Watch it wind up."; break;
        }
        if (air != Air.No) return; if (!motor.enabled) motor.enabled = true; if (motor.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f; verticalSpeed -= 17f * T_ * dt; step.y = verticalSpeed * dt; motor.Move(step);
    }
    void Wind() { var s = combo[at]; blow = s.blow; windFor = s.wind * Tick; Enter(Beat.Tell, windFor); Status = s.blow == 0 ? combo.Length > 2 ? "Claw flurry: guard, or turn one aside as it lands" : "Claw" : s.blow == 1 ? "Tail sweep (roll, or jump it)" : "Pounce (roll away)"; }

    // ---------- into the air ----------
    void Go(Air a, float secs) { air = a; airT = 0f; airFor = Mathf.Max(0.05f, secs); }
    void ToAir()
    {
        Leave(); combo = null; sorties++; perches = Ph == 2 ? 3 : Ph == 1 ? 2 : Random.value < 0.4f ? 2 : 1; circled = false; low = false; motor.enabled = false; Go(Air.Launch, 16f * Tick); LuminarSounds.Play("bossTelegraph"); Status = "It takes to the walls!";
        if (!tipAir) { tipAir = true; LuminarJournal.Toast("Your blade can't reach it up there. Raise a candle beside it, turn one of its bolts back with your shield, or shoot it down.", 6f); }
    }
    void Fly(Vector3 to, float height) { fly0 = Guardian.position; alt0 = alt; flyTo = to; altTo = height; float L = Flat(to - fly0).magnitude / T_; apex = Mathf.Min(Mathf.Max(height, alt0) + 0.9f + L * 0.10f, 6.6f); Go(Air.Fly, (36f + L * 4f) * Tick); beatAt = 0f; }
    void ToWall()
    {
        Vector3 me = Flat(Guardian.position), you = Flat(player.transform.position), pick = Vector3.zero, outward = Vector3.forward; float best = -1f;
        for (int i = 0; i < 24; i++)
        {
            int side = i % 3;   // (never the altar's end: its steps are there, not a wall)
             float u = Random.Range(0.12f, 0.88f); Vector3 n = side == 0 ? Vector3.right : side == 1 ? Vector3.left : side == 2 ? Vector3.forward : Vector3.back, w = new Vector3(side == 0 ? arenaMin.x + 0.75f : side == 1 ? arenaMax.x - 0.75f : Mathf.Lerp(arenaMin.x, arenaMax.x, u), 0f, side == 2 ? arenaMin.z + 0.75f : side == 3 ? arenaMax.z - 0.75f : Mathf.Lerp(arenaMin.z, arenaMax.z, u));
            float dMe = (w - me).magnitude, dYou = (w - you).magnitude; if (dMe < 5f || dYou < 4.5f) continue; float sc = 0.1f + Random.value * 3f + Mathf.Min(dYou / T_, 9f) * 0.3f; foreach (var l in lamps) if (l.Lit && Flat(l.transform.position - w).magnitude < 6.5f) sc += 1.2f; if (sc > best) { best = sc; pick = w; outward = n; }
        }
        if (best < 0f) { bool west = me.x > Mid.x; pick = new Vector3(west ? arenaMin.x + 0.75f : arenaMax.x - 0.75f, 0f, Mid.z); outward = west ? Vector3.right : Vector3.left; } wallOut = outward; Fly(pick, 4.0f);
    }
    void Put(Vector3 flat) => Guardian.position = new Vector3(flat.x, arenaMin.y + 0.02f + alt, flat.z);
    void Face(Vector3 d, float quick, float dt) { d.y = 0f; if (d.sqrMagnitude > 0.001f) Guardian.rotation = Quaternion.Slerp(Guardian.rotation, Quaternion.LookRotation(d), 1f - Mathf.Exp(-quick * dt)); }

    void InAir(float dt)
    {
        airT += dt; float k = Mathf.Clamp01(airT / airFor); Vector3 you = Flat(player.transform.position), me = Flat(Guardian.position); beatAt -= dt; if ((air == Air.Fly || air == Air.Circle) && beatAt <= 0f) { beatAt = 0.3f; LuminarSounds.Play("wingbeat", 4f); }
        switch (air)
        {
            case Air.Launch: alt = 0.5f * k; Put(me); if (k >= 1f) { if (Ph == 2 && !circled && Random.value < 0.6f) { circled = true; ringRad = Mathf.Min(arenaMax.x - arenaMin.x, arenaMax.z - arenaMin.z) * 0.3f; ringA = Mathf.Atan2(me.x - Mid.x, me.z - Mid.z); fly0 = me; alt0 = alt; Go(Air.Circle, 200f * Tick); hold = 0.5f; Status = "It circles the vault, raining shadow!"; } else ToWall(); } break;
            case Air.Fly: { float e = Ez(k); alt = Mathf.Lerp(alt0, altTo, e) + Mathf.Sin(k * Mathf.PI) * Mathf.Max(0f, apex - Mathf.Max(alt0, altTo)); Put(Vector3.Lerp(Flat(fly0), flyTo, e)); Face(flyTo - Flat(fly0), 10f, dt); if (k >= 1f) { crawl = Random.value < 0.5f ? 1 : -1; spat = false; Go(Air.Cling, ((Ph == 2 ? 70f : Ph == 1 ? 90f : 110f) + Random.value * 40f) * Tick + 0.5f); Status = "It clings to the wall. It's about to spit: roll its bolts, or parry one back!"; } break; }
            case Air.Cling:
            {
                alt = 4.0f + Mathf.Sin(airT * 4.8f) * 0.08f; if (airT % 1f < 0.57f) { Vector3 along = Vector3.Cross(Vector3.up, wallOut) * crawl, to = me + along * (0.03f * 60f * T_ * dt), ok = Inside(to, 0.75f); ok.y = 0f; if ((ok - to).sqrMagnitude > 1e-6f) crawl = -crawl; me = ok; } Put(me); Face(you - me, 8f, dt);
                if (!spat && k >= 0.35f) { spat = true; int n = 3 + Ph; for (int i = 0; i < n; i++) Spit(0.13f + i * 14f * Tick, 0f); LuminarSounds.Play("bossTelegraph"); }
                if (k >= 1f) { if (--perches > 0) ToWall(); else Line(false, 40f * (Ph == 2 ? 0.85f : 1f) * Tick); } break;
            }
            case Air.Circle: { float a = ringA + k * Mathf.PI * 2.6f, near = Mathf.Clamp01(airT / 0.6f); Vector3 to = Flat(Mid) + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * ringRad; alt = Mathf.Lerp(alt0, 6.0f + Mathf.Sin(k * Mathf.PI * 4f) * 0.35f, near); Put(Vector3.Lerp(Flat(fly0), to, near)); Face(new Vector3(Mathf.Cos(a), 0f, -Mathf.Sin(a)), 8f, dt); hold -= dt; if (hold <= 0f && k < 0.9f) { hold = 22f * Tick; Spit(0.02f, 2.2f); } if (k >= 1f) ToWall(); break; }
            case Air.Aim: { if (k < 0.75f) lineTo = low ? Flat(Inside(me + (you - me).normalized * ((you - me).magnitude + 2f * T_))) : Flat(Inside(you, 0.6f)); Face(lineTo - me, 14f, dt); alt = low ? 0.35f * k : 4.0f + 0.3f * k; Put(me); Strip(me, lineTo, k); if (k >= 1f) { fly0 = me; alt0 = alt; bitten = offBalance = false; Go(Air.Dive, low ? Mathf.Max(0.22f, (lineTo - me).magnitude / 17f) : 20f * Tick); LuminarSounds.Play("bossStrike"); } break; }
            case Air.Dive:
            {
                alt = low ? 0.35f : alt0 * (1f - k * k); Vector3 now = Vector3.Lerp(Flat(fly0), lineTo, k); Put(now); Strip(Flat(fly0), lineTo, 1f);
                if (!bitten && (low || k > 0.55f) && (you - now).magnitude < (low ? 1.35f : 1.6f)) { bitten = true; var took = player.ReceiveStrike(Dmg(1.5f), false); if (took == LuminarKnight.DefenseResult.Parry || took == LuminarKnight.DefenseResult.Miss) offBalance = true; }
                if (k >= 1f) { NoStrip(); if (low) { if (--swoops > 0) { Vector3 from = Inside(now); alt = 0f; Put(Flat(from)); Swoop(); } else Land(offBalance ? 1.7f : 1.05f, offBalance ? "Off balance: strike!" : null); } else Land(offBalance ? 2.5f : 1.95f, offBalance ? "Off balance: strike!" : "It's down: strike!"); } break;
            }
            case Air.Fall: vFall += 45f * dt; alt = Mathf.Max(0f, alt - vFall * dt); Put(me); if (alt <= 0f) { LuminarSounds.Play("knock"); LuminarHuntSound.Play("boom", 0.5f); Land(2.85f, "Brought down: strike!"); } break;
        }
    }
    void Swoop() { low = true; if (air == Air.No) { motor.enabled = false; combo = null; alt = 0f; } Line(true, 40f * Tick); Status = "The swoop! Roll out of the red line."; }
    void Line(bool ground, float secs) { low = ground; lineTo = Flat(player.transform.position); Go(Air.Aim, secs); LuminarSounds.Play("bossTelegraph"); if (!ground) Status = "It's going to dive! Roll as it comes."; }
    // back on the floor: it reels, open, then takes up the fight on foot
    void Land(float open, string say)
    {
        NoStrip(); air = Air.No; low = false; alt = 0f; verticalSpeed = -2f; coolTill = Time.time + 6.5f; errandAt = Mathf.Max(errandAt, Time.time - 8f); Vector3 p = Inside(Guardian.position, 1f); foreach (var l in lamps) { Vector3 d = Flat(p - l.transform.position); if (d.magnitude < 0.9f) p += (d.sqrMagnitude > 0.01f ? d.normalized : Vector3.back) * (0.95f - d.magnitude); }
        Guardian.position = p + Vector3.up * 0.04f; motor.enabled = true; Enter(Beat.Stagger, open); Status = "It's open. Strike!"; if (say != null) Say(say, LuminarFx.Gold);
    }
    bool Down(string how)
    {
        if (!ImpUp || air == Air.Fall || air == Air.Dive || air == Air.Launch) return false; NoStrip(); vFall = 0f; Go(Air.Fall, 9f); Say(how, LuminarFx.Gold); LuminarSounds.Play("bossRoar", 0.7f); Status = "Down it comes!"; if (!tipDown) { tipDown = true; LuminarJournal.Toast("Down it comes. It can't guard on the floor: strike!"); } return true;
    }

    // ---------- its bolts of shadow: roll them, or parry one back up at it ----------
    sealed class Shot9 { public GameObject go; public SpriteRenderer halo; public Vector3 from, to; public float wait, t, time, stray; public bool out9, back, judged; }
    readonly List<Shot9> shots = new List<Shot9>(); static Mesh shotBall;
    void Spit(float wait, float stray)
    {
        if (shotBall == null) shotBall = new LuminarHuntArt.Shape().Ball(0xffffff, Vector3.zero, Vector3.one, default, 0f, 10, 7).Mesh("Shadow bolt"); var g = LuminarHuntArt.Put("Shadow bolt", null, shotBall, LuminarFx.Glow(new Color(0.20f, 0.07f, 0.34f))); g.transform.localScale = Vector3.one * 0.2f;
        var h = new GameObject("Halo"); h.transform.SetParent(g.transform, false); h.transform.localScale = Vector3.one * 7f; var r = h.AddComponent<SpriteRenderer>(); r.sprite = LuminarHuntArt.Puff; r.color = new Color(0.66f, 0.42f, 1f, 0.75f); g.SetActive(false); shots.Add(new Shot9 { go = g, halo = r, wait = wait, stray = stray });
    }
    void Bolts(float dt)
    {
        var cam = Camera.main; for (int i = shots.Count - 1; i >= 0; i--)
        {
            var b = shots[i]; if (b.wait > 0f) { b.wait -= dt; continue; }
            if (!b.out9) { if (!ImpUp || air == Air.Fall) { Gone(i); continue; } b.out9 = true; b.from = Guardian.position + Vector3.up * 1.7f + Guardian.forward * 0.5f; Vector2 q = Random.insideUnitCircle * b.stray; b.to = player.transform.position + new Vector3(q.x, 1.1f, q.y); b.time = Mathf.Max(0.42f, (b.to - b.from).magnitude / 12f); b.go.SetActive(true); LuminarSounds.Play("swing", 1.4f, 0f, 0.6f); }
            b.t += dt; float k = b.t / b.time; Vector3 aim = b.back ? Guardian.position + Vector3.up * 1.4f : b.to, p = Vector3.Lerp(b.from, aim, k); b.go.transform.position = p; if (cam != null) b.halo.transform.rotation = cam.transform.rotation; b.halo.transform.localScale = Vector3.one * (7f + Mathf.Sin(b.t * 36f));
            if (b.back) { if (k >= 1f) { Gone(i); if (ImpUp) Down("Its own shadow strikes it!"); else if (CanTarget) ReceiveSword(12); } continue; }
            if (!b.judged && k >= 0.84f && Flat(player.transform.position - p).magnitude < 1.25f && Mathf.Abs(player.transform.position.y + 1f - p.y) < 1.6f) { b.judged = true; var took = player.ReceiveStrike(Dmg(0.75f)); if (took == LuminarKnight.DefenseResult.Parry) { b.back = true; b.from = p; b.t = 0f; b.time = Mathf.Max(0.25f, (Guardian.position - p).magnitude / 18f); continue; } if (took != LuminarKnight.DefenseResult.Miss) { Gone(i); continue; } }
            if (k >= 1f) { LuminarFx.Splinter(p, 0x3a1a5a); Gone(i); }
        }
    }
    void Gone(int i) { if (shots[i].go != null) Destroy(shots[i].go); shots.RemoveAt(i); }

    // ---------- the red line on the floor ----------
    Transform strip; readonly Renderer[] bars = new Renderer[2]; MaterialPropertyBlock barTint;
    void Strip(Vector3 a, Vector3 b, float k)
    {
        if (strip == null) { strip = new GameObject("The line it comes down").transform; var m = new Material(Shader.Find("Sprites/Default")); for (int i = 0; i < 2; i++) { var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>()); q.transform.SetParent(strip, false); q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); bars[i] = q.GetComponent<Renderer>(); bars[i].sharedMaterial = m; bars[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; bars[i].sortingOrder = i; } barTint = new MaterialPropertyBlock(); }
        Vector3 d = b - a; float L = d.magnitude + 0.9f, w = 1.5f * T_; if (d.sqrMagnitude < 0.01f) return; strip.gameObject.SetActive(true); strip.SetPositionAndRotation(new Vector3(a.x, arenaMin.y + 0.05f, a.z), Quaternion.LookRotation(d));
        for (int i = 0; i < 2; i++) { float l = i == 0 ? L : L * Mathf.Max(0.02f, k); bars[i].transform.localPosition = new Vector3(0f, i * 0.008f, l / 2f); bars[i].transform.localScale = new Vector3(w, l, 1f); barTint.Clear(); barTint.SetColor("_Color", new Color(1f, 0.16f, 0.11f, i == 0 ? 0.22f : 0.22f + 0.28f * k)); bars[i].SetPropertyBlock(barTint); }
    }
    void NoStrip() { if (strip != null) strip.gameObject.SetActive(false); }

    // ---------- the candles ----------
    // past half its health, every so often, it goes to snuff one
    bool Errand(float dt, ref Vector3 step)
    {
        if (guardianHealth.HP * 2 > guardianHealth.maxHP) { errandAt = Time.time - 8f; return false; }
        if (errand == null)
        {
            if (Time.time - errandAt < 12f) return false; int lit = 0; float best = -1f; LuminarPageLamp pick = null; foreach (var l in lamps) if (l.Lit) { lit++; float d = Flat(l.transform.position - player.transform.position).magnitude; if (d > best) { best = d; pick = l; } } errandAt = Time.time; if (lit <= 2) return false;
            errand = pick; errand.threat = true; snuffing = false; errandHits = 0; errandT = 0f; Status = "It moves for a candle!"; LuminarJournal.Toast("It moves for a candle. Reach it and drive it off: three blows."); LuminarSounds.Play("bossTelegraph");
        }
        Vector3 to = Flat(errand.transform.position - Guardian.position); errandT += dt; if (to.sqrMagnitude > 0.01f) Guardian.rotation = Quaternion.Slerp(Guardian.rotation, Quaternion.LookRotation(to), 1f - Mathf.Exp(-9f * dt));
        if (!snuffing) { if (to.magnitude > 1.25f) step = to.normalized * Mathf.Min(0.075f * 60f * T_ * dt, to.magnitude - 1.2f); if (to.magnitude < 1.5f) { snuffing = true; errandT = 0f; } else if (errandT > 6f) Leave(); return true; }
        Status = "It's snuffing the candle! Strike it!"; if (errandHits >= 3) { Say("It breaks off", LuminarFx.Gold); Leave(); Enter(Beat.Stagger, 1.0f); Status = "Driven off. The page still burns."; return true; }
        if (errandT >= 2.6f) { errand.Lit = false; if (Phase >= 2) { LuminarPageLamp also = null; float by = 9e9f; foreach (var l in lamps) if (l.Lit) { float d9 = Flat(l.transform.position - errand.transform.position).magnitude; if (d9 < by) { by = d9; also = l; } } int burn = 0; foreach (var l in lamps) if (l.Lit) burn++; if (also != null && burn > 2) also.Lit = false; } errand = null; Leave(); int left = 0; foreach (var l in lamps) if (l.Lit) left++; RenderSettings.ambientLight = darkness * Mathf.Lerp(0.6f, 1f, left / (float)lamps.Length); LuminarSounds.Play("bossStrike", 0.6f); LuminarJournal.Toast(left <= 2 ? "The last candles gutter." : "A page goes dark."); timer = 0.5f; } return true;
    }
    // a dark lectern takes light again if he stands at it a moment (the artist's plan, Jan 2027)
    LuminarPageLamp kindling; float kindled; bool tipKindle;
    void Relight(float dt)
    {
        LuminarPageLamp at = null; foreach (var l in lamps) if (!l.Lit && Flat(l.transform.position - player.transform.position).magnitude < 1.9f) at = l; if (at != kindling) { kindling = at; kindled = 0f; } if (at == null) { if (!tipKindle) foreach (var l in lamps) if (!l.Lit) { tipKindle = true; LuminarJournal.Toast("Stand at a dark lectern and its candle will take light again.", 5f); break; } return; }
        kindled += dt; if (kindled < 2f) return; at.Lit = true; at.Flare(); kindling = null; int burn = 0; foreach (var l in lamps) if (l.Lit) burn++; RenderSettings.ambientLight = darkness * Mathf.Lerp(0.6f, 1f, burn / (float)lamps.Length); LuminarSounds.Play("blip", 0.7f);
    }
    void Leave() { if (errand != null) errand.threat = false; errand = null; snuffing = false; errandAt = Time.time; }
    public bool Snuffing => errand != null && snuffing;
    // a lit candle by his hand with the Imp on the wall near it: E raises it
    public string RaisePrompt => Raisable() != null ? "Raise the candle" : null;
    LuminarPageLamp Raisable()
    {
        if (!Imp || !InFight || !ImpUp || air == Air.Fall || air == Air.Dive || air == Air.Launch || air == Air.Fly || air == Air.Cling && !(spat && airT > airFor * 0.35f + 0.9f) || air == Air.Circle && airT < airFor * 0.4f) return null; LuminarPageLamp pick = null; float best = 2.3f; foreach (var l in lamps) if (l.Lit) { float d = Flat(l.transform.position - player.transform.position).magnitude; if (d < best && Flat(l.transform.position - Guardian.position).magnitude < 5.4f * T_) { best = d; pick = l; } } return pick;
    }
    public void Raise() { var l = Raisable(); if (l == null) return; l.Flare(); Down("The light burns it!"); }

    // an arrow that finds it: up there it falls; on the floor it bites as a blade does
    public bool Arrow(Vector3 a, Vector3 b, int damage)
    {
        if (!CanTarget || Guardian == null) return false; Vector3 mid = Guardian.position + Vector3.up * 1.5f, d = b - a; float L = d.magnitude; if (L < 1e-5f) return false; d /= L; Vector3 near = a + d * Mathf.Clamp(Vector3.Dot(mid - a, d), 0f, L) - mid; near.y *= 0.62f; if (near.magnitude > 0.95f) return false;
        if (Imp && ImpUp) { guardianHealth.Hurt(damage); LuminarFx.Pop(Guardian.gameObject, damage.ToString(), LuminarFx.Damage, true); if (!guardianHealth.Alive) { Defeated(); return true; } Down("Shot down!"); return true; }
        int got = ReceiveSword(damage); LuminarFx.Pop(Guardian.gameObject, got > 0 ? got.ToString() : MissWord, got > 0 ? LuminarFx.Damage : LuminarFx.Muted, got > 0); return true;
    }
    void ImpStruck() { if (errand != null && snuffing) errandHits++; }
    // it's beaten, or he is: nothing left in the air; and beaten, every page takes light again
    void ImpOver(bool beaten)
    {
        for (int i = shots.Count - 1; i >= 0; i--) Gone(i); NoStrip(); air = Air.No; alt = 0f; Leave(); if (!beaten || lamps == null || lamps.Length == 0) return; if (chainedGeneral == null || chainedGeneral.GetComponent<LuminarGeneralFall>() == null) ImpBright();
    }
    // the light has come: every page burns again, and the hall with them
    void ImpBright()
    {
        if (style != 0 || lamps == null || lamps.Length == 0) return; foreach (var l in lamps) if (l != null) { l.Lit = true; l.Flare(); } if (darkKept) RenderSettings.ambientLight = darkness * 2.1f; LuminarJournal.Toast("Every page takes light again. The hall is bright.");
    }
}
