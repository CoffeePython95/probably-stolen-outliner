using System;
using System.Collections.Generic;

namespace Outliner;

/// <summary>
/// Detects powered-on machines that cannot make progress because they are
/// missing a required input or their result area is full. Power failures are
/// handled separately by the existing no-energy scan.
/// </summary>
internal static class MachineBlocker
{
    internal static bool IsBlocked(GameItem machine)
    {
        if (!IsPoweredOnMachine(machine))
        {
            return false;
        }

        try
        {
            switch (machine.identifier)
            {
                case "water_purifier":
                    return IsPurifierBlocked(machine);
                case "moisture_farm":
                    return IsMoistureFarmBlocked(machine);
                case "furnace":
                    return IsFurnaceBlocked(machine);
                case "hydroponic":
                    return IsHydroponicBlocked(machine);
                default:
                    return false;
            }
        }
        catch
        {
            // A machine window can be mid-rebuild; retry on the next scan.
            return false;
        }
    }

    private static bool IsPurifierBlocked(GameItem machine)
    {
        GameInventory container = GetPanelInventory(machine, "container");
        GameItem bottle = FirstChild(container);
        if (bottle == null ||
            !bottle.IsTag("LIQUID_CONTAINER_TAG") ||
            WaterHelper.IsEmpty(bottle))
        {
            return true;
        }

        int water = 0;
        try
        {
            water = bottle.GetTagReadonly(
                Liquid.GetCurrentPartFromId("water")).GetInt();
        }
        catch
        {
            return true;
        }

        if (water <= 0)
        {
            return true;
        }

        int cap = MachinePurifier.GetMaxPurityCap(
            MachineryHelper.GetCurrentQualityBonus(machine));
        return WaterHelper.GetWaterPurity(bottle) >= cap;
    }

    private static bool IsMoistureFarmBlocked(GameItem machine)
    {
        GameInventory container = GetPanelInventory(machine, "container");
        GameItem bottle = FirstChild(container);
        if (bottle == null || !bottle.IsTag("LIQUID_CONTAINER_TAG"))
        {
            return true;
        }

        if (WaterHelper.IsEmpty(bottle))
        {
            return false;
        }

        return WaterHelper.GetFreeCapacity(bottle) <= 0;
    }

    private static bool IsFurnaceBlocked(GameItem machine)
    {
        GameInventory input = GetPanelInventory(machine, "input");
        GameInventory output = GetPanelInventory(machine, "output");
        if (input == null || output == null)
        {
            return false;
        }

        if (IsFull(output))
        {
            return true;
        }

        int ore = CountIdentifiers(input, "scrap_metal", "common_ore");
        bool blast = HasModule(machine, "furnace_module_blast");
        bool normalReady = ore >= (blast ? 3 : 2);
        bool junkReady =
            HasModule(machine, "furnace_module_junk") &&
            CountIdentifiers(input, "junk") >= 6;
        return !normalReady && !junkReady;
    }

    private static bool IsHydroponicBlocked(GameItem machine)
    {
        GameInventory seedInventory = GetPanelInventory(machine, "seed");
        GameInventory waterInventory = GetPanelInventory(machine, "water");
        GameInventory output = GetPanelInventory(machine, "output");
        GameItem seed = FirstChild(seedInventory);
        GameItem water = FirstChild(waterInventory);

        if (seed == null || water == null)
        {
            return true;
        }

        int waterUse = HydroponicHelper.GetWaterUsePerCycle(seed);
        if (WaterHelper.GetCurrentCapacityML(water) < waterUse)
        {
            return true;
        }

        return output != null && IsFull(output);
    }

    private static GameInventory GetPanelInventory(GameItem machine, string role)
    {
        if (machine == null ||
            !(machine.contentWindow?.childElement is MachineryPanelRow row))
        {
            return null;
        }

        IReadOnlyList<MachineryPanel> panels = row.Panels;
        for (int i = 0; i < panels.Count; i++)
        {
            MachineryPanel panel = panels[i];
            if (panel == null ||
                !string.Equals(panel.role, role, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            List<GraphNodeStorage> storages = new List<GraphNodeStorage>();
            panel.CollectStorage(storages);
            for (int s = 0; s < storages.Count; s++)
            {
                if (storages[s] is GameInventory inventory)
                {
                    return inventory;
                }
            }
        }

        return null;
    }

    private static GameItem FirstChild(GameInventory inventory)
    {
        try
        {
            List<GameItem> children = inventory != null ? inventory.childItems : null;
            return children != null && children.Count > 0 ? children[0] : null;
        }
        catch
        {
            return null;
        }
    }

    private static bool IsFull(GameInventory inventory)
    {
        if (inventory is GameGridInventory grid)
        {
            return !grid.HasFreeCell();
        }

        try
        {
            List<GameItem> children = inventory != null ? inventory.childItems : null;
            return children != null && children.Count > 0;
        }
        catch
        {
            return false;
        }
    }

    private static int CountIdentifiers(GameInventory inventory, params string[] ids)
    {
        try
        {
            List<GameItem> children = inventory != null ? inventory.childItems : null;
            if (children == null)
            {
                return 0;
            }

            int count = 0;
            for (int i = 0; i < children.Count; i++)
            {
                GameItem child = children[i];
                if (child == null)
                {
                    continue;
                }

                for (int j = 0; j < ids.Length; j++)
                {
                    if (string.Equals(
                            child.identifier,
                            ids[j],
                            StringComparison.OrdinalIgnoreCase))
                    {
                        count++;
                        break;
                    }
                }
            }

            return count;
        }
        catch
        {
            return 0;
        }
    }

    private static bool HasModule(GameItem machine, string identifier)
    {
        GameInventory modules = GetPanelInventory(machine, "module");
        return CountIdentifiers(modules, identifier) > 0;
    }

    private static bool IsPoweredOnMachine(GameItem item)
    {
        if (item == null || item.unitCount <= 0 || item.isDebugMenu)
        {
            return false;
        }

        if (!item.IsTag("machinery") || item.IsTag("BROKEN_MACHINE_TAG"))
        {
            return false;
        }

        try
        {
            return item.GetTagReadonly("is_machinery_powered").GetBool();
        }
        catch
        {
            return false;
        }
    }
}
