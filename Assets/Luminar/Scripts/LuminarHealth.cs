using UnityEngine;

public sealed class LuminarHealth : MonoBehaviour
{
    [Min(1)] public int maxHP = 100; // systems.json: player.baseMaxHp
    public int HP { get; private set; }
    public bool Alive => HP > 0;

    void Awake() => HP = maxHP;

    // Chapel blessing: restore a living actor; never use it as a resurrection.
    public void RestoreFull() { if (Alive) HP = maxHP; }
    public void Rise() => HP = maxHP;   // he fell, and gets up again (LuminarFallen)
    public void SetHP(int value) => HP = Mathf.Clamp(value, 1, maxHP);   // a loaded save

    // Potion: heals a living actor up to max. Returns the HP actually restored.
    public int Heal(int amount)
    {
        if (!Alive || amount <= 0) return 0;
        int before = HP;
        HP = Mathf.Min(maxHP, HP + amount);
        return HP - before;
    }

    public bool Hurt(int damage)
    {
        if (!Alive || damage <= 0) return false;
        HP = Mathf.Max(0, HP - damage);
        return true;
    }
}
