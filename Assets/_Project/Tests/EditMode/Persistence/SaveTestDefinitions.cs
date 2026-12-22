using System.Collections.Generic;
using Colony.Data;
using UnityEngine;

namespace Colony.Tests.Persistence
{
    /// <summary>
    /// The game data the save tests share: five resources, a Steel recipe (2 Iron make 1 Steel
    /// in 100 ticks), a 2×2 factory with 1 slot at level 1 and 2 at level 2, a silo that adds
    /// item capacity, a plain house, and an iron deposit (1 Iron in 50 ticks) with a 2×2 mining
    /// drill for it. Destroy it after each test.
    /// </summary>
    internal sealed class SaveTestDefinitions
    {
        public const int STORAGE_CAPACITY = 100;
        public const int SILO_CAPACITY_BONUS = 50;
        public const int STARTING_COLONISTS = 3;
        public const int STEEL_TICKS = 100;
        public const int MINING_CYCLE_TICKS = 50;

        private const int IRON_PER_STEEL = 2;
        private const float STEEL_SECONDS = 10f;
        private const int UPGRADE_IRON = 10;
        private const int IRON_PER_MINING_CYCLE = 1;
        private const float MINING_CYCLE_SECONDS = 5f;
        private const int FOOD_PER_COLONIST = 1;
        private const int WATER_PER_COLONIST = 1;
        private const int LOST_AT_COLONISTS = 0;
        private const float SUNRISE_HOUR = 6f;
        private const float SUNSET_HOUR = 18f;
        private const int NO_WIND_PERCENT = 0;
        private const int RESTART_ENERGY_AMOUNT = 1;

        private readonly List<Object> _createdObjectList = new List<Object>();

        public SaveTestDefinitions()
        {
            Iron = Track(ResourceDefinition.CreateForTests("iron", ResourceCategory.Item));
            Steel = Track(ResourceDefinition.CreateForTests("steel", ResourceCategory.Item));
            Energy = Track(ResourceDefinition.CreateForTests("energy", ResourceCategory.Energy));
            Food = Track(ResourceDefinition.CreateForTests("food", ResourceCategory.Food));
            Water = Track(ResourceDefinition.CreateForTests("water", ResourceCategory.Water));
            ResourceDefinition[] resourceArray = { Iron, Steel, Energy, Food, Water };

            SteelRecipe = Track(RecipeDefinition.CreateForTests(
                "steel",
                new[] { new ResourceAmount(Iron, IRON_PER_STEEL) },
                new[] { new ResourceAmount(Steel, 1) },
                STEEL_SECONDS));

            Factory = Track(BuildingDefinition.CreateForTests("factory", footprintColumns: 2, footprintRows: 2));
            Factory.SetUpgradeForTests(BuildingDefinition.MAX_LEVEL, new[] { new ResourceAmount(Iron, UPGRADE_IRON) });
            Factory.SetProductionSlotsForTests(slotsAtLevelOne: 1, slotsAtLevelTwo: 2);
            Silo = Track(BuildingDefinition.CreateForTests("silo", footprintColumns: 1, footprintRows: 1));
            Silo.SetItemCapacityBonusForTests(SILO_CAPACITY_BONUS);
            House = Track(BuildingDefinition.CreateForTests("house", footprintColumns: 1, footprintRows: 1));
            IronDeposit = Track(DepositDefinition.CreateForTests(
                "iron-deposit", Iron, IRON_PER_MINING_CYCLE, MINING_CYCLE_SECONDS));
            Drill = Track(BuildingDefinition.CreateForTests("mining-drill", footprintColumns: 2, footprintRows: 2));
            Drill.SetRequiredDepositForTests(IronDeposit);

            Database = Track(GameDatabase.CreateForTests(
                resourceArray,
                new[] { Factory, Silo, House, Drill },
                new[] { SteelRecipe },
                new[] { IronDeposit }));

            ResourceAmount[] capacityArray = new ResourceAmount[resourceArray.Length];
            for (int i = 0; i < resourceArray.Length; i++)
            {
                capacityArray[i] = new ResourceAmount(resourceArray[i], STORAGE_CAPACITY);
            }

            StorageSettings = Track(StorageSettings.CreateForTests(capacityArray));
            EnergySettings = Track(EnergySettings.CreateForTests(
                Energy, SUNRISE_HOUR, SUNSET_HOUR, NO_WIND_PERCENT, RESTART_ENERGY_AMOUNT));
            PopulationSettings = Track(PopulationSettings.CreateForTests(
                Food, Water, STARTING_COLONISTS, FOOD_PER_COLONIST, WATER_PER_COLONIST, LOST_AT_COLONISTS));
        }

        public ResourceDefinition Iron { get; }

        public ResourceDefinition Steel { get; }

        public ResourceDefinition Energy { get; }

        public ResourceDefinition Food { get; }

        public ResourceDefinition Water { get; }

        public RecipeDefinition SteelRecipe { get; }

        public BuildingDefinition Factory { get; }

        public BuildingDefinition Silo { get; }

        public BuildingDefinition House { get; }

        public DepositDefinition IronDeposit { get; }

        public BuildingDefinition Drill { get; }

        public GameDatabase Database { get; }

        public StorageSettings StorageSettings { get; }

        public EnergySettings EnergySettings { get; }

        public PopulationSettings PopulationSettings { get; }

        /// <summary>A building that is not in <see cref="Database"/>, as if a save named a removed asset.</summary>
        public BuildingDefinition CreateUnknownBuilding()
        {
            return Track(BuildingDefinition.CreateForTests("removed-building", footprintColumns: 1, footprintRows: 1));
        }

        /// <summary>A resource that is not in <see cref="Database"/>.</summary>
        public ResourceDefinition CreateUnknownResource()
        {
            return Track(ResourceDefinition.CreateForTests("removed-resource", ResourceCategory.Item));
        }

        /// <summary>A recipe that is not in <see cref="Database"/>.</summary>
        public RecipeDefinition CreateUnknownRecipe()
        {
            return Track(RecipeDefinition.CreateForTests(
                "removed-recipe",
                new[] { new ResourceAmount(Iron, 1) },
                new[] { new ResourceAmount(Steel, 1) },
                STEEL_SECONDS));
        }

        public void DestroyAll()
        {
            for (int i = 0; i < _createdObjectList.Count; i++)
            {
                Object.DestroyImmediate(_createdObjectList[i]);
            }

            _createdObjectList.Clear();
        }

        private T Track<T>(T createdObject) where T : Object
        {
            _createdObjectList.Add(createdObject);
            return createdObject;
        }
    }
}
