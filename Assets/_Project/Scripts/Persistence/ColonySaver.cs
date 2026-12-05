using System;
using Colony.Building;
using Colony.Core;
using Colony.Economy;
using Colony.Population;

namespace Colony.Persistence
{
    /// <summary>
    /// Takes a snapshot of the whole colony, and puts a snapshot back into it. Loading is all or
    /// nothing: if any part of a snapshot is refused, the colony is put back as it was.
    /// </summary>
    public sealed class ColonySaver
    {
        private readonly Simulation _simulation;
        private readonly BuildingRegistry _registry;
        private readonly GlobalStorage _storage;
        private readonly PowerSystem _power;
        private readonly PopulationSystem _population;

        public ColonySaver(
            Simulation simulation,
            BuildingRegistry registry,
            GlobalStorage storage,
            PowerSystem power,
            PopulationSystem population)
        {
            _simulation = simulation ?? throw new ArgumentNullException(nameof(simulation));
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _power = power ?? throw new ArgumentNullException(nameof(power));
            _population = population ?? throw new ArgumentNullException(nameof(population));
        }

        /// <summary>Copies the colony as it is now.</summary>
        public ColonySnapshot Capture()
        {
            return new ColonySnapshot(
                _simulation.Clock.TickCount,
                _storage.CaptureState(),
                _registry.CaptureState(),
                _power.CaptureState(),
                _population.CaptureState());
        }

        /// <summary>
        /// Replaces the colony with a snapshot. Each module checks its own part; if one refuses
        /// it, the parts already replaced are put back and nothing has changed.
        /// </summary>
        /// <exception cref="SaveFileException">A part of the snapshot was refused; the message says which and why.</exception>
        public void Apply(ColonySnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            ColonySnapshot colonyBeforeLoad = Capture();
            try
            {
                RestoreAll(snapshot);
            }
            catch (ArgumentException exception)
            {
                // The colony before the load was a real, running colony, so it is always valid.
                RestoreAll(colonyBeforeLoad);
                throw new SaveFileException(
                    $"The saved colony cannot be loaded, so the current game was kept: {exception.Message}",
                    exception);
            }
        }

        // Buildings come before storage and power: replacing them changes item capacity and the
        // energy totals, and the saved amounts and power state belong on top of that colony.
        private void RestoreAll(ColonySnapshot snapshot)
        {
            _simulation.Restore(snapshot.TickCount);
            _registry.Restore(snapshot.Buildings);
            _storage.Restore(snapshot.Storage);
            _power.Restore(snapshot.Power);
            _population.Restore(snapshot.Population);
        }
    }
}
