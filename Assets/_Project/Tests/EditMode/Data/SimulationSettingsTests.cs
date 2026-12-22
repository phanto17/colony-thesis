using System.Collections.Generic;
using Colony.Core;
using Colony.Data;
using NUnit.Framework;

namespace Colony.Tests.Data
{
    /// <summary>
    /// Checks every problem the validation of the simulation settings reports about the day
    /// length and the list of game speeds.
    /// </summary>
    public sealed class SimulationSettingsTests
    {
        private const double DOUBLE_SPEED = 2.0;
        private const double TRIPLE_SPEED = 3.0;
        private const double HALF_SPEED = 0.5;
        private const double SHORTEST_VALID_DAY_SECONDS = Simulation.DEFAULT_TICK_SECONDS;

        private readonly TestObjectTracker _tracker = new TestObjectTracker();

        [TearDown]
        public void DestroyCreatedObjects()
        {
            _tracker.DestroyAll();
        }

        [Test]
        public void Validate_WithRisingSpeedsIncludingNormal_ReturnsNoProblems()
        {
            Assert.That(Validate(SimulationClock.NORMAL_SPEED, DOUBLE_SPEED, TRIPLE_SPEED), Is.Empty);
        }

        [Test]
        public void Validate_WithOnlyNormalSpeed_ReturnsNoProblems()
        {
            Assert.That(Validate(SimulationClock.NORMAL_SPEED), Is.Empty);
        }

        [Test]
        public void Validate_WithSpeedSlowerThanNormal_ReturnsNoProblems()
        {
            Assert.That(Validate(HALF_SPEED, SimulationClock.NORMAL_SPEED), Is.Empty);
        }

        [Test]
        public void Validate_WithEmptyList_ReturnsOneProblem()
        {
            Assert.That(Validate(), Has.Count.EqualTo(1));
        }

        [Test]
        public void Validate_WithNullList_ReturnsOneProblem()
        {
            SimulationSettings settings = _tracker.Track(SimulationSettings.CreateForTests(null));

            Assert.That(settings.Validate(), Has.Count.EqualTo(1));
        }

        [TestCase(0.0)]
        [TestCase(-1.0)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(double.NaN)]
        public void Validate_WithSpeedThatIsNotPositive_ReturnsOneProblem(double badSpeed)
        {
            Assert.That(Validate(SimulationClock.NORMAL_SPEED, badSpeed), Has.Count.EqualTo(1));
        }

        [Test]
        public void Validate_WithSpeedsFallingOrder_ReturnsOneProblem()
        {
            Assert.That(Validate(SimulationClock.NORMAL_SPEED, TRIPLE_SPEED, DOUBLE_SPEED), Has.Count.EqualTo(1));
        }

        [Test]
        public void Validate_WithRepeatedSpeed_ReturnsOneProblem()
        {
            Assert.That(Validate(SimulationClock.NORMAL_SPEED, DOUBLE_SPEED, DOUBLE_SPEED), Has.Count.EqualTo(1));
        }

        [Test]
        public void Validate_WithoutNormalSpeed_ReturnsOneProblem()
        {
            Assert.That(Validate(DOUBLE_SPEED, TRIPLE_SPEED), Has.Count.EqualTo(1));
        }

        [Test]
        public void Validate_WithBadSpeedBetweenGoodOnes_DoesNotAlsoReportTheOrder()
        {
            Assert.That(Validate(SimulationClock.NORMAL_SPEED, -1.0, DOUBLE_SPEED), Has.Count.EqualTo(1));
        }

        [Test]
        public void Validate_WithADayOfExactlyOneTick_ReturnsNoProblems()
        {
            Assert.That(ValidateDayLength(SHORTEST_VALID_DAY_SECONDS), Is.Empty);
        }

        [TestCase(0.0)]
        [TestCase(-1.0)]
        [TestCase(SHORTEST_VALID_DAY_SECONDS / 2.0)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void Validate_WithADayShorterThanATickOrNotANumber_ReportsTheDayLength(double dayLengthSeconds)
        {
            IReadOnlyList<string> problemList = ValidateDayLength(dayLengthSeconds);

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("the day length is"));
        }

        private IReadOnlyList<string> ValidateDayLength(double dayLengthSeconds)
        {
            SimulationSettings settings = SimulationSettings.CreateForTests(
                new[] { SimulationClock.NORMAL_SPEED },
                dayLengthSeconds);
            return _tracker.Track(settings).Validate();
        }

        private IReadOnlyList<string> Validate(params double[] gameSpeedArray)
        {
            return _tracker.Track(SimulationSettings.CreateForTests(gameSpeedArray)).Validate();
        }
    }
}
