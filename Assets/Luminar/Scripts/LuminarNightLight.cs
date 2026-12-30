using UnityEngine;

// A lantern, a lit window or a brazier: on at night, off by day, by the village clock.
[RequireComponent(typeof(Light))]
public sealed class LuminarNightLight : MonoBehaviour
{
    Light lamp; float next;
    void Awake() { lamp = GetComponent<Light>(); next = Random.value * 0.5f; }
    void Update()
    {
        if (Time.time < next) return; next = Time.time + 0.4f;   // twice a second is often enough, and there are hundreds
        var clock = LuminarVillageClock.Main; var eye = Camera.main;
        bool on = (clock == null || clock.Night) && (eye == null || (eye.transform.position - transform.position).sqrMagnitude < 110f * 110f); if (lamp.enabled != on) lamp.enabled = on;
    }
}
