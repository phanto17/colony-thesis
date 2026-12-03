using System;
using Colony.Data;
using Colony.Economy;
using NUnit.Framework;

namespace Colony.Tests.Economy
{
    /// <summary>
    /// The rules of one factory's queue, run through <see cref="Colony.Core.Simulation.Step"/>.
    /// The Steel recipe takes 2 Iron and makes 1 Steel in 100 ticks.
    /// </summary>
    public sealed class ProductionQueueTests
    {
        private const int STARTING_IRON = 50;
        private const int ONE_SLOT = 1;
        private const int TWO_SLOTS = 2;

        private ProductionTestColony _colony;
        private ProductionQueue _queue;

        [SetUp]
        public void CreateColonyWithOneFactory()
        {
            _colony = new ProductionTestColony(STARTING_IRON);
            _queue = _colony.AddQueue(ONE_SLOT);
        }

        [TearDown]
        public void DestroyColony()
        {
            _colony.DestroyAll();
        }

        private int StoredIron => _colony.Storage.GetAmount(_colony.Iron);

        private int StoredSteel => _colony.Storage.GetAmount(_colony.Steel);

        private ProductionSlot FirstSlot => _queue.Slots[0];

        // Adding orders

        [Test]
        public void AddOrder_TakesNothingFromStorageYet()
        {
            _queue.AddOrder(_colony.SteelRecipe, 3);

            Assert.That(StoredIron, Is.EqualTo(STARTING_IRON));
            Assert.That(_queue.Orders, Has.Count.EqualTo(1));
            Assert.That(_queue.Orders[0].ItemsLeftToStart, Is.EqualTo(3));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void AddOrder_ForFewerThanOneItem_Throws(int itemCount)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _queue.AddOrder(_colony.SteelRecipe, itemCount));
        }

