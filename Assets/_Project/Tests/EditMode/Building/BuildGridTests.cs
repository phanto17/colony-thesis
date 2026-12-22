using System;
using Colony.Building;
using Colony.Data;
using NUnit.Framework;

namespace Colony.Tests.Building
{
    /// <summary>
    /// Checks which building covers which cell: the placement check (outside the grid, obstacle,
    /// occupied), occupying and vacating an area, and finding the building at a cell.
    /// </summary>
    public sealed class BuildGridTests
    {
        private const int COLUMN_COUNT = 10;
        private const int ROW_COUNT = 8;

        private BuildGrid _grid;
        private BuildingDefinition _definition;

        [SetUp]
        public void CreateEmptyGrid()
        {
            _grid = new BuildGrid(COLUMN_COUNT, ROW_COUNT);
            _definition = BuildingDefinition.CreateForTests("any-building", footprintColumns: 1, footprintRows: 1);
        }

        [TearDown]
        public void DestroyDefinition()
        {
            UnityEngine.Object.DestroyImmediate(_definition);
        }

        [TestCase(0, 1)]
        [TestCase(1, 0)]
        [TestCase(-5, 5)]
        public void Constructor_WithNonPositiveSize_Throws(int columnCount, int rowCount)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new BuildGrid(columnCount, rowCount));
        }

        [Test]
        public void CheckPlacement_OnFreeCellsInsideGrid_ReturnsAllowed()
        {
            GridArea area = new GridArea(new GridCell(2, 3), columnCount: 2, rowCount: 2);

            Assert.That(_grid.CheckPlacement(area), Is.EqualTo(PlacementResult.Allowed));
        }

        [Test]
        public void CheckPlacement_TouchingTheFarCorner_ReturnsAllowed()
        {
            GridArea area = new GridArea(
                new GridCell(COLUMN_COUNT - 2, ROW_COUNT - 3),
                columnCount: 2,
                rowCount: 3);

            Assert.That(_grid.CheckPlacement(area), Is.EqualTo(PlacementResult.Allowed));
        }

        [Test]
        public void CheckPlacement_CoveringTheWholeGrid_ReturnsAllowed()
        {
            GridArea area = new GridArea(new GridCell(0, 0), COLUMN_COUNT, ROW_COUNT);

            Assert.That(_grid.CheckPlacement(area), Is.EqualTo(PlacementResult.Allowed));
        }

        [TestCase(-1, 0)]
        [TestCase(0, -1)]
        [TestCase(COLUMN_COUNT - 1, 0)]
        [TestCase(0, ROW_COUNT - 1)]
        [TestCase(COLUMN_COUNT, ROW_COUNT)]
        public void CheckPlacement_ReachingPastAnEdge_ReturnsOutsideGrid(int originColumn, int originRow)
        {
            GridArea area = new GridArea(
                new GridCell(originColumn, originRow),
                columnCount: 2,
                rowCount: 2);

            Assert.That(_grid.CheckPlacement(area), Is.EqualTo(PlacementResult.OutsideGrid));
        }

        [Test]
        public void CheckPlacement_OverlappingOneOccupiedCell_ReturnsOccupied()
        {
            _grid.Occupy(CreateBuilding(new GridArea(new GridCell(4, 4), columnCount: 2, rowCount: 2)));
            GridArea overlappingArea = new GridArea(new GridCell(5, 5), columnCount: 3, rowCount: 3);

            Assert.That(_grid.CheckPlacement(overlappingArea), Is.EqualTo(PlacementResult.Occupied));
        }

        [Test]
        public void CheckPlacement_NextToAnOccupiedArea_ReturnsAllowed()
        {
            _grid.Occupy(CreateBuilding(new GridArea(new GridCell(4, 4), columnCount: 2, rowCount: 2)));
            GridArea neighbouringArea = new GridArea(new GridCell(6, 4), columnCount: 2, rowCount: 2);

            Assert.That(_grid.CheckPlacement(neighbouringArea), Is.EqualTo(PlacementResult.Allowed));
        }

        [Test]
        public void CheckPlacement_AskedTwice_DoesNotOccupyAnything()
        {
            GridArea area = new GridArea(new GridCell(1, 1), columnCount: 1, rowCount: 1);

            _grid.CheckPlacement(area);

            Assert.That(_grid.CheckPlacement(area), Is.EqualTo(PlacementResult.Allowed));
        }

        [Test]
        public void Occupy_AnAllowedArea_MarksExactlyItsCells()
        {
            _grid.Occupy(CreateBuilding(new GridArea(new GridCell(2, 3), columnCount: 2, rowCount: 1)));

            Assert.That(_grid.IsOccupied(new GridCell(2, 3)), Is.True);
            Assert.That(_grid.IsOccupied(new GridCell(3, 3)), Is.True);
            Assert.That(_grid.IsOccupied(new GridCell(4, 3)), Is.False);
            Assert.That(_grid.IsOccupied(new GridCell(2, 4)), Is.False);
        }

        [Test]
        public void Occupy_AnOccupiedArea_Throws()
        {
            GridArea area = new GridArea(new GridCell(2, 3), columnCount: 2, rowCount: 2);
            _grid.Occupy(CreateBuilding(area));

            Assert.Throws<InvalidOperationException>(() => _grid.Occupy(CreateBuilding(area)));
        }

        [Test]
        public void Occupy_AnAreaOutsideTheGrid_Throws()
        {
            GridArea area = new GridArea(new GridCell(-1, 0), columnCount: 2, rowCount: 2);

            Assert.Throws<InvalidOperationException>(() => _grid.Occupy(CreateBuilding(area)));
        }

        [Test]
        public void Occupy_WithoutABuilding_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _grid.Occupy(null));
        }

        [TestCase(-1, 0)]
        [TestCase(0, ROW_COUNT)]
        public void IsOccupied_ForACellOutsideTheGrid_Throws(int column, int row)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => _grid.IsOccupied(new GridCell(column, row)));
        }

        [Test]
        public void Vacate_AnOccupyingBuilding_FreesExactlyItsCells()
        {
            PlacedBuilding vacatingBuilding = CreateBuilding(
                new GridArea(new GridCell(2, 3), columnCount: 2, rowCount: 1));
            PlacedBuilding neighbour = CreateBuilding(
                new GridArea(new GridCell(4, 3), columnCount: 1, rowCount: 1));
            _grid.Occupy(vacatingBuilding);
            _grid.Occupy(neighbour);

            _grid.Vacate(vacatingBuilding);

            Assert.That(_grid.IsOccupied(new GridCell(2, 3)), Is.False);
            Assert.That(_grid.IsOccupied(new GridCell(3, 3)), Is.False);
            Assert.That(_grid.IsOccupied(new GridCell(4, 3)), Is.True);
        }

        [Test]
        public void Vacate_ABuildingThatDoesNotStandThere_ThrowsAndFreesNothing()
        {
            GridArea area = new GridArea(new GridCell(2, 3), columnCount: 2, rowCount: 2);
            _grid.Occupy(CreateBuilding(area));
            PlacedBuilding otherBuildingOnTheSameCells = CreateBuilding(area);

            Assert.Throws<InvalidOperationException>(() => _grid.Vacate(otherBuildingOnTheSameCells));
            Assert.That(_grid.IsOccupied(new GridCell(2, 3)), Is.True);
        }

        [Test]
        public void Vacate_ABuildingOutsideTheGrid_Throws()
        {
            PlacedBuilding building = CreateBuilding(
                new GridArea(new GridCell(-1, 0), columnCount: 2, rowCount: 2));

            Assert.Throws<InvalidOperationException>(() => _grid.Vacate(building));
        }

        [Test]
        public void Vacate_WithoutABuilding_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _grid.Vacate(null));
        }

        [Test]
        public void TryGetBuildingAt_ACoveredCell_ReturnsTheCoveringBuilding()
        {
            PlacedBuilding building = CreateBuilding(
                new GridArea(new GridCell(2, 3), columnCount: 2, rowCount: 2));
            _grid.Occupy(building);

            bool wasFound = _grid.TryGetBuildingAt(new GridCell(3, 4), out PlacedBuilding foundBuilding);

            Assert.That(wasFound, Is.True);
            Assert.That(foundBuilding, Is.SameAs(building));
        }

        [Test]
        public void TryGetBuildingAt_AFreeCell_ReturnsFalse()
        {
            bool wasFound = _grid.TryGetBuildingAt(new GridCell(3, 4), out PlacedBuilding foundBuilding);

            Assert.That(wasFound, Is.False);
            Assert.That(foundBuilding, Is.Null);
        }

        [TestCase(-1, 0)]
        [TestCase(COLUMN_COUNT, 0)]
        [TestCase(0, ROW_COUNT)]
        public void TryGetBuildingAt_ACellOutsideTheGrid_ReturnsFalse(int column, int row)
        {
            bool wasFound = _grid.TryGetBuildingAt(new GridCell(column, row), out PlacedBuilding foundBuilding);

            Assert.That(wasFound, Is.False);
            Assert.That(foundBuilding, Is.Null);
        }

        [Test]
        public void Constructor_WithoutGround_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new BuildGrid(null));
        }

        [Test]
        public void Constructor_OnGround_TakesTheGroundSize()
        {
            BuildGrid grid = new BuildGrid(new GroundMap(COLUMN_COUNT, ROW_COUNT));

            Assert.That(grid.ColumnCount, Is.EqualTo(COLUMN_COUNT));
            Assert.That(grid.RowCount, Is.EqualTo(ROW_COUNT));
        }

        [Test]
        public void CheckPlacement_OverOneObstacleCell_ReturnsObstacle()
        {
            BuildGrid grid = CreateGridWithObstacleAt(new GridCell(5, 5));
            GridArea area = new GridArea(new GridCell(4, 4), columnCount: 2, rowCount: 2);

            Assert.That(grid.CheckPlacement(area), Is.EqualTo(PlacementResult.Obstacle));
        }

        [Test]
        public void CheckPlacement_NextToAnObstacle_ReturnsAllowed()
        {
            BuildGrid grid = CreateGridWithObstacleAt(new GridCell(5, 5));
            GridArea area = new GridArea(new GridCell(3, 4), columnCount: 2, rowCount: 2);

            Assert.That(grid.CheckPlacement(area), Is.EqualTo(PlacementResult.Allowed));
        }

        [Test]
        public void CheckPlacement_PartlyOutsideTheGridAndOverAnObstacle_ReturnsOutsideGrid()
        {
            BuildGrid grid = CreateGridWithObstacleAt(new GridCell(0, 0));
            GridArea area = new GridArea(new GridCell(-1, 0), columnCount: 2, rowCount: 1);

            Assert.That(grid.CheckPlacement(area), Is.EqualTo(PlacementResult.OutsideGrid));
        }

        [Test]
        public void Occupy_OverAnObstacle_Throws()
        {
            BuildGrid grid = CreateGridWithObstacleAt(new GridCell(5, 5));
            PlacedBuilding building = CreateBuilding(new GridArea(new GridCell(5, 5), columnCount: 1, rowCount: 1));

            Assert.Throws<InvalidOperationException>(() => grid.Occupy(building));
        }

        private static BuildGrid CreateGridWithObstacleAt(GridCell obstacleCell)
        {
            GroundMap ground = new GroundMap(COLUMN_COUNT, ROW_COUNT);
            ground.AddObstacle(new GridArea(obstacleCell, columnCount: 1, rowCount: 1));
            return new BuildGrid(ground);
        }

        private PlacedBuilding CreateBuilding(GridArea area)
        {
            return new PlacedBuilding(_definition, area);
        }
    }
}
