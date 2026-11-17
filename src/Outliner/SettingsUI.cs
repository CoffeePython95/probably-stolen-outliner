using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Outliner;

/// <summary>
/// Replaces the auto-generated rows for Outliner's settings so the rows can
/// show richer previews. Each section ends with one reset button at the
/// bottom-right; the individual rows no longer do.
/// </summary>
internal static class SettingsUI
{
    private sealed class WarningUiState
    {
        internal bool OutlineEnabled;
        internal bool IconEnabled;
        internal readonly List<RectTransform> OutlineRows = new List<RectTransform>();
        internal readonly List<RectTransform> IconRows = new List<RectTransform>();
    }

    private static readonly Dictionary<WarningKind, WarningUiState> WarningStates =
        new Dictionary<WarningKind, WarningUiState>();
    private static readonly Dictionary<string, List<Action>> SectionResets =
        new Dictionary<string, List<Action>>();

    private static ModConfig currentConfig;
    private static string currentSection;
    private static RectTransform gridRoundingRow;

    internal static string CurrentSection => currentSection;

    /// <summary>
    /// Called when the Outliner settings window starts building. The section
    /// callbacks reference the previous window's widgets, so drop them before a
    /// reopened window registers the new ones.
    /// </summary>
    internal static void BeginWindow()
    {
        SectionResets.Clear();
        ColorPickerUI.BeginWindow();
        currentConfig = null;
        currentSection = null;
        gridRoundingRow = null;
    }

    internal static void BeginSection(string section)
    {
        if (string.IsNullOrEmpty(section))
        {
            return;
        }

        SectionResets[section] = new List<Action>();
        currentSection = section;
    }

    /// <summary>
    /// Resets one whole section. Entries are reset first so rows without a
    /// custom widget (for example the hidden search-box position) are covered,
    /// then the registered row callbacks refresh labels, previews, swatches and
    /// the priority list.
    /// </summary>
    internal static void ResetSection(string section)
    {
        if (string.IsNullOrEmpty(section))
        {
            return;
        }

        ModConfig config = currentConfig;
        if (config == null)
        {
            try
            {
                config = ModHelper.GetConfig(ModEntry.ModId);
            }
            catch
            {
                config = null;
            }
        }

        if (config != null)
        {
            foreach (ConfigEntry entry in config.Entries)
            {
                if (entry != null && entry.Section == section)
                {
                    ResetEntry(entry);
                }
            }
        }

        if (SectionResets.TryGetValue(section, out List<Action> callbacks))
        {
            for (int i = 0; i < callbacks.Count; i++)
            {
                try
                {
                    callbacks[i]?.Invoke();
                }
                catch (Exception ex)
                {
                    ModEntry.Error(ex, "Could not reset settings section '" + section + "'");
                }
            }
        }

        PreviewUI.SetColor(ModSettings.BorderColor);
        PreviewUI.SetWidth(ModSettings.BorderWidth);
        WarningPreviewUI.RefreshAll();

        // Apply the reset to the live inventory immediately instead of waiting
        // for the next periodic warning/search refresh.
        try
        {
            SearchController.OnStorageTabChanged();
        }
        catch (Exception ex)
        {
            ModEntry.Error(ex, "Could not refresh outlines after resetting '" + section + "'");
        }
    }

