using System;
using System.Collections.Generic;
using UnityEngine;

namespace Outliner;

/// <summary>
/// Scans the store's item graph for actionable problems and drives warning
/// overlays:
///  - powered-on machines that cannot draw the energy for their next cycle
///  - visible stolen items (heat) and their enclosing containers
///  - visible contraband and its enclosing containers
///  - items with a real durability of zero
/// </summary>
internal static class WarningController
{
    private static readonly Dictionary<GameItemElement, WarningOverlay> Overlays =
        new Dictionary<GameItemElement, WarningOverlay>();

    private static readonly List<GameItemElement> Stale = new List<GameItemElement>();
    private static readonly HashSet<GameItem> Underpowered = new HashSet<GameItem>();
    private static float nextRefresh;
    private static bool failureLogged;
    private static int lastUnderpoweredCount = -1;

    internal static void Enable()
    {
        nextRefresh = 0f;
        failureLogged = false;
    }

    internal static void Tick(EmporiumEntry entry)
    {
        if (!ModEntry.Enabled || entry == null)
        {
            return;
        }

        if (Time.unscaledTime < nextRefresh)
        {
            return;
        }

        nextRefresh = Time.unscaledTime + 0.35f;
        if (entry.invWindow == null || !entry.invWindow.IsVisible())
        {
            return;
        }

        Refresh();
    }

    internal static void ForceRefresh()
    {
        if (!ModEntry.Enabled)
        {
            return;
        }

        nextRefresh = Time.unscaledTime + 0.35f;
        Refresh();
    }

    internal static void Refresh()
    {
        if (!PlayerStore.HasInstance)
        {
            Clear();
            return;
        }

        try
        {
            CustomerOutlineController.Refresh();
            Dictionary<GameItem, WarningKind> flags = BuildFlags();
            HashSet<GameItemElement> active = new HashSet<GameItemElement>();
            foreach (KeyValuePair<GameItem, WarningKind> pair in flags)
            {
                if (!(pair.Key is GameItemElement element) || !CanShow(element))
                {
                    continue;
                }

                Show(element, pair.Value);
                active.Add(element);
            }

            RemoveStale(active);
            OutlineController.RefreshAll();
            BringBadgesToFront();
        }
        catch (Exception ex)
        {
            if (!failureLogged)
            {
                failureLogged = true;
                ModEntry.Error(ex, "Could not update item warnings");
            }
        }
    }

    internal static void GeometryChanged(GameItemElement element)
    {
        if (element == null || !Overlays.TryGetValue(element, out WarningOverlay overlay))
        {
            return;
        }

        try
        {
            if (!CanShow(element))
            {
                overlay.Hide();
                return;
            }

            PixelWindow window = element.middle.FindParentWindow();
            overlay.Draw(overlay.Flags, window);
            BringBadgesToFront();
        }
        catch (Exception ex)
        {
            overlay.Hide();
            ModEntry.Error(ex, "Could not update item warning geometry");
        }
    }

    internal static void BackgroundChanged(GameItemElement element, bool visible)
    {
        if (element == null || !Overlays.TryGetValue(element, out WarningOverlay overlay))
        {
            return;
        }

        if (!visible || !CanShow(element))
        {
            overlay.Hide();
            return;
        }

        GeometryChanged(element);
    }

    internal static void ItemDestroyed(GameItemElement element)
    {
        if (element == null)
        {
            return;
        }

        if (Overlays.TryGetValue(element, out WarningOverlay overlay))
        {
            overlay.Dispose();
            Overlays.Remove(element);
        }

        OutlineController.ItemDestroyed(element);
    }

    internal static void Clear()
    {
        foreach (WarningOverlay overlay in Overlays.Values)
        {
            overlay.Dispose();
        }

        Overlays.Clear();
        Stale.Clear();
        Underpowered.Clear();
        lastUnderpoweredCount = -1;
        CustomerOutlineController.Clear();
        OutlineController.Clear();
    }

    internal static void SetOtherOutlinesHidden(bool hidden)
    {
        OutlineController.RefreshAll();
    }

