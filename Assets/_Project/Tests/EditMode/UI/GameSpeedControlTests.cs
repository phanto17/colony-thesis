using System;
using Colony.Core;
using Colony.Data;
using Colony.Economy;
using Colony.Population;
using Colony.UI;
using NUnit.Framework;

namespace Colony.Tests.UI
{
    /// <summary>
    /// Checks what the pause and speed controls do to the simulation clock, and that they are
    /// locked while the colony is lost.
    /// </summary>
    public sealed class GameSpeedControlTests
    {
        private const double TICK_SECONDS = 0.1;
        private const double DAY_LENGTH_SECONDS = 100.0;
        private const int STORAGE_CAPACITY = 100;
        private const int STARTING_COLONISTS = 5;
        private const int NORMAL_SPEED_INDEX = 0;
        private const int DOUBLE_SPEED_INDEX = 1;
        private const int TRIPLE_SPEED_INDEX = 2;
        // Shorter than the clock's 0.25 s frame cap, so the whole frame is counted.
        private const double FRAME_SECONDS = 0.2;
        private const int TICKS_PER_FRAME_AT_NORMAL_SPEED = 2;
        private const int TICKS_PER_FRAME_AT_DOUBLE_SPEED = 4;
        private const double SPEED_NOT_ON_THE_LIST = 1.5;
        private const int INDEX_BEFORE_THE_LIST = -1;
        private const int INDEX_AFTER_THE_LIST = 3;

        private static readonly double[] SPEED_ARRAY = { 1.0, 2.0, 3.0 };

        private readonly TestObjectTracker _tracker = new TestObjectTracker();

        private Simulation _simulation;
        private PopulationSystem _population;
        private GameSpeedControl _control;

        [SetUp]
        public void CreateColony()
        {
            ResourceDefinition food = _tracker.Track(ResourceDefinition.CreateForTests("food", ResourceCategory.Food));
            ResourceDefinition water = _tracker.Track(ResourceDefinition.CreateForTests("water", ResourceCategory.Water));
            _simulation = new Simulation(TICK_SECONDS, DAY_LENGTH_SECONDS);

            StorageSettings storageSettings = _tracker.Track(StorageSettings.CreateForTests(
                new[] { new ResourceAmount(food, STORAGE_CAPACITY), new ResourceAmount(water, STORAGE_CAPACITY) }));
            GlobalStorage storage = new GlobalStorage(new[] { food, water }, storageSettings, _simulation.EventBus);
            PopulationSettings populationSettings = _tracker.Track(PopulationSettings.CreateForTests(
                food,
                water,
                STARTING_COLONISTS,
                foodPerColonistPerDay: 1,
                waterPerColonistPerDay: 1,
                lostAtColonistCount: 0));
            _population = new PopulationSystem(_simulation.Calendar, storage, populationSettings, _simulation.EventBus);

            _control = new GameSpeedControl(_simulation.Clock, SPEED_ARRAY, _population);
        }

        [TearDown]
        public void DestroyCreatedObjects()
        {
            _tracker.DestroyAll();
        }

        [Test]
        public void Constructor_NewGame_RunsAtNormalSpeed()
        {
            Assert.That(_control.IsPaused, Is.False);
            Assert.That(_control.ChosenSpeedIndex, Is.EqualTo(NORMAL_SPEED_INDEX));
        }

        [Test]
        public void Constructor_NewGame_IsNotLocked()
        {
            Assert.That(_control.IsLocked, Is.False);
        }

        [Test]
        public void Constructor_WithoutAClock_Throws()
        {
            Assert.That(() => new GameSpeedControl(null, SPEED_ARRAY, _population), Throws.ArgumentNullException);
        }

        [Test]
        public void Constructor_WithoutSpeeds_Throws()
        {
            Assert.That(() => new GameSpeedControl(_simulation.Clock, null, _population), Throws.ArgumentNullException);
        }

