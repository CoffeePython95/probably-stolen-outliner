using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Outliner;

/// <summary>
/// Compact color control for the generated mod settings window. The field is
/// filled with the chosen color, and clicking it opens a styled preset/hex
/// picker with the same selected-color border.
/// </summary>
internal static class ColorPickerUI
{
    internal const float HexInputWidth = 112f;
    internal const float PickerWidth = 268f;
    internal const float PickerHeight = 184f;
    internal const float FieldWidth = 168f;
    internal const float FieldHeight = 32f;

    private static readonly Color DarkBackground = new Color(0.035f, 0.04f, 0.055f, 0.99f);
    private static readonly Color DarkBorder = new Color(0.035f, 0.04f, 0.055f, 1f);
    private static readonly Color LightText = new Color(0.94f, 0.96f, 1f, 1f);

    private static readonly List<ColorField> Fields = new List<ColorField>();
    private static ColorField activePopup;

    internal sealed class SwatchState
    {
        internal CustomUIElement Element;
        internal string Hex;
        internal Color Color;
        internal Outline Border;
        internal bool Hovered;
    }

    internal sealed class ColorField
    {
        private readonly ConfigEntry<string> entry;
        private readonly CustomUIElement popup;
        private readonly CustomUIElement input;
        private readonly Image buttonBackground;
        private readonly Image outerBorder;
        private readonly Image innerBorder;
        private readonly TextMeshProUGUI buttonText;
        private readonly Outline popupBorder;
        private readonly CustomUIElement headerHex;
        private readonly List<SwatchState> swatches;
        private readonly Action<string> changed;
        private readonly RectTransform row;

        private string currentHex = "#FFFFFF";
        private Color currentColor = Color.white;
        private bool hovered;
        private bool updating;

