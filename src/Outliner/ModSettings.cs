using System;
using System.Globalization;
using UnityEngine;

namespace Outliner;

internal static class ModSettings
{
    private const string AppearanceSection = "Search box";
    private const string HighlightSection = "Highlights";
    private const string HotkeySection = "Hotkey";

    internal static readonly (string Name, string Hex)[] Palette =
    {
        ("White", "#FFFFFF"),
        ("Gold", "#FFD24A"),
        ("Amber", "#FFB347"),
        ("Orange", "#FF8A3D"),
        ("Red", "#FF5A5A"),
        ("Rose", "#FF7AC8"),
        ("Pink", "#FF9DE2"),
        ("Purple", "#B388FF"),
        ("Violet", "#8A7BFF"),
        ("Blue", "#54A8FF"),
        ("Cyan", "#54D7FF"),
        ("Teal", "#40E0D0"),
        ("Mint", "#58E0C0"),
        ("Green", "#6BE675"),
        ("Lime", "#C6FF5A"),
        ("Silver", "#C7D0D8")
    };

    private static readonly string[] HotkeyChoices =
    {
        "Enter",
        "F1", "F2", "F3", "F4", "F5", "F6", "F7", "F8", "F9", "F10", "F11", "F12",
        "Numpad Enter",
        "Tab",
        "Backquote",
        "Insert",
        "Home",
        "End",
        "Page Up",
        "Page Down",
        "Pause",
        "Scroll Lock",
        "Keypad +",
        "Keypad -",
        "Keypad *",
        "Keypad /"
    };

    private static ConfigEntry<string> borderColor;
    private static ConfigEntry<float> borderWidth;
    private static ConfigEntry<int> panelX;
    private static ConfigEntry<int> panelY;
    private static ConfigEntry<int> panelWidth;
    private static ConfigEntry<string> hotkey;

    internal static void Initialize()
    {
        ModConfig config = ModHelper.GetConfig(ModEntry.ModId);

        panelX = config.Define(
            "panel_x",
            12,
            AppearanceSection,
            () => "Search box X",
            -4000,
            4000,
            null);

        panelY = config.Define(
            "panel_y",
            12,
            AppearanceSection,
            () => "Search box Y",
            -4000,
            4000,
            null);

        panelWidth = config.Define(
            "panel_width",
            320,
            AppearanceSection,
            () => "Search box width",
            200,
            700,
            () => "Width of the search box in UI pixels. Drag the search box itself to move it.");

        borderColor = config.Define(
            "border_color",
            "#FFFFFF",
            HighlightSection,
            () => "Color",
            null,
            () => "Click a color swatch or enter a custom hex value. Accepts #RRGGBB or #RRGGBBAA.");

        borderWidth = config.Define(
            "border_width",
            2f,
            HighlightSection,
            () => "Outline width",
            0.5f,
            6f,
            () => "Width of the solid outline around the item art. A few pixels works best.");

        hotkey = config.Define(
            "toggle_key",
            "Enter",
            HotkeySection,
            () => "Toggle search",
            HotkeyChoices,
            () => "Key used to open and close the search box. Enter is not a native gameplay binding; the mod ignores it while a menu button or text field has focus.");

        // Keep the outline compact and close to the item art.
        if (borderWidth.Value == 3f)
        {
            borderWidth.Set(2f);
        }
    }

    internal static int PanelX
    {
        get { return panelX != null ? panelX.Value : 12; }
    }

    internal static int PanelY
    {
        get { return panelY != null ? panelY.Value : 12; }
    }

    internal static int PanelWidth
    {
        get { return panelWidth != null ? panelWidth.Value : 320; }
    }

    internal static float BorderWidth
    {
        get { return borderWidth != null ? borderWidth.Value : 2f; }
    }

    internal static Color BorderColor
    {
        get { return ParseColor(borderColor != null ? borderColor.Value : null, Color.white); }
    }

    internal static void SetPanelPosition(Vector2 position)
    {
        int x = Mathf.RoundToInt(position.x);
        int y = Mathf.RoundToInt(position.y);
        if (panelX != null)
        {
            panelX.Set(x);
        }

        if (panelY != null)
        {
            panelY.Set(y);
        }
    }

    internal static string HotkeyName
    {
        get
        {
            string value = hotkey != null ? hotkey.Value : null;
            return string.IsNullOrEmpty(value) ? "Enter" : value;
        }
    }

    internal static KeyCode ToggleKey
    {
        get { return ParseKey(HotkeyName); }
    }

    internal static Color ParseColor(string raw, Color fallback)
    {
        return TryParseColor(raw, out Color color) ? color : fallback;
    }

    internal static bool TryParseColor(string raw, out Color color)
    {
        color = default;
        if (string.IsNullOrEmpty(raw))
        {
            return false;
        }

        string value = raw.Trim();
        int hash = value.IndexOf('#');
        if (hash >= 0)
        {
            value = value.Substring(hash + 1);
        }

        int length = 0;
        while (length < value.Length && length < 8 && Uri.IsHexDigit(value[length]))
        {
            length++;
        }

        if (length != 6 && length != 8)
        {
            return false;
        }

        value = value.Substring(0, length);
        if (!int.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int packed))
        {
            return false;
        }

        if (length == 6)
        {
            packed = (packed << 8) | 0xFF;
        }

        color = new Color(
            ((packed >> 24) & 0xFF) / 255f,
            ((packed >> 16) & 0xFF) / 255f,
            ((packed >> 8) & 0xFF) / 255f,
            (packed & 0xFF) / 255f);
        return true;
    }

    private static KeyCode ParseKey(string raw)
    {
        switch (raw)
        {
            case "Enter":
            case "Return":
                return KeyCode.Return;
            case "Numpad Enter":
            case "KeypadEnter":
                return KeyCode.KeypadEnter;
            case "Backquote":
            case "BackQuote":
                return KeyCode.BackQuote;
            case "Page Up":
            case "PageUp":
                return KeyCode.PageUp;
            case "Page Down":
            case "PageDown":
                return KeyCode.PageDown;
            case "Scroll Lock":
            case "ScrollLock":
                return KeyCode.ScrollLock;
            case "Keypad +":
            case "KeypadPlus":
                return KeyCode.KeypadPlus;
            case "Keypad -":
            case "KeypadMinus":
                return KeyCode.KeypadMinus;
            case "Keypad *":
            case "KeypadMultiply":
                return KeyCode.KeypadMultiply;
            case "Keypad /":
            case "KeypadDivide":
                return KeyCode.KeypadDivide;
        }

        if (Enum.TryParse(raw, out KeyCode parsed) && parsed != KeyCode.None)
        {
            return parsed;
        }

        return KeyCode.Return;
    }
}
