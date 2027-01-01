using UnityEngine;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// The bard by each inn's hearth (the browser's innlife.js requests): ask for one of the old hymns and he plays it twice
// through on the band's voices (LuminarSynth), and the words come up at the bottom of the screen as the verse goes, the
// first verse the first time and the second the second. Heard from his corner (it fades as you walk away), and stopped if
// you ask him for something else. The tunes and words are all public domain.
public sealed class LuminarBard : MonoBehaviour
{
    public string who = "The bard";
    AudioSource src; LuminarMusic.Tune now; float startedAt = -1f; LuminarFolk folk;
    static LuminarBard playing;
    static GUIStyle words;

    void Awake()
    {
        src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false; src.spatialBlend = 1f; src.rolloffMode = AudioRolloffMode.Linear; src.minDistance = 4f; src.maxDistance = 30f; src.volume = 0.9f;
        folk = GetComponentInParent<LuminarFolk>();
    }

    public void Talk(LuminarInteractor actor)
    {
        var songs = LuminarMusic.Songs;
        if (songs.Length == 0) { actor.Say(who, new[] { "My strings are slack tonight, friend." }); return; }
        var opts = new System.Collections.Generic.List<string>();
        for (int i = 0; i < songs.Length && i < 3; i++) opts.Add(songs[i].name);
        opts.Add(src.isPlaying ? "That's enough for now" : "Nothing just now");
        actor.Say(who, new[] { src.isPlaying ? "Another? Name it." : "A song, knight? The old hymns are the ones this room loves best. Name one and we'll all sing." }, () =>
            actor.Ask("Ask the bard for", opts.ToArray(), pick =>
            {
                if (pick >= songs.Length || pick >= 3) { if (src.isPlaying) { src.Stop(); startedAt = -1f; } return; }
                LuminarJournal.Toast($"The bard tunes his strings: \"{songs[pick].name}\"...");
                LuminarMusic.Get(pick, Play);
            }));
    }

    void Play(LuminarMusic.Tune t)
    {
        if (this == null) return;
        if (playing != null && playing != this && playing.src != null) playing.src.Stop();
        playing = this; now = t;
        src.clip = t.clip; src.Play(); startedAt = Time.time;
        LuminarStory.SetFlag("bard:heard:" + t.song.name);
    }

    void Update()
    {
        if (startedAt >= 0f && !src.isPlaying) startedAt = -1f;
        if (startedAt >= 0f && folk != null) folk.Talk(1f);   // he plays (and the room keeps time)
    }

    // the words, as the verse goes, while the knight is in the room
    void OnGUI()
    {
        if (startedAt < 0f || now == null || playing != this) return;
        var k = LuminarKnight.Main; if (k == null || (k.transform.position - transform.position).sqrMagnitude > 18f * 18f) return;
        float tt = src.time;
        bool second = tt >= now.second; float passStart = second ? now.second : 0.3f;
        var verse = second ? now.song.verse2 : now.song.verse1;
        if (verse == null || verse.Length == 0) return;
        float total = 0f; foreach (var b in now.song.beats) total += b;
        float len = total * now.beat, into = tt - passStart;
        if (into < 0f || into > len + 0.5f) return;
        int line = Mathf.Clamp((int)(into / (len / verse.Length)), 0, verse.Length - 1);
        if (words == null) { words = new GUIStyle(GUI.skin.label) { fontSize = 30, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Italic, richText = true }; words.normal.textColor = new Color(1f, 0.93f, 0.76f); }
        var keep = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / 1920f, Screen.height / 1080f, 1f));
        var sh = new GUIStyle(words); sh.normal.textColor = new Color(0, 0, 0, 0.75f);
        Rect r = new Rect(260, 900, 1400, 60);
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), verse[line], sh);
        GUI.Label(r, verse[line], words);
        GUI.Label(new Rect(260, 860, 1400, 40), $"<size=20><color=#DDD2BA>♪ {now.song.name}{(second ? ", the second verse" : "")}</color></size>", words);
        GUI.matrix = keep;
    }
}