    internal static void CopyFlaggedTo(List<GameItemElement> list)
    {
        if (list == null)
        {
            return;
        }

        foreach (GameItemElement element in Overlays.Keys)
        {
            if (element != null)
            {
                list.Add(element);
            }
        }
    }

    internal static bool TryGetFlags(GameItemElement element, out WarningKind flags)
    {
        if (element != null && Overlays.TryGetValue(element, out WarningOverlay overlay))
        {
            flags = overlay.Flags;
            return true;
        }

        flags = WarningKind.None;
        return false;
    }

    internal static void CopyBadgeRectsTo(
        GameItemElement element,
        List<RectTransform> target)
    {
        if (target == null || element == null)
        {
            return;
        }

        if (Overlays.TryGetValue(element, out WarningOverlay overlay))
        {
            overlay.CopyBadgeRectsTo(target);
        }
    }

    internal static void CopyAllBadgeRectsTo(List<RectTransform> target)
    {
        if (target == null)
        {
            return;
        }

        foreach (WarningOverlay overlay in Overlays.Values)
        {
            overlay.CopyBadgeRectsTo(target);
        }
    }

    internal static void BringBadgesToFront()
    {
        foreach (WarningOverlay overlay in Overlays.Values)
        {
            overlay.BringBadgesToFront();
        }
    }

    /// <summary>
    /// Search can start or stop between warning scans. Re-evaluate the single
    /// outline immediately; warning icons do not need to be rebuilt.
    /// </summary>
    internal static void SearchStateChanged()
    {
        try
        {
            OutlineController.RefreshAll();
            BringBadgesToFront();
        }
        catch (Exception ex)
        {
            ModEntry.Error(ex, "Could not update warning outlines");
        }
    }

    private static void Show(GameItemElement element, WarningKind flags)
    {
        if (element == null || element.IsDestroyed() || element.middle == null ||
            element.background == null || element.background.image == null ||
            !element.middle.gameObject.activeInHierarchy || !element.background.image.enabled)
        {
            return;
        }

        PixelWindow window = element.middle.FindParentWindow();
        if (window == null || window.handler == null || !window.IsVisible())
        {
            return;
        }

        if (!Overlays.TryGetValue(element, out WarningOverlay overlay))
        {
            overlay = new WarningOverlay(element);
            Overlays.Add(element, overlay);
        }

        overlay.Draw(flags, window);
    }

    private static bool CanShow(GameItemElement element)
    {
        if (element == null || element.IsDestroyed() || element.middle == null ||
            element.background == null || element.background.image == null ||
            !element.middle.gameObject.activeInHierarchy || !element.background.image.enabled)
        {
            return false;
        }

        PixelWindow window = element.middle.FindParentWindow();
        return window != null && window.handler != null && window.IsVisible();
    }

    private static void RemoveStale(HashSet<GameItemElement> active)
    {
        Stale.Clear();
        foreach (KeyValuePair<GameItemElement, WarningOverlay> pair in Overlays)
        {
            if (pair.Key == null || !active.Contains(pair.Key) || pair.Value == null)
            {
                Stale.Add(pair.Key);
            }
        }

        for (int i = 0; i < Stale.Count; i++)
        {
            GameItemElement element = Stale[i];
            if (element != null && Overlays.TryGetValue(element, out WarningOverlay overlay))
            {
                overlay.Dispose();
                Overlays.Remove(element);
            }
        }

        Stale.Clear();
    }

