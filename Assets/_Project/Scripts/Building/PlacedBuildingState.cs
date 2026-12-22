using Colony.Data;
using Colony.Economy;

namespace Colony.Building
{
    /// <summary>
    /// One building in a saved game: what it is, the cell its lowest corner stands on, its level,
    /// for a factory its production queue and for a mining drill its mining cycle. The covered
    /// cells follow from the definition's footprint.
    /// </summary>
    public readonly struct PlacedBuildingState
    {
        public PlacedBuildingState(
            BuildingDefinition definition,
            GridCell origin,
            int level = BuildingDefinition.MIN_LEVEL,
            ProductionQueueState productionQueue = null,
            MiningCycleState miningCycle = null)
        {
            Definition = definition;
            Origin = origin;
            Level = level;
            ProductionQueue = productionQueue;
            MiningCycle = miningCycle;
        }

        /// <summary>May be null in a damaged save; <see cref="BuildingRegistry.Restore"/> rejects it.</summary>
        public BuildingDefinition Definition { get; }

        public GridCell Origin { get; }

        public int Level { get; }

        /// <summary>The factory's queue; null for a building that makes nothing.</summary>
        public ProductionQueueState ProductionQueue { get; }

        /// <summary>The drill's mining cycle; null for a building that stands on no deposit.</summary>
        public MiningCycleState MiningCycle { get; }
    }
}
