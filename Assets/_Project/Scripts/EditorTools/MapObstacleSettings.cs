using System;
using System.Collections.Generic;
using Colony.Data;
using UnityEngine;

namespace Colony.EditorTools
{
    /// <summary>
    /// What the "Mark Obstacles From Map" command works with: which model is the map, which
    /// of its materials always block building, and the data it reads and writes. Kept as an
    /// asset so the command needs no search by name and nobody has to choose them each time.
    /// </summary>
    [CreateAssetMenu(fileName = "MapObstacleSettings", menuName = "Colony/Map Obstacle Settings")]
    public sealed class MapObstacleSettings : ScriptableObject
    {
        [Tooltip("The map model. Its copy in the open scene is the one that gets measured.")]
        [SerializeField] private GameObject _mapModel;

        [Tooltip("A mesh with one of these materials blocks every cell it lies in, however low it is.")]
        [SerializeField] private Material[] _alwaysBlockingMaterialArray = Array.Empty<Material>();

        [Tooltip("Grid size, cell size and build level the map is measured against.")]
        [SerializeField] private BuildGridSettings _buildGridSettings;

        [Tooltip("The layout whose obstacles the command replaces.")]
        [SerializeField] private MapLayout _mapLayout;

        [Tooltip("Used to check the layout after its obstacles changed.")]
        [SerializeField] private GameDatabase _gameDatabase;

        public GameObject MapModel => _mapModel;

        /// <summary>
        /// Materials whose meshes block every cell they lie in, whatever their height: the
        /// ice in a crater lies below the build level, but nothing may be built on a crater.
        /// </summary>
        public IReadOnlyList<Material> AlwaysBlockingMaterials => _alwaysBlockingMaterialArray;

        public BuildGridSettings BuildGridSettings => _buildGridSettings;

        public MapLayout MapLayout => _mapLayout;

        public GameDatabase GameDatabase => _gameDatabase;

        /// <summary>
        /// Describes every reference that is not filled in, one sentence each. An empty list
        /// means the command can run. Changes nothing.
        /// </summary>
        public IReadOnlyList<string> Validate()
        {
            List<string> problemList = new List<string>();
            ReportIfMissing(_mapModel, "the map model", problemList);
            ReportIfMissing(_buildGridSettings, "the build grid settings", problemList);
            ReportIfMissing(_mapLayout, "the map layout", problemList);
            ReportIfMissing(_gameDatabase, "the game database", problemList);
            for (int i = 0; i < _alwaysBlockingMaterialArray.Length; i++)
            {
                ReportIfMissing(_alwaysBlockingMaterialArray[i], $"always blocking material {i + 1}", problemList);
            }

            return problemList;
        }

        internal static MapObstacleSettings CreateForTests(
            GameObject mapModel,
            Material[] alwaysBlockingMaterialArray,
            BuildGridSettings buildGridSettings,
            MapLayout mapLayout,
            GameDatabase gameDatabase)
        {
            MapObstacleSettings settings = CreateInstance<MapObstacleSettings>();
            settings._mapModel = mapModel;
            settings._alwaysBlockingMaterialArray = alwaysBlockingMaterialArray ?? Array.Empty<Material>();
            settings._buildGridSettings = buildGridSettings;
            settings._mapLayout = mapLayout;
            settings._gameDatabase = gameDatabase;
            return settings;
        }

        private static void ReportIfMissing(UnityEngine.Object reference, string description, List<string> problemList)
        {
            if (reference == null)
            {
                problemList.Add($"Map obstacle settings: {description} is not chosen.");
            }
        }
    }
}
