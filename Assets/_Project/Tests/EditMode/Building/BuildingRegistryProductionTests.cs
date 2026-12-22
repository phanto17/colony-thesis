using System;
using Colony.Building;
using Colony.Core;
using Colony.Data;
using Colony.Economy;
using NUnit.Framework;

namespace Colony.Tests.Building
{
    /// <summary>
    /// Factories in the building registry: each gets a production queue with the slots of its
    /// level, the queue runs while the factory stands, and level and queue are saved with it.
    /// The Steel recipe takes 2 Iron and makes 1 Steel in 100 ticks.
    /// </summary>
    public sealed class BuildingRegistryProductionTests
    {
        private const int STORAGE_CAPACITY = 100;
        private const int STARTING_IRON = 50;
        private const int IRON_PER_STEEL = 2;
        private const int STEEL_TICKS = 100;
        private const float STEEL_SECONDS = (float)(STEEL_TICKS * Simulation.DEFAULT_TICK_SECONDS);
        private const int UPGRADE_IRON = 10;
        private const string FACTORY_ID = "factory";

        private static readonly GridCell FACTORY_CELL = new GridCell(0, 0);
        private static readonly GridCell OTHER_CELL = new GridCell(5, 5);

        private readonly TestObjectTracker _tracker = new TestObjectTracker();

        private ResourceDefinition _iron;
        private ResourceDefinition _steel;
        private RecipeDefinition _steelRecipe;
        private BuildingDefinition _factory;
        private BuildingDefinition _house;
        private Simulation _simulation;
        private GlobalStorage _storage;
        private ProductionSystem _production;
        private BuildingRegistry _registry;

        [SetUp]
        public void CreateColony()
        {
            _iron = _tracker.Track(ResourceDefinition.CreateForTests("iron", ResourceCategory.Item));
            _steel = _tracker.Track(ResourceDefinition.CreateForTests("steel", ResourceCategory.Item));
            ResourceDefinition energy = _tracker.Track(ResourceDefinition.CreateForTests("energy", ResourceCategory.Energy));
            _steelRecipe = _tracker.Track(RecipeDefinition.CreateForTests(
                "steel",
                new[] { new ResourceAmount(_iron, IRON_PER_STEEL) },
                new[] { new ResourceAmount(_steel, 1) },
                STEEL_SECONDS));
            _factory = _tracker.Track(BuildingDefinition.CreateForTests(FACTORY_ID, footprintColumns: 2, footprintRows: 2));
            _factory.SetUpgradeForTests(BuildingDefinition.MAX_LEVEL, new[] { new ResourceAmount(_iron, UPGRADE_IRON) });
            _factory.SetProductionSlotsForTests(slotsAtLevelOne: 1, slotsAtLevelTwo: 2);
            _house = _tracker.Track(BuildingDefinition.CreateForTests("house", footprintColumns: 1, footprintRows: 1));

            ResourceAmount[] capacityArray =
            {
                new ResourceAmount(_iron, STORAGE_CAPACITY),
                new ResourceAmount(_steel, STORAGE_CAPACITY),
                new ResourceAmount(energy, STORAGE_CAPACITY),
            };
            BuildingTestColony colony = new BuildingTestColony(
                _tracker, capacityArray, energy, BuildingTestColony.CreatePlainGround());
            _simulation = colony.Simulation;
            _storage = colony.Storage;
            _storage.Add(_iron, STARTING_IRON);
            _production = colony.Production;
            _registry = colony.Registry;
        }

        [TearDown]
        public void DestroyCreatedObjects()
        {
            _tracker.DestroyAll();
        }

        private int StoredSteel => _storage.GetAmount(_steel);

        [Test]
        public void TryPlace_Factory_GivesItLevelOneAndAnEmptyQueueWithOneSlot()
        {
            PlacedBuilding factory = PlaceFactory();

            Assert.That(factory.Level, Is.EqualTo(BuildingDefinition.MIN_LEVEL));
            Assert.That(factory.ProductionQueue, Is.Not.Null);
            Assert.That(factory.ProductionQueue.Slots.Count, Is.EqualTo(1));
            Assert.That(factory.ProductionQueue.Orders, Is.Empty);
        }