    private static Dictionary<GameItem, WarningKind> BuildFlags()
    {
        Dictionary<GameItem, WarningKind> flags = new Dictionary<GameItem, WarningKind>();
        FindUnderpoweredMachines();

        List<GameItem> items = PlayerStore.Instance.FindAllItem();
        for (int i = 0; i < items.Count; i++)
        {
            GameItem item = items[i];
            bool available = SearchMatcher.IsAvailable(item);
            bool power = Underpowered.Contains(item);
            bool stolen = IsStolenRisk(item);
            bool contraband = IsContrabandRisk(item);
            bool outputReady = IsMachineOutputReady(item);
            if (!available && !power && !stolen && !contraband && !outputReady)
            {
                continue;
            }

            WarningKind own = WarningKind.None;
            if (power)
            {
                own |= WarningKind.Power;
            }

            if (outputReady)
            {
                own |= WarningKind.OutputReady;
            }

            // Stolen and contraband items are always marked, even when they
            // are inside a security-search-safe container. Container
            // propagation below is what respects security reachability.
            if (stolen)
            {
                own |= WarningKind.Stolen;
            }

            if (contraband)
            {
                own |= WarningKind.Contraband;
            }

            if (available && (IsBroken(item) || IsEmptyPackage(item)))
            {
                own |= WarningKind.Broken;
            }

            if (!WarningStyle.Any(own))
            {
                continue;
            }

            AddKindWithContainerSetting(item, WarningKind.Stolen, own, flags);
            AddKindWithContainerSetting(item, WarningKind.Contraband, own, flags);
            AddKindWithContainerSetting(item, WarningKind.Power, own, flags);
            AddKindWithContainerSetting(item, WarningKind.Broken, own, flags);
            AddKindWithContainerSetting(item, WarningKind.OutputReady, own, flags);
            AddFlag(flags, item, own);
        }

        return flags;
    }

    private static void AddKindWithContainerSetting(
        GameItem item,
        WarningKind kind,
        WarningKind own,
        Dictionary<GameItem, WarningKind> flags)
    {
        if (!WarningStyle.Has(own, kind))
        {
            return;
        }

        if (ModSettings.WarningContainersEnabled(kind))
        {
            AddWithAncestors(item, kind, flags);
        }
        else
        {
            AddFlag(flags, item, kind);
        }
    }

    private static void AddWithAncestors(
        GameItem item,
        WarningKind value,
        Dictionary<GameItem, WarningKind> flags)
    {
        AddFlag(flags, item, value);
        try
        {
            List<GameItem> parents = GraphUtils.FindParentsType<GameItem>(item, null, _ => true);
            for (int i = 0; i < parents.Count; i++)
            {
                // The item itself is always marked, but a container that
                // security cannot search stays unmarked.
                if (IsSecurityFindable(parents[i]))
                {
                    AddFlag(flags, parents[i], value);
                }
            }
        }
        catch (Exception ex)
        {
            ModEntry.WarnOnce("Could not walk warning ancestors: " + ex.Message);
        }
    }

    private static void AddFlag(
        Dictionary<GameItem, WarningKind> flags,
        GameItem item,
        WarningKind value)
    {
        if (item == null || !WarningStyle.Any(value))
        {
            return;
        }

        if (flags.TryGetValue(item, out WarningKind current))
        {
            flags[item] = current | value;
        }
        else
        {
            flags[item] = value;
        }
    }

    /// <summary>
    /// Marks a machine when one of its output panels contains a finished item.
    /// Input, module, battery, filter and processing panels are ignored.
    /// </summary>
    private static bool IsMachineOutputReady(GameItem item)
    {
        if (item == null)
        {
            return false;
        }

        try
        {
            if (!(item.contentWindow?.childElement is MachineryPanelRow row))
            {
                return false;
            }

            IReadOnlyList<MachineryPanel> panels = row.Panels;
            for (int i = 0; i < panels.Count; i++)
            {
                MachineryPanel panel = panels[i];
                if (panel == null || !IsOutputRole(panel.role))
                {
                    continue;
                }

                List<GraphNodeStorage> storages = new List<GraphNodeStorage>();
                panel.CollectStorage(storages);
                for (int s = 0; s < storages.Count; s++)
                {
                    if (storages[s] is GameInventory inventory)
                    {
                        List<GameItem> children = inventory.childItems;
                        if (children != null && children.Count > 0)
                        {
                            return true;
                        }
                    }
                }
            }
        }
        catch
        {
            // A machine window can be mid-rebuild; retry on the next scan.
        }

        return false;
    }

