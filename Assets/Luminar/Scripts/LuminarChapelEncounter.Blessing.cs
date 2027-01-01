using System.Collections.Generic;
using UnityEngine;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// The blessing, and the chapel made clean (Zak, Jan 1 2027: "there should be a cutscene of you receiving the blessing and then the chapel being cleansed. Then you're teleported to the outside of the
// chapel doors where you can walk back in"). The knight kneels; the Lumin he has freed lays a hand over him and speaks the blessing of Numbers 6 while the light comes down; then the light goes out from
// the two of them down the whole length of the hall, lamp by lamp, the dark goes, and all is white. He finds himself on the chapel's step with the bell ringing (LuminarChapelStep), and the doors open.
// Played through LuminarWatch.Film: E, the strike or Escape cuts it short. The same for all ten, whatever their halls are like.
public sealed partial class LuminarChapelEncounter
{
    public const string WorldScene = "LuminarWorld";
    public static int Fresh = -1;   // the chapel just made clean: its step in the village plays the rest
    static string StepOf(int i) => i > 0 ? $"Chapel Arrival {i}" : "Chapel Arrival";

    static readonly (float from, float to, string say)[] blessing = {
        (1.2f, 4.0f, "“The LORD bless thee, and keep thee:"), (4.2f, 8.2f, "the LORD make his face shine upon thee, and be gracious unto thee:"), (8.4f, 11.8f, "the LORD lift up his countenance upon thee, and give thee peace.”") };
    const float WAVE = 12.2f, WHITE = 17.4f, OVER = 18.8f;
    float blessedAt = -1f; bool blessingOver; Vector3 spotK, spotG, sideways, toward; Transform lumin; LuminarBlessingHand hand; Light halo; readonly List<(Light l, float was, Color c, float far)> lit9 = new List<(Light, float, Color, float)>(); Color ambientWas, fogWas; float fogA, fogB;
    readonly List<SpriteRenderer> motes9 = new List<SpriteRenderer>();

