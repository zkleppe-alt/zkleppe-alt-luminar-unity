using UnityEngine;
using UnityEngine.SceneManagement;

// Light stone (Zak, Dec 2026): mysterious stones from the sky that glow a bluish white, found where stars have come down about Luminar, and
// in veins deep in the mines. Two pieces at each place. A vein is worked once; another star comes down at a place twelve days after the last
// was taken. A faint light stands over a fallen star so it can be seen from the road. It makes itself when the scene starts (the knight's
// LuminarForgeLoadout calls Wake), so no scene has to be built again for it.
public sealed class LuminarLightStone : MonoBehaviour
{
    public const string Item = "forge_peak"; const string Taken = "star:"; const int Each = 2, Again = 12;
    // the stars' places are on level ground a little way off a road, clear of trees, water and houses (worked out from world.json, heights and trees)
    static readonly (string id, string scene, Vector3 at, float face, bool star)[] Places = {
        ("hearthvale", "LuminarWorld", new Vector3(575.4f, 0, 2497.7f), 0, true), ("ironhold", "LuminarWorld", new Vector3(636.4f, 0, 2041f), 40, true), ("thornwood", "LuminarWorld", new Vector3(1024.9f, 0, 1709f), 80, true),
        ("ashfield", "LuminarWorld", new Vector3(1598.1f, 0, 2264.4f), 120, true), ("shadowmere", "LuminarWorld", new Vector3(1539.1f, 0, 1493.1f), 160, true), ("rivermouth", "LuminarWorld", new Vector3(969.8f, 0, 1219.8f), 200, true),
        ("saltmere", "LuminarWorld", new Vector3(534.4f, 0, 1276.2f), 240, true), ("dusthaven", "LuminarWorld", new Vector3(1185.1f, 0, 2375.7f), 280, true),
        ("deepcut", "IronholdDeepcut", new Vector3(-4.85f, -14.9f, 141.5f), 90, false), ("crystalmine", "CrystalpeakMine", new Vector3(-20.15f, -1.9f, 35.2f), -90, false) };

    public static void Wake(LuminarInteractor actor)
    {
        if (actor == null) return; string scene = SceneManager.GetActiveScene().name; var land = Terrain.activeTerrain;
        foreach (var p in Places)
        {
            if (p.scene != scene) continue; Vector3 at = p.at; if (p.star) { if (land == null) continue; at.y = land.SampleHeight(at) + land.transform.position.y; }
            var g = new GameObject(p.star ? "Fallen star: " + p.id : "Light stone vein: " + p.id); g.transform.SetPositionAndRotation(at, Quaternion.Euler(0, p.face, 0)); var s = g.AddComponent<LuminarLightStone>(); s.id = p.id; s.star = p.star; s.Build(actor);
        }
    }

