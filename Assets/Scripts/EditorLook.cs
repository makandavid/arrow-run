using UnityEngine;
using UnityEngine.InputSystem;

// Editor-only testing: hold right mouse button and drag, or push the gamepad's right stick, to look around.
// Put on the Main Camera. Compiled out on the phone, where head tracking drives the camera instead.
public class EditorLook : MonoBehaviour
{
#if UNITY_EDITOR
    private float yaw, pitch;

    private void Update()
    {
        Vector2 look = Vector2.zero;

        var mouse = Mouse.current;
        if (mouse != null)
        {
            // The right button is also the PC stand-in for the viewer button, so keep it out of the action binding.
            ActionButton.Reserve(mouse.rightButton);
            if (mouse.rightButton.isPressed) look = mouse.delta.ReadValue() * 0.1f;
        }

        var pad = Gamepad.current;
        if (pad != null)
        {
            Vector2 stick = pad.rightStick.ReadValue();
            if (stick.sqrMagnitude > 0.02f) look += stick * (60f * Time.deltaTime);
        }

        if (look == Vector2.zero) return;

        yaw += look.x;
        pitch = Mathf.Clamp(pitch - look.y, -80f, 80f);
        transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
    }
#endif
}
