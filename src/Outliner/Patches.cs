using System;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Outliner;

[HarmonyPatch(typeof(EmporiumEntry), "Update", new Type[] { })]
internal static class EmporiumEntryUpdatePatch
{
    [HarmonyPostfix]
    internal static void Postfix(EmporiumEntry __instance)
    {
        SearchController.Tick(__instance);
    }
}

[HarmonyPatch(typeof(EmporiumEntry), "OnDestroy", new Type[] { })]
internal static class EmporiumEntryDestroyPatch
{
    [HarmonyPrefix]
    internal static void Prefix()
    {
        SearchController.OnEmporiumDestroyed();
    }
}

[HarmonyPatch(typeof(GameItemElement), "UpdateRectTransform", new Type[] { })]
internal static class GameItemElementGeometryPatch
{
    [HarmonyPostfix]
    internal static void Postfix(GameItemElement __instance)
    {
        HighlightController.GeometryChanged(__instance);
        CustomerOutlineController.GeometryChanged(__instance);
        WarningController.GeometryChanged(__instance);
    }
}

[HarmonyPatch(typeof(GameItemElement), "ToggleBackground", new Type[] { typeof(bool), typeof(float), typeof(float) })]
internal static class GameItemElementBackgroundPatch
{
    [HarmonyPostfix]
    internal static void Postfix(GameItemElement __instance, bool __0)
    {
        HighlightController.BackgroundChanged(__instance, __0);
        CustomerOutlineController.BackgroundChanged(__instance, __0);
        WarningController.BackgroundChanged(__instance, __0);
    }
}

[HarmonyPatch(typeof(GameItemElement), "Destroy", new Type[] { })]
internal static class GameItemElementDestroyPatch
{
    [HarmonyPrefix]
    internal static void Prefix(GameItemElement __instance)
    {
        HighlightController.ItemDestroyed(__instance);
        CustomerOutlineController.ItemDestroyed(__instance);
        WarningController.ItemDestroyed(__instance);
    }
}

[HarmonyPatch(typeof(MachineryTabs), "RefreshTabs", new Type[] { })]
internal static class MachineryTabsRefreshPatch
{
    [HarmonyPostfix]
    internal static void Postfix(MachineryTabs __instance)
    {
        TabHighlighter.Apply(__instance);
    }
}

[HarmonyPatch(typeof(MachineryTabs), "Select", new Type[] { typeof(int), typeof(bool) })]
internal static class MachineryTabsSelectPatch
{
    [HarmonyPostfix]
    internal static void Postfix(bool notify)
    {
        // TabHighlighter re-selects the current tab with notify:false to
        // refresh its native appearance. Only user tab changes should force a
        // full outline refresh, otherwise Refresh/Select can recurse.
        if (notify)
        {
            SearchController.OnStorageTabChanged();
        }
    }
}

[HarmonyPatch(typeof(ItemMouseDragHandler), "OnEventPress")]
internal static class ItemMouseDragPressPatch
{
    [HarmonyPrefix]
    internal static bool Prefix()
    {
        return !SearchPanel.ContainsPointer();
    }
}

[HarmonyPatch(typeof(ItemMultiSelectHandler), "OnEventPress")]
internal static class ItemMultiSelectPressPatch
{
    [HarmonyPrefix]
    internal static bool Prefix()
    {
        return !SearchPanel.ContainsPointer();
    }
}

[HarmonyPatch(typeof(ItemTooltipHandler), "OnEventUpdate", new Type[] { })]
internal static class ItemTooltipUpdatePatch
{
    [HarmonyPrefix]
    internal static bool Prefix()
    {
        if (!SearchPanel.ContainsPointer())
        {
            return true;
        }

        if (OverlayHandler.current != null)
        {
            OverlayHandler.current.HideTooltip();
        }

        return false;
    }
}

