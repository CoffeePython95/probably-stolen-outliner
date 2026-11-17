using System;
using System.Collections.Generic;

namespace Outliner;

/// <summary>
/// The purifier normally changes to its "filled" sprite whenever a bottle is
/// inserted, even when that bottle is already empty. Keep the visible sprite
/// meaningful by showing the empty purifier sprite whenever the loaded bottle
/// contains no liquid, and keep the bottle name in sync with its water quality.
/// </summary>
internal static class PurifierSpriteController
{
    private const string PurifierAtlas = "Items/items_tool2";
    private const string EmptySprite = "purifier";
    private const string LoadedSprite = "purifier_w";

    private static readonly Dictionary<GameItem, string> BaseNames =
        new Dictionary<GameItem, string>();

    internal static void Refresh(List<GameItem> items)
    {
        if (items == null)
        {
            return;
        }

        for (int i = 0; i < items.Count; i++)
        {
            GameItem machine = items[i];
            if (machine == null ||
                !string.Equals(
                    machine.identifier,
                    "water_purifier",
                    StringComparison.Ordinal) ||
                machine.useSpriteFromMod ||
                machine.IsTag("BROKEN_MACHINE_TAG"))
            {
                continue;
            }

            try
            {
                GameItem bottle = FirstChild(
                    MachineHelper.GetBodyStorage(machine, 2) as GameInventory);
                UpdateBottleLabel(bottle);

                bool loaded = bottle != null && !WaterHelper.IsEmpty(bottle);
                string desired = loaded ? LoadedSprite : EmptySprite;
                if (string.Equals(
                        machine.spritePath,
                        desired,
                        StringComparison.Ordinal))
                {
                    continue;
                }

                machine.SetSpriteAndShape(PurifierAtlas, desired);
                machine.Validate();
            }
            catch
            {
                // Keep the game's current sprite if the machine is rebuilding.
            }
        }
    }

    internal static void Clear()
    {
        BaseNames.Clear();
    }

    private static void UpdateBottleLabel(GameItem bottle)
    {
        if (bottle == null || GeneralHelper.HasCustomName(bottle))
        {
            return;
        }

        string baseName = GetBaseName(bottle);
        if (string.IsNullOrEmpty(baseName))
        {
            baseName = bottle.identifier ?? "Water";
        }

        string desired = baseName;
        if (!WaterHelper.IsEmpty(bottle))
        {
            try
            {
                int purity = WaterHelper.GetWaterPurity(bottle);
                string quality = WaterFeatureHelper.GetWaterDisplayName(purity);
                if (!string.IsNullOrEmpty(quality))
                {
                    desired = baseName + " (" + quality + ")";
                }
            }
            catch
            {
                desired = baseName;
            }
        }

        if (string.Equals(bottle.name, desired, StringComparison.Ordinal))
        {
            return;
        }

        bottle.SetName(desired);
        bottle.Validate();
    }

    private static string GetBaseName(GameItem bottle)
    {
        if (BaseNames.TryGetValue(bottle, out string baseName))
        {
            return baseName;
        }

        baseName = StripQualitySuffix(bottle.name);
        if (string.IsNullOrEmpty(baseName))
        {
            baseName = bottle.identifier ?? "Water";
        }

        BaseNames[bottle] = baseName;
        return baseName;
    }

    private static string StripQualitySuffix(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return name;
        }

        for (int i = 0; i < WaterFeatureHelper.WATER_DISPLAY.Length; i++)
        {
            string quality = WaterFeatureHelper.WATER_DISPLAY[i];
            if (string.IsNullOrEmpty(quality))
            {
                continue;
            }

            string suffix = " (" + quality + ")";
            if (name.EndsWith(suffix, StringComparison.Ordinal))
            {
                return name.Substring(0, name.Length - suffix.Length);
            }
        }

        return name;
    }

    private static GameItem FirstChild(GameInventory inventory)
    {
        if (inventory == null)
        {
            return null;
        }

        try
        {
            List<GameItem> children = inventory.childItems;
            return children != null && children.Count > 0 ? children[0] : null;
        }
        catch
        {
            return null;
        }
    }
}
