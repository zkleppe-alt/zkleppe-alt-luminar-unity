using UnityEngine;

[CreateAssetMenu(menuName = "Luminar/Forge/Weapon class")]
public sealed class LuminarWeaponClass : ScriptableObject
{
    public ForgeClass kind = ForgeClass.Sword;
    [Range(1, 30)] public int baseHit = 13;
    [Range(1, 10)] public int materialUnits = 2;
    // Melee reach / attack delivery use these when the class controller is ready.
    [Min(0.1f)] public float reach = 2.4f;
    [Range(1, 180)] public float arcHalf = 86.4f;
    [Min(0.05f)] public float hitAt = 11f / 60f;
    [Min(0.1f)] public float swingTime = 24f / 60f;
    public bool Ranged => kind == ForgeClass.Bow;
    LuminarForgeRules.Kind Row => LuminarForgeRules.Kinds[(int)kind];
    public string Id => Row.id;
    public string Name => Row.name;
    public string[] Shapes => Row.shapes;
    public string MaterialSlot => Row.part;

    // The eight, made from the rules' table, so there are no assets to make by hand. (Assign your own to a station to try other numbers.)
    static LuminarWeaponClass[] all;
    public static LuminarWeaponClass[] All
    {
        get
        {
            if (all != null && all.Length > 0 && all[0] != null) return all;
            var rows = LuminarForgeRules.Kinds; all = new LuminarWeaponClass[rows.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                var c = CreateInstance<LuminarWeaponClass>(); c.hideFlags = HideFlags.HideAndDontSave; c.name = rows[i].name; c.kind = rows[i].kind; c.baseHit = rows[i].hit; c.materialUnits = rows[i].units;
                c.reach = rows[i].reach; c.arcHalf = rows[i].arc; c.hitAt = rows[i].at; c.swingTime = rows[i].swing; all[i] = c;
            }
            return all;
        }
    }
}
