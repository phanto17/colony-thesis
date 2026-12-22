using System;
using Colony.Data;
using Colony.Economy;
using NUnit.Framework;

namespace Colony.Tests.Economy
{
    /// <summary>
    /// What the production system adds on top of one queue: power, several factories, and
    /// starting and stopping queues. Run through <see cref="Colony.Core.Simulation.Step"/>.
    /// </summary>
    public sealed class ProductionSystemTests
    {
        private const int STARTING_IRON = 50;
        private const int ONE_SLOT = 1;

        private ProductionTestColony _colony;

        [SetUp]
        public void CreateColony()
        {
            _colony = new ProductionTestColony(STARTING_IRON);
        }

        [TearDown]
        public void DestroyColony()
        {
            _colony.DestroyAll();
        }

        private int StoredSteel => _colony.Storage.GetAmount(_colony.Steel);

        [Test]
        public void Constructor_WithoutStorage_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => new ProductionSystem(null, _colony.Power, ProductionTestColony.TICK_SECONDS));
        }

        [Test]
        public void Constructor_WithoutAPowerSystem_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => new ProductionSystem(_colony.Storage, null, ProductionTestColony.TICK_SECONDS));
        }

        [TestCase(0.0)]
        [TestCase(-0.1)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void Constructor_WithATickThatIsNotPositive_Throws(double tickSeconds)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new ProductionSystem(_colony.Storage, _colony.Power, tickSeconds));
        }

        [TestCase(1)]
        [TestCase(2)]
        public void CreateQueue_WithSlots_HasThatManyIdleSlots(int slotCount)
        {
            ProductionQueue queue = _colony.Production.CreateQueue(slotCount);

            Assert.That(queue.Slots.Count, Is.EqualTo(slotCount));
            Assert.That(queue.Slots[0].Status, Is.EqualTo(ProductionSlotStatus.Idle));
        }

        [Test]
        public void CreateQueue_WithNoSlots_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _colony.Production.CreateQueue(0));
        }

        [Test]
        public void Tick_QueueCreatedButNotAdded_DoesNotRun()
        {
            ProductionQueue queue = _colony.Production.CreateQueue(ONE_SLOT);
            queue.AddOrder(_colony.SteelRecipe, 1);

            _colony.Simulation.Step(ProductionTestColony.STEEL_TICKS);

            Assert.That(StoredSteel, Is.Zero);
        }

        [Test]
        public void AddQueue_Twice_Throws()
        {
            ProductionQueue queue = _colony.AddQueue(ONE_SLOT);

            Assert.Throws<ArgumentException>(() => _colony.Production.AddQueue(queue));
        }

        [Test]
        public void RemoveQueue_RunningQueue_StopsItsProduction()
        {
            ProductionQueue queue = _colony.AddQueue(ONE_SLOT);
            queue.AddOrder(_colony.SteelRecipe, 1);
            _colony.Simulation.Step(1);

            _colony.Production.RemoveQueue(queue);
            _colony.Simulation.Step(ProductionTestColony.STEEL_TICKS);

            Assert.That(StoredSteel, Is.Zero);
        }

        [Test]
        public void AddQueue_WithoutAQueue_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _colony.Production.AddQueue(null));
        }

        [Test]
        public void RemoveQueue_WithoutAQueue_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _colony.Production.RemoveQueue(null));
        }

        [Test]
        public void RemoveQueue_NotAdded_Throws()
        {
            ProductionQueue queue = _colony.Production.CreateQueue(ONE_SLOT);

            Assert.Throws<ArgumentException>(() => _colony.Production.RemoveQueue(queue));
        }

        [Test]
        public void IsPaused_WhileTheColonyHasPower_IsFalse()
        {
            Assert.That(_colony.Production.IsPaused, Is.False);
        }

        [Test]
        public void Tick_WithoutPower_MakesNoProgressButKeepsIt()
        {
            ProductionQueue queue = _colony.AddQueue(ONE_SLOT);
            queue.AddOrder(_colony.SteelRecipe, 1);
            _colony.AddEnergyUserWithNoReserve();
            _colony.Simulation.Step(PoweredTestColony.TICKS_UNTIL_POWER_IS_CUT);
            int ticksDoneWhenPowerWasCut = queue.Slots[0].TicksDone;

            _colony.Simulation.Step(2 * ProductionTestColony.STEEL_TICKS);

            Assert.That(_colony.Production.IsPaused, Is.True);
            Assert.That(ticksDoneWhenPowerWasCut, Is.GreaterThan(0));
            Assert.That(queue.Slots[0].TicksDone, Is.EqualTo(ticksDoneWhenPowerWasCut));
            Assert.That(StoredSteel, Is.Zero);
        }

        [Test]
        public void Tick_WithoutPower_StartsNothing()
        {
            _colony.AddEnergyUserWithNoReserve();
            _colony.Simulation.Step(PoweredTestColony.TICKS_UNTIL_POWER_IS_CUT);
            ProductionQueue queue = _colony.AddQueue(ONE_SLOT);
            queue.AddOrder(_colony.SteelRecipe, 1);

            _colony.Simulation.Step(1);

            Assert.That(queue.Slots[0].Status, Is.EqualTo(ProductionSlotStatus.Idle));
            Assert.That(_colony.Storage.GetAmount(_colony.Iron), Is.EqualTo(STARTING_IRON));
        }

        [Test]
        public void Tick_PowerReturns_ContinuesWhereItStopped()
        {
            ProductionQueue queue = _colony.AddQueue(ONE_SLOT);
            queue.AddOrder(_colony.SteelRecipe, 1);
            BuildingDefinition energyUser = _colony.AddEnergyUserWithNoReserve();
            _colony.Simulation.Step(PoweredTestColony.TICKS_UNTIL_POWER_IS_CUT);
            int ticksDoneWhenPowerWasCut = queue.Slots[0].TicksDone;

            _colony.Power.RemoveBuilding(energyUser);
            _colony.Simulation.Step(1);

            Assert.That(_colony.Production.IsPaused, Is.False);
            Assert.That(queue.Slots[0].TicksDone, Is.EqualTo(ticksDoneWhenPowerWasCut + 1));
        }

        [Test]
        public void Tick_TwoFactoriesShortOfMaterials_TheOneAddedFirstGetsThem()
        {
            _colony.Storage.Remove(_colony.Iron, STARTING_IRON - ProductionTestColony.IRON_PER_STEEL);
            ProductionQueue olderQueue = _colony.AddQueue(ONE_SLOT);
            ProductionQueue newerQueue = _colony.AddQueue(ONE_SLOT);
            newerQueue.AddOrder(_colony.SteelRecipe, 1);
            olderQueue.AddOrder(_colony.SteelRecipe, 1);

            _colony.Simulation.Step(1);

            Assert.That(olderQueue.Slots[0].Status, Is.EqualTo(ProductionSlotStatus.Working));
            Assert.That(newerQueue.Slots[0].Status, Is.EqualTo(ProductionSlotStatus.Idle));
            Assert.That(newerQueue.IsWaitingForMaterials, Is.True);
        }
    }
}
