using System.Collections.Generic;
using Colony.Data;
using NUnit.Framework;

namespace Colony.Tests.Data
{
    /// <summary>
    /// Checks the recipe checks of the game database: identity, duration, inputs and outputs.
    /// </summary>
    public sealed class GameDatabaseRecipeTests
    {
        private const string IRON_ID = "iron";
        private const string STEEL_ID = "steel";
        private const string STEEL_RECIPE_ID = "steel-recipe";
        private const float VALID_DURATION_SECONDS = 10f;
        private const int VALID_AMOUNT = 2;

        private readonly DataTestObjects _testObjects = new DataTestObjects();

        private ResourceDefinition _iron;
        private ResourceDefinition _steel;

        [SetUp]
        public void CreateResources()
        {
            _iron = _testObjects.CreateResource(IRON_ID);
            _steel = _testObjects.CreateResource(STEEL_ID);
        }

        [TearDown]
        public void DestroyCreatedObjects()
        {
            _testObjects.DestroyAll();
        }

        [Test]
        public void Validate_WithValidRecipe_ReturnsNoProblems()
        {
            GameDatabase database = CreateDatabaseWith(CreateSteelRecipe(STEEL_RECIPE_ID, VALID_DURATION_SECONDS));

            Assert.That(database.Validate(), Is.Empty);
        }

        [Test]
        public void Validate_WithEmptyRecipeSlot_ReportsTheSlot()
        {
            GameDatabase database = CreateDatabaseWith(new RecipeDefinition[] { null });

            IReadOnlyList<string> problemList = database.Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("Recipe list: entry 1 is empty"));
        }

        [TestCase("")]
        [TestCase(null)]
        public void Validate_WithEmptyRecipeId_ReportsIt(string id)
        {
            RecipeDefinition recipe = CreateSteelRecipe(id, VALID_DURATION_SECONDS);
            GameDatabase database = CreateDatabaseWith(recipe);

            IReadOnlyList<string> problemList = database.Validate();

            // The test recipe uses its id as its display name, so both are reported.
            Assert.That(problemList, Has.Count.EqualTo(2));
            Assert.That(problemList[0], Does.Contain("the id is empty"));
        }

        [Test]
        public void Validate_WithDuplicateRecipeId_ReportsTheSecondOne()
        {
            GameDatabase database = CreateDatabaseWith(
                CreateSteelRecipe(STEEL_RECIPE_ID, VALID_DURATION_SECONDS),
                CreateSteelRecipe(STEEL_RECIPE_ID, VALID_DURATION_SECONDS));

            IReadOnlyList<string> problemList = database.Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain($"the id '{STEEL_RECIPE_ID}' is used more than once"));
        }

        [Test]
        public void Validate_WithSameIdForRecipeAndResource_ReturnsNoProblems()
        {
            GameDatabase database = CreateDatabaseWith(CreateSteelRecipe(STEEL_ID, VALID_DURATION_SECONDS));

            Assert.That(database.Validate(), Is.Empty);
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void Validate_WithDurationNotAPositiveNumber_ReportsIt(float durationSeconds)
        {
            GameDatabase database = CreateDatabaseWith(CreateSteelRecipe(STEEL_RECIPE_ID, durationSeconds));

            IReadOnlyList<string> problemList = database.Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("the duration is"));
        }

        [TestCase(0.1f)]
        [TestCase(0.001f)]
        public void Validate_WithSmallPositiveDuration_ReturnsNoProblems(float durationSeconds)
        {
            GameDatabase database = CreateDatabaseWith(CreateSteelRecipe(STEEL_RECIPE_ID, durationSeconds));

            Assert.That(database.Validate(), Is.Empty);
        }

        [Test]
        public void Validate_WithNoInputs_ReportsIt()
        {
            RecipeDefinition recipe = _testObjects.CreateRecipe(
                STEEL_RECIPE_ID,
                new ResourceAmount[0],
                new[] { new ResourceAmount(_steel, 1) },
                VALID_DURATION_SECONDS);
            GameDatabase database = CreateDatabaseWith(recipe);

            IReadOnlyList<string> problemList = database.Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("there are no inputs"));
        }

        [Test]
        public void Validate_WithNoOutputs_ReportsIt()
        {
            RecipeDefinition recipe = _testObjects.CreateRecipe(
                STEEL_RECIPE_ID,
                new[] { new ResourceAmount(_iron, VALID_AMOUNT) },
                new ResourceAmount[0],
                VALID_DURATION_SECONDS);
            GameDatabase database = CreateDatabaseWith(recipe);

            IReadOnlyList<string> problemList = database.Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("there are no outputs"));
        }

        [Test]
        public void Validate_WithInputAmountBelowOne_ReportsTheInput()
        {
            RecipeDefinition recipe = _testObjects.CreateRecipe(
                STEEL_RECIPE_ID,
                new[] { new ResourceAmount(_iron, 0) },
                new[] { new ResourceAmount(_steel, 1) },
                VALID_DURATION_SECONDS);
            GameDatabase database = CreateDatabaseWith(recipe);

            IReadOnlyList<string> problemList = database.Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("inputs entry 1 has the amount 0"));
        }

        [Test]
        public void Validate_WithOutputResourceMissingFromDatabase_ReportsTheOutput()
        {
            ResourceDefinition copper = _testObjects.CreateResource("copper");
            RecipeDefinition recipe = _testObjects.CreateRecipe(
                STEEL_RECIPE_ID,
                new[] { new ResourceAmount(_iron, VALID_AMOUNT) },
                new[] { new ResourceAmount(copper, 1) },
                VALID_DURATION_SECONDS);
            GameDatabase database = CreateDatabaseWith(recipe);

            IReadOnlyList<string> problemList = database.Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("outputs entry 1 uses 'copper'"));
        }

        [Test]
        public void Validate_WithSameResourceAsInputAndOutput_ReturnsNoProblems()
        {
            RecipeDefinition recipe = _testObjects.CreateRecipe(
                STEEL_RECIPE_ID,
                new[] { new ResourceAmount(_iron, VALID_AMOUNT) },
                new[] { new ResourceAmount(_iron, 1) },
                VALID_DURATION_SECONDS);
            GameDatabase database = CreateDatabaseWith(recipe);

            Assert.That(database.Validate(), Is.Empty);
        }

        private RecipeDefinition CreateSteelRecipe(string id, float durationSeconds)
        {
            return _testObjects.CreateRecipe(
                id,
                new[] { new ResourceAmount(_iron, VALID_AMOUNT) },
                new[] { new ResourceAmount(_steel, 1) },
                durationSeconds);
        }

        private GameDatabase CreateDatabaseWith(params RecipeDefinition[] recipeArray)
        {
            return _testObjects.CreateDatabase(
                new[] { _iron, _steel },
                new BuildingDefinition[0],
                recipeArray);
        }
    }
}
