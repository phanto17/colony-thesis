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

        [Test]
        public void ToSnapshot_SavedSnapshot_KeepsTickCount()
        {
            ColonySnapshot restoredSnapshot = RoundTrip(SaveTestSnapshots.Create(_definitions));

            Assert.That(restoredSnapshot.TickCount, Is.EqualTo(SaveTestSnapshots.TICK_COUNT));
        }

        [Test]
        public void ToSnapshot_SavedSnapshot_KeepsStoredAmounts()
        {
            ColonySnapshot restoredSnapshot = RoundTrip(SaveTestSnapshots.Create(_definitions));

            Assert.That(restoredSnapshot.Storage.StoredAmounts.Count, Is.EqualTo(2));
            Assert.That(restoredSnapshot.Storage.StoredAmounts[0].Resource, Is.SameAs(_definitions.Iron));
            Assert.That(restoredSnapshot.Storage.StoredAmounts[0].Amount, Is.EqualTo(SaveTestSnapshots.IRON_AMOUNT));
            Assert.That(restoredSnapshot.Storage.StoredAmounts[1].Resource, Is.SameAs(_definitions.Steel));
            Assert.That(restoredSnapshot.Storage.StoredAmounts[1].Amount, Is.EqualTo(SaveTestSnapshots.STEEL_AMOUNT));
        }

        [Test]
        public void ToSnapshot_SavedSnapshot_KeepsBuildingsOriginsAndLevels()
        {
            ColonySnapshot restoredSnapshot = RoundTrip(SaveTestSnapshots.Create(_definitions));

            PlacedBuildingState factory = restoredSnapshot.Buildings.PlacedBuildings[SaveTestSnapshots.FACTORY_INDEX];
            PlacedBuildingState house = restoredSnapshot.Buildings.PlacedBuildings[SaveTestSnapshots.HOUSE_INDEX];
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
            ColonySnapshot restoredSnapshot = RoundTrip(SaveTestSnapshots.Create(_definitions));

            Assert.That(restoredSnapshot.Buildings.PlacedBuildings[SaveTestSnapshots.HOUSE_INDEX].ProductionQueue, Is.Null);
        }

        [Test]
        public void ToSnapshot_SavedSnapshot_KeepsOrders()
        {
            ColonySnapshot restoredSnapshot = RoundTrip(SaveTestSnapshots.Create(_definitions));

            ProductionQueueState queue = restoredSnapshot.Buildings.PlacedBuildings[SaveTestSnapshots.FACTORY_INDEX].ProductionQueue;
            Assert.That(queue.Orders.Count, Is.EqualTo(1));
            Assert.That(queue.Orders[0].Recipe, Is.SameAs(_definitions.SteelRecipe));
            Assert.That(queue.Orders[0].ItemsLeftToStart, Is.EqualTo(SaveTestSnapshots.ORDER_ITEMS));
        }

        [Test]
        public void ToSnapshot_SavedSnapshot_KeepsBusySlotAndIdleSlot()
        {
            ColonySnapshot restoredSnapshot = RoundTrip(SaveTestSnapshots.Create(_definitions));

            ProductionQueueState queue = restoredSnapshot.Buildings.PlacedBuildings[SaveTestSnapshots.FACTORY_INDEX].ProductionQueue;
            Assert.That(queue.Slots.Count, Is.EqualTo(2));
            Assert.That(queue.Slots[SaveTestSnapshots.BUSY_SLOT_INDEX].Recipe, Is.SameAs(_definitions.SteelRecipe));
            Assert.That(queue.Slots[SaveTestSnapshots.BUSY_SLOT_INDEX].TicksDone, Is.EqualTo(SaveTestSnapshots.SLOT_TICKS_DONE));
            Assert.That(queue.Slots[SaveTestSnapshots.BUSY_SLOT_INDEX].TicksNeeded, Is.EqualTo(SaveTestDefinitions.STEEL_TICKS));
            Assert.That(queue.Slots[SaveTestSnapshots.IDLE_SLOT_INDEX].Recipe, Is.Null);
        }

        [Test]
        public void ToSnapshot_SavedSnapshot_KeepsMiningProgress()
        {
            ColonySnapshot restoredSnapshot = RoundTrip(SaveTestSnapshots.Create(_definitions));

            PlacedBuildingState drill = restoredSnapshot.Buildings.PlacedBuildings[SaveTestSnapshots.DRILL_INDEX];
            Assert.That(drill.Definition, Is.SameAs(_definitions.Drill));
            Assert.That(drill.MiningCycle.TicksDone, Is.EqualTo(SaveTestSnapshots.MINING_TICKS_DONE));
            Assert.That(drill.MiningCycle.TicksNeeded, Is.EqualTo(SaveTestDefinitions.MINING_CYCLE_TICKS));
        }

        [Test]
        public void ToSnapshot_BuildingOnNoDeposit_HasNoMiningCycle()
        {
            ColonySnapshot restoredSnapshot = RoundTrip(SaveTestSnapshots.Create(_definitions));

            Assert.That(restoredSnapshot.Buildings.PlacedBuildings[SaveTestSnapshots.HOUSE_INDEX].MiningCycle, Is.Null);
        }

        [Test]
        public void ToSnapshot_SavedSnapshot_KeepsPowerAndColonists()
        {
            ColonySnapshot restoredSnapshot = RoundTrip(SaveTestSnapshots.Create(_definitions));

            Assert.That(restoredSnapshot.Power.IsPowered, Is.True);
            Assert.That(restoredSnapshot.Power.PendingEnergyPieces, Is.EqualTo(SaveTestSnapshots.PENDING_ENERGY_PIECES));
            Assert.That(restoredSnapshot.Population.ColonistCount, Is.EqualTo(SaveTestSnapshots.COLONIST_COUNT));
            Assert.That(restoredSnapshot.Population.IsLost, Is.False);
        }

        [Test]
        public void ToSnapshot_UnknownResource_ThrowsSaveFileExceptionNamingIt()
        {
            ColonySnapshot snapshot = SaveTestSnapshots.Create(
                SaveTestSnapshots.CreateStorage(_definitions, _definitions.CreateUnknownResource()),
                SaveTestSnapshots.CreateBuildings(
                    _definitions, _definitions.House, _definitions.SteelRecipe, _definitions.SteelRecipe));

            SaveFileException exception = Assert.Throws<SaveFileException>(() => RoundTrip(snapshot));
            Assert.That(exception.Message, Does.Contain(SaveTestDefinitions.UNKNOWN_RESOURCE_ID));
        }

        [Test]
        public void ToSnapshot_UnknownBuilding_ThrowsSaveFileExceptionNamingIt()
        {
            ColonySnapshot snapshot = CreateSnapshotWithBuildings(
                _definitions.CreateUnknownBuilding(), _definitions.SteelRecipe, _definitions.SteelRecipe);

            SaveFileException exception = Assert.Throws<SaveFileException>(() => RoundTrip(snapshot));
            Assert.That(exception.Message, Does.Contain(SaveTestDefinitions.UNKNOWN_BUILDING_ID));
        }

        [Test]
        public void ToSnapshot_UnknownRecipeInOrder_ThrowsSaveFileExceptionNamingIt()
        {
            ColonySnapshot snapshot = CreateSnapshotWithBuildings(
                _definitions.House, _definitions.CreateUnknownRecipe(), _definitions.SteelRecipe);

            SaveFileException exception = Assert.Throws<SaveFileException>(() => RoundTrip(snapshot));
            Assert.That(exception.Message, Does.Contain(SaveTestDefinitions.UNKNOWN_RECIPE_ID).And.Contain("order 1"));
        }

        [Test]
        public void ToSnapshot_UnknownRecipeInSlot_ThrowsSaveFileExceptionNamingIt()
        {
            ColonySnapshot snapshot = CreateSnapshotWithBuildings(
                _definitions.House, _definitions.SteelRecipe, _definitions.CreateUnknownRecipe());

            SaveFileException exception = Assert.Throws<SaveFileException>(() => RoundTrip(snapshot));
            Assert.That(exception.Message, Does.Contain(SaveTestDefinitions.UNKNOWN_RECIPE_ID).And.Contain("slot 1"));
        }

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
