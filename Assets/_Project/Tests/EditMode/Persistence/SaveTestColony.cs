using Colony.Building;
using Colony.Core;
using Colony.Economy;
using Colony.Persistence;
using Colony.Population;

namespace Colony.Tests.Persistence
{
    /// <summary>
    /// A running colony built from <see cref="SaveTestDefinitions"/>, wired the way
    /// GameBootstrap wires the game: storage, power, mining, production, colonists and a 10×10
    /// grid. The iron deposit lies on columns 3–4, rows 0–1, so one drill fits on it.
    /// With 0.1 s ticks and a 24 s day, one day is 240 ticks.
    /// </summary>
    internal sealed class SaveTestColony
    {
        public const int TICKS_PER_DAY = 240;
        public const int GRID_SIZE_CELLS = 10;

        public static readonly GridCell IRON_DEPOSIT_CELL = new GridCell(3, 0);

        private const int IRON_DEPOSIT_SIZE_CELLS = 2;

        private const double TICK_SECONDS = 0.1;
        private const double DAY_LENGTH_SECONDS = 24.0;

        public SaveTestColony(SaveTestDefinitions definitions)
        {
            Simulation = new Simulation(TICK_SECONDS, DAY_LENGTH_SECONDS);
            Storage = new GlobalStorage(definitions.Database.Resources, definitions.StorageSettings, Simulation.EventBus);
            Power = new PowerSystem(
                Storage, definitions.EnergySettings, Simulation.EventBus, Simulation.Calendar, TICK_SECONDS);
            Mining = new MiningSystem(Storage, Power, TICK_SECONDS);
            Production = new ProductionSystem(Storage, Power, TICK_SECONDS);
            Simulation.AddSystem(Power);
            Simulation.AddSystem(Mining);
            Simulation.AddSystem(Production);
            Population = new PopulationSystem(
                Simulation.Calendar,
                Storage,
                definitions.PopulationSettings,
                Simulation.EventBus);
            GroundMap ground = new GroundMap(GRID_SIZE_CELLS, GRID_SIZE_CELLS);
            ground.AddDeposit(
                new GridArea(IRON_DEPOSIT_CELL, IRON_DEPOSIT_SIZE_CELLS, IRON_DEPOSIT_SIZE_CELLS),
                definitions.IronDeposit);
            Registry = new BuildingRegistry(new BuildGrid(ground), Storage, Power, Production, Mining);
            Saver = new ColonySaver(Simulation, Registry, Storage, Power, Population);
        }

        public Simulation Simulation { get; }

        public GlobalStorage Storage { get; }

        public PowerSystem Power { get; }

        public MiningSystem Mining { get; }

        public ProductionSystem Production { get; }

        public PopulationSystem Population { get; }

        public BuildingRegistry Registry { get; }

        public ColonySaver Saver { get; }
    }
}
