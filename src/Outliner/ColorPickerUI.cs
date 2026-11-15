using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Outliner;

/// <summary>
/// Custom color UI for the generated mod settings window: real swatches, a
/// live-styled hex field, and a small outlined object preview.
/// </summary>
internal static class ColorPickerUI
{
    internal const float HexInputWidth = 108f;

    private sealed class Swatch
    {
        internal readonly string Hex;
        internal readonly CustomUIElement Element;
        internal readonly Outline Selection;

        internal Swatch(string hex, CustomUIElement element, Outline selection)
        {
            Hex = hex;
            Element = element;
            Selection = selection;
        }
    }

    private static CustomUIElement hexInputElement;
    private static List<Swatch> activeSwatches;
    private static string selectedHex = "#FFFFFF";

    internal static void Build(CustomUIBuilder builder, ConfigEntry entry)
    {
        if (!(entry is ConfigEntry<string> colorEntry))
        {
            return;
        }

        string currentHex = NormalizeHex(colorEntry.Value);
        Color currentColor = ModSettings.ParseColor(currentHex, Color.white);
        List<Swatch> swatches = new List<Swatch>(ModSettings.Palette.Length);
        activeSwatches = swatches;

        builder.BeginRow(4f, TextAnchor.MiddleLeft);
        builder.AddLabel("Color", "label_color_swatches");
        builder.AddFlexibleSpace();

        for (int i = 0; i < ModSettings.Palette.Length; i++)
        {
            string hex = ModSettings.Palette[i].Hex;
            Color color = ModSettings.ParseColor(hex, Color.white);

            builder.AddButton("", delegate
            {
                SelectColor(colorEntry, hex);
            }, "swatch_" + i);

            CustomUIElement element = builder.Last;
            element.SetFixedWidth(22f);
            element.SetPreferredSize(22f, 22f);

            // Keep the native button frame, exactly like the warning swatches.
            element.SetImageColor(color);
            if (element.button != null)
            {
                element.button.transition = Selectable.Transition.None;
            }

            swatches.Add(new Swatch(hex, element, EnsureOutline(element, color, 1f, false)));
        }

        // Keep the hex field on the same line as the swatches, immediately to
        // their right. The separate "Custom hex" row is intentionally gone.
        builder.AddInput("", currentHex, null, "border_color");
        CustomUIElement hexInput = builder.Last;
        hexInputElement = hexInput;
        hexInput.SetFixedWidth(HexInputWidth);
        StyleHexInput(hexInput, currentColor);
        if (hexInput.input != null)
        {
            hexInput.input.onValueChanged.AddListener(delegate(string value)
            {
                if (ModSettings.TryParseColor(value, out Color color))
                {
                    StyleHexInput(hexInput, color);
                    RefreshSelection(swatches, NormalizeHex(value), color);
                    PreviewUI.SetColor(color);
                }
            });
        }

        builder.End();

        RefreshSelection(swatches, currentHex, currentColor);
        PreviewUI.SetColor(currentColor);
    }

    private static void SelectColor(ConfigEntry<string> entry, string hex)
    {
        entry.Set(hex);
        Color color = ModSettings.ParseColor(hex, Color.white);
        if (hexInputElement != null)
        {
            hexInputElement.SetString(hex);
            StyleHexInput(hexInputElement, color);
        }

        RefreshSelection(activeSwatches, NormalizeHex(hex), color);
        PreviewUI.SetColor(color);
    }

    internal static void ResetColor(ConfigEntry<string> entry)
    {
        entry.Reset();
        string hex = NormalizeHex(entry.Value);
        Color color = ModSettings.ParseColor(hex, Color.white);
        if (hexInputElement != null)
        {
            hexInputElement.SetString(hex);
            StyleHexInput(hexInputElement, color);
        }

        RefreshSelection(activeSwatches, hex, color);
        PreviewUI.SetColor(color);
    }

    private static void RefreshSelection(List<Swatch> swatches, string selected, Color selectedColor)
    {
        selectedHex = selected;
        for (int i = 0; i < swatches.Count; i++)
        {
            Swatch swatch = swatches[i];
            bool active = string.Equals(swatch.Hex, selected, System.StringComparison.OrdinalIgnoreCase);
            if (swatch.Selection != null)
            {
                // Only the selected swatch gets the contrast selection ring.
                // Leaving thin rings on every swatch made the whole row look
                // selected at a glance.
                swatch.Selection.enabled = active;
                if (active)
                {
                    Color swatchColor = ModSettings.ParseColor(swatch.Hex, Color.white);
                    swatch.Selection.effectColor = Contrast(swatchColor);
                    swatch.Selection.effectDistance = new Vector2(2f, -2f);
                }
            }
        }
    }

    internal static void StyleHexInput(CustomUIElement element, Color color)
    {
        if (element == null)
        {
            return;
        }

        if (element.input != null && element.input.textComponent != null)
        {
            element.input.textComponent.color = color;
        }

        Outline border = EnsureOutline(element, color, 2f, true);
        if (border != null)
        {
            border.effectColor = color;
        }
    }

    private static Outline EnsureOutline(
        CustomUIElement element,
        Color color,
        float distance,
        bool enabled)
    {
        if (element == null || element.root == null)
        {
            return null;
        }

        Outline outline = element.root.GetComponent<Outline>();
        if (outline == null)
        {
            outline = element.root.AddComponent<Outline>();
        }

        outline.effectColor = color;
        outline.effectDistance = new Vector2(distance, -distance);
        outline.useGraphicAlpha = true;
        outline.enabled = enabled;
        return outline;
    }

    internal static string NormalizeHex(string raw)
    {
        if (ModSettings.TryParseColor(raw, out Color color))
        {
            return "#" + ColorUtility.ToHtmlStringRGB(color);
        }

        return "#FFFFFF";
    }

    private static Color Contrast(Color background)
    {
        float luminance = (0.299f * background.r) + (0.587f * background.g) + (0.114f * background.b);
        return luminance > 0.55f
            ? new Color(0.04f, 0.04f, 0.04f, 1f)
            : Color.white;
    }
}
