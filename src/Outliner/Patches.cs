using System;
using HarmonyLib;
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
    }
}

[HarmonyPatch(typeof(GameItemElement), "ToggleBackground", new Type[] { typeof(bool), typeof(float), typeof(float) })]
internal static class GameItemElementBackgroundPatch
{
    [HarmonyPostfix]
    internal static void Postfix(GameItemElement __instance, bool __0)
    {
        HighlightController.BackgroundChanged(__instance, __0);
    }
}

[HarmonyPatch(typeof(GameItemElement), "Destroy", new Type[] { })]
internal static class GameItemElementDestroyPatch
{
    [HarmonyPrefix]
    internal static void Prefix(GameItemElement __instance)
    {
        HighlightController.ItemDestroyed(__instance);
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

        if (entry.Key == "border_color")
        {
            ColorPickerUI.Build(b, entry);
            return false;
        }

        return true;
    }
}

[HarmonyPatch(typeof(ModConfigWindow), "BuildEntry", new Type[]
{
    typeof(CustomUIBuilder),
    typeof(ModConfig),
    typeof(ConfigEntry)
})]
internal static class ModConfigWindowBuildEntryPostfix
{
    [HarmonyPostfix]
    internal static void Postfix(CustomUIBuilder b, ModConfig config, ConfigEntry entry)
    {
        if (config == null || entry == null || config.ModId != ModEntry.ModId ||
            entry.Key != "panel_width")
        {
            return;
        }

        int width = entry.BoxedValue is int value ? Mathf.Clamp(value, 200, 700) : 320;
        CustomUIElement slider = b.Last;

        b.BeginRow(4f, TextAnchor.MiddleLeft);
        b.AddLabel("Preview:", "label_width_preview");
        b.End();

        b.BeginRow(0f, TextAnchor.MiddleLeft);
        b.AddImage((Sprite)null, width, 42f, "width_preview");
        CustomUIElement preview = b.Last;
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

        slider?.OnSlider(delegate(float value)
        {
            float clamped = Mathf.Clamp(value, 200f, 700f);
            preview.SetFixedWidth(clamped);
            preview.SetPreferredSize(clamped, 42f);
        });
    }
}
