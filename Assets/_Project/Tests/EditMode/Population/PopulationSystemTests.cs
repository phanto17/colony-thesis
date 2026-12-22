using System.Collections.Generic;
using Colony.Core;
using Colony.Data;
using Colony.Economy;
using Colony.Population;
using NUnit.Framework;

namespace Colony.Tests.Population
{
    /// <summary>
    /// Daily food and water upkeep, run through <see cref="Simulation.Step"/>. With 0.1 s ticks
    /// and a 1 s day, one day is 10 ticks: the first upkeep happens at the start of day 1, on
    /// tick 10.
    /// </summary>
    public sealed class PopulationSystemTests
    {
        private const double TICK_SECONDS = 0.1;
        private const int TICKS_PER_DAY = 10;
        private const double DAY_LENGTH_SECONDS = TICKS_PER_DAY * TICK_SECONDS;
        private const int STORAGE_CAPACITY = 1000;
        private const int STARTING_COLONISTS = 10;
        private const int FOOD_PER_COLONIST = 1;
        private const int WATER_PER_COLONIST = 1;
        private const int LOST_AT_COLONISTS = 0;

        // 50 food and 50 water feed 10 colonists, at 1 each per day, for five days.
        private const int DAYS_THE_STOCK_LASTS = 5;

        private readonly TestObjectTracker _tracker = new TestObjectTracker();
        private readonly List<ColonistCountChanged> _countMessageList = new List<ColonistCountChanged>();
        private readonly List<DailyUpkeepDone> _upkeepMessageList = new List<DailyUpkeepDone>();
        private readonly List<ColonyLost> _lostMessageList = new List<ColonyLost>();

        private ResourceDefinition _food;
        private ResourceDefinition _water;
        private Simulation _simulation;
        private GlobalStorage _storage;
        private PopulationSystem _population;

        [SetUp]
        public void CreateResources()
        {
            _food = _tracker.Track(ResourceDefinition.CreateForTests("food", ResourceCategory.Food));
            _water = _tracker.Track(ResourceDefinition.CreateForTests("water", ResourceCategory.Water));
        }

        [TearDown]
        public void DestroyCreatedObjects()
        {
            _tracker.DestroyAll();
            _countMessageList.Clear();
            _upkeepMessageList.Clear();
            _lostMessageList.Clear();
        }

        [Test]
        public void Constructor_NewColony_StartsWithTheStartingColonists()
        {
            CreateColony(storedFood: 50, storedWater: 50);

            Assert.That(_population.ColonistCount, Is.EqualTo(STARTING_COLONISTS));
            Assert.That(_population.IsLost, Is.False);
        }

        [Test]
        public void Constructor_WithStorageWithoutWater_Throws()
        {
            Simulation simulation = new Simulation(TICK_SECONDS, DAY_LENGTH_SECONDS);
            GlobalStorage storage = new GlobalStorage(
                new[] { _food },
                _tracker.Track(StorageSettings.CreateForTests(new[] { new ResourceAmount(_food, STORAGE_CAPACITY) })),
                simulation.EventBus);

            Assert.That(
                () => new PopulationSystem(simulation.Calendar, storage, CreateSettings(), simulation.EventBus),
                Throws.ArgumentException);
        }

        [Test]
        public void Constructor_WithSettingsWithoutAFoodResource_Throws()
        {
            Simulation simulation = new Simulation(TICK_SECONDS, DAY_LENGTH_SECONDS);
            PopulationSettings settings = _tracker.Track(PopulationSettings.CreateForTests(
                foodResource: null,
                _water,
                STARTING_COLONISTS,
                FOOD_PER_COLONIST,
                WATER_PER_COLONIST,
                LOST_AT_COLONISTS));

            Assert.That(
                () => new PopulationSystem(simulation.Calendar, CreateStorage(simulation), settings, simulation.EventBus),
                Throws.ArgumentException);
        }

        [TestCase(0, FOOD_PER_COLONIST, WATER_PER_COLONIST, LOST_AT_COLONISTS)]
        [TestCase(STARTING_COLONISTS, -1, WATER_PER_COLONIST, LOST_AT_COLONISTS)]
        [TestCase(STARTING_COLONISTS, FOOD_PER_COLONIST, -1, LOST_AT_COLONISTS)]
        [TestCase(STARTING_COLONISTS, FOOD_PER_COLONIST, WATER_PER_COLONIST, -1)]
        public void Constructor_WithANumberBelowItsMinimum_Throws(
            int startingColonists,
            int foodPerColonist,
            int waterPerColonist,
            int lostAtColonists)
        {
            Simulation simulation = new Simulation(TICK_SECONDS, DAY_LENGTH_SECONDS);
            PopulationSettings settings = _tracker.Track(PopulationSettings.CreateForTests(
                _food,
                _water,
                startingColonists,
                foodPerColonist,
                waterPerColonist,
                lostAtColonists));

            Assert.That(
                () => new PopulationSystem(simulation.Calendar, CreateStorage(simulation), settings, simulation.EventBus),
                Throws.ArgumentException);
        }

