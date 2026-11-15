using System;
using System.Collections.Generic;
using UnityEngine;

namespace Outliner;

/// <summary>
/// Owns exactly one outline per item and chooses which outline kind wins from
/// the unified priority list. Keeping rendering in one place prevents the
/// search, customer and warning layers from drawing multiple rings at once.
/// </summary>
internal static class OutlineController
{
    private static readonly Dictionary<GameItemElement, ItemOutline> Outlines =
        new Dictionary<GameItemElement, ItemOutline>();
    private static readonly HashSet<GameItemElement> Active =
        new HashSet<GameItemElement>();
    private static readonly HashSet<GameItemElement> Seen =
        new HashSet<GameItemElement>();
    private static readonly List<GameItemElement> Candidates =
        new List<GameItemElement>();
    private static readonly List<GameItemElement> Stale =
        new List<GameItemElement>();
    private static readonly List<GameItemElement> OrderBuffer =
        new List<GameItemElement>();
    private static readonly List<RectTransform> BadgeBuffer =
        new List<RectTransform>();
    private static bool loggedIconMask;

    internal static void RefreshAll()
    {
        if (!ModEntry.Enabled || !PlayerStore.HasInstance)
        {
            Clear();
            return;
        }

        try
        {
            Candidates.Clear();
            Seen.Clear();
            Active.Clear();

            HighlightController.CopyMatchedTo(Candidates);
            CustomerOutlineController.CopyWantedTo(Candidates);
            WarningController.CopyFlaggedTo(Candidates);

            for (int i = 0; i < Candidates.Count; i++)
            {
                GameItemElement element = Candidates[i];
                if (element == null || !Seen.Add(element))
                {
                    continue;
                }

                try
                {
                    if (DrawElement(element))
                    {
                        Active.Add(element);
                    }
                }
                catch (Exception ex)
                {
                    Hide(element);
                    ModEntry.WarnOnce("Could not draw an item outline: " + ex.Message);
                }
            }

            RemoveStale();
            BringAllToFront();
        }
        catch (Exception ex)
        {
            ModEntry.Error(ex, "Could not update item outlines");
        }
    }

    internal static void GeometryChanged(GameItemElement element)
    {
        if (element == null || !Outlines.ContainsKey(element))
        {
            return;
        }

        if (!CanShow(element))
        {
            Hide(element);
            return;
        }

        try
        {
            if (DrawElement(element))
            {
                Active.Add(element);
            }
            else
            {
                Active.Remove(element);
            }

            BringAllToFront();
        }
        catch (Exception ex)
        {
            Hide(element);
            Active.Remove(element);
            ModEntry.Error(ex, "Could not update item outline geometry");
        }
    }

    internal static void BackgroundChanged(GameItemElement element, bool visible)
    {
        if (element == null || !Outlines.ContainsKey(element))
        {
            return;
        }

        if (!visible)
        {
            Hide(element);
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

        if (Outlines.TryGetValue(element, out ItemOutline outline))
        {
            outline.Dispose();
            Outlines.Remove(element);
        }

        Active.Remove(element);
    }

    internal static void Clear()
    {
        foreach (ItemOutline outline in Outlines.Values)
        {
            outline.Dispose();
        }

        Outlines.Clear();
        Active.Clear();
        Candidates.Clear();
        Seen.Clear();
        Stale.Clear();
        OrderBuffer.Clear();
        BadgeBuffer.Clear();
    }

    internal static void BringAllToFront()
    {
        OrderBuffer.Clear();
        foreach (GameItemElement element in Active)
        {
            if (element != null && Outlines.ContainsKey(element))
            {
                OrderBuffer.Add(element);
            }
        }

        OrderBuffer.Sort(OutlineOrder.Compare);
        for (int i = 0; i < OrderBuffer.Count; i++)
        {
            if (Outlines.TryGetValue(OrderBuffer[i], out ItemOutline outline))
            {
                outline.BringToFront();
            }
        }

        OrderBuffer.Clear();
        WarningController.BringBadgesToFront();
    }

    private static bool DrawElement(GameItemElement element)
    {
        if (!CanShow(element))
        {
            Hide(element);
            return false;
        }

        WarningController.TryGetFlags(element, out WarningKind flags);
        OutlineKind kind = OutlineKinds.Choose(element, flags);
        if (kind == OutlineKind.None)
        {
            Hide(element);
            return false;
        }

        if (!Outlines.TryGetValue(element, out ItemOutline outline))
        {
            outline = new ItemOutline(element);
            Outlines.Add(element, outline);
        }

        BadgeBuffer.Clear();
        WarningController.CopyBadgeRectsTo(element, BadgeBuffer);
        if (!loggedIconMask && BadgeBuffer.Count > 0)
        {
            loggedIconMask = true;
            ModEntry.Log.Log("Outline icon cut-outs active: " + BadgeBuffer.Count + " icon(s).");
        }

        outline.Draw(
            kind,
            OutlineKinds.ColorFor(kind, element),
            OutlineKinds.WidthFor(kind),
            ModSettings.GridOutlines,
            BadgeBuffer);
        return outline.Visible;
    }

    private static void Hide(GameItemElement element)
    {
        if (element != null && Outlines.TryGetValue(element, out ItemOutline outline))
        {
            outline.Hide();
        }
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

    private static void RemoveStale()
    {
        Stale.Clear();
        foreach (KeyValuePair<GameItemElement, ItemOutline> pair in Outlines)
        {
            if (pair.Key == null || !Active.Contains(pair.Key) || pair.Value == null)
            {
                Stale.Add(pair.Key);
            }
        }

        for (int i = 0; i < Stale.Count; i++)
        {
            GameItemElement element = Stale[i];
            if (element != null && Outlines.TryGetValue(element, out ItemOutline outline))
            {
                outline.Dispose();
                Outlines.Remove(element);
            }
        }

        Stale.Clear();
    }
}
