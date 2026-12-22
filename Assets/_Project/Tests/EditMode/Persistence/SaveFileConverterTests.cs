using System;
using Colony.Building;
using Colony.Data;
using Colony.Economy;
using Colony.Persistence;
using Colony.Tests.Data;
using NUnit.Framework;

namespace Colony.Tests.Persistence
{
    /// <summary>
    /// Turning a colony snapshot into a save file and back: every part survives, ids are found
    /// again in the game database, and a file that names something unknown or misses a part is
    /// rejected with a message that says where.
    /// </summary>
    public sealed class SaveFileConverterTests
    {
        private SaveTestDefinitions _definitions;
        private SaveFileConverter _converter;

        [SetUp]
        public void CreateConverter()
        {
            _definitions = new SaveTestDefinitions();
            _converter = new SaveFileConverter(_definitions.Database);
        }

        [TearDown]
        public void DestroyDefinitions()
        {
            _definitions.DestroyAll();
        }

        // Round trip

        [Test]
        public void ToSnapshot_SavedSnapshot_KeepsTickCount()
        {
            ColonySnapshot restored = RoundTrip(SaveTestSnapshots.Create(_definitions));

            Assert.That(restored.TickCount, Is.EqualTo(SaveTestSnapshots.TICK_COUNT));
        }

        [Test]
        public void ToSnapshot_SavedSnapshot_KeepsStoredAmounts()
        {
            ColonySnapshot restored = RoundTrip(SaveTestSnapshots.Create(_definitions));

            Assert.That(restored.Storage.StoredAmounts.Count, Is.EqualTo(2));
            Assert.That(restored.Storage.StoredAmounts[0].Resource, Is.SameAs(_definitions.Iron));
            Assert.That(restored.Storage.StoredAmounts[0].Amount, Is.EqualTo(SaveTestSnapshots.IRON_AMOUNT));
            Assert.That(restored.Storage.StoredAmounts[1].Resource, Is.SameAs(_definitions.Steel));
            Assert.That(restored.Storage.StoredAmounts[1].Amount, Is.EqualTo(SaveTestSnapshots.STEEL_AMOUNT));
        }

        [Test]
        public void ToSnapshot_SavedSnapshot_KeepsBuildingsOriginsAndLevels()
        {
            ColonySnapshot restored = RoundTrip(SaveTestSnapshots.Create(_definitions));

            PlacedBuildingState factory = restored.Buildings.PlacedBuildings[0];
            PlacedBuildingState house = restored.Buildings.PlacedBuildings[1];
            Assert.That(factory.Definition, Is.SameAs(_definitions.Factory));
            Assert.That(factory.Origin, Is.EqualTo(SaveTestSnapshots.FACTORY_CELL));
            Assert.That(factory.Level, Is.EqualTo(BuildingDefinition.MAX_LEVEL));
            Assert.That(house.Definition, Is.SameAs(_definitions.House));
            Assert.That(house.Origin, Is.EqualTo(SaveTestSnapshots.HOUSE_CELL));
            Assert.That(house.Level, Is.EqualTo(BuildingDefinition.MIN_LEVEL));
        }

        [Test]
        public void ToSnapshot_BuildingWithoutQueue_HasNoQueue()
        {
            ColonySnapshot restored = RoundTrip(SaveTestSnapshots.Create(_definitions));

            Assert.That(restored.Buildings.PlacedBuildings[1].Production, Is.Null);
        }

        [Test]
        public void ToSnapshot_SavedSnapshot_KeepsOrders()
        {
            ColonySnapshot restored = RoundTrip(SaveTestSnapshots.Create(_definitions));

            ProductionQueueState queue = restored.Buildings.PlacedBuildings[0].Production;
            Assert.That(queue.Orders.Count, Is.EqualTo(1));
            Assert.That(queue.Orders[0].Recipe, Is.SameAs(_definitions.SteelRecipe));
            Assert.That(queue.Orders[0].ItemsLeftToStart, Is.EqualTo(SaveTestSnapshots.ORDER_ITEMS));
        }

