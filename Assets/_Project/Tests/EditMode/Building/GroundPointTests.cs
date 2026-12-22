using System;
using Colony.Building;
using NUnit.Framework;

namespace Colony.Tests.Building
{
    /// <summary>
    /// Checks that a point on the build level holds its two distances and refuses a distance
    /// that is not a number.
    /// </summary>
    public sealed class GroundPointTests
    {
        [Test]
        public void Constructor_WithTwoDistances_HoldsThem()
        {
            const float X_METRES = -12.5f;
            const float Z_METRES = 40f;

            GroundPoint point = new GroundPoint(X_METRES, Z_METRES);

            Assert.That(point.XMetres, Is.EqualTo(X_METRES));
            Assert.That(point.ZMetres, Is.EqualTo(Z_METRES));
        }

        [TestCase(float.NaN, 0f)]
        [TestCase(0f, float.NaN)]
        [TestCase(float.PositiveInfinity, 0f)]
        [TestCase(0f, float.NegativeInfinity)]
        public void Constructor_WithADistanceThatIsNotANumber_Throws(float xMetres, float zMetres)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new GroundPoint(xMetres, zMetres));
        }
    }
}
