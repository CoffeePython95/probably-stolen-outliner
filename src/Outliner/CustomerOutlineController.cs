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

                if (!wanted)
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

                // Customer intent ignores security container boundaries:
                // mark enclosing containers all the way up so a wanted item
                // inside a closed bag is still discoverable.
                try
                {
                    List<GameItem> parents = GraphUtils.FindParentsType<GameItem>(
                        item,
                        null,
                        _ => true);
                    for (int p = 0; p < parents.Count; p++)
                    {
                        if (parents[p] is GameItemElement parentElement)
                        {
                            Mark(parentElement, variant);
                        }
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
                HighlightController.SetSearchFrameGap(element, 0f);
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
                HighlightController.SetSearchFrameGap(element, 0f);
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
                        6) + 2f);
                HighlightController.BringMatchedFrameToFront(element);
            }
        }
    }
}
