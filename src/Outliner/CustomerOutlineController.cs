using System;
using System.Collections.Generic;
using UnityEngine;

namespace Outliner;

/// <summary>
/// Separate green contour for items the current customer wants to buy. This
/// does not participate in warning priority; it is its own outline layer.
/// </summary>
internal static class CustomerOutlineController
{
    private static readonly Dictionary<GameItemElement, SpriteOutline> Outlines =
        new Dictionary<GameItemElement, SpriteOutline>();
    private static readonly HashSet<GameItemElement> Wanted = new HashSet<GameItemElement>();
    private static readonly Dictionary<GameItemElement, int> WantedColors =
        new Dictionary<GameItemElement, int>();
    private static readonly List<GameItemElement> Stale = new List<GameItemElement>();
    private static readonly List<GameItemElement> OrderBuffer = new List<GameItemElement>();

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

        HashSet<GameItemElement> previousWanted = new HashSet<GameItemElement>(Wanted);
        HashSet<GameItemElement> active = new HashSet<GameItemElement>();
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

            foreach (KeyValuePair<GameItemElement, int> pair in WantedColors)
            {
                if (CanShow(pair.Key))
                {
                    Show(pair.Key, pair.Value);
                    active.Add(pair.Key);
                }
            }
        }
        catch (Exception ex)
        {
            ModEntry.WarnOnce("Could not update customer-wanted outlines: " + ex.Message);
        }

        RemoveStale(active);
        foreach (GameItemElement element in previousWanted)
        {
            if (element != null && !Wanted.Contains(element))
            {
                HighlightController.SetSearchFrameGap(element, SearchFrame.DefaultGap);
            }
        }

        UpdateSearchFrames();
    }

    internal static int WantedWidth(GameItemElement element)
    {
        if (element == null || !Wanted.Contains(element) || !ModSettings.CustomerOutlineEnabled)
        {
            return 0;
        }

        return ModSettings.CustomerWidth;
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

    private static Color ColorFor(int variant)
    {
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

    internal static void GeometryChanged(GameItemElement element)
    {
        if (element == null || !Outlines.TryGetValue(element, out SpriteOutline outline))
        {
            return;
        }

        if (!CanShow(element) || !Wanted.Contains(element))
        {
            outline.Hide();
            return;
        }

        int variant = WantedColors.TryGetValue(element, out int value) ? value : 0;
        outline.SetExtraGap(0);
        outline.SetStyle(ColorFor(variant), ModSettings.CustomerWidth);
        outline.Draw();
        HighlightController.BringMatchedFrameToFront(element);
    }

    internal static void BackgroundChanged(GameItemElement element, bool visible)
    {
        if (element == null || !visible)
        {
            if (Outlines.TryGetValue(element, out SpriteOutline outline))
            {
                outline.Hide();
            }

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

        if (Outlines.TryGetValue(element, out SpriteOutline outline))
        {
            outline.Dispose();
            Outlines.Remove(element);
        }

        Wanted.Remove(element);
    }

    internal static void Clear()
    {
        foreach (SpriteOutline outline in Outlines.Values)
        {
            outline.Dispose();
        }

        foreach (GameItemElement element in Wanted)
        {
            if (element != null)
            {
                HighlightController.SetSearchFrameGap(element, SearchFrame.DefaultGap);
            }
        }

        Outlines.Clear();
        Wanted.Clear();
        WantedColors.Clear();
        Stale.Clear();
    }

    private static void Show(GameItemElement element, int variant)
    {
        if (!Outlines.TryGetValue(element, out SpriteOutline outline))
        {
            outline = new SpriteOutline(element.background);
            Outlines.Add(element, outline);
        }

        outline.SetExtraGap(0);
        outline.SetStyle(ColorFor(variant), ModSettings.CustomerWidth);
        outline.Draw();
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
        foreach (KeyValuePair<GameItemElement, SpriteOutline> pair in Outlines)
        {
            if (pair.Key == null || !active.Contains(pair.Key) || pair.Value == null)
            {
                Stale.Add(pair.Key);
            }
        }

        for (int i = 0; i < Stale.Count; i++)
        {
            GameItemElement element = Stale[i];
            if (element != null && Outlines.TryGetValue(element, out SpriteOutline outline))
            {
                outline.Dispose();
                Outlines.Remove(element);
            }
        }

        Stale.Clear();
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

    internal static void UpdateSearchFrames()
    {
        foreach (GameItemElement element in Wanted)
        {
            if (element != null)
            {
                HighlightController.SetSearchFrameGap(
                    element,
                    ModSettings.CustomerWidth + Mathf.Clamp(
                        Mathf.RoundToInt(ModSettings.BorderWidth),
                        1,
                        3) + 2f);
                HighlightController.BringMatchedFrameToFront(element);
            }
        }
    }

    /// <summary>
    /// Puts the customer rings above warning rings with a stable spatial sort.
    /// WarningController calls this after redrawing warnings, then raises the
    /// search frames and icons above both. Without the stable order, rings that
    /// touch or cross can swap draw order between refreshes.
    /// </summary>
    internal static void BringToFront()
    {
        OrderBuffer.Clear();
        foreach (GameItemElement element in Wanted)
        {
            if (element != null && Outlines.ContainsKey(element))
            {
                OrderBuffer.Add(element);
            }
        }

        OrderBuffer.Sort(OutlineOrder.Compare);
        for (int i = 0; i < OrderBuffer.Count; i++)
        {
            if (Outlines.TryGetValue(OrderBuffer[i], out SpriteOutline outline))
            {
                outline.BringToFront();
            }
        }

        OrderBuffer.Clear();
    }
}
