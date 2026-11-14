using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Outliner;

/// <summary>
/// Replaces the auto-generated rows for Outliner's settings so every setting
/// can have its own reset button and richer previews.
/// </summary>
internal static class SettingsUI
{
    internal static void Build(CustomUIBuilder builder, ModConfig config, ConfigEntry entry)
    {
        switch (entry.Key)
        {
            case "border_color":
                ColorPickerUI.Build(builder, entry);
                break;
            case "panel_width":
                BuildWidth(builder, entry);
                break;
            case "toggle_key":
                BuildKey(builder, config, entry);
                break;
            case "border_width":
                BuildGeneric(builder, config, entry);
                PreviewUI.SetWidth(entry.BoxedValue is float width ? width : 2f);
                PreviewUI.Build(builder);
                break;
            default:
                BuildGeneric(builder, config, entry);
                break;
        }
    }

    private static void BuildGeneric(CustomUIBuilder b, ModConfig config, ConfigEntry entry)
    {
        b.BeginRow(4f, TextAnchor.MiddleLeft);
        AddLabel(b, config, entry);
        b.AddFlexibleSpace();

        Type type = entry.ValueType;
        object boxed = entry.BoxedValue;
        if (type == typeof(bool))
        {
            b.AddToggle("", (bool)boxed, null, entry.Key);
        }
        else if (IsNumber(type) && entry.HasRange)
        {
            b.AddSlider(
                entry.Min,
                entry.Max,
                Convert.ToSingle(boxed, CultureInfo.InvariantCulture),
                null,
                type == typeof(int),
                entry.Key);
            b.Last.SetFixedWidth(224f);
        }
        else if (entry.Choices != null && entry.Choices.Length > 0)
        {
            b.AddDropdown(
                entry.Choices,
                Mathf.Max(0, Array.IndexOf(entry.Choices, ConfigEntry.Format(boxed))),
                null,
                entry.Key);
            b.Last.SetFixedWidth(245f);
        }
        else
        {
            b.AddInput("", ConfigEntry.Format(boxed), null, entry.Key);
            b.Last.SetFixedWidth(245f);
        }

        CustomUIElement widget = b.Last;
        if (entry.Key == "border_width")
        {
            widget.OnSlider(delegate(float value)
            {
                PreviewUI.SetWidth(value);
            });
        }

        AddResetButton(b, entry, delegate
        {
            ResetEntry(entry);
            WriteWidget(entry, widget);
            if (entry.Key == "border_width")
            {
                PreviewUI.SetWidth(entry.BoxedValue is float width ? width : 2f);
            }
        });
        b.End();
    }

    private static void BuildWidth(CustomUIBuilder b, ConfigEntry entry)
    {
        int width = entry.BoxedValue is int value ? Mathf.Clamp(value, 200, 700) : 320;

        b.BeginRow(4f, TextAnchor.MiddleLeft);
        AddLabel(b, null, entry);
        b.AddFlexibleSpace();
        b.AddSlider(200f, 700f, width, null, wholeNumbers: true, entry.Key);
        b.Last.SetFixedWidth(224f);
        CustomUIElement slider = b.Last;

        CustomUIElement preview = null;
        AddResetButton(b, entry, delegate
        {
            ResetEntry(entry);
            int defaultWidth = entry.BoxedValue is int value ? value : 320;
            slider.SetFloat(defaultWidth);
            if (preview != null)
            {
                ResizePreview(preview, defaultWidth);
            }
        });
        b.End();

        b.BeginRow(4f, TextAnchor.MiddleLeft);
        b.AddLabel("Preview:", "label_width_preview");
        b.End();

        b.BeginRow(0f, TextAnchor.MiddleLeft);
        b.AddImage((Sprite)null, width * PreviewUI.VisualScale, 42f * PreviewUI.VisualScale, "width_preview");
        preview = b.Last;
        if (preview.image != null)
        {
            preview.image.sprite = null;
            preview.image.type = Image.Type.Simple;
            preview.image.raycastTarget = false;
            preview.SetImageColor(new Color(0.065f, 0.07f, 0.08f, 0.95f));
        }

        if (preview.root != null)
        {
            Outline border = preview.root.GetComponent<Outline>();
            if (border == null)
            {
                border = preview.root.AddComponent<Outline>();
            }

            border.effectColor = ModSettings.BorderColor;
            border.effectDistance = new Vector2(1f, -1f);
            border.useGraphicAlpha = true;
            CreateSearchPreview(preview.root.transform);
            ResizePreview(preview, width);
        }

        b.End();

        slider.OnSlider(delegate(float value)
        {
            ResizePreview(preview, value);
        });
    }

    private static void BuildKey(CustomUIBuilder b, ModConfig config, ConfigEntry entry)
    {
        b.BeginRow(4f, TextAnchor.MiddleLeft);
        AddLabel(b, config, entry);
        b.AddFlexibleSpace();

        ConfigEntry<string> textEntry = entry as ConfigEntry<string>;
        KeyCaptureBehaviour capture = null;
        b.AddButton(ModSettings.HotkeyName, delegate
        {
            capture?.BeginCapture();
        }, "toggle_key_button");
        CustomUIElement keyButton = b.Last;
        keyButton.SetFixedWidth(245f);
        keyButton.SetPreferredSize(245f, 34f);
        if (keyButton.text != null)
        {
            keyButton.text.alignment = TextAlignmentOptions.Center;
            keyButton.text.enableWordWrapping = false;
            keyButton.text.overflowMode = TextOverflowModes.Overflow;
            keyButton.text.fontSize = 18f;
        }

        if (keyButton.root != null)
        {
            capture = keyButton.root.AddComponent<KeyCaptureBehaviour>();
            capture.Initialize(keyButton, delegate(string key)
            {
                textEntry?.Set(key);
            });
        }

        AddResetButton(b, entry, delegate
        {
            ResetEntry(entry);
            string key = ConfigEntry.Format(entry.BoxedValue);
            keyButton.SetText(key);
            if (capture != null)
            {
                capture.SetLabel(key);
            }
        });
        b.End();
    }

