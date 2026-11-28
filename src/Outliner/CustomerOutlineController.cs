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

    internal static void Refresh(
        bool redraw = true,
        List<GameItem> suppliedItems = null)
    {
        if (!ModEntry.Enabled || !PlayerStore.HasInstance)
        {
            Clear(redraw);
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

        if (client == null ||
            !HasCustomerDemand(client) ||
            BuysEverything(client) ||
            !ModSettings.CustomerOutlineEnabled)
        {
            Clear(redraw);
            return;
        }

        Wanted.Clear();
        WantedColors.Clear();
        Dictionary<string, GameItem> counterVarietyKeepers =
            GetCounterVarietyKeepers(client);
        HashSet<GameItemElement> directWanted = new HashSet<GameItemElement>();
        Dictionary<GameItemElement, int> parentMaxVariant =
            new Dictionary<GameItemElement, int>();
        HashSet<GameItemElement> parentHasLegal =
            new HashSet<GameItemElement>();
        try
        {
            List<GameItem> items = suppliedItems ??
                                    PlayerStore.Instance.FindAllItem();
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
                    wanted = IsWantedByClient(client, item);
                }
                catch
                {
                    wanted = false;
                }

                if (!wanted ||
                    ItemPinHelper.IsPinned(item) ||
                    ToolOutlineFilter.SuppressesOutline(item) ||
                    EquippedTools.IsInsideToolbox(item) ||
                    LockedContainers.IsInsideLockedContainer(item) ||
                    IsEmptyBottleInMachine(item) ||
                    IsBlockedMachineContent(item))
                {
                    continue;
                }

                // A variety buyer will not accept the same item identifier
                // twice. Once a copy is on the negotiation counter, keep
                // exactly one counter copy as the representative and stop
                // drawing customer outlines on every other copy, including
                // additional copies on the counter.
                if (!string.IsNullOrEmpty(item.identifier) &&
                    counterVarietyKeepers.TryGetValue(
                        item.identifier,
                        out GameItem keeper) &&
                    !ReferenceEquals(item, keeper))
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
                directWanted.Add(element);

                // Customer intent ignores security container boundaries.
                // Normally only the immediate container gets a contour, but
                // when that container is inside a closed stash (for example
                // a crate inside a smuggler bay or a closed storage tab),
                // fall back to the nearest container that is actually on
                // screen. This keeps deeper stashed wants discoverable
                // without outlining every ancestor of every wanted item.
                // Parent colours are aggregated separately: legal wanted
                // contents keep the container green even when illegal wanted
                // items are also inside. The illegal items still keep their
                // own colours.
                GameItemElement container = FindNearestVisibleContainer(item);
                if (container != null && !ReferenceEquals(container, item))
                {
                    if (!parentMaxVariant.TryGetValue(
                            container,
                            out int currentMax) ||
                        variant > currentMax)
                    {
                        parentMaxVariant[container] = variant;
                    }

                    if (variant == 0)
                    {
                        parentHasLegal.Add(container);
                    }
                }
            }

            // A directly wanted container keeps its own colour. Otherwise the
            // container is green when it holds at least one legal wanted item,
            // even if stolen/contraband wanted items are also inside.
            foreach (KeyValuePair<GameItemElement, int> pair in parentMaxVariant)
            {
                GameItemElement parent = pair.Key;
                if (directWanted.Contains(parent))
                {
                    continue;
                }

                int variant = parentHasLegal.Contains(parent)
                    ? 0
                    : pair.Value;
                Mark(parent, variant);
            }
        }
        catch (Exception ex)
        {
            ModEntry.WarnOnce("Could not update customer-wanted outlines: " + ex.Message);
        }

        if (redraw)
        {
            OutlineController.RefreshAll();
        }
    }

    internal static bool IsWanted(GameItemElement element)
    {
        return element != null &&
               ModSettings.CustomerOutlineEnabled &&
               Wanted.Contains(element) &&
               !ItemPinHelper.IsPinned(element) &&
               !ToolOutlineFilter.SuppressesOutline(element);
    }

    private static bool HasCustomerDemand(StoreClient client)
    {
        if (client == null)
        {
            return false;
        }

        if (client.IsClientBuying())
        {
            return true;
        }

        // Barter customers are not covered by IsClientBuying(): their
        // required items live in BarterOffer.conditions instead.
        return client.clientIntent == StoreClient.ClientIntent.BARTER &&
               client.barterOffer != null;
    }

    /// <summary>
    /// General merchants use ALL_TYPE or ALL_TYPE_EXCEPT_CONTRABAND. They
    /// accept essentially the entire store, so treating that as customer
    /// demand would outline every owned item and make the highlight useless.
    /// </summary>
    private static bool BuysEverything(StoreClient client)
    {
        if (client == null ||
            client.clientIntent == StoreClient.ClientIntent.BARTER)
        {
            return false;
        }

        List<string> tags = client.clientBuyingTagList;
        if (tags == null)
        {
            return false;
        }

        for (int i = 0; i < tags.Count; i++)
        {
            string tag = tags[i];
            if (string.Equals(tag, "ALL_TYPE", StringComparison.Ordinal) ||
                string.Equals(
                    tag,
                    "ALL_TYPE_EXCEPT_CONTRABAND",
                    StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsWantedByClient(StoreClient client, GameItem item)
    {
        if (client == null || item == null)
        {
            return false;
        }

        if (client.clientIntent != StoreClient.ClientIntent.BARTER)
        {
            return client.IsClientBuyingThisItem(item);
        }

        BarterOffer offer = client.barterOffer;
        if (offer == null || offer.conditions == null ||
            offer.conditions.Count == 0)
        {
            return false;
        }

        for (int i = 0; i < offer.conditions.Count; i++)
        {
            BarterCondition condition = offer.conditions[i];
            if (condition != null && condition.IsItemValid(item))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Variety buyers reject duplicate copies of an item identifier after
    /// one copy has been sold. The negotiation counter is the player's
    /// intent signal before that sale, so choose one counter copy per
    /// identifier as the reserved variety slot for outline purposes only.
    /// The currently negotiated item wins when several copies are present;
    /// otherwise the first counter copy is used.
    /// </summary>
    private static Dictionary<string, GameItem> GetCounterVarietyKeepers(
        StoreClient client)
    {
        Dictionary<string, GameItem> keepers =
            new Dictionary<string, GameItem>(StringComparer.Ordinal);
        if (client == null || !client.isRequireVariety)
        {
            return keepers;
        }

        try
        {
            EmporiumEntry entry = EmporiumEntry.Instance;
            List<GameItem> counterItems = entry != null &&
                                          entry.backInvinvElement != null
                ? entry.backInvinvElement.childItems
                : null;
            if (counterItems == null)
            {
                return keepers;
            }

            GameItem current = null;
            try
            {
                if (PlayerStore.HasInstance)
                {
                    current = PlayerStore.Instance.currentNegociatedItem;
                }
            }
            catch
            {
                current = null;
            }

            for (int i = 0; i < counterItems.Count; i++)
            {
                GameItem item = counterItems[i];
                if (item == null ||
                    string.IsNullOrEmpty(item.identifier) ||
                    !GeneralHelper.IsItemOwned(item))
                {
                    continue;
                }

                try
                {
                    if (!client.IsClientBuyingThisItem(item))
                    {
                        continue;
                    }

                    if (!keepers.ContainsKey(item.identifier) ||
                        ReferenceEquals(item, current))
                    {
                        keepers[item.identifier] = item;
                    }
                }
                catch
                {
                    // Ignore an item that is changing containers mid-scan.
                }
            }
        }
        catch
        {
            keepers.Clear();
        }

        return keepers;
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

    internal static void CopyWantedTo(
        List<GameItemElement> list,
        ICollection<GameItemElement> exclude = null)
    {
        if (list == null)
        {
            return;
        }

        foreach (GameItemElement element in Wanted)
        {
            if (element != null &&
                (exclude == null || !exclude.Contains(element)))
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

    internal static void Clear(bool redraw = true)
    {
        bool hadWanted = Wanted.Count > 0 || WantedColors.Count > 0;
        Wanted.Clear();
        WantedColors.Clear();
        if (redraw && hadWanted)
        {
            OutlineController.RefreshAll();
        }
    }

    private static GameItemElement FindNearestVisibleContainer(GameItem item)
    {
        GameItem parent;
        try
        {
            parent = item != null && item.parentInventory != null
                ? item.parentInventory.GetParentItem()
                : null;
        }
        catch
        {
            return null;
        }

        for (int depth = 0; depth < 16 && parent != null; depth++)
        {
            try
            {
                if (parent is GameItemElement element &&
                    !ReferenceEquals(parent, item) &&
                    !ItemPinHelper.IsPinned(element) &&
                    !element.IsDestroyed() &&
                    OutlineController.CanShow(element))
                {
                    return element;
                }

                parent = parent.parentInventory != null
                    ? parent.parentInventory.GetParentItem()
                    : null;
            }
            catch
            {
                return null;
            }
        }

        return null;
    }

    /// <summary>
    /// Liquid containers inside a machine are demand candidates only when
    /// they actually hold water. Empty bottles (and non-water liquids) should
    /// not light up just because the customer buys water.
    /// </summary>
    private static bool IsEmptyBottleInMachine(GameItem item)
    {
        if (item == null || !item.IsTag("LIQUID_CONTAINER_TAG"))
        {
            return false;
        }

        bool insideMachine = false;
        try
        {
            GameInventory inventory = item.parentInventory;
            while (inventory != null)
            {
                GameItem parent = inventory.GetParentItem();
                if (IsMachineItem(parent))
                {
                    insideMachine = true;
                    break;
                }

                inventory = parent != null ? parent.parentInventory : null;
            }
        }
        catch
        {
            return false;
        }

        if (!insideMachine)
        {
            return false;
        }

        try
        {
            return WaterHelper.GetWaterPurity(item) <= 0;
        }
        catch
        {
            return WaterHelper.IsEmpty(item);
        }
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
                if (string.IsNullOrEmpty(role))
                {
                    return true;
                }

                string normalized = role.ToLowerInvariant();
                if (MachineOutputRules.IsOutputRole(normalized))
                {
                    return false;
                }

                // Most "container" panels are loaded with ingredients. Only
                // the machines whose product is actually collected from that
                // panel are treated as output.
                if (normalized == "container")
                {
                    return !MachineOutputRules.IsResultContainerMachine(parent);
                }

                // Feed-dispenser storage is an input stock for producing
                // animals, not a saleable output slot.
                if (normalized == "storage" &&
                    parent.IsTag("FEED_DISPENSER_TAG"))
                {
                    return true;
                }

                return IsBlockedMachineRole(normalized);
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

        // Expanded storage bays and similar containers also use a
        // MachineryPanelRow for their tabbed window, but they are storage,
        // not machines. Treating them as machines would suppress empty
        // liquid containers that a household customer wants to buy.
        if (item.IsGameItemType("STORAGE"))
        {
            return false;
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
            // Water slots are demand candidates when they actually contain
            // water: hydroponics and the aquaculture system keep saleable
            // water bottles/tanks in these panels. Empty containers and
            // non-water liquids are filtered by IsEmptyBottleInMachine.
            case "water":
            case "base_water":
            case "hq_water":
            case "pure_water":
                return false;
            // Input, processing and installed-part slots.
            case "power":
            case "module":
            case "input":
            case "input_disk":
            case "output_disk":
            case "seed":
            case "chip":
            case "note":
            case "dispenser":
            case "butcher":
            case "batteries":
            case "battery":
            case "filters":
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
