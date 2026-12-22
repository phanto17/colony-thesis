using System.Collections.Generic;
using Colony.Data;
using NUnit.Framework;

namespace Colony.Tests.Data
{
    /// <summary>
    /// Checks every problem the validation of the build grid settings reports: the cell size,
    /// the grid size and the build level height.
    /// </summary>
    public sealed class BuildGridSettingsTests
    {
        private const float CELL_SIZE_METRES = 10f;
        private const int COLUMN_COUNT = 48;
        private const int ROW_COUNT = 40;
        private const float BUILD_LEVEL_HEIGHT_METRES = 3f;

        private readonly TestObjectTracker _tracker = new TestObjectTracker();

        [TearDown]
        public void DestroyCreatedObjects()
        {
            _tracker.DestroyAll();
        }

        [Test]
        public void Validate_WithValidNumbers_ReturnsNoProblems()
        {
            Assert.That(CreateSettings().Validate(), Is.Empty);
        }

        [Test]
        public void Validate_WithTheSmallestGrid_ReturnsNoProblems()
        {
            BuildGridSettings settings = CreateSettings(
                columnCount: BuildGridSettings.MIN_CELL_COUNT,
                rowCount: BuildGridSettings.MIN_CELL_COUNT);

            Assert.That(settings.Validate(), Is.Empty);
        }

        [TestCase(0f)]
        [TestCase(-10f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void Validate_WithACellSizeThatIsNotAPositiveNumber_ReportsIt(float cellSizeMetres)
        {
            IReadOnlyList<string> problemList = CreateSettings(cellSizeMetres: cellSizeMetres).Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("the cell size is"));
        }

        [TestCase(0, ROW_COUNT)]
        [TestCase(COLUMN_COUNT, 0)]
        [TestCase(-1, -1)]
        public void Validate_WithASideWithoutCells_ReportsTheGridSize(int columnCount, int rowCount)
        {
            IReadOnlyList<string> problemList = CreateSettings(columnCount: columnCount, rowCount: rowCount).Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain($"the grid is {columnCount} × {rowCount} cells"));
        }

        [TestCase(float.NaN)]
        [TestCase(float.NegativeInfinity)]
        public void Validate_WithABuildLevelThatIsNotANumber_ReportsIt(float buildLevelHeightMetres)
        {
            IReadOnlyList<string> problemList =
                CreateSettings(buildLevelHeightMetres: buildLevelHeightMetres).Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("the build level height is"));
        }

        [Test]
        public void Validate_WithABuildLevelBelowZero_ReturnsNoProblems()
        {
            Assert.That(CreateSettings(buildLevelHeightMetres: -BUILD_LEVEL_HEIGHT_METRES).Validate(), Is.Empty);
        }

        private BuildGridSettings CreateSettings(
            float cellSizeMetres = CELL_SIZE_METRES,
            int columnCount = COLUMN_COUNT,
            int rowCount = ROW_COUNT,
            float buildLevelHeightMetres = BUILD_LEVEL_HEIGHT_METRES)
        {
            return _tracker.Track(BuildGridSettings.CreateForTests(
                cellSizeMetres,
                columnCount,
                rowCount,
                buildLevelHeightMetres));
        }
    }
}
