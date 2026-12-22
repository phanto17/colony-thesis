using System;
using System.Collections.Generic;
using Colony.Core;
using NUnit.Framework;

namespace Colony.Tests.Core
{
    /// <summary>
    /// Checks that the simulation runs its systems tick by tick in the order they were added,
    /// moves the calendar before them, and restores a saved time without running anything.
    /// </summary>
    public sealed class SimulationTests
    {
        private const double TICK_SECONDS = 0.1;
        private const double DAY_LENGTH_SECONDS = 1.0;
        private const int TICKS_PER_DAY = 10;
        private const double TOLERANCE = 0.000001;
        private const double DOUBLE_SPEED = 2.0;
        private const int HALF_A_DAY_OF_TICKS = TICKS_PER_DAY / 2;
        private const long SAVED_TICK_COUNT = (2 * TICKS_PER_DAY) + HALF_A_DAY_OF_TICKS;
        private const int SAVED_DAY_INDEX = 2;

        private Simulation _simulation;
        private List<string> _journalEntryList;

        [SetUp]
        public void CreateSimulation()
        {
            _simulation = new Simulation(TICK_SECONDS, DAY_LENGTH_SECONDS);
            _journalEntryList = new List<string>();
        }

        [Test]
        public void Constructor_WithDefaults_UsesATenthOfASecondTick()
        {
            Simulation defaultSimulation = new Simulation();

            Assert.That(defaultSimulation.Clock.TickSeconds, Is.EqualTo(0.1));
        }

        [Test]
        public void Constructor_WithDefaults_UsesA48MinuteDay()
        {
            const long TICKS_IN_48_MINUTES = 48 * 60 * 10;

            Simulation defaultSimulation = new Simulation();

            Assert.That(defaultSimulation.Calendar.TicksPerDay, Is.EqualTo(TICKS_IN_48_MINUTES));
        }

        [TestCase(0.0)]
        [TestCase(-1.0)]
        [TestCase(0.05)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void Constructor_WithADayShorterThanATickOrInvalid_Throws(double dayLengthSeconds)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new Simulation(TICK_SECONDS, dayLengthSeconds));
        }

