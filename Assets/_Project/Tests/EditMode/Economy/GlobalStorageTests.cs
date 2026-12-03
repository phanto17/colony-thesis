using System;
using System.Collections.Generic;
using Colony.Core;
using Colony.Data;
using Colony.Economy;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace Colony.Tests.Economy
{
    public sealed class GlobalStorageTests
    {
        private const int IRON_CAPACITY = 100;
        private const int STEEL_CAPACITY = 60;
        private const int WATER_CAPACITY = 40;
        private const int SILO_BONUS = 200;

        private readonly List<Object> _createdObjectList = new List<Object>();
        private readonly List<StoredAmountChanged> _messageList = new List<StoredAmountChanged>();
        private readonly List<StorageCapacityChanged> _capacityMessageList = new List<StorageCapacityChanged>();

        private ResourceDefinition _iron;
        private ResourceDefinition _steel;
        private ResourceDefinition _water;
        private ResourceDefinition[] _resourceArray;
        private EventBus _eventBus;

        [SetUp]
        public void CreateResources()
        {
            _iron = CreateResource("iron", ResourceCategory.Item);
            _steel = CreateResource("steel", ResourceCategory.Item);
            _water = CreateResource("water", ResourceCategory.Water);
            _resourceArray = new[] { _iron, _steel, _water };
            _eventBus = new EventBus();
            _eventBus.Subscribe<StoredAmountChanged>(_messageList.Add);
            _eventBus.Subscribe<StorageCapacityChanged>(_capacityMessageList.Add);
        }

        [TearDown]
        public void DestroyCreatedObjects()
        {
            for (int i = 0; i < _createdObjectList.Count; i++)
            {
                Object.DestroyImmediate(_createdObjectList[i]);
            }

            _createdObjectList.Clear();
            _messageList.Clear();
            _capacityMessageList.Clear();
        }

        // Constructor

        [Test]
        public void Constructor_NewStorage_HoldsNothing()
        {
            GlobalStorage storage = CreateStorage();

            Assert.That(storage.GetAmount(_iron), Is.Zero);
            Assert.That(storage.GetFreeSpace(_iron), Is.EqualTo(IRON_CAPACITY));
        }

        [Test]
        public void Constructor_NullArguments_Throw()
        {
            StorageSettings settings = CreateSettings();

            Assert.Throws<ArgumentNullException>(() => new GlobalStorage(null, settings, _eventBus));
            Assert.Throws<ArgumentNullException>(() => new GlobalStorage(_resourceArray, null, _eventBus));
            Assert.Throws<ArgumentNullException>(() => new GlobalStorage(_resourceArray, settings, null));
        }

        [Test]
        public void Constructor_EmptyResourceSlot_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new GlobalStorage(new[] { _iron, null }, CreateSettings(), _eventBus));
        }

        [Test]
        public void Constructor_ResourceListedTwice_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new GlobalStorage(new[] { _iron, _iron }, CreateSettings(), _eventBus));
        }

        [Test]
        public void Constructor_ResourceWithoutCapacity_Throws()
        {
            ResourceDefinition copper = CreateResource("copper", ResourceCategory.Item);

            Assert.Throws<ArgumentException>(
                () => new GlobalStorage(new[] { _iron, copper }, CreateSettings(), _eventBus));
        }

        // Reading

        [Test]
        public void GetAmount_ResourceNotInStorage_Throws()
        {
            GlobalStorage storage = CreateStorage();
            ResourceDefinition copper = CreateResource("copper", ResourceCategory.Item);

            Assert.Throws<ArgumentException>(() => storage.GetAmount(copper));
        }

        [Test]
        public void GetAmount_NullResource_Throws()
        {
            GlobalStorage storage = CreateStorage();

            Assert.Throws<ArgumentNullException>(() => storage.GetAmount(null));
        }

        [Test]
        public void GetCapacity_Resource_ReturnsTheSettingsValue()
        {
            GlobalStorage storage = CreateStorage();

            Assert.That(storage.GetCapacity(_steel), Is.EqualTo(STEEL_CAPACITY));
        }

        [Test]
        public void GetFreeSpace_PartlyFilled_ReturnsCapacityMinusAmount()
        {
            GlobalStorage storage = CreateStorage();
            storage.Add(_steel, 25);

            Assert.That(storage.GetFreeSpace(_steel), Is.EqualTo(STEEL_CAPACITY - 25));
        }

        // Add

        [Test]
        public void Add_WithFreeSpace_StoresAllAndReturnsNoOverflow()
        {
            GlobalStorage storage = CreateStorage();

            int overflow = storage.Add(_iron, 30);

            Assert.That(overflow, Is.Zero);
            Assert.That(storage.GetAmount(_iron), Is.EqualTo(30));
        }

        [Test]
        public void Add_ExactlyToCapacity_StoresAllAndReturnsNoOverflow()
        {
            GlobalStorage storage = CreateStorage();

            int overflow = storage.Add(_water, WATER_CAPACITY);

            Assert.That(overflow, Is.Zero);
            Assert.That(storage.GetFreeSpace(_water), Is.Zero);
        }

        [Test]
        public void Add_MoreThanFreeSpace_StoresUpToCapacityAndReturnsTheRest()
        {
            GlobalStorage storage = CreateStorage();
            storage.Add(_water, 30);

            int overflow = storage.Add(_water, 25);

            Assert.That(overflow, Is.EqualTo(15));
            Assert.That(storage.GetAmount(_water), Is.EqualTo(WATER_CAPACITY));
        }

        [Test]
        public void Add_OtherItemFull_StillStoresAll()
        {
            GlobalStorage storage = CreateStorage();
            storage.Add(_iron, IRON_CAPACITY);

            int overflow = storage.Add(_steel, 50);

            Assert.That(overflow, Is.Zero);
            Assert.That(storage.GetAmount(_steel), Is.EqualTo(50));
        }

        [Test]
        public void Add_NegativeAmount_Throws()
        {
            GlobalStorage storage = CreateStorage();

            Assert.Throws<ArgumentOutOfRangeException>(() => storage.Add(_iron, -1));
        }

        [Test]
        public void Add_ResourceNotInStorage_Throws()
        {
            GlobalStorage storage = CreateStorage();
            ResourceDefinition copper = CreateResource("copper", ResourceCategory.Item);

            Assert.Throws<ArgumentException>(() => storage.Add(copper, 1));
        }

        [Test]
        public void Add_StoresSomething_PublishesTheNewAmount()
        {
            GlobalStorage storage = CreateStorage();
            storage.Add(_iron, 10);

            storage.Add(_iron, 5);

            Assert.That(_messageList, Has.Count.EqualTo(2));
            Assert.That(_messageList[1].Resource, Is.SameAs(_iron));
            Assert.That(_messageList[1].Amount, Is.EqualTo(15));
        }

        [Test]
        public void Add_ZeroAmount_PublishesNothing()
        {
            GlobalStorage storage = CreateStorage();

            storage.Add(_iron, 0);

            Assert.That(_messageList, Is.Empty);
        }

        [Test]
        public void Add_CategoryFull_PublishesNothing()
        {
            GlobalStorage storage = CreateStorage();
            storage.Add(_water, WATER_CAPACITY);
            _messageList.Clear();

            storage.Add(_water, 1);

            Assert.That(_messageList, Is.Empty);
        }

        // CanAfford

        [Test]
        public void CanAfford_EnoughOfEverything_ReturnsTrue()
        {
            GlobalStorage storage = CreateStorage();
            storage.Add(_iron, 30);
            storage.Add(_steel, 10);

            Assert.That(storage.CanAfford(Cost(Amount(_iron, 20), Amount(_steel, 5))), Is.True);
        }

        [Test]
        public void CanAfford_ExactlyEnough_ReturnsTrue()
        {
            GlobalStorage storage = CreateStorage();
            storage.Add(_iron, 20);

            Assert.That(storage.CanAfford(Cost(Amount(_iron, 20))), Is.True);
        }

        [Test]
        public void CanAfford_OneUnitShort_ReturnsFalse()
        {
            GlobalStorage storage = CreateStorage();
            storage.Add(_iron, 30);
            storage.Add(_steel, 4);

            Assert.That(storage.CanAfford(Cost(Amount(_iron, 20), Amount(_steel, 5))), Is.False);
        }

        [Test]
        public void CanAfford_EmptyCost_ReturnsTrue()
        {
            GlobalStorage storage = CreateStorage();

            Assert.That(storage.CanAfford(Cost()), Is.True);
        }

        [Test]
        public void CanAfford_NullCost_Throws()
        {
            GlobalStorage storage = CreateStorage();

            Assert.Throws<ArgumentNullException>(() => storage.CanAfford(null));
        }

        [Test]
        public void CanAfford_SameResourceTwice_Throws()
        {
            GlobalStorage storage = CreateStorage();
            storage.Add(_iron, 30);

            Assert.Throws<ArgumentException>(
                () => storage.CanAfford(Cost(Amount(_iron, 20), Amount(_iron, 20))));
        }

        [Test]
        public void CanAfford_NegativeAmount_Throws()
        {
            GlobalStorage storage = CreateStorage();

            Assert.Throws<ArgumentOutOfRangeException>(() => storage.CanAfford(Cost(Amount(_iron, -1))));
        }

        // TryRemove

        [Test]
        public void TryRemove_EnoughOfEverything_RemovesEachAmount()
        {
            GlobalStorage storage = CreateStorage();
            storage.Add(_iron, 30);
            storage.Add(_steel, 10);

            bool isRemoved = storage.TryRemove(Cost(Amount(_iron, 20), Amount(_steel, 5)));

            Assert.That(isRemoved, Is.True);
            Assert.That(storage.GetAmount(_iron), Is.EqualTo(10));
            Assert.That(storage.GetAmount(_steel), Is.EqualTo(5));
        }

        [Test]
        public void TryRemove_ExactlyEnough_LeavesZero()
        {
            GlobalStorage storage = CreateStorage();
            storage.Add(_iron, 20);

            storage.TryRemove(Cost(Amount(_iron, 20)));

            Assert.That(storage.GetAmount(_iron), Is.Zero);
        }

        [Test]
        public void TryRemove_OneResourceShort_ReturnsFalseAndRemovesNothing()
        {
            GlobalStorage storage = CreateStorage();
            storage.Add(_iron, 30);
            storage.Add(_steel, 4);
            _messageList.Clear();

            bool isRemoved = storage.TryRemove(Cost(Amount(_iron, 20), Amount(_steel, 5)));

            Assert.That(isRemoved, Is.False);
            Assert.That(storage.GetAmount(_iron), Is.EqualTo(30));
            Assert.That(storage.GetAmount(_steel), Is.EqualTo(4));
            Assert.That(_messageList, Is.Empty);
        }

        [Test]
        public void TryRemove_EnoughOfEverything_PublishesOneMessagePerResource()
        {
            GlobalStorage storage = CreateStorage();
            storage.Add(_iron, 30);
            storage.Add(_steel, 10);
            _messageList.Clear();

            storage.TryRemove(Cost(Amount(_iron, 20), Amount(_steel, 5)));

            Assert.That(_messageList, Has.Count.EqualTo(2));
            Assert.That(_messageList[0].Amount, Is.EqualTo(10));
            Assert.That(_messageList[1].Amount, Is.EqualTo(5));
        }

        [Test]
        public void TryRemove_SameResourceTwice_ThrowsAndRemovesNothing()
        {
            GlobalStorage storage = CreateStorage();
            storage.Add(_iron, 30);

            Assert.Throws<ArgumentException>(
                () => storage.TryRemove(Cost(Amount(_iron, 20), Amount(_iron, 20))));
            Assert.That(storage.GetAmount(_iron), Is.EqualTo(30));
        }

        [Test]
        public void TryRemove_ResourceNotInStorage_Throws()
        {
            GlobalStorage storage = CreateStorage();
            ResourceDefinition copper = CreateResource("copper", ResourceCategory.Item);

            Assert.Throws<ArgumentException>(() => storage.TryRemove(Cost(Amount(copper, 1))));
        }

        // Remove (one resource)

        [Test]
        public void Remove_LessThanStored_LeavesTheRest()
        {
            GlobalStorage storage = CreateStorage();
            storage.Add(_water, 10);

            storage.Remove(_water, 3);

            Assert.That(storage.GetAmount(_water), Is.EqualTo(7));
        }

        [Test]
        public void Remove_EverythingStored_LeavesZeroAndPublishesIt()
        {
            GlobalStorage storage = CreateStorage();
            storage.Add(_water, 10);
            _messageList.Clear();

            storage.Remove(_water, 10);

            Assert.That(storage.GetAmount(_water), Is.Zero);
            Assert.That(_messageList, Has.Count.EqualTo(1));
            Assert.That(_messageList[0].Amount, Is.Zero);
        }

        [Test]
        public void Remove_Zero_PublishesNothing()
        {
            GlobalStorage storage = CreateStorage();
            storage.Add(_water, 10);
            _messageList.Clear();

            storage.Remove(_water, 0);

            Assert.That(_messageList, Is.Empty);
        }

        [Test]
        public void Remove_MoreThanStored_ThrowsAndChangesNothing()
        {
            GlobalStorage storage = CreateStorage();
            storage.Add(_water, 10);

            Assert.Throws<ArgumentOutOfRangeException>(() => storage.Remove(_water, 11));
            Assert.That(storage.GetAmount(_water), Is.EqualTo(10));
        }

        [Test]
        public void Remove_NegativeAmount_Throws()
        {
            GlobalStorage storage = CreateStorage();

            Assert.Throws<ArgumentOutOfRangeException>(() => storage.Remove(_water, -1));
        }

        [Test]
        public void Remove_ResourceNotInStorage_Throws()
        {
            GlobalStorage storage = CreateStorage();
            ResourceDefinition copper = CreateResource("copper", ResourceCategory.Item);

            Assert.Throws<ArgumentException>(() => storage.Remove(copper, 1));
        }

        // Starting stock

        [Test]
        public void AddStartingStock_FromSettings_StoresEachEntry()
        {
            StorageSettings settings = CreateSettings(Amount(_iron, 40), Amount(_water, 15));
            GlobalStorage storage = new GlobalStorage(_resourceArray, settings, _eventBus);

            storage.AddStartingStock();

            Assert.That(storage.GetAmount(_iron), Is.EqualTo(40));
            Assert.That(storage.GetAmount(_water), Is.EqualTo(15));
            Assert.That(storage.GetAmount(_steel), Is.Zero);
        }

        [Test]
        public void AddStartingStock_DoesNotFit_Throws()
        {
            StorageSettings settings = CreateSettings(Amount(_water, WATER_CAPACITY + 1));
            GlobalStorage storage = new GlobalStorage(_resourceArray, settings, _eventBus);

            Assert.Throws<InvalidOperationException>(() => storage.AddStartingStock());
        }

        // Save state

        [Test]
        public void CaptureState_ThenRestoreIntoNewStorage_HoldsTheSameAmounts()
        {
            GlobalStorage savedStorage = CreateStorage();
            savedStorage.Add(_iron, 30);
            savedStorage.Add(_water, 12);

            GlobalStorage loadedStorage = CreateStorage();
            loadedStorage.Restore(savedStorage.CaptureState());

            Assert.That(loadedStorage.GetAmount(_iron), Is.EqualTo(30));
            Assert.That(loadedStorage.GetAmount(_steel), Is.Zero);
            Assert.That(loadedStorage.GetAmount(_water), Is.EqualTo(12));
        }

        [Test]
        public void CaptureState_SomeResourcesEmpty_ListsOnlyTheOthers()
        {
            GlobalStorage storage = CreateStorage();
            storage.Add(_steel, 7);

            IReadOnlyList<ResourceAmount> storedAmounts = storage.CaptureState().StoredAmounts;

            Assert.That(storedAmounts.Count, Is.EqualTo(1));
            Assert.That(storedAmounts[0].Resource, Is.SameAs(_steel));
            Assert.That(storedAmounts[0].Amount, Is.EqualTo(7));
        }

        [Test]
        public void Restore_ResourceMissingFromState_SetsItToZero()
        {
            GlobalStorage storage = CreateStorage();
            storage.Add(_iron, 30);

            storage.Restore(State(Amount(_water, 5)));

            Assert.That(storage.GetAmount(_iron), Is.Zero);
        }

        [Test]
        public void Restore_OverCapacity_KeepsTheAmountAndAddStoresNothing()
        {
            GlobalStorage storage = CreateStorage();

            storage.Restore(State(Amount(_water, WATER_CAPACITY + 10)));
            int overflow = storage.Add(_water, 5);

            Assert.That(storage.GetAmount(_water), Is.EqualTo(WATER_CAPACITY + 10));
            Assert.That(storage.GetFreeSpace(_water), Is.Zero);
            Assert.That(overflow, Is.EqualTo(5));
        }

        [Test]
        public void Restore_PublishesOnlyChangedResources()
        {
            GlobalStorage storage = CreateStorage();
            storage.Add(_iron, 30);
            storage.Add(_steel, 10);
            _messageList.Clear();

            storage.Restore(State(Amount(_iron, 30), Amount(_steel, 4)));

            Assert.That(_messageList, Has.Count.EqualTo(1));
            Assert.That(_messageList[0].Resource, Is.SameAs(_steel));
            Assert.That(_messageList[0].Amount, Is.EqualTo(4));
        }

        [Test]
        public void Restore_NegativeAmount_ThrowsAndChangesNothing()
        {
            GlobalStorage storage = CreateStorage();
            storage.Add(_iron, 30);

            Assert.Throws<ArgumentOutOfRangeException>(
                () => storage.Restore(State(Amount(_water, 5), Amount(_iron, -1))));
            Assert.That(storage.GetAmount(_iron), Is.EqualTo(30));
            Assert.That(storage.GetAmount(_water), Is.Zero);
        }

        [Test]
        public void Restore_ResourceNotInStorage_ThrowsAndChangesNothing()
        {
            GlobalStorage storage = CreateStorage();
            storage.Add(_iron, 30);
            ResourceDefinition copper = CreateResource("copper", ResourceCategory.Item);

            Assert.Throws<ArgumentException>(() => storage.Restore(State(Amount(_iron, 5), Amount(copper, 1))));
            Assert.That(storage.GetAmount(_iron), Is.EqualTo(30));
        }

        [Test]
        public void Restore_SameResourceTwice_Throws()
        {
            GlobalStorage storage = CreateStorage();

            Assert.Throws<ArgumentException>(() => storage.Restore(State(Amount(_iron, 5), Amount(_iron, 5))));
        }

        [Test]
        public void Restore_NullState_Throws()
        {
            GlobalStorage storage = CreateStorage();

            Assert.Throws<ArgumentNullException>(() => storage.Restore(null));
        }

        // Item capacity bonus

        [Test]
        public void AddItemCapacityBonus_Amount_RaisesTheCapacityOfEveryItem()
        {
            GlobalStorage storage = CreateStorage();

            storage.AddItemCapacityBonus(SILO_BONUS);

            Assert.That(storage.GetCapacity(_iron), Is.EqualTo(IRON_CAPACITY + SILO_BONUS));
            Assert.That(storage.GetCapacity(_steel), Is.EqualTo(STEEL_CAPACITY + SILO_BONUS));
        }

        [Test]
        public void AddItemCapacityBonus_Amount_LeavesOtherCategoriesUnchanged()
        {
            GlobalStorage storage = CreateStorage();

            storage.AddItemCapacityBonus(SILO_BONUS);

            Assert.That(storage.GetCapacity(_water), Is.EqualTo(WATER_CAPACITY));
        }

        [Test]
        public void AddItemCapacityBonus_Twice_AddsBothAmounts()
        {
            GlobalStorage storage = CreateStorage();

            storage.AddItemCapacityBonus(SILO_BONUS);
            storage.AddItemCapacityBonus(SILO_BONUS);

            Assert.That(storage.GetCapacity(_iron), Is.EqualTo(IRON_CAPACITY + 2 * SILO_BONUS));
        }

        [Test]
        public void AddItemCapacityBonus_Amount_LetsAFullItemStoreMore()
        {
            GlobalStorage storage = CreateStorage();
            storage.Add(_iron, IRON_CAPACITY);

            storage.AddItemCapacityBonus(SILO_BONUS);
            int overflow = storage.Add(_iron, SILO_BONUS);

            Assert.That(overflow, Is.Zero);
            Assert.That(storage.GetAmount(_iron), Is.EqualTo(IRON_CAPACITY + SILO_BONUS));
        }

        [Test]
        public void AddItemCapacityBonus_Amount_PublishesTheNewCapacityOfEachItem()
        {
            GlobalStorage storage = CreateStorage();

            storage.AddItemCapacityBonus(SILO_BONUS);

            Assert.That(_capacityMessageList, Has.Count.EqualTo(2));
            Assert.That(_capacityMessageList[0].Resource, Is.SameAs(_iron));
            Assert.That(_capacityMessageList[0].Capacity, Is.EqualTo(IRON_CAPACITY + SILO_BONUS));
            Assert.That(_capacityMessageList[1].Resource, Is.SameAs(_steel));
            Assert.That(_capacityMessageList[1].Capacity, Is.EqualTo(STEEL_CAPACITY + SILO_BONUS));
        }

        [Test]
        public void AddItemCapacityBonus_Zero_PublishesNothing()
        {
            GlobalStorage storage = CreateStorage();

            storage.AddItemCapacityBonus(0);

            Assert.That(_capacityMessageList, Is.Empty);
        }

        [Test]
        public void AddItemCapacityBonus_NegativeAmount_Throws()
        {
            GlobalStorage storage = CreateStorage();

            Assert.Throws<ArgumentOutOfRangeException>(() => storage.AddItemCapacityBonus(-1));
        }

        [Test]
        public void RemoveItemCapacityBonus_AmountAddedEarlier_RestoresTheBaseCapacity()
        {
            GlobalStorage storage = CreateStorage();
            storage.AddItemCapacityBonus(SILO_BONUS);

            storage.RemoveItemCapacityBonus(SILO_BONUS);

            Assert.That(storage.GetCapacity(_iron), Is.EqualTo(IRON_CAPACITY));
            Assert.That(storage.GetCapacity(_steel), Is.EqualTo(STEEL_CAPACITY));
        }

        [Test]
        public void RemoveItemCapacityBonus_Amount_PublishesTheNewCapacityOfEachItem()
        {
            GlobalStorage storage = CreateStorage();
            storage.AddItemCapacityBonus(SILO_BONUS);
            _capacityMessageList.Clear();

            storage.RemoveItemCapacityBonus(SILO_BONUS);

            Assert.That(_capacityMessageList, Has.Count.EqualTo(2));
            Assert.That(_capacityMessageList[0].Capacity, Is.EqualTo(IRON_CAPACITY));
            Assert.That(_capacityMessageList[1].Capacity, Is.EqualTo(STEEL_CAPACITY));
        }

        [Test]
        public void RemoveItemCapacityBonus_StockAboveNewCapacity_KeepsTheStockAndAddStoresNothing()
        {
            GlobalStorage storage = CreateStorage();
            storage.AddItemCapacityBonus(SILO_BONUS);
            storage.Add(_iron, IRON_CAPACITY + SILO_BONUS);
            _messageList.Clear();

            storage.RemoveItemCapacityBonus(SILO_BONUS);
            int overflow = storage.Add(_iron, 5);

            Assert.That(storage.GetAmount(_iron), Is.EqualTo(IRON_CAPACITY + SILO_BONUS));
            Assert.That(storage.GetFreeSpace(_iron), Is.Zero);
            Assert.That(overflow, Is.EqualTo(5));
            Assert.That(_messageList, Is.Empty);
        }

        [Test]
        public void RemoveItemCapacityBonus_MoreThanWasAdded_ThrowsAndChangesNothing()
        {
            GlobalStorage storage = CreateStorage();
            storage.AddItemCapacityBonus(SILO_BONUS);

            Assert.Throws<ArgumentOutOfRangeException>(() => storage.RemoveItemCapacityBonus(SILO_BONUS + 1));
            Assert.That(storage.GetCapacity(_iron), Is.EqualTo(IRON_CAPACITY + SILO_BONUS));
        }

        [Test]
        public void RemoveItemCapacityBonus_NegativeAmount_Throws()
        {
            GlobalStorage storage = CreateStorage();

            Assert.Throws<ArgumentOutOfRangeException>(() => storage.RemoveItemCapacityBonus(-1));
        }

        // Helpers

        private static ResourceAmount Amount(ResourceDefinition resource, int amount)
        {
            return new ResourceAmount(resource, amount);
        }

        private static ResourceAmount[] Cost(params ResourceAmount[] amountArray)
        {
            return amountArray;
        }

        private static GlobalStorageState State(params ResourceAmount[] amountArray)
        {
            return new GlobalStorageState(amountArray);
        }

        private ResourceDefinition CreateResource(string id, ResourceCategory category)
        {
            ResourceDefinition resource = ResourceDefinition.CreateForTests(id, category);
            _createdObjectList.Add(resource);
            return resource;
        }

        private StorageSettings CreateSettings(params ResourceAmount[] startingStockArray)
        {
            ResourceAmount[] capacityArray =
            {
                Amount(_iron, IRON_CAPACITY),
                Amount(_steel, STEEL_CAPACITY),
                Amount(_water, WATER_CAPACITY)
            };
            StorageSettings settings = StorageSettings.CreateForTests(capacityArray, startingStockArray);
            _createdObjectList.Add(settings);
            return settings;
        }

        private GlobalStorage CreateStorage()
        {
            return new GlobalStorage(_resourceArray, CreateSettings(), _eventBus);
        }
    }
}
