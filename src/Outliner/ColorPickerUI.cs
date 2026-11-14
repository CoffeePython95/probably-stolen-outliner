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

    private static int previewIndex;
    private static Outline previewOutline;
    private static CustomUIElement hexInputElement;
    private static List<Swatch> activeSwatches;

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
            element.SetFixedWidth(26f);
            element.SetPreferredSize(26f, 24f);
            if (element.image != null)
            {
                element.image.sprite = null;
                element.image.type = Image.Type.Simple;
            }

            element.SetImageColor(color);
            swatches.Add(new Swatch(hex, element, EnsureOutline(element, color, 2f, false)));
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
                }
            });
        }

        builder.End();

        builder.BeginRow(4f, TextAnchor.MiddleLeft);
        builder.AddLabel("Preview:", "label_outline_preview");
        builder.AddFlexibleSpace();
        builder.AddImage(NextPreviewSprite(), 64f, 64f, "outline_preview");

        CustomUIElement preview = builder.Last;
        if (preview.image != null)
        {
            preview.image.preserveAspect = true;
            preview.image.raycastTarget = false;
        }

        previewOutline = EnsureOutline(preview, currentColor, 2.5f, true);
        builder.End();

        RefreshSelection(swatches, currentHex, currentColor);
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
    }

    private static void RefreshSelection(List<Swatch> swatches, string selectedHex, Color selectedColor)
    {
        for (int i = 0; i < swatches.Count; i++)
        {
            Swatch swatch = swatches[i];
            bool active = string.Equals(swatch.Hex, selectedHex, System.StringComparison.OrdinalIgnoreCase);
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

            if (swatch.Element != null && swatch.Element.root != null)
            {
                swatch.Element.root.transform.localScale = active
                    ? new Vector3(1.18f, 1.18f, 1f)
                    : Vector3.one;
            }
        }

        if (previewOutline != null)
        {
            previewOutline.effectColor = selectedColor;
            previewOutline.enabled = true;
        }
    }

    private static void StyleHexInput(CustomUIElement element, Color color)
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

    private static Sprite NextPreviewSprite()
    {
        previewIndex++;
        Sprite sprite = null;

        // A changing sample of actual item art makes the preview useful. If
        // an atlas is unavailable, fall back to the game's built-in UI icons.
        switch (previewIndex % 4)
        {
            case 0:
                sprite = RenderHandler.TryLoadFromAtlas("Items/items_winemaking", "bottle5");
                break;
            case 1:
                sprite = RenderHandler.TryLoadFromAtlas("Items/items_backpack2", "simple_backpack_large");
                break;
            case 2:
                sprite = RenderHandler.TryLoadFromAtlas("Items/water_container4", "pitcher");
                break;
            case 3:
                sprite = RenderHandler.TryLoadFromAtlas("Items/items_winemaking", "illegal_yeast");
                break;
        }

        if (sprite != null)
        {
            return sprite;
        }

        CustomUIManager manager = CustomUIManager.Instance;
        if (manager == null)
        {
            return null;
        }

        Sprite[] fallback =
        {
            manager.spriteMagnifier,
            manager.spriteSetting,
            manager.spriteFile,
            manager.spriteWarning,
            manager.spriteGreenCheck
        };

        for (int i = 0; i < fallback.Length; i++)
        {
            Sprite candidate = fallback[(previewIndex + i) % fallback.Length];
            if (candidate != null)
            {
                return candidate;
            }
        }

        return null;
    }

    private static string NormalizeHex(string raw)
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