        [Test]
        public void TryPlace_BuildingThatMakesNothing_HasNoQueue()
        {
            _registry.TryPlace(_house, OTHER_CELL);

            Assert.That(_registry.PlacedBuildings[0].ProductionQueue, Is.Null);
        }

        [Test]
        public void TryPlace_Factory_ItsQueueRuns()
        {
            PlacedBuilding factory = PlaceFactory();
            factory.ProductionQueue.AddOrder(_steelRecipe, 1);

            _simulation.Step(STEEL_TICKS);

            Assert.That(StoredSteel, Is.EqualTo(1));
        }

        [Test]
        public void Remove_Factory_StopsItsQueue()
        {
            PlacedBuilding factory = PlaceFactory();
            factory.ProductionQueue.AddOrder(_steelRecipe, 1);
            _simulation.Step(1);

            _registry.Remove(factory);
            _simulation.Step(STEEL_TICKS);

            Assert.That(StoredSteel, Is.Zero);
            Assert.That(_storage.GetAmount(_iron), Is.EqualTo(STARTING_IRON - IRON_PER_STEEL));
        }

        [Test]
        public void CaptureState_Factory_SavesItsLevelAndQueue()
        {
            PlacedBuilding factory = PlaceFactory();
            factory.ProductionQueue.AddOrder(_steelRecipe, 3);
            _simulation.Step(1);

            PlacedBuildingState savedFactory = _registry.CaptureState().PlacedBuildings[0];

            Assert.That(savedFactory.Level, Is.EqualTo(BuildingDefinition.MIN_LEVEL));
            Assert.That(savedFactory.ProductionQueue.Orders[0].ItemsLeftToStart, Is.EqualTo(2));
            Assert.That(savedFactory.ProductionQueue.Slots[0].TicksDone, Is.EqualTo(1));
        }

        [Test]
        public void CaptureState_BuildingThatMakesNothing_SavesNoQueue()
        {
            _registry.TryPlace(_house, OTHER_CELL);

            Assert.That(_registry.CaptureState().PlacedBuildings[0].ProductionQueue, Is.Null);
        }

        [Test]
        public void Restore_SavedFactory_PutsBackItsQueueAndItRuns()
        {
            PlacedBuilding factory = PlaceFactory();
            factory.ProductionQueue.AddOrder(_steelRecipe, 1);
            _simulation.Step(STEEL_TICKS / 2);
            BuildingRegistryState savedState = _registry.CaptureState();

            _registry.Restore(savedState);
            _simulation.Step(STEEL_TICKS / 2);

            Assert.That(_registry.PlacedBuildings[0], Is.Not.SameAs(factory));
            Assert.That(StoredSteel, Is.EqualTo(1));
        }

        [Test]
        public void Restore_ReplacedFactory_ItsOldQueueNoLongerRuns()
        {
            PlacedBuilding oldFactory = PlaceFactory();
            oldFactory.ProductionQueue.AddOrder(_steelRecipe, 1);
            _simulation.Step(1);

            _registry.Restore(new BuildingRegistryState(Array.Empty<PlacedBuildingState>()));
            _simulation.Step(STEEL_TICKS);

            Assert.That(StoredSteel, Is.Zero);
        }

        [Test]
        public void Restore_FactoryAtLevelTwo_HasTwoSlots()
        {
            ProductionQueueState twoIdleSlots = CreateIdleQueueState(slotCount: 2);

            _registry.Restore(BuildingTestColony.CreateState(new PlacedBuildingState(_factory, FACTORY_CELL, BuildingDefinition.MAX_LEVEL, twoIdleSlots)));

            Assert.That(_registry.PlacedBuildings[0].Level, Is.EqualTo(BuildingDefinition.MAX_LEVEL));
            Assert.That(_registry.PlacedBuildings[0].ProductionQueue.Slots.Count, Is.EqualTo(2));
        }

        [TestCase(BuildingDefinition.MIN_LEVEL - 1)]
        [TestCase(BuildingDefinition.MAX_LEVEL + 1)]
        public void Restore_FactoryAtALevelItDoesNotHave_ThrowsAndChangesNothing(int level)
        {
            _registry.TryPlace(_house, OTHER_CELL);
            BuildingRegistryState state = BuildingTestColony.CreateState(
                new PlacedBuildingState(_factory, FACTORY_CELL, level, CreateIdleQueueState(slotCount: 1)));

            Assert.Throws<ArgumentException>(() => _registry.Restore(state));
            AssertOnlyTheHouseStands();
        }

