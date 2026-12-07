using System;
using System.Collections.Generic;
using Colony.Data;
using Colony.EditorTools;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Colony.Tests.EditorTools
{
    /// <summary>
    /// The finder on small hand-made maps and a grid of 4 x 4 cells of 10 m centred on the
    /// origin, with the build level at 3 m: cell (0, 0) spans -20 m to -10 m on both axes.
    /// </summary>
    public sealed class MapObstacleFinderTests
    {
        private const float CELL_SIZE_METRES = 10f;
        private const int COLUMN_COUNT = 4;
        private const int ROW_COUNT = 4;
        private const float BUILD_LEVEL_HEIGHT_METRES = 3f;
        private const float ABOVE_BUILD_LEVEL_METRES = 5f;
        private const float BELOW_BUILD_LEVEL_METRES = 1f;
        private const string LIT_SHADER_NAME = "Universal Render Pipeline/Lit";

        private static readonly Material[] NO_MATERIALS = new Material[0];
        private static readonly RectInt FIRST_CELL = new RectInt(0, 0, 1, 1);
        private static readonly RectInt LAST_CELL = new RectInt(3, 3, 1, 1);

        // Carries a mesh made around the middle of the first cell into the last cell, and
        // lifts it from below the build level to above it.
        private static readonly Vector3 MOVE_TO_LAST_CELL_AND_UP = new Vector3(30f, 4f, 30f);

        private readonly List<Object> _createdObjectList = new List<Object>();

        private BuildGridSettings _gridSettings;
        private GameObject _mapRoot;

        [SetUp]
        public void CreateGridAndEmptyMap()
        {
            _gridSettings = Track(BuildGridSettings.CreateForTests(
                CELL_SIZE_METRES,
                COLUMN_COUNT,
                ROW_COUNT,
                BUILD_LEVEL_HEIGHT_METRES));
            _mapRoot = Track(new GameObject("Test map"));
        }

        [TearDown]
        public void DestroyCreatedObjects()
        {
            for (int i = 0; i < _createdObjectList.Count; i++)
            {
                Object.DestroyImmediate(_createdObjectList[i]);
            }

            _createdObjectList.Clear();
        }

        [Test]
        public void FindObstacleAreas_NoMap_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => MapObstacleFinder.FindObstacleAreas(null, _gridSettings, NO_MATERIALS));
        }

        [Test]
        public void FindObstacleAreas_NoGridSettings_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => MapObstacleFinder.FindObstacleAreas(_mapRoot, null, NO_MATERIALS));
        }

        [Test]
        public void FindObstacleAreas_NoMaterialList_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => MapObstacleFinder.FindObstacleAreas(_mapRoot, _gridSettings, null));
        }

        [Test]
        public void FindObstacleAreas_MapWithoutMeshes_ReturnsNothing()
        {
            Assert.That(FindObstacleAreas(), Is.Empty);
        }

        [Test]
        public void FindObstacleAreas_MeshAboveBuildLevel_ReturnsItsCell()
        {
            AddMeshInFirstCell(ABOVE_BUILD_LEVEL_METRES);

            Assert.That(FindObstacleAreas(), Is.EqualTo(new[] { FIRST_CELL }));
        }

        [Test]
        public void FindObstacleAreas_MeshBelowBuildLevel_ReturnsNothing()
        {
            AddMeshInFirstCell(BELOW_BUILD_LEVEL_METRES);

            Assert.That(FindObstacleAreas(), Is.Empty);
        }

        [Test]
        public void FindObstacleAreas_MeshMovedInTheScene_MeasuresItWhereItStands()
        {
            GameObject meshObject = AddMeshInFirstCell(BELOW_BUILD_LEVEL_METRES);
            meshObject.transform.position = MOVE_TO_LAST_CELL_AND_UP;

            Assert.That(FindObstacleAreas(), Is.EqualTo(new[] { LAST_CELL }));
        }

        [Test]
        public void FindObstacleAreas_LowMeshWithAlwaysBlockingMaterial_ReturnsItsCell()
        {
            Material ice = CreateMaterial();
            GameObject meshObject = AddMeshInFirstCell(BELOW_BUILD_LEVEL_METRES);
            meshObject.GetComponent<MeshRenderer>().sharedMaterial = ice;

            Assert.That(FindObstacleAreas(ice), Is.EqualTo(new[] { FIRST_CELL }));
        }

        [Test]
        public void FindObstacleAreas_LowMeshWithAnotherMaterial_ReturnsNothing()
        {
            Material ice = CreateMaterial();
            GameObject meshObject = AddMeshInFirstCell(BELOW_BUILD_LEVEL_METRES);
            meshObject.GetComponent<MeshRenderer>().sharedMaterial = CreateMaterial();

            Assert.That(FindObstacleAreas(ice), Is.Empty);
        }

        private List<RectInt> FindObstacleAreas(params Material[] alwaysBlockingMaterialArray)
        {
            return MapObstacleFinder.FindObstacleAreas(_mapRoot, _gridSettings, alwaysBlockingMaterialArray);
        }

        // A small triangle around the middle of cell (0, 0), flat at the given height, on a
        // child object of the map, the way the tiles hang under the map model.
        private GameObject AddMeshInFirstCell(float heightMetres)
        {
            Mesh mesh = Track(new Mesh());
            mesh.vertices = new[]
            {
                new Vector3(-16f, heightMetres, -16f),
                new Vector3(-14f, heightMetres, -16f),
                new Vector3(-15f, heightMetres, -14f),
            };

            GameObject meshObject = new GameObject("Test mesh", typeof(MeshFilter), typeof(MeshRenderer));
            meshObject.transform.SetParent(_mapRoot.transform, worldPositionStays: false);
            meshObject.GetComponent<MeshFilter>().sharedMesh = mesh;
            return meshObject;
        }

        private Material CreateMaterial()
        {
            return Track(new Material(Shader.Find(LIT_SHADER_NAME)));
        }

        private TObject Track<TObject>(TObject createdObject)
            where TObject : Object
        {
            _createdObjectList.Add(createdObject);
            return createdObject;
        }
    }
}
