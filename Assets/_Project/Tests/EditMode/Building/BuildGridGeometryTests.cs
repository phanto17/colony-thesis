using System;
using Colony.Building;
using NUnit.Framework;

namespace Colony.Tests.Building
{
    /// <summary>
    /// Checks the conversion between positions in metres and grid cells: which footprint a point
    /// snaps to, which cell a point lies in, and where the centre of an area is.
    /// </summary>
    public sealed class BuildGridGeometryTests
    {
        private const float CELL_SIZE_METRES = 10f;
        private const int COLUMN_COUNT = 100;
        private const int ROW_COUNT = 100;
        private const float TOLERANCE_METRES = 0.0001f;

        private BuildGridGeometry _geometry;

        [SetUp]
        public void CreateGeometry()
        {
            _geometry = new BuildGridGeometry(CELL_SIZE_METRES, COLUMN_COUNT, ROW_COUNT);
        }

        [TestCase(0f)]
        [TestCase(-10f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void Constructor_WithInvalidCellSize_Throws(float cellSizeMetres)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new BuildGridGeometry(cellSizeMetres, COLUMN_COUNT, ROW_COUNT));
        }

        [TestCase(0, 1)]
        [TestCase(1, 0)]
        public void Constructor_WithNonPositiveGridSize_Throws(int columnCount, int rowCount)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new BuildGridGeometry(CELL_SIZE_METRES, columnCount, rowCount));
        }

        [Test]
        public void GetCellAt_InsideACell_ReturnsThatCell()
        {
            GridCell cell = _geometry.GetCellAt(new GroundPoint(15f, -25f));

            Assert.That(cell, Is.EqualTo(new GridCell(51, 47)));
        }

        [Test]
        public void GetCellAt_OnACellBorder_ReturnsTheCellWithTheHigherIndex()
        {
            GridCell cell = _geometry.GetCellAt(new GroundPoint(0f, 10f));

            Assert.That(cell, Is.EqualTo(new GridCell(50, 51)));
        }

        [Test]
        public void GetCellAt_PastTheGridEdge_ReturnsACellOutsideTheGrid()
        {
            GridCell cell = _geometry.GetCellAt(new GroundPoint(-501f, 0f));

            Assert.That(cell, Is.EqualTo(new GridCell(-1, 50)));
        }

        [Test]
        public void GetAreaCenteredAt_SingleCellJustPastTheGridCenter_ReturnsTheMiddleCell()
        {
            GroundPoint point = new GroundPoint(1f, 1f);

            GridArea area = _geometry.GetAreaCenteredAt(point, columnCount: 1, rowCount: 1);

            Assert.That(area.Origin, Is.EqualTo(new GridCell(50, 50)));
        }

        [Test]
        public void GetAreaCenteredAt_SingleCellJustBeforeTheGridCenter_ReturnsThePreviousCell()
        {
            GroundPoint point = new GroundPoint(-1f, -1f);

            GridArea area = _geometry.GetAreaCenteredAt(point, columnCount: 1, rowCount: 1);

            Assert.That(area.Origin, Is.EqualTo(new GridCell(49, 49)));
        }

        [Test]
        public void GetAreaCenteredAt_SingleCellAtTheLowCorner_ReturnsCellZero()
        {
            GroundPoint point = new GroundPoint(-499f, -499f);

            GridArea area = _geometry.GetAreaCenteredAt(point, columnCount: 1, rowCount: 1);

            Assert.That(area.Origin, Is.EqualTo(new GridCell(0, 0)));
        }

        [Test]
        public void GetAreaCenteredAt_SingleCellExactlyOnACellBorder_ReturnsTheHigherCell()
        {
            GroundPoint point = new GroundPoint(10f, 20f);

            GridArea area = _geometry.GetAreaCenteredAt(point, columnCount: 1, rowCount: 1);

            Assert.That(area.Origin, Is.EqualTo(new GridCell(51, 52)));
        }

        [Test]
        public void GetAreaCenteredAt_EvenFootprintNearACellCorner_SurroundsThatCorner()
        {
            GroundPoint point = new GroundPoint(1f, 1f);

            GridArea area = _geometry.GetAreaCenteredAt(point, columnCount: 2, rowCount: 2);

            Assert.That(area.Origin, Is.EqualTo(new GridCell(49, 49)));
        }

        [Test]
        public void GetAreaCenteredAt_MixedFootprint_SnapsEachAxisOnItsOwn()
        {
            GroundPoint point = new GroundPoint(5f, 1f);

            GridArea area = _geometry.GetAreaCenteredAt(point, columnCount: 3, rowCount: 2);

            Assert.That(area.Origin, Is.EqualTo(new GridCell(49, 49)));
        }

        [Test]
        public void GetAreaCenteredAt_PointBeyondTheGrid_ReturnsCellsOutsideTheGrid()
        {
            GroundPoint point = new GroundPoint(-505f, 505f);

            GridArea area = _geometry.GetAreaCenteredAt(point, columnCount: 1, rowCount: 1);

            Assert.That(area.Origin, Is.EqualTo(new GridCell(-1, ROW_COUNT)));
        }

        [Test]
        public void GetAreaCenteredAt_ThreeByTwoFootprint_KeepsItsSize()
        {
            const int FOOTPRINT_COLUMNS = 3;
            const int FOOTPRINT_ROWS = 2;

            GridArea area = _geometry.GetAreaCenteredAt(
                new GroundPoint(0f, 0f),
                FOOTPRINT_COLUMNS,
                FOOTPRINT_ROWS);

            Assert.That(area.ColumnCount, Is.EqualTo(FOOTPRINT_COLUMNS));
            Assert.That(area.RowCount, Is.EqualTo(FOOTPRINT_ROWS));
        }

        [TestCase(0, 1)]
        [TestCase(1, 0)]
        public void GetAreaCenteredAt_FootprintWithoutCells_Throws(int columnCount, int rowCount)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => _geometry.GetAreaCenteredAt(new GroundPoint(0f, 0f), columnCount, rowCount));
        }

        [Test]
        public void GetCenter_OfTheLowCornerCell_IsHalfACellInsideTheGridEdge()
        {
            GridArea area = new GridArea(new GridCell(0, 0), columnCount: 1, rowCount: 1);

            GroundPoint center = _geometry.GetCenter(area);

            Assert.That(center.XMetres, Is.EqualTo(-495f).Within(TOLERANCE_METRES));
            Assert.That(center.ZMetres, Is.EqualTo(-495f).Within(TOLERANCE_METRES));
        }

        [Test]
        public void GetCenter_OfAnEvenFootprintAroundTheGridCenter_IsTheGridCenter()
        {
            GridArea area = new GridArea(new GridCell(49, 49), columnCount: 2, rowCount: 2);

            GroundPoint center = _geometry.GetCenter(area);

            Assert.That(center.XMetres, Is.EqualTo(0f).Within(TOLERANCE_METRES));
            Assert.That(center.ZMetres, Is.EqualTo(0f).Within(TOLERANCE_METRES));
        }

        [Test]
        public void GetCenter_OfASnappedArea_IsWithinHalfACellOfThePointer()
        {
            GroundPoint point = new GroundPoint(123.4f, -77.7f);
            GridArea area = _geometry.GetAreaCenteredAt(point, columnCount: 3, rowCount: 2);

            GroundPoint center = _geometry.GetCenter(area);

            float halfCellMetres = CELL_SIZE_METRES / 2f;
            Assert.That(Math.Abs(center.XMetres - point.XMetres), Is.LessThanOrEqualTo(halfCellMetres));
            Assert.That(Math.Abs(center.ZMetres - point.ZMetres), Is.LessThanOrEqualTo(halfCellMetres));
        }
    }
}
