using System;
using HarmonyLib;

namespace ItemSearch;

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
