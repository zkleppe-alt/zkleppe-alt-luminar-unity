using UnityEngine;

// Stormgate's royal crypt: the storm-columns (the browser's V172 storm). Each throws its lightning straight across the
// hall until a wall or a pier stops it. Step into a bolt and it throws you back, hurt (never killed). With Ruth's shield
// raised (hold Guard) the bolt breaks on the shield and does not touch you, and it goes the way the shield faces: turn
// it to a copper rod, in line and in reach, and the rod takes the charge. Three rods charged turn the vault's lock (each
// rod is a switch). Once the cathedral is free the columns are quiet.
public sealed class LuminarStorm : MonoBehaviour
{
    [System.Serializable] public class Column { public Vector3 from; public Vector3 dir; public float length; public Transform bolt, glow; public Light light; }
    public Column[] columns;
    public LuminarStormRod[] rods;
    public string dungeon = "cata7", cleanFlag = "chapel:7";
    public Transform reflected;            // the bolt sent on from the shield (a thin box, stretched)
    public float halfWidth = 0.8f, reach = 21f;
    public int wallMask = ~0;
    [TextArea] public string zapNoShield = "The lightning throws you back! Nothing crosses a storm-column's bolt, not without a shield made for it.";
    [TextArea] public string zapShield = "The lightning throws you back! Raise Ruth's shield (hold Guard) and walk into it.";
    [TextArea] public string shieldTip = "The lightning breaks on Ruth's shield, and goes the way you turn it. Turn it to a copper rod.";

    LuminarKnight knight; CharacterController motor; Vector3 lastSafe; float zapT, flick; bool toldZap, toldShield;

    void Start() { knight = FindFirstObjectByType<LuminarKnight>(); if (knight != null) { motor = knight.GetComponent<CharacterController>(); lastSafe = knight.transform.position; } }

    bool Quiet => LuminarStory.Flags.Contains(cleanFlag);

    int InBolt(Vector3 p)
    {
        if (columns == null) return -1;
        for (int i = 0; i < columns.Length; i++)
        {
            var c = columns[i];
            Vector3 rel = p - c.from; float along = Vector3.Dot(rel, c.dir);
            if (along < 0.6f || along > c.length + 0.75f) continue;
            Vector3 side = rel - c.dir * along; side.y = 0;
            if (side.magnitude < halfWidth && rel.y < 2.2f && rel.y > -1.0f) return i;
        }
        return -1;
    }

    void Update()
    {
        bool quiet = Quiet; flick -= Time.deltaTime;
        if (columns != null && flick <= 0f)
        {
            flick = 0.07f;
            foreach (var c in columns)
            {
                if (c.bolt != null) { c.bolt.gameObject.SetActive(!quiet); c.bolt.localScale = new Vector3(0.08f + Random.value * 0.12f, 0.08f + Random.value * 0.12f, c.bolt.localScale.z); }
                if (c.light != null) c.light.intensity = quiet ? 0f : 0.6f + Random.value * 1.2f;
            }
        }
        if (reflected != null) reflected.gameObject.SetActive(false);
        if (quiet || knight == null || knight.Health == null || !knight.Health.Alive) return;
        Vector3 p = knight.transform.position;
        int hit = InBolt(p);
        if (hit < 0) { if (knight.Grounded) lastSafe = p; return; }
        bool shield = LuminarDungeon.HasTool("shield");
        if (shield && knight.Guarding)
        {
            if (!toldShield) { toldShield = true; LuminarJournal.Toast(shieldTip); }
            // sent the way the shield faces, squared to the hall's lines
            Vector3 f = knight.transform.forward; f.y = 0;
            Vector3 d = Mathf.Abs(f.x) > Mathf.Abs(f.z) ? new Vector3(Mathf.Sign(f.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(f.z));
            Vector3 eye = p + Vector3.up * 1.2f;
            float end = reach;
            if (Physics.Raycast(eye, d, out RaycastHit rh, reach, wallMask, QueryTriggerInteraction.Ignore)) end = rh.distance;
            LuminarStormRod target = null;
            if (rods != null)
                foreach (var r in rods)
                {
                    if (r == null) continue;
                    Vector3 rel = r.transform.position - p; rel.y = 0;
                    float along = Vector3.Dot(rel, d);
                    if (along <= 0.5f || along > reach) continue;
                    if ((rel - d * along).magnitude > 0.9f) continue;
                    if (along > end + 1.0f) continue;   // something in the way
                    if (target == null || along < Vector3.Dot(target.transform.position - p, d)) target = r;
                }
            if (target != null) { end = Vector3.Dot(target.transform.position - p, d); target.Feed(Time.deltaTime, rods); }
            if (reflected != null)
            {
                reflected.gameObject.SetActive(true);
                reflected.position = eye + d * end / 2; reflected.rotation = Quaternion.LookRotation(d);
                reflected.localScale = new Vector3(0.1f + Random.value * 0.1f, 0.1f + Random.value * 0.1f, end);
            }
            return;
        }
        // thrown back, hurt
        zapT -= Time.deltaTime; if (zapT > 0f) return; zapT = 0.6f;
        int dmg = Mathf.Max(1, Mathf.RoundToInt(knight.Health.maxHP * 0.08f));
        if (knight.Health.HP > dmg) knight.Health.Hurt(dmg); else knight.Health.SetHP(1);
        if (motor != null) { motor.enabled = false; knight.transform.position = lastSafe + Vector3.up * 0.05f; motor.enabled = true; }
        if (!toldZap) { toldZap = true; LuminarJournal.Toast(shield ? zapShield : zapNoShield); }
    }
}
