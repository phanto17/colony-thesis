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

        /// <param name="placedBuildingStateList">Copied, so later changes to the caller's list do not reach the state.</param>
        public BuildingRegistryState(IReadOnlyList<PlacedBuildingState> placedBuildingStateList)
        {
            if (placedBuildingStateList == null)
            {
                throw new ArgumentNullException(nameof(placedBuildingStateList));
            }

            _placedBuildingArray = new PlacedBuildingState[placedBuildingStateList.Count];
            for (int i = 0; i < placedBuildingStateList.Count; i++)
            {
                _placedBuildingArray[i] = placedBuildingStateList[i];
            }
        }

        public IReadOnlyList<PlacedBuildingState> PlacedBuildings => _placedBuildingArray;
    }
}