        [Test]
        public void Constructor_WithoutACalendar_Throws()
        {
            Simulation simulation = new Simulation(TICK_SECONDS, DAY_LENGTH_SECONDS);

            Assert.That(
                () => new PopulationSystem(null, CreateStorage(simulation), CreateSettings(), simulation.EventBus),
                Throws.ArgumentNullException);
        }

        [Test]
        public void Constructor_WithoutStorage_Throws()
        {
            Simulation simulation = new Simulation(TICK_SECONDS, DAY_LENGTH_SECONDS);

            Assert.That(
                () => new PopulationSystem(simulation.Calendar, null, CreateSettings(), simulation.EventBus),
                Throws.ArgumentNullException);
        }

        [Test]
        public void Constructor_WithoutSettings_Throws()
        {
            Simulation simulation = new Simulation(TICK_SECONDS, DAY_LENGTH_SECONDS);

            Assert.That(
                () => new PopulationSystem(simulation.Calendar, CreateStorage(simulation), null, simulation.EventBus),
                Throws.ArgumentNullException);
        }

        [Test]
        public void Constructor_WithoutAnEventBus_Throws()
        {
            Simulation simulation = new Simulation(TICK_SECONDS, DAY_LENGTH_SECONDS);

            Assert.That(
                () => new PopulationSystem(simulation.Calendar, CreateStorage(simulation), CreateSettings(), null),
                Throws.ArgumentNullException);
        }

        [Test]
        public void Step_DuringDayZero_TakesNothing()
        {
            CreateColony(storedFood: 50, storedWater: 50);

            _simulation.Step(TICKS_PER_DAY - 1);

            Assert.That(_storage.GetAmount(_food), Is.EqualTo(50));
            Assert.That(_storage.GetAmount(_water), Is.EqualTo(50));
            Assert.That(_upkeepMessageList, Is.Empty);
        }

        [Test]
        public void Step_ToDayOneWithEnoughStock_FeedsEveryColonist()
        {
            CreateColony(storedFood: 50, storedWater: 50);

            _simulation.Step(TICKS_PER_DAY);

            Assert.That(_population.ColonistCount, Is.EqualTo(STARTING_COLONISTS));
            Assert.That(_storage.GetAmount(_food), Is.EqualTo(40));
            Assert.That(_storage.GetAmount(_water), Is.EqualTo(40));
        }

        [Test]
        public void Step_ToDayOneWithEnoughStock_PublishesUpkeepButNoCountChange()
        {
            CreateColony(storedFood: 50, storedWater: 50);

            _simulation.Step(TICKS_PER_DAY);

            Assert.That(_upkeepMessageList, Has.Count.EqualTo(1));
            Assert.That(_upkeepMessageList[0].DayIndex, Is.EqualTo(1));
            Assert.That(_upkeepMessageList[0].FedCount, Is.EqualTo(STARTING_COLONISTS));
            Assert.That(_upkeepMessageList[0].StarvedCount, Is.Zero);
            Assert.That(_countMessageList, Is.Empty);
        }

        [Test]
        public void Step_ThreeDays_TakesUpkeepEachDay()
        {
            CreateColony(storedFood: 50, storedWater: 50);

            _simulation.Step(3 * TICKS_PER_DAY);

            Assert.That(_storage.GetAmount(_food), Is.EqualTo(20));
            Assert.That(_upkeepMessageList, Has.Count.EqualTo(3));
        }

        [Test]
        public void Step_WithStockForExactlyEveryone_FeedsEveryoneAndEmptiesStorage()
        {
            CreateColony(storedFood: STARTING_COLONISTS, storedWater: STARTING_COLONISTS);

            _simulation.Step(TICKS_PER_DAY);

            Assert.That(_population.ColonistCount, Is.EqualTo(STARTING_COLONISTS));
            Assert.That(_storage.GetAmount(_food), Is.Zero);
            Assert.That(_storage.GetAmount(_water), Is.Zero);
        }

        [Test]
        public void Step_WithFoodForSix_SixLiveAndFourStarve()
        {
            CreateColony(storedFood: 6, storedWater: 50);

            _simulation.Step(TICKS_PER_DAY);

            Assert.That(_population.ColonistCount, Is.EqualTo(6));
            Assert.That(_upkeepMessageList[0].FedCount, Is.EqualTo(6));
            Assert.That(_upkeepMessageList[0].StarvedCount, Is.EqualTo(4));
        }

