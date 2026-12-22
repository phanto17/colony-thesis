using Colony.Core;
using Colony.Data;
using Colony.Economy;

namespace Colony.Tests.Economy
{
    /// <summary>
    /// A small colony for the production tests: storage with Iron, Steel and Energy, a power
    /// balance and a production system, both added to a simulation with 0.1 s ticks. The Steel
    /// recipe takes 2 Iron and makes 1 Steel in 10 s, which is 100 ticks. Destroy it after
    /// each test.
    /// </summary>
    internal sealed class ProductionTestColony
    {
        public const double TICK_SECONDS = PoweredTestColony.TICK_SECONDS;
        public const int STEEL_TICKS = 100;
        public const float STEEL_SECONDS = (float)(STEEL_TICKS * TICK_SECONDS);
        public const int IRON_PER_STEEL = 2;
        public const int IRON_CAPACITY = 100;
        public const int STEEL_CAPACITY = 10;
        public const int ENERGY_CAPACITY = PoweredTestColony.ENERGY_CAPACITY;
        public const int RESTART_ENERGY_AMOUNT = PoweredTestColony.RESTART_ENERGY_AMOUNT;

        private readonly TestObjectTracker _tracker = new TestObjectTracker();
        private readonly PoweredTestColony _poweredColony;

        public ProductionTestColony(int startingIron)
        {
            Iron = _tracker.Track(ResourceDefinition.CreateForTests("iron", ResourceCategory.Item));
            Steel = _tracker.Track(ResourceDefinition.CreateForTests("steel", ResourceCategory.Item));
            SteelRecipe = CreateRecipe("steel", IRON_PER_STEEL, STEEL_SECONDS);

            _poweredColony = new PoweredTestColony(_tracker, new[]
            {
                new ResourceAmount(Iron, IRON_CAPACITY),
                new ResourceAmount(Steel, STEEL_CAPACITY),
            });
            Storage.Add(Iron, startingIron);

            Production = new ProductionSystem(Storage, Power, TICK_SECONDS);
            Simulation.AddSystem(Production);
        }

        public ResourceDefinition Iron { get; }

        public ResourceDefinition Steel { get; }

        public ResourceDefinition Energy => _poweredColony.Energy;

        public RecipeDefinition SteelRecipe { get; }

        public Simulation Simulation => _poweredColony.Simulation;

        public GlobalStorage Storage => _poweredColony.Storage;

        public PowerSystem Power => _poweredColony.Power;

        public ProductionSystem Production { get; }

        /// <summary>A recipe that takes Iron and makes 1 Steel.</summary>
        public RecipeDefinition CreateRecipe(string id, int ironNeeded, float durationSeconds)
        {
            return _tracker.Track(RecipeDefinition.CreateForTests(
                id,
                new[] { new ResourceAmount(Iron, ironNeeded) },
                new[] { new ResourceAmount(Steel, 1) },
                durationSeconds));
        }

        /// <summary>A queue with the given slots, already running.</summary>
        public ProductionQueue AddQueue(int slotCount)
        {
            ProductionQueue queue = Production.CreateQueue(slotCount);
            Production.AddQueue(queue);
            return queue;
        }

        /// <summary>Cuts the power after <see cref="PoweredTestColony.TICKS_UNTIL_POWER_IS_CUT"/> ticks.</summary>
        public BuildingDefinition AddEnergyUserWithNoReserve()
        {
            return _poweredColony.AddEnergyUserWithNoReserve();
        }

        public void DestroyAll()
        {
            _tracker.DestroyAll();
        }
    }
}
