using UnityEngine;

// A ship from over the sea (Stormgate's Envoys' Pier, Zak Dec 2026: "some foreign dignitaries sailing in and out on
// occasion"). It waits out of sight beyond the horizon, sails in along its course to the pier, lies there a while with its
// envoys standing on the pier, then sails out again; next time it is another realm's ship, with its own colours and its
// own lords. While it lies at the pier its deck can be walked like any other ship's.
public sealed class LuminarVoyage : MonoBehaviour
{
    [System.Serializable] public class Embassy
    {
        public string name;               // the ship ("The Ophir Queen")
        public Color sail = Color.white, flag = Color.red;
        public string envoy;              // who stands on the pier
        [TextArea] public string[] lines;
    }
    public Transform ship;                // the hull and all on it (moved along the course)
    public Vector3[] course;              // from far out at sea to the berth (world points, sea level)
    public float speed = 5f;              // metres a second under sail
    public float atSea = 240f, atBerth = 300f;   // seconds away, seconds at the pier
    public Embassy[] embassies;
    public Renderer[] sails, flags;
    public GameObject party;              // the envoys on the pier (shown only while she's in)
    public LuminarUsePoint envoyTalk;
    public LuminarPlace place;            // her name on the HUD as you come near
    [TextArea] public string arriveNote = "A sail comes in round the East Mole: a ship from over the sea, flying strange colours.";

    enum Leg { Away, In, Berthed, Out }
    Leg leg = Leg.Away; float t, along; LuminarKnight knight; int visit; float len; MaterialPropertyBlock mpb;
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    void Start()
    {
        mpb = new MaterialPropertyBlock(); knight = FindFirstObjectByType<LuminarKnight>();
        len = 0f; for (int i = 1; i < course.Length; i++) len += Vector3.Distance(course[i - 1], course[i]);
        // the first time you come, she's already in: a welcome
        leg = Leg.Berthed; t = atBerth * 0.6f; along = len; Dress(); Place();
    }

    Vector3 At(float d, out Vector3 dir)
    {
        dir = Vector3.forward;
        for (int i = 1; i < course.Length; i++)
        {
            float s = Vector3.Distance(course[i - 1], course[i]);
            dir = (course[i] - course[i - 1]).normalized;
            if (d <= s) return Vector3.Lerp(course[i - 1], course[i], d / Mathf.Max(0.01f, s));
            d -= s;
        }
        return course[course.Length - 1];
    }

    void Place()
    {
        if (ship == null || course == null || course.Length < 2) return;
        Vector3 p = At(Mathf.Clamp(along, 0f, len), out Vector3 dir);
        ship.position = p;
        if (dir.sqrMagnitude > 0.01f) ship.rotation = Quaternion.LookRotation(leg == Leg.Out ? -dir : dir);
        ship.gameObject.SetActive(leg != Leg.Away);
        if (party != null) party.SetActive(leg == Leg.Berthed);
    }

    void Dress()
    {
        if (embassies == null || embassies.Length == 0) return;
        var e = embassies[visit % embassies.Length];
        if (sails != null) foreach (var r in sails) if (r != null) { r.GetPropertyBlock(mpb); mpb.SetColor(BaseColor, e.sail); r.SetPropertyBlock(mpb); }
        if (flags != null) foreach (var r in flags) if (r != null) { r.GetPropertyBlock(mpb); mpb.SetColor(BaseColor, e.flag); r.SetPropertyBlock(mpb); }
        if (envoyTalk != null) { envoyTalk.label = e.envoy; envoyTalk.lines = e.lines; }
        if (place != null) place.placeName = e.name;
    }

    void Update()
    {
        if (ship == null || course == null || course.Length < 2) return;
        float dt = Time.deltaTime;
        switch (leg)
        {
            case Leg.Away:
                t -= dt;
                if (t <= 0f) { visit++; Dress(); leg = Leg.In; along = 0f; LuminarJournal.Toast(arriveNote); }
                break;
            case Leg.In:
                along += speed * Mathf.Lerp(0.35f, 1f, Mathf.Clamp01((len - along) / 30f)) * dt;   // she slows as she comes alongside
                if (along >= len) { along = len; leg = Leg.Berthed; t = atBerth; }
                break;
            case Leg.Berthed:
                t -= dt;
                if (t <= 0f && (knight == null || (knight.transform.position - ship.position).sqrMagnitude > 18f * 18f)) leg = Leg.Out;   // not while you're aboard
                break;
            case Leg.Out:
                along -= speed * Mathf.Lerp(0.35f, 1f, Mathf.Clamp01((len - along) / 30f)) * dt;
                if (along <= 0f) { along = 0f; leg = Leg.Away; t = atSea; }
                break;
        }
        Place();
    }
}
