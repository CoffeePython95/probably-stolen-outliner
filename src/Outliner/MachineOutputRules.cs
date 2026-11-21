using System;
using System.Collections.Generic;

namespace Outliner;

/// <summary>
/// Shared rules for machine panels that expose finished or saleable output.
/// A few machines use their "container" panel as the result slot; that panel
/// is only treated as output when the machine has no dedicated output panel.
/// </summary>
internal static class MachineOutputRules
{
    internal static bool IsOutputRole(string role)
    {
        if (string.IsNullOrEmpty(role))
        {
            return false;
        }

        switch (role.ToLowerInvariant())
        {
            case "output":
            case "eject":
            case "dispenser":
            case "distillate":
            case "wine":
            case "butcher":
                return true;

            // The DNA manipulator calls its blank/target disk slot
            // "output_disk", but that slot is an input. Its finished disks
            // are ejected into the separate "eject" grid.
            case "output_disk":
                return false;
            default:
                return false;
        }
    }

    internal static bool HasDedicatedOutput(GameItem machine)
    {
        if (machine == null)
        {
            return false;
        }

        try
        {
            if (!(machine.contentWindow?.childElement is MachineryPanelRow row))
            {
                return false;
            }

            IReadOnlyList<MachineryPanel> panels = row.Panels;
            for (int i = 0; i < panels.Count; i++)
            {
                MachineryPanel panel = panels[i];
                if (panel != null && IsOutputRole(panel.role))
                {
                    return true;
                }
            }
        }
        catch
        {
            // A machine window can be mid-rebuild; retry on the next scan.
        }

        return false;
    }
}
