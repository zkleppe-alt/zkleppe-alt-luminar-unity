using UnityEngine;

// A flag or banner stirring in the wind: a slow sway about its hoist, a little ripple on top of it.
public sealed class LuminarFlag : MonoBehaviour
{
    public float sway = 9f, speed = 1.3f;
    public Vector3 axis = Vector3.up;
    Quaternion rest; float seed;

    void Awake() { rest = transform.localRotation; seed = Random.value * 10f; }

    void Update()
    {
        float t = Time.time * speed + seed;
        float a = sway * (Mathf.Sin(t) * 0.7f + Mathf.Sin(t * 2.3f + 1.1f) * 0.3f);
        transform.localRotation = rest * Quaternion.AngleAxis(a, axis);
    }
}
