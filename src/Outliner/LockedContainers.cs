using System;

namespace Outliner;

/// <summary>
/// Keeps hidden contents of locked containers out of the outline logic. The
/// player cannot see what is inside a locked supply chest, so its contents
/// must not make the chest look searched, wanted or dangerous.
/// </summary>
internal static class LockedContainers
{
    internal static bool IsLocked(GameItem item)
    {
        if (item == null)
        {
            return false;
        }

        try
        {
            return item.IsTag("LOCKED_CONTAINER_TAG") &&
                   item.GetTagReadonly("LOCK_STATUS").GetBool();
        }
        catch
        {
            return false;
        }
    }

    internal static bool IsInsideLockedContainer(GameItem item)
    {
        if (item == null)
        {
            return false;
        }

        try
        {
            GameItem parent = item.parentInventory != null
                ? item.parentInventory.GetParentItem()
                : null;
            for (int depth = 0; depth < 32 && parent != null; depth++)
            {
                if (IsLocked(parent))
                {
                    return true;
                }

                parent = parent.parentInventory != null
                    ? parent.parentInventory.GetParentItem()
                    : null;
            }
        }
        catch
        {
            return false;
        }

        return false;
    }
}
