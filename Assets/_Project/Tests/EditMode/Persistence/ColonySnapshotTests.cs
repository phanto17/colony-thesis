using System;
using Colony.Persistence;
using NUnit.Framework;

namespace Colony.Tests.Persistence
{
    /// <summary>
    /// Checks that a colony snapshot cannot be made with a part missing or with a time before
    /// the start of the game.
    /// </summary>
    public sealed class ColonySnapshotTests
    {
        private SaveTestDefinitions _definitions;
        private ColonySnapshot _wholeSnapshot;

        [SetUp]
        public void CreateWholeSnapshot()
        {
            _definitions = new SaveTestDefinitions();
            _wholeSnapshot = SaveTestSnapshots.Create(_definitions);
        }

        [TearDown]
        public void DestroyDefinitions()
        {
            _definitions.DestroyAll();
        }

        [Test]
        public void Constructor_NegativeTickCount_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ColonySnapshot(
                tickCount: -1,
                _wholeSnapshot.Storage,
                _wholeSnapshot.Buildings,
                _wholeSnapshot.Power,
                _wholeSnapshot.Population));
        }

        [Test]
        public void Constructor_NullStorage_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new ColonySnapshot(
                SaveTestSnapshots.TICK_COUNT,
                storage: null,
                _wholeSnapshot.Buildings,
                _wholeSnapshot.Power,
                _wholeSnapshot.Population));
        }

        [Test]
        public void Constructor_NullBuildings_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new ColonySnapshot(
                SaveTestSnapshots.TICK_COUNT,
                _wholeSnapshot.Storage,
                buildings: null,
                _wholeSnapshot.Power,
                _wholeSnapshot.Population));
        }

        [Test]
        public void Constructor_NullPower_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new ColonySnapshot(
                SaveTestSnapshots.TICK_COUNT,
                _wholeSnapshot.Storage,
                _wholeSnapshot.Buildings,
                power: null,
                _wholeSnapshot.Population));
        }

        [Test]
        public void Constructor_NullPopulation_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new ColonySnapshot(
                SaveTestSnapshots.TICK_COUNT,
                _wholeSnapshot.Storage,
                _wholeSnapshot.Buildings,
                _wholeSnapshot.Power,
                population: null));
        }
    }
}
