using System;
using Colony.Data;
using Colony.Economy;

namespace Colony.Building
{
    /// <summary>
    /// One building standing on the grid: what it is, which cells it covers, its level and,
    /// for a factory, its production queue.
    /// </summary>
    public sealed class PlacedBuilding
    {
        /// <param name="level">From 1 to the definition's max level. Every building starts at 1.</param>
        /// <param name="productionQueue">
        /// Needed when the definition has a production queue, with as many slots as the level
        /// gives; must be null otherwise.
        /// </param>
        public PlacedBuilding(
            BuildingDefinition definition,
            GridArea area,
            int level = BuildingDefinition.MIN_LEVEL,
            ProductionQueue productionQueue = null)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            if (level < BuildingDefinition.MIN_LEVEL || level > definition.MaxLevel)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(level), level, $"'{definition.name}' has levels {BuildingDefinition.MIN_LEVEL} to {definition.MaxLevel}.");
            }

            RequireMatchingQueue(definition, level, productionQueue);
            Area = area;
            Level = level;
            ProductionQueue = productionQueue;
        }

        public BuildingDefinition Definition { get; }

        public GridArea Area { get; }

        /// <summary>1, or 2 after an upgrade. Upgrading does not exist yet, so it is always 1 for now.</summary>
        public int Level { get; }

        /// <summary>The factory's queue of orders, or null for a building that makes nothing.</summary>
        public ProductionQueue ProductionQueue { get; }

        private static void RequireMatchingQueue(BuildingDefinition definition, int level, ProductionQueue productionQueue)
        {
            if (!definition.HasProductionQueue)
            {
                if (productionQueue != null)
                {
                    throw new ArgumentException(
                        $"'{definition.name}' makes nothing, so it cannot have a production queue.",
                        nameof(productionQueue));
                }

                return;
            }

            if (productionQueue == null)
            {
                throw new ArgumentNullException(
                    nameof(productionQueue), $"'{definition.name}' makes items, so it needs a production queue.");
            }

            int slotsAtLevel = definition.GetProductionSlots(level);
            if (productionQueue.Slots.Count != slotsAtLevel)
            {
                throw new ArgumentException(
                    $"'{definition.name}' at level {level} makes {slotsAtLevel} item(s) at once, but the queue " +
                    $"has {productionQueue.Slots.Count} slot(s).",
                    nameof(productionQueue));
            }
        }
    }
}