    internal static void Build(CustomUIBuilder builder, ModConfig config, ConfigEntry entry)
    {
        currentConfig = config;
        currentSection = entry.Section;

        switch (entry.Key)
        {
            case "grid_outlines":
                BuildOutlineStyle(builder, entry);
                break;
            case "grid_rounding":
                BuildGridRounding(builder, entry);
                break;
            case "border_color":
                ColorPickerUI.ColorField colorField = ColorPickerUI.Build(
                    builder,
                    entry,
                    delegate(string hex)
                    {
                        PreviewUI.SetColor(ModSettings.ParseColor(hex, Color.white));
                        OutlineController.RefreshAll();
                    });
                AddResetButton(builder, entry, delegate
                {
                    colorField?.Reset();
                });
                PreviewUI.SetColor(ModSettings.BorderColor);
                break;
            case "panel_width":
                BuildWidth(builder, entry);
                break;
            case "toggle_key":
                BuildKey(builder, config, entry);
                break;
            case "border_width":
                BuildPixelWidth(builder, entry, PreviewUI.SetWidth);
                PreviewUI.SetWidth(ModSettings.BorderWidth);
                break;
            case "customer_color":
                BuildWarningColor(builder, entry, indent: false);
                break;
            case "customer_stolen_color":
                BuildWarningColor(
                    builder,
                    entry,
                    indent: false,
                    colorLabel: "Stolen color");
                break;
            case "customer_contraband_color":
                BuildWarningColor(
                    builder,
                    entry,
                    indent: false,
                    colorLabel: "Contraband color");
                break;
            case "customer_width":
                BuildPixelWidth(builder, entry, null);
                break;
            case "customer_outline":
                BuildCustomerOutline(builder, config, entry);
                break;
            case "warning_power_color":
            case "warning_machine_blocked_color":
            case "warning_stolen_color":
            case "warning_contraband_color":
            case "warning_broken_color":
            case "warning_output_ready_color":
                BuildWarningColor(builder, entry);
                break;
            case "warning_power_width":
            case "warning_machine_blocked_width":
            case "warning_stolen_width":
            case "warning_contraband_width":
            case "warning_broken_width":
            case "warning_output_ready_width":
                BuildPixelWidth(builder, entry, null, indent: true);
                break;
            case "warning_power_outline":
            case "warning_machine_blocked_outline":
            case "warning_stolen_outline":
            case "warning_contraband_outline":
            case "warning_broken_outline":
            case "warning_output_ready_outline":
            case "warning_power_icon":
            case "warning_machine_blocked_icon":
            case "warning_stolen_icon":
            case "warning_contraband_icon":
            case "warning_broken_icon":
            case "warning_output_ready_icon":
            case "warning_power_containers":
            case "warning_machine_blocked_containers":
            case "warning_stolen_containers":
            case "warning_contraband_containers":
            case "warning_broken_containers":
            case "warning_output_ready_containers":
                BuildWarningToggle(builder, config, entry);
                break;
            case "warning_priority":
                BuildPriority(builder, entry);
                break;
            default:
                BuildGeneric(builder, config, entry);
                break;
        }
    }

    private static void BuildOutlineStyle(CustomUIBuilder b, ConfigEntry entry)
    {
        if (!(entry is ConfigEntry<bool> boolEntry))
        {
            return;
        }

        b.BeginRow(4f, TextAnchor.MiddleLeft);
        AddLabel(b, null, entry);
        b.AddFlexibleSpace();
        b.AddToggle("", boolEntry.Value, null, entry.Key);
        CustomUIElement toggle = b.Last;
        toggle.OnToggle(delegate(bool enabled)
        {
            boolEntry.Set(enabled);
            RefreshOutlineStyle();
        });

        AddResetButton(b, entry, delegate
        {
            ResetEntry(entry);
            WriteWidget(entry, toggle);
            RefreshOutlineStyle();
        });
        b.End();
        ApplyOutlineStyleRows();
    }

    private static void BuildGridRounding(CustomUIBuilder b, ConfigEntry entry)
    {
        int value = Mathf.Clamp(
            entry.BoxedValue is int current ? current : 2,
            0,
            6);

        b.BeginRow(4f, TextAnchor.MiddleLeft);
        RectTransform row = b.CurrentContainer;
        gridRoundingRow = row;
        AddLabel(b, null, entry);
        b.AddFlexibleSpace();
        b.AddSlider(0f, 6f, value, null, wholeNumbers: true, entry.Key);
        b.Last.SetFixedWidth(185f);
        CustomUIElement slider = b.Last;

        b.AddLabel(value.ToString(CultureInfo.InvariantCulture) + " px", "value_" + entry.Key);
        CustomUIElement valueLabel = b.Last;
        valueLabel.SetFixedWidth(48f);

        AddResetButton(b, entry, delegate
        {
            ResetEntry(entry);
            int fallback = entry.BoxedValue is int resetValue
                ? Mathf.Clamp(resetValue, 0, 6)
                : 2;
            slider.SetFloat(fallback);
            valueLabel.SetText(fallback.ToString(CultureInfo.InvariantCulture) + " px");
            WarningPreviewUI.RefreshAll();
            OutlineController.RefreshAll();
            ApplyOutlineStyleRows();
        });
        b.End();

        slider.OnSlider(delegate(float raw)
        {
            int px = Mathf.Clamp(Mathf.RoundToInt(raw), 0, 6);
            valueLabel.SetText(px.ToString(CultureInfo.InvariantCulture) + " px");
            if (entry is ConfigEntry<int> roundingEntry)
            {
                roundingEntry.Set(px);
            }

            WarningPreviewUI.RefreshAll();
            OutlineController.RefreshAll();
        });

        ApplyOutlineStyleRows();
    }

    private static void ApplyOutlineStyleRows()
    {
        if (gridRoundingRow != null)
        {
            SetWarningRowEnabled(gridRoundingRow, ModSettings.GridOutlines);
        }
    }

