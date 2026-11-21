using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Outliner;

/// <summary>
/// Highlights the individual tab buttons of a multi-tab storage container
/// when an outlined item is inside that tab. Customer-wanted tabs are also
/// marked when their page is closed, and stay visible while other tab borders
/// are hidden during serving.
/// </summary>
internal static class TabHighlighter
{
    private sealed class TabHighlight
    {
        internal readonly HashSet<int> Indices = new HashSet<int>();
        internal readonly HashSet<int> CustomerIndices = new HashSet<int>();
        internal Color Color;
        internal Color CustomerColor;
        internal int Priority = int.MaxValue;
    }

    private static readonly Dictionary<MachineryTabs, TabHighlight> Active =
        new Dictionary<MachineryTabs, TabHighlight>();

    private static bool hidden;

    internal static void Update(IEnumerable<GameItem> results)
    {
        if (results == null)
        {
            Clear();
            return;
        }

        Dictionary<MachineryTabs, TabHighlight> next =
            new Dictionary<MachineryTabs, TabHighlight>();

        foreach (GameItem item in results)
        {
            if (!(item is GameItemElement element) || element.IsDestroyed() || element.middle == null)
            {
                continue;
            }

            WarningController.TryGetFlags(element, out WarningKind flags);
            OutlineKind kind = OutlineKinds.Choose(element, flags);
            bool customer = CustomerOutlineController.IsWanted(element);
            if (kind == OutlineKind.None && !customer)
            {
                continue;
            }

            Color color = kind != OutlineKind.None
                ? OutlineKinds.ColorFor(kind, element)
                : CustomerOutlineController.WantedColor(element);
            color.a = 1f;
            int priority = kind != OutlineKind.None
                ? PriorityOf(kind)
                : PriorityOf(OutlineKind.Customer);
            Color customerColor = customer
                ? CustomerOutlineController.WantedColor(element)
                : color;
            customerColor.a = 1f;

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

                if (!next.TryGetValue(tabs, out TabHighlight state))
                {
                    state = new TabHighlight();
                    state.Color = color;
                    state.Priority = priority;
                    next.Add(tabs, state);
                }

                state.Indices.Add(i);
                if (customer)
                {
                    if (state.CustomerIndices.Count == 0)
                    {
                        state.CustomerColor = customerColor;
                    }

                    state.CustomerIndices.Add(i);
                }

                if (priority < state.Priority)
                {
                    state.Priority = priority;
                    state.Color = color;
                }

                break;
            }
        }

        if (SameMapping(Active, next))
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
        foreach (KeyValuePair<MachineryTabs, TabHighlight> pair in next)
        {
            Active.Add(pair.Key, pair.Value);
        }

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

        Active.TryGetValue(tabs, out TabHighlight state);
        Transform strip = GetStrip(tabs);
        if (strip == null)
        {
            return;
        }

        Color color = state != null ? state.Color : ModSettings.BorderColor;
        color.a = 1f;
        int count = Mathf.Min(tabs.count, strip.childCount / 2);
        for (int i = 0; i < count; i++)
        {
            TreeNodeRender plate = GetNode(strip, i * 2);
            TreeNodeRender text = GetNode(strip, (i * 2) + 1);
            bool customer = state != null && state.CustomerIndices.Contains(i);
            bool on = state != null && state.Indices.Contains(i) &&
                      (!hidden || customer);
            Color tabColor = hidden && customer
                ? state.CustomerColor
                : color;
            ApplyTab(plate, text, on, tabColor);
        }
    }

    internal static void SetHidden(bool value)
    {
        if (hidden == value)
        {
            return;
        }

        hidden = value;
        foreach (MachineryTabs tabs in Active.Keys)
        {
            Apply(tabs);
            Refresh(tabs);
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

    private static void ApplyTab(
        TreeNodeRender plate,
        TreeNodeRender text,
        bool highlighted,
        Color color)
    {
        if (plate == null || plate.image == null)
        {
            return;
        }

        Outline legacy = plate.gameObject.GetComponent<Outline>();
        if (legacy != null)
        {
            legacy.enabled = false;
        }

        TabBorderBehaviour border = plate.gameObject.GetComponent<TabBorderBehaviour>();
        if (border == null && highlighted)
        {
            border = plate.gameObject.AddComponent<TabBorderBehaviour>();
        }

        if (border != null)
        {
            border.SetHighlight(color, highlighted);
        }
    }

    private static int PriorityOf(OutlineKind kind)
    {
        OutlineKind[] order = ModSettings.OutlinePriority;
        for (int i = 0; i < order.Length; i++)
        {
            if (order[i] == kind)
            {
                return i;
            }
        }

        return int.MaxValue;
    }

    private static bool SameMapping(
        Dictionary<MachineryTabs, TabHighlight> first,
        Dictionary<MachineryTabs, TabHighlight> second)
    {
        if (first.Count != second.Count)
        {
            return false;
        }

        foreach (KeyValuePair<MachineryTabs, TabHighlight> pair in first)
        {
            if (!second.TryGetValue(pair.Key, out TabHighlight other) ||
                !pair.Value.Indices.SetEquals(other.Indices) ||
                !pair.Value.CustomerIndices.SetEquals(other.CustomerIndices) ||
                pair.Value.Color != other.Color ||
                pair.Value.CustomerColor != other.CustomerColor)
            {
                return false;
            }
        }

        return true;
    }
}
