using System;
using UnityEngine;

namespace Outliner;

[Flags]
internal enum WarningKind
{
    None = 0,
    Power = 1,
    Stolen = 2,
    Contraband = 4,
    Broken = 8,
    OutputReady = 16
}

/// <summary>
/// Warning category metadata shared by detection, outline rendering and the
/// settings UI. The mod no longer draws warning icons.
/// </summary>
internal static class WarningStyle
{
    internal static Color KindColor(WarningKind kind)
    {
        switch (kind)
        {
            case WarningKind.Power:
                return new Color32(82, 137, 199, 255);
            case WarningKind.Stolen:
                return new Color32(214, 184, 63, 255);
            case WarningKind.Contraband:
                return new Color32(201, 76, 76, 255);
            case WarningKind.Broken:
                return new Color32(217, 130, 54, 255);
            case WarningKind.OutputReady:
                return new Color32(255, 210, 74, 255);
            default:
                return Color.white;
        }
    }

    internal static string Label(WarningKind kind)
    {
        switch (kind)
        {
            case WarningKind.Power:
                return "No energy";
            case WarningKind.Stolen:
                return "Stolen";
            case WarningKind.Contraband:
                return "Contraband";
            case WarningKind.Broken:
                return "Broken / empty";
            case WarningKind.OutputReady:
                return "Output ready";
            default:
                return "";
        }
    }

    internal static bool Has(WarningKind flags, WarningKind kind)
    {
        return (flags & kind) != 0;
    }

    internal static bool Any(WarningKind flags)
    {
        return flags != WarningKind.None;
    }
}
