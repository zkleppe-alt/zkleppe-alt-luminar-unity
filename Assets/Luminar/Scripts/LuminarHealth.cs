using UnityEngine;

public sealed class LuminarHealth : MonoBehaviour
{
    [Min(1)] public int maxHP = 100; // systems.json: player.baseMaxHp
    public int HP { get; private set; }
    public bool Alive => HP > 0;

    void Awake() => HP = maxHP;

    // Chapel blessing: restore a living actor; never use it as a resurrection.
    public void RestoreFull() { if (Alive) HP = maxHP; }

    public bool Hurt(int damage)
    {
        if (!Alive || damage <= 0) return false;
        HP = Mathf.Max(0, HP - damage);
        return true;
    }
}
