using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Which making of the builder a dungeon, sanctum or course came from. The builder puts one in every scene it saves; a scene without it, or with an old one, was built before a fix he'd want
// (Dec 31 2026: the Ossuary's stairs still had the holes that were closed the day before, and nothing said so). Said once on the screen as he walks in, and only in the editor. Villages have their own (LuminarNear).
public sealed class LuminarMade : MonoBehaviour
{
    public const int Newest = 1;   // up by one when the dungeons need building again
    public int built;
    static readonly Dictionary<string, string> menu = new Dictionary<string, string> { ["HearthvaleSanctum"] = "3", ["HearthvaleCatacombs"] = "8", ["IronholdDeepcut"] = "10", ["IronholdSanctum"] = "11", ["SaltmereSeaCaves"] = "12", ["SaltmereSanctum"] = "13", ["ThornwoodRootCrypts"] = "14", ["ThornwoodSanctum"] = "15", ["DusthavenCisterns"] = "16", ["DusthavenSanctum"] = "17", ["CrystalpeakMine"] = "18", ["CrystalpeakCrypts"] = "19", ["CrystalpeakSanctum"] = "20", ["AshfieldCellars"] = "21", ["AshfieldSanctum"] = "22", ["StormgateCrypt"] = "23", ["StormgateSanctum"] = "24", ["ShadowmereBarrow"] = "25", ["ShadowmereSanctum"] = "26", ["HellgateOssuary"] = "27", ["HellgateSanctum"] = "28", ["HellgateUndercroft"] = "29", ["HellgateArchive"] = "29", ["HellgateThroneHall"] = "30", ["StormgateLists"] = "31", ["TheRacecourse"] = "32", ["SurfBreaks"] = "33" };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Begin()
    {
        SceneManager.sceneLoaded -= Entered; SceneManager.sceneLoaded += Entered;
        // Unity's own panel of drawing figures opens on both sticks pressed in together (sprint is one of them), and sits over the game: never here. Found by name, so a Unity without it is no matter
        try
        {
            var t = System.Type.GetType("UnityEngine.Rendering.DebugManager, Unity.RenderPipelines.Core.Runtime"); var one = t?.GetProperty("instance", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?.GetValue(null); if (one == null) return;
            t.GetProperty("displayRuntimeUI")?.SetValue(one, false); t.GetProperty("displayPersistentRuntimeUI")?.SetValue(one, false); t.GetProperty("enableRuntimeUI")?.SetValue(one, false);
        }
        catch (System.Exception e) { Debug.Log("[Luminar] The drawing-figures panel couldn't be put away: " + e.Message); }
    }
    static void Entered(Scene s, LoadSceneMode mode)
    {
        if (!Application.isEditor || mode != LoadSceneMode.Single || !menu.TryGetValue(s.name, out string n)) return; var made = FindFirstObjectByType<LuminarMade>(); if (made != null && made.built >= Newest) return;
        string say = $"This place was built before the last update. Stop, then run Luminar > {n} to bring it up to date."; Debug.LogWarning($"[Luminar] {s.name} was built before the last update. Run Luminar > {n} again to bring it up to date."); var go = new GameObject("Out of date"); go.AddComponent<LuminarMadeNote>().words = say;
    }
}

// the note itself, once the screen has settled
public sealed class LuminarMadeNote : MonoBehaviour
{
    public string words; float t;
    void Update() { t += Time.unscaledDeltaTime; if (t < 1.5f) return; LuminarJournal.Toast(words, 9f); Destroy(gameObject); }
}
