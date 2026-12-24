using UnityEngine;

// The general, held on the sanctum's wall (the 2D game, Dec 2026: "the bodies of the generals on display: whether hanging up
// by chains or vines, frozen to the wall. When you beat the boss chains break, ice melts, vines wither and snap, dropping
// the lifeless body to the floor, which then illuminates and becomes alive again.")
// Put on the encounter's chainedGeneral: its child with a LuminarRig is the body; every other renderer under it is what
// holds him. While held he is grey and still. When the guardian falls (LuminarChapelEncounter.Defeated calls Begin) the
// binding strains and comes apart in two goes (chains snap and drop, ice melts away, roots and vines wither and fall),
// he drops to the floor and lies there, the light comes down on him and the colour comes back, he kneels, and he stands;
// then the freed general takes his place. The 2D game's timings (SN_FALL): strain, one, two, drop, down, light, kneel,
// stand, end.
public sealed class LuminarGeneralFall : MonoBehaviour
{
    public Light glow;                         // the light that comes down on him (made here if not given)
    public float floorY = float.NaN;           // where he lands (found by a ray down if not given)
    const float STRAIN = 0.6f, ONE = 0.85f, TWO = 1.25f, DROP = 1.5f, DOWN = 1.9f, LIGHT = 2.9f, KNEEL = 4.2f, STAND = 4.9f, END = 5.6f;

    Transform body; LuminarRig rig; Renderer[] bodyR; Renderer[] ties; Vector3[] tieScale; Vector3 hang, land;
    MaterialPropertyBlock grey; static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    GameObject freed; float t = -1f; bool[] gone;

    void Awake()
    {
        rig = GetComponentInChildren<LuminarRig>(true);
        body = rig != null ? rig.transform : null;
        bodyR = body != null ? body.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
        var all = GetComponentsInChildren<Renderer>(true);
        ties = System.Array.FindAll(all, r => body == null || !r.transform.IsChildOf(body));
        tieScale = new Vector3[ties.Length]; for (int i = 0; i < ties.Length; i++) tieScale[i] = ties[i].transform.localScale;
        gone = new bool[ties.Length];
        grey = new MaterialPropertyBlock();
        if (body != null)
        {
            hang = body.position;
            Vector3 fwd = body.forward; fwd.y = 0f; fwd = fwd.sqrMagnitude > 0.01f ? fwd.normalized : Vector3.back;
            land = hang + fwd * 2.4f;   // he comes down off the wall and lies on the floor before the altar, toward the nave
            if (float.IsNaN(floorY))
            {
                floorY = hang.y - 4f;
                foreach (var hit in Physics.RaycastAll(new Vector3(land.x, hang.y + 0.5f, land.z), Vector3.down, 20f, ~0, QueryTriggerInteraction.Ignore))
                    if (!hit.collider.transform.IsChildOf(transform) && (floorY == hang.y - 4f || hit.point.y > floorY)) floorY = hit.point.y;
            }
            land.y = floorY;
        }
        Grey(1f);
        if (rig != null) rig.enabled = false;   // still, while he hangs
    }

    // lifeless: the colour drained out of him (a, 1 grey to 0 himself)
    void Grey(float a)
    {
        foreach (var r in bodyR)
        {
            if (r == null) continue;
            if (a <= 0.001f) { r.SetPropertyBlock(null); continue; }
            var m = r.sharedMaterial; Color c = m != null && m.HasProperty(BaseColor) ? m.GetColor(BaseColor) : Color.white;
            float g = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
            grey.Clear(); grey.SetColor(BaseColor, Color.Lerp(c, new Color(g * 0.8f, g * 0.82f, g * 0.88f), a)); r.SetPropertyBlock(grey);
        }
    }

    public void Begin(GameObject freedGeneral)
    {
        freed = freedGeneral;
        if (freed != null) freed.SetActive(false);
        gameObject.SetActive(true);
        t = 0f;
        if (glow == null && body != null)
        {
            glow = new GameObject("The Light that comes down on him").AddComponent<Light>(); glow.transform.SetParent(transform, false);
            glow.type = LightType.Spot; glow.spotAngle = 35f; glow.range = 12f; glow.color = new Color(1f, 0.95f, 0.82f); glow.intensity = 0f;
            glow.transform.SetPositionAndRotation(land + Vector3.up * 7f, Quaternion.Euler(90, 0, 0));
        }
    }

    bool Kind(Renderer r, params string[] words) { string n = r.name; foreach (var w in words) if (n.IndexOf(w, System.StringComparison.OrdinalIgnoreCase) >= 0) return true; return false; }

    void Update()
    {
        if (t < 0f || body == null) return;
        t += Time.deltaTime;
        // the strain: he shudders on the wall
        if (t < DROP) body.position = hang + new Vector3(Mathf.Sin(t * 47f), 0, Mathf.Cos(t * 39f)) * 0.03f * Mathf.Clamp01(t / STRAIN);
        // what held him comes apart, half at ONE and the rest at TWO
        for (int i = 0; i < ties.Length; i++)
        {
            var r = ties[i]; if (r == null || gone[i]) continue;
            float at = (i % 2 == 0) ? ONE : TWO, k = Mathf.Clamp01((t - at) / 0.6f);
            if (t < at - 0.25f) continue;
            if (Kind(r, "ice", "frost")) { r.transform.localScale = Vector3.Lerp(tieScale[i], tieScale[i] * 0.05f, Mathf.Clamp01((t - ONE) / (TWO - ONE + 0.6f))); if (t > TWO + 0.6f) { r.gameObject.SetActive(false); gone[i] = true; } }   // the ice melts
            else if (Kind(r, "root", "vine", "net", "rope", "straw", "strap", "scroll"))   // withers, and snaps, and drops
            {
                r.transform.localScale = new Vector3(tieScale[i].x * (1f - 0.6f * k), tieScale[i].y, tieScale[i].z * (1f - 0.6f * k));
                if (k > 0.5f) r.transform.position += Vector3.down * 6f * Time.deltaTime * (k - 0.5f) * 2f;
                if (k >= 1f) { r.gameObject.SetActive(false); gone[i] = true; }
            }
            else   // a chain snaps and falls
            {
                if (t >= at) r.transform.position += Vector3.down * 9f * Time.deltaTime * (t - at + 0.2f);
                if (t > at + 0.7f) { r.gameObject.SetActive(false); gone[i] = true; }
            }
        }
        // he drops, and lies still
        if (t >= DROP && t < DOWN)
        {
            float k = (t - DROP) / (DOWN - DROP);
            body.position = Vector3.Lerp(hang, land, k * k);
        }
        else if (t >= DOWN && rig != null && !rig.enabled)
        {
            body.position = land; rig.enabled = true; rig.pose = LuminarRig.Pose.Lie;
        }
        // the light comes down on him, and the colour comes back
        if (glow != null) glow.intensity = t < LIGHT - 0.6f ? 0f : Mathf.Min(4f, (t - (LIGHT - 0.6f)) * 4f) * (t > END - 0.4f ? Mathf.Clamp01((END - t) / 0.4f) : 1f);
        if (t >= LIGHT - 0.6f) Grey(Mathf.Clamp01(1f - (t - (LIGHT - 0.6f)) / 1.2f));
        // he kneels; he stands
        if (rig != null && t >= KNEEL && t < STAND) rig.pose = LuminarRig.Pose.SitGround;
        if (rig != null && t >= STAND) rig.pose = LuminarRig.Pose.Stand;
        if (t >= END)
        {
            t = -1f;
            if (freed != null) freed.SetActive(true);
            gameObject.SetActive(false);
        }
    }
}
