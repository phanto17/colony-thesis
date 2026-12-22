using Colony.Core;
using Colony.Data;
using Colony.Economy;

namespace Colony.Tests.Economy
{
    /// <summary>
    /// The part every economy test colony needs: a simulation with 0.1 s ticks, global storage
    /// that also holds Energy, and a power balance added to the simulation. The production and
    /// mining test colonies are built on it, so the power set-up is written once.
    /// </summary>
    internal sealed class PoweredTestColony
    {
        public const double TICK_SECONDS = 0.1;
        public const int ENERGY_CAPACITY = 100;
        public const int RESTART_ENERGY_AMOUNT = 1;

        /// <summary>
        /// Ticks after <see cref="AddEnergyUserWithNoReserve"/> on which the colony loses power:
        /// 1 energy per second at 0.1 s ticks makes the first whole unit due on the 10th tick.
        /// </summary>
        public const int TICKS_UNTIL_POWER_IS_CUT = 10;

        private const double DAY_LENGTH_SECONDS = 240.0;
        private const float SUNRISE_HOUR = 6f;
        private const float SUNSET_HOUR = 18f;
        private const int NO_WIND_PERCENT = 0;
        private const int ENERGY_USER_USE_PER_SECOND = 1;

        private readonly TestObjectTracker _tracker;

        /// <param name="tracker">Destroys the created data objects; owned by the colony built on this one.</param>
        /// <param name="itemCapacityArray">The resources storage holds besides Energy, with their capacities.</param>
        public PoweredTestColony(TestObjectTracker tracker, ResourceAmount[] itemCapacityArray)
        {
            _tracker = tracker;
            Energy = _tracker.Track(ResourceDefinition.CreateForTests("energy", ResourceCategory.Energy));

            ResourceAmount[] capacityArray = new ResourceAmount[itemCapacityArray.Length + 1];
            ResourceDefinition[] resourceArray = new ResourceDefinition[itemCapacityArray.Length + 1];
            for (int i = 0; i < itemCapacityArray.Length; i++)
            {
                capacityArray[i] = itemCapacityArray[i];
                resourceArray[i] = itemCapacityArray[i].Resource;
            }

            capacityArray[itemCapacityArray.Length] = new ResourceAmount(Energy, ENERGY_CAPACITY);
            resourceArray[itemCapacityArray.Length] = Energy;

            Simulation = new Simulation(TICK_SECONDS, DAY_LENGTH_SECONDS);
            StorageSettings storageSettings = _tracker.Track(StorageSettings.CreateForTests(capacityArray));
            Storage = new GlobalStorage(resourceArray, storageSettings, Simulation.EventBus);

            EnergySettings energySettings = _tracker.Track(EnergySettings.CreateForTests(
                Energy, SUNRISE_HOUR, SUNSET_HOUR, NO_WIND_PERCENT, RESTART_ENERGY_AMOUNT));
            Power = new PowerSystem(Storage, energySettings, Simulation.EventBus, Simulation.Calendar, TICK_SECONDS);
            Simulation.AddSystem(Power);
        }

        public ResourceDefinition Energy { get; }

        public Simulation Simulation { get; }

        public GlobalStorage Storage { get; }

        public PowerSystem Power { get; }

        /// <summary>
        /// Adds a building that uses 1 energy per second while storage holds none, so the colony
        /// loses power after <see cref="TICKS_UNTIL_POWER_IS_CUT"/> ticks. Returns it, so a test
        /// can take it away again.
        /// </summary>
        public BuildingDefinition AddEnergyUserWithNoReserve()
        {
            BuildingDefinition energyUser = _tracker.Track(BuildingDefinition.CreateForTests("energy-user", 1, 1));
            energyUser.SetEnergyForTests(
                energyUsePerSecond: ENERGY_USER_USE_PER_SECOND,
                energyProductionPerSecond: 0);
            Power.AddBuilding(energyUser);
            return energyUser;
        }
    }
}
