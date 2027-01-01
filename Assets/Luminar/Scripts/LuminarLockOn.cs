using UnityEngine;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// What he sees when his eyes are fixed on a foe, as in the phone's arena: four gold corners that close on it, and, whether he's fixed or not, an arrow at
// the edge of the screen when one that's out of sight is about to strike (gold: guard; red: roll).
public sealed class LuminarLockOn : MonoBehaviour
{
    Transform on; float t, tall = 1.8f, low; bool boss; Vector3 at; static Texture2D corners, edge; readonly float[] warn = new float[2]; readonly bool[] red = new bool[2]; LuminarKnight knight;
    void Awake() => knight = GetComponent<LuminarKnight>();
    public void Fix(Transform foe)
    {
        on = foe; t = 0f; if (foe == null) return; var c = foe.GetComponent<LuminarClaw>(); boss = c != null && c.Boss != null; tall = c != null ? c.Tall : 2.2f * Mathf.Max(0.8f, foe.localScale.y); low = boss ? 1.75f : tall * 0.52f; at = foe.position + Vector3.up * low;
    }
    void LateUpdate()
    {
        float dt = Time.deltaTime; t += dt; if (on != null) at = Vector3.Lerp(at, on.position + Vector3.up * low, Mathf.Min(1f, dt * 22f)); warn[0] = warn[1] = 0f; red[0] = red[1] = false; var cam = Camera.main; if (cam == null || knight == null || !knight.Health.Alive) return;
        foreach (var c in LuminarClaw.Live)
        {
            if (c == null || c.Health == null || !c.Health.Alive || !c.Threat) continue; Vector3 d = c.transform.position - knight.transform.position; if (d.sqrMagnitude > 144f || Mathf.Abs(d.y) > 3f) continue; Vector3 s = cam.WorldToScreenPoint(c.transform.position + Vector3.up); float x = s.x / Mathf.Max(1, Screen.width); if (s.z > 0f && x > 0.02f && x < 0.98f && s.y > 0f) continue;
            int i = Vector3.Dot(cam.transform.right, d) > 0f ? 1 : 0; warn[i] = Mathf.Max(warn[i], 0.45f + 0.55f * c.WindUp); red[i] |= c.RedBlow;
        }
    }
    static Texture2D Make(int n, System.Func<float, float, float> f) { var tx = new Texture2D(n, n, TextureFormat.RGBA32, false); for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) tx.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(f((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f)))); tx.Apply(false); return tx; }
    void OnGUI()
    {
        if (LuminarMenu.IsOpen || Event.current == null || Event.current.type != EventType.Repaint) return; var cam = Camera.main; if (cam == null || knight == null) return; var col = GUI.color; var keep = GUI.matrix;
        if (corners == null) corners = Make(128, (x, y) => { x = Mathf.Abs(x); y = Mathf.Abs(y); float a = Mathf.Max(Mathf.Abs(x - 0.80f) * (y < 0.36f ? 99f : 1f), y > 0.86f ? 1f : 0f), b = Mathf.Max(Mathf.Abs(y - 0.80f) * (x < 0.36f ? 99f : 1f), x > 0.86f ? 1f : 0f); return (0.075f - Mathf.Min(a, b)) / 0.02f; });
        if (edge == null) edge = Make(64, (x, y) => (0.62f - Mathf.Abs(y) - (x + 0.45f) * 0.62f) / 0.06f * (x > -0.45f ? 1f : 0f));
        if (on != null)
        {
            Vector3 p = cam.WorldToScreenPoint(at); if (p.z > 0.1f)
            {
                float u = Mathf.Clamp01(t / 0.18f), h = boss ? 2.3f : tall, px = Screen.height / (2f * p.z * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad * 0.5f)), size = Mathf.Clamp(h * px * (0.62f + 0.55f * (1f - u) * (1f - u)) * (1f + 0.03f * Mathf.Sin(Time.time * 4f)), 34f, Screen.height * 0.8f); var c = new Vector2(p.x, Screen.height - p.y);
                GUIUtility.RotateAroundPivot((1f - u) * 46f, c); GUI.color = new Color(0f, 0f, 0f, 0.35f * u); GUI.DrawTexture(new Rect(c.x - size / 2f + 2f, c.y - size / 2f + 2f, size, size), corners); GUI.color = new Color(1f, 0.85f, 0.38f, 0.35f + 0.6f * u); GUI.DrawTexture(new Rect(c.x - size / 2f, c.y - size / 2f, size, size), corners); GUI.matrix = keep;
            }
        }
        for (int i = 0; i < 2; i++) if (warn[i] > 0f) { float s = Screen.height * 0.11f, y = Screen.height * 0.46f; GUI.color = red[i] ? new Color(1f, 0.29f, 0.19f, warn[i]) : new Color(1f, 0.85f, 0.38f, warn[i]); var r = new Rect(i == 0 ? s * 0.25f : Screen.width - s * 1.25f, y, s, s); if (i == 0) GUIUtility.RotateAroundPivot(180f, r.center); GUI.DrawTexture(r, edge); GUI.matrix = keep; }
        GUI.color = col;
    }
}
