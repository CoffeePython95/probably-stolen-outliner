using System;

namespace Outliner;

/// <summary>
/// Tools stored in a toolbox are equipped hotbar items rather than ordinary
/// store stock. Outliner keeps them out of search, customer and warning
/// highlighting, matching the way the game treats equipped tools.
/// </summary>
internal static class EquippedTools
{
    private const string ToolboxTag = "TOOLBOX_TAG";

    internal static bool IsInsideToolbox(GameItem item)
    {
        if (item == null)
        {
            return false;
        }

        try
        {
            GameInventory inventory = item.parentInventory;
            for (int depth = 0; depth < 16 && inventory != null; depth++)
            {
                GameItem parent = inventory.GetParentItem();
                if (parent == null)
                {
                    return false;
                }

                if (parent.IsTag(ToolboxTag) ||
                    string.Equals(parent.identifier, "toolbox", StringComparison.Ordinal))
                {
                    return true;
                }

                inventory = parent.parentInventory;
            }
        }
        catch
        {
            // Keep the item visible if the graph is mid-rebuild.
        }

        return false;
    }
}