        [Test]
        public void AddOrder_WithoutARecipe_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _queue.AddOrder(null, 1));
        }

        [TestCase(0f)]
        [TestCase(float.NaN)]
        public void AddOrder_WithARecipeOfNoValidDuration_Throws(float durationSeconds)
        {
            RecipeDefinition brokenRecipe = _colony.CreateRecipe("broken", 1, durationSeconds);

            Assert.Throws<ArgumentException>(() => _queue.AddOrder(brokenRecipe, 1));
        }

        // Making items

        [Test]
        public void Tick_FirstTickAfterAnOrder_TakesTheInputsOfOneItem()
        {
            _queue.AddOrder(_colony.SteelRecipe, 3);

            _colony.Simulation.Step(1);

            Assert.That(StoredIron, Is.EqualTo(STARTING_IRON - ProductionTestColony.IRON_PER_STEEL));
            Assert.That(FirstSlot.Status, Is.EqualTo(ProductionSlotStatus.Working));
            Assert.That(_queue.Orders[0].ItemsLeftToStart, Is.EqualTo(2));
        }

        [Test]
        public void Tick_OneTickBeforeTheItemIsDone_StoresNoOutputYet()
        {
            _queue.AddOrder(_colony.SteelRecipe, 1);

            _colony.Simulation.Step(ProductionTestColony.STEEL_TICKS - 1);

            Assert.That(StoredSteel, Is.Zero);
            Assert.That(FirstSlot.TicksDone, Is.EqualTo(ProductionTestColony.STEEL_TICKS - 1));
        }

        [Test]
        public void Tick_WhenTheItemIsDone_StoresItsOutputAndFreesTheSlot()
        {
            _queue.AddOrder(_colony.SteelRecipe, 1);

            _colony.Simulation.Step(ProductionTestColony.STEEL_TICKS);

            Assert.That(StoredSteel, Is.EqualTo(1));
            Assert.That(FirstSlot.Status, Is.EqualTo(ProductionSlotStatus.Idle));
            Assert.That(_queue.Orders, Is.Empty);
        }

        [Test]
        public void Tick_OrderOfThree_MakesOneItemEveryHundredTicks()
        {
            _queue.AddOrder(_colony.SteelRecipe, 3);

            _colony.Simulation.Step(2 * ProductionTestColony.STEEL_TICKS);
            int steelAfterTwoItems = StoredSteel;
            _colony.Simulation.Step(ProductionTestColony.STEEL_TICKS);

            Assert.That(steelAfterTwoItems, Is.EqualTo(2));
            Assert.That(StoredSteel, Is.EqualTo(3));
            Assert.That(StoredIron, Is.EqualTo(STARTING_IRON - (3 * ProductionTestColony.IRON_PER_STEEL)));
        }

        [Test]
        public void Tick_TwoSlots_MakeTwoItemsAtTheSameTime()
        {
            ProductionQueue levelTwoQueue = _colony.AddQueue(TWO_SLOTS);
            levelTwoQueue.AddOrder(_colony.SteelRecipe, 2);

            _colony.Simulation.Step(ProductionTestColony.STEEL_TICKS);

            Assert.That(StoredSteel, Is.EqualTo(2));
        }

        [Test]
        public void Tick_OrdersOfTwoRecipes_AreMadeInTheOrderAdded()
        {
            RecipeDefinition cheapSteel = _colony.CreateRecipe("cheap-steel", ironNeeded: 1, durationSeconds: 10f);
            _queue.AddOrder(_colony.SteelRecipe, 1);
            _queue.AddOrder(cheapSteel, 1);

            _colony.Simulation.Step(1);

            Assert.That(FirstSlot.Recipe, Is.SameAs(_colony.SteelRecipe));
            Assert.That(_queue.Orders[0].Recipe, Is.SameAs(cheapSteel));
        }

        // Item length in ticks

        [Test]
        public void Tick_RecipeShorterThanOneTick_TakesOneTick()
        {
            _queue.AddOrder(_colony.CreateRecipe("instant", 1, durationSeconds: 0.01f), 1);

            _colony.Simulation.Step(1);

            Assert.That(StoredSteel, Is.EqualTo(1));
        }

        [Test]
        public void Tick_DurationBetweenTicks_RoundsToTheNearestTick()
        {
            _queue.AddOrder(_colony.CreateRecipe("quick", 1, durationSeconds: 0.26f), 1);

            _colony.Simulation.Step(2);
            int steelAfterTwoTicks = StoredSteel;
            _colony.Simulation.Step(1);

            Assert.That(steelAfterTwoTicks, Is.Zero);
            Assert.That(StoredSteel, Is.EqualTo(1));
        }

        // Missing materials

        [Test]
        public void Tick_InputsMissing_TakesNothingAndWaitsForMaterials()
        {
            RecipeDefinition expensiveSteel = _colony.CreateRecipe("expensive", STARTING_IRON + 1, 10f);
            _queue.AddOrder(expensiveSteel, 1);

            _colony.Simulation.Step(1);

            Assert.That(StoredIron, Is.EqualTo(STARTING_IRON));
            Assert.That(FirstSlot.Status, Is.EqualTo(ProductionSlotStatus.Idle));
            Assert.That(_queue.IsWaitingForMaterials, Is.True);
        }

        [Test]
        public void Tick_FirstOrderShortOfInputs_LaterOrderDoesNotJumpAhead()
        {
            RecipeDefinition expensiveSteel = _colony.CreateRecipe("expensive", STARTING_IRON + 1, 10f);
            _queue.AddOrder(expensiveSteel, 1);
            _queue.AddOrder(_colony.SteelRecipe, 1);

            _colony.Simulation.Step(ProductionTestColony.STEEL_TICKS);

            Assert.That(StoredSteel, Is.Zero);
            Assert.That(StoredIron, Is.EqualTo(STARTING_IRON));
        }

        [Test]
        public void Tick_InputsArriveLater_StartsTheItem()
        {
            RecipeDefinition expensiveSteel = _colony.CreateRecipe("expensive", STARTING_IRON + 1, 10f);
            _queue.AddOrder(expensiveSteel, 1);
            _colony.Simulation.Step(1);

            _colony.Storage.Add(_colony.Iron, 1);
            _colony.Simulation.Step(1);

            Assert.That(StoredIron, Is.Zero);
            Assert.That(FirstSlot.Status, Is.EqualTo(ProductionSlotStatus.Working));
            Assert.That(_queue.IsWaitingForMaterials, Is.False);
        }

        [Test]
        public void Tick_NoOrders_IsNotWaitingForMaterials()
        {
            _colony.Simulation.Step(1);

            Assert.That(_queue.IsWaitingForMaterials, Is.False);
        }

        // Full storage

        [Test]
        public void Tick_OutputDoesNotFit_KeepsTheItemWaitingForSpace()
        {
            _colony.Storage.Add(_colony.Steel, ProductionTestColony.STEEL_CAPACITY);
            _queue.AddOrder(_colony.SteelRecipe, 2);

            _colony.Simulation.Step(3 * ProductionTestColony.STEEL_TICKS);

            Assert.That(FirstSlot.Status, Is.EqualTo(ProductionSlotStatus.WaitingForSpace));
            Assert.That(StoredSteel, Is.EqualTo(ProductionTestColony.STEEL_CAPACITY));
            Assert.That(StoredIron, Is.EqualTo(STARTING_IRON - ProductionTestColony.IRON_PER_STEEL));
        }

        [Test]
        public void Tick_SpaceFreesUp_DeliversAndStartsTheNextItemOnTheSameTick()
        {
            _colony.Storage.Add(_colony.Steel, ProductionTestColony.STEEL_CAPACITY);
            _queue.AddOrder(_colony.SteelRecipe, 2);
            _colony.Simulation.Step(2 * ProductionTestColony.STEEL_TICKS);

            _colony.Storage.Remove(_colony.Steel, 1);
            _colony.Simulation.Step(1);

            Assert.That(StoredSteel, Is.EqualTo(ProductionTestColony.STEEL_CAPACITY));
            Assert.That(FirstSlot.Status, Is.EqualTo(ProductionSlotStatus.Working));
            Assert.That(StoredIron, Is.EqualTo(STARTING_IRON - (2 * ProductionTestColony.IRON_PER_STEEL)));
        }

        // Cancelling

        [Test]
        public void CancelOrder_RemovesItsUnstartedItemsButTheStartedOneFinishes()
        {
            _queue.AddOrder(_colony.SteelRecipe, 3);
            _colony.Simulation.Step(1);

            _queue.CancelOrder(_queue.Orders[0]);
            _colony.Simulation.Step(2 * ProductionTestColony.STEEL_TICKS);

            Assert.That(_queue.Orders, Is.Empty);
            Assert.That(StoredSteel, Is.EqualTo(1));
            Assert.That(StoredIron, Is.EqualTo(STARTING_IRON - ProductionTestColony.IRON_PER_STEEL));
        }

        [Test]
        public void CancelOrder_NotInTheQueue_Throws()
        {
            ProductionQueue otherQueue = _colony.AddQueue(ONE_SLOT);
            otherQueue.AddOrder(_colony.SteelRecipe, 1);

            Assert.Throws<ArgumentException>(() => _queue.CancelOrder(otherQueue.Orders[0]));
        }

        [Test]
        public void CancelOrder_WithoutAnOrder_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _queue.CancelOrder(null));
        }

        // Saving

        [Test]
        public void Restore_FromACapturedState_ContinuesExactlyWhereItStopped()
        {
            _queue.AddOrder(_colony.SteelRecipe, 2);
            _colony.Simulation.Step(ProductionTestColony.STEEL_TICKS / 2);
            ProductionQueueState savedState = _queue.CaptureState();
            ProductionQueue restoredQueue = _colony.Production.CreateQueue(ONE_SLOT);

            restoredQueue.Restore(savedState);

            Assert.That(restoredQueue.Slots[0].Recipe, Is.SameAs(_colony.SteelRecipe));
            Assert.That(restoredQueue.Slots[0].TicksDone, Is.EqualTo(ProductionTestColony.STEEL_TICKS / 2));
            Assert.That(restoredQueue.Slots[0].TicksNeeded, Is.EqualTo(ProductionTestColony.STEEL_TICKS));
            Assert.That(restoredQueue.Orders, Has.Count.EqualTo(1));
            Assert.That(restoredQueue.Orders[0].ItemsLeftToStart, Is.EqualTo(1));
        }

        [Test]
        public void Restore_WithADifferentNumberOfSlots_ThrowsAndChangesNothing()
        {
            _queue.AddOrder(_colony.SteelRecipe, 1);
            ProductionQueueState twoSlotState = new ProductionQueueState(
                Array.Empty<ProductionOrderState>(),
                new[] { new ProductionSlotState(null, 0, 0), new ProductionSlotState(null, 0, 0) });

            Assert.Throws<ArgumentException>(() => _queue.Restore(twoSlotState));
            Assert.That(_queue.Orders, Has.Count.EqualTo(1));
        }

        [TestCase(0)]
        [TestCase(-2)]
        public void Restore_WithAnOrderOfFewerThanOneItem_Throws(int itemsLeft)
        {
            ProductionQueueState state = CreateOneSlotState(
                new ProductionOrderState(_colony.SteelRecipe, itemsLeft),
                new ProductionSlotState(null, 0, 0));

            Assert.Throws<ArgumentException>(() => _queue.Restore(state));
        }

        [Test]
        public void Restore_WithAnOrderWithoutARecipe_Throws()
        {
            ProductionQueueState state = CreateOneSlotState(
                new ProductionOrderState(null, 1),
                new ProductionSlotState(null, 0, 0));

            Assert.Throws<ArgumentException>(() => _queue.Restore(state));
        }

        [TestCase(101, 100)]
        [TestCase(-1, 100)]
        [TestCase(0, 0)]
        public void Restore_WithImpossibleTicksInAWorkingSlot_Throws(int ticksDone, int ticksNeeded)
        {
            ProductionQueueState state = CreateOneSlotState(
                null,
                new ProductionSlotState(_colony.SteelRecipe, ticksDone, ticksNeeded));

            Assert.Throws<ArgumentException>(() => _queue.Restore(state));
        }

        [Test]
        public void Restore_WithTicksInAnIdleSlot_Throws()
        {
            ProductionQueueState state = CreateOneSlotState(null, new ProductionSlotState(null, 5, 100));

            Assert.Throws<ArgumentException>(() => _queue.Restore(state));
        }

        [Test]
        public void Restore_WithASlotWaitingForSpace_KeepsItWaiting()
        {
            ProductionQueueState state = CreateOneSlotState(
                null,
                new ProductionSlotState(_colony.SteelRecipe, ProductionTestColony.STEEL_TICKS, ProductionTestColony.STEEL_TICKS));

            _queue.Restore(state);

            Assert.That(FirstSlot.Status, Is.EqualTo(ProductionSlotStatus.WaitingForSpace));
        }

        private static ProductionQueueState CreateOneSlotState(ProductionOrderState? order, ProductionSlotState slot)
        {
            ProductionOrderState[] orderArray = order.HasValue
                ? new[] { order.Value }
                : Array.Empty<ProductionOrderState>();
            return new ProductionQueueState(orderArray, new[] { slot });
        }
    }
}