        [Test]
        public void Step_WithFoodForSix_OnlyTheFedEatAndDrink()
        {
            CreateColony(storedFood: 6, storedWater: 50);

            _simulation.Step(TICKS_PER_DAY);

            Assert.That(_storage.GetAmount(_food), Is.Zero);
            Assert.That(_storage.GetAmount(_water), Is.EqualTo(44));
        }

        [Test]
        public void Step_WithLessWaterThanFood_WaterSetsTheBudget()
        {
            CreateColony(storedFood: 50, storedWater: 3);

            _simulation.Step(TICKS_PER_DAY);

            Assert.That(_population.ColonistCount, Is.EqualTo(3));
            Assert.That(_storage.GetAmount(_food), Is.EqualTo(47));
            Assert.That(_storage.GetAmount(_water), Is.Zero);
        }

        [Test]
        public void Step_WithTwoFoodPerColonist_LeftoverBelowOneShareFeedsNobody()
        {
            CreateColony(storedFood: 7, storedWater: 50, foodPerColonist: 2);

            _simulation.Step(TICKS_PER_DAY);

            Assert.That(_population.ColonistCount, Is.EqualTo(3));
            Assert.That(_storage.GetAmount(_food), Is.EqualTo(1));
        }

        [Test]
        public void Step_WhenColonistsStarve_PublishesTheNewCount()
        {
            CreateColony(storedFood: 6, storedWater: 50);

            _simulation.Step(TICKS_PER_DAY);

            Assert.That(_countMessageList, Has.Count.EqualTo(1));
            Assert.That(_countMessageList[0].ColonistCount, Is.EqualTo(6));
        }

        [Test]
        public void Step_WithZeroUpkeep_NobodyStarvesWithEmptyStorage()
        {
            CreateColony(storedFood: 0, storedWater: 0, foodPerColonist: 0, waterPerColonist: 0);

            _simulation.Step(5 * TICKS_PER_DAY);

            Assert.That(_population.ColonistCount, Is.EqualTo(STARTING_COLONISTS));
            Assert.That(_population.IsLost, Is.False);
        }

        [Test]
        public void Step_WithEmptyStorage_EveryoneStarves()
        {
            CreateColony(storedFood: 0, storedWater: 0);

            _simulation.Step(TICKS_PER_DAY);

            Assert.That(_population.ColonistCount, Is.Zero);
        }

        [Test]
        public void Step_WithEmptyStorage_TheColonyIsLostOnDayOne()
        {
            CreateColony(storedFood: 0, storedWater: 0);

            _simulation.Step(TICKS_PER_DAY);

            Assert.That(_population.IsLost, Is.True);
            Assert.That(_lostMessageList, Has.Count.EqualTo(1));
            Assert.That(_lostMessageList[0].DayIndex, Is.EqualTo(1));
        }

        [Test]
        public void Step_WithStockForFiveDays_ColonySurvivesDayFive()
        {
            CreateColony(storedFood: 50, storedWater: 50);

            _simulation.Step(DAYS_THE_STOCK_LASTS * TICKS_PER_DAY);

            Assert.That(_population.ColonistCount, Is.EqualTo(STARTING_COLONISTS));
            Assert.That(_population.IsLost, Is.False);
        }

        [Test]
        public void Step_WithStockForFiveDays_ColonyIsLostOnDaySix()
        {
            CreateColony(storedFood: 50, storedWater: 50);

            _simulation.Step((DAYS_THE_STOCK_LASTS + 1) * TICKS_PER_DAY);

            Assert.That(_population.IsLost, Is.True);
            Assert.That(_lostMessageList[0].DayIndex, Is.EqualTo(DAYS_THE_STOCK_LASTS + 1));
        }

        [Test]
        public void Step_AfterTheColonyIsLost_NothingMoreHappens()
        {
            CreateColony(storedFood: 0, storedWater: 0);
            _simulation.Step(TICKS_PER_DAY);
            _storage.Add(_food, 50);
            _storage.Add(_water, 50);

            _simulation.Step(3 * TICKS_PER_DAY);

            Assert.That(_storage.GetAmount(_food), Is.EqualTo(50));
            Assert.That(_upkeepMessageList, Has.Count.EqualTo(1));
            Assert.That(_lostMessageList, Has.Count.EqualTo(1));
        }

        [Test]
        public void Step_DroppingToTheLostAtCount_LosesTheColony()
        {
            CreateColony(storedFood: 2, storedWater: 50, lostAtColonists: 2);

            _simulation.Step(TICKS_PER_DAY);

            Assert.That(_population.ColonistCount, Is.EqualTo(2));
            Assert.That(_population.IsLost, Is.True);
        }

