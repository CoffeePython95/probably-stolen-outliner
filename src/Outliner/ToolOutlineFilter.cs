using System;

namespace Outliner;

/// <summary>
/// Tools that are switched on or are powered/charging get no search or
/// customer outline. Their sprite already shows the active state, and the
/// contour sits on top of it. Warning outlines still apply so a stolen,
/// contraband or broken tool remains visible.
///
/// Covers the vanilla gene scanner and current converter, advanced turbo
/// boosters with a charge or battery, and equipment that exposes the same
/// power-switch/charge tags (including modded equipment).
/// </summary>
internal static class ToolOutlineFilter
{
    private const string ToggleOnTag = "IS_ITEM_TOGGLE_ON_TAG";
    private const string CurrentConverterTag = "CURRENT_CONVERTER_TAG";
    private const string CurrentConverterOnTag = "CURRENT_CONVERTER_ON_BOOL";
    private const string EquipmentTag = "EQUIPMENT_TAG";
    private const string EquipmentPowerSwitchTag = "EQUIPMENT_POWER_SWITCH_BOOL";
    private const string ComplexEquipmentTag = "COMPLEXE_EQUIPMENT_TAG";
    private const string PowerSwitchTag = "POWER_SWITCH_BOOL";
    private const string TurboAdvTag = "TURBO_BOOST_ADV";
    private const string TurboHypertechTag = "TURBO_BOOST_HYPERTECH";
    private const string TurboReadyTag = "TURBO_READY_TAG";
    private const string CurrentChargeTag = "CURRENT_CHARGE_TAG";
    private const string CurrentChargeIntTag = "CURRENT_CHARGE_INT";
    private const string MachineRechargeableTag = "MACHINE_RECHARGABLE_TAG";
    private const string AugScannerTag = "AUG_SCANNER_TAG";

    internal static bool SuppressesOutline(GameItem item)
    {
        if (item == null)
        {
            return false;
        }

        try
        {
            if (!IsToolLike(item))
            {
                return false;
            }

            // Toggle tools such as the gene scanner and the improved plant
            // analyser show a different sprite while they are switched on.
            if (item.IsTag(ToggleOnTag))
            {
                return true;
            }

            // The current converter is a power-source tool with a visible
            // on/off sprite. Only suppress it while it is switched on.
            if (item.IsTag(CurrentConverterTag) &&
                GetBool(item, CurrentConverterOnTag))
            {
                return true;
            }

            if (item.IsTag(EquipmentTag) &&
                GetBool(item, EquipmentPowerSwitchTag))
            {
                return true;
            }

            if (item.IsTag(ComplexEquipmentTag) &&
                GetBool(item, PowerSwitchTag))
            {
                return true;
            }

            // Advanced turbo boosters display a charging/ready sprite while
            // they hold charge or have a power cell installed.
            if (item.IsTag(TurboAdvTag) ||
                item.IsTag(TurboHypertechTag) ||
                item.IsTag(TurboReadyTag))
            {
                return GetInt(item, CurrentChargeTag) > 0 ||
                       HasInstalledPowerSource(item);
            }

            // Generic charge state used by tool-like equipment in mods.
            if (GetInt(item, CurrentChargeTag) > 0 ||
                GetInt(item, CurrentChargeIntTag) > 0)
            {
                return true;
            }

            // A tool with a power cell seated in its own battery slot is
            // powered even before it has accumulated charge.
            return item.IsTag(MachineRechargeableTag) &&
                   HasInstalledPowerSource(item);
        }
        catch
        {
            // Tags can be mid-rebuild while a tool is being moved. Keep the
            // outline rather than risk hiding a saleable item.
            return false;
        }
    }

    private static bool IsToolLike(GameItem item)
    {
        if (item.IsGameItemType("TOOL") || item.IsGameItemType("MEDICAL_TOOL"))
        {
            return true;
        }

        return item.IsTag(CurrentConverterTag) ||
               item.IsTag(EquipmentTag) ||
               item.IsTag(ComplexEquipmentTag) ||
               item.IsTag(TurboAdvTag) ||
               item.IsTag(TurboHypertechTag) ||
               item.IsTag(AugScannerTag);
    }

    private static bool HasInstalledPowerSource(GameItem item)
    {
        try
        {
            GameSlotInventory slot = MachineHelper.GetBatterySlot(item);
            return slot != null && slot.childItem != null;
        }
        catch
        {
            return false;
        }
    }

    private static bool GetBool(GameItem item, string tag)
    {
        try
        {
            return item.GetTagReadonly(tag).GetBool();
        }
        catch
        {
            return false;
        }
    }

    private static int GetInt(GameItem item, string tag)
    {
        try
        {
            return item.GetTagReadonly(tag).GetInt();
        }
        catch
        {
            return 0;
        }
    }
}
