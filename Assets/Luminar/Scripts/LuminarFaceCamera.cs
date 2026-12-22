using UnityEngine;

// Keeps a sign or label turned toward the camera (village names on the world map).
public sealed class LuminarFaceCamera : MonoBehaviour
{
    void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        Vector3 away = transform.position - cam.transform.position;
        away.y = 0f;
        if (away.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(away);
    }
}
