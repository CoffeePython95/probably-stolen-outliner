using System;

namespace Outliner;

/// <summary>
/// Shared rules for machine panels that expose finished or saleable output.
/// A few machines use their "container" panel as the result slot; feed and
/// butcher host slots are inputs, not finished output.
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
            case "distillate":
            case "wine":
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

    internal static bool IsResultContainerMachine(GameItem machine)
    {
        if (machine == null || string.IsNullOrEmpty(machine.identifier))
        {
            return false;
        }

        return string.Equals(
                   machine.identifier,
                   "water_purifier",
                   StringComparison.Ordinal) ||
               string.Equals(
                   machine.identifier,
                   "moisture_farm",
                   StringComparison.Ordinal);
    }

}
