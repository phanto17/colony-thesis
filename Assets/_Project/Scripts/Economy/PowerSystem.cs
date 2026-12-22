using System;
using Colony.Core;
using Colony.Data;

namespace Colony.Economy
{
    /// <summary>
    /// The colony's energy balance (GDD section 10), one tick at a time. Standing buildings
    /// produce and use energy every second; the surplus goes into global storage (what does not
    /// fit is lost) and a deficit is taken from it. When storage cannot cover a deficit the whole
    /// colony is unpowered: nothing draws energy, production refills storage, and power returns
    /// once storage holds the restart amount or production alone covers use (decided 2026-12-03).
    /// </summary>
    /// <remarks>
    /// Storage holds whole units, but rates are per second, a tick is a fraction of a second, and
    /// wind gives fractions of a rate. So energy on its way to or from storage is counted in
    /// pieces: one unit is <see cref="PiecesPerEnergyUnit"/> pieces, chosen so that one tick of
    /// any rate at any wind strength is a whole number of pieces. Only whole units move; the rest
    /// waits for the next tick. All of it is integer arithmetic, so nothing is lost to rounding.
    /// </remarks>
    public sealed class PowerSystem : ISimulationSystem
    {
        // Rates are kept in hundredths of a unit per second, so a wind strength in whole
        // percent multiplies them without leaving a fraction.
        private const int HUNDREDTHS_PER_UNIT = 100;
        private const double WHOLE_TICKS_PER_SECOND_TOLERANCE = 1e-6;
        private const int ONE_BUILDING_MORE = 1;
        private const int ONE_BUILDING_FEWER = -1;

        private readonly GlobalStorage _storage;
        private readonly EnergySettings _settings;
        private readonly EventBus _eventBus;
        private readonly GameCalendar _calendar;
        private readonly ResourceDefinition _energyResource;

        // The totals of the standing buildings, in whole units per second. Not saved: they follow
        // from the buildings, which add them back when a saved game is loaded. Production is
        // kept per energy source (index = the EnergySource value), because each source follows
        // its own rule: always, daylight or wind.
        private readonly int[] _productionPerSecondBySource =
            new int[Enum.GetValues(typeof(EnergySource)).Length];
        private int _usePerSecond;

        private long _pendingEnergyPieces;

        /// <param name="calendar">
        /// Tells the time of day. Daylight is read from it whenever it is needed and never
        /// remembered, so it is right at once after a saved game is loaded.
        /// </param>
        /// <param name="tickSeconds">
        /// The simulation's tick length (<see cref="SimulationClock.TickSeconds"/>). One second
        /// must be a whole number of ticks.
        /// </param>
        public PowerSystem(
            GlobalStorage storage,
            EnergySettings settings,
            EventBus eventBus,
            GameCalendar calendar,
            double tickSeconds)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            if (settings.EnergyResource == null)
            {
                throw new ArgumentException("The energy settings name no energy resource.", nameof(settings));
            }

            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
            _calendar = calendar ?? throw new ArgumentNullException(nameof(calendar));
            _settings = settings;
            _energyResource = settings.EnergyResource;

            if (!storage.Holds(_energyResource))
            {
                throw new ArgumentException(
                    $"Global storage does not hold the energy resource '{_energyResource.name}'.", nameof(storage));
            }

            PiecesPerEnergyUnit = (long)HUNDREDTHS_PER_UNIT * GetWholeTicksPerSecond(tickSeconds);
            IsPowered = true;
        }

        /// <summary>
        /// Whether the colony has power. Starts true; false after storage could not cover a deficit.
        /// </summary>
        public bool IsPowered { get; private set; }

        /// <summary>Whole energy units all standing buildings use each second while the colony has power.</summary>
        public int UsePerSecond => _usePerSecond;

        /// <summary>
        /// Energy units all standing buildings produce each second, at the current time of day
        /// and the current wind. May have a fraction, for example 1.5 from a 3-unit turbine
        /// at 50% wind. For display; the balance itself uses whole pieces.
        /// </summary>
        public float ProductionPerSecond => GetProductionHundredthsPerSecond() / (float)HUNDREDTHS_PER_UNIT;

        /// <summary>
        /// Pieces one energy unit is split into: 100 (for whole percent of wind) times the ticks
        /// in one second, so 1000 with 0.1 s ticks. A rate of R hundredths per second is then
        /// exactly R pieces per tick.
        /// </summary>
        public long PiecesPerEnergyUnit { get; }

        /// <summary>Adds a standing building's energy use and production to the totals.</summary>
        public void AddBuilding(BuildingDefinition building)
        {
            RequireBuilding(building);
            ChangeTotals(building, ONE_BUILDING_MORE);
        }

        /// <summary>
        /// Takes a removed building's energy use and production off the totals. Throws when the
        /// building was not added: the totals would go below zero.
        /// </summary>
        public void RemoveBuilding(BuildingDefinition building)
        {
            RequireBuilding(building);
            bool isWithinTotals = building.EnergyUsePerSecond <= _usePerSecond
                && building.EnergyProductionPerSecond <= _productionPerSecondBySource[(int)building.EnergySource];
            if (!isWithinTotals)
            {
                throw new ArgumentException(
                    $"'{building.name}' uses or produces more energy than the totals hold; it was not added.",
                    nameof(building));
            }

            ChangeTotals(building, ONE_BUILDING_FEWER);
        }

