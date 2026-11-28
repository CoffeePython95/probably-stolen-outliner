using System;
using System.Collections.Generic;

namespace Outliner;

/// <summary>
/// Detects production machines that are switched on but cannot do useful work
/// overnight because a required input panel is empty. Power is handled by the
/// existing No energy warning; this rule covers missing seeds, disks, chips,
/// liquids and other machine inputs.
/// </summary>
internal static class MachineReadinessRules
{
    private static readonly string[] RequiredInputRoles =
    {
        "input",
        "seed",
        "chip",
        "container",
        "water",
        "core",
        "ingredients",
        "inventory",
        "wine",
        "batteries"
    };

    internal static bool IsNotReady(GameItem machine)
    {
        if (!IsActiveMachine(machine))
        {
            return false;
        }

        try
        {
            string state = MachineProgressHelper.GetMachineState(machine);
            if (string.Equals(
                    state,
                    MachineProgressHelper.STATE_WORKING,
                    StringComparison.Ordinal))
            {
                // The machine is already processing; its inputs are locked in.
                return false;
            }
        }
        catch
        {
            // Continue with the panel scan for machines without a progress
            // state.
        }

        if (machine.IsTag("DNA_MANIPULATOR_TAG"))
        {
            return IsDnaManipulatorNotReady(machine);
        }

        if (string.Equals(
                machine.identifier,
                "evaporator",
                StringComparison.Ordinal))
        {
            return IsEvaporatorNotReady(machine);
        }

        if (string.Equals(
                machine.identifier,
                "vending_fountain",
                StringComparison.Ordinal))
        {
            return IsVendingFountainNotReady(machine);
        }

        return HasEmptyRequiredInput(machine);
    }

    private static bool IsDnaManipulatorNotReady(GameItem machine)
    {
        try
        {
            MachineDnaManipulator.OperationPlan plan =
                MachineDnaManipulator.PlanOperation(machine);
            return plan == null || plan.blockedReason.Length > 0;
        }
        catch
        {
            return false;
        }
    }

    private static bool IsEvaporatorNotReady(GameItem machine)
    {
        try
        {
            GameInventory container =
                MachineHelper.GetSlot(machine, 2) as GameInventory;
            GameItem liquidContainer = FirstChild(container);
            if (!MachineEvaporator.CanEvaporateContainer(liquidContainer))
            {
                return true;
            }

            // Quality modules recover part of the evaporated liquid into the
            // distillate slot. Without a collection bottle that product is
            // lost, so the machine is not ready for an overnight run.
            if (MachineryHelper.GetCurrentQualityBonus(machine) > 0)
            {
                GameInventory distillate =
                    MachineHelper.GetSlot(machine, 3) as GameInventory;
                if (FirstChild(distillate) == null)
                {
                    return true;
                }
            }

            return false;
        }
        catch
        {
            return false;
        }
    }

    private static bool IsVendingFountainNotReady(GameItem machine)
    {
        // The core is required, and the fountain also needs at least one of
        // its three water-source slots to contain usable water.
        if (HasEmptyRequiredInput(machine))
        {
            return true;
        }

        try
        {
            for (int index = 1; index <= 3; index++)
            {
                GameSlotInventory slot =
                    MachineHelper.GetSlot(machine, index) as GameSlotInventory;
                if (!VendingFountainHelper.IsSourceEmpty(slot))
                {
                    return false;
                }
            }

            return true;
        }
        catch
        {
            return false;
        }
    }

    private static GameItem FirstChild(GameInventory inventory)
    {
        List<GameItem> children = inventory?.childItems;
        return children != null && children.Count > 0 ? children[0] : null;
    }

    private static bool HasEmptyRequiredInput(GameItem machine)
    {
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
                if (panel == null || !IsRequiredInputRole(panel.role))
                {
                    continue;
                }

                if (!PanelHasItems(panel))
                {
                    return true;
                }
            }

            return false;
        }
        catch
        {
            // The machine window can be mid-rebuild; retry on the next scan.
            return false;
        }
    }

    private static bool PanelHasItems(MachineryPanel panel)
    {
        List<GraphNodeStorage> storages = new List<GraphNodeStorage>();
        panel.CollectStorage(storages);
        for (int i = 0; i < storages.Count; i++)
        {
            if (!(storages[i] is GameInventory inventory))
            {
                continue;
            }

            try
            {
                List<GameItem> children = inventory.childItems;
                if (children != null && children.Count > 0)
                {
                    return true;
                }
            }
            catch
            {
                // Ignore a slot that is being rebuilt.
            }
        }

        return false;
    }

    private static bool IsRequiredInputRole(string role)
    {
        if (string.IsNullOrEmpty(role))
        {
            return false;
        }

        string normalized = role.ToLowerInvariant();
        for (int i = 0; i < RequiredInputRoles.Length; i++)
        {
            if (string.Equals(
                    normalized,
                    RequiredInputRoles[i],
                    StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsActiveMachine(GameItem machine)
    {
        if (machine == null || machine.unitCount <= 0 || machine.isDebugMenu ||
            machine.IsTag("BROKEN_MACHINE_TAG"))
        {
            return false;
        }

        try
        {
            if (machine.IsTag("machinery"))
            {
                return machine.GetTagReadonly("is_machinery_powered").GetBool();
            }

            // Passive overnight machines such as the meat culture lab and
            // recharger have no power toggle, but still run an end-of-day
            // cycle and can be missing their input.
            return machine.IsGameItemType("MACHINE") &&
                   machine.onCycleEndSlotItemFunc != null;
        }
        catch
        {
            return false;
        }
    }
}