    private static bool IsOutputRole(string role)
    {
        if (string.IsNullOrEmpty(role))
        {
            return false;
        }

        switch (role.ToLowerInvariant())
        {
            case "output":
            case "output_disk":
            case "eject":
            case "dispenser":
            case "distillate":
            case "wine":
                return true;
            default:
                return false;
        }
    }

    internal static bool IsStolenRisk(GameItem item)
    {
        if (item == null || !item.IsTag("STOLEN_TAG"))
        {
            return false;
        }

        try
        {
            return item.GetTagReadonly("STOLEN_VALUE_INT").GetInt() > 0;
        }
        catch
        {
            return true;
        }
    }

    internal static bool IsContrabandRisk(GameItem item)
    {
        if (item == null || !item.IsTag("CONTRABAND_ITEM_TAG"))
        {
            return false;
        }

        try
        {
            return ContrabandHelper.GetContrabandLevelInInt(item) > 0;
        }
        catch
        {
            return true;
        }
    }

    private static bool IsBroken(GameItem item)
    {
        if (item == null || !item.IsTag("DURABILITY_TAG"))
        {
            return false;
        }

        try
        {
            int max = item.GetTagReadonly("MAX_DURABILITY_TAG").GetInt();
            if (max <= 0)
            {
                return false;
            }

            return item.GetTagReadonly("DURABILITY_TAG").GetInt() <= 0;
        }
        catch
        {
            return false;
        }
    }

