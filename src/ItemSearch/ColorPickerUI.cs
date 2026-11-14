using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ItemSearch;

/// <summary>
/// Replaces the plain color-preset dropdown with actual color swatches in the
/// game's generated mod settings window.
/// </summary>
internal static class ColorPickerUI
{
    private sealed class Swatch
    {
        internal readonly string Choice;
        internal readonly CustomUIElement Element;
        internal readonly Outline Selection;

        internal Swatch(string choice, CustomUIElement element, Outline selection)
        {
            Choice = choice;
            Element = element;
            Selection = selection;
        }
    }

    internal static void Build(CustomUIBuilder builder, ConfigEntry entry)
    {
        if (!(entry is ConfigEntry<string> stringEntry))
        {
            return;
        }

        List<Swatch> swatches = new List<Swatch>();
        builder.BeginRow(4f, TextAnchor.MiddleLeft);
        builder.AddLabel("Color", "label_color_swatches");
        builder.AddFlexibleSpace();

        for (int i = 1; i < ModSettings.PaletteChoices.Length; i++)
        {
            string choice = ModSettings.PaletteChoices[i];
            Color color = ModSettings.GetPaletteColor(choice);
            string selected = choice;

            builder.AddButton("", delegate
            {
                Select(stringEntry, selected, swatches);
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
            swatches.Add(new Swatch(choice, element, EnsureSelectionOutline(element)));
        }

        builder.AddButton("Custom", delegate
        {
            Select(stringEntry, ModSettings.CustomColorChoice, swatches);
        }, "swatch_custom");

        CustomUIElement custom = builder.Last;
        custom.SetFixedWidth(62f);
        custom.SetPreferredSize(62f, 24f);
        swatches.Add(new Swatch(
            ModSettings.CustomColorChoice,
            custom,
            EnsureSelectionOutline(custom)));

        builder.End();
        Refresh(stringEntry.Value, swatches);
    }

    private static void Select(
        ConfigEntry<string> entry,
        string choice,
        List<Swatch> swatches)
    {
        entry.Set(choice);
        Refresh(choice, swatches);
    }

    private static void Refresh(string selected, List<Swatch> swatches)
    {
        for (int i = 0; i < swatches.Count; i++)
        {
            Swatch swatch = swatches[i];
            bool active = swatch.Choice == selected;
            if (swatch.Selection == null)
            {
                continue;
            }

            swatch.Selection.enabled = active;
            if (active)
            {
                Color color = ModSettings.GetPaletteColor(swatch.Choice);
                float luminance = (0.299f * color.r) + (0.587f * color.g) + (0.114f * color.b);
                swatch.Selection.effectColor = luminance > 0.55f
                    ? new Color(0.04f, 0.04f, 0.04f, 1f)
                    : Color.white;
            }
        }
    }

    private static Outline EnsureSelectionOutline(CustomUIElement element)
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

        outline.effectDistance = new Vector2(1f, -1f);
        outline.useGraphicAlpha = true;
        outline.enabled = false;
        return outline;
    }
}