        [Test]
        public void ToSnapshot_SavedSnapshot_KeepsBusySlotAndIdleSlot()
        {
            ColonySnapshot restored = RoundTrip(SaveTestSnapshots.Create(_definitions));

            ProductionQueueState queue = restored.Buildings.PlacedBuildings[0].Production;
            Assert.That(queue.Slots.Count, Is.EqualTo(2));
            Assert.That(queue.Slots[0].Recipe, Is.SameAs(_definitions.SteelRecipe));
            Assert.That(queue.Slots[0].TicksDone, Is.EqualTo(SaveTestSnapshots.SLOT_TICKS_DONE));
            Assert.That(queue.Slots[0].TicksNeeded, Is.EqualTo(SaveTestDefinitions.STEEL_TICKS));
            Assert.That(queue.Slots[1].Recipe, Is.Null);
        }

        [Test]
        public void ToSnapshot_SavedSnapshot_KeepsMiningProgress()
        {
            ColonySnapshot restored = RoundTrip(SaveTestSnapshots.Create(_definitions));

            PlacedBuildingState drill = restored.Buildings.PlacedBuildings[2];
            Assert.That(drill.Definition, Is.SameAs(_definitions.Drill));
            Assert.That(drill.Mining.TicksDone, Is.EqualTo(SaveTestSnapshots.MINING_TICKS_DONE));
            Assert.That(drill.Mining.TicksNeeded, Is.EqualTo(SaveTestDefinitions.MINING_CYCLE_TICKS));
        }

        [Test]
        public void ToSnapshot_BuildingOnNoDeposit_HasNoMiningCycle()
        {
            ColonySnapshot restored = RoundTrip(SaveTestSnapshots.Create(_definitions));

            Assert.That(restored.Buildings.PlacedBuildings[1].Mining, Is.Null);
        }

        [Test]
        public void ToSnapshot_SavedSnapshot_KeepsPowerAndColonists()
        {
            ColonySnapshot restored = RoundTrip(SaveTestSnapshots.Create(_definitions));

            Assert.That(restored.Power.IsPowered, Is.True);
            Assert.That(restored.Power.PendingEnergyPieces, Is.EqualTo(SaveTestSnapshots.PENDING_ENERGY_PIECES));
            Assert.That(restored.Population.ColonistCount, Is.EqualTo(SaveTestSnapshots.COLONIST_COUNT));
            Assert.That(restored.Population.IsLost, Is.False);
        }

        // Unknown ids

        [Test]
        public void ToSnapshot_UnknownResource_ThrowsSaveFileExceptionNamingIt()
        {
            ColonySnapshot snapshot = SaveTestSnapshots.Create(
                SaveTestSnapshots.CreateStorage(_definitions, _definitions.CreateUnknownResource()),
                SaveTestSnapshots.CreateBuildings(
                    _definitions, _definitions.House, _definitions.SteelRecipe, _definitions.SteelRecipe));

            SaveFileException exception = Assert.Throws<SaveFileException>(() => RoundTrip(snapshot));
            Assert.That(exception.Message, Does.Contain("removed-resource"));
        }

        [Test]
        public void ToSnapshot_UnknownBuilding_ThrowsSaveFileExceptionNamingIt()
        {
            ColonySnapshot snapshot = CreateSnapshotWithBuildings(
                _definitions.CreateUnknownBuilding(), _definitions.SteelRecipe, _definitions.SteelRecipe);

            SaveFileException exception = Assert.Throws<SaveFileException>(() => RoundTrip(snapshot));
            Assert.That(exception.Message, Does.Contain("removed-building"));
        }

