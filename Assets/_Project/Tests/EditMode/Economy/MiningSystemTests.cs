using System;
using Colony.Data;
using Colony.Economy;
using NUnit.Framework;

namespace Colony.Tests.Economy
{
    /// <summary>
    /// Mining drills extracting their deposit over time, run through
    /// <see cref="Colony.Core.Simulation.Step"/>: the cycle, full storage, power and saved progress.
    /// </summary>
    public sealed class MiningSystemTests
    {
        private const int IRON_PER_BIG_CYCLE = 3;

        private MiningTestColony _colony;

        [SetUp]
        public void CreateColony()
        {
            _colony = new MiningTestColony();
        }

        [TearDown]
        public void DestroyColony()
        {
            _colony.DestroyAll();
        }

        private int StoredIron => _colony.Storage.GetAmount(_colony.Iron);

        [Test]
        public void Constructor_WithoutStorage_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => new MiningSystem(null, _colony.Power, MiningTestColony.TICK_SECONDS));
        }

        [Test]
        public void Constructor_WithoutAPowerSystem_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => new MiningSystem(_colony.Storage, null, MiningTestColony.TICK_SECONDS));
        }

        [TestCase(0.0)]
        [TestCase(-0.1)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void Constructor_WithATickThatIsNotPositive_Throws(double tickSeconds)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new MiningSystem(_colony.Storage, _colony.Power, tickSeconds));
        }

        [Test]
        public void CreateCycle_ForADeposit_StartsAtZeroWithTheDepositsTicks()
        {
            MiningCycle cycle = _colony.Mining.CreateCycle(_colony.IronDeposit);

            Assert.That(cycle.Deposit, Is.SameAs(_colony.IronDeposit));
            Assert.That(cycle.TicksDone, Is.Zero);
            Assert.That(cycle.TicksNeeded, Is.EqualTo(MiningTestColony.CYCLE_TICKS));
        }

        [Test]
        public void CreateCycle_WithoutADeposit_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _colony.Mining.CreateCycle(null));
        }

        [Test]
        public void CreateCycle_DepositWithoutAResource_Throws()
        {
            DepositDefinition emptyDeposit = _colony.CreateDeposit(
                "empty-deposit", null, MiningTestColony.IRON_PER_CYCLE, MiningTestColony.CYCLE_SECONDS);

            Assert.Throws<ArgumentException>(() => _colony.Mining.CreateCycle(emptyDeposit));
        }

        [Test]
        public void CreateCycle_DepositResourceNotInStorage_Throws()
        {
            ResourceDefinition copper = _colony.CreateResource("copper");
            DepositDefinition copperDeposit = _colony.CreateDeposit(
                "copper-deposit", copper, MiningTestColony.IRON_PER_CYCLE, MiningTestColony.CYCLE_SECONDS);

            Assert.Throws<ArgumentException>(() => _colony.Mining.CreateCycle(copperDeposit));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void CreateCycle_AmountPerCycleBelowOne_Throws(int amountPerCycle)
        {
            DepositDefinition deposit = _colony.CreateDeposit(
                "broken-deposit", _colony.Iron, amountPerCycle, MiningTestColony.CYCLE_SECONDS);

            Assert.Throws<ArgumentException>(() => _colony.Mining.CreateCycle(deposit));
        }

        [TestCase(0f)]
        [TestCase(-5f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void CreateCycle_CycleThatIsNotAboveZero_Throws(float cycleSeconds)
        {
            DepositDefinition deposit = _colony.CreateDeposit(
                "broken-deposit", _colony.Iron, MiningTestColony.IRON_PER_CYCLE, cycleSeconds);

            Assert.Throws<ArgumentException>(() => _colony.Mining.CreateCycle(deposit));
        }

        [Test]
        public void CreateCycle_CycleShorterThanATick_TakesOneTick()
        {
            DepositDefinition quickDeposit = _colony.CreateDeposit(
                "quick-deposit", _colony.Iron, MiningTestColony.IRON_PER_CYCLE, cycleSeconds: 0.01f);

            MiningCycle cycle = _colony.Mining.CreateCycle(quickDeposit);

            Assert.That(cycle.TicksNeeded, Is.EqualTo(MiningCycle.MIN_CYCLE_TICKS));
        }

        [Test]
        public void Tick_CycleCreatedButNotAdded_DoesNotRun()
        {
            _colony.Mining.CreateCycle(_colony.IronDeposit);

            _colony.Simulation.Step(MiningTestColony.CYCLE_TICKS);

            Assert.That(StoredIron, Is.Zero);
        }

        [Test]
        public void AddCycle_WithoutACycle_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _colony.Mining.AddCycle(null));
        }

        [Test]
        public void AddCycle_Twice_Throws()
        {
            MiningCycle cycle = _colony.AddCycle();

            Assert.Throws<ArgumentException>(() => _colony.Mining.AddCycle(cycle));
        }

        [Test]
        public void RemoveCycle_RunningCycle_StopsItsMining()
        {
            MiningCycle cycle = _colony.AddCycle();
            _colony.Simulation.Step(1);

            _colony.Mining.RemoveCycle(cycle);
            _colony.Simulation.Step(MiningTestColony.CYCLE_TICKS);

            Assert.That(StoredIron, Is.Zero);
        }

        [Test]
        public void RemoveCycle_NotAdded_Throws()
        {
            MiningCycle cycle = _colony.Mining.CreateCycle(_colony.IronDeposit);

            Assert.Throws<ArgumentException>(() => _colony.Mining.RemoveCycle(cycle));
        }

        [Test]
        public void Tick_BeforeTheCycleEnds_AddsNothing()
        {
            _colony.AddCycle();

            _colony.Simulation.Step(MiningTestColony.CYCLE_TICKS - 1);

            Assert.That(StoredIron, Is.Zero);
        }

        [Test]
        public void Tick_WhenTheCycleEnds_AddsTheDepositsAmount()
        {
            _colony.AddCycle();

            _colony.Simulation.Step(MiningTestColony.CYCLE_TICKS);

            Assert.That(StoredIron, Is.EqualTo(MiningTestColony.IRON_PER_CYCLE));
        }

        [Test]
        public void CreateCycle_CycleBetweenTicks_RoundsToTheNearestTick()
        {
            const float CYCLE_OF_TWO_AND_A_BIT_TICKS_SECONDS = 0.24f;
            const int NEAREST_WHOLE_TICKS = 2;
            DepositDefinition deposit = _colony.CreateDeposit(
                "uneven-deposit", _colony.Iron, MiningTestColony.IRON_PER_CYCLE, CYCLE_OF_TWO_AND_A_BIT_TICKS_SECONDS);

            MiningCycle cycle = _colony.Mining.CreateCycle(deposit);

            Assert.That(cycle.TicksNeeded, Is.EqualTo(NEAREST_WHOLE_TICKS));
        }

        [Test]
        public void RemoveCycle_WithoutACycle_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _colony.Mining.RemoveCycle(null));
        }

        [Test]
        public void Tick_ThreeCycles_AddsThreeAmountsWithoutLosingATick()
        {
            _colony.AddCycle();

            _colony.Simulation.Step(3 * MiningTestColony.CYCLE_TICKS);

            Assert.That(StoredIron, Is.EqualTo(3 * MiningTestColony.IRON_PER_CYCLE));
        }

        [Test]
        public void Tick_DepositGivingSeveralUnits_AddsThemTogether()
        {
            _colony.AddCycle(CreateBigDeposit());

            _colony.Simulation.Step(MiningTestColony.CYCLE_TICKS);

            Assert.That(StoredIron, Is.EqualTo(IRON_PER_BIG_CYCLE));
        }

        [Test]
        public void Tick_TwoDrills_BothDeliver()
        {
            _colony.AddCycle();
            _colony.AddCycle();

            _colony.Simulation.Step(MiningTestColony.CYCLE_TICKS);

            Assert.That(StoredIron, Is.EqualTo(2 * MiningTestColony.IRON_PER_CYCLE));
        }

        [Test]
        public void Tick_StorageFull_WaitsWithTheFinishedCycle()
        {
            MiningCycle cycle = _colony.AddCycle();
            _colony.FillIronStorage();

            _colony.Simulation.Step(2 * MiningTestColony.CYCLE_TICKS);

            Assert.That(StoredIron, Is.EqualTo(MiningTestColony.IRON_CAPACITY));
            Assert.That(cycle.TicksDone, Is.EqualTo(cycle.TicksNeeded));
        }

        [Test]
        public void Tick_SpaceAppearsWhileWaiting_DeliversOnTheNextTick()
        {
            _colony.AddCycle();
            _colony.FillIronStorage();
            _colony.Simulation.Step(MiningTestColony.CYCLE_TICKS);

            _colony.Storage.Remove(_colony.Iron, MiningTestColony.IRON_PER_CYCLE);
            _colony.Simulation.Step(1);

            Assert.That(StoredIron, Is.EqualTo(MiningTestColony.IRON_CAPACITY));
        }

        [Test]
        public void Tick_AfterALongWait_DeliversOnlyOneAmount()
        {
            const int IRON_TAKEN = 3;
            _colony.AddCycle();
            _colony.FillIronStorage();
            _colony.Simulation.Step(3 * MiningTestColony.CYCLE_TICKS);

            _colony.Storage.Remove(_colony.Iron, IRON_TAKEN);
            _colony.Simulation.Step(1);

            int expectedIron = MiningTestColony.IRON_CAPACITY - IRON_TAKEN + MiningTestColony.IRON_PER_CYCLE;
            Assert.That(StoredIron, Is.EqualTo(expectedIron));
        }

        [Test]
        public void Tick_AmountLargerThanTheFreeSpace_DeliversNothing()
        {
            _colony.AddCycle(CreateBigDeposit());
            _colony.FillIronStorage();
            _colony.Storage.Remove(_colony.Iron, IRON_PER_BIG_CYCLE - 1);
            int ironBeforeTheCycle = StoredIron;

            _colony.Simulation.Step(MiningTestColony.CYCLE_TICKS);

            Assert.That(StoredIron, Is.EqualTo(ironBeforeTheCycle));
        }

        [Test]
        public void Tick_TwoDrillsAndSpaceForOne_TheOneAddedFirstDelivers()
        {
            MiningCycle olderCycle = _colony.AddCycle();
            MiningCycle newerCycle = _colony.AddCycle();
            _colony.FillIronStorage();
            _colony.Storage.Remove(_colony.Iron, MiningTestColony.IRON_PER_CYCLE);

            _colony.Simulation.Step(MiningTestColony.CYCLE_TICKS);

            Assert.That(olderCycle.TicksDone, Is.Zero);
            Assert.That(newerCycle.TicksDone, Is.EqualTo(newerCycle.TicksNeeded));
        }

        [Test]
        public void IsPaused_WhileTheColonyHasPower_IsFalse()
        {
            Assert.That(_colony.Mining.IsPaused, Is.False);
        }

        [Test]
        public void Tick_WithoutPower_MakesNoProgressButKeepsIt()
        {
            MiningCycle cycle = _colony.AddCycle();
            _colony.AddEnergyUserWithNoReserve();
            _colony.Simulation.Step(PoweredTestColony.TICKS_UNTIL_POWER_IS_CUT);
            int ticksDoneWhenPowerWasCut = cycle.TicksDone;

            _colony.Simulation.Step(2 * MiningTestColony.CYCLE_TICKS);

            Assert.That(_colony.Mining.IsPaused, Is.True);
            Assert.That(ticksDoneWhenPowerWasCut, Is.GreaterThan(0));
            Assert.That(cycle.TicksDone, Is.EqualTo(ticksDoneWhenPowerWasCut));
            Assert.That(StoredIron, Is.Zero);
        }

        [Test]
        public void Tick_PowerReturns_ContinuesWhereItStopped()
        {
            MiningCycle cycle = _colony.AddCycle();
            BuildingDefinition energyUser = _colony.AddEnergyUserWithNoReserve();
            _colony.Simulation.Step(PoweredTestColony.TICKS_UNTIL_POWER_IS_CUT);
            int ticksDoneWhenPowerWasCut = cycle.TicksDone;

            _colony.Power.RemoveBuilding(energyUser);
            _colony.Simulation.Step(1);

            Assert.That(_colony.Mining.IsPaused, Is.False);
            Assert.That(cycle.TicksDone, Is.EqualTo(ticksDoneWhenPowerWasCut + 1));
        }

        [Test]
        public void CaptureState_MidCycle_HoldsTheTicks()
        {
            const int TICKS_RUN = 20;
            MiningCycle cycle = _colony.AddCycle();
            _colony.Simulation.Step(TICKS_RUN);

            MiningCycleState state = cycle.CaptureState();

            Assert.That(state.TicksDone, Is.EqualTo(TICKS_RUN));
            Assert.That(state.TicksNeeded, Is.EqualTo(MiningTestColony.CYCLE_TICKS));
        }

        [Test]
        public void Restore_SavedProgress_DeliversAfterTheTicksLeft()
        {
            const int SAVED_TICKS_DONE = 30;
            MiningCycle cycle = _colony.AddCycle();
            cycle.Restore(new MiningCycleState(SAVED_TICKS_DONE, MiningTestColony.CYCLE_TICKS));
            int ticksLeft = MiningTestColony.CYCLE_TICKS - SAVED_TICKS_DONE;

            _colony.Simulation.Step(ticksLeft - 1);
            int ironOneTickEarly = StoredIron;
            _colony.Simulation.Step(1);

            Assert.That(ironOneTickEarly, Is.Zero);
            Assert.That(StoredIron, Is.EqualTo(MiningTestColony.IRON_PER_CYCLE));
        }

        [Test]
        public void Restore_CycleThatWaitedForSpace_DeliversOnTheNextTick()
        {
            MiningCycle cycle = _colony.AddCycle();
            cycle.Restore(new MiningCycleState(MiningTestColony.CYCLE_TICKS, MiningTestColony.CYCLE_TICKS));

            _colony.Simulation.Step(1);

            Assert.That(StoredIron, Is.EqualTo(MiningTestColony.IRON_PER_CYCLE));
        }

        [Test]
        public void Restore_CycleSavedWithAnotherLength_FinishesAsSavedThenFollowsTheDeposit()
        {
            const int SAVED_TICKS_NEEDED = 20;
            MiningCycle cycle = _colony.AddCycle();
            cycle.Restore(new MiningCycleState(0, SAVED_TICKS_NEEDED));

            _colony.Simulation.Step(SAVED_TICKS_NEEDED);

            Assert.That(StoredIron, Is.EqualTo(MiningTestColony.IRON_PER_CYCLE));
            Assert.That(cycle.TicksNeeded, Is.EqualTo(MiningTestColony.CYCLE_TICKS));
        }

        [Test]
        public void Restore_WithoutAState_Throws()
        {
            MiningCycle cycle = _colony.AddCycle();

            Assert.Throws<ArgumentNullException>(() => cycle.Restore(null));
        }

        [TestCase(-1, MiningTestColony.CYCLE_TICKS)]
        [TestCase(MiningTestColony.CYCLE_TICKS + 1, MiningTestColony.CYCLE_TICKS)]
        [TestCase(0, 0)]
        [TestCase(0, -5)]
        public void Restore_TicksThatAreNotPossible_ThrowsAndChangesNothing(int ticksDone, int ticksNeeded)
        {
            const int TICKS_RUN = 7;
            MiningCycle cycle = _colony.AddCycle();
            _colony.Simulation.Step(TICKS_RUN);

            Assert.Throws<ArgumentException>(() => cycle.Restore(new MiningCycleState(ticksDone, ticksNeeded)));
            Assert.That(cycle.TicksDone, Is.EqualTo(TICKS_RUN));
            Assert.That(cycle.TicksNeeded, Is.EqualTo(MiningTestColony.CYCLE_TICKS));
        }

        private DepositDefinition CreateBigDeposit()
        {
            return _colony.CreateDeposit("big-iron-deposit", _colony.Iron, IRON_PER_BIG_CYCLE, MiningTestColony.CYCLE_SECONDS);
        }
    }
}
