using System;
using Colony.Data;

namespace Colony.Building
{
    /// <summary>
    /// The one check that a grid has at least one column and one row. The ground map and the
    /// grid geometry are both created from the same two numbers and must refuse the same ones.
    /// </summary>
    internal static class GridSizeCheck
    {
        public static void RequireAtLeastOneCellEachWay(int columnCount, int rowCount)
        {
            if (columnCount < BuildGridSettings.MIN_CELL_COUNT)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(columnCount),
                    columnCount,
                    "The grid must have at least one column.");
            }

            if (rowCount < BuildGridSettings.MIN_CELL_COUNT)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(rowCount),
                    rowCount,
                    "The grid must have at least one row.");
            }
        }
    }
}
