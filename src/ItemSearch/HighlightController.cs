using System;
using System.Collections.Generic;
using UnityEngine;

namespace ItemSearch;

internal static class HighlightController
{
    private static readonly Dictionary<GameItemElement, BorderFrame> Frames =
        new Dictionary<GameItemElement, BorderFrame>();

    private static readonly HashSet<GameItemElement> Matched = new HashSet<GameItemElement>();
    private static readonly List<GameItemElement> Stale = new List<GameItemElement>();

    internal static void Refresh(string query)
    {
        if (!ModEntry.Enabled)
        {
            return;
        }

        string[] terms = ItemSearchMatcher.SplitTerms(query);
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
                if (ItemSearchMatcher.Matches(item, terms))
                {
                    ItemSearchMatcher.AddWithAncestors(item, results);
                }
            }

            Color color = ModSettings.BorderColor;
            float width = ModSettings.BorderWidth;
            int gridSize = UISettings.current.gridSize;

            Matched.Clear();
            foreach (GameItem item in results)
            {
                if (item is GameItemElement element)
                {
                    Show(element, gridSize, color, width);
                }
            }

            RemoveStaleFrames();
            TabHighlighter.Update(results);
        }
        catch (Exception ex)
        {
            ModEntry.Error(ex, "Search refresh failed");
            Clear();
        }
    }

    private static void Show(GameItemElement element, int gridSize, Color color, float width)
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

        if (!Frames.TryGetValue(element, out BorderFrame frame))
        {
            frame = new BorderFrame(element.middle);
            Frames.Add(element, frame);
        }

        frame.SetStyle(color, width);
        frame.Draw(gridSize, element.modifiedShape);
        Matched.Add(element);
    }

    private static void RemoveStaleFrames()
    {
        Stale.Clear();
        foreach (KeyValuePair<GameItemElement, BorderFrame> pair in Frames)
        {
            if (pair.Key == null || !Matched.Contains(pair.Key) || pair.Value == null)
            {
                Stale.Add(pair.Key);
            }
        }

        for (int i = 0; i < Stale.Count; i++)
        {
            GameItemElement element = Stale[i];
            if (Frames.TryGetValue(element, out BorderFrame frame))
            {
                frame.Dispose();
                Frames.Remove(element);
            }
        }

        Stale.Clear();
    }

    internal static void BackgroundChanged(GameItemElement element, bool visible)
    {
        if (!Frames.TryGetValue(element, out BorderFrame frame))
        {
            return;
        }

        if (!visible || !Matched.Contains(element))
        {
            frame.Hide();
            return;
        }

        try
        {
            frame.SetStyle(ModSettings.BorderColor, ModSettings.BorderWidth);
            frame.Draw(UISettings.current.gridSize, element.modifiedShape);
        }
        catch (Exception ex)
        {
            frame.Hide();
            ModEntry.Error(ex, "Could not redraw item outline");
        }
    }

    internal static void GeometryChanged(GameItemElement element)
    {
        if (!Frames.TryGetValue(element, out BorderFrame frame))
        {
            return;
        }

        try
        {
            if (!Matched.Contains(element) || element.background == null ||
                element.background.image == null || !element.background.image.enabled)
            {
                frame.Hide();
                return;
            }

            frame.SetStyle(ModSettings.BorderColor, ModSettings.BorderWidth);
            frame.Draw(UISettings.current.gridSize, element.modifiedShape);
        }
        catch (Exception ex)
        {
            frame.Hide();
            ModEntry.Error(ex, "Could not update item outline");
        }
    }

    internal static void ItemDestroyed(GameItemElement element)
    {
        if (element == null)
        {
            return;
        }

        if (Frames.TryGetValue(element, out BorderFrame frame))
        {
            frame.Dispose();
            Frames.Remove(element);
        }

        Matched.Remove(element);
    }

    internal static void Clear()
    {
        foreach (BorderFrame frame in Frames.Values)
        {
            frame.Dispose();
        }

        Frames.Clear();
        Matched.Clear();
        Stale.Clear();
        TabHighlighter.Clear();
    }
}
