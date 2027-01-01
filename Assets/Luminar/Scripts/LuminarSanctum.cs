using System.Collections.Generic;
using UnityEngine;

// What the room itself does in a guardian's fight, from the artist's floor plans (Jan 2027). It sits beside LuminarChapelEncounter and goes by its phase:
//  Ironhold (1): the three forge-grates. One glows, then flares: be off it. One at a time; then two; then they take turns without a rest.
//  Ashfield (6): his own blows answer back: a pyre comes up where he stood when he swung, and leaves a scar that burns him if he stands in it. Later, lines of fire split the floor.
//  Stormgate (7): the Thunder Lord calls lightning on the townsfolk by the walls. Stand by them with the shield up and it's turned, as good as a parry; leave them, and the storm feeds on it. Later the drains go live.
//  Shadowmere (8): one of the mirrors holds each reflection; in its last third, blades of shadow come up in lines.
//  Crystalpeak (5): the cold. It creeps into him on the ice, quicker while he swings; a hearth drives it out. Icicles fall where the white rings are. Later the Revenant blows one hearth out for a while.
public sealed class LuminarSanctum : MonoBehaviour
{
    [System.Serializable] public sealed class Grate { public GameObject hot, fire; public Vector3 mid; public Vector2 half; public bool roams; [System.NonSerialized] public float t = -1f; [System.NonSerialized] public bool bit; }
    [System.Serializable] public sealed class Hearth { public GameObject lit, cold; public Vector3 at; [System.NonSerialized] public float outFor; public bool Lit => outFor <= 0f; }
    [System.Serializable] public sealed class Icicle { public Transform mark, ice; [System.NonSerialized] public float t = -1f; [System.NonSerialized] public bool bit; }
    public LuminarChapelEncounter encounter; public List<Grate> grates = new List<Grate>(); public List<Hearth> hearths = new List<Hearth>(); public List<Icicle> icicles = new List<Icicle>(); public float warm = 4f;
    [System.Serializable] public sealed class Pyre { public Transform fire, scar; [System.NonSerialized] public float t = -1f; [System.NonSerialized] public bool bit, left; }
    [System.Serializable] public sealed class Folk { public Vector3 at; public GameObject warn; [System.NonSerialized] public float t = -1f; }
    public List<Pyre> pyres = new List<Pyre>(); public List<Folk> folk = new List<Folk>(); public List<GameObject> mirrors = new List<GameObject>(); float lastBlow = -1f, scarAt, strike = 8f; int pyre; bool toldPyre, toldFolk;
    const float GLOW = 1.5f, FLARE = 1.3f; float next = 3f, ice = 5f, gust = 9f, swung; int turn; bool was, told, toldIce; float cold;
    public float Cold => cold;   // 0 warm to 1 frozen

    void Update()
    {
        if (encounter == null || encounter.player == null) return; float dt = Time.deltaTime; bool on = encounter.InFight && encounter.player.GetComponent<LuminarHealth>().Alive;
        if (!on) { if (was) Still(); was = false; return; } if (!was) { was = true; next = 3f; ice = 5f; gust = 9f; cold = 0f; strike = 8f; }
        if (grates.Count > 0) Forge(dt); if (pyres.Count > 0) Pyres(dt); if (folk.Count > 0) Storm(dt); if (mirrors.Count > 0) for (int i = 0; i < mirrors.Count; i++) { bool lit = i % 3 == (encounter.Phase + i / 3) % 3 || encounter.Phase == 3; if (mirrors[i].activeSelf != lit) mirrors[i].SetActive(lit); } if (hearths.Count > 0) Frost(dt);
    }
    void Still()   // the fight's over, or he's fallen: all of it stops
    {
        foreach (var g in grates) { g.t = -1f; g.hot.SetActive(false); g.fire.SetActive(false); } foreach (var h in hearths) { h.outFor = 0f; Show(h); } foreach (var i in icicles) { i.t = -1f; i.mark.gameObject.SetActive(false); i.ice.gameObject.SetActive(false); } cold = 0f;
        foreach (var p in pyres) { p.t = -1f; p.left = false; p.fire.gameObject.SetActive(false); p.scar.gameObject.SetActive(false); } foreach (var f in folk) { f.t = -1f; f.warn.SetActive(false); } pending.Clear(); foreach (var m in mirrors) m.SetActive(false);
    }
    int Bite(float share) => Mathf.Max(4, Mathf.RoundToInt(encounter.player.GetComponent<LuminarHealth>().maxHP * share));
    Vector3 He => encounter.player.transform.position;

