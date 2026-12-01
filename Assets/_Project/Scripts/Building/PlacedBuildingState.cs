using Colony.Data;

namespace Colony.Building
{
    /// <summary>
    /// One building in a saved game: what it is and the cell its lowest corner stands on.
    /// The covered cells follow from the definition's footprint.
    /// </summary>
    public readonly struct PlacedBuildingState
    {
        public PlacedBuildingState(BuildingDefinition definition, GridCell origin)
        {
            Definition = definition;
            Origin = origin;
        }

        /// <summary>May be null in a damaged save; <see cref="BuildingRegistry.Restore"/> rejects it.</summary>
        public BuildingDefinition Definition { get; }

        public GridCell Origin { get; }
    }
}