        public void Tick(in TickContext context)
        {
            long productionPiecesThisTick = ToPiecesPerTick(GetProductionHundredthsPerSecond());
            long usePiecesThisTick = ToPiecesPerTick((long)_usePerSecond * HUNDREDTHS_PER_UNIT);

            if (!IsPowered && CanPowerReturn(productionPiecesThisTick, usePiecesThisTick))
            {
                ChangePoweredState(true);
            }

            long drawnPiecesThisTick = IsPowered ? usePiecesThisTick : 0;
            _pendingEnergyPieces += productionPiecesThisTick - drawnPiecesThisTick;
            MoveWholeUnits();
        }

        /// <summary>Copies the power state now, for a saved game.</summary>
        public PowerSystemState CaptureState()
        {
            return new PowerSystemState(IsPowered, _pendingEnergyPieces);
        }

        /// <summary>
        /// Puts back a saved power state. Throws, changing nothing, when the saved remainder is a
        /// whole unit or more (the balance never leaves one behind). Announces a change of the
        /// powered state on the event bus.
        /// </summary>
        public void Restore(PowerSystemState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            bool isLessThanOneUnit = state.PendingEnergyPieces > -PiecesPerEnergyUnit
                && state.PendingEnergyPieces < PiecesPerEnergyUnit;
            if (!isLessThanOneUnit)
            {
                throw new ArgumentException(
                    $"The saved energy remainder is {state.PendingEnergyPieces} pieces; it must be less " +
                    $"than one unit ({PiecesPerEnergyUnit} pieces) either way.",
                    nameof(state));
            }

            _pendingEnergyPieces = state.PendingEnergyPieces;
            ChangePoweredState(state.IsPowered);
        }

        private static long GetWholeTicksPerSecond(double tickSeconds)
        {
            TickDuration.RequireValidTickLength(tickSeconds, nameof(tickSeconds));
            double ticksPerSecond = 1.0 / tickSeconds;
            double wholeTicksPerSecond = Math.Round(ticksPerSecond);
            bool isWhole = wholeTicksPerSecond >= 1.0
                && Math.Abs(ticksPerSecond - wholeTicksPerSecond) < WHOLE_TICKS_PER_SECOND_TOLERANCE;
            if (!isWhole)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(tickSeconds),
                    tickSeconds,
                    "One second must be a whole number of ticks, so energy rates split evenly into ticks.");
            }

            return (long)wholeTicksPerSecond;
        }

        // No arithmetic is needed: a unit is split into exactly as many pieces as make a rate of
        // R hundredths per second equal to R pieces per tick (see PiecesPerEnergyUnit).
        private static long ToPiecesPerTick(long hundredthsPerSecond)
        {
            return hundredthsPerSecond;
        }

        private static void RequireBuilding(BuildingDefinition building)
        {
            if (building == null)
            {
                throw new ArgumentNullException(nameof(building));
            }

            if (!Enum.IsDefined(typeof(EnergySource), building.EnergySource))
            {
                throw new ArgumentException(
                    $"'{building.name}' has the unknown energy source {building.EnergySource}.", nameof(building));
            }
        }

        private bool IsDaylightNow()
        {
            double hour = _calendar.DayProgress * EnergySettings.HOURS_PER_DAY;
            return hour >= _settings.SunriseHour && hour < _settings.SunsetHour;
        }

        private long GetProductionHundredthsPerSecond()
        {
            long steadyProductionPerSecond = _productionPerSecondBySource[(int)EnergySource.Steady];
            long solarProductionPerSecond = IsDaylightNow() ? _productionPerSecondBySource[(int)EnergySource.Solar] : 0;
            long windProductionPerSecond = _productionPerSecondBySource[(int)EnergySource.Wind];
            return (steadyProductionPerSecond + solarProductionPerSecond) * HUNDREDTHS_PER_UNIT
                + windProductionPerSecond * _settings.WindStrengthPercent;
        }

        private bool CanPowerReturn(long productionPiecesThisTick, long usePiecesThisTick)
        {
            bool productionCoversUse = productionPiecesThisTick >= usePiecesThisTick;
            bool storageHoldsRestartAmount = _storage.GetAmount(_energyResource) >= _settings.RestartEnergyAmount;
            return productionCoversUse || storageHoldsRestartAmount;
        }

        // Moves the whole units waiting in the pending pieces into or out of storage. A surplus
        // that does not fit in storage is lost. A deficit storage cannot cover takes nothing:
        // the colony loses power and the debt is forgiven.
        private void MoveWholeUnits()
        {
            long wholeUnits = _pendingEnergyPieces / PiecesPerEnergyUnit;
            if (wholeUnits == 0)
            {
                return;
            }

            _pendingEnergyPieces -= wholeUnits * PiecesPerEnergyUnit;
            if (wholeUnits > 0)
            {
                _storage.Add(_energyResource, (int)wholeUnits);
                return;
            }

            int neededUnits = (int)-wholeUnits;
            if (_storage.GetAmount(_energyResource) >= neededUnits)
            {
                _storage.Remove(_energyResource, neededUnits);
                return;
            }

            _pendingEnergyPieces = 0;
            ChangePoweredState(false);
        }

        private void ChangePoweredState(bool isPowered)
        {
            if (IsPowered == isPowered)
            {
                return;
            }

            IsPowered = isPowered;
            _eventBus.Publish(new PowerStateChanged(isPowered));
        }

        private void ChangeTotals(BuildingDefinition building, int buildingCountChange)
        {
            _usePerSecond += building.EnergyUsePerSecond * buildingCountChange;
            _productionPerSecondBySource[(int)building.EnergySource] +=
                building.EnergyProductionPerSecond * buildingCountChange;
        }
    }
}
