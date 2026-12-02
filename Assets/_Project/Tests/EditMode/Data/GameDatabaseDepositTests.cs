using System.Collections.Generic;
using Colony.Data;
using NUnit.Framework;

namespace Colony.Tests.Data
{
    public sealed class GameDatabaseDepositTests
    {
        private const string IRON_ID = "iron";
        private const string IRON_DEPOSIT_ID = "iron-deposit";

        private readonly DataTestObjects _objects = new DataTestObjects();

        private ResourceDefinition _iron;

        [SetUp]
        public void CreateResources()
        {
            _iron = _objects.CreateResource(IRON_ID);
        }

        [TearDown]
        public void DestroyCreatedObjects()
        {
            _objects.DestroyAll();
        }

        [Test]
        public void Validate_WithValidDeposit_ReturnsNoProblems()
        {
            GameDatabase database = CreateDatabaseWith(_objects.CreateDeposit(IRON_DEPOSIT_ID, _iron));

            Assert.That(database.Validate(), Is.Empty);
        }

        [Test]
        public void Validate_WithEmptyDepositSlot_ReportsTheSlot()
        {
            GameDatabase database = CreateDatabaseWith(_objects.CreateDeposit(IRON_DEPOSIT_ID, _iron), null);

            IReadOnlyList<string> problemList = database.Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("Deposit list: entry 2 is empty"));
        }

        [Test]
        public void Validate_WithEmptyDepositId_ReportsIt()
        {
            GameDatabase database = CreateDatabaseWith(_objects.CreateDeposit(" ", _iron));

            IReadOnlyList<string> problemList = database.Validate();

            // The test deposit uses its id as its display name, so both are reported.
            Assert.That(problemList, Has.Count.EqualTo(2));
            Assert.That(problemList[0], Does.Contain("the id is empty"));
        }

        [Test]
        public void Validate_WithDuplicateDepositId_ReportsTheSecondOne()
        {
            GameDatabase database = CreateDatabaseWith(
                _objects.CreateDeposit(IRON_DEPOSIT_ID, _iron),
                _objects.CreateDeposit(IRON_DEPOSIT_ID, _iron));

            IReadOnlyList<string> problemList = database.Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain($"the id '{IRON_DEPOSIT_ID}' is used more than once"));
        }

        [Test]
        public void Validate_WithDepositWithoutResource_ReportsIt()
        {
            GameDatabase database = CreateDatabaseWith(_objects.CreateDeposit(IRON_DEPOSIT_ID, null));

            IReadOnlyList<string> problemList = database.Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("it has no resource"));
        }

        [Test]
        public void Validate_WithDepositResourceMissingFromDatabase_ReportsIt()
        {
            ResourceDefinition copper = _objects.CreateResource("copper");
            GameDatabase database = CreateDatabaseWith(_objects.CreateDeposit("copper-deposit", copper));

            IReadOnlyList<string> problemList = database.Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("it gives 'copper', which is not in the game database"));
        }

        [Test]
        public void Validate_WithTwoDepositsOfTheSameResource_ReturnsNoProblems()
        {
            GameDatabase database = CreateDatabaseWith(
                _objects.CreateDeposit(IRON_DEPOSIT_ID, _iron),
                _objects.CreateDeposit("rich-iron-deposit", _iron));

            Assert.That(database.Validate(), Is.Empty);
        }

        private GameDatabase CreateDatabaseWith(params DepositDefinition[] depositArray)
        {
            return _objects.CreateDatabase(
                new[] { _iron },
                new BuildingDefinition[0],
                depositArray: depositArray);
        }
    }
}
