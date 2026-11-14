using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Outliner;

/// <summary>
/// Captures the next keyboard key and reports it to the settings UI.
/// </summary>
public sealed class KeyCaptureBehaviour : MonoBehaviour
{
    private static readonly KeyCode[] CapturableKeys = BuildKeys();

    private CustomUIElement labelElement;
    private Action<string> onCaptured;
    private bool capturing;

    internal void Initialize(CustomUIElement labelElement, Action<string> onCaptured)
    {
        this.labelElement = labelElement;
        this.onCaptured = onCaptured;
        SetLabel(ModSettings.HotkeyName);
    }

    internal void BeginCapture()
    {
        capturing = true;
        SetLabel("Press a key...");
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    internal void SetLabel(string value)
    {
        if (labelElement != null)
        {
            labelElement.SetText(value);
        }
    }

    private void Update()
    {
        if (!capturing)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            capturing = false;
            SetLabel(ModSettings.HotkeyName);
            return;
        }

        for (int i = 0; i < CapturableKeys.Length; i++)
        {
            KeyCode key = CapturableKeys[i];
            if (!Input.GetKeyDown(key))
            {
                continue;
            }

            capturing = false;
            string name = ModSettings.NormalizeKey(key.ToString());
            SetLabel(name);
            onCaptured?.Invoke(name);
            return;
        }
    }

    private static KeyCode[] BuildKeys()
    {
        List<KeyCode> keys = new List<KeyCode>();
        foreach (KeyCode key in Enum.GetValues(typeof(KeyCode)))
        {
            if (key == KeyCode.None || key == KeyCode.Escape)
            {
                continue;
            }

            string name = key.ToString();
            if (name.StartsWith("Mouse", StringComparison.Ordinal) ||
                name.StartsWith("Joystick", StringComparison.Ordinal) ||
                name.StartsWith("Gamepad", StringComparison.Ordinal))
            {
                continue;
            }

            keys.Add(key);
        }

        return keys.ToArray();
    }
}