    string id; bool star; LuminarInteractor actor; GameObject lit; Light glow; SpriteRenderer beam; LuminarUsePoint point; float look, t; bool here = true;
    void Build(LuminarInteractor who)
    {
        actor = who; var rock = new LuminarHuntArt.Shape(); var stones = new LuminarHuntArt.Shape(); var r = new System.Random(id.Length * 31 + id[0]); float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
        if (star)
        {
            for (int i = 0; i < 18; i++) { float a = i * Mathf.PI / 9f, q = 2.5f + R(-0.2f, 0.25f); rock.Ball(i % 3 == 0 ? 0x5d5146 : 0x6e6152, new Vector3(Mathf.Cos(a) * q, 0.02f, Mathf.Sin(a) * q), new Vector3(R(0.45f, 0.7f), R(0.2f, 0.42f), R(0.4f, 0.6f)), new Vector3(0, R(0, 180), 0), 0f, 7, 5); }   // the lip of earth it threw up
            rock.Rod(0x2e2925, new Vector3(0, 0.015f, 0), 2.3f, 2.3f, 0.03f, default, 18); rock.Ball(0x3a3a42, new Vector3(0, 0.42f, 0), new Vector3(0.85f, 0.68f, 0.74f), new Vector3(12, 30, 18), 0f, 7, 5).Ball(0x30303a, new Vector3(0.5f, 0.25f, 0.42f), new Vector3(0.4f, 0.32f, 0.36f), new Vector3(30, 0, 40), 0f, 6, 4);
        }
        else for (int i = 0; i < 7; i++) rock.Ball(i % 2 == 0 ? 0x34343c : 0x3e3e48, new Vector3(R(-0.7f, 0.7f), R(-0.5f, 0.5f), R(-0.15f, 0.02f)), new Vector3(R(0.3f, 0.5f), R(0.25f, 0.4f), 0.22f), new Vector3(0, 0, R(0, 180)), 0f, 6, 4);
        for (int i = 0; i < 9; i++)
        {
            float a = i * 2.4f, len = R(0.28f, 0.6f); Vector3 o = star ? new Vector3(Mathf.Cos(a) * 0.55f, R(0.45f, 0.95f), Mathf.Sin(a) * 0.5f) : new Vector3(R(-0.6f, 0.6f), R(-0.4f, 0.4f), 0.16f); Vector3 turn = star ? new Vector3(Mathf.Sin(a) * 48f, 0, -Mathf.Cos(a) * 48f) : new Vector3(90f + R(-30f, 30f), 0, R(-35f, 35f));
            stones.Rod(0xe6f4ff, o, 0.075f, 0.05f, len * 0.6f, turn, 6).Rod(0xf4fbff, o + Quaternion.Euler(turn) * Vector3.up * len * 0.42f, 0.05f, 0f, len * 0.3f, turn, 6);
        }
        LuminarHuntArt.Put(star ? "Crater" : "Rock", transform, rock.Mesh("Star rock " + id)); lit = LuminarHuntArt.Put("Light stone", transform, stones.Mesh("Light stone " + id), LuminarForgeArt.LightStone);
        if (star) { var c = gameObject.AddComponent<SphereCollider>(); c.center = new Vector3(0, 0.3f, 0); c.radius = 0.75f; }
        glow = new GameObject("Glow").AddComponent<Light>(); glow.transform.SetParent(transform, false); glow.transform.localPosition = star ? new Vector3(0, 1.5f, 0) : new Vector3(0, 0, 0.9f); glow.type = LightType.Point; glow.color = new Color(0.66f, 0.84f, 1f); glow.range = star ? 11f : 6f;
        if (star) { beam = new GameObject("Light over it").AddComponent<SpriteRenderer>(); beam.transform.SetParent(transform, false); beam.sprite = LuminarHomesteadArt.Puff; beam.transform.localPosition = new Vector3(0, 13f, 0); beam.transform.localScale = new Vector3(1.6f, 28f, 1f); beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        var spot = LuminarHuntSpot.Make(who, transform, "Work", star ? "the fallen star" : "the glowing vein", star ? 2.6f : 2.2f, _ => Take()); point = spot.GetComponent<LuminarUsePoint>(); if (!star) spot.transform.position = transform.position + transform.forward * 1.1f + Vector3.down * 1.1f; See();
    }
    static int Today => LuminarVillageClock.Main != null ? LuminarVillageClock.Main.day : 0;
    bool There { get { string key = Taken + id + "="; foreach (var f in LuminarStory.Flags) if (f.StartsWith(key, System.StringComparison.Ordinal)) return star && int.TryParse(f.Substring(key.Length), out int d) && Today - d >= Again; return true; } }
    void See() { here = There; if (lit.activeSelf != here) lit.SetActive(here); glow.enabled = here; if (beam != null) beam.enabled = here; if (point != null) point.enabled = here; }
    void Update()
    {
        look -= Time.deltaTime; if (look < 0f) { look = 1f; See(); } if (!here) return; t += Time.deltaTime; float p = 0.85f + 0.15f * Mathf.Sin(t * 1.6f); glow.intensity = (star ? 2.4f : 1.8f) * p; if (beam == null) return;
        var cam = Camera.main; if (cam == null) return; Vector3 d = transform.position - cam.transform.position; d.y = 0; float far = d.magnitude; if (far > 1f) beam.transform.rotation = Quaternion.LookRotation(d); float f0 = LuminarVillageClock.Main != null ? LuminarVillageClock.Main.Fraction : 0.5f; bool night = f0 < 0.25f || f0 > 0.8f;
        beam.color = new Color(0.72f, 0.88f, 1f, (night ? 0.5f : 0.2f) * p * Mathf.Clamp01((far - 4f) / 14f));
    }
    void Take()
    {
        var k = actor.GetComponent<LuminarKnight>(); if (k == null || !here) return; Vector3 at = transform.position; if (!k.Work(LuminarKnight.Chores.Chop, 2.1f, at, Got)) return; StartCoroutine(Ring());
    }
    System.Collections.IEnumerator Ring() { for (int n = 0; n < 3; n++) { yield return new WaitForSeconds(n == 0 ? 0.45f : 0.62f); LuminarHuntSound.Play("clang", 0.45f); } }
    void Got()
    {
        LuminarGear.Add(Item, Each); LuminarStory.ClearFlags(Taken + id + "="); LuminarStory.SetFlag(Taken + id + "=" + Today); See(); LuminarHuntSound.Play("golden", 0.6f); LuminarJournal.Toast($"+{Each} light stone. You have {LuminarGear.Count(Item)}.");
        LuminarJournal.Write("light-stone", "Light stone", "A stone that fell from the sky, and still it shines, bluish and white, cold in the hand. The smiths say it can be forged. It lies where stars have come down, and here and there in the deep of the mines.");
        if (LuminarGame.Current != null) LuminarGame.Current.Save();
    }
}