    private static void AddResetButton(CustomUIBuilder b, ConfigEntry entry, Action callback)
    {
        b.AddIconButton(ResetIcon.Sprite, 26f, callback, null, "reset_" + entry.Key);
        b.Last.SetFixedWidth(26f);
        b.Last.SetPreferredSize(26f, 26f);
        b.Last.SetImageColor(Color.white);
    }
    private static void ResizePreview(CustomUIElement preview, float value)
    {
        float width = Mathf.Clamp(value, 200f, 700f) * PreviewUI.VisualScale;
        float height = 42f * PreviewUI.VisualScale;
        preview.SetFixedWidth(width);
        preview.SetPreferredSize(width, height);
        RectTransform rect = preview.root != null
            ? preview.root.GetComponent<RectTransform>()
            : null;
        if (rect != null)
        {
            rect.sizeDelta = new Vector2(width, height);
        }
    }

    private static void CreateSearchPreview(Transform parent)
    {
        float scale = PreviewUI.VisualScale;

        Image field = CreateImage("SearchPreviewField", parent, new Color(0.55f, 0.55f, 0.55f, 0.95f));
        RectTransform fieldRect = field.rectTransform;
        fieldRect.anchorMin = Vector2.zero;
        fieldRect.anchorMax = Vector2.one;
        fieldRect.pivot = new Vector2(0.5f, 0.5f);
        fieldRect.offsetMin = new Vector2(34f * scale, 7f * scale);
        fieldRect.offsetMax = new Vector2(-8f * scale, -7f * scale);

        CustomUIManager manager = CustomUIManager.Instance;
        if (manager != null && manager.spriteMagnifier != null)
        {
            Image icon = CreateImage("SearchPreviewIcon", parent, Color.white);
            RectTransform iconRect = icon.rectTransform;
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.sizeDelta = new Vector2(16f * scale, 16f * scale);
            iconRect.anchoredPosition = new Vector2(10f * scale, 0f);
            icon.sprite = manager.spriteMagnifier;
            icon.preserveAspect = true;
        }

        if (TMP_Settings.defaultFontAsset != null)
        {
            GameObject textObject = new GameObject("SearchPreviewPlaceholder", typeof(RectTransform), typeof(TextMeshProUGUI));
            RectTransform textRect = textObject.GetComponent<RectTransform>();
            textRect.SetParent(fieldRect, false);
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(12f * scale, 0f);
            textRect.offsetMax = new Vector2(-8f * scale, 0f);
            TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
            text.font = TMP_Settings.defaultFontAsset;
            text.fontSize = 16f * scale;
            text.text = "Search items or tags...";
            text.color = new Color(0.88f, 0.88f, 0.88f, 0.65f);
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.raycastTarget = false;
        }
    }

    private static Image CreateImage(string name, Transform parent, Color color)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform rect = gameObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        Image image = gameObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static void ResetEntry(ConfigEntry entry)
    {
        if (entry is ConfigEntry<bool> boolean)
        {
            boolean.Reset();
        }
        else if (entry is ConfigEntry<int> integer)
        {
            integer.Reset();
        }
        else if (entry is ConfigEntry<float> number)
        {
            number.Reset();
        }
        else if (entry is ConfigEntry<string> text)
        {
            text.Reset();
        }
    }
    private static void WriteWidget(ConfigEntry entry, CustomUIElement widget)
    {
        if (widget == null)
        {
            return;
        }

        if (entry.ValueType == typeof(bool))
        {
            widget.SetBool((bool)entry.BoxedValue);
        }
        else if (IsNumber(entry.ValueType) && entry.HasRange)
        {
            widget.SetFloat(Convert.ToSingle(entry.BoxedValue, CultureInfo.InvariantCulture));
        }
        else if (entry.Choices != null && entry.Choices.Length > 0)
        {
            widget.SetIndex(Mathf.Max(0, Array.IndexOf(entry.Choices, ConfigEntry.Format(entry.BoxedValue))));
        }
        else
        {
            widget.SetString(ConfigEntry.Format(entry.BoxedValue));
        }
    }

    private static void AddLabel(CustomUIBuilder b, ModConfig config, ConfigEntry entry)
    {
        string text = Safe(entry.Label, entry.Key);
        if (entry.Tooltip != null)
        {
            string id = "outliner:" + (config != null ? config.ModId : "config") + ":" + entry.Key;
            TMPIconHover.CustomLinks[id] = entry.Tooltip;
            text = text + " <link=\"" + id + "\"><sprite name=\"info\" tint=1></link>";
        }

        b.AddLabel(text, "label_" + entry.Key);
    }

    private static bool IsNumber(Type type)
    {
        return type == typeof(int) || type == typeof(float);
    }

    private static string Safe(Func<string> getter, string fallback)
    {
        if (getter == null)
        {
            return fallback;
        }

        try
        {
            return getter();
        }
        catch
        {
            return fallback;
        }
    }
}
