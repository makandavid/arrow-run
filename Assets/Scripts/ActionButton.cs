using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public static class ActionButton
{
    private const string PrefsKey = "ActionButtonPath";

    private static ButtonControl bound;

    private static readonly HashSet<string> reservedPaths = new HashSet<string>();

    public static void Reserve(ButtonControl control)
    {
        if (control != null) reservedPaths.Add(control.path);
    }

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

    public static string Description =>
        bound == null ? "(unbound)" : $"{bound.path} on '{bound.device.displayName}'";

    public static void RegisterActionButton()
    {
        foreach (InputDevice device in InputSystem.devices)
        {
            foreach (InputControl control in device.allControls)
            {
                if (!(control is ButtonControl button)) continue;

                if (button.synthetic) continue;

                if (reservedPaths.Contains(button.path)) continue;

                if (!button.wasPressedThisFrame) continue;

                Bind(button);
                return;
            }
        }
    }

    public static bool ReadInput() => bound != null && bound.wasPressedThisFrame;

    public static bool WasReleasedThisFrame => bound != null && bound.wasReleasedThisFrame;

    public static bool IsHeld => bound != null && bound.isPressed;

    public static void Rebind()
    {
        bound = null;
        PlayerPrefs.DeleteKey(PrefsKey);
        PlayerPrefs.Save();
        Debug.Log("Action button: press the new button.");
    }

    private static void Bind(ButtonControl button)
    {
        if (button == bound) return;

        bound = button;
        PlayerPrefs.SetString(PrefsKey, button.path);
        PlayerPrefs.Save();
        Debug.Log($"Action button bound: {Description}");
    }
}
