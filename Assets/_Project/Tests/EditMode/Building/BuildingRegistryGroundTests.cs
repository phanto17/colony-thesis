using System;
using Colony.Building;
using Colony.Core;
using Colony.Data;
using Colony.Economy;
using NUnit.Framework;

namespace Colony.Tests.Building
{
    /// <summary>
    /// The registry's rules for the ground: no building on an obstacle, and a mining drill
    /// only with every cell on its deposit. The other registry rules are in
    /// <see cref="BuildingRegistryTests"/>.
    /// </summary>
    public sealed class BuildingRegistryGroundTests
    {
        private const int IRON_CAPACITY = 500;
        private const int STARTING_IRON = 100;
        private const int BUILD_COST_IRON = 30;
        private const int TOO_LITTLE_IRON = BUILD_COST_IRON - 1;
        private const int ENERGY_CAPACITY = 100;
        private const int SAVED_CYCLE_TICKS = 10;

        // Ground used by every test (all buildings here cover 2 × 2 cells):
        // iron deposit on columns 2–4, rows 2–4; a deposit of another kind on columns 7–8, rows 7–8;
        // one obstacle cell at column 6, row 2.
        private static readonly GridCell IRON_DEPOSIT_ORIGIN = new GridCell(2, 2);
        private static readonly GridCell HALF_ON_IRON_DEPOSIT = new GridCell(4, 3);
        private static readonly GridCell OTHER_DEPOSIT_ORIGIN = new GridCell(7, 7);
        private static readonly GridCell PLAIN_GROUND = new GridCell(0, 7);
        private static readonly GridCell OBSTACLE_CELL = new GridCell(6, 2);
        private static readonly GridCell OVER_THE_OBSTACLE = new GridCell(5, 1);

        private readonly TestObjectTracker _tracker = new TestObjectTracker();

        private ResourceDefinition _iron;
        private ResourceDefinition _energy;
        private DepositDefinition _ironDeposit;
        private BuildingDefinition _drill;
        private BuildingDefinition _ordinaryBuilding;
        private GroundMap _ground;
        private GlobalStorage _storage;
        private BuildingRegistry _registry;

        [SetUp]
        public void CreateRegistryOnGround()
        {
            _iron = _tracker.Track(ResourceDefinition.CreateForTests("iron", ResourceCategory.Item));
            _energy = _tracker.Track(ResourceDefinition.CreateForTests("energy", ResourceCategory.Energy));
            _ironDeposit = _tracker.Track(DepositDefinition.CreateForTests("iron-deposit", _iron));
            DepositDefinition otherDeposit = _tracker.Track(DepositDefinition.CreateForTests("other-deposit", _iron));

            _drill = CreateBuilding("mining-drill");
            _drill.SetRequiredDepositForTests(_ironDeposit);
            _ordinaryBuilding = CreateBuilding("ordinary-building");

            _ground = BuildingTestColony.CreatePlainGround();
            _ground.AddDeposit(new GridArea(IRON_DEPOSIT_ORIGIN, columnCount: 3, rowCount: 3), _ironDeposit);
            _ground.AddDeposit(new GridArea(OTHER_DEPOSIT_ORIGIN, columnCount: 2, rowCount: 2), otherDeposit);
            _ground.AddObstacle(new GridArea(OBSTACLE_CELL, columnCount: 1, rowCount: 1));

            BuildingTestColony colony = CreateColony(STARTING_IRON);
            _storage = colony.Storage;
            _registry = colony.Registry;
        }

        [TearDown]
        public void DestroyCreatedObjects()
        {
            _tracker.DestroyAll();
        }

        [Test]
        public void CheckPlacement_DrillWhollyOnItsDeposit_ReturnsAllowed()
        {
            Assert.That(_registry.CheckPlacement(_drill, IRON_DEPOSIT_ORIGIN), Is.EqualTo(PlacementResult.Allowed));
        }

        [Test]
        public void TryPlace_DrillWhollyOnItsDeposit_PlacesItAndChargesOnce()
        {
            bool wasPlaced = _registry.TryPlace(_drill, IRON_DEPOSIT_ORIGIN);

            Assert.That(wasPlaced, Is.True);
            Assert.That(_registry.PlacedBuildings, Has.Count.EqualTo(1));
            Assert.That(_storage.GetAmount(_iron), Is.EqualTo(STARTING_IRON - BUILD_COST_IRON));
        }

        [Test]
        public void CheckPlacement_DrillHalfOnItsDeposit_ReturnsNotOnRequiredDeposit()
        {
            PlacementResult result = _registry.CheckPlacement(_drill, HALF_ON_IRON_DEPOSIT);

            Assert.That(result, Is.EqualTo(PlacementResult.NotOnRequiredDeposit));
        }

        [Test]
        public void TryPlace_DrillHalfOnItsDeposit_PlacesNothingAndChargesNothing()
        {
            bool wasPlaced = _registry.TryPlace(_drill, HALF_ON_IRON_DEPOSIT);

            Assert.That(wasPlaced, Is.False);
            Assert.That(_registry.PlacedBuildings, Is.Empty);
            Assert.That(_storage.GetAmount(_iron), Is.EqualTo(STARTING_IRON));
        }

        [Test]
        public void CheckPlacement_DrillOnAnotherKindOfDeposit_ReturnsNotOnRequiredDeposit()
        {
            PlacementResult result = _registry.CheckPlacement(_drill, OTHER_DEPOSIT_ORIGIN);

            Assert.That(result, Is.EqualTo(PlacementResult.NotOnRequiredDeposit));
        }

