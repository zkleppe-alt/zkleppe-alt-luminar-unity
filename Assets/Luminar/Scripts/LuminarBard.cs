using UnityEngine;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// The bard by each inn's hearth (the browser's innlife.js requests): ask for one of the old hymns and he plays it twice
// through on the band's voices (LuminarSynth), and the words come up at the bottom of the screen as the verse goes, the
// first verse the first time and the second the second. Heard from his corner (it fades as you walk away), and stopped if
// you ask him for something else. The tunes and words are all public domain. He can be taught the knight's own songs too (LuminarSongbook): asked for one he plays it on
// his strings and sways to it, and goes on through all he's been taught, with a rest between, for as long as the knight's in the room.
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
        if (LuminarMusic.Songs.Length == 0 && LuminarSongs.All.Count == 0) { actor.Say(who, new[] { "My strings are slack tonight, friend." }); return; }
        LuminarSongbook.AskBard(this, actor);
    }
    public bool Busy => src.isPlaying || mine != null;
    public void Enough() { src.Stop(); startedAt = -1f; asked = -1; Quiet(); if (playing == this) playing = null; }
    int asked = -1; public void Hymn(int i)
    {
        if (i < 0 || i >= LuminarMusic.Songs.Length) return; Enough(); asked = i; LuminarJournal.Toast($"The bard tunes his strings: \"{LuminarMusic.Songs[i].name}\"..."); LuminarMusic.Get(i, t => { if (this != null && asked == i) { asked = -1; Play(t); } });
    }

    // ---------- the knight's own songs ----------
    LuminarSongPlayer strings; string mine; float rest = -1f; Transform man; Quaternion stood; Vector3 stoodAt;
    void Quiet() { mine = null; rest = -1f; if (strings != null) strings.Hush(); Still(); }
    public void Mine(string id)
    {
        var s = LuminarSongs.Get(id); if (s == null) return; if (playing != null && playing != this) playing.Enough(); Enough(); playing = this; LuminarJournal.Toast($"The bard plays \"{s.title}\"."); Next(s);
    }
    void Next(LuminarSongs.Song s) { if (strings == null) strings = LuminarSongPlayer.On(gameObject, true); mine = s.id; rest = -1f; turns = 0; strings.Play(s, true); }
    public void Forgot(string id) { if (mine == id) Enough(); }
    int turns, lastStep = -1;
    void Own()
    {
        if (mine == null) return; var k = LuminarKnight.Main; if (k == null || (k.transform.position - transform.position).sqrMagnitude > 22f * 22f) { Enough(); return; }   // he's left the room
        if (rest >= 0f) { if ((rest -= Time.deltaTime) < 0f) { var all = LuminarSongs.Knows(transform.position); if (all.Count == 0) { Enough(); return; } int at = all.FindIndex(s => s.id == mine); Next(all[(at + 1) % all.Count]); } return; }
        if (strings.Now < lastStep && strings.Now >= 0 && ++turns >= 4) { strings.Loop = false; } lastStep = strings.Now; if (!strings.Playing) { rest = 5.2f; lastStep = -1; Still(); return; }   // (a song is short: he goes round it four or five times)
        if (folk != null) folk.Talk(1f); if (man == null) { man = folk != null ? folk.transform : transform.parent; if (man == null) return; stood = man.localRotation; stoodAt = man.localPosition; } float beat = Mathf.PI * Time.time / Mathf.Max(0.2f, strings.Swing); man.localRotation = stood * Quaternion.Euler(0f, 0f, 2.6f * Mathf.Sin(beat)); man.localPosition = stoodAt + Vector3.up * (0.015f * Mathf.Abs(Mathf.Sin(beat)));
    }
    void Still() { if (man != null) { man.localRotation = stood; man.localPosition = stoodAt; man = null; } }

    void Play(LuminarMusic.Tune t)
    {
        if (this == null) return;
        if (playing != null && playing != this) playing.Enough(); Quiet();
        playing = this; now = t;
        src.clip = t.clip; src.Play(); startedAt = Time.time;
        LuminarStory.SetFlag("bard:heard:" + t.song.name);
    }

    void Update()
    {
        Own(); if (startedAt >= 0f && !src.isPlaying) startedAt = -1f;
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
