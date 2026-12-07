using System;
using System.Collections.Generic;
using UnityEngine;

namespace Colony.EditorTools
{
    /// <summary>
    /// Joins obstacle cells into rectangles, the form a map layout stores them in. A rock
    /// that covers six cells then takes one entry in the layout instead of six.
    /// </summary>
    public static class ObstacleRectangles
    {
        private const int SINGLE_CELL = 1;

        /// <summary>
        /// Returns rectangles (x = first column, y = first row) that together cover exactly
        /// the marked cells, none of them twice. The cells are indexed by column, then row.
        /// </summary>
        public static List<RectInt> Merge(bool[,] isObstacleByCell)
        {
            if (isObstacleByCell == null)
            {
                throw new ArgumentNullException(nameof(isObstacleByCell));
            }

            // Cells leave this copy as rectangles take them, so no cell is covered twice.
            bool[,] isWaitingByCell = (bool[,])isObstacleByCell.Clone();
            int columnCount = isWaitingByCell.GetLength(0);
            int rowCount = isWaitingByCell.GetLength(1);
            List<RectInt> rectangleList = new List<RectInt>();
            for (int row = 0; row < rowCount; row++)
            {
                for (int column = 0; column < columnCount; column++)
                {
                    if (isWaitingByCell[column, row])
                    {
                        RectInt rectangle = GrowRectangleFrom(column, row, isWaitingByCell);
                        ClearCells(rectangle, isWaitingByCell);
                        rectangleList.Add(rectangle);
                    }
                }
            }

            return rectangleList;
        }

        // Takes the unbroken run of waiting cells along the row, then every following row in
        // which that whole run is waiting too.
        private static RectInt GrowRectangleFrom(int firstColumn, int firstRow, bool[,] isWaitingByCell)
        {
            int width = SINGLE_CELL;
            while (IsRunWaiting(firstColumn + width, SINGLE_CELL, firstRow, isWaitingByCell))
            {
                width++;
            }

            int height = SINGLE_CELL;
            while (IsRunWaiting(firstColumn, width, firstRow + height, isWaitingByCell))
            {
                height++;
            }

            return new RectInt(firstColumn, firstRow, width, height);
        }

        // False when the run reaches outside the grid.
        private static bool IsRunWaiting(int firstColumn, int width, int row, bool[,] isWaitingByCell)
        {
            int endColumn = firstColumn + width;
            if (endColumn > isWaitingByCell.GetLength(0) || row >= isWaitingByCell.GetLength(1))
            {
                return false;
            }

            for (int column = firstColumn; column < endColumn; column++)
            {
                if (!isWaitingByCell[column, row])
                {
                    return false;
                }
            }

            return true;
        }

        private static void ClearCells(RectInt rectangle, bool[,] isWaitingByCell)
        {
            for (int column = rectangle.xMin; column < rectangle.xMax; column++)
            {
                for (int row = rectangle.yMin; row < rectangle.yMax; row++)
                {
                    isWaitingByCell[column, row] = false;
                }
            }
        }
    }
}
