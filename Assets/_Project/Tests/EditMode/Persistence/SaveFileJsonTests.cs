using System;
using Colony.Building;
using Colony.Data;
using Colony.Economy;
using Colony.Persistence;
using NUnit.Framework;

namespace Colony.Tests.Persistence
{
    /// <summary>
    /// The colony written as JSON text and read back through <see cref="SaveFileConverter"/>:
    /// everything survives the text, including what JsonUtility cannot write directly (a
    /// building with no queue, an idle slot), and text that is not a save file of this version
    /// is rejected.
    /// </summary>
    public sealed class SaveFileJsonTests
    {
        // Files of this version count building cells on the old 100 x 100 grid.
        private const int FORMAT_VERSION_BEFORE_MAP_GRID = 1;

        // Files of this version hold drills without a mining cycle.
        private const int FORMAT_VERSION_BEFORE_MINING = 2;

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
        public void FromJson_TextFromToJson_KeepsTickCountPowerAndColonists()
        {
            ColonySnapshot restoredSnapshot = ThroughText(SaveTestSnapshots.Create(_definitions));

            Assert.That(restoredSnapshot.TickCount, Is.EqualTo(SaveTestSnapshots.TICK_COUNT));
            Assert.That(restoredSnapshot.Power.IsPowered, Is.True);
            Assert.That(restoredSnapshot.Power.PendingEnergyPieces, Is.EqualTo(SaveTestSnapshots.PENDING_ENERGY_PIECES));
            Assert.That(restoredSnapshot.Population.ColonistCount, Is.EqualTo(SaveTestSnapshots.COLONIST_COUNT));
        }

        [Test]
        public void FromJson_TextFromToJson_KeepsStoredAmounts()
        {
            ColonySnapshot restoredSnapshot = ThroughText(SaveTestSnapshots.Create(_definitions));

            Assert.That(restoredSnapshot.Storage.StoredAmounts.Count, Is.EqualTo(2));
            Assert.That(restoredSnapshot.Storage.StoredAmounts[0].Resource, Is.SameAs(_definitions.Iron));
            Assert.That(restoredSnapshot.Storage.StoredAmounts[0].Amount, Is.EqualTo(SaveTestSnapshots.IRON_AMOUNT));
        }

        [Test]
        public void FromJson_TextFromToJson_KeepsBuildingsAndQueue()
        {
            ColonySnapshot restoredSnapshot = ThroughText(SaveTestSnapshots.Create(_definitions));

            PlacedBuildingState factory = restoredSnapshot.Buildings.PlacedBuildings[SaveTestSnapshots.FACTORY_INDEX];
            Assert.That(factory.Definition, Is.SameAs(_definitions.Factory));
            Assert.That(factory.Origin, Is.EqualTo(SaveTestSnapshots.FACTORY_CELL));
            Assert.That(factory.Level, Is.EqualTo(BuildingDefinition.MAX_LEVEL));
            Assert.That(factory.ProductionQueue.Orders[0].ItemsLeftToStart, Is.EqualTo(SaveTestSnapshots.ORDER_ITEMS));
            Assert.That(factory.ProductionQueue.Slots[SaveTestSnapshots.BUSY_SLOT_INDEX].TicksDone, Is.EqualTo(SaveTestSnapshots.SLOT_TICKS_DONE));
        }

        [Test]
        public void FromJson_BuildingWithoutQueue_HasNoQueue()
        {
            ColonySnapshot restoredSnapshot = ThroughText(SaveTestSnapshots.Create(_definitions));

            Assert.That(restoredSnapshot.Buildings.PlacedBuildings[SaveTestSnapshots.HOUSE_INDEX].ProductionQueue, Is.Null);
        }

        [Test]
        public void FromJson_TextFromToJson_KeepsMiningProgress()
        {
            ColonySnapshot restoredSnapshot = ThroughText(SaveTestSnapshots.Create(_definitions));

            MiningCycleState drillCycle = restoredSnapshot.Buildings.PlacedBuildings[SaveTestSnapshots.DRILL_INDEX].MiningCycle;
            Assert.That(drillCycle.TicksDone, Is.EqualTo(SaveTestSnapshots.MINING_TICKS_DONE));
            Assert.That(drillCycle.TicksNeeded, Is.EqualTo(SaveTestDefinitions.MINING_CYCLE_TICKS));
        }

