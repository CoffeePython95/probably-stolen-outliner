using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Outliner;

internal static class ModSettings
{
    private const string OutlineSection = "Outline style";
    private const string AppearanceSection = "Search box";
    private const string HighlightSection = "Search highlight";
    private const string CustomerSection = "Customer wants";
    private const string PhoneCallsSection = "Phone calls";
    private const string HotkeySection = "Hotkey";

    private sealed class WarningConfig
    {
        internal readonly WarningKind Kind;
        internal readonly string Section;
        internal readonly string Prefix;
        internal readonly string DefaultColor;

        internal ConfigEntry<bool> Outline;
        internal ConfigEntry<int> Width;
        internal ConfigEntry<string> Color;
        internal ConfigEntry<bool> Containers;

        internal WarningConfig(WarningKind kind, string section, string prefix, string defaultColor)
        {
            Kind = kind;
            Section = section;
            Prefix = prefix;
            DefaultColor = defaultColor;
        }
    }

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

    private static ConfigEntry<bool> gridOutlines;
    private static ConfigEntry<int> gridRounding;
    private static ConfigEntry<string> borderColor;
    private static ConfigEntry<float> borderWidth;
    private static ConfigEntry<string> customerColor;
    private static ConfigEntry<string> customerStolenColor;
    private static ConfigEntry<string> customerContrabandColor;
    private static ConfigEntry<int> customerWidth;
    private static ConfigEntry<bool> customerOutline;
    private static ConfigEntry<bool> phoneCallsOutline;
    private static ConfigEntry<bool> phoneCallerWild;
    private static ConfigEntry<bool> phoneCallerRedImp;
    private static ConfigEntry<bool> phoneCallerPharma;
    private static ConfigEntry<bool> phoneCallerMining;
    private static ConfigEntry<bool> phoneCallerChem;
    private static ConfigEntry<bool> phoneCallerRevMerchant;
    private static ConfigEntry<bool> hideOtherOutlinesWhileServing;
    private static ConfigEntry<int> panelX;
    private static ConfigEntry<int> panelY;
    private static ConfigEntry<int> panelWidth;
    private static ConfigEntry<string> hotkey;
    private static ConfigEntry<string> outlinePriority;
    private static WarningConfig[] warningConfigs;

    private static readonly Dictionary<string, Color> ParsedColors =
        new Dictionary<string, Color>(StringComparer.Ordinal);
    private static OutlineKind[] cachedOutlinePriority;
    private static string cachedOutlinePriorityRaw;
    private static KeyCode cachedToggleKey;
    private static string cachedToggleKeyName;

    internal static OutlineKind[] DefaultOutlinePriority =>
        OutlineKinds.DefaultPriority;

    internal static void Initialize()
    {
        ModConfig config = ModHelper.GetConfig(ModEntry.ModId);

        gridOutlines = config.Define(
            "grid_outlines",
            true,
            OutlineSection,
            () => "Grid-based outlines",
            () => "On: every outline follows the item's occupied grid cells with soft rounded corners. Off: every outline follows the item sprite as a contour. Only one outline is shown per item, selected by the outline-priority list.");

        gridRounding = config.Define(
            "grid_rounding",
            2,
            OutlineSection,
            () => "Corner rounding",
            0,
            6,
            () => "Corner radius for grid-based outlines. 0 gives square corners. Ignored when contour-based outlines are selected.");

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
            () => "Changes how wide the search box is. The preview below shows the result; drag the real box to move it.");

        borderColor = config.Define(
            "border_color",
            "#FFFFFF",
            HighlightSection,
            () => "Color",
            null,
            () => "Click a color swatch or enter a custom hex value. Accepts #RRGGBB or #RRGGBBAA.");

        borderWidth = config.Define(
            "border_width",
            1f,
            HighlightSection,
            () => "Outline width",
            1f,
            3f,
            null);

