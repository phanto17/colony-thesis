using System;
using System.Collections.Generic;
using Colony.Data;
using NUnit.Framework;
using UnityEngine;

namespace Colony.Tests.Data
{
    /// <summary>
    /// Checks every problem the validation of the map layout reports (empty or out-of-grid
    /// rectangles, missing or unknown deposits, overlaps) and that the obstacle list can be replaced.
    /// </summary>
    public sealed class MapLayoutTests
    {
        private const int GRID_COLUMNS = 20;
        private const int GRID_ROWS = 10;

        private readonly DataTestObjects _testObjects = new DataTestObjects();

        private DepositDefinition _ironDeposit;
        private GameDatabase _database;
        private BuildGridSettings _gridSettings;

        [SetUp]
        public void CreateDatabaseAndGrid()
        {
            ResourceDefinition iron = _testObjects.CreateResource("iron");
            _ironDeposit = _testObjects.CreateDeposit("iron-deposit", iron);
            _database = _testObjects.CreateDatabase(
                new[] { iron },
                new[] { _testObjects.CreateBuilding("silo") },
                depositArray: new[] { _ironDeposit });
            _gridSettings = _testObjects.CreateGridSettings(GRID_COLUMNS, GRID_ROWS);
        }

        [TearDown]
        public void DestroyCreatedObjects()
        {
            _testObjects.DestroyAll();
        }

        [Test]
        public void Validate_AnEmptyLayout_ReturnsNoProblems()
        {
            MapLayout layout = _testObjects.CreateMapLayout(null, null);

            Assert.That(layout.Validate(_database, _gridSettings), Is.Empty);
        }

        [Test]
        public void Validate_SeparateObstaclesAndDeposits_ReturnsNoProblems()
        {
            MapLayout layout = _testObjects.CreateMapLayout(
                new[] { new RectInt(0, 0, 2, 2), new RectInt(2, 0, 1, 1) },
                new[] { new DepositPlacement(_ironDeposit, new RectInt(3, 0, 3, 3)) });

            Assert.That(layout.Validate(_database, _gridSettings), Is.Empty);
        }

        [Test]
        public void Validate_AreaTouchingTheFarCorner_ReturnsNoProblems()
        {
            MapLayout layout = _testObjects.CreateMapLayout(
                new[] { new RectInt(GRID_COLUMNS - 2, GRID_ROWS - 2, 2, 2) },
                null);

            Assert.That(layout.Validate(_database, _gridSettings), Is.Empty);
        }

        [Test]
        public void Validate_ObstacleWithZeroWidth_ReportsIt()
        {
            MapLayout layout = _testObjects.CreateMapLayout(new[] { new RectInt(0, 0, 0, 2) }, null);

            AssertSingleProblem(layout, "Obstacle 1: the rectangle is 0 × 2 cells");
        }

        [Test]
        public void Validate_DepositWithZeroHeight_ReportsIt()
        {
            MapLayout layout = _testObjects.CreateMapLayout(
                null,
                new[] { new DepositPlacement(_ironDeposit, new RectInt(0, 0, 2, 0)) });

            AssertSingleProblem(layout, "Deposit placement 1: the rectangle is 2 × 0 cells");
        }

        [Test]
        public void Validate_ObstaclePastTheFarEdge_ReportsIt()
        {
            MapLayout layout = _testObjects.CreateMapLayout(
                new[] { new RectInt(GRID_COLUMNS - 1, 0, 2, 1) },
                null);

            AssertSingleProblem(layout, $"reaches outside the {GRID_COLUMNS} × {GRID_ROWS} grid");
        }

        [Test]
        public void Validate_ObstacleAtANegativeRow_ReportsIt()
        {
            MapLayout layout = _testObjects.CreateMapLayout(new[] { new RectInt(0, -1, 1, 1) }, null);

            AssertSingleProblem(layout, "reaches outside");
        }

        [Test]
        public void Validate_DepositWithoutADeposit_ReportsIt()
        {
            MapLayout layout = _testObjects.CreateMapLayout(
                null,
                new[] { new DepositPlacement(null, new RectInt(0, 0, 1, 1)) });

            AssertSingleProblem(layout, "Deposit placement 1: no deposit is chosen");
        }

