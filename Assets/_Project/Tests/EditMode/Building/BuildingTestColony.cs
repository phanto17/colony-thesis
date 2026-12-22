using Colony.Building;
using Colony.Core;
using Colony.Data;
using Colony.Economy;

namespace Colony.Tests.Building
{
    /// <summary>
    /// Everything a building registry stands on in the tests: a simulation with the default
    /// 0.1 s tick, global storage, the power balance, mining and production (ticked in the
    /// game's order) and the registry itself on a 10 × 10 grid. The registry test classes
    /// build it instead of each wiring the same systems by hand.
    /// </summary>
    internal sealed class BuildingTestColony
    {
        public const int GRID_SIZE_CELLS = 10;

        private const double DAY_LENGTH_SECONDS = 240.0;
        private const float SUNRISE_HOUR = 6f;
        private const float SUNSET_HOUR = 18f;
        private const int NO_WIND_PERCENT = 0;
        private const int RESTART_ENERGY_AMOUNT = 1;

        /// <param name="tracker">Destroys the created settings; owned by the test class.</param>
        /// <param name="capacityArray">Every resource storage holds, the energy resource among them, with its capacity.</param>
        /// <param name="energy">The resource the power balance stores.</param>
        /// <param name="ground">The obstacles and deposits under the grid; see <see cref="CreatePlainGround"/>.</param>
        public BuildingTestColony(
            TestObjectTracker tracker,
            ResourceAmount[] capacityArray,
            ResourceDefinition energy,
            GroundMap ground)
        {
            Simulation = new Simulation(Simulation.DEFAULT_TICK_SECONDS, DAY_LENGTH_SECONDS);

            ResourceDefinition[] resourceArray = new ResourceDefinition[capacityArray.Length];
            for (int i = 0; i < capacityArray.Length; i++)
            {
                resourceArray[i] = capacityArray[i].Resource;
            }

            StorageSettings storageSettings = tracker.Track(StorageSettings.CreateForTests(capacityArray));
            Storage = new GlobalStorage(resourceArray, storageSettings, Simulation.EventBus);

            EnergySettings energySettings = tracker.Track(EnergySettings.CreateForTests(
                energy, SUNRISE_HOUR, SUNSET_HOUR, NO_WIND_PERCENT, RESTART_ENERGY_AMOUNT));
            Power = new PowerSystem(
                Storage, energySettings, Simulation.EventBus, Simulation.Calendar, Simulation.DEFAULT_TICK_SECONDS);
            Mining = new MiningSystem(Storage, Power, Simulation.DEFAULT_TICK_SECONDS);
            Production = new ProductionSystem(Storage, Power, Simulation.DEFAULT_TICK_SECONDS);
            Simulation.AddSystem(Power);
            Simulation.AddSystem(Mining);
            Simulation.AddSystem(Production);

            Registry = new BuildingRegistry(new BuildGrid(ground), Storage, Power, Production, Mining);
        }

        public Simulation Simulation { get; }

        public GlobalStorage Storage { get; }

        public PowerSystem Power { get; }

        public MiningSystem Mining { get; }

        public ProductionSystem Production { get; }

        public BuildingRegistry Registry { get; }

        /// <summary>Ground of the colony's grid size with no obstacles and no deposits.</summary>
        public static GroundMap CreatePlainGround()
        {
            return new GroundMap(GRID_SIZE_CELLS, GRID_SIZE_CELLS);
        }

        /// <summary>A saved registry state holding the given buildings.</summary>
        public static BuildingRegistryState CreateState(params PlacedBuildingState[] entryArray)
        {
            return new BuildingRegistryState(entryArray);
        }
    }
}
