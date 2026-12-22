using System.Collections.Generic;
using Colony.Data;
using NUnit.Framework;
using UnityEngine;

namespace Colony.Tests.Data
{
    /// <summary>
    /// Checks the identity, footprint and build cost checks of the game database. The other
    /// building rules, recipes and deposits have their own test classes.
    /// </summary>
    public sealed class GameDatabaseTests
    {
        private const string IRON_ID = "iron";
        private const string STEEL_ID = "steel";
        private const string SILO_ID = "silo";
        private const string FACTORY_ID = "factory";
        private const int VALID_AMOUNT = 10;

        private readonly TestObjectTracker _tracker = new TestObjectTracker();

        private ResourceDefinition _iron;
        private ResourceDefinition _steel;

        [SetUp]
        public void CreateResources()
        {
            _iron = CreateResource(IRON_ID);
            _steel = CreateResource(STEEL_ID);
        }

        [TearDown]
        public void DestroyCreatedObjects()
        {
            _tracker.DestroyAll();
        }

        [Test]
        public void Validate_WithValidData_ReturnsNoProblems()
        {
            BuildingDefinition factory = CreateBuilding(
                FACTORY_ID,
                3,
                2,
                new ResourceAmount(_iron, VALID_AMOUNT),
                new ResourceAmount(_steel, VALID_AMOUNT));
            GameDatabase database = CreateDatabase(
                new[] { _iron, _steel },
                new[] { CreateBuilding(SILO_ID, 1, 1), factory });

            Assert.That(database.Validate(), Is.Empty);
        }

        [Test]
        public void Validate_WithNoData_ReturnsNoProblems()
        {
            GameDatabase database = CreateDatabase(new ResourceDefinition[0], new BuildingDefinition[0]);

            Assert.That(database.Validate(), Is.Empty);
        }

        [Test]
        public void Validate_WithEmptyResourceSlot_ReportsTheSlot()
        {
            GameDatabase database = CreateDatabase(new[] { _iron, null }, new BuildingDefinition[0]);

            IReadOnlyList<string> problemList = database.Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("Resource list: entry 2"));
        }

