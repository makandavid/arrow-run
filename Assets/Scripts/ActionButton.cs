using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

// The action button, written the same way as CardboardExample2/_Scripts/InputManager.cs:
//
//   RegisterActionButton() - every frame, if anything went down, save the button that did.
//   ReadInput()            - every frame, report whether the saved button was pressed.
//
// The example does this with the legacy Input class and KeyCode. This project runs the Input
// System only, so the same two steps are written against devices and ButtonControls, and the
// binding is saved as a control path string (/AndroidGamepad/buttonSouth) because Input System
// controls have no integer id to store.
public static class ActionButton
{
    private const string PrefsKey = "ActionButtonPath";

    private static ButtonControl bound;

    // Restores the saved binding once at startup (called from BowController.Start). The two
    // per-frame steps below need nothing else.
    public static void Init()
    {
        string saved = PlayerPrefs.GetString(PrefsKey, string.Empty);
        bound = string.IsNullOrEmpty(saved)
            ? null
            : InputSystem.FindControl(saved) as ButtonControl;

        Debug.Log(bound != null
            ? $"Action button restored: {Description}"
            : "Action button: nothing bound yet - press a controller button.");
    }

    public static ButtonControl Control => bound;

    public static string Description =>
        bound == null ? "(unbound)" : $"{bound.path} on '{bound.device.displayName}'";

    // The example's RegisterActionButton: when a button goes down, find out which one and
    // remember it. It walks the devices and takes the first ButtonControl that reports a press
    // this frame, instead of reacting to a "any button pressed" event.
    public static void RegisterActionButton()
    {
        // Pointer devices are not skipped: the example accepts KeyCode.Mouse0 as a binding, and
        // on a Cardboard viewer the button usually arrives as a screen tap, which is the
        // touchscreen's press control.
        foreach (InputDevice device in InputSystem.devices)
        {
            foreach (InputControl control in device.allControls)
            {
                if (!(control is ButtonControl button)) continue;

                // Keyboard.anyKey and similar are aggregate controls: they report a press but
                // cannot be pressed themselves, so they are useless as a binding.
                if (button.synthetic) continue;

                if (!button.wasPressedThisFrame) continue;

                Bind(button);
                return;
            }
        }
    }

    // The example's ReadInput: was the saved button performed this frame? The example recenters
    // the view here; in this game the caller decides what a press means (shoot or teleport).
    public static bool ReadInput() => bound != null && bound.wasPressedThisFrame;

    // Released this frame, used to let go of a drawn bow.
    public static bool WasReleasedThisFrame => bound != null && bound.wasReleasedThisFrame;

    // Hook for a settings screen: forget the current button, the next press binds the new one.
    public static void Rebind()
    {
        bound = null;
        PlayerPrefs.DeleteKey(PrefsKey);
        PlayerPrefs.Save();
        Debug.Log("Action button: press the new button.");
    }

    private static void Bind(ButtonControl button)
    {
        if (button == bound) return;   // already the bound button: do not touch PlayerPrefs every press

        bound = button;
        PlayerPrefs.SetString(PrefsKey, button.path);
        PlayerPrefs.Save();
        Debug.Log($"Action button bound: {Description}");
    }
}
