using Colony.Building;
using Colony.Data;
using Colony.Economy;
using Colony.Persistence;
using Colony.Population;

namespace Colony.Tests.Persistence
{
    /// <summary>
    /// Colony snapshots built by hand for the save file tests. The standard one holds 7 Iron and
    /// 2 Steel, a level 2 factory at (2, 3) with one order of 3 Steel, one slot 10 ticks into a
    /// Steel and one idle slot, a house at (0, 0), a mining drill at (3, 0) 20 ticks into its
    /// cycle, power on with 42 pieces pending, and 5 living colonists, at tick 12345.
    /// </summary>
    internal static class SaveTestSnapshots
    {
        public const long TICK_COUNT = 12345;
        public const int IRON_AMOUNT = 7;
        public const int STEEL_AMOUNT = 2;
        public const int ORDER_ITEMS = 3;
        public const int SLOT_TICKS_DONE = 10;
        public const int MINING_TICKS_DONE = 20;
        public const long PENDING_ENERGY_PIECES = 42;
        public const int COLONIST_COUNT = 5;

        // Where each building stands in the list of placed buildings, and each slot in the
        // factory's queue.
        public const int FACTORY_INDEX = 0;
        public const int HOUSE_INDEX = 1;
        public const int DRILL_INDEX = 2;
        public const int BUSY_SLOT_INDEX = 0;
        public const int IDLE_SLOT_INDEX = 1;

        public static readonly GridCell FACTORY_CELL = new GridCell(2, 3);
        public static readonly GridCell HOUSE_CELL = new GridCell(0, 0);

        private static readonly GridCell DRILL_CELL = new GridCell(3, 0);

        public static ColonySnapshot Create(SaveTestDefinitions definitions)
        {
            return Create(
                CreateStorage(definitions, definitions.Iron),
                CreateBuildings(definitions, definitions.House, definitions.SteelRecipe, definitions.SteelRecipe));
        }

        public static ColonySnapshot Create(
            GlobalStorageState storage,
            BuildingRegistryState buildings)
        {
            return new ColonySnapshot(
                TICK_COUNT,
                storage,
                buildings,
                new PowerSystemState(isPowered: true, PENDING_ENERGY_PIECES),
                new PopulationState(COLONIST_COUNT, isLost: false));
        }

        /// <param name="ironResource">The first resource; pass one outside the database to test an unknown id.</param>
        public static GlobalStorageState CreateStorage(SaveTestDefinitions definitions, ResourceDefinition ironResource)
        {
            return new GlobalStorageState(new[]
            {
                new ResourceAmount(ironResource, IRON_AMOUNT),
                new ResourceAmount(definitions.Steel, STEEL_AMOUNT),
            });
        }

        /// <param name="plainBuilding">The building without a queue at <see cref="HOUSE_CELL"/>.</param>
        /// <param name="orderRecipe">The recipe of the factory's order.</param>
        /// <param name="slotRecipe">The recipe in the factory's busy slot.</param>
        public static BuildingRegistryState CreateBuildings(
            SaveTestDefinitions definitions,
            BuildingDefinition plainBuilding,
            RecipeDefinition orderRecipe,
            RecipeDefinition slotRecipe)
        {
            ProductionQueueState factoryQueue = new ProductionQueueState(
                new[] { new ProductionOrderState(orderRecipe, ORDER_ITEMS) },
                new[]
                {
                    new ProductionSlotState(slotRecipe, SLOT_TICKS_DONE, SaveTestDefinitions.STEEL_TICKS),
                    new ProductionSlotState(recipe: null, ticksDone: 0, ticksNeeded: 0),
                });
            return new BuildingRegistryState(new[]
            {
                new PlacedBuildingState(definitions.Factory, FACTORY_CELL, BuildingDefinition.MAX_LEVEL, factoryQueue),
                new PlacedBuildingState(plainBuilding, HOUSE_CELL),
                new PlacedBuildingState(
                    definitions.Drill,
                    DRILL_CELL,
                    BuildingDefinition.MIN_LEVEL,
                    productionQueue: null,
                    new MiningCycleState(MINING_TICKS_DONE, SaveTestDefinitions.MINING_CYCLE_TICKS)),
            });
        }
    }
}
