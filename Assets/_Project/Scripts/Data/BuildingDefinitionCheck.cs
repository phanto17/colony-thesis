using System.Collections.Generic;

namespace Colony.Data
{
    /// <summary>
    /// The checks every building definition must pass besides its identity: footprint, costs,
    /// crew and energy, item capacity bonus, upgrade level and required deposit. Used by <see cref="GameDatabase"/>.
    /// </summary>
    internal static class BuildingDefinitionCheck
    {
        /// <summary>Adds one sentence to the problem list for each problem with the building.</summary>
        /// <param name="buildingLabel">Names the building in the sentences, e.g. "Building 'Silo'".</param>
        public static void ReportProblems(
            string buildingLabel,
            BuildingDefinition building,
            HashSet<ResourceDefinition> knownResourceSet,
            HashSet<DepositDefinition> knownDepositSet,
            List<string> problemList)
        {
            ReportFootprint(buildingLabel, building, problemList);
            ResourceAmountListCheck.ReportProblems(
                $"{buildingLabel}: build cost", building.BuildCost, knownResourceSet, problemList);
            ReportNumberBelowMinimum(
                buildingLabel, "crew required", building.CrewRequired,
                BuildingDefinition.MIN_CREW_OR_ENERGY, problemList);
            ReportNumberBelowMinimum(
                buildingLabel, "energy use per second", building.EnergyUsePerSecond,
                BuildingDefinition.MIN_CREW_OR_ENERGY, problemList);
            ReportNumberBelowMinimum(
                buildingLabel, "energy production per second", building.EnergyProductionPerSecond,
                BuildingDefinition.MIN_CREW_OR_ENERGY, problemList);
            ReportEnergySourceWithoutProduction(buildingLabel, building, problemList);
            ReportNumberBelowMinimum(
                buildingLabel, "item capacity bonus", building.ItemCapacityBonus,
                BuildingDefinition.MIN_ITEM_CAPACITY_BONUS, problemList);
            ReportUpgrade(buildingLabel, building, knownResourceSet, problemList);
            ReportRequiredDeposit(buildingLabel, building, knownDepositSet, problemList);
        }

        private static void ReportFootprint(string buildingLabel, BuildingDefinition building, List<string> problemList)
        {
            if (building.FootprintColumns < BuildingDefinition.MIN_FOOTPRINT_CELLS
                || building.FootprintRows < BuildingDefinition.MIN_FOOTPRINT_CELLS)
            {
                problemList.Add(
                    $"{buildingLabel}: the footprint is {building.FootprintColumns} x " +
                    $"{building.FootprintRows} cells; each side must be at least " +
                    $"{BuildingDefinition.MIN_FOOTPRINT_CELLS}.");
            }
        }

        private static void ReportNumberBelowMinimum(
            string buildingLabel,
            string numberName,
            int value,
            int minimum,
            List<string> problemList)
        {
            if (value < minimum)
            {
                problemList.Add($"{buildingLabel}: the {numberName} is {value}; it must be at least {minimum}.");
            }
        }

        // A solar or wind building that produces nothing is almost certainly a forgotten number.
        private static void ReportEnergySourceWithoutProduction(
            string buildingLabel,
            BuildingDefinition building,
            List<string> problemList)
        {
            if (building.EnergySource != EnergySource.Steady && building.EnergyProductionPerSecond == 0)
            {
                problemList.Add(
                    $"{buildingLabel}: the energy source is {building.EnergySource}, but the energy " +
                    "production per second is 0.");
            }
        }

        private static void ReportUpgrade(
            string buildingLabel,
            BuildingDefinition building,
            HashSet<ResourceDefinition> knownResourceSet,
            List<string> problemList)
        {
            int maxLevel = building.MaxLevel;
            int upgradeCostCount = building.UpgradeCost.Count;
            if (maxLevel < BuildingDefinition.MIN_LEVEL || maxLevel > BuildingDefinition.MAX_LEVEL)
            {
                problemList.Add(
                    $"{buildingLabel}: the max level is {maxLevel}; it must be " +
                    $"{BuildingDefinition.MIN_LEVEL} or {BuildingDefinition.MAX_LEVEL}.");
                return;
            }

            bool canUpgrade = maxLevel == BuildingDefinition.MAX_LEVEL;
            if (canUpgrade && upgradeCostCount == 0)
            {
                problemList.Add(
                    $"{buildingLabel}: the max level is {maxLevel}, but there is no upgrade cost.");
            }
            else if (!canUpgrade && upgradeCostCount > 0)
            {
                problemList.Add(
                    $"{buildingLabel}: the max level is {maxLevel}, so it cannot be upgraded, " +
                    "but it has an upgrade cost.");
            }

            ResourceAmountListCheck.ReportProblems(
                $"{buildingLabel}: upgrade cost", building.UpgradeCost, knownResourceSet, problemList);
        }

        private static void ReportRequiredDeposit(
            string buildingLabel,
            BuildingDefinition building,
            HashSet<DepositDefinition> knownDepositSet,
            List<string> problemList)
        {
            DepositDefinition deposit = building.RequiredDeposit;
            if (deposit != null && !knownDepositSet.Contains(deposit))
            {
                problemList.Add(
                    $"{buildingLabel}: it needs the deposit '{deposit.name}', which is not in the " +
                    "game database.");
            }
        }
    }
}
