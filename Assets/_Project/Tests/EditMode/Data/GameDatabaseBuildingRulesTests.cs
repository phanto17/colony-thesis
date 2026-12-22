using System;
using System.Collections.Generic;
using Colony.Data;
using NUnit.Framework;

namespace Colony.Tests.Data
{
    /// <summary>
    /// Covers the building checks for crew, energy, item capacity bonus, upgrade level,
    /// production slots and required deposit.
    /// Identity, footprint and build cost checks are in <see cref="GameDatabaseTests"/>.
    /// </summary>
    public sealed class GameDatabaseBuildingRulesTests
    {
        private const string IRON_ID = "iron";
        private const string IRON_DEPOSIT_ID = "iron-deposit";
        private const string FACTORY_ID = "factory";
        private const int VALID_AMOUNT = 10;

        private readonly DataTestObjects _testObjects = new DataTestObjects();

        private ResourceDefinition _iron;
        private DepositDefinition _ironDeposit;
        private BuildingDefinition _factory;

        [SetUp]
        public void CreateObjects()
        {
            _iron = _testObjects.CreateResource(IRON_ID);
            _ironDeposit = _testObjects.CreateDeposit(IRON_DEPOSIT_ID, _iron);
            _factory = _testObjects.CreateBuilding(FACTORY_ID);
        }

        [TearDown]
        public void DestroyCreatedObjects()
        {
            _testObjects.DestroyAll();
        }

        [Test]
        public void Validate_WithDefaultBuildingRules_ReturnsNoProblems()
        {
            Assert.That(CreateDatabase().Validate(), Is.Empty);
        }

        [Test]
        public void ItemCapacityBonus_ByDefault_IsZero()
        {
            Assert.That(_factory.ItemCapacityBonus, Is.EqualTo(BuildingDefinition.MIN_ITEM_CAPACITY_BONUS));
        }

        [Test]
        public void MaxLevel_ByDefault_IsTheLevelABuildingIsPlacedAt()
        {
            Assert.That(_factory.MaxLevel, Is.EqualTo(BuildingDefinition.MIN_LEVEL));
        }

        [Test]
        public void PlaceableOutsideDome_ByDefault_IsFalse()
        {
            Assert.That(_factory.PlaceableOutsideDome, Is.False);
        }

        [Test]
        public void Validate_WithAllRulesSetAndValid_ReturnsNoProblems()
        {
            _factory.SetCrewRequiredForTests(crewRequired: 2);
            _factory.SetEnergyForTests(energyUsePerSecond: 3, energyProductionPerSecond: 1);
            _factory.SetItemCapacityBonusForTests(VALID_AMOUNT);
            _factory.SetUpgradeForTests(BuildingDefinition.MAX_LEVEL, new[] { new ResourceAmount(_iron, VALID_AMOUNT) });
            _factory.SetRequiredDepositForTests(_ironDeposit);

            Assert.That(CreateDatabase().Validate(), Is.Empty);
        }

        [TestCase(-1, 0, 0, "the crew required is -1")]
        [TestCase(0, -1, 0, "the energy use per second is -1")]
        [TestCase(0, 0, -1, "the energy production per second is -1")]
        public void Validate_WithNegativeCrewOrEnergy_ReportsIt(
            int crewRequired,
            int energyUsePerSecond,
            int energyProductionPerSecond,
            string expectedText)
        {
            _factory.SetCrewRequiredForTests(crewRequired);
            _factory.SetEnergyForTests(energyUsePerSecond, energyProductionPerSecond);

            IReadOnlyList<string> problemList = CreateDatabase().Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain(expectedText));
        }

        [Test]
        public void EnergySource_ByDefault_IsSteady()
        {
            Assert.That(_factory.EnergySource, Is.EqualTo(EnergySource.Steady));
        }

        [TestCase(EnergySource.Solar)]
        [TestCase(EnergySource.Wind)]
        public void Validate_WithSolarOrWindSourceAndNoProduction_ReportsIt(EnergySource energySource)
        {
            _factory.SetEnergySourceForTests(energySource);

            IReadOnlyList<string> problemList = CreateDatabase().Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(
                problemList[0],
                Does.Contain($"the energy source is {energySource}, but the energy production per second is 0"));
        }

        [TestCase(EnergySource.Solar)]
        [TestCase(EnergySource.Wind)]
        public void Validate_WithSolarOrWindSourceAndProduction_ReturnsNoProblems(EnergySource energySource)
        {
            _factory.SetEnergyForTests(energyUsePerSecond: 0, energyProductionPerSecond: 3);
            _factory.SetEnergySourceForTests(energySource);

            Assert.That(CreateDatabase().Validate(), Is.Empty);
        }

