using System;
using Colony.Building;
using Colony.EditorTools;
using NUnit.Framework;

namespace Colony.Tests.EditorTools
{
    /// <summary>
    /// The survey on a grid of 4 x 4 cells of 10 m, centred on the origin: cell (0, 0) spans
    /// -20 m to -10 m on both axes, cell (3, 3) spans 10 m to 20 m.
    /// </summary>
    public sealed class MapHeightSurveyTests
    {
        private const float CELL_SIZE_METRES = 10f;
        private const int COLUMN_COUNT = 4;
        private const int ROW_COUNT = 4;
        private const float BUILD_LEVEL_HEIGHT_METRES = 3f;
        private const float ABOVE_BUILD_LEVEL_METRES = 3.5f;
        private const float BELOW_BUILD_LEVEL_METRES = -2f;

        private static readonly GroundPoint POINT_IN_FIRST_CELL = new GroundPoint(-15f, -15f);
        private static readonly GroundPoint POINT_OUTSIDE_GRID = new GroundPoint(25f, 0f);

        private MapHeightSurvey _survey;

        [SetUp]
        public void CreateEmptySurvey()
        {
            _survey = new MapHeightSurvey(CELL_SIZE_METRES, COLUMN_COUNT, ROW_COUNT);
        }

        [TestCase(0f, COLUMN_COUNT, ROW_COUNT)]
        [TestCase(CELL_SIZE_METRES, 0, ROW_COUNT)]
        [TestCase(CELL_SIZE_METRES, COLUMN_COUNT, 0)]
        public void Constructor_WithNonPositiveSize_Throws(float cellSizeMetres, int columnCount, int rowCount)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new MapHeightSurvey(cellSizeMetres, columnCount, rowCount));
        }

        [Test]
        public void FindObstacleCells_NothingRecorded_LeavesEveryCellFree()
        {
            Assert.That(CountObstacleCells(), Is.Zero);
        }

        [Test]
        public void FindObstacleCells_PointAboveBuildLevel_MarksItsCell()
        {
            _survey.RecordPoint(POINT_IN_FIRST_CELL, ABOVE_BUILD_LEVEL_METRES);

            Assert.That(IsFirstCellObstacle(), Is.True);
        }

        [Test]
        public void FindObstacleCells_PointAboveBuildLevel_MarksNoOtherCell()
        {
            _survey.RecordPoint(POINT_IN_FIRST_CELL, ABOVE_BUILD_LEVEL_METRES);

            Assert.That(CountObstacleCells(), Is.EqualTo(1));
        }

        [TestCase(BELOW_BUILD_LEVEL_METRES)]
        [TestCase(BUILD_LEVEL_HEIGHT_METRES)]
        public void FindObstacleCells_PointNotAboveBuildLevel_LeavesItsCellFree(float heightMetres)
        {
            _survey.RecordPoint(POINT_IN_FIRST_CELL, heightMetres);

            Assert.That(IsFirstCellObstacle(), Is.False);
        }

        [Test]
        public void RecordPoint_LowerPointAfterHigher_KeepsTheHigher()
        {
            _survey.RecordPoint(POINT_IN_FIRST_CELL, ABOVE_BUILD_LEVEL_METRES);
            _survey.RecordPoint(POINT_IN_FIRST_CELL, BELOW_BUILD_LEVEL_METRES);

            Assert.That(IsFirstCellObstacle(), Is.True);
        }

        [Test]
        public void RecordPoint_HigherPointAfterLower_KeepsTheHigher()
        {
            _survey.RecordPoint(POINT_IN_FIRST_CELL, BELOW_BUILD_LEVEL_METRES);
            _survey.RecordPoint(POINT_IN_FIRST_CELL, ABOVE_BUILD_LEVEL_METRES);

            Assert.That(IsFirstCellObstacle(), Is.True);
        }

        [Test]
        public void RecordPoint_OutsideGrid_IsIgnored()
        {
            _survey.RecordPoint(POINT_OUTSIDE_GRID, ABOVE_BUILD_LEVEL_METRES);

            Assert.That(CountObstacleCells(), Is.Zero);
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        public void RecordPoint_HeightNotANumber_Throws(float heightMetres)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => _survey.RecordPoint(POINT_IN_FIRST_CELL, heightMetres));
        }

        [Test]
        public void BlockCellAt_CellWithLowGround_MakesItAnObstacle()
        {
            _survey.RecordPoint(POINT_IN_FIRST_CELL, BELOW_BUILD_LEVEL_METRES);

            _survey.BlockCellAt(POINT_IN_FIRST_CELL);

            Assert.That(IsFirstCellObstacle(), Is.True);
        }

        [Test]
        public void BlockCellAt_OutsideGrid_IsIgnored()
        {
            _survey.BlockCellAt(POINT_OUTSIDE_GRID);

            Assert.That(CountObstacleCells(), Is.Zero);
        }

        private bool IsFirstCellObstacle()
        {
            return _survey.FindObstacleCells(BUILD_LEVEL_HEIGHT_METRES)[0, 0];
        }

        private int CountObstacleCells()
        {
            int obstacleCellCount = 0;
            foreach (bool isObstacle in _survey.FindObstacleCells(BUILD_LEVEL_HEIGHT_METRES))
            {
                if (isObstacle)
                {
                    obstacleCellCount++;
                }
            }

            return obstacleCellCount;
        }
    }
}
