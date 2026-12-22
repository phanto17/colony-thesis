using System;
using Colony.Building;
using Colony.Data;
using Colony.Economy;
using Colony.Persistence;
using Colony.Population;
using NUnit.Framework;

namespace Colony.Tests.Persistence
{
    /// <summary>
    /// Loading a whole colony: a snapshot of one running colony, applied to a fresh one, gives
    /// the same time, storage, buildings, queues, power and colonists, and the loaded colony
    /// goes on exactly like the saved one. A snapshot that any module refuses changes nothing.
    /// The saved colony has a factory with an order of 10 Steel, a silo and a house, and has
    /// run for one day and 30 ticks, so Steel is still waiting to be started.
    /// </summary>
    public sealed class ColonySaverTests
    {
        private const int STARTING_IRON = 40;
        private const int STARTING_FOOD = 20;
        private const int STARTING_WATER = 20;
        private const int STEEL_ORDER_ITEMS = 10;
        private const int TICKS_PAST_FIRST_DAY = 30;
        private const int TARGET_IRON = 5;
        private const int TICKS_INTO_MINING_CYCLE = 20;
        private const int TICKS_LEFT_IN_MINING_CYCLE = SaveTestDefinitions.MINING_CYCLE_TICKS - TICKS_INTO_MINING_CYCLE;

        private static readonly GridCell FACTORY_CELL = new GridCell(0, 0);
        private static readonly GridCell SILO_CELL = new GridCell(5, 5);
        private static readonly GridCell HOUSE_CELL = new GridCell(7, 7);
        private static readonly GridCell TARGET_HOUSE_CELL = new GridCell(1, 8);

        private SaveTestDefinitions _definitions;
        private SaveTestColony _savedColony;
        private SaveTestColony _targetColony;

        [SetUp]
        public void CreateColonies()
        {
            _definitions = new SaveTestDefinitions();

            _savedColony = new SaveTestColony(_definitions);
            _savedColony.Storage.Add(_definitions.Iron, STARTING_IRON);
            _savedColony.Storage.Add(_definitions.Food, STARTING_FOOD);
            _savedColony.Storage.Add(_definitions.Water, STARTING_WATER);
            PlaceOrFail(_savedColony, _definitions.Factory, FACTORY_CELL);
            PlaceOrFail(_savedColony, _definitions.Silo, SILO_CELL);
            PlaceOrFail(_savedColony, _definitions.House, HOUSE_CELL);
            GetFactoryQueue(_savedColony).AddOrder(_definitions.SteelRecipe, STEEL_ORDER_ITEMS);
            _savedColony.Simulation.Step(SaveTestColony.TICKS_PER_DAY + TICKS_PAST_FIRST_DAY);

            // A colony with a game of its own, so a failed load has something to keep.
            _targetColony = new SaveTestColony(_definitions);
            _targetColony.Storage.Add(_definitions.Iron, TARGET_IRON);
            PlaceOrFail(_targetColony, _definitions.House, TARGET_HOUSE_CELL);
            _targetColony.Simulation.Step(TICKS_PAST_FIRST_DAY);
        }

        [TearDown]
        public void DestroyDefinitions()
        {
            _definitions.DestroyAll();
        }

        [Test]
        public void Apply_SavedColony_RestoresTickCountAndDay()
        {
            _targetColony.Saver.Apply(_savedColony.Saver.Capture());

            Assert.That(_targetColony.Simulation.Clock.TickCount, Is.EqualTo(_savedColony.Simulation.Clock.TickCount));
            Assert.That(_targetColony.Simulation.Calendar.DayIndex, Is.EqualTo(1));
        }

        [Test]
        public void Apply_SavedColony_RestoresStoredAmounts()
        {
            _targetColony.Saver.Apply(_savedColony.Saver.Capture());

            AssertSameStorage(_savedColony.Storage, _targetColony.Storage);
        }