        [Test]
        public void Step_StayingAboveTheLostAtCount_KeepsTheColony()
        {
            CreateColony(storedFood: 3, storedWater: 50, lostAtColonists: 2);

            _simulation.Step(TICKS_PER_DAY);

            Assert.That(_population.ColonistCount, Is.EqualTo(3));
            Assert.That(_population.IsLost, Is.False);
        }

        [Test]
        public void CaptureState_AfterStarvation_HoldsCountAndLostFlag()
        {
            CreateColony(storedFood: 0, storedWater: 0);
            _simulation.Step(TICKS_PER_DAY);

            PopulationState state = _population.CaptureState();

            Assert.That(state.ColonistCount, Is.Zero);
            Assert.That(state.IsLost, Is.True);
        }

        [Test]
        public void Restore_SavedState_PutsItBackAndPublishesTheCount()
        {
            CreateColony(storedFood: 50, storedWater: 50);

            _population.Restore(new PopulationState(colonistCount: 4, isLost: false));

            Assert.That(_population.ColonistCount, Is.EqualTo(4));
            Assert.That(_population.IsLost, Is.False);
            Assert.That(_countMessageList, Has.Count.EqualTo(1));
            Assert.That(_countMessageList[0].ColonistCount, Is.EqualTo(4));
        }

        [Test]
        public void Restore_LostState_StopsUpkeep()
        {
            CreateColony(storedFood: 50, storedWater: 50);

            _population.Restore(new PopulationState(colonistCount: 0, isLost: true));
            _simulation.Step(TICKS_PER_DAY);

            Assert.That(_storage.GetAmount(_food), Is.EqualTo(50));
            Assert.That(_upkeepMessageList, Is.Empty);
        }

        [Test]
        public void Restore_NegativeCount_ThrowsAndChangesNothing()
        {
            CreateColony(storedFood: 50, storedWater: 50);

            Assert.That(
                () => _population.Restore(new PopulationState(colonistCount: -1, isLost: false)),
                Throws.ArgumentException);
            Assert.That(_population.ColonistCount, Is.EqualTo(STARTING_COLONISTS));
        }

        [Test]
        public void Restore_Null_Throws()
        {
            CreateColony(storedFood: 50, storedWater: 50);

            Assert.That(() => _population.Restore(null), Throws.ArgumentNullException);
        }

        private void CreateColony(
            int storedFood,
            int storedWater,
            int foodPerColonist = FOOD_PER_COLONIST,
            int waterPerColonist = WATER_PER_COLONIST,
            int lostAtColonists = LOST_AT_COLONISTS)
        {
            _simulation = new Simulation(TICK_SECONDS, DAY_LENGTH_SECONDS);
            _simulation.EventBus.Subscribe<ColonistCountChanged>(_countMessageList.Add);
            _simulation.EventBus.Subscribe<DailyUpkeepDone>(_upkeepMessageList.Add);
            _simulation.EventBus.Subscribe<ColonyLost>(_lostMessageList.Add);

            StorageSettings storageSettings = _tracker.Track(StorageSettings.CreateForTests(
                new[] { new ResourceAmount(_food, STORAGE_CAPACITY), new ResourceAmount(_water, STORAGE_CAPACITY) },
                new[] { new ResourceAmount(_food, storedFood), new ResourceAmount(_water, storedWater) }));
            _storage = new GlobalStorage(new[] { _food, _water }, storageSettings, _simulation.EventBus);
            _storage.AddStartingStock();

            _population = new PopulationSystem(
                _simulation.Calendar,
                _storage,
                CreateSettings(foodPerColonist, waterPerColonist, lostAtColonists),
                _simulation.EventBus);
        }

        // Empty storage that holds food and water, for the tests of the constructor's checks.
        private GlobalStorage CreateStorage(Simulation simulation)
        {
            StorageSettings storageSettings = _tracker.Track(StorageSettings.CreateForTests(
                new[] { new ResourceAmount(_food, STORAGE_CAPACITY), new ResourceAmount(_water, STORAGE_CAPACITY) }));
            return new GlobalStorage(new[] { _food, _water }, storageSettings, simulation.EventBus);
        }

        private PopulationSettings CreateSettings(
            int foodPerColonist = FOOD_PER_COLONIST,
            int waterPerColonist = WATER_PER_COLONIST,
            int lostAtColonists = LOST_AT_COLONISTS)
        {
            return _tracker.Track(PopulationSettings.CreateForTests(
                _food,
                _water,
                STARTING_COLONISTS,
                foodPerColonist,
                waterPerColonist,
                lostAtColonists));
        }
    }
}
