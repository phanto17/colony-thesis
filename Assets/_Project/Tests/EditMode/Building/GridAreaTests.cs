using System;
using Colony.Building;
using NUnit.Framework;
using UnityEngine;

namespace Colony.Tests.Building
{
    /// <summary>
    /// Checks the rectangle of grid cells: its size limits, its exclusive ends and the
    /// conversion from a rectangle in the data.
    /// </summary>
    public sealed class GridAreaTests
    {
        [Test]
        public void Constructor_WithPositiveSize_ExposesOriginAndExclusiveEnds()
        {
            GridArea area = new GridArea(new GridCell(4, 7), columnCount: 3, rowCount: 2);

            Assert.That(area.Origin, Is.EqualTo(new GridCell(4, 7)));
            Assert.That(area.EndColumn, Is.EqualTo(7));
            Assert.That(area.EndRow, Is.EqualTo(9));
        }

        [Test]
        public void Constructor_WithSingleCell_EndsOneCellPastOrigin()
        {
            GridArea area = new GridArea(new GridCell(0, 0), columnCount: 1, rowCount: 1);

            Assert.That(area.EndColumn, Is.EqualTo(1));
            Assert.That(area.EndRow, Is.EqualTo(1));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Constructor_WithNonPositiveColumnCount_Throws(int columnCount)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new GridArea(new GridCell(0, 0), columnCount, rowCount: 1));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Constructor_WithNonPositiveRowCount_Throws(int rowCount)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new GridArea(new GridCell(0, 0), columnCount: 1, rowCount));
        }

        [Test]
        public void FromRect_WithPositiveSize_CoversTheSameCells()
        {
            GridArea area = GridArea.FromRect(new RectInt(4, 7, 3, 2));

            Assert.That(area.Origin, Is.EqualTo(new GridCell(4, 7)));
            Assert.That(area.ColumnCount, Is.EqualTo(3));
            Assert.That(area.RowCount, Is.EqualTo(2));
        }

        [Test]
        public void FromRect_WithZeroWidth_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => GridArea.FromRect(new RectInt(0, 0, 0, 1)));
        }
    }
}
