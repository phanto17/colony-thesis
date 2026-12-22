using Colony.Data;
using Colony.EditorTools;
using Colony.Tests.Data;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Colony.Tests.EditorTools
{
    /// <summary>
    /// Checks that the settings of the obstacle command report every reference that is still
    /// empty, so the command cannot start half configured.
    /// </summary>
    public sealed class MapObstacleSettingsTests
    {
        private const int COLUMN_COUNT = 4;
        private const int ROW_COUNT = 4;
        private const int REQUIRED_REFERENCE_COUNT = 4;

        private readonly DataTestObjects _testObjects = new DataTestObjects();
        private readonly TestObjectTracker _tracker = new TestObjectTracker();

        private GameObject _mapModel;
        private Material _ice;
        private BuildGridSettings _gridSettings;
        private MapLayout _layout;
        private GameDatabase _database;

        [SetUp]
        public void CreateEverythingTheSettingsPointAt()
        {
            _mapModel = _tracker.Track(new GameObject("Test map model"));
            _ice = TestMaterials.CreateLit(_tracker);
            _gridSettings = _testObjects.CreateGridSettings(COLUMN_COUNT, ROW_COUNT);
            _layout = _testObjects.CreateMapLayout(null, null);
            _database = _testObjects.CreateDatabase(
                new[] { _testObjects.CreateResource("iron") },
                new[] { _testObjects.CreateBuilding("silo") });
        }

        [TearDown]
        public void DestroyCreatedObjects()
        {
            _testObjects.DestroyAll();
            _tracker.DestroyAll();
        }

        [Test]
        public void Validate_EverythingChosen_ReturnsNoProblems()
        {
            MapObstacleSettings settings = _tracker.Track(MapObstacleSettings.CreateForTests(
                _mapModel,
                new[] { _ice },
                _gridSettings,
                _layout,
                _database));

            Assert.That(settings.Validate(), Is.Empty);
        }

        [Test]
        public void Validate_NoAlwaysBlockingMaterials_ReturnsNoProblems()
        {
            MapObstacleSettings settings = _tracker.Track(MapObstacleSettings.CreateForTests(
                _mapModel,
                null,
                _gridSettings,
                _layout,
                _database));

            Assert.That(settings.Validate(), Is.Empty);
        }

        [Test]
        public void Validate_NothingChosen_ReportsEveryRequiredReference()
        {
            MapObstacleSettings settings = _tracker.Track(MapObstacleSettings.CreateForTests(null, null, null, null, null));

            Assert.That(settings.Validate(), Has.Count.EqualTo(REQUIRED_REFERENCE_COUNT));
        }

        [Test]
        public void Validate_EmptyMaterialSlot_ReportsIt()
        {
            MapObstacleSettings settings = _tracker.Track(MapObstacleSettings.CreateForTests(
                _mapModel,
                new Material[] { null },
                _gridSettings,
                _layout,
                _database));

            Assert.That(settings.Validate(), Has.Count.EqualTo(1));
        }
    }
}
