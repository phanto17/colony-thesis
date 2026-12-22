using System.Collections.Generic;
using Colony.Data;
using NUnit.Framework;

namespace Colony.Tests.Data
{
    /// <summary>
    /// Checks the deposit checks of the game database: identity, the resource a deposit gives
    /// and the numbers of its extraction cycle.
    /// </summary>
    public sealed class GameDatabaseDepositTests
    {
        private const string IRON_ID = "iron";
        private const string IRON_DEPOSIT_ID = "iron-deposit";
        private const float VALID_CYCLE_SECONDS = 5f;

        private readonly DataTestObjects _testObjects = new DataTestObjects();

        private ResourceDefinition _iron;

        [SetUp]
        public void CreateResources()
        {
            _iron = _testObjects.CreateResource(IRON_ID);
        }

        [TearDown]
        public void DestroyCreatedObjects()
        {
            _testObjects.DestroyAll();
        }

        [Test]
        public void Validate_WithValidDeposit_ReturnsNoProblems()
        {
            GameDatabase database = CreateDatabaseWith(_testObjects.CreateDeposit(IRON_DEPOSIT_ID, _iron));

            Assert.That(database.Validate(), Is.Empty);
        }

        [Test]
        public void Validate_WithEmptyDepositSlot_ReportsTheSlot()
        {
            GameDatabase database = CreateDatabaseWith(_testObjects.CreateDeposit(IRON_DEPOSIT_ID, _iron), null);

            IReadOnlyList<string> problemList = database.Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("Deposit list: entry 2 is empty"));
        }

        [Test]
        public void Validate_WithEmptyDepositId_ReportsIt()
        {
            GameDatabase database = CreateDatabaseWith(_testObjects.CreateDeposit(" ", _iron));

            IReadOnlyList<string> problemList = database.Validate();

            // The test deposit uses its id as its display name, so both are reported.
            Assert.That(problemList, Has.Count.EqualTo(2));
            Assert.That(problemList[0], Does.Contain("the id is empty"));
        }

        [Test]
        public void Validate_WithDuplicateDepositId_ReportsTheSecondOne()
        {
            GameDatabase database = CreateDatabaseWith(
                _testObjects.CreateDeposit(IRON_DEPOSIT_ID, _iron),
                _testObjects.CreateDeposit(IRON_DEPOSIT_ID, _iron));

            IReadOnlyList<string> problemList = database.Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain($"the id '{IRON_DEPOSIT_ID}' is used more than once"));
        }

        [Test]
        public void Validate_WithDepositWithoutResource_ReportsIt()
        {
            GameDatabase database = CreateDatabaseWith(_testObjects.CreateDeposit(IRON_DEPOSIT_ID, null));

            IReadOnlyList<string> problemList = database.Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("it has no resource"));
        }

        [Test]
        public void Validate_WithDepositResourceMissingFromDatabase_ReportsIt()
        {
            ResourceDefinition copper = _testObjects.CreateResource("copper");
            GameDatabase database = CreateDatabaseWith(_testObjects.CreateDeposit("copper-deposit", copper));

            IReadOnlyList<string> problemList = database.Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("it gives 'copper', which is not in the game database"));
        }

        [Test]
        public void Validate_WithTwoDepositsOfTheSameResource_ReturnsNoProblems()
        {
            GameDatabase database = CreateDatabaseWith(
                _testObjects.CreateDeposit(IRON_DEPOSIT_ID, _iron),
                _testObjects.CreateDeposit("rich-iron-deposit", _iron));

            Assert.That(database.Validate(), Is.Empty);
        }

        [Test]
        public void Validate_WithSmallestAmountAndShortCycle_ReturnsNoProblems()
        {
            GameDatabase database = CreateDatabaseWith(_testObjects.CreateDeposit(
                IRON_DEPOSIT_ID, _iron, DepositDefinition.MIN_AMOUNT_PER_CYCLE, cycleSeconds: 0.1f));

            Assert.That(database.Validate(), Is.Empty);
        }

        [TestCase(0)]
        [TestCase(-3)]
        public void Validate_WithAmountPerCycleBelowOne_ReportsIt(int amountPerCycle)
        {
            GameDatabase database = CreateDatabaseWith(_testObjects.CreateDeposit(
                IRON_DEPOSIT_ID, _iron, amountPerCycle, VALID_CYCLE_SECONDS));

            IReadOnlyList<string> problemList = database.Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain($"the amount per cycle is {amountPerCycle}"));
        }

        [TestCase(0f)]
        [TestCase(-5f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void Validate_WithCycleThatIsNotAboveZero_ReportsIt(float cycleSeconds)
        {
            GameDatabase database = CreateDatabaseWith(_testObjects.CreateDeposit(
                IRON_DEPOSIT_ID, _iron, DepositDefinition.MIN_AMOUNT_PER_CYCLE, cycleSeconds));

            IReadOnlyList<string> problemList = database.Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("it must be a number above 0"));
        }

        private GameDatabase CreateDatabaseWith(params DepositDefinition[] depositArray)
        {
            return _testObjects.CreateDatabase(
                new[] { _iron },
                new BuildingDefinition[0],
                depositArray: depositArray);
        }
    }
}