        [Test]
        public void Restore_BuildingWithoutUpgradesAtLevelTwo_Throws()
        {
            BuildingRegistryState state = BuildingTestColony.CreateState(
                new PlacedBuildingState(_house, OTHER_CELL, BuildingDefinition.MAX_LEVEL));

            Assert.Throws<ArgumentException>(() => _registry.Restore(state));
        }

        [Test]
        public void Restore_FactoryWithoutASavedQueue_ThrowsAndChangesNothing()
        {
            _registry.TryPlace(_house, OTHER_CELL);
            BuildingRegistryState state = BuildingTestColony.CreateState(new PlacedBuildingState(_factory, FACTORY_CELL));

            Assert.Throws<ArgumentException>(() => _registry.Restore(state));
            AssertOnlyTheHouseStands();
        }

        [Test]
        public void Restore_BuildingThatMakesNothingWithASavedQueue_Throws()
        {
            BuildingRegistryState state = BuildingTestColony.CreateState(new PlacedBuildingState(
                _house, OTHER_CELL, BuildingDefinition.MIN_LEVEL, CreateIdleQueueState(slotCount: 1)));

            Assert.Throws<ArgumentException>(() => _registry.Restore(state));
        }

        [Test]
        public void Restore_FactoryWithABrokenQueue_ThrowsAndChangesNothing()
        {
            _registry.TryPlace(_house, OTHER_CELL);
            BuildingRegistryState state = BuildingTestColony.CreateState(new PlacedBuildingState(
                _factory, FACTORY_CELL, BuildingDefinition.MIN_LEVEL, CreateIdleQueueState(slotCount: 2)));

            ArgumentException exception = Assert.Throws<ArgumentException>(() => _registry.Restore(state));
            Assert.That(exception.Message, Does.Contain($"Saved building 1 ('{FACTORY_ID}')"));
            AssertOnlyTheHouseStands();
        }

        [Test]
        public void PlacedBuildingConstructor_FactoryWithoutAQueue_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => new PlacedBuilding(_factory, new GridArea(FACTORY_CELL, 2, 2)));
        }

        [Test]
        public void PlacedBuildingConstructor_QueueWithTheWrongNumberOfSlots_Throws()
        {
            ProductionQueue twoSlotQueue = CreateQueue(slotCount: 2);

            Assert.Throws<ArgumentException>(
                () => new PlacedBuilding(_factory, new GridArea(FACTORY_CELL, 2, 2), BuildingDefinition.MIN_LEVEL, twoSlotQueue));
        }

        [Test]
        public void PlacedBuildingConstructor_BuildingThatMakesNothingWithAQueue_Throws()
        {
            ProductionQueue queue = CreateQueue(slotCount: 1);

            Assert.Throws<ArgumentException>(
                () => new PlacedBuilding(_house, new GridArea(OTHER_CELL, 1, 1), BuildingDefinition.MIN_LEVEL, queue));
        }

        [Test]
        public void PlacedBuildingConstructor_AtALevelAboveItsMaximum_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new PlacedBuilding(_house, new GridArea(OTHER_CELL, 1, 1), BuildingDefinition.MAX_LEVEL));
        }

        private static ProductionQueueState CreateIdleQueueState(int slotCount)
        {
            ProductionSlotState[] slotArray = new ProductionSlotState[slotCount];
            return new ProductionQueueState(Array.Empty<ProductionOrderState>(), slotArray);
        }

        // Created but never added, so it does not run.
        private ProductionQueue CreateQueue(int slotCount)
        {
            return _production.CreateQueue(slotCount);
        }

        private PlacedBuilding PlaceFactory()
        {
            Assert.That(_registry.TryPlace(_factory, FACTORY_CELL), Is.True);
            return _registry.PlacedBuildings[_registry.PlacedBuildings.Count - 1];
        }

        private void AssertOnlyTheHouseStands()
        {
            Assert.That(_registry.PlacedBuildings, Has.Count.EqualTo(1));
            Assert.That(_registry.PlacedBuildings[0].Definition, Is.SameAs(_house));
        }
    }
}
