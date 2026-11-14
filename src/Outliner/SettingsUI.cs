using System;
using System.Globalization;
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
        AddResetButton(b, entry, delegate
        {
            ResetEntry(entry);
            WriteWidget(entry, widget);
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
        b.AddImage((Sprite)null, width, 42f, "width_preview");
        preview = b.Last;
        preview.SetFixedWidth(width);
        preview.SetPreferredSize(width, 42f);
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
        b.AddInput("Enter, F8, Insert...", ConfigEntry.Format(entry.BoxedValue), null, entry.Key);
        b.Last.SetFixedWidth(245f);
        CustomUIElement input = b.Last;
        if (input.input != null)
        {
            input.input.onEndEdit.AddListener(delegate(string value)
            {
                string normalized = ModSettings.NormalizeKey(value);
                input.SetString(normalized);
            });
        }

        AddResetButton(b, entry, delegate
        {
            ResetEntry(entry);
            input.SetString(ConfigEntry.Format(entry.BoxedValue));
        });
        b.End();
    }

    private static void AddResetButton(CustomUIBuilder b, ConfigEntry entry, Action callback)
    {
        b.AddButton("Reset", callback, "reset_" + entry.Key);
        b.Last.SetFixedWidth(58f);
        b.Last.SetPreferredSize(58f, 24f);
    }

    private static void ResizePreview(CustomUIElement preview, float value)
    {
        float width = Mathf.Clamp(value, 200f, 700f);
        preview.SetFixedWidth(width);
        preview.SetPreferredSize(width, 42f);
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
