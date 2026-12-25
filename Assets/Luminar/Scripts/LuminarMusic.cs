using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

// The music's Unity side: the hymns (Resources/Music/hymns.json, from Tools/music/export_hymns.js) rendered by
// LuminarSynth on a worker thread (a few seconds each, so never on the game's frame), then kept as AudioClips; and the
// lyre's plucked strings, one clip per pitch, made as they're first wanted.
public sealed class LuminarMusic : MonoBehaviour
{
    [Serializable] class Book { public LuminarSynth.Song[] songs; }
    public sealed class Tune { public LuminarSynth.Song song; public AudioClip clip; public float second, beat; }

    static Book book;
    public static LuminarSynth.Song[] Songs { get { if (book == null) { var t = Resources.Load<TextAsset>("Music/hymns"); book = t != null ? JsonUtility.FromJson<Book>(t.text) : new Book { songs = new LuminarSynth.Song[0] }; } return book.songs; } }

    static LuminarMusic runner;
    static LuminarMusic Runner { get { if (runner == null) { var go = new GameObject("Luminar Music"); DontDestroyOnLoad(go); runner = go.AddComponent<LuminarMusic>(); } return runner; } }

    static readonly Dictionary<int, Tune> tunes = new Dictionary<int, Tune>();
    static readonly Dictionary<int, List<Action<Tune>>> waiting = new Dictionary<int, List<Action<Tune>>>();
    readonly Queue<Action> main = new Queue<Action>();

    // a hymn, ready to play (at once if it was made before; otherwise when the worker has finished it)
    public static void Get(int i, Action<Tune> ready)
    {
        if (i < 0 || i >= Songs.Length) return;
        if (tunes.TryGetValue(i, out var t)) { ready(t); return; }
        if (waiting.TryGetValue(i, out var list)) { list.Add(ready); return; }
        waiting[i] = new List<Action<Tune>> { ready };
        var song = Songs[i]; var r = Runner;
        Task.Run(() =>
        {
            float[] pcm = LuminarSynth.Render(song, out float second, out float beat);
            lock (r.main) r.main.Enqueue(() =>
            {
                var clip = AudioClip.Create(song.name, pcm.Length, 1, LuminarSynth.Rate, false);
                clip.SetData(pcm, 0);
                var tune = new Tune { song = song, clip = clip, second = second, beat = beat };
                tunes[i] = tune;
                if (waiting.TryGetValue(i, out var ws)) { waiting.Remove(i); foreach (var w in ws) w(tune); }
            });
        });
    }

    static readonly Dictionary<int, AudioClip> plucks = new Dictionary<int, AudioClip>();
    public static AudioClip Pluck(int midi)
    {
        if (plucks.TryGetValue(midi, out var c) && c != null) return c;
        var pcm = LuminarSynth.Pluck(midi);
        c = AudioClip.Create("Lyre " + midi, pcm.Length, 1, LuminarSynth.Rate, false); c.SetData(pcm, 0);
        return plucks[midi] = c;
    }

    void Update()
    {
        while (true)
        {
            Action a;
            lock (main) { if (main.Count == 0) break; a = main.Dequeue(); }
            a();
        }
    }
}