    private static void RefreshOutlineStyle()
    {
        ApplyOutlineStyleRows();
        WarningPreviewUI.RefreshAll();
        OutlineController.RefreshAll();
    }

    private static void BuildPixelWidth(
        CustomUIBuilder b,
        ConfigEntry entry,
        Action<float> changed,
        bool indent = false)
    {
        int value = Mathf.Clamp(
            Mathf.RoundToInt(Convert.ToSingle(entry.BoxedValue, CultureInfo.InvariantCulture)),
            1,
            3);

        b.BeginRow(4f, TextAnchor.MiddleLeft);
        RectTransform row = b.CurrentContainer;
        if (indent)
        {
            b.AddSpace(24f);
        }

        AddLabel(b, null, entry);
        b.AddFlexibleSpace();
        b.AddSlider(1f, 3f, value, null, wholeNumbers: true, entry.Key);
        b.Last.SetFixedWidth(185f);
        CustomUIElement slider = b.Last;

        b.AddLabel(value.ToString(CultureInfo.InvariantCulture) + " px", "value_" + entry.Key);
        CustomUIElement valueLabel = b.Last;
        valueLabel.SetFixedWidth(48f);

        AddResetButton(b, entry, delegate
        {
            ResetEntry(entry);
            int fallback = Mathf.Clamp(
                Mathf.RoundToInt(Convert.ToSingle(entry.BoxedValue, CultureInfo.InvariantCulture)),
                1,
                3);
            slider.SetFloat(fallback);
            valueLabel.SetText(fallback.ToString(CultureInfo.InvariantCulture) + " px");
            changed?.Invoke(fallback);
            WarningKind resetKind = WarningKindForKey(entry.Key);
            if (resetKind != WarningKind.None)
            {
                WarningPreviewUI.Refresh(resetKind);
            }
            else if (entry.Key == "customer_width")
            {
                WarningPreviewUI.RefreshCustomer();
            }
        });

        b.End();

        slider.OnSlider(delegate(float raw)
        {
            int px = Mathf.Clamp(Mathf.RoundToInt(raw), 1, 3);
            valueLabel.SetText(px.ToString(CultureInfo.InvariantCulture) + " px");
            changed?.Invoke(px);
            WarningKind widthKind = WarningKindForKey(entry.Key);
            if (widthKind != WarningKind.None)
            {
                if (entry is ConfigEntry<int> widthEntry)
                {
                    widthEntry.Set(px);
                }

                WarningPreviewUI.Refresh(widthKind);
                OutlineController.RefreshAll();
            }
            else if (entry.Key == "customer_width")
            {
                if (entry is ConfigEntry<int> customerWidthEntry)
                {
                    customerWidthEntry.Set(px);
                }

                WarningPreviewUI.RefreshCustomer();
                OutlineController.RefreshAll();
            }
        });

        WarningKind kind = WarningKindForKey(entry.Key);
        if (kind != WarningKind.None)
        {
            GetWarningState(kind).OutlineRows.Add(row);
            ApplyWarningState(kind);
        }
    }

    private static void BuildWarningColor(
        CustomUIBuilder b,
        ConfigEntry entry,
        bool indent = true,
        string colorLabel = "Color")
    {
        if (!(entry is ConfigEntry<string> colorEntry))
        {
            return;
        }

        WarningKind kind = WarningKindForKey(entry.Key);
        ColorPickerUI.ColorField field = ColorPickerUI.BuildField(
            b,
            colorEntry,
            colorLabel,
            indent,
            delegate(string hex)
            {
                if (kind != WarningKind.None)
                {
                    WarningPreviewUI.Refresh(kind);
                }
                else if (IsCustomerColorKey(entry.Key))
                {
                    WarningPreviewUI.RefreshCustomer();
                }

                OutlineController.RefreshAll();
            });

        AddResetButton(b, entry, delegate
        {
            field?.Reset();
        });

        if (kind != WarningKind.None && field != null)
        {
            WarningUiState state = GetWarningState(kind);
            if (field.Row != null)
            {
                state.OutlineRows.Add(field.Row);
            }

            if (field.PopupRoot != null)
            {
                state.OutlineRows.Add(field.PopupRoot);
            }

            ApplyWarningState(kind);
        }
    }

