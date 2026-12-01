using System;
using System.Collections.Generic;
using UnityEngine;

namespace Colony.Data
{
    /// <summary>
    /// The list of every resource and building in the game, and the check that this data
    /// is complete and consistent before the game starts.
    /// </summary>
    [CreateAssetMenu(fileName = "GameDatabase", menuName = "Colony/Game Database")]
    public sealed class GameDatabase : ScriptableObject
    {
        private const string RESOURCE_LABEL = "Resource";
        private const string BUILDING_LABEL = "Building";

        [SerializeField] private ResourceDefinition[] _resourceArray = Array.Empty<ResourceDefinition>();
        [SerializeField] private BuildingDefinition[] _buildingArray = Array.Empty<BuildingDefinition>();

        public IReadOnlyList<ResourceDefinition> Resources => _resourceArray;

        /// <summary>Every building the player can place, in the order the keys pick them.</summary>
        public IReadOnlyList<BuildingDefinition> Buildings => _buildingArray;

        /// <summary>
        /// Checks the data and describes every problem found, one sentence each. An empty
        /// list means the data is valid. Changes nothing.
        /// </summary>
        public IReadOnlyList<string> Validate()
        {
            List<string> problemList = new List<string>();
            ValidateResources(problemList);
            ValidateBuildings(problemList);
            return problemList;
        }

        internal static GameDatabase CreateForTests(
            ResourceDefinition[] resourceArray,
            BuildingDefinition[] buildingArray)
        {
            GameDatabase database = CreateInstance<GameDatabase>();
            database._resourceArray = resourceArray;
            database._buildingArray = buildingArray;
            return database;
        }

        private static void ValidateIdentity(
            string label,
            string assetName,
            string id,
            string displayName,
            HashSet<string> seenIdSet,
            List<string> problemList)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                problemList.Add($"{label} '{assetName}': the id is empty.");
            }
            else if (!seenIdSet.Add(id))
            {
                problemList.Add($"{label} '{assetName}': the id '{id}' is used more than once.");
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                problemList.Add($"{label} '{assetName}': the display name is empty.");
            }
        }

        private static void ValidateFootprint(BuildingDefinition building, List<string> problemList)
        {
            if (building.FootprintColumns < BuildingDefinition.MIN_FOOTPRINT_CELLS
                || building.FootprintRows < BuildingDefinition.MIN_FOOTPRINT_CELLS)
            {
                problemList.Add(
                    $"{BUILDING_LABEL} '{building.name}': the footprint is " +
                    $"{building.FootprintColumns} x {building.FootprintRows} cells; each side must " +
                    $"be at least {BuildingDefinition.MIN_FOOTPRINT_CELLS}.");
            }
        }

        private static string DescribeEmptySlot(string label, int index)
        {
            return $"{label} list: entry {index + 1} is empty.";
        }

        private void ValidateResources(List<string> problemList)
        {
            HashSet<string> seenIdSet = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < _resourceArray.Length; i++)
            {
                ResourceDefinition resource = _resourceArray[i];
                if (resource == null)
                {
                    problemList.Add(DescribeEmptySlot(RESOURCE_LABEL, i));
                    continue;
                }

                ValidateIdentity(
                    RESOURCE_LABEL, resource.name, resource.Id, resource.DisplayName, seenIdSet, problemList);
            }
        }

        private void ValidateBuildings(List<string> problemList)
        {
            HashSet<string> seenIdSet = new HashSet<string>(StringComparer.Ordinal);
            HashSet<ResourceDefinition> knownResourceSet = new HashSet<ResourceDefinition>(_resourceArray);
            for (int i = 0; i < _buildingArray.Length; i++)
            {
                BuildingDefinition building = _buildingArray[i];
                if (building == null)
                {
                    problemList.Add(DescribeEmptySlot(BUILDING_LABEL, i));
                    continue;
                }

                ValidateIdentity(
                    BUILDING_LABEL, building.name, building.Id, building.DisplayName, seenIdSet, problemList);
                ValidateFootprint(building, problemList);
                ResourceAmountListCheck.ReportProblems(
                    $"{BUILDING_LABEL} '{building.name}': build cost",
                    building.BuildCost,
                    knownResourceSet,
                    problemList);
            }
        }
    }
}
