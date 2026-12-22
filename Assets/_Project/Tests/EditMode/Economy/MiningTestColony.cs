using Colony.Core;
using Colony.Data;
using Colony.Economy;
using UnityEngine;

namespace Colony.Tests.Economy
{
    /// <summary>
    /// A small colony for the mining tests: storage with Iron and Energy, a power balance and
    /// a mining system, both added to a simulation with 0.1 s ticks. The iron deposit gives
    /// 1 Iron every 5 s, which is 50 ticks. Destroy it after each test.
    /// </summary>
    internal sealed class MiningTestColony
    {
        public const double TICK_SECONDS = 0.1;
        public const int CYCLE_TICKS = 50;
        public const int IRON_PER_CYCLE = 1;
        public const int IRON_CAPACITY = 10;

        private const float CYCLE_SECONDS = 5f;
        private const int ENERGY_CAPACITY = 100;
        private const int RESTART_ENERGY_AMOUNT = 1;
        private const double DAY_LENGTH_SECONDS = 240.0;
        private const float SUNRISE_HOUR = 6f;
        private const float SUNSET_HOUR = 18f;
        private const int NO_WIND_PERCENT = 0;

        private readonly TestObjectTracker _tracker = new TestObjectTracker();

        public MiningTestColony()
        {
            Iron = _tracker.Track(ResourceDefinition.CreateForTests("iron", ResourceCategory.Item));
            Energy = _tracker.Track(ResourceDefinition.CreateForTests("energy", ResourceCategory.Energy));
            IronDeposit = CreateDeposit("iron-deposit", Iron, IRON_PER_CYCLE, CYCLE_SECONDS);

            Simulation = new Simulation(TICK_SECONDS, DAY_LENGTH_SECONDS);
            StorageSettings storageSettings = _tracker.Track(StorageSettings.CreateForTests(new[]
            {
                new ResourceAmount(Iron, IRON_CAPACITY),
                new ResourceAmount(Energy, ENERGY_CAPACITY),
            }));
            Storage = new GlobalStorage(new[] { Iron, Energy }, storageSettings, Simulation.EventBus);

            EnergySettings energySettings = _tracker.Track(EnergySettings.CreateForTests(
                Energy, SUNRISE_HOUR, SUNSET_HOUR, NO_WIND_PERCENT, RESTART_ENERGY_AMOUNT));
            Power = new PowerSystem(Storage, energySettings, Simulation.EventBus, TICK_SECONDS);
            Mining = new MiningSystem(Storage, Power, TICK_SECONDS);
            Simulation.AddSystem(Power);
            Simulation.AddSystem(Mining);
        }

        public ResourceDefinition Iron { get; }

        public ResourceDefinition Energy { get; }

        public DepositDefinition IronDeposit { get; }

        public Simulation Simulation { get; }

        public GlobalStorage Storage { get; }

        public PowerSystem Power { get; }

        public MiningSystem Mining { get; }

        public ResourceDefinition CreateResource(string id)
        {
            return _tracker.Track(ResourceDefinition.CreateForTests(id, ResourceCategory.Item));
        }

        public DepositDefinition CreateDeposit(
            string id,
            ResourceDefinition resource,
            int amountPerCycle,
            float cycleSeconds)
        {
            return _tracker.Track(DepositDefinition.CreateForTests(id, resource, amountPerCycle, cycleSeconds));
        }

        /// <summary>A cycle of a drill on the iron deposit, already running.</summary>
        public MiningCycle AddCycle()
        {
            return AddCycle(IronDeposit);
        }

        /// <summary>A cycle of a drill on the deposit, already running.</summary>
        public MiningCycle AddCycle(DepositDefinition deposit)
        {
            MiningCycle cycle = Mining.CreateCycle(deposit);
            Mining.AddCycle(cycle);
            return cycle;
        }

        public void FillIronStorage()
        {
            Storage.Add(Iron, Storage.GetFreeSpace(Iron));
        }

        /// <summary>
        /// Adds a building that uses 1 energy per second while storage holds none, so the colony
        /// loses power on the tick its first whole unit is due (the 10th tick from now).
        /// Returns it, so a test can take it away again.
        /// </summary>
        public BuildingDefinition AddEnergyUserWithNoReserve()
        {
            BuildingDefinition energyUser = _tracker.Track(BuildingDefinition.CreateForTests("energy-user", 1, 1));
            energyUser.SetEnergyForTests(energyUsePerSecond: 1, energyProductionPerSecond: 0);
            Power.AddBuilding(energyUser);
            return energyUser;
        }

        public void DestroyAll()
        {
            _tracker.DestroyAll();
        }
    }
}
