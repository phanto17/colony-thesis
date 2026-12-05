using System.Collections.Generic;
using Colony.Data;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace Colony.Tests.Data
{
    public sealed class PopulationSettingsTests
    {
        private const int STARTING_COLONISTS = 10;
        private const int FOOD_PER_COLONIST = 1;
        private const int WATER_PER_COLONIST = 1;
        private const int LOST_AT_COLONISTS = 0;

        private readonly List<Object> _createdObjectList = new List<Object>();

        private ResourceDefinition _food;
        private ResourceDefinition _water;
        private ResourceDefinition[] _knownResourceArray;

        [SetUp]
        public void CreateObjects()
        {
            _food = Track(ResourceDefinition.CreateForTests("food", ResourceCategory.Food));
            _water = Track(ResourceDefinition.CreateForTests("water", ResourceCategory.Water));
            _knownResourceArray = new[] { _food, _water };
        }

        [TearDown]
        public void DestroyCreatedObjects()
        {
            for (int i = 0; i < _createdObjectList.Count; i++)
            {
                Object.DestroyImmediate(_createdObjectList[i]);
            }

            _createdObjectList.Clear();
        }

        [Test]
        public void Validate_WithValidSettings_ReturnsNoProblems()
        {
            Assert.That(Validate(CreateSettings()), Is.Empty);
        }

        [Test]
        public void Validate_WithZeroUpkeep_ReturnsNoProblems()
        {
            PopulationSettings settings = CreateSettings(foodPerColonist: 0, waterPerColonist: 0);

            Assert.That(Validate(settings), Is.Empty);
        }

        [Test]
        public void Validate_WithNullResourceList_Throws()
        {
            PopulationSettings settings = CreateSettings();

            Assert.That(() => settings.Validate(null), Throws.ArgumentNullException);
        }

        [Test]
        public void Validate_WithNoFoodResource_ReportsIt()
        {
            IReadOnlyList<string> problemList = Validate(CreateSettingsWithResources(null, _water));

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("no food resource is set"));
        }

        [Test]
        public void Validate_WithNoWaterResource_ReportsIt()
        {
            IReadOnlyList<string> problemList = Validate(CreateSettingsWithResources(_food, null));

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("no water resource is set"));
        }

        [Test]
        public void Validate_WithFoodResourceMissingFromDatabase_ReportsIt()
        {
            _knownResourceArray = new[] { _water };

            IReadOnlyList<string> problemList = Validate(CreateSettings());

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("the food resource 'food' is not in the game database"));
        }

        [Test]
        public void Validate_WithWaterAsFood_ReportsTheCategory()
        {
            IReadOnlyList<string> problemList = Validate(CreateSettingsWithResources(_water, _water));

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("the food resource 'water' has the category Water; it must be Food"));
        }

        [Test]
        public void Validate_WithFoodAsWater_ReportsTheCategory()
        {
            IReadOnlyList<string> problemList = Validate(CreateSettingsWithResources(_food, _food));

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("the water resource 'food' has the category Food; it must be Water"));
        }

        [Test]
        public void Validate_WithNoStartingColonists_ReportsIt()
        {
            IReadOnlyList<string> problemList = Validate(CreateSettings(startingColonists: 0));

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("the starting colonist count is 0; it must be at least 1"));
        }

        [Test]
        public void Validate_WithNegativeLostAtCount_ReportsIt()
        {
            IReadOnlyList<string> problemList = Validate(CreateSettings(lostAtColonists: -1));

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("the lost-at colonist count is -1; it must be at least 0"));
        }

        [Test]
        public void Validate_WithLostAtCountEqualToStartingCount_ReportsIt()
        {
            IReadOnlyList<string> problemList = Validate(CreateSettings(lostAtColonists: STARTING_COLONISTS));

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("so it would be lost from the start"));
        }

        [Test]
        public void Validate_WithLostAtCountJustBelowStartingCount_ReturnsNoProblems()
        {
            PopulationSettings settings = CreateSettings(lostAtColonists: STARTING_COLONISTS - 1);

            Assert.That(Validate(settings), Is.Empty);
        }

        [Test]
        public void Validate_WithNegativeFoodUpkeep_ReportsIt()
        {
            IReadOnlyList<string> problemList = Validate(CreateSettings(foodPerColonist: -1));

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("food per colonist per day is -1; it must be at least 0"));
        }

        [Test]
        public void Validate_WithNegativeWaterUpkeep_ReportsIt()
        {
            IReadOnlyList<string> problemList = Validate(CreateSettings(waterPerColonist: -1));

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("water per colonist per day is -1; it must be at least 0"));
        }

        [Test]
        public void Validate_WithSeveralProblems_ReportsEachOnce()
        {
            PopulationSettings settings = Track(PopulationSettings.CreateForTests(
                foodResource: null,
                waterResource: null,
                startingColonistCount: 0,
                foodPerColonistPerDay: -1,
                waterPerColonistPerDay: WATER_PER_COLONIST,
                lostAtColonistCount: LOST_AT_COLONISTS));

            Assert.That(Validate(settings), Has.Count.EqualTo(4));
        }

        private IReadOnlyList<string> Validate(PopulationSettings settings)
        {
            return settings.Validate(_knownResourceArray);
        }

        private PopulationSettings CreateSettings(
            int startingColonists = STARTING_COLONISTS,
            int foodPerColonist = FOOD_PER_COLONIST,
            int waterPerColonist = WATER_PER_COLONIST,
            int lostAtColonists = LOST_AT_COLONISTS)
        {
            return Track(PopulationSettings.CreateForTests(
                _food,
                _water,
                startingColonists,
                foodPerColonist,
                waterPerColonist,
                lostAtColonists));
        }

        private PopulationSettings CreateSettingsWithResources(
            ResourceDefinition foodResource,
            ResourceDefinition waterResource)
        {
            return Track(PopulationSettings.CreateForTests(
                foodResource,
                waterResource,
                STARTING_COLONISTS,
                FOOD_PER_COLONIST,
                WATER_PER_COLONIST,
                LOST_AT_COLONISTS));
        }

        private T Track<T>(T createdObject) where T : Object
        {
            _createdObjectList.Add(createdObject);
            return createdObject;
        }
    }
}
