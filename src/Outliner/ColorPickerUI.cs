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
    private static float[] proximity;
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
        proximity = null;

        builder.BeginRow(4f, TextAnchor.LowerLeft);
        builder.AddLabel("Color", "label_color_swatches");
        builder.AddFlexibleSpace();
        builder.AddImage((Sprite)null, 1f, 46f, "color_row_height");
        CustomUIElement heightSpacer = builder.Last;
        heightSpacer.SetFixedWidth(1f);
        heightSpacer.SetPreferredSize(1f, 46f);
        if (heightSpacer.image != null)
        {
            heightSpacer.image.color = Color.clear;
            heightSpacer.image.raycastTarget = false;
        }

        for (int i = 0; i < ModSettings.Palette.Length; i++)
        {
            string hex = ModSettings.Palette[i].Hex;
            Color color = ModSettings.ParseColor(hex, Color.white);

            builder.AddButton("", delegate
            {
                SelectColor(colorEntry, hex);
            }, "swatch_" + i);

            CustomUIElement element = builder.Last;
            element.SetFixedWidth(28f);
            element.SetPreferredSize(28f, 28f);
            if (element.image != null)
            {
                element.image.sprite = null;
                element.image.type = Image.Type.Simple;
            }

            element.SetImageColor(color);
            if (element.button != null)
            {
                element.button.transition = Selectable.Transition.None;
            }

            if (element.root != null)
            {
                element.root.AddComponent<SmoothSwatchSize>().Initialize(28f, 28f);
            }

            swatches.Add(new Swatch(hex, element, EnsureOutline(element, color, 2f, false)));
        }

        builder.AddIconButton(ResetIcon.Sprite, 26f, delegate
        {
            ResetColor(colorEntry);
        }, null, "reset_border_color");
        builder.Last.SetFixedWidth(26f);
        builder.Last.SetPreferredSize(26f, 26f);
        builder.Last.SetImageColor(Color.white);

        if (heightSpacer.root != null)
        {
            Transform rowTransform = heightSpacer.root.transform.parent;
            RectTransform row = rowTransform as RectTransform;
            if (row != null)
            {
                RectTransform[] roots = new RectTransform[swatches.Count];
                for (int i = 0; i < swatches.Count; i++)
                {
                    roots[i] = swatches[i].Element.root != null
                        ? swatches[i].Element.root.GetComponent<RectTransform>()
                        : null;
                }

                row.gameObject.AddComponent<ColorRowProximity>().Initialize(row, roots);
            }
        }

        builder.End();

        builder.BeginRow(4f, TextAnchor.MiddleLeft);
        builder.AddLabel("Custom hex", "label_custom_hex");
        builder.AddFlexibleSpace();
        builder.AddInput("", currentHex, null, "border_color");

        CustomUIElement hexInput = builder.Last;
        hexInputElement = hexInput;
        hexInput.SetFixedWidth(245f);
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

    private static void ResetColor(ConfigEntry<string> entry)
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
                swatch.Selection.enabled = active;
                if (active)
                {
                    Color swatchColor = ModSettings.ParseColor(swatch.Hex, Color.white);
                    swatch.Selection.effectColor = Contrast(swatchColor);
                    swatch.Selection.effectDistance = new Vector2(2f, -2f);
                }
            }
        }

        ApplySwatchSizes(swatches);
    }

    internal static void SetProximity(float[] values)
    {
        proximity = values;
        ApplySwatchSizes(activeSwatches);
    }

    private static void ApplySwatchSizes(List<Swatch> swatches)
    {
        if (swatches == null)
        {
            return;
        }

        for (int i = 0; i < swatches.Count; i++)
        {
            Swatch swatch = swatches[i];
            if (swatch.Element == null)
            {
                continue;
            }

            bool selected = string.Equals(swatch.Hex, selectedHex, System.StringComparison.OrdinalIgnoreCase);
            float hover = proximity != null && i < proximity.Length
                ? Mathf.Clamp01(proximity[i])
                : 0f;

            float size = 28f + (selected ? 4f : 0f) + (14f * hover);
            SmoothSwatchSize smooth = swatch.Element.root != null
                ? swatch.Element.root.GetComponent<SmoothSwatchSize>()
                : null;
            if (smooth != null)
            {
                smooth.SetTarget(size, size);
            }
            else
            {
                swatch.Element.SetFixedWidth(size);
                swatch.Element.SetPreferredSize(size, size);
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