        customerColor = config.Define(
            "customer_color",
            "#55A65A",
            CustomerSection,
            () => "Color",
            null,
            () => "Colour of the outline on items the current customer wants to buy.");

        customerStolenColor = config.Define(
            "customer_stolen_color",
            "#D6B83F",
            CustomerSection,
            () => "Stolen color",
            null,
            () => "Colour of the customer-wanted outline when the wanted item is stolen.");

        customerContrabandColor = config.Define(
            "customer_contraband_color",
            "#C94C4C",
            CustomerSection,
            () => "Contraband color",
            null,
            () => "Colour of the customer-wanted outline when the wanted item is contraband.");

        customerWidth = config.Define(
            "customer_width",
            1,
            CustomerSection,
            () => "Outline width",
            1,
            3,
            null);

        customerOutline = config.Define(
            "customer_outline",
            true,
            CustomerSection,
            () => "Show outline",
            () => "Draw a green outline on items the current customer wants to buy.");

        phoneCallsOutline = config.Define(
            "phone_calls_outline",
            true,
            PhoneCallsSection,
            () => "Show outline",
            () => "Draw a contour outline on the wall phone while at least one enabled caller can be reached. Uses the Output ready colour and width.");

        phoneCallerWild = config.Define(
            "phone_caller_wild",
            false,
            PhoneCallsSection,
            () => "Joe Wild's assistant",
            () => "Include Joe Wild's assistant in the phone outline. Disabled by default.");

        phoneCallerRedImp = config.Define(
            "phone_caller_red_imp",
            true,
            PhoneCallsSection,
            () => "Red Imp Rep",
            () => "Include the Red Imp representative in the phone outline.");

        phoneCallerPharma = config.Define(
            "phone_caller_pharma",
            true,
            PhoneCallsSection,
            () => "Dale (pharma)",
            () => "Include Dale, the pharmaceutical supplier, in the phone outline.");

        phoneCallerMining = config.Define(
            "phone_caller_mining",
            true,
            PhoneCallsSection,
            () => "Caulson (mining)",
            () => "Include Caulson, the mining supplier, in the phone outline.");

        phoneCallerChem = config.Define(
            "phone_caller_chem",
            true,
            PhoneCallsSection,
            () => "Ashish (chemicals)",
            () => "Include Ashish, the chemical supplier, in the phone outline.");

        phoneCallerRevMerchant = config.Define(
            "phone_caller_rev_merchant",
            true,
            PhoneCallsSection,
            () => "Odin Haraldsson (revolutionary merchant)",
            () => "Include Odin Haraldsson, the revolutionary merchant, in the phone outline.");

        hideOtherOutlinesWhileServing = config.Define(
            "hide_other_outlines_while_serving",
            true,
            CustomerSection,
            () => "Hide other outlines while serving",
            () => "While a customer is being served, hide warning outlines and storage-tab borders that do not contain customer-wanted items. Customer/search outlines and customer-wanted tab borders stay visible.");

        warningConfigs = new[]
        {
            new WarningConfig(
                WarningKind.Power,
                "Warnings: No energy",
                "warning_power",
                "#5289C7"),
            new WarningConfig(
                WarningKind.Stolen,
                "Warnings: Stolen",
                "warning_stolen",
                "#D6B83F"),
            new WarningConfig(
                WarningKind.Contraband,
                "Warnings: Contraband",
                "warning_contraband",
                "#C94C4C"),
            new WarningConfig(
                WarningKind.Broken,
                "Warnings: Broken / empty",
                "warning_broken",
                "#D98236"),
            new WarningConfig(
                WarningKind.OutputReady,
                "Warnings: Output ready",
                "warning_output_ready",
                "#FFD24A")
        };

