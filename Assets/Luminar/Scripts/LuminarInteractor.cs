using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(LuminarKnight))]
[DefaultExecutionOrder(-10)] // Process E/Y before the knight reads combat input.
public sealed class LuminarInteractor : MonoBehaviour
{
    public LuminarUsePoint[] points;
    public LayerMask walls;                 // Solid walls only; exclude actors and floor.
    public LuminarChapelEncounter chapel;

    LuminarKnight player;
    [NonSerialized] string[] lines, answers;   // (if Unity reloads the scripts in the middle of play it turns "none" into an empty list, unless told not to keep them)
    string speaker, question;
    int lineIndex;
    Action afterLines;
    Action<int> chooseAnswer;

    public bool ControlsLocked { get; private set; }
    public bool ExternalLock;               // set while something else carries the knight (the lift)
    public string Prompt { get; private set; }
    public string Panel { get; private set; }
    public string Speaker => lines != null ? speaker : null; public string[] Answers => answers; public int Leaning { get; private set; }   // who's speaking; what he may answer, and which he's on
    bool leant;

    void Awake() => player = GetComponent<LuminarKnight>();
    // places that come and go while playing (the hunt's: LuminarHuntSpot)
    public void AddPoint(LuminarUsePoint p) { int n = points == null ? 0 : points.Length; Array.Resize(ref points, n + 1); points[n] = p; }
    public void RemovePoint(LuminarUsePoint p) { if (points != null) points = Array.FindAll(points, q => q != p); }

    void Update()
    {
        Prompt = ""; Panel = "";
        if (lines != null && lineIndex >= lines.Length) { lines = null; afterLines = null; }   // nothing left to say: never hold him there
        if (answers != null && answers.Length == 0) { answers = null; chooseAnswer = null; }
        if (LuminarMenu.IsOpen) { ControlsLocked = true; return; }
        if (ExternalLock) { ControlsLocked = true; return; }
        bool modalAtStart = lines != null || answers != null;
        if (!player.Health.Alive) { ControlsLocked = false; return; }

        Keyboard k = Keyboard.current; Gamepad g = Gamepad.current;
        bool use = (k != null && k.eKey.wasPressedThisFrame) || (g != null && g.buttonNorth.wasPressedThisFrame);

        if (answers != null)
        {
            float s = g != null ? g.leftStick.ReadValue().y + g.dpad.ReadValue().y : 0f; int step = (!leant && s < -0.5f) || (k != null && (k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame)) ? 1 : (!leant && s > 0.5f) || (k != null && (k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame)) ? -1 : 0; leant = Mathf.Abs(s) > 0.5f;
            if (step != 0) { Leaning = (Leaning + step + answers.Length) % answers.Length; LuminarSounds.Play("blip", 1.3f); }
            int pick = ReadChoice(k); if (use || (k != null && k.enterKey.wasPressedThisFrame) || (g != null && g.buttonSouth.wasPressedThisFrame)) pick = Leaning;
            if (pick >= 0 && pick < answers.Length)
            {
                var callback = chooseAnswer;
                answers = null; chooseAnswer = null;
                callback?.Invoke(pick);
            }
        }
        else if (lines != null)
        {
            if (use) LuminarSounds.Play("blip", 1.5f);
            if (use && ++lineIndex >= lines.Length)
            {
                var callback = afterLines;
                lines = null; afterLines = null;
                callback?.Invoke();
            }
        }
        else if (player.Carrying)
        {
            // hands full: E puts it where it goes (a socket, a pen, a brazier) if one's at hand, else sets it down;
            // the strike button throws (in LuminarKnight)
            var spot = Nearest(handsFull: true);
            var held = player.Carried;
            string throwHint = held.heavy || held.noThrow ? "" : " · J / X Throw";
            if (spot != null) { if (use) spot.Use(this); else Prompt = "E / Y " + spot.Prompt + throwHint; }
            else if ((spot = Nearest(p => p.action == LuminarUsePoint.ActionKind.Unlock || p.action == LuminarUsePoint.ActionKind.Open)) != null) { if (use) spot.Use(this); else Prompt = "E / Y " + spot.Prompt + throwHint; }   // a locked door or a chest: he manages it with his hands full
            else if (use) player.SetDown();
            else Prompt = "E / Y Set down" + throwHint;
        }
        else if (chapel == null || !chapel.InFight)
        {
            bool sat = player.Move == LuminarKnight.Moves.Sit || player.Move == LuminarKnight.Moves.Lie;   // no asking him to sit down when he's sat: E gets him up, unless there's someone to talk to
            var point = sat ? Nearest(p => p.action == LuminarUsePoint.ActionKind.Talk) : Nearest();
            if (sat && point == null && use) player.GetUp();
            if (point != null)
            {
                if (use) point.Use(this);
                if (point.Visible) Prompt = "E / Y " + point.Prompt;
            }
        }

        else if (chapel.RaisePrompt != null) { if (use) chapel.Raise(); else Prompt = "E / Y " + chapel.RaisePrompt; }   // the Imp on the wall by a candle

        // Keep input locked for the frame that dismissed a panel too.
        ControlsLocked = modalAtStart || lines != null || answers != null;
        if (lines != null)
        {
            Panel = speaker + "\n" + lines[lineIndex];
            Prompt = "E / Y " + (lineIndex == lines.Length - 1 ? "Continue" : "Next line");
        }
        else if (answers != null)
        {
            Panel = question;
            for (int i = 0; i < answers.Length; i++) Panel += $"\n{i + 1}: {answers[i]}";
            Prompt = "E / Y Choose";
        }
    }

    public void Say(string who, string[] text, Action then = null)
    {
        if (text == null || text.Length == 0) { then?.Invoke(); return; }
        speaker = who; lines = text; lineIndex = 0; afterLines = then;
        ControlsLocked = true;
    }

    public void Ask(string title, string[] options, Action<int> pick)
    {
        if (options == null || options.Length == 0 || options.Length > 4) return;
        question = title; answers = options; chooseAnswer = pick; Leaning = 0; leant = true;
        ControlsLocked = true;
    }

    LuminarUsePoint Nearest(bool handsFull = false) => Nearest(p => p.HandsFull == handsFull);
    LuminarUsePoint Nearest(Predicate<LuminarUsePoint> wanted)
    {
        LuminarUsePoint best = null;
        float distance = float.PositiveInfinity;
        if (points == null) return best;
        foreach (var p in points)
        {
            if (p == null || !p.Visible || !wanted(p)) continue;
            Vector3 delta = p.transform.position - transform.position;
            float height = Mathf.Abs(delta.y);
            delta.y = 0f;
            float sq = delta.sqrMagnitude;
            if (height > 1.1f * LuminarScale.Tile || sq > p.reach * p.reach || sq >= distance) continue;
            Vector3 lift = Vector3.up * 0.8f;
            if (Physics.Linecast(transform.position + lift, p.transform.position + lift, walls, QueryTriggerInteraction.Ignore)) continue;
            best = p; distance = sq;
        }
        return best;
    }

    static int ReadChoice(Keyboard k)
    {
        if ((k != null && k.digit1Key.wasPressedThisFrame)) return 0;
        if ((k != null && k.digit2Key.wasPressedThisFrame)) return 1;
        if ((k != null && k.digit3Key.wasPressedThisFrame)) return 2;
        if ((k != null && k.digit4Key.wasPressedThisFrame)) return 3;
        return -1;
    }
}