        internal ColorField(
            ConfigEntry<string> entry,
            CustomUIElement popup,
            CustomUIElement input,
            Image buttonBackground,
            Image outerBorder,
            Image innerBorder,
            TextMeshProUGUI buttonText,
            Outline popupBorder,
            CustomUIElement headerHex,
            List<SwatchState> swatches,
            RectTransform row,
            Action<string> changed)
        {
            this.entry = entry;
            this.popup = popup;
            this.input = input;
            this.buttonBackground = buttonBackground;
            this.outerBorder = outerBorder;
            this.innerBorder = innerBorder;
            this.buttonText = buttonText;
            this.popupBorder = popupBorder;
            this.headerHex = headerHex;
            this.swatches = swatches;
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

        internal void SetHovered(bool value)
        {
            hovered = value;
            ApplyVisuals();
        }

        internal void SetSwatchHovered(SwatchState swatch, bool value)
        {
            if (swatch == null)
            {
                return;
            }

            swatch.Hovered = value;
            ApplySwatchVisual(swatch);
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

        private void UpdateDisplay(string hex, Color color, bool updateInput)
        {
            currentHex = hex;
            currentColor = color;
            ApplyVisuals();

            if (buttonText != null)
            {
                buttonText.text = hex;
            }

            if (popupBorder != null)
            {
                popupBorder.effectColor = color;
            }

            if (headerHex != null)
            {
                headerHex.SetText(hex);
                headerHex.SetTextColor(new Color(color.r, color.g, color.b, 1f));
            }

            RefreshSwatches(hex);

            if (updateInput && input != null)
            {
                input.SetString(hex);
                StyleHexInput(input, color);
            }
        }

        private void ApplyVisuals()
        {
            Color fieldBackground = FieldBackgroundFor(currentColor);
            Color border = currentColor;
            if (hovered)
            {
                fieldBackground = Color.Lerp(fieldBackground, currentColor, 0.16f);
                border = Color.Lerp(currentColor, Color.white, 0.12f);
            }

            if (buttonBackground != null)
            {
                buttonBackground.color = fieldBackground;
            }

            if (outerBorder != null)
            {
                outerBorder.color = border;
            }

            if (innerBorder != null)
            {
                innerBorder.color = border;
            }

            if (buttonText != null)
            {
                buttonText.color = new Color(
                    currentColor.r,
                    currentColor.g,
                    currentColor.b,
                    1f);
            }
        }

        private void ApplySwatchVisual(SwatchState swatch)
        {
            if (swatch == null)
            {
                return;
            }

            Color fill = swatch.Hovered
                ? Color.Lerp(swatch.Color, Color.white, 0.22f)
                : swatch.Color;
            SetButtonFill(swatch.Element, fill);

            if (swatch.Border == null)
            {
                return;
            }

            bool selected = string.Equals(
                swatch.Hex,
                currentHex,
                StringComparison.OrdinalIgnoreCase);
            bool active = selected || swatch.Hovered;
            swatch.Border.effectColor = active
                ? ContrastFor(fill)
                : DarkBorder;
            float distance = active ? 2f : 1f;
            swatch.Border.effectDistance = new Vector2(distance, -distance);
        }

        private void RefreshSwatches(string hex)
        {
            if (swatches == null)
            {
                return;
            }

            currentHex = hex;
            for (int i = 0; i < swatches.Count; i++)
            {
                ApplySwatchVisual(swatches[i]);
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
        builder.AddImage((Sprite)null, FieldWidth, FieldHeight, "color_picker_" + entry.Key);
        CustomUIElement fieldRoot = builder.Last;
        fieldRoot.SetFixedWidth(FieldWidth);
        fieldRoot.SetPreferredSize(FieldWidth, FieldHeight);

        Image buttonBackground = fieldRoot.image;
        if (buttonBackground == null && fieldRoot.root != null)
        {
            buttonBackground = fieldRoot.root.AddComponent<Image>();
        }

        if (buttonBackground != null)
        {
            buttonBackground.sprite = null;
            buttonBackground.type = Image.Type.Simple;
            buttonBackground.color = FieldBackgroundFor(currentColor);
            buttonBackground.raycastTarget = true;
        }

        Button clickButton = fieldRoot.root != null
            ? fieldRoot.root.GetComponent<Button>()
            : null;
        if (clickButton == null && fieldRoot.root != null)
        {
            clickButton = fieldRoot.root.AddComponent<Button>();
        }

        if (clickButton != null)
        {
            clickButton.targetGraphic = buttonBackground;
            clickButton.transition = Selectable.Transition.None;
            clickButton.onClick.AddListener(delegate { field?.Toggle(); });
        }

        if (fieldRoot.root != null)
        {
            HoverTintBehaviour hover = fieldRoot.root.AddComponent<HoverTintBehaviour>();
            hover.HoverChanged = delegate(bool value) { field?.SetHovered(value); };
        }

        Image outerBorder = CreateFieldBorder(
            fieldRoot.root != null ? fieldRoot.root.transform : null,
            0f,
            currentColor);
        Image innerBorder = CreateFieldBorder(
            fieldRoot.root != null ? fieldRoot.root.transform : null,
            2f,
            currentColor);
        TextMeshProUGUI buttonText = CreateFieldText(
            fieldRoot.root != null ? fieldRoot.root.transform : null,
            currentHex,
            currentColor);

        builder.End();

        builder.BeginPanel(
            PickerWidth,
            PickerHeight,
            TextAnchor.UpperLeft,
            10f,
            6f,
            "color_popup_" + entry.Key);
        CustomUIElement popup = builder.Last;
        if (popup.image != null)
        {
            popup.image.color = DarkBackground;
            popup.image.raycastTarget = true;
        }
        else if (popup.root != null)
        {
            Image background = popup.root.AddComponent<Image>();
            background.color = DarkBackground;
            background.raycastTarget = true;
        }

        Outline popupBorder = EnsureOutline(popup, currentColor, 1.5f, true);

        builder.BeginRow(4f, TextAnchor.MiddleLeft);
        builder.AddLabel("Choose colour", "color_title_" + entry.Key);
        CustomUIElement title = builder.Last;
        if (title.text != null)
        {
            title.text.fontSize = 15f;
            title.text.color = LightText;
            title.text.raycastTarget = false;
        }

        builder.AddFlexibleSpace();
        builder.AddLabel(currentHex, "color_current_" + entry.Key);
        CustomUIElement headerHex = builder.Last;
        if (headerHex.text != null)
        {
            headerHex.text.fontSize = 14f;
            headerHex.text.color = currentColor;
            headerHex.text.raycastTarget = false;
        }

        builder.End();

        List<SwatchState> swatches = new List<SwatchState>(16);
        for (int rowIndex = 0; rowIndex < 2; rowIndex++)
        {
            builder.BeginRow(4f, TextAnchor.MiddleLeft);
            for (int column = 0; column < 8; column++)
            {
                int index = (rowIndex * 8) + column;
                string hex = ModSettings.Palette[index].Hex;
                Color swatchColor = ModSettings.ParseColor(hex, Color.white);

                builder.AddButton(
                    "",
                    delegate { field?.Choose(hex); },
                    "swatch_" + entry.Key + "_" + index);
                CustomUIElement swatch = builder.Last;
                swatch.SetFixedWidth(24f);
                swatch.SetPreferredSize(24f, 24f);
                swatch.SetImageColor(swatchColor);
                SetButtonFill(swatch, swatchColor);
                if (swatch.button != null)
                {
                    swatch.button.transition = Selectable.Transition.None;
                }

                Outline border = EnsureOutline(swatch, DarkBorder, 1f, true);
                SwatchState state = new SwatchState
                {
                    Element = swatch,
                    Hex = hex,
                    Color = swatchColor,
                    Border = border
                };
                swatches.Add(state);
                if (swatch.root != null)
                {
                    HoverTintBehaviour hover = swatch.root.AddComponent<HoverTintBehaviour>();
                    hover.HoverChanged = delegate(bool value)
                    {
                        field?.SetSwatchHovered(state, value);
                    };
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

        field = new ColorField(
            entry,
            popup,
            input,
            buttonBackground,
            outerBorder,
            innerBorder,
            buttonText,
            popupBorder,
            headerHex,
            swatches,
            row,
            changed);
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

        if (element.image != null)
        {
            element.image.color = FieldBackgroundFor(color);
        }

        if (element.input != null && element.input.textComponent != null)
        {
            element.input.textComponent.color = new Color(color.r, color.g, color.b, 1f);
        }

        Outline border = EnsureOutline(element, color, 1.5f, true);
        if (border != null)
        {
            border.effectColor = color;
        }
    }

    private static Color FieldBackgroundFor(Color color)
    {
        return Color.Lerp(
            DarkBackground,
            new Color(color.r, color.g, color.b, 1f),
            0.12f);
    }

    internal static string NormalizeHex(string raw)
    {
        if (ModSettings.TryParseColor(raw, out Color color))
        {
            return "#" + ColorUtility.ToHtmlStringRGB(color);
        }

        return "#FFFFFF";
    }

    private static Color ContrastFor(Color color)
    {
        float luminance = (0.2126f * color.r) + (0.7152f * color.g) + (0.0722f * color.b);
        return luminance > 0.55f
            ? new Color(0.03f, 0.04f, 0.06f, 1f)
            : LightText;
    }

    private static void SetButtonFill(CustomUIElement element, Color color)
    {
        if (element == null)
        {
            return;
        }

        if (element.image != null)
        {
            element.image.color = color;
        }

        if (element.button != null && element.button.targetGraphic != null)
        {
            element.button.targetGraphic.color = color;
        }
    }

    private static Image CreateFieldBorder(Transform parent, float inset, Color color)
    {
        if (parent == null)
        {
            return null;
        }

        GameObject gameObject = new GameObject(
            "ColorFieldBorder",
            typeof(RectTransform),
            typeof(Image));
        RectTransform rect = gameObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);

        Image image = gameObject.GetComponent<Image>();
        image.sprite = GridOutline.GetRoundedSprite(1);
        image.type = Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TextMeshProUGUI CreateFieldText(
        Transform parent,
        string hex,
        Color color)
    {
        if (parent == null)
        {
            return null;
        }

        GameObject gameObject = new GameObject(
            "ColorFieldText",
            typeof(RectTransform),
            typeof(TextMeshProUGUI));
        RectTransform rect = gameObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(4f, 0f);
        rect.offsetMax = new Vector2(-4f, 0f);

        TextMeshProUGUI text = gameObject.GetComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null)
        {
            text.font = TMP_Settings.defaultFontAsset;
        }

        text.text = hex;
        text.fontSize = 17f;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.raycastTarget = false;
        return text;
    }

    private static Outline EnsureOutline(
        CustomUIElement element,
        Color color,
        float distance,
        bool enabled)
    {
        if (element == null)
        {
            return null;
        }

        Graphic target = element.button != null && element.button.targetGraphic != null
            ? element.button.targetGraphic
            : element.image;
        GameObject targetObject = target != null ? target.gameObject : element.root;
        if (targetObject == null)
        {
            return null;
        }

        Outline outline = targetObject.GetComponent<Outline>();
        if (outline == null)
        {
            outline = targetObject.AddComponent<Outline>();
        }

        outline.effectColor = color;
        outline.effectDistance = new Vector2(distance, -distance);
        outline.useGraphicAlpha = true;
        outline.enabled = enabled;
        return outline;
    }
}
