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
            SaveFile file = CreateFile(tickCount: -1);

            Assert.Throws<SaveFileException>(() => _converter.ToSnapshot(file));
        }

        [Test]
        public void ToSnapshot_NoStoredAmountsPart_ThrowsSaveFileExceptionNamingThePart()
        {
            SaveFile file = new SaveFile(
                SaveFile.CURRENT_FORMAT_VERSION,
                tickCount: 0,
                storedAmountArray: null,
                new SavedBuilding[0],
                CreatePower(),
                CreateLivingPopulation());

            AssertRefusedNaming("the stored amounts", file);
        }

        [Test]
        public void ToSnapshot_NoBuildingsPart_ThrowsSaveFileExceptionNamingThePart()
        {
            SaveFile file = new SaveFile(
                SaveFile.CURRENT_FORMAT_VERSION,
                tickCount: 0,
                new SavedResourceAmount[0],
                buildingArray: null,
                CreatePower(),
                CreateLivingPopulation());

            AssertRefusedNaming("the buildings", file);
        }

        [Test]
        public void ToSnapshot_NoPowerPart_ThrowsSaveFileExceptionNamingThePart()
        {
            SaveFile file = new SaveFile(
                SaveFile.CURRENT_FORMAT_VERSION,
                tickCount: 0,
                new SavedResourceAmount[0],
                new SavedBuilding[0],
                power: null,
                CreateLivingPopulation());

            AssertRefusedNaming("the power state", file);
        }

        [Test]
        public void ToSnapshot_NoColonistsPart_ThrowsSaveFileExceptionNamingThePart()
        {
            SaveFile file = new SaveFile(
                SaveFile.CURRENT_FORMAT_VERSION,
                tickCount: 0,
                new SavedResourceAmount[0],
                new SavedBuilding[0],
                CreatePower(),
                population: null);

            AssertRefusedNaming("the colonists", file);
        }

        [Test]
        public void ToSnapshot_EmptyStoredAmountEntry_ThrowsSaveFileExceptionNamingTheEntry()
        {
            SaveFile file = new SaveFile(
                SaveFile.CURRENT_FORMAT_VERSION,
                tickCount: 0,
                new SavedResourceAmount[] { null },
                new SavedBuilding[0],
                CreatePower(),
                CreateLivingPopulation());

            AssertRefusedNaming("stored amount 1", file);
        }

        [Test]
        public void ToSnapshot_EmptyBuildingEntry_ThrowsSaveFileExceptionNamingTheEntry()
        {
            AssertRefusedNaming("building 1", CreateFile(tickCount: 0, new SavedBuilding[] { null }));
        }

        [Test]
        public void ToSnapshot_QueueWithoutOrders_ThrowsSaveFileExceptionNamingThePart()
        {
            SavedProductionQueue queue = new SavedProductionQueue(orderArray: null, new SavedProductionSlot[0]);

            AssertRefusedNaming("the orders of building 1", CreateFileWithFactoryQueue(queue));
        }

        [Test]
        public void ToSnapshot_QueueWithoutSlots_ThrowsSaveFileExceptionNamingThePart()
        {
            SavedProductionQueue queue = new SavedProductionQueue(new SavedProductionOrder[0], slotArray: null);

            AssertRefusedNaming("the slots of building 1", CreateFileWithFactoryQueue(queue));
        }

        [Test]
        public void ToSnapshot_EmptyOrderEntry_ThrowsSaveFileExceptionNamingTheEntry()
        {
            SavedProductionQueue queue = new SavedProductionQueue(
                new SavedProductionOrder[] { null }, new SavedProductionSlot[0]);

            AssertRefusedNaming("order 1", CreateFileWithFactoryQueue(queue));
        }

        [Test]
        public void ToSnapshot_EmptySlotEntry_ThrowsSaveFileExceptionNamingTheEntry()
        {
            SavedProductionQueue queue = new SavedProductionQueue(
                new SavedProductionOrder[0], new SavedProductionSlot[] { null });

            AssertRefusedNaming("slot 1", CreateFileWithFactoryQueue(queue));
        }

        [Test]
        public void ToSnapshot_NullFile_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _converter.ToSnapshot(null));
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
        public void Constructor_DatabaseWithAnEmptyEntry_ThrowsArgumentException()
        {
            DataTestObjects testObjects = new DataTestObjects();
            try
            {
                GameDatabase database = testObjects.CreateDatabase(
                    new ResourceDefinition[] { null },
                    new[] { testObjects.CreateBuilding("house") });

                Assert.Throws<ArgumentException>(() => new SaveFileConverter(database));
            }
            finally
            {
                testObjects.DestroyAll();
            }
        }

        [Test]
        public void ToSaveFile_BuildingWithoutADefinition_ThrowsArgumentException()
        {
            ColonySnapshot snapshot = CreateSnapshotWithBuildings(
                plainBuilding: null, _definitions.SteelRecipe, _definitions.SteelRecipe);

            Assert.Throws<ArgumentException>(() => _converter.ToSaveFile(snapshot));
        }

        [Test]
        public void ToSaveFile_NullSnapshot_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _converter.ToSaveFile(null));
        }

        // A save file of an empty, living colony, apart from what the test passes in.
        private static SaveFile CreateFile(long tickCount, params SavedBuilding[] buildingArray)
        {
            return new SaveFile(
                SaveFile.CURRENT_FORMAT_VERSION,
                tickCount,
                new SavedResourceAmount[0],
                buildingArray,
                CreatePower(),
                CreateLivingPopulation());
        }

        private static SavedPower CreatePower()
        {
            return new SavedPower(isPowered: true, pendingEnergyPieces: 0);
        }

        private static SavedPopulation CreateLivingPopulation()
        {
            return new SavedPopulation(colonistCount: 1, isLost: false);
        }

        private SaveFile CreateFileWithFactoryQueue(SavedProductionQueue queue)
        {
            SavedBuilding factory = new SavedBuilding(
                _definitions.Factory.Id,
                SaveTestSnapshots.FACTORY_CELL.Column,
                SaveTestSnapshots.FACTORY_CELL.Row,
                BuildingDefinition.MIN_LEVEL,
                queue,
                mining: null);
            return CreateFile(tickCount: 0, factory);
        }

        private void AssertRefusedNaming(string expectedPart, SaveFile file)
        {
            SaveFileException exception = Assert.Throws<SaveFileException>(() => _converter.ToSnapshot(file));
            Assert.That(exception.Message, Does.Contain(expectedPart));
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
