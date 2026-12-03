using System;
using System.Collections.Generic;
using Colony.Core;

namespace Colony.Economy
{
    /// <summary>
    /// Runs the production queues of every standing factory, one tick at a time (GDD section 9).
    /// Without power the whole of production pauses: no progress, nothing starts and nothing is
    /// delivered, but progress is kept. Queues run in the order they were added, so when
    /// materials run short the oldest factory gets them first.
    /// </summary>
    /// <remarks>
    /// Added to the simulation after <see cref="PowerSystem"/>, so a tick that cuts the power
    /// also stops production in that same tick. Holds no state of its own to save: each
    /// factory's queue is saved with its building.
    /// </remarks>
    public sealed class ProductionSystem : ISimulationSystem
    {
        /// <summary>Fewest slots a queue may have: a factory makes at least one item at a time.</summary>
        public const int MIN_QUEUE_SLOTS = 1;

        private readonly GlobalStorage _storage;
        private readonly PowerSystem _power;
        private readonly double _tickSeconds;
        private readonly List<ProductionQueue> _queueList = new List<ProductionQueue>();

        /// <param name="tickSeconds">
        /// The simulation's tick length (<see cref="SimulationClock.TickSeconds"/>); recipe
        /// durations are turned into whole ticks with it.
        /// </param>
        public ProductionSystem(GlobalStorage storage, PowerSystem power, double tickSeconds)
        {
            if (!(tickSeconds > 0.0) || double.IsInfinity(tickSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(tickSeconds), tickSeconds, "A tick must last a positive time.");
            }

            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _power = power ?? throw new ArgumentNullException(nameof(power));
            _tickSeconds = tickSeconds;
        }

        /// <summary>Whether production is paused because the colony has no power.</summary>
        public bool IsPaused => !_power.IsPowered;

        /// <summary>
        /// Creates an empty queue with the given number of slots. It does not run until it is
        /// added with <see cref="AddQueue"/>.
        /// </summary>
        public ProductionQueue CreateQueue(int slotCount)
        {
            if (slotCount < MIN_QUEUE_SLOTS)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(slotCount), slotCount, $"A queue needs at least {MIN_QUEUE_SLOTS} slot.");
            }

            return new ProductionQueue(slotCount, _tickSeconds);
        }

        /// <summary>Starts running a queue, for example when a factory is placed.</summary>
        public void AddQueue(ProductionQueue queue)
        {
            if (queue == null)
            {
                throw new ArgumentNullException(nameof(queue));
            }

            if (_queueList.Contains(queue))
            {
                throw new ArgumentException("The queue is already running.", nameof(queue));
            }

            _queueList.Add(queue);
        }

        /// <summary>
        /// Stops running a queue, for example when its factory is removed. Its orders and the
        /// items in its slots are dropped with it.
        /// </summary>
        public void RemoveQueue(ProductionQueue queue)
        {
            if (queue == null)
            {
                throw new ArgumentNullException(nameof(queue));
            }

            if (!_queueList.Remove(queue))
            {
                throw new ArgumentException("The queue is not running here.", nameof(queue));
            }
        }

        public void Tick(in TickContext context)
        {
            if (IsPaused)
            {
                return;
            }

            for (int i = 0; i < _queueList.Count; i++)
            {
                _queueList[i].Tick(_storage);
            }
        }
    }
}
