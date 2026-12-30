using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;

// What the time of a frame goes on, in plain words, written to the Console: the computer's parts, how long each part of the work takes, how much is being
// drawn, and which of the game's own scripts take longest (on the whole, and in the worst frame: a hitch as he swings shows there). F7 writes one; it also writes one by itself, once, if the game is crawling at the lightest drawing.
public sealed class LuminarSpeedReport : MonoBehaviour
{
    sealed class Watch { public string what; public ProfilerRecorder r; public bool time; }
    readonly List<Watch> watching = new List<Watch>(), scripts = new List<Watch>(); float until = -1f; int frames; float began; bool told;
    public bool Busy => until > 0f;

    void Update()
    {
        var k = Keyboard.current; if (k != null && k.f7Key.wasPressedThisFrame && !Busy) Begin();
        if (!Busy) return; frames++; if (Time.unscaledTime > until && frames > 8) End();
    }
    public void Once() { if (!told && !Busy) Begin(); }
    void OnDisable() => Clear();
    void Clear() { foreach (var w in watching) w.r.Dispose(); foreach (var w in scripts) w.r.Dispose(); watching.Clear(); scripts.Clear(); until = -1f; }

    void Add(List<Watch> to, string what, ProfilerCategory c, string name, bool time) { var r = ProfilerRecorder.StartNew(c, name, 300); if (r.Valid) to.Add(new Watch { what = what, r = r, time = time }); else r.Dispose(); }
    void Begin()
    {
        told = true; Clear(); frames = 0; began = Time.unscaledTime; until = began + 5f; Debug.Log("[Luminar] Speed report: watching for five seconds. Swing, block and look about now."); var I = ProfilerCategory.Internal; var R = ProfilerCategory.Render; var S = ProfilerCategory.Scripts;
        Add(watching, "whole frame, main thread", I, "Main Thread", true); Add(watching, "CPU, main thread working", R, "CPU Main Thread Frame Time", true); Add(watching, "CPU, sending the drawing", R, "CPU Render Thread Frame Time", true); Add(watching, "graphics card", R, "GPU Frame Time", true);
        Add(watching, "Unity's own windows", I, "EditorLoop", true); Add(watching, "waiting for the graphics card", R, "Gfx.WaitForPresentOnGfxThread", true); Add(watching, "all Update scripts", S, "BehaviourUpdate", true); Add(watching, "all LateUpdate scripts", S, "LateBehaviourUpdate", true); Add(watching, "physics steps", ProfilerCategory.Physics, "Physics.Simulate", true); Add(watching, "words on screen (GUI)", ProfilerCategory.Gui, "GUI.Repaint", true); Add(watching, "memory tidying", ProfilerCategory.Memory, "GC.Collect", true);
        foreach (var n in new[] { "Batches Count", "SetPass Calls Count", "Draw Calls Count", "Triangles Count", "Vertices Count", "Shadow Casters Count" }) Add(watching, n, R, n, false);
        var kinds = new HashSet<System.Type>(); foreach (var b in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) if (b != null && b.GetType().Name.StartsWith("Luminar")) kinds.Add(b.GetType());
        foreach (var t in kinds) foreach (var m in new[] { "Update", "LateUpdate", "OnGUI" }) if (t.GetMethod(m, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public, null, System.Type.EmptyTypes, null) != null) { int had = scripts.Count; Add(scripts, $"{t.Name}.{m}", S, $"{t.Name}.{m}() [Invoke]", true); foreach (var form in new[] { "Assembly-CSharp.dll!::{0}.{1}() [Invoke]", "Assembly-CSharp.dll!{0}.{1}() [Invoke]", "{0}.{1}()" }) if (scripts.Count == had) Add(scripts, $"{t.Name}.{m}", S, string.Format(form, t.Name, m), true); }
    }
    static double Mean(ProfilerRecorder r) { int n = r.Count; if (n == 0) return 0; double s = 0; for (int i = 0; i < n; i++) s += r.GetSample(i).Value; return s / n; }
    static double Most(ProfilerRecorder r) { double m = 0; for (int i = 0; i < r.Count; i++) m = System.Math.Max(m, r.GetSample(i).Value); return m; }
    void End()
    {
        float fps = frames / Mathf.Max(0.01f, Time.unscaledTime - began); var s = new StringBuilder();
        s.AppendLine($"[Luminar] SPEED REPORT: {fps:0.0} frames a second, drawing: {LuminarSmoothness.Levels[LuminarSmoothness.Now].name}, {Screen.width} x {Screen.height}");
        s.AppendLine($"Graphics: {SystemInfo.graphicsDeviceName} · {SystemInfo.graphicsDeviceType} · {SystemInfo.graphicsMemorySize} MB"); s.AppendLine($"Processor: {SystemInfo.processorType} · {SystemInfo.processorCount} threads · {SystemInfo.systemMemorySize} MB memory");
        foreach (var w in watching) { double v = Mean(w.r); if (v > 0) s.AppendLine(w.time ? $"{v / 1e6:0.0} ms (worst {Most(w.r) / 1e6:0.0})  {w.what}" : $"{v:N0}  {w.what}"); }
        var top = scripts.Select(w => (w.what, ms: Mean(w.r) / 1e6, top: Most(w.r) / 1e6)).Where(x => x.top > 0.3).OrderByDescending(x => x.ms + x.top * 0.25).Take(8).ToList(); if (top.Count > 0) s.AppendLine("The game's own slowest: " + string.Join(", ", top.Select(x => $"{x.what} {x.ms:0.0} ms (worst {x.top:0.0})")));
        string soft = SystemInfo.graphicsDeviceName.ToLowerInvariant(); if (soft.Contains("llvmpipe") || soft.Contains("lavapipe") || soft.Contains("swiftshader") || soft.Contains("softpipe")) s.AppendLine("NOTE: the graphics card isn't being used at all: the processor is doing its work. That's a driver to put right, not the game.");
        Clear(); Debug.Log(s.ToString());
    }
}
