using System;
using System.Collections.Generic;
using Colony.Data;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace Colony.Tests.Data
{
    public sealed class StorageSettingsTests
    {
        private const int ITEM_CAPACITY = 500;
        private const int FOOD_CAPACITY = 200;
        private const int WATER_CAPACITY = 150;
        private const int ENERGY_CAPACITY = 1000;
        private const int VALID_AMOUNT = 10;

        private readonly List<Object> _createdObjectList = new List<Object>();

        private ResourceDefinition _iron;
        private ResourceDefinition _steel;
        private ResourceDefinition _water;
        private ResourceDefinition[] _knownResourceArray;

        [SetUp]
        public void CreateResources()
        {
            _iron = CreateResource("iron", ResourceCategory.Item);
            _steel = CreateResource("steel", ResourceCategory.Item);
            _water = CreateResource("water", ResourceCategory.Water);
            _knownResourceArray = new[] { _iron, _steel, _water };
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

        [TestCase(ResourceCategory.Item, ITEM_CAPACITY)]
        [TestCase(ResourceCategory.Food, FOOD_CAPACITY)]
        [TestCase(ResourceCategory.Water, WATER_CAPACITY)]
        [TestCase(ResourceCategory.Energy, ENERGY_CAPACITY)]
        public void GetCapacity_EachCategory_ReturnsItsOwnValue(ResourceCategory category, int expectedCapacity)
        {
            StorageSettings settings = CreateSettings();

            Assert.That(settings.GetCapacity(category), Is.EqualTo(expectedCapacity));
        }

        [Test]
        public void GetCapacity_UnknownCategory_Throws()
        {
            StorageSettings settings = CreateSettings();

            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetCapacity((ResourceCategory)99));
        }

        [Test]
        public void Validate_WithValidData_ReturnsNoProblems()
        {
            StorageSettings settings = CreateSettings(
                new ResourceAmount(_iron, VALID_AMOUNT),
                new ResourceAmount(_steel, VALID_AMOUNT),
                new ResourceAmount(_water, VALID_AMOUNT));

            Assert.That(settings.Validate(_knownResourceArray), Is.Empty);
        }

        [Test]
        public void Validate_NullResourceList_Throws()
        {
            StorageSettings settings = CreateSettings();

            Assert.Throws<ArgumentNullException>(() => settings.Validate(null));
        }

        [Test]
        public void Validate_NegativeCapacity_ReportsTheCategory()
        {
            StorageSettings settings = StorageSettings.CreateForTests(ITEM_CAPACITY, -1, WATER_CAPACITY, ENERGY_CAPACITY);
            _createdObjectList.Add(settings);

            IReadOnlyList<string> problemList = settings.Validate(_knownResourceArray);

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("Food capacity is -1"));
        }

        [Test]
        public void Validate_StartingStockEntryWithoutResource_ReportsTheEntry()
        {
            StorageSettings settings = CreateSettings(new ResourceAmount(null, VALID_AMOUNT));

            IReadOnlyList<string> problemList = settings.Validate(_knownResourceArray);

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("starting stock entry 1 has no resource"));
        }

        [Test]
        public void Validate_StartingStockResourceNotInDatabase_ReportsTheResource()
        {
            ResourceDefinition copper = CreateResource("copper", ResourceCategory.Item);
            StorageSettings settings = CreateSettings(new ResourceAmount(copper, VALID_AMOUNT));

            IReadOnlyList<string> problemList = settings.Validate(_knownResourceArray);

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("uses 'copper', which is not in the game database"));
        }

        [Test]
        public void Validate_StartingStockResourceTwice_ReportsTheSecondEntry()
        {
            StorageSettings settings = CreateSettings(
                new ResourceAmount(_iron, VALID_AMOUNT),
                new ResourceAmount(_iron, VALID_AMOUNT));

            IReadOnlyList<string> problemList = settings.Validate(_knownResourceArray);

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("starting stock entry 2 lists 'iron' a second time"));
        }

        [Test]
        public void Validate_StartingStockAmountZero_ReportsTheAmount()
        {
            StorageSettings settings = CreateSettings(new ResourceAmount(_iron, 0));

            IReadOnlyList<string> problemList = settings.Validate(_knownResourceArray);

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("has the amount 0"));
        }

        [Test]
        public void Validate_StartingStockExactlyAtCapacity_ReturnsNoProblems()
        {
            StorageSettings settings = CreateSettings(new ResourceAmount(_water, WATER_CAPACITY));

            Assert.That(settings.Validate(_knownResourceArray), Is.Empty);
        }

        [Test]
        public void Validate_StartingStockOfCategoryOverCapacity_ReportsTheCategory()
        {
            StorageSettings settings = CreateSettings(
                new ResourceAmount(_iron, ITEM_CAPACITY),
                new ResourceAmount(_steel, 1));

            IReadOnlyList<string> problemList = settings.Validate(_knownResourceArray);

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain($"holds {ITEM_CAPACITY + 1} Item units"));
        }

        private ResourceDefinition CreateResource(string id, ResourceCategory category)
        {
            ResourceDefinition resource = ResourceDefinition.CreateForTests(id, category);
            _createdObjectList.Add(resource);
            return resource;
        }

        private StorageSettings CreateSettings(params ResourceAmount[] startingStockArray)
        {
            StorageSettings settings = StorageSettings.CreateForTests(
                ITEM_CAPACITY, FOOD_CAPACITY, WATER_CAPACITY, ENERGY_CAPACITY, startingStockArray);
            _createdObjectList.Add(settings);
            return settings;
        }
    }
}
