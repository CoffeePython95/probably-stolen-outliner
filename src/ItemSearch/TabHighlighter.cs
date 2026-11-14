using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ItemSearch;

/// <summary>
/// Highlights the individual tab buttons of a multi-tab storage container
/// when a search match is inside that tab.
/// </summary>
internal static class TabHighlighter
{
    private static readonly Dictionary<MachineryTabs, HashSet<int>> Active =
        new Dictionary<MachineryTabs, HashSet<int>>();

    private static Color lastColor = new Color(-1f, -1f, -1f, -1f);

    internal static void Update(HashSet<GameItem> results)
    {
        if (results == null || results.Count == 0)
        {
            Clear();
            return;
        }

        Dictionary<MachineryTabs, HashSet<int>> next = new Dictionary<MachineryTabs, HashSet<int>>();

        foreach (GameItem item in results)
        {
            if (!(item is GameItemElement element) || element.IsDestroyed() || element.middle == null)
            {
                continue;
            }

            MachineryTabs tabs;
            try
            {
                tabs = element.middle.FindParentElement<MachineryTabs>();
            }
            catch (Exception ex)
            {
                ModEntry.WarnOnce("Could not find storage tabs for an item: " + ex.Message);
                continue;
            }

            if (tabs == null || tabs.handler == null || tabs.count <= 0)
            {
                continue;
            }

            HashSet<GameInventory> inventories;
            try
            {
                inventories = new HashSet<GameInventory>(
                    GraphUtils.FindParentsType<GameInventory>(item, null, _ => true));
            }
            catch (Exception ex)
            {
                ModEntry.WarnOnce("Could not inspect storage tabs for an item: " + ex.Message);
                continue;
            }

            for (int i = 0; i < tabs.count; i++)
            {
                GameInventory tabInventory = tabs.GetTabInventory(i);
                if (tabInventory == null || !inventories.Contains(tabInventory))
                {
                    continue;
                }

                if (!next.TryGetValue(tabs, out HashSet<int> indices))
                {
                    indices = new HashSet<int>();
                    next.Add(tabs, indices);
                }

                indices.Add(i);
                break;
            }
        }

        Color currentColor = ModSettings.BorderColor;
        bool changed = !SameMapping(Active, next) || currentColor != lastColor;
        if (!changed)
        {
            return;
        }

        // Refresh every tab that was previously highlighted or is highlighted
        // now. RefreshTabs restores the game's default colors first, then the
        // Harmony postfix applies the current highlight state.
        HashSet<MachineryTabs> refresh = new HashSet<MachineryTabs>();
        foreach (MachineryTabs tabs in Active.Keys)
        {
            refresh.Add(tabs);
        }

        foreach (MachineryTabs tabs in next.Keys)
        {
            refresh.Add(tabs);
        }

        Active.Clear();
        foreach (KeyValuePair<MachineryTabs, HashSet<int>> pair in next)
        {
            Active.Add(pair.Key, pair.Value);
        }

        lastColor = currentColor;
        foreach (MachineryTabs tabs in refresh)
        {
            Refresh(tabs);
        }
    }

    internal static void Apply(MachineryTabs tabs)
    {
        if (tabs == null || tabs.handler == null)
        {
            return;
        }

        Active.TryGetValue(tabs, out HashSet<int> highlighted);
        Transform strip = GetStrip(tabs);
        if (strip == null)
        {
            return;
        }

        int count = Mathf.Min(tabs.count, strip.childCount / 2);
        for (int i = 0; i < count; i++)
        {
            TreeNodeRender plate = GetNode(strip, i * 2);
            TreeNodeRender text = GetNode(strip, (i * 2) + 1);
            bool on = highlighted != null && highlighted.Contains(i);
            ApplyTab(plate, text, on);
        }
    }

    internal static void Clear()
    {
        if (Active.Count == 0)
        {
            return;
        }

        List<MachineryTabs> old = new List<MachineryTabs>(Active.Keys);
        Active.Clear();
        foreach (MachineryTabs tabs in old)
        {
            Apply(tabs);
            Refresh(tabs);
        }
    }

    private static void Refresh(MachineryTabs tabs)
    {
        if (tabs == null || tabs.handler == null || tabs.selected < 0 || tabs.selected >= tabs.count)
        {
            return;
        }

        // Select() with the current index refreshes the tab visuals without
        // changing the selection or firing onChanged.
        tabs.Select(tabs.selected);
    }

    private static Transform GetStrip(MachineryTabs tabs)
    {
        if (tabs.handler == null)
        {
            return null;
        }

        Transform handler = tabs.handler.transform;
        return handler.childCount > 0 ? handler.GetChild(0) : null;
    }

    private static TreeNodeRender GetNode(Transform strip, int index)
    {
        if (index < 0 || index >= strip.childCount)
        {
            return null;
        }

        return strip.GetChild(index).GetComponent<TreeNodeRender>();
    }

    private static void ApplyTab(TreeNodeRender plate, TreeNodeRender text, bool highlighted)
    {
        if (plate == null || plate.image == null)
        {
            return;
        }

        Outline outline = plate.gameObject.GetComponent<Outline>();
        if (!highlighted)
        {
            if (outline != null)
            {
                outline.enabled = false;
            }

            return;
        }

        Color color = ModSettings.BorderColor;
        color.a = 1f;

        if (outline == null)
        {
            outline = plate.gameObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(1f, -1f);
            outline.useGraphicAlpha = true;
        }

        outline.effectColor = color;
        outline.enabled = true;

        Color baseColor = plate.image.color;
        Color tint = color;
        tint.a = Mathf.Max(baseColor.a, 0.75f);
        plate.image.color = Color.Lerp(baseColor, tint, 0.8f);

        if (text != null && text.text != null)
        {
            text.text.color = ContrastColor(color);
        }
    }

    private static Color ContrastColor(Color background)
    {
        float luminance = (0.299f * background.r) + (0.587f * background.g) + (0.114f * background.b);
        return luminance > 0.55f
            ? new Color(0.06f, 0.06f, 0.06f, 1f)
            : new Color(1f, 1f, 1f, 1f);
    }

    private static bool SameMapping(
        Dictionary<MachineryTabs, HashSet<int>> first,
        Dictionary<MachineryTabs, HashSet<int>> second)
    {
        if (first.Count != second.Count)
        {
            return false;
        }

        foreach (KeyValuePair<MachineryTabs, HashSet<int>> pair in first)
        {
            if (!second.TryGetValue(pair.Key, out HashSet<int> other) || !pair.Value.SetEquals(other))
            {
                return false;
            }
        }

        return true;
    }
}
