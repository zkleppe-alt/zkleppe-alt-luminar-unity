using UnityEngine;

// A lantern, a lit window or a brazier: on at night, off by day, by the village clock.
[RequireComponent(typeof(Light))]
public sealed class LuminarNightLight : MonoBehaviour
{
    Light lamp;
    void Awake() => lamp = GetComponent<Light>();
    void Update()
    {
        var clock = LuminarVillageClock.Main;
        lamp.enabled = clock == null || clock.Night;
    }
}
