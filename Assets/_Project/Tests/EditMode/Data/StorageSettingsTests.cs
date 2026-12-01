using System;
using System.Collections.Generic;
using Colony.Data;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace Colony.Tests.Data
{
    public sealed class StorageSettingsTests
    {
        private const int IRON_CAPACITY = 500;
        private const int STEEL_CAPACITY = 400;
        private const int WATER_CAPACITY = 150;
        private const int VALID_AMOUNT = 10;

        private readonly List<Object> _createdObjectList = new List<Object>();

        private ResourceDefinition _iron;
        private ResourceDefinition _steel;
        private ResourceDefinition _water;
        private ResourceDefinition[] _knownResourceArray;
        private ResourceAmount[] _validCapacityArray;

        [SetUp]
        public void CreateResources()
        {
            _iron = CreateResource("iron", ResourceCategory.Item);
            _steel = CreateResource("steel", ResourceCategory.Item);
            _water = CreateResource("water", ResourceCategory.Water);
            _knownResourceArray = new[] { _iron, _steel, _water };
            _validCapacityArray = new[]
            {
                new ResourceAmount(_iron, IRON_CAPACITY),
                new ResourceAmount(_steel, STEEL_CAPACITY),
                new ResourceAmount(_water, WATER_CAPACITY)
            };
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
        public void GetCapacity_TwoItems_EachReturnsItsOwnValue()
        {
            StorageSettings settings = CreateSettings(_validCapacityArray);

            Assert.That(settings.GetCapacity(_iron), Is.EqualTo(IRON_CAPACITY));
            Assert.That(settings.GetCapacity(_steel), Is.EqualTo(STEEL_CAPACITY));
        }

        [Test]
        public void GetCapacity_ResourceWithoutCapacity_Throws()
        {
            StorageSettings settings = CreateSettings(new[] { new ResourceAmount(_iron, IRON_CAPACITY) });

            Assert.Throws<ArgumentException>(() => settings.GetCapacity(_steel));
        }

        [Test]
        public void GetCapacity_NullResource_Throws()
        {
            StorageSettings settings = CreateSettings(_validCapacityArray);

            Assert.Throws<ArgumentNullException>(() => settings.GetCapacity(null));
        }

        [Test]
        public void HasCapacity_ListedAndMissingResource_AnswersEach()
        {
            StorageSettings settings = CreateSettings(new[] { new ResourceAmount(_iron, IRON_CAPACITY) });

            Assert.That(settings.HasCapacity(_iron), Is.True);
            Assert.That(settings.HasCapacity(_steel), Is.False);
        }

        [Test]
        public void Validate_WithValidData_ReturnsNoProblems()
        {
            StorageSettings settings = CreateSettings(
                _validCapacityArray,
                new ResourceAmount(_iron, VALID_AMOUNT),
                new ResourceAmount(_water, VALID_AMOUNT));

            Assert.That(settings.Validate(_knownResourceArray), Is.Empty);
        }

        [Test]
        public void Validate_NullResourceList_Throws()
        {
            StorageSettings settings = CreateSettings(_validCapacityArray);

            Assert.Throws<ArgumentNullException>(() => settings.Validate(null));
        }

        [Test]
        public void Validate_ResourceWithoutCapacity_ReportsTheResource()
        {
            StorageSettings settings = CreateSettings(new[]
            {
                new ResourceAmount(_iron, IRON_CAPACITY),
                new ResourceAmount(_water, WATER_CAPACITY)
            });

            IReadOnlyList<string> problemList = settings.Validate(_knownResourceArray);

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("'steel' has no capacity"));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Validate_CapacityBelowOne_ReportsTheEntry(int capacity)
        {
            StorageSettings settings = CreateSettings(new[]
            {
                new ResourceAmount(_iron, IRON_CAPACITY),
                new ResourceAmount(_steel, capacity),
                new ResourceAmount(_water, WATER_CAPACITY)
            });

            IReadOnlyList<string> problemList = settings.Validate(_knownResourceArray);

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain($"capacity entry 2 has the amount {capacity}"));
        }

        [Test]
        public void Validate_CapacityListedTwice_ReportsTheSecondEntry()
        {
            StorageSettings settings = CreateSettings(new[]
            {
                new ResourceAmount(_iron, IRON_CAPACITY),
                new ResourceAmount(_steel, STEEL_CAPACITY),
                new ResourceAmount(_water, WATER_CAPACITY),
                new ResourceAmount(_iron, IRON_CAPACITY)
            });

            IReadOnlyList<string> problemList = settings.Validate(_knownResourceArray);

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("capacity entry 4 lists 'iron' a second time"));
        }

        [Test]
        public void Validate_StartingStockEntryWithoutResource_ReportsTheEntry()
        {
            StorageSettings settings = CreateSettings(_validCapacityArray, new ResourceAmount(null, VALID_AMOUNT));

            IReadOnlyList<string> problemList = settings.Validate(_knownResourceArray);

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("starting stock entry 1 has no resource"));
        }

        [Test]
        public void Validate_StartingStockResourceNotInDatabase_ReportsTheResource()
        {
            ResourceDefinition copper = CreateResource("copper", ResourceCategory.Item);
            StorageSettings settings = CreateSettings(_validCapacityArray, new ResourceAmount(copper, VALID_AMOUNT));

            IReadOnlyList<string> problemList = settings.Validate(_knownResourceArray);

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("uses 'copper', which is not in the game database"));
        }

        [Test]
        public void Validate_StartingStockResourceTwice_ReportsTheSecondEntry()
        {
            StorageSettings settings = CreateSettings(
                _validCapacityArray,
                new ResourceAmount(_iron, VALID_AMOUNT),
                new ResourceAmount(_iron, VALID_AMOUNT));

            IReadOnlyList<string> problemList = settings.Validate(_knownResourceArray);

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("starting stock entry 2 lists 'iron' a second time"));
        }

        [Test]
        public void Validate_StartingStockAmountZero_ReportsTheAmount()
        {
            StorageSettings settings = CreateSettings(_validCapacityArray, new ResourceAmount(_iron, 0));

            IReadOnlyList<string> problemList = settings.Validate(_knownResourceArray);

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("starting stock entry 1 has the amount 0"));
        }

        [Test]
        public void Validate_StartingStockExactlyAtCapacity_ReturnsNoProblems()
        {
            StorageSettings settings = CreateSettings(_validCapacityArray, new ResourceAmount(_water, WATER_CAPACITY));

            Assert.That(settings.Validate(_knownResourceArray), Is.Empty);
        }

        [Test]
        public void Validate_StartingStockOverItsCapacity_ReportsTheResource()
        {
            StorageSettings settings = CreateSettings(
                _validCapacityArray,
                new ResourceAmount(_steel, STEEL_CAPACITY + 1));

            IReadOnlyList<string> problemList = settings.Validate(_knownResourceArray);

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain($"holds {STEEL_CAPACITY + 1} 'steel'"));
        }

        [Test]
        public void Validate_StartingStockOfResourceWithoutCapacity_ReportsOnlyTheMissingCapacity()
        {
            StorageSettings settings = CreateSettings(
                new[] { new ResourceAmount(_iron, IRON_CAPACITY), new ResourceAmount(_water, WATER_CAPACITY) },
                new ResourceAmount(_steel, VALID_AMOUNT));

            IReadOnlyList<string> problemList = settings.Validate(_knownResourceArray);

            Assert.That(problemList, Has.Count.EqualTo(1));
            Assert.That(problemList[0], Does.Contain("'steel' has no capacity"));
        }

        private ResourceDefinition CreateResource(string id, ResourceCategory category)
        {
            ResourceDefinition resource = ResourceDefinition.CreateForTests(id, category);
            _createdObjectList.Add(resource);
            return resource;
        }

        private StorageSettings CreateSettings(
            ResourceAmount[] capacityArray,
            params ResourceAmount[] startingStockArray)
        {
            StorageSettings settings = StorageSettings.CreateForTests(capacityArray, startingStockArray);
            _createdObjectList.Add(settings);
            return settings;
        }
    }
}