        [Test]
        public void FromJson_BuildingOnNoDeposit_HasNoMiningCycle()
        {
            ColonySnapshot restoredSnapshot = ThroughText(SaveTestSnapshots.Create(_definitions));

            Assert.That(restoredSnapshot.Buildings.PlacedBuildings[SaveTestSnapshots.HOUSE_INDEX].MiningCycle, Is.Null);
        }

        [Test]
        public void FromJson_IdleSlot_StaysIdle()
        {
            ColonySnapshot restoredSnapshot = ThroughText(SaveTestSnapshots.Create(_definitions));

            ProductionSlotState idleSlot = restoredSnapshot.Buildings.PlacedBuildings[SaveTestSnapshots.FACTORY_INDEX].ProductionQueue.Slots[SaveTestSnapshots.IDLE_SLOT_INDEX];
            Assert.That(idleSlot.Recipe, Is.Null);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void FromJson_NoText_ThrowsSaveFileException(string json)
        {
            Assert.Throws<SaveFileException>(() => _converter.FromJson(json));
        }

        [Test]
        public void FromJson_NotJson_ThrowsSaveFileException()
        {
            Assert.Throws<SaveFileException>(() => _converter.FromJson("this is not a saved game"));
        }

        [Test]
        public void FromJson_EmptyObject_ThrowsSaveFileException()
        {
            Assert.Throws<SaveFileException>(() => _converter.FromJson("{}"));
        }

        [Test]
        public void ToJson_NullFile_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => SaveFileJson.ToJson(null));
        }

        // The text of a real save, cut down to its version and time. Whatever the JSON reader
        // makes of the parts that are not there, the colony must not come out of it.
        [Test]
        public void FromJson_TextWithOnlyVersionAndTime_ThrowsSaveFileException()
        {
            string json = $"{{ \"_formatVersion\": {SaveFile.CURRENT_FORMAT_VERSION}, \"_tickCount\": 5 }}";

            Assert.Throws<SaveFileException>(() => _converter.FromJson(json));
        }

        [Test]
        public void FromJson_OtherFormatVersion_ThrowsSaveFileExceptionNamingBothVersions()
        {
            int nextVersion = SaveFile.CURRENT_FORMAT_VERSION + 1;
            string json = CreateEmptyColonyJson(nextVersion);

            SaveFileException exception = Assert.Throws<SaveFileException>(() => _converter.FromJson(json));
            Assert.That(
                exception.Message,
                Does.Contain(nextVersion.ToString()).And.Contain(SaveFile.CURRENT_FORMAT_VERSION.ToString()));
        }

        [Test]
        public void FromJson_FormatVersionFromBeforeTheMapGrid_ThrowsSaveFileException()
        {
            string json = CreateEmptyColonyJson(FORMAT_VERSION_BEFORE_MAP_GRID);

            Assert.Throws<SaveFileException>(() => _converter.FromJson(json));
        }

        [Test]
        public void FromJson_FormatVersionFromBeforeMining_ThrowsSaveFileException()
        {
            string json = CreateEmptyColonyJson(FORMAT_VERSION_BEFORE_MINING);

            Assert.Throws<SaveFileException>(() => _converter.FromJson(json));
        }

        private static string CreateEmptyColonyJson(int formatVersion)
        {
            return SaveFileJson.ToJson(new SaveFile(
                formatVersion,
                tickCount: 0,
                new SavedResourceAmount[0],
                new SavedBuilding[0],
                new SavedPower(isPowered: true, pendingEnergyPieces: 0),
                new SavedPopulation(colonistCount: 1, isLost: false)));
        }

        private ColonySnapshot ThroughText(ColonySnapshot snapshot)
        {
            return _converter.FromJson(_converter.ToJson(snapshot));
        }
    }
}
