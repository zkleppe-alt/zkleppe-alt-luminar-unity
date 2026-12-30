using UnityEngine;

// The chair by the brothers' fire: he sits, his strength comes back, and the game is kept here. The first time, a verse.
public sealed class LuminarFireside : MonoBehaviour, ILuminarTalk
{
    public Transform seat; public float yaw;
    public string flag = "cata0:fireside";
    [TextArea] public string[] first, again;

    public void Talk(LuminarInteractor actor)
    {
        var knight = actor.GetComponent<LuminarKnight>(); if (knight == null || knight.Move != LuminarKnight.Moves.Free) return;
        bool new9 = !LuminarStory.Flags.Contains(flag); if (new9) LuminarStory.SetFlag(flag); knight.Health.RestoreFull(); if (LuminarGame.Current != null) LuminarGame.Current.Rested(knight); if (LuminarGame.Current != null) LuminarGame.Current.Save();   // (kept as he stands before it, not in the seat)
        knight.SitOn(seat.position, yaw, false); LuminarHuntSound.Play("fire", 0.5f); LuminarJournal.Toast("Rested: health restored, and your place is kept."); actor.Say("By the fire", new9 ? first : again);
    }
}
