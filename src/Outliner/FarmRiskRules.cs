using System;
using System.Collections.Generic;
using UnityEngine;

namespace Outliner;

/// <summary>
/// Detects livestock and crop setups that will lose stock or stop growing
/// before the next morning. Aquaculture uses the game's water, waste and
/// power rules; hydroponics checks whether the plant can actually run; animal
/// containers check overcrowding and stored food against the rat growth
/// threshold.
/// </summary>
internal static class FarmRiskRules
{
    private const float AnimalGrowthHunger = 400f;
    private const float FishUnpoweredHealthLoss = 0.34f;
    private const float FishWaterDeathRatio = 0.5f;

    internal static bool IsFarmRisk(GameItem item)
    {
        if (item == null)
        {
            return false;
        }

        try
        {
            return IsAquacultureRisk(item) ||
                   IsHydroponicRisk(item) ||
                   IsAnimalContainerRisk(item);
        }
        catch
        {
            // Machines and containers can be rebuilt between scans.
            return false;
        }
    }

    private static bool IsAquacultureRisk(GameItem machine)
    {
        if (!machine.IsTag("RAS_TAG"))
        {
            return false;
        }

        GameGridInventory tank = MachineRAS.GetTankGrid(machine);
        if (tank == null)
        {
            return false;
        }

        List<GameItem> live = GetLiveFish(tank);
        if (live.Count == 0)
        {
            return false;
        }

        GameItem water = MachineRAS.GetWaterSlot(machine)?.childItem;
        int waterMl = AquacultureHelper.GetWaterMl(water);
        int waterNeed = AquacultureHelper.GetTotalWaterNeedMl(tank);
        float waterRatio = waterNeed > 0
            ? (float)waterMl / waterNeed
            : 1f;
        float wastePercent = AquacultureHelper.GetWastePercent(water);
        bool powered = MachineHelper.CanPower(machine);
        bool hasFood = HasFishFood(machine, tank);

        for (int i = 0; i < live.Count; i++)
        {
            GameItem stock = live[i];
            FishSpecies species = AquacultureHelper.GetSpecies(stock);
            if (species == null)
            {
                continue;
            }

            // These two checks are fatal in the game's overnight water pass.
            if (waterRatio < FishWaterDeathRatio ||
                (!species.ignoresWaste &&
                 wastePercent >= AquacultureHelper.GetWasteDeathPercent(species)))
            {
                return true;
            }

            // An unpowered tank damages every fish by 34% of max health.
            if (!powered &&
                AquacultureHelper.GetHealth(stock) <=
                species.maxHealth * FishUnpoweredHealthLoss)
            {
                return true;
            }

            // A fish that reaches zero hunger with no stored food becomes
            // starving; one that is already starving dies on the next pass.
            if (!stock.IsTag("FISH_ROE_TAG") && !hasFood)
            {
                float hunger = AquacultureHelper.GetHunger(stock);
                float drain = AquacultureHelper.GetExpectedDrainTonight(
                    stock,
                    species);
                if (hunger <= drain)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool HasFishFood(GameItem machine, GameInventory tank)
    {
        try
        {
            GameItem dispenser = MachineRAS.GetDispenserSlot(machine)?.childItem;
            if (dispenser != null &&
                MachineFeedDispenser.GetAvailableKcal(
                    dispenser,
                    allowPellet: true,
                    allowMeat: true,
                    allowOther: true) > 0)
            {
                return true;
            }

            List<GameItem> children = tank.childItems;
            if (children == null)
            {
                return false;
            }

            for (int i = 0; i < children.Count; i++)
            {
                GameItem child = children[i];
                if (child == null)
                {
                    continue;
                }

                if (child.IsTag("FISH_CARCASS_KCAL_TAG") &&
                    child.GetTagReadonly("FISH_CARCASS_KCAL_TAG").GetInt() > 0)
                {
                    return true;
                }

                if (child.IsTag("CALORIE_VALUE_TAG") &&
                    child.GetTagReadonly("CALORIE_VALUE_TAG").GetInt() > 0)
                {
                    return true;
                }
            }
        }
        catch
        {
            return false;
        }

        return false;
    }

    private static bool IsHydroponicRisk(GameItem machine)
    {
        if (!machine.IsTag("HYDROPONIC_MACHINE_TAG"))
        {
            return false;
        }

        GameItem seed = MachineHydroponic.GetInputSlot(machine)?.childItem;
        if (seed == null || !HydroponicHelper.IsGrowingSeed(seed))
        {
            return false;
        }

        // Health at zero means the crop is already ruined. Missing water or
        // power stops the grow cycle entirely, so the plant cannot survive the
        // night even though the game keeps the seed item around.
        if (HydroponicHelper.GetHealthPercent(seed) <= 0)
        {
            return true;
        }

        GameItem water = MachineHydroponic.GetWaterSlotItem(machine);
        if (water == null)
        {
            return true;
        }

        int waterUse = HydroponicHelper.GetWaterUsePerCycle(seed);
        if (WaterHelper.GetCurrentCapacityML(water) < waterUse)
        {
            return true;
        }

        return !MachineHelper.CanPower(machine);
    }

    private static bool IsAnimalContainerRisk(GameItem container)
    {
        if (container == null || container.contentWindow == null)
        {
            return false;
        }

        // Animal cages are containers; this also covers generic crates and
        // storage furniture that someone uses to hold rats.
        if (!container.IsTag("CAGE_TAG") &&
            !container.IsTag("CONTAINER_TAG") &&
            !container.IsGameItemType("STORAGE"))
        {
            return false;
        }

        List<GameInventory> inventories;
        try
        {
            inventories = GraphUtils.FindChildrenType<GameInventory>(
                container,
                null,
                _ => true);
        }
        catch
        {
            return false;
        }

        for (int i = 0; i < inventories.Count; i++)
        {
            GameInventory inventory = inventories[i];
            if (inventory == null)
            {
                continue;
            }

            List<GameItem> animals = GetLiveAnimals(inventory);
            if (animals.Count == 0)
            {
                continue;
            }

            if (HusbandryHelper.GetAnimalOvercrowdingLevel(inventory) > 0)
            {
                return true;
            }

            float food = GetAnimalFoodKcal(inventory);
            float growthDeficit = 0f;
            for (int a = 0; a < animals.Count; a++)
            {
                GameItem animal = animals[a];
                float hunger = animal.GetTagReadonly("ANIMAL_HUNGER_TAG").GetFloat();
                float hungerRate = GeneticHelper.GetCurrentStat(
                    animal,
                    "ANIMAL_HUNGER_RATE_TAG");
                float afterHunger = Mathf.Max(0f, hunger - hungerRate);
                if (afterHunger >= AnimalGrowthHunger)
                {
                    continue;
                }

                growthDeficit += AnimalGrowthHunger - afterHunger;
            }

            if (growthDeficit > 0f && food < growthDeficit)
            {
                return true;
            }
        }

        return false;
    }

    private static List<GameItem> GetLiveFish(GameInventory tank)
    {
        List<GameItem> live = new List<GameItem>();
        try
        {
            List<GameItem> children = tank.childItems;
            if (children == null)
            {
                return live;
            }

            for (int i = 0; i < children.Count; i++)
            {
                GameItem child = children[i];
                if (child != null && AquacultureHelper.IsLiveStock(child))
                {
                    live.Add(child);
                }
            }
        }
        catch
        {
            live.Clear();
        }

        return live;
    }

    private static List<GameItem> GetLiveAnimals(GameInventory inventory)
    {
        List<GameItem> animals = new List<GameItem>();
        try
        {
            List<GameItem> children = inventory.childItems;
            if (children == null)
            {
                return animals;
            }

            for (int i = 0; i < children.Count; i++)
            {
                GameItem child = children[i];
                if (child == null ||
                    !child.IsTag("ANIMAL_ITEM_TAG") ||
                    child.IsTag("ANIMAL_IS_DEAD_TAG"))
                {
                    continue;
                }

                if (child.GetTagReadonly("ANIMAL_SPECIES_TAG").GetString() ==
                    HusbandryHelper.ANIMAL_RAT)
                {
                    animals.Add(child);
                }
            }
        }
        catch
        {
            animals.Clear();
        }

        return animals;
    }

    private static float GetAnimalFoodKcal(GameInventory inventory)
    {
        float total = 0f;
        try
        {
            GameItem slotted = AnimalCage.GetSlottedDispenser(inventory);
            if (slotted != null)
            {
                total += MachineFeedDispenser.GetAnimalKcal(slotted);
            }

            List<GameItem> children = inventory.childItems;
            if (children == null)
            {
                return total;
            }

            for (int i = 0; i < children.Count; i++)
            {
                GameItem child = children[i];
                if (child == null || ReferenceEquals(child, slotted))
                {
                    continue;
                }

                if (child.IsTag("FEED_DISPENSER_TAG"))
                {
                    total += MachineFeedDispenser.GetAnimalKcal(child);
                    continue;
                }

                if (!child.IsTag("CALORIE_VALUE_TAG") ||
                    child.IsTag("ANIMAL_ITEM_TAG") ||
                    child.IsTag("CANNED_FOOD_TAG") ||
                    GutterflowPelletHelper.IsPellet(child) ||
                    IndustrialFishFeedHelper.IsFeed(child))
                {
                    continue;
                }

                total += child.GetTagReadonly("CALORIE_VALUE_TAG").GetInt();
            }
        }
        catch
        {
            return 0f;
        }

        return total;
    }
}
