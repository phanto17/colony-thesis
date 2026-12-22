using System;
using System.Collections.Generic;
using Colony.Building;
using Colony.Core;
using Colony.Data;
using Colony.Economy;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace Colony.Tests.Building
{
    /// <summary>
    /// Mining drills in the building registry: each gets a mining cycle for its deposit, the
    /// cycle runs while the drill stands, and its progress is saved with the drill.
    /// The iron deposit gives 1 Iron every 5 s, which is 50 ticks.
    /// </summary>
    public sealed class BuildingRegistryMiningTests
    {
        private const int GRID_SIZE_CELLS = 10;
        private const int DEPOSIT_SIZE_CELLS = 4;
        private const int DRILL_SIZE_CELLS = 2;
        private const int STORAGE_CAPACITY = 100;
        private const int STARTING_IRON = 20;
        private const int DRILL_COST_IRON = 5;
        private const int IRON_PER_CYCLE = 1;
        private const float CYCLE_SECONDS = 5f;
        private const int CYCLE_TICKS = 50;
        private const double DAY_LENGTH_SECONDS = 240.0;
        private const float SUNRISE_HOUR = 6f;
        private const float SUNSET_HOUR = 18f;
        private const int NO_WIND_PERCENT = 0;
        private const int RESTART_ENERGY_AMOUNT = 1;

        // The iron deposit covers columns 0–3, rows 0–3, so two drills fit on it.
        private static readonly GridCell DEPOSIT_ORIGIN = new GridCell(0, 0);
        private static readonly GridCell DRILL_CELL = new GridCell(0, 0);
        private static readonly GridCell HOUSE_CELL = new GridCell(6, 6);

        private readonly List<Object> _createdObjectList = new List<Object>();

        private ResourceDefinition _iron;
        private DepositDefinition _ironDeposit;
        private BuildingDefinition _drill;
        private BuildingDefinition _house;
        private Simulation _simulation;
        private GlobalStorage _storage;
        private MiningSystem _mining;
        private BuildingRegistry _registry;

        [SetUp]
        public void CreateColony()
        {
            _iron = Track(ResourceDefinition.CreateForTests("iron", ResourceCategory.Item));
            ResourceDefinition energy = Track(ResourceDefinition.CreateForTests("energy", ResourceCategory.Energy));
            _ironDeposit = Track(DepositDefinition.CreateForTests("iron-deposit", _iron, IRON_PER_CYCLE, CYCLE_SECONDS));
            _drill = CreateDrill("mining-drill", DRILL_COST_IRON);
            _house = Track(BuildingDefinition.CreateForTests("house", footprintColumns: 1, footprintRows: 1));

            _simulation = new Simulation(Simulation.DEFAULT_TICK_SECONDS, DAY_LENGTH_SECONDS);
            StorageSettings storageSettings = Track(StorageSettings.CreateForTests(new[]
            {
                new ResourceAmount(_iron, STORAGE_CAPACITY),
                new ResourceAmount(energy, STORAGE_CAPACITY),
            }));
            _storage = new GlobalStorage(new[] { _iron, energy }, storageSettings, _simulation.EventBus);
            _storage.Add(_iron, STARTING_IRON);
            EnergySettings energySettings = Track(EnergySettings.CreateForTests(
                energy, SUNRISE_HOUR, SUNSET_HOUR, NO_WIND_PERCENT, RESTART_ENERGY_AMOUNT));
            PowerSystem power = new PowerSystem(_storage, energySettings, _simulation.EventBus, Simulation.DEFAULT_TICK_SECONDS);
            _mining = new MiningSystem(_storage, power, Simulation.DEFAULT_TICK_SECONDS);
            ProductionSystem production = new ProductionSystem(_storage, power, Simulation.DEFAULT_TICK_SECONDS);
            _simulation.AddSystem(power);
            _simulation.AddSystem(_mining);
            _simulation.AddSystem(production);

            GroundMap ground = new GroundMap(GRID_SIZE_CELLS, GRID_SIZE_CELLS);
            ground.AddDeposit(new GridArea(DEPOSIT_ORIGIN, DEPOSIT_SIZE_CELLS, DEPOSIT_SIZE_CELLS), _ironDeposit);
            _registry = new BuildingRegistry(new BuildGrid(ground), _storage, power, production, _mining);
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

        private int StoredIron => _storage.GetAmount(_iron);

        // Placing and removing

        [Test]
        public void TryPlace_Drill_GivesItAMiningCycleAtItsStart()
        {
            PlacedBuilding drill = PlaceDrill();

            Assert.That(drill.MiningCycle, Is.Not.Null);
            Assert.That(drill.MiningCycle.Deposit, Is.SameAs(_ironDeposit));
            Assert.That(drill.MiningCycle.TicksDone, Is.Zero);
        }

        [Test]
        public void TryPlace_BuildingOnNoDeposit_HasNoMiningCycle()
        {
            _registry.TryPlace(_house, HOUSE_CELL);

            Assert.That(_registry.PlacedBuildings[0].MiningCycle, Is.Null);
        }

        [Test]
        public void TryPlace_Drill_ExtractsItsDeposit()
        {
            PlaceDrill();
            int ironAfterPlacing = StoredIron;

            _simulation.Step(CYCLE_TICKS);

            Assert.That(StoredIron, Is.EqualTo(ironAfterPlacing + IRON_PER_CYCLE));
        }

        [Test]
        public void TryPlace_DrillThatCostsTooMuch_StartsNoMining()
        {
            BuildingDefinition expensiveDrill = CreateDrill("expensive-drill", STARTING_IRON + 1);

            bool wasPlaced = _registry.TryPlace(expensiveDrill, DRILL_CELL);
            _simulation.Step(CYCLE_TICKS);

            Assert.That(wasPlaced, Is.False);
            Assert.That(StoredIron, Is.EqualTo(STARTING_IRON));
        }

        [Test]
        public void Remove_Drill_StopsItsMining()
        {
            PlacedBuilding drill = PlaceDrill();
            _simulation.Step(1);
            int ironBeforeRemoving = StoredIron;

            _registry.Remove(drill);
            _simulation.Step(CYCLE_TICKS);

            Assert.That(StoredIron, Is.EqualTo(ironBeforeRemoving));
        }

        // Saving

        [Test]
        public void CaptureState_Drill_SavesItsProgress()
        {
            const int TICKS_RUN = 20;
            PlaceDrill();
            _simulation.Step(TICKS_RUN);

            PlacedBuildingState savedDrill = _registry.CaptureState().PlacedBuildings[0];

            Assert.That(savedDrill.Mining.TicksDone, Is.EqualTo(TICKS_RUN));
            Assert.That(savedDrill.Mining.TicksNeeded, Is.EqualTo(CYCLE_TICKS));
        }

        [Test]
        public void CaptureState_BuildingOnNoDeposit_SavesNoMiningCycle()
        {
            _registry.TryPlace(_house, HOUSE_CELL);

            Assert.That(_registry.CaptureState().PlacedBuildings[0].Mining, Is.Null);
        }

        [Test]
        public void Restore_SavedDrill_PutsBackItsProgressAndItRuns()
        {
            const int TICKS_BEFORE_SAVING = 30;
            PlacedBuilding drill = PlaceDrill();
            _simulation.Step(TICKS_BEFORE_SAVING);
            BuildingRegistryState savedState = _registry.CaptureState();
            int ironWhenSaved = StoredIron;

            _registry.Restore(savedState);
            _simulation.Step(CYCLE_TICKS - TICKS_BEFORE_SAVING);

            Assert.That(_registry.PlacedBuildings[0], Is.Not.SameAs(drill));
            Assert.That(StoredIron, Is.EqualTo(ironWhenSaved + IRON_PER_CYCLE));
        }

        [Test]
        public void Restore_ReplacedDrill_ItsOldCycleNoLongerRuns()
        {
            PlaceDrill();
            _simulation.Step(1);
            int ironBeforeRestoring = StoredIron;

            _registry.Restore(CreateState());
            _simulation.Step(CYCLE_TICKS);

            Assert.That(StoredIron, Is.EqualTo(ironBeforeRestoring));
        }

        [Test]
        public void Restore_DrillWithoutASavedMiningCycle_ThrowsAndChangesNothing()
        {
            _registry.TryPlace(_house, HOUSE_CELL);
            BuildingRegistryState state = CreateState(new PlacedBuildingState(_drill, DRILL_CELL));

            Assert.Throws<ArgumentException>(() => _registry.Restore(state));
            AssertOnlyTheHouseStands();
        }

        [Test]
        public void Restore_BuildingOnNoDepositWithASavedMiningCycle_Throws()
        {
            BuildingRegistryState state = CreateState(new PlacedBuildingState(
                _house,
                HOUSE_CELL,
                BuildingDefinition.MIN_LEVEL,
                production: null,
                new MiningCycleState(ticksDone: 0, CYCLE_TICKS)));

            Assert.Throws<ArgumentException>(() => _registry.Restore(state));
        }

        [Test]
        public void Restore_DrillWithProgressThatIsNotPossible_ThrowsAndChangesNothing()
        {
            _registry.TryPlace(_house, HOUSE_CELL);
            BuildingRegistryState state = CreateState(new PlacedBuildingState(
                _drill,
                DRILL_CELL,
                BuildingDefinition.MIN_LEVEL,
                production: null,
                new MiningCycleState(CYCLE_TICKS + 1, CYCLE_TICKS)));

            ArgumentException exception = Assert.Throws<ArgumentException>(() => _registry.Restore(state));
            Assert.That(exception.Message, Does.Contain("Saved building 1 ('mining-drill')"));
            AssertOnlyTheHouseStands();
        }

        // A placed building on its own

        [Test]
        public void PlacedBuilding_DrillWithoutAMiningCycle_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new PlacedBuilding(_drill, CreateDrillArea()));
        }

        [Test]
        public void PlacedBuilding_DrillWithACycleForAnotherDeposit_Throws()
        {
            DepositDefinition otherDeposit = Track(
                DepositDefinition.CreateForTests("other-deposit", _iron, IRON_PER_CYCLE, CYCLE_SECONDS));
            MiningCycle otherCycle = _mining.CreateCycle(otherDeposit);

            Assert.Throws<ArgumentException>(() => new PlacedBuilding(
                _drill, CreateDrillArea(), BuildingDefinition.MIN_LEVEL, productionQueue: null, otherCycle));
        }

        [Test]
        public void PlacedBuilding_BuildingOnNoDepositWithAMiningCycle_Throws()
        {
            MiningCycle cycle = _mining.CreateCycle(_ironDeposit);

            Assert.Throws<ArgumentException>(() => new PlacedBuilding(
                _house, new GridArea(HOUSE_CELL, 1, 1), BuildingDefinition.MIN_LEVEL, productionQueue: null, cycle));
        }

        private static BuildingRegistryState CreateState(params PlacedBuildingState[] entryArray)
        {
            return new BuildingRegistryState(entryArray);
        }

        private static GridArea CreateDrillArea()
        {
            return new GridArea(DRILL_CELL, DRILL_SIZE_CELLS, DRILL_SIZE_CELLS);
        }

        private BuildingDefinition CreateDrill(string id, int costIron)
        {
            BuildingDefinition drill = Track(BuildingDefinition.CreateForTests(
                id,
                DRILL_SIZE_CELLS,
                DRILL_SIZE_CELLS,
                new[] { new ResourceAmount(_iron, costIron) }));
            drill.SetRequiredDepositForTests(_ironDeposit);
            return drill;
        }

        private PlacedBuilding PlaceDrill()
        {
            Assert.That(_registry.TryPlace(_drill, DRILL_CELL), Is.True);
            return _registry.PlacedBuildings[_registry.PlacedBuildings.Count - 1];
        }

        private void AssertOnlyTheHouseStands()
        {
            Assert.That(_registry.PlacedBuildings, Has.Count.EqualTo(1));
            Assert.That(_registry.PlacedBuildings[0].Definition, Is.SameAs(_house));
        }

        private T Track<T>(T createdObject) where T : Object
        {
            _createdObjectList.Add(createdObject);
            return createdObject;
        }
    }
}
