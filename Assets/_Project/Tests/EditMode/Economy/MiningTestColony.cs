using Colony.Core;
using Colony.Data;
using Colony.Economy;

namespace Colony.Tests.Economy
{
    /// <summary>
    /// A small colony for the mining tests: storage with Iron and Energy, a power balance and
    /// a mining system, both added to a simulation with 0.1 s ticks. The iron deposit gives
    /// 1 Iron every 5 s, which is 50 ticks. Destroy it after each test.
    /// </summary>
    internal sealed class MiningTestColony
    {
        public const double TICK_SECONDS = PoweredTestColony.TICK_SECONDS;
        public const int CYCLE_TICKS = 50;
        public const float CYCLE_SECONDS = (float)(CYCLE_TICKS * TICK_SECONDS);
        public const int IRON_PER_CYCLE = 1;
        public const int IRON_CAPACITY = 10;

        private readonly TestObjectTracker _tracker = new TestObjectTracker();
        private readonly PoweredTestColony _poweredColony;

        public MiningTestColony()
        {
            Iron = _tracker.Track(ResourceDefinition.CreateForTests("iron", ResourceCategory.Item));
            IronDeposit = CreateDeposit("iron-deposit", Iron, IRON_PER_CYCLE, CYCLE_SECONDS);

            _poweredColony = new PoweredTestColony(_tracker, new[] { new ResourceAmount(Iron, IRON_CAPACITY) });

            Mining = new MiningSystem(Storage, Power, TICK_SECONDS);
            Simulation.AddSystem(Mining);
        }

        public ResourceDefinition Iron { get; }

        public ResourceDefinition Energy => _poweredColony.Energy;

        public DepositDefinition IronDeposit { get; }

        public Simulation Simulation => _poweredColony.Simulation;

        public GlobalStorage Storage => _poweredColony.Storage;

        public PowerSystem Power => _poweredColony.Power;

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
