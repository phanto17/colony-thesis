using System.Collections.Generic;
using UnityEngine;

namespace Colony.Data
{
    /// <summary>
    /// Size of the building grid and the single height at which every building stands.
    /// </summary>
    [CreateAssetMenu(fileName = "BuildGridSettings", menuName = "Colony/Build Grid Settings")]
    public sealed class BuildGridSettings : ScriptableObject
    {
        /// <summary>Smallest number of columns or rows valid data may hold.</summary>
        public const int MIN_CELL_COUNT = 1;

        private const string LABEL = "Build grid settings";

        [SerializeField] private float _cellSizeMetres;
        [SerializeField] private int _columnCount;
        [SerializeField] private int _rowCount;
        [SerializeField] private float _buildLevelHeightMetres;

        /// <summary>Length of one side of a square grid cell.</summary>
        public float CellSizeMetres => _cellSizeMetres;

        /// <summary>Number of cells along the X axis.</summary>
        public int ColumnCount => _columnCount;

        /// <summary>Number of cells along the Z axis.</summary>
        public int RowCount => _rowCount;

        /// <summary>
        /// World height of the floor of every building. Terrain below it is bridged by the
        /// slabs and piles that are part of the building models.
        /// </summary>
        public float BuildLevelHeightMetres => _buildLevelHeightMetres;

        /// <summary>
        /// Checks the numbers and describes every problem found, one sentence each. An empty
        /// list means the settings are valid. Changes nothing.
        /// </summary>
        public IReadOnlyList<string> Validate()
        {
            List<string> problemList = new List<string>();
            bool isCellSizeValid = _cellSizeMetres > 0f && float.IsFinite(_cellSizeMetres);
            if (!isCellSizeValid)
            {
                problemList.Add(
                    $"{LABEL} '{name}': the cell size is {_cellSizeMetres} m; it must be a number above 0.");
            }

            if (_columnCount < MIN_CELL_COUNT || _rowCount < MIN_CELL_COUNT)
            {
                problemList.Add(
                    $"{LABEL} '{name}': the grid is {_columnCount} × {_rowCount} cells; both sides must be " +
                    $"at least {MIN_CELL_COUNT}.");
            }

            if (!float.IsFinite(_buildLevelHeightMetres))
            {
                problemList.Add(
                    $"{LABEL} '{name}': the build level height is {_buildLevelHeightMetres} m; it must be a number.");
            }

            return problemList;
        }

        internal static BuildGridSettings CreateForTests(int columnCount, int rowCount)
        {
            BuildGridSettings settings = CreateInstance<BuildGridSettings>();
            settings.name = nameof(BuildGridSettings);
            settings._columnCount = columnCount;
            settings._rowCount = rowCount;
            return settings;
        }

        internal static BuildGridSettings CreateForTests(
            float cellSizeMetres,
            int columnCount,
            int rowCount,
            float buildLevelHeightMetres)
        {
            BuildGridSettings settings = CreateForTests(columnCount, rowCount);
            settings._cellSizeMetres = cellSizeMetres;
            settings._buildLevelHeightMetres = buildLevelHeightMetres;
            return settings;
        }
    }
}