        [Test]
        public void Constructor_WithoutAPopulation_Throws()
        {
            Assert.That(() => new GameSpeedControl(_simulation.Clock, SPEED_ARRAY, null), Throws.ArgumentNullException);
        }

        [Test]
        public void TogglePause_WhileRunning_StopsTime()
        {
            _control.TogglePause();
            _simulation.Update(FRAME_SECONDS);

            Assert.That(_control.IsPaused, Is.True);
            Assert.That(_simulation.Clock.TickCount, Is.EqualTo(0));
        }

        [Test]
        public void TogglePause_Twice_RunsTimeAgain()
        {
            _control.TogglePause();
            _control.TogglePause();
            _simulation.Update(FRAME_SECONDS);

            Assert.That(_control.IsPaused, Is.False);
            Assert.That(_simulation.Clock.TickCount, Is.EqualTo(TICKS_PER_FRAME_AT_NORMAL_SPEED));
        }

        [Test]
        public void ChooseSpeed_DoubleSpeed_RunsTwiceAsManyTicks()
        {
            _control.ChooseSpeed(DOUBLE_SPEED_INDEX);
            _simulation.Update(FRAME_SECONDS);

            Assert.That(_control.ChosenSpeedIndex, Is.EqualTo(DOUBLE_SPEED_INDEX));
            Assert.That(_simulation.Clock.TickCount, Is.EqualTo(TICKS_PER_FRAME_AT_DOUBLE_SPEED));
        }

        [Test]
        public void ChooseSpeed_WhilePaused_ChangesSpeedAndRunsTimeAgain()
        {
            _control.TogglePause();

            _control.ChooseSpeed(TRIPLE_SPEED_INDEX);

            Assert.That(_control.IsPaused, Is.False);
            Assert.That(_simulation.Clock.Speed, Is.EqualTo(SPEED_ARRAY[TRIPLE_SPEED_INDEX]));
        }

        [Test]
        public void TogglePause_AfterChoosingSpeed_KeepsTheChosenSpeed()
        {
            _control.ChooseSpeed(DOUBLE_SPEED_INDEX);

            _control.TogglePause();

            Assert.That(_control.ChosenSpeedIndex, Is.EqualTo(DOUBLE_SPEED_INDEX));
        }

        [TestCase(INDEX_BEFORE_THE_LIST)]
        [TestCase(INDEX_AFTER_THE_LIST)]
        public void ChooseSpeed_IndexOutsideTheList_Throws(int speedIndex)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _control.ChooseSpeed(speedIndex));
        }

        [Test]
        public void TogglePause_ColonyLost_DoesNothing()
        {
            _simulation.Clock.Pause();
            LoseColony();

            _control.TogglePause();

            Assert.That(_control.IsLocked, Is.True);
            Assert.That(_control.IsPaused, Is.True);
        }

        [Test]
        public void ChooseSpeed_ColonyLost_DoesNothing()
        {
            _simulation.Clock.Pause();
            LoseColony();

            _control.ChooseSpeed(TRIPLE_SPEED_INDEX);

            Assert.That(_control.IsPaused, Is.True);
            Assert.That(_control.ChosenSpeedIndex, Is.EqualTo(NORMAL_SPEED_INDEX));
        }

        [Test]
        public void IsLocked_LostColonyLoadedBackAlive_IsFalseAgain()
        {
            LoseColony();

            _population.Restore(new PopulationState(STARTING_COLONISTS, isLost: false));

            Assert.That(_control.IsLocked, Is.False);
        }

        [Test]
        public void ChosenSpeedIndex_SpeedNotOnTheList_IsNull()
        {
            _simulation.Clock.SetSpeed(SPEED_NOT_ON_THE_LIST);

            Assert.That(_control.ChosenSpeedIndex, Is.Null);
        }

        // Loading a saved lost colony is the public way to reach the lost state without
        // starving the colonists day by day.
        private void LoseColony()
        {
            _population.Restore(new PopulationState(0, isLost: true));
        }
    }
}