    private static void BuildWarningToggle(CustomUIBuilder b, ModConfig config, ConfigEntry entry)
    {
        WarningKind kind = WarningKindForKey(entry.Key);
        if (kind == WarningKind.None)
        {
            BuildGeneric(b, config, entry);
            return;
        }

        bool outlineToggle = entry.Key.EndsWith("_outline");
        bool iconToggle = entry.Key.EndsWith("_icon");
        bool containersToggle = entry.Key.EndsWith("_containers");
        bool initial = entry.BoxedValue is bool value && value;

        WarningUiState state;
        if (outlineToggle)
        {
            state = new WarningUiState
            {
                OutlineEnabled = initial,
                IconEnabled = ModSettings.WarningIconEnabled(kind)
            };
            WarningStates[kind] = state;
        }
        else
        {
            state = GetWarningState(kind);
            if (iconToggle)
            {
                state.IconEnabled = initial;
            }
        }

        b.BeginRow(4f, TextAnchor.MiddleLeft);
        RectTransform row = b.CurrentContainer;
        if (containersToggle)
        {
            b.AddSpace(24f);
        }

        AddLabel(b, config, entry);
        b.AddFlexibleSpace();
        b.AddToggle("", initial, null, entry.Key);
        CustomUIElement toggle = b.Last;
        toggle.OnToggle(delegate(bool enabled)
        {
            if (outlineToggle)
            {
                state.OutlineEnabled = enabled;
                if (entry is ConfigEntry<bool> outlineEntry)
                {
                    outlineEntry.Set(enabled);
                }
            }
            else if (iconToggle)
            {
                state.IconEnabled = enabled;
                if (entry is ConfigEntry<bool> iconEntry)
                {
                    iconEntry.Set(enabled);
                }
            }

            ApplyWarningState(kind);
            WarningPreviewUI.Refresh(kind);
            OutlineController.RefreshAll();
        });

        AddResetButton(b, entry, delegate
        {
            ResetEntry(entry);
            WriteWidget(entry, toggle);
            bool resetValue = entry.BoxedValue is bool resetBool && resetBool;
            if (outlineToggle)
            {
                state.OutlineEnabled = resetValue;
            }
            else if (iconToggle)
            {
                state.IconEnabled = resetValue;
            }

            ApplyWarningState(kind);
            WarningPreviewUI.Refresh(kind);
            OutlineController.RefreshAll();
        });
        b.End();

        if (containersToggle)
        {
            state.IconRows.Add(row);
            ApplyWarningState(kind);
        }
    }

    private static bool IsCustomerColorKey(string key)
    {
        return key == "customer_color" ||
               key == "customer_stolen_color" ||
               key == "customer_contraband_color";
    }

    private static WarningKind WarningKindForKey(string key)
    {
        if (string.IsNullOrEmpty(key))
        {
            return WarningKind.None;
        }

        if (key.StartsWith("warning_power_"))
        {
            return WarningKind.Power;
        }

        if (key.StartsWith("warning_machine_blocked_"))
        {
            return WarningKind.MachineBlocked;
        }

        if (key.StartsWith("warning_stolen_"))
        {
            return WarningKind.Stolen;
        }

        if (key.StartsWith("warning_contraband_"))
        {
            return WarningKind.Contraband;
        }

        if (key.StartsWith("warning_broken_"))
        {
            return WarningKind.Broken;
        }

        if (key.StartsWith("warning_output_ready_"))
        {
            return WarningKind.OutputReady;
        }

        return WarningKind.None;
    }

    private static WarningUiState GetWarningState(WarningKind kind)
    {
        if (!WarningStates.TryGetValue(kind, out WarningUiState state))
        {
            state = new WarningUiState
            {
                OutlineEnabled = ModSettings.WarningOutlineEnabled(kind),
                IconEnabled = ModSettings.WarningIconEnabled(kind)
            };
            WarningStates[kind] = state;
        }

        return state;
    }

    private static void ApplyWarningState(WarningKind kind)
    {
        if (!WarningStates.TryGetValue(kind, out WarningUiState state))
        {
            return;
        }

        for (int i = 0; i < state.OutlineRows.Count; i++)
        {
            SetWarningRowEnabled(state.OutlineRows[i], state.OutlineEnabled);
        }

        for (int i = 0; i < state.IconRows.Count; i++)
        {
            SetWarningRowEnabled(state.IconRows[i], state.IconEnabled);
        }
    }

    private static void SetWarningRowEnabled(RectTransform row, bool enabled)
    {
        if (row == null)
        {
            return;
        }

        CanvasGroup group = row.gameObject.GetComponent<CanvasGroup>();
        if (group == null)
        {
            group = row.gameObject.AddComponent<CanvasGroup>();
        }

        group.alpha = enabled ? 1f : 0.42f;
        group.interactable = enabled;
        group.blocksRaycasts = enabled;

        Selectable[] selectables = row.GetComponentsInChildren<Selectable>(true);
        for (int i = 0; i < selectables.Length; i++)
        {
            if (selectables[i] != null)
            {
                selectables[i].interactable = enabled;
            }
        }
    }

