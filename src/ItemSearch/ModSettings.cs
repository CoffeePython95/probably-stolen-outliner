using System;
using System.Globalization;
using UnityEngine;

namespace ItemSearch;

internal static class ModSettings
{
    private const string AppearanceSection = "Search box";
    private const string HighlightSection = "Highlights";
    private const string HotkeySection = "Hotkey";

    private static ConfigEntry<string> colorPreset;
    private static ConfigEntry<string> borderColor;
    private static ConfigEntry<float> borderWidth;
    private static ConfigEntry<string> panelCorner;
    private static ConfigEntry<int> panelOffsetX;
    private static ConfigEntry<int> panelOffsetY;
    private static ConfigEntry<int> panelWidth;
    private static ConfigEntry<string> hotkey;

    private static readonly string[] CornerChoices =
    {
        "Bottom left",
        "Bottom right",
        "Top left",
        "Top right"
    };

    private static readonly string[] PaletteChoices =
    {
        "Custom (hex)",
        "<color=#FFD24A>\u25A0</color> Gold",
        "<color=#6BE675>\u25A0</color> Green",
        "<color=#54D7FF>\u25A0</color> Cyan",
        "<color=#FF7AC8>\u25A0</color> Pink",
        "<color=#FF5A5A>\u25A0</color> Red",
        "<color=#FFFFFF>\u25A0</color> White",
        "<color=#9C7BFF>\u25A0</color> Purple",
        "<color=#FF9F43>\u25A0</color> Orange",
        "<color=#58E0C0>\u25A0</color> Mint",
        "<color=#C7D0D8>\u25A0</color> Silver"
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

    internal static void Initialize()
    {
        ModConfig config = ModHelper.GetConfig(ModEntry.ModId);

        panelCorner = config.Define(
            "panel_corner",
            "Bottom left",
            AppearanceSection,
            () => "Search box corner",
            CornerChoices,
            () => "Corner of the main inventory window that the search box is anchored to.");

        panelOffsetX = config.Define(
            "panel_offset_x",
            12,
            AppearanceSection,
            () => "Horizontal offset",
            -2000,
            2000,
            () => "Distance in UI pixels from the selected corner. Negative values move the box outward.");

        panelOffsetY = config.Define(
            "panel_offset_y",
            12,
            AppearanceSection,
            () => "Vertical offset",
            -2000,
            2000,
            () => "Distance in UI pixels from the selected corner. Negative values move the box outward.");

        panelWidth = config.Define(
            "panel_width",
            320,
            AppearanceSection,
            () => "Search box width",
            200,
            700,
            () => "Width of the search box in UI pixels.");

        colorPreset = config.Define(
            "color_preset",
            "Custom (hex)",
            HighlightSection,
            () => ColorLabel("Color palette"),
            PaletteChoices,
            () => "Pick a ready-made glow color. Choose Custom (hex) to use the hex field below.");

        borderColor = config.Define(
            "border_color",
            "#FFD24A",
            HighlightSection,
            () => ColorLabel("Custom hex color"),
            null,
            () => "Used when Color palette is Custom (hex). Accepts #RRGGBB or #RRGGBBAA.");

        borderWidth = config.Define(
            "border_width",
            2f,
            HighlightSection,
            () => "Outline width",
            0.5f,
            6f,
            () => "Base outline width. The glow scales with the game's inventory grid size.");

        hotkey = config.Define(
            "toggle_key",
            "Enter",
            HotkeySection,
            () => "Toggle search",
            HotkeyChoices,
            () => "Key used to open and close the search box. Enter is not a native gameplay binding; the mod ignores it while a menu button or text field has focus.");
    }

    internal static string PanelCorner
    {
        get { return panelCorner != null ? panelCorner.Value : "Bottom left"; }
    }

    internal static int PanelOffsetX
    {
        get { return panelOffsetX != null ? panelOffsetX.Value : 12; }
    }

    internal static int PanelOffsetY
    {
        get { return panelOffsetY != null ? panelOffsetY.Value : 12; }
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
        get
        {
            if (colorPreset != null && colorPreset.Value != "Custom (hex)" &&
                TryParseColor(colorPreset.Value, out Color preset))
            {
                return preset;
            }

            return ParseColor(borderColor != null ? borderColor.Value : null, new Color(1f, 0.82f, 0.29f, 1f));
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

    internal static bool IsBottomCorner
    {
        get { return PanelCorner != "Top left" && PanelCorner != "Top right"; }
    }

    internal static bool IsRightCorner
    {
        get { return PanelCorner == "Bottom right" || PanelCorner == "Top right"; }
    }

    private static string ColorLabel(string text)
    {
        Color color = BorderColor;
        return "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">\u25A0</color> " + text;
    }

    private static Color ParseColor(string raw, Color fallback)
    {
        return TryParseColor(raw, out Color color) ? color : fallback;
    }

    private static bool TryParseColor(string raw, out Color color)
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