    static float Smooth9(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3f - 2f * x); }

    // false: there's nobody to give it (Abaddon's hall), so it's only told
    bool PlayBlessing()
    {
        var rig = freedGeneral != null ? freedGeneral.GetComponentInChildren<LuminarRig>() : null; if (chapelIndex > 9 || rig == null || player == null || player.orbit == null) return false;
        lumin = rig.transform; spotG = lumin.position; Vector3 d = player.transform.position - spotG; d.y = 0f; d = d.sqrMagnitude > 0.05f ? d.normalized : lumin.forward; LayerMask w = player.orbit.walls;
        // he kneels on the open side of the Lumin, as near as may be to where he stood
        float best = -99f; toward = d; foreach (float turn in new[] { 0f, 20f, -20f, 45f, -45f, 80f, -80f, 130f, -130f, 180f })
        { Vector3 q = Quaternion.Euler(0, turn, 0) * d; float s = -Mathf.Abs(turn) * 0.01f - (Physics.SphereCast(spotG + Vector3.up * 1f, 0.35f, q, out _, 2.6f, w, QueryTriggerInteraction.Ignore) ? 5f : 0f); Vector3 f = spotG + q * 1.25f; if (!Under(f, out float y) || Mathf.Abs(y - spotG.y) > 0.5f) s -= 4f; if (s > best) { best = s; toward = q; } }
        spotK = spotG + toward * 1.25f; if (Under(spotK, out float fy)) spotK.y = fy; sideways = Vector3.Cross(Vector3.up, toward); if (Room9(spotG + toward * 0.6f + Vector3.up * 1.3f, sideways) < Room9(spotG + toward * 0.6f + Vector3.up * 1.3f, -sideways)) sideways = -sideways;
        LuminarGame.Place(player, spotK, Quaternion.LookRotation(-toward).eulerAngles.y); player.Work(LuminarKnight.Chores.Kneel, 0.2f, spotG, null); lumin.rotation = Quaternion.LookRotation(toward);
        hand = lumin.gameObject.AddComponent<LuminarBlessingHand>(); hand.over = player.transform; ambientWas = RenderSettings.ambientLight; fogWas = RenderSettings.fogColor; fogA = RenderSettings.fogStartDistance; fogB = RenderSettings.fogEndDistance;
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.isActiveAndEnabled) lit9.Add((l, l.intensity, l.color, (l.transform.position - spotG).magnitude));
        halo = new GameObject("The Light of the Blessing").AddComponent<Light>(); halo.type = LightType.Point; halo.transform.position = spotK + Vector3.up * 2.9f - toward * 0.2f; halo.range = 7f; halo.intensity = 0f; halo.color = new Color(1f, 0.90f, 0.68f); halo.shadows = LightShadows.None;
        for (int i = 0; i < 46; i++) { var g = new GameObject("Mote"); g.transform.SetParent(halo.transform, false); var r = g.AddComponent<SpriteRenderer>(); r.sprite = LuminarHuntArt.Puff; r.color = Color.clear; motes9.Add(r); }
        blessedAt = 0f; blessingOver = false; LuminarSounds.Play("portal", 0.6f); return LuminarWatch.Film(OVER, BlessingShot, BlessingDone);
    }
    static bool Under(Vector3 p, out float y) { y = p.y; if (!Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out var h, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false; y = h.point.y; return true; }
    float Room9(Vector3 from, Vector3 way) => Physics.SphereCast(from, 0.25f, way, out var h, 12f, player.orbit.walls, QueryTriggerInteraction.Ignore) ? h.distance : 12f;
    Vector3 See9(Vector3 look, Vector3 eye) { Vector3 d = eye - look; float far = d.magnitude; return Physics.SphereCast(look, 0.2f, d / Mathf.Max(0.01f, far), out var h, far, player.orbit.walls, QueryTriggerInteraction.Ignore) ? look + d / far * Mathf.Max(0.5f, h.distance - 0.1f) : eye; }

    bool rang9;
    void BlessingShot(float t, out Vector3 eye, out Vector3 look, out bool cut)
    {
        cut = false; blessedAt = t; Vector3 mid = (spotK + spotG) * 0.5f;
        if (t < 4.1f) { look = mid + Vector3.up * 1.15f; eye = See9(look, mid + sideways * (3.6f - 0.16f * t) + toward * 0.7f + Vector3.up * 1.35f); }                                   // the two of them
        else if (t < 8.3f) { look = spotK + Vector3.up * 0.95f; eye = See9(look, spotG - toward * 0.15f + sideways * (0.85f - 0.05f * (t - 4f)) + Vector3.up * 1.75f); }                   // down to the knight, past the Lumin's shoulder
        else if (t < WAVE) { look = spotG + Vector3.up * 1.5f; eye = See9(look, spotK + toward * 1.0f - sideways * 0.75f + Vector3.up * (1.05f + 0.03f * (t - 8f))); }                       // up, to the Lumin and the light
        else { float u = Smooth9(WAVE, WHITE, t); look = spotG + Vector3.up * (1.3f + 1.6f * u) + toward * (1.5f + 2f * u); Vector3 far = toward; float room = Mathf.Min(Room9(spotG + Vector3.up * 2.4f, far), 11f); eye = See9(look, spotG + far * Mathf.Lerp(Mathf.Min(4f, room * 0.6f), room * 0.95f, u) + Vector3.up * Mathf.Lerp(1.9f, 3.6f, u) + sideways * 0.9f); }   // and back down the hall as it fills
        // the light: on the two of them first, then out along the hall
        float on = Smooth9(0.6f, 4f, t), wave = Mathf.Max(0f, t - WAVE) * 7.5f, all = Smooth9(WAVE + 0.2f, WHITE, t); if (halo != null) { halo.intensity = 2.6f * on + 2.2f * all; halo.range = 7f + 24f * all; }
        foreach (var (l, was, c, far) in lit9) { if (l == null) continue; float u = Smooth9(far - 1f, far + 5f, wave); l.intensity = was * (1f + 1.1f * u); l.color = Color.Lerp(c, new Color(1f, 0.88f, 0.64f), 0.75f * u); }
        Color warm = new Color(0.56f, 0.50f, 0.40f); RenderSettings.ambientLight = Color.Lerp(ambientWas, new Color(Mathf.Max(ambientWas.r, warm.r), Mathf.Max(ambientWas.g, warm.g), Mathf.Max(ambientWas.b, warm.b)), all);
        RenderSettings.fogColor = Color.Lerp(fogWas, new Color(0.95f, 0.86f, 0.66f), all * 0.6f); RenderSettings.fogStartDistance = fogA + 20f * all; RenderSettings.fogEndDistance = fogB + 70f * all;
        if (!rang9 && t >= WAVE) { rang9 = true; LuminarSounds.Play("levelUp", 0.9f); LuminarSounds.Play("say_chime", 2f); if (lamps != null) foreach (var l in lamps) if (l != null) { l.Lit = true; l.Flare(); } }
        var cam = Camera.main; for (int i = 0; i < motes9.Count; i++)
        {
            var m = motes9[i]; if (m == null) continue; float a = i * 2.399f, k = (t * (0.16f + 0.10f * (i % 5) * 0.25f) + i * 0.137f) % 1f, r = 0.35f + 0.9f * ((i * 0.618f) % 1f) + wave * 0.55f * ((i * 0.37f) % 1f);
            m.transform.position = mid + new Vector3(Mathf.Cos(a + t * 0.3f) * r, 0.1f + k * 3.2f, Mathf.Sin(a + t * 0.3f) * r); m.transform.localScale = Vector3.one * (0.05f + 0.07f * ((i * 0.73f) % 1f)); if (cam != null) m.transform.rotation = cam.transform.rotation; m.color = new Color(1f, 0.90f, 0.62f, on * 0.85f * Mathf.Sin(k * Mathf.PI));
        }
        LuminarWatch.White = Smooth9(WHITE - 1.5f, OVER - 0.3f, t);
    }

    void BlessingDone()
    {
        if (blessingOver) return; blessingOver = true; blessedAt = -1f; if (hand != null) Destroy(hand); if (halo != null) Destroy(halo.gameObject); motes9.Clear();
        Blessed();
        bool away = LuminarGame.Current != null && Application.CanStreamedLevelBeLoaded(LuminarGame.To(WorldScene));
        if (away) { Fresh = chapelIndex; LuminarWatch.White = 1f; LuminarGame.Current.Travel(WorldScene, StepOf(chapelIndex)); } else LuminarWatch.White = 0f;   // (the hall built by itself, to try the fight: he stays in it)
    }

    void OnGUI()
    {
        if (blessedAt < 0f || Event.current.type != EventType.Repaint) return; int keep = GUI.depth; GUI.depth = -60;
        foreach (var (from, to, say) in blessing) if (blessedAt >= from && blessedAt < to) GUI.Note(0.80f, say); if (blessedAt > WAVE + 0.5f && blessedAt < WHITE - 0.6f) GUI.Note(0.80f, $"{townName}'s chapel is clean."); GUI.depth = keep;
    }
}

