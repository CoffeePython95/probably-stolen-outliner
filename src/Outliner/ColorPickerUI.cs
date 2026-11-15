using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Outliner;

/// <summary>
/// Compact color control for the generated mod settings window. A color field
/// shows one colored rectangle with its hex value; clicking it opens a small
/// preset/hex picker. Choosing a preset or entering a valid hex closes it.
/// </summary>
internal static class ColorPickerUI
{
    internal const float HexInputWidth = 112f;
    internal const float PickerWidth = 248f;
    internal const float PickerHeight = 148f;
    internal const float FieldWidth = 168f;
    internal const float FieldHeight = 32f;

    private static readonly Color DarkButton = new Color(0.055f, 0.06f, 0.08f, 0.98f);
    private static readonly List<ColorField> Fields = new List<ColorField>();
    private static ColorField activePopup;

    internal sealed class ColorField
    {
        private readonly ConfigEntry<string> entry;
        private readonly CustomUIElement button;
        private readonly CustomUIElement popup;
        private readonly CustomUIElement input;
        private readonly Image swatch;
        private readonly Action<string> changed;
        private readonly RectTransform row;

        private bool updating;

        internal ColorField(
            ConfigEntry<string> entry,
            CustomUIElement button,
            CustomUIElement popup,
            CustomUIElement input,
            Image swatch,
            RectTransform row,
            Action<string> changed)
        {
            this.entry = entry;
            this.button = button;
            this.popup = popup;
            this.input = input;
            this.swatch = swatch;
            this.row = row;
            this.changed = changed;
        }

        internal RectTransform Row => row;
        internal RectTransform PopupRoot => popup != null && popup.root != null
            ? popup.root.transform as RectTransform
            : null;

        internal void Toggle()
        {
            if (popup == null || popup.root == null)
            {
                return;
            }

            if (activePopup != null && !ReferenceEquals(activePopup, this))
            {
                activePopup.Close();
            }

            bool open = !popup.root.activeSelf;
            if (open)
            {
                Refresh();
            }

            popup.SetVisible(open);
            activePopup = open ? this : null;
            if (!open)
            {
                Refresh();
            }

            RebuildLayout();
        }

        internal void Choose(string raw)
        {
            if (!ModSettings.TryParseColor(raw, out Color color) ||
                !(entry is ConfigEntry<string> colorEntry))
            {
                return;
            }

            string hex = NormalizeHex(raw);
            updating = true;
            colorEntry.Set(hex);
            UpdateDisplay(hex, color, updateInput: true);
            updating = false;
            changed?.Invoke(hex);
            Close();
        }

        internal void Reset()
        {
            entry.Reset();
            updating = true;
            Refresh();
            updating = false;
            changed?.Invoke(NormalizeHex(entry.Value));
            Close();
        }

        internal void Refresh()
        {
            string hex = NormalizeHex(entry.Value);
            Color color = ModSettings.ParseColor(hex, Color.white);
            updating = true;
            UpdateDisplay(hex, color, updateInput: true);
            updating = false;
        }

        internal void RefreshFromWidget()
        {
            if (input == null)
            {
                return;
            }

            string hex = NormalizeHex(input.GetString());
            Color color = ModSettings.ParseColor(hex, Color.white);
            UpdateDisplay(hex, color, updateInput: false);
            Close();
        }

        private void UpdateDisplay(string hex, Color color, bool updateInput)
        {
            if (button != null)
            {
                button.SetImageColor(DarkButton);
                if (button.text != null)
                {
                    button.text.text = hex;
                    button.text.color = Color.white;
                    button.text.alignment = TMPro.TextAlignmentOptions.MidlineLeft;
                    button.text.margin = new Vector4(40f, 0f, 8f, 0f);
                    button.text.raycastTarget = false;
                }
            }

            if (swatch != null)
            {
                swatch.color = color;
            }

            if (updateInput && input != null)
            {
                input.SetString(hex);
                StyleHexInput(input, color);
            }
        }

        internal void OnTyped(string raw)
        {
            if (updating || !ModSettings.TryParseColor(raw, out Color color))
            {
                return;
            }

            string hex = NormalizeHex(raw);
            updating = true;
            entry.Set(hex);
            UpdateDisplay(hex, color, updateInput: false);
            updating = false;
            changed?.Invoke(hex);
        }

        internal void OnEndEdit(string raw)
        {
            if (updating)
            {
                return;
            }

            if (!ModSettings.TryParseColor(raw, out Color color))
            {
                Refresh();
                return;
            }

            // Keep the picker open on focus loss so clicking the compact field
            // can close it without the focus event immediately reopening it.
            string hex = NormalizeHex(raw);
            updating = true;
            entry.Set(hex);
            UpdateDisplay(hex, color, updateInput: true);
            updating = false;
            changed?.Invoke(hex);
        }

        internal void OnSubmit(string raw)
        {
            if (!updating)
            {
                Choose(raw);
            }
        }

        private void Close()
        {
            if (popup != null)
            {
                popup.SetVisible(false);
            }

            if (ReferenceEquals(activePopup, this))
            {
                activePopup = null;
            }

            RebuildLayout();
        }

