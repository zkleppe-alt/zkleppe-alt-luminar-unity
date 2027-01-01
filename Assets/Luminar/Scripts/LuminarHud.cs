using TMPro;
using UnityEngine;
using UnityEngine.UI;
using GUI = LuminarUi;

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

    string who, prompt, status, boss, hints; Canvas canvas; TMP_Text hintText;
    void LateUpdate()
    {
        if (player == null || player.Health == null) return;
        LuminarHealth hp = player.Health;
        who = $"Level {player.level}   ·   Health {hp.HP} / {hp.maxHP}   ·   Draughts {player.potions} ({(GUI.UsingPad ? "RB" : "Q")})   ·   Gold {player.gold}   ·   Experience {player.xp} / {LuminarProgress.XpNext(player.level)}";
        var step = LuminarStory.CurrentStep;
        if (step != null) { Write(questTitle, LuminarStory.CurrentTitle); Write(questStep, step.text); }
        Fill(playerFill, hp);

        bool showBoss = chapel != null && chapel.CanTarget;
        SetVisible(bossGroup, showBoss); boss = showBoss ? $"{chapel.BossName}   ·   Phase {chapel.Phase}" : "";
        if (showBoss) Fill(bossFill, chapel.guardianHealth);

        prompt = hp.Alive && interactions != null ? interactions.Prompt : ""; bool talking = hp.Alive && interactions != null && !string.IsNullOrEmpty(interactions.Panel);
        status = !hp.Alive || talking ? "" : Time.time < LuminarJournal.ToastUntil ? LuminarJournal.ToastText : chapel == null ? player.Feedback : chapel.Status;
        // the words themselves are drawn below, on boxes of their own: the thin ones built with the scene stay empty
        Write(playerText, ""); Write(bossText, ""); Write(promptText, ""); Write(panelText, ""); Write(statusText, "");
        if (canvas == null) { canvas = GetComponentInParent<Canvas>(); foreach (var t in GetComponentsInChildren<TMP_Text>(true)) if (t.name == "Controller Hints") hintText = t; if (hintText != null) Write(hintText, ""); }
    }

    // ---------- what's said and asked ----------
    static GUIStyle say, name9, ask, row, small; static readonly Color Ink = new Color(0.98f, 0.95f, 0.87f), Gold = new Color(1f, 0.82f, 0.42f);
    static void Styles()
    {
        if (say != null) return; GUIStyle S(int size, TextAnchor a, Color c, bool bold) { var g = new GUIStyle(GUI.skin.label) { fontSize = size, alignment = a, wordWrap = true, richText = true, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal }; g.normal.textColor = c; return g; }
        say = S(28, TextAnchor.UpperLeft, Ink, false); name9 = S(28, TextAnchor.MiddleLeft, Gold, true); ask = S(26, TextAnchor.MiddleLeft, Ink, false); row = S(26, TextAnchor.MiddleCenter, Ink, false); small = S(20, TextAnchor.MiddleLeft, Ink, false);
    }
    static void Block(Rect r, Color c) { var k = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = k; }
    // "E / Y Talk" is a key to press and what it does: the key as a cap, the one that's in his hands
    static string Keys(string s) => s.Replace("E / Y", GUI.UsingPad ? "Y" : "E").Replace("J / X", GUI.UsingPad ? "X" : "J").Replace("K / LB", GUI.UsingPad ? "LB" : "K").Replace("Q / RB", GUI.UsingPad ? "RB" : "Q");
    static void Cap(Rect r, string key) { Block(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), new Color(0.30f, 0.20f, 0.08f)); Block(r, new Color(1f, 0.84f, 0.45f)); var ink = row.normal.textColor; row.normal.textColor = new Color(0.13f, 0.08f, 0.02f); row.fontStyle = FontStyle.Bold; GUI.Label(r, key, row); row.fontStyle = FontStyle.Normal; row.normal.textColor = ink; }
    static float Wide(GUIStyle st, string s) => GUI.Wide(st, s);

    void OnGUI()
    {
        if (player == null || Event.current.type != EventType.Repaint || LuminarMenu.IsOpen || (canvas != null && !canvas.isActiveAndEnabled)) return; Styles();
        GUI.depth = 20; var keep = GUI.matrix; float s = Screen.height / 1080f, W = Screen.width / s; GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f)); bool low = playerText == null || playerText.rectTransform.anchorMin.y < 0.5f;
        if (!string.IsNullOrEmpty(who)) GUI.Label(low ? new Rect(140f, 1002f, 1000f, 40f) : new Rect(50f, 76f, 1000f, 40f), who, small);
        if (!string.IsNullOrEmpty(boss)) GUI.Label(new Rect(W / 2f - 400f, 80f, 800f, 44f), boss, row);
        if (!string.IsNullOrEmpty(status)) GUI.Label(new Rect(W / 2f - 520f, 122f, 1040f, 84f), Keys(status), row);
        if (hintText != null && LuminarShip.Aboard == null) Draw(W);
        string panel = player.Health.Alive && interactions != null ? interactions.Panel : ""; if (!string.IsNullOrEmpty(panel)) Talk(W, panel);
        else if (!string.IsNullOrEmpty(prompt)) Press(W / 2f, 940f, prompt);
        GUI.matrix = keep;
    }
    static void Press(float cx, float y, string words)
    {
        words = Keys(words); int cut = words.IndexOf(' '); string key = cut > 0 && cut < 3 ? words.Substring(0, cut) : ""; if (key != "") words = words.Substring(cut + 1); float w = Wide(row, words) + 8f, all = w + (key != "" ? 62f : 0f), x = cx - all / 2f;
        GUI.Plate(new Rect(x - 18f, y, all + 36f, 58f), 0.82f); GUI.Back(new Rect(x - 18f, y, all + 36f, 58f)); if (key != "") { Cap(new Rect(x, y + 9f, 46f, 40f), key); x += 62f; } GUI.Label(new Rect(x, y, w, 58f), words, row);
    }
    void Talk(float W, string panel)
    {
        var answers = interactions.Answers; string speaker = interactions.Speaker, words; if (answers != null) { int end = panel.Length; for (int i = 0; i < answers.Length; i++) end -= $"\n{i + 1}: {answers[i]}".Length; words = panel.Substring(0, Mathf.Max(0, end)); } else words = string.IsNullOrEmpty(speaker) ? panel.TrimStart('\n') : panel.Substring(Mathf.Min(panel.Length, speaker.Length + 1));
        float w = Mathf.Min(1240f, W - 120f), inner = w - 80f, th = GUI.Tall(say, words, inner), rowH = 0f; if (answers != null) foreach (var a in answers) rowH += Mathf.Max(54f, GUI.Tall(ask, a, inner - 80f) + 16f) + 8f;
        bool named = !string.IsNullOrEmpty(speaker); float h = 28f + (named ? 48f : 0f) + th + 24f + (answers != null ? rowH : 46f), x = (W - w) / 2f, y = 950f - h; var box = new Rect(x, y, w, h);
        Block(new Rect(x - 3f, y - 3f, w + 6f, h + 6f), new Color(0.80f, 0.62f, 0.28f, 0.95f)); Block(box, new Color(0.075f, 0.06f, 0.05f, 0.97f)); y += 22f; if (named) { GUI.Label(new Rect(x + 40f, y, inner, 42f), speaker, name9); y += 48f; }
        GUI.Label(new Rect(x + 40f, y, inner, th), words, say); y += th + 18f;
        if (answers == null) { string next = Keys(prompt ?? ""); int cut = next.IndexOf(' '); if (cut > 0) { string to = next.Substring(cut + 1); float nw = Wide(small, to) + 8f; Cap(new Rect(box.xMax - 40f - nw - 52f, y, 42f, 36f), next.Substring(0, cut)); GUI.Label(new Rect(box.xMax - 40f - nw, y, nw, 36f), to, small); } return; }
        for (int i = 0; i < answers.Length; i++)
        {
            float ah = Mathf.Max(54f, GUI.Tall(ask, answers[i], inner - 80f) + 16f); var r = new Rect(x + 40f, y, inner, ah); bool on = i == interactions.Leaning; Block(r, on ? new Color(0.42f, 0.30f, 0.12f) : new Color(0.17f, 0.14f, 0.11f)); if (on) Block(new Rect(r.x, r.y, 7f, r.height), Gold);
            if (on && GUI.UsingPad) Cap(new Rect(r.x + 18f, r.center.y - 18f, 40f, 36f), "A"); else if (!GUI.UsingPad) Cap(new Rect(r.x + 18f, r.center.y - 18f, 40f, 36f), (i + 1).ToString()); GUI.Label(new Rect(r.x + 74f, r.y, inner - 84f, ah), answers[i], ask); y += ah + 8f;
        }
    }
    // the keys, small, in the corner
    static readonly string[,] Hints = { { "Strike", "X", "J" }, { "Guard", "LB", "K" }, { "Roll", "B", "C" }, { "Focus", "LT", "R" }, { "Use", "Y", "E" }, { "Sprint", "L3", "V" }, { "Menu", "Start", "I" } };
    static void Draw(float W)
    {
        int n = Hints.GetLength(0); var r = new Rect(W - 216f, 1046f - n * 29f - 12f, 190f, n * 29f + 12f); GUI.Plate(r, 0.55f); GUI.Back(r); for (int i = 0; i < n; i++) { float y = r.y + 6f + i * 29f; GUI.Label(new Rect(r.x + 16f, y, 92f, 29f), Hints[i, 0], small); var c = small.normal.textColor; small.normal.textColor = Gold; small.alignment = TextAnchor.MiddleRight; GUI.Label(new Rect(r.x + 100f, y, 76f, 29f), Hints[i, GUI.UsingPad ? 1 : 2], small); small.alignment = TextAnchor.MiddleLeft; small.normal.textColor = c; }
    }

    static void Write(TMP_Text target, string text) { if (target != null && target.text != text) target.text = text; }
    static void Fill(Image image, LuminarHealth hp) { if (image != null) image.fillAmount = Mathf.Clamp01((float)hp.HP / Mathf.Max(1, hp.maxHP)); }
    static void SetVisible(GameObject group, bool shown) { if (group != null && group.activeSelf != shown) group.SetActive(shown); }
}
