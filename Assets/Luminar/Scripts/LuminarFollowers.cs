using UnityEngine;

// The lost pilgrims (Joel, Hannah and Little Pip): ask them and they follow close behind you, each a few of your steps
// back, until you bring them out at the forest's south arch; then they thank you, pay you, and go on to Saltmere.
// If the game is left while they follow, they are back where you found them next time.
public sealed class LuminarFollowers : MonoBehaviour
{
    public Transform[] people;
    public Vector3 target;                // the south arch
    public float arriveWithin = 14f;
    public string leadFlag = "forest:pilgrims:lead", homeFlag = "forest:pilgrims:home";
    public int gold = 80;
    [TextArea] public string[] thanks;
    public string journal = "I found a family of pilgrims lost in the fog of the Forest of Disillusionment and led them out to the Saltmere road. Little Pip held his father's hand the whole way.";

    LuminarKnight knight; Vector3[] home; Vector3[] crumbs = new Vector3[48]; int count; bool following, done;

    void Start()
    {
        knight = FindFirstObjectByType<LuminarKnight>();
        home = new Vector3[people.Length];
        for (int i = 0; i < people.Length; i++) home[i] = people[i].position;
        done = LuminarStory.Flags.Contains(homeFlag);
        if (done) foreach (var p in people) p.gameObject.SetActive(false);
    }

    void Update()
    {
        if (!done && LuminarStory.Flags.Contains(homeFlag)) { done = true; foreach (var p in people) p.gameObject.SetActive(false); }   // (a save loaded after Start)
        if (done || knight == null) return;
        if (!following && LuminarStory.Flags.Contains(leadFlag)) { following = true; count = 0; }
        if (!following) return;
        Vector3 k = knight.transform.position;
        if (count == 0 || (k - crumbs[0]).sqrMagnitude > 0.36f)
        {
            for (int i = Mathf.Min(count, crumbs.Length - 1); i > 0; i--) crumbs[i] = crumbs[i - 1];
            crumbs[0] = k; count = Mathf.Min(count + 1, crumbs.Length);
        }
        Terrain t = Terrain.activeTerrain;
        for (int i = 0; i < people.Length; i++)
        {
            if (count == 0) break;
            Vector3 c = crumbs[Mathf.Min(count - 1, 3 + i * 3)];
            Vector3 p = people[i].position, d = c - p; d.y = 0;
            float dist = d.magnitude;
            if (dist > 0.35f)
            {
                float speed = dist > 6f ? 5.5f : 3.6f;
                p += d / dist * Mathf.Min(dist, speed * Time.deltaTime);
                people[i].rotation = Quaternion.Slerp(people[i].rotation, Quaternion.LookRotation(d), 1f - Mathf.Exp(-8f * Time.deltaTime));
            }
            if (dist > 40f) p = c;   // left far behind (a vault, the river): they catch up
            if (t != null) p.y = t.SampleHeight(p) + t.GetPosition().y;
            people[i].position = p;
        }
        Vector2 flat = new Vector2(k.x - target.x, k.z - target.z);
        if (flat.magnitude < arriveWithin) Arrive();
    }

    void Arrive()
    {
        done = true; following = false;
        LuminarStory.SetFlag(homeFlag);
        var interactor = knight.GetComponent<LuminarInteractor>();
        if (gold > 0) LuminarProgress.AddGold(knight, gold);
        LuminarJournal.Write("forest:pilgrims", "Forest of Disillusionment", journal);
        LuminarJournal.Toast($"The pilgrims are on the Saltmere road.  +{gold} gold");
        if (interactor != null) interactor.Say("Joel the pilgrim", thanks, () => { foreach (var p in people) p.gameObject.SetActive(false); });
        else foreach (var p in people) p.gameObject.SetActive(false);
        if (LuminarGame.Current != null) LuminarGame.Current.Save();
    }
}
