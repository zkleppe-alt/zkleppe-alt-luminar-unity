using UnityEngine;

// Turns an object at a steady rate (the windmill's sails).
public sealed class LuminarSpin : MonoBehaviour
{
    public Vector3 degreesPerSecond = new Vector3(0f, 0f, 20f);
    void Update() => transform.Rotate(degreesPerSecond * Time.deltaTime, Space.Self);
}
