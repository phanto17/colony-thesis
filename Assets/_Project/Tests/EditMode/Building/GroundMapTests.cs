using System;
using Colony.Building;
using Colony.Data;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Colony.Tests.Building
{
    /// <summary>
    /// Checks the ground under the grid: adding obstacles and deposits, the questions the
    /// placement rules ask about them, and building the ground from a map layout.
    /// </summary>
    public sealed class GroundMapTests
    {
        private const int COLUMN_COUNT = 10;
        private const int ROW_COUNT = 8;

        private GroundMap _ground;
        private ResourceDefinition _iron;
        private DepositDefinition _ironDeposit;
        private DepositDefinition _otherDeposit;

        [SetUp]
        public void CreatePlainGround()
        {
            _ground = new GroundMap(COLUMN_COUNT, ROW_COUNT);
            _iron = ResourceDefinition.CreateForTests("iron", ResourceCategory.Item);
            _ironDeposit = DepositDefinition.CreateForTests("iron-deposit", _iron);
            _otherDeposit = DepositDefinition.CreateForTests("other-deposit", _iron);
        }

        [TearDown]
        public void DestroyDefinitions()
        {
            Object.DestroyImmediate(_iron);
            Object.DestroyImmediate(_ironDeposit);
            Object.DestroyImmediate(_otherDeposit);
        }

        [TestCase(0, 1)]
        [TestCase(1, 0)]
        public void Constructor_WithNonPositiveSize_Throws(int columnCount, int rowCount)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new GroundMap(columnCount, rowCount));
        }

        [Test]
        public void IsObstacle_OnPlainGround_ReturnsFalse()
        {
            Assert.That(_ground.IsObstacle(new GridCell(3, 3)), Is.False);
        }

        [Test]
        public void AddObstacle_OnPlainGround_MarksExactlyItsCells()
        {
            _ground.AddObstacle(new GridArea(new GridCell(2, 3), columnCount: 2, rowCount: 1));

            Assert.That(_ground.IsObstacle(new GridCell(2, 3)), Is.True);
            Assert.That(_ground.IsObstacle(new GridCell(3, 3)), Is.True);
            Assert.That(_ground.IsObstacle(new GridCell(4, 3)), Is.False);
            Assert.That(_ground.IsObstacle(new GridCell(2, 4)), Is.False);
        }

        [Test]
        public void AddObstacle_PartlyOutsideTheGrid_Throws()
        {
            GridArea area = new GridArea(new GridCell(COLUMN_COUNT - 1, 0), columnCount: 2, rowCount: 1);

            Assert.Throws<ArgumentOutOfRangeException>(() => _ground.AddObstacle(area));
        }

        [Test]
        public void AddObstacle_OverAnotherObstacle_Throws()
        {
            _ground.AddObstacle(new GridArea(new GridCell(2, 2), columnCount: 2, rowCount: 2));
            GridArea overlappingArea = new GridArea(new GridCell(3, 3), columnCount: 2, rowCount: 2);

            Assert.Throws<InvalidOperationException>(() => _ground.AddObstacle(overlappingArea));
        }

        [Test]
        public void AddDeposit_OverAnObstacle_ThrowsAndAddsNothing()
        {
            _ground.AddObstacle(new GridArea(new GridCell(3, 3), columnCount: 1, rowCount: 1));
            GridArea overlappingArea = new GridArea(new GridCell(2, 2), columnCount: 2, rowCount: 2);

            Assert.Throws<InvalidOperationException>(() => _ground.AddDeposit(overlappingArea, _ironDeposit));
            Assert.That(_ground.TryGetDepositAt(new GridCell(2, 2), out _), Is.False);
        }

        [Test]
        public void AddObstacle_OverADeposit_Throws()
        {
            GridArea area = new GridArea(new GridCell(2, 2), columnCount: 1, rowCount: 1);
            _ground.AddDeposit(area, _ironDeposit);

            Assert.Throws<InvalidOperationException>(() => _ground.AddObstacle(area));
        }

        [Test]
        public void AddDeposit_OverAnotherDeposit_Throws()
        {
            GridArea area = new GridArea(new GridCell(2, 2), columnCount: 1, rowCount: 1);
            _ground.AddDeposit(area, _ironDeposit);

            Assert.Throws<InvalidOperationException>(() => _ground.AddDeposit(area, _otherDeposit));
        }

        [Test]
        public void AddDeposit_PartlyOutsideTheGrid_Throws()
        {
            GridArea area = new GridArea(new GridCell(0, ROW_COUNT - 1), columnCount: 1, rowCount: 2);

            Assert.Throws<ArgumentOutOfRangeException>(() => _ground.AddDeposit(area, _ironDeposit));
        }

        [TestCase(-1, 0)]
        [TestCase(0, ROW_COUNT)]
        public void IsObstacle_ACellOutsideTheGrid_Throws(int column, int row)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _ground.IsObstacle(new GridCell(column, row)));
        }

        [Test]
        public void AddDeposit_WithoutADeposit_Throws()
        {
            GridArea area = new GridArea(new GridCell(0, 0), columnCount: 1, rowCount: 1);

            Assert.Throws<ArgumentNullException>(() => _ground.AddDeposit(area, null));
        }

        [Test]
        public void TryGetDepositAt_ACellOfTheDeposit_FindsIt()
        {
            _ground.AddDeposit(new GridArea(new GridCell(4, 4), columnCount: 2, rowCount: 2), _ironDeposit);

            bool wasFound = _ground.TryGetDepositAt(new GridCell(5, 5), out DepositDefinition foundDeposit);

            Assert.That(wasFound, Is.True);
            Assert.That(foundDeposit, Is.SameAs(_ironDeposit));
        }

        [Test]
        public void TryGetDepositAt_ACellNextToTheDeposit_ReturnsFalse()
        {
            _ground.AddDeposit(new GridArea(new GridCell(4, 4), columnCount: 2, rowCount: 2), _ironDeposit);

            Assert.That(_ground.TryGetDepositAt(new GridCell(6, 4), out _), Is.False);
        }

        [TestCase(-1, 0)]
        [TestCase(COLUMN_COUNT, 0)]
        public void TryGetDepositAt_ACellOutsideTheGrid_ReturnsFalse(int column, int row)
        {
            Assert.That(_ground.TryGetDepositAt(new GridCell(column, row), out _), Is.False);
        }

        [Test]
        public void HasObstacleIn_AnAreaTouchingOneObstacleCell_ReturnsTrue()
        {
            _ground.AddObstacle(new GridArea(new GridCell(5, 5), columnCount: 1, rowCount: 1));

            Assert.That(_ground.HasObstacleIn(new GridArea(new GridCell(4, 4), 2, 2)), Is.True);
        }

        [Test]
        public void HasObstacleIn_AnAreaOnADeposit_ReturnsFalse()
        {
            _ground.AddDeposit(new GridArea(new GridCell(4, 4), columnCount: 2, rowCount: 2), _ironDeposit);

            Assert.That(_ground.HasObstacleIn(new GridArea(new GridCell(4, 4), 2, 2)), Is.False);
        }

        [Test]
        public void HasObstacleIn_AnAreaOutsideTheGrid_Throws()
        {
            GridArea area = new GridArea(new GridCell(-1, 0), columnCount: 1, rowCount: 1);

            Assert.Throws<ArgumentOutOfRangeException>(() => _ground.HasObstacleIn(area));
        }

        [Test]
        public void IsCoveredByDeposit_AreaWhollyOnTheDeposit_ReturnsTrue()
        {
            _ground.AddDeposit(new GridArea(new GridCell(4, 4), columnCount: 3, rowCount: 3), _ironDeposit);

            bool isCovered = _ground.IsCoveredByDeposit(new GridArea(new GridCell(5, 5), 2, 2), _ironDeposit);

            Assert.That(isCovered, Is.True);
        }

        [Test]
        public void IsCoveredByDeposit_AreaOneCellPastTheDeposit_ReturnsFalse()
        {
            _ground.AddDeposit(new GridArea(new GridCell(4, 4), columnCount: 2, rowCount: 2), _ironDeposit);

            bool isCovered = _ground.IsCoveredByDeposit(new GridArea(new GridCell(5, 4), 2, 2), _ironDeposit);

            Assert.That(isCovered, Is.False);
        }

        [Test]
        public void IsCoveredByDeposit_AreaOnAnotherKindOfDeposit_ReturnsFalse()
        {
            _ground.AddDeposit(new GridArea(new GridCell(4, 4), columnCount: 2, rowCount: 2), _otherDeposit);

            bool isCovered = _ground.IsCoveredByDeposit(new GridArea(new GridCell(4, 4), 2, 2), _ironDeposit);

            Assert.That(isCovered, Is.False);
        }

        [Test]
        public void IsCoveredByDeposit_AreaAcrossTwoTouchingDepositsOfTheSameKind_ReturnsTrue()
        {
            _ground.AddDeposit(new GridArea(new GridCell(4, 4), columnCount: 1, rowCount: 2), _ironDeposit);
            _ground.AddDeposit(new GridArea(new GridCell(5, 4), columnCount: 1, rowCount: 2), _ironDeposit);

            bool isCovered = _ground.IsCoveredByDeposit(new GridArea(new GridCell(4, 4), 2, 2), _ironDeposit);

            Assert.That(isCovered, Is.True);
        }

        [Test]
        public void IsCoveredByDeposit_AreaPartlyOutsideTheGrid_ReturnsFalse()
        {
            GridArea area = new GridArea(new GridCell(-1, 0), columnCount: 2, rowCount: 1);

            Assert.That(_ground.IsCoveredByDeposit(area, _ironDeposit), Is.False);
        }

        [Test]
        public void IsCoveredByDeposit_WithoutADeposit_Throws()
        {
            GridArea area = new GridArea(new GridCell(0, 0), columnCount: 1, rowCount: 1);

            Assert.Throws<ArgumentNullException>(() => _ground.IsCoveredByDeposit(area, null));
        }

        [Test]
        public void Create_FromALayout_PutsObstaclesAndDepositsOnTheirCells()
        {
            MapLayout layout = MapLayout.CreateForTests(
                new[] { new RectInt(1, 1, 2, 1) },
                new[] { new DepositPlacement(_ironDeposit, new RectInt(5, 5, 2, 2)) });

            GroundMap ground = GroundMap.Create(layout, COLUMN_COUNT, ROW_COUNT);
            Object.DestroyImmediate(layout);

            Assert.That(ground.IsObstacle(new GridCell(2, 1)), Is.True);
            Assert.That(ground.IsCoveredByDeposit(new GridArea(new GridCell(5, 5), 2, 2), _ironDeposit), Is.True);
        }

        [Test]
        public void Create_WithoutALayout_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => GroundMap.Create(null, COLUMN_COUNT, ROW_COUNT));
        }
    }
}
