using Colony.Data;
using Colony.Game;
using NUnit.Framework;
using UnityEngine;

namespace Colony.Tests.Game
{
    /// <summary>
    /// Checks how far the camera may look from the map centre at each distance: the whole reach
    /// when close, a small one at the farthest zoom, and an even change in between.
    /// </summary>
    public sealed class CameraPanRangeTests
    {
        private const float FULL_PAN_MAX_DISTANCE_METRES = 100f;
        private const float MAX_DISTANCE_METRES = 300f;
        private const float PAN_LIMIT_AT_MAX_DISTANCE_METRES = 40f;
        private const float TOLERANCE_METRES = 0.0001f;

        // Different along X and Z, so a mix-up of the two axes shows.
        private static readonly Vector2 FULL_LIMIT_METRES = new Vector2(200f, 120f);

        private CameraPanRange _panRange;

        [SetUp]
        public void CreatePanRange()
        {
            _panRange = new CameraPanRange(
                FULL_LIMIT_METRES,
                FULL_PAN_MAX_DISTANCE_METRES,
                MAX_DISTANCE_METRES,
                PAN_LIMIT_AT_MAX_DISTANCE_METRES);
        }

        [TestCase(0f)]
        [TestCase(60f)]
        [TestCase(FULL_PAN_MAX_DISTANCE_METRES)]
        public void GetLimitMetres_CameraWithinFullPanDistance_ReturnsFullLimit(float cameraDistanceMetres)
        {
            Vector2 limitMetres = _panRange.GetLimitMetres(cameraDistanceMetres);

            Assert.That(limitMetres, Is.EqualTo(FULL_LIMIT_METRES));
        }

        [TestCase(MAX_DISTANCE_METRES)]
        [TestCase(450f)]
        public void GetLimitMetres_CameraAtOrBeyondMaxDistance_ReturnsLimitAtMaxDistance(float cameraDistanceMetres)
        {
            Vector2 limitMetres = _panRange.GetLimitMetres(cameraDistanceMetres);

            Assert.That(limitMetres.x, Is.EqualTo(PAN_LIMIT_AT_MAX_DISTANCE_METRES));
            Assert.That(limitMetres.y, Is.EqualTo(PAN_LIMIT_AT_MAX_DISTANCE_METRES));
        }

        [TestCase(150f, 160f, 100f)]
        [TestCase(200f, 120f, 80f)]
        [TestCase(250f, 80f, 60f)]
        public void GetLimitMetres_CameraBetweenTheTwoDistances_ShrinksEvenlyAlongBothAxes(
            float cameraDistanceMetres,
            float expectedLimitXMetres,
            float expectedLimitZMetres)
        {
            Vector2 limitMetres = _panRange.GetLimitMetres(cameraDistanceMetres);

            Assert.That(limitMetres.x, Is.EqualTo(expectedLimitXMetres).Within(TOLERANCE_METRES));
            Assert.That(limitMetres.y, Is.EqualTo(expectedLimitZMetres).Within(TOLERANCE_METRES));
        }

        [Test]
        public void GetLimitMetres_NoPanLeftAtMaxDistance_ReturnsZeroAtMaxDistance()
        {
            CameraPanRange panRange = new CameraPanRange(
                FULL_LIMIT_METRES,
                FULL_PAN_MAX_DISTANCE_METRES,
                MAX_DISTANCE_METRES,
                panLimitAtMaxDistanceMetres: 0f);

            Vector2 limitMetres = panRange.GetLimitMetres(MAX_DISTANCE_METRES);

            Assert.That(limitMetres, Is.EqualTo(Vector2.zero));
        }

        // The reach at the farthest zoom can never be larger than the reach of a close camera.
        [Test]
        public void GetLimitMetres_LimitAtMaxDistanceAboveFullLimit_IsCutToFullLimit()
        {
            float aboveFullLimitMetres = FULL_LIMIT_METRES.x + FULL_LIMIT_METRES.y;
            CameraPanRange panRange = new CameraPanRange(
                FULL_LIMIT_METRES,
                FULL_PAN_MAX_DISTANCE_METRES,
                MAX_DISTANCE_METRES,
                aboveFullLimitMetres);

            Vector2 limitMetres = panRange.GetLimitMetres(MAX_DISTANCE_METRES);

            Assert.That(limitMetres, Is.EqualTo(FULL_LIMIT_METRES));
        }

        [Test]
        public void GetLimitMetres_FullPanDistanceEqualToMaxDistance_KeepsFullLimitUpToIt()
        {
            CameraPanRange panRange = new CameraPanRange(
                FULL_LIMIT_METRES,
                MAX_DISTANCE_METRES,
                MAX_DISTANCE_METRES,
                PAN_LIMIT_AT_MAX_DISTANCE_METRES);

            Vector2 limitAtMaxDistanceMetres = panRange.GetLimitMetres(MAX_DISTANCE_METRES);

            Assert.That(limitAtMaxDistanceMetres, Is.EqualTo(FULL_LIMIT_METRES));
        }

        [Test]
        public void GetFullLimitMetres_ForAGrid_IsHalfTheGridAlongEachAxis()
        {
            const float CELL_SIZE_METRES = 10f;
            const int COLUMN_COUNT = 48;
            const int ROW_COUNT = 40;
            BuildGridSettings gridSettings = BuildGridSettings.CreateForTests(
                CELL_SIZE_METRES, COLUMN_COUNT, ROW_COUNT, buildLevelHeightMetres: 0f);

            try
            {
                Vector2 fullLimitMetres = CameraPanRange.GetFullLimitMetres(gridSettings);

                Assert.That(fullLimitMetres.x, Is.EqualTo(COLUMN_COUNT * CELL_SIZE_METRES / 2f).Within(TOLERANCE_METRES));
                Assert.That(fullLimitMetres.y, Is.EqualTo(ROW_COUNT * CELL_SIZE_METRES / 2f).Within(TOLERANCE_METRES));
            }
            finally
            {
                Object.DestroyImmediate(gridSettings);
            }
        }

        [Test]
        public void GetFullLimitMetres_WithoutGridSettings_Throws()
        {
            Assert.Throws<System.ArgumentNullException>(() => CameraPanRange.GetFullLimitMetres(null));
        }

        [TestCase(-1f, 120f, PAN_LIMIT_AT_MAX_DISTANCE_METRES)]
        [TestCase(200f, -1f, PAN_LIMIT_AT_MAX_DISTANCE_METRES)]
        [TestCase(200f, 120f, -1f)]
        [TestCase(float.NaN, 120f, PAN_LIMIT_AT_MAX_DISTANCE_METRES)]
        public void Constructor_WithANegativeLimit_Throws(
            float fullLimitXMetres,
            float fullLimitZMetres,
            float panLimitAtMaxDistanceMetres)
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new CameraPanRange(
                new Vector2(fullLimitXMetres, fullLimitZMetres),
                FULL_PAN_MAX_DISTANCE_METRES,
                MAX_DISTANCE_METRES,
                panLimitAtMaxDistanceMetres));
        }

        [TestCase(-1f)]
        [TestCase(MAX_DISTANCE_METRES + 1f)]
        [TestCase(float.NaN)]
        public void Constructor_WithTheFullReachEndingOutsideTheZoomRange_Throws(float fullPanMaxDistanceMetres)
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new CameraPanRange(
                FULL_LIMIT_METRES,
                fullPanMaxDistanceMetres,
                MAX_DISTANCE_METRES,
                PAN_LIMIT_AT_MAX_DISTANCE_METRES));
        }
    }
}