    // ---------- the forge ----------
    void Forge(float dt)
    {
        next -= dt; int phase = encounter.Phase; if (next <= 0f)
        {
            int style = encounter.style; bool forge = style == 1; if (!forge && (phase == 1 || style == 8 && phase == 2)) { next = 2f; }
            else
            {
                int n = forge ? phase == 1 ? 1 : 2 : style == 7 ? 1 : phase == 3 ? 2 : 1; for (int i = 0; i < n; i++) { var g = grates[(turn + i) % grates.Count]; if (g.t >= 0f) continue; g.t = 0f; g.bit = false; if (g.roams) { Vector3 from = encounter.guardianHealth != null ? encounter.guardianHealth.transform.position : He, d = He - from; float yaw = d.x * d.x + d.z * d.z > 0.2f ? Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg : 0f; g.mid = new Vector3(He.x, encounter.arenaMin.y, He.z); Quaternion q = Quaternion.Euler(0, yaw + (i == 0 ? 0f : 70f), 0); g.hot.transform.SetPositionAndRotation(g.mid, q); g.fire.transform.SetPositionAndRotation(g.mid, q); } }
                turn += forge && phase == 3 ? 2 : n; next = forge ? phase == 1 ? 6.5f : phase == 2 ? 6f : GLOW + FLARE + 0.5f : phase == 2 ? 8f : 6f; LuminarSounds.Play("bossTelegraph", 0.5f);
                if (!told) { told = true; LuminarJournal.Toast(forge ? "A grate glows before it flares. Step off it." : style == 6 ? "The floor splits in a line from the Demon through you. Step aside." : style == 7 ? "The copper drains are carrying the storm. Cross them, don't stand in them." : "A line of shadow on the floor: blades come up along it. Step aside."); }
            }
        }
        foreach (var g in grates)
        {
            if (g.t < 0f) continue; bool flared = g.t >= GLOW; g.t += dt; bool flares = g.t >= GLOW; if (flares && !flared) { LuminarHuntSound.Play("boom", 0.35f); g.fire.SetActive(true); } if (!g.hot.activeSelf) g.hot.SetActive(true);
            if (flares) { float k = Mathf.Clamp01((g.t - GLOW) / 0.16f) * Mathf.Clamp01((GLOW + FLARE - g.t) / 0.3f); g.fire.transform.localScale = new Vector3(1f, Mathf.Max(0.05f, k * (1f + 0.12f * Mathf.Sin(Time.time * 23f))), 1f); }
            Vector3 d = Quaternion.Inverse(g.hot.transform.rotation) * (He - g.mid); if (flares && !g.bit && Mathf.Abs(d.x) < g.half.x + 0.1f && Mathf.Abs(d.z) < g.half.y && d.y < 1.3f) { var got = encounter.player.ReceiveStrike(Bite(0.13f), true); if (got != LuminarKnight.DefenseResult.Miss) g.bit = true; }   // (a roll carries him through)
            if (g.t >= GLOW + FLARE) { g.t = -1f; g.hot.SetActive(false); g.fire.SetActive(false); }
        }
    }

