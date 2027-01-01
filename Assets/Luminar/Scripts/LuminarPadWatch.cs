using UnityEngine;
using UnityEngine.InputSystem;

// Which he last touched, the gamepad or the keys and mouse: the menus ring the button he's on only for the pad (LuminarUi), and what's written on the screen names the right button.
[DefaultExecutionOrder(-500)]
public sealed class LuminarPadWatch : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Make() { var g = new GameObject("Which he has in his hands"); DontDestroyOnLoad(g); g.AddComponent<LuminarPadWatch>(); }
    void Update()
    {
        var p = Gamepad.current; var k = Keyboard.current; var m = Mouse.current;
        if (p != null && (p.leftStick.ReadValue().sqrMagnitude > 0.16f || p.rightStick.ReadValue().sqrMagnitude > 0.16f || p.dpad.ReadValue().sqrMagnitude > 0.1f || p.buttonSouth.isPressed || p.buttonEast.isPressed || p.buttonWest.isPressed || p.buttonNorth.isPressed || p.startButton.isPressed || p.leftShoulder.isPressed || p.rightShoulder.isPressed)) LuminarUi.UsingPad = true;
        else if (p == null || (k != null && k.anyKey.wasPressedThisFrame) || (m != null && (m.leftButton.wasPressedThisFrame || m.delta.ReadValue().sqrMagnitude > 9f))) LuminarUi.UsingPad = false;
    }
}