    private static void BuildPriority(CustomUIBuilder b, ConfigEntry entry)
    {
        if (!(entry is ConfigEntry<string> textEntry))
        {
            return;
        }

        PriorityDragList list = null;
        CustomUIElement hiddenInput = null;

        b.BeginRow(4f, TextAnchor.MiddleLeft);
        AddLabel(b, null, entry);
        b.AddFlexibleSpace();
        AddResetButton(b, entry, delegate
        {
            ResetEntry(entry);
            list?.ResetOrder(ModSettings.DefaultOutlinePriority);
            hiddenInput?.SetString(ModSettings.OutlinePriorityString);
        });
        b.End();

        b.AddLabel(
            "Drag to reorder. Only the highest-priority applicable outline is shown.",
            "priority_hint");

        b.BeginColumn(2f, TextAnchor.UpperLeft);
        RectTransform listRoot = b.CurrentContainer;
        List<PriorityRow> rows = new List<PriorityRow>(7);
        OutlineKind[] order = ModSettings.OutlinePriority;
        for (int i = 0; i < order.Length; i++)
        {
            OutlineKind kind = order[i];
            b.BeginRow(4f, TextAnchor.MiddleLeft);
            RectTransform rowRoot = b.CurrentContainer;

            Image background = rowRoot.gameObject.AddComponent<Image>();
            background.color = new Color(0.09f, 0.1f, 0.13f, 0.65f);
            background.raycastTarget = true;

            LayoutElement layout = rowRoot.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = 30f;
            layout.preferredHeight = 30f;

            b.AddImage(
                OutlineIcons.SpriteFor(kind),
                24f,
                24f,
                "priority_icon_" + kind);
            CustomUIElement icon = b.Last;
            icon.SetFixedWidth(24f);
            icon.SetPreferredSize(24f, 24f);
            if (icon.image != null)
            {
                icon.image.preserveAspect = true;
                icon.image.raycastTarget = false;
            }

            WarningPreviewUI.RegisterPriorityIcon(kind, icon);

            b.AddLabel(OutlineKinds.Label(kind), "priority_label_" + kind);
            CustomUIElement label = b.Last;
            if (label.text != null)
            {
                label.text.raycastTarget = false;
            }

            b.AddFlexibleSpace();
            b.End();

            rows.Add(new PriorityRow
            {
                Rect = rowRoot,
                Background = background,
                Kind = kind
            });
        }

        b.End();

        // The config system needs an element with this key. It is hidden and
        // only carries the serialized order when the window applies changes.
        b.AddInput("", ModSettings.OutlinePriorityString, null, entry.Key);
        hiddenInput = b.Last;
        hiddenInput.SetFixedWidth(1f);
        hiddenInput.SetPreferredSize(1f, 1f);
        if (hiddenInput.root != null)
        {
            hiddenInput.root.gameObject.SetActive(false);
        }

        list = listRoot.gameObject.AddComponent<PriorityDragList>();
        list.Initialize(listRoot, rows, textEntry, hiddenInput);
    }

    private static void BuildCustomerOutline(
        CustomUIBuilder b,
        ModConfig config,
        ConfigEntry entry)
    {
        if (!(entry is ConfigEntry<bool> boolEntry))
        {
            return;
        }

        b.BeginRow(4f, TextAnchor.MiddleLeft);
        AddLabel(b, config, entry);
        b.AddFlexibleSpace();
        b.AddToggle("", boolEntry.Value, null, entry.Key);
        CustomUIElement toggle = b.Last;
        toggle.OnToggle(delegate(bool value)
        {
            boolEntry.Set(value);
            WarningPreviewUI.RefreshCustomer();
            OutlineController.RefreshAll();
        });

        AddResetButton(b, entry, delegate
        {
            ResetEntry(entry);
            WriteWidget(entry, toggle);
            WarningPreviewUI.RefreshCustomer();
            OutlineController.RefreshAll();
        });
        b.End();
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
                PreviewUI.SetWidth(entry.BoxedValue is float width ? width : 1f);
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
        // The visible reset button lives on the section header. Keep the
        // per-row reset delegate so the header reset refreshes every custom
        // widget without adding another row of icons.
        if (callback == null || string.IsNullOrEmpty(currentSection))
        {
            return;
        }

        if (!SectionResets.TryGetValue(currentSection, out List<Action> callbacks))
        {
            callbacks = new List<Action>();
            SectionResets[currentSection] = callbacks;
        }

        callbacks.Add(callback);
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