// The Lumin's hand, held out over the knight as the blessing's said: after the body has settled for the frame, his right arm is brought up, and his head bowed to him.
[DefaultExecutionOrder(70)]
public sealed class LuminarBlessingHand : MonoBehaviour
{
    public Transform over; Transform upper, lower, palm, finger; float u; bool sought;
    void LateUpdate()
    {
        if (!sought) { sought = true; foreach (var t in GetComponentsInChildren<Transform>(true)) { if (t.name == "upperarm_r") upper = t; else if (t.name == "lowerarm_r") lower = t; else if (t.name == "hand_r") palm = t; else if (t.name == "middle_01_r") finger = t; } }
        if (upper == null || lower == null || palm == null || over == null) return; u = Mathf.MoveTowards(u, 1f, Time.deltaTime / 1.4f); float k = u * u * (3f - 2f * u);
        Vector3 f = over.position - transform.position; f.y = 0f; f.Normalize(); Vector3 r = Vector3.Cross(Vector3.up, f); Aim(upper, lower, (f + r * 0.18f + Vector3.up * 0.02f).normalized, k); Aim(lower, palm, (f - r * 0.10f + Vector3.up * 0.06f).normalized, k); if (finger != null) Aim(palm, finger, (f - Vector3.up * 0.22f).normalized, k);
    }
    static void Aim(Transform bone, Transform child, Vector3 way, float k) => bone.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(child.position - bone.position, way), k) * bone.rotation;
}
