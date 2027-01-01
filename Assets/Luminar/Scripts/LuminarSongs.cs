using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// Songs he has written for the lyre (the browser's lyrebook.js). A song is sixteen steps, eighth notes: at each one of the four chords may sound, and any of the eight
// strings. They're kept beside the game's saves, not in them (every game has the same book), in the browser's own form, so a song taken out of one can be brought into the other.
public static class LuminarSongs
{
    public const int Steps = 16, Strings = 8;
    [Serializable] public class Step { public int c = -1; public bool[] m = new bool[Strings]; }
    [Serializable] public class Song { public string app, id, title; public int v, key, tempo; public string mood; public bool fav; public long created, modified; public Step[] steps; }
    [Serializable] public class Learnt { public float x, z; public string[] songs = new string[0]; }   // what a bard has been taught, by where he sits
    [Serializable] class Book { public int v = 1; public Song[] songs = new Song[0]; public Learnt[] bards = new Learnt[0]; }
    public sealed class Mood { public string id, name; public int tempo; public float vel, swing; }
    public static readonly Mood[] Moods = { new Mood { id = "cozy", name = "Cozy folk", tempo = 84, vel = 0.85f }, new Mood { id = "adventure", name = "Adventure", tempo = 112, vel = 1f }, new Mood { id = "sacred", name = "Sacred", tempo = 66, vel = 0.72f }, new Mood { id = "playful", name = "Playful folk", tempo = 126, vel = 0.9f, swing = 0.16f } };
    public static Mood MoodOf(Song s) => Array.Find(Moods, m => m.id == s.mood) ?? Moods[0];

    // ---------- the harmony ----------
    static readonly string[] Names = { "C", "D♭", "D", "E♭", "E", "F", "F♯", "G", "A♭", "A", "B♭", "B" };
    static readonly int[] Scale = { 0, 2, 4, 5, 7, 9, 11, 12 }, Degree = { 0, 5, 7, 9 };   // the eight strings, one octave of the key; the four chords: I, IV, V and vi (the minor one)
    public static string KeyName(int k) => Names[((k % 12) + 12) % 12];
    public static string ChordName(int i, int key) => KeyName(key + Degree[i]) + (i == 3 ? "m" : "");
    public static int[] Tones(int i, int key) { int r = 48 + key + Degree[i]; while (r > 58) r -= 12; while (r < 50) r += 12; return new[] { r, r + 7, r + 12, r + 12 + (i == 3 ? 3 : 4) }; }   // root, fifth, octave, and the third above it: laid open, as a lyre's are
    public static int String(int n, int key) => 62 + key + Scale[n];