        [Test]
        public void ToSnapshot_UnknownRecipeInOrder_ThrowsSaveFileExceptionNamingIt()
        {
            ColonySnapshot snapshot = CreateSnapshotWithBuildings(
                _definitions.House, _definitions.CreateUnknownRecipe(), _definitions.SteelRecipe);

            SaveFileException exception = Assert.Throws<SaveFileException>(() => RoundTrip(snapshot));
            Assert.That(exception.Message, Does.Contain("removed-recipe").And.Contain("order 1"));
        }

        [Test]
        public void ToSnapshot_UnknownRecipeInSlot_ThrowsSaveFileExceptionNamingIt()
        {
            ColonySnapshot snapshot = CreateSnapshotWithBuildings(
                _definitions.House, _definitions.SteelRecipe, _definitions.CreateUnknownRecipe());

            SaveFileException exception = Assert.Throws<SaveFileException>(() => RoundTrip(snapshot));
            Assert.That(exception.Message, Does.Contain("removed-recipe").And.Contain("slot 1"));
        }

        // Damaged files

        [Test]
        public void ToSnapshot_NegativeTickCount_ThrowsSaveFileException()
        {
            SaveFile file = CreateFile(tickCount: -1, new SavedBuilding[0], new SavedPopulation(1, false));

            Assert.Throws<SaveFileException>(() => _converter.ToSnapshot(file));
        }

        [Test]
        public void ToSnapshot_NoBuildingsPart_ThrowsSaveFileException()
        {
            SaveFile file = CreateFile(tickCount: 0, buildingArray: null, new SavedPopulation(1, false));

            Assert.Throws<SaveFileException>(() => _converter.ToSnapshot(file));
        }

        [Test]
        public void ToSnapshot_NoColonistsPart_ThrowsSaveFileException()
        {
            SaveFile file = CreateFile(tickCount: 0, new SavedBuilding[0], population: null);

            Assert.Throws<SaveFileException>(() => _converter.ToSnapshot(file));
        }

        [Test]
        public void ToSnapshot_EmptyBuildingEntry_ThrowsSaveFileException()
        {
            SaveFile file = CreateFile(tickCount: 0, new SavedBuilding[] { null }, new SavedPopulation(1, false));

            Assert.Throws<SaveFileException>(() => _converter.ToSnapshot(file));
        }

        // Arguments

        [Test]
        public void Constructor_NullDatabase_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new SaveFileConverter(null));
        }

        [Test]
        public void Constructor_DatabaseWithRepeatedId_ThrowsArgumentException()
        {
            DataTestObjects testObjects = new DataTestObjects();
            try
            {
                GameDatabase database = testObjects.CreateDatabase(
                    new[] { testObjects.CreateResource("iron"), testObjects.CreateResource("iron") },
                    new[] { testObjects.CreateBuilding("house") });

                Assert.Throws<ArgumentException>(() => new SaveFileConverter(database));
            }
            finally
            {
                testObjects.DestroyAll();
            }
        }

        [Test]
        public void ToSaveFile_NullSnapshot_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _converter.ToSaveFile(null));
        }

        private static SaveFile CreateFile(long tickCount, SavedBuilding[] buildingArray, SavedPopulation population)
        {
            return new SaveFile(
                SaveFile.CURRENT_FORMAT_VERSION,
                tickCount,
                new SavedResourceAmount[0],
                buildingArray,
                new SavedPower(isPowered: true, pendingEnergyPieces: 0),
                population);
        }

        private ColonySnapshot CreateSnapshotWithBuildings(
            BuildingDefinition plainBuilding,
            RecipeDefinition orderRecipe,
            RecipeDefinition slotRecipe)
        {
            return SaveTestSnapshots.Create(
                SaveTestSnapshots.CreateStorage(_definitions, _definitions.Iron),
                SaveTestSnapshots.CreateBuildings(_definitions, plainBuilding, orderRecipe, slotRecipe));
        }

        private ColonySnapshot RoundTrip(ColonySnapshot snapshot)
        {
            return _converter.ToSnapshot(_converter.ToSaveFile(snapshot));
        }
    }
}