    // ---------- the pyres ----------
    void Pyres(float dt)
    {
        float b = encounter.player.BlowTime; if (b >= 0f && (lastBlow < 0f || b < lastBlow)) { bool near = pyres.Exists(q => q.t >= 0f && q.t < 0.9f && Near(q.fire.position, 1.2f)); if (!near) { var p = pyres[pyre++ % pyres.Count]; p.t = 0f; p.bit = false; p.left = false; p.scar.gameObject.SetActive(false); p.fire.gameObject.SetActive(false); p.fire.position = p.scar.position = new Vector3(He.x, encounter.arenaMin.y, He.z); if (!toldPyre) { toldPyre = true; LuminarJournal.Toast("The floor answers your blows: fire comes up where you struck from. Strike, and move.", 5f); } } } lastBlow = b;
        foreach (var p in pyres)
        {
            if (p.t >= 0f)
            {
                p.t += dt; const float wait = 0.95f, burn = 1.1f; if (p.t >= 0.25f && !p.left) { p.left = true; p.scar.gameObject.SetActive(true); } float k = Mathf.Clamp01((p.t - wait) / 0.14f) * Mathf.Clamp01((wait + burn - p.t) / 0.35f); if (p.t >= wait) { if (!p.fire.gameObject.activeSelf) { p.fire.gameObject.SetActive(true); LuminarHuntSound.Play("boom", 0.22f); } p.fire.localScale = new Vector3(1f, Mathf.Max(0.04f, k), 1f); if (!p.bit && Near(p.fire.position, 1.15f)) { var got = encounter.player.ReceiveStrike(Bite(0.11f), true); if (got != LuminarKnight.DefenseResult.Miss) p.bit = true; } }
                if (p.t >= wait + burn) { p.t = -1f; p.fire.gameObject.SetActive(false); }
            }
            else if (p.left && Time.time > scarAt && encounter.player.Grounded && Near(p.scar.position, 0.85f)) { scarAt = Time.time + 1.6f; encounter.player.ReceiveStrike(Bite(0.035f), true); }
        }
    }
    bool Near(Vector3 p, float r) { Vector3 d = He - p; return new Vector2(d.x, d.z).magnitude < r && d.y < 1.6f; }

