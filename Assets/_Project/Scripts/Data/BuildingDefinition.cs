using System;
using System.Collections.Generic;
using UnityEngine;

namespace Colony.Data
{
    /// <summary>
    /// Describes one type of building: its identity, how many grid cells it covers and what
    /// it costs to build.
    /// </summary>
    [CreateAssetMenu(fileName = "BuildingDefinition", menuName = "Colony/Building Definition")]
    public sealed class BuildingDefinition : ScriptableObject
    {
        /// <summary>Smallest footprint side valid data may hold.</summary>
        public const int MIN_FOOTPRINT_CELLS = 1;

        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [SerializeField, Min(MIN_FOOTPRINT_CELLS)] private int _footprintColumns = MIN_FOOTPRINT_CELLS;
        [SerializeField, Min(MIN_FOOTPRINT_CELLS)] private int _footprintRows = MIN_FOOTPRINT_CELLS;
        [SerializeField] private ResourceAmount[] _buildCostArray = Array.Empty<ResourceAmount>();

        /// <summary>Stable identifier used by save files; never shown to the player.</summary>
        public string Id => _id;

        public string DisplayName => _displayName;

        /// <summary>Number of grid cells the building covers along the X axis.</summary>
        public int FootprintColumns => _footprintColumns;

        /// <summary>Number of grid cells the building covers along the Z axis.</summary>
        public int FootprintRows => _footprintRows;

        /// <summary>Resources taken from storage when the building is placed.</summary>
        public IReadOnlyList<ResourceAmount> BuildCost => _buildCostArray;

        internal static BuildingDefinition CreateForTests(
            string id,
            int footprintColumns,
            int footprintRows,
            ResourceAmount[] buildCostArray = null)
        {
            BuildingDefinition definition = CreateInstance<BuildingDefinition>();
            definition._id = id;
            definition.name = id ?? string.Empty;
            definition._displayName = id;
            definition._footprintColumns = footprintColumns;
            definition._footprintRows = footprintRows;
            definition._buildCostArray = buildCostArray ?? Array.Empty<ResourceAmount>();
            return definition;
        }
    }
}
