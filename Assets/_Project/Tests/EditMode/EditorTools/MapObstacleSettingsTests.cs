using System.Collections.Generic;
using Colony.Data;
using Colony.EditorTools;
using Colony.Tests.Data;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Colony.Tests.EditorTools
{
    public sealed class MapObstacleSettingsTests
    {
        private const int GRID_COLUMNS = 4;
        private const int GRID_ROWS = 4;
        private const int REQUIRED_REFERENCE_COUNT = 4;
        private const string LIT_SHADER_NAME = "Universal Render Pipeline/Lit";

        private readonly DataTestObjects _objects = new DataTestObjects();
        private readonly List<Object> _createdObjectList = new List<Object>();

        private GameObject _mapModel;
        private Material _ice;
        private BuildGridSettings _gridSettings;
        private MapLayout _layout;
        private GameDatabase _database;

        [SetUp]
        public void CreateEverythingTheSettingsPointAt()
        {
            _mapModel = Track(new GameObject("Test map model"));
            _ice = Track(new Material(Shader.Find(LIT_SHADER_NAME)));
            _gridSettings = _objects.CreateGridSettings(GRID_COLUMNS, GRID_ROWS);
            _layout = _objects.CreateMapLayout(null, null);
            _database = _objects.CreateDatabase(
                new[] { _objects.CreateResource("iron") },
                new[] { _objects.CreateBuilding("silo") });
        }

        [TearDown]
        public void DestroyCreatedObjects()
        {
            _objects.DestroyAll();
            for (int i = 0; i < _createdObjectList.Count; i++)
            {
                Object.DestroyImmediate(_createdObjectList[i]);
            }

            _createdObjectList.Clear();
        }

        [Test]
        public void Validate_EverythingChosen_ReturnsNoProblems()
        {
            MapObstacleSettings settings = Track(MapObstacleSettings.CreateForTests(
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
            MapObstacleSettings settings = Track(MapObstacleSettings.CreateForTests(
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
            MapObstacleSettings settings = Track(MapObstacleSettings.CreateForTests(null, null, null, null, null));

            Assert.That(settings.Validate(), Has.Count.EqualTo(REQUIRED_REFERENCE_COUNT));
        }

        [Test]
        public void Validate_EmptyMaterialSlot_ReportsIt()
        {
            MapObstacleSettings settings = Track(MapObstacleSettings.CreateForTests(
                _mapModel,
                new Material[] { null },
                _gridSettings,
                _layout,
                _database));

            Assert.That(settings.Validate(), Has.Count.EqualTo(1));
        }

        private TObject Track<TObject>(TObject createdObject)
            where TObject : Object
        {
            _createdObjectList.Add(createdObject);
            return createdObject;
        }
    }
}