        [Test]
        public void Validate_WithNegativeItemCapacityBonus_ReportsIt()
        {
            _factory.SetItemCapacityBonusForTests(-1);

            IReadOnlyList<string> problemList = CreateDatabase().Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("the item capacity bonus is -1; it must be at least 0"));
        }

        [TestCase(0)]
        [TestCase(3)]
        [TestCase(-1)]
        public void Validate_WithMaxLevelOutsideOneToTwo_ReportsIt(int maxLevel)
        {
            _factory.SetUpgradeForTests(maxLevel, null);

            IReadOnlyList<string> problemList = CreateDatabase().Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain($"the max level is {maxLevel}; it must be 1 or 2"));
        }

        [Test]
        public void Validate_WithMaxLevelTwoAndNoUpgradeCost_ReportsIt()
        {
            _factory.SetUpgradeForTests(BuildingDefinition.MAX_LEVEL, null);

            IReadOnlyList<string> problemList = CreateDatabase().Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("there is no upgrade cost"));
        }

        [Test]
        public void Validate_WithMaxLevelOneAndAnUpgradeCost_ReportsIt()
        {
            _factory.SetUpgradeForTests(BuildingDefinition.MIN_LEVEL, new[] { new ResourceAmount(_iron, VALID_AMOUNT) });

            IReadOnlyList<string> problemList = CreateDatabase().Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("it cannot be upgraded, but it has an upgrade cost"));
        }

        [Test]
        public void Validate_WithUpgradeCostAmountBelowOne_ReportsTheEntry()
        {
            _factory.SetUpgradeForTests(BuildingDefinition.MAX_LEVEL, new[] { new ResourceAmount(_iron, 0) });

            IReadOnlyList<string> problemList = CreateDatabase().Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("upgrade cost entry 1 has the amount 0"));
        }

        [Test]
        public void Validate_WithUpgradeCostResourceMissingFromDatabase_ReportsTheEntry()
        {
            ResourceDefinition copper = _testObjects.CreateResource("copper");
            _factory.SetUpgradeForTests(BuildingDefinition.MAX_LEVEL, new[] { new ResourceAmount(copper, 1) });

            IReadOnlyList<string> problemList = CreateDatabase().Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("upgrade cost entry 1 uses 'copper'"));
        }

        [Test]
        public void Validate_WithOneSlotAtLevelOneAndTwoAtLevelTwo_ReturnsNoProblems()
        {
            MakeUpgradeable();
            _factory.SetProductionSlotsForTests(slotsAtLevelOne: 1, slotsAtLevelTwo: 2);

            Assert.That(CreateDatabase().Validate(), Is.Empty);
        }

        [Test]
        public void Validate_WithOneSlotAtLevelOneOnlyAndMaxLevelOne_ReturnsNoProblems()
        {
            _factory.SetProductionSlotsForTests(slotsAtLevelOne: 1, slotsAtLevelTwo: 0);

            Assert.That(CreateDatabase().Validate(), Is.Empty);
        }

        [TestCase(-1, 0, "the production slot count at level 1 is -1; it must be at least 0")]
        [TestCase(0, -1, "the production slot count at level 2 is -1; it must be at least 0")]
        public void Validate_WithNegativeProductionSlots_ReportsIt(
            int slotsAtLevelOne,
            int slotsAtLevelTwo,
            string expectedProblem)
        {
            MakeUpgradeable();
            _factory.SetProductionSlotsForTests(slotsAtLevelOne, slotsAtLevelTwo);

            IReadOnlyList<string> problemList = CreateDatabase().Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain(expectedProblem));
        }

        [Test]
        public void Validate_WithLevelTwoSlotsAndMaxLevelOne_ReportsIt()
        {
            _factory.SetProductionSlotsForTests(slotsAtLevelOne: 1, slotsAtLevelTwo: 2);

            IReadOnlyList<string> problemList = CreateDatabase().Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("it cannot reach level 2, but it has 2 production slot(s)"));
        }

        [Test]
        public void Validate_WithFewerSlotsAtLevelTwo_ReportsIt()
        {
            MakeUpgradeable();
            _factory.SetProductionSlotsForTests(slotsAtLevelOne: 2, slotsAtLevelTwo: 1);

            IReadOnlyList<string> problemList = CreateDatabase().Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("fewer than the 2 at level 1"));
        }

        [Test]
        public void Validate_WithSlotsOnlyAtLevelTwo_ReportsIt()
        {
            MakeUpgradeable();
            _factory.SetProductionSlotsForTests(slotsAtLevelOne: 0, slotsAtLevelTwo: 1);

            IReadOnlyList<string> problemList = CreateDatabase().Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("production slots at level 2 but none at level 1"));
        }

        [TestCase(BuildingDefinition.MIN_LEVEL, 1)]
        [TestCase(BuildingDefinition.MAX_LEVEL, 2)]
        public void GetProductionSlots_AtEachLevel_ReturnsThatLevelsCount(int level, int expectedSlots)
        {
            _factory.SetProductionSlotsForTests(slotsAtLevelOne: 1, slotsAtLevelTwo: 2);

            Assert.That(_factory.GetProductionSlots(level), Is.EqualTo(expectedSlots));
        }

        [TestCase(0)]
        [TestCase(3)]
        public void GetProductionSlots_AtALevelOutsideOneToTwo_Throws(int level)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _factory.GetProductionSlots(level));
        }

        [TestCase(0, false)]
        [TestCase(1, true)]
        public void HasProductionQueue_WithOrWithoutLevelOneSlots_IsTrueOnlyWithSlots(int slotsAtLevelOne, bool expectedHasQueue)
        {
            _factory.SetProductionSlotsForTests(slotsAtLevelOne, slotsAtLevelTwo: 0);

            Assert.That(_factory.HasProductionQueue, Is.EqualTo(expectedHasQueue));
        }

        [Test]
        public void Validate_WithRequiredDepositMissingFromDatabase_ReportsIt()
        {
            DepositDefinition iceDeposit = _testObjects.CreateDeposit("ice-deposit", _iron);
            _factory.SetRequiredDepositForTests(iceDeposit);

            IReadOnlyList<string> problemList = CreateDatabase().Validate();

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("it needs the deposit 'ice-deposit'"));
        }

        private void MakeUpgradeable()
        {
            _factory.SetUpgradeForTests(BuildingDefinition.MAX_LEVEL, new[] { new ResourceAmount(_iron, VALID_AMOUNT) });
        }

        private GameDatabase CreateDatabase()
        {
            return _testObjects.CreateDatabase(
                new[] { _iron },
                new[] { _factory },
                depositArray: new[] { _ironDeposit });
        }
    }
}
