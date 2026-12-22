using System;

namespace Colony.Building
{
    /// <summary>
    /// Remembers which building covers each grid cell, on top of the ground with its
    /// obstacles and deposits.
    /// </summary>
    public sealed class BuildGrid
    {
        // Null means the cell is free.
        private readonly PlacedBuilding[,] _buildingByCell;

        /// <summary>A grid with plain ground: no obstacles and no deposits. For tests.</summary>
        internal BuildGrid(int columnCount, int rowCount)
            : this(new GroundMap(columnCount, rowCount))
        {
        }

        /// <summary>A grid of the same size as the ground, on top of it.</summary>
        public BuildGrid(GroundMap ground)
        {
            Ground = ground ?? throw new ArgumentNullException(nameof(ground));
            _buildingByCell = new PlacedBuilding[ground.ColumnCount, ground.RowCount];
        }

        /// <summary>The obstacles and deposits under the grid.</summary>
        internal GroundMap Ground { get; }

        internal int ColumnCount => Ground.ColumnCount;

        internal int RowCount => Ground.RowCount;

        public PlacementResult CheckPlacement(GridArea area)
        {
            if (!Ground.Contains(area))
            {
                return PlacementResult.OutsideGrid;
            }

            if (Ground.HasObstacleIn(area))
            {
                return PlacementResult.Obstacle;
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

            if (!Ground.Contains(building.Area) || !IsWhollyCoveredBy(building))
            {
                throw new InvalidOperationException(
                    $"Cannot vacate {building.Area}: the building does not stand there.");
            }

            SetBuildingOnArea(building.Area, null);
        }

        internal bool IsOccupied(GridCell cell)
        {
            if (!Ground.Contains(cell))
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
            building = Ground.Contains(cell) ? _buildingByCell[cell.Column, cell.Row] : null;
            return building != null;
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