        [Test]
        public void Validate_DepositNotInTheDatabase_ReportsIt()
        {
            DepositDefinition unknownDeposit = _testObjects.CreateDeposit("copper-deposit", null);
            MapLayout layout = _testObjects.CreateMapLayout(
                null,
                new[] { new DepositPlacement(unknownDeposit, new RectInt(0, 0, 1, 1)) });

            AssertSingleProblem(layout, "'copper-deposit' is not in the game database");
        }

        [Test]
        public void Validate_ObstacleOverADeposit_ReportsTheOverlap()
        {
            MapLayout layout = _testObjects.CreateMapLayout(
                new[] { new RectInt(1, 1, 2, 2) },
                new[] { new DepositPlacement(_ironDeposit, new RectInt(2, 2, 2, 2)) });

            AssertSingleProblem(layout, "Obstacle 1 and deposit placement 1 cover the same cells");
        }

        [Test]
        public void Validate_TwoOverlappingDeposits_ReportsThem()
        {
            MapLayout layout = _testObjects.CreateMapLayout(
                null,
                new[]
                {
                    new DepositPlacement(_ironDeposit, new RectInt(0, 0, 3, 3)),
                    new DepositPlacement(_ironDeposit, new RectInt(2, 2, 3, 3)),
                });

            AssertSingleProblem(layout, "Deposit placement 1 and deposit placement 2 cover the same cells");
        }

        [Test]
        public void Validate_AreaOutsideTheGrid_IsNotAlsoReportedAsOverlapping()
        {
            MapLayout layout = _testObjects.CreateMapLayout(
                new[] { new RectInt(-1, 0, 2, 1), new RectInt(0, 0, 1, 1) },
                null);

            AssertSingleProblem(layout, "Obstacle 1");
        }

        [Test]
        public void Validate_WithoutADatabase_Throws()
        {
            MapLayout layout = _testObjects.CreateMapLayout(null, null);

            Assert.Throws<ArgumentNullException>(() => layout.Validate(null, _gridSettings));
        }

        [Test]
        public void Validate_WithoutGridSettings_Throws()
        {
            MapLayout layout = _testObjects.CreateMapLayout(null, null);

            Assert.Throws<ArgumentNullException>(() => layout.Validate(_database, null));
        }

        [Test]
        public void ReplaceObstacleAreas_NewRectangles_TakeThePlaceOfTheOldOnes()
        {
            MapLayout layout = _testObjects.CreateMapLayout(new[] { new RectInt(0, 0, 2, 2) }, null);
            RectInt[] newObstacleAreaArray = { new RectInt(5, 5, 1, 3), new RectInt(8, 0, 2, 1) };

            layout.ReplaceObstacleAreas(newObstacleAreaArray);

            Assert.That(layout.ObstacleAreas, Is.EqualTo(newObstacleAreaArray));
        }

        [Test]
        public void ReplaceObstacleAreas_ListChangedAfterwards_DoesNotChangeTheLayout()
        {
            MapLayout layout = _testObjects.CreateMapLayout(null, null);
            RectInt obstacleArea = new RectInt(1, 1, 1, 1);
            List<RectInt> obstacleAreaList = new List<RectInt> { obstacleArea };
            layout.ReplaceObstacleAreas(obstacleAreaList);

            obstacleAreaList.Clear();

            Assert.That(layout.ObstacleAreas, Is.EqualTo(new[] { obstacleArea }));
        }

        [Test]
        public void ReplaceObstacleAreas_WithoutAList_Throws()
        {
            MapLayout layout = _testObjects.CreateMapLayout(null, null);

            Assert.Throws<ArgumentNullException>(() => layout.ReplaceObstacleAreas(null));
        }

        private void AssertSingleProblem(MapLayout layout, string expectedText)
        {
            IReadOnlyList<string> problemList = layout.Validate(_database, _gridSettings);

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain(expectedText));
        }
    }
}
