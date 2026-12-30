using System.Collections.Generic;
using UnityEngine;

// a bronze mirror on a turning yoke, or the empty bracket where one was prised out
public sealed class LuminarSunMirror : MonoBehaviour
{
    public int gx, gy;
    public int start;                      // 0 or 1: the slant it stands at until turned
    public bool empty;                     // the bracket: needs the Sun Mirror set in it
    public string dungeon = "cata4";
    public Transform yoke;                 // turns to the slant
    public GameObject glass;               // hidden while the bracket is empty
    public Renderer sheen;                 // brightens while the light is on it
    [HideInInspector] public LuminarSunBeam beam;
    static bool setTold;
    int placed = -1;                       // the bracket, this visit
    float ang = float.NaN;

    string Key => dungeon + ":mirror:" + gx + "," + gy + ":";
    public int State
    {
        get
        {
            if (empty) return placed;
            if (LuminarStory.Flags.Contains(Key + "1")) return 1;
            if (LuminarStory.Flags.Contains(Key + "0")) return 0;
            return start;
        }
    }
    public string Prompt => empty ? (placed >= 0 ? "Turn the Sun Mirror" : LuminarDungeon.HasTool("mirror") ? "Set the Sun Mirror in the bracket" : "Look at an empty mirror-bracket") : "Turn the mirror";

    public void Use(LuminarInteractor actor)
    {
        if (empty)
        {
            if (placed >= 0) placed = 1 - placed;
            else if (!LuminarDungeon.HasTool("mirror"))
            {
                actor.Say("An empty mirror-bracket", new[] { "A bronze stand like the others, its yoke empty. The mirror that hung in it has been prised out: you can see the chisel-marks.", "The light goes straight past it now." });
                return;
            }
            else
            {
                placed = start;
                LuminarJournal.Toast(setTold ? "You set the Sun Mirror in the bracket." : "You set the Sun Mirror in the empty bracket. It fits as if it were made for it. Turn it to send the light where you will. (It comes away with you when you go.)");
                setTold = true;
            }
        }
        else
        {
            int now = 1 - State;
            LuminarStory.Flags.Remove(Key + (1 - now));
            LuminarStory.SetFlag(Key + now);
        }
        if (beam != null) beam.Poke();
    }

    public void Sheen(bool lit)
    {
        int o = State;
        if (glass != null && glass.activeSelf != (o >= 0)) glass.SetActive(o >= 0);
        if (yoke != null && o >= 0)
        {
            float want = o == 0 ? 135f : 45f;
            ang = float.IsNaN(ang) ? want : Mathf.LerpAngle(ang, want, Mathf.Min(1f, Time.deltaTime * 7f));
            yoke.localRotation = Quaternion.Euler(0, ang, 0);
        }
        if (sheen != null) sheen.enabled = lit && o >= 0;
    }
}
