using System;
using System.Collections.Generic;
using Colony.Data;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace Colony.Tests.Data
{
    public sealed class EnergySettingsTests
    {
        private const float SUNRISE_HOUR = 6f;
        private const float SUNSET_HOUR = 18f;
        private const int WIND_STRENGTH_PERCENT = 50;
        private const int ENERGY_CAPACITY = 1000;
        private const int RESTART_ENERGY_AMOUNT = 50;

        private readonly List<Object> _createdObjectList = new List<Object>();

        private ResourceDefinition _energy;
        private ResourceDefinition[] _knownResourceArray;
        private StorageSettings _storageSettings;

        [SetUp]
        public void CreateObjects()
        {
            _energy = Track(ResourceDefinition.CreateForTests("energy", ResourceCategory.Energy));
            _knownResourceArray = new[] { _energy };
            _storageSettings = Track(StorageSettings.CreateForTests(
                new[] { new ResourceAmount(_energy, ENERGY_CAPACITY) }));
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
        public void Validate_WithNoEnergyResource_ReportsIt()
        {
            IReadOnlyList<string> problemList = Validate(CreateSettings(energyResource: null));

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("no energy resource is set"));
        }

        [Test]
        public void Validate_WithEnergyResourceMissingFromDatabase_ReportsIt()
        {
            ResourceDefinition otherEnergy = Track(ResourceDefinition.CreateForTests("other-energy", ResourceCategory.Energy));

            IReadOnlyList<string> problemList = Validate(CreateSettings(energyResource: otherEnergy));

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("'other-energy' is not in the game database"));
        }

        [Test]
        public void Validate_WithEnergyResourceOfAnotherCategory_ReportsIt()
        {
            ResourceDefinition iron = Track(ResourceDefinition.CreateForTests("iron", ResourceCategory.Item));
            _knownResourceArray = new[] { _energy, iron };

            IReadOnlyList<string> problemList = Validate(CreateSettings(energyResource: iron));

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
            Assert.That(problemList[0], Does.Contain("more than the energy capacity of 1000"));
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
        public void Validate_WithNullArguments_Throws()
        {
            EnergySettings settings = CreateSettings();

            Assert.Throws<ArgumentNullException>(() => settings.Validate(null, _storageSettings));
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
            return Track(EnergySettings.CreateForTests(
                _energy,
                sunriseHour,
                sunsetHour,
                windStrengthPercent,
                restartEnergyAmount));
        }

        private EnergySettings CreateSettings(ResourceDefinition energyResource)
        {
            return Track(EnergySettings.CreateForTests(
                energyResource,
                SUNRISE_HOUR,
                SUNSET_HOUR,
                WIND_STRENGTH_PERCENT,
                RESTART_ENERGY_AMOUNT));
        }

        private T Track<T>(T createdObject) where T : Object
        {
            _createdObjectList.Add(createdObject);
            return createdObject;
        }
    }
}
