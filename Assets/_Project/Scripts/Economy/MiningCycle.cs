using System;
using Colony.Data;

namespace Colony.Economy
{
    /// <summary>
    /// The repeating work of one mining drill (GDD sections 8 and 9). The cycle counts ticks;
    /// when it has counted as many as the deposit's cycle time asks for, the deposit's amount
    /// goes into storage and the count starts again. When storage has no room for the whole
    /// amount, the finished cycle waits and nothing is lost (decided 2026-12-22).
    /// Created by <see cref="MiningSystem.CreateCycle"/>, ticked by <see cref="MiningSystem"/>.
    /// </summary>
    public sealed class MiningCycle
    {
        /// <summary>Fewest ticks one cycle takes, however short the deposit's cycle time.</summary>
        public const int MIN_CYCLE_TICKS = 1;

        private readonly double _tickSeconds;

        internal MiningCycle(DepositDefinition deposit, double tickSeconds)
        {
            Deposit = deposit;
            _tickSeconds = tickSeconds;
            TicksNeeded = GetCycleTicks();
        }

        /// <summary>The deposit the drill stands on; it names the resource, the amount and the cycle time.</summary>
        public DepositDefinition Deposit { get; }

        /// <summary>Ticks the running cycle has lasted so far. Equal to <see cref="TicksNeeded"/> while it waits for space.</summary>
        public int TicksDone { get; private set; }

        /// <summary>Ticks the running cycle takes in all.</summary>
        public int TicksNeeded { get; private set; }

        private bool IsFinished => TicksDone >= TicksNeeded;

        /// <summary>Copies the progress now, for a saved game.</summary>
        public MiningCycleState CaptureState()
        {
            return new MiningCycleState(TicksDone, TicksNeeded);
        }

        /// <summary>
        /// Puts back saved progress. Throws, changing nothing, when the saved ticks do not make
        /// sense: a cycle of less than one tick, or ticks done below 0 or above the ticks needed.
        /// </summary>
        public void Restore(MiningCycleState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            bool isPossible = state.TicksNeeded >= MIN_CYCLE_TICKS
                && state.TicksDone >= 0
                && state.TicksDone <= state.TicksNeeded;
            if (!isPossible)
            {
                throw new ArgumentException(
                    $"The saved mining cycle has {state.TicksDone} of {state.TicksNeeded} ticks done, " +
                    "which is not possible.",
                    nameof(state));
            }

            TicksDone = state.TicksDone;
            TicksNeeded = state.TicksNeeded;
        }

        // Called only while the colony has power; without power mining pauses. Allocates nothing.
        internal void Tick(GlobalStorage storage)
        {
            if (!IsFinished)
            {
                TicksDone++;
            }

            if (IsFinished)
            {
                DeliverIfItFits(storage);
            }
        }

        // The whole amount or nothing, as with a factory's finished item. The next cycle starts
        // on the tick of the delivery, so no tick is lost between cycles.
        private void DeliverIfItFits(GlobalStorage storage)
        {
            if (storage.GetFreeSpace(Deposit.Resource) < Deposit.AmountPerCycle)
            {
                return;
            }

            storage.Add(Deposit.Resource, Deposit.AmountPerCycle);
            TicksDone = 0;
            TicksNeeded = GetCycleTicks();
        }

        // The deposit's cycle time in whole ticks, rounded to the nearest tick: 5 s is 50 ticks
        // of 0.1 s. A very short cycle still takes one tick.
        private int GetCycleTicks()
        {
            double ticks = Math.Round(Deposit.CycleSeconds / _tickSeconds, MidpointRounding.AwayFromZero);
            return Math.Max(MIN_CYCLE_TICKS, (int)ticks);
        }
    }
}
