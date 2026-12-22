using System;
using System.Collections.Generic;
using Colony.Core;
using Colony.Data;
using Colony.Economy;
using NUnit.Framework;

namespace Colony.Tests.Economy
{
    /// <summary>
    /// The energy balance, run through <see cref="Simulation.Step"/>. With 0.1 s ticks and a
    /// 240 s day, one second is 10 ticks and one game hour is 100 ticks, so sunrise (06:00) is
    /// tick 600 and sunset (18:00) is tick 1800. The game starts at midnight, in the dark.
    /// </summary>
    public sealed class PowerSystemTests
    {
        private const double TICK_SECONDS = 0.1;
        private const double DAY_LENGTH_SECONDS = 240.0;
        private const int TICKS_PER_SECOND = 10;
        private const long SUNRISE_TICK = 600;
        private const long SUNSET_TICK = 1800;
        private const float SUNRISE_HOUR = 6f;
        private const float SUNSET_HOUR = 18f;
        private const int WIND_STRENGTH_PERCENT = 50;
        private const int ENERGY_CAPACITY = 100;
        private const int RESTART_ENERGY_AMOUNT = 20;
        private const long PIECES_PER_ENERGY_UNIT = 1000;

        private readonly TestObjectTracker _tracker = new TestObjectTracker();
        private readonly List<PowerStateChanged> _powerMessageList = new List<PowerStateChanged>();

        private ResourceDefinition _energy;
        private Simulation _simulation;
        private GlobalStorage _storage;
        private PowerSystem _power;

        [SetUp]
        public void CreateColony()
        {
            _energy = _tracker.Track(ResourceDefinition.CreateForTests("energy", ResourceCategory.Energy));
            _simulation = new Simulation(TICK_SECONDS, DAY_LENGTH_SECONDS);
            _simulation.EventBus.Subscribe<PowerStateChanged>(_powerMessageList.Add);
            _storage = new GlobalStorage(new[] { _energy }, CreateStorageSettings(), _simulation.EventBus);
            _power = CreatePowerSystem(CreateEnergySettings());
            _simulation.AddSystem(_power);
        }

        [TearDown]
        public void DestroyCreatedObjects()
        {
            _tracker.DestroyAll();
            _powerMessageList.Clear();
        }

        [Test]
        public void Tick_SteadySurplusForOneSecond_StoresTheRate()
        {
            AddBuilding(production: 3);

            _simulation.Step(TICKS_PER_SECOND);

            Assert.That(StoredEnergy, Is.EqualTo(3));
        }

        [Test]
        public void Tick_SurplusOfHalfAUnit_StoresNothingYet()
        {
            AddBuilding(production: 1);

            _simulation.Step(TICKS_PER_SECOND / 2);

            Assert.That(StoredEnergy, Is.Zero);
        }

        [Test]
        public void Tick_SurplusBeyondCapacity_StopsAtCapacity()
        {
            AddBuilding(production: 50);

            _simulation.Step(3 * TICKS_PER_SECOND);

            Assert.That(StoredEnergy, Is.EqualTo(ENERGY_CAPACITY));
        }

        [Test]
        public void Tick_UseForHalfASecond_TakesNothingYet()
        {
            _storage.Add(_energy, 10);
            AddBuilding(use: 1);

            _simulation.Step(TICKS_PER_SECOND / 2);

            Assert.That(StoredEnergy, Is.EqualTo(10));
        }

        [Test]
        public void Tick_UseForOneSecond_TakesOneUnit()
        {
            _storage.Add(_energy, 10);
            AddBuilding(use: 1);

            _simulation.Step(TICKS_PER_SECOND);

            Assert.That(StoredEnergy, Is.EqualTo(9));
        }

        [Test]
        public void Tick_UseAndProductionEqual_LeavesStorageUnchanged()
        {
            _storage.Add(_energy, 10);
            AddBuilding(use: 2, production: 2);

            _simulation.Step(10 * TICKS_PER_SECOND);

            Assert.That(StoredEnergy, Is.EqualTo(10));
            Assert.That(_power.IsPowered, Is.True);
        }

        [Test]
        public void Tick_AtNight_SolarStoresNothing()
        {
            AddBuilding(production: 10, source: EnergySource.Solar);

            _simulation.Step(10 * TICKS_PER_SECOND);

            Assert.That(StoredEnergy, Is.Zero);
            Assert.That(_power.ProductionPerSecond, Is.Zero);
        }

