using System;

namespace Colony.Building
{
    /// <summary>
    /// Converts between positions in metres and grid cells. The grid is centred on the
    /// origin of the build level, so cell (0, 0) lies in the corner with the lowest X and Z.
    /// </summary>
    public sealed class BuildGridGeometry
    {
        private const float HALF = 0.5f;
        private const int SINGLE_CELL = 1;

        private readonly int _gridColumnCount;
        private readonly int _gridRowCount;

        public BuildGridGeometry(float cellSizeMetres, int columnCount, int rowCount)
        {
            if (!IsPositiveFiniteNumber(cellSizeMetres))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(cellSizeMetres),
                    cellSizeMetres,
                    "The cell size must be a positive number of metres.");
            }

            GridSizeCheck.RequireAtLeastOneCellEachWay(columnCount, rowCount);
            CellSizeMetres = cellSizeMetres;
            _gridColumnCount = columnCount;
            _gridRowCount = rowCount;
        }

        public float CellSizeMetres { get; }

        /// <summary>
        /// Returns the footprint of the given size whose centre is nearest to the point.
        /// The result may lie partly or fully outside the grid; <see cref="BuildGrid"/> decides
        /// whether it is allowed.
        /// </summary>
        public GridArea GetAreaCenteredAt(GroundPoint point, int columnCount, int rowCount)
        {
            int originColumn = GetNearestOriginIndex(point.XMetres, columnCount, _gridColumnCount);
            int originRow = GetNearestOriginIndex(point.ZMetres, rowCount, _gridRowCount);
            return new GridArea(new GridCell(originColumn, originRow), columnCount, rowCount);
        }

        /// <summary>
        /// Returns the cell the point lies in. A point exactly on a border belongs to the cell
        /// with the higher index. The cell may lie outside the grid.
        /// </summary>
        public GridCell GetCellAt(GroundPoint point)
        {
            return GetAreaCenteredAt(point, SINGLE_CELL, SINGLE_CELL).Origin;
        }

        /// <summary>Returns the centre of the area in metres.</summary>
        public GroundPoint GetCenter(GridArea area)
        {
            float centerXMetres = GetCenterMetres(area.Origin.Column, area.ColumnCount, _gridColumnCount);
            float centerZMetres = GetCenterMetres(area.Origin.Row, area.RowCount, _gridRowCount);
            return new GroundPoint(centerXMetres, centerZMetres);
        }

        private static bool IsPositiveFiniteNumber(float value)
        {
            return value > 0f && !float.IsInfinity(value);
        }

        private int GetNearestOriginIndex(float metresFromGridCenter, int footprintCells, int gridCells)
        {
            float cellsFromGridEdge = (metresFromGridCenter / CellSizeMetres) + (gridCells * HALF);
            float originInCells = cellsFromGridEdge - (footprintCells * HALF);

            // Floor(value + half) rounds a tie upward every time; Math.Round would round ties
            // to the even number and make the footprint jump unevenly at cell borders.
            return (int)MathF.Floor(originInCells + HALF);
        }

        private float GetCenterMetres(int originIndex, int footprintCells, int gridCells)
        {
            float centerInCells = originIndex + (footprintCells * HALF);
            return (centerInCells - (gridCells * HALF)) * CellSizeMetres;
        }
    }
}