        private void RebuildLayout()
        {
            Transform parent = popup != null && popup.root != null
                ? popup.root.transform.parent
                : null;
            if (parent is RectTransform rect)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
            }
        }
    }

    internal static void BeginWindow()
    {
        Fields.Clear();
        activePopup = null;
    }

    internal static void RefreshFieldsFromWidgets()
    {
        for (int i = 0; i < Fields.Count; i++)
        {
            Fields[i]?.RefreshFromWidget();
        }
    }

    internal static ColorField Build(
        CustomUIBuilder builder,
        ConfigEntry entry,
        Action<string> changed = null)
    {
        if (!(entry is ConfigEntry<string> colorEntry))
        {
            return null;
        }

        return BuildField(
            builder,
            colorEntry,
            "Color",
            indent: false,
            changed);
    }

    internal static ColorField BuildField(
        CustomUIBuilder builder,
        ConfigEntry<string> entry,
        string label,
        bool indent,
        Action<string> changed)
    {
        if (builder == null || entry == null)
        {
            return null;
        }

        string currentHex = NormalizeHex(entry.Value);
        Color currentColor = ModSettings.ParseColor(currentHex, Color.white);
        ColorField field = null;

        builder.BeginRow(4f, TextAnchor.MiddleLeft);
        RectTransform row = builder.CurrentContainer;
        if (indent)
        {
            builder.AddSpace(24f);
        }

        builder.AddLabel(label, "label_color_" + entry.Key);
        builder.AddFlexibleSpace();
        builder.AddButton("", delegate { field?.Toggle(); }, "color_picker_" + entry.Key);
        CustomUIElement button = builder.Last;
        button.SetFixedWidth(FieldWidth);
        button.SetPreferredSize(FieldWidth, FieldHeight);
        button.SetImageColor(DarkButton);
        if (button.button != null)
        {
            button.button.transition = Selectable.Transition.None;
        }

        Image fieldSwatch = null;
        if (button.root != null)
        {
            GameObject swatchObject = new GameObject(
                "OutlinerColorSwatch",
                typeof(RectTransform),
                typeof(Image));
            RectTransform swatchRect = swatchObject.GetComponent<RectTransform>();
            swatchRect.SetParent(button.root.transform, false);
            swatchRect.anchorMin = new Vector2(0f, 0.5f);
            swatchRect.anchorMax = new Vector2(0f, 0.5f);
            swatchRect.pivot = new Vector2(0f, 0.5f);
            swatchRect.anchoredPosition = new Vector2(8f, 0f);
            swatchRect.sizeDelta = new Vector2(24f, 24f);

            fieldSwatch = swatchObject.GetComponent<Image>();
            fieldSwatch.color = currentColor;
            fieldSwatch.raycastTarget = false;
        }

        if (button.text != null)
        {
            button.text.alignment = TMPro.TextAlignmentOptions.MidlineLeft;
            button.text.margin = new Vector4(40f, 0f, 8f, 0f);
            button.text.fontSize = 17f;
            button.text.color = Color.white;
            button.text.enableWordWrapping = false;
            button.text.raycastTarget = false;
        }

        builder.End();

        builder.BeginPanel(
            PickerWidth,
            PickerHeight,
            TextAnchor.UpperLeft,
            8f,
            4f,
            "color_popup_" + entry.Key);
        CustomUIElement popup = builder.Last;
        Color popupBackground = new Color(0.045f, 0.05f, 0.065f, 0.98f);
        if (popup.image != null)
        {
            popup.image.color = popupBackground;
            popup.image.raycastTarget = true;
        }
        else if (popup.root != null)
        {
            Image background = popup.root.AddComponent<Image>();
            background.color = popupBackground;
            background.raycastTarget = true;
        }

        for (int rowIndex = 0; rowIndex < 2; rowIndex++)
        {
            builder.BeginRow(4f, TextAnchor.MiddleLeft);
            for (int column = 0; column < 8; column++)
            {
                int index = (rowIndex * 8) + column;
                string hex = ModSettings.Palette[index].Hex;
                Color swatchColor = ModSettings.ParseColor(hex, Color.white);

                builder.AddButton("", delegate { field?.Choose(hex); }, "swatch_" + entry.Key + "_" + index);
                CustomUIElement swatch = builder.Last;
                swatch.SetFixedWidth(22f);
                swatch.SetPreferredSize(22f, 22f);
                swatch.SetImageColor(swatchColor);
                if (swatch.button != null)
                {
                    swatch.button.transition = Selectable.Transition.None;
                }
            }

            builder.End();
        }

        builder.BeginRow(4f, TextAnchor.MiddleLeft);
        builder.AddLabel("Hex", "label_hex_" + entry.Key);
        builder.AddFlexibleSpace();
        builder.AddInput("", currentHex, null, entry.Key);
        CustomUIElement input = builder.Last;
        input.SetFixedWidth(HexInputWidth);
        StyleHexInput(input, currentColor);
        builder.End();

        builder.End();
        popup.SetVisible(false);

        field = new ColorField(entry, button, popup, input, fieldSwatch, row, changed);
        Fields.Add(field);
        if (input.input != null)
        {
            input.input.onValueChanged.AddListener(field.OnTyped);
            input.input.onEndEdit.AddListener(field.OnEndEdit);
            input.input.onSubmit.AddListener(field.OnSubmit);
        }

        field.Refresh();
        return field;
    }

    internal static void StyleHexInput(CustomUIElement element, Color color)
    {
        if (element == null)
        {
            return;
        }

        if (element.input != null && element.input.textComponent != null)
        {
            // Keep the hex text readable even when the selected color itself is
            // dark; the swatch and input border carry the color instead.
            element.input.textComponent.color = new Color(0.92f, 0.94f, 0.98f, 1f);
        }

        Outline border = EnsureOutline(element, color, 2f, true);
        if (border != null)
        {
            border.effectColor = color;
        }
    }

    internal static string NormalizeHex(string raw)
    {
        if (ModSettings.TryParseColor(raw, out Color color))
        {
            return "#" + ColorUtility.ToHtmlStringRGB(color);
        }

        return "#FFFFFF";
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

}