        for (int i = 0; i < warningConfigs.Length; i++)
        {
            WarningConfig warning = warningConfigs[i];
            warning.Outline = config.Define(
                warning.Prefix + "_outline",
                true,
                warning.Section,
                () => "Show outline",
                () => "Draw the coloured outline ring for this warning.");

            warning.Width = config.Define(
                warning.Prefix + "_width",
                1,
                warning.Section,
                () => "Outline width",
                1,
                3,
                null);

            warning.Color = config.Define(
                warning.Prefix + "_color",
                warning.DefaultColor,
                warning.Section,
                () => "Outline color",
                null,
                () => "Accepts #RRGGBB or #RRGGBBAA. This colour is used for the outline.");

            bool containersDefault = warning.Kind == WarningKind.Stolen ||
                                     warning.Kind == WarningKind.Contraband;
            warning.Containers = config.Define(
                warning.Prefix + "_containers",
                containersDefault,
                warning.Section,
                () => "Show on containers",
                () => "Also mark enclosing containers that contain an item with this warning.");
        }

        // Move untouched old palette values to the current outline palette.
        MigrateWarningColor(WarningKind.Power, "#FF9E3D", "#5289C7");
        MigrateWarningColor(WarningKind.Stolen, "#FF4F9A", "#D6B83F");
        MigrateWarningColor(WarningKind.Stolen, "#399C9A", "#D6B83F");
        MigrateWarningColor(WarningKind.Stolen, "#B58A43", "#D6B83F");
        MigrateWarningColor(WarningKind.Contraband, "#F03E3E", "#C94C4C");
        MigrateWarningColor(WarningKind.Contraband, "#9563C5", "#C94C4C");
        MigrateWarningColor(WarningKind.Contraband, "#BA70A9", "#C94C4C");
        MigrateWarningColor(WarningKind.Broken, "#FF7A45", "#D98236");
        MigrateWarningColor(WarningKind.Broken, "#C5AD48", "#D98236");
        MigrateColor(customerColor, "#62A85B", "#55A65A");
        MigrateColor(customerStolenColor, "#B58A43", "#D6B83F");
        MigrateColor(customerContrabandColor, "#BA70A9", "#C94C4C");

        outlinePriority = config.Define(
            "warning_priority",
            "search,customer,contraband,stolen,power,broken,output_ready",
            "Outline priority",
            () => "Outline priority",
            null,
            () => "Only one outline is shown per item. Drag the rows so the highest-priority applicable outline is at the top. Search and customer want start first and second, followed by the warning colours.");

        hotkey = config.Define(
            "toggle_key",
            "Enter",
            HotkeySection,
            () => "Toggle search",
            null,
            () => "Click the key button, then press the key you want. Enter is not a native gameplay binding; the mod ignores it while a menu button or text field has focus.");