        [Test]
        public void Validate_WithEmptyBuildingSlot_ReportsTheSlot()
        {
            GameDatabase database = CreateDatabase(
                new[] { _iron },
                new[] { null, CreateBuilding(SILO_ID, 1, 1) });

            IReadOnlyList<string> problemList = database.Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("Building list: entry 1"));
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase(null)]
        public void Validate_WithEmptyResourceId_ReportsIt(string id)
        {
            GameDatabase database = CreateDatabase(new[] { CreateResource(id) }, new BuildingDefinition[0]);

            IReadOnlyList<string> problemList = database.Validate();

            // The test resource uses its id as display name, so both are reported.
            Assert.That(problemList, Has.Count.EqualTo(2));
            Assert.That(problemList[0], Does.Contain("the id is empty"));
        }

        [Test]
        public void Validate_WithEmptyBuildingId_ReportsIt()
        {
            GameDatabase database = CreateDatabase(new ResourceDefinition[0], new[] { CreateBuilding(string.Empty, 1, 1) });

            IReadOnlyList<string> problemList = database.Validate();

            Assert.That(problemList, Has.Count.EqualTo(2));
            Assert.That(problemList[0], Does.Contain("the id is empty"));
        }

        [Test]
        public void Validate_WithDuplicateResourceId_ReportsTheSecondOne()
        {
            GameDatabase database = CreateDatabase(
                new[] { _iron, CreateResource(IRON_ID) },
                new BuildingDefinition[0]);

            IReadOnlyList<string> problemList = database.Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain($"'{IRON_ID}' is used more than once"));
        }

        [Test]
        public void Validate_WithDuplicateBuildingId_ReportsTheSecondOne()
        {
            GameDatabase database = CreateDatabase(
                new ResourceDefinition[0],
                new[] { CreateBuilding(SILO_ID, 1, 1), CreateBuilding(SILO_ID, 2, 2) });

            IReadOnlyList<string> problemList = database.Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain($"'{SILO_ID}' is used more than once"));
        }

        [Test]
        public void Validate_WithSameIdForResourceAndBuilding_ReturnsNoProblems()
        {
            GameDatabase database = CreateDatabase(
                new[] { CreateResource(SILO_ID) },
                new[] { CreateBuilding(SILO_ID, 1, 1) });

            Assert.That(database.Validate(), Is.Empty);
        }

        [TestCase(0, 1)]
        [TestCase(1, 0)]
        [TestCase(-1, 2)]
        public void Validate_WithFootprintSideBelowOne_ReportsIt(int columns, int rows)
        {
            GameDatabase database = CreateDatabase(
                new ResourceDefinition[0],
                new[] { CreateBuilding(SILO_ID, columns, rows) });

            IReadOnlyList<string> problemList = database.Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("the footprint"));
        }

        [Test]
        public void Validate_WithCostEntryWithoutResource_ReportsIt()
        {
            GameDatabase database = CreateDatabase(
                new[] { _iron },
                new[] { CreateBuilding(SILO_ID, 1, 1, new ResourceAmount(null, VALID_AMOUNT)) });

            IReadOnlyList<string> problemList = database.Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("build cost entry 1 has no resource"));
        }

        [TestCase(0)]
        [TestCase(-5)]
        public void Validate_WithCostAmountBelowOne_ReportsIt(int amount)
        {
            GameDatabase database = CreateDatabase(
                new[] { _iron },
                new[] { CreateBuilding(SILO_ID, 1, 1, new ResourceAmount(_iron, amount)) });

            IReadOnlyList<string> problemList = database.Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain($"has the amount {amount}"));
        }

        [Test]
        public void Validate_WithCostAmountOfOne_ReturnsNoProblems()
        {
            GameDatabase database = CreateDatabase(
                new[] { _iron },
                new[] { CreateBuilding(SILO_ID, 1, 1, new ResourceAmount(_iron, 1)) });

            Assert.That(database.Validate(), Is.Empty);
        }

        [Test]
        public void Validate_WithCostResourceMissingFromDatabase_ReportsIt()
        {
            GameDatabase database = CreateDatabase(
                new[] { _iron },
                new[] { CreateBuilding(SILO_ID, 1, 1, new ResourceAmount(_steel, VALID_AMOUNT)) });

            IReadOnlyList<string> problemList = database.Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain($"'{STEEL_ID}', which is not in the game database"));
        }

        [Test]
        public void Validate_WithSameResourceTwiceInOneCost_ReportsTheSecondEntry()
        {
            BuildingDefinition silo = CreateBuilding(
                SILO_ID,
                1,
                1,
                new ResourceAmount(_iron, VALID_AMOUNT),
                new ResourceAmount(_iron, VALID_AMOUNT));
            GameDatabase database = CreateDatabase(new[] { _iron }, new[] { silo });

            IReadOnlyList<string> problemList = database.Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain($"build cost entry 2 lists '{IRON_ID}' a second time"));
        }

        [Test]
        public void Validate_WithSameResourceInTwoBuildings_ReturnsNoProblems()
        {
            GameDatabase database = CreateDatabase(
                new[] { _iron },
                new[]
                {
                    CreateBuilding(SILO_ID, 1, 1, new ResourceAmount(_iron, VALID_AMOUNT)),
                    CreateBuilding(FACTORY_ID, 3, 2, new ResourceAmount(_iron, VALID_AMOUNT))
                });

            Assert.That(database.Validate(), Is.Empty);
        }

        [Test]
        public void Validate_WithSeveralProblems_ReportsEachOne()
        {
            GameDatabase database = CreateDatabase(
                new[] { _iron, CreateResource(IRON_ID) },
                new[] { CreateBuilding(SILO_ID, 0, 1, new ResourceAmount(_iron, 0)) });

            Assert.That(database.Validate(), Has.Count.EqualTo(3));
        }

        private ResourceDefinition CreateResource(string id)
        {
            ResourceDefinition resource = ResourceDefinition.CreateForTests(id, ResourceCategory.Item);
            _tracker.Track(resource);
            return resource;
        }

        private BuildingDefinition CreateBuilding(
            string id,
            int footprintColumns,
            int footprintRows,
            params ResourceAmount[] buildCostArray)
        {
            BuildingDefinition building = BuildingDefinition.CreateForTests(
                id, footprintColumns, footprintRows, buildCostArray);
            _tracker.Track(building);
            return building;
        }

        private GameDatabase CreateDatabase(
            ResourceDefinition[] resourceArray,
            BuildingDefinition[] buildingArray)
        {
            GameDatabase database = GameDatabase.CreateForTests(resourceArray, buildingArray);
            _tracker.Track(database);
            return database;
        }
    }
}