        [Test]
        public void Apply_SavedColony_RestoresBuildingsInPlaceOfOwnBuildings()
        {
            _targetColony.Saver.Apply(_savedColony.Saver.Capture());

            Assert.That(_targetColony.Registry.TryGetBuildingAt(FACTORY_CELL, out PlacedBuilding factory), Is.True);
            Assert.That(factory.Definition, Is.SameAs(_definitions.Factory));
            Assert.That(_targetColony.Registry.TryGetBuildingAt(SILO_CELL, out _), Is.True);
            Assert.That(_targetColony.Registry.TryGetBuildingAt(HOUSE_CELL, out _), Is.True);
            Assert.That(_targetColony.Registry.TryGetBuildingAt(TARGET_HOUSE_CELL, out _), Is.False);
        }

        [Test]
        public void Apply_SavedColony_RestoresSiloCapacityBonus()
        {
            _targetColony.Saver.Apply(_savedColony.Saver.Capture());

            Assert.That(
                _targetColony.Storage.GetCapacity(_definitions.Iron),
                Is.EqualTo(SaveTestDefinitions.STORAGE_CAPACITY + SaveTestDefinitions.SILO_CAPACITY_BONUS));
        }

        [Test]
        public void Apply_SavedColony_RestoresFactoryQueue()
        {
            _targetColony.Saver.Apply(_savedColony.Saver.Capture());

            ProductionQueue savedQueue = GetFactoryQueue(_savedColony);
            ProductionQueue restoredQueue = GetFactoryQueue(_targetColony);
            Assert.That(restoredQueue.Orders.Count, Is.EqualTo(savedQueue.Orders.Count));
            Assert.That(restoredQueue.Orders[0].ItemsLeftToStart, Is.EqualTo(savedQueue.Orders[0].ItemsLeftToStart));
            Assert.That(restoredQueue.Slots[0].Recipe, Is.SameAs(savedQueue.Slots[0].Recipe));
            Assert.That(restoredQueue.Slots[0].TicksDone, Is.EqualTo(savedQueue.Slots[0].TicksDone));
        }

        [Test]
        public void Apply_SavedColony_RestoresPowerState()
        {
            _targetColony.Saver.Apply(_savedColony.Saver.Capture());

            PowerSystemState savedPower = _savedColony.Power.CaptureState();
            PowerSystemState restoredPower = _targetColony.Power.CaptureState();
            Assert.That(restoredPower.IsPowered, Is.EqualTo(savedPower.IsPowered));
            Assert.That(restoredPower.PendingEnergyPieces, Is.EqualTo(savedPower.PendingEnergyPieces));
        }

        [Test]
        public void Apply_SavedColony_RestoresColonists()
        {
            _targetColony.Saver.Apply(_savedColony.Saver.Capture());

            Assert.That(_targetColony.Population.ColonistCount, Is.EqualTo(_savedColony.Population.ColonistCount));
            Assert.That(_targetColony.Population.IsLost, Is.False);
        }

        [Test]
        public void Apply_SavedColony_GoesOnLikeTheSavedColony()
        {
            _targetColony.Saver.Apply(_savedColony.Saver.Capture());

            _savedColony.Simulation.Step(SaveTestColony.TICKS_PER_DAY);
            _targetColony.Simulation.Step(SaveTestColony.TICKS_PER_DAY);

            AssertSameStorage(_savedColony.Storage, _targetColony.Storage);
            Assert.That(_targetColony.Population.ColonistCount, Is.EqualTo(_savedColony.Population.ColonistCount));
        }

        [Test]
        public void Apply_SavedColonyWithADrill_RestoresItsMiningProgress()
        {
            PlaceOrFail(_savedColony, _definitions.Drill, SaveTestColony.IRON_DEPOSIT_CELL);
            _savedColony.Simulation.Step(TICKS_INTO_MINING_CYCLE);

            _targetColony.Saver.Apply(_savedColony.Saver.Capture());

            Assert.That(_targetColony.Registry.TryGetBuildingAt(SaveTestColony.IRON_DEPOSIT_CELL, out PlacedBuilding drill), Is.True);
            Assert.That(drill.MiningCycle.TicksDone, Is.EqualTo(TICKS_INTO_MINING_CYCLE));
        }

