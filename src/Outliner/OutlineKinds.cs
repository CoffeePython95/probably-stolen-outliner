using System;
using System.Collections.Generic;
using UnityEngine;

namespace Outliner;

/// <summary>
/// One outline slot in the single-outline priority list. Warnings are mapped to
/// their existing WarningKind flags for detection and colours.
/// </summary>
internal enum OutlineKind
{
    None = 0,
    Search = 1,
    Customer = 2,
    Power = 3,
    Stolen = 4,
    Contraband = 5,
    Broken = 6,
    OutputReady = 7,
    MachineBlocked = 8
}

internal static class OutlineKinds
{
    internal static readonly OutlineKind[] DefaultPriority =
    {
        OutlineKind.Search,
        OutlineKind.Customer,
        OutlineKind.Contraband,
        OutlineKind.Stolen,
        OutlineKind.Power,
        OutlineKind.MachineBlocked,
        OutlineKind.Broken,
        OutlineKind.OutputReady
    };

    internal static bool IsWarning(OutlineKind kind)
    {
        return kind == OutlineKind.Power ||
               kind == OutlineKind.Stolen ||
               kind == OutlineKind.Contraband ||
               kind == OutlineKind.Broken ||
               kind == OutlineKind.OutputReady ||
               kind == OutlineKind.MachineBlocked;
    }

    internal static WarningKind ToWarning(OutlineKind kind)
    {
        switch (kind)
        {
            case OutlineKind.Power:
                return WarningKind.Power;
            case OutlineKind.Stolen:
                return WarningKind.Stolen;
            case OutlineKind.Contraband:
                return WarningKind.Contraband;
            case OutlineKind.Broken:
                return WarningKind.Broken;
            case OutlineKind.OutputReady:
                return WarningKind.OutputReady;
            case OutlineKind.MachineBlocked:
                return WarningKind.MachineBlocked;
            default:
                return WarningKind.None;
        }
    }

    internal static OutlineKind FromWarning(WarningKind kind)
    {
        switch (kind)
        {
            case WarningKind.Power:
                return OutlineKind.Power;
            case WarningKind.Stolen:
                return OutlineKind.Stolen;
            case WarningKind.Contraband:
                return OutlineKind.Contraband;
            case WarningKind.Broken:
                return OutlineKind.Broken;
            case WarningKind.OutputReady:
                return OutlineKind.OutputReady;
            case WarningKind.MachineBlocked:
                return OutlineKind.MachineBlocked;
            default:
                return OutlineKind.None;
        }
    }

    internal static string Key(OutlineKind kind)
    {
        switch (kind)
        {
            case OutlineKind.Search:
                return "search";
            case OutlineKind.Customer:
                return "customer";
            case OutlineKind.Power:
                return "power";
            case OutlineKind.Stolen:
                return "stolen";
            case OutlineKind.Contraband:
                return "contraband";
            case OutlineKind.Broken:
                return "broken";
            case OutlineKind.OutputReady:
                return "output_ready";
            case OutlineKind.MachineBlocked:
                return "machine_blocked";
            default:
                return "";
        }
    }

    internal static string Label(OutlineKind kind)
    {
        switch (kind)
        {
            case OutlineKind.Search:
                return "Search";
            case OutlineKind.Customer:
                return "Customer want";
            default:
                return WarningStyle.Label(ToWarning(kind));
        }
    }

    internal static OutlineKind Parse(string raw)
    {
        switch ((raw ?? "").Trim().ToLowerInvariant())
        {
            case "search":
                return OutlineKind.Search;
            case "customer":
            case "customer_want":
                return OutlineKind.Customer;
            case "power":
                return OutlineKind.Power;
            case "stolen":
                return OutlineKind.Stolen;
            case "contraband":
                return OutlineKind.Contraband;
            case "broken":
                return OutlineKind.Broken;
            case "output_ready":
            case "outputready":
                return OutlineKind.OutputReady;
            case "machine_blocked":
            case "machineblocked":
                return OutlineKind.MachineBlocked;
            default:
                return OutlineKind.None;
        }
    }

    internal static OutlineKind Choose(GameItemElement element, WarningKind flags)
    {
        if (element == null)
        {
            return OutlineKind.None;
        }

        bool search = HighlightController.IsMatched(element);
        bool customer = CustomerOutlineController.IsWanted(element);
        OutlineKind[] order = ModSettings.OutlinePriority;
        for (int i = 0; i < order.Length; i++)
        {
            OutlineKind kind = order[i];
            switch (kind)
            {
                case OutlineKind.Search:
                    if (search)
                    {
                        return kind;
                    }

                    break;
                case OutlineKind.Customer:
                    if (customer && ModSettings.CustomerOutlineEnabled)
                    {
                        return kind;
                    }

                    break;
                default:
                    WarningKind warning = ToWarning(kind);
                    if (warning != WarningKind.None &&
                        WarningStyle.Has(flags, warning) &&
                        ModSettings.WarningOutlineEnabled(warning))
                    {
                        // Warning outlines are the one outline class hidden
                        // during serving. Fall through so a lower-priority
                        // search or customer outline can take over instead.
                        if (ServingVisibility.HideOtherOutlines)
                        {
                            continue;
                        }

                        return kind;
                    }

                    break;
            }
        }

        return OutlineKind.None;
    }

    internal static Color ColorFor(OutlineKind kind, GameItemElement element)
    {
        switch (kind)
        {
            case OutlineKind.Search:
                return ModSettings.BorderColor;
            case OutlineKind.Customer:
                return CustomerOutlineController.WantedColor(element);
            default:
                return ModSettings.WarningColor(ToWarning(kind));
        }
    }

    internal static int WidthFor(OutlineKind kind)
    {
        switch (kind)
        {
            case OutlineKind.Search:
                return Mathf.Clamp(Mathf.RoundToInt(ModSettings.BorderWidth), 1, 3);
            case OutlineKind.Customer:
                return ModSettings.CustomerWidth;
            default:
                return ModSettings.WarningWidth(ToWarning(kind));
        }
    }

    internal static void ParsePriority(
        string raw,
        List<OutlineKind> order)
    {
        order.Clear();
        if (!string.IsNullOrEmpty(raw))
        {
            string[] parts = raw.Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                OutlineKind kind = Parse(parts[i]);
                if (kind != OutlineKind.None && !order.Contains(kind))
                {
                    order.Add(kind);
                }
            }
        }

        // Old saved values only contain warnings. New installs start with
        // Search and Customer at the front; an already reordered list keeps
        // whatever order the user chose.
        if (!order.Contains(OutlineKind.Search))
        {
            order.Insert(0, OutlineKind.Search);
        }

        if (!order.Contains(OutlineKind.Customer))
        {
            order.Insert(Mathf.Min(1, order.Count), OutlineKind.Customer);
        }

        if (!order.Contains(OutlineKind.MachineBlocked))
        {
            int powerIndex = order.IndexOf(OutlineKind.Power);
            order.Insert(
                powerIndex >= 0 ? powerIndex + 1 : order.Count,
                OutlineKind.MachineBlocked);
        }

        for (int i = 0; i < DefaultPriority.Length; i++)
        {
            if (!order.Contains(DefaultPriority[i]))
            {
                order.Add(DefaultPriority[i]);
            }
        }
    }
}
