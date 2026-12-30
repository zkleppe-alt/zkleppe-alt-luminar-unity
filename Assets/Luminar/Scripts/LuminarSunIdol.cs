using System.Collections.Generic;
using UnityEngine;

// a gilded image of "the Teacher": hold the light on it and the gilt blisters and it comes down
public sealed class LuminarSunIdol : MonoBehaviour
{
    public int gx, gy;
    public string dungeon = "cata4";
    public GameObject figure, rubble;
    public Light glow;
    [HideInInspector] public LuminarSunBeam beam;
    static bool told;
    float t; Vector3 home; bool homeSet;

    public bool Gone => LuminarStory.Flags.Contains(dungeon + ":idol:" + gx + "," + gy) || (beam != null && beam.Clean);

    void Start() { Refresh(); }
    void Refresh() { bool g = Gone; if (figure != null) figure.SetActive(!g); if (rubble != null) rubble.SetActive(g); }

    public void Shine(bool on, float dt)
    {
        if (Gone) { if (figure != null && figure.activeSelf) Refresh(); return; }
        if (figure != null && !homeSet) { home = figure.transform.localPosition; homeSet = true; }
        t = on ? t + dt : Mathf.Max(0f, t - dt * 2f);
        if (glow != null) glow.intensity = t * 1.8f;
        if (figure != null) figure.transform.localPosition = home + new Vector3(Mathf.Sin(t * 60f) * 0.03f * t, 0, 0);
        if (t < 0.9f) return;
        t = 0f; if (glow != null) glow.intensity = 0f;
        if (figure != null) figure.transform.localPosition = home;
        LuminarStory.SetFlag(dungeon + ":idol:" + gx + "," + gy);
        Refresh();
        int left = 0; if (beam != null) foreach (var i in beam.idols) if (i != null && !i.Gone) left++;
        if (!told)
        {
            told = true;
            var k = LuminarKnight.Main; var who = k != null ? k.GetComponent<LuminarInteractor>() : null;
            var say = new[] { "The light holds on it, and the gilt blisters, and the plaster under it cracks right through, and the whole kindly figure comes down in a heap.", "It was hollow. They were all hollow.", "“That was the true Light, which lighteth every man that cometh into the world.” (John 1:9)" };
            if (who != null) who.Say("The image falls", say); else LuminarJournal.Toast(say[0]);
        }
        else LuminarJournal.Toast(left > 0 ? $"The image cracks and falls. {left} still standing." : "The image cracks and falls: the last of them.");
    }
}