        [Test]
        public void Apply_SavedColonyWithADrill_MinesOnLikeTheSavedColony()
        {
            PlaceOrFail(_savedColony, _definitions.Drill, SaveTestColony.IRON_DEPOSIT_CELL);
            _savedColony.Simulation.Step(TICKS_INTO_MINING_CYCLE);
            _targetColony.Saver.Apply(_savedColony.Saver.Capture());

            // Just to the end of the saved cycle: a drill that started again would deliver nothing yet.
            _savedColony.Simulation.Step(TICKS_LEFT_IN_MINING_CYCLE);
            _targetColony.Simulation.Step(TICKS_LEFT_IN_MINING_CYCLE);

            AssertSameStorage(_savedColony.Storage, _targetColony.Storage);
        }

        [Test]
        public void Apply_SnapshotThroughJsonText_RestoresSameColony()
        {
            SaveFileConverter converter = new SaveFileConverter(_definitions.Database);

            _targetColony.Saver.Apply(converter.FromJson(converter.ToJson(_savedColony.Saver.Capture())));

            AssertSameStorage(_savedColony.Storage, _targetColony.Storage);
            Assert.That(_targetColony.Registry.TryGetBuildingAt(FACTORY_CELL, out _), Is.True);
            Assert.That(GetFactoryQueue(_targetColony).Slots[0].TicksDone, Is.EqualTo(GetFactoryQueue(_savedColony).Slots[0].TicksDone));
        }

        [Test]
        public void Apply_LostColony_StaysLost()
        {
            ColonySnapshot savedSnapshot = _savedColony.Saver.Capture();
            ColonySnapshot lostSnapshot = new ColonySnapshot(
                savedSnapshot.TickCount,
                savedSnapshot.Storage,
                savedSnapshot.Buildings,
                savedSnapshot.Power,
                new PopulationState(colonistCount: 0, isLost: true));

            _targetColony.Saver.Apply(lostSnapshot);
            _targetColony.Simulation.Step(SaveTestColony.TICKS_PER_DAY);

            Assert.That(_targetColony.Population.IsLost, Is.True);
            Assert.That(_targetColony.Population.ColonistCount, Is.EqualTo(0));
        }

        [Test]
        public void Apply_OverlappingBuildings_ThrowsSaveFileExceptionAndKeepsColony()
        {
            ColonySnapshot savedSnapshot = _savedColony.Saver.Capture();
            BuildingRegistryState overlappingBuildings = new BuildingRegistryState(new[]
            {
                new PlacedBuildingState(_definitions.House, HOUSE_CELL),
                new PlacedBuildingState(_definitions.House, HOUSE_CELL),
            });
            ColonySnapshot brokenSnapshot = new ColonySnapshot(
                savedSnapshot.TickCount,
                savedSnapshot.Storage,
                overlappingBuildings,
                savedSnapshot.Power,
                savedSnapshot.Population);
            long tickCountBefore = _targetColony.Simulation.Clock.TickCount;

            Assert.Throws<SaveFileException>(() => _targetColony.Saver.Apply(brokenSnapshot));

            AssertTargetUnchanged(tickCountBefore);
        }

        [Test]
        public void Apply_NegativeColonistCount_ThrowsSaveFileExceptionAndPutsBackEarlierParts()
        {
            // Colonists are restored last, so time, buildings, storage and power were already
            // replaced when the count is refused.
            ColonySnapshot savedSnapshot = _savedColony.Saver.Capture();
            ColonySnapshot brokenSnapshot = new ColonySnapshot(
                savedSnapshot.TickCount,
                savedSnapshot.Storage,
                savedSnapshot.Buildings,
                savedSnapshot.Power,
                new PopulationState(colonistCount: -1, isLost: false));
            long tickCountBefore = _targetColony.Simulation.Clock.TickCount;

            Assert.Throws<SaveFileException>(() => _targetColony.Saver.Apply(brokenSnapshot));

            AssertTargetUnchanged(tickCountBefore);
        }

