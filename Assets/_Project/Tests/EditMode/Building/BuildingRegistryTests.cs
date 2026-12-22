using System;
using System.Collections.Generic;
using Colony.Building;
using Colony.Core;
using Colony.Data;
using Colony.Economy;
using NUnit.Framework;

namespace Colony.Tests.Building
{
    /// <summary>
    /// Checks the registry's core rules: placing with its cost, the placement check, finding and
    /// removing buildings, the save state, the item capacity bonus and the power totals. Ground,
    /// production and mining rules have their own test classes.
    /// </summary>
    public sealed class BuildingRegistryTests
    {
        private const int GRID_SIZE_CELLS = BuildingTestColony.GRID_SIZE_CELLS;
        private const int IRON_CAPACITY = 500;
        private const int STARTING_IRON = 100;
        private const int BUILD_COST_IRON = 30;
        private const int SILO_BONUS = 200;
        private const int ENERGY_CAPACITY = 100;
        private const int GENERATOR_USE_PER_SECOND = 1;
        private const int GENERATOR_PRODUCTION_PER_SECOND = 4;

        private readonly TestObjectTracker _tracker = new TestObjectTracker();

        private ResourceDefinition _iron;
        private ResourceDefinition _energy;
        private GlobalStorage _storage;
        private PowerSystem _power;
        private ProductionSystem _production;
        private MiningSystem _mining;
        private BuildingRegistry _registry;
        private BuildingDefinition _twoByTwoBuilding;
        private BuildingDefinition _silo;
        private int _placedEventCount;
        private int _removedEventCount;

        [SetUp]
        public void CreateEmptyRegistry()
        {
            _iron = _tracker.Track(ResourceDefinition.CreateForTests("iron", ResourceCategory.Item));
            _energy = _tracker.Track(ResourceDefinition.CreateForTests("energy", ResourceCategory.Energy));
            _twoByTwoBuilding = CreateBuilding("two-by-two", BUILD_COST_IRON);
            _silo = CreateBuilding("silo", BUILD_COST_IRON);
            _silo.SetItemCapacityBonusForTests(SILO_BONUS);
            _placedEventCount = 0;
            _removedEventCount = 0;
            BuildingTestColony colony = CreateColony(STARTING_IRON);
            _storage = colony.Storage;
            _power = colony.Power;
            _production = colony.Production;
            _mining = colony.Mining;
            _registry = colony.Registry;
        }

        [TearDown]
        public void DestroyCreatedObjects()
        {
            _tracker.DestroyAll();
        }

