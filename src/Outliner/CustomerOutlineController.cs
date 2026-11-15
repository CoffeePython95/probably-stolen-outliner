using System;
using System.Collections.Generic;
using UnityEngine;

namespace Outliner;

/// <summary>
/// Detects items the current customer wants to buy and supplies their colour
/// for the single unified outline renderer.
/// </summary>
internal static class CustomerOutlineController
{
    private static readonly HashSet<GameItemElement> Wanted = new HashSet<GameItemElement>();
    private static readonly Dictionary<GameItemElement, int> WantedColors =
        new Dictionary<GameItemElement, int>();

    internal static void Refresh()
    {
        if (!ModEntry.Enabled || !PlayerStore.HasInstance)
        {
            Clear();
            return;
        }

        StoreClient client = null;
        try
        {
            if (PlayerStore.Instance.currentClientInstance != null)
            {
                client = PlayerStore.Instance.currentClientInstance.GetClientBlueprint();
            }
        }
        catch
        {
            client = null;
        }

        if (client == null || !client.IsClientBuying() || !ModSettings.CustomerOutlineEnabled)
        {
            Clear();
            return;
        }

        Wanted.Clear();
        WantedColors.Clear();
        try
        {
            List<GameItem> items = PlayerStore.Instance.FindAllItem();
            for (int i = 0; i < items.Count; i++)
            {
                GameItem item = items[i];
                if (!(item is GameItemElement element) ||
                    element.IsDestroyed() ||
                    !GeneralHelper.IsItemOwned(item))
                {
                    continue;
                }

                bool wanted;
                try
                {
                    wanted = client.IsClientBuyingThisItem(item);
                }
                catch
                {
                    wanted = false;
                }

                if (!wanted || IsBlockedMachineContent(item))
                {
                    continue;
                }

                int variant = 0;
                if (WarningController.IsStolenRisk(item))
                {
                    variant = 1;
                }

                if (WarningController.IsContrabandRisk(item))
                {
                    variant = 2;
                }

                Mark(element, variant);

                // Customer intent ignores security container boundaries, but
                // only the immediate container gets a contour. If a wanted
                // item is in a toolbox inside a crate, the toolbox is marked
                // and the crate above it is not. The immediate parent is also
                // the machine when a wanted item sits in a machine output, so
                // the machine itself is highlighted there.
                try
                {
                    GameItem parentItem = item.parentInventory != null
                        ? item.parentInventory.GetParentItem()
                        : null;
                    if (parentItem is GameItemElement parentElement &&
                        !ReferenceEquals(parentItem, item) &&
                        !parentElement.IsDestroyed())
                    {
                        Mark(parentElement, variant);
                    }
                }
                catch
                {
                    // Keep the item outline if a container chain is broken.
                }
            }

        }
        catch (Exception ex)
        {
            ModEntry.WarnOnce("Could not update customer-wanted outlines: " + ex.Message);
        }

        OutlineController.RefreshAll();
    }

    internal static bool IsWanted(GameItemElement element)
    {
        return element != null &&
               ModSettings.CustomerOutlineEnabled &&
               Wanted.Contains(element);
    }

    private static void Mark(GameItemElement element, int variant)
    {
        if (element == null)
        {
            return;
        }

        if (!WantedColors.TryGetValue(element, out int current) || variant > current)
        {
            WantedColors[element] = variant;
        }

        Wanted.Add(element);
    }

    internal static Color WantedColor(GameItemElement element)
    {
        int variant = element != null &&
                      WantedColors.TryGetValue(element, out int value)
            ? value
            : 0;
        switch (variant)
        {
            case 2:
                return ModSettings.CustomerContrabandColor;
            case 1:
                return ModSettings.CustomerStolenColor;
            default:
                return ModSettings.CustomerColor;
        }
    }

    internal static void CopyWantedTo(List<GameItemElement> list)
    {
        if (list == null)
        {
            return;
        }

        foreach (GameItemElement element in Wanted)
        {
            if (element != null)
            {
                list.Add(element);
            }
        }
    }

    internal static void GeometryChanged(GameItemElement element)
    {
        OutlineController.GeometryChanged(element);
    }

    internal static void BackgroundChanged(GameItemElement element, bool visible)
    {
        OutlineController.BackgroundChanged(element, visible);
    }

    internal static void ItemDestroyed(GameItemElement element)
    {
        if (element == null)
        {
            return;
        }

        Wanted.Remove(element);
        WantedColors.Remove(element);
        OutlineController.ItemDestroyed(element);
    }

    internal static void Clear()
    {
        Wanted.Clear();
        WantedColors.Clear();
        OutlineController.RefreshAll();
    }

    private static bool IsBlockedMachineContent(GameItem item)
    {
        GameInventory inventory = item != null ? item.parentInventory : null;
        while (inventory != null)
        {
            GameItem parent = inventory.GetParentItem();
            if (IsMachineItem(parent))
            {
                string role = FindMachinePanelRole(parent, inventory);
                return role == null || IsBlockedMachineRole(role);
            }

            inventory = parent != null ? parent.parentInventory : null;
        }

        return false;
    }

    private static bool IsMachineItem(GameItem item)
    {
        if (item == null)
        {
            return false;
        }

        if (item.IsTag("machinery") ||
            item.IsTag("manufacture") ||
            item.IsTag("STANDARD_MACHINE_TAG"))
        {
            return true;
        }

        try
        {
            return item.contentWindow != null &&
                   item.contentWindow.childElement is MachineryPanelRow;
        }
        catch
        {
            return false;
        }
    }

    private static string FindMachinePanelRole(GameItem machine, GameInventory inventory)
    {
        try
        {
            if (machine == null || inventory == null ||
                !(machine.contentWindow?.childElement is MachineryPanelRow row))
            {
                return null;
            }

            for (int i = 0; i < row.Panels.Count; i++)
            {
                MachineryPanel panel = row.Panels[i];
                List<GraphNodeStorage> storages = new List<GraphNodeStorage>();
                panel.CollectStorage(storages);
                for (int s = 0; s < storages.Count; s++)
                {
                    if (ReferenceEquals(storages[s], inventory))
                    {
                        return panel.role;
                    }
                }
            }
        }
        catch
        {
            return null;
        }

        return null;
    }

    private static bool IsBlockedMachineRole(string role)
    {
        if (string.IsNullOrEmpty(role))
        {
            return true;
        }

        switch (role.ToLowerInvariant())
        {
            case "power":
            case "module":
            case "input":
            case "input_disk":
            case "seed":
            case "chip":
            case "note":
            case "batteries":
            case "battery":
            case "container":
            case "water":
            case "base_water":
            case "hq_water":
            case "pure_water":
            case "distillate":
            case "filters":
            case "butcher":
            case "core":
            case "tank":
            case "temp":
            case "control":
            case "settings":
                return true;
            default:
                return false;
        }
    }

}
