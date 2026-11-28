using System;
using System.Collections.Generic;
using System.Text;
using HarmonyLib;

namespace Outliner;

/// <summary>
/// Adds the showcase category value and the amount still needed for the next
/// buyer tier to each "- Buyer (Type)" line in the Clientele window.
///
/// The game picks the showcase buyer from the total current value of the
/// displayed category: 145 opens the mid-tier buyers, then 350 (300 for
/// household goods) opens the top-tier buyers.
/// </summary>
[HarmonyPatch(typeof(ClienteleUIManager), "RefreshUI", new Type[] { })]
internal static class ClienteleUIManagerRefreshPatch
{
    [HarmonyPostfix]
    private static void Postfix(ClienteleUIManager __instance)
    {
        ClienteleWorthUI.Apply(__instance);
    }
}

internal static class ClienteleWorthUI
{
    private const int MidTierValue = 145;
    private const int TopTierValue = 350;
    private const int HouseholdTopTierValue = 300;
    private const int AttractivenessMidTier = 400;

    internal static void Apply(ClienteleUIManager manager)
    {
        if (!ModEntry.Enabled || manager == null || manager.panel == null ||
            !manager.panel.activeSelf || manager.merchandiseCustomerTMP == null)
        {
            return;
        }

        try
        {
            List<string> types = ShowcaseHelper.GetDisplayCaseType();
            if (types == null || types.Count == 0)
            {
                return;
            }

            string buyerText = LocHelper.GetLocalizedUI("ui_clientele_buyer");
            Dictionary<string, string> suffixes =
                new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 0; i < types.Count; i++)
            {
                string type = types[i];
                if (string.IsNullOrEmpty(type) || !IsKnownType(type))
                {
                    continue;
                }

                string line = "- " + buyerText + " (" +
                              TypeHelper.GetTypeDisplayName(type) + ")";
                suffixes[line] = " " + Format(type, GetTotalValue(type));
            }

            if (suffixes.Count == 0)
            {
                return;
            }

            string text = manager.merchandiseCustomerTMP.text;
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            string[] lines = text.Split('\n');
            StringBuilder builder = new StringBuilder(text.Length + 32);
            bool changed = false;
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                string ending = "";
                if (line.EndsWith("\r", StringComparison.Ordinal))
                {
                    ending = "\r";
                    line = line.Substring(0, line.Length - 1);
                }

                if (suffixes.TryGetValue(line, out string suffix))
                {
                    line += suffix;
                    changed = true;
                }

                builder.Append(line).Append(ending);
                if (i < lines.Length - 1)
                {
                    builder.Append('\n');
                }
            }

            if (changed)
            {
                manager.merchandiseCustomerTMP.text = builder.ToString();
            }
        }
        catch (Exception ex)
        {
            ModEntry.WarnOnce(
                "Could not add clientele category values: " + ex.Message);
        }
    }

    private static string Format(string type, int total)
    {
        if (total < 0)
        {
            total = 0;
        }

        int next = NextBreakpoint(type, total);
        int needed = next > total ? next - total : 0;
        return total + "/" + needed;
    }

    private static int GetTotalValue(string type)
    {
        // This is the same value the game uses when it chooses the showcase
        // buyer, so the displayed number and breakpoints stay consistent.
        return ShowcaseHelper.GetTypeTotalValue(type);
    }

    private static int NextBreakpoint(string type, int total)
    {
        int top = type == "HOUSEHOLD_GOOD"
            ? HouseholdTopTierValue
            : TopTierValue;

        if (total >= top)
        {
            return 0;
        }

        if (type == "WATER")
        {
            string quality = ShowcaseHelper.GetMostCommonWaterTypeInDisplay();
            if (string.Equals(
                    quality,
                    WaterFeatureHelper.PURE_WATER_DISPLAY,
                    StringComparison.Ordinal))
            {
                // Pure water already reaches the top water buyer by quality.
                return 0;
            }

            if (string.Equals(
                    quality,
                    WaterFeatureHelper.HIGH_QUALITY_WATER_DISPLAY,
                    StringComparison.Ordinal))
            {
                // High-quality water already reaches the mid-tier buyer.
                return top;
            }
        }

        // Modules and tools already use the mid-tier inventor at any value.
        // A store attractiveness of 400 also unlocks the mid-tier buyer for
        // the other categories, so the next relevant worth step is the top
        // tier in those cases.
        bool midTierUnlocked =
            type == "MODULE" ||
            type == "TOOL" ||
            CurrentAttractiveness() >= AttractivenessMidTier;

        if (!midTierUnlocked && total < MidTierValue)
        {
            return MidTierValue;
        }

        return top;
    }

    private static int CurrentAttractiveness()
    {
        try
        {
            return PlayerStore.HasInstance
                ? PlayerStore.Instance.GetCurrentStoreAttractiveness()
                : 0;
        }
        catch
        {
            return 0;
        }
    }

    private static bool IsKnownType(string type)
    {
        switch (type)
        {
            case "FOOD":
            case "MEDICAL":
            case "MATERIAL":
            case "HOUSEHOLD_GOOD":
            case "SUBSTANCE":
            case "WEAPON":
            case "WATER":
            case "ARMOR":
            case "TOOL":
            case "MODULE":
            case "AMMUNITION":
            case "ENERGY_CELL":
                return true;
            default:
                return false;
        }
    }
}
