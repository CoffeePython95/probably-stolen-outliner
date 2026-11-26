using System;
using System.Collections.Generic;
using System.Text;

namespace Outliner;

internal static class SearchMatcher
{
    private static readonly string[] NoTerms = new string[0];
    private static readonly HashSet<string> WordBuffer =
        new HashSet<string>(StringComparer.Ordinal);
    private static string cachedTermsQuery;
    private static string[] cachedTerms = NoTerms;

    internal static string[] SplitTerms(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return NoTerms;
        }

        if (string.Equals(cachedTermsQuery, query, StringComparison.Ordinal))
        {
            return cachedTerms;
        }

        List<string> terms = new List<string>(4);
        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        StringBuilder word = new StringBuilder(16);

        for (int i = 0; i < query.Length && terms.Count < 8; i++)
        {
            char c = query[i];
            if (char.IsLetterOrDigit(c))
            {
                word.Append(char.ToLowerInvariant(c));
                continue;
            }

            AddTerm(word, terms, seen);
        }

        AddTerm(word, terms, seen);
        cachedTerms = terms.Count == 0 ? NoTerms : terms.ToArray();
        cachedTermsQuery = query;
        return cachedTerms;
    }

    internal static bool IsAvailable(GameItem item)
    {
        if (item == null || item.unitCount <= 0 || item.isDebugMenu)
        {
            return false;
        }

        if (item is GameItemElement element && element.IsDestroyed())
        {
            return false;
        }

        if (!GeneralHelper.IsItemOwned(item) ||
            EquippedTools.IsInsideToolbox(item) ||
            LockedContainers.IsInsideLockedContainer(item))
        {
            return false;
        }

        return !item.IsTag("ITEM_BEHIND_LOCK_TAG");
    }

    internal static bool Matches(GameItem item, string[] terms)
    {
        if (!IsAvailable(item) || terms == null || terms.Length == 0)
        {
            return false;
        }

        BuildSearchWords(item, WordBuffer);
        for (int i = 0; i < terms.Length; i++)
        {
            if (!HasWordStartingWith(WordBuffer, terms[i]))
            {
                return false;
            }
        }

        // A tool that is switched on or powered/charging already shows that
        // state in its sprite. Search still finds it, but does not cover the
        // state with an outline.
        return !ToolOutlineFilter.SuppressesOutline(item);
    }

    private static bool HasWordStartingWith(HashSet<string> words, string prefix)
    {
        foreach (string word in words)
        {
            if (word.StartsWith(prefix, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    internal static void AddWithAncestors(GameItem item, HashSet<GameItem> results)
    {
        if (item == null || results == null)
        {
            return;
        }

        results.Add(item);

        try
        {
            // passthrough: true walks through every GameItem ancestor, not just
            // the immediate parent container.
            List<GameItem> parents = GraphUtils.FindParentsType<GameItem>(item, null, _ => true);
            for (int i = 0; i < parents.Count; i++)
            {
                if (parents[i] != null)
                {
                    results.Add(parents[i]);
                }
            }
        }
        catch (Exception ex)
        {
            ModEntry.WarnOnce("Could not walk item ancestors: " + ex.Message);
        }
    }

    private static void BuildSearchWords(GameItem item, HashSet<string> words)
    {
        words.Clear();

        // Visible item name (including a player-assigned custom name).
        AddWords(words, item.GetDisplayName(true));
        AddWords(words, item.GetDisplayName(false));
        AddWords(words, item.name);

        // The same tags the game prints under the item name in the tooltip.
        // CommonTooltipHelper.CreateItemTypeTooltip iterates GetGameItemType(),
        // which is exactly the itemTypes list.
        if (item.itemTypes != null)
        {
            for (int i = 0; i < item.itemTypes.Count; i++)
            {
                string type = item.itemTypes[i];
                AddWords(words, type);
                if (!string.IsNullOrEmpty(type))
                {
                    try
                    {
                        AddWords(words, TypeHelper.GetTypeDisplayName(type));
                    }
                    catch
                    {
                        // Localization is optional for search; keep the raw tag.
                    }
                }
            }
        }
    }

    private static void AddTerm(StringBuilder word, List<string> terms, HashSet<string> seen)
    {
        if (word.Length == 0)
        {
            return;
        }

        string term = word.ToString();
        word.Length = 0;
        if (seen.Add(term))
        {
            terms.Add(term);
        }
    }

    private static void AddWords(HashSet<string> words, string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return;
        }

        int start = -1;
        for (int i = 0; i < value.Length; i++)
        {
            char c = value[i];
            if (char.IsLetterOrDigit(c))
            {
                if (start < 0)
                {
                    start = i;
                }
            }
            else if (start >= 0)
            {
                AddWord(words, value, start, i - start);
                start = -1;
            }
        }

        if (start >= 0)
        {
            AddWord(words, value, start, value.Length - start);
        }
    }

    private static void AddWord(HashSet<string> words, string value, int start, int length)
    {
        if (length <= 0)
        {
            return;
        }

        string word = value.Substring(start, length).ToLowerInvariant();
        if (word.Length > 0)
        {
            words.Add(word);
        }
    }
}
