using System;
using System.Collections.Generic;

// Canon values from the browser gear data. Unity's combat/HP/livery bindings are follow-up work.
public static class LuminarForgeRelics
{
    public readonly struct Piece
    {
        public readonly string Id, Name, Slot;
        public readonly int Defense, MaxHp;
        public readonly float Crit, Speed;
        public Piece(string id, string name, string slot, int defense, int maxHp,
            float crit = 0, float speed = 0)
        { Id = id; Name = name; Slot = slot; Defense = defense; MaxHp = maxHp; Crit = crit; Speed = speed; }
    }

    public static readonly IReadOnlyList<Piece> ArmorOfGod = Array.AsReadOnly(new[] {
        new Piece("sword_spirit", "Sword of the Spirit", "weapon", 0, 0, crit: 0.12f),
        new Piece("shield_faith", "Shield of Faith", "shield", 8, 10),
        new Piece("helm_salv", "Helmet of Salvation", "helm", 7, 10),
        new Piece("breast_right", "Breastplate of Righteousness", "body", 20, 25),
        new Piece("belt_truth", "Belt of Truth", "belt", 5, 10),
        new Piece("shoes_peace", "Shoes of the Gospel of Peace", "legs", 7, 9, speed: 0.08f)
    });
    public const int FullSetDefense = 6, FullSetHp = 10;
    public const float FullSetReduction = 0.10f;
    public static bool FullSet(IReadOnlyDictionary<string, string> equipped)
    {
        if (equipped == null) return false;
        foreach (var p in ArmorOfGod)
            if (!equipped.TryGetValue(p.Slot, out string id) || id != p.Id) return false;
        return true;
    }
}