        [Test]
        public void Constructor_WithAnInvalidTickLength_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new Simulation(tickSeconds: 0.0, DAY_LENGTH_SECONDS));
        }

        [Test]
        public void Constructor_WithADayThatIsNotAWholeNumberOfTicks_RoundsToTheNearestTick()
        {
            const double DAY_LENGTH_JUST_OVER_TEN_TICKS_SECONDS = 1.04;

            Simulation simulation = new Simulation(TICK_SECONDS, DAY_LENGTH_JUST_OVER_TEN_TICKS_SECONDS);

            Assert.That(simulation.Calendar.TicksPerDay, Is.EqualTo(TICKS_PER_DAY));
        }

        [Test]
        public void Step_WithTwoSystems_TicksThemInTheOrderTheyWereAdded()
        {
            _simulation.AddSystem(new JournalingSystem("energy", _journalEntryList));
            _simulation.AddSystem(new JournalingSystem("production", _journalEntryList));

            _simulation.Step(2);

            Assert.That(
                _journalEntryList,
                Is.EqualTo(new[] { "energy:1", "production:1", "energy:2", "production:2" }));
        }

        [Test]
        public void Step_ByZeroTicks_TicksNothing()
        {
            _simulation.AddSystem(new JournalingSystem("energy", _journalEntryList));

            _simulation.Step(0);

            Assert.That(_journalEntryList, Is.Empty);
        }

        [Test]
        public void Step_ByANegativeNumberOfTicks_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _simulation.Step(-1));
        }

        [Test]
        public void Step_WhilePaused_StillRunsTheTicks()
        {
            _simulation.Clock.Pause();

            _simulation.Step(3);

            Assert.That(_simulation.Clock.TickCount, Is.EqualTo(3));
        }

        [Test]
        public void Step_IntoANewDay_AnnouncesTheDayBeforeTheSystemsTick()
        {
            _simulation.Calendar.OnDayStarted += JournalDayStarted;
            _simulation.AddSystem(new JournalingSystem("energy", _journalEntryList));
            _simulation.Step(TICKS_PER_DAY - 1);
            _journalEntryList.Clear();

            _simulation.Step(1);

            Assert.That(_journalEntryList, Is.EqualTo(new[] { "day:1", "energy:10" }));
        }

        [Test]
        public void Step_ByADayAndAHalf_GivesEachSystemTheCurrentTickContext()
        {
            ContextCapturingSystem capturingSystem = new ContextCapturingSystem();
            _simulation.AddSystem(capturingSystem);

            _simulation.Step(TICKS_PER_DAY + HALF_A_DAY_OF_TICKS);

            TickContext lastContext = capturingSystem.LastContext;
            Assert.That(lastContext.TickNumber, Is.EqualTo(TICKS_PER_DAY + HALF_A_DAY_OF_TICKS));
            Assert.That(lastContext.DeltaSeconds, Is.EqualTo((float)TICK_SECONDS));
            Assert.That(lastContext.DayIndex, Is.EqualTo(1));
            Assert.That(lastContext.DayProgress, Is.EqualTo(0.5).Within(TOLERANCE));
        }

        [Test]
        public void Update_ByOneTickOfFrameTime_TicksTheSystemsOnce()
        {
            _simulation.AddSystem(new JournalingSystem("energy", _journalEntryList));

            _simulation.Update(TICK_SECONDS);

            Assert.That(_journalEntryList, Is.EqualTo(new[] { "energy:1" }));
        }

        [Test]
        public void Update_ByLessThanATick_TicksNothing()
        {
            _simulation.AddSystem(new JournalingSystem("energy", _journalEntryList));

            _simulation.Update(TICK_SECONDS / 2.0);

            Assert.That(_journalEntryList, Is.Empty);
        }

        [Test]
        public void Update_WhilePaused_TicksNothing()
        {
            _simulation.AddSystem(new JournalingSystem("energy", _journalEntryList));
            _simulation.Clock.Pause();

            _simulation.Update(TICK_SECONDS);

            Assert.That(_journalEntryList, Is.Empty);
        }

        [Test]
        public void Update_AtDoubleSpeed_TicksTwiceAsOften()
        {
            _simulation.AddSystem(new JournalingSystem("energy", _journalEntryList));
            _simulation.Clock.SetSpeed(DOUBLE_SPEED);

            _simulation.Update(TICK_SECONDS);

            Assert.That(_journalEntryList, Is.EqualTo(new[] { "energy:1", "energy:2" }));
        }

        [Test]
        public void Update_WithTheSameTotalTimeInDifferentFrames_RunsTheSameNumberOfTicks()
        {
            Simulation simulationWithLongFrames = new Simulation(TICK_SECONDS, DAY_LENGTH_SECONDS);
            Simulation simulationWithShortFrames = new Simulation(TICK_SECONDS, DAY_LENGTH_SECONDS);

            // One second of play either way: 4 frames of 0.25 s, or 40 frames of 0.025 s.
            const int LONG_FRAME_COUNT = 4;
            const double LONG_FRAME_SECONDS = 0.25;
            const int SHORT_FRAME_COUNT = 40;
            const double SHORT_FRAME_SECONDS = 0.025;
            const int TICKS_IN_ONE_SECOND = 10;

            for (int i = 0; i < LONG_FRAME_COUNT; i++)
            {
                simulationWithLongFrames.Update(LONG_FRAME_SECONDS);
            }

            for (int i = 0; i < SHORT_FRAME_COUNT; i++)
            {
                simulationWithShortFrames.Update(SHORT_FRAME_SECONDS);
            }

            Assert.That(simulationWithLongFrames.Clock.TickCount, Is.EqualTo(TICKS_IN_ONE_SECOND));
            Assert.That(simulationWithShortFrames.Clock.TickCount, Is.EqualTo(TICKS_IN_ONE_SECOND));
        }

        [Test]
        public void Restore_ToASavedTick_SetsClockAndCalendarWithoutTickingOrAnnouncing()
        {
            _simulation.Calendar.OnDayStarted += JournalDayStarted;
            _simulation.AddSystem(new JournalingSystem("energy", _journalEntryList));

            _simulation.Restore(SAVED_TICK_COUNT);

            Assert.That(_simulation.Clock.TickCount, Is.EqualTo(SAVED_TICK_COUNT));
            Assert.That(_simulation.Calendar.DayIndex, Is.EqualTo(SAVED_DAY_INDEX));
            Assert.That(_journalEntryList, Is.Empty);
        }

        [Test]
        public void Step_AfterRestore_ContinuesFromTheSavedTick()
        {
            _simulation.AddSystem(new JournalingSystem("energy", _journalEntryList));
            _simulation.Restore(SAVED_TICK_COUNT);

            _simulation.Step(1);

            Assert.That(_journalEntryList, Is.EqualTo(new[] { $"energy:{SAVED_TICK_COUNT + 1}" }));
        }

        [Test]
        public void Restore_ToANegativeTick_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _simulation.Restore(-1));
        }

        [Test]
        public void Restore_ToATickPastTheLastDay_ThrowsAndLeavesTheClockUnchanged()
        {
            long firstTickPastTheLastDay = (int.MaxValue + 1L) * TICKS_PER_DAY;

            Assert.Throws<ArgumentOutOfRangeException>(() => _simulation.Restore(firstTickPastTheLastDay));
            Assert.That(_simulation.Clock.TickCount, Is.EqualTo(0));
        }

        [Test]
        public void AddSystem_WithoutASystem_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _simulation.AddSystem(null));
        }

        [Test]
        public void AddSystem_WithTheSameSystemTwice_Throws()
        {
            JournalingSystem system = new JournalingSystem("energy", _journalEntryList);
            _simulation.AddSystem(system);

            Assert.Throws<ArgumentException>(() => _simulation.AddSystem(system));
        }

        private void JournalDayStarted(int dayIndex)
        {
            _journalEntryList.Add($"day:{dayIndex}");
        }

        private sealed class JournalingSystem : ISimulationSystem
        {
            private readonly string _systemName;
            private readonly List<string> _journalEntryList;

            public JournalingSystem(string systemName, List<string> journal)
            {
                _systemName = systemName;
                _journalEntryList = journal;
            }

            public void Tick(in TickContext context)
            {
                _journalEntryList.Add($"{_systemName}:{context.TickNumber}");
            }
        }

        private sealed class ContextCapturingSystem : ISimulationSystem
        {
            public TickContext LastContext { get; private set; }

            public void Tick(in TickContext context)
            {
                LastContext = context;
            }
        }
    }
}
