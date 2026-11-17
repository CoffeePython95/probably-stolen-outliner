using System;
using System.Collections.Generic;

namespace Outliner;

/// <summary>
/// The purifier normally changes to its "filled" sprite whenever a bottle is
/// inserted, even when that bottle is already empty. Keep the visible sprite
/// meaningful by showing the empty purifier sprite whenever the loaded bottle
/// contains no liquid.
/// </summary>
internal static class PurifierSpriteController
{
    private const string PurifierAtlas = "Items/items_tool2";
    private const string EmptySprite = "purifier";
    private const string LoadedSprite = "purifier_w";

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