[HarmonyPatch(typeof(ModConfigWindow), "BuildEntry", new Type[]
{
    typeof(CustomUIBuilder),
    typeof(ModConfig),
    typeof(ConfigEntry)
})]
internal static class ModConfigWindowBuildEntryPatch
{
    [HarmonyPrefix]
    internal static bool Prefix(CustomUIBuilder b, ModConfig config, ConfigEntry entry)
    {
        if (config == null || entry == null || config.ModId != ModEntry.ModId)
        {
            return true;
        }

        if (entry.Key == "panel_x" || entry.Key == "panel_y")
        {
            return false;
        }

        SettingsUI.Build(b, config, entry);
        return false;
    }
}
[HarmonyPatch(typeof(CustomUIBuilder), "AddHeader", new Type[]
{
    typeof(string),
    typeof(string)
})]
internal static class CustomUIWarningHeaderPatch
{
    [HarmonyPostfix]
    internal static void Postfix(CustomUIBuilder __instance, string text)
    {
        if (__instance == null || __instance.Handle == null ||
            !string.Equals(
                __instance.Handle.id,
                "mod_config:" + ModEntry.ModId,
                StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrEmpty(text))
        {
            return;
        }

        // The game builds sections in config order, with the search-box
        // section first. Start a fresh reset registry for this window.
        if (text.Equals("Search box", StringComparison.OrdinalIgnoreCase))
        {
            SettingsUI.BeginWindow();
        }

        SettingsUI.BeginSection(text);

        if (text.Equals("SEARCH HIGHLIGHT", StringComparison.OrdinalIgnoreCase) ||
            text.Equals("HIGHLIGHTS", StringComparison.OrdinalIgnoreCase))
        {
            WarningPreviewUI.AddHighlightHeaderPreview(__instance);
        }
        else if (text.Equals("CUSTOMER WANTS", StringComparison.OrdinalIgnoreCase))
        {
            WarningPreviewUI.AddCustomerHeaderPreview(__instance);
        }
        else
        {
            WarningKind kind = WarningKindForHeader(text);
            if (kind != WarningKind.None)
            {
                WarningPreviewUI.AddHeaderPreview(__instance, kind);
            }
        }
    }

    private static WarningKind WarningKindForHeader(string text)
    {
        if (string.IsNullOrEmpty(text) ||
            !text.StartsWith("WARNINGS:", StringComparison.OrdinalIgnoreCase))
        {
            return WarningKind.None;
        }

        if (text.IndexOf("NO ENERGY", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return WarningKind.Power;
        }

        if (text.IndexOf("STOLEN", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return WarningKind.Stolen;
        }

        if (text.IndexOf("CONTRABAND", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return WarningKind.Contraband;
        }

        if (text.IndexOf("BROKEN", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return WarningKind.Broken;
        }

        return WarningKind.None;
    }
}

[HarmonyPatch(typeof(CustomUIBuilder), "AddSpace", new Type[]
{
    typeof(float)
})]
internal static class CustomUISectionResetPatch
{
    [HarmonyPrefix]
    internal static void Prefix(CustomUIBuilder __instance, float pixels)
    {
        if (__instance == null || __instance.Handle == null ||
            !string.Equals(
                __instance.Handle.id,
                "mod_config:" + ModEntry.ModId,
                StringComparison.OrdinalIgnoreCase) ||
            Mathf.Abs(pixels - 12f) > 0.01f ||
            string.IsNullOrEmpty(SettingsUI.CurrentSection))
        {
            return;
        }

        string section = SettingsUI.CurrentSection;
        __instance.BeginRow(4f, TextAnchor.MiddleRight);
        __instance.AddFlexibleSpace();
        AddSectionReset(__instance, section);
        __instance.End();
    }

    private static void AddSectionReset(CustomUIBuilder builder, string section)
    {
        builder.AddButton(
            "Reset",
            delegate { SettingsUI.ResetSection(section); },
            "reset_section_" + section);
        CustomUIElement buttonElement = builder.Last;
        buttonElement.SetFixedWidth(120f);
        buttonElement.SetPreferredSize(120f, 34f);

        if (buttonElement.text != null)
        {
            buttonElement.text.alignment = TextAlignmentOptions.MidlineLeft;
            buttonElement.text.margin = new Vector4(10f, 0f, 30f, 0f);
            buttonElement.text.enableWordWrapping = false;
            buttonElement.text.fontSize = 16f;
            buttonElement.text.color = Color.white;
        }

        if (buttonElement.root == null)
        {
            return;
        }

        GameObject iconObject = new GameObject(
            "OutlinerResetIcon",
            typeof(RectTransform),
            typeof(Image));
        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        iconRect.SetParent(buttonElement.root.transform, false);
        iconRect.anchorMin = new Vector2(1f, 0.5f);
        iconRect.anchorMax = new Vector2(1f, 0.5f);
        iconRect.pivot = new Vector2(1f, 0.5f);
        iconRect.anchoredPosition = new Vector2(-7f, 0f);
        iconRect.sizeDelta = new Vector2(18f, 18f);

        Image icon = iconObject.GetComponent<Image>();
        icon.sprite = ResetIcon.Sprite;
        icon.preserveAspect = true;
        icon.raycastTarget = false;
    }
}

[HarmonyPatch(typeof(ModConfigWindow), "Apply", new Type[]
{
    typeof(CustomUIWindow),
    typeof(ModConfig)
})]
internal static class ModConfigWindowApplyPatch
{
    [HarmonyPostfix]
    internal static void Postfix(ModConfig config)
    {
        if (config != null && config.ModId == ModEntry.ModId)
        {
            WarningPreviewUI.RefreshAll();
        }
    }
}

[HarmonyPatch(typeof(ModConfigWindow), "ResetWidgets", new Type[]
{
    typeof(CustomUIWindow),
    typeof(ModConfig)
})]
internal static class ModConfigWindowResetPatch
{
    [HarmonyPostfix]
    internal static void Postfix(ModConfig config)
    {
        if (config != null && config.ModId == ModEntry.ModId)
        {
            ColorPickerUI.RefreshFieldsFromWidgets();
            WarningPreviewUI.RefreshAll();
        }
    }
}

[HarmonyPatch(typeof(StoreUIManager), "Update", new Type[] { })]
internal static class StoreUIManagerUpdatePatch
{
    [HarmonyPostfix]
    internal static void Postfix(StoreUIManager __instance)
    {
        if (__instance.controlHintOverlay != null && __instance.controlHintOverlay.activeInHierarchy)
        {
            ShortcutHintUI.Ensure(__instance.controlHintOverlay);
        }
    }
}