    // ---------- the storm over the townsfolk ----------
    void Storm(float dt)
    {
        int phase = encounter.Phase; strike -= dt; if (strike <= 0f) { strike = phase == 1 ? 13f : phase == 2 ? 11f : 10f; int n = phase == 3 ? 2 : 1; var far = new List<Folk>(folk); far.Sort((a, c) => (a.at - He).sqrMagnitude.CompareTo((c.at - He).sqrMagnitude)); var f = far[Random.Range(0, 4)]; for (int i = 0; i < n; i++) { if (i > 0) f = far.Find(q => q.t < 0f && q != f) ?? f; f.t = -i * 2.2f - 0.0001f; f.warn.SetActive(i == 0); pending.Add(f); } LuminarSounds.Play("bossTelegraph", 0.7f); LuminarJournal.Toast(toldFolk ? "Lightning gathers over the townsfolk. Get to them!" : "Lightning gathers over the townsfolk by the wall. Stand in the ring with your shield up, and turn it!", toldFolk ? 3f : 6f); toldFolk = true; }
        for (int i = pending.Count - 1; i >= 0; i--)
        {
            var f = pending[i]; f.t += dt; if (f.t < 0f) continue; if (!f.warn.activeSelf) f.warn.SetActive(true); const float fuse = 4.2f; f.warn.transform.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(f.t * (8f + f.t * 6f))); if (f.t < fuse) continue;
            pending.RemoveAt(i); f.t = -1f; f.warn.SetActive(false); LuminarHuntSound.Play("boom", 0.8f); LuminarFx.Splinter(f.at + Vector3.up * 1.5f, 0xcfe4ff); LuminarFx.Splinter(f.at + Vector3.up * 2.2f, 0xffffff); bool there = new Vector2(He.x - f.at.x, He.z - f.at.z).magnitude < 2.5f;
            if (there && encounter.player.Guarding) { LuminarFx.Pop(encounter.player.gameObject, "Sheltered!", LuminarFx.Gold, false); encounter.StormTurned(); } else { if (there) encounter.player.ReceiveStrike(Bite(0.16f), true); encounter.StormFed(); }
        }
    }
    readonly List<Folk> pending = new List<Folk>();

    // ---------- the cold ----------
    void Show(Hearth h) { h.lit.SetActive(h.Lit); h.cold.SetActive(!h.Lit); }
    void Frost(float dt)
    {
        int phase = encounter.Phase; bool by = false; foreach (var h in hearths) { if (h.outFor > 0f) { h.outFor -= dt; if (h.outFor <= 0f) { Show(h); LuminarJournal.Toast("The hearth takes light again."); } } Vector3 d = He - h.at; d.y = 0; if (h.Lit && d.magnitude < warm) by = true; }
        if (encounter.player.BlowTime >= 0f) swung = 1.2f; swung -= dt; cold = Mathf.Clamp01(cold + dt * (by ? -0.45f : swung > 0f ? 0.05f : 0.026f));
        if (cold > 0.62f && !told) { told = true; LuminarJournal.Toast("The cold is getting into your bones. Stand by a hearth and let it out.", 5f); } if (cold < 0.2f) told = false;
        if (cold >= 1f) { cold = 0.72f; encounter.player.ReceiveStrike(Bite(0.10f), true); LuminarFx.Pop(encounter.player.gameObject, "Frozen through", new Color(0.72f, 0.9f, 1f), false); }
        gust -= dt; if (phase >= 2 && gust <= 0f) { gust = phase == 2 ? 24f : 15f; var h = hearths[turn++ % hearths.Count]; if (hearths.TrueForAll(q => q.Lit)) { h.outFor = phase == 2 ? 11f : 9f; Show(h); LuminarSounds.Play("wingbeat", 1f); LuminarJournal.Toast("A gust from the Revenant blows a hearth out. The other still burns."); } }
        ice -= dt; if (ice <= 0f && icicles.Count > 0)
        {
            ice = phase == 1 ? 6.5f : phase == 2 ? 4.6f : 3.2f; int n = phase == 3 ? 3 : phase; Vector3 lo = encounter.arenaMin, hi = encounter.arenaMax; for (int k = 0; k < n; k++) { var i = icicles.Find(q => q.t < 0f); if (i == null) break; Vector2 r = k == 0 ? Vector2.zero : Random.insideUnitCircle * 5.5f; Vector3 p = new Vector3(Mathf.Clamp(He.x + r.x, lo.x + 1f, hi.x - 1f), 0.03f, Mathf.Clamp(He.z + r.y, lo.z + 1f, hi.z - 1f)); i.t = 0f; i.bit = false; i.mark.position = p; i.mark.gameObject.SetActive(true); i.ice.gameObject.SetActive(true); i.ice.position = p + Vector3.up * 12f; }
            if (!toldIce) { toldIce = true; LuminarJournal.Toast("White rings on the ice: something is coming down. Step out of them."); }
        }
        foreach (var i in icicles)
        {
            if (i.t < 0f) continue; i.t += dt; const float hang = 1.15f, drop = 0.28f; Vector3 p = i.mark.position; float k = (i.t - hang) / drop; i.ice.position = p + Vector3.up * (k <= 0f ? 12f + Mathf.Sin(i.t * 60f) * 0.03f : Mathf.Lerp(12f, 0f, k * k)); i.mark.localScale = new Vector3(2.4f, 0.01f, 2.4f) * 1f; if (k < 1f) continue;
            if (!i.bit) { i.bit = true; LuminarSounds.Play("knock", 1f); LuminarFx.Splinter(p + Vector3.up * 0.3f, 0xbfe6ff); LuminarFx.Splinter(p + Vector3.up * 0.6f, 0xeaf6ff); Vector3 d = He - p; if (new Vector2(d.x, d.z).magnitude < 1.25f) encounter.player.ReceiveStrike(Bite(0.12f), true); } if (i.t > hang + drop + 0.12f) { i.t = -1f; i.mark.gameObject.SetActive(false); i.ice.gameObject.SetActive(false); }
        }
    }
}
