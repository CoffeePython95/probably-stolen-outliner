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

    internal static void Refresh()
    {
        if (!PlayerStore.HasInstance)
        {
            Clear();
            return;
        }

        try
        {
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

            BringBadgesToFront();
            RemoveStale(active);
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
    }

    internal static void BringBadgesToFront()
    {
        foreach (WarningOverlay overlay in Overlays.Values)
        {
            overlay.BringBadgesToFront();
        }
    }

    /// <summary>
    /// Search frames can start or stop between warning scans. Redraw the
    /// existing warning overlays immediately so their rings move out of the
    /// way of a new search ring (or move back in when it closes) without
    /// rescanning the whole inventory.
    /// </summary>
    internal static void SearchStateChanged()
    {
        try
        {
            foreach (KeyValuePair<GameItemElement, WarningOverlay> pair in Overlays)
            {
                GameItemElement element = pair.Key;
                WarningOverlay overlay = pair.Value;
                if (element == null || overlay == null || !CanShow(element))
                {
                    continue;
                }

                PixelWindow window = element.middle.FindParentWindow();
                if (window != null && window.handler != null)
                {
                    overlay.Draw(overlay.Flags, window);
                }
            }

            BringBadgesToFront();
        }
        catch (Exception ex)
        {
            ModEntry.Error(ex, "Could not update warning spacing");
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
            if (!SearchMatcher.IsAvailable(item))
            {
                continue;
            }

            WarningKind own = WarningKind.None;
            if (Underpowered.Contains(item))
            {
                own |= WarningKind.Power;
            }

            bool stolen = IsStolenRisk(item);
            bool contraband = IsContrabandRisk(item);
            if ((stolen || contraband) && IsSecurityFindable(item))
            {
                if (stolen)
                {
                    own |= WarningKind.Stolen;
                }

                if (contraband)
                {
                    own |= WarningKind.Contraband;
                }
            }

            if (IsBroken(item))
            {
                own |= WarningKind.Broken;
            }

            if (!WarningStyle.Any(own))
            {
                continue;
            }

            WarningKind security = own & (WarningKind.Stolen | WarningKind.Contraband);
            if (WarningStyle.Any(security))
            {
                AddWithAncestors(item, security, flags);
            }

            AddFlag(flags, item, own);
        }

        return flags;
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
                AddFlag(flags, parents[i], value);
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

    private static bool IsStolenRisk(GameItem item)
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

    private static bool IsContrabandRisk(GameItem item)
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
    /// Local battery machines are checked against their installed cell. Machines
    /// without a local cell share the ship/station power pool, so the pool is
    /// allocated in the same order the game uses for its power pass.
    /// </summary>
    private static void FindUnderpoweredMachines()
    {
        Underpowered.Clear();
        List<GameItem> machines;
        try
        {
            machines = MachineryHelper.GetAllPoweredOnMachinery(true);
        }
        catch
        {
            return;
        }

        int available = 0;
        bool shipPowerKnown = false;
        try
        {
            available = PowerHelper.CheckAvailablePower(true);
            shipPowerKnown = true;
        }
        catch
        {
            shipPowerKnown = false;
        }

        for (int i = 0; i < machines.Count; i++)
        {
            GameItem machine = machines[i];
            if (machine == null || !SearchMatcher.IsAvailable(machine) ||
                !machine.IsTag("machinery") || machine.IsTag("BROKEN_MACHINE_TAG"))
            {
                continue;
            }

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

                if (!canPower)
                {
                    Underpowered.Add(machine);
                }

                continue;
            }

            if (!shipPowerKnown)
            {
                continue;
            }

            if (draw <= available)
            {
                available -= draw;
            }
            else
            {
                Underpowered.Add(machine);
            }
        }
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