        [Test]
        public void Tick_JustBeforeSunrise_SolarProducesNothing()
        {
            AddBuilding(production: 10, source: EnergySource.Solar);

            RunTick(SUNRISE_TICK - 1);

            Assert.That(_power.ProductionPerSecond, Is.Zero);
        }

        [Test]
        public void Tick_AtSunrise_SolarProducesItsRate()
        {
            AddBuilding(production: 10, source: EnergySource.Solar);

            RunTick(SUNRISE_TICK);

            Assert.That(_power.ProductionPerSecond, Is.EqualTo(10f));
        }

        [Test]
        public void Tick_JustBeforeSunset_SolarProducesItsRate()
        {
            AddBuilding(production: 10, source: EnergySource.Solar);

            RunTick(SUNSET_TICK - 1);

            Assert.That(_power.ProductionPerSecond, Is.EqualTo(10f));
        }

        [Test]
        public void Tick_AtSunset_SolarProducesNothing()
        {
            AddBuilding(production: 10, source: EnergySource.Solar);

            RunTick(SUNSET_TICK);

            Assert.That(_power.ProductionPerSecond, Is.Zero);
        }

        [Test]
        public void Tick_OneSecondOfDaylight_SolarStoresItsRate()
        {
            AddBuilding(production: 10, source: EnergySource.Solar);
            _simulation.Restore(SUNRISE_TICK - 1);

            _simulation.Step(TICKS_PER_SECOND);

            Assert.That(StoredEnergy, Is.EqualTo(10));
        }

        [Test]
        public void ProductionPerSecond_TurbineAtHalfWind_IsHalfItsRate()
        {
            AddBuilding(production: 3, source: EnergySource.Wind);

            Assert.That(_power.ProductionPerSecond, Is.EqualTo(1.5f));
        }

        [Test]
        public void Tick_TurbineAtHalfWindForTwoSeconds_StoresThreeUnits()
        {
            AddBuilding(production: 3, source: EnergySource.Wind);

            _simulation.Step(TICKS_PER_SECOND);
            int storedAfterOneSecond = StoredEnergy;
            _simulation.Step(TICKS_PER_SECOND);

            Assert.That(storedAfterOneSecond, Is.EqualTo(1));
            Assert.That(StoredEnergy, Is.EqualTo(3));
        }

        [Test]
        public void Tick_TurbineWithNoWind_StoresNothing()
        {
            ReplaceSimulationAndPowerSystem(CreateEnergySettings(windStrengthPercent: 0));
            AddBuilding(production: 3, source: EnergySource.Wind);

            _simulation.Step(10 * TICKS_PER_SECOND);

            Assert.That(StoredEnergy, Is.Zero);
        }

        [Test]
        public void Tick_NightWithNoWind_DrainsStorageAndKeepsPowerWhileItLasts()
        {
            _storage.Add(_energy, 4);
            AddBuilding(production: 10, source: EnergySource.Solar);
            AddBuilding(use: 2);

            _simulation.Step(2 * TICKS_PER_SECOND);

            Assert.That(StoredEnergy, Is.Zero);
            Assert.That(_power.IsPowered, Is.True);
        }

        [Test]
        public void Tick_DeficitStorageCannotCover_UnpowersTheColony()
        {
            _storage.Add(_energy, 4);
            AddBuilding(use: 2);

            // 4 units last 2 s; the next unit is due half a second later.
            _simulation.Step(2 * TICKS_PER_SECOND + TICKS_PER_SECOND / 2);

            Assert.That(_power.IsPowered, Is.False);
            Assert.That(StoredEnergy, Is.Zero);
        }

        [Test]
        public void Tick_Unpowered_DrawsNothingAndProductionRefillsStorage()
        {
            AddBuilding(use: 3, production: 1);
            UnpowerByFirstMissingUnit();

            _simulation.Step(TICKS_PER_SECOND);

            Assert.That(_power.IsPowered, Is.False);
            Assert.That(StoredEnergy, Is.EqualTo(1));
        }