        // Older builds allowed fractional widths. The setting now snaps to
        // whole numbers, so normalise any saved value once.
        float width = borderWidth.Value;
        float snapped = Mathf.Clamp(Mathf.Round(width), 1f, 3f);
        if (Mathf.Abs(width - snapped) > 0.001f)
        {
            borderWidth.Set(snapped);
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

    internal static bool GridOutlines
    {
        get { return gridOutlines == null || gridOutlines.Value; }
    }

    internal static int GridRounding
    {
        get
        {
            int value = gridRounding != null ? gridRounding.Value : 2;
            return Mathf.Clamp(value, 0, 6);
        }
    }

    internal static float BorderWidth
    {
        get
        {
            float value = borderWidth != null ? borderWidth.Value : 1f;
            return Mathf.Clamp(Mathf.Round(value), 1f, 3f);
        }
    }

    internal static Color BorderColor
    {
        get { return ParseColor(borderColor != null ? borderColor.Value : null, Color.white); }
    }

    internal static bool CustomerOutlineEnabled
    {
        get { return customerOutline == null || customerOutline.Value; }
    }

    internal static bool PhoneCallsOutlineEnabled
    {
        get { return phoneCallsOutline == null || phoneCallsOutline.Value; }
    }

    internal static bool PhoneCallerEnabled(long number)
    {
        switch (number)
        {
            case StorePhoneClient.WILD_CLIENT_NUMBER:
                return phoneCallerWild == null || phoneCallerWild.Value;
            case StorePhoneClient.RED_IMP_REP_NUMBER:
                return phoneCallerRedImp == null || phoneCallerRedImp.Value;
            case StorePhoneClient.PHARMA_NUMBER:
                return phoneCallerPharma == null || phoneCallerPharma.Value;
            case StorePhoneClient.MINING_NUMBER:
                return phoneCallerMining == null || phoneCallerMining.Value;
            case StorePhoneClient.CHEM_NUMBER:
                return phoneCallerChem == null || phoneCallerChem.Value;
            case StorePhoneClient.REV_MERCHANT_NUMBER:
                return phoneCallerRevMerchant == null || phoneCallerRevMerchant.Value;
            default:
                // Callers added by other mods keep the old always-on behavior.
                return true;
        }
    }

    internal static bool IsKnownPhoneCaller(long number)
    {
        return number == StorePhoneClient.WILD_CLIENT_NUMBER ||
               number == StorePhoneClient.RED_IMP_REP_NUMBER ||
               number == StorePhoneClient.PHARMA_NUMBER ||
               number == StorePhoneClient.MINING_NUMBER ||
               number == StorePhoneClient.CHEM_NUMBER ||
               number == StorePhoneClient.REV_MERCHANT_NUMBER;
    }

    internal static void SetPhoneCallerEnabled(long number, bool enabled)
    {
        switch (number)
        {
            case StorePhoneClient.WILD_CLIENT_NUMBER:
                phoneCallerWild?.Set(enabled);
                break;
            case StorePhoneClient.RED_IMP_REP_NUMBER:
                phoneCallerRedImp?.Set(enabled);
                break;
            case StorePhoneClient.PHARMA_NUMBER:
                phoneCallerPharma?.Set(enabled);
                break;
            case StorePhoneClient.MINING_NUMBER:
                phoneCallerMining?.Set(enabled);
                break;
            case StorePhoneClient.CHEM_NUMBER:
                phoneCallerChem?.Set(enabled);
                break;
            case StorePhoneClient.REV_MERCHANT_NUMBER:
                phoneCallerRevMerchant?.Set(enabled);
                break;
        }
    }

    internal static bool HideOtherOutlinesWhileServing
    {
        get { return hideOtherOutlinesWhileServing == null || hideOtherOutlinesWhileServing.Value; }
    }

    internal static int CustomerWidth
    {
        get
        {
            int value = customerWidth != null ? customerWidth.Value : 1;
            return Mathf.Clamp(value, 1, 3);
        }
    }

    internal static Color CustomerColor
    {
        get { return ParseColor(customerColor != null ? customerColor.Value : "#55A65A", new Color32(85, 166, 90, 255)); }
    }

    internal static Color CustomerStolenColor
    {
        get { return ParseColor(customerStolenColor != null ? customerStolenColor.Value : "#D6B83F", new Color32(214, 184, 63, 255)); }
    }

    internal static Color CustomerContrabandColor
    {
        get { return ParseColor(customerContrabandColor != null ? customerContrabandColor.Value : "#C94C4C", new Color32(201, 76, 76, 255)); }
    }

    internal static bool WarningOutlineEnabled(WarningKind kind)
    {
        WarningConfig warning = FindWarning(kind);
        return warning == null || warning.Outline == null || warning.Outline.Value;
    }

    internal static int WarningWidth(WarningKind kind)
    {
        WarningConfig warning = FindWarning(kind);
        return warning != null && warning.Width != null
            ? Mathf.Clamp(warning.Width.Value, 1, 3)
            : 1;
    }

    internal static bool WarningContainersEnabled(WarningKind kind)
    {
        WarningConfig warning = FindWarning(kind);
        return warning != null && warning.Containers != null && warning.Containers.Value;
    }

    internal static Color WarningColor(WarningKind kind)
    {
        WarningConfig warning = FindWarning(kind);
        string raw = warning != null && warning.Color != null ? warning.Color.Value : null;
        return ParseColor(raw, WarningStyle.KindColor(kind));
    }

    internal static OutlineKind[] OutlinePriority
    {
        get
        {
            string raw = outlinePriority != null ? outlinePriority.Value : null;
            if (cachedOutlinePriority != null &&
                string.Equals(
                    cachedOutlinePriorityRaw,
                    raw,
                    StringComparison.Ordinal))
            {
                return cachedOutlinePriority;
            }

            List<OutlineKind> order = new List<OutlineKind>(6);
            OutlineKinds.ParsePriority(raw, order);
            cachedOutlinePriorityRaw = raw;
            cachedOutlinePriority = order.ToArray();
            return cachedOutlinePriority;
        }
    }

    internal static string OutlinePriorityString
    {
        get
        {
            OutlineKind[] order = OutlinePriority;
            string[] names = new string[order.Length];
            for (int i = 0; i < order.Length; i++)
            {
                names[i] = OutlineKinds.Key(order[i]);
            }

            return string.Join(",", names);
        }
    }

    internal static string WarningColorHex(WarningKind kind)
    {
        WarningConfig warning = FindWarning(kind);
        string raw = warning != null && warning.Color != null ? warning.Color.Value : null;
        return TryParseColor(raw, out Color color)
            ? "#" + ColorUtility.ToHtmlStringRGB(color)
            : "#FFFFFF";
    }

    private static void MigrateColor(
        ConfigEntry<string> entry,
        string oldDefault,
        string newDefault)
    {
        if (entry == null)
        {
            return;
        }

        if (string.Equals(entry.Value, oldDefault, StringComparison.OrdinalIgnoreCase))
        {
            entry.Set(newDefault);
        }
    }

    private static void MigrateWarningColor(WarningKind kind, string oldDefault, string newDefault)
    {
        WarningConfig warning = FindWarning(kind);
        if (warning == null || warning.Color == null)
        {
            return;
        }

        if (string.Equals(warning.Color.Value, oldDefault, StringComparison.OrdinalIgnoreCase))
        {
            warning.Color.Set(newDefault);
        }
    }

    private static WarningConfig FindWarning(WarningKind kind)
    {
        if (warningConfigs == null)
        {
            return null;
        }

        for (int i = 0; i < warningConfigs.Length; i++)
        {
            if (warningConfigs[i].Kind == kind)
            {
                return warningConfigs[i];
            }
        }

        return null;
    }

    internal static void Save()
    {
        try
        {
            ModHelper.GetConfig(ModEntry.ModId).Save();
        }
        catch
        {
            // The next normal settings apply will persist the value.
        }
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
        get
        {
            string name = HotkeyName;
            if (string.Equals(
                    cachedToggleKeyName,
                    name,
                    StringComparison.Ordinal))
            {
                return cachedToggleKey;
            }

            cachedToggleKeyName = name;
            cachedToggleKey = ParseKey(name);
            return cachedToggleKey;
        }
    }

    internal static string NormalizeKey(string raw)
    {
        KeyCode key = ParseKey(raw);
        return key == KeyCode.Return ? "Enter" : key.ToString();
    }

    internal static Color ParseColor(string raw, Color fallback)
    {
        if (string.IsNullOrEmpty(raw))
        {
            return fallback;
        }

        if (ParsedColors.TryGetValue(raw, out Color cached))
        {
            return cached;
        }

        if (TryParseColor(raw, out Color color))
        {
            ParsedColors[raw] = color;
            return color;
        }

        return fallback;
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

        if (Enum.TryParse(raw, true, out KeyCode parsed) && parsed != KeyCode.None)
        {
            return parsed;
        }

        return KeyCode.Return;
    }
}
