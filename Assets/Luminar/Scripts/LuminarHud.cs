using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class LuminarHud : MonoBehaviour
{
    public LuminarKnight player;
    public LuminarInteractor interactions;
    public LuminarChapelEncounter chapel;
    public TMP_Text playerText, bossText, promptText, panelText, statusText;
    public Image playerFill, bossFill;   // Image Type: Filled, Fill Method: Horizontal.
    public GameObject bossGroup;         // Child of Canvas with bossText, bossFill and its background.
    public TMP_Text questTitle, questStep;   // the story's current quest (LuminarStory), when there is one

    // scenes built before had the prompt on the same line as his health, gold and XP: up clear of it
    void Start() { if (promptText != null && promptText.rectTransform.anchoredPosition.y < 90f) promptText.rectTransform.anchoredPosition = new Vector2(promptText.rectTransform.anchoredPosition.x, 96f); }

    void LateUpdate()
    {
        if (player == null || player.Health == null) return;
        LuminarHealth hp = player.Health;
        Write(playerText, $"Knight Lv {player.level}: {hp.HP} / {hp.maxHP}   Potions {player.potions} (Q / RB)   Gold {player.gold}   XP {player.xp} / {LuminarProgress.XpNext(player.level)}");
        var step = LuminarStory.CurrentStep;
        if (step != null) { Write(questTitle, LuminarStory.CurrentTitle); Write(questStep, step.text); }
        Fill(playerFill, hp);

        bool showBoss = chapel != null && chapel.CanTarget;
        SetVisible(bossGroup, showBoss);
        if (showBoss)
        {
            Write(bossText, $"{chapel.BossName} | Phase {chapel.Phase}");
            Fill(bossFill, chapel.guardianHealth);
        }

        string prompt = hp.Alive && interactions != null ? interactions.Prompt : "";
        string panel = hp.Alive && interactions != null ? interactions.Panel : "";
        Write(promptText, prompt);
        Write(panelText, panel);
        string status = !hp.Alive ? ""
                      : !string.IsNullOrEmpty(panel) ? ""
                      : Time.time < LuminarJournal.ToastUntil ? LuminarJournal.ToastText
                      : chapel == null ? player.Feedback : chapel.Status;
        Write(statusText, status);
    }

    static void Write(TMP_Text target, string text) { if (target != null && target.text != text) target.text = text; }
    static void Fill(Image image, LuminarHealth hp) { if (image != null) image.fillAmount = Mathf.Clamp01((float)hp.HP / Mathf.Max(1, hp.maxHP)); }
    static void SetVisible(GameObject group, bool shown) { if (group != null && group.activeSelf != shown) group.SetActive(shown); }
}
