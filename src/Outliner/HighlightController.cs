using System;
using System.Collections.Generic;
using UnityEngine;

namespace Outliner;

internal static class HighlightController
{
    private static readonly Dictionary<GameItemElement, SearchFrame> Frames =
        new Dictionary<GameItemElement, SearchFrame>();

    private static readonly HashSet<GameItemElement> Matched = new HashSet<GameItemElement>();
    private static readonly List<GameItemElement> Stale = new List<GameItemElement>();
    private static readonly List<GameItemElement> OrderBuffer = new List<GameItemElement>();
    private static bool otherOutlinesHidden;

    internal static void Refresh(string query)
    {
        if (!ModEntry.Enabled)
        {
            return;
        }

        string[] terms = SearchMatcher.SplitTerms(query);
        if (terms.Length == 0 || !PlayerStore.HasInstance)
        {
            Clear();
            return;
        }

        try
        {
            List<GameItem> allItems = PlayerStore.Instance.FindAllItem();
            HashSet<GameItem> results = new HashSet<GameItem>();
            for (int i = 0; i < allItems.Count; i++)
            {
                GameItem item = allItems[i];
                if (SearchMatcher.Matches(item, terms))
                {
                    SearchMatcher.AddWithAncestors(item, results);
                }
            }

            Color color = ModSettings.BorderColor;
            float width = ModSettings.BorderWidth;

            Matched.Clear();
            foreach (GameItem item in results)
            {
                if (item is GameItemElement element)
                {
                    Show(element, color, width);
                }
            }

            RemoveStaleFrames();
            TabHighlighter.Update(results);
            WarningController.SearchStateChanged();
        }
        catch (Exception ex)
        {
            ModEntry.Error(ex, "Search refresh failed");
            Clear();
        }
    }

    private static void Show(GameItemElement element, Color color, float width)
    {
        if (element == null || element.IsDestroyed() || element.middle == null ||
            element.background == null || element.background.image == null ||
            !element.middle.gameObject.activeInHierarchy || !element.background.image.enabled)
        {
            return;
        }

        PixelWindow window = element.middle.FindParentWindow();
        if (window != null && !window.IsVisible())
        {
            return;
        }

        if (!Frames.TryGetValue(element, out SearchFrame outline))
        {
            // The item art is on background; middle is only the layout node.
            outline = new SearchFrame(element.background);
            Frames.Add(element, outline);
        }

        outline.SetStyle(color, width);
        if (otherOutlinesHidden)
        {
            outline.Hide();
        }
        else
        {
            outline.Draw();
        }

        Matched.Add(element);
    }

    private static void RemoveStaleFrames()
    {
        Stale.Clear();
        foreach (KeyValuePair<GameItemElement, SearchFrame> pair in Frames)
        {
            if (pair.Key == null || !Matched.Contains(pair.Key) || pair.Value == null)
            {
                Stale.Add(pair.Key);
            }
        }

        for (int i = 0; i < Stale.Count; i++)
        {
            GameItemElement element = Stale[i];
            if (Frames.TryGetValue(element, out SearchFrame outline))
            {
                outline.Dispose();
                Frames.Remove(element);
            }
        }

        Stale.Clear();
    }

    internal static void BackgroundChanged(GameItemElement element, bool visible)
    {
        if (!Frames.TryGetValue(element, out SearchFrame outline))
        {
            return;
        }

        if (!visible || !Matched.Contains(element) || otherOutlinesHidden)
        {
            outline.Hide();
            return;
        }

        try
        {
            outline.SetStyle(ModSettings.BorderColor, ModSettings.BorderWidth);
            outline.Draw();
            WarningController.BringBadgesToFront();
        }
        catch (Exception ex)
        {
            outline.Hide();
            ModEntry.Error(ex, "Could not redraw item outline");
        }
    }

    internal static void GeometryChanged(GameItemElement element)
    {
        if (!Frames.TryGetValue(element, out SearchFrame outline))
        {
            return;
        }

        try
        {
            if (!Matched.Contains(element) || otherOutlinesHidden ||
                element.background == null || element.background.image == null ||
                !element.background.image.enabled)
            {
                outline.Hide();
                return;
            }

            outline.SetStyle(ModSettings.BorderColor, ModSettings.BorderWidth);
            outline.Draw();
            WarningController.BringBadgesToFront();
        }
        catch (Exception ex)
        {
            outline.Hide();
            ModEntry.Error(ex, "Could not update item outline");
        }
    }

    internal static bool IsMatched(GameItemElement element)
    {
        return element != null && Matched.Contains(element);
    }

    internal static void BringMatchedFrameToFront(GameItemElement element)
    {
        if (element != null && Frames.TryGetValue(element, out SearchFrame frame))
        {
            frame.BringToFront();
        }
    }

    internal static void SetSearchFrameGap(GameItemElement element, float gap)
    {
        if (element != null && Frames.TryGetValue(element, out SearchFrame frame))
        {
            frame.SetGap(gap);
            frame.BringToFront();
        }
    }

    internal static void SetOutlinesHidden(bool hidden)
    {
        if (otherOutlinesHidden == hidden)
        {
            return;
        }

        otherOutlinesHidden = hidden;
        if (hidden)
        {
            foreach (SearchFrame frame in Frames.Values)
            {
                frame.Hide();
            }

            return;
        }

        OrderBuffer.Clear();
        foreach (KeyValuePair<GameItemElement, SearchFrame> pair in Frames)
        {
            if (pair.Key != null && Matched.Contains(pair.Key))
            {
                OrderBuffer.Add(pair.Key);
            }
        }

        for (int i = 0; i < OrderBuffer.Count; i++)
        {
            Show(OrderBuffer[i], ModSettings.BorderColor, ModSettings.BorderWidth);
        }

        OrderBuffer.Clear();
    }

    /// <summary>
    /// Raises every search frame above the warning/customer layers in a stable
    /// spatial order. Called after warning refreshes so touching frames cannot
    /// alternate their draw order and flicker.
    /// </summary>
    internal static void BringAllMatchedFramesToFront()
    {
        OrderBuffer.Clear();
        foreach (GameItemElement element in Matched)
        {
            if (element != null && Frames.ContainsKey(element))
            {
                OrderBuffer.Add(element);
            }
        }

        OrderBuffer.Sort(OutlineOrder.Compare);
        for (int i = 0; i < OrderBuffer.Count; i++)
        {
            if (Frames.TryGetValue(OrderBuffer[i], out SearchFrame frame))
            {
                frame.BringToFront();
            }
        }

        OrderBuffer.Clear();
    }

    internal static void ItemDestroyed(GameItemElement element)
    {
        if (element == null)
        {
            return;
        }

        if (Frames.TryGetValue(element, out SearchFrame outline))
        {
            outline.Dispose();
            Frames.Remove(element);
        }

        Matched.Remove(element);
    }

    internal static void Clear()
    {
        foreach (SearchFrame outline in Frames.Values)
        {
            outline.Dispose();
        }

        Frames.Clear();
        Matched.Clear();
        Stale.Clear();
        TabHighlighter.Clear();
        WarningController.SearchStateChanged();
    }
}
