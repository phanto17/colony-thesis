using System;
using System.Collections.Generic;

namespace Colony.Building
{
    /// <summary>
    /// Every building standing on the grid at one moment: the data a saved game needs to
    /// put them back.
    /// </summary>
    public sealed class BuildingRegistryState
    {
        private readonly PlacedBuildingState[] _placedBuildingArray;

        /// <param name="placedBuildings">Copied, so later changes to the caller's list do not reach the state.</param>
        public BuildingRegistryState(IReadOnlyList<PlacedBuildingState> placedBuildings)
        {
            if (placedBuildings == null)
            {
                throw new ArgumentNullException(nameof(placedBuildings));
            }

            _placedBuildingArray = new PlacedBuildingState[placedBuildings.Count];
            for (int i = 0; i < placedBuildings.Count; i++)
            {
                _placedBuildingArray[i] = placedBuildings[i];
            }
        }

        public IReadOnlyList<PlacedBuildingState> PlacedBuildings => _placedBuildingArray;
    }
}
