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
        private SaveTestColony _saved;
        private SaveTestColony _target;

        [SetUp]
        public void CreateColonies()
        {
            _definitions = new SaveTestDefinitions();

            _saved = new SaveTestColony(_definitions);
            _saved.Storage.Add(_definitions.Iron, STARTING_IRON);
            _saved.Storage.Add(_definitions.Food, STARTING_FOOD);
            _saved.Storage.Add(_definitions.Water, STARTING_WATER);
            PlaceOrFail(_saved, _definitions.Factory, FACTORY_CELL);
            PlaceOrFail(_saved, _definitions.Silo, SILO_CELL);
            PlaceOrFail(_saved, _definitions.House, HOUSE_CELL);
            GetFactoryQueue(_saved).AddOrder(_definitions.SteelRecipe, STEEL_ORDER_ITEMS);
            _saved.Simulation.Step(SaveTestColony.TICKS_PER_DAY + TICKS_PAST_FIRST_DAY);

            // A colony with a game of its own, so a failed load has something to keep.
            _target = new SaveTestColony(_definitions);
            _target.Storage.Add(_definitions.Iron, TARGET_IRON);
            PlaceOrFail(_target, _definitions.House, TARGET_HOUSE_CELL);
            _target.Simulation.Step(TICKS_PAST_FIRST_DAY);
        }

        [TearDown]
        public void DestroyDefinitions()
        {
            _definitions.DestroyAll();
        }

        // A good snapshot

        [Test]
        public void Apply_SavedColony_RestoresTickCountAndDay()
        {
            _target.Saver.Apply(_saved.Saver.Capture());

            Assert.That(_target.Simulation.Clock.TickCount, Is.EqualTo(_saved.Simulation.Clock.TickCount));
            Assert.That(_target.Simulation.Calendar.DayIndex, Is.EqualTo(1));
        }

        [Test]
        public void Apply_SavedColony_RestoresStoredAmounts()
        {
            _target.Saver.Apply(_saved.Saver.Capture());

            AssertSameStorage(_saved.Storage, _target.Storage);
        }

        [Test]
        public void Apply_SavedColony_RestoresBuildingsInPlaceOfOwnBuildings()
        {
            _target.Saver.Apply(_saved.Saver.Capture());

            Assert.That(_target.Registry.TryGetBuildingAt(FACTORY_CELL, out PlacedBuilding factory), Is.True);
            Assert.That(factory.Definition, Is.SameAs(_definitions.Factory));
            Assert.That(_target.Registry.TryGetBuildingAt(SILO_CELL, out _), Is.True);
            Assert.That(_target.Registry.TryGetBuildingAt(HOUSE_CELL, out _), Is.True);
            Assert.That(_target.Registry.TryGetBuildingAt(TARGET_HOUSE_CELL, out _), Is.False);
        }

        [Test]
        public void Apply_SavedColony_RestoresSiloCapacityBonus()
        {
            _target.Saver.Apply(_saved.Saver.Capture());

            Assert.That(
                _target.Storage.GetCapacity(_definitions.Iron),
                Is.EqualTo(SaveTestDefinitions.STORAGE_CAPACITY + SaveTestDefinitions.SILO_CAPACITY_BONUS));
        }

        [Test]
        public void Apply_SavedColony_RestoresFactoryQueue()
        {
            _target.Saver.Apply(_saved.Saver.Capture());

            ProductionQueue savedQueue = GetFactoryQueue(_saved);
            ProductionQueue restoredQueue = GetFactoryQueue(_target);
            Assert.That(restoredQueue.Orders.Count, Is.EqualTo(savedQueue.Orders.Count));
            Assert.That(restoredQueue.Orders[0].ItemsLeftToStart, Is.EqualTo(savedQueue.Orders[0].ItemsLeftToStart));
            Assert.That(restoredQueue.Slots[0].Recipe, Is.SameAs(savedQueue.Slots[0].Recipe));
            Assert.That(restoredQueue.Slots[0].TicksDone, Is.EqualTo(savedQueue.Slots[0].TicksDone));
        }

        [Test]
        public void Apply_SavedColony_RestoresPowerState()
        {
            _target.Saver.Apply(_saved.Saver.Capture());

            PowerSystemState savedPower = _saved.Power.CaptureState();
            PowerSystemState restoredPower = _target.Power.CaptureState();
            Assert.That(restoredPower.IsPowered, Is.EqualTo(savedPower.IsPowered));
            Assert.That(restoredPower.PendingEnergyPieces, Is.EqualTo(savedPower.PendingEnergyPieces));
        }

        [Test]
        public void Apply_SavedColony_RestoresColonists()
        {
            _target.Saver.Apply(_saved.Saver.Capture());

            Assert.That(_target.Population.ColonistCount, Is.EqualTo(_saved.Population.ColonistCount));
            Assert.That(_target.Population.IsLost, Is.False);
        }

        [Test]
        public void Apply_SavedColony_GoesOnLikeTheSavedColony()
        {
            _target.Saver.Apply(_saved.Saver.Capture());

            _saved.Simulation.Step(SaveTestColony.TICKS_PER_DAY);
            _target.Simulation.Step(SaveTestColony.TICKS_PER_DAY);

            AssertSameStorage(_saved.Storage, _target.Storage);
            Assert.That(_target.Population.ColonistCount, Is.EqualTo(_saved.Population.ColonistCount));
        }

        [Test]
        public void Apply_SavedColonyWithADrill_RestoresItsMiningProgress()
        {
            PlaceOrFail(_saved, _definitions.Drill, SaveTestColony.IRON_DEPOSIT_CELL);
            _saved.Simulation.Step(TICKS_INTO_MINING_CYCLE);

            _target.Saver.Apply(_saved.Saver.Capture());

            Assert.That(_target.Registry.TryGetBuildingAt(SaveTestColony.IRON_DEPOSIT_CELL, out PlacedBuilding drill), Is.True);
            Assert.That(drill.MiningCycle.TicksDone, Is.EqualTo(TICKS_INTO_MINING_CYCLE));
        }

        [Test]
        public void Apply_SavedColonyWithADrill_MinesOnLikeTheSavedColony()
        {
            PlaceOrFail(_saved, _definitions.Drill, SaveTestColony.IRON_DEPOSIT_CELL);
            _saved.Simulation.Step(TICKS_INTO_MINING_CYCLE);
            _target.Saver.Apply(_saved.Saver.Capture());

            // Just to the end of the saved cycle: a drill that started again would deliver nothing yet.
            _saved.Simulation.Step(TICKS_LEFT_IN_MINING_CYCLE);
            _target.Simulation.Step(TICKS_LEFT_IN_MINING_CYCLE);

            AssertSameStorage(_saved.Storage, _target.Storage);
        }

        [Test]
        public void Apply_SnapshotThroughJsonText_RestoresSameColony()
        {
            SaveFileConverter converter = new SaveFileConverter(_definitions.Database);

            _target.Saver.Apply(converter.FromJson(converter.ToJson(_saved.Saver.Capture())));

            AssertSameStorage(_saved.Storage, _target.Storage);
            Assert.That(_target.Registry.TryGetBuildingAt(FACTORY_CELL, out _), Is.True);
            Assert.That(GetFactoryQueue(_target).Slots[0].TicksDone, Is.EqualTo(GetFactoryQueue(_saved).Slots[0].TicksDone));
        }

        [Test]
        public void Apply_LostColony_StaysLost()
        {
            ColonySnapshot saved = _saved.Saver.Capture();
            ColonySnapshot lost = new ColonySnapshot(
                saved.TickCount,
                saved.Storage,
                saved.Buildings,
                saved.Power,
                new PopulationState(colonistCount: 0, isLost: true));

            _target.Saver.Apply(lost);
            _target.Simulation.Step(SaveTestColony.TICKS_PER_DAY);

            Assert.That(_target.Population.IsLost, Is.True);
            Assert.That(_target.Population.ColonistCount, Is.EqualTo(0));
        }

        // A refused snapshot

        [Test]
        public void Apply_OverlappingBuildings_ThrowsSaveFileExceptionAndKeepsColony()
        {
            ColonySnapshot saved = _saved.Saver.Capture();
            BuildingRegistryState overlapping = new BuildingRegistryState(new[]
            {
                new PlacedBuildingState(_definitions.House, HOUSE_CELL),
                new PlacedBuildingState(_definitions.House, HOUSE_CELL),
            });
            ColonySnapshot broken = new ColonySnapshot(
                saved.TickCount, saved.Storage, overlapping, saved.Power, saved.Population);
            long tickCountBefore = _target.Simulation.Clock.TickCount;

            Assert.Throws<SaveFileException>(() => _target.Saver.Apply(broken));

            AssertTargetUnchanged(tickCountBefore);
        }

        [Test]
        public void Apply_NegativeColonistCount_ThrowsSaveFileExceptionAndPutsBackEarlierParts()
        {
            // Colonists are restored last, so time, buildings, storage and power were already
            // replaced when the count is refused.
            ColonySnapshot saved = _saved.Saver.Capture();
            ColonySnapshot broken = new ColonySnapshot(
                saved.TickCount,
                saved.Storage,
                saved.Buildings,
                saved.Power,
                new PopulationState(colonistCount: -1, isLost: false));
            long tickCountBefore = _target.Simulation.Clock.TickCount;

            Assert.Throws<SaveFileException>(() => _target.Saver.Apply(broken));

            AssertTargetUnchanged(tickCountBefore);
        }

        [Test]
        public void Apply_NullSnapshot_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _target.Saver.Apply(null));
        }

        [Test]
        public void Constructor_NullSimulation_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new ColonySaver(
                null,
                _target.Registry,
                _target.Storage,
                _target.Power,
                _target.Population));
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
            Assert.That(_target.Simulation.Clock.TickCount, Is.EqualTo(tickCountBefore));
            Assert.That(_target.Registry.TryGetBuildingAt(TARGET_HOUSE_CELL, out _), Is.True);
            Assert.That(_target.Registry.TryGetBuildingAt(FACTORY_CELL, out _), Is.False);
            Assert.That(_target.Storage.GetAmount(_definitions.Iron), Is.EqualTo(TARGET_IRON));
            Assert.That(_target.Storage.GetCapacity(_definitions.Iron), Is.EqualTo(SaveTestDefinitions.STORAGE_CAPACITY));
            Assert.That(_target.Population.ColonistCount, Is.EqualTo(SaveTestDefinitions.STARTING_COLONISTS));
        }
    }
}