        [Test]
        public void Tick_UnpoweredBelowRestartAmount_StaysUnpowered()
        {
            AddBuilding(use: 3, production: 1);
            UnpowerByFirstMissingUnit();

            _simulation.Step(RESTART_ENERGY_AMOUNT * TICKS_PER_SECOND);

            Assert.That(StoredEnergy, Is.EqualTo(RESTART_ENERGY_AMOUNT));
            Assert.That(_power.IsPowered, Is.False);
        }

        [Test]
        public void Tick_UnpoweredAndStorageHoldsRestartAmount_PowersTheColonyAgain()
        {
            AddBuilding(use: 3, production: 1);
            UnpowerByFirstMissingUnit();
            _simulation.Step(RESTART_ENERGY_AMOUNT * TICKS_PER_SECOND);

            _simulation.Step(1);

            Assert.That(_power.IsPowered, Is.True);
        }

        [Test]
        public void Tick_UnpoweredAndProductionNowCoversUse_PowersTheColonyAtOnce()
        {
            AddBuilding(use: 3, production: 1);
            UnpowerByFirstMissingUnit();
            AddBuilding(production: 2);

            _simulation.Step(1);

            Assert.That(_power.IsPowered, Is.True);
        }

        [Test]
        public void Tick_NoBuildings_StaysPowered()
        {
            _simulation.Step(10 * TICKS_PER_SECOND);

            Assert.That(_power.IsPowered, Is.True);
        }

        [Test]
        public void Tick_PowerLostAndRegained_PublishesEachChangeOnce()
        {
            AddBuilding(use: 3, production: 1);
            UnpowerByFirstMissingUnit();
            _simulation.Step(RESTART_ENERGY_AMOUNT * TICKS_PER_SECOND + 1);

            Assert.That(_powerMessageList, Has.Count.EqualTo(2));
            Assert.That(_powerMessageList[0].IsPowered, Is.False);
            Assert.That(_powerMessageList[1].IsPowered, Is.True);
        }

        [Test]
        public void AddBuilding_UseAndProduction_AddsToTheTotals()
        {
            AddBuilding(use: 2, production: 5);
            AddBuilding(use: 1);

            Assert.That(_power.UsePerSecond, Is.EqualTo(3));
            Assert.That(_power.ProductionPerSecond, Is.EqualTo(5f));
        }

        [Test]
        public void RemoveBuilding_AddedEarlier_TakesItOffTheTotals()
        {
            BuildingDefinition building = AddBuilding(use: 2, production: 5);

            _power.RemoveBuilding(building);

            Assert.That(_power.UsePerSecond, Is.Zero);
            Assert.That(_power.ProductionPerSecond, Is.Zero);
        }

        [Test]
        public void RemoveBuilding_NeverAdded_ThrowsAndChangesNothing()
        {
            AddBuilding(production: 2, source: EnergySource.Wind);
            BuildingDefinition steadyBuilding = CreateBuilding(use: 0, production: 2, EnergySource.Steady);

            Assert.Throws<ArgumentException>(() => _power.RemoveBuilding(steadyBuilding));
            Assert.That(_power.ProductionPerSecond, Is.EqualTo(1f));
        }

        [Test]
        public void ProductionPerSecond_TimeRestoredFromNightToDaylight_CountsSolarBeforeTheNextTick()
        {
            const int SOLAR_PRODUCTION_PER_SECOND = 2;
            AddBuilding(production: SOLAR_PRODUCTION_PER_SECOND, source: EnergySource.Solar);
            _simulation.Step(1);

            _simulation.Restore(SUNRISE_TICK);

            Assert.That(_power.ProductionPerSecond, Is.EqualTo((float)SOLAR_PRODUCTION_PER_SECOND));
        }

        [Test]
        public void ProductionPerSecond_TimeRestoredFromDaylightToNight_CountsNoSolarBeforeTheNextTick()
        {
            AddBuilding(production: 2, source: EnergySource.Solar);
            RunTick(SUNRISE_TICK);

            _simulation.Restore(SUNSET_TICK);

            Assert.That(_power.ProductionPerSecond, Is.Zero);
        }

