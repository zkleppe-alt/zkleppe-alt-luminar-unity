using UnityEngine;

// Where the cult has been: their banner on its poles, or their mark painted on the ground. Made when the scene starts.
public sealed class LuminarCultSign : MonoBehaviour
{
    public bool ground;
    void Start() { if (ground) LuminarCultist.Mark(transform); else LuminarCultist.Banner(transform); }
}