    private static bool IsEmptyPackage(GameItem item)
    {
        if (item == null || item.contentWindow == null)
        {
            return false;
        }

        // Small item packages: tablet bottles, seed packets, test-strip vials,
        // beer cases and similar PRE_CONTAINER / STORABLE_PACKAGE containers.
        if (!item.IsTag("PRE_CONTAINER_TAG") && !item.IsTag("STORABLE_PACKAGE_TAG"))
        {
            return false;
        }

        if (item.IsTag("BACKPACK_TAG") || item.IsTag("SYSTEM_TAG"))
        {
            return false;
        }

        try
        {
            List<GameItem> contents = GraphUtils.FindAllChildrenType<GameItem>(item.contentWindow);
            return contents.Count == 0;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Mirrors the game's security-search reachability. Flagged items behind a
    /// lock, inside a hidden/stash container, or in the closed poster hole are
    /// safe and are not marked. When the poster is pulled open, the hole
    /// contents become visible and are marked normally.
    /// </summary>
    private static bool IsSecurityFindable(GameItem item)
    {
        if (item == null || IsConcealed(item))
        {
            return false;
        }

        try
        {
            List<GameItem> parents = GraphUtils.FindParentsType<GameItem>(item, null, _ => true);
            for (int i = 0; i < parents.Count; i++)
            {
                if (IsConcealed(parents[i]))
                {
                    return false;
                }
            }

            if (IsInsidePosterHole(item) && !IsPosterPulled())
            {
                return false;
            }
        }
        catch (Exception ex)
        {
            ModEntry.WarnOnce("Could not debug security visibility: " + ex.Message);
        }

        return true;
    }

    private static bool IsConcealed(GameItem item)
    {
        if (item == null)
        {
            return false;
        }

        return item.IsTag("ITEM_HIDDEN_TAG") ||
               item.IsTag("ITEM_BEHIND_LOCK_TAG") ||
               item.IsTag("LOCKED_TAG") ||
               ContrabandHelper.IsSmugglerBay(item);
    }

    private static bool IsInsidePosterHole(GameItem item)
    {
        EmporiumEntry entry = EmporiumEntry.Instance;
        if (entry == null || entry.hiddenElement == null)
        {
            return false;
        }

        try
        {
            if (ReferenceEquals(item.parentInventory, entry.hiddenElement))
            {
                return true;
            }

            List<GameInventory> parents = GraphUtils.FindParentsType<GameInventory>(item, null, _ => true);
            for (int i = 0; i < parents.Count; i++)
            {
                if (ReferenceEquals(parents[i], entry.hiddenElement))
                {
                    return true;
                }
            }
        }
        catch
        {
            return false;
        }

        return false;
    }

    private static bool IsPosterPulled()
    {
        return StorePoster.Instance != null && StorePoster.Instance.isPulled;
    }

    /// <summary>
    /// Scans the store's own item graph rather than the ship graph, so machines
    /// inside the shop and inside shop containers are included. Machines with
    /// a local cell are checked against that cell; machines without one share
    /// the available power-source pool.
    /// </summary>
    private static void FindUnderpoweredMachines()
    {
        Underpowered.Clear();
        if (!PlayerStore.HasInstance)
        {
            return;
        }

        List<GameItem> items;
        try
        {
            items = PlayerStore.Instance.FindAllItem();
        }
        catch
        {
            return;
        }

        List<GameItem> machines = new List<GameItem>();
        int furniturePower = 0;

        for (int i = 0; i < items.Count; i++)
        {
            GameItem item = items[i];
            if (item == null)
            {
                continue;
            }

            if (item.IsTag("power_source_furniture"))
            {
                furniturePower += ReadFurniturePower(item);
            }

            if (!IsPoweredOnMachine(item))
            {
                continue;
            }

            int draw = GetInt(item, "machinery_drawn_power");
            if (draw > 0)
            {
                machines.Add(item);
            }
        }

        int available = furniturePower;
        try
        {
            available = Mathf.Max(available, PowerHelper.CheckAvailablePower(true));
        }
        catch
        {
            // The store graph may not expose a ship power source; the
            // furniture scan above is still authoritative.
        }

        for (int i = 0; i < machines.Count; i++)
        {
            GameItem machine = machines[i];
            int draw = GetInt(machine, "machinery_drawn_power");
            if (draw <= 0)
            {
                continue;
            }

            GameSlotInventory batterySlot = null;
            try
            {
                batterySlot = MachineHelper.GetBatterySlot(machine);
            }
            catch
            {
                batterySlot = null;
            }

            if (batterySlot != null)
            {
                bool canPower = false;
                try
                {
                    canPower = MachineHelper.CanPower(machine, batterySlot);
                }
                catch
                {
                    canPower = false;
                }

                // A machine with no installed cell or with a cell that cannot
                // cover its next draw is visible as an energy warning.
                if (!canPower)
                {
                    Underpowered.Add(machine);
                }

                continue;
            }

            // Machines without a local cell draw from the shared pool.
            if (draw <= available)
            {
                available -= draw;
            }
            else
            {
                Underpowered.Add(machine);
            }
        }

        if (Underpowered.Count != lastUnderpoweredCount)
        {
            lastUnderpoweredCount = Underpowered.Count;
            ModEntry.Log?.Log("Energy warnings: " + lastUnderpoweredCount + " machine(s).");
        }
    }

    private static bool IsPoweredOnMachine(GameItem item)
    {
        if (item == null || item.unitCount <= 0 || item.isDebugMenu)
        {
            return false;
        }

        if (!item.IsTag("machinery") || item.IsTag("BROKEN_MACHINE_TAG"))
        {
            return false;
        }

        try
        {
            return item.GetTagReadonly("is_machinery_powered").GetBool();
        }
        catch
        {
            return false;
        }
    }

    private static int ReadFurniturePower(GameItem furniture)
    {
        int total = 0;
        try
        {
            List<GameItem> children = GraphUtils.FindAllChildrenType<GameItem>(furniture);
            for (int i = 0; i < children.Count; i++)
            {
                GameItem child = children[i];
                if (child == null || !child.IsTag("power_source_item"))
                {
                    continue;
                }

                try
                {
                    total += Mathf.Max(0, PowerHelper.GetAvailableEnergyFromItem(child, true));
                }
                catch
                {
                    // Keep any energy from other cells.
                }
            }
        }
        catch
        {
            return 0;
        }

        return total;
    }

    private static int GetInt(GameItem item, string tag)
    {
        try
        {
            return item.GetTagReadonly(tag).GetInt();
        }
        catch
        {
            return 0;
        }
    }
}
