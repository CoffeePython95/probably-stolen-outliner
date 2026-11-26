using System;
using System.Collections.Generic;

namespace Outliner;

internal static class HighlightController
{
    private static readonly HashSet<GameItemElement> Matched = new HashSet<GameItemElement>();
    private static readonly HashSet<GameItem> Results = new HashSet<GameItem>();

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
            Results.Clear();
            for (int i = 0; i < allItems.Count; i++)
            {
                GameItem item = allItems[i];
                if (SearchMatcher.Matches(item, terms))
                {
                    SearchMatcher.AddWithAncestors(item, Results);
                }
            }

            Matched.Clear();
            foreach (GameItem item in Results)
            {
                if (item is GameItemElement element)
                {
                    Matched.Add(element);
                }
            }

            OutlineController.RefreshAll();
        }
        catch (Exception ex)
        {
            ModEntry.Error(ex, "Search refresh failed");
            Clear();
        }
    }

    internal static void BackgroundChanged(GameItemElement element, bool visible)
    {
        OutlineController.BackgroundChanged(element, visible);
    }

    internal static void GeometryChanged(GameItemElement element)
    {
        OutlineController.GeometryChanged(element);
    }

    internal static bool IsMatched(GameItemElement element)
    {
        return element != null && Matched.Contains(element);
    }

    internal static void CopyMatchedTo(
        List<GameItemElement> list,
        ICollection<GameItemElement> exclude = null)
    {
        if (list == null)
        {
            return;
        }

        foreach (GameItemElement element in Matched)
        {
            if (element != null &&
                (exclude == null || !exclude.Contains(element)))
            {
                list.Add(element);
            }
        }
    }

    internal static void ItemDestroyed(GameItemElement element)
    {
        if (element == null)
        {
            return;
        }

        Matched.Remove(element);
        OutlineController.ItemDestroyed(element);
    }

    internal static void Clear()
    {
        Matched.Clear();
        Results.Clear();
        OutlineController.RefreshAll();
    }
}