        [Test]
        public void Apply_TickCountPastTheLastCountableDay_ThrowsSaveFileExceptionAndKeepsColony()
        {
            ColonySnapshot savedSnapshot = _savedColony.Saver.Capture();
            long tickCountPastTheLastDay = (int.MaxValue + 1L) * SaveTestColony.TICKS_PER_DAY;
            ColonySnapshot brokenSnapshot = new ColonySnapshot(
                tickCountPastTheLastDay,
                savedSnapshot.Storage,
                savedSnapshot.Buildings,
                savedSnapshot.Power,
                savedSnapshot.Population);
            long tickCountBefore = _targetColony.Simulation.Clock.TickCount;

            Assert.Throws<SaveFileException>(() => _targetColony.Saver.Apply(brokenSnapshot));

            AssertTargetUnchanged(tickCountBefore);
        }

        [Test]
        public void Apply_NullSnapshot_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _targetColony.Saver.Apply(null));
        }

        [Test]
        public void Constructor_NullSimulation_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new ColonySaver(
                null,
                _targetColony.Registry,
                _targetColony.Storage,
                _targetColony.Power,
                _targetColony.Population));
        }

        [Test]
        public void Constructor_NullRegistry_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new ColonySaver(
                _targetColony.Simulation,
                null,
                _targetColony.Storage,
                _targetColony.Power,
                _targetColony.Population));
        }

        [Test]
        public void Constructor_NullStorage_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new ColonySaver(
                _targetColony.Simulation,
                _targetColony.Registry,
                null,
                _targetColony.Power,
                _targetColony.Population));
        }

        [Test]
        public void Constructor_NullPowerSystem_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new ColonySaver(
                _targetColony.Simulation,
                _targetColony.Registry,
                _targetColony.Storage,
                null,
                _targetColony.Population));
        }

        [Test]
        public void Constructor_NullPopulation_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new ColonySaver(
                _targetColony.Simulation,
                _targetColony.Registry,
                _targetColony.Storage,
                _targetColony.Power,
                null));
        }

        private static void PlaceOrFail(SaveTestColony colony, BuildingDefinition definition, GridCell origin)
        {
            Assert.That(colony.Registry.TryPlace(definition, origin), Is.True, $"Could not place {definition.name}.");
        }

        private static ProductionQueue GetFactoryQueue(SaveTestColony colony)
        {
            Assert.That(colony.Registry.TryGetBuildingAt(FACTORY_CELL, out PlacedBuilding factory), Is.True);
            return factory.ProductionQueue;
        }

        private void AssertSameStorage(GlobalStorage expected, GlobalStorage actual)
        {
            for (int i = 0; i < _definitions.Database.Resources.Count; i++)
            {
                ResourceDefinition resource = _definitions.Database.Resources[i];
                Assert.That(actual.GetAmount(resource), Is.EqualTo(expected.GetAmount(resource)), resource.name);
            }
        }

        private void AssertTargetUnchanged(long tickCountBefore)
        {
            Assert.That(_targetColony.Simulation.Clock.TickCount, Is.EqualTo(tickCountBefore));
            Assert.That(_targetColony.Registry.TryGetBuildingAt(TARGET_HOUSE_CELL, out _), Is.True);
            Assert.That(_targetColony.Registry.TryGetBuildingAt(FACTORY_CELL, out _), Is.False);
            Assert.That(_targetColony.Storage.GetAmount(_definitions.Iron), Is.EqualTo(TARGET_IRON));
            Assert.That(_targetColony.Storage.GetCapacity(_definitions.Iron), Is.EqualTo(SaveTestDefinitions.STORAGE_CAPACITY));
            Assert.That(_targetColony.Population.ColonistCount, Is.EqualTo(SaveTestDefinitions.STARTING_COLONISTS));
        }
    }
}
