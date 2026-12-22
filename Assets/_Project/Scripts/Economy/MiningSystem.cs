using System;
using System.Collections.Generic;
using Colony.Core;
using Colony.Data;

namespace Colony.Economy
{
    /// <summary>
    /// Runs the mining cycle of every standing drill, one tick at a time (GDD section 9, step 1).
    /// Without power all mining pauses: no progress and nothing is delivered, but progress is
    /// kept. Cycles run in the order they were added, so when storage is nearly full the oldest
    /// drill delivers first.
    /// </summary>
    /// <remarks>
    /// Added to the simulation after <see cref="PowerSystem"/>, so a tick that cuts the power
    /// also stops mining in that same tick, and before <see cref="ProductionSystem"/>, so a
    /// factory can use what was mined in the same tick. Holds no state of its own to save: each
    /// drill's cycle is saved with its building.
    /// </remarks>
    public sealed class MiningSystem : ISimulationSystem
    {
        private readonly GlobalStorage _storage;
        private readonly PowerSystem _power;
        private readonly double _tickSeconds;
        private readonly List<MiningCycle> _cycleList = new List<MiningCycle>();

        /// <param name="tickSeconds">
        /// The simulation's tick length (<see cref="SimulationClock.TickSeconds"/>); cycle times
        /// are turned into whole ticks with it.
        /// </param>
        public MiningSystem(GlobalStorage storage, PowerSystem power, double tickSeconds)
        {
            if (!(tickSeconds > 0.0) || double.IsInfinity(tickSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(tickSeconds), tickSeconds, "A tick must last a positive time.");
            }

            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _power = power ?? throw new ArgumentNullException(nameof(power));
            _tickSeconds = tickSeconds;
        }

        /// <summary>Whether mining is paused because the colony has no power.</summary>
        public bool IsPaused => !_power.IsPowered;

        /// <summary>
        /// Creates a cycle at its start for a drill on the deposit. It does not run until it is
        /// added with <see cref="AddCycle"/>.
        /// </summary>
        public MiningCycle CreateCycle(DepositDefinition deposit)
        {
            RequireMinableDeposit(deposit);
            return new MiningCycle(deposit, _tickSeconds);
        }

        /// <summary>Starts running a cycle, for example when a drill is placed.</summary>
        public void AddCycle(MiningCycle cycle)
        {
            if (cycle == null)
            {
                throw new ArgumentNullException(nameof(cycle));
            }

            if (_cycleList.Contains(cycle))
            {
                throw new ArgumentException("The mining cycle is already running.", nameof(cycle));
            }

            _cycleList.Add(cycle);
        }

        /// <summary>
        /// Stops running a cycle, for example when its drill is removed. Its progress and an
        /// amount waiting for space are dropped with it.
        /// </summary>
        public void RemoveCycle(MiningCycle cycle)
        {
            if (cycle == null)
            {
                throw new ArgumentNullException(nameof(cycle));
            }

            if (!_cycleList.Remove(cycle))
            {
                throw new ArgumentException("The mining cycle is not running here.", nameof(cycle));
            }
        }

        public void Tick(in TickContext context)
        {
            if (IsPaused)
            {
                return;
            }

            for (int i = 0; i < _cycleList.Count; i++)
            {
                _cycleList[i].Tick(_storage);
            }
        }

        private void RequireMinableDeposit(DepositDefinition deposit)
        {
            if (deposit == null)
            {
                throw new ArgumentNullException(nameof(deposit));
            }

            if (deposit.Resource == null)
            {
                throw new ArgumentException($"'{deposit.name}' gives no resource.", nameof(deposit));
            }

            // Asking for the amount checks early that storage holds the resource at all.
            _storage.GetAmount(deposit.Resource);

            if (deposit.AmountPerCycle < DepositDefinition.MIN_AMOUNT_PER_CYCLE)
            {
                throw new ArgumentException(
                    $"'{deposit.name}' gives {deposit.AmountPerCycle} per cycle; it must give at least " +
                    $"{DepositDefinition.MIN_AMOUNT_PER_CYCLE}.",
                    nameof(deposit));
            }

            bool isCycleValid = float.IsFinite(deposit.CycleSeconds) && deposit.CycleSeconds > 0f;
            if (!isCycleValid)
            {
                throw new ArgumentException(
                    $"A cycle of '{deposit.name}' lasts {deposit.CycleSeconds} seconds; it must be a number above 0.",
                    nameof(deposit));
            }
        }
    }
}