        [Test]
        public void AddBuilding_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _power.AddBuilding(null));
        }

        [Test]
        public void RemoveBuilding_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _power.RemoveBuilding(null));
        }

        [Test]
        public void AddBuilding_WithAnUnknownEnergySource_Throws()
        {
            const EnergySource UNKNOWN_ENERGY_SOURCE = (EnergySource)99;
            BuildingDefinition building = CreateBuilding(use: 0, production: 1, UNKNOWN_ENERGY_SOURCE);

            Assert.Throws<ArgumentException>(() => _power.AddBuilding(building));
        }

        [Test]
        public void Constructor_TenTicksPerSecond_SplitsAUnitIntoAThousandPieces()
        {
            Assert.That(_power.PiecesPerEnergyUnit, Is.EqualTo(PIECES_PER_ENERGY_UNIT));
        }

        [Test]
        public void Constructor_NewColony_HasPower()
        {
            Assert.That(_power.IsPowered, Is.True);
        }

        [Test]
        public void Constructor_WithoutStorage_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => new PowerSystem(
                    null, CreateEnergySettings(), _simulation.EventBus, _simulation.Calendar, TICK_SECONDS));
        }

        [Test]
        public void Constructor_WithoutSettings_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => new PowerSystem(_storage, null, _simulation.EventBus, _simulation.Calendar, TICK_SECONDS));
        }

        [Test]
        public void Constructor_WithoutAnEventBus_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => new PowerSystem(_storage, CreateEnergySettings(), null, _simulation.Calendar, TICK_SECONDS));
        }

        [Test]
        public void Constructor_WithoutACalendar_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => new PowerSystem(_storage, CreateEnergySettings(), _simulation.EventBus, null, TICK_SECONDS));
        }

        [Test]
        public void Constructor_SettingsWithoutEnergyResource_Throws()
        {
            EnergySettings settings = _tracker.Track(EnergySettings.CreateForTests(
                null, SUNRISE_HOUR, SUNSET_HOUR, WIND_STRENGTH_PERCENT, RESTART_ENERGY_AMOUNT));

            Assert.Throws<ArgumentException>(() => CreatePowerSystem(settings));
        }

        [Test]
        public void Constructor_EnergyResourceNotInStorage_Throws()
        {
            ResourceDefinition otherEnergy = _tracker.Track(ResourceDefinition.CreateForTests("other", ResourceCategory.Energy));
            EnergySettings settings = _tracker.Track(EnergySettings.CreateForTests(
                otherEnergy, SUNRISE_HOUR, SUNSET_HOUR, WIND_STRENGTH_PERCENT, RESTART_ENERGY_AMOUNT));

            Assert.Throws<ArgumentException>(() => CreatePowerSystem(settings));
        }

        [TestCase(0.0)]
        [TestCase(-0.1)]
        [TestCase(0.3)]
        [TestCase(2.0)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void Constructor_SecondNotAWholeNumberOfTicks_Throws(double tickSeconds)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new PowerSystem(
                    _storage, CreateEnergySettings(), _simulation.EventBus, _simulation.Calendar, tickSeconds));
        }

        [Test]
        public void Constructor_QuarterSecondTicks_SplitsAUnitIntoFourHundredPieces()
        {
            const double QUARTER_SECOND_TICK_SECONDS = 0.25;
            const long PIECES_PER_UNIT_AT_FOUR_TICKS_PER_SECOND = 400;

            PowerSystem power = new PowerSystem(
                _storage,
                CreateEnergySettings(),
                _simulation.EventBus,
                _simulation.Calendar,
                QUARTER_SECOND_TICK_SECONDS);

            Assert.That(power.PiecesPerEnergyUnit, Is.EqualTo(PIECES_PER_UNIT_AT_FOUR_TICKS_PER_SECOND));
        }

        [Test]
        public void CaptureState_ThenRestoreIntoNewSystem_KeepsTheRemainder()
        {
            // One unit per second is a tenth of a unit, 100 pieces, per tick.
            const int TICKS_BEFORE_THE_SAVE = 3;
            const long PIECES_AFTER_THREE_TICKS = 300;
            AddBuilding(production: 1);
            _simulation.Step(TICKS_BEFORE_THE_SAVE);
            PowerSystemState state = _power.CaptureState();
            PowerSystem restoredPower = ReplaceSimulationAndPowerSystem(CreateEnergySettings());
            AddBuilding(production: 1);

            restoredPower.Restore(state);
            _simulation.Step(TICKS_PER_SECOND - TICKS_BEFORE_THE_SAVE);

            Assert.That(state.PendingEnergyPieces, Is.EqualTo(PIECES_AFTER_THREE_TICKS));
            Assert.That(StoredEnergy, Is.EqualTo(1));
        }

        [Test]
        public void Restore_Unpowered_SetsItAndPublishesTheChange()
        {
            _power.Restore(new PowerSystemState(isPowered: false, pendingEnergyPieces: 0));

            Assert.That(_power.IsPowered, Is.False);
            Assert.That(_powerMessageList, Has.Count.EqualTo(1));
        }

        [Test]
        public void Restore_SameState_PublishesNothing()
        {
            _power.Restore(new PowerSystemState(isPowered: true, pendingEnergyPieces: 0));

            Assert.That(_powerMessageList, Is.Empty);
        }

        [TestCase(PIECES_PER_ENERGY_UNIT - 1)]
        [TestCase(-(PIECES_PER_ENERGY_UNIT - 1))]
        public void Restore_RemainderJustUnderOneUnit_IsAccepted(long pendingEnergyPieces)
        {
            _power.Restore(new PowerSystemState(isPowered: true, pendingEnergyPieces));

            Assert.That(_power.CaptureState().PendingEnergyPieces, Is.EqualTo(pendingEnergyPieces));
        }

        [TestCase(PIECES_PER_ENERGY_UNIT)]
        [TestCase(-PIECES_PER_ENERGY_UNIT)]
        [TestCase(long.MinValue)]
        public void Restore_RemainderOfAWholeUnitOrMore_ThrowsAndChangesNothing(long pendingEnergyPieces)
        {
            Assert.Throws<ArgumentException>(
                () => _power.Restore(new PowerSystemState(isPowered: false, pendingEnergyPieces)));
            Assert.That(_power.IsPowered, Is.True);
            Assert.That(_power.CaptureState().PendingEnergyPieces, Is.Zero);
        }

        [Test]
        public void Restore_NullState_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _power.Restore(null));
        }

        private int StoredEnergy => _storage.GetAmount(_energy);

        // With no energy stored, a colony using 3/s and producing 1/s owes its first whole unit
        // after half a second and loses power then.
        private void UnpowerByFirstMissingUnit()
        {
            _simulation.Step(TICKS_PER_SECOND / 2);
            Assert.That(_power.IsPowered, Is.False, "Setup: the colony should have lost power.");
        }

        // Runs exactly one tick: the one with the given number.
        private void RunTick(long tickNumber)
        {
            _simulation.Restore(tickNumber - 1);
            _simulation.Step(1);
        }

        private BuildingDefinition AddBuilding(
            int use = 0,
            int production = 0,
            EnergySource source = EnergySource.Steady)
        {
            BuildingDefinition building = CreateBuilding(use, production, source);
            _power.AddBuilding(building);
            return building;
        }

        private BuildingDefinition CreateBuilding(int use, int production, EnergySource source)
        {
            BuildingDefinition building = _tracker.Track(BuildingDefinition.CreateForTests("building", 1, 1));
            building.SetEnergyForTests(energyUsePerSecond: use, energyProductionPerSecond: production);
            building.SetEnergySourceForTests(source);
            return building;
        }

        // On the same storage, so what the first power system stored is still there.
        private PowerSystem ReplaceSimulationAndPowerSystem(EnergySettings settings)
        {
            _simulation = new Simulation(TICK_SECONDS, DAY_LENGTH_SECONDS);
            _power = CreatePowerSystem(settings);
            _simulation.AddSystem(_power);
            return _power;
        }

        private PowerSystem CreatePowerSystem(EnergySettings settings)
        {
            return new PowerSystem(_storage, settings, _simulation.EventBus, _simulation.Calendar, TICK_SECONDS);
        }

        private EnergySettings CreateEnergySettings(int windStrengthPercent = WIND_STRENGTH_PERCENT)
        {
            return _tracker.Track(EnergySettings.CreateForTests(
                _energy,
                SUNRISE_HOUR,
                SUNSET_HOUR,
                windStrengthPercent,
                RESTART_ENERGY_AMOUNT));
        }

        private StorageSettings CreateStorageSettings()
        {
            return _tracker.Track(StorageSettings.CreateForTests(new[] { new ResourceAmount(_energy, ENERGY_CAPACITY) }));
        }
    }
}