    // ---------- the book ----------
    static Book book; static string Dir => Application.persistentDataPath; static string At => Path.Combine(Dir, "lyre-songs.json"); public static string Folder => Path.Combine(Dir, "Songs"); static readonly System.Random rnd = new System.Random();
    static Book B { get { if (book == null) { book = new Book(); try { if (File.Exists(At)) { var b = JsonUtility.FromJson<Book>(File.ReadAllText(At)); if (b != null) book = new Book { songs = (b.songs ?? new Song[0]).Select(Clean).Where(s => s != null).Take(200).ToArray(), bards = (b.bards ?? new Learnt[0]).Where(l => l != null && l.songs != null).ToArray() }; } } catch (Exception e) { Debug.LogWarning("[Luminar] The songbook couldn't be read: " + e.Message); try { File.Copy(At, At + ".unread", true); } catch { } } } return book; } }
    static bool Keep() { try { Directory.CreateDirectory(Dir); string t = At + ".new"; File.WriteAllText(t, JsonUtility.ToJson(B, true)); if (File.Exists(At)) File.Delete(At); File.Move(t, At); return true; } catch (Exception e) { Debug.LogWarning("[Luminar] The songbook couldn't be saved: " + e.Message); return false; } }
    static long Clock => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); static string NewId() => "s" + Clock.ToString("x") + rnd.Next(4096, 65535).ToString("x");
    public static Song Blank() => new Song { id = NewId(), title = "A new song", tempo = 84, mood = "cozy", created = Clock, modified = Clock, steps = Enumerable.Range(0, Steps).Select(_ => new Step()).ToArray() };
    public static string Title(string t) { t = new string((t ?? "").Where(c => c >= ' ' && c != '<' && c != '>').ToArray()); return t.Length > 48 ? t.Substring(0, 48) : t; }
    // a copy with everything in it checked; null if it isn't a song
    public static Song Clean(Song o)
    {
        if (o == null || o.steps == null || o.steps.Length != Steps) return null; var s = Blank(); string t = Title(o.title).Trim(); s.title = t == "" ? "Untitled" : t; s.key = Mathf.Clamp(o.key, -6, 6); s.tempo = o.tempo <= 0 ? 90 : Mathf.Clamp(o.tempo, 60, 160); s.mood = MoodOf(o).id; s.fav = o.fav; if (!string.IsNullOrEmpty(o.id) && o.id.Length <= 24) s.id = o.id; if (o.created > 0) s.created = o.created; if (o.modified > 0) s.modified = o.modified;
        for (int i = 0; i < Steps; i++) { var p = o.steps[i]; if (p == null) continue; s.steps[i].c = p.c < 0 || p.c > 3 ? -1 : p.c; if (p.m != null) for (int n = 0; n < Strings && n < p.m.Length; n++) s.steps[i].m[n] = p.m[n]; } return s;
    }
    public static bool Silent(Song s) => s.steps.All(p => p.c < 0 && !p.m.Any(x => x));
    public static List<Song> All => B.songs.OrderByDescending(s => s.fav).ThenByDescending(s => s.modified).ToList();
    public static Song Get(string id) => Array.Find(B.songs, s => s.id == id);
    public static bool Save(Song s) { s.modified = Clock; var c = Clean(s); int i = Array.FindIndex(B.songs, q => q.id == c.id); if (i >= 0) B.songs[i] = c; else B.songs = B.songs.Append(c).ToArray(); return Keep(); }
    public static void Favour(string id) { var s = Get(id); if (s != null) { s.fav = !s.fav; Keep(); } }
    public static void Copy(string id) { var s = Get(id); if (s == null) return; var c = Clean(s); c.id = NewId(); c.title = Title(s.title + " (copy)"); c.created = c.modified = Clock; c.fav = false; B.songs = B.songs.Append(c).ToArray(); Keep(); }
    public static void Delete(string id) { B.songs = B.songs.Where(s => s.id != id).ToArray(); foreach (var b in B.bards) b.songs = b.songs.Where(x => x != id).ToArray(); Keep(); }

    // ---------- in and out ----------
    public static string Export(string id)
    {
        var s = Clean(Get(id)); if (s == null) return "That song's not in the book."; s.app = "The Restful Knight — lyre song"; s.v = 1; string t = JsonUtility.ToJson(s, true), name = new string(s.title.Where(c => char.IsLetterOrDigit(c) || c == ' ' || c == '-').ToArray()).Trim(); if (name == "") name = "song";
        try { Directory.CreateDirectory(Folder); File.WriteAllText(Path.Combine(Folder, name + ".lyre.json"), t); GUIUtility.systemCopyBuffer = t; return $"“{s.title}” is copied, and saved in {Folder}"; } catch (Exception e) { return "It couldn't be saved as a file: " + e.Message; }
    }
    // whatever's been copied, and every song file in the Songs folder, if it isn't in the book already
    public static string Import()
    {
        var texts = new List<string> { GUIUtility.systemCopyBuffer }; try { Directory.CreateDirectory(Folder); foreach (var f in Directory.GetFiles(Folder, "*.json").Take(50)) if (new FileInfo(f).Length < 400000) texts.Add(File.ReadAllText(f)); } catch { } int n = 0;
        foreach (var t in texts) { if (string.IsNullOrEmpty(t) || t.Length > 400000 || !t.TrimStart().StartsWith("{")) continue; try { var many = JsonUtility.FromJson<Book>(t); var list = many != null && many.songs != null && many.songs.Length > 0 ? many.songs : new[] { JsonUtility.FromJson<Song>(t) }; foreach (var o in list.Take(50)) { var c = Clean(o); if (c == null || B.songs.Any(s => s.title == c.title && Like(s, c)) || B.songs.Length >= 200) continue; if (Get(c.id) != null) c.id = NewId(); B.songs = B.songs.Append(c).ToArray(); n++; } } catch { } }
        if (n > 0) Keep(); return n > 0 ? $"Brought in {n} song{(n > 1 ? "s" : "")}." : $"No new songs found. Copy one, or put its file in {Folder}";
    }
    static bool Like(Song a, Song b) { if (a.key != b.key) return false; for (int i = 0; i < Steps; i++) if (a.steps[i].c != b.steps[i].c || !a.steps[i].m.SequenceEqual(b.steps[i].m)) return false; return true; }

    // ---------- the bards ---------- each knows only what he's been taught
    static Learnt Bard(Vector3 p, bool make) { Learnt best = null; float d = 60f * 60f; foreach (var l in B.bards) { float q = (l.x - p.x) * (l.x - p.x) + (l.z - p.z) * (l.z - p.z); if (q < d) { d = q; best = l; } } if (best == null && make) { best = new Learnt { x = p.x, z = p.z }; B.bards = B.bards.Append(best).ToArray(); } return best; }
    public static List<Song> Knows(Vector3 p) { var l = Bard(p, false); return l == null ? new List<Song>() : l.songs.Select(Get).Where(s => s != null).ToList(); }
    public static void Teach(Vector3 p, string id) { var l = Bard(p, true); if (Get(id) != null && !l.songs.Contains(id)) { l.songs = l.songs.Append(id).ToArray(); Keep(); } }
    public static void Forget(Vector3 p, string id) { var l = Bard(p, false); if (l != null) { l.songs = l.songs.Where(x => x != id).ToArray(); Keep(); } }
}