        [Test]
        public void Constructor_WithoutAGrid_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new BuildingRegistry(null, _storage, _power, _production, _mining));
        }

        [Test]
        public void Constructor_WithoutStorage_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => new BuildingRegistry(new BuildGrid(GRID_SIZE_CELLS, GRID_SIZE_CELLS), null, _power, _production, _mining));
        }

        [Test]
        public void Constructor_WithoutAPowerSystem_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => new BuildingRegistry(new BuildGrid(GRID_SIZE_CELLS, GRID_SIZE_CELLS), _storage, null, _production, _mining));
        }

        [Test]
        public void Constructor_WithoutAProductionSystem_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => new BuildingRegistry(new BuildGrid(GRID_SIZE_CELLS, GRID_SIZE_CELLS), _storage, _power, null, _mining));
        }

        [Test]
        public void Constructor_WithoutAMiningSystem_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => new BuildingRegistry(new BuildGrid(GRID_SIZE_CELLS, GRID_SIZE_CELLS), _storage, _power, _production, null));
        }

        [Test]
        public void TryPlace_OnFreeCells_AddsTheBuildingWithItsFootprint()
        {
            bool wasPlaced = _registry.TryPlace(_twoByTwoBuilding, new GridCell(3, 4));

            Assert.That(wasPlaced, Is.True);
            Assert.That(_registry.PlacedBuildings, Has.Count.EqualTo(1));
            PlacedBuilding placedBuilding = _registry.PlacedBuildings[0];
            Assert.That(placedBuilding.Definition, Is.SameAs(_twoByTwoBuilding));
            Assert.That(placedBuilding.Area.Origin, Is.EqualTo(new GridCell(3, 4)));
            Assert.That(placedBuilding.Area.ColumnCount, Is.EqualTo(2));
            Assert.That(placedBuilding.Area.RowCount, Is.EqualTo(2));
        }

        [Test]
        public void TryPlace_OnFreeCells_RaisesOnBuildingPlacedOnce()
        {
            _registry.TryPlace(_twoByTwoBuilding, new GridCell(3, 4));

            Assert.That(_placedEventCount, Is.EqualTo(1));
        }

        [Test]
        public void TryPlace_OnFreeCells_TakesTheBuildCostOnce()
        {
            _registry.TryPlace(_twoByTwoBuilding, new GridCell(3, 4));

            Assert.That(_storage.GetAmount(_iron), Is.EqualTo(STARTING_IRON - BUILD_COST_IRON));
        }

        [Test]
        public void TryPlace_CostingExactlyWhatIsStored_PlacesAndEmptiesStorage()
        {
            BuildingTestColony registryColony = CreateColony(BUILD_COST_IRON);
            GlobalStorage storage = registryColony.Storage;
            BuildingRegistry registry = registryColony.Registry;

            bool wasPlaced = registry.TryPlace(_twoByTwoBuilding, new GridCell(3, 4));

            Assert.That(wasPlaced, Is.True);
            Assert.That(storage.GetAmount(_iron), Is.Zero);
        }

        [Test]
        public void TryPlace_WithoutEnoughResources_RefusesAndChangesNothing()
        {
            int shortIron = BUILD_COST_IRON - 1;
            BuildingTestColony registryColony = CreateColony(shortIron);
            GlobalStorage storage = registryColony.Storage;
            BuildingRegistry registry = registryColony.Registry;

            bool wasPlaced = registry.TryPlace(_twoByTwoBuilding, new GridCell(3, 4));

            Assert.That(wasPlaced, Is.False);
            Assert.That(registry.PlacedBuildings, Is.Empty);
            Assert.That(registry.TryGetBuildingAt(new GridCell(3, 4), out _), Is.False);
            Assert.That(storage.GetAmount(_iron), Is.EqualTo(shortIron));
            Assert.That(_placedEventCount, Is.EqualTo(0));
        }

        [Test]
        public void TryPlace_WithAnEmptyBuildCost_PlacesWithoutTakingAnything()
        {
            BuildingDefinition freeBuilding = CreateBuilding("free", buildCostIron: 0);

            bool wasPlaced = _registry.TryPlace(freeBuilding, new GridCell(0, 0));

            Assert.That(wasPlaced, Is.True);
            Assert.That(_storage.GetAmount(_iron), Is.EqualTo(STARTING_IRON));
        }

        [Test]
        public void TryPlace_OnTheSameCellsTwice_RefusesTheSecondAndChargesOnce()
        {
            _registry.TryPlace(_twoByTwoBuilding, new GridCell(3, 4));

            bool wasPlacedAgain = _registry.TryPlace(_twoByTwoBuilding, new GridCell(3, 4));

            Assert.That(wasPlacedAgain, Is.False);
            Assert.That(_registry.PlacedBuildings, Has.Count.EqualTo(1));
            Assert.That(_placedEventCount, Is.EqualTo(1));
            Assert.That(_storage.GetAmount(_iron), Is.EqualTo(STARTING_IRON - BUILD_COST_IRON));
        }

        [Test]
        public void TryPlace_PartlyOutsideTheGrid_RefusesAndChangesNothing()
        {
            bool wasPlaced = _registry.TryPlace(
                _twoByTwoBuilding,
                new GridCell(GRID_SIZE_CELLS - 1, 0));

            Assert.That(wasPlaced, Is.False);
            Assert.That(_registry.PlacedBuildings, Is.Empty);
            Assert.That(_placedEventCount, Is.EqualTo(0));
            Assert.That(_storage.GetAmount(_iron), Is.EqualTo(STARTING_IRON));
        }

        [Test]
        public void TryPlace_NextToAnotherBuilding_PlacesBoth()
        {
            _registry.TryPlace(_twoByTwoBuilding, new GridCell(0, 0));

            bool wasPlaced = _registry.TryPlace(_twoByTwoBuilding, new GridCell(2, 0));

            Assert.That(wasPlaced, Is.True);
            Assert.That(_registry.PlacedBuildings, Has.Count.EqualTo(2));
        }

        [Test]
        public void TryPlace_WithoutADefinition_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => _registry.TryPlace(null, new GridCell(0, 0)));
        }

        [Test]
        public void CheckPlacement_OnFreeCells_ReturnsAllowedWithoutPlacingOrCharging()
        {
            PlacementResult result = _registry.CheckPlacement(_twoByTwoBuilding, new GridCell(3, 4));

            Assert.That(result, Is.EqualTo(PlacementResult.Allowed));
            Assert.That(_registry.PlacedBuildings, Is.Empty);
            Assert.That(_storage.GetAmount(_iron), Is.EqualTo(STARTING_IRON));
        }

        [Test]
        public void CheckPlacement_OverAPlacedBuilding_ReturnsOccupied()
        {
            _registry.TryPlace(_twoByTwoBuilding, new GridCell(3, 4));

            PlacementResult result = _registry.CheckPlacement(_twoByTwoBuilding, new GridCell(4, 5));

            Assert.That(result, Is.EqualTo(PlacementResult.Occupied));
        }

        [Test]
        public void CheckPlacement_PartlyOutsideTheGrid_ReturnsOutsideGrid()
        {
            PlacementResult result = _registry.CheckPlacement(_twoByTwoBuilding, new GridCell(-1, 0));

            Assert.That(result, Is.EqualTo(PlacementResult.OutsideGrid));
        }

        [Test]
        public void CheckPlacement_WithoutEnoughResources_ReturnsNotEnoughResources()
        {
            BuildingRegistry registry = CreateColony(BUILD_COST_IRON - 1).Registry;

            PlacementResult result = registry.CheckPlacement(_twoByTwoBuilding, new GridCell(3, 4));

            Assert.That(result, Is.EqualTo(PlacementResult.NotEnoughResources));
        }

        [Test]
        public void CheckPlacement_OccupiedAndWithoutEnoughResources_ReturnsOccupied()
        {
            BuildingDefinition freeBuilding = CreateBuilding("free", buildCostIron: 0);
            BuildingRegistry registry = CreateColony(0).Registry;
            registry.TryPlace(freeBuilding, new GridCell(3, 4));

            PlacementResult result = registry.CheckPlacement(_twoByTwoBuilding, new GridCell(3, 4));

            Assert.That(result, Is.EqualTo(PlacementResult.Occupied));
        }

        [Test]
        public void CheckPlacement_WithoutADefinition_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => _registry.CheckPlacement(null, new GridCell(0, 0)));
        }

        [Test]
        public void TryGetBuildingAt_AnyCellOfABuilding_ReturnsThatBuilding()
        {
            _registry.TryPlace(_twoByTwoBuilding, new GridCell(3, 4));
            PlacedBuilding placedBuilding = _registry.PlacedBuildings[0];

            bool wasFoundAtOrigin = _registry.TryGetBuildingAt(
                new GridCell(3, 4),
                out PlacedBuilding atOrigin);
            bool wasFoundAtFarCorner = _registry.TryGetBuildingAt(
                new GridCell(4, 5),
                out PlacedBuilding atFarCorner);

            Assert.That(wasFoundAtOrigin, Is.True);
            Assert.That(atOrigin, Is.SameAs(placedBuilding));
            Assert.That(wasFoundAtFarCorner, Is.True);
            Assert.That(atFarCorner, Is.SameAs(placedBuilding));
        }

        [Test]
        public void TryGetBuildingAt_ACellNextToABuilding_ReturnsFalse()
        {
            _registry.TryPlace(_twoByTwoBuilding, new GridCell(3, 4));

            Assert.That(_registry.TryGetBuildingAt(new GridCell(5, 4), out _), Is.False);
        }

        [Test]
        public void TryGetBuildingAt_ACellOutsideTheGrid_ReturnsFalse()
        {
            Assert.That(_registry.TryGetBuildingAt(new GridCell(-1, GRID_SIZE_CELLS), out _), Is.False);
        }

        [Test]
        public void Remove_APlacedBuilding_ForgetsItAndFreesItsCells()
        {
            _registry.TryPlace(_twoByTwoBuilding, new GridCell(3, 4));

            _registry.Remove(_registry.PlacedBuildings[0]);

            Assert.That(_registry.PlacedBuildings, Is.Empty);
            Assert.That(_registry.TryGetBuildingAt(new GridCell(4, 5), out _), Is.False);
            Assert.That(
                _registry.CheckPlacement(_twoByTwoBuilding, new GridCell(3, 4)),
                Is.EqualTo(PlacementResult.Allowed));
        }

        [Test]
        public void Remove_APlacedBuilding_RaisesOnBuildingRemovedOnceWithThatBuilding()
        {
            _registry.TryPlace(_twoByTwoBuilding, new GridCell(3, 4));
            PlacedBuilding placedBuilding = _registry.PlacedBuildings[0];
            PlacedBuilding removedBuilding = null;
            _registry.OnBuildingRemoved += building => removedBuilding = building;

            _registry.Remove(placedBuilding);

            Assert.That(_removedEventCount, Is.EqualTo(1));
            Assert.That(removedBuilding, Is.SameAs(placedBuilding));
        }

        [Test]
        public void Remove_APlacedBuilding_GivesNothingBack()
        {
            _registry.TryPlace(_twoByTwoBuilding, new GridCell(3, 4));

            _registry.Remove(_registry.PlacedBuildings[0]);

            Assert.That(_storage.GetAmount(_iron), Is.EqualTo(STARTING_IRON - BUILD_COST_IRON));
        }

        [Test]
        public void Remove_OneOfTwoBuildings_KeepsTheOther()
        {
            _registry.TryPlace(_twoByTwoBuilding, new GridCell(0, 0));
            _registry.TryPlace(_twoByTwoBuilding, new GridCell(2, 0));
            PlacedBuilding keptBuilding = _registry.PlacedBuildings[1];

            _registry.Remove(_registry.PlacedBuildings[0]);

            Assert.That(_registry.PlacedBuildings, Is.EqualTo(new[] { keptBuilding }));
            Assert.That(_registry.TryGetBuildingAt(new GridCell(2, 0), out PlacedBuilding found), Is.True);
            Assert.That(found, Is.SameAs(keptBuilding));
        }

        [Test]
        public void Remove_TheSameBuildingTwice_ThrowsTheSecondTime()
        {
            _registry.TryPlace(_twoByTwoBuilding, new GridCell(3, 4));
            PlacedBuilding placedBuilding = _registry.PlacedBuildings[0];
            _registry.Remove(placedBuilding);

            Assert.Throws<ArgumentException>(() => _registry.Remove(placedBuilding));
            Assert.That(_removedEventCount, Is.EqualTo(1));
        }

        [Test]
        public void Remove_ABuildingFromAnotherRegistry_ThrowsAndChangesNothing()
        {
            BuildingRegistry otherRegistry = CreateColony(STARTING_IRON).Registry;
            otherRegistry.TryPlace(_twoByTwoBuilding, new GridCell(3, 4));
            _registry.TryPlace(_twoByTwoBuilding, new GridCell(3, 4));

            Assert.Throws<ArgumentException>(() => _registry.Remove(otherRegistry.PlacedBuildings[0]));
            Assert.That(_registry.PlacedBuildings, Has.Count.EqualTo(1));
        }

        [Test]
        public void Remove_WithoutABuilding_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _registry.Remove(null));
        }

        [Test]
        public void CaptureState_WithTwoBuildings_ListsEachWithItsOrigin()
        {
            _registry.TryPlace(_twoByTwoBuilding, new GridCell(0, 0));
            _registry.TryPlace(_twoByTwoBuilding, new GridCell(5, 6));

            BuildingRegistryState state = _registry.CaptureState();

            Assert.That(state.PlacedBuildings.Count, Is.EqualTo(2));
            Assert.That(state.PlacedBuildings[0].Definition, Is.SameAs(_twoByTwoBuilding));
            Assert.That(state.PlacedBuildings[0].Origin, Is.EqualTo(new GridCell(0, 0)));
            Assert.That(state.PlacedBuildings[1].Origin, Is.EqualTo(new GridCell(5, 6)));
        }

        [Test]
        public void CaptureState_ThenPlacingMore_LeavesTheStateUnchanged()
        {
            _registry.TryPlace(_twoByTwoBuilding, new GridCell(0, 0));
            BuildingRegistryState state = _registry.CaptureState();

            _registry.TryPlace(_twoByTwoBuilding, new GridCell(5, 6));

            Assert.That(state.PlacedBuildings.Count, Is.EqualTo(1));
        }

        [Test]
        public void Restore_ACapturedState_PutsTheSameBuildingsBackWithoutCharging()
        {
            _registry.TryPlace(_twoByTwoBuilding, new GridCell(0, 0));
            _registry.TryPlace(_twoByTwoBuilding, new GridCell(5, 6));
            BuildingRegistryState state = _registry.CaptureState();
            BuildingTestColony loadedRegistryColony = CreateColony(STARTING_IRON);
            GlobalStorage loadedStorage = loadedRegistryColony.Storage;
            BuildingRegistry loadedRegistry = loadedRegistryColony.Registry;

            loadedRegistry.Restore(state);

            Assert.That(loadedRegistry.PlacedBuildings, Has.Count.EqualTo(2));
            Assert.That(loadedRegistry.TryGetBuildingAt(new GridCell(6, 7), out PlacedBuilding found), Is.True);
            Assert.That(found.Definition, Is.SameAs(_twoByTwoBuilding));
            Assert.That(found.Area.Origin, Is.EqualTo(new GridCell(5, 6)));
            Assert.That(loadedStorage.GetAmount(_iron), Is.EqualTo(STARTING_IRON));
        }

        [Test]
        public void Restore_OverStandingBuildings_RemovesThemFirst()
        {
            _registry.TryPlace(_twoByTwoBuilding, new GridCell(0, 0));
            BuildingRegistryState state = BuildingTestColony.CreateState(
                new PlacedBuildingState(_twoByTwoBuilding, new GridCell(5, 6)));

            _registry.Restore(state);

            Assert.That(_registry.PlacedBuildings, Has.Count.EqualTo(1));
            Assert.That(_registry.TryGetBuildingAt(new GridCell(0, 0), out _), Is.False);
            Assert.That(_removedEventCount, Is.EqualTo(1));
            Assert.That(_placedEventCount, Is.EqualTo(2));
        }

        [Test]
        public void Restore_OnTheSameCellsTheBuildingAlreadyStandsOn_Succeeds()
        {
            _registry.TryPlace(_twoByTwoBuilding, new GridCell(3, 4));
            BuildingRegistryState state = _registry.CaptureState();

            _registry.Restore(state);

            Assert.That(_registry.PlacedBuildings, Has.Count.EqualTo(1));
            Assert.That(_registry.TryGetBuildingAt(new GridCell(3, 4), out _), Is.True);
        }

        [Test]
        public void Restore_AnEmptyState_RemovesEveryBuilding()
        {
            _registry.TryPlace(_twoByTwoBuilding, new GridCell(0, 0));
            _registry.TryPlace(_twoByTwoBuilding, new GridCell(5, 6));

            _registry.Restore(BuildingTestColony.CreateState());

            Assert.That(_registry.PlacedBuildings, Is.Empty);
            Assert.That(_removedEventCount, Is.EqualTo(2));
        }

        [Test]
        public void Restore_TwoBuildingsOnTheSameCell_ThrowsAndChangesNothing()
        {
            _registry.TryPlace(_twoByTwoBuilding, new GridCell(0, 0));
            BuildingRegistryState state = BuildingTestColony.CreateState(
                new PlacedBuildingState(_twoByTwoBuilding, new GridCell(5, 5)),
                new PlacedBuildingState(_twoByTwoBuilding, new GridCell(6, 6)));

            Assert.Throws<ArgumentException>(() => _registry.Restore(state));
            AssertOnlyTheFirstBuildingStands();
        }

        [Test]
        public void Restore_ABuildingPartlyOutsideTheGrid_ThrowsAndChangesNothing()
        {
            _registry.TryPlace(_twoByTwoBuilding, new GridCell(0, 0));
            BuildingRegistryState state = BuildingTestColony.CreateState(
                new PlacedBuildingState(_twoByTwoBuilding, new GridCell(GRID_SIZE_CELLS - 1, 0)));

            Assert.Throws<ArgumentException>(() => _registry.Restore(state));
            AssertOnlyTheFirstBuildingStands();
        }

        [Test]
        public void Restore_AnEntryWithoutADefinition_ThrowsAndChangesNothing()
        {
            _registry.TryPlace(_twoByTwoBuilding, new GridCell(0, 0));
            BuildingRegistryState state = BuildingTestColony.CreateState(
                new PlacedBuildingState(_twoByTwoBuilding, new GridCell(5, 5)),
                new PlacedBuildingState(null, new GridCell(8, 8)));

            Assert.Throws<ArgumentException>(() => _registry.Restore(state));
            AssertOnlyTheFirstBuildingStands();
        }

        [Test]
        public void Restore_WithoutAState_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _registry.Restore(null));
        }

        [Test]
        public void TryPlace_ABuildingWithAnItemCapacityBonus_RaisesItemCapacity()
        {
            _registry.TryPlace(_silo, new GridCell(0, 0));

            Assert.That(_storage.GetCapacity(_iron), Is.EqualTo(IRON_CAPACITY + SILO_BONUS));
        }

        [Test]
        public void TryPlace_TwoBuildingsWithAnItemCapacityBonus_AddsBothBonuses()
        {
            _registry.TryPlace(_silo, new GridCell(0, 0));
            _registry.TryPlace(_silo, new GridCell(5, 5));

            Assert.That(_storage.GetCapacity(_iron), Is.EqualTo(IRON_CAPACITY + 2 * SILO_BONUS));
        }

        [Test]
        public void TryPlace_ABuildingWithoutABonus_LeavesItemCapacityUnchanged()
        {
            _registry.TryPlace(_twoByTwoBuilding, new GridCell(0, 0));

            Assert.That(_storage.GetCapacity(_iron), Is.EqualTo(IRON_CAPACITY));
        }

        [Test]
        public void TryPlace_RefusedBuildingWithABonus_LeavesItemCapacityUnchanged()
        {
            _registry.TryPlace(_twoByTwoBuilding, new GridCell(0, 0));

            bool wasPlaced = _registry.TryPlace(_silo, new GridCell(1, 1));

            Assert.That(wasPlaced, Is.False);
            Assert.That(_storage.GetCapacity(_iron), Is.EqualTo(IRON_CAPACITY));
        }

        [Test]
        public void Remove_ABuildingWithAnItemCapacityBonus_LowersItemCapacityAgain()
        {
            _registry.TryPlace(_silo, new GridCell(0, 0));
            _registry.TryGetBuildingAt(new GridCell(0, 0), out PlacedBuilding silo);

            _registry.Remove(silo);

            Assert.That(_storage.GetCapacity(_iron), Is.EqualTo(IRON_CAPACITY));
        }

        [Test]
        public void Restore_BuildingsWithAnItemCapacityBonus_AddsTheirBonuses()
        {
            _registry.TryPlace(_silo, new GridCell(0, 0));
            _registry.TryPlace(_silo, new GridCell(5, 5));
            BuildingRegistryState state = _registry.CaptureState();
            BuildingTestColony loadedRegistryColony = CreateColony(STARTING_IRON);
            GlobalStorage loadedStorage = loadedRegistryColony.Storage;
            BuildingRegistry loadedRegistry = loadedRegistryColony.Registry;

            loadedRegistry.Restore(state);

            Assert.That(loadedStorage.GetCapacity(_iron), Is.EqualTo(IRON_CAPACITY + 2 * SILO_BONUS));
        }

        [Test]
        public void Restore_OverStandingBuildingsWithABonus_CountsOnlyTheRestoredOnes()
        {
            _registry.TryPlace(_silo, new GridCell(0, 0));
            _registry.TryPlace(_silo, new GridCell(5, 5));
            BuildingRegistryState state = BuildingTestColony.CreateState(new PlacedBuildingState(_silo, new GridCell(3, 3)));

            _registry.Restore(state);

            Assert.That(_storage.GetCapacity(_iron), Is.EqualTo(IRON_CAPACITY + SILO_BONUS));
        }

        [Test]
        public void Restore_InvalidStateOverABuildingWithABonus_KeepsItsBonus()
        {
            _registry.TryPlace(_silo, new GridCell(0, 0));
            BuildingRegistryState state = BuildingTestColony.CreateState(
                new PlacedBuildingState(_silo, new GridCell(3, 3)),
                new PlacedBuildingState(_silo, new GridCell(3, 3)));

            Assert.Throws<ArgumentException>(() => _registry.Restore(state));
            Assert.That(_storage.GetCapacity(_iron), Is.EqualTo(IRON_CAPACITY + SILO_BONUS));
        }

        [Test]
        public void TryPlace_BuildingUsingAndProducingEnergy_AddsBothToThePowerBalance()
        {
            BuildingDefinition generator = CreateEnergyBuilding();

            _registry.TryPlace(generator, new GridCell(0, 0));

            Assert.That(_power.UsePerSecond, Is.EqualTo(GENERATOR_USE_PER_SECOND));
            Assert.That(_power.ProductionPerSecond, Is.EqualTo(GENERATOR_PRODUCTION_PER_SECOND));
        }

        [Test]
        public void TryPlace_Rejected_LeavesThePowerBalanceUnchanged()
        {
            BuildingDefinition generator = CreateEnergyBuilding();
            _registry.TryPlace(generator, new GridCell(0, 0));

            _registry.TryPlace(generator, new GridCell(1, 1));

            Assert.That(_power.UsePerSecond, Is.EqualTo(GENERATOR_USE_PER_SECOND));
        }

        [Test]
        public void Remove_BuildingUsingAndProducingEnergy_TakesBothOffThePowerBalance()
        {
            BuildingDefinition generator = CreateEnergyBuilding();
            _registry.TryPlace(generator, new GridCell(0, 0));

            _registry.Remove(_registry.PlacedBuildings[0]);

            Assert.That(_power.UsePerSecond, Is.Zero);
            Assert.That(_power.ProductionPerSecond, Is.Zero);
        }

        [Test]
        public void Restore_OverStandingEnergyBuildings_CountsOnlyTheRestoredOnes()
        {
            BuildingDefinition generator = CreateEnergyBuilding();
            _registry.TryPlace(generator, new GridCell(0, 0));
            _registry.TryPlace(generator, new GridCell(5, 5));
            BuildingRegistryState state = BuildingTestColony.CreateState(new PlacedBuildingState(generator, new GridCell(3, 3)));

            _registry.Restore(state);

            Assert.That(_power.UsePerSecond, Is.EqualTo(GENERATOR_USE_PER_SECOND));
        }

        [Test]
        public void Restore_IntoNewRegistry_AddsTheBuildingsToItsPowerBalance()
        {
            BuildingDefinition generator = CreateEnergyBuilding();
            _registry.TryPlace(generator, new GridCell(0, 0));
            BuildingRegistryState state = _registry.CaptureState();
            BuildingTestColony loadedColony = CreateColony(STARTING_IRON);
            PowerSystem loadedPower = loadedColony.Power;
            BuildingRegistry loadedRegistry = loadedColony.Registry;

            loadedRegistry.Restore(state);

            Assert.That(loadedPower.UsePerSecond, Is.EqualTo(GENERATOR_USE_PER_SECOND));
            Assert.That(loadedPower.ProductionPerSecond, Is.EqualTo(GENERATOR_PRODUCTION_PER_SECOND));
        }

        private BuildingDefinition CreateEnergyBuilding()
        {
            BuildingDefinition generator = CreateBuilding("generator", BUILD_COST_IRON);
            generator.SetEnergyForTests(
                energyUsePerSecond: GENERATOR_USE_PER_SECOND,
                energyProductionPerSecond: GENERATOR_PRODUCTION_PER_SECOND);
            return generator;
        }

        private void AssertOnlyTheFirstBuildingStands()
        {
            Assert.That(_registry.PlacedBuildings, Has.Count.EqualTo(1));
            Assert.That(_registry.TryGetBuildingAt(new GridCell(0, 0), out _), Is.True);
            Assert.That(_registry.TryGetBuildingAt(new GridCell(5, 5), out _), Is.False);
            Assert.That(_removedEventCount, Is.EqualTo(0));
        }

        private BuildingDefinition CreateBuilding(string id, int buildCostIron)
        {
            ResourceAmount[] buildCostArray = buildCostIron > 0
                ? new[] { new ResourceAmount(_iron, buildCostIron) }
                : Array.Empty<ResourceAmount>();
            return _tracker.Track(BuildingDefinition.CreateForTests(
                id,
                footprintColumns: 2,
                footprintRows: 2,
                buildCostArray));
        }

        private BuildingTestColony CreateColony(int startingIron)
        {
            ResourceAmount[] capacityArray =
            {
                new ResourceAmount(_iron, IRON_CAPACITY),
                new ResourceAmount(_energy, ENERGY_CAPACITY),
            };
            BuildingTestColony colony = new BuildingTestColony(
                _tracker, capacityArray, _energy, BuildingTestColony.CreatePlainGround());
            colony.Storage.Add(_iron, startingIron);
            colony.Registry.OnBuildingPlaced += CountPlacedEvent;
            colony.Registry.OnBuildingRemoved += CountRemovedEvent;
            return colony;
        }

        private void CountPlacedEvent(PlacedBuilding placedBuilding)
        {
            _placedEventCount++;
        }

        private void CountRemovedEvent(PlacedBuilding removedBuilding)
        {
            _removedEventCount++;
        }
    }
}
