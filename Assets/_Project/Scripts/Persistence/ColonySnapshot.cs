using System;
using Colony.Building;
using Colony.Economy;
using Colony.Population;

namespace Colony.Persistence
{
    /// <summary>
    /// The whole colony at one moment: the time and every module's save state. It holds the
    /// game's own objects, such as building definitions, and knows nothing about files.
    /// </summary>
    public sealed class ColonySnapshot
    {
        public ColonySnapshot(
            long tickCount,
            GlobalStorageState storage,
            BuildingRegistryState buildings,
            PowerSystemState power,
            PopulationState population)
        {
            if (tickCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(tickCount), tickCount, "The tick count cannot be negative.");
            }

            TickCount = tickCount;
            Storage = storage ?? throw new ArgumentNullException(nameof(storage));
            Buildings = buildings ?? throw new ArgumentNullException(nameof(buildings));
            Power = power ?? throw new ArgumentNullException(nameof(power));
            Population = population ?? throw new ArgumentNullException(nameof(population));
        }

        /// <summary>Ticks since the game started; the day and the time of day follow from it.</summary>
        public long TickCount { get; }

        public GlobalStorageState Storage { get; }

        public BuildingRegistryState Buildings { get; }

        public PowerSystemState Power { get; }

        public PopulationState Population { get; }
    }
}
