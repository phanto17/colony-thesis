using System;
using System.Collections.Generic;
using Colony.Data;
using NUnit.Framework;

namespace Colony.Tests.Data
{
    /// <summary>
    /// Checks every problem the validation of the energy settings reports: the energy resource,
    /// the daylight hours, the wind strength and the restart amount.
    /// </summary>
    public sealed class EnergySettingsTests
    {
        private const float SUNRISE_HOUR = 6f;
        private const float SUNSET_HOUR = 18f;
        private const int WIND_STRENGTH_PERCENT = 50;
        private const int ENERGY_CAPACITY = 1000;
        private const int RESTART_ENERGY_AMOUNT = 50;

        private readonly TestObjectTracker _tracker = new TestObjectTracker();

        private ResourceDefinition _energy;
        private ResourceDefinition[] _knownResourceArray;
        private StorageSettings _storageSettings;

        [SetUp]
        public void CreateObjects()
        {
            _energy = _tracker.Track(ResourceDefinition.CreateForTests("energy", ResourceCategory.Energy));
            _knownResourceArray = new[] { _energy };
            _storageSettings = _tracker.Track(StorageSettings.CreateForTests(
                new[] { new ResourceAmount(_energy, ENERGY_CAPACITY) }));
        }

        [TearDown]
        public void DestroyCreatedObjects()
        {
            _tracker.DestroyAll();
        }

        [Test]
        public void Validate_WithValidSettings_ReturnsNoProblems()
        {
            Assert.That(Validate(CreateSettings()), Is.Empty);
        }

        [Test]
        public void Validate_WithNoEnergyResource_ReportsIt()
        {
            IReadOnlyList<string> problemList = Validate(CreateSettingsWithEnergyResource(null));

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("no energy resource is set"));
        }

        [Test]
        public void Validate_WithEnergyResourceMissingFromDatabase_ReportsIt()
        {
            ResourceDefinition otherEnergy = _tracker.Track(ResourceDefinition.CreateForTests("other-energy", ResourceCategory.Energy));

            IReadOnlyList<string> problemList = Validate(CreateSettingsWithEnergyResource(otherEnergy));

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("'other-energy' is not in the game database"));
        }

        [Test]
        public void Validate_WithEnergyResourceOfAnotherCategory_ReportsIt()
        {
            ResourceDefinition iron = _tracker.Track(ResourceDefinition.CreateForTests("iron", ResourceCategory.Item));
            _knownResourceArray = new[] { _energy, iron };

            IReadOnlyList<string> problemList = Validate(CreateSettingsWithEnergyResource(iron));

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("has the category Item; it must be Energy"));
        }

        [TestCase(0f, 24f)]
        [TestCase(5.5f, 5.75f)]
        public void Validate_WithSunriseBeforeSunsetInsideTheDay_ReturnsNoProblems(float sunriseHour, float sunsetHour)
        {
            IReadOnlyList<string> problemList = Validate(CreateSettings(sunriseHour: sunriseHour, sunsetHour: sunsetHour));

            Assert.That(problemList, Is.Empty);
        }

        [TestCase(18f, 6f)]
        [TestCase(12f, 12f)]
        [TestCase(-1f, 18f)]
        [TestCase(6f, 25f)]
        [TestCase(float.NaN, 18f)]
        public void Validate_WithDaylightOutOfOrderOrOutsideTheDay_ReportsIt(float sunriseHour, float sunsetHour)
        {
            IReadOnlyList<string> problemList = Validate(CreateSettings(sunriseHour: sunriseHour, sunsetHour: sunsetHour));

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("sunrise must come before sunset"));
        }

        [TestCase(EnergySettings.MIN_WIND_STRENGTH_PERCENT)]
        [TestCase(EnergySettings.MAX_WIND_STRENGTH_PERCENT)]
        public void Validate_WithWindStrengthAtALimit_ReturnsNoProblems(int windStrengthPercent)
        {
            Assert.That(Validate(CreateSettings(windStrengthPercent: windStrengthPercent)), Is.Empty);
        }

        [TestCase(-1)]
        [TestCase(101)]
        public void Validate_WithWindStrengthOutsideZeroToHundred_ReportsIt(int windStrengthPercent)
        {
            IReadOnlyList<string> problemList = Validate(CreateSettings(windStrengthPercent: windStrengthPercent));

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain($"the wind strength is {windStrengthPercent}%"));
        }

        [TestCase(EnergySettings.MIN_RESTART_ENERGY_AMOUNT)]
        [TestCase(ENERGY_CAPACITY)]
        public void Validate_WithRestartAmountFromOneToCapacity_ReturnsNoProblems(int restartEnergyAmount)
        {
            Assert.That(Validate(CreateSettings(restartEnergyAmount: restartEnergyAmount)), Is.Empty);
        }

        [TestCase(0)]
        [TestCase(-5)]
        public void Validate_WithRestartAmountBelowOne_ReportsIt(int restartEnergyAmount)
        {
            IReadOnlyList<string> problemList = Validate(CreateSettings(restartEnergyAmount: restartEnergyAmount));

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain($"the restart energy amount is {restartEnergyAmount}; it must be at least 1"));
        }

        [Test]
        public void Validate_WithRestartAmountAboveCapacity_ReportsIt()
        {
            IReadOnlyList<string> problemList = Validate(CreateSettings(restartEnergyAmount: ENERGY_CAPACITY + 1));

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain($"more than the energy capacity of {ENERGY_CAPACITY}"));
        }

        [Test]
        public void Validate_WithEveryNumberWrong_ReportsEachProblem()
        {
            EnergySettings settings = CreateSettings(
                sunriseHour: SUNSET_HOUR,
                sunsetHour: SUNRISE_HOUR,
                windStrengthPercent: -1,
                restartEnergyAmount: 0);

            Assert.That(Validate(settings), Has.Count.EqualTo(3));
        }

        [Test]
        public void Validate_WithoutKnownResources_Throws()
        {
            EnergySettings settings = CreateSettings();

            Assert.Throws<ArgumentNullException>(() => settings.Validate(null, _storageSettings));
        }

        [Test]
        public void Validate_WithoutStorageSettings_Throws()
        {
            EnergySettings settings = CreateSettings();

            Assert.Throws<ArgumentNullException>(() => settings.Validate(_knownResourceArray, null));
        }

        private IReadOnlyList<string> Validate(EnergySettings settings)
        {
            return settings.Validate(_knownResourceArray, _storageSettings);
        }

        private EnergySettings CreateSettings(
            float sunriseHour = SUNRISE_HOUR,
            float sunsetHour = SUNSET_HOUR,
            int windStrengthPercent = WIND_STRENGTH_PERCENT,
            int restartEnergyAmount = RESTART_ENERGY_AMOUNT)
        {
            return _tracker.Track(EnergySettings.CreateForTests(
                _energy,
                sunriseHour,
                sunsetHour,
                windStrengthPercent,
                restartEnergyAmount));
        }

        private EnergySettings CreateSettingsWithEnergyResource(ResourceDefinition energyResource)
        {
            return _tracker.Track(EnergySettings.CreateForTests(
                energyResource,
                SUNRISE_HOUR,
                SUNSET_HOUR,
                WIND_STRENGTH_PERCENT,
                RESTART_ENERGY_AMOUNT));
        }
    }
}
