using System;

namespace Colony.Building
{
    /// <summary>
    /// Remembers which building covers each grid cell.
    /// </summary>
    public sealed class BuildGrid
    {
        private const int MIN_CELL_COUNT = 1;

        // Null means the cell is free.
        private readonly PlacedBuilding[,] _buildingByCell;

        public BuildGrid(int columnCount, int rowCount)
        {
            if (columnCount < MIN_CELL_COUNT)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(columnCount),
                    columnCount,
                    "The grid must have at least one column.");
            }

            if (rowCount < MIN_CELL_COUNT)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(rowCount),
                    rowCount,
                    "The grid must have at least one row.");
            }

            ColumnCount = columnCount;
            RowCount = rowCount;
            _buildingByCell = new PlacedBuilding[columnCount, rowCount];
        }

        public int ColumnCount { get; }

        public int RowCount { get; }

        public PlacementResult CheckPlacement(GridArea area)
        {
            if (!Contains(area))
            {
                return PlacementResult.OutsideGrid;
            }

            if (HasOccupiedCell(area))
            {
                return PlacementResult.Occupied;
            }

            return PlacementResult.Allowed;
        }

        /// <summary>
        /// Marks every cell of the building's area as covered by it. Call
        /// <see cref="CheckPlacement"/> first: occupying an area that is not allowed is a
        /// programming error.
        /// </summary>
        public void Occupy(PlacedBuilding building)
        {
            if (building == null)
            {
                throw new ArgumentNullException(nameof(building));
            }

            GridArea area = building.Area;
            PlacementResult result = CheckPlacement(area);
            if (result != PlacementResult.Allowed)
            {
                throw new InvalidOperationException($"Cannot occupy {area}: {result}.");
            }

            SetBuildingOnArea(area, building);
        }

        /// <summary>
        /// Frees every cell the building covers. Vacating a building that does not stand on
        /// the grid is a programming error.
        /// </summary>
        public void Vacate(PlacedBuilding building)
        {
            if (building == null)
            {
                throw new ArgumentNullException(nameof(building));
            }

            if (!Contains(building.Area) || !IsWhollyCoveredBy(building))
            {
                throw new InvalidOperationException(
                    $"Cannot vacate {building.Area}: the building does not stand there.");
            }

            SetBuildingOnArea(building.Area, null);
        }

        public bool IsOccupied(GridCell cell)
        {
            if (!Contains(cell))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(cell),
                    cell,
                    $"The cell is outside the {ColumnCount}x{RowCount} grid.");
            }

            return _buildingByCell[cell.Column, cell.Row] != null;
        }

        /// <summary>
        /// Finds the building covering the cell. Returns false when the cell is free or lies
        /// outside the grid, since the pointer can be anywhere on the build level.
        /// </summary>
        public bool TryGetBuildingAt(GridCell cell, out PlacedBuilding building)
        {
            building = Contains(cell) ? _buildingByCell[cell.Column, cell.Row] : null;
            return building != null;
        }

        private bool Contains(GridCell cell)
        {
            return cell.Column >= 0
                && cell.Column < ColumnCount
                && cell.Row >= 0
                && cell.Row < RowCount;
        }

        private bool Contains(GridArea area)
        {
            return area.Origin.Column >= 0
                && area.EndColumn <= ColumnCount
                && area.Origin.Row >= 0
                && area.EndRow <= RowCount;
        }

        private bool HasOccupiedCell(GridArea area)
        {
            for (int column = area.Origin.Column; column < area.EndColumn; column++)
            {
                for (int row = area.Origin.Row; row < area.EndRow; row++)
                {
                    if (_buildingByCell[column, row] != null)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private bool IsWhollyCoveredBy(PlacedBuilding building)
        {
            GridArea area = building.Area;
            for (int column = area.Origin.Column; column < area.EndColumn; column++)
            {
                for (int row = area.Origin.Row; row < area.EndRow; row++)
                {
                    if (_buildingByCell[column, row] != building)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private void SetBuildingOnArea(GridArea area, PlacedBuilding building)
        {
            for (int column = area.Origin.Column; column < area.EndColumn; column++)
            {
                for (int row = area.Origin.Row; row < area.EndRow; row++)
                {
                    _buildingByCell[column, row] = building;
                }
            }
        }
    }
}
