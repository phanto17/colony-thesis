using System;
using Colony.Data;
using Colony.Economy;

namespace Colony.Building
{
    /// <summary>
    /// One building standing on the grid: what it is, which cells it covers, its level, for a
    /// factory its production queue and for a mining drill its mining cycle.
    /// </summary>
    public sealed class PlacedBuilding
    {
        /// <param name="level">From 1 to the definition's max level. Every building starts at 1.</param>
        /// <param name="productionQueue">
        /// Needed when the definition has a production queue, with as many slots as the level
        /// gives; must be null otherwise.
        /// </param>
        /// <param name="miningCycle">
        /// Needed when the definition requires a deposit, and it must be a cycle for that deposit;
        /// must be null otherwise.
        /// </param>
        public PlacedBuilding(
            BuildingDefinition definition,
            GridArea area,
            int level = BuildingDefinition.MIN_LEVEL,
            ProductionQueue productionQueue = null,
            MiningCycle miningCycle = null)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            if (level < BuildingDefinition.MIN_LEVEL || level > definition.MaxLevel)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(level), level, $"'{definition.name}' has levels {BuildingDefinition.MIN_LEVEL} to {definition.MaxLevel}.");
            }

            RequireMatchingQueue(definition, level, productionQueue);
            RequireMatchingMiningCycle(definition, miningCycle);
            Area = area;
            Level = level;
            ProductionQueue = productionQueue;
            MiningCycle = miningCycle;
        }

        public BuildingDefinition Definition { get; }

        public GridArea Area { get; }

        /// <summary>1, or 2 after an upgrade. Placing gives level 1; only a loaded game can hold level 2 until upgrading exists.</summary>
        public int Level { get; }

        /// <summary>The factory's queue of orders, or null for a building that makes nothing.</summary>
        public ProductionQueue ProductionQueue { get; }

        /// <summary>The drill's extraction of its deposit, or null for a building that stands on no deposit.</summary>
        public MiningCycle MiningCycle { get; }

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

        private static void RequireMatchingMiningCycle(BuildingDefinition definition, MiningCycle miningCycle)
        {
            DepositDefinition requiredDeposit = definition.RequiredDeposit;
            if (requiredDeposit == null)
            {
                if (miningCycle != null)
                {
                    throw new ArgumentException(
                        $"'{definition.name}' stands on no deposit, so it cannot have a mining cycle.",
                        nameof(miningCycle));
                }

                return;
            }

            if (miningCycle == null)
            {
                throw new ArgumentNullException(
                    nameof(miningCycle), $"'{definition.name}' extracts a deposit, so it needs a mining cycle.");
            }

            if (miningCycle.Deposit != requiredDeposit)
            {
                throw new ArgumentException(
                    $"'{definition.name}' extracts '{requiredDeposit.name}', but the mining cycle is for " +
                    $"'{miningCycle.Deposit.name}'.",
                    nameof(miningCycle));
            }
        }
    }
}
