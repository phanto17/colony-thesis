using System;
using Colony.Building;

namespace Colony.EditorTools
{
    /// <summary>
    /// What was measured on the map, cell by cell of the building grid: the highest point
    /// seen in each cell, and whether the cell is blocked whatever its height (crater ice).
    /// From that it answers which cells are obstacles for a given build level.
    /// </summary>
    public sealed class MapHeightSurvey
    {
        private readonly BuildGridGeometry _geometry;
        private readonly int _columnCount;
        private readonly int _rowCount;

        // Null means no point was recorded in the cell.
        private readonly float?[,] _highestPointMetresByCell;
        private readonly bool[,] _isAlwaysBlockedByCell;

        public MapHeightSurvey(float cellSizeMetres, int columnCount, int rowCount)
        {
            // The geometry refuses a cell size or a grid size that makes no sense.
            _geometry = new BuildGridGeometry(cellSizeMetres, columnCount, rowCount);
            _columnCount = columnCount;
            _rowCount = rowCount;
            _highestPointMetresByCell = new float?[columnCount, rowCount];
            _isAlwaysBlockedByCell = new bool[columnCount, rowCount];
        }

        /// <summary>
        /// Notes one measured point of the map: where it lies and how high it is. A cell
        /// keeps only its highest point. Points outside the grid are ignored, because the map
        /// is larger than the grid.
        /// </summary>
        public void RecordPoint(GroundPoint point, float heightMetres)
        {
            if (!float.IsFinite(heightMetres))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(heightMetres),
                    heightMetres,
                    "The height of a measured point must be a number.");
            }

            if (!TryGetCellInGrid(point, out GridCell cell))
            {
                return;
            }

            float? highestSoFarMetres = _highestPointMetresByCell[cell.Column, cell.Row];
            if (!highestSoFarMetres.HasValue || heightMetres > highestSoFarMetres.Value)
            {
                _highestPointMetresByCell[cell.Column, cell.Row] = heightMetres;
            }
        }

        /// <summary>
        /// Blocks the cell the point lies in, whatever heights are recorded there. Points
        /// outside the grid are ignored.
        /// </summary>
        public void BlockCellAt(GroundPoint point)
        {
            if (TryGetCellInGrid(point, out GridCell cell))
            {
                _isAlwaysBlockedByCell[cell.Column, cell.Row] = true;
            }
        }

        /// <summary>
        /// Answers for every cell whether it is an obstacle: it is blocked, or something in it
        /// rises above the build level and would poke through a building's floor. A cell with
        /// nothing recorded is free. The result is indexed by column, then row.
        /// </summary>
        public bool[,] FindObstacleCells(float buildLevelHeightMetres)
        {
            bool[,] isObstacleByCell = new bool[_columnCount, _rowCount];
            for (int column = 0; column < _columnCount; column++)
            {
                for (int row = 0; row < _rowCount; row++)
                {
                    isObstacleByCell[column, row] = IsObstacle(column, row, buildLevelHeightMetres);
                }
            }

            return isObstacleByCell;
        }

        private bool IsObstacle(int column, int row, float buildLevelHeightMetres)
        {
            if (_isAlwaysBlockedByCell[column, row])
            {
                return true;
            }

            float? highestPointMetres = _highestPointMetresByCell[column, row];
            return highestPointMetres.HasValue && highestPointMetres.Value > buildLevelHeightMetres;
        }

        private bool TryGetCellInGrid(GroundPoint point, out GridCell cell)
        {
            cell = _geometry.GetCellAt(point);
            return cell.Column >= 0
                && cell.Column < _columnCount
                && cell.Row >= 0
                && cell.Row < _rowCount;
        }
    }
}