        [Test]
        public void CheckPlacement_DrillOnPlainGround_ReturnsNotOnRequiredDeposit()
        {
            PlacementResult result = _registry.CheckPlacement(_drill, PLAIN_GROUND);

            Assert.That(result, Is.EqualTo(PlacementResult.NotOnRequiredDeposit));
        }

        [Test]
        public void CheckPlacement_DrillOnItsDepositOverAnotherBuilding_ReturnsOccupied()
        {
            _registry.TryPlace(_ordinaryBuilding, IRON_DEPOSIT_ORIGIN);

            Assert.That(_registry.CheckPlacement(_drill, IRON_DEPOSIT_ORIGIN), Is.EqualTo(PlacementResult.Occupied));
        }

        [Test]
        public void CheckPlacement_DrillOnItsDepositWithStorageShort_ReturnsNotEnoughResources()
        {
            BuildingRegistry registry = CreateColony(TOO_LITTLE_IRON).Registry;

            PlacementResult result = registry.CheckPlacement(_drill, IRON_DEPOSIT_ORIGIN);

            Assert.That(result, Is.EqualTo(PlacementResult.NotEnoughResources));
        }

        [Test]
        public void CheckPlacement_DrillOffItsDepositWithStorageShort_ReportsTheDepositFirst()
        {
            BuildingRegistry registry = CreateColony(TOO_LITTLE_IRON).Registry;

            PlacementResult result = registry.CheckPlacement(_drill, PLAIN_GROUND);

            Assert.That(result, Is.EqualTo(PlacementResult.NotOnRequiredDeposit));
        }

        [Test]
        public void TryPlace_OrdinaryBuildingOnADeposit_PlacesIt()
        {
            bool wasPlaced = _registry.TryPlace(_ordinaryBuilding, HALF_ON_IRON_DEPOSIT);

            Assert.That(wasPlaced, Is.True);
        }

        [Test]
        public void CheckPlacement_OverAnObstacle_ReturnsObstacle()
        {
            PlacementResult result = _registry.CheckPlacement(_ordinaryBuilding, OVER_THE_OBSTACLE);

            Assert.That(result, Is.EqualTo(PlacementResult.Obstacle));
        }

        [Test]
        public void TryPlace_OverAnObstacle_PlacesNothingAndChargesNothing()
        {
            bool wasPlaced = _registry.TryPlace(_ordinaryBuilding, OVER_THE_OBSTACLE);

            Assert.That(wasPlaced, Is.False);
            Assert.That(_registry.PlacedBuildings, Is.Empty);
            Assert.That(_storage.GetAmount(_iron), Is.EqualTo(STARTING_IRON));
        }

        [Test]
        public void Restore_ADrillOnItsDeposit_PutsItBack()
        {
            _registry.Restore(BuildingTestColony.CreateState(CreateSavedDrill(IRON_DEPOSIT_ORIGIN)));

            Assert.That(_registry.PlacedBuildings, Has.Count.EqualTo(1));
        }

        [Test]
        public void Restore_ADrillOffItsDeposit_ThrowsAndChangesNothing()
        {
            _registry.TryPlace(_ordinaryBuilding, PLAIN_GROUND);
            BuildingRegistryState state = BuildingTestColony.CreateState(CreateSavedDrill(HALF_ON_IRON_DEPOSIT));

            Assert.Throws<ArgumentException>(() => _registry.Restore(state));
            AssertOnlyTheBuildingOnPlainGroundStands();
        }

        [Test]
        public void Restore_ABuildingOverAnObstacle_ThrowsAndChangesNothing()
        {
            _registry.TryPlace(_ordinaryBuilding, PLAIN_GROUND);
            BuildingRegistryState state = BuildingTestColony.CreateState(new PlacedBuildingState(_ordinaryBuilding, OVER_THE_OBSTACLE));

            Assert.Throws<ArgumentException>(() => _registry.Restore(state));
            AssertOnlyTheBuildingOnPlainGroundStands();
        }

        // A drill is always saved with its mining cycle; here one that has just started.
        private PlacedBuildingState CreateSavedDrill(GridCell origin)
        {
            return new PlacedBuildingState(
                _drill,
                origin,
                BuildingDefinition.MIN_LEVEL,
                productionQueue: null,
                new MiningCycleState(ticksDone: 0, SAVED_CYCLE_TICKS));
        }

        private void AssertOnlyTheBuildingOnPlainGroundStands()
        {
            Assert.That(_registry.PlacedBuildings, Has.Count.EqualTo(1));
            Assert.That(_registry.TryGetBuildingAt(PLAIN_GROUND, out _), Is.True);
        }

        private BuildingDefinition CreateBuilding(string id)
        {
            return _tracker.Track(BuildingDefinition.CreateForTests(
                id,
                footprintColumns: 2,
                footprintRows: 2,
                new[] { new ResourceAmount(_iron, BUILD_COST_IRON) }));
        }

        // Every colony here stands on the same ground: it does not change once it is filled.
        private BuildingTestColony CreateColony(int startingIron)
        {
            ResourceAmount[] capacityArray =
            {
                new ResourceAmount(_iron, IRON_CAPACITY),
                new ResourceAmount(_energy, ENERGY_CAPACITY),
            };
            BuildingTestColony colony = new BuildingTestColony(_tracker, capacityArray, _energy, _ground);
            colony.Storage.Add(_iron, startingIron);
            return colony;
        }
    }
}
