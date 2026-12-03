using System;
using System.Collections.Generic;
using Colony.Data;
using UnityEngine;

namespace Colony.Building
{
    /// <summary>
    /// What lies on the ground under the building grid: obstacles, which no building may
    /// cover, and deposits, which mining drills need (GDD section 3). Filled once when the
    /// game starts and not changed by placing or removing buildings.
    /// </summary>
    public sealed class GroundMap
    {
        private const int MIN_CELL_COUNT = 1;

        private readonly bool[,] _isObstacleByCell;

        // Null means the cell has no deposit.
        private readonly DepositDefinition[,] _depositByCell;

        public GroundMap(int columnCount, int rowCount)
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
            _isObstacleByCell = new bool[columnCount, rowCount];
            _depositByCell = new DepositDefinition[columnCount, rowCount];
        }

        public int ColumnCount { get; }

        public int RowCount { get; }

        /// <summary>
        /// Builds the ground from a map layout. Check the layout with
        /// <see cref="MapLayout.Validate"/> first: an invalid layout throws here.
        /// </summary>
        public static GroundMap Create(MapLayout layout, int columnCount, int rowCount)
        {
            if (layout == null)
            {
                throw new ArgumentNullException(nameof(layout));
            }

            GroundMap ground = new GroundMap(columnCount, rowCount);
            IReadOnlyList<RectInt> obstacleAreaList = layout.ObstacleAreas;
            for (int i = 0; i < obstacleAreaList.Count; i++)
            {
                ground.AddObstacle(ToGridArea(obstacleAreaList[i]));
            }

            IReadOnlyList<DepositPlacement> depositPlacementList = layout.DepositPlacements;
            for (int i = 0; i < depositPlacementList.Count; i++)
            {
                DepositPlacement placement = depositPlacementList[i];
                ground.AddDeposit(ToGridArea(placement.Cells), placement.Deposit);
            }

            return ground;
        }

        /// <summary>
        /// Marks every cell of the area as an obstacle. The area must lie inside the grid on
        /// cells with nothing on them yet.
        /// </summary>
        public void AddObstacle(GridArea area)
        {
            CheckAreaIsFreeGround(area);
            for (int column = area.Origin.Column; column < area.EndColumn; column++)
            {
                for (int row = area.Origin.Row; row < area.EndRow; row++)
                {
                    _isObstacleByCell[column, row] = true;
                }
            }
        }

        /// <summary>
        /// Puts the deposit on every cell of the area. The area must lie inside the grid on
        /// cells with nothing on them yet.
        /// </summary>
        public void AddDeposit(GridArea area, DepositDefinition deposit)
        {
            if (deposit == null)
            {
                throw new ArgumentNullException(nameof(deposit));
            }

            CheckAreaIsFreeGround(area);
            for (int column = area.Origin.Column; column < area.EndColumn; column++)
            {
                for (int row = area.Origin.Row; row < area.EndRow; row++)
                {
                    _depositByCell[column, row] = deposit;
                }
            }
        }

        public bool Contains(GridCell cell)
        {
            return cell.Column >= 0
                && cell.Column < ColumnCount
                && cell.Row >= 0
                && cell.Row < RowCount;
        }

        public bool Contains(GridArea area)
        {
            return area.Origin.Column >= 0
                && area.EndColumn <= ColumnCount
                && area.Origin.Row >= 0
                && area.EndRow <= RowCount;
        }

        public bool IsObstacle(GridCell cell)
        {
            CheckCellIsInside(cell);
            return _isObstacleByCell[cell.Column, cell.Row];
        }

        /// <summary>
        /// Finds the deposit on the cell. Returns false when the cell has none or lies outside
        /// the grid.
        /// </summary>
        public bool TryGetDepositAt(GridCell cell, out DepositDefinition deposit)
        {
            deposit = Contains(cell) ? _depositByCell[cell.Column, cell.Row] : null;
            return deposit != null;
        }

        /// <summary>Answers whether at least one cell of the area is an obstacle.</summary>
        public bool HasObstacleIn(GridArea area)
        {
            CheckAreaIsInside(area);
            for (int column = area.Origin.Column; column < area.EndColumn; column++)
            {
                for (int row = area.Origin.Row; row < area.EndRow; row++)
                {
                    if (_isObstacleByCell[column, row])
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Answers whether every cell of the area lies on this kind of deposit, the rule for
        /// mining drills (decided 2026-12-03). False when part of the area is outside the grid.
        /// </summary>
        public bool IsCoveredByDeposit(GridArea area, DepositDefinition deposit)
        {
            if (deposit == null)
            {
                throw new ArgumentNullException(nameof(deposit));
            }

            if (!Contains(area))
            {
                return false;
            }

            for (int column = area.Origin.Column; column < area.EndColumn; column++)
            {
                for (int row = area.Origin.Row; row < area.EndRow; row++)
                {
                    if (_depositByCell[column, row] != deposit)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private static GridArea ToGridArea(RectInt cells)
        {
            return new GridArea(new GridCell(cells.x, cells.y), cells.width, cells.height);
        }

        private void CheckCellIsInside(GridCell cell)
        {
            if (!Contains(cell))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(cell),
                    cell,
                    $"The cell is outside the {ColumnCount}x{RowCount} grid.");
            }
        }

        private void CheckAreaIsInside(GridArea area)
        {
            if (!Contains(area))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(area),
                    area,
                    $"The area is outside the {ColumnCount}x{RowCount} grid.");
            }
        }

        private void CheckAreaIsFreeGround(GridArea area)
        {
            CheckAreaIsInside(area);
            for (int column = area.Origin.Column; column < area.EndColumn; column++)
            {
                for (int row = area.Origin.Row; row < area.EndRow; row++)
                {
                    if (_isObstacleByCell[column, row] || _depositByCell[column, row] != null)
                    {
                        throw new InvalidOperationException(
                            $"Cannot add {area}: column {column}, row {row} already has an obstacle or a deposit.");
                    }
                }
            }
        }
    }
}
